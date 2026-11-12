namespace TechStoreWebApi.DTOs.Order;

/// <summary>Địa chỉ giao hàng được lưu độc lập với sổ địa chỉ khách hàng.</summary>
public sealed record OrderShippingAddressResponse(
    string ReceiverName,
    string ReceiverPhone,
    string Province,
    string ProvinceCode,
    string District,
    string DistrictCode,
    string Ward,
    string WardCode,
    string AddressLine);
