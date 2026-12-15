using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Veilward.Domain;
using Veilward.Editor;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class BattleSceneBuilderTests
    {
        [Test]
        public void RegBattle185_BuilderRecreatesMissingEightWaveWithNativeSettings()
        {
            const string path = "Assets/_Game/Configs/EightWaveAbilityBossV3.asset";
            var paths = new List<string> { path, path + ".meta", "Assets/_Game/Configs/TestWave.asset",
                "Assets/_Game/Scenes/Battle.unity", "Assets/_Game/Scenes/MainMenu.unity",
                "Assets/_Game/Prefabs/Shade.prefab", "Assets/_Game/Prefabs/TestTower.prefab" };
            paths.AddRange(Directory.GetFiles("Assets/_Game/Art/Materials", "*.mat"));
            var before = new Dictionary<string, byte[]>();
            foreach (var file in paths) before[file] = File.ReadAllBytes(file);
            var saved = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(path);
            var expectedGrid = saved.CreateSessionSimulation(saved.NewGameContentId).Grid;
            try
            {
                Assert.That(AssetDatabase.DeleteAsset(path), Is.True);
                Assert.DoesNotThrow(() => BattleSceneBuilder.Build());
                var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(path);
                Assert.That(config.ScenarioContentId, Is.EqualTo("eight-wave-ability-boss-v3"));
                var actualGrid = config.CreateSessionSimulation(config.NewGameContentId).Grid;
                var map = expectedGrid.Map;
                for (int x = map.Origin.X; x < map.Origin.X + map.Width; x++)
                for (int z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
                {
                    var cell = new GridCoordinate(x, z);
                    Assert.That(actualGrid.GetState(cell), Is.EqualTo(expectedGrid.GetState(cell)), cell.ToString());
                }
                var simulation = config.CreateSimulation();
                Assert.That(simulation.State.WaveCount, Is.EqualTo(8));
                Assert.That(simulation.State.ElementProgression.PendingChoiceId, Is.EqualTo("start-resonance"));
                Assert.That(BattleAssetValidator.ValidateSavedBattle(), Is.Empty);
                Assert.That(BattleAssetValidator.ValidateSavedMainMenu(), Is.Empty);
            }
            finally
            {
                foreach (var pair in before) File.WriteAllBytes(pair.Key, pair.Value);
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
                foreach (var pair in before) CollectionAssert.AreEqual(pair.Value, File.ReadAllBytes(pair.Key), pair.Key);
            }
        }

        [Test]
        public void SunkenArchive_UsesReleasedSwarmAndReactionsInSixWaves()
        {
            var archive = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/SunkenArchive.asset")
                .CreateSessionSimulation(WaveCheckpointCompatibility.SunkenArchiveContentId);
            var observatory = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/Observatory.asset")
                .CreateSessionSimulation(WaveCheckpointCompatibility.ObservatorySwarmV2ContentId);
            var reference = observatory.Waves[4].Groups.Single(group => group.Enemy.Id.Value == BattleScenarioConfig.SwarmId);
            var groupIds = archive.Waves.Select(wave => wave.Groups.Single().Enemy.Id.Value);
            Assert.That(groupIds, Is.EqualTo(new[] { "shade", "shade", "swarm", "armored-shade", "swarm", "armored-shade" }));
            foreach (var index in new[] { 2, 4 })
            {
                var group = archive.Waves[index].Groups.Single();
                Assert.That(group.SpawnIntervalTicks, Is.EqualTo(reference.SpawnIntervalTicks));
                Assert.That((group.Enemy.MaxHealth, group.Enemy.Speed, group.Enemy.Armor, group.Enemy.LeakDamage, group.Enemy.Reward),
                    Is.EqualTo((reference.Enemy.MaxHealth, reference.Enemy.Speed, reference.Enemy.Armor,
                        reference.Enemy.LeakDamage, reference.Enemy.Reward)));
                Assert.That(group.Count, Is.LessThan(reference.Count));
            }
            Assert.That(archive.Waves[2].Count, Is.LessThan(archive.Waves[4].Count));
            foreach (var index in new[] { 3, 5 })
            {
                var group = archive.Waves[index].Groups.Single();
                Assert.That(group.Enemy.Armor, Is.Positive);
                Assert.That(group.SpawnIntervalTicks * group.Enemy.Speed / SimulationTiming.TicksPerSecond,
                    Is.GreaterThan(archive.ReactionCatalog.Get(ReactionKind.Storm).Payload.Range));
            }

            foreach (var kind in new[] { ReactionKind.Steam, ReactionKind.Storm })
            {
                var actual = archive.ReactionCatalog.Get(kind);
                var released = observatory.ReactionCatalog.Get(kind);
                Assert.That((actual.Payload.DamagePercent, actual.Payload.Range, actual.Payload.TargetLimit, actual.CooldownTicks),
                    Is.EqualTo((released.Payload.DamagePercent, released.Payload.Range, released.Payload.TargetLimit, released.CooldownTicks)));
            }

            var path = archive.Path.Points;
            var entry = path[3];
            var exit = path[4];
            var laneSeparation = Mathf.Abs(entry.Y - exit.Y);
            Assert.That(path[2].Y, Is.EqualTo(entry.Y));
            Assert.That(path[5].Y, Is.EqualTo(exit.Y));
            Assert.That(path[2].X, Is.LessThan(entry.X));
            Assert.That(path[5].X, Is.LessThan(exit.X));
            Assert.That(entry.X, Is.EqualTo(exit.X));
            Assert.That(laneSeparation, Is.GreaterThan(0));
            Assert.That(laneSeparation, Is.LessThanOrEqualTo(archive.ReactionCatalog.Get(ReactionKind.Storm).Payload.Range));
        }

        [Test]
        public void CrimsonGate_UsesReleasedEnemiesAndRiftSealInSixWaves()
        {
            var gateConfig = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/CrimsonGate.asset");
            var gate = gateConfig.CreateSessionSimulation(WaveCheckpointCompatibility.CrimsonGateContentId);
            var archive = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/SunkenArchive.asset")
                .CreateSimulation();
            var pass = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/StormPass.asset")
                .CreateSimulation();
            Assert.That(gate.Waves.Count, Is.EqualTo(6));
            Assert.That(gate.AbilityDefinition, Is.SameAs(AbilityDefinition.RiftSeal));
            var final = gate.Waves[5].Groups;
            Assert.That(final.Select(group => group.Enemy.Id.Value),
                Is.EqualTo(new[] { "armored-shade", "swarm", "flyer" }));
            var releasedFlyer = pass.Waves.SelectMany(wave => wave.Groups)
                .First(group => group.Enemy.Id.Value == BattleScenarioConfig.FlyerId);
            var reference = new[] { archive.Waves[5].Groups.Single(), archive.Waves[4].Groups.Single(), releasedFlyer };
            for (var index = 0; index < final.Count; index++)
            {
                var enemy = final[index].Enemy;
                var released = reference[index].Enemy;
                Assert.That((enemy.MaxHealth, enemy.Armor, enemy.Speed, enemy.LeakDamage, enemy.Reward),
                    Is.EqualTo((released.MaxHealth, released.Armor, released.Speed, released.LeakDamage, released.Reward)));
            }
            Assert.That(final[0].FirstSpawnTick + (final[0].Count - 1) * final[0].SpawnIntervalTicks,
                Is.LessThan(final[1].FirstSpawnTick));
            Assert.That(final[2].FirstSpawnTick, Is.InRange(final[1].FirstSpawnTick,
                final[1].FirstSpawnTick + (final[1].Count - 1) * final[1].SpawnIntervalTicks));
        }

        [Test]
        public void LastSeal_UsesReleasedWardenAndFlyersOvertakeHim()
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/LastSeal.asset");
            var final = config.CreateSessionSimulation(WaveCheckpointCompatibility.LastSealContentId);
            var sanctuary = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/EightWaveAbilityBossV3.asset")
                .CreateSimulation();
            Assert.That(final.Waves.Count, Is.EqualTo(6));
            Assert.That(final.AbilityDefinition, Is.SameAs(AbilityDefinition.RiftSeal));
            Assert.That(final.Waves[4].Groups.Select(group => group.Enemy.Id.Value),
                Is.EqualTo(new[] { "swarm", "armored-shade" }));
            var schedule = final.Waves[5].Schedule;
            var swarm = schedule.Where(spawn => spawn.Enemy.Id.Value == "swarm").ToArray();
            var boss = schedule.Single(spawn => spawn.Enemy.Id.Value == "rift-warden");
            var flyers = schedule.Where(spawn => spawn.Enemy.Id.Value == "flyer").ToArray();
            var released = sanctuary.Waves[7].Groups.Single(group => group.Enemy.Id.Value == "rift-warden").Enemy;
            Assert.That((boss.Enemy.MaxHealth, boss.Enemy.Armor, boss.Enemy.Speed, boss.Enemy.LeakDamage, boss.Enemy.Reward),
                Is.EqualTo((released.MaxHealth, released.Armor, released.Speed, released.LeakDamage, released.Reward)));
            Assert.That(swarm.Last().RelativeTick, Is.LessThan(boss.RelativeTick));
            Assert.That(flyers.First().RelativeTick, Is.GreaterThan(boss.RelativeTick));
            foreach (var flyer in flyers)
            {
                Assert.That(flyer.Enemy.Speed, Is.GreaterThan(boss.Enemy.Speed));
                var gap = (flyer.RelativeTick - boss.RelativeTick) * boss.Enemy.Speed / SimulationTiming.TicksPerSecond;
                var catchUp = gap / (flyer.Enemy.Speed - boss.Enemy.Speed);
                Assert.That(gap + catchUp * boss.Enemy.Speed, Is.LessThan(final.Path.TotalLength));
            }
        }

        [TestCase("Rebuild Campaign Menu")]
        [TestCase("Rebuild Player UI")]
        public void Rebuild_PreservesAuthoredCampaignLayout(string command)
        {
            const string menuPath = "Assets/_Game/Scenes/MainMenu.unity";
            const string battlePath = "Assets/_Game/Scenes/Battle.unity";
            var menuBytes = File.ReadAllBytes(menuPath);
            var battleBytes = File.ReadAllBytes(battlePath);
            var setup = EditorSceneManager.GetSceneManagerSetup();

            try
            {
                var scene = EditorSceneManager.OpenScene(menuPath);
                using var menu = new SerializedObject(Object.FindFirstObjectByType<MainMenuController>());
                var missions = menu.FindProperty("missions");
                var garden = missions.GetArrayElementAtIndex(3);
                Assert.That(garden.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.wind_garden"));
                var position = garden.FindPropertyRelative("mapPosition");
                position.vector2Value += new Vector2(.013f, -.019f);
                var ruins = missions.GetArrayElementAtIndex(5);
                Assert.That(ruins.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.moonlit_ruins"));
                var ruinsPosition = ruins.FindPropertyRelative("mapPosition");
                ruinsPosition.vector2Value += new Vector2(-.021f, .017f);
                var pass = missions.GetArrayElementAtIndex(6);
                Assert.That(pass.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.storm_pass"));
                var passPosition = pass.FindPropertyRelative("mapPosition");
                passPosition.vector2Value += new Vector2(.025f, -.012f);
                var archive = missions.GetArrayElementAtIndex(7);
                Assert.That(archive.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.sunken_archive"));
                var archivePosition = archive.FindPropertyRelative("mapPosition");
                archivePosition.vector2Value += new Vector2(-.023f, .013f);
                var gate = missions.GetArrayElementAtIndex(8);
                Assert.That(gate.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.crimson_gate"));
                var gatePosition = gate.FindPropertyRelative("mapPosition");
                gatePosition.vector2Value += new Vector2(.019f, -.024f);
                var final = missions.GetArrayElementAtIndex(9);
                Assert.That(final.FindPropertyRelative("titleKey").stringValue, Is.EqualTo("mission.last_seal"));
                var finalPosition = final.FindPropertyRelative("mapPosition");
                finalPosition.vector2Value += new Vector2(-.017f, .021f);
                menu.ApplyModifiedPropertiesWithoutUndo();
                var expected = ReadPositions(missions);
                Assert.That(EditorSceneManager.SaveScene(scene), Is.True);

                Assert.That(EditorApplication.ExecuteMenuItem("VEILWARD/" + command), Is.True);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.OpenScene(menuPath);
                using var rebuilt = new SerializedObject(Object.FindFirstObjectByType<MainMenuController>());
                var actual = ReadPositions(rebuilt.FindProperty("missions"));
                TestContext.WriteLine($"{command}: Wind Garden {expected[3]:F4} → {actual[3]:F4}");
                TestContext.WriteLine($"{command}: Moonlit Ruins {expected[5]:F4} → {actual[5]:F4}");
                TestContext.WriteLine($"{command}: Sunken Archive {expected[7]:F4} → {actual[7]:F4}");
                TestContext.WriteLine($"{command}: Crimson Gate {expected[8]:F4} → {actual[8]:F4}");
                CollectionAssert.AreEqual(expected, actual);
            }
            finally
            {
                File.WriteAllBytes(menuPath, menuBytes);
                File.WriteAllBytes(battlePath, battleBytes);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                if (setup.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            static Vector2[] ReadPositions(SerializedProperty missions) =>
                Enumerable.Range(0, missions.arraySize)
                    .Select(index => missions.GetArrayElementAtIndex(index).FindPropertyRelative("mapPosition").vector2Value)
                    .ToArray();
        }

        [TestCase(4, false)]
        [TestCase(0, false)] [TestCase(3, false)] [TestCase(5, false)]
        [TestCase(4, true)] [TestCase(6, true)]
        public void RegBattle153_BuilderExtendsOnlyCompleteLegacyCatalog_RejectsMalformedWithoutWriting(int count, bool malformed)
        {
            const string path = "Assets/_Game/Configs/TestWave.asset";
            var before = File.ReadAllBytes(path);
            var scene = File.ReadAllBytes("Assets/_Game/Scenes/Battle.unity");
            var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(path);
            var originalName = config.name;
            try
            {
                var serialized = new SerializedObject(config);
                var catalog = serialized.FindProperty("towerArchetypes");
                catalog.arraySize = count;
                if (malformed) catalog.GetArrayElementAtIndex(0).FindPropertyRelative("id").stringValue = "unknown";
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config); AssetDatabase.SaveAssets();
                var damagedBytes = File.ReadAllBytes(path);
                if (count == 4 && !malformed)
                {
                    var basicBefore = catalog.GetArrayElementAtIndex(1).FindPropertyRelative("levels")
                        .GetArrayElementAtIndex(0).FindPropertyRelative("damage").intValue;
                    BattleSceneBuilder.Build();
                    Assert.That(config.name, Is.EqualTo(originalName));
                    Assert.That(config.CreateSimulation().TowerCatalog.Archetypes.Count, Is.EqualTo(7));
                    Assert.That(config.CreateSimulation().TowerCatalog.Get(new Domain.TowerDefinitionId("tide"))
                        .Levels[0].Damage, Is.EqualTo(basicBefore));
                    var extended = File.ReadAllBytes(path);
                    BattleSceneBuilder.Build();
                    CollectionAssert.AreEqual(extended, File.ReadAllBytes(path));
                }
                else
                {
                    Assert.Catch<System.ArgumentException>(() => BattleSceneBuilder.Build());
                    CollectionAssert.AreEqual(damagedBytes, File.ReadAllBytes(path));
                    CollectionAssert.AreEqual(scene, File.ReadAllBytes("Assets/_Game/Scenes/Battle.unity"));
                }
            }
            finally
            {
                File.WriteAllBytes(path, before); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                File.WriteAllBytes("Assets/_Game/Scenes/Battle.unity", scene);
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void RegBattle153_BuilderMigratesOnlyCompleteDefaultWrapperCopies()
        {
            const string path = "Assets/_Game/Configs/EightWave.asset";
            var before = File.ReadAllBytes(path);
            var defaults = BattleScenarioConfig.CreateDefault();
            try
            {
                var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(path);
                var serialized = new SerializedObject(config);
                var source = new SerializedObject(defaults);
                serialized.CopyFromSerializedProperty(source.FindProperty("towerArchetypes"));
                serialized.CopyFromSerializedProperty(source.FindProperty("reactions"));
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config); AssetDatabase.SaveAssets();
                BattleSceneBuilder.Build();
                serialized.Update();
                Assert.That(serialized.FindProperty("towerArchetypes").arraySize, Is.Zero);
                Assert.That(serialized.FindProperty("reactions").arraySize, Is.Zero);
                Assert.That(config.CreateSimulation().TowerCatalog.Archetypes.Count, Is.EqualTo(7));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(defaults);
                File.WriteAllBytes(path, before); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
        }

        [TestCase("towerArchetypes")] [TestCase("reactions")]
        public void RegBattle153_BuilderRejectsPartialSharedWrapperWithoutWriting(string field)
        {
            const string path = "Assets/_Game/Configs/EightWave.asset";
            var before = File.ReadAllBytes(path);
            var scene = File.ReadAllBytes("Assets/_Game/Scenes/Battle.unity");
            try
            {
                var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(path);
                var serialized = new SerializedObject(config);
                serialized.FindProperty(field).arraySize = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(config); AssetDatabase.SaveAssets();
                var damaged = File.ReadAllBytes(path);
                Assert.Catch<System.ArgumentException>(() => BattleSceneBuilder.Build());
                CollectionAssert.AreEqual(damaged, File.ReadAllBytes(path));
                CollectionAssert.AreEqual(scene, File.ReadAllBytes("Assets/_Game/Scenes/Battle.unity"));
            }
            finally
            {
                File.WriteAllBytes(path, before); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                File.WriteAllBytes("Assets/_Game/Scenes/Battle.unity", scene); AssetDatabase.Refresh();
            }
        }

        [Test]
        public void RegBattle122_BuildTwice_PreservesSavedConfigBytesAndCatalogReferences()
        {
            var paths = new[] { "Assets/_Game/Configs/TestWave.asset", "Assets/_Game/Configs/EightWave.asset" };
            var before = new Dictionary<string, byte[]>();
            foreach (var path in paths) before[path] = File.ReadAllBytes(path);
            try
            {
                for (var pass = 0; pass < 2; pass++)
                {
                    BattleSceneBuilder.Build();
                    foreach (var path in paths) CollectionAssert.AreEqual(before[path], File.ReadAllBytes(path), path);
                    Assert.That(BattleAssetValidator.ValidateSavedBattle(), Is.Empty);
                }
            }
            finally
            {
                foreach (var pair in before)
                {
                    File.WriteAllBytes(pair.Key, pair.Value);
                    AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        [Test]
        public void Build_ExistingConfigs_PreserveCombatAndWaveParametersAcrossRepeatedGeneration()
        {
            const string configPath = "Assets/_Game/Configs/TestWave.asset";
            const string scenePath = "Assets/_Game/Scenes/Battle.unity";
            var outputPaths = new List<string>
            {
                configPath,
                scenePath,
                "Assets/_Game/Scenes/MainMenu.unity",
                "Assets/_Game/Configs/EightWave.asset",
                "Assets/_Game/Configs/EightWave.asset.meta",
                "Assets/_Game/Configs/EightWaveAbilityBossV2.asset",
                "Assets/_Game/Configs/EightWaveAbilityBoss.asset",
                "Assets/_Game/Configs/EightWaveAbilityBoss.asset.meta",
                "Assets/_Game/Configs/EightWaveAbilityBossV2.asset.meta",
                "Assets/_Game/Configs/EightWaveAbilityBossV3.asset",
                "Assets/_Game/Configs/EightWaveAbilityBossV3.asset.meta",
                "Assets/_Game/Prefabs/Shade.prefab",
                "Assets/_Game/Prefabs/TestTower.prefab"
            };
            outputPaths.AddRange(Directory.GetFiles("Assets/_Game/Art/Materials", "*.mat"));
            var snapshots = new Dictionary<string, byte[]>();
            foreach (var path in outputPaths)
            {
                snapshots[path] = File.ReadAllBytes(path);
            }

            try
            {
                var config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(configPath);
                var serialized = new SerializedObject(config);
                serialized.FindProperty("towerRange").floatValue = 4.25f;
                serialized.FindProperty("towerFireRate").floatValue = 3.5f;
                serialized.FindProperty("towerDamage").intValue = 37;
                serialized.FindProperty("enemyArmor").intValue = 3;
                serialized.FindProperty("towerArchetypes").GetArrayElementAtIndex(1)
                    .FindPropertyRelative("levels").GetArrayElementAtIndex(0)
                    .FindPropertyRelative("statusEffect.power").intValue = 23;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var waveConfig = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
                    "Assets/_Game/Configs/EightWave.asset");
                Assert.That(waveConfig, Is.Not.Null, "EightWave.asset must exist before reproducibility checks.");
                var serializedWaves = new SerializedObject(waveConfig);
                serializedWaves.FindProperty("enemyReward").intValue = 9;
                serializedWaves.FindProperty("waveCompletionBonus").intValue = 13;
                serializedWaves.FindProperty("waves").GetArrayElementAtIndex(0)
                    .FindPropertyRelative("enemyCount").intValue = 3;
                serializedWaves.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();

                BattleSceneBuilder.Build();
                BattleSceneBuilder.Build();
                AssertBattleIcons();

                config = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(configPath);
                var simulation = config.CreateSimulation();
                var tower = simulation.TowerDefinition;
                Assert.That(tower.Range, Is.EqualTo(4.25f).Within(0.0001f));
                Assert.That(tower.FireRate, Is.EqualTo(3.5f).Within(0.0001f));
                Assert.That(tower.Damage, Is.EqualTo(37));
                Assert.That(simulation.TowerCatalog.Get(new Domain.TowerDefinitionId("tide"))
                    .Levels[0].StatusEffect.Power, Is.EqualTo(23));
                simulation.StartWave();
                Assert.That(simulation.State.Enemies[0].Definition.Armor, Is.EqualTo(3));
                waveConfig = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>(
                    "Assets/_Game/Configs/EightWave.asset");
                serializedWaves = new SerializedObject(waveConfig);
                Assert.That(serializedWaves.FindProperty("enemyReward").intValue, Is.EqualTo(9));
                Assert.That(serializedWaves.FindProperty("waveCompletionBonus").intValue, Is.EqualTo(13));
                Assert.That(
                    serializedWaves.FindProperty("waves").GetArrayElementAtIndex(0)
                        .FindPropertyRelative("enemyCount").intValue,
                    Is.EqualTo(3));
            }
            finally
            {
                foreach (var snapshot in snapshots)
                {
                    File.WriteAllBytes(snapshot.Key, snapshot.Value);
                }

                AssetDatabase.ImportAsset(configPath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.ImportAsset(
                    "Assets/_Game/Configs/EightWave.asset",
                    ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
                EditorSceneManager.OpenScene(scenePath);
            }
        }

        [Test]
        public void SavedBattleUsesCurrentBattleIcons()
        {
            AssertBattleIcons();
        }

        private static void AssertBattleIcons()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Battle.unity");
            var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/UI/InkAndLanterns/InkUi.png")
                .OfType<Sprite>().ToDictionary(s => s.name);
            var boss = Object.FindFirstObjectByType<BossHudController>();
            using var hud = new SerializedObject(boss);
            var panel = (GameObject)hud.FindProperty("panel").objectReferenceValue;
            var mask = panel.transform.Find("Warden Mask").GetComponent<UnityEngine.UI.Image>();
            Assert.That(mask.sprite, Is.SameAs(sprites["Warden"]));
            Assert.That(mask.raycastTarget, Is.False);
            var shade = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Shade.prefab");
            using var view = new SerializedObject(shade.GetComponent<EnemyStatusView>());
            foreach (var owner in new[] { view, hud })
            {
                var pair = owner.FindProperty("badges");
                foreach (var name in new[] { "Burn", "Wet", "Gust", "Crack", "Fracture", "Steam", "Storm" })
                    Assert.That(pair.FindPropertyRelative(name.ToLowerInvariant()).objectReferenceValue,
                        Is.SameAs(sprites[name + "Badge"]), name);
            }
            var glyphs = Object.FindObjectsByType<VeilwardUiGlyph>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(glyphs, Is.Not.Empty);
            foreach (var glyph in glyphs)
            {
                using var data = new SerializedObject(glyph);
                var array = data.FindProperty("artwork");
                foreach (VeilwardGlyph kind in System.Enum.GetValues(typeof(VeilwardGlyph)))
                    Assert.That(array.GetArrayElementAtIndex((int)kind).objectReferenceValue,
                        Is.SameAs(sprites[kind.ToString()]), glyph.name);
            }
        }

        [Test]
        public void CreatePathGeometry_ModifiedConfig_MatchesDomainPath()
        {
            var config = BattleScenarioConfig.CreateDefault();
            var serialized = new SerializedObject(config);
            var waypoints = serialized.FindProperty("waypoints");
            waypoints.arraySize = 3;
            waypoints.GetArrayElementAtIndex(0).vector2IntValue = new Vector2Int(-3, -1);
            waypoints.GetArrayElementAtIndex(1).vector2IntValue = new Vector2Int(2, -1);
            waypoints.GetArrayElementAtIndex(2).vector2IntValue = new Vector2Int(2, 4);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            GameObject pathObject = null;

            try
            {
                pathObject = BattleSceneBuilder.CreatePathGeometry(config, material, material, material);
                var path = config.CreateSimulation().Path;

                Assert.That(path.TotalLength, Is.EqualTo(10f).Within(0.0001f));
                Assert.That(pathObject.transform.childCount, Is.EqualTo(path.Points.Count + 1));
                for (var index = 0; index < path.Points.Count - 1; index++)
                {
                    var start = ToWorld(path.Points[index]);
                    var end = ToWorld(path.Points[index + 1]);
                    var delta = end - start;
                    var segment = pathObject.transform.Find($"Path Segment {index}");

                    Assert.That(segment, Is.Not.Null);
                    AssertVector(segment.position, (start + end) * 0.5f, segment.name);
                    AssertVector(segment.localScale, new Vector3(0.92f, 0.1f, delta.magnitude), segment.name);
                    Assert.That(
                        Quaternion.Angle(segment.rotation, Quaternion.LookRotation(delta.normalized)),
                        Is.LessThan(0.001f));
                }

                AssertVector(
                    pathObject.transform.Find("Spawn Marker").position,
                    MarkerPosition(path.Points[0]),
                    "Spawn Marker");
                AssertVector(
                    pathObject.transform.Find("Seal Heart").position,
                    MarkerPosition(path.Points[path.Points.Count - 1]),
                    "Seal Heart");
            }
            finally
            {
                if (pathObject != null)
                {
                    Object.DestroyImmediate(pathObject);
                }

                Object.DestroyImmediate(material);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void CreateGridGeometry_DefaultConfig_MatchesDomainCells()
        {
            var config = BattleScenarioConfig.CreateDefault();
            var available = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var blocked = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            GameObject gridObject = null;

            try
            {
                gridObject = BattleSceneBuilder.CreateGridGeometry(config, available, blocked);

                Assert.That(gridObject.transform.childCount, Is.EqualTo(96));
                var free = gridObject.transform.Find("Cell_-3_0");
                var road = gridObject.transform.Find("Cell_-3_-2");
                Assert.That(free, Is.Not.Null);
                Assert.That(road, Is.Not.Null);
                Assert.That(free.GetComponent<Renderer>().sharedMaterial, Is.SameAs(available));
                Assert.That(road.GetComponent<Renderer>().sharedMaterial, Is.SameAs(blocked));
                AssertVector(free.position, new Vector3(-3f, 0f, 0f), free.name);
            }
            finally
            {
                if (gridObject != null)
                {
                    Object.DestroyImmediate(gridObject);
                }

                Object.DestroyImmediate(available);
                Object.DestroyImmediate(blocked);
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void CreateGridGeometry_HalfSizeCells_MatchesVisiblePath()
        {
            var config = BattleScenarioConfig.CreateDefault();
            var serialized = new SerializedObject(config);
            serialized.FindProperty("cellSize").floatValue = 0.5f;
            var waypoints = serialized.FindProperty("waypoints");
            waypoints.arraySize = 2;
            waypoints.GetArrayElementAtIndex(0).vector2IntValue = new Vector2Int(-2, 0);
            waypoints.GetArrayElementAtIndex(1).vector2IntValue = new Vector2Int(2, 0);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var available = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var blocked = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            GameObject gridObject = null;
            GameObject pathObject = null;

            try
            {
                gridObject = BattleSceneBuilder.CreateGridGeometry(config, available, blocked);
                pathObject = BattleSceneBuilder.CreatePathGeometry(config, blocked, blocked, blocked);

                var roadCell = gridObject.transform.Find("Cell_-4_0");
                var adjacentBuildableCell = gridObject.transform.Find("Cell_-4_1");
                var pathSegment = pathObject.transform.Find("Path Segment 0");
                Assert.That(roadCell, Is.Not.Null);
                Assert.That(adjacentBuildableCell, Is.Not.Null);
                Assert.That(roadCell.GetComponent<Renderer>().sharedMaterial, Is.SameAs(blocked));
                Assert.That(adjacentBuildableCell.GetComponent<Renderer>().sharedMaterial, Is.SameAs(available));
                AssertVector(roadCell.position, new Vector3(-2f, 0f, 0f), roadCell.name);
                AssertVector(roadCell.localScale, new Vector3(0.46f, 0.04f, 0.46f), roadCell.name);
                AssertVector(pathSegment.position, new Vector3(0f, 0.05f, 0f), pathSegment.name);
                AssertVector(pathSegment.localScale, new Vector3(0.46f, 0.1f, 4f), pathSegment.name);
                Assert.That(
                    pathSegment.GetComponent<Renderer>().bounds.Intersects(
                        adjacentBuildableCell.GetComponent<Renderer>().bounds),
                    Is.False,
                    "The visible road must not overlap an adjacent buildable cell.");
            }
            finally
            {
                if (gridObject != null)
                {
                    Object.DestroyImmediate(gridObject);
                }

                if (pathObject != null)
                {
                    Object.DestroyImmediate(pathObject);
                }

                Object.DestroyImmediate(available);
                Object.DestroyImmediate(blocked);
                Object.DestroyImmediate(config);
            }
        }

        private static Vector3 ToWorld(Veilward.Domain.GridCoordinate point)
        {
            return new Vector3(point.X, 0.05f, point.Y);
        }

        private static Vector3 MarkerPosition(Veilward.Domain.GridCoordinate point)
        {
            return new Vector3(point.X, 0.25f, point.Y);
        }

        private static void AssertVector(Vector3 actual, Vector3 expected, string label)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(0.0001f), label);
        }
    }
}
