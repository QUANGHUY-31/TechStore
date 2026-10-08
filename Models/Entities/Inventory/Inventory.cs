using System;
using System.ComponentModel.DataAnnotations.Schema;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Models.Entities.Inventory
{
    public class Inventory
    {
        public Guid VariantId { get; set; }

        public int OnHand { get; set; }

        public int Reserved { get; set; }

        public int LowStockThreshold { get; set; }

        public long Version { get; set; }

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public int Available => OnHand - Reserved;

        public ProductVariant Variant { get; set; } = null!;
    }
}