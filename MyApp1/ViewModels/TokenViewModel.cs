using System.ComponentModel.DataAnnotations;

namespace MyApp1.ViewModels
{
    public class TokenViewModel
    {
        [Required(ErrorMessage = "Token required!")]
        public string? Token { get; set; }

        public string? TokenType { get; set; }
    }
}
