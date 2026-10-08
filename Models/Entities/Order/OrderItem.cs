using System;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Models.Entities.Order
{
    public class OrderItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public Guid VariantId { get; set; }

        public string SkuSnapshot { get; set; } = string.Empty;

        public string ProductNameSnapshot { get; set; } = string.Empty;

        public string VariantNameSnapshot { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public decimal LineTotal { get; set; }

        public Order Order { get; set; } = null!;

        public ProductVariant Variant { get; set; } = null!;

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>
    InventoryReservations
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>();

        public ICollection<TechStoreWebApi.Models.Entities.Return.ReturnItem>
    ReturnItems
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Return.ReturnItem>();
    }
}