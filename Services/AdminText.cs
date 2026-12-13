using System.Globalization;

namespace Restaurant.Services
{
    /// <summary>
    /// Lightweight dashboard translator (English ⇄ Arabic). English text is the key;
    /// when Arabic is selected the matching entry in <see cref="AdminTranslations"/> is returned,
    /// otherwise the English key itself. Missing keys safely fall back to English.
    /// </summary>
    public interface IAdminText
    {
        string this[string key] { get; }
        string this[string key, params object?[] args] { get; }
        bool IsArabic { get; }
        string Lang { get; }
        string Dir { get; }
        /// <summary>Translates an enum value (OrderStatus.Pending → "قيد الانتظار").</summary>
        string Enum<TEnum>(TEnum value) where TEnum : struct, System.Enum;
        string Date(DateTime value, string format = "dd MMM yyyy");
    }

    public class AdminText : IAdminText
    {
        public const string CookieName = "AdminLang";
        private readonly IHttpContextAccessor _http;
        private static readonly CultureInfo Arabic = CultureInfo.GetCultureInfo("ar-EG");
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");

        public AdminText(IHttpContextAccessor http) => _http = http;

        public bool IsArabic =>
            string.Equals(_http.HttpContext?.Request.Cookies[CookieName], "ar", StringComparison.OrdinalIgnoreCase);

        public string Lang => IsArabic ? "ar" : "en";
        public string Dir => IsArabic ? "rtl" : "ltr";

        public string this[string key] =>
            IsArabic && AdminTranslations.Arabic.TryGetValue(key, out var ar) ? ar : key;

        public string this[string key, params object?[] args] => string.Format(this[key], args);

        public string Enum<TEnum>(TEnum value) where TEnum : struct, System.Enum => this[Humanize(value.ToString())];

        public string Date(DateTime value, string format = "dd MMM yyyy")
        {
            // Arabic month/day names but Latin digits, which read better in tables.
            var text = value.ToString(format, IsArabic ? Arabic : English);
            return IsArabic ? ToLatinDigits(text) : text;
        }

        private static string Humanize(string name) =>
            string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? " " + c : c.ToString()));

        private static string ToLatinDigits(string s) =>
            new(s.Select(c => c is >= '\u0660' and <= '\u0669' ? (char)('0' + (c - '\u0660')) : c).ToArray());
    }
}
