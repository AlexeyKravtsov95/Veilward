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

namespace Veilward.Tests.PlayMode
{
    public sealed class BridgeFlyerComparisonTests
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private WaveCheckpointStore _campaign;
        private float _previousTimeScale;
        private UiLanguage _previousLanguage;
        private bool _hadLanguagePreference;
        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();

        [SetUp]
        public void SetUp()
        {
            BattleSessionContext.Clear();
            _previousTimeScale = Time.timeScale;
            _previousLanguage = UiStrings.Language;
            _hadLanguagePreference = PlayerPrefs.HasKey(UiStrings.LanguagePreferenceKey);
            Time.timeScale = 0f;
            UiStrings.SetLanguage(UiLanguage.English);
            _campaign = new WaveCheckpointStore(Path.Combine(Path.GetTempPath(), "veilward-flyer-" + Guid.NewGuid()));
            MainMenuController.CheckpointStoreFactory = () => _campaign;
        }

        [TearDown]
        public void TearDown()
        {
            BridgeFlyerPlaytest.Consume();
            BattleSessionContext.Clear();
            MainMenuController.CheckpointStoreFactory = null;
            Time.timeScale = _previousTimeScale;
            UiStrings.SetLanguage(_previousLanguage);
            if (!_hadLanguagePreference)
            {
                PlayerPrefs.DeleteKey(UiStrings.LanguagePreferenceKey);
                PlayerPrefs.Save();
            }
            if (Directory.Exists(_campaign.RootDirectory)) Directory.Delete(_campaign.RootDirectory, true);
        }

        [UnityTest]
        public IEnumerator FlyerComparison_RecordsMatchedWaveAndLeavesCampaignUntouched()
        {
            var progress = new CampaignProgressStore(_campaign.RootDirectory);
            Assert.That(progress.TryUnlockBridge(), Is.True);
            Assert.That(progress.TryUnlockObservatory(), Is.True);
            Assert.That(progress.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 2), Is.True);
            BattleSessionContext.SetNewGame(_campaign, WaveCheckpointCompatibility.BridgeTowerUpgradeContentId);
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            Assert.That(File.Exists(_campaign.PrimaryPath), Is.True);
            Assert.That(Battle.GetComponent<BattleCheckpointController>().SaveCurrentState(), Is.True);
            Assert.That(File.Exists(_campaign.BackupPath), Is.True);
            var files = Directory.GetFiles(_campaign.RootDirectory, "*", SearchOption.AllDirectories)
                .ToDictionary(path => path, File.ReadAllBytes);

