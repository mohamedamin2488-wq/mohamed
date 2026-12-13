using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Models
{
    public enum PaymentStatus
    {
        Unpaid = 0,
        Paid = 1,
        Refunded = 2
    }

    public enum TransactionStatus
    {
        Completed = 0,
        Refunded = 1
    }

    /// <summary>A money transaction recorded against an order.</summary>
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }
        public Order? Order { get; set; }

        [Range(0.01, 1000000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public PaymentMethod Method { get; set; }

        public TransactionStatus Status { get; set; } = TransactionStatus.Completed;

        [StringLength(100)]
        [Display(Name = "Reference")]
        public string? Reference { get; set; }

        [StringLength(300)]
        public string? Notes { get; set; }

        [StringLength(100)]
        [Display(Name = "Recorded By")]
        public string? RecordedBy { get; set; }

        public DateTime PaidAt { get; set; } = DateTime.UtcNow;
        public DateTime? RefundedAt { get; set; }
    }
}
