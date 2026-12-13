using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilward.Domain
{
    [Serializable]
    public sealed class SpentElementChoiceCheckpoint
    {
        public string choiceId;
        public string elementId;
    }

    [Serializable]
    public sealed class ElementProgressionCheckpoint
    {
        public string rulesId;
        public string startResonanceId;
        public string[] unlockedElementIds;
        public int choicesEarned;
        public int choicesSpent;
        public SpentElementChoiceCheckpoint[] spentChoices;
        public string pendingChoiceId;

        private static readonly string[] ElementIds = { "flame", "tide", "gale", "stone" };

        internal static ElementProgressionCheckpoint FromState(ElementProgressionState state)
        {
            var result = new ElementProgressionCheckpoint
            {
                rulesId = state.RulesId, startResonanceId = state.StartResonanceId,
                choicesEarned = state.ChoicesEarned, choicesSpent = state.ChoicesSpent,
                pendingChoiceId = state.PendingChoiceId,
                unlockedElementIds = new string[state.UnlockedElements.Count],
                spentChoices = new SpentElementChoiceCheckpoint[state.SpentChoices.Count]
            };
            for (var i = 0; i < result.unlockedElementIds.Length; i++)
                result.unlockedElementIds[i] = ElementIds[(int)state.UnlockedElements[i]];
            for (var i = 0; i < result.spentChoices.Length; i++)
                result.spentChoices[i] = new SpentElementChoiceCheckpoint
                { choiceId = state.SpentChoices[i].ChoiceId, elementId = ElementIds[(int)state.SpentChoices[i].ElementKind] };
            return result;
        }

        public static ElementProgressionCheckpoint CreateLegacy() => FromState(ElementProgressionState.CreateInitial(false));

        public ElementProgressionCheckpoint DeepCopy()
        {
            var copy = (ElementProgressionCheckpoint)MemberwiseClone();
            copy.unlockedElementIds = unlockedElementIds == null ? null : (string[])unlockedElementIds.Clone();
            if (spentChoices != null)
            {
                copy.spentChoices = new SpentElementChoiceCheckpoint[spentChoices.Length];
                for (var i = 0; i < spentChoices.Length; i++)
                    if (spentChoices[i] != null) copy.spentChoices[i] = new SpentElementChoiceCheckpoint
                    { choiceId = spentChoices[i].choiceId, elementId = spentChoices[i].elementId };
            }
            return copy;
        }

        internal bool TryRestore(BattleCheckpoint checkpoint, ElementUnlockRules rules, int initialHealth, int initialGold,
            out ElementProgressionState state)
        {
            state = null;
            if (unlockedElementIds == null || spentChoices == null || pendingChoiceId == null ||
                choicesEarned < 0 || choicesSpent < 0 || choicesSpent != spentChoices.Length) return false;
            if (rules == null || rules == ElementUnlockRules.Evolution)
            {
                var initial = ElementProgressionState.CreateInitial(rules);
                if (rulesId != initial.RulesId || startResonanceId != initial.StartResonanceId ||
                    choicesEarned != 0 || choicesSpent != 0 || pendingChoiceId != "none" ||
                    unlockedElementIds.Length != 4) return false;
                for (var i = 0; i < 4; i++) if (unlockedElementIds[i] != ElementIds[i]) return false;
                state = initial;
                return true;
            }
            if (rulesId != "wave-unlocks-v1") return false;
            if (startResonanceId == "unselected")
            {
                if (checkpoint.phase != BattlePhase.Preparation || checkpoint.waveIndex != 0 || checkpoint.tick != 0 ||
                    checkpoint.baseHealth != initialHealth || checkpoint.gold != initialGold || checkpoint.kills != 0 ||
                    checkpoint.nextEnemyId != 1 || checkpoint.nextTowerId != 1 || checkpoint.towers == null ||
                    checkpoint.towers.Length != 0 || choicesEarned != 0 || choicesSpent != 0 ||
                    unlockedElementIds.Length != 0 || pendingChoiceId != "start-resonance") return false;
                state = ElementProgressionState.CreateInitial(true);
                return true;
            }
            if (!TryElement(startResonanceId, out var start) || !rules.StartingOptions.Contains(start)) return false;
            var completed = checkpoint.waveIndex +
                (checkpoint.phase is BattlePhase.WaveComplete or BattlePhase.Victory ? 1 : 0);
            var earned = rules.ChoiceWaves.Count(wave => wave <= completed);
            if (choicesEarned != earned || choicesSpent > earned) return false;
            var restored = ElementProgressionState.CreateInitial(true).Confirm(start, startResonanceId);
            var unlocked = new HashSet<string> { startResonanceId };
            for (var i = 0; i < choicesSpent; i++)
            {
                var choice = spentChoices[i];
                var milestone = rules.ChoiceWaves[i];
                var id = "after-wave-" + milestone;
                if (choice == null || choice.choiceId != id || !TryElement(choice.elementId, out var element) ||
                    !unlocked.Add(choice.elementId)) return false;
                restored = restored.AwardChoice(milestone).Confirm(element, choice.elementId);
            }
            if (earned != choicesSpent)
            {
                var wave = checkpoint.waveIndex + 1;
                if (earned - choicesSpent != 1 || checkpoint.phase != BattlePhase.WaveComplete ||
                    !rules.IsChoiceWave(wave) || pendingChoiceId != "after-wave-" + wave) return false;
                restored = restored.AwardChoice(wave);
            }
            else if (pendingChoiceId != "none") return false;
            if (unlockedElementIds.Length != unlocked.Count) return false;
            var index = 0;
            foreach (var id in ElementIds)
                if (unlocked.Contains(id) && unlockedElementIds[index++] != id) return false;
            state = restored;
            return true;
        }

        private static bool TryElement(string id, out ElementKind element)
        {
            var index = Array.IndexOf(ElementIds, id);
            element = (ElementKind)index;
            return index >= 0;
        }
    }
}
