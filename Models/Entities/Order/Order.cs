using System;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Models.Entities.Order
{
    public class Order
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string OrderCode { get; set; } = string.Empty;

        public Guid CustomerId { get; set; }

        public OrderStatus Status { get; set; }
            = OrderStatus.PendingPayment;

        public decimal Subtotal { get; set; }

        public decimal DiscountTotal { get; set; }

        public decimal ShippingFee { get; set; }

        public decimal GrandTotal { get; set; }

        public string? Note { get; set; }

        public DateTime? PaymentExpiresAt { get; set; }

        public DateTime? ConfirmedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public DateTime? CancelledAt { get; set; }

        public string? CancelReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public User Customer { get; set; } = null!;

        public OrderShippingAddress ShippingAddress { get; set; } = null!;

        public ICollection<OrderItem> Items { get; set; }
    = new List<OrderItem>();

        public ICollection<OrderStatusHistory> StatusHistories { get; set; }
    = new List<OrderStatusHistory>();

        public ICollection<TechStoreWebApi.Models.Entities.Payment.Payment> Payments
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Payment.Payment>();

        public ICollection<TechStoreWebApi.Models.Entities.Shipping.Shipment> Shipments
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Shipping.Shipment>();

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>
    InventoryReservations
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryReservation>();

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>
    InventoryTransactions
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>();

        public ICollection<TechStoreWebApi.Models.Entities.Return.Return> Returns
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Return.Return>();
    }
}