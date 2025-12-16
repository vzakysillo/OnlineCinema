using System.ComponentModel.DataAnnotations;

namespace OnlineCinema.Models
{
    public class ResetPasswordConfirmationViewModel
    {
        public string Email { get; set; }
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }
        [Required]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "The password and confirmation")]
        public string ConfirmPassword { get; set; }

        public string Token { get; set; }
    }
}
