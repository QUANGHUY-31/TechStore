namespace TechStoreWebApi.Services.Models;

public sealed record ShippingFeeCalculationRequest(
    string ProvinceCode,
    string DistrictCode,
    string WardCode,
    IReadOnlyList<ShippingFeeItem> Items,
    decimal CodValue = 0m);

public sealed record ShippingFeeItem(
    string Name,
    string Code,
    int Quantity,
    int WeightGrams,
    decimal LengthCm,
    decimal WidthCm,
    decimal HeightCm);
