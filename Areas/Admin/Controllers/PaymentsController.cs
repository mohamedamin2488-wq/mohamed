using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    public class PaymentsController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public PaymentsController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, PaymentMethod? method, TransactionStatus? status,
                                               DateTime? from, DateTime? to, int page = 1)
        {
            var todayUtc = DateTime.Today.ToUniversalTime();
            var monthUtc = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToUniversalTime();

            var query = _db.Payments.AsNoTracking().Include(p => p.Order).AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(p => p.Order!.OrderNumber.Contains(s) || p.Order.CustomerName.Contains(s) || (p.Reference != null && p.Reference.Contains(s)));
            }
            if (method.HasValue) query = query.Where(p => p.Method == method);
            if (status.HasValue) query = query.Where(p => p.Status == status);
            if (from.HasValue) { var f = from.Value.Date.ToUniversalTime(); query = query.Where(p => p.PaidAt >= f); }
            if (to.HasValue) { var t = to.Value.Date.AddDays(1).ToUniversalTime(); query = query.Where(p => p.PaidAt < t); }

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var items = await query.OrderByDescending(p => p.PaidAt).Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            var completed = _db.Payments.Where(p => p.Status == TransactionStatus.Completed);
            var unpaid = _db.Orders.Where(o => o.PaymentStatus == PaymentStatus.Unpaid && o.Status != OrderStatus.Cancelled);

            var vm = new PaymentsViewModel
            {
                Payments = new PagedResult<Payment> { Items = items, Page = page, PageSize = PageSize, TotalCount = total },
                CollectedToday = await completed.Where(p => p.PaidAt >= todayUtc).SumAsync(p => (decimal?)p.Amount) ?? 0,
                CollectedThisMonth = await completed.Where(p => p.PaidAt >= monthUtc).SumAsync(p => (decimal?)p.Amount) ?? 0,
                RefundedThisMonth = await _db.Payments.Where(p => p.Status == TransactionStatus.Refunded && p.RefundedAt >= monthUtc).SumAsync(p => (decimal?)p.Amount) ?? 0,
                UnpaidOrders = await unpaid.CountAsync(),
                Outstanding = (await unpaid.SumAsync(o => (decimal?)o.Total) ?? 0)
                              - (await _db.Payments.Where(p => p.Status == TransactionStatus.Completed && p.Order!.PaymentStatus == PaymentStatus.Unpaid && p.Order.Status != OrderStatus.Cancelled)
                                  .SumAsync(p => (decimal?)p.Amount) ?? 0),
                ByMethod = await completed.Where(p => p.PaidAt >= monthUtc).GroupBy(p => p.Method)
                    .Select(g => new { g.Key, Sum = g.Sum(x => x.Amount) }).ToDictionaryAsync(x => x.Key, x => x.Sum),
                UnpaidList = await unpaid.AsNoTracking().OrderBy(o => o.CreatedAt).Take(6).ToListAsync()
            };

            ViewBag.Search = search;
            ViewBag.Method = method;
            ViewBag.Status = status;
            ViewBag.From = from?.ToString("yyyy-MM-dd");
            ViewBag.To = to?.ToString("yyyy-MM-dd");
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Record(int orderId, decimal amount, PaymentMethod method, string? reference, string? notes, string? returnUrl = null)
        {
            var order = await _db.Orders.Include(o => o.Payments).FirstOrDefaultAsync(o => o.Id == orderId);
            if (order is null) return NotFound();

            var due = OrderWorkflow.AmountDue(order);
            if (amount <= 0 || amount > due)
            {
                Error(L["Amount must be between 0.01 and the amount due ({0:0.00}).", due]);
                return RedirectBack(returnUrl, "Details", new { controller = "Orders", id = orderId });
            }

            order.Payments.Add(new Payment
            {
                Amount = amount,
                Method = method,
                Reference = reference?.Trim(),
                Notes = notes?.Trim(),
                RecordedBy = User.Identity?.Name,
                PaidAt = DateTime.UtcNow
            });
            OrderWorkflow.RecalculatePaymentStatus(order);
            order.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            Success(L["Payment of {0:0.00} recorded for order {1}.", amount, order.OrderNumber]);
            return RedirectBack(returnUrl, "Details", new { controller = "Orders", id = orderId });
        }

        [HttpPost]
        public async Task<IActionResult> MarkPaid(int orderId, string? returnUrl = null)
        {
            var order = await _db.Orders.Include(o => o.Payments).FirstOrDefaultAsync(o => o.Id == orderId);
            if (order is null) return NotFound();
            var due = OrderWorkflow.AmountDue(order);
            if (due > 0)
            {
                order.Payments.Add(new Payment { Amount = due, Method = order.PaymentMethod, RecordedBy = User.Identity?.Name, PaidAt = DateTime.UtcNow });
                OrderWorkflow.RecalculatePaymentStatus(order);
                await _db.SaveChangesAsync();
            }
            Success(L["Order {0} marked as paid.", order.OrderNumber]);
            return RedirectBack(returnUrl, nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Refund(int id, string? returnUrl = null)
        {
            var payment = await _db.Payments.Include(p => p.Order).ThenInclude(o => o!.Payments).FirstOrDefaultAsync(p => p.Id == id);
            if (payment is null) return NotFound();
            if (payment.Status == TransactionStatus.Refunded)
            {
                Error(L["This payment was already refunded."]);
                return RedirectBack(returnUrl, nameof(Index));
            }
            payment.Status = TransactionStatus.Refunded;
            payment.RefundedAt = DateTime.UtcNow;
            OrderWorkflow.RecalculatePaymentStatus(payment.Order!);
            await _db.SaveChangesAsync();
            Success(L["Payment of {0:0.00} refunded.", payment.Amount]);
            return RedirectBack(returnUrl, nameof(Index));
        }
    }
}
