namespace TechStoreWebApi.Services.Models;

public sealed class ShippingFeeSettings
{
    public const string SectionName = "ShippingFee";

    public decimal FlatFee { get; set; }
}
