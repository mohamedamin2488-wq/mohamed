using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Services;

namespace Restaurant.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        private readonly DataDbContext _db;

        public CartController(ICartService cart, DataDbContext db)
        {
            _cart = cart;
            _db = db;
        }

        public async Task<IActionResult> Index() => View(await _cart.BuildAsync());

        [HttpPost]
        public async Task<IActionResult> Add(int id, int quantity = 1, string? returnUrl = null)
        {
            var item = await _db.MenuItems.AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && m.IsAvailable);

            if (item is null)
            {
                if (IsAjax) return NotFound(new { success = false, message = "This item is no longer available." });
                TempData["Error"] = "This item is no longer available.";
                return RedirectToLocal(returnUrl);
            }

            _cart.Add(id, quantity);

            if (IsAjax)
                return Json(new { success = true, message = $"{item.Name} added to your cart", count = _cart.GetCount() });

            TempData["Success"] = $"{item.Name} added to your cart.";
            return RedirectToLocal(returnUrl);
        }

        [HttpPost]
        public IActionResult Update(int id, int quantity)
        {
            _cart.Update(id, quantity);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Remove(int id)
        {
            _cart.Remove(id);
            TempData["Success"] = "Item removed from your cart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Clear()
        {
            _cart.Clear();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Count() => Json(new { count = _cart.GetCount() });

        private bool IsAjax => Request.Headers.XRequestedWith == "XMLHttpRequest";

        private IActionResult RedirectToLocal(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(nameof(Index));
    }
}
