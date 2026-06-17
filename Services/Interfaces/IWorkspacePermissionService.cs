namespace CodeRoom.Services.Interfaces
{
    public interface IWorkspacePermissionService
    {
        Task<bool> CanEditAsync(int projectId, string userId);
    }
}
