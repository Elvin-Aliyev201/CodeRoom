using System.ComponentModel.DataAnnotations;

namespace CodeRoom.Core.Entities
{
    public class Message
    {
        public int Id { get; set; } 

        public int ProjectId { get; set; }

        public string? SenderUserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(2000)]
        public string Text { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

      
        public Project? Project { get; set; }
        public AppUser? SenderUser { get; set; } 
    }
}
