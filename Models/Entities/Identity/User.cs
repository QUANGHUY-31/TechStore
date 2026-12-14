using System.Collections.Generic;
using System;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Entities.Chat;

namespace TechStoreWebApi.Models.Entities.Identity
{
    public class User
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Email { get; set; } = string.Empty;

        public string? Phone { get; set; }

        public string PasswordHash { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public UserStatus Status { get; set; } = UserStatus.Active;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

        public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

        public ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

        public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

        public ICollection<Address> Addresses { get; set; } = new List<Address>();

        public ICollection<TechStoreWebApi.Models.Entities.Cart.Cart> Carts
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Cart.Cart>();

        public ICollection<TechStoreWebApi.Models.Entities.Order.Order> Orders
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Order.Order>();

        public ICollection<TechStoreWebApi.Models.Entities.Order.OrderStatusHistory>
    OrderStatusChanges
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Order.OrderStatusHistory>();

        public ICollection<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>
    InventoryTransactions
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Inventory.InventoryTransaction>();

        public ICollection<TechStoreWebApi.Models.Entities.Supplier.GoodsReceipt>
    GoodsReceipts
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Supplier.GoodsReceipt>();

        public ICollection<TechStoreWebApi.Models.Entities.Return.Return>
    RequestedReturns
        { get; set; }
    = new List<TechStoreWebApi.Models.Entities.Return.Return>();

        public ICollection<TechStoreWebApi.Models.Entities.Return.Return>
            ApprovedReturns
        { get; set; }
            = new List<TechStoreWebApi.Models.Entities.Return.Return>();
    }
}
