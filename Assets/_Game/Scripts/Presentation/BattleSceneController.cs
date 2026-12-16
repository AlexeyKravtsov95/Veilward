using System;
using System.Collections.Generic;
using UnityEngine;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Application = UnityEngine.Application;

namespace Veilward.Presentation
{
    public enum BattleInputOwner { None, Placement, Sell, Inspector, ElementChoice, Ability, Blessing }

    [DefaultExecutionOrder(-100)]
    public sealed class BattleSceneController : MonoBehaviour
    {
        private const float StepSeconds = 1f / SimulationTiming.TicksPerSecond;
        private const float MaxFrameSeconds = 0.25f;
        private const float HeartApproachDistance = 1.65f;
        public const float TowerRootY = .04f;

        [SerializeField] private BattleScenarioConfig scenario;
        [SerializeField] private BattleScenarioConfig bridgeScenario;
        [SerializeField] private BattleScenarioConfig observatoryScenario;
        [SerializeField] private BattleScenarioConfig windGardenScenario;
        [SerializeField] private GameObject windGardenEnvironment;
        [SerializeField] private BattleScenarioConfig mistTerracesScenario;
        [SerializeField] private GameObject mistTerracesEnvironment;
        [SerializeField] private BattleScenarioConfig moonlitRuinsScenario;
        [SerializeField] private GameObject moonlitRuinsEnvironment;
        [SerializeField] private BattleScenarioConfig stormPassScenario;
        [SerializeField] private GameObject stormPassEnvironment;
        [SerializeField] private BattleScenarioConfig sunkenArchiveScenario;
        [SerializeField] private GameObject sunkenArchiveEnvironment;
        [SerializeField] private BattleScenarioConfig crimsonGateScenario;
        [SerializeField] private GameObject crimsonGateEnvironment;
        [SerializeField] private BattleScenarioConfig lastSealScenario;
        [SerializeField] private GameObject lastSealEnvironment;
        [SerializeField] private GameObject sanctuaryEnvironment;
        [SerializeField] private GameObject bridgeEnvironment;
        [SerializeField] private GameObject observatoryEnvironment;
        [SerializeField] private Transform enemyPrefab;
        [SerializeField] private Transform bossPrefab;
        [SerializeField] private Transform inkShadePrefab;
        [SerializeField] private Transform inkArmoredShadePrefab;
        [SerializeField] private Transform inkSwarmPrefab;
        [SerializeField] private Transform inkFlyerPrefab;
        [SerializeField] private Transform inkWardenPrefab;
        [SerializeField] private InkFlameView[] inkFlameLevels;
        [SerializeField] private InkTideView[] inkTideLevels;
        [SerializeField] private InkGaleView[] inkGaleLevels;
        [SerializeField] private InkStoneView[] inkStoneLevels;
        [SerializeField] private InkSteamView[] inkSteamLevels;
        [SerializeField] private InkStormView[] inkStormLevels;
        [SerializeField] private InkHybridView[] inkWildfireLevels;
        [SerializeField] private InkHybridView[] inkMagmaLevels;
        [SerializeField] private Transform towerPrefab;
        [SerializeField] private bool groundTowerArtwork;
        [SerializeField] private UnityEngine.UI.Text hudText;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Material attackBeamMaterial;
        [SerializeField] private Material reactionEffectMaterial;
        [SerializeField] private Material flameProjectileMaterial;
        [SerializeField] private Material flameProjectileCoreMaterial;
        private FlameProjectilePool _flameProjectiles;
        public FlameProjectilePool FlameProjectiles => _flameProjectiles;
        private BasicProjectilePool _basicProjectiles;
        public BasicProjectilePool BasicProjectiles => _basicProjectiles;
        private HybridProjectilePool _hybridProjectiles;
        private EnemyCenterResolver _enemyCenter;
        public HybridProjectilePool HybridProjectiles => _hybridProjectiles;
        [SerializeField] private BattlePauseController pauseController;
        [SerializeField] private BattlePlacementController placementController;
        [SerializeField] private BattleCheckpointController checkpointController;
        [SerializeField] private EnemyInspectorController enemyInspector;
        [SerializeField] private ElementChoiceController elementChoice;
        [SerializeField] private AbilityController abilityController;
        [SerializeField] private BossHudController bossHud;
        [SerializeField] private SealHeartView sealHeart;
        [SerializeField] private SpawnPortalView spawnPortal;
        [SerializeField] private OpeningFoxBannerController openingFoxBanner;
        private readonly AbilityEffectView[] _abilityPool = new AbilityEffectView[AbilityEffectView.CastCapacity + AbilityEffectView.HitCapacity];
        private int _nextAbilityCast;
        private int _nextAbilityHit;
        private readonly BossCueView[] _bossCues = new BossCueView[BossCueView.Capacity];
        private long _bossCueOrder;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;
        [SerializeField] private UnityEngine.UI.Text reactionSummaryText;
        private const int ReactionPoolCapacity = 24;
        private readonly ReactionEffectView[] _reactionPool = new ReactionEffectView[ReactionPoolCapacity];
        private int _nextReactionEffect;
        public ReactionPresentationState Presentation { get; } = new ReactionPresentationState();

        private readonly List<Rect> _healthRects = new List<Rect>(64);
        private const int MaxEnemyTails = 16;
        private readonly List<EnemyModelView> _enemyTails = new List<EnemyModelView>(MaxEnemyTails);
        private readonly Dictionary<EnemyId, EnemyView> _enemyViews = new Dictionary<EnemyId, EnemyView>();
        private readonly Dictionary<TowerId, TowerDefinition> _towerViewDefinitions = new Dictionary<TowerId, TowerDefinition>();
        private readonly Dictionary<TowerId, Transform> _towerViews = new Dictionary<TowerId, Transform>();
        private readonly Dictionary<TowerId, FlameModelBinding> _inkFlameBindings = new Dictionary<TowerId, FlameModelBinding>();
        private readonly List<Rect> _statusRects = new List<Rect>();
        private readonly List<(EnemyId Id, bool Grounded, Vector3? Contact)> _staleEnemies = new List<(EnemyId, bool, Vector3?)>();
        private readonly List<TowerId> _staleTowerIds = new List<TowerId>();
        private readonly List<AttackBeamView> _attackBeams = new List<AttackBeamView>();
        private BattleSimulation _simulation;
        private WaveCheckpointStore _sessionStore;
        private string _battleContentId;
        private bool _campaignSaveAttempted;

        private BattleScenarioConfig NextScenario => CampaignCatalog.MissionIndex(_battleContentId) switch
        {
            0 => bridgeScenario,
            1 => observatoryScenario,
            2 => windGardenScenario,
            3 => mistTerracesScenario,
            4 => moonlitRuinsScenario,
            5 => stormPassScenario,
            6 => sunkenArchiveScenario,
            7 => crimsonGateScenario,
            8 => lastSealScenario,
            _ => null
        };

        private bool HasCampaignVictory => _sessionStore != null && _simulation?.State.Phase == BattlePhase.Victory;
        internal bool WonCampaignFinal => HasCampaignVictory && CampaignCatalog.MissionIndex(_battleContentId) == CampaignCatalog.MissionCount - 1;
        internal bool FinalVictorySaveFailed => WonCampaignFinal && CampaignSaveErrorKey != null;
        internal int? CompletedCampaignStars { get; private set; }
        internal bool OffersNextMission => HasCampaignVictory && NextScenario != null;
        internal string CampaignSaveErrorKey { get; private set; }
        internal bool NextMissionResetFailed { get; private set; }
        private float _accumulator;
        private bool _skipNextDelta;
        private int _observedBaseHealth;

