using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Veilward.Domain;

namespace Veilward.Tests.EditMode
{
    public sealed partial class HybridBalanceTests
    {
        private static BattleSimulation Trial(BattleSimulation source, string[][] rows)
        {
            var definitions = source.Waves.SelectMany(w => w.Groups).Select(g => g.Enemy)
                .GroupBy(e => e.Id.Value).ToDictionary(g => g.Key, g => g.First());
            var options = source.Blessings.Options;
            var rules = new BlessingRules("test", 1 + Array.FindIndex(rows, r => r[6] == "1"),
                options[0], options[1], options[2]);
            WaveSpawnGroup Group(string[] row, string text)
            {
                var parts = text.Substring(1).Split('@', '/');
                var e = definitions[text[0] switch
                {
                    'A' => "armored-shade", 'R' => "swarm", 'F' => "flyer", 'S' => "shade",
                    'B' => "rift-warden", _ => throw new ArgumentException(text)
                }];
                int hp = row[7].StartsWith(text[0].ToString()) ? int.Parse(row[7].Substring(1)) : e.MaxHealth;
                var enemy = new EnemyDefinition(e.Id, hp,
                    text[0] == 'S' ? float.Parse(row[2], CultureInfo.InvariantCulture) : e.Speed,
                    e.LeakDamage, text[0] == 'B' ? 50 : int.Parse(row[text[0] == 'R' ? 4 : 3]), e.Armor);
                return new WaveSpawnGroup(enemy, int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
            }
            var waves = rows.Select(r => new WaveDefinition(r[1].Split(' ').Select(t => Group(r,t)).ToArray())).ToArray();
            return new BattleSimulation(source.Grid.Map, source.Path, waves, source.TowerCatalog, source.State.BaseHealth,
                source.State.Gold, int.Parse(rows[0][5]), source.ReactionCatalog,
                ElementUnlockRules.ExpandedEvolution, source.AbilityDefinition, rules);
        }

        private static StreamWriter Details(string name)
        {
            Directory.CreateDirectory(Pacing);
            var log = File.CreateText($"{Pacing}/{name}.csv");
            log.WriteLine("peak,cooldownIn,cooldownOut,targets,map,series,choice,active,raw,direct,applied,seal,hits,lastKill,gap100,plan,position,cast,wave," +
                "startGold,commands,remaining,coverage,kills,hp,endGold,tick,leaks,casts,phase,stars");
            return log;
        }

        [Test]
        public void MeasurePacing()
        {
            var variants = Environment.GetEnvironmentVariable("VEILWARD_PACING") ?? "final";
            foreach (var name in variants.Split(','))
            {
                using var log = Details(name);
                var input = name is "base-run" or "final" ? null :
                    File.ReadAllLines($"{Pacing}/input/{name}.csv").Select(r => r.Split(',')).ToArray();
                for (int i = 0; i < Maps.Length; i++)
                {
                    var config = Map(i);
                    var rows = input?.Where(r => int.Parse(r[0]) == i + 1).ToArray();
                    if (rows?.Length == 0) continue;
                    var basis = config.CreateSessionSimulation(GridCampaign[i]);
                    BattleSimulation Fresh() => input != null ? Trial(basis, rows) :
                        config.CreateSessionSimulation(name == "final" ? config.NewGameContentId : GridCampaign[i]);
                    var ranked = Ranked(basis).ToArray();
                    var options = basis.Blessings.Options;
                    int won = 0, perfect = 0;
                    for (int p = 0; p < 4; p++)
                    {
                        var cells = ranked.ToList();
                        cells.RemoveAt(p);
                        cells.Insert(0, ranked[p]);
                        foreach (var plan in Training)
                        foreach (var id in options)
                        {
                            var sim = Fresh();
                            RunAt(sim, plan, p, 120, log, cells, choice: id, spend: true,
                                experiment: $"{i+1},grid", detail: true);
                            if (sim.State.Phase == BattlePhase.Victory) won++;
                            if (sim.VictoryStars == 3) perfect++;
                        }
                    }
                    if (name == "final")
                    {
                        var expected = new[] { 108, 114, 94, 78, 85, 94, 63, 66, 74, 81 };
                        Assert.That((won, perfect), Is.EqualTo((i == 9 ? 122 : 132, expected[i])), Maps[i]);
                    }
                    int pos = 0;
                    foreach (var cells in HoldoutLayouts(basis))
                    {
                        for (int n = 0; n < ControlPlans.Length; n++)
                        foreach (int cast in new[] { 0, 90, 210 })
                            RunAt(Fresh(), ControlPlans[n], pos, cast, log, cells, choice: options[n % 3],
                                spend: true, experiment: $"{i+1},hold", detail: true);
                        pos++;
                    }
                }
            }
        }

        // Участники этих серий не используются в подборе параметров.
        [Test]
        public void CampaignDecisions()
        {
            using var log = Details("decisions");
            for (int i = 0; i < Maps.Length; i++)
            {
                var config = Map(i);
                BattleSimulation Fresh() => config.CreateSessionSimulation(config.NewGameContentId);
                var basis = Fresh();
                var ranked = Ranked(basis).ToArray();
                var options = basis.Blessings.Options;
                var wins = new HashSet<string>();
                bool passive = false;
                for (int p = 0; p < 4; p++)
                {
                    var cells = ranked.ToList();
                    cells.RemoveAt(p);
                    cells.Insert(0, ranked[p]);
                    foreach (var id in options)
                    {
                        foreach (var plan in new[] { "GTS1GS2GSGSGS", "FSmGT2SGGSSGS" })
                        foreach (int cast in new[] { 0, 120 })
                            Play("new", plan, cast);
                        foreach (var plan in Training.Concat(new[] { "FTG1GGSS", "TGrGSGSGS" }))
                            Play("passive", plan, 0);
                        Play("prompt", "FTG1GGSS", 120);
                        Play("delay", "FTG1GGSS", 120);
                        if (i == 0) Play("unspent", "GSGSGS", 0);

                        void Play(string label, string plan, int cast)
                        {
                            var sim = Fresh();
                            RunAt(sim, plan, p, cast, log, cells, choice: id, spend: label != "unspent",
                                experiment: $"{i+1},{label}", detail: true, delayUpgrade: label == "delay");
                            if (sim.VictoryStars != 3) return;
                            wins.Add(plan);
                            if (cast == 0) passive = true;
                        }
                    }
                }
                Assert.That(passive && wins.Count >= 2, Is.True, Maps[i]);

                // Без докупки и Печати. Пара принимается только при одинаковом графике покупок.
                foreach (var plan in new[] { "FTG1GGSS", "GSGSGSGSGS", "FTeGSSS1GS", "FSmGSGSGS", "FGwGSGSGS", "TGrGSGSGS" })
                {
                    var cells = ranked.Take(plan.Count(char.IsUpper)).ToArray();
                    var pairs = 0;
                    for (int n = 0; n < cells.Length; n++)
                    foreach (var to in ranked.Skip(cells.Length))
                    {
                        if (Math.Abs(to.X - cells[n].X) + Math.Abs(to.Y - cells[n].Y) != 1) continue;
                        var shifted = (GridCoordinate[])cells.Clone();
                        shifted[n] = to;
                        int position = ++pairs;
                        RunAt(Fresh(), plan, position, 0, log, cells, choice: options[0], experiment: $"{i+1},stay", detail: true);
                        RunAt(Fresh(), plan, position, 0, log, shifted, choice: options[0], experiment: $"{i+1},move", detail: true);
                        break;
                    }
                    Assert.That(pairs, Is.Positive);
                }
            }
        }
    }
}
