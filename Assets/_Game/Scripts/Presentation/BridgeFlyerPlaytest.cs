using System;
using Veilward.Domain;
using UnityEngine;

namespace Veilward.Presentation
{
    internal sealed class BridgeFlyerPlaytest
    {
        internal const string Argument = "-veilward-bridge-flyer-ab";
        internal const int WaveIndex = 3;
        internal const int HeartHealth = 12;
        internal const int SpareGold = 50;
        private static readonly GridCoordinate[] Cells =
        {
            new GridCoordinate(-4, -1), new GridCoordinate(-2, -1), new GridCoordinate(2, 1)
        };

        private static bool _openedAtLaunch;
        private static BridgeFlyerPlaytest _pending;
        internal bool HasFlyers { get; }
        internal bool IsMixed { get; }

        private BridgeFlyerPlaytest(bool hasFlyers, bool isMixed)
        {
            HasFlyers = hasFlyers;
            IsMixed = isMixed;
        }

        internal static BridgeFlyerPlaytest Parse(string name) => name switch
        {
            "original-heavy" => new BridgeFlyerPlaytest(false, false),
            "original-mixed" => new BridgeFlyerPlaytest(false, true),
            "flyer-v1-heavy" => new BridgeFlyerPlaytest(true, false),
            "flyer-v1-mixed" => new BridgeFlyerPlaytest(true, true),
            _ => null
        };

        internal static BridgeFlyerPlaytest TakeLaunchPreset()
        {
            if (_openedAtLaunch || !Debug.isDebugBuild) return null;
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, Argument);
            if (index < 0 || index + 1 >= args.Length) return null;
            var preset = Parse(args[index + 1]);
            _openedAtLaunch = preset != null;
            return preset;
        }

        internal void Prepare() => _pending = this;

        internal static BridgeFlyerPlaytest Consume()
        {
            var preset = _pending;
            _pending = null;
            return preset;
        }

        internal BattleSimulation CreatePreparedBattle(BattleScenarioConfig scenario)
        {
            var simulation = scenario.CreateBridgeFlyerComparison(HasFlyers);
            var preparation = simulation.ExportCheckpoint();
            preparation.waveIndex = WaveIndex;
            preparation.baseHealth = HeartHealth;
            var budget = IsMixed ? 260 : 270;
            preparation.gold = budget + SpareGold;
            preparation.elementProgression = new ElementProgressionCheckpoint
            {
                rulesId = "wave-unlocks-v1",
                startResonanceId = "gale",
                unlockedElementIds = new[] { "gale", "stone" },
                choicesEarned = 1,
                choicesSpent = 1,
                spentChoices = new[] { new SpentElementChoiceCheckpoint { choiceId = "after-wave-3", elementId = "stone" } },
                pendingChoiceId = "none"
            };
            simulation.RestoreCheckpoint(preparation);
            for (var index = 0; index < Cells.Length; index++)
            {
                var tower = new TowerDefinitionId(IsMixed && index == 1 ? "gale" : "stone");
                var placed = simulation.PlaceTower(new PlaceTowerCommand(tower, Cells[index]));
                if (!placed.Success)
                    throw new InvalidOperationException($"Bridge comparison: {tower.Value} at {Cells[index]}: {placed.FailureReason}");
            }
            if (simulation.State.Gold != SpareGold)
                throw new InvalidOperationException($"Bridge comparison must spend {budget} gold.");
            return simulation;
        }
    }
}
