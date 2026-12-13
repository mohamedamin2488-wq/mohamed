namespace Restaurant.Services
{
    public interface IImageService
    {
        /// <summary>Validates and saves an uploaded image under wwwroot/uploads/{folder}. Returns its public URL.</summary>
        Task<string> SaveAsync(IFormFile file, string folder);
        void Delete(string? url);
        string? Validate(IFormFile? file);
    }

    public class ImageService : IImageService
    {
        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
        private const long MaxBytes = 3 * 1024 * 1024; // 3 MB

        private readonly IWebHostEnvironment _env;

        public ImageService(IWebHostEnvironment env) => _env = env;

        public string? Validate(IFormFile? file)
        {
            if (file is null || file.Length == 0) return null;
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Only JPG, PNG, WEBP or GIF images are allowed.";
            if (file.Length > MaxBytes)
                return "Image size must not exceed 3 MB.";
            if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return "The uploaded file is not an image.";
            return null;
        }

        public async Task<string> SaveAsync(IFormFile file, string folder)
        {
            var error = Validate(file);
            if (error is not null) throw new InvalidOperationException(error);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var dir = Path.Combine(_env.WebRootPath, "uploads", folder);
            Directory.CreateDirectory(dir);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            await using var stream = new FileStream(Path.Combine(dir, fileName), FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/uploads/{folder}/{fileName}";
        }

        public void Delete(string? url)
        {
            // Only delete files we uploaded ourselves – never the template images.
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                return;

            var path = Path.GetFullPath(Path.Combine(_env.WebRootPath, url.TrimStart('/')));
            var uploadsRoot = Path.GetFullPath(Path.Combine(_env.WebRootPath, "uploads"));
            if (path.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                File.Delete(path);
        }
    }
}
