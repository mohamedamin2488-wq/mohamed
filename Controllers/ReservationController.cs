using Microsoft.AspNetCore.Mvc;
using Restaurant.Models;

namespace Restaurant.Controllers
{
    public class ReservationController : Controller
    {
        private readonly DataDbContext _db;

        public ReservationController(DataDbContext db) => _db = db;

        public IActionResult Index() => View(new Reservation());

        [HttpPost]
        public async Task<IActionResult> Index(
            [Bind("Name,Phone,Email,Persons,ReservationDate,ReservationTime,Notes")] Reservation model)
        {
            if (model.ReservationDate.Date < DateTime.Today)
                ModelState.AddModelError(nameof(model.ReservationDate), "Reservation date cannot be in the past.");
            else if (model.ReservationDate.Date == DateTime.Today && model.ReservationTime < DateTime.Now.TimeOfDay)
                ModelState.AddModelError(nameof(model.ReservationTime), "Please choose a time later today.");

            if (!ModelState.IsValid) return View(model);

            model.Status = ReservationStatus.Pending;
            model.CreatedAt = DateTime.UtcNow;
            _db.Reservations.Add(model);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Thank you {model.Name}! Your table for {model.Persons} on " +
                                  $"{model.ReservationDate:dddd, dd MMM} at {DateTime.Today.Add(model.ReservationTime):hh:mm tt} " +
                                  "has been requested. We will call you to confirm.";
            return RedirectToAction(nameof(Index));
        }
    }
}
