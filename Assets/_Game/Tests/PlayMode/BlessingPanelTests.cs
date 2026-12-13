#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Veilward.Application;
using Veilward.Domain;
using Veilward.Infrastructure;
using Veilward.Presentation;
using Object = UnityEngine.Object;

namespace Veilward.Tests.PlayMode
{
    public sealed partial class HybridPanelTests
    {
        private static string Evidence => Environment.GetEnvironmentVariable("VEILWARD_H3");

        [UnityTest]
        public IEnumerator ArmorSignals()
        {
            if (string.IsNullOrEmpty(Evidence)) yield return Armor(null);
            else yield return CampaignMenuTestUi.AtGameViewSizes(aspect => Armor(Path.Combine(Evidence, aspect)));
        }

        private IEnumerator Armor(string path)
        {
            UiStrings.SetLanguage(UiLanguage.Russian);
            foreach (var boss in new[] { false, true })
            {
                yield return Load(boss ? Latest : "bridge-between-islands-v5");
                var b = Battle;
                var sim = b.Simulation;
                var cp = sim.ExportCheckpoint();
                cp.gold = 500;
                cp.waveIndex = boss ? 7 : 3;
                sim.RestoreCheckpoint(cp);
                var a = boss ? Left : new GridCoordinate(-4, -1);
                var c = boss ? new GridCoordinate(-1, 0) : new GridCoordinate(-5, -1);
                Assert.That(b.PlaceTower(new TowerDefinitionId("flame"), a).Success);
                Assert.That(b.PlaceTower(new TowerDefinitionId("stone"), c).Success);
                Assert.That(Placement.TrySelectCell(a));
                Option(3).onClick.Invoke();
                Confirm.onClick.Invoke();
                Assert.That(sim.State.Towers[0].Definition.Id.Value, Is.EqualTo("magma"));
                var scale = Time.timeScale;
                Time.timeScale = 0;
                try
                {
                    Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                    var id = boss ? "rift-warden" : "armored-shade";
                    for (int step = 0; step < 1100 && sim.State.Phase == BattlePhase.Combat; step++)
                    {
                        b.AdvanceFrame(1f / 30);
                        var enemy = sim.State.Enemies.FirstOrDefault(e => e.Definition.Id.Value == id &&
                            e.Crack != null && e.Fracture != null);
                        if (enemy == null) continue;
                        var inspector = Object.FindFirstObjectByType<EnemyInspectorController>();
                        Assert.That(inspector.Select(enemy.Id));
                        yield return null;
                        Assert.That(Object.FindObjectsByType<EnemyStatusView>(FindObjectsSortMode.None)
                            .All(view => view.VisibleSlotCount <= 2));
                        Assert.That(inspector.Details, Does.Contain(UiStrings.Get("status.crack")));
                        Assert.That(inspector.Details, Does.Contain(UiStrings.Get("status.fracture")));
                        Canvas.ForceUpdateCanvases();
                        var signs = Object.FindObjectsByType<StatusCueGraphic>(FindObjectsSortMode.None);
                        Assert.That(signs.Any(g => g.isActiveAndEnabled && g.Kind == StatusKind.Fracture &&
                            g.canvasRenderer.GetMesh() != null && g.canvasRenderer.GetMesh().vertexCount >= 12));
                        if (boss) Assert.That(Object.FindFirstObjectByType<BossHudController>().VisibleBadgeCount, Is.EqualTo(2));
                        yield return CampaignMenuTestUi.Capture(path, id);
                        break;
                    }
                    Assert.That(Object.FindFirstObjectByType<EnemyInspectorController>().SelectedEnemyId.HasValue, id);
                }
                finally { Time.timeScale = scale; }
            }
        }

