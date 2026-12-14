using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    public sealed class OpeningFoxBannerController : MonoBehaviour
    {
        private static readonly GridCoordinate FirstBuildCell = new GridCoordinate(-1, -1);
        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text messageText;
        [SerializeField] private Button dismissButton;

        private TutorialProgressStore _store;
        private TutorialProgress _progress;
        private bool _guiding;
        private bool _sawReaction;
        private int _reactionWave = -1;
        private bool _legacyIntro;
        private bool _onRight;
        private string _shownHint, _dismissedHint;
        private readonly HashSet<string> _dismissed = new();
        private readonly List<TowerDefinition> _checkedLevels = new();
        private BattleState _checkedState;
        private int _checkedGold;
        private bool _canSpend;
#if UNITY_EDITOR
        internal int SpendChecks { get; private set; }
#endif
        private bool UsesBlessings => _store != null && battle.Simulation?.Blessings != null;
        private int _hintFontSize;
        private UiLanguage _shownLanguage;

        public bool IsVisible => panel != null && panel.activeInHierarchy;
        public string Message => messageText != null ? messageText.text : string.Empty;
        internal bool CanManageTutorial => _store != null;
        internal bool IsGuiding => _guiding;
        internal bool IsTutorialInProgress => _progress == TutorialProgress.InProgress;

        internal bool TryGetFirstBuildCell(BattleGrid grid, out GridCoordinate cell)
        {
            var state = battle.Simulation.State;
            cell = state.ElementProgression.AllowsEvolution ? new GridCoordinate(-2, 0) : FirstBuildCell;
            return _guiding && _dismissedHint != "tutorial.build" && !_dismissed.Contains("blessing.road") && state.WaveIndex == 0 &&
                state.Phase == BattlePhase.Preparation && state.Towers.Count == 0 &&
                state.ElementProgression.PendingChoiceId == "none" && grid.Map.Contains(cell) &&
                grid.GetState(cell) == GridCellState.Available;
        }

        private void Awake()
        {
            if (dismissButton != null) dismissButton.onClick.AddListener(Dismiss);
            if (panel != null) panel.SetActive(false);
            if (messageText != null) _hintFontSize = messageText.fontSize;
        }

        private void OnDestroy()
        {
            if (dismissButton != null) dismissButton.onClick.RemoveListener(Dismiss);
        }

        internal void ConfigureSession(WaveCheckpointStore store, string contentId, bool continuing)
        {
            if (store == null || !WaveCheckpointCompatibility.IsSanctuaryWithTutorial(contentId))
            {
                _legacyIntro = !continuing;
                return;
            }

            _store = new TutorialProgressStore(store.RootDirectory);
            _progress = _store.Read();
            if (UsesBlessings) _store.ReadDismissed(_dismissed);
            if (_progress == TutorialProgress.Unrecorded)
                Record(continuing ? TutorialProgress.Skipped : TutorialProgress.InProgress);

            _guiding = _progress == TutorialProgress.InProgress ||
                (continuing && _progress == TutorialProgress.Completed);
            _sawReaction = _progress == TutorialProgress.Completed;
        }

        internal void ManageTutorial()
        {
            if (!CanManageTutorial || !battle.IsPaused) return;
            if (IsTutorialInProgress || (UsesBlessings && _guiding))
            {
                Record(TutorialProgress.Skipped);
                _guiding = false;
            }
            else
            {
                _guiding = !_guiding;
                if (_guiding)
                {
                    _dismissed.Clear();
                    if (UsesBlessings) SaveDismissed();
                    _sawReaction = false;
                    _reactionWave = -1;
                }
            }

            _dismissedHint = null;
            Refresh();
        }

        internal void ObserveReaction(ReactionEvent reaction)
        {
            if (!_guiding || _sawReaction || reaction.TriggerKind != ReactionTriggerKind.StatusPair) return;

            _sawReaction = true;
            _reactionWave = battle.Simulation.State.WaveIndex;
            if (IsTutorialInProgress) Record(TutorialProgress.Completed);
        }

        private void Record(TutorialProgress progress)
        {
            _progress = progress;
            if (!_store.TryWrite(progress))
                Debug.LogWarning("Не удалось сохранить состояние обучения Sanctuary.");
        }

        private void SaveDismissed()
        {
            if (!_store.TryWriteDismissed(_dismissed))
                Debug.LogWarning("Не удалось сохранить скрытые подсказки Святилища.");
        }

        public void Dismiss()
        {
            _dismissedHint = _shownHint;
            if (UsesBlessings && _shownHint != null && _dismissed.Add(_shownHint)) SaveDismissed();
            if (_legacyIntro) _legacyIntro = false;
            Refresh();
        }

        public void Refresh()
        {
            if (panel == null) return;
            var state = battle.Simulation?.State;
            var hint = state == null ? null : HintFor(state);
            var onRight = _guiding && state != null && state.WaveIndex + 1 == state.WaveCount;
            if (onRight || _onRight) PositionBanner((RectTransform)panel.transform, onRight);
            _onRight = onRight;
            var changedHint = _shownHint != hint;
            if (changedHint)
            {
                _shownHint = hint;
                _dismissedHint = null;
            }
            if (hint != null && (changedHint || _shownLanguage != UiStrings.Language))
            {
                _shownLanguage = UiStrings.Language;
                messageText.fontSize = hint == "battle.opening_fox" ? 11 : _hintFontSize;
                messageText.text = UiStrings.Get(hint);
            }

            var topDrawerOpen = placement != null && placement.ShowsBuildDrawer && placement.BuildDrawerAtTop;
            panel.SetActive(hint != null && hint != _dismissedHint && !_dismissed.Contains(hint) && !battle.IsPaused &&
                battle.ActiveModalOwner == BattleInputOwner.None && !topDrawerOpen);
        }

        internal static void PositionBanner(RectTransform banner, bool onRight)
        {
            // Справа оставляем 8 единиц до кнопки скорости: отступ 10 и кнопка шириной 64.
            const float rightInset = 82;
            // Панель босса начинается в 10 единицах от левого края и занимает 246.
            const float bossRightEdge = 256;
            var anchor = onRight ? Vector2.one : Vector2.up;
            if (banner.pivot != anchor)
                banner.anchorMin = banner.anchorMax = banner.pivot = anchor;

            var position = new Vector2(10, -60);
            if (onRight)
            {
                var safeWidth = ((RectTransform)banner.parent).rect.width;
                var fitsBesideBoss = safeWidth >= bossRightEdge + 8 + banner.rect.width + rightInset;
                position = new Vector2(-rightInset, fitsBesideBoss ? -72 : -128);
            }
            if (banner.anchoredPosition != position) banner.anchoredPosition = position;
        }

        private bool CanBuild(BattleState state)
        {
            var sim = battle.Simulation;
            var map = sim.Grid.Map;
            var catalog = sim.TowerCatalog.Archetypes;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (!catalog[i].ShowInCatalog || catalog[i].Levels[0].Price > state.Gold) continue;
                for (int x = map.Origin.X; x < map.Origin.X + map.Width; x++)
                for (int y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
                    if (sim.Grid.GetState(new GridCoordinate(x, y)) == GridCellState.Available) return true;
                break;
            }
            return false;
        }

        private bool ShowSpendingHint(BattleState state)
        {
            if (battle.IsPaused || _dismissed.Contains("blessing.spend") ||
                battle.ActiveModalOwner != BattleInputOwner.None) return false;

            // Загрузка заменяет состояние. В подготовке меняются деньги, состав и уровни башен.
            var towers = state.Towers;
            bool same = state == _checkedState && state.Gold == _checkedGold && towers.Count == _checkedLevels.Count;
            for (int i = 0; same && i < towers.Count; i++)
                same = towers[i].Definition == _checkedLevels[i];
            if (same) return _canSpend;

            _checkedState = state;
            _checkedGold = state.Gold;
            _checkedLevels.Clear();
            for (int i = 0; i < towers.Count; i++) _checkedLevels.Add(towers[i].Definition);
            _canSpend = CanSpend(state);
            return _canSpend;
        }

        private bool CanSpend(BattleState state)
        {
#if UNITY_EDITOR
            SpendChecks++;
#endif
            if (CanBuild(state)) return true;
            var sim = battle.Simulation;
            for (int i = 0; i < state.Towers.Count; i++)
            {
                var tower = state.Towers[i];
                var levels = sim.TowerCatalog.Get(tower.Definition.Id).Levels;
                if (tower.Level < levels.Count && levels[tower.Level].Price <= state.Gold) return true;
                for (int k = 0; k < TowerRecipe.Active.Count; k++)
                    if (sim.TryPreviewEvolution(tower.Id, TowerRecipe.Active[k].Result, out var offer) && offer.Available)
                        return true;
            }
            return false;
        }

        private string HintFor(BattleState state)
        {
            if (state.Phase == BattlePhase.Preparation && battle.ShowsFlyerIntroduction(state.WaveIndex))
                return "battle.hint.flyer";
            if (!_guiding)
                return _legacyIntro && state.WaveIndex == 0 && state.Phase == BattlePhase.Preparation &&
                    state.ElementProgression.PendingChoiceId == "none" ? "battle.opening_fox" : null;

            var wave = state.WaveIndex + 1;
            if (UsesBlessings && state.Phase == BattlePhase.Preparation)
            {
                if (wave == state.WaveCount) return ShowSpendingHint(state) ? "blessing.spend" : null;
                if (wave == battle.Simulation.Blessings.Wave) return "blessing.once";
                if (wave == 1 && state.Towers.Count == 0) return "blessing.road";
                if (wave <= 2)
                {
                    bool pair = false;
                    for (int i = 0; i < state.Towers.Count; i++)
                    for (int j = i + 1; j < state.Towers.Count; j++)
                    for (int k = 0; k < TowerRecipe.Active.Count; k++)
                        if (TowerRecipe.Active[k].TryPartner(state.Towers[i].Definition.Id, out var partner) &&
                            partner == state.Towers[j].Definition.Id) pair = true;
                    if (pair) return "blessing.pair";
                    if (wave == 1 && CanBuild(state)) return "blessing.second";
                }
            }
            if (wave == 1 && state.Phase == BattlePhase.Preparation &&
                state.ElementProgression.PendingChoiceId == "none")
            {
                if (state.Towers.Count == 0) return "tutorial.build";
                if (state.ElementProgression.AllowsEvolution && state.Towers.Count < 3)
                {
                    var towers = battle.Simulation.TowerCatalog.Archetypes;
                    for (int i = 0; i < towers.Count; i++)
                        if (towers[i].ShowInCatalog && towers[i].Levels[0].Price <= state.Gold)
                            return "evolution.opening";
                }
                return "tutorial.start_wave";
            }
            if (wave == 1 && state.Phase == BattlePhase.Combat) return "tutorial.seal";
            if (wave == 2 && state.Phase == BattlePhase.Preparation && !state.ElementProgression.AllowsEvolution)
                return "tutorial.manage_tower";
            if (wave == state.WaveCount && state.Phase == BattlePhase.Preparation) return "tutorial.warden";

            if (state.Phase == BattlePhase.Combat && state.WaveIndex == _reactionWave)
                return "tutorial.reaction_done";
            if (state.Phase != BattlePhase.Preparation) return null;

            var progression = state.ElementProgression;
            if (progression.AllowsEvolution)
            {
                // Встроенная реакция гибрида не засчитывается в урок о паре основ.
                if (!_sawReaction) return "evolution.pair";
                return wave == 2 || state.WaveIndex == _reactionWave + 1 ? "evolution.hint" : null;
            }
            if (_sawReaction || wave < 3) return null;
            var hasTide = false;
            for (var i = 0; i < progression.UnlockedElements.Count; i++)
                hasTide |= progression.UnlockedElements[i] == ElementKind.Tide;
            if (!hasTide) return wave is > 3 and <= 6 ? "tutorial.tide_later" : null;

            return progression.StartResonanceId == "flame" ? "tutorial.pair.flame" : "tutorial.pair.gale";
        }
    }
}
