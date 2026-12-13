using System;
using System.Collections.Generic;

namespace Veilward.Domain
{
    public readonly struct TowerRecipe
    {
        public static IReadOnlyList<TowerRecipe> Active { get; } = Array.AsReadOnly(new[]
        {
            new TowerRecipe("flame", "tide", "steam"),
            new TowerRecipe("tide", "gale", "storm")
        });

        private TowerRecipe(string left, string right, string result)
        {
            Left = new TowerDefinitionId(left);
            Right = new TowerDefinitionId(right);
            Result = new TowerDefinitionId(result);
        }

        public TowerDefinitionId Left { get; }
        public TowerDefinitionId Right { get; }
        public TowerDefinitionId Result { get; }

        public bool TryPartner(TowerDefinitionId source, out TowerDefinitionId partner)
        {
            partner = source == Left ? Right : source == Right ? Left : default;
            return partner != default;
        }
    }

    public readonly struct TowerEvolution
    {
        internal TowerEvolution(TowerState tower, TowerDefinition result, TowerDefinitionId partner,
            int price, TowerOperationFailureReason failure)
        {
            TowerId = tower.Id;
            Source = tower.Definition;
            Level = tower.Level;
            Result = result;
            Partner = partner;
            Price = price;
            Failure = failure;
        }

        public TowerId TowerId { get; }
        public TowerDefinition Source { get; }
        public int Level { get; }
        public TowerDefinition Result { get; }
        public TowerDefinitionId Partner { get; }
        public int Price { get; }
        public TowerOperationFailureReason Failure { get; }
        public bool Available => Result != null && Failure == TowerOperationFailureReason.None;
    }
}
