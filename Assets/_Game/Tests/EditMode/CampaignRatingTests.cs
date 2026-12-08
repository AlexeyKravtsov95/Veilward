using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using Veilward.Domain;
using Veilward.Infrastructure;

namespace Veilward.Tests.EditMode
{
    public sealed class CampaignRatingTests
    {
        private const string Sanctuary = WaveCheckpointCompatibility.SanctuaryTowerUpgradeContentId;
        private const string Bridge = WaveCheckpointCompatibility.BridgeTowerUpgradeContentId;
        private const string PriorBridge = WaveCheckpointCompatibility.BridgeContentId;
        private const string Observatory = WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId;
        private string _root;

        [SetUp]
        public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "veilward-camp-02-" + Guid.NewGuid());

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        [TestCase(BattlePhase.Victory, 20, 20, 3)]
        [TestCase(BattlePhase.Victory, 19, 20, 2)]
        [TestCase(BattlePhase.Victory, 10, 20, 2)]
        [TestCase(BattlePhase.Victory, 9, 20, 1)]
        [TestCase(BattlePhase.Victory, 6, 12, 2)]
        [TestCase(BattlePhase.Victory, 5, 12, 1)]
        [TestCase(BattlePhase.Victory, 6, 11, 2)]
        [TestCase(BattlePhase.Victory, 5, 11, 1)]
        [TestCase(BattlePhase.Victory, 1, 1, 3)]
        [TestCase(BattlePhase.Defeat, 0, 20, 0)]
        [TestCase(BattlePhase.Combat, 20, 20, 0)]
        public void RatesOnlyVictories(BattlePhase phase, int health, int startingHealth, int stars) =>
            Assert.That(BattleSimulation.RateResult(phase, health, startingHealth), Is.EqualTo(stars));

        [Test]
        public void OldProfileKeepsAccessAndBestOnlyChangesForItsOwnMissionVersion()
        {
            Directory.CreateDirectory(_root);
            var bridgeUnlock = Path.Combine(_root, "campaign-progress-v1");
            var obsUnlock = Path.Combine(_root, "campaign-observatory-v1");
            File.WriteAllText(bridgeUnlock, "bridge-between-islands");
            File.WriteAllText(obsUnlock, "observatory");
            var campaign = new CampaignProgressStore(_root);
            Assert.That(campaign.IsBridgeUnlocked && campaign.IsObservatoryUnlocked, Is.True);
            Assert.That(campaign.GetBestStars(Bridge), Is.Zero);
            Assert.That(Directory.GetFiles(_root), Is.EquivalentTo(new[] { bridgeUnlock, obsUnlock }));

            Assert.That(campaign.TryRecordVictory(PriorBridge, 3), Is.True);
            Assert.That(campaign.GetBestStars(Bridge), Is.Zero);
            Assert.That(campaign.TryRecordVictory(Bridge, 1), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 2), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 1), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 0), Is.False);
            Assert.That(campaign.TryRecordVictory(Sanctuary, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(Observatory, 1), Is.True);

            var checkpoint = new WaveCheckpointStore(_root);
            File.WriteAllText(checkpoint.PrimaryPath, "slot");
            Assert.That(checkpoint.Delete(out var error), Is.True, error);
            campaign = new CampaignProgressStore(_root);
            Assert.That(campaign.GetBestStars(Bridge), Is.EqualTo(2));
            Assert.That(campaign.GetBestStars(PriorBridge), Is.EqualTo(3));
            Assert.That(campaign.GetBestStars(Sanctuary), Is.EqualTo(3));
            Assert.That(campaign.GetBestStars(Observatory), Is.EqualTo(1));
            Assert.That(File.ReadAllText(bridgeUnlock), Is.EqualTo("bridge-between-islands"));
            Assert.That(File.ReadAllText(obsUnlock), Is.EqualTo("observatory"));
        }

        [Test]
        public void CorruptRecordIsIsolatedAndCanBeReplacedByNextVictory()
        {
            var campaign = new CampaignProgressStore(_root);
            Assert.That(campaign.TryUnlockObservatory(), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 2), Is.True);
            var record = Path.Combine(_root, "campaign-stars-v1-" + Observatory);
            File.WriteAllText(record, "31");
            Assert.That(campaign.GetBestStars(Observatory), Is.Zero);
            Assert.That(File.ReadAllText(record), Is.EqualTo("31"));
            Assert.That(campaign.TryRecordVictory(Observatory, 1), Is.True);
            Assert.That(campaign.GetBestStars(Observatory), Is.EqualTo(1));
            Assert.That(campaign.GetBestStars(Bridge), Is.EqualTo(2));
            Assert.That(campaign.IsBridgeUnlocked && campaign.IsObservatoryUnlocked, Is.True);
        }

        [Test]
        public void ConcurrentWritersInOneProcessKeepTheHighestResult()
        {
            Parallel.For(0, 12, i =>
            {
                var campaign = new CampaignProgressStore(_root);
                Assert.That(campaign.TryRecordVictory(Bridge, i % 3 + 1), Is.True);
            });
            Assert.That(new CampaignProgressStore(_root).GetBestStars(Bridge), Is.EqualTo(3));
        }
    }
}
