namespace Restaurant.Models.ViewModels
{
    public class HomeViewModel
    {
        public IReadOnlyList<Offer> Offers { get; set; } = [];
        public IReadOnlyList<Category> Categories { get; set; } = [];
        public IReadOnlyList<MenuItem> MenuItems { get; set; } = [];
        public IReadOnlyList<Testimonial> Testimonials { get; set; } = [];
        public Reservation Reservation { get; set; } = new();
    }

    public class MenuViewModel
    {
        public IReadOnlyList<Category> Categories { get; set; } = [];
        public IReadOnlyList<MenuItem> Items { get; set; } = [];
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
    }
}
