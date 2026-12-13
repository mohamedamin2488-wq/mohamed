using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = Restaurant.Data.DbSeeder.AdminRole)]
    public class MenuItemsController : AdminControllerBase
    {
        private const string ImageFolder = "menu";
        private readonly DataDbContext _db;
        private readonly IImageService _images;

        public MenuItemsController(DataDbContext db, IImageService images)
        {
            _db = db;
            _images = images;
        }

        public async Task<IActionResult> Index(string? search, int? categoryId, string? availability, int page = 1)
        {
            var query = _db.MenuItems.AsNoTracking().Include(m => m.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(m => m.Name.Contains(search.Trim()));
            if (categoryId.HasValue)
                query = query.Where(m => m.CategoryId == categoryId);
            if (availability == "available") query = query.Where(m => m.IsAvailable);
            if (availability == "unavailable") query = query.Where(m => !m.IsAvailable);

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var items = await query.OrderBy(m => m.Category!.DisplayOrder).ThenBy(m => m.Name)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Availability = availability;
            ViewBag.Categories = new SelectList(await _db.Categories.OrderBy(c => c.DisplayOrder).ToListAsync(), "Id", "Name", categoryId);

            return View(new PagedResult<MenuItem> { Items = items, Page = page, PageSize = PageSize, TotalCount = total });
        }

        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View("Form", new MenuItem { IsAvailable = true });
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,Price,OldPrice,CategoryId,IsAvailable,IsFeatured,ImageFile")] MenuItem model)
        {
            ValidateImage(model.ImageFile);
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(model.CategoryId);
                return View("Form", model);
            }

            if (model.ImageFile is not null)
                model.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);

            model.Name = model.Name.Trim();
            model.CreatedAt = DateTime.UtcNow;
            _db.MenuItems.Add(model);
            await _db.SaveChangesAsync();

            Success(L["\"{0}\" added to the menu.", model.Name]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var item = await _db.MenuItems.FindAsync(id);
            if (item is null) return NotFound();
            await LoadCategoriesAsync(item.CategoryId);
            return View("Form", item);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Name,Description,Price,OldPrice,CategoryId,IsAvailable,IsFeatured,ImageFile")] MenuItem model,
            bool removeImage = false)
        {
            if (id != model.Id) return BadRequest();

            var item = await _db.MenuItems.FindAsync(id);
            if (item is null) return NotFound();

            ValidateImage(model.ImageFile);
            if (!ModelState.IsValid)
            {
                model.ImageUrl = item.ImageUrl;
                await LoadCategoriesAsync(model.CategoryId);
                return View("Form", model);
            }

            if (model.ImageFile is not null)
            {
                _images.Delete(item.ImageUrl);
                item.ImageUrl = await _images.SaveAsync(model.ImageFile, ImageFolder);
            }
            else if (removeImage)
            {
                _images.Delete(item.ImageUrl);
                item.ImageUrl = null;
            }

            item.Name = model.Name.Trim();
            item.Description = model.Description;
            item.Price = model.Price;
            item.OldPrice = model.OldPrice;
            item.CategoryId = model.CategoryId;
            item.IsAvailable = model.IsAvailable;
            item.IsFeatured = model.IsFeatured;
            await _db.SaveChangesAsync();

            Success(L["\"{0}\" updated.", item.Name]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleAvailability(int id)
        {
            var item = await _db.MenuItems.FindAsync(id);
            if (item is null) return NotFound();
            item.IsAvailable = !item.IsAvailable;
            await _db.SaveChangesAsync();
            Success(L[item.IsAvailable ? "\"{0}\" is now available." : "\"{0}\" is now unavailable.", item.Name]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _db.MenuItems.FindAsync(id);
            if (item is null) return NotFound();

            // Order history keeps the item name/price snapshot; the FK is set to NULL automatically.
            _images.Delete(item.ImageUrl);
            _db.MenuItems.Remove(item);
            await _db.SaveChangesAsync();
            Success(L["\"{0}\" deleted.", item.Name]);
            return RedirectToAction(nameof(Index));
        }

        private void ValidateImage(IFormFile? file)
        {
            var error = _images.Validate(file);
            if (error is not null) ModelState.AddModelError(nameof(MenuItem.ImageFile), L[error]);
        }

        private async Task LoadCategoriesAsync(int? selected = null)
        {
            ViewBag.Categories = new SelectList(
                await _db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name).ToListAsync(),
                "Id", "Name", selected);
        }
    }
}
