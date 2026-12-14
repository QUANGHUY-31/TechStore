using System;
using System.Collections.Generic;

namespace TechStoreWebApi.Models.Entities.Catalog
{
    public class Category
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public Guid? ParentId { get; set; }

        public string Status { get; set; } = "ACTIVE";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public Category? Parent { get; set; }

        public ICollection<Category> Children { get; set; }
            = new List<Category>();

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}