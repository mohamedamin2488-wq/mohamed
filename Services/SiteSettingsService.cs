using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Restaurant.Models;

namespace Restaurant.Services
{
    public interface ISiteSettingsService
    {
        Task<SiteSetting> GetAsync();
        void Invalidate();
    }

    public class SiteSettingsService : ISiteSettingsService
    {
        private const string CacheKey = "SiteSettings";
        private readonly DataDbContext _db;
        private readonly IMemoryCache _cache;

        public SiteSettingsService(DataDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<SiteSetting> GetAsync()
        {
            if (_cache.TryGetValue(CacheKey, out SiteSetting? cached) && cached is not null)
                return cached;

            var settings = await _db.SiteSettings.AsNoTracking().FirstOrDefaultAsync() ?? new SiteSetting();
            _cache.Set(CacheKey, settings, TimeSpan.FromMinutes(30));
            return settings;
        }

        public void Invalidate() => _cache.Remove(CacheKey);
    }
}
