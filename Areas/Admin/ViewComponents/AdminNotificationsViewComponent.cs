using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.ViewComponents
{
    public class AdminNotificationItem
    {
        public string Icon { get; set; } = "bi-bell";
        public string CssClass { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime Date { get; set; }
        public string Url { get; set; } = "#";
    }

    public class AdminNotificationsViewModel
    {
        public int PendingOrders { get; set; }
        public int PendingReservations { get; set; }
        public int PendingReviews { get; set; }
        public int Total => PendingOrders + PendingReservations + PendingReviews;
        public List<AdminNotificationItem> Items { get; set; } = [];
    }

    /// <summary>Top-bar bell: pending orders, reservations and reviews that need the admin's attention.</summary>
    public class AdminNotificationsViewComponent : ViewComponent
    {
        private readonly DataDbContext _db;
        private readonly IAdminText L;

        public AdminNotificationsViewComponent(DataDbContext db, IAdminText text)
        {
            _db = db;
            L = text;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var vm = new AdminNotificationsViewModel
            {
                PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                PendingReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending),
                PendingReviews = await _db.Testimonials.CountAsync(t => !t.IsApproved)
            };

            var orders = await _db.Orders.AsNoTracking().Where(o => o.Status == OrderStatus.Pending)
                .OrderByDescending(o => o.CreatedAt).Take(5)
                .Select(o => new { o.Id, o.OrderNumber, o.CustomerName, o.CreatedAt }).ToListAsync();
            vm.Items.AddRange(orders.Select(o => new AdminNotificationItem
            {
                Icon = "bi-receipt", CssClass = "media-primary",
                Title = L["New order {0} from {1}", o.OrderNumber, o.CustomerName],
                Date = o.CreatedAt,
                Url = Url.Action("Details", "Orders", new { area = "Admin", id = o.Id }) ?? "#"
            }));

            var reservations = await _db.Reservations.AsNoTracking().Where(r => r.Status == ReservationStatus.Pending)
                .OrderByDescending(r => r.CreatedAt).Take(5)
                .Select(r => new { r.Name, r.Persons, r.CreatedAt }).ToListAsync();
            vm.Items.AddRange(reservations.Select(r => new AdminNotificationItem
            {
                Icon = "bi-calendar-check", CssClass = "media-info",
                Title = L["Table request: {0} ({1} persons)", r.Name, r.Persons],
                Date = r.CreatedAt,
                Url = Url.Action("Index", "Reservations", new { area = "Admin", status = "Pending", when = "all" }) ?? "#"
            }));

            var reviews = await _db.Testimonials.AsNoTracking().Where(t => !t.IsApproved)
                .OrderByDescending(t => t.CreatedAt).Take(5)
                .Select(t => new { t.CustomerName, t.CreatedAt }).ToListAsync();
            vm.Items.AddRange(reviews.Select(t => new AdminNotificationItem
            {
                Icon = "bi-chat-left-dots", CssClass = "media-success",
                Title = L["New review from {0} awaiting approval", t.CustomerName],
                Date = t.CreatedAt,
                Url = Url.Action("Index", "Testimonials", new { area = "Admin", filter = "pending" }) ?? "#"
            }));

            vm.Items = vm.Items.OrderByDescending(i => i.Date).Take(8).ToList();
            return View(vm);
        }
    }
}
