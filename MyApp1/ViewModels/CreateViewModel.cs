using MyApp1.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyApp1.ViewModels
{
    public class CreateViewModel
    {
        public int? Id { set; get; }
        [Required(ErrorMessage = "Name is required!")]
        public string? Name { get; set; }

        [Required(ErrorMessage = "Price is required!")]
        public double? Price { get; set; }

        [ForeignKey("CategoryId")]
        [Required(ErrorMessage = "Select a category!")]
        [Range(1, int.MaxValue, ErrorMessage = "Select a category!")]
        public int? CategoryId { get; set; }

        public IFormFile? Image { get; set; }
    }
}
