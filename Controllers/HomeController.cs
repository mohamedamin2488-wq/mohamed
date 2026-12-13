using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Models.ViewModels;

namespace Restaurant.Controllers
{
    public class HomeController : Controller
    {
        private readonly DataDbContext _db;

        public HomeController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var model = new HomeViewModel
            {
                Offers = await _db.Offers.AsNoTracking()
                    .Where(o => o.IsActive).OrderBy(o => o.DisplayOrder).Take(4).ToListAsync(),
                Categories = await _db.Categories.AsNoTracking()
                    .Where(c => c.IsActive && c.MenuItems.Any(m => m.IsAvailable && m.IsFeatured))
                    .OrderBy(c => c.DisplayOrder).ToListAsync(),
                MenuItems = await _db.MenuItems.AsNoTracking().Include(m => m.Category)
                    .Where(m => m.IsAvailable && m.IsFeatured && m.Category!.IsActive)
                    .OrderBy(m => m.Category!.DisplayOrder).ThenBy(m => m.Name).Take(9).ToListAsync(),
                Testimonials = await _db.Testimonials.AsNoTracking()
                    .Where(t => t.IsApproved).OrderByDescending(t => t.CreatedAt).Take(10).ToListAsync()
            };
            return View(model);
        }

        public async Task<IActionResult> About()
        {
            var testimonials = await _db.Testimonials.AsNoTracking()
                .Where(t => t.IsApproved).OrderByDescending(t => t.CreatedAt).Take(10).ToListAsync();
            ViewBag.Testimonials = testimonials;
            return View(new Testimonial());
        }

        /// <summary>Customers submit a review – it appears on the site only after admin approval.</summary>
        [HttpPost]
        public async Task<IActionResult> SubmitReview([Bind("CustomerName,Title,Message,Rating")] Testimonial review)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Testimonials = await _db.Testimonials.AsNoTracking()
                    .Where(t => t.IsApproved).OrderByDescending(t => t.CreatedAt).Take(10).ToListAsync();
                return View(nameof(About), review);
            }

            review.IsApproved = false;
            review.CreatedAt = DateTime.UtcNow;
            _db.Testimonials.Add(review);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Thank you! Your review was submitted and will appear after approval.";
            return RedirectToAction(nameof(About));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode = null)
        {
            if (statusCode.HasValue) Response.StatusCode = statusCode.Value;
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                StatusCode = statusCode
            });
        }
    }
}
