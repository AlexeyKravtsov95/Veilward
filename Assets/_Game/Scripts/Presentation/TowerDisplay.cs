using System;
using Veilward.Domain;
using UnityEngine;

namespace Veilward.Presentation
{
    // Только отображение: числа поступают из validated Domain definitions.
    public static class TowerDisplay
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static string Name(TowerDefinitionId id) => id.Value switch
        {
            "flame" => ElementName(ElementKind.Flame),
            "tide" => ElementName(ElementKind.Tide),
            "gale" => ElementName(ElementKind.Gale),
            "stone" => ElementName(ElementKind.Stone),
            "steam" => UiStrings.Get("tower.steam.school"),
            "storm" => UiStrings.Get("tower.storm.school"),
            "wildfire" => UiStrings.Get("tower.wildfire.school"),
            "magma" => UiStrings.Get("tower.magma.school"),
            "test-tower" => UiStrings.Get("tower.test.name"),
            _ => id.Value.ToUpperInvariant()
        };

        internal static string ElementName(ElementKind kind) => UiStrings.Get(kind switch
        {
            ElementKind.Flame => "element.flame",
            ElementKind.Tide => "element.tide",
            ElementKind.Gale => "element.gale",
            ElementKind.Stone => "element.stone",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        });

        internal static string StatusName(StatusKind kind) => UiStrings.Get(kind switch
        {
            StatusKind.Burn => "status.burn",
            StatusKind.Wet => "status.wet",
            StatusKind.Gust => "status.gust",
            StatusKind.Crack => "status.crack",
            StatusKind.Fracture => "status.fracture",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        });

        public static string ArchetypeName(TowerDefinitionId id) => id.Value switch
        {
            "flame" => UiStrings.Get("tower.flame.name"),
            "tide" => UiStrings.Get("tower.tide.name"),
            "gale" => UiStrings.Get("tower.gale.name"),
            "stone" => UiStrings.Get("tower.stone.name"),
            "steam" => UiStrings.Get("tower.steam.name"),
            "storm" => UiStrings.Get("tower.storm.name"),
            "wildfire" => UiStrings.Get("tower.wildfire.name"),
            "magma" => UiStrings.Get("tower.magma.name"),
            _ => Name(id)
        };

        public static string CoreStats(TowerDefinition definition, bool compact = false, BattleSimulation simulation = null) =>
            UiStrings.Format(compact ? "tower.stats.compact" : "tower.stats.core",
                simulation?.DirectDamage(definition) ?? definition.Damage,
                simulation?.AttackRange(definition) ?? definition.Range, definition.FireRate);

        public static string Effect(TowerDefinition definition)
        {
            var intrinsic = definition.IntrinsicReaction;
            if (intrinsic != null)
                return UiStrings.Get(intrinsic.Kind == ReactionKind.Steam ? "tower.steam.effect" : "tower.storm.effect");
            var status = definition.StatusEffect;
            if (definition.SpreadRadius > 0) return UiStrings.Get("tower.wildfire.effect");
            if (status?.Kind == StatusKind.Fracture)
                return UiStrings.Format("tower.magma.effect", status.Power, Seconds(status.DurationTicks));
            return status == null
                ? UiStrings.Get("tower.status.none")
                : UiStrings.Format("tower.effect", StatusName(status.Kind), StatusPower(status));
        }

        private static string StatusPower(StatusEffectDefinition status) => status.Kind switch
        {
            StatusKind.Burn => UiStrings.Format("tower.status.burn.power", status.Power, Seconds(status.DamageIntervalTicks)),
            StatusKind.Wet => UiStrings.Format("tower.status.wet.power", status.Power),
            StatusKind.Gust => UiStrings.Format("tower.status.gust.power", status.Power),
            _ => UiStrings.Format("tower.status.crack.power", status.Power)
        };

        public static VeilwardGlyph Glyph(TowerDefinitionId id) => id.Value switch
        {
            "flame" => VeilwardGlyph.Flame,
            "tide" => VeilwardGlyph.Tide,
            "gale" => VeilwardGlyph.Gale,
            "stone" => VeilwardGlyph.Stone,
            "steam" => VeilwardGlyph.Steam,
            "storm" => VeilwardGlyph.Storm,
            "wildfire" => VeilwardGlyph.Flame,
            "magma" => VeilwardGlyph.Stone,
            _ => VeilwardGlyph.Seal
        };

        public static Color ElementTint(TowerDefinitionId id) => id.Value switch
        {
            "flame" => new Color32(244, 151, 131, 255),
            "tide" => new Color32(132, 195, 234, 255),
            "gale" => new Color32(139, 214, 186, 255),
            "steam" => new Color32(193, 218, 213, 255),
            "wildfire" => new Color32(255, 166, 68, 255),
            "magma" => new Color32(240, 98, 56, 255),
            "storm" => new Color32(189, 177, 240, 255),
            _ => new Color32(231, 194, 121, 255)
        };

