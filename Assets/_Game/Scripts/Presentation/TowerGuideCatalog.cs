using System;
using System.Collections.Generic;
using System.Linq;
using Veilward.Domain;

namespace Veilward.Presentation
{
    internal sealed class TowerGuideCatalog
    {
        private readonly TowerCatalog _towers;
        private readonly ReactionCatalog _reactions;
        public IReadOnlyList<TowerDefinitionId> Schools { get; }
        public IReadOnlyList<TowerRecipe> Recipes { get; }
        public int BaseCount { get; }

        public TowerGuideCatalog(BattleScenarioConfig scenario)
        {
            (_towers, _reactions) = scenario.CreateGuideCatalogs();
            var ids = _towers.Archetypes.Where(t => t.ShowInCatalog).Select(t => t.Id).ToList();
            BaseCount = ids.Count;
            Recipes = TowerRecipe.Active.Where(r => ids.Contains(r.Left) && ids.Contains(r.Right)
                && _towers.TryGet(r.Result, out _)).ToArray();
            ids.AddRange(Recipes.Select(r => r.Result).Distinct());
            Schools = ids.AsReadOnly();
        }

        public TowerDefinition Definition(TowerDefinitionId school, int level) => _towers.Get(school).Levels[level - 1];

        public int Surcharge(TowerDefinitionId source, TowerDefinitionId result, int level)
        {
            var investment = _towers.Get(source).InvestmentAt(level);
            if (!_towers.Get(result).TryEvolutionPrice(level, investment, out var price))
                throw new InvalidOperationException("Invalid evolution price.");
            return price;
        }

        public string Effect(TowerDefinition tower)
        {
            var reaction = tower.IntrinsicReaction;
            var key = "guide.effect." + tower.Id.Value;
            if (reaction != null)
                return UiStrings.Format(key, reaction.DamagePercent, reaction.TargetLimit, reaction.Range,
                    Cooldown(reaction.Kind));

            var effect = tower.StatusEffect;
            var duration = TowerDisplay.Seconds(effect.DurationTicks);
            return effect.Kind switch
            {
                StatusKind.Burn when tower.SpreadRadius > 0 => UiStrings.Format(key, effect.Power,
                    TowerDisplay.Seconds(effect.DamageIntervalTicks), duration, tower.SpreadRadius),
                StatusKind.Burn => UiStrings.Format(key, effect.Power,
                    TowerDisplay.Seconds(effect.DamageIntervalTicks), duration),
                StatusKind.Crack => UiStrings.Format(key, tower.ArmorPenetration, effect.Power, duration),
                _ => UiStrings.Format(key, effect.Power, duration)
            };
        }

        public string Details(TowerDefinitionId school) =>
            UiStrings.Get("guide.tip." + school.Value) + "\n" + UiStrings.Get("guide.conversion") + "\n" +
            UiStrings.Format("guide.reactions", Cooldown(ReactionKind.Steam), Cooldown(ReactionKind.Storm));

        private float Cooldown(ReactionKind kind) => TowerDisplay.Seconds(_reactions.Get(kind).CooldownTicks);
    }
}
