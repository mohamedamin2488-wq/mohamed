using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Models.ViewModels;

namespace Restaurant.Controllers
{
    public class MenuController : Controller
    {
        private readonly DataDbContext _db;

        public MenuController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, int? categoryId)
        {
            var query = _db.MenuItems.AsNoTracking().Include(m => m.Category)
                .Where(m => m.IsAvailable && m.Category!.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(m => m.Name.Contains(term) || (m.Description != null && m.Description.Contains(term)));
            }

            var model = new MenuViewModel
            {
                Search = search,
                CategoryId = categoryId,
                Categories = await _db.Categories.AsNoTracking()
                    .Where(c => c.IsActive && c.MenuItems.Any(m => m.IsAvailable))
                    .OrderBy(c => c.DisplayOrder).ToListAsync(),
                Items = await query.OrderBy(m => m.Category!.DisplayOrder).ThenBy(m => m.Name).ToListAsync()
            };
            return View(model);
        }
    }
}
