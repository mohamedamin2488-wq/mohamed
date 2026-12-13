using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Data;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    /// <summary>Dashboard accounts. Admin = full access; Staff = orders, bookings, customers, riders and payments.</summary>
    [Authorize(Roles = DbSeeder.AdminRole)]
    public class UsersController : AdminControllerBase
    {
        private static readonly string[] Roles = [DbSeeder.AdminRole, DbSeeder.StaffRole];
        private readonly UserManager<ApplicationUser> _users;

        public UsersController(UserManager<ApplicationUser> users) => _users = users;

        public async Task<IActionResult> Index(string? search)
        {
            var query = _users.Users.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(u => u.FullName.Contains(s) || (u.Email != null && u.Email.Contains(s)));
            }
            var list = await query.OrderBy(u => u.FullName).ToListAsync();

            var rows = new List<UserRow>();
            foreach (var u in list)
            {
                var roles = await _users.GetRolesAsync(u);
                rows.Add(new UserRow
                {
                    User = u,
                    Role = roles.FirstOrDefault() ?? "—",
                    IsLocked = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow
                });
            }
            ViewBag.Search = search;
            ViewBag.CurrentUserId = _users.GetUserId(User);
            return View(rows);
        }

        public IActionResult Create() => View("Form", new UserFormViewModel());

        [HttpPost]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), L["Password is required for new users."]);
            if (!Roles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), L["Invalid role."]);
            if (!ModelState.IsValid) return View("Form", model);

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber,
                IsActive = model.IsActive
            };
            var result = await _users.CreateAsync(user, model.Password!);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View("Form", model);
            }
            await _users.AddToRoleAsync(user, model.Role);
            Success(L["User \"{0}\" created.", user.FullName]);
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user is null) return NotFound();
            var roles = await _users.GetRolesAsync(user);
            return View("Form", new UserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                Role = roles.FirstOrDefault() ?? DbSeeder.StaffRole,
                IsActive = user.IsActive
            });
        }

        [HttpPost]
        public async Task<IActionResult> Edit(string id, UserFormViewModel model)
        {
            if (id != model.Id) return BadRequest();
            var user = await _users.FindByIdAsync(id);
            if (user is null) return NotFound();
            if (!Roles.Contains(model.Role)) ModelState.AddModelError(nameof(model.Role), L["Invalid role."]);

            var isSelf = user.Id == _users.GetUserId(User);
            if (isSelf && (model.Role != DbSeeder.AdminRole || !model.IsActive))
                ModelState.AddModelError(string.Empty, L["You cannot remove your own admin access or disable your own account."]);
            if (!ModelState.IsValid) return View("Form", model);

            user.FullName = model.FullName.Trim();
            user.Email = model.Email.Trim();
            user.UserName = model.Email.Trim();
            user.PhoneNumber = model.PhoneNumber;
            user.IsActive = model.IsActive;
            var result = await _users.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View("Form", model);
            }

            var current = await _users.GetRolesAsync(user);
            if (!current.Contains(model.Role))
            {
                await _users.RemoveFromRolesAsync(user, current);
                await _users.AddToRoleAsync(user, model.Role);
            }

            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                var token = await _users.GeneratePasswordResetTokenAsync(user);
                var reset = await _users.ResetPasswordAsync(user, token, model.Password);
                if (!reset.Succeeded)
                {
                    foreach (var e in reset.Errors) ModelState.AddModelError(nameof(model.Password), e.Description);
                    return View("Form", model);
                }
            }

            // Force re-login with the new permissions.
            await _users.UpdateSecurityStampAsync(user);
            Success(L["User \"{0}\" updated.", user.FullName]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleLock(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user is null) return NotFound();
            if (user.Id == _users.GetUserId(User))
            {
                Error(L["You cannot lock your own account."]);
                return RedirectToAction(nameof(Index));
            }
            var locked = user.LockoutEnd.HasValue && user.LockoutEnd > DateTimeOffset.UtcNow;
            await _users.SetLockoutEnabledAsync(user, true);
            await _users.SetLockoutEndDateAsync(user, locked ? null : DateTimeOffset.MaxValue);
            await _users.UpdateSecurityStampAsync(user);
            Success(L[locked ? "User \"{0}\" unlocked." : "User \"{0}\" locked.", user.FullName]);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user is null) return NotFound();
            if (user.Id == _users.GetUserId(User))
            {
                Error(L["You cannot delete your own account."]);
                return RedirectToAction(nameof(Index));
            }
            await _users.DeleteAsync(user);
            Success(L["User \"{0}\" deleted.", user.FullName]);
            return RedirectToAction(nameof(Index));
        }
    }
}
