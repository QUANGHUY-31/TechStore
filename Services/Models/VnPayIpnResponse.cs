using System.Text.Json.Serialization;

namespace TechStoreWebApi.Services.Models;

public sealed record VnPayIpnResponse(
    [property: JsonPropertyName("RspCode")] string RspCode,
    [property: JsonPropertyName("Message")] string Message);
