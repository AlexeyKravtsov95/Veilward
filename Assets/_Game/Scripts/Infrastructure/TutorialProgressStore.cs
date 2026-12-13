using System;
using System.Collections.Generic;
using System.IO;
using System.Security;

namespace Veilward.Infrastructure
{
    internal enum TutorialProgress
    {
        Unrecorded,
        InProgress,
        Completed,
        Skipped
    }

    internal sealed class TutorialProgressStore
    {
        private readonly string _path;

        public TutorialProgressStore(string rootDirectory)
        {
            _path = Path.Combine(rootDirectory, "sanctuary-tutorial-v1");
        }

        public TutorialProgress Read()
        {
            try
            {
                return File.ReadAllText(_path) switch
                {
                    "pending" => TutorialProgress.InProgress,
                    "complete" => TutorialProgress.Completed,
                    "skip" => TutorialProgress.Skipped,
                    _ => TutorialProgress.Unrecorded
                };
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                return TutorialProgress.Unrecorded;
            }
        }

        // Отдельно от общей отметки старых выпусков и от откатываемого боевого слота.
        public void ReadDismissed(ISet<string> hints)
        {
            try
            {
                foreach (var key in File.ReadAllLines(_path + ".hints"))
                    if (!string.IsNullOrEmpty(key)) hints.Add(key);
            }
            catch (Exception exception) when (IsStorageError(exception)) { }
        }

        public bool TryWriteDismissed(IEnumerable<string> hints) =>
            TryWriteFile(_path + ".hints", string.Join("\n", hints));

        public bool TryWrite(TutorialProgress progress)
        {
            var value = progress switch
            {
                TutorialProgress.InProgress => "pending",
                TutorialProgress.Completed => "complete",
                TutorialProgress.Skipped => "skip",
                _ => throw new ArgumentOutOfRangeException(nameof(progress))
            };
            return TryWriteFile(_path, value);
        }

        private static bool TryWriteFile(string path, string value)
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
