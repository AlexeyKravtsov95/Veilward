using UnityEngine;
using UnityEngine.UI;
using Veilward.Domain;
namespace Veilward.Presentation
{
    public sealed class BossHudController : MonoBehaviour
    {
        public const string BossId = "rift-warden";
        [SerializeField] private BattleSceneController battle;
        [SerializeField] private BattlePlacementController placement;
        [SerializeField] private GameObject panel;
        [SerializeField] private Text noticeText;
        [SerializeField] private Text healthText;
        [SerializeField] private Image healthFill;
        [SerializeField] private EnemyInspectorController inspector;
        [SerializeField] private Button inspectButton;
        [SerializeField] private EnemyStatusBadgePair badges;
        private EnemyState _tracked;
        private BattleSimulation _session;
        private bool? _reachedHeart;
        private EnemyDefinition _displayedDefinition;
        private int _displayedHealth = -2;
        private int _displayedArmor;
        private BattlePhase _displayedPhase;
        private bool? _displayedReachedHeart;
        private UiLanguage? _displayedLanguage;
        public string Notice => noticeText.text;
        public string Health => healthText.text;
        public bool HealthVisible => healthText.gameObject.activeSelf;
        public EnemyId? BadgeOwner { get; private set; }
        public int VisibleBadgeCount => IsVisible ? badges.VisibleCount : 0;
        internal bool IsVisible => panel.activeInHierarchy;
        internal RectTransform PanelRect => panel.GetComponent<RectTransform>();
        private void OnEnable()
        {
            if (UnityEngine.Application.isPlaying) UiStrings.LanguageChanged += Refresh;
        }

        private void OnDisable() => UiStrings.LanguageChanged -= Refresh;

        private void Start()
        {
            if (battle == null || panel == null || noticeText == null || healthText == null || healthFill == null ||
                inspector == null || inspectButton == null || badges == null)
                throw new System.InvalidOperationException("Boss HUD requires all scene references.");
            inspectButton.onClick.AddListener(Inspect);
            Refresh();
        }
        private void OnDestroy()
        {
            if (inspectButton != null) inspectButton.onClick.RemoveListener(Inspect);
        }

        private void Inspect()
        {
            Refresh();
            if (BadgeOwner.HasValue) inspector.Select(BadgeOwner.Value);
        }

        internal void ResetView() { _tracked = null; _session = null; _reachedHeart = null; Refresh(); }
        public void Refresh()
        {
            var s = battle != null ? battle.Simulation : null;
            if (s != _session) { _session = s; _tracked = null; _reachedHeart = null; _displayedDefinition = null; }
            if (s == null) { RefreshBadges(null, null); panel.SetActive(false); return; }
            var wave = s.Waves[s.State.WaveIndex];
            EnemyDefinition definition = null;
            for (var i = 0; i < wave.Schedule.Count; i++)
                if (wave.Schedule[i].Enemy.Id.Value == BossId)
                { definition = wave.Schedule[i].Enemy; break; }
            var building = s.State.Phase == BattlePhase.Preparation && placement != null && placement.ShowsBuildDrawer;
            panel.SetActive(definition != null && !battle.IsPaused && !building);
            EnemyState boss = null;
            if (definition != null)
            {
                for (var i = 0; i < s.State.Enemies.Count; i++)
                {
                    var enemy = s.State.Enemies[i];
                    if (enemy.Definition.Id.Value == BossId && enemy.IsAlive) { boss = enemy; break; }
                }
            }
            RefreshBadges(s, s.State.Phase == BattlePhase.Combat ? boss : null);
            if (definition == null) return;
            if (boss != null) _tracked = boss;
            else if (_tracked != null)
            {
                _reachedHeart = _tracked.IsAlive;
                _tracked = null;
            }
            healthText.gameObject.SetActive(boss != null);
            healthFill.transform.parent.gameObject.SetActive(boss != null);
            var hp = boss != null ? boss.Health : -1;
            var armor = boss?.EffectiveArmor ?? -1;
            if (_displayedDefinition == definition && _displayedHealth == hp && _displayedArmor == armor &&
                _displayedPhase == s.State.Phase &&
                _displayedReachedHeart == _reachedHeart && _displayedLanguage == UiStrings.Language) return;
            _displayedDefinition = definition;
            _displayedHealth = hp;
            _displayedArmor = armor;
            _displayedPhase = s.State.Phase;
            _displayedReachedHeart = _reachedHeart;
            _displayedLanguage = UiStrings.Language;
            if (boss != null)
            {
                healthText.text = UiStrings.Format("boss.stats", boss.Health, definition.MaxHealth, armor);
                healthFill.rectTransform.anchorMax = new Vector2((float)boss.Health / definition.MaxHealth, 1);
                noticeText.text = UiStrings.Format("boss.active", definition.LeakDamage);
            }
            else if (_reachedHeart is bool reachedHeart)
                noticeText.text = reachedHeart ? UiStrings.Format("boss.reached_heart", definition.LeakDamage)
                    : UiStrings.Format("boss.reward", definition.Reward);
            else if (s.State.Phase == BattlePhase.Victory) noticeText.text = UiStrings.Get("boss.defeated");
            else if (s.State.Phase == BattlePhase.Defeat) noticeText.text = UiStrings.Get("boss.heart_fell");
            else noticeText.text = UiStrings.Format("boss.incoming", definition.MaxHealth, definition.LeakDamage);
        }

        private void RefreshBadges(BattleSimulation simulation, EnemyState boss)
        {
            BadgeOwner = boss?.Id;
            inspectButton.interactable = boss != null && battle.CanAcceptInput(BattleInputOwner.Inspector);
            var presentation = battle != null ? battle.Presentation : null;
            badges.Display(boss == null ? default : EnemyStatusView.Describe(boss, simulation.State.Tick,
                simulation.ReactionCatalog, presentation.GetMemory(boss.Id), presentation.ActiveTime));
        }
    }
}
