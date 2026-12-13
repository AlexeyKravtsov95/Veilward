using System;
using System.Collections.Generic;
using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    [Serializable]
    internal sealed class ExpandedHybridBalance
    {
        [Serializable]
        private sealed class Level
        {
            public int price, damage, power, duration, interval;
            public float range, rate, radius;
        }

        [SerializeField] private Level[] wildfire;
        [SerializeField] private Level[] magma;

        internal static ExpandedHybridBalance Load()
        {
            var asset = Resources.Load<TextAsset>("ExpandedHybridBalanceV2");
            if (asset == null) throw new InvalidOperationException("Missing hybrid balance v2.");
            return JsonUtility.FromJson<ExpandedHybridBalance>(asset.text);
        }

        internal void AppendTo(List<TowerArchetypeDefinition> catalog)
        {
            catalog.Add(Build("wildfire", wildfire, StatusKind.Burn, ElementKind.Gale));
            catalog.Add(Build("magma", magma, StatusKind.Fracture, ElementKind.Stone));
        }

        private static TowerArchetypeDefinition Build(string name, Level[] data, StatusKind kind, ElementKind second)
        {
            if (data?.Length != TowerArchetypeDefinition.RequiredLevelCount)
                throw new ArgumentException($"Expected three levels for {name}.");
            var id = new TowerDefinitionId(name);
            var levels = new TowerDefinition[data.Length];
            for (var i = 0; i < levels.Length; i++)
            {
                var d = data[i];
                if (d == null || d.price <= 0 || d.interval > d.duration)
                    throw new ArgumentException($"Invalid {name} level {i + 1}.");
                var status = new StatusEffectDefinition(kind, d.power, d.duration, d.interval);
                levels[i] = new TowerDefinition(id, d.price, d.range, d.rate, d.damage, status, spreadRadius: d.radius);
            }
            return new TowerArchetypeDefinition(id, false, levels, new[] { ElementKind.Flame, second });
        }
    }
}
