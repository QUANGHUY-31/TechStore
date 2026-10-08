using System;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;

namespace TechStoreWebApi.Models.Entities.Inventory
{
    public class InventoryReservation
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public Guid OrderItemId { get; set; }

        public Guid VariantId { get; set; }

        public int Quantity { get; set; }

        public ReservationStatus Status { get; set; }
            = ReservationStatus.Active;

        public DateTime? ExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public OrderEntity Order { get; set; } = null!;

        public OrderItem OrderItem { get; set; } = null!;

        public ProductVariant Variant { get; set; } = null!;
    }
}