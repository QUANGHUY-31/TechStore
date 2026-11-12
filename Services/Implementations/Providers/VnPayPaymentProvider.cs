using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations.Providers;

public sealed class VnPayPaymentProvider(
    IOptions<VnPaySettings> options) : IPaymentGatewayProvider
{
    private readonly VnPaySettings _settings = options.Value;

    public string ProviderName => "VNPAY";

    public Task<PaymentInitiationResult> CreatePaymentUrlAsync(
        Payment payment,
        Order order,
        HttpContext httpContext,
        CancellationToken cancellationToken) =>
        throw new PaymentGatewayUnavailableException(
            "VNPay chưa được cấu hình khởi tạo giao dịch. Hiện chỉ hỗ trợ COD.");

    public Task<PaymentWebhookResult> ProcessWebhookAsync(
        PaymentEvent paymentEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(paymentEvent.PayloadJson))
        {
            throw new PaymentBadRequestException("Webhook cần có payload JSON.");
        }

        using var document = JsonDocument.Parse(paymentEvent.PayloadJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new PaymentBadRequestException("Payload webhook phải là một JSON object.");
        }

        var signature = ReadRequiredString(root, "signature");
        var signatureValid = ValidateSignature(root, signature);
        var amountText = ReadRequiredString(root, "amount");
        if (!decimal.TryParse(
                amountText,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out var amount) ||
            amount < 0)
        {
            throw new PaymentBadRequestException("Số tiền trong webhook không hợp lệ.");
        }

        return Task.FromResult(new PaymentWebhookResult(
            ReadRequiredString(root, "paymentReference"),
            ReadRequiredString(root, "providerEventId"),
            ReadRequiredString(root, "eventType"),
            ReadOptionalString(root, "providerTransactionId"),
            ReadRequiredString(root, "status"),
            amount,
            signatureValid));
    }

    private bool ValidateSignature(JsonElement payload, string signature)
    {
        if (string.IsNullOrWhiteSpace(_settings.WebhookSecret))
        {
            return false;
        }

        var canonicalPayload = Canonicalize(payload);
        var expectedHash = HMACSHA512.HashData(
            Encoding.UTF8.GetBytes(_settings.WebhookSecret),
            Encoding.UTF8.GetBytes(canonicalPayload));
        byte[] suppliedHash;
        try
        {
            suppliedHash = signature.Length == expectedHash.Length * 2
                ? Convert.FromHexString(signature)
                : Convert.FromBase64String(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        return suppliedHash.Length == expectedHash.Length &&
            CryptographicOperations.FixedTimeEquals(suppliedHash, expectedHash);
    }

    private static string Canonicalize(JsonElement payload)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            WriteCanonical(writer, payload, omitSignature: true);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteCanonical(
        Utf8JsonWriter writer, JsonElement value, bool omitSignature = false)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject()
                             .Where(property => !omitSignature ||
                                 !string.Equals(property.Name, "signature",
                                     StringComparison.OrdinalIgnoreCase))
                             .OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    WriteCanonical(writer, property.Value);
                }

                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var element in value.EnumerateArray())
                {
                    WriteCanonical(writer, element);
                }

                writer.WriteEndArray();
                break;
            case JsonValueKind.String:
                writer.WriteStringValue(value.GetString());
                break;
            case JsonValueKind.Number:
                writer.WriteRawValue(value.GetRawText());
                break;
            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;
            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;
            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;
            default:
                throw new PaymentBadRequestException("Payload webhook có giá trị không hợp lệ.");
        }
    }

    private static string ReadRequiredString(JsonElement root, string propertyName)
    {
        var value = ReadOptionalString(root, propertyName);
        return string.IsNullOrWhiteSpace(value)
            ? throw new PaymentBadRequestException(
                $"Webhook thiếu trường {propertyName}.")
            : value;
    }

    private static string? ReadOptionalString(JsonElement root, string propertyName)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.Null => null,
                    _ => throw new PaymentBadRequestException(
                        $"Trường {propertyName} trong webhook không hợp lệ.")
                };
            }
        }

        return null;
    }
}
