using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = Restaurant.Data.DbSeeder.AdminRole)]
    public class CategoriesController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public CategoriesController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var categories = await _db.Categories.AsNoTracking()
                .Include(c => c.MenuItems)
                .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
                .ToListAsync();
            return View(categories);
        }

        public IActionResult Create() => View("Form", new Category());

        [HttpPost]
        public async Task<IActionResult> Create([Bind("Name,Description,DisplayOrder,IsActive")] Category model)
        {
            await ValidateUniqueName(model);
            if (!ModelState.IsValid) return View("Form", model);

            model.Name = model.Name.Trim();
            _db.Categories.Add(model);
            await _db.SaveChangesAsync();
            Success(L["Category \"{0}\" created.", model.Name]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var category = await _db.Categories.FindAsync(id);
            return category is null ? NotFound() : View("Form", category);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,DisplayOrder,IsActive")] Category model)
        {
            if (id != model.Id) return BadRequest();
            await ValidateUniqueName(model);
            if (!ModelState.IsValid) return View("Form", model);

            var category = await _db.Categories.FindAsync(id);
            if (category is null) return NotFound();

            category.Name = model.Name.Trim();
            category.Description = model.Description;
            category.DisplayOrder = model.DisplayOrder;
            category.IsActive = model.IsActive;
            await _db.SaveChangesAsync();

            Success(L["Category \"{0}\" updated.", category.Name]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _db.Categories.Include(c => c.MenuItems).FirstOrDefaultAsync(c => c.Id == id);
            if (category is null) return NotFound();

            if (category.MenuItems.Any())
            {
                Error(L["Cannot delete \"{0}\" – it still has {1} menu item(s). Move or delete them first.", category.Name, category.MenuItems.Count]);
                return RedirectToAction(nameof(Index));
            }

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();
            Success(L["Category \"{0}\" deleted.", category.Name]);
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateUniqueName(Category model)
        {
            if (string.IsNullOrWhiteSpace(model.Name)) return;
            var name = model.Name.Trim();
            if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != model.Id))
                ModelState.AddModelError(nameof(model.Name), L["A category with this name already exists."]);
        }
    }
}
