using System;
using System.Collections.Generic;
using UnityEngine;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Presentation
{
    [CreateAssetMenu(fileName = "TestWave", menuName = "Veilward/Battle Scenario")]
    public sealed class BattleScenarioConfig : ScriptableObject
    {
        internal const string ArmoredShadeId = "armored-shade";
        internal const string SwarmId = "swarm";
        internal const string FlyerId = "flyer";
        private const int SwarmWaveIndex = 4;
        private const int FlyerHealth = 50;
        private const float FlyerSpeed = 3.6f;
        [SerializeField] private string scenarioContentId = "legacy-single-wave-v1";
        [SerializeField, Min(1)] private int baseHealth = 20;
        [SerializeField] private string enemyId = "shade";
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0)] private int enemyArmor;
        [SerializeField, Min(0.01f)] private float speed = 1.5f;
        [SerializeField, Min(1)] private int leakDamage = 1;
        [SerializeField, Min(1)] private int enemyCount = 5;
        [SerializeField, Min(0)] private int firstSpawnTick;
        [SerializeField, Min(1)] private int spawnIntervalTicks = 30;
        [SerializeField] private Vector2Int[] waypoints =
        {
            new Vector2Int(-5, -2),
            new Vector2Int(0, -2),
            new Vector2Int(0, 2),
            new Vector2Int(5, 2)
        };

        [Header("Build Grid")]
        [SerializeField, Min(1)] private int gridWidth = 12;
        [SerializeField, Min(1)] private int gridHeight = 8;
        [SerializeField] private Vector2Int gridOrigin = new Vector2Int(-6, -4);
        [SerializeField, Min(0.01f)] private float cellSize = 1f;
        [SerializeField] private Vector2Int[] buildCells;
        [SerializeField] private string[] campaignBuildRows;

        [Header("Test Tower")]
        [SerializeField, Min(0)] private int startingGold = 150;
        [SerializeField, Min(0)] private int sanctuaryV5StartingGold;
        [SerializeField] private string towerId = "test-tower";
        [SerializeField, Min(0)] private int towerPrice = 60;
        [SerializeField, Min(0.01f)] private float towerRange = 2.5f;
        [SerializeField, Min(0.01f)] private float towerFireRate = 1f;
        [SerializeField, Min(1)] private int towerDamage = 10;
        [SerializeField] private TowerUpgradeSettings[] towerUpgrades =
        {
            new TowerUpgradeSettings { price = 50, range = 3f, fireRate = 2f, damage = 35 },
            new TowerUpgradeSettings { price = 80, range = 3f, fireRate = 2f, damage = 50 }
        };

        [Header("Elemental Tower Catalog")]
        [SerializeField] private TowerArchetypeSettings[] towerArchetypes = CreateDefaultTowerArchetypes();

        [Header("Global Reactions (shared scenario)")]
        [SerializeField] private ReactionSettings[] reactions =
        {
            new ReactionSettings { kind = ReactionKind.Steam, cooldownTicks = 60, damagePercent = 100,
                range = 1.25f, targetLimit = 4, priority = 0 },
            new ReactionSettings { kind = ReactionKind.Storm, cooldownTicks = 60, damagePercent = 75,
                range = 2f, targetLimit = 2, priority = 1 }
        };

        [Header("Wave Sequence")]
        [SerializeField] private BattleScenarioConfig sharedScenario;
        [SerializeField, Min(0)] private int enemyReward;
        [SerializeField, Min(0)] private int waveCompletionBonus;
        [SerializeField] private WaveSettings[] waves;

        [Header("Versioned ability + boss mission")]
        [SerializeField] private BattleScenarioConfig historicalScenario;
        [SerializeField] private BattleScenarioConfig historicalBossScenario;
        [SerializeField] private string abilityRulesId;
        [SerializeField] private EnemySettings boss;
        [SerializeField] private EnemySettings armoredShade;
        [SerializeField] private EnemySettings swarm;
        [SerializeField] private SpawnGroupSettings swarmReplacement;
        [SerializeField, Min(1)] private int swarmV2Health;

        [Serializable]
        public sealed class EnemySettings
        {
            public string id;
            public int maxHealth;
            public float speed;
            public int armor;
            public int leakDamage;
            public int reward;
            public EnemyDefinition Create() => new EnemyDefinition(new EnemyDefinitionId(id), maxHealth, speed, leakDamage, reward, armor);
        }

        [Header("Element Progression (EightWave)")]
        [SerializeField] private ElementProgressionSettings progression;

        [Serializable]
        public sealed class ElementProgressionSettings
        {
            public string rulesId;
            public ElementKind[] startingOptions;
            public int[] choiceWaves;
        }

        private bool IsCustomMap => WaveCheckpointCompatibility.IsBridgeContent(scenarioContentId) ||
            scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId ||
            IsStandaloneCampaignMap;

        private bool IsStandaloneCampaignMap => scenarioContentId == WaveCheckpointCompatibility.WindGardenContentId ||
            HasCampaignFlyers || HasGroupedSwarm;

        private bool HasGroupedSwarm => scenarioContentId == WaveCheckpointCompatibility.SunkenArchiveContentId ||
            scenarioContentId == WaveCheckpointCompatibility.CrimsonGateContentId ||
            scenarioContentId == WaveCheckpointCompatibility.LastSealContentId;

        private bool HasCampaignFlyers => scenarioContentId == WaveCheckpointCompatibility.MistTerracesContentId ||
            scenarioContentId == WaveCheckpointCompatibility.MoonlitRuinsContentId ||
            scenarioContentId == WaveCheckpointCompatibility.StormPassContentId ||
            scenarioContentId == WaveCheckpointCompatibility.CrimsonGateContentId ||
            scenarioContentId == WaveCheckpointCompatibility.LastSealContentId;

        private ElementUnlockRules CreateProgressionRules()
        {
            var customMap = IsCustomMap;
            if ((!customMap && scenarioContentId != WaveCheckpointCompatibility.NativeContentId &&
                 !WaveCheckpointCompatibility.IsAbilityBossContent(scenarioContentId)) || progression == null ||
                progression.rulesId != "wave-unlocks-v1" || waves == null || waves.Length != (customMap ? 6 : 8) ||
                progression.startingOptions == null || progression.startingOptions.Length != 2 ||
                progression.startingOptions[0] != ElementKind.Flame || progression.startingOptions[1] != ElementKind.Gale ||
                progression.choiceWaves == null || progression.choiceWaves.Length != (customMap ? 1 : 2) ||
                progression.choiceWaves[0] != 3 || (!customMap && progression.choiceWaves[1] != 6))
                throw new ArgumentException("Mission wave count or element choice schedule is incompatible.");
            return new ElementUnlockRules(progression.startingOptions, progression.choiceWaves);
        }

        [Serializable]
        public sealed class WaveSettings
        {
            [Min(1)] public int enemyCount = 5;
            public SpawnGroupSettings[] groups;
            [Min(0f)] public float enemySpeedOverride;
            [Min(0)] public int firstSpawnTick;
            [Min(1)] public int spawnIntervalTicks = 30;
        }

        [Serializable]
        public sealed class SpawnGroupSettings
        {
            public string enemyId;
            public int count;
            public int firstSpawnTick;
            public int spawnIntervalTicks;
        }

        [Serializable]
        public sealed class TowerUpgradeSettings
        {
            [Min(0)] public int price = 50;
            [Min(0.01f)] public float range = 3f;
            [Min(0.01f)] public float fireRate = 2f;
            [Min(1)] public int damage = 35;
        }

        [Serializable]
        public sealed class TowerArchetypeSettings
        {
            public string id;
            public bool showInCatalog = true;
            public TowerLevelSettings[] levels;
        }

        [Serializable]
        public sealed class TowerLevelSettings
        {
            [Min(0)] public int price;
            [Min(1)] public int damage;
            [Min(0.01f)] public float range;
            [Min(0.01f)] public float fireRate;
            public StatusEffectSettings statusEffect;
            public bool hasIntrinsicReaction;
            public ReactionPayloadSettings intrinsicReaction;
            [Min(0)] public int armorPenetration;
        }

        [Serializable]
        public sealed class StatusEffectSettings
        {
            public StatusKind kind;
            [Min(1)] public int power;
            [Min(1)] public int durationTicks;
            [Min(0)] public int damageIntervalTicks;
        }

        [Serializable]
        public sealed class ReactionPayloadSettings
        {
            public ReactionKind kind;
            public int damagePercent;
            public float range;
            public int targetLimit;
        }

        [Serializable]
        public sealed class ReactionSettings
        {
            public ReactionKind kind;
            public int cooldownTicks;
            public int damagePercent;
            public float range;
            public int targetLimit;
            public int priority;
        }

        public string ScenarioContentId => scenarioContentId;
