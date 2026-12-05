using System;
using System.Collections;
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
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    public sealed class AndroidCompatibilityPlayModeTests
    {
        private static readonly GridCoordinate FirstCell = new GridCoordinate(-4, 0);
        private static readonly GridCoordinate SecondCell = new GridCoordinate(-3, 0);
        private static readonly MethodInfo DispatchPointerMethod = typeof(BattlePlacementController).GetMethod(
            "DispatchPointer", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo OnApplicationFocusPanelMethod = typeof(MusicSettingsPanel).GetMethod(
            "OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic);

        private string _directory;
        private WaveCheckpointStore _store;
        private bool _hadMaster, _hadMusic, _hadMute, _hadSfx, _hadMuteAll;
        private float _prevMaster, _prevMusic, _prevSfx;
        private int _prevMute, _prevMuteAll;

        [SetUp]
        public void SetUp()
        {
            _hadMaster = PlayerPrefs.HasKey(AudioPreferences.MasterKey);
            _hadMusic = PlayerPrefs.HasKey(AudioPreferences.MusicKey);
            _hadMute = PlayerPrefs.HasKey(AudioPreferences.MuteKey);
            _hadSfx = PlayerPrefs.HasKey(AudioPreferences.SfxKey);
            _hadMuteAll = PlayerPrefs.HasKey(AudioPreferences.MuteAllKey);
            _prevMaster = PlayerPrefs.GetFloat(AudioPreferences.MasterKey, AudioPreferences.DefaultMaster);
            _prevMusic = PlayerPrefs.GetFloat(AudioPreferences.MusicKey, AudioPreferences.DefaultMusic);
            _prevMute = PlayerPrefs.GetInt(AudioPreferences.MuteKey, 0);
            _prevSfx = PlayerPrefs.GetFloat(AudioPreferences.SfxKey, AudioPreferences.DefaultSfx);
            _prevMuteAll = PlayerPrefs.GetInt(AudioPreferences.MuteAllKey, 0);
            new AudioPreferences(1f, AudioPreferences.DefaultMusic, false).Save();

            _directory = Path.GetFullPath(Path.Combine("TestResults", "Android2Tests", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_directory);
            _store = new WaveCheckpointStore(_directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            MainMenuController.CheckpointStoreFactory = null;
            BattleSessionContext.Clear();
            if (VeilwardMusicPlayer.Instance != null)
            {
                Object.Destroy(VeilwardMusicPlayer.Instance.gameObject);
                yield return null;
            }

            if (_hadMaster) PlayerPrefs.SetFloat(AudioPreferences.MasterKey, _prevMaster);
            else PlayerPrefs.DeleteKey(AudioPreferences.MasterKey);
            if (_hadMusic) PlayerPrefs.SetFloat(AudioPreferences.MusicKey, _prevMusic);
            else PlayerPrefs.DeleteKey(AudioPreferences.MusicKey);
            if (_hadMute) PlayerPrefs.SetInt(AudioPreferences.MuteKey, _prevMute);
            else PlayerPrefs.DeleteKey(AudioPreferences.MuteKey);
            if (_hadSfx) PlayerPrefs.SetFloat(AudioPreferences.SfxKey, _prevSfx);
            else PlayerPrefs.DeleteKey(AudioPreferences.SfxKey);
            if (_hadMuteAll) PlayerPrefs.SetInt(AudioPreferences.MuteAllKey, _prevMuteAll);
            else PlayerPrefs.DeleteKey(AudioPreferences.MuteAllKey);
            PlayerPrefs.Save();

            yield return SceneManager.LoadSceneAsync("Battle");
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [UnityTest]
        public IEnumerator And2_01_OsBackgroundDropsActiveTouchWithoutBreakingSubsequentFieldTaps()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            ConfirmStartingElement(battle);
            yield return null;

            var placement = battle.GetComponent<BattlePlacementController>();
            var pause = battle.GetComponent<BattlePauseController>();
            var cellCenter = battle.GetCellCenter(FirstCell);
            var screen = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(cellCenter.x, 0f, cellCenter.z));

            // Finger 10 touches down on field, then Android sends app to background without Ended/Canceled.
            DispatchPointerMethod.Invoke(placement, new object[] { screen, 10, TouchPhase.Began });
            Assert.That(placement.HasSelection, Is.True);

            pause.OnApplicationPause(true);
            pause.OnApplicationFocus(false);
            placement.ResetHeldPointersForOsLifecycle();
            Assert.That(pause.IsPaused, Is.True);
            Assert.That(placement.HasSelection, Is.False);

            // Return from background: user pause stays latched; explicit Resume suppresses same-frame ghost tap.
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            placement.ResetHeldPointersForOsLifecycle();
            Assert.That(pause.IsPaused, Is.True);
            Assert.That(pause.Resume(), Is.True);

            DispatchPointerMethod.Invoke(placement, new object[] { screen, 11, TouchPhase.Began });
            DispatchPointerMethod.Invoke(placement, new object[] { screen, 11, TouchPhase.Ended });
            Assert.That(placement.HasSelection, Is.False, "Same-frame ghost tap immediately after Resume must be suppressed.");

            // Next frame: stale touchId 10 is gone, so a normal tap selects the cell cleanly.
            yield return null;
            var secondCenter = battle.GetCellCenter(SecondCell);
            var secondScreen = (Vector2)Camera.main.WorldToScreenPoint(new Vector3(secondCenter.x, 0f, secondCenter.z));
            DispatchPointerMethod.Invoke(placement, new object[] { secondScreen, 12, TouchPhase.Began });
            DispatchPointerMethod.Invoke(placement, new object[] { secondScreen, 12, TouchPhase.Ended });
            Assert.That(placement.HasSelection, Is.True);
            Assert.That(placement.SelectedCell, Is.EqualTo(SecondCell));
        }

        [UnityTest]
        public IEnumerator And2_01_SystemBackFollowsExplicitPolicyInMainMenuAndBattle()
        {
            // 1. MainMenu: Back closes Music modal; root MainMenu is a safe no-op.
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var musicPanel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Assert.That(musicPanel, Is.Not.Null);
            Assert.That(musicPanel.HandleBackAction(), Is.False, "Root MainMenu Back does nothing.");
            musicPanel.Open();
            Assert.That(musicPanel.IsOpen, Is.True);
            Assert.That(musicPanel.HandleBackAction(), Is.True, "Back closes MainMenu Music modal.");
            Assert.That(musicPanel.IsOpen, Is.False);

            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            // 2. Battle: ElementChoice -> preview clear -> Pause -> Resume -> ElementChoice
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var hud = Object.FindFirstObjectByType<BattlePlayerHud>();
            var choice = battle.GetComponent<ElementChoiceController>();
            var pause = battle.GetComponent<BattlePauseController>();
            var placement = battle.GetComponent<BattlePlacementController>();
            var ability = battle.GetComponent<AbilityController>();
            var inspector = battle.GetComponent<EnemyInspectorController>();

            Assert.That(choice.SelectOption("flame"), Is.True);
            Assert.That(choice.PreviewOptionId, Is.EqualTo("flame"));
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(choice.PreviewOptionId, Is.Null, "First Back on ElementChoice clears preview.");
            Assert.That(battle.IsPaused, Is.False);

            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(battle.IsPaused, Is.True, "Second Back on ElementChoice opens Pause safely without losing run.");
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(battle.IsPaused, Is.False, "Back while Paused resumes Battle.");
            Assert.That(battle.ActiveModalOwner, Is.EqualTo(BattleInputOwner.ElementChoice));

            // 3. Confirm element -> Placement drawer -> Back closes drawer -> Build -> Tower -> Sell -> Back chain
            ConfirmStartingElement(battle);
            yield return null;
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(placement.HasSelection, Is.False, "Back closes build drawer.");

            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            placement.ConfirmSelection();
            yield return null;
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(1));

            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.RequestSellSelectedTower();
            Assert.That(placement.IsSellConfirmationVisible, Is.True);
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(placement.IsSellConfirmationVisible, Is.False, "Back cancels Sell confirmation first.");
            Assert.That(placement.SelectedTowerId.HasValue, Is.True, "Tower remains selected after cancelling Sell.");
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(placement.HasSelection, Is.False, "Next Back closes Tower panel.");

            // 4. Free Battle -> Back opens Pause; Back resumes
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(battle.IsPaused, Is.True);
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(battle.IsPaused, Is.False);

            // 5. Capture a stable Preparation snapshot before Combat so we can transition cleanly to Defeat below.
            var terminalFixture = battle.Simulation.ExportCheckpoint();
            terminalFixture.phase = BattlePhase.Defeat;
            terminalFixture.baseHealth = 0;

            // 6. Combat: Ability preview & Enemy inspector close via Back
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.Simulation.Step();
            yield return null;
            Assert.That(ability.BeginPreview(), Is.True);
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(ability.HasInputOwnership, Is.False, "Back cancels Ability preview.");

            var firstEnemy = battle.Simulation.State.Enemies.First(e => e.IsAlive);
            Assert.That(inspector.Select(firstEnemy.Id), Is.True);
            Assert.That(hud.HandleBackAction(), Is.True);
            Assert.That(inspector.SelectedEnemyId, Is.Null, "Back closes Enemy Inspector.");

            // 7. Terminal Defeat: Back is a safe no-op (never destroys result or exits unexpectedly)
            battle.Simulation.RestoreCheckpoint(terminalFixture);
            yield return null;
            yield return null;
            Assert.That(Find<RectTransform>("Battle Result Overlay").gameObject.activeInHierarchy, Is.True);
            Assert.That(hud.HandleBackAction(), Is.False, "Back on terminal Result is a safe no-op.");
            Assert.That(battle.IsPaused, Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Battle"));
        }

        [UnityTest]
        public IEnumerator And2_03_AudioConfigurationChangeRecoversActivePlaybackAndPreservesPauseAndPrefs()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            var music = VeilwardMusicPlayer.Instance;
            Assert.That(music, Is.Not.Null);
            var panel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            panel.Open();
            panel.SetVolume(0.42f);
            // Focus loss must flush dirty audio preferences to PlayerPrefs before OS kill/force-stop.
            OnApplicationFocusPanelMethod.Invoke(panel, new object[] { false });
            Assert.That(AudioPreferences.Load().Music, Is.EqualTo(0.42f).Within(0.001f));
            panel.Close();

            // Simulate audio output change while active (AudioSource stops on DSP reset -> must recover).
            music.ActiveSource.Stop();
            Assert.That(music.ActiveSource.isPlaying, Is.False);
            music.NotifyAudioConfigurationChangedForTests(deviceWasChanged: true);
            Assert.That(music.ActiveSource.isPlaying, Is.True, "Active music must recover after audio route change.");
            Assert.That(music.SourceCount, Is.EqualTo(VeilwardMusicPlayer.MaxMusicSources));
            Assert.That(music.ActiveSource.pitch, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(music.IsMixerSynchronized, Is.True);

            // While paused, DSP reset + audio configuration change must NOT auto-resume playback,
            // and subsequent Resume must recover active playback with preserved volume/mixer invariants.
            music.SetGameplayPaused(true);
            Assert.That(music.ActiveSource.isPlaying, Is.False);
            music.ActiveSource.Stop();
            music.NotifyAudioConfigurationChangedForTests(deviceWasChanged: true);
            Assert.That(music.ActiveSource.isPlaying, Is.False, "Paused music must stay frozen on audio route change.");
            Assert.That(music.IsEffectivelyPaused, Is.True);

            music.SetGameplayPaused(false);
            Assert.That(music.IsEffectivelyPaused, Is.False);
            Assert.That(music.ActiveSource.isPlaying, Is.True, "Resume after audio route change during Pause must recover playback.");
            Assert.That(music.SourceCount, Is.EqualTo(VeilwardMusicPlayer.MaxMusicSources));
            Assert.That(music.ActiveSource.pitch, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(music.IsMixerSynchronized, Is.True);
            var mixer = music.Catalog.MusicGroup.audioMixer;
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out var resumedMusicDb), Is.True);
            Assert.That(resumedMusicDb, Is.EqualTo(AudioPreferences.ToDecibels(0.42f)).Within(0.05f),
                "Mixer MusicVolume must stay synchronized after Pause -> audio route change -> Resume.");

            var samplesAtResume = music.ActiveSource.timeSamples;
            var deadline = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < deadline && music.ActiveSource.timeSamples == samplesAtResume)
            {
                yield return null;
            }
            Assert.That(music.ActiveSource.timeSamples, Is.Not.EqualTo(samplesAtResume),
                "Active AudioSource must advance playback after Pause -> audio route change -> Resume.");
        }

        [UnityTest]
        public IEnumerator And2_04_ForceStopInPendingChoiceAndCombatRollsBackCleanlyWithoutDuplicateRewards()
        {
            // 1. New Game -> pending start-resonance -> reload MainMenu (simulates force-stop) -> Continue
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.Simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));

            // 2. Confirm FLAME, place tower, start wave, advance combat with kills, then simulate force-stop
            ConfirmStartingElement(battle);
            var placement = battle.GetComponent<BattlePlacementController>();
            Assert.That(placement.TrySelectCell(FirstCell), Is.True);
            placement.SelectTowerType(new TowerDefinitionId("flame"));
            placement.ConfirmSelection();
            var goldBeforeWave = battle.Simulation.State.Gold;
            var hpBeforeWave = battle.Simulation.State.BaseHealth;
            var towersBeforeWave = battle.Simulation.State.Towers.Count;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var i = 0; i < 120 && battle.Simulation.State.Phase == BattlePhase.Combat; i++)
                battle.Simulation.Step();
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Combat),
                "Wave 1 must still be mid-Combat before simulated force-stop rollback.");

            // Simulate force-stop mid-Combat (reload MainMenu -> Continue -> must roll back to Preparation)
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            menu = Object.FindFirstObjectByType<MainMenuController>();
            Assert.That(menu.ContinueButton.interactable, Is.True);
            menu.ContinueButton.onClick.Invoke();
            yield return null;
            yield return null;

            battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Preparation));
            Assert.That(battle.Simulation.State.Gold, Is.EqualTo(goldBeforeWave));
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(hpBeforeWave));
            Assert.That(battle.Simulation.State.Towers.Count, Is.EqualTo(towersBeforeWave));
            Assert.That(battle.Simulation.State.Kills, Is.EqualTo(0));
            Assert.That(battle.Simulation.State.WaveIndex, Is.EqualTo(0));
        }

        private static void ConfirmStartingElement(BattleSceneController battle)
        {
            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            Assert.That(choice.ConfirmChoice().Success, Is.True);
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(view => view.name == name);
    }
}
