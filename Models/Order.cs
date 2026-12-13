using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Models
{
    public enum OrderStatus
    {
        Pending = 0,
        Confirmed = 1,
        Preparing = 2,
        Delivering = 3,
        Delivered = 4,
        Cancelled = 5
    }

    public enum PaymentMethod
    {
        [Display(Name = "Cash on Delivery")] CashOnDelivery = 0,
        [Display(Name = "Card on Delivery")] CardOnDelivery = 1,
        [Display(Name = "Mobile Wallet")] Wallet = 2,
        [Display(Name = "Bank Transfer")] BankTransfer = 3
    }

    public class Order
    {
        public int Id { get; set; }

        [Required, StringLength(20)]
        [Display(Name = "Order #")]
        public string OrderNumber { get; set; } = string.Empty;

        [Required, StringLength(100)]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; } = string.Empty;

        [Required, StringLength(20), Phone]
        public string Phone { get; set; } = string.Empty;

        [StringLength(100), EmailAddress]
        public string? Email { get; set; }

        [Required, StringLength(300)]
        public string Address { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        [Display(Name = "Payment")]
        public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

        [Display(Name = "Payment Status")]
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }

        [Display(Name = "Rider")]
        public int? RiderId { get; set; }
        public DeliveryRider? Rider { get; set; }

        public DateTime? DeliveredAt { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Delivery Fee")]
        public decimal DeliveryFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }

    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        public int? MenuItemId { get; set; }
        public MenuItem? MenuItem { get; set; }

        /// <summary>Snapshot of the item name at ordering time.</summary>
        [Required, StringLength(100)]
        public string ItemName { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Range(1, 100)]
        public int Quantity { get; set; }

        [NotMapped]
        public decimal LineTotal => UnitPrice * Quantity;
    }
}
