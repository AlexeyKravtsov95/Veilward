using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;

namespace Veilward.Presentation
{
    // Компактная неблокирующая реплика лиса в фазе подготовки перед первой волной после New Game.
    // Показывается один раз за новую игру, не мешает выбору клеток и строительству, скрывается при старте волны или клике.
    public sealed class OpeningFoxBannerController : MonoBehaviour
    {
        public const string OpeningLine =
            "Разлом захватил ворота. Если Тени доберутся до Сердца, им откроется путь к людям. Поставь духов вдоль дороги.";

        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text messageText;
        [SerializeField] private Button dismissButton;

        private bool _eligibleForNewGameIntro;
        private bool _dismissed;

        public bool IsVisible => panel != null && panel.activeInHierarchy;
        public bool HasBeenDismissed => _dismissed;
        public string Message => messageText != null ? messageText.text : string.Empty;

        private void Awake()
        {
            if (messageText != null)
            {
                messageText.text = OpeningLine;
            }
            if (dismissButton != null)
            {
                dismissButton.onClick.AddListener(Dismiss);
            }
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (dismissButton != null)
            {
                dismissButton.onClick.RemoveListener(Dismiss);
            }
        }

        public void ConfigureSession(bool isNewGame)
        {
            _eligibleForNewGameIntro = isNewGame;
            _dismissed = !isNewGame;
            if (messageText != null)
            {
                messageText.text = OpeningLine;
            }
            Refresh();
        }

        public void NotifyWaveStarted()
        {
            _dismissed = true;
            Refresh();
        }

        public void Dismiss()
        {
            _dismissed = true;
            Refresh();
        }

        public void Refresh()
        {
            if (panel == null) return;
            var sim = battle != null ? battle.Simulation : null;
            if (!_eligibleForNewGameIntro || _dismissed || sim == null)
            {
                panel.SetActive(false);
                return;
            }

            var state = sim.State;
            // Показываем только в фазе подготовки перед 1-й волной, после закрытия стартового выбора стихии.
            if (state.WaveIndex != 0 || state.Phase != BattlePhase.Preparation)
            {
                _dismissed = true;
                panel.SetActive(false);
                return;
            }

            var elementChoiceOpen = state.ElementProgression.PendingChoiceId != "none";
            var topDrawerOpen = placement != null && placement.ShowsBuildDrawer && placement.BuildDrawerAtTop;
            var shouldShow = !battle.IsPaused && !elementChoiceOpen && !topDrawerOpen;
            panel.SetActive(shouldShow);
        }
    }
}
