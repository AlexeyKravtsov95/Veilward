using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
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
    public sealed class EnemyGroundingPlayModeTests
    {
        private const float Step = 1f / SimulationTiming.TicksPerSecond;
        private string _profile;
        private UiLanguage _language;

        [SetUp]
        public void Setup()
        {
            _profile = Path.Combine(Path.GetTempPath(), "veilward-ground-" + Guid.NewGuid());
            _language = UiStrings.Language;
            UiStrings.SetLanguage(UiLanguage.Russian);
            Assert.That(new TutorialProgressStore(_profile).TryWrite(TutorialProgress.Skipped), Is.True);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_language);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (Directory.Exists(_profile)) Directory.Delete(_profile, true);
        }

        [UnityTest]
        public IEnumerator CampaignRoads()
        {
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_GROUNDING");
            if (!string.IsNullOrEmpty(output))
            {
                yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Run(Path.Combine(output, aspect)));
                yield break;
            }
#endif
            yield return Run(null);
        }

        [UnityTest]
        public IEnumerator LethalSealOnBend_KeepsCapturedHitAndProjectsSparkAndDeathTogether()
        {
            yield return Wave(Content.SanctuaryTowerUpgradeContentId, 1, null, (167, "bend"));
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var sim = battle.Simulation;
            var target = sim.State.Enemies[0];
            var captured = sim.Path.GetPosition(target.DistanceAlongPath);
            var expected = EnemyRoad.Project(sim.Path, captured);
            Assert.That(expected, Is.Not.EqualTo(captured));
            var cast = new CastAbilityCommand(AbilityDefinitionId.RiftSeal, captured, 0,
                sim.State.Tick, sim.AbilityState.NextCastSequence);
            Assert.That(battle.DispatchAbility(battle.GetComponent<AbilityController>(), cast).Succeeded, Is.True);
            var effect = battle.GetComponentsInChildren<AbilityEffectView>().Single(e => e.Hit?.TargetEnemyId == target.Id);
            Assert.That(effect.CapturedPosition, Is.EqualTo(captured));
            Assert.That(effect.Hit.Value.WasLethal, Is.True);
            var contact = new Vector3(expected.X, EnemyRoad.SurfaceY, expected.Y);
            Assert.That(battle.GetComponentsInChildren<EnemyModelView>().Any(m =>
                m.Pose == "Death" && Vector3.Distance(m.Model.position, contact) < .0001f), Is.True);
            effect.Advance(AbilityEffectView.HitDelay);
            var spark = effect.GetComponentInChildren<LineRenderer>().GetPosition(2);
            Assert.That(spark.x, Is.EqualTo(expected.X).Within(.0001f));
            Assert.That(spark.z, Is.EqualTo(expected.Y).Within(.0001f));
        }

        private IEnumerator Run(string output)
        {
            yield return Wave(Content.SanctuaryTowerUpgradeContentId, 1, output,
                (10, "portal"), (21, "exit"), (167, "bend"), (196, "turn"), (270, "return"), (312, "straight"));
            yield return Wave(Content.BridgeTowerUpgradeContentId, 1, output, (283, "bridge"));
            yield return Wave(Content.ObservatoryCampaignSwarmContentId, 5, output,
                (126, "swarm"), (170, "armor"), (238, "observatory"));
            yield return Wave(Content.WindGardenContentId, 1, output, (538, "windmill"), (570, "heart"));
            yield return Wave(Content.BridgeTowerUpgradeContentId, 6, output, (540, "boss"));
            yield return Wave(Content.MistTerracesContentId, 3, output, (102, "flyer"));
            yield return Wave(Content.MoonlitRuinsContentId, 1, output, (98, "ruins"));
            yield return Wave(Content.StormPassContentId, 1, output, (98, "pass"));
            yield return Wave(Content.SunkenArchiveContentId, 1, output, (98, "archive"));
            yield return Wave(Content.CrimsonGateContentId, 1, output, (98, "gate"));
            yield return Wave(Content.LastSealContentId, 1, output, (98, "seal"));
        }

        private IEnumerator Wave(string id, int wave, string output, params (int tick, string name)[] shots)
        {
            BattleSessionContext.SetNewGame(new WaveCheckpointStore(_profile), id);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            pause.OnApplicationFocus(true);
            if (pause.CanResume) pause.Resume();
            var sim = battle.Simulation;
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                sim.State.ElementProgression.PendingChoiceId, "flame")).Success, Is.True);
            if (wave > 1)
            {
                var cp = sim.ExportCheckpoint();
                cp.waveIndex = wave - 1;
                if (wave > 3)
                {
                    cp.elementProgression = new ElementProgressionCheckpoint
                    {
                        rulesId = "wave-unlocks-v1", startResonanceId = "flame",
                        unlockedElementIds = new[] { "flame", "stone" }, choicesEarned = 1, choicesSpent = 1,
                        spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "stone" } },
                        pendingChoiceId = "none"
                    };
                    cp.gold = 450;
                }
                battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(new WaveCheckpointEnvelope
                    { schemaVersion = WaveCheckpointStore.CurrentSchemaVersion, scenarioContentId = id, state = cp });
            }
            battle.OpeningFoxBanner.Dismiss();
            if (id == Content.ObservatoryCampaignSwarmContentId)
            {
                foreach (var (tower, x, y) in new[] { ("flame", -1, 0), ("stone", 1, 0), ("stone", 3, 2), ("flame", 3, 4) })
                    Assert.That(battle.PlaceTower(new TowerDefinitionId(tower), new GridCoordinate(x, y)).Success, Is.True);
                yield return null; // LateUpdate создаёт модели построенных башен.
                Assert.That(battle.GetComponentsInChildren<FlameModelBinding>().Count(b => b.Level > 0), Is.EqualTo(4));
            }
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started), id);
            battle.enabled = false;
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
            var shot = 0;
            for (int tick = 1; shot < shots.Length; tick++)
            {
                battle.AdvanceFrame(Step);
                if (tick == shots[shot].tick)
                {
                    string name = shots[shot++].name;
                    Assert.That(sim.State.Tick, Is.EqualTo(tick), name);
                    Assert.That(sim.State.Enemies, Is.Not.Empty, name);
                    if (name == "armor")
                    {
                        Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == "armored-shade"), Is.True);
                        Assert.That(sim.State.Enemies.Count(e => e.Definition.Id.Value == "swarm"), Is.GreaterThan(5));
                    }
                    if (name == "boss" || name == "flyer")
                        Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == (name == "boss" ? "rift-warden" : "flyer")), Is.True);
                    AssertAnchors(battle);
                    if (output != null)
                    {
                        yield return CampaignMenuTestUi.Capture(output, name);
                        RecordProjection(battle, Path.Combine(output, name + ".csv"));
                    }
                }
                if (output != null && id == Content.SanctuaryTowerUpgradeContentId && tick % 2 == 0 &&
                    Environment.GetEnvironmentVariable("VEILWARD_GROUND_CLIP") == "1")
                    yield return CampaignMenuTestUi.Capture(Path.Combine(output, "clip"), $"frame-{tick / 2:000}");
            }
        }

        private static void AssertAnchors(BattleSceneController battle)
        {
            var sim = battle.Simulation;
            var models = battle.GetComponentsInChildren<EnemyModelView>().Where(m => !m.IsTail).ToList();
            Assert.That(models.Count, Is.EqualTo(sim.State.Enemies.Count));
            foreach (var enemy in sim.State.Enemies)
            {
                var point = sim.Path.GetPosition(enemy.DistanceAlongPath);
                if (enemy.Definition.Id.Value == BattleScenarioConfig.FlyerId)
                {
                    var body = battle.GetFlyingBody(enemy.Id);
                    var flyer = body.GetComponentInParent<EnemyModelView>();
                    Assert.That(models.Remove(flyer), Is.True);
                    var expected = new Vector3(point.X, .35f, point.Y);
                    Assert.That(Vector3.Distance(body.transform.parent.position, expected), Is.LessThan(.0001f));
                    var swing = Mathf.Sin(2 * Mathf.PI * Mathf.Repeat(flyer.Clock * 4.5f, 1));
                    Assert.That(body.transform.localPosition.y, Is.EqualTo(.09f * swing).Within(.0001f));
                    continue;
                }

                var axis = EnemyRoad.Project(sim.Path, point);
                var contact = new Vector3(axis.X, EnemyRoad.SurfaceY, axis.Y);
                var model = models.FirstOrDefault(m => Vector3.Distance(m.Model.position, contact) < .0001f);
                Assert.That(model, Is.Not.Null, $"{enemy.Definition.Id.Value} at {contact}");
                models.Remove(model);
                var root = model.transform.parent;
                Assert.That(Vector3.Distance(root.position, new Vector3(axis.X, .6f, axis.Y)), Is.LessThan(.0001f));
                Assert.That(root.GetComponent<EnemyHealthBarView>().NormalizedHealth,
                    Is.EqualTo((float)enemy.Health / enemy.Definition.MaxHealth).Within(.0001f));
            }
        }

        private static void RecordProjection(BattleSceneController battle, string file)
        {
            var camera = Camera.main;
            var sim = battle.Simulation;
            var rows = new List<string> { "kind,x,y" };
            void Add(string kind, Vector3 world)
            {
                var point = camera.WorldToScreenPoint(world);
                rows.Add(FormattableString.Invariant($"{kind},{point.x:F3},{Screen.height - point.y:F3}"));
            }
            var route = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)
                .Single(f => f.sharedMesh != null && f.sharedMesh.name.EndsWith("Route", StringComparison.Ordinal));
            var vertices = route.sharedMesh.vertices;
            for (var i = 2; i < vertices.Length; i += 5) Add("road", route.transform.TransformPoint(vertices[i]));
            foreach (var point in sim.Path.Points) Add("path", new Vector3(point.X, -.053f, point.Y));
            foreach (var model in battle.GetComponentsInChildren<EnemyModelView>().Where(m => !m.IsTail))
            {
                var pose = model.Model.Find("Paper pose");
                var image = pose.GetComponent<SpriteRenderer>().sprite;
                Add(image.name, pose.position);
                Add("up", pose.TransformPoint(Vector3.up / image.pixelsPerUnit));
            }
            File.WriteAllLines(file, rows);
            TestContext.WriteLine($"{file} tick {sim.State.Tick} HP {sim.State.BaseHealth} gold {sim.State.Gold} " +
                string.Join(" ", sim.State.Enemies.Select(e => $"{e.Id.Value}/{e.Definition.Id.Value}/{e.DistanceAlongPath:F4}/{e.Health}")));
        }
    }
}
