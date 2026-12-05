using MyApp1.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyApp1.ViewModels
{
    public class CreateViewModel
    {
        public string? Name { get; set; }

        public double Price { get; set; }

        [ForeignKey("CategoryId")]
        [Range(1, int.MaxValue, ErrorMessage = "Select a category!")]
        public int CategoryId { get; set; }

        [Required]
        public IFormFile? Image { get; set; }
    }
}
