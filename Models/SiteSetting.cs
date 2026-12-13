using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Models
{
    /// <summary>Single-row table holding the restaurant's public information.</summary>
    public class SiteSetting
    {
        public int Id { get; set; }

        [Required, StringLength(60)]
        [Display(Name = "Restaurant Name")]
        public string RestaurantName { get; set; } = "Feane";

        [StringLength(150)]
        [Display(Name = "Hero Title")]
        public string? HeroTitle { get; set; }

        [StringLength(400)]
        [Display(Name = "Hero Subtitle")]
        public string? HeroSubtitle { get; set; }

        [StringLength(2000)]
        [Display(Name = "About Text")]
        public string? AboutText { get; set; }

        [StringLength(30)]
        public string? Phone { get; set; }

        [StringLength(100), EmailAddress]
        public string? Email { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [StringLength(100)]
        [Display(Name = "Opening Days")]
        public string? OpeningDays { get; set; }

        [StringLength(100)]
        [Display(Name = "Opening Hours")]
        public string? OpeningHours { get; set; }

        [Range(0, 1000)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Delivery Fee")]
        public decimal DeliveryFee { get; set; }

        [Range(0, 100000)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Free delivery above")]
        public decimal FreeDeliveryThreshold { get; set; }

        [StringLength(5)]
        [Display(Name = "Currency Symbol")]
        public string CurrencySymbol { get; set; } = "$";

        [StringLength(500)]
        [Display(Name = "Google Maps Embed URL")]
        public string? MapEmbedUrl { get; set; }

        [StringLength(200), Url] public string? FacebookUrl { get; set; }
        [StringLength(200), Url] public string? TwitterUrl { get; set; }
        [StringLength(200), Url] public string? InstagramUrl { get; set; }
        [StringLength(200), Url] public string? LinkedinUrl { get; set; }

        public string Money(decimal value) => $"{CurrencySymbol}{value:N2}";
    }
}
