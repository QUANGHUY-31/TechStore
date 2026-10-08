using System;

namespace TechStoreWebApi.Models.Entities.Identity
{
    public class Address
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid UserId { get; set; }

        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string Province { get; set; } = string.Empty;

        public string ProvinceCode { get; set; } = string.Empty;

        public string District { get; set; } = string.Empty;

        public string DistrictCode { get; set; } = string.Empty;

        public string Ward { get; set; } = string.Empty;

        public string WardCode { get; set; } = string.Empty;

        public string AddressLine { get; set; } = string.Empty;

        public bool IsDefault { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public User User { get; set; } = null!;
    }
}
