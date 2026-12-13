using System;
using UnityEngine;
using Veilward.Domain;

namespace Veilward.Infrastructure
{
    // JsonUtility не сериализует readonly/get-only Domain values. Явная wire-проекция не ослабляет immutable API.
    internal static class WaveCheckpointWire
    {
        [Serializable] private sealed class AbilityData
        {
            public string rulesId;
            public string abilityId;
            public int cooldownRemainingTicks;
            public long nextCastSequence;
            public AbilityCheckpoint Snapshot() => new AbilityCheckpoint(rulesId, abilityId, cooldownRemainingTicks, nextCastSequence);
        }
        [Serializable] private sealed class StateData
        {
            public BattlePhase phase;
            public int waveIndex;
            public long tick;
            public int baseHealth;
            public int gold;
            public int kills;
            public int nextEnemyId;
            public int nextTowerId;
            public TowerCheckpoint[] towers;
            public ElementProgressionCheckpoint elementProgression;
            public AbilityData ability;
            public BattleCheckpoint Snapshot() => new BattleCheckpoint
            {
                phase = phase, waveIndex = waveIndex, tick = tick, baseHealth = baseHealth, gold = gold, kills = kills,
                nextEnemyId = nextEnemyId, nextTowerId = nextTowerId, towers = towers,
                elementProgression = elementProgression, ability = ability?.Snapshot()
            };
        }
        [Serializable] private class EnvelopeData
        {
            public int schemaVersion;
            public string scenarioContentId;
            public StateData state;
        }
        [Serializable] private sealed class BlessedEnvelope : EnvelopeData
        {
            public BlessingCheckpoint blessing;
        }

        internal static string Serialize(WaveCheckpointEnvelope envelope, bool pretty)
        {
            if (envelope.schemaVersion < 4) return JsonUtility.ToJson(envelope, pretty);
            var cp = envelope.state;
            var state = cp == null ? null : new StateData
            {
                phase = cp.phase, waveIndex = cp.waveIndex, tick = cp.tick, baseHealth = cp.baseHealth, gold = cp.gold, kills = cp.kills,
                nextEnemyId = cp.nextEnemyId, nextTowerId = cp.nextTowerId, towers = cp.towers, elementProgression = cp.elementProgression,
                ability = cp.ability == null || envelope.schemaVersion < 4 ? null : new AbilityData
                { rulesId = cp.ability.RulesId, abilityId = cp.ability.AbilityId, cooldownRemainingTicks = cp.ability.CooldownRemainingTicks, nextCastSequence = cp.ability.NextCastSequence }
            };
            if (envelope.schemaVersion == 5)
                return JsonUtility.ToJson(new BlessedEnvelope { schemaVersion = 5, scenarioContentId = envelope.scenarioContentId,
                    state = state, blessing = cp?.blessing }, pretty);
            return JsonUtility.ToJson(new EnvelopeData { schemaVersion = envelope.schemaVersion, scenarioContentId = envelope.scenarioContentId, state = state }, pretty);
        }
        internal static WaveCheckpointEnvelope Deserialize(string json)
        {
            var data = JsonUtility.FromJson<BlessedEnvelope>(json);
            var state = data.state?.Snapshot();
            if (state != null && data.schemaVersion == 5) state.blessing = data.blessing;
            return new WaveCheckpointEnvelope { schemaVersion = data.schemaVersion, scenarioContentId = data.scenarioContentId, state = state };
        }
    }
}
