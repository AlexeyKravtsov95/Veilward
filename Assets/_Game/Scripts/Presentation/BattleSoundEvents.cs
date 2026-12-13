using System.Collections.Generic;
using UnityEngine;
using Veilward.Domain;

namespace Veilward.Presentation
{
    internal static class BattleSoundEvents
    {
        internal static bool TryAttackCue(AttackEvent attack, TowerDefinitionId definition,
            IReadOnlyList<DamageResolvedEvent> damages, out SoundCue cue, out bool alternate)
        {
            alternate = false;
            switch (definition.Value)
            {
                case "wildfire":
                case "flame": cue = SoundCue.FlameShot; break;
                case "tide": cue = SoundCue.TideShot; break;
                case "gale": cue = SoundCue.GaleShot; break;
                case "magma":
                case "stone": cue = SoundCue.StoneShot; break;
                case "steam": cue = SoundCue.SteamShot; break;
                case "storm": cue = SoundCue.StormShot; break;
                default: cue = default; return false;
            }

            for (var i = 0; i < damages.Count; i++)
            {
                var hit = damages[i];
                if (hit.Origin != DamageOrigin.Direct || hit.Tick != attack.Tick ||
                    hit.SourceTowerId != attack.AttackerTowerId || hit.TargetEnemyId != attack.TargetEnemyId ||
                    hit.HitIndex != 0 || hit.AppliedHpLoss <= 0) continue;
                alternate = ((hit.Tick ^ hit.SourceTowerId.Value ^ hit.TargetEnemyId.Value) & 1) != 0;
                return true;
            }
            return false;
        }

        internal static bool TryReactionCue(ReactionEvent reaction, IReadOnlyList<DamageResolvedEvent> damages,
            out SoundCue cue, out PathPosition position)
        {
            cue = default;
            position = default;
            var storm = reaction.Kind == ReactionKind.Storm;
            if (storm
                ? reaction.CauseFirstKind != StatusKind.Wet || reaction.CauseSecondKind != StatusKind.Gust
                : reaction.Kind != ReactionKind.Steam || reaction.CauseFirstKind != StatusKind.Burn ||
                  reaction.CauseSecondKind != StatusKind.Wet) return false;

            for (var i = 0; i < damages.Count; i++)
            {
                var hit = damages[i];
                if (hit.Origin != DamageOrigin.Reaction || hit.Tick != reaction.Tick ||
                    hit.SourceTowerId != reaction.SourceTowerId || hit.ReactionKind != reaction.Kind ||
                    hit.ReactionSequenceInTick != reaction.SequenceInTick || hit.AppliedHpLoss <= 0) continue;
                if (storm
                    ? hit.HitIndex is not (1 or 2) || hit.TargetEnemyId == reaction.PrimaryEnemyId
                    : hit.HitIndex != 0 || hit.TargetEnemyId != reaction.PrimaryEnemyId) continue;

                cue = storm ? SoundCue.StormChain : SoundCue.SteamBurst;
                position = hit.TargetPosition;
                return true;
            }
            return false;
        }

        internal static float Pan(Camera camera, PathPosition position) =>
            Pan(camera, new Vector3(position.X, .6f, position.Y));

        internal static float Pan(Camera camera, Vector3 position) =>
            Mathf.Clamp(camera.WorldToViewportPoint(position).x * 2f - 1f, -1f, 1f) * .35f;
    }
}
