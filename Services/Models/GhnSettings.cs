namespace TechStoreWebApi.Services.Models;

public sealed class GhnSettings
{
    public const string SectionName = "Ghn";

    public string ApiBaseUrl { get; set; } = string.Empty;

    public string ApiToken { get; set; } = string.Empty;

    public int? ShopId { get; set; }

    public int? PickupDistrictId { get; set; }

    public string FromWardCode { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;

    public string FromWardName { get; set; } = string.Empty;

    public string FromDistrictName { get; set; } = string.Empty;

    public string FromProvinceName { get; set; } = string.Empty;

    public string CancelReasonCode { get; set; } = string.Empty;

    public string WebhookHeaderName { get; set; } = "X-GHN-Webhook-Secret";

    public string WebhookSecret { get; set; } = string.Empty;
}
