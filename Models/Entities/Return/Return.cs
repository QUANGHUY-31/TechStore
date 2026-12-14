using System;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;
using OrderEntity = TechStoreWebApi.Models.Entities.Order.Order;

namespace TechStoreWebApi.Models.Entities.Return
{
    public class Return
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public Guid RequestedByUserId { get; set; }

        public ReturnStatus Status { get; set; }
            = ReturnStatus.Requested;

        public string Reason { get; set; } = string.Empty;

        public string? RejectionReason { get; set; }

        public Guid? ApprovedByUserId { get; set; }

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ApprovedAt { get; set; }

        public DateTime? ReceivedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public OrderEntity Order { get; set; } = null!;

        public User RequestedByUser { get; set; } = null!;

        public User? ApprovedByUser { get; set; }

        public ICollection<ReturnItem> Items { get; set; }
    = new List<ReturnItem>();
    }
}