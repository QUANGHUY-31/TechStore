using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations.Providers;

public sealed partial class VnPayPaymentProvider(
    IOptions<VnPaySettings> options) : IVnPayPaymentProvider
{
    private const string Version = "2.1.0";
    private const string IpnUrl =
        "https://opossum-ouch-sesame.ngrok-free.dev/api/payment/vnpay-ipn";
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private readonly VnPaySettings _settings = options.Value;

    public string ProviderName => "VNPAY";

    public Task<PaymentInitiationResult> CreatePaymentUrlAsync(
        Payment payment,
        Order order,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateConfiguration(requireReturnUrl: true);

        var amount = ToVnPayAmount(payment.Amount);
        var now = DateTimeOffset.UtcNow.ToOffset(VietnamOffset);
        var expiration = payment.ExpiresAt.HasValue
            ? AsUtcOffset(payment.ExpiresAt.Value).ToOffset(VietnamOffset)
            : now.AddMinutes(15);
        if (expiration <= now)
        {
            throw new PaymentConflictException(
                "Giao dịch thanh toán đã hết hạn.");
        }

        var remoteIpAddress = httpContext.Connection.RemoteIpAddress;
        var clientIp = remoteIpAddress?.IsIPv4MappedToIPv6 == true
            ? remoteIpAddress.MapToIPv4().ToString()
            : remoteIpAddress?.ToString() ?? IPAddress.Loopback.ToString();
        if (clientIp.Length > 45)
        {
            throw new PaymentBadRequestException(
                "Địa chỉ IP của khách hàng không hợp lệ.");
        }

        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["vnp_Command"] = "pay",
            ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND",
            ["vnp_ExpireDate"] = expiration.ToString(
                "yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_IpAddr"] = clientIp,
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = CreateOrderInfo(order.OrderCode),
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = _settings.ReturnUrl,
            ["vnp_TmnCode"] = _settings.VnpTmnCode,
            ["vnp_TxnRef"] = payment.Id.ToString("N"),
            ["vnp_Version"] = Version
        };

        var queryString = BuildEncodedQuery(parameters);
        var secureHash = ComputeSecureHash(queryString, _settings.VnpHashSecret);
        var paymentUrl = $"{_settings.PaymentUrl}?{queryString}&vnp_SecureHash={secureHash}";
        return Task.FromResult(new PaymentInitiationResult(
            paymentUrl,
            "Đã tạo phiên thanh toán VNPAY Sandbox."));
    }

    public VnPayCallbackData VerifyIpn(IQueryCollection query) =>
        VerifyCallback(query);

    public VnPayCallbackData VerifyReturn(IQueryCollection query) =>
        VerifyCallback(query);

    public Task<PaymentWebhookResult> ProcessWebhookAsync(
        PaymentEvent paymentEvent,
        CancellationToken cancellationToken) =>
        throw new PaymentBadRequestException(
            "VNPAY chỉ tiếp nhận IPN theo query string tại /api/payment/vnpay-ipn.");

    private VnPayCallbackData VerifyCallback(IQueryCollection query)
    {
        ValidateConfiguration(requireReturnUrl: false);
        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var malformed = false;
        foreach (var key in query.Keys.Where(key =>
                     key.StartsWith("vnp_", StringComparison.Ordinal)))
        {
            var values = query[key];
            if (values.Count != 1)
            {
                malformed = true;
                continue;
            }

            if (key is "vnp_SecureHash" or "vnp_SecureHashType")
            {
                continue;
            }

            parameters[key] = values[0] ?? string.Empty;
        }

        var secureHash = query["vnp_SecureHash"];
        var signatureValid = !malformed &&
            secureHash.Count == 1 &&
            ValidateSecureHash(parameters, secureHash[0], _settings.VnpHashSecret);
        var payloadJson = JsonSerializer.Serialize(parameters);
        var tmnCode = GetValue(parameters, "vnp_TmnCode");
        var txnRef = GetValue(parameters, "vnp_TxnRef");
        var amount = GetValue(parameters, "vnp_Amount");
        var transactionNo = GetValue(parameters, "vnp_TransactionNo");
        var responseCode = GetValue(parameters, "vnp_ResponseCode");
        var transactionStatus = GetValue(parameters, "vnp_TransactionStatus");
        var payloadValid =
            IsValidTmnCode(tmnCode) &&
            IsValidTxnRef(txnRef) &&
            IsValidAmount(amount) &&
            IsValidTransactionNo(transactionNo) &&
            IsTwoDigitCode(responseCode) &&
            IsTwoDigitCode(transactionStatus);

        return new VnPayCallbackData(
            signatureValid,
            payloadValid,
            string.Equals(tmnCode, _settings.VnpTmnCode, StringComparison.Ordinal),
            txnRef,
            transactionNo,
            amount,
            responseCode,
            transactionStatus,
            payloadValid ? null : "IPN thiếu hoặc có trường không hợp lệ.",
            payloadJson);
    }

    private void ValidateConfiguration(bool requireReturnUrl)
    {
        if (!TmnCodeRegex().IsMatch(_settings.VnpTmnCode) ||
            string.IsNullOrWhiteSpace(_settings.VnpHashSecret) ||
            !IsHttpsUrl(_settings.PaymentUrl) ||
            !IsHttpsUrl(_settings.IpnUrl) ||
            !string.Equals(_settings.IpnUrl, IpnUrl, StringComparison.Ordinal))
        {
            throw new PaymentGatewayUnavailableException(
                "Cấu hình VNPAY thiếu hoặc không hợp lệ. Cần vnp_TmnCode 8 ký tự, vnp_HashSecret, PaymentUrl và IpnUrl chính xác.");
        }

        if (requireReturnUrl && !IsHttpsUrl(_settings.ReturnUrl))
        {
            throw new PaymentGatewayUnavailableException(
                "Cần cấu hình VnPay:ReturnUrl là URL HTTPS hợp lệ trước khi khởi tạo thanh toán qua trình duyệt.");
        }
    }

    private static long ToVnPayAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new PaymentBadRequestException(
                "Số tiền thanh toán VNPAY phải lớn hơn 0.");
        }

        decimal minorUnits;
        try
        {
            minorUnits = checked(amount * 100m);
        }
        catch (OverflowException)
        {
            throw new PaymentBadRequestException(
                "Số tiền thanh toán vượt giới hạn của VNPAY.");
        }

        if (minorUnits != decimal.Truncate(minorUnits) ||
            minorUnits > 999_999_999_999m)
        {
            throw new PaymentBadRequestException(
                "Số tiền thanh toán không phù hợp giới hạn 12 chữ số của VNPAY.");
        }

        return decimal.ToInt64(minorUnits);
    }

    private static string CreateOrderInfo(string orderCode)
    {
        var value = $"Payment for order {orderCode}";
        var normalized = NonAsciiOrderInfoCharactersRegex()
            .Replace(value, " ")
            .Trim();
        normalized = MultipleSpacesRegex().Replace(normalized, " ");
        return normalized.Length <= 255 ? normalized : normalized[..255];
    }

    private static string BuildEncodedQuery(
        IEnumerable<KeyValuePair<string, string>> parameters) =>
        string.Join("&", parameters.Select(parameter =>
            $"{WebUtility.UrlEncode(parameter.Key)}={WebUtility.UrlEncode(parameter.Value)}"));

    private static string ComputeSecureHash(string queryString, string secret) =>
        Convert.ToHexString(HMACSHA512.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(queryString))).ToLowerInvariant();

    private static bool ValidateSecureHash(
        SortedDictionary<string, string> parameters,
        string? providedHash,
        string secret)
    {
        if (string.IsNullOrWhiteSpace(providedHash) ||
            providedHash.Length != 128)
        {
            return false;
        }

        byte[] suppliedBytes;
        try
        {
            suppliedBytes = Convert.FromHexString(providedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var canonicalQuery = BuildEncodedQuery(parameters);
        var expectedBytes = HMACSHA512.HashData(
            Encoding.UTF8.GetBytes(secret),
            Encoding.UTF8.GetBytes(canonicalQuery));
        return suppliedBytes.Length == expectedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static bool IsHttpsUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps;

    private static string? GetValue(
        IReadOnlyDictionary<string, string> parameters,
        string key) =>
        parameters.TryGetValue(key, out var value) ? value : null;

    private static bool IsValidTmnCode(string? value) =>
        value is not null && TmnCodeRegex().IsMatch(value);

    private static bool IsValidTxnRef(string? value) =>
        value is not null && value.Length is >= 1 and <= 100 &&
        TxnRefRegex().IsMatch(value);

    private static bool IsValidAmount(string? value) =>
        value is not null && value.Length is >= 1 and <= 12 &&
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) &&
        amount > 0;

    private static bool IsValidTransactionNo(string? value) =>
        value is not null && value.Length is >= 1 and <= 15 &&
        TransactionNoRegex().IsMatch(value);

    private static bool IsTwoDigitCode(string? value) =>
        value is { Length: 2 } && TwoDigitCodeRegex().IsMatch(value);

    [GeneratedRegex("^[A-Za-z0-9]{8}$", RegexOptions.CultureInvariant)]
    private static partial Regex TmnCodeRegex();

    [GeneratedRegex("^[A-Za-z0-9]{1,100}$", RegexOptions.CultureInvariant)]
    private static partial Regex TxnRefRegex();

    [GeneratedRegex("^[0-9]{1,15}$", RegexOptions.CultureInvariant)]
    private static partial Regex TransactionNoRegex();

    [GeneratedRegex("^[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex TwoDigitCodeRegex();

    [GeneratedRegex("[^A-Za-z0-9 ]", RegexOptions.CultureInvariant)]
    private static partial Regex NonAsciiOrderInfoCharactersRegex();

    [GeneratedRegex(" +", RegexOptions.CultureInvariant)]
    private static partial Regex MultipleSpacesRegex();
}
