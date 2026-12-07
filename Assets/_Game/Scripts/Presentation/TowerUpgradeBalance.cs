using System;
using UnityEngine;

namespace Veilward.Presentation
{
    public sealed class TowerUpgradeBalance : ScriptableObject
    {
        [SerializeField] private float flameLevel2Range;
        [SerializeField] private float flameLevel3Range;

        internal static TowerUpgradeBalance Load() =>
            Resources.Load<TowerUpgradeBalance>("TowerUpgradeBalanceV1") ??
            throw new InvalidOperationException("The versioned tower upgrade balance asset is required.");

        internal float FlameRange(int levelIndex, float originalRange) => levelIndex switch
        {
            1 => flameLevel2Range,
            2 => flameLevel3Range,
            _ => originalRange
        };
    }
}