        public static string Role(TowerDefinition definition) => UiStrings.Get(definition.IntrinsicReaction?.Kind switch
        {
            ReactionKind.Steam => "tower.steam.effect",
            ReactionKind.Storm => "tower.storm.effect",
            _ => definition.StatusEffect?.Kind switch
            {
                StatusKind.Burn when definition.SpreadRadius > 0 => "tower.wildfire.effect",
                StatusKind.Fracture => "tower.magma.role",
                StatusKind.Burn => "tower.flame.role",
                StatusKind.Wet => "tower.tide.role",
                StatusKind.Gust => "tower.gale.role",
                StatusKind.Crack => "tower.stone.role",
                _ => "tower.test.role"
            }
        });

        public static string Stats(TowerDefinition definition, ReactionCatalog catalog = null)
        {
            var stats = UiStrings.Format("tower.stats.detailed", definition.Damage, definition.Range, definition.FireRate);
            var intrinsic = definition.IntrinsicReaction;
            if (intrinsic != null)
            {
                if (catalog == null || !catalog.TryGet(intrinsic.Kind, out var global))
                    throw new ArgumentException("Hybrid display requires the reaction catalog.", nameof(catalog));
                return UiStrings.Format(intrinsic.Kind == ReactionKind.Steam ? "tower.stats.steam" : "tower.stats.storm",
                    stats, intrinsic.DamagePercent, intrinsic.Range, intrinsic.TargetLimit, global.CooldownTicks,
                    Seconds(global.CooldownTicks));
            }

            var status = definition.StatusEffect;
            if (status == null) return UiStrings.Format("common.two_lines", stats, UiStrings.Get("tower.status.none"));
            var armor = definition.ArmorPenetration > 0
                ? UiStrings.Format("tower.stats.armor_pierce", definition.ArmorPenetration)
                : string.Empty;
            return UiStrings.Format("tower.stats.status", stats, StatusName(status.Kind), StatusPower(status),
                Seconds(status.DurationTicks), armor, definition.SpreadRadius > 0
                    ? "\n" + UiStrings.Format("tower.wildfire.spread", definition.SpreadRadius)
                    : PairConditions(status.Kind, catalog));
        }

        private static string PairConditions(StatusKind status, ReactionCatalog catalog)
        {
            if (catalog == null || status is StatusKind.Crack or StatusKind.Fracture) return string.Empty;
            var steam = catalog.TryGet(ReactionKind.Steam, out var steamDefinition) && status != StatusKind.Gust;
            var storm = catalog.TryGet(ReactionKind.Storm, out var stormDefinition) && status != StatusKind.Burn;
            if (!steam && !storm) return string.Empty;

            if (!steam) return PairDetails(ReactionKind.Storm, stormDefinition.CooldownTicks);
            if (!storm) return PairDetails(ReactionKind.Steam, steamDefinition.CooldownTicks);

            var cooldown = steamDefinition.CooldownTicks == stormDefinition.CooldownTicks
                ? UiStrings.Format("reaction.cooldown", steamDefinition.CooldownTicks)
                : UiStrings.Format("common.detail_pair",
                    NamedCooldown(ReactionKind.Steam, steamDefinition.CooldownTicks),
                    NamedCooldown(ReactionKind.Storm, stormDefinition.CooldownTicks));
            return UiStrings.Format("reaction.pair.conditions", UiStrings.Format("common.detail_pair",
                ReactionExplanation.Pair(ReactionKind.Steam), ReactionExplanation.Pair(ReactionKind.Storm)), cooldown);
        }

        private static string PairDetails(ReactionKind kind, int ticks) =>
            UiStrings.Format("reaction.pair.conditions", ReactionExplanation.Pair(kind), NamedCooldown(kind, ticks));

        private static string NamedCooldown(ReactionKind kind, int ticks) =>
            UiStrings.Format("reaction.named_cooldown", ReactionExplanation.Name(kind), ticks);

        internal static float Seconds(int ticks) => (float)ticks / SimulationTiming.TicksPerSecond;

        public static void ApplyVisual(Transform view, TowerDefinition definition, int level)
        {
            var model = view.GetComponent<FlameModelBinding>();
            if (model != null && model.Apply(definition.Id, level)) return;
            // PropertyBlock не создаёт копии material assets; footprint сохраняется при Upgrade.
            var color = new Color(0.95f, 0.7f, 0.2f);
            switch (definition.StatusEffect?.Kind)
            {
                case StatusKind.Burn: color = new Color(1f, 0.36f, 0.16f); break;
                case StatusKind.Wet: color = new Color(0.2f, 0.72f, 1f); break;
                case StatusKind.Gust: color = new Color(0.45f, 0.95f, 0.7f); break;
                case StatusKind.Fracture: color = ElementTint(definition.Id); break;
                case StatusKind.Crack: color = new Color(0.7f, 0.58f, 0.86f); break;
            }
            if (definition.IntrinsicReaction != null)
                color = definition.IntrinsicReaction.Kind == ReactionKind.Steam ? EnemyStatusView.SteamColor : EnemyStatusView.StormColor;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, color * (1f + (level - 1) * 0.12f));
            foreach (var renderer in view.GetComponentsInChildren<Renderer>()) renderer.SetPropertyBlock(block);
        }
    }
}