        private BridgeFlyerPlaytest _bridgeTrial;
        internal bool IsBridgeTrial => _bridgeTrial != null;
        internal bool ShowsFlyerIntroduction(int waveIndex) => _bridgeTrial?.HasFlyers == true ||
            (CampaignCatalog.MissionIndex(_battleContentId) == 4 && waveIndex == 2);
        internal bool BridgeTrialComplete => _bridgeTrial != null && _simulation?.State.Phase == BattlePhase.WaveComplete;
        public BattleSimulation Simulation => _simulation;
        public bool IsPaused => pauseController != null && pauseController.IsPaused;
        public int BattleSpeed { get; private set; } = 1;
        public bool IsBattleSpeedAvailable => !BridgeTrialComplete && _simulation?.State.Phase is
            BattlePhase.Preparation or BattlePhase.Combat or BattlePhase.WaveComplete;
        public bool CanToggleBattleSpeed => !_leaving && IsBattleSpeedAvailable && CanAcceptInput();

        public bool TryToggleBattleSpeed()
        {
            if (!CanToggleBattleSpeed) return false;
            BattleSpeed = BattleSpeed == 1 ? 2 : 1;
            return true;
        }
        public SealHeartView SealHeart => sealHeart;
        public SpawnPortalView SpawnPortal => spawnPortal;
        public OpeningFoxBannerController OpeningFoxBanner => openingFoxBanner;

        internal bool BlessingSaveBlocked => checkpointController != null && !checkpointController.LastSaveSucceeded &&
            _simulation?.State.Phase == BattlePhase.WaveComplete && _simulation.Blessings?.Wave == _simulation.State.WaveIndex + 1;

        internal bool ConfirmBlessing(BlessingOffer offer, string id)
        {
            if (_leaving || BlessingSaveBlocked || !CanAcceptInput(BattleInputOwner.Blessing) ||
                !_simulation.AcceptBlessing(offer, id)) return false;
            placementController?.SuppressPointerForCurrentFrame();
            checkpointController?.SaveCurrentState();
            return true;
        }

        public BattleInputOwner ActiveModalOwner
        {
            get
            {
                if (_simulation?.PendingBlessing != null || BlessingSaveBlocked) return BattleInputOwner.Blessing;
                if (_simulation != null && _simulation.State.ElementProgression.PendingChoiceId != "none") return BattleInputOwner.ElementChoice;
                if (abilityController != null && abilityController.HasInputOwnership) return BattleInputOwner.Ability;
                if (placementController != null && placementController.IsSellConfirmationVisible) return BattleInputOwner.Sell;
                if (enemyInspector != null && enemyInspector.SelectedEnemyId.HasValue) return BattleInputOwner.Inspector;
                if (placementController != null && placementController.HasSelection) return BattleInputOwner.Placement;
                return BattleInputOwner.None;
            }
        }

        public bool CanAcceptInput(BattleInputOwner owner = BattleInputOwner.None)
        {
            if (IsPaused || BridgeTrialComplete) return false;
            var activeOwner = ActiveModalOwner;
            // Read-only инспектор может забрать обычный выбор построенной башни.
            // Sell/обязательный выбор стихии не передают ему владение вводом.
            var canInspectSelectedTower = owner == BattleInputOwner.Inspector &&
                activeOwner == BattleInputOwner.Placement && placementController.SelectedTowerId.HasValue;
            return activeOwner == BattleInputOwner.None || activeOwner == owner || canInspectSelectedTower;
        }

        private void Start()
        {
            if (scenario == null)
            {
                throw new InvalidOperationException("Battle scenario reference is required.");
            }

            if (enemyPrefab == null)
            {
                throw new InvalidOperationException("Enemy prefab reference is required.");
            }

            if (towerPrefab == null)
            {
                throw new InvalidOperationException("Tower prefab reference is required.");
            }

            if (hudText == null)
            {
                throw new InvalidOperationException("HUD text reference is required.");
            }

            if (worldCamera == null)
            {
                throw new InvalidOperationException("Battle camera reference is required.");
            }

            if (attackBeamMaterial == null)
            {
                throw new InvalidOperationException("Attack beam material reference is required.");
            }

            _bridgeTrial = BridgeFlyerPlaytest.Consume();
            var session = BattleSessionContext.Consume();
            if (_bridgeTrial != null) session = null;
            _sessionStore = session?.Store;
            if (_bridgeTrial != null || WaveCheckpointCompatibility.IsBridgeContent(session?.ScenarioContentId))
                SelectMission(bridgeScenario, bridgeEnvironment);
            else if (WaveCheckpointCompatibility.IsObservatoryContent(session?.ScenarioContentId))
                SelectMission(observatoryScenario, observatoryEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 3)
                SelectMission(windGardenScenario, windGardenEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 4)
                SelectMission(mistTerracesScenario, mistTerracesEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 5)
                SelectMission(moonlitRuinsScenario, moonlitRuinsEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 6)
                SelectMission(stormPassScenario, stormPassEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 7)
                SelectMission(sunkenArchiveScenario, sunkenArchiveEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 8)
                SelectMission(crimsonGateScenario, crimsonGateEnvironment);
            else if (CampaignCatalog.MissionIndex(session?.ScenarioContentId) == 9)
                SelectMission(lastSealScenario, lastSealEnvironment);
            WaveCheckpointEnvelope checkpoint = null;
            if (session?.Checkpoint != null &&
                !WaveCheckpointCompatibility.TryNormalize(session.Checkpoint,
                    WaveCheckpointCompatibility.IsObservatorySwarmContent(session.ScenarioContentId)
                        ? session.ScenarioContentId : scenario.NewGameContentId, out checkpoint, out _))
                throw new InvalidOperationException("Battle session checkpoint is incompatible.");
            _battleContentId = checkpoint?.scenarioContentId ?? session?.ScenarioContentId ?? scenario.NewGameContentId;
            _simulation = _bridgeTrial?.CreatePreparedBattle(scenario) ??
                (checkpoint == null ? scenario.CreateSessionSimulation(_battleContentId) : scenario.CreateSimulationForCheckpoint(checkpoint));
            if (openingFoxBanner != null)
                openingFoxBanner.ConfigureSession(_sessionStore, session?.ScenarioContentId, checkpoint != null || _bridgeTrial != null);
            if (_flameProjectiles == null)
                _flameProjectiles = new FlameProjectilePool(transform, worldCamera, ProjectileTarget);
            else _flameProjectiles.Clear();
            if (_basicProjectiles == null)
                _basicProjectiles = new BasicProjectilePool(transform, worldCamera, ProjectileTarget);
            else _basicProjectiles.Clear();
            _enemyCenter ??= EnemyCenter;
            if (_hybridProjectiles == null)
                _hybridProjectiles = new HybridProjectilePool(transform,
                    reactionEffectMaterial != null ? reactionEffectMaterial : attackBeamMaterial, ProjectileTarget, _enemyCenter);
            else _hybridProjectiles.Clear();

            for (var i = 0; i < _reactionPool.Length; i++)
            {
                if (_reactionPool[i] != null) { _reactionPool[i].Clear(); continue; }
                var effect = new GameObject("Reaction effect " + i).AddComponent<ReactionEffectView>();
                effect.transform.SetParent(transform, false);
                effect.Initialize(reactionEffectMaterial != null ? reactionEffectMaterial : attackBeamMaterial);
                _reactionPool[i] = effect;
            }
            var sealMaterial = reactionEffectMaterial != null ? reactionEffectMaterial : attackBeamMaterial;
            for (var i = 0; i < _abilityPool.Length; i++)
            {
                if (_abilityPool[i] != null) { _abilityPool[i].Clear(); continue; }
                var effect = new GameObject("Ability effect " + i).AddComponent<AbilityEffectView>();
                effect.transform.SetParent(transform, false);
                effect.Initialize(sealMaterial, i < AbilityEffectView.CastCapacity);
                _abilityPool[i] = effect;
            }
            for (var i = 0; i < _bossCues.Length; i++)
            {
                if (_bossCues[i] != null) { _bossCues[i].Clear(); continue; }
                var cue = new GameObject("Warden cue " + i).AddComponent<BossCueView>();
                cue.transform.SetParent(transform, false);
                cue.Initialize(sealMaterial);
                _bossCues[i] = cue;
            }
            _nextAbilityCast = _nextAbilityHit = 0;
            _bossCueOrder = 0;
            if (checkpointController != null) checkpointController.Restored += ResetPresentation;
            _accumulator = 0f;
            _skipNextDelta = true;
            if (session != null && checkpointController == null)
            {
                throw new InvalidOperationException("Battle checkpoint controller is required for a menu session.");
            }

            if (checkpointController != null)
            {
                checkpointController.Configure(
                    session?.Store,
                    _simulation,
                    _battleContentId,
                    scenario.CreateSimulationForCheckpoint);
                if (session != null)
                {
                    if (session.Checkpoint != null)
                    {
                        checkpointController.RestoreCheckpoint(checkpoint);
                        if (placementController != null)
                        {
                            placementController.CancelSelection();
                        }
                    }
                    else
                    {
                        checkpointController.SaveCurrentState();
                    }
                }
            }

            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(ReturnToMenu);
            _observedBaseHealth = _simulation.State.BaseHealth;
            if (sealHeart != null)
            {
                sealHeart.Face(worldCamera);
                sealHeart.ResetVisuals();
            }
            if (spawnPortal != null)
            {
                spawnPortal.Face(worldCamera);
                spawnPortal.ResetVisuals();
            }
            _observedPhase = _simulation.State.Phase;
            // Синхронный Cast может завершить волну в кадре без fixed Step.
            ObserveBattleProgress();
            SynchronizeViews();
            if (bossHud != null) bossHud.Refresh();
            if (openingFoxBanner != null) openingFoxBanner.Refresh();
            UpdateHud();
        }

