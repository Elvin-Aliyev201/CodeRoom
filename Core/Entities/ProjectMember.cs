using CodeRoom.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace CodeRoom.Core.Entities
{
    public class ProjectMember
    {
        public int Id { get; set; }
        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;
        [Required]
        public string UserId { get; set; } = null!;
        public AppUser User { get; set; } = null!;

        public ProjectRole Role { get; set; } = ProjectRole.Viewer;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
