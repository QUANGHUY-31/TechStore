using System;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;

namespace TechStoreWebApi.Models.Entities.Inventory
{
    public class InventoryTransaction
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid VariantId { get; set; }

        public InventoryTransactionType Type { get; set; }

        public int OnHandDelta { get; set; }

        public int ReservedDelta { get; set; }

        public Guid? OrderId { get; set; }

        public Guid? GoodsReceiptId { get; set; }

        public Guid? CreatedByUserId { get; set; }

        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ProductVariant Variant { get; set; } = null!;

        public OrderEntity? Order { get; set; }

        public User? CreatedByUser { get; set; }

        public TechStoreWebApi.Models.Entities.Supplier.GoodsReceipt? GoodsReceipt
        { get; set; }
    }
}