        private GameObject _missionEnvironment;

        private void SelectMission(BattleScenarioConfig selectedScenario, GameObject environmentPrefab)
        {
            if (selectedScenario == null || environmentPrefab == null || sanctuaryEnvironment == null)
                throw new InvalidOperationException("The selected mission requires its scenario and environment references.");
            scenario = selectedScenario;
            sanctuaryEnvironment.SetActive(false);
            _missionEnvironment = Instantiate(environmentPrefab);
            sealHeart = _missionEnvironment.GetComponentInChildren<SealHeartView>();
            spawnPortal = _missionEnvironment.GetComponentInChildren<SpawnPortalView>();
        }

        private BattlePhase _observedPhase;

        private void ObservePhaseTransition()
        {
            var phase = _simulation.State.Phase;
            if (phase == _observedPhase) return;
            if (_observedPhase == BattlePhase.Combat) BattleSpeed = 1;
            if (_simulation.PendingBlessing != null)
            {
                placementController?.ClearSelection();
                enemyInspector?.ClearSelection();
                abilityController?.Invalidate();
            }
            _observedPhase = phase;
            switch (phase)
            {
                case BattlePhase.Combat: VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.WaveStart); break;
                case BattlePhase.WaveComplete: VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.WaveEnd); break;
                case BattlePhase.Victory: VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Victory); break;
                case BattlePhase.Defeat: VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Defeat); break;
            }
        }

        private bool _leaving;
        public void RetryBattle()
        {
            if (_leaving || IsPaused ||
                (!BridgeTrialComplete && _simulation?.State.Phase is not (BattlePhase.Victory or BattlePhase.Defeat)))
                return;
            if (HasCampaignVictory && !EnsureCampaignProgressSaved()) return;
            StartFreshBattle(scenario);
        }

        public void StartNextMission()
        {
            if (_leaving || IsPaused || !OffersNextMission) return;
            if (!EnsureCampaignProgressSaved()) return;

            NextMissionResetFailed = !_sessionStore.Delete(out _);
            if (!NextMissionResetFailed) StartFreshBattle(NextScenario);
        }

        private void StartFreshBattle(BattleScenarioConfig selectedScenario)
        {
            _leaving = true;
            _bridgeTrial?.Prepare();
            if (_sessionStore != null)
            {
                var contentId = selectedScenario == scenario &&
                    WaveCheckpointCompatibility.IsObservatorySwarmContent(_battleContentId)
                    ? _battleContentId : SwarmPlaytest.NewGameContentId(selectedScenario);
                BattleSessionContext.SetNewGame(_sessionStore, contentId);
            }
            var scene = gameObject.scene;
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
        }

        private bool EnsureCampaignProgressSaved()
        {
            if (_campaignSaveAttempted && CampaignSaveErrorKey == null) return true;
            _campaignSaveAttempted = true;
            var progress = new CampaignProgressStore(_sessionStore.RootDirectory);
            if (OffersNextMission && !SaveLegacyUnlock(progress))
                CampaignSaveErrorKey = "result.save.unlock_failed";
            else if (!progress.TryRecordVictory(_battleContentId, _simulation.VictoryStars))
                CampaignSaveErrorKey = "result.save.record_failed";
            else
            {
                CampaignSaveErrorKey = null;
                if (WonCampaignFinal) CompletedCampaignStars = progress.GetRewardProgress().Stars;
            }
            return CampaignSaveErrorKey == null;
        }

        private bool SaveLegacyUnlock(CampaignProgressStore progress)
        {
            if (NextScenario == bridgeScenario) return progress.TryUnlockBridge();
            if (NextScenario == observatoryScenario) return progress.TryUnlockObservatory();
            return true;
        }

        private void ObserveBattleProgress()
        {
            if (_leaving) return;
            ObservePhaseTransition();
            // Сохраняем прежний чекпойнт при сбое записи прогресса или очистки слота.
            if (!_campaignSaveAttempted && HasCampaignVictory) EnsureCampaignProgressSaved();
            if (CampaignSaveErrorKey == null && !NextMissionResetFailed && checkpointController != null)
                checkpointController.ObservePhaseTransition();
        }

        internal void RetryFinalVictorySave()
        {
            if (_leaving || IsPaused || !FinalVictorySaveFailed) return;
            if (EnsureCampaignProgressSaved()) checkpointController?.ObservePhaseTransition();
        }

        internal void LeaveFinalVictoryUnsaved()
        {
            if (_leaving || IsPaused || !FinalVictorySaveFailed) return;
            LoadMainMenu(selectFinalMission: true);
        }

        public void ReturnToMenu()
        {
            if (_leaving || (WonCampaignFinal && !EnsureCampaignProgressSaved())) return;
            LoadMainMenu(selectFinalMission: WonCampaignFinal);
        }

        private void LoadMainMenu(bool selectFinalMission)
        {
            if (selectFinalMission) MainMenuController.OpenFinalMissionOnLoad(_sessionStore);
            _leaving = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        public PlaceTowerResult PlaceTower(GridCoordinate coordinate)
        {
            if (_simulation == null) throw new InvalidOperationException("Battle simulation is not initialized.");
            if (_simulation.State.ElementProgression.RulesId == "wave-unlocks-v1")
                return PlaceTowerResult.Failed(PlaceTowerFailureReason.LegacyTowerUnavailable);
            return PlaceTower(_simulation.TowerDefinition.Id, coordinate);
        }

        public PlaceTowerResult PlaceTower(TowerDefinitionId definitionId, GridCoordinate coordinate) =>
            PlaceTowerForOwner(definitionId, coordinate, BattleInputOwner.None);

        internal PlaceTowerResult PlaceTowerForOwner(TowerDefinitionId definitionId, GridCoordinate coordinate, BattleInputOwner owner)
        {
            if (_simulation == null)
            {
                throw new InvalidOperationException("Battle simulation is not initialized.");
            }

            if (!CanAcceptInput(owner))
            {
                return PlaceTowerResult.Failed(PlaceTowerFailureReason.InvalidPhase);
            }

            var result = _simulation.PlaceTower(new PlaceTowerCommand(definitionId, coordinate));
            if (result.Success) VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Build);
            if (result.Success && checkpointController != null)
            {
                checkpointController.SaveCurrentState();
            }

            return result;
        }

        internal TowerOperationResult ConfirmEvolution(TowerEvolution proposal)
        {
            if (!CanAcceptInput(BattleInputOwner.Placement) || placementController.SelectedTowerId != proposal.TowerId)
                return TowerOperationResult.Failed(TowerOperationFailureReason.InvalidPhase);
            var result = _simulation.EvolveTower(proposal);
            if (result.Success)
            {
                checkpointController?.SaveCurrentState();
                SynchronizeTowerViews();
            }
            return result;
        }

        public TowerOperationResult UpgradeTower(TowerId towerId) => UpgradeTowerForOwner(towerId, BattleInputOwner.None);

        internal TowerOperationResult UpgradeTowerForOwner(TowerId towerId, BattleInputOwner owner)
        {
            if (_simulation == null)
            {
                throw new InvalidOperationException("Battle simulation is not initialized.");
            }

            if (!CanAcceptInput(owner))
            {
                return TowerOperationResult.Failed(TowerOperationFailureReason.InvalidPhase);
            }

            var result = _simulation.UpgradeTower(towerId);
            if (result.Success) VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Upgrade);
            if (result.Success && checkpointController != null)
            {
                checkpointController.SaveCurrentState();
            }

            return result;
        }

        public TowerOperationResult SellTower(TowerId towerId) => SellTowerForOwner(towerId, BattleInputOwner.None);

        internal TowerOperationResult SellTowerForOwner(TowerId towerId, BattleInputOwner owner)
        {
            if (_simulation == null)
            {
                throw new InvalidOperationException("Battle simulation is not initialized.");
            }

            if (!CanAcceptInput(owner))
            {
                return TowerOperationResult.Failed(TowerOperationFailureReason.InvalidPhase);
            }

            var result = _simulation.SellTower(towerId);
            if (result.Success)
            {
                VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.Sell);
                if (checkpointController != null)
                {
                    checkpointController.SaveCurrentState();
                }

                SynchronizeTowerViews();
            }

            return result;
        }

        public ElementChoiceResult ChooseElement(ChooseElementCommand command)
        {
            if (_simulation == null) throw new InvalidOperationException("Battle simulation is not initialized.");
            if (!CanAcceptInput(BattleInputOwner.ElementChoice)) return new ElementChoiceResult(ElementChoiceFailureReason.InvalidPhase);
            var result = _simulation.ChooseElement(command);
            if (result.Success && checkpointController != null) checkpointController.SaveCurrentState();
            return result;
        }

        public Vector3 GetCellCenter(GridCoordinate coordinate)
        {
            var position = _simulation.Grid.Map.GetCellCenter(coordinate);
            return new Vector3(position.X, TowerRootY, position.Y);
        }

        public WaveTransitionResult StartWave()
        {
            if (_simulation == null)
            {
                throw new InvalidOperationException("Battle simulation is not initialized.");
            }

            var eligibility = _simulation.CheckStartWave();
            if (eligibility != WaveTransitionResult.Started) return eligibility;
            if (!CanAcceptInput()) return WaveTransitionResult.RejectedInvalidPhase;
            if (checkpointController != null && !checkpointController.SaveForStartWave())
            {
                return WaveTransitionResult.RejectedInvalidPhase;
            }

            var result = _simulation.StartWave();
            if (result == WaveTransitionResult.Started)
            {
                ObservePhaseTransition();
                if (spawnPortal != null) spawnPortal.TriggerWaveActivation();
            }
            if (checkpointController != null)
            {
                checkpointController.ObservePhaseTransition();
            }

            ProcessAttackEvents();
            return result;
        }

        public WaveTransitionResult ContinueToNextWave()
        {
            if (_simulation == null)
            {
                throw new InvalidOperationException("Battle simulation is not initialized.");
            }

            if (BridgeTrialComplete) return WaveTransitionResult.RejectedInvalidPhase;
            var eligibility = _simulation.CheckContinueToNextWave();
            if (eligibility != WaveTransitionResult.Continued) return eligibility;
            if (!CanAcceptInput()) return WaveTransitionResult.RejectedInvalidPhase;
            if (checkpointController != null && !checkpointController.SaveForNextWave())
                return WaveTransitionResult.RejectedInvalidPhase;

            var result = _simulation.ContinueToNextWave();
            if (result == WaveTransitionResult.Continued)
            {
                checkpointController?.SaveCurrentState();
                bossHud?.Refresh();
                openingFoxBanner?.Refresh();
            }

            return result;
        }

        internal AbilityCastResult DispatchAbility(AbilityController caller, CastAbilityCommand command)
        {
            if (caller == null || caller != abilityController || !CanAcceptInput(BattleInputOwner.Ability))
                throw new InvalidOperationException("Only the wired AbilityController may dispatch a guarded intent.");
            if (bossHud != null) bossHud.Refresh();
            var result = _simulation.CastAbility(command);
            if (result.Succeeded)
            {
                try { ProcessAttackEvents(); }
                finally { ObserveBattleProgress(); }
            }
            return result;
        }

        private void Update() => AdvanceFrame(Time.deltaTime);

        internal void AdvanceFrame(float frameSeconds)
        {
            if (_simulation == null)
            {
                return;
            }

            if (IsPaused)
            {
                _accumulator = 0f;
                _skipNextDelta = true;
                return;
            }

            if (_skipNextDelta)
            {
                _skipNextDelta = false;
                _accumulator = 0f;
                return;
            }

            var frameDelta = Mathf.Min(frameSeconds, MaxFrameSeconds);
            AdvanceAbilityEffects(frameDelta);
            var remaining = frameDelta * BattleSpeed;
            // Эффекты, созданные на тике, получают только оставшееся после него время кадра.
            while (_accumulator + remaining >= StepSeconds)
            {
                var untilTick = Mathf.Max(0f, StepSeconds - _accumulator);
                if (untilTick > 0f) AdvancePresentation(untilTick);
                remaining = Mathf.Max(0f, remaining - untilTick);
                _accumulator = Mathf.Max(0f, _accumulator - StepSeconds);

                if (bossHud != null) bossHud.Refresh();
                _simulation.Step();
                ConsumeCombatEvents(untilTick);
                var previousSpeed = BattleSpeed;
                ObserveBattleProgress();
                // После конца волны остаток реального кадра идёт уже на ×1.
                if (BattleSpeed != previousSpeed) remaining /= previousSpeed;
            }

            if (remaining > 0f)
            {
                AdvancePresentation(remaining);
                AdvanceProjectiles(remaining);
            }
            _accumulator += remaining;
        }

        private void AdvanceProjectiles(float seconds)
        {
            _hybridProjectiles?.Advance(seconds);
            // Снаряд и дуги должны читать одну позу противника после синхронизации тика.
            for (var i = 0; i < _reactionPool.Length; i++)
                if (_reactionPool[i] != null) _reactionPool[i].Advance(seconds);
            _basicProjectiles?.Advance(seconds);
            _flameProjectiles?.Advance(seconds);
        }

        private void AdvancePresentation(float activeDelta)
        {
            Presentation.Advance(activeDelta);
            for (var i = _attackBeams.Count - 1; i >= 0; i--)
                if (_attackBeams[i] == null || _attackBeams[i].Advance(activeDelta)) _attackBeams.RemoveAt(i);
            foreach (var binding in _inkFlameBindings.Values) binding.AdvanceInk(activeDelta);
            foreach (var view in _enemyViews.Values) if (view.Model != null) view.Model.Advance(activeDelta);
            for (var i = _enemyTails.Count - 1; i >= 0; i--)
                if (_enemyTails[i] == null || _enemyTails[i].Advance(activeDelta))
                { if (_enemyTails[i] != null) RemoveEnemyVisual(_enemyTails[i].gameObject); _enemyTails.RemoveAt(i); }
            foreach (var cue in _bossCues) if (cue != null) cue.Advance(activeDelta);
            if (sealHeart != null) sealHeart.Advance(activeDelta);
            if (spawnPortal != null) spawnPortal.Advance(activeDelta);
        }

        private void AdvanceAbilityEffects(float frameDelta)
        {
            // Звук и искра стартуют в одном кадре независимо от числа тиков симуляции.
            for (var i = 0; i < _abilityPool.Length; i++)
            {
                var hitSound = _abilityPool[i]?.Advance(frameDelta);
                if (hitSound.HasValue && worldCamera != null)
                    VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.SealHit, BattleSoundEvents.Pan(worldCamera, hitSound.Value));
            }
        }

        private void LateUpdate()
        {
            if (_simulation == null)
            {
                return;
            }

            // UI callbacks публикуют intent; все накопленные Steps этого кадра уже выполнены.
            if (abilityController != null) { abilityController.Refresh(); abilityController.DispatchIntent(); }
            ObserveBattleProgress();
            SynchronizeViews();
            _flameProjectiles?.FlushMesh();
            _basicProjectiles?.FlushTideMesh();
            _basicProjectiles?.FlushGaleMesh();
            if (bossHud != null) bossHud.Refresh();
            if (openingFoxBanner != null) openingFoxBanner.Refresh();
            if (spawnPortal != null) spawnPortal.SetWaveActive(_simulation.State.Phase == BattlePhase.Combat);
            UpdateHud();
            SyncMusicState();

        }

        private void SyncMusicState()
        {
            var music = VeilwardMusicPlayer.Instance;
            if (music == null || _simulation == null) return;
            var phase = _simulation.State.Phase;
            music.SetResultDucking(phase == BattlePhase.Victory || phase == BattlePhase.Defeat);
        }

        private void ProcessAttackEvents() => ConsumeCombatEvents(0);

