using CodeRoom.Core.Enums;

namespace CodeRoom.Services.Interfaces
{
    public interface IMemberService
    {
        Task<(bool Success, string Message)> AddMemberAsync(int projectId, string targetUserQuery);
        Task<(bool Success, string Message)> ChangeRoleAsync(int projectId, int memberId, ProjectRole newRole);
        Task<(bool Success, string Message)> RemoveMemberAsync(int projectId, int memberId, string currentUserId);
    }
}
