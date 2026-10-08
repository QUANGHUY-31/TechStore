using System;
using TechStoreWebApi.Models.Enums;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;

namespace TechStoreWebApi.Models.Entities.Payment
{
    public class Payment
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public PaymentMethod Method { get; set; }

        public string Provider { get; set; } = string.Empty;

        public PaymentStatus Status { get; set; }
            = PaymentStatus.Pending;

        public decimal Amount { get; set; }

        public string PaymentReference { get; set; } = string.Empty;

        public string? ProviderTransactionId { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public OrderEntity Order { get; set; } = null!;

        public ICollection<PaymentEvent> Events { get; set; }
    = new List<PaymentEvent>();
    }
}