            var boards = new Dictionary<bool, TowerCheckpoint[]>();
            foreach (var run in new[]
            {
                (name: "original-heavy", ticks: 598L, shade: 2, flyer: 0, armored: 0),
                (name: "flyer-v1-heavy", ticks: 461L, shade: 0, flyer: 1, armored: 0),
                (name: "original-mixed", ticks: 636L, shade: 2, flyer: 0, armored: 1),
                (name: "flyer-v1-mixed", ticks: 581L, shade: 0, flyer: 0, armored: 0)
            })
            {
                var name = run.name;
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return null;
                var preset = BridgeFlyerPlaytest.Parse(name);
                Object.FindFirstObjectByType<MainMenuController>().OpenBridgeFlyerComparison(preset);
                yield return null;
                yield return null;

                var battle = Battle;
                var sim = battle.Simulation;
                Assert.That(battle.SpawnPortal.transform.parent.name, Does.StartWith("P_Environment_BridgeBetweenIslands"));
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Preparation));
                Assert.That(sim.State.WaveIndex, Is.EqualTo(3));
                Assert.That(sim.State.Tick, Is.Zero);
                Assert.That(sim.State.BaseHealth, Is.EqualTo(12));
                Assert.That(sim.State.Gold, Is.EqualTo(50));
                Assert.That(sim.State.Towers.Sum(t => t.InvestedGold), Is.EqualTo(preset.IsMixed ? 260 : 270));
                Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                var towers = sim.ExportCheckpoint().towers;
                if (boards.TryGetValue(preset.IsMixed, out var previous))
                    Assert.That(Layout(towers), Is.EqualTo(Layout(previous)));
                else
                    boards.Add(preset.IsMixed, towers);

                var banner = battle.OpeningFoxBanner;
                Assert.That(banner.IsVisible, Is.EqualTo(preset.HasFlyers));
                if (preset.HasFlyers)
                {
                    Assert.That(banner.Message, Does.StartWith("Flyers"));
                    UiStrings.SetLanguage(UiLanguage.Russian);
                    banner.Refresh();
                    Assert.That(banner.Message, Does.StartWith("Летуны"));
                    if (preset.IsMixed) yield return Capture(name + "-preparation-ru");
                    UiStrings.SetLanguage(UiLanguage.English);
                }

                var leaks = new List<EnemyDefinition>();
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.RejectedInvalidPhase));
                battle.FreezePresentationClock();
                for (var step = 0; step < 1500 && sim.State.Phase == BattlePhase.Combat; step++)
                {
                    var before = sim.State.Enemies.ToArray();
                    battle.AdvanceFrame(StepSeconds);
                    // Утечка удаляет живого врага; убитый исчезает после обнуления ОЗ.
                    leaks.AddRange(before.Where(e => e.IsAlive && !sim.State.Enemies.Contains(e)).Select(e => e.Definition));

                    // LateUpdate синхронизирует виды и HUD прежде, чем снимем кадр.
                    var tick = sim.State.Tick;
                    if (tick <= 175) yield return null;
                    if (tick == 57)
                    {
                        Assert.That(banner.IsVisible, Is.False);
                        yield return Capture(name + "-gate");
                    }
                    if (tick == 155)
                    {
                        if (preset.HasFlyers)
                        {
                            Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == BattleScenarioConfig.FlyerId &&
                                e.DistanceAlongPath is > 5f and < 10f), Is.True);
                            Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == BattleScenarioConfig.ArmoredShadeId &&
                                e.DistanceAlongPath is > 4f and < 10f), Is.True);
                        }
                        yield return Capture(name + "-bridge");
                        if (preset.HasFlyers)
                            yield return CheckInspector(battle, preset.IsMixed);
                    }
                    if (preset.IsMixed && preset.HasFlyers && tick is >= 145 and <= 175 && tick % 2 == 1)
                        yield return Capture($"motion-{tick:D3}");
                }

                var counts = (shade: leaks.Count(e => e.Id.Value == "shade"),
                    flyer: leaks.Count(e => e.Id.Value == BattleScenarioConfig.FlyerId),
                    armored: leaks.Count(e => e.Id.Value == BattleScenarioConfig.ArmoredShadeId));
                var loss = 12 - sim.State.BaseHealth;
                TestContext.WriteLine($"BRIDGE-FLYER-01 {name} ticks={sim.State.Tick} kills={sim.State.Kills} " +
                    $"shade={counts.shade} flyer={counts.flyer} armored={counts.armored} loss={loss} " +
                    $"heart={sim.State.BaseHealth} gold={sim.State.Gold}");
                Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                Assert.That((sim.State.Tick, counts.shade, counts.flyer, counts.armored),
                    Is.EqualTo((run.ticks, run.shade, run.flyer, run.armored)), name);
                Assert.That(sim.State.Kills + leaks.Count, Is.EqualTo(7));
                Assert.That(loss, Is.EqualTo(leaks.Sum(e => e.LeakDamage)));
                Assert.That(sim.State.Gold, Is.EqualTo(50 + sim.State.Kills * 9 + 52));
                Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
                Assert.That(battle.BattleSpeed, Is.EqualTo(1));
                Assert.That(battle.BridgeTrialComplete, Is.True);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.RejectedInvalidPhase));
                if (preset.IsMixed && preset.HasFlyers) Assert.That(leaks, Is.Empty);

                if (preset.IsMixed && preset.HasFlyers)
                {
                    battle.RetryBattle();
                    yield return null;
                    yield return null;
                    Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
                    Assert.That(Layout(Battle.Simulation.ExportCheckpoint().towers), Is.EqualTo(Layout(towers)));
                    Battle.ReturnToMenu();
                    yield return null;
                    yield return null;
                    Assert.That(Object.FindFirstObjectByType<MainMenuController>().ContinueButton.interactable, Is.True);
                }
            }

            Assert.That(boards[true].Select(t => (t.x, t.y)), Is.EqualTo(boards[false].Select(t => (t.x, t.y))));
            Assert.That(Directory.GetFiles(_campaign.RootDirectory, "*", SearchOption.AllDirectories),
                Is.EquivalentTo(files.Keys));
            foreach (var file in files)
                Assert.That(File.ReadAllBytes(file.Key), Is.EqualTo(file.Value), file.Key);
            Assert.That(progress.GetBestStars(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), Is.EqualTo(2));
        }

        private static IEnumerable<(int, string, int, int, int, int, long)> Layout(TowerCheckpoint[] towers) =>
            towers.Select(t => (t.towerId, t.towerTypeId, t.x, t.y, t.level, t.investedGold, t.nextAttackTick));

        private static IEnumerator CheckInspector(BattleSceneController battle, bool capture)
        {
            var sim = battle.Simulation;
            var flyer = sim.State.Enemies.First(e => e.Definition.Id.Value == BattleScenarioConfig.FlyerId &&
                e.DistanceAlongPath is > 5f and < 10f);
            Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == BattleScenarioConfig.ArmoredShadeId), Is.True);
            var prefab = battle.SelectEnemyPrefab(flyer.Definition.Id);
            Assert.That(prefab.name, Is.EqualTo("Flyer"));
            Assert.That(prefab.GetComponentInChildren<InkEnemyView>(), Is.Not.Null);
            var inspector = battle.GetComponent<EnemyInspectorController>();
            var body = battle.GetFlyingBody(flyer.Id);
            Assert.That(body, Is.Not.Null);
            var bounds = body.sprite.bounds;
            // Точка на правом крыле в исходном рисунке каждой фазы взмаха.
            var wingY = body.sprite.name switch
            {
                "FlyerStride0" => .59f,
                "FlyerStride1" => .82f,
                "FlyerStride2" => .33f,
                _ => throw new InvalidOperationException("Unexpected Flyer stride sprite.")
            };
            var wing = new Vector3(Mathf.Lerp(bounds.min.x, bounds.max.x, .84f),
                Mathf.Lerp(bounds.min.y, bounds.max.y, wingY), 0);
            var camera = Camera.main;
            var screen = camera.WorldToScreenPoint(body.transform.TransformPoint(wing));
            var path = sim.Path.GetPosition(flyer.DistanceAlongPath);
            var groundAnchor = camera.WorldToScreenPoint(new Vector3(path.X, .6f, path.Y));
            var groundDistance = Vector2.Distance(screen, groundAnchor);
            TestContext.WriteLine($"Flyer wing is {groundDistance:F1}px from the ground anchor.");
            if (camera.pixelWidth >= 1600 && camera.pixelHeight >= 900)
                Assert.That(groundDistance, Is.GreaterThan(32f));
            Assert.That(inspector.TrySelectAt(screen), Is.True);
            Assert.That(inspector.SelectedEnemyId, Is.EqualTo(flyer.Id));
            Assert.That(inspector.Details, Does.StartWith("FLYER"));
            UiStrings.SetLanguage(UiLanguage.Russian);
            inspector.Refresh();
            Assert.That(inspector.Details, Does.StartWith("ЛЕТУН"));
            if (capture) yield return Capture("flyer-v1-mixed-inspector-ru");
            inspector.Close();
            UiStrings.SetLanguage(UiLanguage.English);
        }

        private static IEnumerator Capture(string name)
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_FLYER_CAPTURE_DIR");
            if (string.IsNullOrEmpty(output)) yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
