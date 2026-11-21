using Microsoft.Extensions.Configuration;

namespace TechStoreWebApi.Services.Models;

public sealed class VnPaySettings
{
    public const string SectionName = "VnPay";

    [ConfigurationKeyName("vnp_TmnCode")]
    public string VnpTmnCode { get; set; } = string.Empty;

    [ConfigurationKeyName("vnp_HashSecret")]
    public string VnpHashSecret { get; set; } = string.Empty;

    public string PaymentUrl { get; set; } = string.Empty;

    public string ReturnUrl { get; set; } = string.Empty;

    public string IpnUrl { get; set; } = string.Empty;
}
