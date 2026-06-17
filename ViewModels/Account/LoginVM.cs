using System.ComponentModel.DataAnnotations;

namespace CodeRoom.ViewModels.Account
{
    public class LoginVM
    {
        [Required]
       
        public string UsernameOrEmail { get; set; } = null!;
        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        public bool IsPersistent { get; set; }

    }
}
