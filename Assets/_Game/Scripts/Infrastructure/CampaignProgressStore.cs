using System;
using System.IO;
using System.Security;

namespace Veilward.Infrastructure
{
    internal sealed class CampaignProgressStore
    {
        private const string BridgeUnlock = "bridge-between-islands";
        private const string ObservatoryUnlock = "observatory";
        private readonly string _rootDirectory;

        public CampaignProgressStore(string rootDirectory)
        {
            _rootDirectory = rootDirectory;
        }

        // Отдельные отметки сохраняют исходный формат CAMP-01.
        private string BridgePath => Path.Combine(_rootDirectory, "campaign-progress-v1");
        private string ObservatoryPath => Path.Combine(_rootDirectory, "campaign-observatory-v1");
        public bool IsBridgeUnlocked => IsUnlocked(BridgePath, BridgeUnlock);
        public bool IsObservatoryUnlocked => IsUnlocked(ObservatoryPath, ObservatoryUnlock);
        public bool TryUnlockBridge() => TryUnlock(BridgePath, BridgeUnlock);
        // Победа из импортированного слота сначала восстанавливает право переиграть Мост.
        public bool TryUnlockObservatory() => TryUnlockBridge() && TryUnlock(ObservatoryPath, ObservatoryUnlock);

        private static bool IsUnlocked(string path, string marker)
        {
            try { return File.ReadAllText(path) == marker; }
            catch (Exception exception) when (IsStorageError(exception)) { return false; }
        }

        private static bool TryUnlock(string path, string marker)
        {
            if (IsUnlocked(path, marker)) return true;

            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var writer = new FileWaveCheckpointWriter();
                writer.WriteTemporary(temporary, marker);
                writer.Commit(temporary, path, null);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                return IsUnlocked(path, marker);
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
