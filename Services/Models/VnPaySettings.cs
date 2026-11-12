namespace TechStoreWebApi.Services.Models;

public sealed class VnPaySettings
{
    public const string SectionName = "VnPay";

    public string MerchantId { get; set; } = string.Empty;

    public string PaymentUrl { get; set; } = string.Empty;

    public string WebhookSecret { get; set; } = string.Empty;
}
