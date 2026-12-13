using System.ComponentModel.DataAnnotations;

namespace Restaurant.Models.ViewModels
{
    /// <summary>Lightweight cart line stored in session (only id + quantity; prices are always re-read from DB).</summary>
    public class CartLine
    {
        public int MenuItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class CartItemViewModel
    {
        public int MenuItemId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
    }

    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = [];
        public decimal Subtotal => Items.Sum(i => i.LineTotal);
        public decimal DeliveryFee { get; set; }
        public decimal Total => Subtotal + DeliveryFee;
        public int Count => Items.Sum(i => i.Quantity);
        public bool IsEmpty => Items.Count == 0;
    }

    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Please enter your name")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your phone number")]
        [Phone, StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress, StringLength(100)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Please enter the delivery address")]
        [StringLength(300)]
        [Display(Name = "Delivery Address")]
        public string Address { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Order Notes")]
        public string? Notes { get; set; }

        [Display(Name = "Payment Method")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

        public CartViewModel Cart { get; set; } = new();
    }
}
