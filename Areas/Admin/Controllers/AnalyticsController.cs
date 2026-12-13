using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Data;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class AnalyticsController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public AnalyticsController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(DateTime? from, DateTime? to, string? range)
        {
            var today = DateTime.Today;
            (from, to) = range switch
            {
                "today" => (today, today),
                "7d" => (today.AddDays(-6), today),
                "90d" => (today.AddDays(-89), today),
                "month" => (new DateTime(today.Year, today.Month, 1), today),
                "year" => (new DateTime(today.Year, 1, 1), today),
                _ => (from?.Date ?? today.AddDays(-29), to?.Date ?? today)
            };
            if (from > to) (from, to) = (to, from);

            var start = from.Value;
            var end = to.Value.AddDays(1);
            var days = (end - start).Days;
            var prevStart = start.AddDays(-days);

            var startUtc = start.ToUniversalTime();
            var endUtc = end.ToUniversalTime();
            var prevStartUtc = prevStart.ToUniversalTime();

            // Pull the period (plus the previous one for comparison) once and aggregate in memory.
            var orders = await _db.Orders.AsNoTracking()
                .Where(o => o.CreatedAt >= prevStartUtc && o.CreatedAt < endUtc)
                .Select(o => new { o.Id, o.CreatedAt, o.Total, o.Status, o.PaymentMethod, o.CustomerId, o.RiderId, o.DeliveredAt })
                .ToListAsync();

            var current = orders.Where(o => o.CreatedAt >= startUtc).ToList();
            var previous = orders.Where(o => o.CreatedAt < startUtc).ToList();
            var valid = current.Where(o => o.Status != OrderStatus.Cancelled).ToList();

            var vm = new AnalyticsViewModel
            {
                From = start,
                To = to.Value,
                Revenue = valid.Sum(o => o.Total),
                PreviousRevenue = previous.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Total),
                Orders = current.Count,
                PreviousOrders = previous.Count,
                AverageOrderValue = valid.Count == 0 ? 0 : Math.Round(valid.Average(o => o.Total), 2),
                CancellationRate = current.Count == 0 ? 0 : Math.Round(current.Count(o => o.Status == OrderStatus.Cancelled) * 100.0 / current.Count, 1),
                AvgDeliveryMinutes = Math.Round(current.Where(o => o.DeliveredAt.HasValue)
                    .Select(o => (o.DeliveredAt!.Value - o.CreatedAt).TotalMinutes).DefaultIfEmpty(0).Average(), 0),
                NewCustomers = await _db.Customers.CountAsync(c => c.CreatedAt >= startUtc && c.CreatedAt < endUtc),
            };

            var customerIds = valid.Where(o => o.CustomerId.HasValue).Select(o => o.CustomerId!.Value).Distinct().ToList();
            vm.ReturningCustomers = await _db.Customers.CountAsync(c => customerIds.Contains(c.Id) && c.CreatedAt < startUtc);

            var reservations = await _db.Reservations.AsNoTracking()
                .Where(r => r.ReservationDate >= start && r.ReservationDate < end && r.Status != ReservationStatus.Cancelled)
                .Select(r => r.Persons).ToListAsync();
            vm.Reservations = reservations.Count;
            vm.Guests = reservations.Sum();

            // Daily (or monthly when the range is long)
            var monthly = days > 92;
            var local = valid.Select(o => (Date: o.CreatedAt.ToLocalTime(), o.Total)).ToList();
            var allLocal = current.Select(o => o.CreatedAt.ToLocalTime()).ToList();
            if (monthly)
            {
                for (var m = new DateTime(start.Year, start.Month, 1); m < end; m = m.AddMonths(1))
                {
                    vm.DailyRevenue.Labels.Add(L.Date(m, "MMM yy"));
                    vm.DailyRevenue.Values.Add(local.Where(x => x.Date.Year == m.Year && x.Date.Month == m.Month).Sum(x => x.Total));
                    vm.DailyOrders.Values.Add(allLocal.Count(d => d.Year == m.Year && d.Month == m.Month));
                }
            }
            else
            {
                for (var d = start; d < end; d = d.AddDays(1))
                {
                    vm.DailyRevenue.Labels.Add(L.Date(d, "dd MMM"));
                    vm.DailyRevenue.Values.Add(local.Where(x => x.Date.Date == d).Sum(x => x.Total));
                    vm.DailyOrders.Values.Add(allLocal.Count(x => x.Date == d));
                }
            }
            vm.DailyOrders.Labels = vm.DailyRevenue.Labels;

            for (var h = 0; h < 24; h++)
            {
                vm.ByHour.Labels.Add($"{h:00}:00");
                vm.ByHour.Values.Add(allLocal.Count(d => d.Hour == h));
            }
            foreach (var day in new[] { DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                vm.ByWeekday.Labels.Add(L.Date(start.AddDays(((int)day - (int)start.DayOfWeek + 7) % 7), "dddd"));
                vm.ByWeekday.Values.Add(local.Where(x => x.Date.DayOfWeek == day).Sum(x => x.Total));
            }
            foreach (var g in valid.GroupBy(o => o.PaymentMethod))
            {
                vm.ByPayment.Labels.Add(L.Enum(g.Key));
                vm.ByPayment.Values.Add(g.Sum(o => o.Total));
            }

            var validIds = valid.Select(o => o.Id).ToList();
            var lines = await _db.OrderItems.AsNoTracking()
                .Where(i => validIds.Contains(i.OrderId))
                .Select(i => new { i.ItemName, i.Quantity, i.UnitPrice, Category = i.MenuItem != null ? i.MenuItem.Category!.Name : null, Image = i.MenuItem != null ? i.MenuItem.ImageUrl : null })
                .ToListAsync();

            foreach (var g in lines.GroupBy(l => l.Category ?? "Other").OrderByDescending(g => g.Sum(x => x.Quantity * x.UnitPrice)))
            {
                vm.ByCategory.Labels.Add(g.Key);
                vm.ByCategory.Values.Add(g.Sum(x => x.Quantity * x.UnitPrice));
            }
            vm.TopItems = lines.GroupBy(l => l.ItemName)
                .Select(g => new TopItem { Name = g.Key, ImageUrl = g.First().Image, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Quantity * x.UnitPrice) })
                .OrderByDescending(t => t.Revenue).Take(8).ToList();

            var topCustomerStats = valid.Where(o => o.CustomerId.HasValue).GroupBy(o => o.CustomerId!.Value)
                .Select(g => new { Id = g.Key, Count = g.Count(), Spent = g.Sum(o => o.Total), Last = g.Max(o => o.CreatedAt) })
                .OrderByDescending(x => x.Spent).Take(5).ToList();
            var topIds = topCustomerStats.Select(x => x.Id).ToList();
            var customers = await _db.Customers.AsNoTracking().Where(c => topIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
            vm.TopCustomers = topCustomerStats.Where(x => customers.ContainsKey(x.Id))
                .Select(x => new CustomerRow { Customer = customers[x.Id], OrdersCount = x.Count, TotalSpent = x.Spent, LastOrderAt = x.Last }).ToList();

            var riderStats = current.Where(o => o.RiderId.HasValue && o.Status == OrderStatus.Delivered).GroupBy(o => o.RiderId!.Value)
                .Select(g => new { Id = g.Key, Count = g.Count(), Total = g.Sum(o => o.Total) }).ToList();
            var riderIds = riderStats.Select(r => r.Id).ToList();
            var riders = await _db.DeliveryRiders.AsNoTracking().Where(r => riderIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id);
            vm.RiderPerformance = riderStats.Where(r => riders.ContainsKey(r.Id))
                .Select(r => new RiderCard { Rider = riders[r.Id], Delivered = r.Count, CollectedToday = r.Total })
                .OrderByDescending(r => r.Delivered).ToList();

            ViewBag.Range = range;
            return View(vm);
        }
    }
}
