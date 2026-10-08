using System;
using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Models.Entities.Cart
{
    public class Cart
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserId { get; set; }

        public string Status { get; set; } = "ACTIVE";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;

        public ICollection<CartItem> Items { get; set; }
    = new List<CartItem>();
    }
}