using System.ComponentModel.DataAnnotations;

namespace Restaurant.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Category name is required")]
        [StringLength(60)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        [Display(Name = "Display Order")]
        [Range(0, 1000)]
        public int DisplayOrder { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();

        /// <summary>CSS-safe slug used by the menu filter (e.g. "Hot Drinks" => "hot-drinks").</summary>
        public string Slug => string.Concat(Name.Trim().ToLowerInvariant()
            .Select(c => char.IsLetterOrDigit(c) ? c : '-'));
    }
}
