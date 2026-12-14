using System;
using System.Collections.Generic;
using TechStoreWebApi.Models.Entities.Chat;
namespace TechStoreWebApi.Models.Entities.Catalog
{
    public class ProductVariant
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ProductId { get; set; }

        public string Sku { get; set; } = string.Empty;

        public string VariantName { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public int WeightGrams { get; set; }

        public decimal LengthCm { get; set; }

        public decimal WidthCm { get; set; }

        public decimal HeightCm { get; set; }

        public string Status { get; set; } = "ACTIVE";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Product Product { get; set; } = null!;

        public ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

        public ICollection<VariantSpecification> Specifications { get; set; } = new List<VariantSpecification>();

        public ICollection<ProductImage> Images { get; set; }
    = new List<ProductImage>();

        public ICollection<TechStoreWebApi.Models.Entities.Cart.CartItem> CartItems
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Cart.CartItem>();

        public ICollection<TechStoreWebApi.Models.Entities.Order.OrderItem> OrderItems
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Order.OrderItem>();

        public TechStoreWebApi.Models.Entities.Inventory.Inventory Inventory
        { get; set; } = null!;

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>
    InventoryReservations
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>();

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>
    InventoryTransactions
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>();

        public ICollection<TechStoreWebApi.Models.Entities.Supplier.GoodsReceiptItem>
    GoodsReceiptItems
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Supplier.GoodsReceiptItem>();
    }
}
