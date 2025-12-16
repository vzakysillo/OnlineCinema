using System.ComponentModel.DataAnnotations;

namespace OnlineCinema.Models
{
    public class ChangePasswordViewModel
    {
        //public int Id { get; set; }
        //public string Email { get; set; }
        //public string CurrentPassword { get; set; }
        //public string NewPassword { get; set; }
        //public string ConfirmPassword { get; set; }

        public string Email { get; set; }
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; }
        [DataType(DataType.Password)]
        public string NewPassword { get; set; }
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }

    }
}
