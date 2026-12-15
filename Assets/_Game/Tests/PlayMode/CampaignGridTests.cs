#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;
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
                var overlay = UnityEngine.Object.FindFirstObjectByType<BuildCellOverlay>();
                Assert.That(overlay, Is.Not.Null, id);
                Assert.That(overlay.GetComponent<MeshRenderer>().enabled, Is.False);
                Assert.That(overlay.AvailableMarkCount, Is.EqualTo(cells.Length), id);
                yield return CheckGridEdges(b, path);
                if (path != null) yield return FillField(path, b, cells);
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
                yield return CheckBossPortal(id, path);
            }
        }

        private static IEnumerator CheckGridEdges(BattleSceneController battle, string path)
        {
            var input = battle.GetComponent<BattlePlacementController>();
            var camera = Camera.main;
            var grid = battle.Simulation.Grid;
            var map = grid.Map;
            var rows = new List<string> { "x,z,state,dx,dz,px,py,hitX,hitZ" };
            for (int z = map.Origin.Y; z < map.Origin.Y + map.Height; z++)
            for (int x = map.Origin.X; x < map.Origin.X + map.Width; x++)
            {
                var cell = new GridCoordinate(x, z);
                var state = grid.GetState(cell);
                for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    var screen = camera.WorldToScreenPoint(new Vector3(x + dx * .49f, BuildCellOverlay.MarkY, z + dz * .49f));
                    Assert.That(input.TryGetCellAt(screen, out var hit), Is.True, cell.ToString());
                    Assert.That(hit, Is.EqualTo(cell));
                    if (path == null) continue;
                    rows.Add(FormattableString.Invariant($"{x},{z},{state},{dx},{dz},{screen.x:F2},{screen.y:F2},{hit.X},{hit.Y}"));
                    if (dx * dz != 0) continue;
                    input.DispatchPointer(screen, 810, TouchPhase.Began);
                    input.DispatchPointer(screen, 810, TouchPhase.Ended);
                    Assert.That(input.HasSelection, Is.EqualTo(state == GridCellState.Available), $"{cell} {screen} {dx},{dz}");
                    if (input.HasSelection) Assert.That(input.SelectedCell, Is.EqualTo(cell));
                    input.CancelSelection();
                    yield return null;
                }
            }
            if (path != null) File.WriteAllLines(Path.Combine(path, "edges.csv"), rows);
        }

        private static Vector4 PortalFlow(SpawnPortalView portal)
        {
            var frame = portal.BillboardTransform;
            var veil = frame.Find("Portal Veil").GetComponent<SpriteRenderer>();
            Assert.That(veil.sharedMaterial.shader.name, Is.EqualTo("Veilward/ObservatoryRift"));
            Assert.That(frame.Find("Rift Depth").localPosition.z, Is.GreaterThan(veil.transform.localPosition.z));
            Assert.That(frame.Find("Rift Spark").localPosition.z, Is.LessThan(veil.transform.localPosition.z));
            Assert.That(frame.Find("Torii Front").localPosition.z, Is.LessThan(frame.Find("Portal Flare").localPosition.z));
            var block = new MaterialPropertyBlock();
            veil.GetPropertyBlock(block);
            return block.GetVector("_RiftFlow");
        }

        private IEnumerator CheckBossPortal(string id, string path)
        {
            yield return Load(id);
            var b = Battle;
            b.OpeningFoxBanner.Dismiss();
            var sim = b.Simulation;
            if (!sim.Waves.Last().Schedule.Any(s => s.Enemy.Id.Value == BossHudController.BossId))
            {
                // На картах без Стража проверяем только сигнал презентации, без подмены волны.
                b.SpawnPortal.TriggerEnemySpawn(true);
                b.SpawnPortal.Advance(.1f);
                Assert.That(PortalFlow(b.SpawnPortal).z, Is.Positive);
                yield break;
            }
            SetPending(sim);
            Assert.That(sim.AcceptBlessing(sim.PendingBlessing, sim.Blessings.Options[0]));
            Assert.That(b.ContinueToNextWave(), Is.EqualTo(WaveTransitionResult.Continued));
            var cp = sim.ExportCheckpoint();
            cp.waveIndex = sim.Waves.Count - 1;
            sim.RestoreCheckpoint(cp);
            yield return null;
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                b.FreezePresentationClock();
                b.AdvanceFrame(0);
                var boss = sim.Waves[cp.waveIndex].Schedule.First(s => s.Enemy.Id.Value == BossHudController.BossId);
                long spawn = Math.Max(1L, boss.RelativeTick);
                for (int tick = 1; tick <= spawn + 42; tick++)
                {
                    b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                    if (tick == spawn + 3)
                    {
                        Assert.That(PortalFlow(b.SpawnPortal).z, Is.Positive, id);
                        if (path != null) yield return Snapshot(path, "boss");
                    }
                    if (path != null && tick >= spawn - 12 && tick % 3 == 0)
                        yield return Snapshot(Path.Combine(path, "frames"), $"3-{tick:0000}");
                }
            }
            finally { Time.timeScale = scale; }
        }

        private static IEnumerator TrackRoad(BattleSceneController b, int speed, string path)
        {
            var sim = b.Simulation;
            var state = sim.State;
            var rows = new List<string> { "tick,id,distance,x,z,step,gap" };
            var previous = new Dictionary<EnemyId, Vector2>();
            var schedule = sim.Waves[0].Schedule;
            var portal = b.SpawnPortal;
            var health = state.BaseHealth;
            var entry = sim.Path.Points[0];
            var exit = sim.Path.Points.Last();
            Assert.That(portal.transform.position, Is.EqualTo(new Vector3(entry.X, 0, entry.Y)));
            Assert.That(b.SealHeart.transform.position, Is.EqualTo(new Vector3(exit.X, 0, exit.Y)));
            var first = PortalFlow(portal);

            bool breached = false;
            while (state.Phase == BattlePhase.Combat && state.Tick < 3000)
            {
                b.AdvanceFrame(1f / SimulationTiming.TicksPerSecond);
                if (state.Tick == 6)
                {
                    var flow = PortalFlow(portal);
                    Assert.That(flow.x, Is.Not.EqualTo(first.x));
                    Assert.That(flow.y, Is.GreaterThan(first.y));
                    Assert.That(flow.z, Is.Zero);
                    var pause = b.GetComponent<BattlePauseController>();
                    pause.Pause();
                    b.AdvanceFrame(.5f);
                    Assert.That(PortalFlow(portal), Is.EqualTo(flow));
                    Assert.That(state.Tick, Is.EqualTo(6));
                    pause.OnApplicationFocus(true);
                    Assert.That(pause.Resume());
                    b.AdvanceFrame(.5f);
                    Assert.That(state.Tick, Is.EqualTo(6));
                    Assert.That(PortalFlow(portal), Is.EqualTo(flow));
                    Assert.That(b.BattleSpeed, Is.EqualTo(speed));
                }
                if (!breached && state.BaseHealth < health)
                {
                    breached = true;
                    Assert.That(b.SealHeart.IsLeakPulseActive);
                    if (path != null) yield return Snapshot(path, $"leak{speed}");
                }
                float? ahead = null;
                foreach (var e in state.Enemies)
                {
                    var expected = b.ProjectEnemyPosition(e.Id, sim.Path.GetPosition(e.DistanceAlongPath));
                    var root = b.EnemyRootPosition(e.Id);
                    var point = new Vector2(root.x, root.z);
                    Assert.That(point, Is.EqualTo(new Vector2(expected.X, expected.Y)));
                    var step = previous.TryGetValue(e.Id, out var from) ? Vector2.Distance(from, point) : 0;
                    Assert.That(step, Is.LessThanOrEqualTo(e.Definition.Speed * speed / SimulationTiming.TicksPerSecond + .0001f));
                    if (!previous.ContainsKey(e.Id))
                    {
                        long tick = Math.Max(1L, schedule[previous.Count].RelativeTick);
                        Assert.That(state.Tick, Is.EqualTo((tick + speed - 1) / speed * speed));
                        Assert.That(e.DistanceAlongPath, Is.LessThanOrEqualTo(e.Definition.Speed * speed / SimulationTiming.TicksPerSecond + .0001f));
                    }
                    previous[e.Id] = point;
                    if (path != null) rows.Add(FormattableString.Invariant(
                        $"{state.Tick},{e.Id.Value},{e.DistanceAlongPath:F5},{point.x:F5},{point.y:F5},{step:F5},{ahead - e.DistanceAlongPath:F5}"));
                    ahead = e.DistanceAlongPath;
                }
                if (path != null && state.Tick % (3 * speed) == 0)
                    yield return Snapshot(Path.Combine(path, "frames"), $"{speed}-{state.Tick:0000}");
                else if (state.Tick % 90 == 0) yield return null;
            }
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.WaveComplete));
            Assert.That(breached);
            Assert.That(previous.Count, Is.EqualTo(schedule.Count));
            Assert.That(b.SpawnPortal.SpawnPulseCount, Is.EqualTo(previous.Count));
            if (path != null) File.WriteAllLines(Path.Combine(path, $"road{speed}.csv"), rows);
        }
    }
}
#endif
