namespace CodeRoom.Core.Entities
{
    public class FileEntry
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public Project Project { get; set; } = null!;

        public string Name { get; set; } = null!; 
        public string Content { get; set; } = string.Empty; 
        public string Language { get; set; } = "text";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
