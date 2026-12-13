using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;

namespace Veilward.Presentation
{
    public sealed class EnemyInspectorController : MonoBehaviour
    {
        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text detailsText;
        [SerializeField] private Button closeButton;
        private readonly StringBuilder _text = new StringBuilder(512);
        private long _displayedTick = -1;
        private UiLanguage _displayedLanguage;
        public EnemyId? SelectedEnemyId { get; private set; }
        public string Details => detailsText != null ? detailsText.text : string.Empty;

        private void Start()
        {
            if (battle == null || placement == null || worldCamera == null || panel == null || detailsText == null || closeButton == null)
                throw new System.InvalidOperationException("Enemy inspector requires all scene references.");
            closeButton.onClick.AddListener(Close);
            Close();
        }
        private void OnDestroy() { if (closeButton != null) closeButton.onClick.RemoveListener(Close); }
        private void LateUpdate() => Refresh();

        public bool Select(EnemyId id)
        {
            if (!battle.CanAcceptInput(BattleInputOwner.Inspector)) return false;
            var enemy = Find(id);
            if (enemy == null) return false;
            placement.ClearSelection();
            SelectedEnemyId = id;
            _displayedTick = -1;
            DockPanelAwayFrom(enemy);
            Refresh();
            return true;
        }

        private void DockPanelAwayFrom(EnemyState enemy)
        {
            if (panel == null || worldCamera == null || battle?.Simulation == null) return;
            var rect = panel.transform as RectTransform;
            if (rect == null) return;
            var anchor = InspectionAnchor(enemy, battle.GetFlyingBody(enemy.Id));
            var onLeftHalf = worldCamera.WorldToViewportPoint(anchor).x < .5f;
            if (onLeftHalf)
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
                rect.anchoredPosition = new Vector2(-122f, 10f);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = new Vector2(10f, 10f);
            }
        }
        public bool TrySelectAt(Vector2 screenPosition)
        {
            if (!battle.CanAcceptInput(BattleInputOwner.Inspector)) return false;
            var enemies = battle.Simulation.State.Enemies;
            const float tapRadiusSquared = 32f * 32f;
            EnemyState nearest = null;
            var best = float.PositiveInfinity;
            for (var i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i]; if (!enemy.IsAlive) continue;
                var flyingBody = battle.GetFlyingBody(enemy.Id);
                var screen = worldCamera.WorldToScreenPoint(InspectionAnchor(enemy, flyingBody));
                if (screen.z <= 0) continue;
                var distance = ((Vector2)screen - screenPosition).sqrMagnitude;
                if (distance >= tapRadiusSquared && !HitsFlyingBody(flyingBody, screenPosition)) continue;
                if (distance < best || (distance == best && nearest != null && enemy.Id.Value < nearest.Id.Value))
                { nearest = enemy; best = distance; }
            }
            return nearest != null && Select(nearest.Id);
        }
        private Vector3 InspectionAnchor(EnemyState enemy, SpriteRenderer flyingBody)
        {
            if (flyingBody != null) return flyingBody.bounds.center;
            var position = battle.Simulation.Path.GetPosition(enemy.DistanceAlongPath);
            position = battle.ProjectEnemyPosition(enemy.Id, position);
            return new Vector3(position.X, .6f, position.Y);
        }

        private bool HitsFlyingBody(SpriteRenderer flyingBody, Vector2 screenPosition)
        {
            if (flyingBody == null) return false;
            // Плоскость спрайта движется вместе со взмахом, подъёмом и наклоном.
            var pose = flyingBody.transform;
            var ray = worldCamera.ScreenPointToRay(screenPosition);
            if (!new Plane(pose.forward, pose.position).Raycast(ray, out var distance)) return false;
            var local = pose.InverseTransformPoint(ray.GetPoint(distance));
            var bounds = flyingBody.localBounds;
            return local.x >= bounds.min.x && local.x <= bounds.max.x &&
                   local.y >= bounds.min.y && local.y <= bounds.max.y;
        }

        public void Close()
        {
            if (battle != null && !battle.CanAcceptInput(BattleInputOwner.Inspector)) return;
            ClearSelection();
        }
        internal void ClearSelection()
        {
            SelectedEnemyId = null;
            _displayedTick = -1;
            if (panel != null) panel.SetActive(false);
            if (detailsText != null) detailsText.text = string.Empty;
            if (placement != null) placement.SuppressPointerForCurrentFrame();
        }
        public void Refresh()
        {
            var enemy = SelectedEnemyId.HasValue ? Find(SelectedEnemyId.Value) : null;
            if (enemy == null) { if (SelectedEnemyId.HasValue) ClearSelection(); return; }
            panel.SetActive(!battle.IsPaused && !placement.IsSellConfirmationVisible);
            var state = battle.Simulation.State;
            if (_displayedTick == state.Tick && _displayedLanguage == UiStrings.Language) return;
            _displayedTick = state.Tick;
            _displayedLanguage = UiStrings.Language;
            _text.Clear();
            var enemyName = UiStrings.Get(enemy.Definition.Id.Value switch
            {
                BossHudController.BossId => "enemy.rift_warden",
                BattleScenarioConfig.ArmoredShadeId => "enemy.armored_shade",
                BattleScenarioConfig.SwarmId => "enemy.swarm",
                BattleScenarioConfig.FlyerId => "enemy.flyer",
                _ => "enemy.shade"
            });
            // Числа обновляются на каждом тике. Типизированные Append обходятся без упаковки и массива аргументов.
            _text.Append(enemyName).Append(UiStrings.Get("enemy.inspect.health")).Append(enemy.Health)
                .Append('/').Append(enemy.Definition.MaxHealth)
                .Append(UiStrings.Get("enemy.inspect.armor")).Append(enemy.EffectiveArmor).Append('\n');

            _text.Append(UiStrings.Get("enemy.inspect.effects"));
            if (enemy.Statuses.Count == 0) _text.Append(UiStrings.Get("enemy.inspect.none"));
            for (var i = 0; i < enemy.Statuses.Count; i++)
            {
                var status = enemy.Statuses[i];
                if (i == 2 || i == 4) _text.Append('\n');
                else if (i != 0) _text.Append(UiStrings.Get("common.detail_separator"));
                _text.Append(TowerDisplay.StatusName(status.Kind)).Append(' ').Append(status.Power)
                    .Append(" (").Append(FormatSeconds(status.RemainingTicks))
                    .Append(UiStrings.Get("enemy.inspect.seconds")).Append(')');
            }
            var steam = ReactionPresentationState.Cooldown(enemy, ReactionKind.Steam, state.Tick, battle.Simulation.ReactionCatalog);
            var storm = ReactionPresentationState.Cooldown(enemy, ReactionKind.Storm, state.Tick, battle.Simulation.ReactionCatalog);
            _text.AppendFormat(UiStrings.Culture, UiStrings.Get("enemy.inspect.reactions"),
                ReactionCooldown(steam), ReactionCooldown(storm));
            var memory = battle.Presentation.GetMemory(enemy.Id);
            Append(memory?.Steam);
            Append(memory?.Storm);
            if (memory == null) _text.Append(UiStrings.Get("enemy.inspect.no_reactions"));
            var text = _text.ToString();
            if (detailsText.text != text) detailsText.text = text;
        }

        private static string FormatSeconds(long ticks) =>
            (ticks / (float)SimulationTiming.TicksPerSecond).ToString("0.#", UiStrings.Culture);

        private static string ReactionCooldown(long ticks) => ticks == 0
            ? UiStrings.Get("enemy.inspect.ready")
            : FormatSeconds(ticks) + UiStrings.Get("enemy.inspect.seconds");

        private void Append(ReactionExplanation? explanation)
        {
            if (!explanation.HasValue) return;
            var e = explanation.Value;
            var cause = e.Reaction.TriggerKind == ReactionTriggerKind.Intrinsic ? UiStrings.Get("enemy.inspect.innate") :
                ReactionExplanation.PairName(e.Reaction.Kind);
            var hits = UiStrings.Get(e.HitCount == 1 ? "enemy.inspect.hit.single" : "enemy.inspect.hit.plural");
            _text.Append(ReactionExplanation.Name(e.Reaction.Kind)).Append(UiStrings.Get("common.detail_separator"))
                .Append(cause).Append('\n').Append(e.HitCount).Append(hits).Append(e.AppliedHpLoss)
                .Append(UiStrings.Get("enemy.inspect.hp_lost")).Append('\n');
        }

        private EnemyState Find(EnemyId id)
        {
            if (battle.Simulation == null) return null;
            var enemies = battle.Simulation.State.Enemies;
            for (var i = 0; i < enemies.Count; i++) if (enemies[i].Id == id && enemies[i].IsAlive) return enemies[i];
            return null;
        }
    }
}
