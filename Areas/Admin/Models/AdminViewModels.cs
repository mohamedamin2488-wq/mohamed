using System.ComponentModel.DataAnnotations;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Models
{
    public class PagedResult<T>
    {
        public IReadOnlyList<T> Items { get; init; } = [];
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalCount { get; init; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }

    public class DashboardViewModel
    {
        public int OrdersToday { get; set; }
        public int OrdersYesterday { get; set; }
        public decimal RevenueToday { get; set; }
        public decimal RevenueYesterday { get; set; }
        public decimal RevenueThisMonth { get; set; }
        public int PendingOrders { get; set; }
        public int ReservationsToday { get; set; }
        public int PendingReservations { get; set; }
        public int MenuItemsCount { get; set; }
        public int AvailableItemsCount { get; set; }
        public double AverageRating { get; set; }
        public int ReviewsCount { get; set; }
        public int PendingReviews { get; set; }

        public ChartSeries Revenue7Days { get; set; } = new();
        public ChartSeries Revenue30Days { get; set; } = new();
        public ChartSeries Revenue12Months { get; set; } = new();
        public ChartSeries StatusBreakdown { get; set; } = new();

        public List<TopItem> TopItems { get; set; } = [];
        public List<Order> RecentOrders { get; set; } = [];
        public List<Reservation> UpcomingReservations { get; set; } = [];

        public static double Change(decimal current, decimal previous) =>
            previous == 0 ? (current > 0 ? 100 : 0) : (double)Math.Round((current - previous) / previous * 100, 1);
    }

    public class ChartSeries
    {
        public List<string> Labels { get; set; } = [];
        public List<decimal> Values { get; set; } = [];
    }

    public class TopItem
    {
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required"), EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required"), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class ProfileViewModel
    {
        [Required, StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Current Password")]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password), StringLength(100, MinimumLength = 6)]
        [Display(Name = "New Password")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmPassword { get; set; }
    }
}

namespace Restaurant.Areas.Admin.Models
{
    public class CustomerRow
    {
        public Customer Customer { get; set; } = null!;
        public int OrdersCount { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime? LastOrderAt { get; set; }
    }

    public class RiderCard
    {
        public DeliveryRider Rider { get; set; } = null!;
        public int Delivered { get; set; }
        public int Active { get; set; }
        public int DeliveredToday { get; set; }
        public decimal CollectedToday { get; set; }
    }

    public class PaymentsViewModel
    {
        public PagedResult<Payment> Payments { get; set; } = new();
        public decimal CollectedToday { get; set; }
        public decimal CollectedThisMonth { get; set; }
        public decimal Outstanding { get; set; }
        public int UnpaidOrders { get; set; }
        public decimal RefundedThisMonth { get; set; }
        public Dictionary<PaymentMethod, decimal> ByMethod { get; set; } = new();
        public List<Order> UnpaidList { get; set; } = [];
    }

    public class AnalyticsViewModel
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public decimal Revenue { get; set; }
        public decimal PreviousRevenue { get; set; }
        public int Orders { get; set; }
        public int PreviousOrders { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int NewCustomers { get; set; }
        public int ReturningCustomers { get; set; }
        public double CancellationRate { get; set; }
        public double AvgDeliveryMinutes { get; set; }
        public int Reservations { get; set; }
        public int Guests { get; set; }

        public ChartSeries DailyRevenue { get; set; } = new();
        public ChartSeries DailyOrders { get; set; } = new();
        public ChartSeries ByCategory { get; set; } = new();
        public ChartSeries ByHour { get; set; } = new();
        public ChartSeries ByWeekday { get; set; } = new();
        public ChartSeries ByPayment { get; set; } = new();
        public List<TopItem> TopItems { get; set; } = [];
        public List<CustomerRow> TopCustomers { get; set; } = [];
        public List<RiderCard> RiderPerformance { get; set; } = [];
    }

    public class UserRow
    {
        public ApplicationUser User { get; set; } = null!;
        public string Role { get; set; } = string.Empty;
        public bool IsLocked { get; set; }
    }

    public class UserFormViewModel
    {
        public string? Id { get; set; }

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(100)]
        [System.ComponentModel.DataAnnotations.Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress]
        public string Email { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Phone]
        [System.ComponentModel.DataAnnotations.Display(Name = "Phone")]
        public string? PhoneNumber { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        public string Role { get; set; } = Restaurant.Data.DbSeeder.StaffRole;

        [System.ComponentModel.DataAnnotations.Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [System.ComponentModel.DataAnnotations.DataType(System.ComponentModel.DataAnnotations.DataType.Password)]
        [System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 6)]
        public string? Password { get; set; }
    }
}
