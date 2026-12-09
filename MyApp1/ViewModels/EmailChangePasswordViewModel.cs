using System.ComponentModel.DataAnnotations;

namespace MyApp1.ViewModels
{
    public class EmailChangePasswordViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress]
        public string Email { get; set; } = null!;
    }
}
