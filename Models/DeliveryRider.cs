using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Models
{
    public enum RiderStatus
    {
        Online = 0,
        Busy = 1,
        Offline = 2
    }

    public enum VehicleType
    {
        Motorcycle = 0,
        Bicycle = 1,
        Car = 2,
        Scooter = 3
    }

    public class DeliveryRider
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone is required")]
        [StringLength(20), Phone]
        public string Phone { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "National ID")]
        public string? NationalId { get; set; }

        [Display(Name = "Vehicle")]
        public VehicleType Vehicle { get; set; } = VehicleType.Motorcycle;

        [StringLength(20)]
        [Display(Name = "Plate Number")]
        public string? PlateNumber { get; set; }

        public RiderStatus Status { get; set; } = RiderStatus.Offline;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [StringLength(300)]
        public string? PhotoUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        [Display(Name = "Photo")]
        public IFormFile? PhotoFile { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
