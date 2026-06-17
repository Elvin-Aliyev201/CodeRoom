using CodeRoom.Core.Entities;

namespace CodeRoom.ViewModels.Project
{
    public class ProjectDashboardVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public int  FileCount { get; set; }
        public bool IsOwner { get; set; }
        public int Membercount { get; set; }
    }
}
