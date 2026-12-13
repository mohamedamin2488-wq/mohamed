using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = Restaurant.Data.DbSeeder.AdminRole)]
    public class OffersController : AdminControllerBase
    {
        private const string ImageFolder = "offers";
        private readonly DataDbContext _db;
        private readonly IImageService _images;

        public OffersController(DataDbContext db, IImageService images)
        {
            _db = db;
            _images = images;
        }

        public async Task<IActionResult> Index() =>
            View(await _db.Offers.AsNoTracking().OrderBy(o => o.DisplayOrder).ToListAsync());

        public IActionResult Create() => View("Form", new Offer { DiscountPercent = 10 });

        [HttpPost]
        public async Task<IActionResult> Create([Bind("Title,DiscountPercent,IsActive,DisplayOrder,ImageFile")] Offer model)
        {
            AddImageError(model.ImageFile);
            if (!ModelState.IsValid) return View("Form", model);

            if (model.ImageFile is not null)
                model.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);

            _db.Offers.Add(model);
            await _db.SaveChangesAsync();
            Success(L["Offer \"{0}\" created.", model.Title]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var offer = await _db.Offers.FindAsync(id);
            return offer is null ? NotFound() : View("Form", offer);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,DiscountPercent,IsActive,DisplayOrder,ImageFile")] Offer model)
        {
            if (id != model.Id) return BadRequest();
            var offer = await _db.Offers.FindAsync(id);
            if (offer is null) return NotFound();

            AddImageError(model.ImageFile);
            if (!ModelState.IsValid)
            {
                model.ImageUrl = offer.ImageUrl;
                return View("Form", model);
            }

            if (model.ImageFile is not null)
            {
                _images.Delete(offer.ImageUrl);
                offer.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);
            }

            offer.Title = model.Title;
            offer.DiscountPercent = model.DiscountPercent;
            offer.IsActive = model.IsActive;
            offer.DisplayOrder = model.DisplayOrder;
            await _db.SaveChangesAsync();

            Success(L["Offer \"{0}\" updated.", offer.Title]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var offer = await _db.Offers.FindAsync(id);
            if (offer is null) return NotFound();
            _images.Delete(offer.ImageUrl);
            _db.Offers.Remove(offer);
            await _db.SaveChangesAsync();
            Success(L["Offer \"{0}\" deleted.", offer.Title]);
            return RedirectToAction(nameof(Index));
        }

        private void AddImageError(IFormFile? file)
        {
            var error = _images.Validate(file);
            if (error is not null) ModelState.AddModelError(nameof(Offer.ImageFile), L[error]);
        }
    }
}
