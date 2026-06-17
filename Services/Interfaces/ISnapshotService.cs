using CodeRoom.ViewModels.Snapshot;

namespace CodeRoom.Services.Interfaces
{
    public interface ISnapshotService
    {
        Task<int> CreateSnapshotAsync(int projectId, string userId, string snapshotName = "Auto Snapshot");
        Task<List<SnapshotListVM>> GetSnapshotsAsync(int projectId);

        Task RevertSnapshotAsync(int projectId, int snapshotId);

    }
}
