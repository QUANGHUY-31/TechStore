using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Entities.Return;
using TechStoreWebApi.Models.Entities.Chat;

using CartEntity = TechStoreWebApi.Models.Entities.Cart.Cart;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;
using PaymentEntity = TechStoreWebApi.Models.Entities.Payment.Payment;
using InventoryEntity = TechStoreWebApi.Models.Entities.Inventory.Inventory;
using SupplierEntity = TechStoreWebApi.Models.Entities.Supplier.Supplier;
using ReturnEntity = TechStoreWebApi.Models.Entities.Return.Return;

namespace TechStoreWebApi.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // Identity
        public DbSet<User> Users => Set<User>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<UserRole> UserRoles => Set<UserRole>();
        public DbSet<Address> Addresses => Set<Address>();

        // Catalog
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductVariant> ProductVariants
            => Set<ProductVariant>();
        public DbSet<VariantSpecification> VariantSpecifications
            => Set<VariantSpecification>();
        public DbSet<ProductImage> ProductImages => Set<ProductImage>();

        // Cart
        public DbSet<CartEntity> Carts => Set<CartEntity>();
        public DbSet<CartItem> CartItems => Set<CartItem>();

        // Order
        public DbSet<OrderEntity> Orders => Set<OrderEntity>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<OrderShippingAddress> OrderShippingAddresses
            => Set<OrderShippingAddress>();
        public DbSet<OrderStatusHistory> OrderStatusHistories
            => Set<OrderStatusHistory>();

        // Payment
        public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();
        public DbSet<PaymentEvent> PaymentEvents => Set<PaymentEvent>();

        // Shipping
        public DbSet<Shipment> Shipments => Set<Shipment>();
        public DbSet<ShipmentStatusHistory> ShipmentStatusHistories
            => Set<ShipmentStatusHistory>();

        // Inventory
        public DbSet<InventoryEntity> Inventories => Set<InventoryEntity>();
        public DbSet<InventoryReservation> InventoryReservations
            => Set<InventoryReservation>();
        public DbSet<InventoryTransaction> InventoryTransactions
            => Set<InventoryTransaction>();

        // Supplier & Stock Import
        public DbSet<SupplierEntity> Suppliers => Set<SupplierEntity>();
        public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
        public DbSet<GoodsReceiptItem> GoodsReceiptItems
            => Set<GoodsReceiptItem>();

        // Return
        public DbSet<ReturnEntity> Returns => Set<ReturnEntity>();
        public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();

        // Chat
        public DbSet<Conversation> Conversations => Set<Conversation>();
        public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

        public DbSet<TechStoreWebApi.Models.Entities.Notification.Notification> Notifications => Set<TechStoreWebApi.Models.Entities.Notification.Notification>();
        public DbSet<TechStoreWebApi.Models.Entities.Notification.NotificationRecipient> NotificationRecipients => Set<TechStoreWebApi.Models.Entities.Notification.NotificationRecipient>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(
                typeof(AppDbContext).Assembly);
        }
    }
}
