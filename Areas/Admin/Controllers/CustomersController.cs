using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Restaurant.Areas.Admin.Models;
using Restaurant.Models;

namespace Restaurant.Areas.Admin.Controllers
{
    public class CustomersController : AdminControllerBase
    {
        private readonly DataDbContext _db;

        public CustomersController(DataDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, string sort = "recent", int page = 1)
        {
            var query = _db.Customers.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c => c.FullName.Contains(s) || c.Phone.Contains(s) || (c.Email != null && c.Email.Contains(s)));
            }

            var rows = query.Select(c => new CustomerRow
            {
                Customer = c,
                OrdersCount = c.Orders.Count(),
                TotalSpent = c.Orders.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => (decimal?)o.Total) ?? 0,
                LastOrderAt = c.Orders.Max(o => (DateTime?)o.CreatedAt)
            });

            rows = sort switch
            {
                "spent" => rows.OrderByDescending(r => r.TotalSpent),
                "orders" => rows.OrderByDescending(r => r.OrdersCount),
                "name" => rows.OrderBy(r => r.Customer.FullName),
                _ => rows.OrderByDescending(r => r.Customer.CreatedAt)
            };

            page = Math.Max(1, page);
            var total = await query.CountAsync();
            var items = await rows.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            ViewBag.Search = search;
            ViewBag.Sort = sort;
            ViewBag.TotalCustomers = await _db.Customers.CountAsync();
            var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToUniversalTime();
            ViewBag.NewThisMonth = await _db.Customers.CountAsync(c => c.CreatedAt >= monthStart);
            ViewBag.Repeat = await _db.Customers.CountAsync(c => c.Orders.Count() > 1);

            return View(new PagedResult<CustomerRow> { Items = items, Page = page, PageSize = PageSize, TotalCount = total });
        }

        public async Task<IActionResult> Details(int id)
        {
            var customer = await _db.Customers.AsNoTracking()
                .Include(c => c.Orders.OrderByDescending(o => o.CreatedAt)).ThenInclude(o => o.Items)
                .FirstOrDefaultAsync(c => c.Id == id);
            return customer is null ? NotFound() : View(customer);
        }

        public IActionResult Create() => View("Form", new Customer());

        [HttpPost]
        public async Task<IActionResult> Create([Bind("FullName,Phone,Email,Address,Notes,IsActive")] Customer model)
        {
            await ValidateUniquePhone(model);
            if (!ModelState.IsValid) return View("Form", model);
            model.Phone = model.Phone.Trim();
            _db.Customers.Add(model);
            await _db.SaveChangesAsync();
            Success(L["Customer \"{0}\" added.", model.FullName]);
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Customers.FindAsync(id);
            return c is null ? NotFound() : View("Form", c);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FullName,Phone,Email,Address,Notes,IsActive")] Customer model)
        {
            if (id != model.Id) return BadRequest();
            await ValidateUniquePhone(model);
            if (!ModelState.IsValid) return View("Form", model);

            var c = await _db.Customers.FindAsync(id);
            if (c is null) return NotFound();
            c.FullName = model.FullName.Trim();
            c.Phone = model.Phone.Trim();
            c.Email = model.Email;
            c.Address = model.Address;
            c.Notes = model.Notes;
            c.IsActive = model.IsActive;
            await _db.SaveChangesAsync();
            Success(L["Customer \"{0}\" updated.", c.FullName]);
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c is null) return NotFound();
            // Orders are kept (CustomerId is set to NULL) – they still hold the name/phone snapshot.
            _db.Customers.Remove(c);
            await _db.SaveChangesAsync();
            Success(L["Customer \"{0}\" deleted.", c.FullName]);
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateUniquePhone(Customer model)
        {
            if (string.IsNullOrWhiteSpace(model.Phone)) return;
            var phone = model.Phone.Trim();
            if (await _db.Customers.AnyAsync(c => c.Phone == phone && c.Id != model.Id))
                ModelState.AddModelError(nameof(model.Phone), L["Another customer already uses this phone number."]);
        }
    }
}
