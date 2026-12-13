using System.ComponentModel.DataAnnotations;

namespace Restaurant.Models
{
    public enum ReservationStatus
    {
        Pending = 0,
        Confirmed = 1,
        Completed = 2,
        Cancelled = 3
    }

    public class Reservation
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter your name")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone number")]
        [StringLength(20), Phone]
        public string Phone { get; set; } = string.Empty;

        [StringLength(100), EmailAddress]
        public string? Email { get; set; }

        [Required(ErrorMessage = "How many persons?")]
        [Range(1, 30, ErrorMessage = "Persons must be between 1 and 30")]
        [Display(Name = "Persons")]
        public int Persons { get; set; } = 2;

        [Required(ErrorMessage = "Please choose a date")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime ReservationDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Please choose a time")]
        [DataType(DataType.Time)]
        [Display(Name = "Time")]
        public TimeSpan ReservationTime { get; set; } = new TimeSpan(19, 0, 0);

        [StringLength(500)]
        [Display(Name = "Special Requests")]
        public string? Notes { get; set; }

        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
