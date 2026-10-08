using System;
using System.Collections.Generic;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Supplier
{
    public class GoodsReceipt
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string ReceiptCode { get; set; } = string.Empty;

        public Guid SupplierId { get; set; }

        public Guid CreatedByUserId { get; set; }

        public GoodsReceiptStatus Status { get; set; }
            = GoodsReceiptStatus.Draft;

        public string? Note { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Supplier Supplier { get; set; } = null!;

        public User CreatedByUser { get; set; } = null!;

        public ICollection<InventoryTransaction> InventoryTransactions
        { get; set; } = new List<InventoryTransaction>();

        public ICollection<GoodsReceiptItem> Items { get; set; }
    = new List<GoodsReceiptItem>();
    }
}