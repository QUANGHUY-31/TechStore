using System;

namespace TechStoreWebApi.Models.Entities.Catalog
{
    public class VariantSpecification
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid VariantId { get; set; }

        public string SpecName { get; set; } = string.Empty;

        public string SpecValue { get; set; } = string.Empty;

        public string? Unit { get; set; }

        public ProductVariant Variant { get; set; } = null!;
    }
}