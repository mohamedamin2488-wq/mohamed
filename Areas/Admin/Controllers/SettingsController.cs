using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Authorize(Roles = Restaurant.Data.DbSeeder.AdminRole)]
    public class SettingsController : AdminControllerBase
    {
        private readonly DataDbContext _db;
        private readonly ISiteSettingsService _settings;

        public SettingsController(DataDbContext db, ISiteSettingsService settings)
        {
            _db = db;
            _settings = settings;
        }

        public async Task<IActionResult> Index() =>
            View(await _db.SiteSettings.AsNoTracking().FirstOrDefaultAsync() ?? new SiteSetting());

        [HttpPost]
        public async Task<IActionResult> Index(SiteSetting model)
        {
            if (!ModelState.IsValid) return View(model);

            var settings = await _db.SiteSettings.FirstOrDefaultAsync();
            if (settings is null)
            {
                model.Id = 0;
                _db.SiteSettings.Add(model);
            }
            else
            {
                model.Id = settings.Id;
                _db.Entry(settings).CurrentValues.SetValues(model);
            }

            await _db.SaveChangesAsync();
            _settings.Invalidate();
            Success(L["Settings saved. Changes are live on the website."]);
            return RedirectToAction(nameof(Index));
        }
    }
}
