using CodeRoom.Core.Enums;

namespace CodeRoom.Services.Interfaces
{
    public interface IActivityLogger
    {
        Task LogAsync(int projectId, string userId, ActivityActionType actionType, string? metadata = null);
    }
}
