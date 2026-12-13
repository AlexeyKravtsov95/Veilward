using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class TowerUpgradeCoverageTests
    {
        private static readonly TowerDefinitionId Flame = new TowerDefinitionId("flame");
        private static readonly string[] Missions = { "EightWaveAbilityBossV3", "BridgeBetweenIslandsV2", "Observatory" };

        private static BattleScenarioConfig Config(string name) =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>($"Assets/_Game/Configs/{name}.asset");

        [TestCase("EightWaveAbilityBossV3", "eight-wave-ability-boss-v4", 81)]
        [TestCase("BridgeBetweenIslandsV2", "bridge-between-islands-v3", 15)]
        [TestCase("Observatory", "observatory-v3", 15)]
        public void OnlyFlameUpgradeRangesChange(string name, string expectedId, int buildCells)
        {
            var config = Config(name);
            Assert.That(config.PreviousContentId, Is.EqualTo(expectedId));
            var old = config.CreateSimulation();
            var current = config.CreateSessionSimulation(expectedId);
            Assert.That(Cells(current).Count(), Is.EqualTo(buildCells));
            Assert.That(Cells(current), Is.EqualTo(Cells(old)));
            Assert.That(current.Path.Points, Is.EqualTo(old.Path.Points));
            Assert.That(current.State.Gold, Is.EqualTo(old.State.Gold));
            Assert.That(current.State.BaseHealth, Is.EqualTo(old.State.BaseHealth));
            foreach (var archetype in old.TowerCatalog.Archetypes)
            {
                var tuned = current.TowerCatalog.Get(archetype.Id);
                for (var level = 0; level < tuned.Levels.Count; level++)
                {
                    var a = archetype.Levels[level];
                    var b = tuned.Levels[level];
                    Assert.That(Stats(b), Is.EqualTo(Stats(a)), $"{archetype.Id} L{level + 1}");
                    var expectedRange = archetype.Id == Flame && level != 0 ? (level == 1 ? 3.4f : 3.6f) : a.Range;
                    Assert.That(b.Range, Is.EqualTo(expectedRange));
                }
            }
        }

        [Test]
        public void Observatory_UpgradeExtendsBothTerracePassesAndOpensFarRoad()
        {
            var config = Config("Observatory");
            var sim = config.CreateSessionSimulation(config.PreviousContentId);
            var levels = sim.TowerCatalog.Get(Flame).Levels;
            var cell = new GridCoordinate(-1, 0);
            Assert.That(sim.Grid.GetState(cell), Is.EqualTo(GridCellState.Available));
            var start = Spans(sim, cell, levels[0].Range).ToArray();
            var upgrade = Spans(sim, cell, levels[1].Range).ToArray();
            Assert.That(upgrade[0].Length - start[0].Length, Is.GreaterThan(1d));
            Assert.That(upgrade[2].Length - start[2].Length, Is.GreaterThan(.4d));
            Assert.That(start[4].Length, Is.Zero);
            Assert.That(upgrade[4].Length, Is.GreaterThan(3d));

            // OBS59-03: окна по сегментам маршрута с main после #154, в метрах от ворот.
            Assert.That(levels[0].Range, Is.EqualTo(3f));
            Assert.That(levels[1].Range, Is.EqualTo(3.4f));
            Assert.That(start.Select(span => span.Start),
                Is.EqualTo(new[] { 2.763932, 0, 13.171573, 18, 0 }).Within(.00001));
            Assert.That(start.Select(span => span.End),
                Is.EqualTo(new[] { 7.236068, 0, 18, 19.236068, 0 }).Within(.00001));
            Assert.That(upgrade.Select(span => span.Start),
                Is.EqualTo(new[] { 2.250454, 0, 12.750385, 18, 20.4 }).Within(.00001));
            Assert.That(upgrade.Select(span => span.End),
                Is.EqualTo(new[] { 7.749546, 0, 18, 19.749546, 23.6 }).Within(.00001));

            var center = sim.Grid.Map.GetCellCenter(cell);
            var definition = sim.Waves[0].Schedule[0].Enemy;
            var justOutside = new EnemyState(new EnemyId(1), definition, definition.MaxHealth, (float)upgrade[4].End + .01f);
            var justInside = new EnemyState(new EnemyId(2), definition, definition.MaxHealth, (float)upgrade[4].End - .01f);
            Assert.That(EnemyTargeting.SelectFirst(center, levels[0].Range, new[] { justInside }, sim.Path), Is.Null);
            Assert.That(EnemyTargeting.SelectFirst(center, levels[1].Range, new[] { justOutside, justInside }, sim.Path), Is.SameAs(justInside));
        }

        [Test]
        public void RecordCoverageFromLegalCells()
        {
            const string output = "TestResults/BALANCE.1/upgrades";
            Directory.CreateDirectory(output);
            using var coverage = File.CreateText($"{output}/coverage.csv");
            using var catalog = File.CreateText($"{output}/catalog.csv");
            coverage.WriteLine("mission,x,y,radius,coverage,spans");
            catalog.WriteLine("version,tower,level,price,damage,rate,intervalTicks,radius,effect");
            foreach (var mission in Missions)
            {
                var config = Config(mission);
                var before = config.CreateSimulation();
                var after = config.CreateSessionSimulation(config.PreviousContentId);
                var radii = new SortedSet<float> { 3.2f, 3.3f, 3.4f, 3.5f };
                foreach (var sim in new[] { before, after })
                foreach (var archetype in sim.TowerCatalog.Archetypes.Where(tower => tower.ShowInCatalog))
                for (var level = 0; level < archetype.Levels.Count; level++)
                {
                    var d = archetype.Levels[level];
                    radii.Add(d.Range);
                    if (mission == Missions[0])
                    {
                        var version = sim == before ? "before" : "after";
                        catalog.WriteLine(FormattableString.Invariant(
                            $"{version},{d.Id.Value},{level + 1},{d.Price},{d.Damage},{d.FireRate},{d.AttackIntervalTicks},{d.Range},{Effect(d)}"));
                    }
                }
                foreach (var cell in Cells(before))
                foreach (var radius in radii)
                {
                    var spans = Spans(before, cell, radius).ToArray();
                    var encoded = string.Join(";", spans.Select(span =>
                        FormattableString.Invariant($"{span.Start:F6}:{span.End:F6}")));
                    coverage.WriteLine(FormattableString.Invariant(
                        $"{mission},{cell.X},{cell.Y},{radius},{spans.Sum(span => span.Length):F6},{encoded}"));
                }
            }
        }

        private static IEnumerable<GridCoordinate> Cells(BattleSimulation sim)
        {
            var map = sim.Grid.Map;
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            {
                var cell = new GridCoordinate(x, y);
                if (sim.Grid.GetState(cell) == GridCellState.Available) yield return cell;
            }
        }

        private static IEnumerable<(double Start, double End, double Length)> Spans(BattleSimulation sim, GridCoordinate cell, float radius)
        {
            var center = sim.Grid.Map.GetCellCenter(cell);
            var points = sim.Path.Points;
            var offset = 0d;
            for (var i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                var length = Math.Sqrt(dx * dx + dy * dy);
                var x = (double)center.X - a.X;
                var y = (double)center.Y - a.Y;
                var along = (x * dx + y * dy) / length;
                var perpendicular = (x * dy - y * dx) / length;
                var half = Math.Sqrt(Math.Max(0d, (double)radius * radius - perpendicular * perpendicular));
                var low = Math.Max(0d, along - half);
                var high = Math.Min(length, along + half);
                yield return high > low ? (offset + low, offset + high, high - low) : (0d, 0d, 0d);
                offset += length;
            }
        }

        private static object Stats(TowerDefinition d) =>
            (d.Price, d.Damage, d.FireRate, d.AttackIntervalTicks, Effect(d));

        private static string Effect(TowerDefinition d)
        {
            var status = d.StatusEffect;
            var reaction = d.IntrinsicReaction;
            if (status != null)
                return FormattableString.Invariant($"{status.Kind}/{status.Power}/{status.DurationTicks}/{status.DamageIntervalTicks}/{d.ArmorPenetration}");
            return reaction == null ? "—" :
                FormattableString.Invariant($"{reaction.Kind}/{reaction.DamagePercent}/{reaction.Range}/{reaction.TargetLimit}");
        }
    }
}
