using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    public class RidersController : AdminControllerBase
    {
        private const string ImageFolder = "riders";
        private readonly DataDbContext _db;
        private readonly IImageService _images;

        public RidersController(DataDbContext db, IImageService images)
        {
            _db = db;
            _images = images;
        }

        public async Task<IActionResult> Index(string? search, RiderStatus? status)
        {
            var todayUtc = DateTime.Today.ToUniversalTime();
            var query = _db.DeliveryRiders.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(r => r.FullName.Contains(s) || r.Phone.Contains(s));
            }
            if (status.HasValue) query = query.Where(r => r.Status == status);

            var cards = await query.OrderBy(r => r.Status).ThenBy(r => r.FullName)
                .Select(r => new RiderCard
                {
                    Rider = r,
                    Delivered = r.Orders.Count(o => o.Status == OrderStatus.Delivered),
                    Active = r.Orders.Count(o => o.Status == OrderStatus.Delivering),
                    DeliveredToday = r.Orders.Count(o => o.Status == OrderStatus.Delivered && o.DeliveredAt >= todayUtc),
                    CollectedToday = r.Orders.Where(o => o.Status == OrderStatus.Delivered && o.DeliveredAt >= todayUtc).Sum(o => (decimal?)o.Total) ?? 0
                }).ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.Counts = await _db.DeliveryRiders.GroupBy(r => r.Status)
                .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
            return View(cards);
        }

        public async Task<IActionResult> Details(int id)
        {
            var rider = await _db.DeliveryRiders.AsNoTracking()
                .Include(r => r.Orders.OrderByDescending(o => o.CreatedAt).Take(50))
                .FirstOrDefaultAsync(r => r.Id == id);
            return rider is null ? NotFound() : View(rider);
        }

        public IActionResult Create() => View("Form", new DeliveryRider { Status = RiderStatus.Online });

        [HttpPost]
        public async Task<IActionResult> Create([Bind("FullName,Phone,NationalId,Vehicle,PlateNumber,Status,IsActive,PhotoFile")] DeliveryRider model)
        {
            await Validate(model);
            if (!ModelState.IsValid) return View("Form", model);
            if (model.PhotoFile is not null) model.PhotoUrl = await _images.SaveAsync(model.PhotoFile, ImageFolder);
            model.Phone = model.Phone.Trim();
            _db.DeliveryRiders.Add(model);
            await _db.SaveChangesAsync();
            Success(L["Rider \"{0}\" added.", model.FullName]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var r = await _db.DeliveryRiders.FindAsync(id);
            return r is null ? NotFound() : View("Form", r);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Phone,NationalId,Vehicle,PlateNumber,Status,IsActive,PhotoFile")] DeliveryRider model)
        {
            if (id != model.Id) return BadRequest();
            var r = await _db.DeliveryRiders.FindAsync(id);
            if (r is null) return NotFound();

            await Validate(model);
            if (!ModelState.IsValid)
            {
                model.PhotoUrl = r.PhotoUrl;
                return View("Form", model);
            }
            if (model.PhotoFile is not null)
            {
                _images.Delete(r.PhotoUrl);
                r.PhotoUrl = await _images.SaveAsync(model.PhotoFile, ImageFolder);
            }
            r.FullName = model.FullName.Trim();
            r.Phone = model.Phone.Trim();
            r.NationalId = model.NationalId;
            r.Vehicle = model.Vehicle;
            r.PlateNumber = model.PlateNumber;
            r.Status = model.Status;
            r.IsActive = model.IsActive;
            await _db.SaveChangesAsync();
            Success(L["Rider \"{0}\" updated.", r.FullName]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> SetStatus(int id, RiderStatus status)
        {
            var r = await _db.DeliveryRiders.FindAsync(id);
            if (r is null) return NotFound();
            r.Status = status;
            await _db.SaveChangesAsync();
            Success(L["{0} is now {1}.", r.FullName, L.Enum(status)]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var r = await _db.DeliveryRiders.FindAsync(id);
            if (r is null) return NotFound();
            _images.Delete(r.PhotoUrl);
            _db.DeliveryRiders.Remove(r);
            await _db.SaveChangesAsync();
            Success(L["Rider \"{0}\" deleted.", r.FullName]);
            return RedirectToAction(nameof(Index));
        }

        private async Task Validate(DeliveryRider model)
        {
            var error = _images.Validate(model.PhotoFile);
            if (error is not null) ModelState.AddModelError(nameof(model.PhotoFile), L[error]);
            if (!string.IsNullOrWhiteSpace(model.Phone))
            {
                var phone = model.Phone.Trim();
                if (await _db.DeliveryRiders.AnyAsync(r => r.Phone == phone && r.Id != model.Id))
                    ModelState.AddModelError(nameof(model.Phone), L["Another rider already uses this phone number."]);
            }
        }
    }
}
