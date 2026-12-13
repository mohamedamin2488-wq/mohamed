using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Data;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    /// <summary>Base for every dashboard controller: Admin and Staff can enter; admin-only controllers add a stricter attribute.</summary>
    [Area("Admin")]
    [Authorize(Roles = DbSeeder.AdminRole + "," + DbSeeder.StaffRole)]
    public abstract class AdminControllerBase : Controller
    {
        protected const int PageSize = 10;

        private IAdminText? _l;
        protected IAdminText L => _l ??= HttpContext.RequestServices.GetRequiredService<IAdminText>();

        protected void Success(string message) => TempData["Success"] = message;
        protected void Error(string message) => TempData["Error"] = message;

        protected IActionResult RedirectBack(string? returnUrl, string fallbackAction, object? routeValues = null) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(fallbackAction, routeValues);
    }
}
