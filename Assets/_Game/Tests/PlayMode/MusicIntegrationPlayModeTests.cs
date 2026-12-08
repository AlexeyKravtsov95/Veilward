using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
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
    public sealed class MusicIntegrationPlayModeTests
    {
        private static readonly GridCoordinate FirstCell = new GridCoordinate(-4, 0);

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

            _directory = Path.GetFullPath(Path.Combine("TestResults", "MusicTests", Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(_directory);
            _store = new WaveCheckpointStore(_directory);
            MainMenuController.CheckpointStoreFactory = () => _store;
            BattleSessionContext.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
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

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [UnityTest]
        public IEnumerator Audio49_GameplayUsesConfirmedCommandsAndDoesNotReplayAfterPauseOrContinue()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Find<Button>("New Game Button").onClick.Invoke();
            yield return new WaitUntil(
                () => Object.FindFirstObjectByType<BattleSceneController>()?.Simulation != null);

            var owner = VeilwardMusicPlayer.Instance;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var voices = owner.transform.Find("SFX Voices").GetComponents<AudioSource>();
            var command = voices[GameplaySound.UiVoice];
            var flame = new TowerDefinitionId("flame");
            Assert.That(battle.PlaceTower(flame, FirstCell).Success, Is.False);
            Assert.That(command.clip, Is.Null);

            Assert.That(battle.GetComponent<ElementChoiceController>().SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            Assert.That(battle.PlaceTower(flame, FirstCell).Success, Is.True);
            Assert.That(command.clip.name, Is.EqualTo("Build"));
            Assert.That(battle.PlaceTower(flame, FirstCell).Success, Is.False);
            Assert.That(command.clip.name, Is.EqualTo("Build"));
            var tower = battle.Simulation.State.Towers.Single().Id;
            Assert.That(battle.UpgradeTower(tower).Success, Is.False, "Gold is earned by completing the wave.");
            Assert.That(command.clip.name, Is.EqualTo("Build"));

            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Assert.That(voices.Any(voice => voice.clip != null && voice.clip.name == "WaveStart"), Is.True);
            Assert.That(battle.StartWave(), Is.Not.EqualTo(WaveTransitionResult.Started));
            var sim = battle.Simulation;
            for (var tick = 0; tick < 5000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
            yield return null;
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(voices.Any(voice => voice.clip != null && voice.clip.name == "WaveEnd"), Is.True);
            Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            for (var tick = 0; tick < 5000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
            yield return null;
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            Assert.That(battle.UpgradeTower(tower).Success, Is.True);
            Assert.That(command.clip.name, Is.EqualTo("Upgrade"));
            Assert.That(battle.SellTower(tower).Success, Is.True);
            Assert.That(command.clip.name, Is.EqualTo("Sell"));
            Assert.That(battle.SellTower(tower).Success, Is.False);
            Assert.That(command.clip.name, Is.EqualTo("Sell"));

            Assert.That(battle.PlaceTower(flame, FirstCell).Success, Is.True);
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            Find<Button>("Pause Button").onClick.Invoke();
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
            owner.OnApplicationPause(true);
            Find<Slider>("Pause SFX Slider").value = .43f;
            Assert.That(command.clip, Is.Null);
            owner.OnApplicationPause(false);
            Assert.That(owner.IsGameplayPaused, Is.True);
            Find<Slider>("Pause Master Slider").value = .79f;
            Assert.That(command.clip.name, Is.EqualTo("Select"));
            Find<Button>("Pause Mute All Button").onClick.Invoke();
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
            Assert.That(owner.ActiveSource.mute, Is.True);
            Assert.That(owner.Catalog.SfxGroup.audioMixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out var master), Is.True);
            Assert.That(master, Is.EqualTo(AudioPreferences.MinimumDecibels).Within(.05f));
            Find<Button>("Pause Mute All Button").onClick.Invoke();
            Assert.That(owner.Preferences.Master, Is.EqualTo(.79f));
            Assert.That(owner.Preferences.Sfx, Is.EqualTo(.43f));
            Assert.That(owner.Catalog.SfxGroup.audioMixer.GetFloat(VeilwardMusicCatalog.SfxVolumeParameter, out var sfx), Is.True);
            Assert.That(sfx, Is.EqualTo(AudioPreferences.ToDecibels(.43f)).Within(.05f));

            Find<Button>("Main Menu Button").onClick.Invoke();
            yield return new WaitUntil(() => Object.FindFirstObjectByType<MainMenuController>() != null);
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
            Find<Button>("Continue Button").onClick.Invoke();
            yield return new WaitUntil(() => Object.FindFirstObjectByType<BattleSceneController>()?.Simulation != null);
            Assert.That(VeilwardMusicPlayer.Instance, Is.SameAs(owner));
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
            Assert.That(AudioPreferences.Load().Sfx, Is.EqualTo(.43f));
        }

        [UnityTest]
        public IEnumerator Audio49_VoiceLimitProtectsCriticalCuesAndIgnoresSimulationTimeScale()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var owner = VeilwardMusicPlayer.Instance;
            var voices = owner.transform.Find("SFX Voices").GetComponents<AudioSource>();
            Assert.That(voices.Length, Is.EqualTo(GameplaySound.VoiceCount));
            Assert.That(voices.All(voice => voice.outputAudioMixerGroup == owner.Catalog.SfxGroup), Is.True);
            owner.OnApplicationFocus(true);
            owner.PlayEffect(SoundCue.FlameShot);
            owner.PlayEffect(SoundCue.FlameShot, alternate: true);
            Assert.That(voices.Count(voice => voice.clip != null), Is.EqualTo(1));
            Assert.That(voices[0].clip.name, Is.EqualTo("FlameShot1"));
            owner.PlayEffect(SoundCue.TideShot);
            owner.PlayEffect(SoundCue.GaleShot);
            owner.PlayEffect(SoundCue.StoneShot);
            owner.PlayEffect(SoundCue.SteamShot);
            Assert.That(voices.Count(voice => voice.clip != null), Is.EqualTo(GameplaySound.CombatVoiceCount));

            Time.timeScale = 2f;
            owner.PlayEffect(SoundCue.StormChain);
            var combatGain = voices.Take(GameplaySound.CombatVoiceCount).Max(voice => voice.volume);
            owner.PlayEffect(SoundCue.SealCast);
            owner.PlayEffect(SoundCue.SealHit);
            owner.PlayEffect(SoundCue.HeartDamage);
            owner.PlayEffect(SoundCue.BossLeak);
            owner.PlayEffect(SoundCue.Defeat);
            var active = voices.Where(voice => voice.clip != null).Select(voice => voice.clip.name).ToArray();
            Assert.That(active, Has.Length.EqualTo(GameplaySound.CombatVoiceCount + 5));
            Assert.That(active, Does.Contain("StormChain").And.Contain("SealCast").And.Contain("SealHit")
                .And.Contain("HeartDamage").And.Contain("BossLeak").And.Contain("Defeat"));
            Assert.That(voices.Take(GameplaySound.CombatVoiceCount).Max(voice => voice.volume), Is.LessThan(combatGain));
            Assert.That(voices.All(voice => voice.pitch == 1f && !voice.loop), Is.True);
            owner.OnApplicationFocus(false);
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
            owner.PlayEffect(SoundCue.Defeat);
            owner.OnApplicationFocus(true);
            Assert.That(voices.All(voice => voice.clip == null), Is.True);
        }

        [UnityTest]
        public IEnumerator Audio49_HeartSignalsOnlyRealLossAndPlaysAlongsideBossAndDefeat()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var shade = new EnemyDefinition(new EnemyDefinitionId("shade"), 100, 8f, 1, 0);
            var boss = new EnemyDefinition(new EnemyDefinitionId(BossHudController.BossId), 100, 8f, 20, 0);
            var sim = InstallAudioWave(battle,
                new WaveSpawnGroup(shade, 1, 0, 1), new WaveSpawnGroup(shade, 1, 0, 1),
                new WaveSpawnGroup(boss, 1, 10, 1));
            var voices = AudioVoices();
            Assert.That(voices.All(voice => voice.clip == null), Is.True, "Initial HP is silent.");
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));

            AdvanceTo(battle, () => sim.State.BaseHealth < 20);
            Assert.That(sim.State.BaseHealth, Is.EqualTo(18));
            var heart = voices.Single(voice => voice.clip != null && voice.clip.name == "HeartDamage");
            heart.panStereo = .9f;
            battle.AdvanceFrame(.04f);
            Assert.That(heart.panStereo, Is.EqualTo(.9f), "A tick without HP loss does not replay the clip.");

            AdvanceTo(battle, () => sim.State.Phase == BattlePhase.Defeat);
            Assert.That(sim.State.BaseHealth, Is.Zero);
            Assert.That(heart.panStereo, Is.Zero, "A fatal loss retriggers within the debounce interval.");
            Assert.That(ActiveClipNames(voices), Does.Contain("BossLeak").And.Contain("Defeat").And.Contain("HeartDamage"));
        }

        [UnityTest]
        public IEnumerator Audio49_FileContinueAndCheckpointRestoreDoNotPlayHeartDamage()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Find<Button>("New Game Button").onClick.Invoke();
            yield return new WaitUntil(() => Object.FindFirstObjectByType<BattleSceneController>()?.Simulation != null);
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(battle.GetComponent<ElementChoiceController>().SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            var checkpoint = AbilityBossTrace.Envelope(battle.Simulation, WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId);
            checkpoint.state.baseHealth -= 3;
            var controller = battle.GetComponent<BattleCheckpointController>();
            controller.RestoreCheckpoint(checkpoint);
            battle.AdvanceFrame(.05f);
            battle.AdvanceFrame(.05f);
            Assert.That(battle.Simulation.State.BaseHealth, Is.EqualTo(checkpoint.state.baseHealth));
            Assert.That(ActiveClipNames(AudioVoices()), Is.Empty);
            Assert.That(controller.SaveCurrentState(), Is.True);
            battle.ReturnToMenu();
            yield return new WaitUntil(() => Object.FindFirstObjectByType<MainMenuController>() != null);
            Find<Button>("Continue Button").onClick.Invoke();
            yield return new WaitUntil(() => Object.FindFirstObjectByType<BattleSceneController>()?.Simulation != null);
            yield return null;
            Assert.That(Object.FindFirstObjectByType<BattleSceneController>().Simulation.State.BaseHealth,
                Is.EqualTo(checkpoint.state.baseHealth));
            Assert.That(ActiveClipNames(AudioVoices()), Is.Empty);
        }

        [UnityTest]
        public IEnumerator Audio49_SealRejectionIsSilentAndTerminalCastKeepsBothVoices()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            battle.enabled = false;
            var boss = new EnemyDefinition(new EnemyDefinitionId(BossHudController.BossId), 100, .3f, 20, 0);
            var sim = InstallAudioWave(battle, new WaveSpawnGroup(boss, 1, 0, 1));
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            battle.AdvanceFrame(0f); // После ResetPresentation пропускается первый кадр.
            AdvanceTo(battle, () => sim.State.Enemies.Count == 1);
            var ability = battle.GetComponent<AbilityController>();
            var target = sim.Path.GetPosition(sim.State.Enemies[0].DistanceAlongPath);
            var rejected = battle.DispatchAbility(ability,
                new CastAbilityCommand(AbilityDefinitionId.RiftSeal, target, sim.State.WaveIndex, sim.State.Tick - 1,
                    sim.AbilityState.NextCastSequence));
            Assert.That(rejected.Succeeded, Is.False);
            var voices = AudioVoices();
            Assert.That(ActiveClipNames(voices), Does.Not.Contain("SealCast").And.Not.Contain("SealHit"));

            Assert.That(ability.BeginPreview() && ability.SelectTarget(target) && ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.TotalAppliedHpLoss, Is.EqualTo(100));
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(ActiveClipNames(voices), Does.Contain("SealCast").And.Not.Contain("SealHit"));
            for (var i = 0; i < 3; i++) battle.AdvanceFrame(.04f);
            Assert.That(ActiveClipNames(voices), Does.Not.Contain("SealHit"));
            battle.AdvanceFrame(.02f);
            Assert.That(ActiveClipNames(voices), Does.Contain("SealCast").And.Contain("SealHit")
                .And.Contain("BossDeath").And.Contain("Victory"));
        }

        [UnityTest]
        public IEnumerator Seal158_CastAndDamageAccentStayDistinctAtBothBattleSpeeds(
            [Values(1, 2)] int speed, [Values(false, true)] bool pauseBeforeLongFrame)
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            battle.enabled = false;
            var shade = new EnemyDefinition(new EnemyDefinitionId("shade"), 1000, .3f, 20, 0);
            var sim = InstallAudioWave(battle, new WaveSpawnGroup(shade, 2, 0, 1));
            if (speed == 2) Assert.That(battle.TryToggleBattleSpeed(), Is.True);
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            AdvanceTo(battle, () => sim.State.Enemies.Count == 2);
            var ability = battle.GetComponent<AbilityController>();
            var target = sim.Path.GetPosition(sim.State.Enemies[0].DistanceAlongPath);
            var voices = AudioVoices();

            Assert.That(ability.BeginPreview() && ability.SelectTarget(target), Is.True);
            ability.CancelPreview();
            Assert.That(ability.BeginPreview() && ability.SelectTarget(new PathPosition(0, 1)), Is.True);
            Assert.That(ability.Status, Is.EqualTo("NoTargets"));
            Assert.That(ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.Succeeded, Is.False);
            Assert.That(sim.AbilityState.CooldownRemainingTicks, Is.Zero);
            Assert.That(sim.AbilityState.NextCastSequence, Is.EqualTo(1));
            Assert.That(battle.GetComponentsInChildren<AbilityEffectView>(), Is.Empty);
            Assert.That(ActiveClipNames(voices), Does.Not.Contain("SealCast").And.Not.Contain("SealHit"));

            // Событие без применённого урона проверяем на границе потребителя.
            var cast = new AbilityCastEvent(sim.State.Tick, 0, AbilityDefinitionId.RiftSeal, 1, target,
                sim.AbilityDefinition.Radius, 0);
            typeof(BattleSceneController).GetMethod("PlayAbilityCast", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(battle, new object[] { cast, Array.Empty<DamageResolvedEvent>() });
            Assert.That(ActiveClipNames(voices), Does.Contain("SealCast").And.Not.Contain("SealHit"));
            Assert.That(battle.GetComponentsInChildren<AbilityEffectView>().Single().Hit, Is.Null);

            Assert.That(ability.BeginPreview() && ability.SelectTarget(target) && ability.ConfirmPreview(), Is.True);
            ability.DispatchIntent();
            Assert.That(ability.LastCast?.TotalAppliedHpLoss, Is.Positive);
            var castClip = voices.Single(voice => voice.clip != null && voice.clip.name == "SealCast").clip;
            Assert.That(castClip.length, Is.LessThan(AbilityEffectView.HitDelay));

            var sparks = battle.GetComponentsInChildren<AbilityEffectView>().Where(effect => effect.Hit.HasValue)
                .Select(effect => effect.GetComponentInChildren<LineRenderer>()).ToArray();
            Assert.That(sparks.Length, Is.EqualTo(ability.LastCast.Value.HitCount));
            for (var i = 0; i < 3; i++) battle.AdvanceFrame(.04f);
            Assert.That(sparks.All(line => !line.enabled), Is.True);
            Assert.That(ActiveClipNames(voices), Does.Not.Contain("SealHit"));

            if (pauseBeforeLongFrame)
            {
                var pause = battle.GetComponent<BattlePauseController>();
                pause.Pause();
                battle.AdvanceFrame(.20f);
                Assert.That(pause.Resume(), Is.True);
                battle.AdvanceFrame(.20f); // Штатный пропуск первого кадра после Resume.
                Assert.That(sparks.All(line => !line.enabled), Is.True);
                Assert.That(ActiveClipNames(voices), Does.Not.Contain("SealHit"));
            }

            battle.AdvanceFrame(pauseBeforeLongFrame ? .20f : .02f);
            Assert.That(sparks.All(line => line.enabled), Is.True);

            var hitClip = voices.Single(voice => voice.clip != null && voice.clip.name == "SealHit").clip;
            Assert.That(hitClip.length, Is.LessThan(AbilityEffectView.HitDelay));
            var pcm = new float[hitClip.samples * hitClip.channels];
            Assert.That(hitClip.GetData(pcm, 0), Is.True);
            var onset = Array.FindIndex(pcm, sample => Mathf.Abs(sample) > .015f);
            Assert.That(onset, Is.InRange(0, Mathf.RoundToInt(.004f * hitClip.frequency * hitClip.channels)));
            battle.AdvanceFrame(.20f);
            Assert.That(sparks.All(line => !line.enabled), Is.True);
        }

        private static BattleSimulation InstallAudioWave(BattleSceneController battle, params WaveSpawnGroup[] groups)
        {
            var production = battle.Simulation;
            var sim = new BattleSimulation(production.Grid.Map, production.Path, new[] { new WaveDefinition(groups) },
                production.TowerCatalog, 20, 150, 20, production.ReactionCatalog, null, AbilityDefinition.RiftSeal);
            typeof(BattleSceneController).GetField("_simulation", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(battle, sim);
            battle.GetComponent<BattleCheckpointController>().Configure(null, sim, "audio-test");
            battle.ResetPresentation();
            return sim;
        }

        private static void AdvanceTo(BattleSceneController battle, Func<bool> reached)
        {
            for (var i = 0; i < 400 && !reached(); i++) battle.AdvanceFrame(.04f);
            Assert.That(reached(), Is.True, "Expected simulation transition did not occur.");
        }

        private static AudioSource[] AudioVoices() =>
            VeilwardMusicPlayer.Instance.transform.Find("SFX Voices").GetComponents<AudioSource>();

        private static string[] ActiveClipNames(AudioSource[] voices) =>
            voices.Where(voice => voice.clip != null).Select(voice => voice.clip.name).ToArray();

        [UnityTest]
        public IEnumerator Ar1b01_ColdStartAppliesPersistedNonDefaultVolumeToAudioMixerWithoutUiInteraction()
        {
            // Persist a non-zero volume distinct from AudioPreferences.DefaultMusic (0.70f)
            // and a distinct Master level before cold-booting MainMenu with zero UI interaction.
            const float persistedMaster = 0.85f;
            const float persistedMusic = 0.35f;
            new AudioPreferences(persistedMaster, persistedMusic, false).Save();

            if (VeilwardMusicPlayer.Instance != null)
            {
                Object.Destroy(VeilwardMusicPlayer.Instance.gameObject);
                yield return null;
            }

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            Assert.That(owner, Is.Not.Null);
            Assert.That(owner.IsMixerSynchronized, Is.True, "Mixer parameters must synchronize on Start/Update.");
            Assert.That(owner.ActiveSource.isPlaying, Is.True);
            Assert.That(owner.ActiveSource.mute, Is.False);

            var mixer = owner.Catalog.MusicGroup.audioMixer;
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out var actualMusicDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out var actualMasterDb), Is.True);
            Assert.That(actualMusicDb, Is.EqualTo(AudioPreferences.ToDecibels(persistedMusic)).Within(0.05f),
                "Cold boot must apply persisted non-default MusicVolume to AudioMixer without touching UI.");
            Assert.That(actualMasterDb, Is.EqualTo(AudioPreferences.ToDecibels(persistedMaster)).Within(0.05f),
                "Cold boot must apply persisted MasterVolume to AudioMixer.");

            // Scene transfer (Awake of incoming scene's music host) must defer SetFloat to Update and preserve values.
            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(owner.IsMixerSynchronized, Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out actualMusicDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out actualMasterDb), Is.True);
            Assert.That(actualMusicDb, Is.EqualTo(AudioPreferences.ToDecibels(persistedMusic)).Within(0.05f));
            Assert.That(actualMasterDb, Is.EqualTo(AudioPreferences.ToDecibels(persistedMaster)).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator Ar1b03_SceneRoutingSingleOwnerCrossfadeAndWaveContinuity()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            var owner = VeilwardMusicPlayer.Instance;
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.MenuMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);
            Assert.That(owner.ActiveSource.loop, Is.True);
            Assert.That(owner.ActiveSource.outputAudioMixerGroup, Is.SameAs(owner.Catalog.MusicGroup));

            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(VeilwardMusicPlayer.Instance, Is.SameAs(owner));
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // Wait through crossfade completion and confirm outgoing source is cleanly stopped.
            var startUnscaled = Time.unscaledTime;
            while (Time.unscaledTime - startUnscaled < VeilwardMusicPlayer.CrossfadeSeconds + 0.15f)
            {
                yield return null;
            }
            Assert.That(owner.SecondarySource.isPlaying, Is.False);
            Assert.That(owner.SecondarySource.volume, Is.EqualTo(0f).Within(0.001f));
            Assert.That(owner.ActiveSource.volume, Is.EqualTo(1f).Within(0.01f));

            // Confirm starting element, build tower, run wave 1 -> WaveComplete -> Wave 2 without restarting music.
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();
            yield return null;

            var beforeBuildSamples = owner.ActiveSource.timeSamples;
            Assert.That(battle.PlaceTower(new TowerDefinitionId("flame"), FirstCell).Success, Is.True);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(beforeBuildSamples), "Building must not restart Combat music.");

            var beforeWaveSamples = owner.ActiveSource.timeSamples;
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var sim = battle.Simulation;
            for (var tick = 0; tick < 5000 && sim.State.Phase == BattlePhase.Combat; tick++) sim.Step();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(sim.State.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(beforeWaveSamples), "Wave completion must not restart Combat music.");

            Assert.That(battle.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // Return to MainMenu -> MenuMusic, then Continue -> BattleMusic, always <= 1 owner & <= 2 sources.
            Find<Button>("Pause Button").onClick.Invoke();
            yield return null;
            Find<Button>("Main Menu Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.MenuMusic));

            Find<Button>("Continue Button").onClick.Invoke();
            yield return null;
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(owner.ActiveSource.clip, Is.SameAs(owner.Catalog.BattleMusic));
        }

        [UnityTest]
        public IEnumerator Ar1b03_InterruptedCrossfadeRapidReversalsAndPauseResumePreserveGainContinuity()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            yield return new WaitForSecondsRealtime(0.15f);

            // 1. Rapid Menu -> Battle -> Menu mid-crossfade reversal.
            var menuSource = owner.ActiveSource;
            Assert.That(menuSource.clip, Is.SameAs(owner.Catalog.MenuMusic));
            owner.RequestTrack(MusicTrack.Battle);
            var battleSource = owner.ActiveSource;
            Assert.That(battleSource, Is.Not.SameAs(menuSource));
            Assert.That(owner.IsCrossfading, Is.True);

            var t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 0.25f)
            {
                yield return null;
            }

            Assert.That(owner.IsCrossfading, Is.True);
            var menuVolBeforeReversal = menuSource.volume;
            var battleVolBeforeReversal = battleSource.volume;
            var menuSamplesBeforeReversal = menuSource.timeSamples;
            Assert.That(menuVolBeforeReversal, Is.InRange(0.25f, 0.96f));
            Assert.That(battleVolBeforeReversal, Is.InRange(0.20f, 0.90f));
            Assert.That(menuSamplesBeforeReversal, Is.GreaterThan(0));

            // Reverse back to Menu while crossfade is still active.
            owner.RequestTrack(MusicTrack.Menu);
            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            Assert.That(owner.ActiveSource, Is.SameAs(menuSource), "Mid-crossfade reversal must reuse the already-playing Menu source.");
            Assert.That(menuSource.isPlaying, Is.True);
            Assert.That(battleSource.isPlaying, Is.True, "Previous active Battle source must fade out smoothly instead of being cut.");
            Assert.That(menuSource.timeSamples, Is.GreaterThanOrEqualTo(menuSamplesBeforeReversal),
                "Reversing mid-crossfade must not restart MenuMusic from sample 0.");
            Assert.That(Mathf.Abs(menuSource.volume - menuVolBeforeReversal), Is.LessThan(0.02f),
                "MenuMusic gain must stay continuous at reversal instant.");
            Assert.That(Mathf.Abs(battleSource.volume - battleVolBeforeReversal), Is.LessThan(0.02f),
                "BattleMusic gain must stay continuous at reversal instant.");

            var prevMenuVol = menuSource.volume;
            var prevBattleVol = battleSource.volume;
            var finishStart = Time.unscaledTime;
            while (Time.unscaledTime - finishStart < VeilwardMusicPlayer.CrossfadeSeconds + 0.15f)
            {
                yield return null;
                Assert.That(menuSource.volume, Is.GreaterThanOrEqualTo(prevMenuVol - 0.005f), "Menu gain must rise monotonically.");
                Assert.That(battleSource.volume, Is.LessThanOrEqualTo(prevBattleVol + 0.005f), "Battle gain must decay monotonically.");
                Assert.That(Mathf.Abs(menuSource.volume - prevMenuVol), Is.LessThan(0.22f));
                Assert.That(Mathf.Abs(battleSource.volume - prevBattleVol), Is.LessThan(0.22f));
                prevMenuVol = menuSource.volume;
                prevBattleVol = battleSource.volume;
            }
            Assert.That(owner.IsCrossfading, Is.False);
            Assert.That(menuSource.volume, Is.EqualTo(1f).Within(0.01f));
            Assert.That(battleSource.isPlaying, Is.False);
            Assert.That(battleSource.volume, Is.EqualTo(0f).Within(0.001f));

            // 2. Rapid Battle -> Menu -> Battle reversal + Pause/Resume mid-crossfade.
            owner.RequestTrack(MusicTrack.Battle);
            var settleStart = Time.unscaledTime;
            while (Time.unscaledTime - settleStart < VeilwardMusicPlayer.CrossfadeSeconds + 0.15f)
            {
                yield return null;
            }
            Assert.That(owner.CurrentTrack, Is.EqualTo(MusicTrack.Battle));
            Assert.That(owner.IsCrossfading, Is.False);
            yield return new WaitForSecondsRealtime(0.15f);

            var activeBattle = owner.ActiveSource;
            owner.RequestTrack(MusicTrack.Menu);
            var incomingMenu = owner.ActiveSource;
            t0 = Time.unscaledTime;
            while (Time.unscaledTime - t0 < 0.22f)
            {
                yield return null;
            }

            var battleVolBeforeBack = activeBattle.volume;
            var menuVolBeforeBack = incomingMenu.volume;
            var battleSamplesBeforeBack = activeBattle.timeSamples;

            owner.RequestTrack(MusicTrack.Battle);
            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(owner.ActiveSource, Is.SameAs(activeBattle), "Reverse Battle->Menu->Battle must reuse playing Battle source.");
            Assert.That(activeBattle.timeSamples, Is.GreaterThanOrEqualTo(battleSamplesBeforeBack));
            Assert.That(Mathf.Abs(activeBattle.volume - battleVolBeforeBack), Is.LessThan(0.02f));
            Assert.That(Mathf.Abs(incomingMenu.volume - menuVolBeforeBack), Is.LessThan(0.02f));

            // Pause mid-crossfade: both sources freeze sample positions and gains.
            yield return new WaitForSecondsRealtime(0.12f);
            Assert.That(owner.IsCrossfading, Is.True);
            owner.SetGameplayPaused(true);
            yield return null;
            Assert.That(activeBattle.isPlaying, Is.False);
            Assert.That(incomingMenu.isPlaying, Is.False);
            // Allow at most one in-flight 1024-sample DSP buffer (~21 ms) to settle before verifying zero drift.
            yield return new WaitForSecondsRealtime(0.05f);
            var frozenBattleVol = activeBattle.volume;
            var frozenMenuVol = incomingMenu.volume;
            var frozenBattleSamples = activeBattle.timeSamples;
            var frozenMenuSamples = incomingMenu.timeSamples;

            yield return new WaitForSecondsRealtime(0.22f);
            Assert.That(activeBattle.isPlaying, Is.False);
            Assert.That(incomingMenu.isPlaying, Is.False);
            Assert.That(activeBattle.volume, Is.EqualTo(frozenBattleVol).Within(0.001f), "Crossfade gain must stay frozen during Pause.");
            Assert.That(incomingMenu.volume, Is.EqualTo(frozenMenuVol).Within(0.001f), "Outgoing crossfade gain must stay frozen during Pause.");
            Assert.That(activeBattle.timeSamples, Is.EqualTo(frozenBattleSamples));
            Assert.That(incomingMenu.timeSamples, Is.EqualTo(frozenMenuSamples));

            // Resume mid-crossfade: both sources resume seamlessly without gain jump and finish cleanly.
            owner.SetGameplayPaused(false);
            yield return null;
            Assert.That(activeBattle.isPlaying, Is.True);
            Assert.That(incomingMenu.isPlaying, Is.True);
            Assert.That(Mathf.Abs(activeBattle.volume - frozenBattleVol), Is.LessThan(0.15f));
            Assert.That(Mathf.Abs(incomingMenu.volume - frozenMenuVol), Is.LessThan(0.15f));

            var resumeWait = Time.unscaledTime;
            while (Time.unscaledTime - resumeWait < VeilwardMusicPlayer.CrossfadeSeconds + 0.15f)
            {
                yield return null;
            }
            AssertSingleOwnerAndBoundedSources(MusicTrack.Battle);
            Assert.That(owner.IsCrossfading, Is.False);
            Assert.That(activeBattle.volume, Is.EqualTo(1f).Within(0.01f));
            Assert.That(incomingMenu.isPlaying, Is.False);
            Assert.That(incomingMenu.volume, Is.EqualTo(0f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator Ar1b04_PauseBackgroundFocusLossTwoXAndResultDucking()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();
            Assert.That(owner, Is.Not.Null);
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            var choice = battle.GetComponent<ElementChoiceController>();
            Assert.That(choice.SelectOption("flame"), Is.True);
            Find<Button>("Confirm Element Button").onClick.Invoke();

            // 1. Verify the production speed control leaves music tempo and pitch intact.
            var cp = battle.Simulation.ExportCheckpoint();
            yield return new WaitForSecondsRealtime(0.15f);
            Find<Button>("Battle Speed Button").onClick.Invoke();
            Assert.That(battle.BattleSpeed, Is.EqualTo(2));
            Assert.That(battle.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            var t0 = Time.realtimeSinceStartup;
            var audio0 = owner.ActiveSource.time;
            yield return new WaitForSecondsRealtime(0.45f);
            var realElapsed = Time.realtimeSinceStartup - t0;
            var audioElapsed = owner.ActiveSource.time - audio0;
            Assert.That(owner.ActiveSource.pitch, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(audioElapsed / realElapsed, Is.InRange(0.75f, 1.25f),
                $"Music must progress at ~1x real time at battle speed ×2 (audio={audioElapsed:F3}s, real={realElapsed:F3}s).");
            TestContext.WriteLine(FormattableString.Invariant($"Music at battle speed ×2: {audioElapsed / realElapsed:F3}×, pitch {owner.ActiveSource.pitch:F3}."));

            // 2. Manual Pause freezes music sample position; background return does not auto-resume.
            pause.Pause();
            yield return null;
            Assert.That(owner.IsGameplayPaused, Is.True);
            Assert.That(owner.IsEffectivelyPaused, Is.True);
            Assert.That(owner.ActiveSource.isPlaying, Is.False);
            // Allow at most one in-flight 1024-sample DSP buffer (~21 ms) to settle before verifying zero drift.
            yield return new WaitForSecondsRealtime(0.05f);
            var pausedSamples = owner.ActiveSource.timeSamples;

            yield return new WaitForSecondsRealtime(0.20f);
            Assert.That(owner.ActiveSource.timeSamples, Is.EqualTo(pausedSamples), "Paused music must stay frozen.");

            pause.OnApplicationPause(true);
            owner.OnApplicationPause(true);
            yield return null;
            pause.OnApplicationPause(false);
            pause.OnApplicationFocus(true);
            owner.OnApplicationPause(false);
            owner.OnApplicationFocus(true);
            yield return null;
            Assert.That(pause.IsPaused, Is.True, "Background return must not clear latched pause.");
            Assert.That(owner.ActiveSource.isPlaying, Is.False, "Background return must not resume music while user-paused.");

            // Mute while paused -> Resume preserves Mute and resumes sample position.
            owner.SetPreferences(owner.Preferences.WithMuted(true), save: false);
            Assert.That(pause.Resume(), Is.True);
            yield return null;
            Assert.That(owner.ActiveSource.isPlaying, Is.True);
            Assert.That(owner.ActiveSource.mute, Is.True, "Resume must not clear user Mute.");
            owner.SetPreferences(owner.Preferences.WithMuted(false), save: false);
            Assert.That(owner.ActiveSource.mute, Is.False);
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(owner.ActiveSource.timeSamples, Is.GreaterThan(pausedSamples));

            // 3. Defeat terminal result smoothly ducks BattleMusic, and returning to MainMenu preserves
            //    outgoing effective gain without an instant jump while smoothly bringing MenuMusic up to 1.0.
            var sim = battle.Simulation;
            cp.phase = BattlePhase.Defeat;
            cp.baseHealth = 0;
            sim.RestoreCheckpoint(cp);
            yield return null;

            yield return VerifySmoothResultDuckAndReturnToMenu(owner, battle, "Defeat");
        }

        [UnityTest]
        public IEnumerator Ar1b04_VictoryResultDuckAndReturnToMenuPreservesOutgoingGainAndRampsSmoothly()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            Assert.That(owner, Is.Not.Null);
            Assert.That(owner.ActiveSource.isPlaying, Is.True);

            // Drive a genuine deterministic 8-wave Victory on the active BattleSimulation.
            var run = new AbilityBossTrace.Run(battle.Simulation, BossMissionScript.Load("flame"));
            run.Play();
            Assert.That(battle.Simulation.State.Phase, Is.EqualTo(BattlePhase.Victory));
            yield return null;

            yield return VerifySmoothResultDuckAndReturnToMenu(owner, battle, "Victory");
        }

        [UnityTest]
        public IEnumerator Ar1b05_MainMenuAndPauseMusicControlsPersistAndBlockModalRaycasts()
        {
            const float customMaster = 0.85f;
            new AudioPreferences(customMaster, AudioPreferences.DefaultMusic, false).Save();

            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            var mixer = owner.Catalog.MusicGroup.audioMixer;
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.SfxVolumeParameter, out var initialSfxDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out var masterDb), Is.True);
            Assert.That(masterDb, Is.EqualTo(AudioPreferences.ToDecibels(customMaster)).Within(0.05f));

            var menuPanel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Assert.That(menuPanel, Is.Not.Null);
            Assert.That(menuPanel.IsOpen, Is.False);

            menuPanel.OpenButton.onClick.Invoke();
            yield return null;
            Assert.That(menuPanel.IsOpen, Is.True);

            // Raycast over New Game Button must be blocked by Music Settings Overlay.
            Canvas.ForceUpdateCanvases();
            var newGameRect = (RectTransform)Find<Button>("New Game Button").transform;
            var pt = RectTransformUtility.WorldToScreenPoint(null, newGameRect.TransformPoint(newGameRect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pt }, hits);
            Assert.That(hits.Select(h => h.gameObject.name), Does.Contain("Music Settings Overlay"));
            Assert.That(hits[0].gameObject.name, Is.Not.EqualTo("New Game Button"));

            menuPanel.VolumeSlider.value = 0.42f;
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("42%"));
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out var musicDb), Is.True);
            Assert.That(musicDb, Is.EqualTo(AudioPreferences.ToDecibels(0.42f)).Within(0.05f));

            // Music Mute must affect only MusicVolume and music AudioSources, never MasterVolume or SfxVolume.
            menuPanel.MuteButton.onClick.Invoke();
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("Muted"));
            Assert.That(owner.ActiveSource.mute, Is.True);
            Assert.That(owner.SecondarySource.mute, Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out musicDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out masterDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.SfxVolumeParameter, out var sfxDb), Is.True);
            Assert.That(musicDb, Is.EqualTo(AudioPreferences.MinimumDecibels).Within(0.05f), "Music Mute must silence MusicVolume.");
            Assert.That(masterDb, Is.EqualTo(AudioPreferences.ToDecibels(customMaster)).Within(0.05f),
                "Music Mute must NOT alter MasterVolume so future SFX routing remains independent.");
            Assert.That(sfxDb, Is.EqualTo(initialSfxDb).Within(0.05f), "Music Mute must NOT alter SfxVolume.");

            menuPanel.MuteButton.onClick.Invoke();
            yield return null;
            Assert.That(Find<Text>("Music Volume Value").text, Is.EqualTo("42%"));
            Assert.That(owner.ActiveSource.mute, Is.False);
            Assert.That(owner.SecondarySource.mute, Is.False);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out musicDb), Is.True);
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MasterVolumeParameter, out masterDb), Is.True);
            Assert.That(musicDb, Is.EqualTo(AudioPreferences.ToDecibels(0.42f)).Within(0.05f));
            Assert.That(masterDb, Is.EqualTo(AudioPreferences.ToDecibels(customMaster)).Within(0.05f));

            menuPanel.CloseButton.onClick.Invoke();
            yield return null;
            Assert.That(menuPanel.IsOpen, Is.False);
            Assert.That(AudioPreferences.Load().Music, Is.EqualTo(0.42f).Within(0.005f));

            // Enter Battle, open Pause, verify synced 42%, change to 64%, close Pause and verify persistence.
            Find<Button>("New Game Button").onClick.Invoke();
            yield return null;
            yield return null;

            Find<Button>("Pause Button").onClick.Invoke();
            yield return null;
            var pausePanel = Object.FindFirstObjectByType<MusicSettingsPanel>();
            Assert.That(pausePanel, Is.Not.Null);
            Assert.That(pausePanel.VolumeSlider.value, Is.EqualTo(0.42f).Within(0.005f));
            Assert.That(Find<Text>("Pause Music Value").text, Is.EqualTo("42%"));

            pausePanel.VolumeSlider.value = 0.64f;
            yield return null;
            Assert.That(Find<Text>("Pause Music Value").text, Is.EqualTo("64%"));
            Assert.That(mixer.GetFloat(VeilwardMusicCatalog.MusicVolumeParameter, out musicDb), Is.True);
            Assert.That(musicDb, Is.EqualTo(AudioPreferences.ToDecibels(0.64f)).Within(0.05f));

            Find<Button>("Resume Button").onClick.Invoke();
            yield return null;
            Assert.That(AudioPreferences.Load().Music, Is.EqualTo(0.64f).Within(0.005f));

            // Ensure checkpoint file contains no audio settings.
            if (File.Exists(_store.PrimaryPath))
            {
                var cpText = File.ReadAllText(_store.PrimaryPath);
                Assert.That(cpText, Does.Not.Contain("Veilward.Audio"));
                Assert.That(cpText, Does.Not.Contain("MusicVolume"));
            }
        }

        [UnityTest]
        public IEnumerator Ar1b02_RealUnityAudioSourceWrapsImportedVorbisAcrossSeamsWithPauseNearSeam()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            var owner = VeilwardMusicPlayer.Instance;
            Assert.That(owner, Is.Not.Null);
            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var pause = battle.GetComponent<BattlePauseController>();

            // Test BOTH BattleMusic and MenuMusic real imported Vorbis Streaming clips across loop seams via AudioRenderer.
            foreach (var track in new[] { MusicTrack.Battle, MusicTrack.Menu })
            {
                owner.RequestTrack(track, restartIfSame: true);
                // Let crossfade settle and Streaming Vorbis decoder warm up before seeking near the seam.
                var settle = Time.unscaledTime;
                while ((owner.IsCrossfading || owner.ActiveSource.timeSamples == 0) && Time.unscaledTime - settle < 1.5f)
                {
                    yield return null;
                }

                var source = owner.ActiveSource;
                var clip = source.clip;
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming));

                var channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
                var prevCaptureRate = Time.captureFramerate;

                // Seam 1: seek 0.50s before seam and pump until real AudioSource wraps into cycle 2 (wall-clock bounded).
                source.time = clip.length - 0.50f;
                var rendererStarted = false;
                try
                {
                    Time.captureFramerate = 30;
                    rendererStarted = AudioRenderer.Start();
                    Assert.That(rendererStarted, Is.True, "AudioRenderer.Start() must succeed in Editor PlayMode.");

                    var prevSamples = source.timeSamples;
                    var seam1Samples = new List<float>(48000 * 3);
                    var wrapped1 = false;
                    var postWrapFrames = 0;
                    var seam1Deadline = Time.realtimeSinceStartup + 2.5f;
                    while (Time.realtimeSinceStartup < seam1Deadline)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, seam1Samples);
                        var curSamples = source.timeSamples;
                        if (!wrapped1 && curSamples < prevSamples && prevSamples > clip.samples / 2)
                        {
                            wrapped1 = true;
                        }
                        else if (wrapped1 && ++postWrapFrames >= 8)
                        {
                            break;
                        }

                        prevSamples = curSamples;
                    }

                    Assert.That(wrapped1, Is.True, $"{track}: AudioSource did not wrap across Seam 1 (last={prevSamples}/{clip.samples}).");
                    Assert.That(source.isPlaying, Is.True, $"{track}: AudioSource stopped after Seam 1.");
                    AssertAudioHealthy(seam1Samples, $"{track} Seam 1");
                }
                finally
                {
                    if (rendererStarted) AudioRenderer.Stop();
                    rendererStarted = false;
                    Time.captureFramerate = prevCaptureRate;
                }

                // Seam 2: seek 0.35s before seam, Pause (verify digital silence), then Resume across Seam 2.
                source.time = clip.length - 0.35f;
                try
                {
                    Time.captureFramerate = 30;
                    rendererStarted = AudioRenderer.Start();
                    Assert.That(rendererStarted, Is.True, "AudioRenderer.Start() must succeed for Seam 2.");

                    yield return null;
                    var dummy = new List<float>();
                    CaptureFrameSamples(channels, dummy);

                    pause.Pause();
                    yield return null;
                    var pausedBuf = new List<float>();
                    for (var frame = 0; frame < 4; frame++)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, pausedBuf);
                    }
                    var pausedPeak = pausedBuf.Count > 0 ? pausedBuf.Max(Mathf.Abs) : 0f;
                    Assert.That(pausedPeak, Is.LessThan(0.005f), $"{track}: Pause near seam must silence Unity audio output.");

                    var prevResumeSamples = source.timeSamples;
                    Assert.That(pause.Resume(), Is.True);
                    var seam2Samples = new List<float>(48000 * 3);
                    var wrapped2 = false;
                    var postWrapFrames = 0;
                    var seam2Deadline = Time.realtimeSinceStartup + 2.5f;
                    while (Time.realtimeSinceStartup < seam2Deadline)
                    {
                        yield return null;
                        CaptureFrameSamples(channels, seam2Samples);
                        var curSamples = source.timeSamples;
                        if (!wrapped2 && curSamples < prevResumeSamples && prevResumeSamples > clip.samples / 2)
                        {
                            wrapped2 = true;
                        }
                        else if (wrapped2 && ++postWrapFrames >= 8)
                        {
                            break;
                        }

                        prevResumeSamples = curSamples;
                    }

                    Assert.That(wrapped2, Is.True, $"{track}: AudioSource did not wrap across Seam 2 after Pause/Resume (last={prevResumeSamples}/{clip.samples}).");
                    Assert.That(source.isPlaying, Is.True, $"{track}: AudioSource stopped after Seam 2.");
                    AssertAudioHealthy(seam2Samples, $"{track} Seam 2 (after Pause/Resume)");
                }
                finally
                {
                    if (rendererStarted) AudioRenderer.Stop();
                    Time.captureFramerate = prevCaptureRate;
                }
            }
        }

        [UnityTest]
        public IEnumerator Ar1b06_ActiveMusicPreservesDeterministicFlameVictoryTrace()
        {
            yield return SceneManager.LoadSceneAsync("Battle");
            yield return null;
            yield return null;

            Assert.That(VeilwardMusicPlayer.Instance, Is.Not.Null);
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.isPlaying, Is.True);

            var battle = Object.FindFirstObjectByType<BattleSceneController>();
            var field = typeof(BattleSceneController).GetField("scenario",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var config = (BattleScenarioConfig)field.GetValue(battle);
            var run1 = new AbilityBossTrace.Run(config.CreateSimulation(), BossMissionScript.Load("flame"));
            var run2 = new AbilityBossTrace.Run(config.CreateSimulation(), BossMissionScript.Load("flame"));
            run1.Play();
            run2.Play();

            Assert.That(run1.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run2.sim.State.Phase, Is.EqualTo(BattlePhase.Victory));
            Assert.That(run1.sim.State.Tick, Is.EqualTo(run2.sim.State.Tick));
            Assert.That(run1.sim.State.Gold, Is.EqualTo(run2.sim.State.Gold));
            Assert.That(run1.sim.State.Kills, Is.EqualTo(run2.sim.State.Kills));
            Assert.That(run1.sim.State.BaseHealth, Is.EqualTo(run2.sim.State.BaseHealth));
            Assert.That(VeilwardMusicPlayer.Instance.ActiveSource.isPlaying, Is.True);
        }

        private static IEnumerator VerifySmoothResultDuckAndReturnToMenu(
            VeilwardMusicPlayer owner,
            BattleSceneController battle,
            string phaseLabel)
        {
            Assert.That(owner.IsResultDucked, Is.True, $"{phaseLabel}: terminal phase must activate result ducking.");
            var waitStart = Time.unscaledTime;
            while (Time.unscaledTime - waitStart < VeilwardMusicPlayer.ResultDuckFadeSeconds + 0.25f)
            {
                yield return null;
            }

            Assert.That(owner.CurrentDuckGain, Is.EqualTo(VeilwardMusicPlayer.ResultDuckGain).Within(0.03f),
                $"{phaseLabel}: BattleMusic must smoothly reach ResultDuckGain.");
            var outgoingBattle = owner.ActiveSource;
            var preExitBattleGain = outgoingBattle.volume;
            Assert.That(outgoingBattle.isPlaying, Is.True);
            Assert.That(preExitBattleGain, Is.EqualTo(VeilwardMusicPlayer.ResultDuckGain).Within(0.03f));

            battle.ReturnToMenu();
            yield return null;

            AssertSingleOwnerAndBoundedSources(MusicTrack.Menu);
            Assert.That(owner.IsResultDucked, Is.False);
            Assert.That(owner.CurrentTrack, Is.EqualTo(MusicTrack.Menu));
            Assert.That(owner.CurrentDuckGain, Is.LessThan(0.85f),
                $"{phaseLabel}: _duckGain must ramp smoothly instead of snapping immediately to 1.0 on ReturnToMenu.");

            var incomingMenu = owner.ActiveSource;
            Assert.That(incomingMenu, Is.Not.SameAs(outgoingBattle));
            Assert.That(incomingMenu.clip, Is.SameAs(owner.Catalog.MenuMusic));
            Assert.That(outgoingBattle.volume, Is.LessThanOrEqualTo(preExitBattleGain + 0.015f),
                $"{phaseLabel}: outgoing ducked BattleMusic must preserve its effective gain without jumping up.");

            var prevOutgoing = outgoingBattle.volume;
            var prevIncoming = incomingMenu.volume;
            var totalRamp = Mathf.Max(VeilwardMusicPlayer.CrossfadeSeconds, VeilwardMusicPlayer.ResultDuckFadeSeconds) + 0.25f;
            var rampStart = Time.unscaledTime;
            while (Time.unscaledTime - rampStart < totalRamp)
            {
                yield return null;
                Assert.That(outgoingBattle.volume, Is.LessThanOrEqualTo(prevOutgoing + 0.005f),
                    $"{phaseLabel}: outgoing BattleMusic must decay monotonically without spikes.");
                Assert.That(outgoingBattle.volume, Is.LessThanOrEqualTo(preExitBattleGain + 0.015f),
                    $"{phaseLabel}: outgoing BattleMusic must never exceed its ducked pre-exit gain.");
                Assert.That(incomingMenu.volume, Is.GreaterThanOrEqualTo(prevIncoming - 0.005f),
                    $"{phaseLabel}: incoming MenuMusic must rise smoothly toward target volume.");
                prevOutgoing = outgoingBattle.volume;
                prevIncoming = incomingMenu.volume;
            }

            Assert.That(owner.CurrentDuckGain, Is.EqualTo(1f).Within(0.01f),
                $"{phaseLabel}: _duckGain must finish smoothly at 1.0 in MainMenu.");
            Assert.That(incomingMenu.volume, Is.EqualTo(1f).Within(0.01f),
                $"{phaseLabel}: MenuMusic must reach full target volume.");
            Assert.That(outgoingBattle.isPlaying, Is.False,
                $"{phaseLabel}: outgoing BattleMusic must stop cleanly after crossfade.");
            Assert.That(outgoingBattle.volume, Is.EqualTo(0f).Within(0.001f));
        }

        private static void CaptureFrameSamples(int channels, List<float> sink)
        {
            var count = AudioRenderer.GetSampleCountForCaptureFrame();
            if (count <= 0) return;
            using var buffer = new NativeArray<float>(count * channels, Allocator.Temp);
            if (AudioRenderer.Render(buffer))
            {
                for (var i = 0; i < buffer.Length; i++) sink.Add(buffer[i]);
            }
        }

        private static void AssertAudioHealthy(List<float> samples, string label)
        {
            Assert.That(samples.Count, Is.GreaterThan(1000), $"{label}: expected rendered audio samples.");
            var peak = 0f;
            var sumSq = 0.0;
            for (var i = 0; i < samples.Count; i++)
            {
                var v = samples[i];
                Assert.That(float.IsFinite(v), Is.True, $"{label}: non-finite sample at {i}.");
                var av = Mathf.Abs(v);
                if (av > peak) peak = av;
                sumSq += (double)v * v;
            }

            var rms = Math.Sqrt(sumSq / samples.Count);
            var rmsDb = 20.0 * Math.Log10(Math.Max(1e-12, rms));
            Assert.That(peak, Is.LessThan(0.995f), $"{label}: digital clipping detected (peak={peak:F4}).");
            Assert.That(rmsDb, Is.GreaterThan(-45.0), $"{label}: unexpectedly silent audio (rms={rmsDb:F2} dBFS).");
        }

        private static void AssertSingleOwnerAndBoundedSources(MusicTrack expectedTrack)
        {
            var owners = Object.FindObjectsByType<VeilwardMusicPlayer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(owners.Length, Is.EqualTo(1), "Must maintain strictly one VeilwardMusicPlayer owner.");
            Assert.That(owners[0].CurrentTrack, Is.EqualTo(expectedTrack));
            Assert.That(owners[0].SourceCount, Is.LessThanOrEqualTo(VeilwardMusicPlayer.MaxMusicSources));
            var effects = owners[0].transform.Find("SFX Voices").GetComponents<AudioSource>();
            Assert.That(effects.Length, Is.EqualTo(GameplaySound.VoiceCount));
            Assert.That(effects.All(source => source.outputAudioMixerGroup == owners[0].Catalog.SfxGroup), Is.True);
            var allSources = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            CollectionAssert.AreEquivalent(effects.Concat(owners[0].GetComponents<AudioSource>()), allSources,
                "No zombie or duplicate AudioSources may exist.");
        }

        private static T Find<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(v => v.name == name);
    }
}
