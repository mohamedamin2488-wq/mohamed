using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Restaurant.Areas.Admin.Models;
using Restaurant.Data;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AccountController> _logger;
        private readonly IAdminText L;

        public AccountController(SignInManager<ApplicationUser> signInManager,
                                 UserManager<ApplicationUser> userManager,
                                 ILogger<AccountController> logger,
                                 IAdminText text)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            L = text;
        }

        private bool IsDashboardUser => User.IsInRole(DbSeeder.AdminRole) || User.IsInRole(DbSeeder.StaffRole);

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (IsDashboardUser)
                return RedirectToAction("Index", "Home");
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email);
            var roles = user is null ? new List<string>() : await _userManager.GetRolesAsync(user);
            if (user is null || !(roles.Contains(DbSeeder.AdminRole) || roles.Contains(DbSeeder.StaffRole)))
            {
                ModelState.AddModelError(string.Empty, L["Invalid email or password."]);
                return View(model);
            }
            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, L["This account has been disabled. Please contact the administrator."]);
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                user.LastLoginAt = DateTime.UtcNow;
                await _userManager.UpdateAsync(user);
                _logger.LogInformation("Admin {Email} signed in", model.Email);
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return Redirect(model.ReturnUrl);
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? L["Account locked due to too many failed attempts. Try again in a few minutes."]
                : L["Invalid email or password."]);
            return View(model);
        }

        [Authorize]
        [HttpGet]
        public IActionResult AccessDenied()
        {
            TempData["Error"] = L["You don't have permission to open that page."];
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        [Authorize(Roles = DbSeeder.AdminRole + "," + DbSeeder.StaffRole)]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));
            return View(new ProfileViewModel { FullName = user.FullName, Email = user.Email ?? "" });
        }

        [Authorize(Roles = DbSeeder.AdminRole + "," + DbSeeder.StaffRole)]
        [HttpPost]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrEmpty(model.NewPassword) && string.IsNullOrEmpty(model.CurrentPassword))
                ModelState.AddModelError(nameof(model.CurrentPassword), L["Enter your current password to set a new one."]);

            if (!ModelState.IsValid) return View(model);

            user.FullName = model.FullName.Trim();
            if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = model.Email;
                user.UserName = model.Email;
            }

            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                foreach (var e in update.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.NewPassword))
            {
                var change = await _userManager.ChangePasswordAsync(user, model.CurrentPassword!, model.NewPassword);
                if (!change.Succeeded)
                {
                    foreach (var e in change.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return View(model);
                }
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = L["Profile updated successfully."];
            return RedirectToAction(nameof(Profile));
        }
    }
}
