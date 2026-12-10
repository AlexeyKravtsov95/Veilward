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
        private const string IllustrationFile = "campaign-reward-lantern-shrine-v1";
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

        [Test]
        public void RewardProgressUsesOneBestPerMissionAcrossReleasedVersions()
        {
            var campaign = new CampaignProgressStore(_root);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((0, false)));
            Assert.That(Directory.Exists(_root), Is.False);
            Assert.That(campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatorySwarmContentId, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(WaveCheckpointCompatibility.LegacySingleWaveContentId, 3), Is.True);
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-observatory-v99"), "3");
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((0, false)));
            Assert.That(campaign.TryRecordVictory(WaveCheckpointCompatibility.LegacyEightWaveContentId, 1), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 1), Is.True);
            Assert.That(campaign.TryRecordVictory(Observatory, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId, 2), Is.True);
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + PriorBridge), "31");
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((5, false)));
            Assert.That(campaign.GetBestStars(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId), Is.EqualTo(2));

            Assert.That(campaign.TryRecordVictory(Bridge, 3), Is.True);
            var marker = Path.Combine(_root, IllustrationFile);
            Assert.That(File.ReadAllText(marker), Is.EqualTo("lantern-shrine"), "Victory writes the unlock before the map is read.");
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((7, true)));
            Assert.That(campaign.TryRecordVictory(Bridge, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(PriorBridge, 2), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((7, true)));
        }

        [TestCase(WaveCheckpointCompatibility.ObservatoryContentId)]
        [TestCase(WaveCheckpointCompatibility.ObservatoryTowerUpgradeContentId)]
        [TestCase(WaveCheckpointCompatibility.ObservatoryCampaignSwarmContentId)]
        public void ReleasedObservatoryWinUnlocksGardenAndGardenContributesOneBest(string observatory)
        {
            var campaign = new CampaignProgressStore(_root);
            Assert.That(campaign.HasReleasedVictory(Observatory), Is.False);
            Assert.That(campaign.TryRecordVictory(WaveCheckpointCompatibility.ObservatorySwarmV2ContentId, 3), Is.True);
            Assert.That(campaign.HasReleasedVictory(Observatory), Is.False);
            Assert.That(campaign.TryRecordVictory(observatory, 3), Is.True);
            Assert.That(campaign.HasReleasedVictory(Observatory), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((3, false)));

            const string garden = WaveCheckpointCompatibility.WindGardenContentId;
            Assert.That(campaign.TryRecordVictory(garden, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(garden, 1), Is.True);
            Assert.That(campaign.GetBestStars(garden), Is.EqualTo(3));
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((6, true)));
            Assert.That(campaign.TryRecordVictory(Sanctuary, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(Bridge, 3), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((12, true)));
            const string terraces = WaveCheckpointCompatibility.MistTerracesContentId;
            Assert.That(CampaignCatalog.MaximumStars, Is.EqualTo(30));
            Assert.That(campaign.TryRecordVictory(terraces, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(terraces, 3), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((15, true)));
            const string ruins = WaveCheckpointCompatibility.MoonlitRuinsContentId;
            Assert.That(campaign.TryRecordVictory(ruins, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(ruins, 3), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((18, true)));
            const string pass = WaveCheckpointCompatibility.StormPassContentId;
            Assert.That(campaign.TryRecordVictory(pass, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(pass, 2), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((21, true)));
            const string archive = WaveCheckpointCompatibility.SunkenArchiveContentId;
            Assert.That(campaign.TryRecordVictory(archive, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(archive, 2), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((24, true)));
            const string gate = WaveCheckpointCompatibility.CrimsonGateContentId;
            Assert.That(campaign.TryRecordVictory(gate, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(gate, 1), Is.True);
            Assert.That(campaign.GetRewardProgress(), Is.EqualTo((27, true)));
            Assert.That(campaign.IsCampaignCompleted, Is.False);
            const string final = WaveCheckpointCompatibility.LastSealContentId;
            Assert.That(campaign.TryRecordVictory(final, 3), Is.True);
            Assert.That(campaign.TryRecordVictory(final, 1), Is.True);
            var reloaded = new CampaignProgressStore(_root);
            Assert.That(reloaded.IsCampaignCompleted, Is.True);
            Assert.That(reloaded.GetRewardProgress(), Is.EqualTo((CampaignCatalog.MaximumStars, true)));
        }

        [Test]
        public void OldProfileOpensRewardAndRetriesBlockedMarkerWrite()
        {
            var marker = Path.Combine(_root, IllustrationFile);
            Directory.CreateDirectory(marker);
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + Sanctuary), "3");
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + PriorBridge), "3");
            Assert.That(new CampaignProgressStore(_root).GetRewardProgress(), Is.EqualTo((6, true)));
            Directory.Delete(marker);
            Assert.That(new CampaignProgressStore(_root).GetRewardProgress(), Is.EqualTo((6, true)));
            Assert.That(File.Exists(marker), Is.True);

            var slot = new WaveCheckpointStore(_root);
            File.WriteAllText(slot.PrimaryPath, "slot");
            Assert.That(slot.Delete(out var error), Is.True, error);
            Assert.That(new CampaignProgressStore(_root).GetBestStars(Bridge), Is.Zero);
            Assert.That(new CampaignProgressStore(_root).GetRewardProgress(), Is.EqualTo((6, true)));

            // Повреждение отдельного рекорда после сохранения отметки не закрывает галерею.
            File.WriteAllText(Path.Combine(_root, "campaign-stars-v1-" + PriorBridge), "corrupt");
            Assert.That(new CampaignProgressStore(_root).GetRewardProgress(), Is.EqualTo((3, true)));
        }
    }
}
