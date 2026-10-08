using System;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Shipping
{
    public class ShipmentStatusHistory
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ShipmentId { get; set; }

        public string ProviderStatus { get; set; } = string.Empty;

        public ShipmentStatus InternalStatus { get; set; }

        public string? Description { get; set; }

        public DateTime OccurredAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public Shipment Shipment { get; set; } = null!;
    }
}