        [UnityTest]
        public IEnumerator ReactionOverflowAndSceneChangeCancelOnlyUnseenImpacts()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return Load(Latest);
            var b = Battle;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var reactions = (List<ReactionEvent>)typeof(BattleSimulation).GetField("_reactionEvents", flags).GetValue(b.Simulation);
            var damages = (List<DamageResolvedEvent>)typeof(BattleSimulation).GetField("_damageEvents", flags).GetValue(b.Simulation);
            var pool = b.GetComponentsInChildren<ReactionEffectView>(true);
            Assert.That(pool.Length, Is.GreaterThan(1));
            var heard = new List<int>();
            b.ReactionTiming += (e, sound, time) => { if (sound) heard.Add(e.SequenceInTick); };

            void Add(int seq, ReactionTriggerKind trigger)
            {
                var tower = new TowerId(1);
                var target = new EnemyId(10);
                var point = new PathPosition(1, 2);
                reactions.Add(new ReactionEvent(1, seq, ReactionKind.Steam, trigger, tower, target, point,
                    StatusKind.Burn, StatusKind.Wet, 1.25f, 4));
                damages.Add(new DamageResolvedEvent(1, seq + 1, DamageOrigin.Reaction, tower, target,
                    point, point, 5, 5, 5, 5, 10, false, ReactionKind.Steam, seq, 0));
            }
            void Consume() => typeof(BattleSceneController).GetMethod("ProcessAttackEvents", flags).Invoke(b, null);

            // Последняя реакция пары вытесняет первый снаряд до его контакта.
            for (int i = 0; i < pool.Length; i++) Add(2 * i, ReactionTriggerKind.Intrinsic);
            Add(2 * pool.Length, ReactionTriggerKind.StatusPair);
            Consume();
            CollectionAssert.AreEqual(new[] { 2 * pool.Length }, heard);
            foreach (var view in pool) view.Advance(.24f);
            CollectionAssert.AreEquivalent(Enumerable.Range(1, pool.Length).Select(i => 2 * i), heard);
            Add(2 * pool.Length + 2, ReactionTriggerKind.Intrinsic);
            Consume();
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(heard.Count, Is.EqualTo(pool.Length));
        }

        [UnityTest]
        public IEnumerator ReactionClock()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            var rows = new List<string> { "speed,kind,trigger,tick,seq,event,seconds" };
            foreach (int speed in new[] { 1, 2 })
            {
                yield return Load(Latest);
                var b = Battle;
                var cp = b.Simulation.ExportCheckpoint();
                cp.waveIndex = 7;
                cp.gold = 800;
                b.Simulation.RestoreCheckpoint(cp);
                var helper = new GridCoordinate(-2, -1);
                ConvertTower(Left, helper, "flame", "tide", 1);
                ConvertTower(new GridCoordinate(-1, 0), helper, "tide", "gale", 2);
                var sounds = new Dictionary<(long,int), double>();
                var contacts = new HashSet<ReactionKind>();
                b.ReactionTiming += (e, sound, time) =>
                {
                    var key = (e.Tick, e.SequenceInTick);
                    rows.Add(FormattableString.Invariant($"{speed},{e.Kind},{e.TriggerKind},{e.Tick},{e.SequenceInTick},{(sound ? "sound" : "visual")},{time:F6}"));
                    if (sound) sounds.Add(key, time);
                    else if (sounds.TryGetValue(key, out var heard))
                    {
                        Assert.That(heard, Is.EqualTo(time));
                        contacts.Add(e.Kind);
                    }
                };
                Assert.That(b.StartWave(), Is.EqualTo(WaveTransitionResult.Started));
                if (speed == 2) Assert.That(b.TryToggleBattleSpeed());
                for (int i = 0; i < 800 / speed; i++)
                {
                    b.AdvanceFrame(1f / 30);
                    if (i != 80 / speed) continue;
                    var pause = b.GetComponent<BattlePauseController>();
                    pause.Pause();
                    var count = rows.Count;
                    b.AdvanceFrame(.5f);
                    Assert.That(rows.Count, Is.EqualTo(count));
                    Assert.That(pause.Resume());
                }
                if (!string.IsNullOrEmpty(Evidence)) File.WriteAllLines(Path.Combine(Evidence, "audio.csv"), rows);
                Assert.That(contacts.Count, Is.EqualTo(2));
            }
        }
    }
}
#endif
