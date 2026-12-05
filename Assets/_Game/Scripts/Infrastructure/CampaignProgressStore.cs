using System;
using System.IO;
using System.Security;

namespace Veilward.Infrastructure
{
    internal sealed class CampaignProgressStore
    {
        private const string BridgeUnlock = "bridge-between-islands";
        private readonly string _path;

        public CampaignProgressStore(string rootDirectory)
        {
            _path = Path.Combine(rootDirectory, "campaign-progress-v1");
        }

        public bool IsBridgeUnlocked
        {
            get
            {
                try { return File.ReadAllText(_path) == BridgeUnlock; }
                catch (Exception exception) when (IsStorageError(exception)) { return false; }
            }
        }

        public bool TryUnlockBridge()
        {
            if (IsBridgeUnlocked) return true;

            var temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                var writer = new FileWaveCheckpointWriter();
                writer.WriteTemporary(temporary, BridgeUnlock);
                writer.Commit(temporary, _path, null);
                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                return IsBridgeUnlocked;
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
