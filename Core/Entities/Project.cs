using System.ComponentModel.DataAnnotations;

namespace CodeRoom.Core.Entities
{
    public class Project
    {

        public int Id { get; set; }
        [Required]
        [StringLength(60, MinimumLength = 2)]
        public string Name { get; set; } = null!;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public string OwnerUserId { get; set; } = null!;

        public AppUser OwnerUser { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
        public bool IsArchived { get; set; } = false;
        public ICollection<ProjectInvite> Invites { get; set; } = new List<ProjectInvite>();

        public ICollection<FileEntry> Files { get; set; } = new List<FileEntry>();
       
        public ICollection<Message> Messages { get; set; } = new List<Message>();

        public ICollection<Room> Rooms { get; set; } = new List<Room>();

    }
}
