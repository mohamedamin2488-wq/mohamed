using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    public class ReservationsController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public ReservationsController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, ReservationStatus? status, string when = "upcoming", int page = 1)
        {
            var today = DateTime.Today;
            var query = _db.Reservations.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(r => r.Name.Contains(s) || r.Phone.Contains(s) || (r.Email != null && r.Email.Contains(s)));
            }
            if (status.HasValue) query = query.Where(r => r.Status == status);

            query = when switch
            {
                "today" => query.Where(r => r.ReservationDate == today),
                "past" => query.Where(r => r.ReservationDate < today),
                "all" => query,
                _ => query.Where(r => r.ReservationDate >= today)
            };

            query = when == "past"
                ? query.OrderByDescending(r => r.ReservationDate).ThenByDescending(r => r.ReservationTime)
                : query.OrderBy(r => r.ReservationDate).ThenBy(r => r.ReservationTime);

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.When = when;
            return View(new PagedResult<Reservation> { Items = items, Page = page, PageSize = PageSize, TotalCount = total });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, ReservationStatus status, string? returnUrl = null)
        {
            var reservation = await _db.Reservations.FindAsync(id);
            if (reservation is null) return NotFound();
            reservation.Status = status;
            await _db.SaveChangesAsync();
            Success(L["Reservation for {0} marked as {1}.", reservation.Name, L.Enum(status)]);
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            var reservation = await _db.Reservations.FindAsync(id);
            if (reservation is null) return NotFound();
            _db.Reservations.Remove(reservation);
            await _db.SaveChangesAsync();
            Success(L["Reservation deleted."]);
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction(nameof(Index));
        }
    }
}
