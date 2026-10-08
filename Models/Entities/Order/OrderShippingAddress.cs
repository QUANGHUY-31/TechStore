using System;

namespace TechStoreWebApi.Models.Entities.Order
{
    public class OrderShippingAddress
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid OrderId { get; set; }

        public string ReceiverName { get; set; } = string.Empty;

        public string ReceiverPhone { get; set; } = string.Empty;

        public string Province { get; set; } = string.Empty;

        public string ProvinceCode { get; set; } = string.Empty;

        public string District { get; set; } = string.Empty;

        public string DistrictCode { get; set; } = string.Empty;

        public string Ward { get; set; } = string.Empty;

        public string WardCode { get; set; } = string.Empty;

        public string AddressLine { get; set; } = string.Empty;

        public Order Order { get; set; } = null!;
    }
}