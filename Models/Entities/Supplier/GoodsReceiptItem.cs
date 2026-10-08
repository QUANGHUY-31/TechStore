using System;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Models.Entities.Supplier
{
    public class GoodsReceiptItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid GoodsReceiptId { get; set; }

        public Guid VariantId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitCost { get; set; }

        public GoodsReceipt GoodsReceipt { get; set; } = null!;

        public ProductVariant Variant { get; set; } = null!;
    }
}