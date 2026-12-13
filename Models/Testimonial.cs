using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Models
{
    public class Testimonial
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter your name")]
        [StringLength(80)]
        [Display(Name = "Name")]
        public string CustomerName { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "Title / City")]
        public string? Title { get; set; }

        [Required(ErrorMessage = "Please write your review")]
        [StringLength(600, MinimumLength = 10, ErrorMessage = "Review must be 10 – 600 characters")]
        public string Message { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [StringLength(300)]
        public string? ImageUrl { get; set; }

        [Display(Name = "Approved")]
        public bool IsApproved { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        [Display(Name = "Upload Photo")]
        public IFormFile? ImageFile { get; set; }
    }
}
