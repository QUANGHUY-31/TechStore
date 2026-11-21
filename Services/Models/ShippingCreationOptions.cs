namespace TechStoreWebApi.Services.Models;

public sealed record ShippingCreationOptions(
    int CodAmount,
    string? RequiredNote,
    int? ParcelLengthCm,
    int? ParcelWidthCm,
    int? ParcelHeightCm);
