using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;
using Restaurant.Models.ViewModels;

namespace Restaurant.Services
{
    public interface ICartService
    {
        List<CartLine> GetLines();
        int GetCount();
        void Add(int menuItemId, int quantity = 1);
        void Update(int menuItemId, int quantity);
        void Remove(int menuItemId);
        void Clear();
        Task<CartViewModel> BuildAsync();
    }

    public class CartService : ICartService
    {
        private const string SessionKey = "Cart";
        private const int MaxQuantity = 50;

        private readonly IHttpContextAccessor _http;
        private readonly DataDbContext _db;
        private readonly ISiteSettingsService _settings;

        public CartService(IHttpContextAccessor http, DataDbContext db, ISiteSettingsService settings)
        {
            _http = http;
            _db = db;
            _settings = settings;
        }

        private ISession Session => _http.HttpContext?.Session
            ?? throw new InvalidOperationException("Session is not available.");

        public List<CartLine> GetLines()
        {
            var json = Session.GetString(SessionKey);
            return string.IsNullOrEmpty(json)
                ? new List<CartLine>()
                : JsonSerializer.Deserialize<List<CartLine>>(json) ?? new List<CartLine>();
        }

        private void Save(List<CartLine> lines) =>
            Session.SetString(SessionKey, JsonSerializer.Serialize(lines));

        public int GetCount() => GetLines().Sum(l => l.Quantity);

        public void Add(int menuItemId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;
            var lines = GetLines();
            var line = lines.FirstOrDefault(l => l.MenuItemId == menuItemId);
            if (line is null)
                lines.Add(new CartLine { MenuItemId = menuItemId, Quantity = Math.Min(quantity, MaxQuantity) });
            else
                line.Quantity = Math.Min(line.Quantity + quantity, MaxQuantity);
            Save(lines);
        }

        public void Update(int menuItemId, int quantity)
        {
            var lines = GetLines();
            var line = lines.FirstOrDefault(l => l.MenuItemId == menuItemId);
            if (line is null) return;
            if (quantity <= 0) lines.Remove(line);
            else line.Quantity = Math.Min(quantity, MaxQuantity);
            Save(lines);
        }

        public void Remove(int menuItemId)
        {
            var lines = GetLines();
            lines.RemoveAll(l => l.MenuItemId == menuItemId);
            Save(lines);
        }

        public void Clear() => Session.Remove(SessionKey);

        public async Task<CartViewModel> BuildAsync()
        {
            var lines = GetLines();
            var ids = lines.Select(l => l.MenuItemId).ToList();

            var items = await _db.MenuItems.AsNoTracking()
                .Where(m => ids.Contains(m.Id) && m.IsAvailable)
                .ToDictionaryAsync(m => m.Id);

            // Drop lines whose items were deleted or became unavailable.
            if (items.Count != lines.Count)
            {
                lines.RemoveAll(l => !items.ContainsKey(l.MenuItemId));
                Save(lines);
            }

            var cart = new CartViewModel
            {
                Items = lines.Select(l => new CartItemViewModel
                {
                    MenuItemId = l.MenuItemId,
                    Name = items[l.MenuItemId].Name,
                    ImageUrl = items[l.MenuItemId].ImageUrl,
                    UnitPrice = items[l.MenuItemId].Price,
                    Quantity = l.Quantity
                }).ToList()
            };

            var settings = await _settings.GetAsync();
            cart.DeliveryFee = cart.IsEmpty ||
                               (settings.FreeDeliveryThreshold > 0 && cart.Subtotal >= settings.FreeDeliveryThreshold)
                ? 0
                : settings.DeliveryFee;

            return cart;
        }
    }
}
