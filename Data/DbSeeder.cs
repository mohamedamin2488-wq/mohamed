using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Restaurant.Models;

namespace Restaurant.Data
{
    public static class DbSeeder
    {
        public const string AdminRole = "Admin";
        public const string StaffRole = "Staff";

        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            var db = sp.GetRequiredService<DataDbContext>();
            var config = sp.GetRequiredService<IConfiguration>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            await db.Database.MigrateAsync();

            await SeedAdminAsync(sp, config, logger);
            await SeedContentAsync(db);
        }

        private static async Task SeedAdminAsync(IServiceProvider sp, IConfiguration config, ILogger logger)
        {
            var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in new[] { AdminRole, StaffRole })
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));

            var email = config["AdminUser:Email"] ?? "admin@restaurant.com";
            var password = config["AdminUser:Password"] ?? "Admin@123";

            var admin = await userManager.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = config["AdminUser:FullName"] ?? "Administrator"
                };
                var result = await userManager.CreateAsync(admin, password);
                if (!result.Succeeded)
                {
                    logger.LogError("Could not create the admin user: {Errors}",
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                    return;
                }
                logger.LogInformation("Default admin user created: {Email}", email);
            }

            if (!await userManager.IsInRoleAsync(admin, AdminRole))
                await userManager.AddToRoleAsync(admin, AdminRole);
        }

        private static async Task SeedContentAsync(DataDbContext db)
        {
            if (!await db.SiteSettings.AnyAsync())
            {
                db.SiteSettings.Add(new SiteSetting
                {
                    RestaurantName = "Feane",
                    HeroTitle = "Fast Food Restaurant",
                    HeroSubtitle = "Freshly made burgers, stone-baked pizzas and handmade pasta – cooked to order and delivered hot to your door.",
                    AboutText = "Feane started as a small family kitchen with one simple idea: real ingredients, cooked fresh, served with a smile. " +
                                "Today our chefs still prepare every dough, sauce and patty in-house every morning. Whether you dine with us or order online, " +
                                "you get the same quality and the same care in every bite.",
                    Phone = "+20 100 000 0000",
                    Email = "info@feane.com",
                    Address = "Cairo, Egypt",
                    OpeningDays = "Everyday",
                    OpeningHours = "10:00 AM – 11:00 PM",
                    DeliveryFee = 2.5m,
                    FreeDeliveryThreshold = 50m,
                    CurrencySymbol = "$",
                    MapEmbedUrl = "https://maps.google.com/maps?q=Cairo%20Egypt&t=&z=13&ie=UTF8&iwloc=&output=embed"
                });
            }

            if (!await db.Categories.AnyAsync())
            {
                var burger = new Category { Name = "Burger", DisplayOrder = 1, Description = "Juicy grilled burgers" };
                var pizza = new Category { Name = "Pizza", DisplayOrder = 2, Description = "Stone-baked pizzas" };
                var pasta = new Category { Name = "Pasta", DisplayOrder = 3, Description = "Handmade Italian pasta" };
                var fries = new Category { Name = "Fries", DisplayOrder = 4, Description = "Crispy sides" };
                db.Categories.AddRange(burger, pizza, pasta, fries);

                const string desc1 = "Hand-stretched dough, rich tomato sauce, mozzarella and fresh basil baked to perfection.";
                const string desc2 = "100% beef patty, cheddar, lettuce, tomato and our signature house sauce in a toasted bun.";
                const string desc3 = "Al dente pasta tossed in a creamy sauce with parmesan and fresh herbs.";

                db.MenuItems.AddRange(
                    new MenuItem { Name = "Margherita Pizza", Description = desc1, Price = 20, Category = pizza, ImageUrl = "/images/f1.png", IsFeatured = true },
                    new MenuItem { Name = "Classic Burger", Description = desc2, Price = 15, Category = burger, ImageUrl = "/images/f2.png", IsFeatured = true },
                    new MenuItem { Name = "Pepperoni Pizza", Description = desc1, Price = 17, Category = pizza, ImageUrl = "/images/f3.png", IsFeatured = true },
                    new MenuItem { Name = "Creamy Alfredo Pasta", Description = desc3, Price = 18, Category = pasta, ImageUrl = "/images/f4.png", IsFeatured = true },
                    new MenuItem { Name = "French Fries", Description = "Golden, crispy fries seasoned with sea salt.", Price = 10, Category = fries, ImageUrl = "/images/f5.png", IsFeatured = true },
                    new MenuItem { Name = "Veggie Pizza", Description = desc1, Price = 15, OldPrice = 18, Category = pizza, ImageUrl = "/images/f6.png", IsFeatured = true },
                    new MenuItem { Name = "Chicken Burger", Description = desc2, Price = 12, Category = burger, ImageUrl = "/images/f7.png", IsFeatured = true },
                    new MenuItem { Name = "Double Cheese Burger", Description = desc2, Price = 14, Category = burger, ImageUrl = "/images/f8.png", IsFeatured = true },
                    new MenuItem { Name = "Tomato Basil Pasta", Description = desc3, Price = 10, Category = pasta, ImageUrl = "/images/f9.png", IsFeatured = true }
                );
            }

            if (!await db.Offers.AnyAsync())
            {
                db.Offers.AddRange(
                    new Offer { Title = "Tasty Thursdays", DiscountPercent = 20, ImageUrl = "/images/o1.jpg", DisplayOrder = 1 },
                    new Offer { Title = "Pizza Days", DiscountPercent = 15, ImageUrl = "/images/o2.jpg", DisplayOrder = 2 });
            }

            if (!await db.Testimonials.AnyAsync())
            {
                db.Testimonials.AddRange(
                    new Testimonial { CustomerName = "Moana Michell", Title = "Food Blogger", Rating = 5, IsApproved = true, ImageUrl = "/images/client1.jpg",
                        Message = "The best burger I've had in years! Delivery was fast and everything arrived hot. Highly recommended." },
                    new Testimonial { CustomerName = "Mike Hamell", Title = "Regular Customer", Rating = 5, IsApproved = true, ImageUrl = "/images/client2.jpg",
                        Message = "Great pizza, friendly staff and fair prices. Booking a table online was super easy too." });
            }

            if (!await db.DeliveryRiders.AnyAsync())
            {
                db.DeliveryRiders.AddRange(
                    new DeliveryRider { FullName = "Ahmed Hassan", Phone = "01011111111", Vehicle = VehicleType.Motorcycle, PlateNumber = "ABC 123", Status = RiderStatus.Online },
                    new DeliveryRider { FullName = "Mohamed Ali", Phone = "01022222222", Vehicle = VehicleType.Scooter, PlateNumber = "XYZ 456", Status = RiderStatus.Online },
                    new DeliveryRider { FullName = "Omar Khaled", Phone = "01033333333", Vehicle = VehicleType.Bicycle, Status = RiderStatus.Offline });
            }

            await db.SaveChangesAsync();
        }
    }
}
