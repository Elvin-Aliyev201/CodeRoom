using CodeRoom.Core.Enums;

namespace CodeRoom.Core.Entities
{
    public class ActivityLog
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public string UserId { get; set; } = string.Empty;

        public ActivityActionType ActionType { get; set; }

       
        public string? Metadata { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

      
        public Project? Project { get; set; }
        public AppUser? User { get; set; }
    }
}
