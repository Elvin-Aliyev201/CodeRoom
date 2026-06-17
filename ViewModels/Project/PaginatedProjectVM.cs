using CodeRoom.Core.Entities;

namespace CodeRoom.ViewModels.Project
{
    public class PaginatedProjectVM
    {
        public List<ProjectListItemVM> Projects { get; set; } = new List<ProjectListItemVM>();

        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }

      
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}
