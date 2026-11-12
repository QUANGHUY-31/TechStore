namespace TechStoreWebApi.Services.Models;

public sealed record ShippingFeeCalculationRequest(
    string ProvinceCode,
    string DistrictCode,
    string WardCode,
    IReadOnlyList<ShippingFeeItem> Items);

public sealed record ShippingFeeItem(
    int Quantity,
    int WeightGrams,
    decimal LengthCm,
    decimal WidthCm,
    decimal HeightCm);
