using System;
using System.Collections.Generic;

namespace Veilward.Domain
{
    public enum BlessingPhase { Before, Pending, Accepted }

    public static class Blessing
    {
        public const string Gift = "lantern_gift", Sight = "far_sight", Pact = "pact",
            Breach = "breach", Seal = "wide_seal", Resolve = "resolve";
        public const int Gold = 40, HybridPercent = 12, Penetration = 1, WardenPercent = 10;
        public const float TowerRadius = .2f, SealRadius = .3f;

        public static bool Known(string id) => id is Gift or Sight or Pact or Breach or Seal or Resolve;

        public static int Direct(int damage, string blessing, string tower, string enemy)
        {
            var percent = blessing == Pact && tower is "steam" or "storm" or "wildfire" or "magma"
                ? HybridPercent : blessing == Resolve && enemy == "rift-warden" ? WardenPercent : 0;
            if (percent == 0) return damage;
            var extra = Math.Max(1L, ((long)damage * percent + 50) / 100);
            return (int)Math.Min(int.MaxValue, damage + extra);
        }
    }

    [Serializable]
    public sealed class BlessingCheckpoint
    {
        public string contentId;
        public int wave;
        public string options;
        public BlessingPhase phase;
        public string selected;

        public BlessingCheckpoint DeepCopy() => (BlessingCheckpoint)MemberwiseClone();
    }

    public sealed class BlessingRules
    {
        public string ContentId { get; }
        public int Wave { get; }
        public IReadOnlyList<string> Options { get; }
        private readonly string _signature;

        public BlessingRules(string contentId, int wave, string first, string second, string third)
        {
            if (string.IsNullOrWhiteSpace(contentId) || wave <= 0 ||
                !Blessing.Known(first) || !Blessing.Known(second) || !Blessing.Known(third) ||
                first == second || first == third || second == third)
                throw new ArgumentException("Invalid blessing offer.");
            ContentId = contentId;
            Wave = wave;
            Options = Array.AsReadOnly(new[] { first, second, third });
            _signature = string.Join("/", Options);
        }

        public bool Contains(string id) => Options[0] == id || Options[1] == id || Options[2] == id;

        internal void Validate(IReadOnlyList<WaveDefinition> waves)
        {
            if (Wave >= waves.Count) throw new ArgumentException("Blessings require a subsequent wave.");
            bool armor = false, boss = false;
            for (int i = Wave; i < waves.Count; i++)
            foreach (var group in waves[i].Groups)
            {
                armor |= group.Enemy.Armor > 0;
                boss |= group.Enemy.Id.Value == "rift-warden";
            }
            if (!armor && Contains(Blessing.Breach) || !boss && Contains(Blessing.Resolve))
                throw new ArgumentException("No eligible target after blessing.");
        }

        public bool Matches(BattleCheckpoint snapshot)
        {
            var data = snapshot.blessing;
            if (snapshot.waveIndex < 0 || snapshot.phase is not (BattlePhase.Preparation or BattlePhase.WaveComplete
                or BattlePhase.Victory or BattlePhase.Defeat)) return false;
            if (data == null || data.contentId != ContentId || data.wave != Wave || data.options != _signature)
                return false;
            bool atOffer = snapshot.waveIndex == Wave - 1 && snapshot.phase == BattlePhase.WaveComplete;
            return data.phase switch
            {
                BlessingPhase.Before => snapshot.waveIndex < Wave && !atOffer &&
                    snapshot.phase != BattlePhase.Victory && data.selected == "",
                BlessingPhase.Pending => atOffer && data.selected == "",
                BlessingPhase.Accepted => (atOffer || snapshot.waveIndex >= Wave) && Contains(data.selected),
                _ => false
            };
        }

        internal BlessingCheckpoint Snapshot(BlessingPhase phase, string selected) => new BlessingCheckpoint
        {
            contentId = ContentId, wave = Wave, options = _signature, phase = phase, selected = selected ?? ""
        };
    }

    // Ссылка принадлежит одному показу. После загрузки тот же снимок получает новый экземпляр.
    public sealed class BlessingOffer
    {
        internal BlessingOffer(BlessingRules rules) { Rules = rules; }
        public BlessingRules Rules { get; }
    }

    public sealed partial class BattleSimulation
    {
        public BlessingRules Blessings { get; }
        public BlessingOffer PendingBlessing { get; private set; }
        public string ActiveBlessing { get; private set; }
        public BlessingPhase BlessingState => PendingBlessing != null ? BlessingPhase.Pending :
            ActiveBlessing != null ? BlessingPhase.Accepted : BlessingPhase.Before;

        public bool AcceptBlessing(BlessingOffer offer, string id)
        {
            if (offer == null || offer != PendingBlessing || State.Phase != BattlePhase.WaveComplete ||
                State.WaveIndex + 1 != Blessings.Wave || !Blessings.Contains(id)) return false;
            SetBlessing(BlessingPhase.Accepted, id);
            if (id == Blessing.Gift) State.Credit(Blessing.Gold);
            return true;
        }

        private void SetBlessing(BlessingPhase phase, string id)
        {
            PendingBlessing = phase == BlessingPhase.Pending ? new BlessingOffer(Blessings) : null;
            ActiveBlessing = phase == BlessingPhase.Accepted ? id : null;
            _abilityDefinition = ActiveBlessing == Blessing.Seal
                ? new AbilityDefinition(_baseAbility.Id, _baseAbility.Damage,
                    _baseAbility.Radius + Blessing.SealRadius, _baseAbility.CooldownTicks)
                : _baseAbility;
        }

        public float AttackRange(TowerDefinition tower) =>
            tower.Range + (ActiveBlessing == Blessing.Sight ? Blessing.TowerRadius : 0);

        public int DirectDamage(TowerDefinition tower, string enemy = null) =>
            Blessing.Direct(tower.Damage, ActiveBlessing, tower.Id.Value, enemy);

        public int Penetration(TowerDefinition tower) => ActiveBlessing == Blessing.Breach
            ? (int)Math.Min(int.MaxValue, (long)tower.ArmorPenetration + Blessing.Penetration)
            : tower.ArmorPenetration;
    }
}
