using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Models.ViewModels;
using Restaurant.Services;

namespace Restaurant.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly ICartService _cart;
        private readonly DataDbContext _db;
        private readonly ILogger<CheckoutController> _logger;

        public CheckoutController(ICartService cart, DataDbContext db, ILogger<CheckoutController> logger)
        {
            _cart = cart;
            _db = db;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            var cart = await _cart.BuildAsync();
            if (cart.IsEmpty)
            {
                TempData["Error"] = "Your cart is empty. Add some delicious food first!";
                return RedirectToAction("Index", "Menu");
            }
            return View(new CheckoutViewModel { Cart = cart });
        }

        [HttpPost]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var cart = await _cart.BuildAsync();
            if (cart.IsEmpty)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Menu");
            }

            model.Cart = cart;
            if (!ModelState.IsValid) return View(model);

            var customer = await FindOrCreateCustomerAsync(model);

            var order = new Order
            {
                Customer = customer,
                OrderNumber = await GenerateOrderNumberAsync(),
                CustomerName = model.CustomerName.Trim(),
                Phone = model.Phone.Trim(),
                Email = model.Email?.Trim(),
                Address = model.Address.Trim(),
                Notes = model.Notes?.Trim(),
                PaymentMethod = model.PaymentMethod,
                Status = OrderStatus.Pending,
                Subtotal = cart.Subtotal,
                DeliveryFee = cart.DeliveryFee,
                Total = cart.Total,
                Items = cart.Items.Select(i => new OrderItem
                {
                    MenuItemId = i.MenuItemId,
                    ItemName = i.Name,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
            _cart.Clear();

            _logger.LogInformation("New order {OrderNumber} placed – total {Total}", order.OrderNumber, order.Total);
            return RedirectToAction(nameof(Confirmation), new { id = order.OrderNumber });
        }

        public async Task<IActionResult> Confirmation(string id)
        {
            var order = await _db.Orders.AsNoTracking().Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.OrderNumber == id);
            return order is null ? NotFound() : View(order);
        }

        /// <summary>Customers can track an order with its number + phone.</summary>
        public async Task<IActionResult> Track(string? orderNumber, string? phone)
        {
            ViewBag.OrderNumber = orderNumber;
            ViewBag.Phone = phone;
            if (string.IsNullOrWhiteSpace(orderNumber) || string.IsNullOrWhiteSpace(phone))
                return View((Order?)null);

            var order = await _db.Orders.AsNoTracking().Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber.Trim() && o.Phone == phone.Trim());

            if (order is null) ViewBag.NotFound = true;
            return View(order);
        }

        /// <summary>Customers are identified by phone number; details are refreshed with each order.</summary>
        private async Task<Customer> FindOrCreateCustomerAsync(CheckoutViewModel model)
        {
            var phone = model.Phone.Trim();
            var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == phone);
            if (customer is null)
            {
                customer = new Customer { Phone = phone };
                _db.Customers.Add(customer);
            }
            customer.FullName = model.CustomerName.Trim();
            customer.Address = model.Address.Trim();
            if (!string.IsNullOrWhiteSpace(model.Email)) customer.Email = model.Email.Trim();
            return customer;
        }

        private async Task<string> GenerateOrderNumberAsync()
        {
            string number;
            do
            {
                number = $"ORD-{DateTime.UtcNow:yyMMdd}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
            } while (await _db.Orders.AnyAsync(o => o.OrderNumber == number));
            return number;
        }
    }
}
