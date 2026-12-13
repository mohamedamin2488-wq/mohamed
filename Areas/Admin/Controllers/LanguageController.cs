using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Area("Admin")]
    [AllowAnonymous]
    public class LanguageController : Controller
    {
        /// <summary>Switches the dashboard language (en / ar) and returns to the current page.</summary>
        [HttpGet]
        public IActionResult Set(string lang, string? returnUrl = null)
        {
            lang = lang == "ar" ? "ar" : "en";
            Response.Cookies.Append(AdminText.CookieName, lang, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Lax
            });
            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Index", "Home");
        }
    }
}
