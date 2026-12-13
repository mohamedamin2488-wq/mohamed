using Restaurant.Models;

namespace Restaurant.Services
{
    /// <summary>Business rules shared by the Orders and Payments screens.</summary>
    public static class OrderWorkflow
    {
        /// <summary>Recomputes an order's payment status from its transactions (Payments must be loaded).</summary>
        public static void RecalculatePaymentStatus(Order order)
        {
            var paid = order.Payments.Where(p => p.Status == TransactionStatus.Completed).Sum(p => p.Amount);
            var refunded = order.Payments.Any(p => p.Status == TransactionStatus.Refunded);

            order.PaymentStatus = paid >= order.Total && order.Total > 0
                ? PaymentStatus.Paid
                : paid == 0 && refunded ? PaymentStatus.Refunded : PaymentStatus.Unpaid;
        }

        public static decimal AmountDue(Order order) =>
            Math.Max(0, order.Total - order.Payments.Where(p => p.Status == TransactionStatus.Completed).Sum(p => p.Amount));

        /// <summary>
        /// Applies a status change (Payments and Rider must be loaded):
        /// delivered on-delivery orders are marked paid automatically and the rider is freed.
        /// </summary>
        public static void ChangeStatus(Order order, OrderStatus status, string? user, IEnumerable<Order>? riderActiveOrders = null)
        {
            order.Status = status;
            order.UpdatedAt = DateTime.UtcNow;

            if (status == OrderStatus.Delivered)
            {
                order.DeliveredAt ??= DateTime.UtcNow;
                var due = AmountDue(order);
                if (due > 0 && order.PaymentMethod is PaymentMethod.CashOnDelivery or PaymentMethod.CardOnDelivery)
                {
                    order.Payments.Add(new Payment
                    {
                        Amount = due,
                        Method = order.PaymentMethod,
                        RecordedBy = user,
                        Notes = "Collected on delivery",
                        PaidAt = DateTime.UtcNow
                    });
                }
                RecalculatePaymentStatus(order);
            }

            if (order.Rider is not null)
            {
                var stillBusy = riderActiveOrders?.Any(o => o.Id != order.Id && o.Status == OrderStatus.Delivering) ?? false;
                if (status == OrderStatus.Delivering)
                    order.Rider.Status = RiderStatus.Busy;
                else if (status is OrderStatus.Delivered or OrderStatus.Cancelled && !stillBusy && order.Rider.Status == RiderStatus.Busy)
                    order.Rider.Status = RiderStatus.Online;
            }
        }
    }
}
