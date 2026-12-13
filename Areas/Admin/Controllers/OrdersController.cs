using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    public class OrdersController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public OrdersController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, OrderStatus? status, PaymentStatus? payment, int? riderId,
                                               DateTime? from, DateTime? to, int page = 1)
        {
            var query = Filter(search, status, payment, riderId, from, to);

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var orders = await query.OrderByDescending(o => o.CreatedAt)
                .Skip((page - 1) * PageSize).Take(PageSize)
                .Include(o => o.Items).Include(o => o.Rider).ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Payment = payment;
            ViewBag.RiderId = riderId;
            ViewBag.From = from?.ToString("yyyy-MM-dd");
            ViewBag.To = to?.ToString("yyyy-MM-dd");
            ViewBag.StatusCounts = await _db.Orders.GroupBy(o => o.Status)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
            ViewBag.Riders = await _db.DeliveryRiders.AsNoTracking().OrderBy(r => r.FullName).ToListAsync();

            return View(new PagedResult<Order> { Items = orders, Page = page, PageSize = PageSize, TotalCount = total });
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _db.Orders.AsNoTracking()
                .Include(o => o.Items).Include(o => o.Rider).Include(o => o.Customer)
                .Include(o => o.Payments.OrderByDescending(p => p.PaidAt))
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound();

            ViewBag.Riders = await _db.DeliveryRiders.AsNoTracking()
                .Where(r => r.IsActive).OrderBy(r => r.Status).ThenBy(r => r.FullName).ToListAsync();
            return View(order);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? returnUrl = null)
        {
            var order = await _db.Orders.Include(o => o.Payments).Include(o => o.Rider)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound();

            if (status == OrderStatus.Delivering && order.RiderId is null)
            {
                Error(L["Assign a delivery rider before marking the order as Delivering."]);
                return RedirectToAction(nameof(Details), new { id });
            }

            var riderOrders = order.RiderId is null
                ? null
                : await _db.Orders.Where(o => o.RiderId == order.RiderId && o.Status == OrderStatus.Delivering).ToListAsync();

            OrderWorkflow.ChangeStatus(order, status, User.Identity?.Name, riderOrders);
            await _db.SaveChangesAsync();

            Success(L["Order {0} marked as {1}.", order.OrderNumber, L.Enum(status)]);
            return RedirectBack(returnUrl, nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> AssignRider(int id, int? riderId, bool startDelivery = false)
        {
            var order = await _db.Orders.Include(o => o.Payments).Include(o => o.Rider)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order is null) return NotFound();

            if (riderId is null)
            {
                order.RiderId = null;
                order.Rider = null;
                await _db.SaveChangesAsync();
                Success(L["Rider removed from order {0}.", order.OrderNumber]);
                return RedirectToAction(nameof(Details), new { id });
            }

            var rider = await _db.DeliveryRiders.FirstOrDefaultAsync(r => r.Id == riderId && r.IsActive);
            if (rider is null)
            {
                Error(L["Rider not found or inactive."]);
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Rider = rider;
            order.UpdatedAt = DateTime.UtcNow;
            if (startDelivery && order.Status is not (OrderStatus.Delivered or OrderStatus.Cancelled))
                OrderWorkflow.ChangeStatus(order, OrderStatus.Delivering, User.Identity?.Name);

            await _db.SaveChangesAsync();
            Success(L["{0} assigned to order {1}.", rider.FullName, order.OrderNumber]);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order is null) return NotFound();
            _db.Orders.Remove(order);
            await _db.SaveChangesAsync();
            Success(L["Order {0} deleted.", order.OrderNumber]);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Exports the filtered orders as a CSV file (opens in Excel).</summary>
        public async Task<IActionResult> Export(string? search, OrderStatus? status, PaymentStatus? payment, int? riderId, DateTime? from, DateTime? to)
        {
            var orders = await Filter(search, status, payment, riderId, from, to)
                .OrderByDescending(o => o.CreatedAt).Include(o => o.Items).Include(o => o.Rider).ToListAsync();

            static string Esc(string? v) => $"\"{(v ?? string.Empty).Replace("\"", "\"\"")}\"";

            var sb = new StringBuilder();
            sb.AppendLine("Order #,Date,Customer,Phone,Email,Address,Items,Subtotal,Delivery,Total,Payment Method,Payment Status,Status,Rider");
            foreach (var o in orders)
            {
                var items = string.Join(" | ", o.Items.Select(i => $"{i.Quantity}x {i.ItemName}"));
                sb.AppendLine(string.Join(",",
                    Esc(o.OrderNumber), Esc(o.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm")),
                    Esc(o.CustomerName), Esc(o.Phone), Esc(o.Email), Esc(o.Address), Esc(items),
                    o.Subtotal.ToString("0.00"), o.DeliveryFee.ToString("0.00"), o.Total.ToString("0.00"),
                    Esc(o.PaymentMethod.ToString()), Esc(o.PaymentStatus.ToString()), Esc(o.Status.ToString()), Esc(o.Rider?.FullName)));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv", $"orders-{DateTime.Now:yyyyMMdd-HHmm}.csv");
        }

        private IQueryable<Order> Filter(string? search, OrderStatus? status, PaymentStatus? payment, int? riderId, DateTime? from, DateTime? to)
        {
            var query = _db.Orders.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(o => o.OrderNumber.Contains(s) || o.CustomerName.Contains(s) || o.Phone.Contains(s));
            }
            if (status.HasValue) query = query.Where(o => o.Status == status);
            if (payment.HasValue) query = query.Where(o => o.PaymentStatus == payment);
            if (riderId.HasValue) query = query.Where(o => o.RiderId == riderId);
            if (from.HasValue)
            {
                var f = from.Value.Date.ToUniversalTime();
                query = query.Where(o => o.CreatedAt >= f);
            }
            if (to.HasValue)
            {
                var t = to.Value.Date.AddDays(1).ToUniversalTime();
                query = query.Where(o => o.CreatedAt < t);
            }
            return query;
        }
    }
}
