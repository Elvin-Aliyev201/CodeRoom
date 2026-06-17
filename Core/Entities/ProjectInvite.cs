using CodeRoom.Core.Enums;

namespace CodeRoom.Core.Entities
{
    public class ProjectInvite
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public Guid Token { get; set; }=new Guid();
        public ProjectRole ProjectRole { get; set; }

        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; } = false;

        public string CreatedByUserId { get; set; } = null!; 
        public AppUser CreatedByUser { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


    }
}
