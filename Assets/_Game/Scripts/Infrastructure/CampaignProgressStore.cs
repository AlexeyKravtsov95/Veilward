using System;
using System.IO;
using System.Security;
using Veilward.Domain;

namespace Veilward.Infrastructure
{
    internal sealed class CampaignProgressStore
    {
        private const string BridgeUnlock = "bridge-between-islands";
        private const string ObservatoryUnlock = "observatory";
        private const string StarRecordPrefix = "campaign-stars-v1-";
        private const string IllustrationUnlock = "lantern-shrine";
        public const int IllustrationStarThreshold = 6;
        private static readonly object RecordLock = new object();
        private readonly string _rootDirectory;

        public CampaignProgressStore(string rootDirectory)
        {
            _rootDirectory = rootDirectory;
        }

        // Отдельные отметки сохраняют исходный формат CAMP-01.
        private string BridgePath => Path.Combine(_rootDirectory, "campaign-progress-v1");
        private string ObservatoryPath => Path.Combine(_rootDirectory, "campaign-observatory-v1");
        private string IllustrationPath => Path.Combine(_rootDirectory, "campaign-reward-lantern-shrine-v1");
        public bool IsBridgeUnlocked => IsUnlocked(BridgePath, BridgeUnlock);
        public bool IsObservatoryUnlocked => IsUnlocked(ObservatoryPath, ObservatoryUnlock);
        public bool TryUnlockBridge() => TryUnlock(BridgePath, BridgeUnlock);
        // Победа из импортированного слота сначала восстанавливает право переиграть Мост.
        public bool TryUnlockObservatory() => TryUnlockBridge() && TryUnlock(ObservatoryPath, ObservatoryUnlock);

        public int GetBestStars(string contentId)
        {
            if (!WaveCheckpointCompatibility.IsPlayableContent(contentId)) return 0;
            try { return ReadStars(RecordPath(contentId)); }
            catch (Exception exception) when (IsStorageError(exception)) { return 0; }
        }

        public (int Stars, bool IllustrationUnlocked) GetRewardProgress()
        {
            lock (RecordLock) return ReadRewardProgress();
        }

        public bool TryRecordVictory(string contentId, int stars)
        {
            if (!WaveCheckpointCompatibility.IsPlayableContent(contentId) || stars is < 1 or > BattleSimulation.MaximumVictoryStars) return false;
            var path = RecordPath(contentId);
            lock (RecordLock)
            {
                try
                {
                    if (ReadStars(path) < stars &&
                        !TryWrite(path, stars.ToString(System.Globalization.CultureInfo.InvariantCulture))) return false;
                    if (CampaignCatalog.MissionIndex(contentId) >= 0) ReadRewardProgress();
                    return true;
                }
                catch (Exception exception) when (IsStorageError(exception)) { return false; }
            }
        }

        private (int Stars, bool IllustrationUnlocked) ReadRewardProgress()
        {
            var total = 0;
            for (var index = 0; index < CampaignCatalog.MissionCount; index++)
                total += CampaignCatalog.BestStars(index, GetBestStars);

            var unlocked = IsUnlocked(IllustrationPath, IllustrationUnlock);
            if (!unlocked && total >= IllustrationStarThreshold)
            {
                // Сами сохранённые рекорды подтверждают доступ, даже если отметку ещё предстоит записать.
                TryUnlock(IllustrationPath, IllustrationUnlock);
                unlocked = true;
            }
            return (total, unlocked);
        }

        public bool IsCampaignCompleted => HasReleasedVictory(WaveCheckpointCompatibility.LastSealContentId);

        public bool HasReleasedVictory(string contentId)
        {
            var index = CampaignCatalog.MissionIndex(contentId);
            return index >= 0 && CampaignCatalog.BestStars(index, GetBestStars) > 0;
        }

        // Идентификатор контента однозначно задаёт миссию и версию её баланса.
        private string RecordPath(string contentId) => Path.Combine(_rootDirectory, StarRecordPrefix + contentId);

        private static int ReadStars(string path)
        {
            try
            {
                return File.ReadAllText(path) switch
                {
                    "1" => 1,
                    "2" => 2,
                    "3" => 3,
                    _ => 0
                };
            }
            catch (FileNotFoundException) { return 0; }
            catch (DirectoryNotFoundException) { return 0; }
        }

        private static bool IsUnlocked(string path, string marker)
        {
            try { return File.ReadAllText(path) == marker; }
            catch (Exception exception) when (IsStorageError(exception)) { return false; }
        }

        private static bool TryUnlock(string path, string marker) =>
            IsUnlocked(path, marker) || TryWrite(path, marker) || IsUnlocked(path, marker);

        private static bool TryWrite(string path, string value)
        {
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var writer = new FileWaveCheckpointWriter();
                writer.WriteTemporary(temporary, value);
                writer.Commit(temporary, path, null);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                return false;
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (Exception exception) when (IsStorageError(exception)) { }
            }
        }

        private static bool IsStorageError(Exception exception) =>
            exception is IOException or UnauthorizedAccessException or SecurityException;
    }
}
