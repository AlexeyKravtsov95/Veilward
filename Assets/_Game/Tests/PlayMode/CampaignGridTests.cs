#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        private static readonly string[] GridBaseline =
        {
            "eight-wave-ability-boss-v7", "bridge-between-islands-v6", "observatory-v6", "wind-garden-v4",
            "mist-terraces-v4", "moonlit-ruins-v4", "storm-pass-v4", "sunken-archive-v4", "crimson-gate-v4", "last-seal-v4"
        };

        [UnityTest, Timeout(1200000)]
        public IEnumerator CampaignGridAndRoad()
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            var output = Environment.GetEnvironmentVariable("VEILWARD_GRID");
            if (string.IsNullOrEmpty(output)) yield return CheckCampaignGrid(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => CheckCampaignGrid(Path.Combine(output, aspect)));
        }

        private IEnumerator CheckCampaignGrid(string directory)
        {
            for (int i = 0; i < GridBaseline.Length; i++)
            {
                var id = CampaignCatalog.Latest(GridBaseline[i]);
                var path = directory == null ? null : Path.Combine(directory, (i + 1).ToString());
                yield return Load(id);
                var b = Battle;
                b.OpeningFoxBanner.Dismiss();
                yield return null;
                var grid = b.Simulation.Grid;
                var map = grid.Map;
                var cells = (from y in Enumerable.Range(map.Origin.Y, map.Height)
                             from x in Enumerable.Range(map.Origin.X, map.Width)
                             let c = new GridCoordinate(x, y)
                             where grid.GetState(c) == GridCellState.Available select c).ToArray();
                Assert.That(map.CellSize, Is.EqualTo(1));
                yield return Snapshot(path, "start");
                if (path != null) RecordMap(path, b, cells);
                for (int speed = 1; speed <= 2; speed++)
                {
                    yield return Load(id);
                    b = Battle;
                    b.OpeningFoxBanner.Dismiss();
                    yield return null;
                    var scale = Time.timeScale;
                    try
                    {
                        Time.timeScale = 0;
                        Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                        if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                        b.FreezePresentationClock();
                        b.AdvanceFrame(0);
                        yield return TrackRoad(b, speed, path);
                    }
                    finally { Time.timeScale = scale; }
                }
            }
        }

        private static IEnumerator TrackRoad(BattleSceneController b, int speed, string path)
        {
            var sim = b.Simulation;
            var state = sim.State;
            var rows = new List<string> { "tick,id,distance,x,z,step,gap" };
            var previous = new Dictionary<EnemyId, Vector2>();
            while (state.Phase == BattlePhase.Combat && state.Tick < 3000)
            {
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                float ahead = 0;
                foreach (var e in state.Enemies)
                {
                    var p = b.ProjectEnemyPosition(e.Id, sim.Path.GetPosition(e.DistanceAlongPath));
                    var point = new Vector2(p.X, p.Y);
                    var step = previous.TryGetValue(e.Id, out var from) ? Vector2.Distance(from, point) : 0;
                    Assert.That(step, Is.LessThanOrEqualTo(e.Definition.Speed * speed / SimulationTiming.TicksPerSecond + .0001f));
                    previous[e.Id] = point;
                    if (path != null) rows.Add(FormattableString.Invariant(
                        $"{state.Tick},{e.Id.Value},{e.DistanceAlongPath:F5},{p.X:F5},{p.Y:F5},{step:F5},{ahead-e.DistanceAlongPath:F5}"));
                    ahead = e.DistanceAlongPath;
                }
                if (state.Tick % 90 == 0) yield return null;
            }
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(previous.Count, Is.GreaterThan(1));
            Assert.That(b.SpawnPortal.SpawnPulseCount, Is.EqualTo(previous.Count));
            if (path != null) File.WriteAllLines(Path.Combine(path, $"road{speed}.csv"), rows);
        }
    }
}
#endif
