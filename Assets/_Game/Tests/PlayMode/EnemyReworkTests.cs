#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;
using Veilward.Domain;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator EnemyProcession()
        {
            var output = Environment.GetEnvironmentVariable("VEILWARD_ER1");
            var scale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                UiStrings.SetLanguage(UiLanguage.Russian);
                if (string.IsNullOrEmpty(output)) yield return Procession(null);
                else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Procession(Path.Combine(output, aspect)));
            }
            finally { Time.timeScale = scale; }
        }

        private IEnumerator Procession(string path)
        {
            bool capture = path != null;
            if (capture)
            {
                Directory.CreateDirectory(path);
                foreach (var lang in new[] { UiLanguage.Russian, UiLanguage.English })
                {
                    UiStrings.SetLanguage(lang);
                    yield return ArmorSequence(Path.Combine(path, lang.ToString()), false);
                }
                UiStrings.SetLanguage(UiLanguage.Russian);
                yield return ArmorSequence(path, true);
            }
            foreach (int speed in new[] { 1, 2 })
            {
                yield return ParadeWave(path, speed, Observatory7, 5, "swarm", 126, 276);
                if (!capture) continue;
                yield return ParadeWave(path, speed, Sanctuary8, 1, "shade", 168, 490);
                yield return ParadeWave(path, speed, "mist-terraces-v5", 3, "flyer", 102, 210);
                yield return ParadeWave(path, speed, Sanctuary8, 8, "rift-warden", 456, 748);
                yield return ParadeWave(path, speed, Observatory7, 4, "armored-shade", 132, 318);
            }
        }

        private IEnumerator ParadeWave(string path, int speed, string mission, int wave, string kind, int shot, int end)
        {
            yield return Load(mission);
            var b = Battle;
            b.OpeningFoxBanner.Dismiss();
            var sim = b.Simulation;
            if (wave >= 4) PrepareFinalWaves(sim, wave - 1);
            else if (wave > 1)
            {
                var cp = sim.ExportCheckpoint();
                cp.waveIndex = wave - 1;
                sim.RestoreCheckpoint(cp);
            }
            if (kind == "armored-shade")
            {
                Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), new GridCoordinate(-4, 0)).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId("stone"), new GridCoordinate(-2, -3)).Success);
                yield return null;
            }
            Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
            if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
            b.AdvanceFrame(0);
            string take = $"{kind}-{speed}";
            bool video = path != null && path.EndsWith("20x9") && Environment.GetEnvironmentVariable("VEILWARD_ER1_FILM") == "1";
            using var trace = path == null ? null : new StreamWriter(Path.Combine(path, take + ".csv"));
            trace?.WriteLine("tick,id,enemy,distance,x,y,z,hp");
            for (int tick = speed; tick <= end; tick += speed)
            {
                b.AdvanceFrame(1f / 30);
                Assert.That(sim.State.Tick, Is.EqualTo(tick), take);
                if (trace != null)
                    foreach (var e in sim.State.Enemies)
                    {
                        var p = b.EnemyRootPosition(e.Id);
                        trace.WriteLine(FormattableString.Invariant($"{tick},{e.Id.Value},{e.Definition.Id.Value},{e.DistanceAlongPath:R},{p.x:R},{p.y:R},{p.z:R},{e.Health}"));
                    }
                if (tick == shot)
                {
                    Assert.That(sim.State.Enemies.Any(e => e.Definition.Id.Value == kind), take);
                    yield return IconFrame(path, take);
                    if (path != null && kind == "swarm") yield return WaveCost(path, b, take);
                }
                if (path == null) continue;
                if (kind == "rift-warden" && tick is 342 or 560 or 740 ||
                    kind == "swarm" && tick == 240 || kind == "shade" && tick is 16 or 270 or 468)
                    yield return IconFrame(path, take + "-" + tick);

                if (video && FilmTick(kind, tick))
                {
                    yield return new WaitForEndOfFrame();
                    var dir = Path.Combine(path, "film", speed.ToString(), kind);
                    Directory.CreateDirectory(dir);
                    var frame = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(dir, $"{tick:D4}.jpg"), frame.EncodeToJPG(94));
                    Object.Destroy(frame);
                    yield return null;
                }
            }
        }

        private static bool FilmTick(string kind, int tick) => kind switch
        {
            "shade" => tick <= 60 || tick is >= 142 and <= 228 || tick >= 430,
            "swarm" => tick <= 270,
            "flyer" => tick >= 42,
            "rift-warden" => tick is >= 318 and <= 406 or >= 454 and <= 572 or >= 686,
            _ => tick <= 225
        };

        private static IEnumerator WaveCost(string path, BattleSceneController b, string take)
        {
            using var rows = new StreamWriter(Path.Combine(path, take + "-cost.csv"));
            rows.WriteLine("frame,batches,draws,triangles,bodies,passes,materials,bytes15");
            var textures = AssetDatabase.FindAssets("Stride t:Texture2D", new[] { "Assets/_Game/Art/Sprites/InkAndLanterns" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(textures.Length, Is.EqualTo(15));
            var bytes = textures.Sum(t => Profiler.GetRuntimeMemorySizeLong(t));
            var bodies = b.GetComponentsInChildren<InkEnemyView>();
            var passes = bodies.SelectMany(v => v.GetComponentsInChildren<SpriteRenderer>()).ToArray();
            var materials = passes.Select(r => r.sharedMaterial).Distinct().Count();
            Assert.That(passes.Length, Is.EqualTo(2 * bodies.Length));
            Assert.That(materials, Is.EqualTo(2));
            for (int i = 0; i < 24; i++)
            {
                yield return new WaitForEndOfFrame();
                if (i >= 4) rows.WriteLine($"{i},{UnityStats.batches},{UnityStats.drawCalls},{UnityStats.triangles},{bodies.Length},{passes.Length},{materials},{bytes}");
            }
        }
    }
}
#endif
