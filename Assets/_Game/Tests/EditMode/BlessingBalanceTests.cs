using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Veilward.Domain;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private static readonly string[] Training =
        {
            "GSGSGSGSGS", "FTGGSSSSGS", "SFGGSSS1GS", "FTGSSSGSGS", "FTeGSSS1GS", "GGSSSGSGSS",
            "SSGGS1GSSS", "FGwGSGSGS", "FSmGSGSGS", "FGSwGSGSG", "FSGmGSGSG"
        };

        // Приоритет полного уровня на самом длинном участке дороги. Если его нет, расширяем оборону.
        private static void SpendRemaining(BattleSimulation sim, List<string> commands, IReadOnlyList<GridCoordinate> cells)
        {
            var state = sim.State;
            while (true)
            {
                var next = state.Towers.Where(t =>
                {
                    var levels = sim.TowerCatalog.Get(t.Definition.Id).Levels;
                    return t.Level < levels.Count && levels[t.Level].Price <= state.Gold;
                }).OrderByDescending(t => Coverage(sim, t.Coordinate, t.Definition.Range)).ThenBy(t => t.Id.Value).FirstOrDefault();
                if (next != null)
                {
                    Assert.That(sim.UpgradeTower(next.Id).Success);
                    commands.Add("+" + next.Id.Value);
                    continue;
                }
                if (state.Towers.Count == cells.Count) break;
                var cell = cells[state.Towers.Count];
                var type = state.Towers[0].Definition.Id.Value;
                var preferred = type is "steam" or "magma" or "wildfire" or "storm" ? 'F' : char.ToUpperInvariant(type[0]);
                var built = false;
                foreach (var key in new[] { preferred, 'F', 'T' })
                {
                    if (!sim.PlaceTower(new PlaceTowerCommand(Type(key), cell)).Success) continue;
                    commands.Add($"{key}({cell.X}:{cell.Y})");
                    built = true;
                    break;
                }
                if (!built) break;
            }
        }

        private static StreamWriter Experiment(string name)
        {
            Directory.CreateDirectory(Output);
            var log = File.CreateText($"{Output}/{name}.csv");
            log.WriteLine("map,series,choice,active,raw,direct,applied,seal,hits,lastKill,gap100,plan,position,cast,wave," +
                "startGold,commands,remaining,coverage,kills,hp,endGold,tick,leaks,casts,phase,stars");
            return log;
        }

        [Test]
        public void BlessingAttribution()
        {
            using var report = Experiment("attribution");
            using var tests = Experiment("factors");
            using var groups = File.CreateText($"{Output}/waves.csv");
            groups.WriteLine("map,offer,wave,enemy,count,hp,armor,first,interval");
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                var basis = config.CreateSessionSimulation(Hybrid2[i]);
                var current = config.CreateSessionSimulation(config.NewGameContentId);
                var rules = current.Blessings;
                for (int w = rules.Wave; w < current.Waves.Count; w++)
                foreach (var g in current.Waves[w].Groups)
                    groups.WriteLine($"{i+1},{string.Join("/", rules.Options)},{w+1},{g.Enemy.Id.Value},{g.Count}," +
                        $"{g.Enemy.MaxHealth},{g.Enemy.Armor},{g.FirstSpawnTick},{g.SpawnIntervalTicks}");
                var ranked = Ranked(basis).ToArray();
                var victories = new HashSet<string>();
                var full = false;
                for (int position = 0; position < 4; position++)
                {
                    var cells = ranked.ToList();
                    var start = cells[position];
                    cells.RemoveAt(position);
                    cells.Insert(0, start);
                    foreach (var plan in Training)
                    {
                        Play("before", "", false);
                        Play("spend", "", true);
                        foreach (var id in rules.Options) Play("choice", id, true);
                        if (i == 8)
                        {
                            foreach (var mode in new[] { "opening", "swarm", "flyers", "combined" })
                            {
                                var waves = basis.Waves.ToArray();
                                if (mode is "opening" or "combined") waves[0] = Space(waves[0], "shade", 6);
                                if (mode == "swarm") waves[4] = Space(waves[4], "swarm", 2);
                                if (mode is "flyers" or "combined") waves[5] = Space(waves[5], "flyer", 3);
                                var variant = new BattleSimulation(basis.Grid.Map, basis.Path, waves, basis.TowerCatalog,
                                    basis.State.BaseHealth, basis.State.Gold, 100, basis.ReactionCatalog,
                                    ElementUnlockRules.ExpandedEvolution, basis.AbilityDefinition);
                                RunAt(variant, plan, position, 120, tests, cells, choice: "", spend: true,
                                    experiment: $"{i+1},{mode}");
                            }
                        }

                        void Play(string label, string id, bool spend)
                        {
                            var sim = config.CreateSessionSimulation(id == "" ? Hybrid2[i] : config.NewGameContentId);
                            RunAt(sim, plan, position, 120, report, cells, choice: id, spend: spend, experiment: $"{i+1},{label}");
                            if (id == "") return;
                            Assert.That(sim.ActiveBlessing, Is.EqualTo(id));
                            if (sim.State.Phase == BattlePhase.Victory) victories.Add(plan);
                            full |= sim.VictoryStars == 3;
                        }
                    }
                }
                Assert.That(victories.Count, Is.GreaterThanOrEqualTo(2), Maps[i]);
                Assert.That(full, Maps[i]);
            }
        }

        private static WaveDefinition Space(WaveDefinition wave, string id, int add) =>
            new WaveDefinition(wave.Groups.Select(g => g.Enemy.Id.Value != id ? g :
                new WaveSpawnGroup(g.Enemy, g.Count, g.FirstSpawnTick, g.SpawnIntervalTicks + add)).ToArray());

        [Test]
        public void BlessingHoldout()
        {
            using var log = Experiment("holdout");
            using var layouts = File.CreateText($"{Output}/layouts.csv");
            layouts.WriteLine("map,position,cells");
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                BattleSimulation Fresh() => config.CreateSessionSimulation(config.NewGameContentId);
                var sim = Fresh();
                var positions = HoldoutLayouts(sim);
                int position = 0;
                foreach (var layout in positions)
                {
                    layouts.WriteLine($"{i+1},{position},{string.Join(" ", layout.Select(c => $"{c.X}:{c.Y}"))}");
                    foreach (var plan in ControlPlans)
                    foreach (int cast in new[] { 0, 90, 210 })
                    {
                        var id = sim.Blessings.Options[Array.IndexOf(ControlPlans, plan) % 3];
                        RunAt(Fresh(), plan, position, cast, log, layout, choice: id, spend: true,
                            experiment: $"{i+1},{(position == 2 ? "fringe" : "turn")}");
                    }
                    position++;
                }
                RunAt(Fresh(), "T", 3, 0, log, positions[2], choice: sim.Blessings.Options[0],
                    experiment: $"{i+1},single");
            }
        }

        private static readonly string[] ControlPlans = new[] { "FT1FTFT", "FTG2ST", "FTeTTF", "TGrFTG", "FGwTGF", "FSmFTS", "GSG1SG", "FTFTFTFT" };

        private static GridCoordinate[][] HoldoutLayouts(BattleSimulation sim)
        {
            var map = sim.Grid.Map;
            var turns = sim.Path.Points.Skip(1).Take(sim.Path.Points.Count - 2).ToArray();
            var cells = (from x in Enumerable.Range(map.Origin.X, map.Width)
                         from y in Enumerable.Range(map.Origin.Y, map.Height)
                         let c = new GridCoordinate(x, y)
                         where sim.Grid.GetState(c) == GridCellState.Available
                         orderby turns.Min(p => Math.Abs(c.X - p.X) + Math.Abs(c.Y - p.Y)), Math.Abs(x), y, x
                         select c).ToArray();
            // Резервируем соседнюю клетку. Во второй расстановке меняется только первая башня.
            var pair = (from a in cells from b in cells
                        where Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) == 1
                        select (a, b)).First();
            var atTurn = cells.Where(c => c != pair.b).ToArray();
            int index = Array.IndexOf(atTurn, pair.a);
            (atTurn[0], atTurn[index]) = (atTurn[index], atTurn[0]);
            var shifted = (GridCoordinate[])atTurn.Clone();
            shifted[0] = pair.b;
            Assert.That(atTurn.Skip(1), Is.EqualTo(shifted.Skip(1)));
            var outside = cells.Reverse().ToArray();
            return new[] { atTurn, shifted, outside };
        }
    }
}