#if UNITY_EDITOR
        // Исторические replay проверяют целиком прежний выпуск, включая переходы меню и Retry.
        internal static bool ReplayPreviousRelease { get; set; }
#endif
        public string NewGameContentId
        {
            get
            {
#if UNITY_EDITOR
                if (ReplayPreviousRelease) return PreviousContentId;
#endif
                return CurrentContentId;
            }
        }
        private string CurrentContentId => PreviousContentId == WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId ||
            PreviousContentId == WaveCheckpointCompatibility.BridgeTowerUpgradeContentId ||
            PreviousContentId == WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId || IsStandaloneCampaignMap
            ? CampaignCatalog.Latest(PreviousContentId) : PreviousContentId;
        internal string PreviousContentId => scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId
            ? WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId
            : WaveCheckpointCompatibility.WithTowerUpgrades(scenarioContentId);

        public static BattleScenarioConfig CreateDefault()
        {
            return CreateInstance<BattleScenarioConfig>();
        }

        public BattleSimulation CreateSimulation()
        {
            if (scenarioContentId == WaveCheckpointCompatibility.LegacySingleWaveContentId &&
                sharedScenario == null)
                return CreateSimulationCore(null, historical: false);
            return CreateSimulationCore(null, historical: false, CreateProgressionRules(),
                IsStandaloneCampaignMap ? TowerUpgradeBalance.Load() : null);
        }

        internal BattleSimulation CreateSessionSimulation(string contentId)
        {
            var evolution = CampaignCatalog.EvolutionFor(contentId);
            if (evolution != null && CampaignCatalog.CanContinue(contentId, CurrentContentId))
            {
                return CreateSimulationCore(null, false, evolution, TowerUpgradeBalance.Load(),
                    scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId ? PreviousContentId : null,
                    blessings: CampaignCatalog.OfferFor(contentId));
            }
            if (contentId == scenarioContentId) return CreateSimulation();
            if (scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId &&
                WaveCheckpointCompatibility.IsObservatoryContent(contentId))
            {
                var swarmContentId = contentId == WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId ? null : contentId;
                return CreateSimulationCore(null, historical: false, CreateProgressionRules(),
                    TowerUpgradeBalance.Load(), swarmContentId);
            }
            if (contentId == PreviousContentId)
                return CreateSimulationCore(null, historical: false, CreateProgressionRules(), TowerUpgradeBalance.Load());
            if (WaveCheckpointCompatibility.IsAbilityBossContent(scenarioContentId))
            {
                ValidateFinalMission();
                if (WaveCheckpointCompatibility.IsEarlierBossContent(contentId, scenarioContentId))
                    return historicalBossScenario.CreateSessionSimulation(contentId);
                if (contentId == WaveCheckpointCompatibility.NativeContentId) return historicalScenario.CreateSimulation();
                if (contentId == WaveCheckpointCompatibility.LegacyEightWaveContentId) return historicalScenario.CreateSimulationCore(null, false);
            }
            throw new ArgumentException("New Game session content is incompatible.");
        }

        internal BattleSimulation CreateBridgeFlyerComparison(bool hasFlyers)
        {
            if (scenarioContentId != WaveCheckpointCompatibility.BridgeContentId)
                throw new InvalidOperationException("The Flyer comparison requires the current Bridge scenario.");
            return hasFlyers
                ? CreateSimulationCore(null, historical: false, CreateProgressionRules(), TowerUpgradeBalance.Load(), bridgeFlyers: true)
                : CreateSessionSimulation(PreviousContentId);
        }

        public BattleSimulation CreateSimulationForCheckpoint(WaveCheckpointEnvelope normalized)
        {
            var requestedId = ScenarioContentId == WaveCheckpointCompatibility.LegacyEightWaveContentId
                ? WaveCheckpointCompatibility.NativeContentId : NewGameContentId;
            if (scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId &&
                WaveCheckpointCompatibility.IsObservatorySwarmContent(normalized?.scenarioContentId))
                requestedId = normalized.scenarioContentId;
            if (normalized == null || normalized.schemaVersion != WaveCheckpointStore.SchemaFor(normalized.scenarioContentId) ||
                !WaveCheckpointCompatibility.TryNormalize(normalized, requestedId, out _, out var error))
                throw new ArgumentException("Checkpoint is incompatible with this scenario.", nameof(normalized));
            if (scenarioContentId == WaveCheckpointCompatibility.ObservatoryContentId || IsStandaloneCampaignMap)
                return CreateSessionSimulation(normalized.scenarioContentId);
            if (normalized.scenarioContentId != scenarioContentId &&
                (CampaignCatalog.UsesEvolution(normalized.scenarioContentId) || normalized.scenarioContentId == PreviousContentId))
                return CreateSessionSimulation(normalized.scenarioContentId);
            if (normalized.scenarioContentId != scenarioContentId &&
                WaveCheckpointCompatibility.IsAbilityBossContent(scenarioContentId))
            {
                ValidateFinalMission();
                return WaveCheckpointCompatibility.IsAbilityBossContent(normalized.scenarioContentId)
                    ? historicalBossScenario.CreateSimulationForCheckpoint(normalized)
                    : historicalScenario.CreateSimulationForCheckpoint(normalized);
            }
            if (normalized.scenarioContentId == WaveCheckpointCompatibility.LegacyBridgeContentId &&
                scenarioContentId == WaveCheckpointCompatibility.BridgeContentId)
                return GetHistoricalBridge().CreateSimulationForCheckpoint(normalized);

            return normalized.scenarioContentId == WaveCheckpointCompatibility.NativeContentId ||
                   WaveCheckpointCompatibility.IsBridgeContent(normalized.scenarioContentId) ||
                   WaveCheckpointCompatibility.IsAbilityBossContent(normalized.scenarioContentId)
                ? CreateSimulationCore(null, historical: false, CreateProgressionRules())
                : CreateSimulationCore(null, historical: false);
        }

        private BattleScenarioConfig GetHistoricalBridge()
        {
            if (historicalScenario == null ||
                historicalScenario.ScenarioContentId != WaveCheckpointCompatibility.LegacyBridgeContentId)
                throw new ArgumentException("Bridge v2 requires the Bridge v1 scenario.");
            return historicalScenario;
        }

        private void ValidateFinalMission()
        {
            var originalBoss = scenarioContentId == WaveCheckpointCompatibility.AbilityBossContentId;
            var openingBalance = scenarioContentId == WaveCheckpointCompatibility.ProductionAbilityBossContentId;
            if (historicalScenario == null || historicalScenario == this ||
                historicalScenario.ScenarioContentId != WaveCheckpointCompatibility.NativeContentId ||
                sharedScenario == null || sharedScenario.enemyId != "shade" || historicalScenario.sharedScenario != sharedScenario ||
                abilityRulesId != "rift-seal-v1" || boss == null || boss.id != "rift-warden" ||
                boss.maxHealth != (originalBoss ? 1000 : 600) || boss.speed != 1f || boss.armor != 5 || boss.leakDamage != 20 || boss.reward != 50 ||
                enemyReward != 5 || waveCompletionBonus != 20 || waves == null || waves.Length != 8)
                throw new ArgumentException("Final mission requires versioned boss, enabled ability and historical source.");
            if (!originalBoss)
            {
                var historicalId = openingBalance ? WaveCheckpointCompatibility.BalancedAbilityBossContentId
                    : WaveCheckpointCompatibility.AbilityBossContentId;
                if (historicalBossScenario == null || historicalBossScenario == this ||
                    historicalBossScenario.scenarioContentId != historicalId ||
                    historicalBossScenario.historicalScenario != historicalScenario || historicalBossScenario.sharedScenario != sharedScenario)
                    throw new ArgumentException("Balanced mission requires exact historical boss source.");
                historicalBossScenario.CreateSimulation();
            }
            historicalScenario.CreateSimulation();
            if (towerArchetypes == null || towerArchetypes.Length != 0 || reactions == null || reactions.Length != 0)
                throw new ArgumentException("Final wrapper must use the shared catalogs.");
            for (var i = 0; i < 8; i++)
            {
                var wave = waves[i];
                if (wave == null || wave.firstSpawnTick != 0 || wave.spawnIntervalTicks != 30 || wave.enemyCount != 5 + i)
                    throw new ArgumentException("Final mission must preserve approved wave schedule.");
                var overrideSpeed = wave.enemySpeedOverride;
                var validSpeed = openingBalance && i < 4
                    ? overrideSpeed > 0 && overrideSpeed < sharedScenario.speed
                    : overrideSpeed == 0;
                if (!validSpeed)
                    throw new ArgumentException("Speed override is required only for the four opening waves of v3.");

                if (i < 7)
                {
                    if (wave.groups != null && wave.groups.Length != 0) throw new ArgumentException("Groups only in final wave.");
                }
                else if (wave.groups == null || wave.groups.Length != 2 ||
                    !Matches(wave.groups[0], sharedScenario.enemyId, 11, 0) || !Matches(wave.groups[1], "rift-warden", 1, 330))
                    throw new ArgumentException("Wave8 requires eleven Shade then one rift-warden at330.");
            }
        }
        private static bool Matches(SpawnGroupSettings g, string id, int count, int first) => g != null &&
            g.enemyId == id && g.count == count && g.firstSpawnTick == first && g.spawnIntervalTicks == 30;

        // Явный исторический test path; production New Game никогда его не вызывает.
        internal BattleSimulation CreateHistoricalAllOpenSimulation(ReactionCatalog reactions = null) =>
            WaveCheckpointCompatibility.IsAbilityBossContent(scenarioContentId)
                ? historicalScenario.CreateHistoricalAllOpenSimulation(reactions)
                : CreateSimulationCore(reactions, historical: ReferenceEquals(reactions, ReactionCatalog.Empty));

        internal BattleSimulation CreateSimulation(ReactionCatalog reactionCatalog)
        {
            if (reactionCatalog == null)
            {
                throw new ArgumentNullException(nameof(reactionCatalog));
            }

            return CreateSimulationCore(reactionCatalog,
                historical: ReferenceEquals(reactionCatalog, ReactionCatalog.Empty));
        }

        internal BattleSimulation CreateSimulation(ElementUnlockRules rules)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            if (waves == null || waves.Length != 8 || rules.StartingOptions.Count != 2 ||
                rules.StartingOptions[0] != ElementKind.Flame || rules.StartingOptions[1] != ElementKind.Gale ||
                rules.ChoiceWaves.Count != 2 || rules.ChoiceWaves[0] != 3 || rules.ChoiceWaves[1] != 6)
                throw new ArgumentException("Native MVP requires Flame/Gale, milestones 3/6 and eight waves.", nameof(rules));
            return CreateSimulationCore(null, historical: false, rules);
        }

        private IReadOnlyList<GridCoordinate> BuildSites(BattleScenarioConfig terrain, BlessingRules blessings)
        {
            if (blessings == null || !CampaignCatalog.UsesCampaignGrid(blessings.ContentId))
                return IsCustomMap ? Array.ConvertAll(buildCells, cell => new GridCoordinate(cell.x, cell.y)) : null;

            // От верхнего ряда к нижнему, слева направо. BattleGrid отдельно запрещает пересечение пути.
            if (terrain.cellSize != 1f || campaignBuildRows?.Length != terrain.gridHeight)
                throw new ArgumentException($"Invalid campaign grid for {blessings.ContentId}.");
            var cells = new List<GridCoordinate>();
            var y = terrain.gridOrigin.y + terrain.gridHeight;
            foreach (var row in campaignBuildRows)
            {
                if (row?.Length != terrain.gridWidth) throw new ArgumentException("Invalid build row width.");
                y--;
                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x] == 'X') cells.Add(new GridCoordinate(terrain.gridOrigin.x + x, y));
                    else if (row[x] != '.') throw new ArgumentException("Unknown build cell marker.");
                }
            }
            if (cells.Count == 0) throw new ArgumentException("Campaign grid has no build sites.");
            return cells;
        }

        private BattleSimulation CreateSimulationCore(ReactionCatalog reactionCatalog, bool historical,
            ElementUnlockRules rules = null, TowerUpgradeBalance upgradeBalance = null, string swarmContentId = null, bool bridgeFlyers = false,
            BlessingRules blessings = null)
        {
            var final = WaveCheckpointCompatibility.IsAbilityBossContent(scenarioContentId);
            var customMap = IsCustomMap;
            var armoredBridge = scenarioContentId == WaveCheckpointCompatibility.BridgeContentId;
            if (final) ValidateFinalMission();
            var shared = sharedScenario != null ? sharedScenario : this;
            if (customMap && (shared == this || buildCells == null || buildCells.Length == 0 ||
                           boss == null || boss.id != "rift-warden" || abilityRulesId != "rift-seal-v1"))
                throw new ArgumentException("This mission requires shared catalogs, build cells, Warden and Rift Seal.");
            EnemyDefinition armoredEnemy = null;
            if (armoredBridge) GetHistoricalBridge();
            if (customMap && scenarioContentId != WaveCheckpointCompatibility.LegacyBridgeContentId)
            {
                if (armoredShade == null || armoredShade.id != ArmoredShadeId || armoredShade.armor <= 0 ||
                    armoredShade.speed >= shared.speed)
                    throw new ArgumentException("This mission requires a slower Shade with armor.");
                armoredEnemy = armoredShade.Create();
            }
            var terrain = customMap ? this : shared;
            // Даже historical override сначала проверяет production data, без fallback на Empty.
            var productionReactions = CreateReactionCatalog(shared);
            reactionCatalog = reactionCatalog ?? productionReactions;
            var gridPoints = new GridCoordinate[terrain.waypoints.Length];
            for (var index = 0; index < gridPoints.Length; index++)
            {
                gridPoints[index] = new GridCoordinate(
                    terrain.waypoints[index].x,
                    terrain.waypoints[index].y);
            }

            var map = new GridMapDefinition(
                terrain.gridWidth,
                terrain.gridHeight,
                new GridCoordinate(terrain.gridOrigin.x, terrain.gridOrigin.y),
                terrain.cellSize,
                BuildSites(terrain, blessings));
            var path = new PathDefinition(gridPoints);
            if (customMap)
                foreach (var point in gridPoints)
                    if (!map.TryGetCoordinate(new PathPosition(point.X, point.Y), out _))
                        throw new ArgumentException("Mission waypoints must be inside the grid.");
            var enemy = new EnemyDefinition(
                new EnemyDefinitionId(shared.enemyId),
                shared.maxHealth,
                shared.speed,
                shared.leakDamage,
                enemyReward,
                shared.enemyArmor);
            var towerCatalog = CreateTowerCatalog(shared, upgradeBalance, rules);
            if (historical)
            {
                // Только явный test path Empty выбирает прежние objects из уже validated каталога.
                var previous = new List<TowerArchetypeDefinition>(5);
                for (var index = 0; index < towerCatalog.Archetypes.Count; index++)
                {
                    var archetype = towerCatalog.Archetypes[index];
                    var id = archetype.Id.Value;
                    if (id == shared.towerId || id == "flame" || id == "tide" || id == "gale" || id == "stone")
                    {
                        previous.Add(archetype);
                    }
                }

                towerCatalog = new TowerCatalog(previous);
            }

            if (waves == null || waves.Length == 0)
            {
                if (customMap) throw new ArgumentException("Missing campaign waves.");
                var legacyWave = new WaveDefinition(
                    enemy,
                    shared.enemyCount,
                    shared.firstSpawnTick,
                    shared.spawnIntervalTicks);
                return new BattleSimulation(
                    map,
                    path,
                    legacyWave,
                    towerCatalog,
                    shared.baseHealth,
                    shared.startingGold,
                    reactionCatalog);
            }

            EnemyDefinition swarmEnemy = null;
            if (swarmContentId != null)
            {
                if (swarm == null || swarm.id != SwarmId || swarm.armor != 0 || swarm.maxHealth >= enemy.MaxHealth ||
                    swarmReplacement == null || swarmReplacement.enemyId != SwarmId)
                    throw new ArgumentException("The Observatory playtest requires a valid Swarm replacement.");
                var health = swarmContentId == WaveCheckpointCompatibility.ObservatorySwarmContentId
                    ? swarm.maxHealth : swarmV2Health;
                if (health >= enemy.MaxHealth)
                    throw new ArgumentException("Swarm spirits must have less health than Shades.");
                swarmEnemy = new EnemyDefinition(new EnemyDefinitionId(swarm.id),
                    health, swarm.speed, swarm.leakDamage, swarm.reward, swarm.armor);
            }
            EnemyDefinition groupedSwarm = null;
            if (HasGroupedSwarm)
            {
                if (swarm == null || swarm.id != SwarmId || swarm.armor != 0 ||
                    swarm.maxHealth >= enemy.MaxHealth || swarm.speed <= enemy.Speed)
                    throw new ArgumentException("This mission requires light, unarmored Swarm enemies.");
                groupedSwarm = swarm.Create();
            }
            var flyerEnemy = HasCampaignFlyers ? CreateFlyer(enemy) : null;
            var schedule = CampaignCatalog.ScheduleFor(blessings?.ContentId);
            var sequence = schedule != null
                ? schedule.Build(enemy, armoredEnemy, swarmEnemy ?? groupedSwarm, flyerEnemy, boss.Create())
                : HistoricalWaves(final, customMap, bridgeFlyers, enemy, armoredEnemy, swarmEnemy, groupedSwarm, flyerEnemy);

            var sanctuaryV5 = final && rules?.EvolutionId != null;
            if (sanctuaryV5 && sanctuaryV5StartingGold <= 0)
                throw new ArgumentException("Sanctuary v5 requires a starting budget.");
            return new BattleSimulation(
                map,
                path,
                sequence,
                towerCatalog,
                terrain.baseHealth,
                sanctuaryV5 ? sanctuaryV5StartingGold : terrain.startingGold,
                schedule?.Bonus ?? waveCompletionBonus,
                reactionCatalog, rules, final || customMap ? AbilityDefinition.RiftSeal : null, blessings);
        }

        private WaveDefinition[] HistoricalWaves(bool final, bool customMap, bool bridgeFlyers, EnemyDefinition enemy,
            EnemyDefinition armoredEnemy, EnemyDefinition swarmEnemy, EnemyDefinition groupedSwarm, EnemyDefinition flyerEnemy)
        {
            var sequence = new WaveDefinition[waves.Length];
            for (var index = 0; index < waves.Length; index++)
            {
                var settings = waves[index] ?? throw new ArgumentException("Missing wave settings.");
                var waveEnemy = (customMap || scenarioContentId == WaveCheckpointCompatibility.ProductionAbilityBossContentId) &&
                    settings.enemySpeedOverride > 0
                    ? new EnemyDefinition(enemy.Id, enemy.MaxHealth, settings.enemySpeedOverride, enemy.LeakDamage, enemy.Reward, enemy.Armor)
                    : enemy;
                if (settings.groups != null && settings.groups.Length > 0)
                {
                    if (!final && !customMap) throw new ArgumentException("Historical content cannot contain multi-group waves.");
                    var groups = new WaveSpawnGroup[settings.groups.Length];
                    for (var g = 0; g < groups.Length; g++)
                    {
                        var data = settings.groups[g] ?? throw new ArgumentException("Missing group settings.");
                        if (swarmEnemy != null && index == SwarmWaveIndex && data.enemyId == enemy.Id.Value)
                        {
                            groups[g] = new WaveSpawnGroup(swarmEnemy, swarmReplacement.count,
                                swarmReplacement.firstSpawnTick, swarmReplacement.spawnIntervalTicks);
                            continue;
                        }
                        var definition = data.enemyId == enemy.Id.Value ? waveEnemy :
                            data.enemyId == boss.id ? boss.Create() :
                            armoredEnemy != null && data.enemyId == ArmoredShadeId ? armoredEnemy :
                            flyerEnemy != null && data.enemyId == FlyerId ? flyerEnemy :
                            groupedSwarm != null && data.enemyId == SwarmId ? groupedSwarm :
                            throw new ArgumentException("Unknown group enemy ID.");
                        groups[g] = new WaveSpawnGroup(definition, data.count, data.firstSpawnTick, data.spawnIntervalTicks);
                    }
                    sequence[index] = bridgeFlyers && index == BridgeFlyerPlaytest.WaveIndex
                        ? ReplaceWithFlyers(groups, waveEnemy)
                        : new WaveDefinition(groups);
                    continue;
                }
                sequence[index] = new WaveDefinition(
                    waveEnemy,
                    settings.enemyCount,
                    settings.firstSpawnTick,
                    settings.spawnIntervalTicks);
            }

            return sequence;
        }

        private static EnemyDefinition CreateFlyer(EnemyDefinition shade) =>
            new EnemyDefinition(new EnemyDefinitionId(FlyerId), FlyerHealth, FlyerSpeed, shade.LeakDamage, shade.Reward, armor: 0);

        private static WaveDefinition ReplaceWithFlyers(WaveSpawnGroup[] groups, EnemyDefinition shade)
        {
            var shadeIndex = Array.FindIndex(groups, group => group.Enemy.Id == shade.Id);
            if (shadeIndex < 0 || groups[shadeIndex].Count != 5 ||
                Array.FindLastIndex(groups, group => group.Enemy.Id == shade.Id) != shadeIndex ||
                FlyerHealth >= shade.MaxHealth || FlyerSpeed <= shade.Speed)
                throw new ArgumentException("The Bridge comparison requires one group of five slower, sturdier Shades.");

            var source = groups[shadeIndex];
            var flyer = CreateFlyer(shade);
            // Берём через один слот исходной группы. Тики появления всех врагов сохраняются.
            Array.Resize(ref groups, groups.Length + 1);
            groups[shadeIndex] = new WaveSpawnGroup(flyer, 3, source.FirstSpawnTick, 2 * source.SpawnIntervalTicks);
            groups[^1] = new WaveSpawnGroup(shade, 2, source.FirstSpawnTick + source.SpawnIntervalTicks,
                2 * source.SpawnIntervalTicks);
            return new WaveDefinition(groups);
        }

        internal (TowerCatalog towers, ReactionCatalog reactions) CreateGuideCatalogs()
        {
            var shared = sharedScenario != null ? sharedScenario : this;
            var rules = CampaignCatalog.EvolutionFor(CurrentContentId);
            return (CreateTowerCatalog(shared, TowerUpgradeBalance.Load(), rules), CreateReactionCatalog(shared));
        }

        private static TowerCatalog CreateTowerCatalog(
            BattleScenarioConfig shared, TowerUpgradeBalance upgradeBalance, ElementUnlockRules rules)
        {
            var upgradeCount = shared.towerUpgrades?.Length ?? 0;
            var legacyLevels = new TowerDefinition[upgradeCount + 1];
            legacyLevels[0] = new TowerDefinition(
                new TowerDefinitionId(shared.towerId),
                shared.towerPrice,
                shared.towerRange,
                shared.towerFireRate,
                shared.towerDamage);
            for (var index = 0; index < upgradeCount; index++)
            {
                var upgrade = shared.towerUpgrades[index] ?? throw new ArgumentException(
                    "Tower upgrades cannot contain null entries.",
                    nameof(towerUpgrades));
                legacyLevels[index + 1] = new TowerDefinition(
                    new TowerDefinitionId(shared.towerId),
                    upgrade.price,
                    upgrade.range,
                    upgrade.fireRate,
                    upgrade.damage);
            }

            var requiredIds = new[] { "flame", "tide", "gale", "stone", "steam", "storm" };
            var requirements = new[]
            {
                new[] { ElementKind.Flame }, new[] { ElementKind.Tide },
                new[] { ElementKind.Gale }, new[] { ElementKind.Stone },
                new[] { ElementKind.Flame, ElementKind.Tide }, new[] { ElementKind.Tide, ElementKind.Gale }
            };
            if (shared.towerArchetypes == null || shared.towerArchetypes.Length != requiredIds.Length)
            {
                throw new ArgumentException("Exactly six visible tower archetypes are required.", nameof(towerArchetypes));
            }

            var archetypes = new List<TowerArchetypeDefinition>(7)
            {
                new TowerArchetypeDefinition(new TowerDefinitionId(shared.towerId), false, legacyLevels)
            };
            for (var archetypeIndex = 0; archetypeIndex < requiredIds.Length; archetypeIndex++)
            {
                var settings = shared.towerArchetypes[archetypeIndex];
                if (settings == null || settings.id != requiredIds[archetypeIndex] || !settings.showInCatalog)
                {
                    throw new ArgumentException("Tower catalog must use FLAME/TIDE/GALE/STONE/STEAM/STORM order and visibility.",
                        nameof(towerArchetypes));
                }

                var hybrid = settings.id is "steam" or "storm";
                var levels = new TowerDefinition[settings.levels?.Length ?? 0];
                for (var index = 0; index < levels.Length; index++)
                {
                    var level = settings.levels[index] ?? throw new ArgumentException("Tower level cannot be null.", nameof(towerArchetypes));
                    StatusEffectDefinition statusDefinition = null;
                    ReactionPayload intrinsic = null;
                    if (hybrid)
                    {
                        var requiredKind = settings.id == "steam" ? ReactionKind.Steam : ReactionKind.Storm;
                        if (!level.hasIntrinsicReaction || level.intrinsicReaction == null ||
                            level.intrinsicReaction.kind != requiredKind || level.armorPenetration != 0 ||
                            !IsEmptyStatus(level.statusEffect))
                        {
                            throw new ArgumentException($"Hybrid {settings.id} requires only its matching intrinsic payload.", nameof(towerArchetypes));
                        }
                        var payload = level.intrinsicReaction;
                        intrinsic = new ReactionPayload(payload.kind, payload.damagePercent, payload.range, payload.targetLimit);
                    }
                    else
                    {
                        var status = level.statusEffect;
                        if (level.hasIntrinsicReaction || !IsEmptyPayload(level.intrinsicReaction) ||
                            status == null || (int)status.kind != archetypeIndex)
                        {
                            throw new ArgumentException($"Basic {settings.id} requires its matching status and no intrinsic payload.", nameof(towerArchetypes));
                        }
                        statusDefinition = new StatusEffectDefinition(status.kind, status.power, status.durationTicks, status.damageIntervalTicks);
                    }
                    var range = upgradeBalance != null && settings.id == "flame"
                        ? upgradeBalance.FlameRange(index, level.range) : level.range;
                    levels[index] = new TowerDefinition(new TowerDefinitionId(settings.id), level.price,
                        range, level.fireRate, level.damage, statusDefinition, level.armorPenetration, intrinsic);
                }
                var id = new TowerDefinitionId(settings.id);
                archetypes.Add(new TowerArchetypeDefinition(id, rules?.EvolutionId == null || !hybrid, levels,
                    requirements[archetypeIndex]));
            }
            if (rules == ElementUnlockRules.ExpandedEvolution)
                ExpandedHybridBalance.Load().AppendTo(archetypes);
            return new TowerCatalog(archetypes);
        }

        // Unity inline serialization представляет null class как объект с нулевыми полями.
        private static bool IsEmptyStatus(StatusEffectSettings status) => status == null ||
            (status.kind == default && status.power == 0 && status.durationTicks == 0 && status.damageIntervalTicks == 0);

        private static bool IsEmptyPayload(ReactionPayloadSettings payload) => payload == null ||
            (payload.kind == default && payload.damagePercent == 0 && payload.range == 0f && payload.targetLimit == 0);

        private static ReactionCatalog CreateReactionCatalog(BattleScenarioConfig shared)
        {
            if (shared.reactions == null || shared.reactions.Length != 2)
                throw new ArgumentException("Both production reaction definitions are required.", nameof(reactions));
            var definitions = new ReactionDefinition[2];
            for (var index = 0; index < definitions.Length; index++)
            {
                var settings = shared.reactions[index];
                if (settings == null || (int)settings.kind != index || settings.priority != index)
                    throw new ArgumentException("Production reactions require Steam/Storm with priorities 0/1.", nameof(reactions));
                definitions[index] = new ReactionDefinition(new ReactionPayload(settings.kind, settings.damagePercent,
                    settings.range, settings.targetLimit), settings.cooldownTicks, settings.priority);
            }
            return new ReactionCatalog(definitions);
        }

        private static TowerArchetypeSettings[] CreateDefaultTowerArchetypes()
        {
            return new[]
            {
                CreateArchetype(
                    "flame",
                    CreateLevel(70, 12, 3f, 1f, StatusKind.Burn, 3, 90, 15),
                    CreateLevel(105, 16, 3f, 1.1f, StatusKind.Burn, 4, 105, 15),
                    CreateLevel(140, 22, 3.2f, 1.2f, StatusKind.Burn, 6, 120, 15)),
                CreateArchetype(
                    "tide",
                    CreateLevel(60, 10, 3.5f, 0.8f, StatusKind.Wet, 20, 60, 0),
                    CreateLevel(90, 14, 3.5f, 0.9f, StatusKind.Wet, 25, 75, 0),
                    CreateLevel(120, 18, 3.5f, 1f, StatusKind.Wet, 30, 90, 0)),
                CreateArchetype(
                    "gale",
                    CreateLevel(80, 6, 3f, 3f, StatusKind.Gust, 20, 45, 0),
                    CreateLevel(120, 8, 3.2f, 3.5f, StatusKind.Gust, 30, 60, 0),
                    CreateLevel(160, 10, 3.5f, 4f, StatusKind.Gust, 40, 75, 0)),
                CreateArchetype(
                    "stone",
                    CreateLevel(90, 40, 2.5f, 0.5f, StatusKind.Crack, 2, 90, 0, 4),
                    CreateLevel(135, 55, 2.75f, 0.55f, StatusKind.Crack, 3, 105, 0, 6),
                    CreateLevel(180, 75, 3f, 0.6f, StatusKind.Crack, 4, 120, 0, 8)),
                CreateArchetype("steam",
                    CreateHybridLevel(110, 18, 3f, .8f, ReactionKind.Steam, 100, 1.25f, 4),
                    CreateHybridLevel(165, 25, 3.2f, .9f, ReactionKind.Steam, 125, 1.5f, 4),
                    CreateHybridLevel(220, 34, 3.4f, 1f, ReactionKind.Steam, 150, 1.75f, 4)),
                CreateArchetype("storm",
                    CreateHybridLevel(110, 9, 3.5f, 1.5f, ReactionKind.Storm, 75, 2f, 2),
                    CreateHybridLevel(165, 13, 3.5f, 1.7f, ReactionKind.Storm, 90, 2.25f, 2),
                    CreateHybridLevel(220, 18, 3.75f, 2f, ReactionKind.Storm, 100, 2.5f, 2))
            };
        }

        private static TowerArchetypeSettings CreateArchetype(
            string id,
            params TowerLevelSettings[] levels)
        {
            return new TowerArchetypeSettings
            {
                id = id,
                showInCatalog = true,
                levels = levels
            };
        }

        private static TowerLevelSettings CreateLevel(
            int price,
            int damage,
            float range,
            float fireRate,
            StatusKind kind,
            int power,
            int durationTicks,
            int damageIntervalTicks,
            int armorPenetration = 0)
        {
            return new TowerLevelSettings
            {
                price = price,
                damage = damage,
                range = range,
                fireRate = fireRate,
                armorPenetration = armorPenetration,
                statusEffect = new StatusEffectSettings
                {
                    kind = kind,
                    power = power,
                    durationTicks = durationTicks,
                    damageIntervalTicks = damageIntervalTicks
                }
            };
        }

        private static TowerLevelSettings CreateHybridLevel(int price, int damage, float range, float fireRate,
            ReactionKind kind, int damagePercent, float reactionRange, int targetLimit)
        {
            return new TowerLevelSettings
            {
                price = price, damage = damage, range = range, fireRate = fireRate,
                hasIntrinsicReaction = true,
                intrinsicReaction = new ReactionPayloadSettings
                { kind = kind, damagePercent = damagePercent, range = reactionRange, targetLimit = targetLimit }
            };
        }

        private void OnValidate()
        {
            baseHealth = Mathf.Max(1, baseHealth);
            maxHealth = Mathf.Max(1, maxHealth);
            speed = Mathf.Max(0.01f, speed);
            leakDamage = Mathf.Max(1, leakDamage);
            enemyCount = Mathf.Max(1, enemyCount);
            firstSpawnTick = Mathf.Max(0, firstSpawnTick);
            spawnIntervalTicks = Mathf.Max(1, spawnIntervalTicks);
            gridWidth = Mathf.Max(1, gridWidth);
            gridHeight = Mathf.Max(1, gridHeight);
            cellSize = Mathf.Max(0.01f, cellSize);
            startingGold = Mathf.Max(0, startingGold);
            towerPrice = Mathf.Max(0, towerPrice);
            towerRange = Mathf.Max(0.01f, towerRange);
            towerFireRate = Mathf.Max(0.01f, towerFireRate);
            towerDamage = Mathf.Max(1, towerDamage);
            enemyReward = Mathf.Max(0, enemyReward);
            waveCompletionBonus = Mathf.Max(0, waveCompletionBonus);
            if (towerUpgrades != null)
            {
                foreach (var upgrade in towerUpgrades)
                {
                    if (upgrade == null)
                    {
                        continue;
                    }

                    upgrade.price = Mathf.Max(0, upgrade.price);
                    upgrade.range = Mathf.Max(0.01f, upgrade.range);
                    upgrade.fireRate = Mathf.Max(0.01f, upgrade.fireRate);
                    upgrade.damage = Mathf.Max(1, upgrade.damage);
                }
            }

            if (waves == null)
            {
                return;
            }

            foreach (var wave in waves)
            {
                if (wave == null)
                {
                    continue;
                }

                wave.enemyCount = Mathf.Max(1, wave.enemyCount);
                wave.firstSpawnTick = Mathf.Max(0, wave.firstSpawnTick);
                wave.spawnIntervalTicks = Mathf.Max(1, wave.spawnIntervalTicks);
            }
        }
    }
}
