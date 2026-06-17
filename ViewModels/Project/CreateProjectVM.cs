using System.ComponentModel.DataAnnotations;

namespace CodeRoom.ViewModels.Project
{
    public class CreateProjectVM
    {
        [Required]
        [StringLength(60, MinimumLength = 2)]
        public string Name { get; set; } = null!;

        [StringLength(500)]
        public string? Description { get; set; }
    }
}
