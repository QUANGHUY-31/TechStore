namespace TechStoreWebApi.DTOs.Order;

public sealed record ShippingFeeQuoteResponse(
    decimal Subtotal,
    decimal ShippingFee,
    decimal GrandTotal,
    bool IncludesCodFee);
