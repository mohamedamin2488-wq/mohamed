using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = Restaurant.Data.DbSeeder.AdminRole)]
    public class TestimonialsController : AdminControllerBase
    {
        private const string ImageFolder = "testimonials";
        private readonly DataDbContext _db;
        private readonly IImageService _images;

        public TestimonialsController(DataDbContext db, IImageService images)
        {
            _db = db;
            _images = images;
        }

        public async Task<IActionResult> Index(string filter = "all", int page = 1)
        {
            var query = _db.Testimonials.AsNoTracking().AsQueryable();
            if (filter == "pending") query = query.Where(t => !t.IsApproved);
            if (filter == "approved") query = query.Where(t => t.IsApproved);

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var items = await query.OrderBy(t => t.IsApproved).ThenByDescending(t => t.CreatedAt)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.Filter = filter;
            ViewBag.PendingCount = await _db.Testimonials.CountAsync(t => !t.IsApproved);
            return View(new PagedResult<Testimonial> { Items = items, Page = page, PageSize = PageSize, TotalCount = total });
        }

        public IActionResult Create() => View("Form", new Testimonial { IsApproved = true, Rating = 5 });

        [HttpPost]
        public async Task<IActionResult> Create([Bind("CustomerName,Title,Message,Rating,IsApproved,ImageFile")] Testimonial model)
        {
            AddImageError(model.ImageFile);
            if (!ModelState.IsValid) return View("Form", model);
            if (model.ImageFile is not null)
                model.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);
            _db.Testimonials.Add(model);
            await _db.SaveChangesAsync();
            Success(L["Review added."]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var t = await _db.Testimonials.FindAsync(id);
            return t is null ? NotFound() : View("Form", t);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id,CustomerName,Title,Message,Rating,IsApproved,ImageFile")] Testimonial model)
        {
            if (id != model.Id) return BadRequest();
            var t = await _db.Testimonials.FindAsync(id);
            if (t is null) return NotFound();

            AddImageError(model.ImageFile);
            if (!ModelState.IsValid)
            {
                model.ImageUrl = t.ImageUrl;
                return View("Form", model);
            }

            if (model.ImageFile is not null)
            {
                _images.Delete(t.ImageUrl);
                t.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);
            }
            t.CustomerName = model.CustomerName;
            t.Title = model.Title;
            t.Message = model.Message;
            t.Rating = model.Rating;
            t.IsApproved = model.IsApproved;
            await _db.SaveChangesAsync();
            Success(L["Review updated."]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleApproval(int id)
        {
            var t = await _db.Testimonials.FindAsync(id);
            if (t is null) return NotFound();
            t.IsApproved = !t.IsApproved;
            await _db.SaveChangesAsync();
            Success(L[t.IsApproved ? "Review approved and published." : "Review hidden from the website."]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var t = await _db.Testimonials.FindAsync(id);
            if (t is null) return NotFound();
            _images.Delete(t.ImageUrl);
            _db.Testimonials.Remove(t);
            await _db.SaveChangesAsync();
            Success(L["Review deleted."]);
            return RedirectToAction(nameof(Index));
        }

        private void AddImageError(IFormFile? file)
        {
            var error = _images.Validate(file);
            if (error is not null) ModelState.AddModelError(nameof(Testimonial.ImageFile), L[error]);
        }
    }
}
