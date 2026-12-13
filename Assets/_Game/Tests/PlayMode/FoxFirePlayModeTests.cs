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
    public sealed class FoxFirePlayModeTests
    {
        private string _profile;
        private UiLanguage _language;
        private float _delta;
        private BattleSceneController _battle;
        private FlameProjectilePool Pool => _battle.FlameProjectiles;
        private BattleSimulation Sim => _battle.Simulation;
        private const string Sanctuary = Content.SanctuaryTowerUpgradeContentId;

        [SetUp]
        public void Setup()
        {
            _profile = Path.Combine(Path.GetTempPath(), "veilward-fox-" + Guid.NewGuid());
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
        public IEnumerator FlameAttacks()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_FOX");
            if (string.IsNullOrEmpty(output)) yield return Sequence(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Sequence(Path.Combine(output, aspect)));
        }

        [UnityTest]
        public IEnumerator MovingFlyer_BurnOnAttack_SpeedChangesAndNoSecondDamageAtContact()
        {
            yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
            for (int i = 0; i < 140; i++) Step(1f / 30);
            Sim.Step();
            var attack = Sim.AttackEvents.Single();
            var damage = Sim.DamageEvents.Single(d => d.TargetEnemyId == attack.TargetEnemyId);
            var flyer = Sim.State.Enemies.Single(e => e.Id == attack.TargetEnemyId);
            Assert.That(flyer.Definition.Id.Value, Is.EqualTo("flyer"));
            Assert.That(damage.Origin, Is.EqualTo(DamageOrigin.Direct));
            Assert.That(damage.Tick, Is.EqualTo(attack.Tick));
            Assert.That(damage.AppliedHpLoss, Is.Positive);
            Assert.That(flyer.Health, Is.EqualTo(damage.HealthAfter));
            Assert.That(flyer.Burn.SourceTowerId, Is.EqualTo(attack.AttackerTowerId));
            long burn = attack.Tick + flyer.Burn.DamageIntervalTicks;
            Assert.That(flyer.Burn.NextDamageTick, Is.EqualTo(burn));
            _battle.SendMessage("ProcessAttackEvents");
            _battle.SendMessage("ProcessAttackEvents");
            var shot = Pool.GetView(0);
            var body = _battle.GetFlyingBody(attack.TargetEnemyId);
            int elapsed = 0;
            for (int frame = 0; frame < 9; frame++)
            {
                if (frame == 2 || frame == 5) Assert.That(_battle.TryToggleBattleSpeed(), Is.True);
                elapsed += frame >= 2 && frame < 5 ? 2 : 1;
                Step(1f / 60);
                Assert.That(shot.Age, Is.EqualTo(elapsed / 60f).Within(.00001f));
                Assert.That(shot.IsFlying, Is.EqualTo(elapsed < 12));
                Assert.That(Pool.GetEvent(0), Is.EqualTo(attack));
                Assert.That(flyer.Health, Is.EqualTo(damage.HealthAfter));
            }
            Assert.That(Sim.State.Tick, Is.EqualTo(attack.Tick + 6));
            Assert.That(flyer.Burn.NextDamageTick, Is.EqualTo(burn));
            Assert.That(Pool.GetView(1).Remaining, Is.Zero);
            Assert.That(Vector3.Distance(FlashCenter(shot), body.bounds.center), Is.LessThan(.0001f));
            var frozen = shot.HeadPosition;
            Step(1f / 30);
            Assert.That(shot.HeadPosition, Is.EqualTo(frozen));
            Assert.That(Vector3.Distance(frozen, body.bounds.center), Is.GreaterThan(.01f));
            while (Sim.State.Tick < burn - 1) Step(1f / 30);
            Sim.Step();
            var dot = Sim.DamageEvents.Single(d => d.TargetEnemyId == attack.TargetEnemyId);
            Assert.That(dot.Origin, Is.EqualTo(DamageOrigin.Burn));
            Assert.That(dot.Tick, Is.EqualTo(burn));
            Assert.That(flyer.Health, Is.EqualTo(damage.HealthAfter - dot.AppliedHpLoss));
        }

        [UnityTest]
        public IEnumerator ContinueDuringFlight_DefeatAndRetry_ClearMeshAndAttribution()
        {
            const string id = Content.BridgeTowerUpgradeContentId;
            yield return Start(id, 6, (-2, 1, 1));
            for (int i = 0; i < 250 && !Pool.GetView(0).IsFlying; i++) Step(1f / 30);
            Assert.That(Pool.GetView(0).IsFlying, Is.True);
            var mesh = _battle.GetComponentInChildren<FlameProjectileBatch>().GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.Positive);
            var store = new WaveCheckpointStore(_profile);
            Assert.That(store.TryLoad(id, Sim.TryValidateCheckpoint, out var saved), Is.True, saved.Error);
            BattleSessionContext.SetContinue(store, saved.Envelope);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            Assert.That(mesh == null, Is.True);
            _battle = Object.FindFirstObjectByType<BattleSceneController>();
            AssertEmpty();
            Assert.That(Sim.State.Towers.Single().Definition.Id.Value, Is.EqualTo("flame"));
            Assert.That(_battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            _battle.enabled = false;
            bool fired = false;
            for (var i = 0; i < 1300 && Sim.State.Phase == BattlePhase.Combat; i++)
            {
                Step(1f / 30);
                fired |= Pool.GetView(0).IsFlying;
                if (i % 80 == 0) yield return null;
            }
            Assert.That(fired, Is.True);
            Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Step(.22f);
            Step(.22f);
            AssertEmpty();
            var old = _battle;
            _battle.RetryBattle();
            yield return null;
            yield return null;
            Assert.That(old == null, Is.True);
            _battle = Object.FindFirstObjectByType<BattleSceneController>();
            AssertEmpty();
            Assert.That(Sim.State.Towers, Is.Empty);
        }

        private void AssertEmpty()
        {
            var batch = _battle.GetComponentsInChildren<FlameProjectileBatch>().Single();
            Assert.That(batch.GetComponent<MeshRenderer>().enabled, Is.False);
            Assert.That(batch.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.Zero);
            for (int i = 0; i < FlameProjectilePool.Capacity; i++)
            {
                Assert.That(Pool.GetView(i).Remaining, Is.Zero);
                Assert.That(Pool.GetView(i).Target, Is.EqualTo(Vector3.zero));
                Assert.That(Pool.GetEvent(i).Tick, Is.Zero);
                Assert.That(Pool.GetLevel(i), Is.Zero);
            }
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
                Sim.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);

            // Контрольная расстановка для съёмки. Состав волн, цели и параметры башен штатные.
            var cp = Sim.ExportCheckpoint();
            cp.waveIndex = wave - 1;
            cp.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1", startResonanceId = "flame",
                unlockedElementIds = new[] { "flame", "stone" }, choicesEarned = 1, choicesSpent = 1,
                spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "stone" } },
                pendingChoiceId = "none"
            };
            cp.gold = 900;
            _battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(new WaveCheckpointEnvelope
                { schemaVersion = WaveCheckpointStore.CurrentSchemaVersion, scenarioContentId = id, state = cp });
            _battle.OpeningFoxBanner.Dismiss();
            // Отрицательный уровень задаёт Stone в смешанном эпизоде.
            foreach (var (x, y, level) in towers)
            {
                Assert.That(_battle.PlaceTower(new TowerDefinitionId(level < 0 ? "stone" : "flame"), new GridCoordinate(x, y)).Success, Is.True, $"{id} {x} {y}");
                for (int i = 1; i < Math.Abs(level); i++)
                    Assert.That(_battle.UpgradeTower(Sim.State.Towers.Last().Id).Success, Is.True);
            }
            yield return null;
            Assert.That(_battle.GetComponentsInChildren<InkFlameView>().Length, Is.EqualTo(towers.Count(t => t.level > 0)));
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
                yield return Start(Sanctuary, 4, (-1, 0, level));
                yield return Shot(path, "L" + level, "shade");
                if (level == 3 && path != null) yield return Measure(path);
            }
            yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
            yield return Shot(path, "solo", "flyer");
            yield return Start(Sanctuary, 4, (1, 0, 1));
            yield return Shot(path, "bend", "shade");
            yield return Start(Sanctuary, 4, (-1, 0, 2));
            yield return Shot(path, "grass", "shade");
            yield return Start(Content.BridgeTowerUpgradeContentId, 6, (-2, 1, 3));
            yield return Shot(path, "boss", "rift-warden");
            yield return Start(Content.MistTerracesContentId, 4, (-2, 2, 1), (-4, 0, 1), (2, -2, 1), (4, 0, 1));
            yield return Shot(path, "flyer", "flyer");
            yield return Observatory();
            yield return Shot(path, "swarm", "swarm");
            yield return Observatory();
            yield return Shot(path, "armor", "armored-shade");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (2, -1, 1));
            yield return Shot(path, "terrace", "swarm");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-5, -1, 1), (-4, -3, 1), (-4, 0, 1));
            yield return Shot(path, "volley", "armored-shade");
            yield return Start(Sanctuary, 4, (-1, 0, 3), (-1, -1, 3));
            yield return Shot(path, "lethal", "shade");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-1, 0, 2), (0, -1, -2), (1, 0, 1), (2, -1, 2));
            yield return Shot(path, "mixed", "swarm");
            if (path != null && Environment.GetEnvironmentVariable("VEILWARD_FOX_VIDEO") == "1")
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
                for (var slot = 0; slot < FlameProjectilePool.Capacity; slot++)
                {
                    var attack = Pool.GetEvent(slot);
                    if (attack.Tick != Sim.State.Tick || !Pool.GetView(slot).IsFlying) continue;
                    var enemy = Sim.State.Enemies.FirstOrDefault(e => e.Id == attack.TargetEnemyId);
                    if (name == "lethal")
                    {
                        if (!attack.WasLethal) continue;
                        Assert.That(enemy, Is.Null);
                    }
                    else if (enemy == null || enemy.Definition.Id.Value != target) continue;
                    if ((name == "armor" || name == "swarm") &&
                        (!Sim.State.Enemies.Any(e => e.Definition.Id.Value == "armored-shade") ||
                         Sim.State.Enemies.Count(e => e.Definition.Id.Value == "swarm") < 4)) continue;
                    var hit = target == "flyer" ? attack.TargetPosition : EnemyRoad.Project(Sim.Path, attack.TargetPosition);
                    if (name == "bend" && hit.Equals(attack.TargetPosition)) continue;
                    if (name == "grass" && attack.Tick < 155) continue;
                    if ((name == "mixed" && attack.Tick < 178) || (name == "swarm" && attack.Tick < 128)) continue;
                    if (name == "mixed" && !Enumerable.Range(0, BasicProjectilePool.Capacity)
                        .Any(j => _battle.BasicProjectiles.GetView(j).Kind == BasicShotKind.Stone &&
                            _battle.BasicProjectiles.GetView(j).IsFlying)) continue;
                    if (name == "volley")
                        Assert.That(Enumerable.Range(0, FlameProjectilePool.Capacity).Count(j => Pool.GetView(j).IsFlying), Is.GreaterThanOrEqualTo(2));
                    var view = Pool.GetView(slot);
                    Assert.That(view.Age, Is.Zero);
                    Assert.That(FlameShot.FlightDuration, Is.EqualTo(.20f));
                    Assert.That(view.Source, Is.EqualTo(_battle.GetComponentsInChildren<FlameModelBinding>()
                        .Single(b => b.transform.name == "Tower " + attack.AttackerTowerId.Value).ShotSource.position));
                    var model = Body(attack, target, hit);
                    var contact = model.bounds.center;
                    yield return Capture(path, name + "-launch", slot, contact);
                    for (int tick = 0; tick < 3; tick++) Step(1f / 30);
                    Assert.That(Vector3.Distance(view.HeadPosition,
                        (view.Source + view.Aim) / 2 + Vector3.up * .10f), Is.LessThan(.0001f));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-flight", slot, attack.WasLethal ? contact : model.bounds.center);
                    for (int tick = 0; tick < 3; tick++) Step(1f / 30);
                    Assert.That(view.ImpactVisible, Is.True);
                    Assert.That(view.HeadPosition, Is.EqualTo(view.Target));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    var center = attack.WasLethal ? contact : model.bounds.center;
                    var flash = FlashCenter(view);
                    Assert.That(Vector2.Distance(Camera.main.WorldToScreenPoint(flash),
                        Camera.main.WorldToScreenPoint(center)), Is.LessThan(1f), name);
                    Assert.That(Sim.State.Tick, Is.EqualTo(attack.Tick + 6));
                    if (!attack.WasLethal)
                        Assert.That(Sim.State.Enemies.Any(e => e.Id == attack.TargetEnemyId), Is.True, name);
                    var impact = view.HeadPosition;
                    yield return Capture(path, name + "-impact", slot, center, flash);
                    Step(.08f);
                    Assert.That(view.HeadPosition, Is.EqualTo(impact));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-fade", slot, attack.WasLethal ? contact : model.bounds.center);
                    Step(.087f);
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

        private Vector3 FlashCenter(FlameShot view)
        {
            var filter = _battle.transform.Find("Flame Projectiles").GetComponent<MeshFilter>();
            var vertices = filter.sharedMesh.vertices;
            var uv = filter.sharedMesh.uv;
            for (int i = 0; i < vertices.Length; i += 4)
            {
                if (uv[i] != new Vector2(.75f, 0)) continue;
                var center = filter.transform.TransformPoint((vertices[i] + vertices[i + 3]) / 2);
                if (Vector3.Distance(center, view.HeadPosition) < .0001f) return center;
            }
            throw new AssertionException("Не найден блик в точке удара Flame");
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
            var pool = Pool;
            var liveTarget = Sim.State.Enemies.First().Id;
            void Volley()
            {
                for (int i = 0; i < 8; i++)
                    pool.Play(new AttackEvent(new TowerId(i+1), liveTarget,
                        new PathPosition(i-3,-2), 1, 10, false), i%3+1, new Vector3(i-3,1,0));
            }
            void Series()
            {
                Volley();
                pool.FlushMesh();
                for (int n = 0; n < 13; n++)
                {
                    pool.Advance(1f / 30);
                    pool.FlushMesh();
                }
            }
            var batch = _battle.GetComponentInChildren<FlameProjectileBatch>();
            var series = Path.Combine(path, "series.csv");
            File.WriteAllText(series, "sample,shots,uploads,gcBytes,cpuUs\n");
            pool.Clear();
            for (int i = 0; i < 10; i++) Series();
            var timer = new System.Diagnostics.Stopwatch();
            long bytes = 0;
            for (int sample = 1; sample <= 7; sample++)
            {
                int startUploads = batch.UploadCount;
                timer.Restart();
                long start = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 75; i++) Series();
                bytes = GC.GetAllocatedBytesForCurrentThread() - start;
                timer.Stop();
                int uploads = batch.UploadCount - startUploads;
                Assert.That(bytes, Is.Zero);
                Assert.That(uploads, Is.EqualTo(75 * 11));
                File.AppendAllText(series, $"{sample},600,{uploads},{bytes},{timer.ElapsedTicks * 1000000L / System.Diagnostics.Stopwatch.Frequency}\n");
            }
            var frames = Path.Combine(path, "uploads.csv");
            File.WriteAllText(frames, "phase,frame,uploads,vertices\n");
            var file = Path.Combine(path, "stats.csv");
            File.WriteAllText(file, "phase,sample,drawCalls,triangles,enabledRenderers,atlasBytes,gc600Shots,us600Shots\n");
            var atlas = Resources.FindObjectsOfTypeAll<Texture2D>().SingleOrDefault(t => t.name == "FlameProjectile");
            Assert.That(atlas, Is.Not.Null);
            long memory = Profiler.GetRuntimeMemorySizeLong(atlas);
            foreach (var phase in new[] { "idle", "launch", "flight", "impact", "clear" })
            {
                // Возвращаем штатный LateUpdate на один кадр после Update, сохраняя сцену неподвижной.
                yield return null;
                int frame = Time.frameCount;
                int before = batch.UploadCount;
                switch (phase)
                {
                    case "launch": Volley(); break;
                    case "flight": pool.Advance(.05f); pool.Advance(.05f); break;
                    case "impact": pool.Advance(.1f); break;
                    case "clear": pool.Clear(); break;
                }
                _battle.enabled = true;
                yield return new WaitForEndOfFrame();
                _battle.enabled = false;
                Assert.That(Time.frameCount, Is.EqualTo(frame));
                int vertices = batch.GetComponent<MeshFilter>().sharedMesh.vertexCount;
                Assert.That(batch.UploadCount - before, Is.EqualTo(phase == "idle" || phase == "clear" ? 0 : 1), phase);
                File.AppendAllText(frames, $"{phase},{frame},{batch.UploadCount - before},{vertices}\n");
                if (phase == "launch")
                {
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(path, "salvo.png"), screen.EncodeToPNG());
                    Object.Destroy(screen);
                }
                if (phase == "flight" || phase == "impact")
                    for (int slot = 0; slot < 8; slot++)
                        Assert.That(phase == "flight" ? pool.GetView(slot).IsFlying : pool.GetView(slot).ImpactVisible, Is.True);
                for (int i = 0; i < 14; i++)
                {
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    if (i < 4) continue;
                    var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.enabled);
                    File.AppendAllText(file, $"{phase},{i},{UnityStats.drawCalls},{UnityStats.triangles},{renderers},{memory},{bytes},{timer.ElapsedTicks * 1000000L / System.Diagnostics.Stopwatch.Frequency}\n");
                }
            }
        }

        private IEnumerator Record(string path, int speed)
        {
            // Видео — прохождение первых четырёх волн через команды, без подстановки checkpoint.
            BattleSessionContext.SetNewGame(new WaveCheckpointStore(_profile), Content.ObservatoryCampaignSwarmContentId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            _battle = Object.FindFirstObjectByType<BattleSceneController>();
            _battle.enabled = false;
            _battle.OpeningFoxBanner.Dismiss();
            void Choose(string element) => Assert.That(_battle.ChooseElement(new ChooseElementCommand(
                Sim.State.ElementProgression.PendingChoiceId, element)).Success, Is.True);
            void Place(string type, int x, int y) => Assert.That(_battle.PlaceTower(
                new TowerDefinitionId(type), new GridCoordinate(x, y)).Success, Is.True, $"{type} {x} {y} gold {Sim.State.Gold}");
            Choose("flame");
            Place("flame", -1, 0);
            Place("flame", 2, -1);
            for (var wave = 1; wave <= 4; wave++)
            {
                if (wave == 2) Place("flame", 1, 0);
                if (wave == 3) Place("flame", 0, -1);
                Assert.That(_battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                for (var i = 0; i < 1600 && Sim.State.Phase == BattlePhase.Combat; i++)
                    _battle.AdvanceFrame(1f / 30);
                Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (wave == 3) Choose("stone");
                Assert.That(_battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            while (Sim.State.Towers.Count > 0) Assert.That(_battle.SellTower(Sim.State.Towers[0].Id).Success, Is.True);
            Place("flame", -4, 0);
            Place("stone", -2, -3);
            Place("flame", 0, -1);
            Place("flame", 1, 0);
            Assert.That(_battle.UpgradeTower(Sim.State.Towers[2].Id).Success, Is.True);
            Step(.1f);
            yield return null;
            Assert.That(_battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            _battle.FreezePresentationClock();
            _battle.AdvanceFrame(0);
            var tick = Sim.State.Tick;
            if (speed == 2) Assert.That(_battle.TryToggleBattleSpeed(), Is.True);
            var dir = Path.Combine(path, "x" + speed);
            Directory.CreateDirectory(dir);
            Time.captureFramerate = 60;
            var trace = Path.Combine(dir, "combat.csv");
            File.WriteAllText(trace, "frame,tick,speed,hp,gold,enemies,flameFlights,flameImpacts,stoneFlights\n");
            _battle.enabled = true;
            for (var frame = 0; frame < 480 / speed; frame++)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"{frame:D4}.jpg"), screen.EncodeToJPG(97));
                Object.Destroy(screen);
                int flights = 0, impacts = 0;
                for (int slot = 0; slot < FlameProjectilePool.Capacity; slot++)
                {
                    if (Pool.GetView(slot).IsFlying) flights++;
                    if (Pool.GetView(slot).ImpactVisible) impacts++;
                }
                File.AppendAllText(trace, $"{frame},{Sim.State.Tick},{_battle.BattleSpeed},{Sim.State.BaseHealth},{Sim.State.Gold},{Sim.State.Enemies.Count},{flights},{impacts},{Enumerable.Range(0, BasicProjectilePool.Capacity).Count(i => _battle.BasicProjectiles.GetView(i).Kind == BasicShotKind.Stone && _battle.BasicProjectiles.GetView(i).IsFlying)}\n");
                Assert.That(_battle.BattleSpeed, Is.EqualTo(speed));
                Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.Combat));
            }
            Assert.That(Sim.State.Tick - tick, Is.InRange(239L, 241L));
        }
    }
}
#endif
