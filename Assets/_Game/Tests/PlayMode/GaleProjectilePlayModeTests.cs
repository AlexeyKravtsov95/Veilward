#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;
using Content = Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Tests.PlayMode
{
    public sealed class GaleProjectilePlayModeTests
    {
        private string _profile;
        private UiLanguage _language;
        private float _delta;
        private BattleSceneController _battle;
        private BasicProjectilePool Pool => _battle.BasicProjectiles;
        private BattleSimulation Sim => _battle.Simulation;
        private const string Sanctuary = Content.SanctuaryTowerUpgradeContentId;

        [SetUp]
        public void Setup()
        {
            _profile = Path.Combine(Path.GetTempPath(), "veilward-gale-" + Guid.NewGuid());
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            _delta = Time.captureDeltaTime;
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.captureDeltaTime = _delta;
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_language);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (Directory.Exists(_profile)) Directory.Delete(_profile, true);
        }

        [UnityTest]
        public IEnumerator GaleAttacks()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_GALE");
            if (string.IsNullOrEmpty(output)) yield return Sequence(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Sequence(Path.Combine(output, aspect)));
        }

        private IEnumerator Start(string id, int wave, params (int x, int y, int level)[] towers)
        {
            Time.captureFramerate = 30;
            BattleSessionContext.SetNewGame(new WaveCheckpointStore(_profile), id);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            _battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = _battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();
            Assert.That(_battle.ChooseElement(new ChooseElementCommand(
                Sim.State.ElementProgression.PendingChoiceId, wave == 3 ? "gale" : "flame")).Success, Is.True);

            // Контрольная расстановка для съёмки. Состав волн, цели и параметры башен штатные.
            var cp = Sim.ExportCheckpoint();
            cp.waveIndex = wave - 1;
            if (wave > 3) cp.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1", startResonanceId = "flame",
                unlockedElementIds = new[] { "flame", "gale" }, choicesEarned = 1, choicesSpent = 1,
                spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "gale" } },
                pendingChoiceId = "none"
            };
            if (wave == 7)
            {
                cp.elementProgression.unlockedElementIds = new[] { "flame", "gale", "stone" };
                cp.elementProgression.choicesEarned = cp.elementProgression.choicesSpent = 2;
                cp.elementProgression.spentChoices = new[] { cp.elementProgression.spentChoices[0],
                    new SpentElementChoiceCheckpoint { choiceId = "after-wave-6", elementId = "stone" } };
            }
            cp.gold = 1000;
            _battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(new WaveCheckpointEnvelope
                { schemaVersion = WaveCheckpointStore.CurrentSchemaVersion, scenarioContentId = id, state = cp });
            _battle.OpeningFoxBanner.Dismiss();
            // В смешанном эпизоде 0 задаёт Flame L1, отрицательный уровень задаёт Stone.
            foreach (var (x, y, level) in towers)
            {
                Assert.That(_battle.PlaceTower(new TowerDefinitionId(level < 0 ? "stone" : level == 0 ? "flame" : "gale"), new GridCoordinate(x, y)).Success, Is.True, $"{id} {x} {y}");
                for (int i = 1; i < Math.Abs(level); i++)
                    Assert.That(_battle.UpgradeTower(Sim.State.Towers.Last().Id).Success, Is.True);
            }
            yield return null;
            Assert.That(_battle.GetComponentsInChildren<InkGaleView>().Length, Is.EqualTo(towers.Count(t => t.level > 0)));
            Assert.That(_battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            _battle.enabled = false;
            _battle.FreezePresentationClock();
            _battle.AdvanceFrame(0);
        }

        private void Step(float delta)
        {
            _battle.AdvanceFrame(delta);
            _battle.SendMessage("LateUpdate");
        }

        private IEnumerator Sequence(string path)
        {
            for (var level = 1; level <= 3; level++)
            {
                yield return Start(Sanctuary, 4, (-2, -1, level));
                yield return Shot(path, "L" + level, "shade");
                if (level == 3 && path != null) yield return Measure(path);
            }
            yield return Start(Content.MistTerracesContentId, 3, (-2, 0, 1));
            // Первая пара Теней уходит от Печати до вылета Летуна. Следующая Тень появится позже.
            for (int i = 0; i < 40; i++) Step(1f / 30);
            var seal = new CastAbilityCommand(Sim.AbilityState.AbilityId, Sim.Path.GetPosition(1f),
                Sim.State.WaveIndex, Sim.State.Tick, Sim.AbilityState.NextCastSequence);
            Assert.That(Sim.CastAbility(seal).Succeeded, Is.True);
            _battle.SendMessage("ProcessAttackEvents");
            Assert.That(Sim.State.Enemies, Is.Empty);
            yield return Shot(path, "solo", "flyer");
            yield return Start(Sanctuary, 4, (2, 1, 1));
            yield return Shot(path, "bend", "shade");
            yield return Start(Sanctuary, 4, (-1, 0, 2));
            yield return Shot(path, "grass", "shade");
            yield return Start(Content.BridgeTowerUpgradeContentId, 6, (-2, 1, 3));
            yield return Shot(path, "boss", "rift-warden");
            yield return Start(Content.MistTerracesContentId, 4, (-2, 2, 1), (-4, 0, 1), (2, -2, 1), (4, 0, 1));
            yield return Shot(path, "flyer", "flyer");
            yield return Observatory();
            yield return Shot(path, "swarm", "swarm");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-4, -3, 2));
            yield return Shot(path, "armor", "armored-shade");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (2, -1, 1));
            yield return Shot(path, "terrace", "swarm");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-5, -1, 1), (-4, -3, 1), (-4, 0, 1));
            yield return Shot(path, "volley", "armored-shade");
            yield return Start(Sanctuary, 4, (-1, 0, 3), (-1, -1, 3));
            yield return Shot(path, "lethal", "shade");
            yield return Start(Sanctuary, 4, (-1, 0, 1));
            yield return Shot(path, "lost", "shade");
            yield return Start(Sanctuary, 7, (-3, -1, 3), (-4, -3, -1), (-4, -1, 0));
            yield return Shot(path, "mixed", "shade");
            if (path != null && Environment.GetEnvironmentVariable("VEILWARD_GALE_VIDEO") == "1")
                for (int speed = 1; speed <= 2; speed++) yield return Record(path, speed);
        }

        private IEnumerator Observatory() => Start(Content.ObservatoryCampaignSwarmContentId, 5,
            (-1, 0, 1), (0, -1, 2), (1, 0, 3), (2, -1, 1), (4, 0, 1));

        private IEnumerator Shot(string path, string name, string target)
        {
            for (int i = 0; i < 800 && Sim.State.Phase == BattlePhase.Combat; i++)
            {
                Step(1f / 30);
                if (i % 40 == 0) yield return null;
                for (var slot = 0; slot < BasicProjectilePool.Capacity; slot++)
                {
                    var attack = Pool.GetEvent(slot);
                    if (attack.Tick != Sim.State.Tick || Pool.GetView(slot).Kind != BasicShotKind.Gale || !Pool.GetView(slot).IsFlying) continue;
                    var enemy = Sim.State.Enemies.FirstOrDefault(e => e.Id == attack.TargetEnemyId);
                    if (name == "lethal")
                    {
                        if (!attack.WasLethal) continue;
                        Assert.That(enemy, Is.Null);
                    }
                    else if (enemy == null || enemy.Definition.Id.Value != target) continue;
                    if (name == "swarm" &&
                        (!Sim.State.Enemies.Any(e => e.Definition.Id.Value == "armored-shade") ||
                         Sim.State.Enemies.Count(e => e.Definition.Id.Value == "swarm") < 4)) continue;
                    var hit = target == "flyer" ? attack.TargetPosition : EnemyRoad.Project(Sim.Path, attack.TargetPosition);
                    if (name == "bend" && hit.Equals(attack.TargetPosition)) continue;
                    if (name == "grass" && attack.Tick < 155) continue;
                    if (name == "swarm" && attack.Tick < 128) continue;
                    if (name == "flyer" && !Sim.State.Enemies.Any(e => e.Definition.Id.Value == "shade")) continue;
                    if (name == "mixed" && !Enumerable.Range(0, FlameProjectilePool.Capacity)
                        .Any(j => _battle.FlameProjectiles.GetView(j).IsFlying)) continue;
                    if (name == "mixed" && !Enumerable.Range(0, BasicProjectilePool.Capacity)
                        .Any(j => _battle.BasicProjectiles.GetView(j).Kind == BasicShotKind.Stone &&
                            _battle.BasicProjectiles.GetView(j).IsFlying)) continue;
                    if (name == "volley" && Enumerable.Range(0, BasicProjectilePool.Capacity).Count(j => Pool.GetView(j).IsFlying) < 3) continue;
                    var view = Pool.GetView(slot);
                    Assert.That(view.Age, Is.Zero);
                    Assert.That(view.FlightDuration, Is.EqualTo(.14f));
                    Assert.That(view.Source, Is.EqualTo(_battle.GetComponentsInChildren<FlameModelBinding>()
                        .Single(b => b.transform.name == "Tower " + attack.AttackerTowerId.Value).ShotSource.position));
                    var model = Body(attack, target, hit);
                    var contact = model.bounds.center;
                    yield return Capture(path, name + "-launch", slot, contact);
                    Step(.07f);
                    if (name == "lost")
                    {
                        contact = model.bounds.center;
                        var cast = new CastAbilityCommand(Sim.AbilityState.AbilityId, Sim.Path.GetPosition(enemy.DistanceAlongPath),
                            Sim.State.WaveIndex, Sim.State.Tick, Sim.AbilityState.NextCastSequence);
                        Assert.That(Sim.CastAbility(cast).Succeeded, Is.True);
                        _battle.SendMessage("ProcessAttackEvents");
                        Assert.That(Sim.State.Enemies.Any(e => e.Id == attack.TargetEnemyId), Is.False);
                    }
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-flight", slot, attack.WasLethal || name == "lost" ? contact : model.bounds.center);
                    Step(.07f);
                    Assert.That(view.ImpactVisible, Is.True);
                    Assert.That(view.HeadPosition, Is.EqualTo(view.Target));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    var center = attack.WasLethal || name == "lost" ? contact : model.bounds.center;
                    var flash = FlashCenter(slot);
                    Assert.That(Sim.State.Tick, Is.EqualTo(attack.Tick + 4));
                    if (!attack.WasLethal && name != "lost")
                        Assert.That(Sim.State.Enemies.Any(e => e.Id == attack.TargetEnemyId), Is.True, name);
                    if (name == "solo") Assert.That(Sim.State.Enemies.Count, Is.EqualTo(1));
                    var impact = view.HeadPosition;
                    yield return Capture(path, name + "-impact", slot, center, flash);
                    Step(.07f);
                    Assert.That(view.HeadPosition, Is.EqualTo(impact));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-fade", slot, attack.WasLethal || name == "lost" ? contact : model.bounds.center);
                    Step(.071f);
                    Assert.That(view.Remaining, Is.Zero);
                    yield break;
                }
            }
            Assert.Fail("No surviving target for " + name);
        }

        // Независимый контроль по положению модели на дороге и геометрии реального меша.
        private SpriteRenderer Body(AttackEvent attack, string target, PathPosition hit)
        {
            if (target == "flyer") return _battle.GetFlyingBody(attack.TargetEnemyId);
            var position = new Vector3(hit.X, EnemyRoad.SurfaceY, hit.Y);
            var model = _battle.GetComponentsInChildren<EnemyModelView>().Single(m =>
                m.IsTail == attack.WasLethal && Vector3.Distance(m.Model.position, position) < .0001f);
            return model.Model.Find("Paper pose").GetComponent<SpriteRenderer>();
        }

        private Vector3 FlashCenter(int slot)
        {
            var line = _battle.transform.Find("Basic Projectile Pool " + slot).Find("Basic impact 2").GetComponent<LineRenderer>();
            Assert.That(line.enabled, Is.True);
            // Центр старой дуги по её трём точкам, половина угла равна 0,9 радиана.
            float c = Mathf.Cos(.9f);
            return ((line.GetPosition(0) + line.GetPosition(8)) * .5f - c * line.GetPosition(4)) / (1 - c);
        }

        private IEnumerator Capture(string path, string phase, int slot, Vector3 body, Vector3? flash = null)
        {
            if (path == null) yield break;
            yield return CampaignMenuTestUi.Capture(path, phase);
            var view = Pool.GetView(slot);
            var point = Camera.main.WorldToScreenPoint(flash ?? view.HeadPosition);
            var target = Camera.main.WorldToScreenPoint(body);
            var attack = Pool.GetEvent(slot);
            bool live = Sim.State.Enemies.Any(e => e.Id == attack.TargetEnemyId);
            var distance = Vector2.Distance(point, target);
            File.AppendAllText(Path.Combine(path, "frames.csv"), FormattableString.Invariant(
                $"{phase},{Sim.State.Tick},{Pool.GetLevel(slot)},{Pool.GetEvent(slot).TargetEnemyId.Value},{point.x:F4},{Screen.height-point.y:F4},{Sim.State.Enemies.Count},{target.x:F4},{Screen.height-target.y:F4},{live},{distance:F4},{Sim.State.Kills},{Sim.State.Gold},{Sim.State.BaseHealth},{attack.AttackerTowerId.Value}\n"));
        }

        private IEnumerator Measure(string path)
        {
            foreach (var mixed in new[] { false, true })
            {
                var prefix = mixed ? "mixed-" : "full-";
                var liveTarget = Sim.State.Enemies.First().Id;
                var pool = Pool;
                var fire = _battle.FlameProjectiles;
                void Volley()
                {
                    for (int i = 0; i < BasicProjectilePool.Capacity; i++)
                    {
                        var attack = new AttackEvent(new TowerId(i+1), liveTarget, new PathPosition(i%6-3,-2), 1, 10, false);
                        var source = new Vector3(i%6-3, 1, i/6 * 2);
                        pool.Play(mixed ? (BasicShotKind)(i%3+1) : BasicShotKind.Gale, attack, 3, source);
                        if (mixed && i < FlameProjectilePool.Capacity) fire.Play(attack, 3, source);
                    }
                }
                void Advance(float dt) { pool.Advance(dt); fire.Advance(dt); }
                void Flush() { fire.FlushMesh(); pool.FlushTideMesh(); }
                void Series()
                {
                    Volley();
                    Flush();
                    for (int n = 0; n < 13; n++) { Advance(1f/30); Flush(); }
                }
                pool.Clear();
                fire.Clear();
                var series = Path.Combine(path, prefix + "series.csv");
                File.WriteAllText(series, "sample,shots,galeUploads,gcBytes,cpuUs\n");
                for (int i = 0; i < 10; i++) Series();
                var timer = new System.Diagnostics.Stopwatch();
                int Uploads() => 0;
                long memory = 0;
                for (int sample = 1; sample <= 7; sample++)
                {
                    int startUploads = Uploads();
                    timer.Restart();
                    long start = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 50; i++) Series();
                    long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
                    timer.Stop();
                    int uploads = Uploads() - startUploads;
                    Assert.That(bytes, Is.Zero);
                    File.AppendAllText(series, $"{sample},{(mixed ? 1000 : 600)},{uploads},{bytes},{timer.ElapsedTicks * 1000000L / System.Diagnostics.Stopwatch.Frequency}\n");
                }
                var file = Path.Combine(path, prefix + "stats.csv");
                File.WriteAllText(file, "phase,sample,drawCalls,triangles,enabledRenderers,atlasBytes,galeUploads,frame\n");
                foreach (var phase in new[] { "idle", "launch", "flight", "impact", "clear" })
                {
                    yield return null;
                    int frame = Time.frameCount, before = Uploads();
                    switch (phase)
                    {
                        case "launch": Volley(); break;
                        case "flight": Advance(.035f); Advance(.035f); break;
                        case "impact": Advance(.07f); break;
                        case "clear": pool.Clear(); fire.Clear(); break;
                    }
                    _battle.enabled = true;
                    yield return new WaitForEndOfFrame();
                    _battle.enabled = false;
                    Assert.That(Time.frameCount, Is.EqualTo(frame));
                    int writes = Uploads() - before;
                    for (int i = 0; i < 14; i++)
                    {
                        yield return null;
                        yield return new WaitForEndOfFrame();
                        if (i < 4) continue;
                        var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.enabled);
                        File.AppendAllText(file, $"{phase},{i},{UnityStats.drawCalls},{UnityStats.triangles},{renderers},{memory},{writes},{frame}\n");
                    }
                }
            }
        }

        private IEnumerator Record(string path, int speed)
        {
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5,
                (-4, 0, 1), (-2, -3, 2), (0, -1, 3), (1, 0, 0));
            var tick = Sim.State.Tick;
            if (speed == 2) Assert.That(_battle.TryToggleBattleSpeed(), Is.True);
            var dir = Path.Combine(path, "x" + speed);
            Directory.CreateDirectory(dir);
            Time.captureFramerate = 60;
            var trace = Path.Combine(dir, "combat.csv");
            File.WriteAllText(trace, "frame,tick,speed,hp,gold,enemies,galeFlights,galeImpacts,flameFlights\n");
            _battle.enabled = true;
            for (var frame = 0; frame < 240 / speed; frame++)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"{frame:D4}.jpg"), screen.EncodeToJPG(97));
                Object.Destroy(screen);
                int flights = 0, impacts = 0;
                for (int slot = 0; slot < BasicProjectilePool.Capacity; slot++)
                {
                    if (Pool.GetView(slot).Kind != BasicShotKind.Gale) continue;
                    if (Pool.GetView(slot).IsFlying) flights++;
                    if (Pool.GetView(slot).ImpactVisible) impacts++;
                }
                File.AppendAllText(trace, $"{frame},{Sim.State.Tick},{_battle.BattleSpeed},{Sim.State.BaseHealth},{Sim.State.Gold},{Sim.State.Enemies.Count},{flights},{impacts},{Enumerable.Range(0, FlameProjectilePool.Capacity).Count(i => _battle.FlameProjectiles.GetView(i).IsFlying)}\n");
                Assert.That(_battle.BattleSpeed, Is.EqualTo(speed));
                Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.Combat));
            }
            Assert.That(Sim.State.Tick - tick, Is.InRange(119L, 121L));
        }
    }
}
#endif
