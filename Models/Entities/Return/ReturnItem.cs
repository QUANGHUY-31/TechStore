using System;
using TechStoreWebApi.Models.Entities.Order;

namespace TechStoreWebApi.Models.Entities.Return
{
    public class ReturnItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid ReturnId { get; set; }

        public Guid OrderItemId { get; set; }

        public int Quantity { get; set; }

        public string Condition { get; set; } = string.Empty;

        public int RestockQuantity { get; set; }

        public string? Note { get; set; }

        public Return Return { get; set; } = null!;

        public OrderItem OrderItem { get; set; } = null!;
    }
}