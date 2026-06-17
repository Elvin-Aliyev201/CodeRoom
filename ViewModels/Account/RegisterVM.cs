using System.ComponentModel.DataAnnotations;

namespace CodeRoom.ViewModels.Account
{
    public class RegisterVM
    {
        [Required]
        [MaxLength(50)]
        [MinLength(2)]
        [RegularExpression(
         @"^[A-Za-z]+(?:\s[A-Za-z]+)*$",
        ErrorMessage = "Name can contain only letters and spaces"
        )]
        public string Name { get; set; } = null!;
        [Required]
        [MaxLength(50)]
        [MinLength(2)]
        [RegularExpression(
        @"^[A-Za-z]+(?:\s[A-Za-z]+)*$",
        ErrorMessage = "Surname can contain only letters and spaces"
        )]
        public string Surname { get; set; } = null!;

        [Required]
        [MaxLength(30)]
        [MinLength(3)]
        [RegularExpression(@"^[a-zA-Z0-9._-]+$",
        ErrorMessage = "Username can contain only letters, numbers, '.', '_' and '-'")]
        public string Username { get; set; } = null!;


        [Required]
        [MaxLength(100)]
        [EmailAddress]
        [RegularExpression(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        ErrorMessage = "Invalid email format"
        )]
        public string Email { get; set; } = null!;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        [Required, Compare(nameof(Password))]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = null!;
    }
}
