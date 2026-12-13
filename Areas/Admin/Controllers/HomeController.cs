using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    public class HomeController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public HomeController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var todayLocal = DateTime.Today;
            var todayUtc = todayLocal.ToUniversalTime();
            var yesterdayUtc = todayLocal.AddDays(-1).ToUniversalTime();
            var monthStartUtc = new DateTime(todayLocal.Year, todayLocal.Month, 1).ToUniversalTime();
            var yearAgoUtc = new DateTime(todayLocal.Year, todayLocal.Month, 1).AddMonths(-11).ToUniversalTime();

            // Lightweight projection of the last 12 months of (non-cancelled) sales, aggregated in memory
            // so that grouping respects the server's local time zone.
            var sales = await _db.Orders.AsNoTracking()
                .Where(o => o.CreatedAt >= yearAgoUtc && o.Status != OrderStatus.Cancelled)
                .Select(o => new { o.CreatedAt, o.Total })
                .ToListAsync();
            var localSales = sales.Select(s => (Date: s.CreatedAt.ToLocalTime(), s.Total)).ToList();

            var vm = new DashboardViewModel
            {
                OrdersToday = await _db.Orders.CountAsync(o => o.CreatedAt >= todayUtc),
                OrdersYesterday = await _db.Orders.CountAsync(o => o.CreatedAt >= yesterdayUtc && o.CreatedAt < todayUtc),
                RevenueToday = localSales.Where(s => s.Date >= todayLocal).Sum(s => s.Total),
                RevenueYesterday = localSales.Where(s => s.Date >= todayLocal.AddDays(-1) && s.Date < todayLocal).Sum(s => s.Total),
                RevenueThisMonth = localSales.Where(s => s.Date >= monthStartUtc.ToLocalTime()).Sum(s => s.Total),
                PendingOrders = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
                ReservationsToday = await _db.Reservations.CountAsync(r => r.ReservationDate == todayLocal && r.Status != ReservationStatus.Cancelled),
                PendingReservations = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending),
                MenuItemsCount = await _db.MenuItems.CountAsync(),
                AvailableItemsCount = await _db.MenuItems.CountAsync(m => m.IsAvailable),
                ReviewsCount = await _db.Testimonials.CountAsync(t => t.IsApproved),
                PendingReviews = await _db.Testimonials.CountAsync(t => !t.IsApproved),
                AverageRating = await _db.Testimonials.Where(t => t.IsApproved).Select(t => (double?)t.Rating).AverageAsync() ?? 0,
            };

            vm.Revenue7Days = DailySeries(localSales, todayLocal, 7, "ddd");
            vm.Revenue30Days = DailySeries(localSales, todayLocal, 30, "dd MMM");
            vm.Revenue12Months = new ChartSeries();
            for (var i = 11; i >= 0; i--)
            {
                var month = new DateTime(todayLocal.Year, todayLocal.Month, 1).AddMonths(-i);
                vm.Revenue12Months.Labels.Add(L.Date(month, "MMM yy"));
                vm.Revenue12Months.Values.Add(localSales
                    .Where(s => s.Date.Year == month.Year && s.Date.Month == month.Month).Sum(s => s.Total));
            }

            var statusCounts = await _db.Orders.AsNoTracking()
                .Where(o => o.CreatedAt >= monthStartUtc.AddMonths(-1))
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();
            foreach (var status in Enum.GetValues<OrderStatus>())
            {
                vm.StatusBreakdown.Labels.Add(status.ToString());
                vm.StatusBreakdown.Values.Add(statusCounts.FirstOrDefault(s => s.Status == status)?.Count ?? 0);
            }

            vm.TopItems = await _db.OrderItems.AsNoTracking()
                .Where(i => i.Order!.Status != OrderStatus.Cancelled)
                .GroupBy(i => new { i.ItemName, i.MenuItemId })
                .Select(g => new TopItem
                {
                    Name = g.Key.ItemName,
                    Quantity = g.Sum(x => x.Quantity),
                    Revenue = g.Sum(x => x.UnitPrice * x.Quantity)
                })
                .OrderByDescending(t => t.Quantity).Take(5).ToListAsync();

            var names = vm.TopItems.Select(t => t.Name).ToList();
            var images = await _db.MenuItems.AsNoTracking().Where(m => names.Contains(m.Name))
                .Select(m => new { m.Name, m.ImageUrl }).ToListAsync();
            foreach (var t in vm.TopItems) t.ImageUrl = images.FirstOrDefault(i => i.Name == t.Name)?.ImageUrl;

            vm.RecentOrders = await _db.Orders.AsNoTracking()
                .OrderByDescending(o => o.CreatedAt).Take(7).ToListAsync();

            vm.UpcomingReservations = await _db.Reservations.AsNoTracking()
                .Where(r => r.ReservationDate >= todayLocal && r.Status != ReservationStatus.Cancelled && r.Status != ReservationStatus.Completed)
                .OrderBy(r => r.ReservationDate).ThenBy(r => r.ReservationTime).Take(5).ToListAsync();

            return View(vm);
        }

        private ChartSeries DailySeries(List<(DateTime Date, decimal Total)> sales, DateTime today, int days, string format)
        {
            var series = new ChartSeries();
            for (var i = days - 1; i >= 0; i--)
            {
                var day = today.AddDays(-i);
                series.Labels.Add(L.Date(day, format));
                series.Values.Add(sales.Where(s => s.Date.Date == day).Sum(s => s.Total));
            }
            return series;
        }
    }
}
