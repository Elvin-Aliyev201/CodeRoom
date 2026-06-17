using System.Collections.Concurrent;

namespace CodeRoom.Services.Interfaces
{
    public interface IFileSyncService
    {
        bool TryUpdateFileVersion(string fileId, long newVersion);
    }

    public class FileSyncService : IFileSyncService
    {

        private readonly ConcurrentDictionary<string, long> _fileVersions = new();

        public bool TryUpdateFileVersion(string fileId, long newVersion)
        {
            long currentVersion = _fileVersions.GetOrAdd(fileId, 0);


            if (newVersion <= currentVersion)
            {
                return false;
            }


            _fileVersions[fileId] = newVersion;
            return true;
        }
    }
}
