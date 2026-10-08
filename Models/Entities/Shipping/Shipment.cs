using System;
using TechStoreWebApi.Models.Enums;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;

namespace TechStoreWebApi.Models.Entities.Shipping
{
    public class Shipment
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public string Provider { get; set; } = string.Empty;

        public string? ServiceCode { get; set; }

        public string? ProviderOrderCode { get; set; }

        public string? TrackingCode { get; set; }

        public decimal ShippingFee { get; set; }

        public ShipmentStatus Status { get; set; }
            = ShipmentStatus.Created;

        public DateTime? EstimatedDeliveryAt { get; set; }

        public DateTime? HandedOverAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public OrderEntity Order { get; set; } = null!;

        public ICollection<ShipmentStatusHistory> StatusHistories { get; set; }
    = new List<ShipmentStatusHistory>();
    }
}