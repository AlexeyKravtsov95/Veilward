using NUnit.Framework;
using Veilward.Domain;
using Veilward.Presentation;

namespace Veilward.Tests.EditMode
{
    public sealed class BattleSoundEventsTests
    {
        [TestCase("flame", "FlameShot")]
        [TestCase("tide", "TideShot")]
        [TestCase("gale", "GaleShot")]
        [TestCase("stone", "StoneShot")]
        [TestCase("steam", "SteamShot")]
        [TestCase("storm", "StormShot")]
        public void Audio49_DirectAttackRequiresFirstPositiveDamageForItsOwnTarget(string family, string expected)
        {
            var tower = new TowerId(3);
            var target = new EnemyId(8);
            var attack = new AttackEvent(tower, target, new PathPosition(1, 2), 10, 4, true);
            var definition = new TowerDefinitionId(family);
            var irrelevant = new[]
            {
                Damage(DamageOrigin.Direct, target, 4, 1),
                Damage(DamageOrigin.Direct, target, 0, 0),
                Damage(DamageOrigin.Burn, target, 4, 0),
                Damage(DamageOrigin.Direct, new EnemyId(9), 4, 0),
                Damage(DamageOrigin.Direct, target, 4, 0, tick: 9)
            };
            Assert.That(BattleSoundEvents.TryAttackCue(attack, definition, irrelevant, out _, out _), Is.False);
            Assert.That(BattleSoundEvents.TryAttackCue(attack, definition,
                new[] { Damage(DamageOrigin.Direct, target, 4, 0) }, out var cue, out var alternate), Is.True);
            Assert.That(cue.ToString(), Is.EqualTo(expected));
            Assert.That(alternate, Is.True);
        }

        [TestCase(ReactionKind.Steam, StatusKind.Burn, StatusKind.Wet, "SteamBurst", 0, 8)]
        [TestCase(ReactionKind.Storm, StatusKind.Wet, StatusKind.Gust, "StormChain", 2, 9)]
        public void Audio49_ReactionUsesMatchingDamageEndpoint(ReactionKind kind, StatusKind first, StatusKind second,
            string expected, int index, int enemy)
        {
            var primary = new EnemyId(8);
            var tower = new TowerId(3);
            var endpoint = new EnemyId(enemy);
            var center = new PathPosition(1, 2);
            var reaction = new ReactionEvent(10, 2, kind, ReactionTriggerKind.StatusPair, tower, primary,
                center, first, second, 1f, 2);
            var rejected = new[]
            {
                Damage(DamageOrigin.Reaction, endpoint, 4, index, kind, sequence: 1),
                Damage(DamageOrigin.Reaction, endpoint, 0, index, kind),
                Damage(DamageOrigin.Reaction, endpoint, 4, 3, kind)
            };
            Assert.That(BattleSoundEvents.TryReactionCue(reaction, rejected, out _, out _), Is.False);

            var wrongCause = new ReactionEvent(10, 2, kind, ReactionTriggerKind.StatusPair, tower, primary,
                center, StatusKind.Crack, second, 1f, 2);
            var matching = new[] { Damage(DamageOrigin.Reaction, endpoint, 4, index, kind) };
            Assert.That(BattleSoundEvents.TryReactionCue(wrongCause, matching, out _, out _), Is.False);
            Assert.That(BattleSoundEvents.TryReactionCue(reaction, matching, out var cue, out var captured), Is.True);
            Assert.That(cue.ToString(), Is.EqualTo(expected));
            Assert.That(captured, Is.EqualTo(new PathPosition(3, 4)));
        }

        private static DamageResolvedEvent Damage(DamageOrigin origin, EnemyId target, int loss, int index,
            ReactionKind? reaction = null, long tick = 10, int sequence = 2) =>
            new DamageResolvedEvent(tick, 6, origin, new TowerId(3), target, new PathPosition(1, 2),
                new PathPosition(3, 4), 4, 4, 4, loss, 0, loss > 0, reaction, sequence, index);
    }
}
