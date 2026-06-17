using CodeRoom.Core.Entities;
using CodeRoom.Core.Enums;
using CodeRoom.Data.Context;
using CodeRoom.Services.Interfaces;

namespace CodeRoom.Services.Implementations
{
    public class ActivityLogger : IActivityLogger
    {
        private readonly AppDbContext _context;

        public ActivityLogger(AppDbContext context)
        {
            _context = context;
        }
        public async Task LogAsync(int projectId, string userId, ActivityActionType actionType, string? metadata = null)
        {
            var log = new ActivityLog
            {
                ProjectId = projectId,
                UserId = userId,
                ActionType = actionType,
                Metadata = metadata,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.ActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}
