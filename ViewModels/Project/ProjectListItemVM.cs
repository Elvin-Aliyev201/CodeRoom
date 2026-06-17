using CodeRoom.Core.Enums;

namespace CodeRoom.ViewModels.Project
{
    public class ProjectListItemVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public ProjectRole Role { get; set; } 
    }
}
