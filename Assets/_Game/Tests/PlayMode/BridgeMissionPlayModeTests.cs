using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Veilward.Tests.Shared;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed class BridgeMissionPlayModeTests : HistoricalCampaignFixture
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private const string Evidence = "Docs/review/BRIDGE";
        private const string CampaignEvidence = "Docs/review/CAMP-01";
        private WaveCheckpointStore _store;
        private float _previousTimeScale;
        private UiLanguage _previousLanguage;
        private bool _preserveProfile;
        private string CampaignPath => Path.Combine(_store.RootDirectory, "campaign-progress-v1");
        private CampaignProgressStore Campaign => new CampaignProgressStore(_store.RootDirectory);

        [SetUp]
        public void SetUp()
        {
            BattleSessionContext.Clear();
            _previousLanguage = UiStrings.Language;
            _previousTimeScale = Time.timeScale;
            // Тики подаёт тест. LateUpdate и рендер продолжают работать, включая виды башен.
            Time.timeScale = 0f;
            _preserveProfile = false;
            _store = new WaveCheckpointStore(Path.Combine(Path.GetTempPath(), "veilward-bridge-" + Guid.NewGuid()));
            MainMenuController.CheckpointStoreFactory = () => _store;
        }

        [TearDown]
        public void TearDown()
        {
            BattleSessionContext.Clear();
            UiStrings.SetLanguage(_previousLanguage);
            Time.timeScale = _previousTimeScale;
            MainMenuController.CheckpointStoreFactory = null;
            if (!_preserveProfile && Directory.Exists(_store.RootDirectory)) Directory.Delete(_store.RootDirectory, true);
        }

        [UnityTest]
        public IEnumerator FlameStart_WinsWithSteamAndASecondLineOfFlame()
        {
            yield return StartMission(bridge: true);
            yield return PlayBridgeWithFlame();
            yield return RetryAndCheck(bridge: true);
        }

        [UnityTest]
        public IEnumerator GaleStart_WinsWithStoneOnBothIslands()
        {
            UseObservatoryRestartProfile();
            yield return StartMission(bridge: true);
            yield return PlayBridgeWithGale();
            yield return CaptureObservatoryCampaign("bridge-next-mission");
            yield return OpenNextMission();
            AssertFreshObservatory();
        }

        [UnityTest]
        public IEnumerator Campaign_NewGameToObservatoryVictory()
        {
            UseSwarmCampaignRestartProfile("VEILWARD_SWARM_CAMPAIGN_RESTART_ROOT");
            Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryContentId, 1), Is.True);
            Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 2), Is.True);
            if (Environment.GetEnvironmentVariable("VEILWARD_CAMP02_CAPTURE_LANGUAGE") == "ru")
                UiStrings.SetLanguage(UiLanguage.Russian);
            var output = Environment.GetEnvironmentVariable("VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.False);
            Assert.That(menu.ContinueButton.interactable, Is.False);
            yield return CaptureGameView(output, "01-main-menu");

            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId));
            PlaySanctuaryToVictory();
            yield return null;
            AssertResult(UiStrings.Get("battle.victory"));
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.False);
            RecordCampaignVictory("Sanctuary", 20, 3);
            yield return CaptureGameView(output, "02-sanctuary-victory");
            yield return OpenNextMission();
            AssertFreshBridge();

            yield return PlayBridgeWithGale();
            RecordCampaignVictory("Bridge", 7, 2);
            yield return CaptureGameView(output, "03-bridge-victory");
            yield return CaptureRatedUi("victory", () => AssertVictoryStars(2));
            yield return OpenNextMission();
            AssertFreshObservatory();
            TestContext.WriteLine($"SWARM-03 Bridge next mission id={Envelope.scenarioContentId}");

            yield return ObservatoryMissionPlayModeTests.PlayTerraceFromPreparation(_store);
            AssertResult(UiStrings.Get("battle.victory"));
            Assert.That(Envelope.state.phase, Is.EqualTo(BattlePhase.Victory));
            RecordCampaignVictory("Observatory", 14, 3);
            AssertObservatoryLegacyRecords();
            yield return CaptureGameView(output, "04-observatory-victory");

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(1).Button.interactable && CampaignMenuTestUi.View.Node(2).Button.interactable, Is.True);
            Assert.That(menu.ContinueButton.interactable, Is.False);
            AssertCampaignCards(menu);
            yield return CaptureGameView(output, "05-campaign-complete-menu");
            yield return CaptureRatedUi("campaign", () => AssertCampaignCards(menu));
        }

        [UnityTest]
        public IEnumerator ElevenHeartSanctuaryVictory_BridgeStartsFreshAndContinueRestoresDamage()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_MISSION_HEALTH_CAPTURE_DIR");
            yield return StartMission(bridge: false);
            PlaySanctuaryToVictory(battle =>
            {
                // Воспроизводим 11 ОЗ через валидный слот подготовки. Финальная волна играется штатно.
                var preparation = Envelope;
                preparation.state = battle.Simulation.ExportCheckpoint();
                preparation.state.baseHealth = 11;
                battle.GetComponent<BattleCheckpointController>().RestoreCheckpoint(preparation);
                if (!string.IsNullOrEmpty(output))
                {
                    Directory.CreateDirectory(output);
                    File.WriteAllText(Path.Combine(output, "sanctuary-w8-preparation.json"),
                        WaveCheckpointJson.Serialize(preparation));
                }
            });
            yield return null;
            Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            AssertResult(UiStrings.Get("battle.victory"));
            AssertHeart(BattlePhase.Victory, 7, 11);
            yield return CaptureGameView(output, "06-sanctuary-victory-11");

            yield return OpenNextMission();
            AssertFreshBridge();
            AssertHeart(BattlePhase.Preparation, 0, 12);
            yield return BridgeFirstWave();
            yield return CaptureGameView(output, "07-bridge-next-mission-12");

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            AssertFreshBridge();
            AssertHeart(BattlePhase.Preparation, 0, 12);
            yield return BridgeFirstWave();
            yield return CaptureGameView(output, "08-bridge-map-12");
            yield return null;
            FinishCombat(Battle);
            yield return null;
            yield return null;
            var damagedHealth = Battle.Simulation.State.BaseHealth;
            Assert.That(damagedHealth, Is.InRange(1, 11));
            AssertHeart(BattlePhase.WaveComplete, 0, damagedHealth);
            var saved = File.ReadAllBytes(_store.PrimaryPath);
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            AssertHeart(BattlePhase.WaveComplete, 0, damagedHealth);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(saved));
            yield return CaptureGameView(output, "09-bridge-continue-damage");
            TestContext.WriteLine($"Sanctuary Victory 11; Bridge W1 Next Mission 12, Map 12; Continue {damagedHealth}.");
        }

        private IEnumerator BridgeFirstWave()
        {
            Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            Choose(Battle, "flame");
            Find<Button>("Start Wave Button").onClick.Invoke();
            yield return null;
            AssertHeart(BattlePhase.Combat, 0, 12);
        }

        private void AssertHeart(BattlePhase phase, int waveIndex, int health)
        {
            var state = Battle.Simulation.State;
            Assert.That(state.Phase, Is.EqualTo(phase));
            Assert.That(state.WaveIndex, Is.EqualTo(waveIndex));
            Assert.That(state.BaseHealth, Is.EqualTo(health));
            Assert.That(Find<Text>("Heart Value").text, Is.EqualTo(health.ToString()));
            Assert.That(Envelope.state.baseHealth, Is.EqualTo(health));
        }

        [UnityTest]
        public IEnumerator WindGarden_CleanCampaignUnlocksFourthMissionFromObservatoryVictory()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.That(CampaignMenuTestUi.View.Node(3).IsLocked, Is.True);
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            PlaySanctuaryToVictory();
            yield return null;
            yield return OpenNextMission();
            yield return PlayBridgeWithGale();
            yield return OpenNextMission();
            AssertFreshObservatory();
            Assert.That(Campaign.HasReleasedVictory(WaveCheckpointCompatibility.ObservatoryContentId), Is.False);
            yield return ObservatoryMissionPlayModeTests.PlayTerraceFromPreparation(_store);
            Assert.That(Campaign.GetBestStars(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), Is.EqualTo(3));
            yield return OpenNextMission();
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.WindGardenContentId));
            Assert.That(Envelope.state.waveIndex, Is.Zero);
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
        }

        [UnityTest]
        public IEnumerator CampaignSwarm_BootstrapReadsVictoryRecordFromDisk()
        {
            UseSwarmCampaignRestartProfile("VEILWARD_SWARM_CAMPAIGN_REOPEN_ROOT");
            if (!_preserveProfile)
            {
                Assert.That(Campaign.TryUnlockObservatory(), Is.True);
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 2), Is.True);
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryContentId, 1), Is.True);
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 2), Is.True);
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 3), Is.True);
            }
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertBridgeAndObservatoryAvailable(menu);
            AssertCampaignCards(menu);
            AssertObservatoryLegacyRecords();
            Assert.That(menu.ContinueButton.interactable, Is.False);
            const string id = WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId;
            TestContext.WriteLine($"SWARM-03 Bootstrap record={id} stars={Campaign.GetBestStars(id)}");
            yield return CaptureGameView(Environment.GetEnvironmentVariable("VEILWARD_FULL_CAMPAIGN_CAPTURE_DIR"),
                "06-restarted-campaign-menu");
        }

        private void AssertObservatoryLegacyRecords()
        {
            Assert.That(Campaign.GetBestStars(WaveCheckpointCompatibility.ObservatoryContentId), Is.EqualTo(1));
            Assert.That(Campaign.GetBestStars(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId), Is.EqualTo(2));
        }

        private void UseSwarmCampaignRestartProfile(string variable)
        {
            var root = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrEmpty(root)) return;
            _store = new WaveCheckpointStore(root);
            _preserveProfile = true;
        }

        private static void AssertCampaignCards(MainMenuController menu)
        {
            AssertMissionBest(CampaignMenuTestUi.View.Node(0), "mission.sanctuary", 3);
            AssertMissionBest(CampaignMenuTestUi.View.Node(1), "mission.bridge", 2);
            AssertMissionBest(CampaignMenuTestUi.View.Node(2), "mission.observatory", 3);
        }

        private void RecordCampaignVictory(string mission, int expectedHealth, int expectedStars)
        {
            var state = Battle.Simulation.State;
            Assert.That(state.BaseHealth, Is.EqualTo(expectedHealth));
            AssertVictoryStars(expectedStars);
            Assert.That(Campaign.GetBestStars(Envelope.scenarioContentId), Is.EqualTo(expectedStars));
            TestContext.WriteLine($"CAMPAIGN {mission} {state.Phase} id={Envelope.scenarioContentId} waves={state.WaveCount} " +
                $"heart={state.BaseHealth} stars={expectedStars} gold={state.Gold} kills={state.Kills}");
        }

        private static void AssertVictoryStars(int stars)
        {
            Assert.That(Battle.Simulation.VictoryStars, Is.EqualTo(stars));
            var details = Find<Text>("Result Details");
            Assert.That(details.text, Does.Contain(UiStrings.Format("result.rating", stars))
                .And.Contain(UiStrings.Get("result.rating.rules")));
            Assert.That(details.preferredHeight, Is.LessThanOrEqualTo(details.rectTransform.rect.height));
        }

        private static void AssertMissionBest(CampaignMapNode node, string missionKey, int stars)
        {
            Assert.That(node.Title, Is.EqualTo(UiStrings.Get(missionKey)));
            Assert.That(node.BestStars, Is.EqualTo(stars));
        }

        private static IEnumerator OpenNextMission()
        {
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.True);
            NextMissionButton.onClick.Invoke();
            yield return null;
            yield return null;
        }

        private IEnumerator PlayBridgeWithGale() =>
            PlayBridge(new[]
            {
                (1, "gale", 2, 1), (1, "gale", 4, 1), (2, "gale", 3, -1), (3, "gale", 5, 1),
                (4, "stone", -2, -1), (5, "stone", 4, 3)
            }, "gale", "stone", new[] { 12, 12, 12, 10, 7, 7 }, new[] { 7, 3 });

        private IEnumerator PlayBridgeWithFlame() =>
            PlayBridge(new[]
            {
                (1, "flame", 2, 1), (1, "flame", 4, 1), (2, "flame", 3, -1), (3, "flame", 5, 1),
                (4, "steam", -2, -1), (4, "tide", 5, 3), (5, "flame", -4, -1)
            }, "flame", "tide", new[] { 12, 11, 9, 9, 5, 5 }, new[] { 3, 1 });

        private IEnumerator PlayBridge((int Wave, string Type, int X, int Y)[] placements, string start, string after3,
            int[] expectedHeart, int[] controlHeart)
        {
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId));
            var battle = Battle;
            var simulation = battle.Simulation;
            Assert.That(simulation.Path.TotalLength, Is.EqualTo(14));
            AssertBridgeFitsLandscapeProfiles();
            Assert.That(battle.SpawnPortal.transform.position.x, Is.EqualTo(-5));
            Assert.That(battle.SealHeart.transform.position.x, Is.EqualTo(5));

            var pause = battle.GetComponent<BattlePauseController>();
            if (pause.IsPaused)
            {
                pause.OnApplicationFocus(true);
                Assert.That(pause.Resume(), Is.True);
            }

            Choose(battle, start);
            var waveOneGold = simulation.State.Gold;
            foreach (var cell in new[] { new GridCoordinate(0, 0), new GridCoordinate(0, 1) })
                Assert.That(battle.PlaceTower(new TowerDefinitionId(start), cell).FailureReason,
                    Is.EqualTo(PlaceTowerFailureReason.Blocked));
            Assert.That(simulation.State.Gold, Is.EqualTo(waveOneGold));
            battle.OpeningFoxBanner.Dismiss();

            for (var wave = 1; wave <= 6; wave++)
            {
                var goldBeforePurchases = simulation.State.Gold;
                if (wave == 4 || wave == 5) CheckControl(Envelope, start, wave, controlHeart[wave - 4]);

                foreach (var placement in placements.Where(p => p.Wave == wave))
                    Place(battle, placement.Type, (placement.X, placement.Y));

                var startTick = simulation.State.Tick;
                var startGold = simulation.State.Gold;
                var startKills = simulation.State.Kills;
                var startHeart = simulation.State.BaseHealth;
                var cast = false;
                var castTick = 0L;
                StartCombat(battle);
                if (wave == 4)
                {
                    Assert.That(simulation.State.Enemies.Single().Definition.Id.Value, Is.EqualTo("armored-shade"));
                    AssertArmoredShadeView(battle);
                }
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    var elapsed = simulation.State.Tick - startTick;
                    if (wave == 6 && !cast)
                    {
                        var warden = simulation.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == "rift-warden");
                        if (warden != null && warden.DistanceAlongPath >= 10.4f)
                        {
                            Cast(battle, simulation.Path.GetPosition(warden.DistanceAlongPath));
                            cast = true;
                            castTick = elapsed;
                        }
                    }
                    if (wave == 5 && start == "gale" && elapsed == 146)
                    {
                        Assert.That(simulation.State.Enemies.Select(e => e.Definition.Id.Value).Distinct(),
                            Is.EquivalentTo(new[] { "shade", "armored-shade" }));
                        yield return CaptureMixedWave();
                    }
                    battle.AdvanceFrame(StepSeconds);
                }

                var phase = simulation.State.Phase;
                Assert.That(phase, Is.EqualTo(wave == 6 ? BattlePhase.Victory : BattlePhase.WaveComplete));
                Assert.That(simulation.State.BaseHealth, Is.EqualTo(expectedHeart[wave - 1]), $"Wave {wave}");
                var kills = simulation.State.Kills - startKills;
                var wardenReward = wave == 6 ? 50 : 0;
                Assert.That(simulation.State.Gold - startGold, Is.EqualTo(52 + (kills - (wave == 6 ? 1 : 0)) * 9 + wardenReward));
                TestContext.WriteLine($"BRIDGE {start} wave={wave} ticks={simulation.State.Tick - startTick} " +
                    $"spent={goldBeforePurchases - startGold} {WaveResult(simulation, startKills, startHeart, startGold)} sealTick={castTick}");
                if (wave == 6)
                {
                    Assert.That(cast, Is.True);
                    break;
                }
                if (wave == 3) Choose(battle, after3);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            yield return null;
            yield return null;
            AssertResult(UiStrings.Get("battle.victory"));
            Assert.That(Campaign.IsObservatoryUnlocked, Is.True);
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.True);
        }

        private static void AssertArmoredShadeView(BattleSceneController battle)
        {
            var enemy = battle.Simulation.State.Enemies.Single();
            var armoredPrefab = battle.SelectEnemyPrefab(enemy.Definition.Id);
            Assert.That(armoredPrefab, Is.Not.SameAs(battle.SelectEnemyPrefab(new EnemyDefinitionId("shade"))));
            Assert.That(armoredPrefab, Is.Not.SameAs(battle.SelectEnemyPrefab(new EnemyDefinitionId("rift-warden"))));
            Assert.That(armoredPrefab.GetComponentInChildren<InkEnemyView>(), Is.Not.Null);
            var inspector = battle.GetComponent<EnemyInspectorController>();
            Assert.That(inspector.Select(enemy.Id), Is.True);
            Assert.That(inspector.Details, Does.StartWith(UiStrings.Get("enemy.armored_shade"))
                .And.Contain(UiStrings.Get("enemy.inspect.armor") + "8"));
            inspector.Close();
        }

        private static void CheckControl(WaveCheckpointEnvelope checkpoint, string start, int wave, int expectedHeart)
        {
            var config = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(c => c.ScenarioContentId == WaveCheckpointCompatibility.BridgeContentId);
            var control = config.CreateSimulationForCheckpoint(checkpoint);
            control.RestoreCheckpoint(checkpoint.state);
            Assert.That(control.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var frame = 0; frame < 1300 && control.State.Phase == BattlePhase.Combat; frame++) control.Step();
            Assert.That(control.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(control.State.BaseHealth, Is.EqualTo(expectedHeart), $"Control wave {wave}");
            TestContext.WriteLine($"BRIDGE {start} control={wave} ticks={control.State.Tick - checkpoint.state.tick} " +
                WaveResult(control, checkpoint.state.kills, checkpoint.state.baseHealth, checkpoint.state.gold));
        }

        private static string WaveResult(BattleSimulation simulation, int startKills, int startHeart, int startGold)
        {
            var wave = simulation.Waves[simulation.State.WaveIndex];
            var kills = simulation.State.Kills - startKills;
            var leaks = wave.Count - kills;
            // После зачистки волны каждое очко сверх числа утечек приходится на броню (2 HP).
            // Страж стоит 20 HP, поэтому в Victory он всегда убит.
            var armoredLeaks = startHeart - simulation.State.BaseHealth - leaks;
            Assert.That(armoredLeaks, Is.InRange(0, wave.Schedule.Count(s => s.Enemy.Id.Value == "armored-shade")));
            Assert.That(armoredLeaks, Is.LessThanOrEqualTo(leaks));
            return $"kills={kills} shadeLeaks={leaks - armoredLeaks} armoredLeaks={armoredLeaks} " +
                   $"heart={startHeart}->{simulation.State.BaseHealth} gold={startGold}->{simulation.State.Gold}";
        }

        [UnityTest]
        public IEnumerator EachMission_ContinueRollsBackCombatAndDefeatCanRetry()
        {
            foreach (var bridge in new[] { false, true })
            {
                yield return StartMission(bridge);
                Choose(Battle, "flame");
                var count = Battle.Simulation.State.WaveCount;
                var initialGold = Battle.Simulation.State.Gold;
                StartCombat(Battle);
                for (var i = 0; i < 70; i++) Battle.AdvanceFrame(StepSeconds);
                Assert.That(Battle.Simulation.State.Enemies, Is.Not.Empty);
                var safeBytes = File.ReadAllBytes(_store.PrimaryPath);

                Battle.ReturnToMenu();
                yield return null;
                yield return null;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                Assert.That(menu.ContinueButton.interactable, Is.True);
                if (bridge) Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands"));
                menu.ContinueButton.onClick.Invoke();
                yield return null;
                yield return null;

                var battle = Battle;
                var state = battle.Simulation.State;
                Assert.That(state.WaveCount, Is.EqualTo(count));
                Assert.That(state.Tick, Is.Zero);
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.Preparation));
                Assert.That(state.Enemies, Is.Empty);
                Assert.That(state.Gold, Is.EqualTo(initialGold));
                Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(safeBytes));

                PlayToDefeatWithoutTowers(battle);
                yield return null;
                AssertResult("Defeat");
                yield return RetryAndCheck(bridge);
            }
        }

        [UnityTest]
        public IEnumerator BridgeV1Continue_PreservesRules_AndNewGameStartsV2()
        {
            UseObservatoryRestartProfile();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var original = File.ReadAllBytes(Path.Combine(Evidence, "heart-wave-6-preparation.json"));
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllBytes(_store.PrimaryPath, original);
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            AssertLockedBridge(menu);
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.False);
            yield return CaptureObservatoryCampaign("legacy-bridge-before-victory");
            Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands").And.Contain("wave 6"));
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var battle = Battle;
            var simulation = battle.Simulation;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(original));
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(5));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(7));
            Assert.That(simulation.State.Gold, Is.EqualTo(85));
            Assert.That(simulation.State.Towers.Count, Is.EqualTo(6));
            Assert.That(simulation.Path.Points[1], Is.EqualTo(new GridCoordinate(-3, -2)));
            Assert.That(simulation.Waves[3].Schedule.Select(s => s.Enemy.Id.Value), Is.EqualTo(Enumerable.Repeat("shade", 10)));
            Assert.That(simulation.Waves[4].Schedule.Select(s => s.Enemy.Id.Value), Is.EqualTo(Enumerable.Repeat("shade", 12)));

            StartCombat(battle);
            FinishCombat(battle);
            yield return null;
            AssertResult("Victory");
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.True);
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.LegacyBridgeContentId));
            Assert.That(Battle.Simulation.VictoryStars, Is.Positive);
            Assert.That(Campaign.GetBestStars(WaveCheckpointCompatibility.LegacyBridgeContentId),
                Is.EqualTo(Battle.Simulation.VictoryStars));
            Assert.That(Campaign.GetBestStars(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId), Is.Zero);
            yield return RetryAndCheck(bridge: true);
            AssertMissionBest(CampaignMenuTestUi.View.Node(1), "mission.bridge", 0);

            File.WriteAllBytes(_store.PrimaryPath, original);
            menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            AssertBridgeAndObservatoryAvailable(menu);
            Assert.That(menu.ContinueButton.interactable, Is.True);
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;

            simulation = Battle.Simulation;
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId));
            Assert.That(simulation.State.WaveIndex, Is.Zero);
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(12));
            Assert.That(simulation.State.Gold, Is.EqualTo(170));
            Assert.That(simulation.State.Towers, Is.Empty);
            Assert.That(simulation.Waves[3].Schedule.Count(s => s.Enemy.Id.Value == "armored-shade"), Is.EqualTo(2));
            Assert.That(simulation.Waves[4].Schedule.Count(s => s.Enemy.Id.Value == "armored-shade"), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator LegacySanctuaryContinue_RetryStartsCurrentSanctuaryWithElementChoice()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var production = Resources.FindObjectsOfTypeAll<BattleScenarioConfig>()
                .Single(config => config.ScenarioContentId == WaveCheckpointCompatibility.ProductionAbilityBossContentId);
            var legacy = production.CreateHistoricalAllOpenSimulation();
            var save = new WaveCheckpointEnvelope
            {
                schemaVersion = WaveCheckpointStore.CurrentSchemaVersion,
                scenarioContentId = WaveCheckpointCompatibility.LegacyEightWaveContentId,
                state = legacy.ExportCheckpoint()
            };
            Assert.That(_store.TrySave(save, legacy.TryValidateCheckpoint, out var error,
                production.CreateSimulationForCheckpoint), Is.True, error);

            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            Assert.That(Battle.Simulation.State.ElementProgression.RulesId, Is.EqualTo("legacy-all-open-v1"));
            PlayToDefeatWithoutTowers(Battle);
            yield return null;
            AssertResult("Defeat");
            yield return RetryAndCheck(bridge: false);
        }

        [UnityTest]
        public IEnumerator Continue_PrefersSanctuaryV3PrimaryAndCanRecoverBridgeBackup()
        {
            yield return StartMission(bridge: true);
            Choose(Battle, "flame");
            Place(Battle, "flame", (-2, 1));
            var bridgeBytes = File.ReadAllBytes(_store.PrimaryPath);
            File.Delete(CampaignPath);
            var sanctuaryBytes = File.ReadAllBytes(Path.Combine(Evidence, "sanctuary-v3-baseline.json"));
            File.WriteAllBytes(_store.PrimaryPath, sanctuaryBytes);
            File.WriteAllBytes(_store.BackupPath, bridgeBytes);

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            Assert.That(menu.StatusText.text, Is.EqualTo("Saved at wave 2."));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var simulation = Battle.Simulation;
            Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(simulation.State.WaveCount, Is.EqualTo(8));
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(1));
            Assert.That(simulation.State.Tick, Is.EqualTo(586));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(18));
            Assert.That(simulation.State.Gold, Is.EqualTo(45));
            Assert.That(simulation.State.Towers.Select(tower => tower.Coordinate),
                Is.EqualTo(new[] { new GridCoordinate(-1, -1), new GridCoordinate(1, 1) }));
            Assert.That(simulation.Path.Points[1], Is.EqualTo(new GridCoordinate(0, -2)));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(sanctuaryBytes));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(bridgeBytes));

            File.WriteAllText(_store.PrimaryPath, "{");
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.StatusText.text, Does.Contain("Bridge Between Islands").And.Contain("backup"));
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            simulation = Battle.Simulation;
            Assert.That(simulation.State.WaveCount, Is.EqualTo(6));
            Assert.That(simulation.State.Gold, Is.EqualTo(100));
            var placement = new GridCoordinate(-2, 1);
            Assert.That(simulation.State.Towers.Single().Coordinate, Is.EqualTo(placement));
            Assert.That(simulation.Grid.GetState(placement), Is.EqualTo(GridCellState.Occupied));
            Assert.That(simulation.Grid.GetState(new GridCoordinate(0, 1)), Is.EqualTo(GridCellState.Blocked));
            Assert.That(File.ReadAllText(_store.PrimaryPath), Is.EqualTo("{"));
            Assert.That(File.ReadAllBytes(_store.BackupPath), Is.EqualTo(bridgeBytes));
        }

        [UnityTest]
        public IEnumerator SanctuaryVictory_RetryRetainsSanctuary()
        {
            yield return StartMission(bridge: false);
            PlaySanctuaryToVictory();
            yield return null;
            AssertResult("Victory");
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            var original = File.ReadAllBytes(CampaignPath);
            yield return RetryAndCheck(bridge: false);
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(original));
        }

        [UnityTest]
        public IEnumerator CampaignDefeat_LeavesBridgeLockedAndCannotReplaceCheckpoint()
        {
            yield return StartMission(bridge: false);
            Choose(Battle, "flame");
            PlayToDefeatWithoutTowers(Battle);
            yield return null;
            AssertResult("Defeat");
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.False);
            Assert.That(File.Exists(CampaignPath), Is.False);
            Battle.StartNextMission();
            yield return null;
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Defeat));

            var defeated = File.ReadAllBytes(_store.PrimaryPath);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            CampaignMenuTestUi.Open();
            CampaignMenuTestUi.View.Node(1).Button.onClick.Invoke();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(defeated));
        }

        [UnityTest]
        public IEnumerator CampaignVictory_OpensBridgeAndNextMission_AndCanReplay()
        {
            UseRestartProfile();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            yield return CaptureCampaign("bridge-locked");

            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            PlaySanctuaryToVictory();
            yield return null;
            AssertResult("Victory");
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(NextMissionButton.GetComponentInChildren<Text>().text, Is.EqualTo("Next Mission"));
            yield return CaptureCampaign("sanctuary-next-mission");

            var next = NextMissionButton;
            next.onClick.Invoke();
            next.onClick.Invoke();
            yield return null;
            yield return null;
            AssertFreshBridge();
            Assert.That(File.Exists(_store.BackupPath), Is.False);
            var choice = Battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("gale"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("none"));
            Battle.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CaptureCampaign("bridge-after-victory");

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(0).Button.interactable && CampaignMenuTestUi.View.Node(1).Button.interactable, Is.True);
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            AssertFreshBridge();

            var progress = File.ReadAllBytes(CampaignPath);
            File.SetLastWriteTimeUtc(CampaignPath, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var writeTime = File.GetLastWriteTimeUtc(CampaignPath);
            yield return StartMission(bridge: false);
            PlaySanctuaryToVictory();
            yield return null;
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(File.ReadAllBytes(CampaignPath), Is.EqualTo(progress));
            Assert.That(File.GetLastWriteTimeUtc(CampaignPath), Is.EqualTo(writeTime));
        }

        [UnityTest]
        public IEnumerator CampaignRestart_OpensBothMissionsAfterCheckpointDeletion()
        {
            UseRestartProfile();
            // При отдельном запуске профиль приходит из CampaignVictory; обычный suite изолирует тесты.
            if (!_preserveProfile) Assert.That(Campaign.TryUnlockBridge(), Is.True);
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(_store.Delete(out var error), Is.True, error);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(0).Button.interactable && CampaignMenuTestUi.View.Node(1).Button.interactable, Is.True);
            Assert.That(menu.ContinueButton.interactable, Is.False);
            yield return CaptureCampaign("bridge-unlocked");
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            AssertFreshBridge();
        }

        [UnityTest]
        public IEnumerator CampaignRating_RetryImprovesBest_AndWorseRunsPreserveIt()
        {
            UseRatingRestartProfile();
            const string version = WaveCheckpointCompatibility.BridgeTowerUpgradeContentId;
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllText(CampaignPath, "bridge-between-islands");
            File.WriteAllText(Path.Combine(_store.RootDirectory, "campaign-observatory-v1"), "observatory");
            SeedFourRewardStars();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertBridgeAndObservatoryAvailable(menu);
            AssertMissionBest(CampaignMenuTestUi.View.Node(1), "mission.bridge", 0);
            AssertMissionBest(CampaignMenuTestUi.View.Node(2), "mission.observatory", 0);
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;

            yield return PlayBridgeWithFlame();
            RecordCampaignVictory("Bridge FLAME", 5, 1);
            Assert.That(Campaign.GetRewardProgress(), Is.EqualTo((5, false)));
            yield return RetryRatedBridge();
            yield return PlayBridgeWithGale();
            RecordCampaignVictory("Bridge GALE", 7, 2);
            Assert.That(Campaign.GetRewardProgress(), Is.EqualTo((6, true)));
            yield return RetryRatedBridge();
            yield return PlayBridgeWithFlame();
            AssertVictoryStars(1);
            Assert.That(Campaign.GetBestStars(version), Is.EqualTo(2));
            Assert.That(Campaign.GetRewardProgress(), Is.EqualTo((6, true)));
            yield return RetryRatedBridge();

            Choose(Battle, "flame");
            PlayToDefeatWithoutTowers(Battle);
            yield return null;
            AssertResult("Defeat");
            Assert.That(Battle.Simulation.VictoryStars, Is.Zero);
            Assert.That(Find<Text>("Result Details").text, Does.Not.Contain("Stars"));
            Assert.That(Campaign.GetBestStars(version), Is.EqualTo(2));
            Assert.That(_store.Delete(out var error), Is.True, error);
            yield return AssertRatingAfterBootstrap();
        }

        [UnityTest]
        public IEnumerator CampaignRating_BootstrapReadsBestFromDisk()
        {
            UseRatingRestartProfile();
            // Обычный suite изолирует fixture. Второй процесс читает профиль, заработанный предыдущим тестом.
            if (!_preserveProfile)
            {
                Assert.That(Campaign.TryUnlockObservatory(), Is.True);
                SeedFourRewardStars();
                Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId, 2), Is.True);
            }
            yield return AssertRatingAfterBootstrap();
        }

        private IEnumerator AssertRatingAfterBootstrap()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertBridgeAndObservatoryAvailable(menu);
            AssertMissionBest(CampaignMenuTestUi.View.Node(1), "mission.bridge", 2);
            AssertMissionBest(CampaignMenuTestUi.View.Node(2), "mission.observatory", 0);
            Assert.That(menu.ContinueButton.interactable, Is.False);
            Assert.That(File.Exists(_store.PrimaryPath), Is.False);
            var view = CampaignMenuTestUi.View;
            Assert.That(view.IllustrationButton.interactable, Is.True);
            view.CampaignButton.onClick.Invoke();
            view.IllustrationButton.onClick.Invoke();
            Assert.That(view.IsIllustrationOpen, Is.True);
        }

        private void SeedFourRewardStars()
        {
            Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId, 3), Is.True);
            Assert.That(Campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId, 1), Is.True);
        }

        private IEnumerator RetryRatedBridge()
        {
            Find<Button>("Retry Battle Button").onClick.Invoke();
            yield return null;
            yield return null;
            AssertFreshBridge();
        }

        private void UseRatingRestartProfile()
        {
            var root = Environment.GetEnvironmentVariable("VEILWARD_CAMP02_RESTART_ROOT");
            if (string.IsNullOrEmpty(root)) return;
            _store = new WaveCheckpointStore(root);
            _preserveProfile = true;
        }

        [UnityTest]
        public IEnumerator CampaignWriteAndResetFailures_KeepSafeWaveAndNextMissionCanRetry()
        {
            yield return StartMission(bridge: false);
            Directory.CreateDirectory(CampaignPath);
            PlaySanctuaryToVictory();
            yield return null;
            Assert.That(Envelope.state.phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Envelope.state.waveIndex, Is.EqualTo(7));
            Assert.That(Find<Text>("Result Save Status").text, Does.Contain("Unable to save the unlock"));
            Assert.That(Campaign.IsBridgeUnlocked, Is.False);

            NextMissionButton.onClick.Invoke();
            yield return null;
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Directory.Delete(CampaignPath);
            var safeWave = File.ReadAllBytes(_store.PrimaryPath);
            var recordPath = Path.Combine(_store.RootDirectory,
                "campaign-stars-v1-" + WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId);
            Directory.CreateDirectory(recordPath);
            Find<Button>("Retry Battle Button").onClick.Invoke();
            yield return null;
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(Find<Text>("Result Save Status").text, Is.EqualTo(UiStrings.Get("result.save.record_failed")));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(safeWave));

            Directory.Delete(recordPath);
            Directory.CreateDirectory(_store.TempPath);
            NextMissionButton.onClick.Invoke();
            yield return null;
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(Find<Text>("Result Save Status").text, Does.Contain("Unable to reset the save"));
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(safeWave));

            Directory.Delete(_store.TempPath);
            NextMissionButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            AssertFreshBridge();
        }

        [UnityTest]
        public IEnumerator BridgeV2Continue_From145WithoutCampaignProgress()
        {
            var original = File.ReadAllBytes(Path.Combine(CampaignEvidence, "bridge-v2-wave-5.json"));
            Directory.CreateDirectory(_store.RootDirectory);
            File.WriteAllBytes(_store.PrimaryPath, original);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            var simulation = Battle.Simulation;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(original));
            Assert.That(simulation.Path.Points[1], Is.EqualTo(new GridCoordinate(-3, -2)));
            Assert.That(simulation.State.WaveIndex, Is.EqualTo(4));
            Assert.That(simulation.State.BaseHealth, Is.EqualTo(10));
            Assert.That(simulation.State.Gold, Is.EqualTo(184));
            Assert.That(simulation.State.Towers.Count, Is.EqualTo(5));
            Assert.That(simulation.Waves[4].Schedule.Count(s => s.Enemy.Id.Value == "armored-shade"), Is.EqualTo(3));
            foreach (var tower in simulation.State.Towers.ToArray())
                Assert.That(Battle.SellTower(tower.Id).Success, Is.True);
            PlayToDefeatWithoutTowers(Battle);
            yield return null;
            AssertResult("Defeat");
            yield return RetryAndCheck(bridge: true);
            Assert.That(Campaign.IsBridgeUnlocked, Is.False);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.False);
        }

        [UnityTest]
        public IEnumerator ObservatoryRestart_OpensCardAfterCheckpointDeletion()
        {
            UseObservatoryRestartProfile();
            if (!_preserveProfile) Assert.That(Campaign.TryUnlockObservatory(), Is.True);
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.True);
            Assert.That(_store.Delete(out _), Is.True);
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            for (var frame = 0; frame < 60 && SceneManager.GetActiveScene().name != "MainMenu"; frame++)
                yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.False);
            Assert.That(CampaignMenuTestUi.View.Node(0).Button.interactable, Is.True);
            AssertBridgeAndObservatoryAvailable(menu);
            yield return CaptureObservatoryCampaign("unlocked-after-restart");
            CampaignMenuTestUi.Start(1);
            yield return null;
            yield return null;
            AssertFreshBridge();
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertBridgeAndObservatoryAvailable(menu);
            CampaignMenuTestUi.Start(2);
            yield return null;
            yield return null;
            AssertFreshObservatory();
        }

        [UnityTest]
        public IEnumerator ObservatoryAccess_BridgeDefeatAndLockedActionPreserveTheSlot()
        {
            yield return StartMission(bridge: true);
            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var checkpoint = File.ReadAllBytes(_store.PrimaryPath);
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.False);
            CampaignMenuTestUi.Open();
            CampaignMenuTestUi.View.Node(2).Button.onClick.Invoke();
            yield return null;
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(checkpoint));
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("MainMenu"));
            yield return CaptureObservatoryCampaign("locked-card");
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            Choose(Battle, "flame");
            PlayToDefeatWithoutTowers(Battle);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.False);
            Assert.That(NextMissionButton.gameObject.activeInHierarchy, Is.False);
        }

        [UnityTest]
        public IEnumerator ObservatoryUnlock_WriteFailurePreservesBridgeCheckpoint()
        {
            var progressPath = Path.Combine(_store.RootDirectory, "campaign-observatory-v1");
            Directory.CreateDirectory(CampaignPath);
            Directory.CreateDirectory(progressPath);
            var checkpoint = File.ReadAllBytes(Path.Combine(Evidence, "heart-wave-6-preparation.json"));
            File.WriteAllBytes(_store.PrimaryPath, checkpoint);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Object.FindFirstObjectByType<MainMenuController>().ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;
            StartCombat(Battle);
            FinishCombat(Battle);
            yield return null;
            AssertResult("Victory");
            Assert.That(Campaign.IsBridgeUnlocked, Is.False);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.False);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(checkpoint));

            Directory.Delete(CampaignPath);
            NextMissionButton.onClick.Invoke();
            yield return null;
            Assert.That(Campaign.IsBridgeUnlocked, Is.True);
            Assert.That(Campaign.IsObservatoryUnlocked, Is.False);
            Assert.That(File.ReadAllBytes(_store.PrimaryPath), Is.EqualTo(checkpoint));

            Directory.Delete(progressPath);
            NextMissionButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Campaign.IsObservatoryUnlocked, Is.True);
            AssertFreshObservatory();
        }

        private static void AssertBridgeAndObservatoryAvailable(MainMenuController menu)
        {
            Assert.That(CampaignMenuTestUi.View.Node(1).Button.interactable, Is.True, "Replay Bridge");
            Assert.That(CampaignMenuTestUi.View.Node(2).Button.interactable, Is.True, "Start Observatory");
        }

        private void AssertFreshObservatory()
        {
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(Battle.SpawnPortal.transform.position.x, Is.EqualTo(-6));
        }

        private void UseObservatoryRestartProfile()
        {
            var root = Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_RESTART_ROOT");
            if (string.IsNullOrEmpty(root)) return;
            _store = new WaveCheckpointStore(root);
            _preserveProfile = true;
        }

        private static IEnumerator CaptureObservatoryCampaign(string name) =>
            CaptureGameView(Environment.GetEnvironmentVariable("VEILWARD_OBSERVATORY_CAPTURE_DIR"), name);

        private void UseRestartProfile()
        {
            var root = Environment.GetEnvironmentVariable("VEILWARD_CAMP_RESTART_ROOT");
            if (string.IsNullOrEmpty(root)) return;
            _store = new WaveCheckpointStore(root);
            _preserveProfile = true;
        }

        private void AssertFreshBridge()
        {
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(WaveCheckpointCompatibility.BridgeTowerUpgradeContentId));
            Assert.That(Battle.Simulation.Path.TotalLength, Is.EqualTo(14));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(170));
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
        }

        private static void AssertLockedBridge(MainMenuController menu)
        {
            Assert.That(CampaignMenuTestUi.View.Node(1).Button.interactable, Is.False);
            Assert.That(CampaignMenuTestUi.View.Node(1).IsLocked, Is.True);
        }

        [UnityTest]
        public IEnumerator Loc1_CampaignChoiceCombatAndResult()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_LOC1_CAPTURE_DIR");
            var video = Environment.GetEnvironmentVariable("VEILWARD_LOC1_VIDEO_DIR");
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            AssertLockedBridge(menu);
            Assert.That(menu.StatusText.text, Is.EqualTo("No saved battle."));
            Assert.That(CampaignMenuTestUi.View.Node(0).Title, Is.EqualTo("Sanctuary"));
            Assert.That(CampaignMenuTestUi.View.Node(2).IsLocked, Is.True);
            CampaignMenuTestUi.Open();
            yield return CaptureGameView(output, "01-mission-locked");
            yield return CaptureVideoFrames(video, 0, 24);

            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            var battle = Battle;
            Assert.That(Find<Text>("Choice Title").text, Is.EqualTo("Choose your first element"));
            Assert.That(Find<Text>("Choice Help").text, Is.EqualTo(UiStrings.Get("tutorial.choose_start")));
            yield return CaptureGameView(output, "02-element-choice");
            yield return CaptureVideoFrames(video, 24, 21);
            Choose(battle, "flame");
            yield return null;
            Assert.That(battle.OpeningFoxBanner.Message, Is.EqualTo(UiStrings.Get("tutorial.build")));
            yield return CaptureGameView(output, "03-opening-brief");
            yield return CaptureVideoFrames(video, 45, 24);
            battle.OpeningFoxBanner.Dismiss();

            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(new GridCoordinate(-4, 0)), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("steam"));
            yield return null;
            Assert.That(Find<Text>("Build Stats").text.Split('\n'), Is.EqualTo(new[]
            {
                "<b>Mist Fox</b>", "Price: 110 gold", "Damage 18 · Range 3 · 0.8/s", "Locked — Missing: TIDE"
            }));
            yield return CaptureGameView(output, "04-tower-choice");
            yield return CaptureVideoFrames(video, 69, 24);
            placement.CancelSelection();

            StartCombat(battle);
            for (var tick = 0; tick < 60; tick++) battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Combat));
            yield return null;
            yield return null;
            Assert.That(Find<Text>("Battle Phase").text, Is.EqualTo("In battle"));
            Assert.That(Find<Text>("Wave Value").text, Is.EqualTo("1 / 8"));
            yield return CaptureGameView(output, "05-combat");
            yield return CaptureVideoFrames(video, 93, 48, battle);

            battle.ReturnToMenu();
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            CampaignMenuTestUi.Start(0);
            yield return null;
            yield return null;
            PlaySanctuaryToVictory();
            yield return null;
            AssertResult("Victory");
            var state = Battle.Simulation.State;
            AssertVictoryStars(3);
            Assert.That(Find<Text>("Result Details").text, Does.Contain(
                $"Wave 8 of 8   ·   {state.Kills} defeated\nHeart {state.BaseHealth}   ·   {state.Gold} gold"));
            yield return CaptureGameView(output, "06-result");
            yield return CaptureVideoFrames(video, 141, 24);

            Battle.ReturnToMenu();
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(CampaignMenuTestUi.View.Node(1).Button.interactable, Is.True);
            Assert.That(CampaignMenuTestUi.View.Node(1).Title, Is.EqualTo("Bridge Between Islands"));
            CampaignMenuTestUi.Open();
            yield return CaptureGameView(output, "07-mission-unlocked");
            yield return CaptureVideoFrames(video, 165, 24);
        }

        private static IEnumerator CaptureVideoFrames(string output, int firstFrame, int count, BattleSceneController battle = null)
        {
            if (string.IsNullOrEmpty(output)) yield break;
            // Два тика на кадр дают обычную скорость боя при экспорте видео в 15 кадров/с.
            for (var index = firstFrame; index < firstFrame + count; index++)
            {
                if (battle != null)
                {
                    battle.AdvanceFrame(StepSeconds);
                    battle.AdvanceFrame(StepSeconds);
                }
                yield return CaptureGameView(output, index.ToString("D3", System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        private static void PlaySanctuaryToVictory(Action<BattleSceneController> prepareFinalWave = null)
        {
            var battle = Battle;
            var simulation = battle.Simulation;
            var script = JsonUtility.FromJson<BossMissionScript>(
                File.ReadAllText("Docs/review/BALANCE.1/inputs/flame-experienced.commands.json"));
            Choose(battle, script.start);
            for (var wave = 1; wave <= 8; wave++)
            {
                foreach (var cmd in script.commands.Where(command => command.wave == wave))
                    Place(battle, cmd.type, (cmd.x, cmd.y));
                if (wave == 8) prepareFinalWave?.Invoke(battle);
                StartCombat(battle);
                for (var frame = 0; frame < 1300 && simulation.State.Phase == BattlePhase.Combat; frame++)
                {
                    if (script.TryCenter(simulation, out var center)) Cast(battle, center);
                    battle.AdvanceFrame(StepSeconds);
                }

                if (wave == 8) break;
                Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (wave == 3) Choose(battle, script.after3);
                if (wave == 6) Choose(battle, script.after6);
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }

            Assert.That(simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
        }

        private IEnumerator RetryAndCheck(bool bridge)
        {
            var terminalBattle = Battle;
            Assert.That(Envelope.state.phase, Is.EqualTo(terminalBattle.Simulation.State.Phase));
            var terminalBytes = File.ReadAllBytes(_store.PrimaryPath);
            var retry = Find<Button>("Retry Battle Button");
            retry.onClick.Invoke();
            retry.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Battle, Is.Not.SameAs(terminalBattle));
            Assert.That(Battle.BattleSpeed, Is.EqualTo(1));
            Assert.That(Battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(Battle.Simulation.State.WaveIndex, Is.Zero);
            Assert.That(Battle.Simulation.State.WaveCount, Is.EqualTo(bridge ? 6 : 8));
            Assert.That(Battle.Simulation.State.Gold, Is.EqualTo(bridge ? 170 : 150));
            Assert.That(Battle.Simulation.State.Towers, Is.Empty);
            Assert.That(Battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
            Assert.That(Envelope.scenarioContentId, Is.EqualTo(bridge
                ? WaveCheckpointCompatibility.BridgeTowerUpgradeContentId
                : WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId));

            Battle.ReturnToMenu();
            yield return null;
            yield return null;
            File.WriteAllBytes(_store.PrimaryPath, terminalBytes);
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.RefreshCheckpointStatus();
            Assert.That(menu.ContinueButton.interactable, Is.False);
        }

        private static void AssertBridgeFitsLandscapeProfiles()
        {
            var camera = Camera.main;
            var framing = camera.GetComponent<BattleCameraFraming>();
            try
            {
                foreach (var aspect in new[] { 4f / 3, 16f / 9, 20f / 9 })
                {
                    camera.aspect = aspect;
                    framing.ApplyForAspect(aspect);
                    foreach (var name in new[] { "Gate Island", "Heart Island", "Bridge" })
                    foreach (var renderer in GameObject.Find(name).GetComponentsInChildren<MeshRenderer>())
                    {
                        var bounds = renderer.bounds;
                        for (var corner = 0; corner < 8; corner++)
                        {
                            var viewport = camera.WorldToViewportPoint(new Vector3(
                                (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                                (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                                (corner & 4) == 0 ? bounds.min.z : bounds.max.z));
                            Assert.That(viewport.x, Is.InRange(.02f, .98f), $"{name} at {aspect}");
                            Assert.That(viewport.y, Is.InRange(.02f, .98f), $"{name} at {aspect}");
                        }
                    }
                }
            }
            finally
            {
                camera.ResetAspect();
                framing.ApplyForAspect(camera.aspect);
            }
        }

        private WaveCheckpointEnvelope Envelope =>
            WaveCheckpointJson.Deserialize(File.ReadAllText(_store.PrimaryPath));

        private IEnumerator StartMission(bool bridge)
        {
            if (bridge) Assert.That(Campaign.TryUnlockBridge(), Is.True);
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            CampaignMenuTestUi.Start(bridge ? 1 : 0);
            yield return null;
            yield return null;
            Assert.That(Battle.Simulation.State.WaveCount, Is.EqualTo(bridge ? 6 : 8));
        }

        private static void StartCombat(BattleSceneController battle)
        {
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.FreezePresentationClock();
            battle.AdvanceFrame(0);
        }

        private static void FinishCombat(BattleSceneController battle)
        {
            for (var i = 0; i < 1300 && battle.Simulation.State.Phase == BattlePhase.Combat; i++)
                battle.AdvanceFrame(StepSeconds);
            Assert.That(battle.Simulation.State.Phase, Is.Not.EqualTo(BattlePhase.Combat));
        }

        private static void PlayToDefeatWithoutTowers(BattleSceneController battle)
        {
            var state = battle.Simulation.State;
            while (state.Phase == BattlePhase.Preparation)
            {
                StartCombat(battle);
                FinishCombat(battle);
                if (state.Phase == BattlePhase.Defeat) break;
                Assert.That(state.Phase, Is.EqualTo(BattlePhase.WaveComplete));
                if (state.ElementProgression.PendingChoiceId != "none") Choose(battle, "tide");
                Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Defeat));
        }

        private static void Cast(BattleSceneController battle, PathPosition position)
        {
            var ability = battle.GetComponent<AbilityController>();
            Assert.That(ability.BeginPreview() && ability.SelectTarget(position) && ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.Succeeded, Is.True);
        }

        private static void Choose(BattleSceneController battle, string option) =>
            Assert.That(battle.ChooseElement(new ChooseElementCommand(
                battle.Simulation.State.ElementProgression.PendingChoiceId, option)).Success, Is.True);

        private static TowerId Place(BattleSceneController battle, string type, (int X, int Y) cell)
        {
            var result = battle.PlaceTower(new TowerDefinitionId(type), new GridCoordinate(cell.X, cell.Y));
            Assert.That(result.Success, Is.True, $"{type} at {cell}: {result.FailureReason}");
            return result.Tower.Id;
        }

        private static void AssertResult(string title)
        {
            Assert.That(Find<Text>("Result Title").text, Is.EqualTo(title));
            Assert.That(Find<Button>("Retry Battle Button").interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator BridgeArt_MatchesRouteThroughTheGateAndAcrossBothLandings()
        {
            yield return StartMission(bridge: true);
            var battle = Battle;
            var path = battle.Simulation.Path;
            var environment = battle.SpawnPortal.transform.parent;
            var route = environment.Find("Route");
            Assert.That(route, Is.Not.Null);
            var road = route.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(road, Is.Not.Null);
            var roadHeight = route.TransformPoint(road.bounds.center).y;
            var start = path.GetPosition(0f);
            var camera = Camera.main;
            var roadStart = camera.WorldToScreenPoint(new Vector3(start.X, roadHeight, start.Y));
            var opening = camera.WorldToScreenPoint(battle.SpawnPortal.BillboardTransform.position);
            Assert.That(Vector2.Distance(roadStart, opening), Is.LessThan(.5f), "Ось дороги в проёме");

            // Прямые участки, вершины поворотов и оба подхода покрывают маршрут симуляции.
            var surface = route.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = road;
            for (var sample = 1; sample < path.TotalLength * 20; sample++)
            {
                var point = path.GetPosition(sample / 20f);
                var ray = new Ray(new Vector3(point.X, roadHeight + .5f, point.Y), Vector3.down);
                Assert.That(surface.Raycast(ray, out _, 1f), Is.True, $"Дорога над {point.X}, {point.Y}");
            }
            Object.Destroy(surface);

            Choose(battle, "flame");
            battle.OpeningFoxBanner.Dismiss();
            yield return null;
            var evidence = Environment.GetEnvironmentVariable("VEILWARD_BRIDGE_ART_CAPTURE_DIR");
            yield return CaptureGameView(evidence, "board");

            StartCombat(battle);
            for (var tick = 1; tick <= 36; tick++)
            {
                battle.AdvanceFrame(StepSeconds);
                yield return null;
                if (tick == 1 || tick == 20)
                {
                    Assert.That(battle.SpawnPortal.SpawnPulseCount, Is.EqualTo(1));
                    var shade = battle.Simulation.State.Enemies.Single();
                    Assert.That(shade.Definition.Id.Value, Is.EqualTo("shade"));
                    Assert.That(shade.DistanceAlongPath, Is.InRange(tick == 1 ? 0f : .48f, tick == 1 ? .06f : 1.5f));
                    var point = path.GetPosition(shade.DistanceAlongPath);
                    var view = battle.GetComponentInChildren<EnemyStatusView>().transform.position;
                    Assert.That(view.x, Is.EqualTo(point.X).Within(.0001f));
                    Assert.That(view.z, Is.EqualTo(point.Y).Within(.0001f));
                }
                yield return CaptureGameView(evidence, $"shade-{tick:00}");
            }

            if (string.IsNullOrEmpty(evidence)) yield break;
            yield return StartMission(bridge: false);
            Choose(Battle, "flame");
            Battle.OpeningFoxBanner.Dismiss();
            yield return null;
            yield return CaptureGameView(evidence, "sanctuary");
        }

        private static IEnumerator CaptureMixedWave()
        {
            if (Environment.GetEnvironmentVariable("VEILWARD_ARMORED_SHADE_CAPTURE") != "1") yield break;
            yield return null;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            const string evidence = "Docs/review/BRIDGE.V2";
            Directory.CreateDirectory(evidence);
            File.WriteAllBytes(Path.Combine(evidence, "wave-5-shades.png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static IEnumerator CaptureCampaign(string name) =>
            CaptureGameView(Environment.GetEnvironmentVariable("VEILWARD_CAMP_CAPTURE_DIR"), name);

        private static IEnumerator CaptureGameView(string output, string name, Action verify = null)
        {
            if (string.IsNullOrEmpty(output)) yield break;
            yield return new WaitForEndOfFrame();
            verify?.Invoke();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }

        private static IEnumerator CaptureRatedUi(string name, Action verify)
        {
#if UNITY_EDITOR
            var output = Environment.GetEnvironmentVariable("VEILWARD_CAMP02_CAPTURE_DIR");
            if (string.IsNullOrEmpty(output)) yield break;

            // Как и в TecnoBattleUiPlayModeTests, фиксируем настоящее разрешение Game View.
            var editor = typeof(UnityEditor.Editor).Assembly;
            var sizes = editor.GetType("UnityEditor.GameViewSizes");
            var instance = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizes)
                .GetProperty("instance").GetValue(null);
            var group = sizes.GetMethod("GetGroup").Invoke(instance, new[] { sizes.GetProperty("currentGroupType").GetValue(instance) });
            var groupType = group.GetType();
            var sizeType = editor.GetType("UnityEditor.GameViewSize");
            var fixedResolution = Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var view = UnityEditor.EditorWindow.GetWindow(editor.GetType("UnityEditor.GameView"));
            var selection = view.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var previousSize = selection.GetValue(view);
            var locale = UiStrings.Language == UiLanguage.Russian ? "ru" : "en";
            foreach (var (aspect, width, height) in new[] { ("20x9", 1600, 720), ("16x10", 1600, 1000), ("4x3", 1280, 960) })
            {
                var index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
                var size = Activator.CreateInstance(sizeType, fixedResolution, width, height, $"CAMP-02 {aspect}");
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                try
                {
                    selection.SetValue(view, index);
                    view.Focus();
                    for (var frame = 0; frame < 60 && (Screen.width != width || Screen.height != height); frame++)
                        yield return null;
                    Assert.That((Screen.width, Screen.height), Is.EqualTo((width, height)));
                    yield return CaptureGameView(output, $"{aspect}-{locale}-{name}", verify);
                }
                finally
                {
                    selection.SetValue(view, previousSize);
                    groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
                }
            }
#else
            yield break;
#endif
        }

        private static BattleSceneController Battle => Object.FindFirstObjectByType<BattleSceneController>();
        private static Button NextMissionButton => Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(button => button.name == "Next Mission Button");
        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(component => component.name == name);
    }
}
