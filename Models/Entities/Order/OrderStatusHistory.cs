using System;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Order
{
    public class OrderStatusHistory
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public OrderStatus? FromStatus { get; set; }

        public OrderStatus ToStatus { get; set; }

        public Guid? ChangedByUserId { get; set; }

        public string Source { get; set; } = string.Empty;

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Order Order { get; set; } = null!;

        public User? ChangedByUser { get; set; }
    }
}