#if UNITY_EDITOR
        internal Vector3 EnemyRootPosition(EnemyId id) => _enemyViews[id].Transform.position;

        internal event Action<ReactionEvent, bool, double> ReactionTiming;
        internal void TraceReaction(ReactionEvent reaction, bool sound) =>
            ReactionTiming?.Invoke(reaction, sound, Presentation.ActiveTime);
#endif
        internal void PlayReactionImpact(ReactionEvent reaction, SoundCue cue, PathPosition position)
        {
            var audio = VeilwardMusicPlayer.Instance;
            if (audio == null || worldCamera == null) return;
#if UNITY_EDITOR
            TraceReaction(reaction, true);
#endif
            audio.PlayEffect(cue, BattleSoundEvents.Pan(worldCamera, position));
        }

        private void ConsumeCombatEvents(float untilTick)
        {
            try
            {
                var audio = VeilwardMusicPlayer.Instance;
                var reactions = _simulation.ReactionEvents;
                var damages = _simulation.DamageEvents;
                // До очистки streams: lethal и leak видны даже при нескольких Steps/frame.
                // Rendering-free orchestration fixtures вызывают consumer без Start; production Start валидирует required prefab.
                if (enemyPrefab != null) SynchronizeEnemyViews();
                for (var damageIndex = 0; damageIndex < damages.Count; damageIndex++)
                {
                    var damage = damages[damageIndex];
                    if (damage.AppliedHpLoss > 0 && _enemyViews.TryGetValue(damage.TargetEnemyId, out var target) && target.Model != null)
                        target.Model.Hit();
                }
                // На границе тика старые снаряды видят уже новую позу, новые ещё не запущены.
                if (untilTick > 0) AdvanceProjectiles(untilTick);
                var abilities = _simulation.AbilityEvents;
                var ai = 0; var ri = 0;
                while (ai < abilities.Count || ri < reactions.Count)
                {
                    if (ai < abilities.Count && (ri == reactions.Count || abilities[ai].SequenceInTick < reactions[ri].SequenceInTick))
                    {
                        PlayAbilityCast(abilities[ai++], damages);
                        continue;
                    }
                    var i = ri++;
                    if (openingFoxBanner != null) openingFoxBanner.ObserveReaction(reactions[i]);
                    Presentation.Consume(reactions[i], damages);
                    var effect = _reactionPool[_nextReactionEffect];
                    if (effect != null) effect.PlayProjected(reactions[i], damages, this, _enemyCenter);
                    _nextReactionEffect = (_nextReactionEffect + 1) % _reactionPool.Length;
                }
                if (reactionSummaryText != null) reactionSummaryText.text = Presentation.LastSummary;
                var attacks = _simulation.AttackEvents;
                for (var index = 0; index < attacks.Count; index++)
                {
                    var attack = attacks[index];
                    var impact = ProjectEnemyPosition(attack.TargetEnemyId, attack.TargetPosition);
                    var end = new Vector3(impact.X, .6f, impact.Y);
                    var towers = _simulation.State.Towers;
                    TowerState attacker = null;
                    for (var t = 0; t < towers.Count; t++)
                        if (towers[t].Id == attack.AttackerTowerId) { attacker = towers[t]; break; }
                    var basicKind = attacker != null ? BasicProjectilePool.KindFor(attacker.Definition.Id) : BasicShotKind.None;
                    var hybridKind = attacker != null ? HybridProjectilePool.KindFor(attacker.Definition.Id) : HybridShotKind.None;
                    if (attacker != null && (attacker.Definition.Id.Value == "flame" ||
                        basicKind != BasicShotKind.None || hybridKind != HybridShotKind.None))
                    {
                        var source = GetCellCenter(attacker.Coordinate) + Vector3.up * .85f;
                        if (audio != null && worldCamera != null &&
                            BattleSoundEvents.TryAttackCue(attack, attacker.Definition.Id, damages, out var cue, out var alternate))
                            audio.PlayEffect(cue, BattleSoundEvents.Pan(worldCamera, source), alternate);
                        if (_towerViews.TryGetValue(attacker.Id, out var towerView) && towerView != null &&
                            towerView.TryGetComponent<FlameModelBinding>(out var binding) && binding.Level == attacker.Level)
                        {
                            binding.ReactToShot(end);
                            var anchor = binding.ShotSource;
                            // Не принимаем повреждённый/чужой anchor далеко от authoritative cell.
                            var limit = 2 * _simulation.Grid.Map.CellSize;
                            if (anchor != null && (anchor.position - GetCellCenter(attacker.Coordinate)).sqrMagnitude <= limit * limit)
                                source = anchor.position;
                        }
                        if (hybridKind != HybridShotKind.None)
                            _hybridProjectiles?.Play(hybridKind, attack, attacker.Level, source, end,
                                SpreadPosition(attack.FirstSpread), SpreadPosition(attack.SecondSpread));
                        else if (basicKind != BasicShotKind.None) _basicProjectiles?.Play(basicKind, attack, attacker.Level, source, end);
                        else _flameProjectiles?.Play(attack, attacker.Level, source, end);
                        continue;
                    }
                    if (!TryGetTowerPosition(attack.AttackerTowerId, out var start))
                    {
                        continue;
                    }

                    var beam = new GameObject(
                        $"Attack Beam Tower {attack.AttackerTowerId.Value} Enemy {attack.TargetEnemyId.Value}");
                    beam.transform.SetParent(transform, false);
                    var view = beam.AddComponent<AttackBeamView>();
                    view.Initialize(attackBeamMaterial, start + new Vector3(0f, 0.85f, 0f), end);
                    _attackBeams.Add(view);
                }

                ObserveBaseHealthLoss();
            }
            finally
            {
                _simulation.ClearAbilityEvents();
                _simulation.ClearAttackEvents();
                // Все consumer используют один Step; очистка обязательна и при исключении.
                _simulation.ClearReactionEvents();
                _simulation.ClearDamageEvents();
            }
        }

        private Vector3? SpreadPosition(SpreadHit hit)
        {
            if (!hit.Present) return null;
            var point = ProjectEnemyPosition(hit.Id, hit.Position);
            return new Vector3(point.X, .57f, point.Y);
        }

        private void ObserveBaseHealthLoss()
        {
            var currentHealth = _simulation.State.BaseHealth;
            var lostHealth = currentHealth < _observedBaseHealth;
            _observedBaseHealth = currentHealth;
            if (!lostHealth) return;

            if (sealHeart != null) sealHeart.TriggerLeakPulse();
            // При смертельной утечке атака Сердца слышна даже сразу после предыдущего удара.
            VeilwardMusicPlayer.Instance?.PlayEffect(SoundCue.HeartDamage, restartHeart: currentHealth == 0);
        }

        private void PlayAbilityCast(AbilityCastEvent cast, IReadOnlyList<DamageResolvedEvent> damages)
        {
            var audio = VeilwardMusicPlayer.Instance;
            if (audio != null && worldCamera != null)
                audio.PlayEffect(SoundCue.SealCast, BattleSoundEvents.Pan(worldCamera, cast.Center));
            PathPosition? firstHit = null;
            for (var i = 0; i < damages.Count; i++)
            {
                var hit = damages[i];
                if (hit.Origin != DamageOrigin.Ability || hit.Tick != cast.Tick ||
                    hit.SourceAbilityId != cast.AbilityId || hit.AbilityCastSequence != cast.CastSequence ||
                    hit.AppliedHpLoss <= 0)
                    continue;

                firstHit ??= hit.TargetPosition;
                _abilityPool[AbilityEffectView.CastCapacity + _nextAbilityHit]?.Play(cast, hit,
                    impact: ProjectEnemyPosition(hit.TargetEnemyId, hit.TargetPosition));
                _nextAbilityHit = (_nextAbilityHit + 1) % AbilityEffectView.HitCapacity;
            }
            _abilityPool[_nextAbilityCast]?.Play(cast, hitSound: firstHit);
            _nextAbilityCast = (_nextAbilityCast + 1) % AbilityEffectView.CastCapacity;
        }

        private bool TryGetTowerPosition(TowerId towerId, out Vector3 position)
        {
            if (_towerViews.TryGetValue(towerId, out var view))
            {
                position = view.position;
                return true;
            }

            var towers = _simulation.State.Towers;
            for (var index = 0; index < towers.Count; index++)
            {
                if (towers[index].Id == towerId)
                {
                    position = GetCellCenter(towers[index].Coordinate);
                    return true;
                }
            }

            position = default;
            return false;
        }

        private void OnDestroy()
        {
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(ReturnToMenu);
            if (checkpointController != null) checkpointController.Restored -= ResetPresentation;
        }

        public void FreezePresentationClock()
        {
            _accumulator = 0; _skipNextDelta = true;
            if (abilityController != null) abilityController.Invalidate();
            if (placementController != null) placementController.SuppressPointerForCurrentFrame();
        }

        public void ResetPresentation()
        {
            if (_simulation != null) _observedPhase = _simulation.State.Phase;
            VeilwardMusicPlayer.Instance?.ClearEffects();
            BattleSpeed = 1;
            _flameProjectiles?.Clear();
            _basicProjectiles?.Clear();
            _hybridProjectiles?.Clear();
            if (abilityController != null) abilityController.ResetTransient();
            _nextAbilityCast = _nextAbilityHit = 0;
            _bossCueOrder = 0;
            for (var i = 0; i < _abilityPool.Length; i++) if (_abilityPool[i] != null) _abilityPool[i].Clear();
            foreach (var cue in _bossCues) if (cue != null) cue.Clear();
            Presentation.Reset(); _accumulator = 0; _skipNextDelta = true; _nextReactionEffect = 0;
            if (bossHud != null) bossHud.ResetView();
            for (var i = 0; i < _reactionPool.Length; i++) if (_reactionPool[i] != null) _reactionPool[i].Clear();
            foreach (var beam in GetComponentsInChildren<AttackBeamView>())
                if (UnityEngine.Application.isPlaying) Destroy(beam.gameObject); else DestroyImmediate(beam.gameObject);
            _attackBeams.Clear();
            foreach (var tail in _enemyTails) if (tail != null) RemoveEnemyVisual(tail.gameObject);
            _enemyTails.Clear();
            foreach (var view in _enemyViews.Values) RemoveEnemyVisual(view.Transform.gameObject);
            _enemyViews.Clear();
            foreach (var view in _towerViews.Values)
            {
                view.gameObject.SetActive(false);
                if (UnityEngine.Application.isPlaying) Destroy(view.gameObject); else DestroyImmediate(view.gameObject);
            }
            _towerViews.Clear(); _towerViewDefinitions.Clear();
            _inkFlameBindings.Clear();
            if (enemyInspector != null) enemyInspector.ClearSelection();
            if (placementController != null) placementController.ClearSelection();
            if (elementChoice != null) elementChoice.ClearPreview();
            if (reactionSummaryText != null) reactionSummaryText.text = string.Empty;
            _observedBaseHealth = _simulation != null ? _simulation.State.BaseHealth : 0;
            if (sealHeart != null)
            {
                sealHeart.Face(worldCamera);
                sealHeart.ResetVisuals();
            }
            if (spawnPortal != null)
            {
                spawnPortal.Face(worldCamera);
                spawnPortal.ResetVisuals();
            }
            if (openingFoxBanner != null)
            {
                openingFoxBanner.Refresh();
            }
            SynchronizeTowerViews();
            SynchronizeEnemyViews(false);
            SyncMusicState();
        }

        private void SynchronizeViews()
        {
            SynchronizeTowerViews();
            SynchronizeEnemyViews();
        }

        private void SynchronizeTowerViews()
        {
            var towers = _simulation.State.Towers;
            for (var index = 0; index < towers.Count; index++)
            {
                var tower = towers[index];
                if (_towerViews.TryGetValue(tower.Id, out var existing))
                {
                    if (_towerViewDefinitions[tower.Id] != tower.Definition)
                    {
                        TowerDisplay.ApplyVisual(existing, tower.Definition, tower.Level);
                        _towerViewDefinitions[tower.Id] = tower.Definition;
                    }
                    continue;
                }

                var view = Instantiate(towerPrefab, transform);
                view.name = $"Tower {tower.Id.Value}";
                view.position = GetCellCenter(tower.Coordinate);
                view.localScale = Vector3.one * _simulation.Grid.Map.CellSize;
                var binding = ConfigureTowerVisual(view);
                var hasInk = (tower.Definition.Id.Value == "flame" && inkFlameLevels != null && inkFlameLevels.Length > 0) ||
                    (tower.Definition.Id.Value == "tide" && inkTideLevels != null && inkTideLevels.Length > 0) ||
                    (tower.Definition.Id.Value == "gale" && inkGaleLevels != null && inkGaleLevels.Length > 0) ||
                    (tower.Definition.Id.Value == "stone" && inkStoneLevels != null && inkStoneLevels.Length > 0) ||
                    (tower.Definition.Id.Value == "steam" && inkSteamLevels != null && inkSteamLevels.Length > 0) ||
                    (tower.Definition.Id.Value == "wildfire" && inkWildfireLevels?.Length == 3) ||
                    (tower.Definition.Id.Value == "magma" && inkMagmaLevels?.Length == 3) ||
                    (tower.Definition.Id.Value == "storm" && inkStormLevels != null && inkStormLevels.Length > 0);
                if (hasInk && binding != null)
                    _inkFlameBindings.Add(tower.Id, binding);
                TowerDisplay.ApplyVisual(view, tower.Definition, tower.Level);
                _towerViews.Add(tower.Id, view);
                _towerViewDefinitions.Add(tower.Id, tower.Definition);
            }

            _staleTowerIds.Clear();
            foreach (var pair in _towerViews)
            {
                if (!ContainsTower(towers, pair.Key))
                {
                    _staleTowerIds.Add(pair.Key);
                }
            }

            for (var index = 0; index < _staleTowerIds.Count; index++)
            {
                var towerId = _staleTowerIds[index];
                var staleView = _towerViews[towerId].gameObject;
                staleView.SetActive(false);
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(staleView);
                }
                else
                {
                    DestroyImmediate(staleView);
                }

                _towerViews.Remove(towerId);
                _towerViewDefinitions.Remove(towerId);
                _inkFlameBindings.Remove(towerId);
            }
        }

        internal GameObject ActiveEnvironment => _missionEnvironment != null ? _missionEnvironment : sanctuaryEnvironment;

        internal SpriteRenderer[] TowerIllustration(TowerDefinitionId id, int level)
        {
            var index = level - 1;
            Component view = id.Value switch
            {
                "flame" => inkFlameLevels[index],
                "tide" => inkTideLevels[index],
                "gale" => inkGaleLevels[index],
                "stone" => inkStoneLevels[index],
                "steam" => inkSteamLevels[index],
                "storm" => inkStormLevels[index],
                "wildfire" => inkWildfireLevels[index],
                "magma" => inkMagmaLevels[index],
                _ => throw new ArgumentException("Missing tower artwork.")
            };
            var layers = view.GetComponentsInChildren<SpriteRenderer>(true);
            Array.Sort(layers, (a, b) => b.transform.position.z.CompareTo(a.transform.position.z));
            return layers;
        }

        internal FlameModelBinding ConfigureTowerVisual(Transform root)
        {
            if (!root.TryGetComponent<FlameModelBinding>(out var binding)) return null;
            binding.ConfigureInk(inkFlameLevels, inkTideLevels, inkGaleLevels, inkStoneLevels, inkSteamLevels, inkStormLevels, worldCamera,
                inkWildfireLevels, inkMagmaLevels);
            if (groundTowerArtwork)
                binding.GroundArtworkAt(BuildCellOverlay.IslandSurfaceY);
            return binding;
        }

        private static bool ContainsTower(IReadOnlyList<TowerState> towers, TowerId towerId)
        {
            for (var index = 0; index < towers.Count; index++)
            {
                if (towers[index].Id == towerId)
                {
                    return true;
                }
            }

            return false;
        }

        private void SynchronizeEnemyViews(bool playBossCues = true)
        {
            Presentation.Prune(_simulation.State.Enemies);
            var state = _simulation.State;
            _statusRects.Clear();
            _healthRects.Clear();
            for (var index = 0; index < state.Enemies.Count; index++)
            {
                var enemy = state.Enemies[index];
                var firstView = !_enemyViews.TryGetValue(enemy.Id, out var view);
                if (firstView)
                {
                    var prefab = SelectEnemyPrefab(enemy.Definition.Id);
                    view = new EnemyView(Instantiate(prefab, transform), enemy.Definition.Id.Value == BossHudController.BossId);
                    if (view.IsBoss)
                    { view.Transform.name = "Страж Разрыва " + enemy.Id.Value; if (prefab == enemyPrefab) view.Transform.localScale *= 1.4f; }
                    _enemyViews.Add(enemy.Id, view);
                    if (playBossCues && spawnPortal != null)
                    {
                        spawnPortal.TriggerEnemySpawn(view.IsBoss);
                    }
                }

                var position = _simulation.Path.GetPosition(enemy.DistanceAlongPath);
                if (view.Grounded) position = EnemyRoad.Project(_simulation.Path, position);
                var root = new Vector3(position.X, .6f, position.Y);
                // LateUpdate может повторно синхронизировать тот же тик.
                if (!firstView && view.SeenTick != state.Tick)
                    view.Step = root - view.Transform.position;
                view.Transform.position = root;
                view.SeenTick = state.Tick;
                if (view.Model != null || view.IsBoss)
                {
                    var ahead = _simulation.Path.GetPosition(Mathf.Min(_simulation.Path.TotalLength, enemy.DistanceAlongPath + .01f));
                    if (view.Grounded) ahead = EnemyRoad.Project(_simulation.Path, ahead);
                    var forward = new Vector3(ahead.X - position.X, 0, ahead.Y - position.Y);
                    if (view.Model != null)
                    {
                        view.Model.SetPortalEmergence(Mathf.Clamp01(enemy.DistanceAlongPath / 0.48f));
                        view.Model.SetHeartApproachVisible(sealHeart != null && !view.IsBoss &&
                            _simulation.Path.TotalLength - enemy.DistanceAlongPath <= HeartApproachDistance);
                        view.Model.Synchronize(forward, state.Phase == BattlePhase.Combat, worldCamera);
                    }
                    if (view.IsBoss)
                    {
                        if (firstView && playBossCues) PlayBossCue(BossCueKind.Spawn, enemy.Id, position, forward);
                        if (!view.BossThreatShown && _simulation.Path.TotalLength - enemy.DistanceAlongPath <= BossCueView.ThreatDistance)
                        {
                            view.BossThreatShown = true;
                            if (playBossCues) PlayBossCue(BossCueKind.Threat, enemy.Id, position, forward);
                        }
                    }
                }
                if (view.HealthBar != null)
                {
                    view.HealthBar.SetNormalizedHealth((float)enemy.Health / enemy.Definition.MaxHealth);
                    view.HealthBar.Face(worldCamera);
                }
            }

            // Раскладываем HP в порядке EnemyId до размещения значков статусов.
            for (var index = 0; index < state.Enemies.Count; index++)
                _enemyViews[state.Enemies[index].Id].HealthBar?.Layout(worldCamera, _healthRects);

            for (var index = 0; index < state.Enemies.Count; index++)
            {
                var enemy = state.Enemies[index];
                var view = _enemyViews[enemy.Id];
                if (view.Status == null || view.HealthBar == null) continue;
                view.Status.Refresh(enemy, state.Tick, _simulation.ReactionCatalog,
                    Presentation.GetMemory(enemy.Id), Presentation.ActiveTime, worldCamera);
                view.Status.Layout(worldCamera, view.HealthBar.BarPosition, _healthRects, _statusRects);
            }

            _staleEnemies.Clear();
            foreach (var pair in _enemyViews)
            {
                if (!HasEnemy(state.Enemies, pair.Key))
                {
                    _staleEnemies.Add((pair.Key, pair.Value.Grounded, null));
                }
            }

            for (var index = 0; index < _staleEnemies.Count; index++)
            {
                var enemyId = _staleEnemies[index].Id;
                var stale = _enemyViews[enemyId];
                if (stale.Model != null || stale.IsBoss)
                {
                    var dead = false;
                    var tailPosition = _simulation.Path.GetPosition(_simulation.Path.TotalLength);
                    var damageEvents = _simulation.DamageEvents;
                    for (var i = 0; i < damageEvents.Count; i++)
                        if (damageEvents[i].TargetEnemyId == enemyId && damageEvents[i].WasLethal)
                        { dead = true; tailPosition = damageEvents[i].TargetPosition; }
                    if (stale.Grounded) tailPosition = EnemyRoad.Project(_simulation.Path, tailPosition);
                    if (stale.IsBoss && playBossCues)
                    {
                        foreach (var cue in _bossCues)
                            if (cue != null && cue.Kind != BossCueKind.None && cue.EnemyId == enemyId) cue.Clear();
                        var end = _simulation.Path.GetPosition(_simulation.Path.TotalLength);
                        var beforeEnd = _simulation.Path.GetPosition(Mathf.Max(0, _simulation.Path.TotalLength - .05f));
                        PlayBossCue(dead ? BossCueKind.Death : BossCueKind.Leak, enemyId, tailPosition,
                            new Vector3(end.X - beforeEnd.X, 0, end.Y - beforeEnd.Y));
                    }
                    if (stale.Model != null)
                    {
                        stale.Transform.position = new Vector3(tailPosition.X, .6f, tailPosition.Y);
                        // Tail содержит только visual child; EnemyId/HP/status/selection сразу исчезают.
                        if (_enemyTails.Count == MaxEnemyTails)
                        { RemoveEnemyVisual(_enemyTails[0].gameObject); _enemyTails.RemoveAt(0); }
                        stale.Model.BeginTail(dead, transform);
                        _enemyTails.Add(stale.Model);
                        // До обработки атак сохраняем только координату начала Death/Leak.
                        var body = stale.Model.Body;
                        if (body != null) _staleEnemies[index] = (enemyId, stale.Grounded, body.bounds.center);
                    }
                }
                RemoveEnemyVisual(stale.Transform.gameObject);

                _enemyViews.Remove(enemyId);
            }
        }

        private void PlayBossCue(BossCueKind kind, EnemyId enemyId, PathPosition position, Vector3 forward)
        {
            BossCueView slot = null;
            foreach (var cue in _bossCues)
            {
                if (cue == null) continue;
                if (cue.Kind == BossCueKind.None) { slot = cue; break; }
                if (slot == null || cue.Order < slot.Order) slot = cue;
            }
            slot?.Play(kind, enemyId, position, forward, ++_bossCueOrder);
            var audio = VeilwardMusicPlayer.Instance;
            if (audio == null || worldCamera == null) return;
            var pan = BattleSoundEvents.Pan(worldCamera, position);
            switch (kind)
            {
                case BossCueKind.Spawn: audio.PlayEffect(SoundCue.BossSpawn, pan); break;
                case BossCueKind.Death: audio.PlayEffect(SoundCue.BossDeath, pan); break;
                case BossCueKind.Leak: audio.PlayEffect(SoundCue.BossLeak, pan); break;
            }
        }

        // В момент отрисовки событий погибшие уже отделены от UI. Для них сохраняем
        // признак наземной модели до следующей синхронизации, в том числе при нескольких Step за кадр.
        internal PathPosition ProjectEnemyPosition(EnemyId id, PathPosition captured)
        {
            if (_enemyViews.TryGetValue(id, out var view))
                return view.Grounded ? EnemyRoad.Project(_simulation.Path, captured) : captured;
            foreach (var stale in _staleEnemies)
                if (stale.Id == id && stale.Grounded) return EnemyRoad.Project(_simulation.Path, captured);
            return captured;
        }

        internal Vector3? EnemyCenter(EnemyId id)
        {
            if (_enemyViews.TryGetValue(id, out var view))
            {
                var body = view.Model != null ? view.Model.Body : null;
                return body != null ? body.bounds.center : (Vector3?)null;
            }
            foreach (var stale in _staleEnemies)
                if (stale.Id == id) return stale.Contact;
            return null;
        }

        private (Vector3 Center, Vector3 Lead)? ProjectileTarget(AttackEvent attack, float flight)
        {
            var id = attack.TargetEnemyId;
            if (_enemyViews.TryGetValue(id, out var view))
            {
                var body = view.Model != null ? view.Model.Body : null;
                if (body == null) return null;
                // Ведём по перемещению опоры, без экстраполяции взмахов и реакции на урон.
                long ticks = Mathf.FloorToInt(flight / StepSeconds) - (view.SeenTick - attack.Tick);
                return (body.bounds.center, ticks > 0 ? view.Step * ticks : Vector3.zero);
            }
            foreach (var stale in _staleEnemies)
                if (stale.Id == id && stale.Contact.HasValue) return (stale.Contact.Value, Vector3.zero);
            return null;
        }

        internal bool TryGetInspectionBounds(EnemyId id, out Rect bounds)
        {
            bounds = default;
            if (!_enemyViews.TryGetValue(id, out var view) || view.Model == null || view.Model.Body == null)
                return false;

            // Проецируем углы самой плоскости спрайта с учётом наклона и отражения.
            var body = view.Model.Body;
            var local = body.localBounds;
            var pose = body.transform;
            Vector2 Project(Vector3 point) => worldCamera.WorldToScreenPoint(pose.TransformPoint(point));
            var a = Project(local.min);
            var b = Project(local.max);
            var c = Project(new Vector3(local.min.x, local.max.y));
            var d = Project(new Vector3(local.max.x, local.min.y));
            var min = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
            var max = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
            if (view.HealthBar != null)
            {
                var bar = view.HealthBar.ScreenBounds(worldCamera);
                min = Vector2.Min(min, bar.min);
                max = Vector2.Max(max, bar.max);
            }
            if (view.Status != null && view.Status.VisibleSlotCount > 0)
            {
                min = Vector2.Min(min, view.Status.ScreenBounds.min);
                max = Vector2.Max(max, view.Status.ScreenBounds.max);
            }
            bounds = new Rect(min, max - min);
            return true;
        }

        internal SpriteRenderer GetFlyingBody(EnemyId id) =>
            _enemyViews.TryGetValue(id, out var view) && view.Model != null ? view.Model.FlyingBody : null;

        public Transform SelectEnemyPrefab(EnemyDefinitionId id)
        {
            if (id.Value == BattleScenarioConfig.FlyerId)
                return inkFlyerPrefab != null ? inkFlyerPrefab :
                    throw new InvalidOperationException("Flyer prefab reference is required.");
            if (id.Value == BattleScenarioConfig.SwarmId)
                return inkSwarmPrefab != null ? inkSwarmPrefab :
                    throw new InvalidOperationException("Swarm prefab reference is required.");
            if (id.Value == BattleScenarioConfig.ArmoredShadeId)
                return inkArmoredShadePrefab != null ? inkArmoredShadePrefab :
                    throw new InvalidOperationException("Armored Shade prefab reference is required.");
            if (id.Value == BossHudController.BossId)
                return inkWardenPrefab != null ? inkWardenPrefab : bossPrefab != null ? bossPrefab : enemyPrefab;
            return id.Value == "shade" && inkShadePrefab != null ? inkShadePrefab : enemyPrefab;
        }

        private static void RemoveEnemyVisual(GameObject visual)
        {
            visual.SetActive(false);
            if (UnityEngine.Application.isPlaying) Destroy(visual); else DestroyImmediate(visual);
        }

        private static bool HasEnemy(IReadOnlyList<EnemyState> enemies, EnemyId id)
        {
            for (var i = 0; i < enemies.Count; i++) if (enemies[i].Id == id) return true;
            return false;
        }

        private void UpdateHud()
        {
            if (!hudText.isActiveAndEnabled) return;
            var state = _simulation.State;
            var phase = UiStrings.Get(state.Phase switch
            {
                BattlePhase.Preparation => "diagnostics.phase.preparation",
                BattlePhase.Combat => "diagnostics.phase.combat",
                BattlePhase.WaveComplete => "diagnostics.phase.wave_complete",
                BattlePhase.Victory => "battle.victory",
                _ => "battle.defeat"
            });
            var result = state.Phase == BattlePhase.Victory || state.Phase == BattlePhase.Defeat
                ? UiStrings.Format("diagnostics.result", phase)
                : string.Empty;
            var legacy = state.ElementProgression.RulesId == "legacy-all-open-v1"
                ? UiStrings.Get("diagnostics.legacy") : string.Empty;
            hudText.text = UiStrings.Format("diagnostics.stats", state.WaveIndex + 1, state.WaveCount, state.BaseHealth,
                state.Gold, state.Towers.Count, state.Kills, state.Enemies.Count, state.Tick, phase, result, legacy);
        }

        private sealed class EnemyView
        {
            public EnemyView(Transform transform, bool isBoss)
            {
                Transform = transform;
                IsBoss = isBoss;
                HealthBar = transform.GetComponentInChildren<EnemyHealthBarView>(true);
                Status = transform.GetComponent<EnemyStatusView>();
                if (isBoss && Status != null)
                {
                    Status.Hide();
                    Status = null;
                }
                Model = transform.GetComponentInChildren<EnemyModelView>(true);
            }

            public Transform Transform { get; }
            public bool Grounded => Model != null && Model.IsGrounded;
            public bool IsBoss { get; }
            public bool BossThreatShown { get; set; }
            public EnemyHealthBarView HealthBar { get; }
            public EnemyStatusView Status { get; }
            public EnemyModelView Model { get; }
            public long SeenTick { get; set; }
            public Vector3 Step { get; set; }
        }
    }
}
