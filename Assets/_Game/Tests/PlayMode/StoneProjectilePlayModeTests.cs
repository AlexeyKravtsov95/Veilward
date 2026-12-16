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
    public sealed class StoneProjectilePlayModeTests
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
            _profile = Path.Combine(Path.GetTempPath(), "veilward-stone-" + Guid.NewGuid());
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
        public IEnumerator StoneAttacks()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_STONE");
            if (string.IsNullOrEmpty(output)) yield return Sequence(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Sequence(Path.Combine(output, aspect)));
        }

        [UnityTest]
        public IEnumerator IsolatedFlyer_AttackEventRemainsCaptured()
        {
            yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
            for (int i = 0; i < 144; i++) Step(1f / 30);
            Sim.Step();
            var attack = Sim.AttackEvents.Single();
            var damage = Sim.DamageEvents.Single(d => d.TargetEnemyId == attack.TargetEnemyId);
            var flyer = Sim.State.Enemies.Single(e => e.Id == attack.TargetEnemyId);
            Assert.That(flyer.Definition.Id.Value, Is.EqualTo("flyer"));
            Assert.That(flyer.Crack, Is.Not.Null);
            Assert.That(flyer.Health, Is.EqualTo(damage.HealthAfter));
            Assert.That(damage.AppliedHpLoss, Is.Positive);
            Assert.That(attack.TargetPosition, Is.EqualTo(Sim.Path.GetPosition(flyer.DistanceAlongPath)));
            Assert.That(attack.TargetPosition, Is.EqualTo(damage.TargetPosition));
            _battle.SendMessage("ProcessAttackEvents");
            Assert.That(Sim.AttackEvents, Is.Empty);
            var slot = Enumerable.Range(0, BasicProjectilePool.Capacity).Single(i => Pool.GetEvent(i).Tick == attack.Tick);
            Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
            Step(.24f);
            Assert.That(Sim.Path.GetPosition(flyer.DistanceAlongPath), Is.Not.EqualTo(attack.TargetPosition));
            Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
            Assert.That(flyer.Health, Is.EqualTo(damage.HealthAfter));
        }

        [UnityTest]
        public IEnumerator IsolatedFlyer_ImpactFollowsBody()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_STONE_FLYER");
            if (string.IsNullOrEmpty(output)) yield return Isolated(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Isolated(Path.Combine(output, aspect)));
        }

        private IEnumerator Isolated(string path)
        {
            yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
            yield return Shot(path, "solo", "flyer");
        }

        [UnityTest]
        public IEnumerator WingExtremes_SelectAndReceiveStoneAtBody()
        {
            foreach (var frame in new[] { 1, 2 })
            {
                yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
                for (int tick = 1; tick <= 145; tick++) Step(1f / 30);
                int slot = Enumerable.Range(0, BasicProjectilePool.Capacity).Single(i => Pool.GetEvent(i).Tick == 145);
                var id = Pool.GetEvent(slot).TargetEnemyId;
                var body = _battle.GetFlyingBody(id);
                var model = body.GetComponentInParent<EnemyModelView>();
                // Варьируем только фазу презентации к первому кадру контакта Stone.
                var phase = frame == 1 ? .375f : .875f;
                model.Advance(Mathf.Repeat(phase - (model.Clock + .24f) * 4.5f, 1f) / 4.5f);
                Step(.24f);
                Assert.That(body.sprite.name, Is.EqualTo("FlyerStride" + frame));
                var flash = FlashCenter(Pool.GetView(slot));
                Assert.That(Vector3.Distance(flash, body.bounds.center), Is.LessThan(.0001f));
                var bounds = body.sprite.bounds;
                var wing = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, .84f),
                    Mathf.Lerp(bounds.min.y, bounds.max.y, frame == 1 ? .82f : .33f));
                var screen = Camera.main.WorldToScreenPoint(body.transform.TransformPoint(wing));
                var inspector = _battle.GetComponent<EnemyInspectorController>();
                Assert.That(inspector.TrySelectAt(screen));
                Assert.That(inspector.SelectedEnemyId, Is.EqualTo(id));
                TestContext.WriteLine($"{body.sprite.name} tap={screen} flash={flash} body={body.bounds.center}");
                yield return CampaignMenuTestUi.Capture(Environment.GetEnvironmentVariable("VEILWARD_ER1"), "wing-" + frame);
            }
        }

        [UnityTest]
        public IEnumerator IsolatedFlyer_SpeedSwitches_FirstImpactFrameMatchesBody()
        {
            yield return Start(Content.MistTerracesContentId, 4, (4, 0, 1));
            for (int i = 0; i < 145; i++) Step(1f / 30);
            int slot = Enumerable.Range(0, BasicProjectilePool.Capacity).Single(i => Pool.GetEvent(i).Tick == 145);
            var view = Pool.GetView(slot);
            var body = _battle.GetFlyingBody(Pool.GetEvent(slot).TargetEnemyId);
            var previous = view.Source;
            // Первые два кадра ×1, следующие четыре ×2, затем ×1 до удара.
            for (int frame = 0; frame < 11; frame++)
            {
                if (frame == 2 || frame == 6) Assert.That(_battle.TryToggleBattleSpeed(), Is.True);
                int speed = frame >= 2 && frame < 6 ? 2 : 1;
                Assert.That(_battle.BattleSpeed, Is.EqualTo(speed));
                Step(1f / 60);
                var elapsed = (frame + 1 + Mathf.Clamp(frame - 1, 0, 4)) / 60f;
                Assert.That(view.Age, Is.EqualTo(elapsed).Within(.00001f));
                Assert.That(view.IsFlying, Is.EqualTo(elapsed < .24f));
                Assert.That(Vector3.Distance(previous, view.HeadPosition), Is.LessThan(.35f * speed));
                previous = view.HeadPosition;
            }
            Assert.That(Vector3.Distance(FlashCenter(view), body.bounds.center), Is.LessThan(.0001f));
            Step(1f / 30);
            Assert.That(view.HeadPosition, Is.EqualTo(previous));
            Assert.That(Vector3.Distance(previous, body.bounds.center), Is.GreaterThan(.01f));
        }

        [UnityTest]
        public IEnumerator LiveShot_PauseContinueEndAndRetry()
        {
            const string id = Content.BridgeTowerUpgradeContentId;
            yield return Start(id, 6, (-2, 1, 1));
            for (int i = 0; i < 250 && !Pool.GetView(0).IsFlying; i++) Step(1f / 30);
            var renderer = _battle.transform.Find("Stone Projectiles").GetComponent<MeshRenderer>();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(renderer.enabled, Is.True);
            var vertices = mesh.vertices;
            var shot = Pool.GetView(0);
            Assert.That(shot.IsFlying, Is.True);
            var point = shot.HeadPosition;
            var pause = _battle.GetComponent<BattlePauseController>();
            pause.Pause();
            Step(.2f);
            Assert.That(shot.HeadPosition, Is.EqualTo(point));
            Assert.That(pause.Resume(), Is.True);
            Step(.1f);
            Assert.That(shot.HeadPosition, Is.EqualTo(point));
            CollectionAssert.AreEqual(vertices, mesh.vertices);
            Step(.12f);
            CollectionAssert.AreNotEqual(vertices, mesh.vertices);
            Assert.That(shot.HeadPosition, Is.Not.EqualTo(point));

            var store = new WaveCheckpointStore(_profile);
            Assert.That(store.TryLoad(id, Sim.TryValidateCheckpoint, out var saved), Is.True, saved.Error);
            var old = _battle;
            BattleSessionContext.SetContinue(store, saved.Envelope);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            Assert.That(old == null, Is.True);
            Assert.That(mesh == null, Is.True);
            _battle = Object.FindFirstObjectByType<BattleSceneController>();
            AssertEmpty();
            Assert.That(Sim.State.Towers.Single().Definition.Id.Value, Is.EqualTo("stone"));
            Assert.That(_battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            _battle.enabled = false;
            for (var i = 0; i < 1300 && Sim.State.Phase == BattlePhase.Combat; i++)
            {
                Step(1f / 30);
                if (i % 80 == 0) yield return null;
            }
            Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.Defeat));
            Step(.22f);
            Step(.22f);
            AssertEmpty();
            old = _battle;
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
            for (int i = 0; i < BasicProjectilePool.Capacity; i++)
            {
                Assert.That(Pool.GetView(i).Kind, Is.EqualTo(BasicShotKind.None));
                Assert.That(Pool.GetEvent(i).Tick, Is.Zero);
                Assert.That(Pool.GetLevel(i), Is.Zero);
            }
            Assert.That(_battle.transform.Find("Stone Projectiles").GetComponent<Renderer>().enabled, Is.False);
            Assert.That(_battle.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name.StartsWith("Basic ") || r.name == "Stone Projectiles").Any(r => r.enabled), Is.False);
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
            foreach (var (x, y, level) in towers)
            {
                Assert.That(_battle.PlaceTower(new TowerDefinitionId("stone"), new GridCoordinate(x, y)).Success, Is.True, $"{id} {x} {y}");
                for (int i = 1; i < level; i++)
                    Assert.That(_battle.UpgradeTower(Sim.State.Towers.Last().Id).Success, Is.True);
            }
            yield return null;
            Assert.That(_battle.GetComponentsInChildren<InkStoneView>().Length, Is.EqualTo(towers.Length));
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
            yield return Start(Sanctuary, 4, (1, 0, 1));
            yield return Shot(path, "bend", "shade");
            yield return Start(Content.BridgeTowerUpgradeContentId, 6, (-2, 1, 3));
            yield return Shot(path, "boss", "rift-warden");
            yield return Start(Content.MistTerracesContentId, 4, (-2, 2, 1), (-4, 0, 1), (2, -2, 1), (4, 0, 1));
            yield return Shot(path, "flyer", "flyer");
            yield return Observatory();
            yield return Shot(path, "swarm", "swarm");
            yield return Observatory();
            yield return Shot(path, "armor", "armored-shade");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-1, 0, 1));
            yield return Shot(path, "terrace", "swarm");
            yield return Start(Content.ObservatoryCampaignSwarmContentId, 5, (-5, -1, 1), (-4, -3, 1), (-4, 0, 1));
            yield return Shot(path, "volley", "armored-shade");
            yield return Start(Sanctuary, 4, (-1, 0, 3), (-1, -1, 3));
            yield return Shot(path, "lethal", "shade");
            if (path != null && Environment.GetEnvironmentVariable("VEILWARD_STONE_VIDEO") == "1")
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
                    if (attack.Tick != Sim.State.Tick || Pool.GetView(slot).Kind != BasicShotKind.Stone) continue;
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
                    if (name == "bend") Assert.That(hit, Is.Not.EqualTo(attack.TargetPosition));
                    if (name == "volley")
                        Assert.That(Enumerable.Range(0, BasicProjectilePool.Capacity).Count(j => Pool.GetView(j).IsFlying), Is.GreaterThanOrEqualTo(2));
                    var view = Pool.GetView(slot);
                    Assert.That(view.LaunchTarget, Is.EqualTo(new Vector3(hit.X, .6f, hit.Y)));
                    Assert.That(view.FlightDuration, Is.EqualTo(.24f));
                    Assert.That(view.Source, Is.EqualTo(_battle.GetComponentsInChildren<FlameModelBinding>()
                        .Single(b => b.transform.name == "Tower " + attack.AttackerTowerId.Value).ShotSource.position));
                    var model = Body(attack, target, hit);
                    var contact = model.bounds.center;
                    yield return Capture(path, name + "-launch", slot, contact);
                    Step(.12f);
                    Assert.That(Vector3.Distance(view.HeadPosition,
                        (view.Source + view.Aim) / 2 + Vector3.up * .35f), Is.LessThan(.0001f));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-flight", slot, attack.WasLethal ? contact : model.bounds.center);
                    Step(.12f);
                    Assert.That(view.ImpactVisible, Is.True);
                    Assert.That(view.HeadPosition, Is.EqualTo(view.Target));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    var center = attack.WasLethal ? contact : model.bounds.center;
                    var flash = FlashCenter(view);
                    Assert.That(Vector2.Distance(Camera.main.WorldToScreenPoint(flash),
                        Camera.main.WorldToScreenPoint(center)), Is.LessThan(1f), name);
                    if (!attack.WasLethal)
                    {
                        Assert.That(Sim.State.Enemies.Any(e => e.Id == attack.TargetEnemyId), Is.True, name);
                        Assert.That(Vector3.Distance(center, contact), Is.GreaterThan(.01f), name);
                    }
                    if (name == "volley")
                    {
                        var salvo = Enumerable.Range(0, BasicProjectilePool.Capacity)
                            .Where(j => Pool.GetEvent(j).TargetEnemyId == attack.TargetEnemyId && Pool.GetEvent(j).Tick == attack.Tick)
                            .Select(Pool.GetView).ToArray();
                        Assert.That(salvo.Length, Is.GreaterThanOrEqualTo(2));
                        Assert.That(salvo.All(v => v.ImpactVisible && Vector3.Distance(v.HeadPosition, center) < .0001f), Is.True);
                    }
                    var impact = view.HeadPosition;
                    yield return Capture(path, name + "-impact", slot, center, flash);
                    Step(.08f);
                    Assert.That(view.HeadPosition, Is.EqualTo(impact));
                    Assert.That(Pool.GetEvent(slot), Is.EqualTo(attack));
                    yield return Capture(path, name + "-dust", slot, attack.WasLethal ? contact : model.bounds.center);
                    Step(.081f);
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

        private Vector3 FlashCenter(BasicStrikeView view)
        {
            var filter = _battle.transform.Find("Stone Projectiles").GetComponent<MeshFilter>();
            var vertices = filter.sharedMesh.vertices;
            var uv = filter.sharedMesh.uv;
            for (int i = 0; i < vertices.Length; i += 4)
            {
                if (uv[i] != new Vector2(2f / 3, 0)) continue;
                var center = filter.transform.TransformPoint((vertices[i] + vertices[i + 3]) / 2);
                if (Vector3.Distance(center, view.HeadPosition) < .0001f) return center;
            }
            throw new AssertionException("Не найден блик в точке удара Stone");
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
                for (int i = 0; i < 6; i++)
                    pool.Play(BasicShotKind.Stone, new AttackEvent(new TowerId(i+1), liveTarget,
                        new PathPosition(i-3,-2), 1, 10, false), i%3+1, new Vector3(i-3,1,0));
            }
            void Series()
            {
                Volley();
                for (int n = 0; n < 13; n++) pool.Advance(1f / 30);
            }
            pool.Clear();
            for (int i = 0; i < 10; i++) Series();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Series();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            timer.Stop();
            Assert.That(bytes, Is.Zero);
            var file = Path.Combine(path, "stats.csv");
            File.WriteAllText(file, "phase,sample,drawCalls,triangles,enabledRenderers,atlasBytes,gc600Shots,us600Shots\n");
            var atlas = Resources.FindObjectsOfTypeAll<Texture2D>().SingleOrDefault(t => t.name == "StoneProjectile");
            long memory = atlas == null ? 0 : Profiler.GetRuntimeMemorySizeLong(atlas);
            foreach (var phase in new[] { "idle", "flight", "impact", "clear" })
            {
                if (phase == "flight") Volley();
                if (phase == "clear") pool.Clear();
                else pool.Advance(.12f);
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
            Place("stone", -4, 0);
            Place("stone", -2, -3);
            Place("stone", 0, -1);
            Place("stone", 1, 0);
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
            File.WriteAllText(trace, "frame,tick,speed,hp,gold,enemies,stoneFlights,stoneImpacts\n");
            _battle.enabled = true;
            for (var frame = 0; frame < 480 / speed; frame++)
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"{frame:D4}.jpg"), screen.EncodeToJPG(97));
                Object.Destroy(screen);
                int flights = 0, impacts = 0;
                for (int slot = 0; slot < BasicProjectilePool.Capacity; slot++)
                {
                    if (Pool.GetView(slot).IsFlying) flights++;
                    if (Pool.GetView(slot).ImpactVisible) impacts++;
                }
                File.AppendAllText(trace, $"{frame},{Sim.State.Tick},{_battle.BattleSpeed},{Sim.State.BaseHealth},{Sim.State.Gold},{Sim.State.Enemies.Count},{flights},{impacts}\n");
                Assert.That(_battle.BattleSpeed, Is.EqualTo(speed));
                Assert.That(Sim.State.Phase, Is.EqualTo(BattlePhase.Combat));
            }
            Assert.That(Sim.State.Tick - tick, Is.InRange(239L, 241L));
        }
    }
}
#endif
