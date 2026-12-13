using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Veilward.Presentation;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Veilward.Tests.PlayMode
{
    internal sealed class SyntheticTouchscreen : IDisposable
    {
        private readonly Touchscreen _device;
#if UNITY_EDITOR
        private readonly InputSettings _settings = InputSystem.settings;
        private readonly InputSettings.BackgroundBehavior _background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode _editorRouting;
        private BattlePauseController _resumedBattle;
        private VeilwardMusicPlayer _focusedAudio;
#endif

        public SyntheticTouchscreen()
        {
#if UNITY_EDITOR
            _background = _settings.backgroundBehavior;
            _editorRouting = _settings.editorInputBehaviorInPlayMode;
            // Синтетическое касание должно попасть в PlayerLoop при любом активном окне Editor.
            _settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            try { _device = InputSystem.AddDevice<Touchscreen>(); }
            catch
            {
                RestoreRouting();
                throw;
            }
        }

        public void Press(Vector2 position, int touchId) => Send(position, touchId, TouchPhase.Began);
        public void Release(Vector2 position, int touchId) => Send(position, touchId, TouchPhase.Ended);

        private void Send(Vector2 position, int touchId, TouchPhase phase) =>
            InputSystem.QueueStateEvent(_device, new TouchState { touchId = touchId, position = position, phase = phase });

        public IEnumerator Tap(BattleSceneController battle, Vector2 position, int touchId)
        {
            RestoreForegroundAfterEditorFocusLoss(battle);
            Press(position, touchId);
            yield return null;
            Release(position, touchId);
            yield return null;
            yield return null;
        }

        public void RestoreForegroundAfterEditorFocusLoss(BattleSceneController battle)
        {
#if UNITY_EDITOR
            if (UnityEngine.Application.isFocused) return;
            // Музыка и эффекты получают уведомление о фокусе отдельно от контроллера боя.
            var audio = VeilwardMusicPlayer.Instance;
            if (audio != null)
            {
                _focusedAudio = audio;
                _focusedAudio.OnApplicationFocus(true);
            }
            if (!battle.IsPaused) return;
            var pause = battle.GetComponent<BattlePauseController>();
            if (pause.CanResume) return;
            // Сценарий моделирует интерактивный бой, поэтому воспроизводим возврат фокуса и Resume.
            pause.OnApplicationFocus(true);
            Assert.That(pause.Resume(), Is.True, "The battle must resume after restoring the editor's lost focus.");
            _resumedBattle = pause;
#endif
        }

        public void Dispose()
        {
            try { InputSystem.RemoveDevice(_device); }
            finally
            {
                RestoreRouting();
#if UNITY_EDITOR
                if (!UnityEngine.Application.isFocused)
                {
                    if (_resumedBattle != null) _resumedBattle.OnApplicationFocus(false);
                    if (_focusedAudio != null) _focusedAudio.OnApplicationFocus(false);
                }
#endif
            }
        }

        private void RestoreRouting()
        {
#if UNITY_EDITOR
            _settings.backgroundBehavior = _background;
            _settings.editorInputBehaviorInPlayMode = _editorRouting;
#endif
        }
    }
}
