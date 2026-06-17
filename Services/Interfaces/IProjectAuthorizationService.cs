using CodeRoom.Core.Enums;

namespace CodeRoom.Services.Interfaces
{
    public interface IProjectAuthorizationService
    {
        Task<bool> IsMemberAsync(int projectId, string userId);

        Task<ProjectRole?> GetRoleAsync(int projectId, string userId);

        Task<bool> RequireRoleAsync(int projectId, string userId, ProjectRole minRole);

        Task<bool> OwnerOnlyAsync(int projectId, string userId);
    }
}
