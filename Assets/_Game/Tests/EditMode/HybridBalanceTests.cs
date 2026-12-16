using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using Veilward.Domain;
using Veilward.Presentation;
using Veilward.Infrastructure;
using static Veilward.Infrastructure.WaveCheckpointCompatibility;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private static readonly string Output = Environment.GetEnvironmentVariable("VEILWARD_REPLAY") ?? "TestResults/HYBRID.3/replay";
        private static readonly string[] Hybrid2 = { "eight-wave-ability-boss-v6", "bridge-between-islands-v5",
            "observatory-v5", "wind-garden-v3", "mist-terraces-v3", "moonlit-ruins-v3",
            "storm-pass-v3", "sunken-archive-v3", "crimson-gate-v3", "last-seal-v3" };
        private static readonly string[] Maps = { "EightWaveAbilityBossV3", "BridgeBetweenIslandsV2", "Observatory",
            "WindGarden", "MistTerraces", "MoonlitRuins", "StormPass", "SunkenArchive", "CrimsonGate", "LastSeal" };

        private static BattleScenarioConfig Map(int index) =>
            AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>($"Assets/_Game/Configs/{Maps[index]}.asset");

        private static TowerDefinitionId Type(char key) => new TowerDefinitionId(key switch
        {
            'F' => "flame", 'T' => "tide", 'G' => "gale", 'S' => "stone",
            'W' => "wildfire", 'M' => "magma", 'E' => "steam", 'R' => "storm", _ => throw new ArgumentOutOfRangeException()
        });

        [Test]
        public void Baseline()
        {
            using var log = Report("baseline");
            var config = Map(0);
            foreach (var plan in new[] { "FFFTGGGGG", "GGGTFFFFF", "FFFTETGG", "GGGTRTFF" })
            for (var position = 0; position < 16; position++)
            foreach (var cast in new[] { 0, 150 })
                Run(config.CreateSessionSimulation(SanctuaryTowerUpgradeContentId), plan, position, cast, log);
        }

        private static readonly string[] Plans =
        {
            "FTGGGGSSG", "GTGGSSGGS", "FGGGGGGGG", "SSGGSFGGG", "GSGSGSGSG", "GGTFFGGGS",
            "FTeGSGGGG", "GTrGGSSGG", "TFeGGSGGG", "TGrGSGGGG", "FTG1GGSS", "GTS1GFGG", "FFF1GGGS"
        };

        [Test]
        public void CompareSameOrders()
        {
            var config = Map(0);
            foreach (var id in new[] { config.PreviousContentId, Hybrid2[0] })
            {
                using var log = Report("matched-" + id);
                foreach (var plan in new[] { "FFFTGGGGG", "GGGTFFFFF", "FFFTFFFF", "GGGTGGGG" })
                for (int position = 0; position < 16; position++)
                foreach (var cast in new[] { 0, 150 })
                    Run(config.CreateSessionSimulation(id), plan, position, cast, log);
            }
        }

        [Test]
        public void BridgeBeforeArmorStillUsesItsOwnFactory()
        {
            var legacy = AssetDatabase.LoadAssetAtPath<BattleScenarioConfig>("Assets/_Game/Configs/BridgeBetweenIslands.asset");
            var original = legacy.CreateSimulation();
            var envelope = new WaveCheckpointEnvelope
                { schemaVersion = 4, scenarioContentId = LegacyBridgeContentId, state = original.ExportCheckpoint() };
            var restored = Map(1).CreateSimulationForCheckpoint(envelope);
            restored.RestoreCheckpoint(envelope.state);
            Assert.That(restored.State.ElementProgression.RulesId, Is.EqualTo("wave-unlocks-v1"));
            Assert.That(restored.Waves.SelectMany(w => w.Groups).Select(g => g.Enemy.Id),
                Is.EqualTo(original.Waves.SelectMany(w => w.Groups).Select(g => g.Enemy.Id)));
        }

        [Test]
        public void ExpandedRecipesOnEveryMap()
        {
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                using var log = Report("expanded-" + Maps[i]);
                foreach (var plan in new[] { "FGwGSGSGS", "FSmGSGSGS", "FGSwGSGSG", "FSGmGSGSG" })
                for (int position = 0; position < 4; position++)
                {
                    var sim = config.CreateSessionSimulation(Hybrid2[i]);
                    Run(sim, plan, position, 120, log);
                    Assert.That(sim.State.Phase is BattlePhase.Victory or BattlePhase.Defeat);
                }
            }
        }

        [Test]
        public void VersionedCampaignCheckpoints()
        {
            for (var m = 0; m < Maps.Length; m++)
            {
                var config = Map(m);
                var latest = Hybrid2[m];
                var previous = config.PreviousContentId;
                Assert.That(latest, Is.Not.EqualTo(previous));
                var v1 = new[] { "eight-wave-ability-boss-v5", "bridge-between-islands-v4", "observatory-v4",
                    "wind-garden-v2", "mist-terraces-v2", "moonlit-ruins-v2", "storm-pass-v2",
                    "sunken-archive-v2", "crimson-gate-v2", "last-seal-v2" }[m];
                Assert.That(latest, Is.Not.EqualTo(v1));
                foreach (var id in new[] { previous, v1, latest })
                {
                    var sim = config.CreateSessionSimulation(id);
                    var saved = new Veilward.Infrastructure.WaveCheckpointEnvelope
                        { schemaVersion = 4, scenarioContentId = id, state = sim.ExportCheckpoint() };
                    Assert.That(TryNormalize(saved, latest, out var normalized, out _));
                    var replay = config.CreateSimulationForCheckpoint(normalized);
                    replay.RestoreCheckpoint(normalized.state);
                    var progression = replay.State.ElementProgression;
                    Assert.That(progression.AllowsEvolution, Is.EqualTo(id != previous));
                    Assert.That(progression.RulesId, Is.EqualTo(id == latest ? "tower-evolution-v2" :
                        id == v1 ? "tower-evolution-v1" : "wave-unlocks-v1"));
                    Assert.That(replay.TowerCatalog.Archetypes.Count, Is.EqualTo(id == latest ? 9 : 7));
                    Assert.That(TryNormalize(saved, v1, out _, out _), Is.EqualTo(id != latest));
                    Assert.That(progression.PendingChoiceId, Is.EqualTo(id != previous ? "none" : "start-resonance"));
                    Assert.That(replay.TowerCatalog.Archetypes.Count(a => a.ShowInCatalog), Is.EqualTo(id != previous ? 4 : 6));
                    Assert.That(TryNormalize(saved, Map((m + 1) % Maps.Length).NewGameContentId, out _, out _), Is.False);
                    saved.scenarioContentId = id == latest ? previous : latest;
                    Assert.That(TryNormalize(saved, latest, out _, out _), Is.False);
                }
            }
        }

        [Test]
        public void Candidates()
        {
            var config = Map(0);
            var source = config.CreateSessionSimulation("eight-wave-ability-boss-v5");
            foreach (var (gold, reward, price) in new[] { (150,20,110), (200,20,110), (220,20,110),
                (240,20,110), (250,25,110), (240,20,95), (240,20,130), (270,20,110), (300,20,110) })
            {
                using var log = Report($"trial-{gold}-{reward}-{price}");
                var catalog = new TowerCatalog(source.TowerCatalog.Archetypes.Select(a =>
                    a.RequiredElements.Count != 2 ? a : new TowerArchetypeDefinition(a.Id, false,
                        a.Levels.Select((d, i) => i != 0 ? d : new TowerDefinition(d.Id, price, d.Range, d.FireRate,
                            d.Damage, null, d.ArmorPenetration, d.IntrinsicReaction)).ToArray(), a.RequiredElements)).ToArray());
                foreach (var plan in Plans)
                for (var position = 0; position < 8; position++)
                    Run(new BattleSimulation(source.Grid.Map, source.Path, source.Waves, catalog, 20, gold, reward,
                        source.ReactionCatalog, ElementUnlockRules.Evolution, source.AbilityDefinition), plan, position, 0, log);
            }
        }

        [Test]
        public void NewHybridPrices()
        {
            var config = Map(0);
            var source = config.CreateSessionSimulation(Hybrid2[0]);
            foreach (var price in new[] { 95, 110, 130 })
            {
                using var log = Report($"price-{price}");
                var catalog = new TowerCatalog(source.TowerCatalog.Archetypes.Select(a =>
                    a.Id.Value is not ("wildfire" or "magma") ? a : new TowerArchetypeDefinition(a.Id, false,
                        a.Levels.Select((d, i) => i != 0 ? d : new TowerDefinition(d.Id, price, d.Range, d.FireRate,
                            d.Damage, d.StatusEffect, spreadRadius: d.SpreadRadius)).ToArray(), a.RequiredElements)).ToArray());
                foreach (var plan in new[] { "FGwGSGSGS", "GFwGSGSGS", "FSmGSGSGS", "SFmGSGSGS",
                    "FGw11", "FSm11", "FGwTTT", "FSmTTT" })
                for (int position = 0; position < 8; position++)
                foreach (var cast in new[] { 0, 150 })
                    Run(new BattleSimulation(source.Grid.Map, source.Path, source.Waves, catalog, 20, 240, 20,
                        source.ReactionCatalog, ElementUnlockRules.ExpandedEvolution, source.AbilityDefinition), plan, position, cast, log);
            }
        }

        [Test]
        public void CampaignComparison()
        {
            for (var m = 1; m < Maps.Length; m++)
            {
                var config = Map(m);
                foreach (var id in new[] { config.PreviousContentId, Hybrid2[m] })
                {
                    using var log = Report(id);
                    foreach (var plan in new[] { "FFFFFFFF", "GGGGGGGG", "FFFTFFFF", "GGGTGGGG" })
                    for (int position = 0; position < 4; position++)
                    foreach (var cast in new[] { 0, 120 })
                        Run(config.CreateSessionSimulation(id), plan, position, cast, log);
                }
            }
        }

        [Test]
        public void NewCampaignSmoke()
        {
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                using var log = Report("smoke-" + Maps[i]);
                var won = false;
                foreach (var plan in new[] { "GSGSGSGSGS", "FTGGSSSSGS", "SFGGSSS1GS", "FTGSSSGSGS", "FTeGSSS1GS", "GGSSSGSGSS", "SSGGS1GSSS" })
                for (int position = 0; position < 4; position++)
                {
                    var sim = config.CreateSessionSimulation(Hybrid2[i]);
                    Assert.That(sim.State.ElementProgression.AllowsEvolution);
                    Run(sim, plan, position, 120, log);
                    won |= sim.State.Phase == BattlePhase.Victory;
                }
                Assert.That(won, Is.True, Maps[i]);
            }
        }

        [Test]
        public void Sanctuary()
        {
            var config = Map(0);
            BattleSimulation Fresh() => config.CreateSessionSimulation(Hybrid2[0]);
            using var log = Report("sanctuary");
            foreach (var plan in Plans)
            for (int position = 0; position < 16; position++)
            {
                var hp = Run(Fresh(), plan, position, 0, log);
                if (position == 0 && plan is "GTGGSSGGS" or "GSGSGSGSG" or "FTG1GGSS" or "FTeGSGGGG")
                    Assert.That(hp, Is.EqualTo(20), plan);
            }
            foreach (var plan in new[] { "GTGGSSGGS", "GSGSGSGSG", "FTG1GGSS", "FTeGSGGGG" })
            {
                foreach (var cast in new[] { 90, 150, 210 })
                    Assert.That(Run(Fresh(), plan, 0, cast, log), Is.EqualTo(20), plan);
                var sim = Fresh();
                var start = Ranked(sim).First();
                var variant = 16;
                foreach (var (dx, dy) in new[] { (1,0), (-1,0), (0,1), (0,-1) })
                {
                    var neighbor = new GridCoordinate(start.X + dx, start.Y + dy);
                    if (sim.Grid.GetState(neighbor) == GridCellState.Available)
                        Run(Fresh(), plan, variant++, 0, log, neighbor);
                }
            }
            Assert.That(Run(Fresh(), "T", 0, 0, log), Is.Zero);
        }

        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void IsolatedNeighborMoves(int version)
        {
            var config = Map(0);
            BattleSimulation Fresh() => config.CreateSessionSimulation("eight-wave-ability-boss-v" + version);
            var name = "isolated-v" + version;
            using var waves = Report(name + "-waves");
            using var summary = File.CreateText($"{Output}/{name}.csv");
            summary.WriteLine("plan,position,towerId,type,fromX,fromY,toX,toY,hp,firstLeakWave,firstLeak,stars,phase," +
                "orderByWave,controlPosition,controlHp,controlStars");

            // Фактические клетки из побед на позиции 0. Варианты не обращаются к рейтингу клеток.
            var origin = new[] { new GridCoordinate(-2, 0), new GridCoordinate(-1, 0), new GridCoordinate(1, 0),
                new GridCoordinate(2, 0), new GridCoordinate(-2, -1), new GridCoordinate(2, 1),
                new GridCoordinate(-1, -1), new GridCoordinate(1, 1) };
            foreach (var plan in new[] { "GTGGSSGGS", "GSGSGSGSG", "FTG1GGSS", "FTeGSGGGG" })
            {
                var control = Fresh();
                var baseline = Replay(control, 0, origin);
                Assert.That(control.VictoryStars, Is.EqualTo(3), plan);
                var fixedCells = control.State.Towers.Select(t => t.Coordinate).ToArray();
                Assert.That(fixedCells.Length, Is.EqualTo(plan is "FTG1GGSS" or "GSGSGSGSG" ? 7 : 8));
                Assert.That(fixedCells, Is.EqualTo(origin.Take(fixedCells.Length)));
                var position = 0;
                var tested = new HashSet<int>();
                for (int i = 0; i < fixedCells.Length; i++)
                foreach (var (dx, dy) in new[] { (1,0), (-1,0), (0,1), (0,-1) })
                {
                    var from = fixedCells[i];
                    var to = new GridCoordinate(from.X + dx, from.Y + dy);
                    if (!control.Grid.Map.Contains(to) || control.Grid.GetState(to) != GridCellState.Available) continue;
                    var cells = (GridCoordinate[])fixedCells.Clone();
                    cells[i] = to;
                    Assert.That(cells.Where((cell, index) => cell != fixedCells[index]).Count(), Is.EqualTo(1));
                    var variant = Fresh();
                    var run = Replay(variant, ++position, cells);

                    // Утечки меняют доход. Повторяем исходную геометрию с теми же покупками по волнам,
                    // не добавляя золото и не переставляя другие башни.
                    var reference = control;
                    var controlPosition = 0;
                    if (!run.Ends.SequenceEqual(baseline.Ends))
                    {
                        reference = Fresh();
                        controlPosition = -position;
                        var paired = Replay(reference, controlPosition, fixedCells, run.Ends);
                        Assert.That(paired.Ends, Is.EqualTo(run.Ends));
                    }
                    var towers = variant.State.Towers;
                    var before = reference.State.Towers;
                    Assert.That(towers.Select(t => (t.Id, t.Definition.Id, t.Level, t.InvestedGold)),
                        Is.EqualTo(before.Select(t => (t.Id, t.Definition.Id, t.Level, t.InvestedGold))));
                    var changed = Enumerable.Range(0, towers.Count).Where(n => towers[n].Coordinate != before[n].Coordinate);
                    Assert.That(changed, Is.EqualTo(new[] { i }));
                    Assert.That(towers[i].Coordinate, Is.EqualTo(to));
                    Assert.That(Math.Abs(to.X - from.X) + Math.Abs(to.Y - from.Y), Is.EqualTo(1));
                    var byWave = run.Ends.Select((end, n) =>
                    {
                        var start = n == 0 ? 0 : run.Ends[n - 1];
                        return plan.Substring(start, end - start);
                    });
                    summary.WriteLine($"{plan},{position},{towers[i].Id.Value},{towers[i].Definition.Id.Value}," +
                        $"{from.X},{from.Y},{to.X},{to.Y},{variant.State.BaseHealth},{run.Wave},{run.Leak}," +
                        $"{variant.VictoryStars},{variant.State.Phase},{string.Join("/", byWave)}," +
                        $"{controlPosition},{reference.State.BaseHealth},{reference.VictoryStars}");
                    tested.Add(i);
                }
                Assert.That(tested.Count, Is.EqualTo(6), plan);
                Assert.That(position, Is.EqualTo(fixedCells.Length == 7 ? 10 : 8), plan);

                (List<int> Ends, int Wave, string Leak) Replay(BattleSimulation sim, int id,
                    GridCoordinate[] layout, IReadOnlyList<int> limits = null)
                {
                    var ends = new List<int>();
                    var firstWave = 0;
                    var firstLeak = "";
                    RunAt(sim, plan, id, 0, waves, layout, (wave, next, leak) =>
                    {
                        ends.Add(next);
                        if (firstWave != 0 || leak == null) return;
                        firstWave = wave;
                        firstLeak = leak;
                    }, limits);
                    Assert.That(sim.State.Towers.Select(t => t.Coordinate), Is.EqualTo(layout.Take(sim.State.Towers.Count)));
                    return (ends, firstWave, firstLeak);
                }
            }
        }

        private static StreamWriter Report(string name)
        {
            Directory.CreateDirectory(Output);
            var log = File.CreateText($"{Output}/{name}.csv");
            log.WriteLine("plan,position,cast,wave,startGold,commands,remaining,coverage,kills,hp,endGold,tick,leaks,casts,phase,stars");
            return log;
        }

        private static IEnumerable<GridCoordinate> Ranked(BattleSimulation sim)
        {
            var map = sim.Grid.Map;
            var cells = new List<GridCoordinate>();
            for (var x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            for (var y = map.Origin.Y; y < map.Origin.Y + map.Height; y++)
            {
                var cell = new GridCoordinate(x, y);
                if (sim.Grid.GetState(cell) == GridCellState.Available) cells.Add(cell);
            }
            return cells.OrderByDescending(c => Coverage(sim, c, 3)).ThenBy(c => Math.Abs(c.Y));
        }

        private static int Coverage(BattleSimulation sim, GridCoordinate cell, float radius)
        {
            var count = 0;
            var center = sim.Grid.Map.GetCellCenter(cell);
            for (int i = 0; i < sim.Path.TotalLength * 20; i++)
            {
                var point = sim.Path.GetPosition((i + .5f) / 20);
                var x = center.X - point.X;
                var y = center.Y - point.Y;
                if (x * x + y * y <= radius * radius) count++;
            }
            return count;
        }

        private static int Run(BattleSimulation sim, string plan, int position, int cast, TextWriter log,
            GridCoordinate? first = null)
        {
            var cells = Ranked(sim).ToList();
            var opening = first ?? cells[position % 4];
            cells.Remove(opening);
            var second = cells[first.HasValue ? 0 : position / 4];
            cells.Remove(second);
            cells.Insert(0, second);
            cells.Insert(0, opening);
            return RunAt(sim, plan, position, cast, log, cells);
        }

        private static int RunAt(BattleSimulation sim, string plan, int position, int cast, TextWriter log,
            IReadOnlyList<GridCoordinate> cells, Action<int, int, string> observeWave = null,
            IReadOnlyList<int> limits = null, string choice = Blessing.Pact,
            bool spend = false, string experiment = null, bool detail = false, bool delayUpgrade = false,
            Action<string> checkpoint = null)
        {
            var state = sim.State;
            var next = 0;
            var seen = new List<EnemyState>();
            var historical = state.ElementProgression.PendingChoiceId == "start-resonance";
            if (historical) Assert.That(sim.ChooseElement(new ChooseElementCommand("start-resonance", Type(plan[0]).Value)).Success);
            for (int wave = 1; wave <= sim.Waves.Count; wave++)
            {
                var gold = state.Gold;
                var commands = new List<string>();
                var limit = limits == null ? plan.Length : limits[wave - 1];
                while (next < limit)
                {
                    var key = plan[next];
                    if (key is 'e' or 'r' or 'w' or 'm')
                    {
                        var tower = state.Towers[0];
                        Assert.That(sim.TryPreviewEvolution(tower.Id, Type(char.ToUpperInvariant(key)), out var offer));
                        if (!offer.Available) break;
                        Assert.That(sim.EvolveTower(offer).Success);
                        commands.Add($"{key}1");
                    }
                    else if (char.IsDigit(key))
                    {
                        var tower = state.Towers[key - '1'];
                        if (delayUpgrade && state.Gold >= sim.TowerCatalog.Get(tower.Definition.Id).Levels[tower.Level].Price)
                        {
                            delayUpgrade = false;
                            break;
                        }
                        if (!sim.UpgradeTower(tower.Id).Success) break;
                        commands.Add($"+{tower.Id.Value}");
                    }
                    else
                    {
                        if (state.Towers.Count == cells.Count) break;
                        var cell = cells[state.Towers.Count];
                        if (!sim.PlaceTower(new PlaceTowerCommand(Type(key), cell)).Success) break;
                        commands.Add($"{key}({cell.X}:{cell.Y})");
                    }
                    next++;
                }
                if (spend && (next == plan.Length || state.Towers.Count == cells.Count && char.IsUpper(plan[next])))
                    SpendRemaining(sim, commands, cells);
                if (wave == 1) checkpoint?.Invoke("before");
                if (wave == sim.Waves.Count) checkpoint?.Invoke("last");
                var remaining = state.Gold;
                var coverage = string.Join(" ", state.Towers.Select(t => Coverage(sim, t.Coordinate, sim.AttackRange(t.Definition))));
                var leaks = new List<string>();
                int direct = 0, raw = 0, applied = 0, seal = 0, hits = 0, lastKill = 0;
                float furthest = 0;
                sim.ClearDamageEvents();
                var casts = new List<string>();
                var targets = new List<string>();
                int peak = 0;
                var ready = sim.AbilityState?.CooldownRemainingTicks ?? 0;
                Assert.That(sim.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                while (state.Phase == BattlePhase.Combat)
                {
                    peak = Math.Max(peak, state.Enemies.Count);
                    if (cast > 0 && sim.WaveElapsedTicks >= cast && sim.AbilityState.CooldownRemainingTicks == 0 &&
                        state.Enemies.Count > 0)
                    {
                        var enemy = state.Enemies.OrderByDescending(e => e.DistanceAlongPath).First();
                        var ability = sim.AbilityState;
                        var now = state.Tick;
                        if (sim.CastAbility(new CastAbilityCommand(ability.AbilityId, sim.Path.GetPosition(enemy.DistanceAlongPath),
                            state.WaveIndex, now, ability.NextCastSequence)).Succeeded)
                        {
                            casts.Add(now.ToString());
                            if (detail) targets.Add($"{enemy.Definition.Id.Value}#{enemy.Id.Value}");
                        }
                        if (state.Phase != BattlePhase.Combat) break;
                    }
                    var hp = state.BaseHealth;
                    seen.Clear();
                    seen.AddRange(state.Enemies);
                    sim.Step();
                    if (experiment != null)
                        foreach (var e in seen) furthest = Math.Max(furthest, e.DistanceAlongPath);
                    if (hp != state.BaseHealth)
                        foreach (var e in seen)
                            if (e.IsAlive && !state.Enemies.Contains(e)) leaks.Add($"{e.Definition.Id.Value}@{state.Tick}={e.Health}");
                    if (state.Tick > 100000) Assert.Fail("Wave timeout");
                }
                observeWave?.Invoke(wave, next, leaks.FirstOrDefault());
                if (experiment != null)
                {
                    foreach (var d in sim.DamageEvents)
                    {
                        if (d.WasLethal) lastKill = (int)d.Tick;
                        if (d.Origin == DamageOrigin.Direct)
                        {
                            direct += d.ResolvedDamage;
                            raw += d.RawDamage;
                        }
                        if (d.Origin == DamageOrigin.Ability) { seal += d.AppliedHpLoss; hits++; }
                        applied += d.AppliedHpLoss;
                    }
                    var gap = Math.Max(0, (int)Math.Round((sim.Path.TotalLength - furthest) * 100));
                    if (detail) log.Write($"{peak},{ready},{sim.AbilityState.CooldownRemainingTicks},{string.Join(" ", targets)},");
                    log.Write($"{experiment},{choice},{sim.ActiveBlessing},{raw},{direct},{applied},{seal},{hits},{lastKill},{gap},");
                }
                log.WriteLine($"{plan},{position},{cast},{wave},{gold},{string.Join(" ", commands)},{remaining},{coverage}," +
                    $"{state.Kills},{state.BaseHealth},{state.Gold},{state.Tick},{string.Join(" ", leaks)},{string.Join(" ", casts)},{state.Phase},{sim.VictoryStars}");
                if (state.Phase == BattlePhase.Victory) checkpoint?.Invoke("victory");
                if (state.Phase != BattlePhase.WaveComplete) break;
                if (sim.PendingBlessing != null)
                {
                    checkpoint?.Invoke("pending");
                    var before = state.Gold;
                    Assert.That(sim.AcceptBlessing(sim.PendingBlessing, choice), Is.True, plan);
                    Assert.That(state.Gold - before, Is.EqualTo(choice == Blessing.Gift ? Blessing.Gold : 0));
                    checkpoint?.Invoke("accepted");
                }
                if (historical && state.ElementProgression.PendingChoiceId != "none")
                {
                    var option = wave == 3 ? "tide" : plan[0] == 'F' ? "gale" : "flame";
                    Assert.That(sim.ChooseElement(new ChooseElementCommand(state.ElementProgression.PendingChoiceId, option)).Success);
                }
                Assert.That(sim.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            }
            return state.BaseHealth;
        }
    }
}
