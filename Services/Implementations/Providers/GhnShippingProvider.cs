using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations.Providers;

public sealed class GhnShippingProvider(
    HttpClient httpClient,
    IOptions<GhnSettings> options,
    IHttpContextAccessor httpContextAccessor) :
    IShippingProvider,
    IShippingFeeCalculatorService
{
    private const int LightServiceTypeId = 2;
    private const int HeavyServiceTypeId = 5;
    private const int MaximumOrderWeightGrams = 50_000;
    private const int MaximumDimensionCm = 200;
    private const int MaximumCodAmount = 50_000_000;
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly GhnSettings _settings = options.Value;

    public string ProviderName => "GHN";

    public async Task<decimal> CalculateAsync(
        ShippingFeeCalculationRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = ValidateApiSettings(requirePickupDistrict: false);
        var fromDistrictId = RequirePickupDistrictId();
        if (string.IsNullOrWhiteSpace(_settings.FromWardCode))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:FromWardCode.");
        }

        if (request.Items.Count == 0)
        {
            throw new ShippingBadRequestException(
                "Giỏ hàng phải có ít nhất một sản phẩm để tính phí GHN.");
        }

        var recipientDistrictId = ParseDistrictId(
            request.DistrictCode, "DistrictCode");
        if (string.IsNullOrWhiteSpace(request.WardCode))
        {
            throw new ShippingBadRequestException(
                "WardCode của người nhận không được để trống.");
        }

        var codValue = ToGhnInteger(request.CodValue, "Tiền thu hộ");
        ValidateCodAmount(codValue);

        var items = request.Items.Select(item =>
        {
            if (string.IsNullOrWhiteSpace(item.Name) ||
                item.Quantity <= 0 ||
                item.WeightGrams <= 0)
            {
                throw new ShippingBadRequestException(
                    "Sản phẩm phải có tên, số lượng và trọng lượng hợp lệ để tính phí GHN.");
            }

            return new GhnItem(
                item.Name.Trim(),
                item.Code.Trim(),
                item.Quantity,
                0,
                CeilingDimension(item.LengthCm),
                CeilingDimension(item.WidthCm),
                CeilingDimension(item.HeightCm),
                item.WeightGrams);
        }).ToArray();

        var totalWeight = CalculateTotalWeight(items);
        var serviceTypeId = totalWeight < 20_000
            ? LightServiceTypeId
            : HeavyServiceTypeId;
        var dimensions = ResolveParcelDimensions(
            items,
            new ShippingCreationOptions(0, "KHONGCHOXEMHANG", null, null, null));
        var response = await SendAsync<GhnFeeData>(
            HttpMethod.Post,
            "v2/shipping-order/fee",
            new GhnFeeCalculationRequest
            {
                FromDistrictId = fromDistrictId,
                FromWardCode = _settings.FromWardCode.Trim(),
                ToDistrictId = recipientDistrictId,
                ToWardCode = request.WardCode.Trim(),
                ServiceTypeId = serviceTypeId,
                Weight = totalWeight,
                Length = dimensions.Length,
                Width = dimensions.Width,
                Height = dimensions.Height,
                CodValue = codValue,
                Items = items.Select(item => new GhnFeeItem
                {
                    Name = item.Name,
                    Code = item.Code,
                    Quantity = item.Quantity,
                    Length = item.Length,
                    Width = item.Width,
                    Height = item.Height,
                    Weight = item.Weight
                }).ToArray()
            },
            cancellationToken,
            operationName: "fee");

        var total = response.Data?.Total
            ?? throw new ShippingProviderException(
                "GHN không trả về tổng phí vận chuyển.");
        if (total < 0)
        {
            throw new ShippingProviderException(
                "GHN trả về tổng phí vận chuyển không hợp lệ.");
        }

        return total;
    }

    public void ValidateCreateShipment(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options)
    {
        if (options is null)
        {
            throw new ShippingBadRequestException(
                "Thiếu thông tin bắt buộc để tạo vận đơn GHN.");
        }

        _ = ValidateApiSettings(requirePickupDistrict: true);
        ValidateSenderAddressSettings();
        var recipient = order.ShippingAddress
            ?? throw new ShippingBadRequestException(
                "Đơn hàng chưa có địa chỉ giao hàng.");
        ValidateRecipient(recipient);
        ValidateRequiredNote(options.RequiredNote);
        ValidateCodAmount(options.CodAmount);

        _ = ParseDistrictId(
            recipient.DistrictCode, "DistrictCode");
        var items = BuildItems(order);
        var totalWeight = CalculateTotalWeight(items);
        _ = ResolveParcelDimensions(items, options);
        _ = ResolveRequestedServiceType(shipment, totalWeight);

        var clientOrderCode = order.OrderCode.Trim();
        if (clientOrderCode.Length is 0 or > 50)
        {
            throw new ShippingBadRequestException(
                "Mã đơn hàng nội bộ phải dài từ 1 đến 50 ký tự để gửi GHN.");
        }
    }

    public async Task<ShippingCreationResult> CreateShipmentAsync(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateCreateShipment(shipment, order, options);
        var creationOptions = options!;
        var recipient = order.ShippingAddress;
        var clientOrderCode = order.OrderCode.Trim();
        var items = BuildItems(order);
        var totalWeight = CalculateTotalWeight(items);
        var dimensions = ResolveParcelDimensions(items, creationOptions);
        var serviceTypeId = await ResolveServiceTypeAsync(
            order, shipment, totalWeight, cancellationToken);

        var requestBody = new GhnCreateOrderRequest
        {
            PaymentTypeId = 1,
            RequiredNote = creationOptions.RequiredNote!,
            ClientOrderCode = clientOrderCode,
            ToName = recipient.ReceiverName,
            ToPhone = recipient.ReceiverPhone,
            ToAddress = FormatAddress(recipient),
            ToWardName = recipient.Ward,
            ToDistrictName = recipient.District,
            ToProvinceName = recipient.Province,
            ToDistrictId = ParseDistrictId(recipient.DistrictCode, "DistrictCode"),
            ToWardCode = recipient.WardCode?.Trim() ?? string.Empty,
            IsNewToAddress = false,
            FromAddress = _settings.FromAddress.Trim(),
            FromWardName = _settings.FromWardName.Trim(),
            FromDistrictName = _settings.FromDistrictName.Trim(),
            FromProvinceName = _settings.FromProvinceName.Trim(),
            IsNewFromAddress = false,
            CodAmount = creationOptions.CodAmount,
            ServiceTypeId = serviceTypeId,
            Weight = totalWeight,
            Length = dimensions.Length,
            Width = dimensions.Width,
            Height = dimensions.Height,
            Items = items.Select(item => new GhnCreateOrderItem
            {
                Name = item.Name,
                Code = item.Code,
                Quantity = item.Quantity,
                Price = item.Price,
                Length = item.Length,
                Width = item.Width,
                Height = item.Height,
                Weight = item.Weight
            }).ToArray()
        };

        var response = await SendAsync<GhnCreateOrderData>(
            HttpMethod.Post,
            "v2/shipping-order/create",
            requestBody,
            cancellationToken,
            requirePickupDistrict: true,
            operationName: "create");
        if (response.Data is null ||
            string.IsNullOrWhiteSpace(response.Data.OrderCode) ||
            !response.Data.TotalFee.HasValue ||
            response.Data.TotalFee.Value < 0)
        {
            throw new ShippingProviderException(
                "GHN trả về dữ liệu tạo vận đơn không hợp lệ.");
        }

        DateTime? estimatedDeliveryAt = null;
        if (response.Data.ExpectedDeliveryTime.HasValue)
        {
            estimatedDeliveryAt =
                response.Data.ExpectedDeliveryTime.Value.UtcDateTime;
        }

        return new ShippingCreationResult(
            response.Data.OrderCode,
            response.Data.OrderCode,
            estimatedDeliveryAt,
            serviceTypeId.ToString(CultureInfo.InvariantCulture),
            response.Data.TotalFee.Value);
    }

    public async Task<ShippingTrackingResult?> GetTrackingAsync(
        string trackingCode,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(trackingCode))
        {
            throw new ShippingBadRequestException(
                "Mã vận đơn GHN không được để trống.");
        }

        var query = $"?order_code={Uri.EscapeDataString(trackingCode.Trim())}";
        var response = await SendAsync<GhnOrderInfo>(
            HttpMethod.Get,
            $"v2/shipping-order/detail{query}",
            null,
            cancellationToken);
        var data = response.Data
            ?? throw new ShippingProviderException(
                "GHN không trả về thông tin vận đơn.");
        if (!string.Equals(
                data.OrderCode, trackingCode.Trim(), StringComparison.Ordinal))
        {
            throw new ShippingProviderException(
                "Mã vận đơn trong phản hồi GHN không khớp yêu cầu.");
        }

        if (string.IsNullOrWhiteSpace(data.Status) ||
            !data.UpdatedDate.HasValue)
        {
            throw new ShippingProviderException(
                "GHN trả về trạng thái hoặc thời điểm cập nhật không hợp lệ.");
        }

        return new ShippingTrackingResult(
            data.OrderCode,
            data.OrderCode,
            data.Status,
            data.Description,
            data.UpdatedDate.Value.UtcDateTime,
            TryMapStatus(data.Status, out var internalStatus)
                ? internalStatus
                : null);
    }

    public async Task<ShippingCancelResult> CancelShipmentAsync(
        Shipment shipment,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateCancelReasonCode();

        var orderCode = shipment.ProviderOrderCode;
        if (string.IsNullOrWhiteSpace(orderCode))
        {
            throw new ShippingConflictException(
                "Vận đơn GHN chưa có mã đơn để hủy.");
        }

        var response = await SendAsync<GhnCancelOrderData[]>(
            HttpMethod.Post,
            "v2/switch-status/cancel",
            new GhnCancelOrderRequest
            {
                OrderCodes = [orderCode],
                ReasonCode = _settings.CancelReasonCode.Trim()
            },
            cancellationToken);
        if (response.Data is not { Length: 1 })
        {
            throw new ShippingProviderException(
                "GHN trả về số lượng kết quả hủy vận đơn không hợp lệ.");
        }

        var result = response.Data[0];
        if (!string.Equals(
                result.OrderCode, orderCode, StringComparison.Ordinal))
        {
            throw new ShippingProviderException(
                "GHN trả về kết quả hủy vận đơn không hợp lệ.");
        }

        if (result.Result)
        {
            return new ShippingCancelResult(Cancelled: true);
        }

        var currentTracking = await GetTrackingAsync(
            orderCode, cancellationToken);
        return new ShippingCancelResult(
            Cancelled: currentTracking?.InternalStatus == ShipmentStatus.Cancelled);
    }

    public Task<ShippingWebhookResult> ProcessWebhookAsync(
        JsonElement payload,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateWebhookSecret();

        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ShippingBadRequestException(
                "Payload callback GHN phải là một JSON object.");
        }

        var providerOrderCode = ReadRequiredString(payload, "OrderCode");
        var clientOrderCode = ReadRequiredString(payload, "ClientOrderCode");
        var eventType = ReadRequiredString(payload, "Type").ToLowerInvariant();
        if (!IsSupportedEventType(eventType))
        {
            throw new ShippingBadRequestException(
                "Loại sự kiện callback GHN không được hỗ trợ.");
        }

        var shopId = ReadRequiredInt32(payload, "ShopID");
        if (shopId != _settings.ShopId)
        {
            throw new UnauthorizedAccessException(
                "Callback GHN không thuộc ShopId đã cấu hình.");
        }

        var providerStatus = ReadPresentString(payload, "Status");
        var occurredAt = ReadRequiredDateTime(payload, "Time");
        var description = ReadOptionalString(payload, "Description");
        ShipmentStatus? internalStatus = null;
        if (eventType is "create" or "switch_status")
        {
            if (string.IsNullOrWhiteSpace(providerStatus) ||
                !TryMapStatus(providerStatus, out var mappedStatus))
            {
                throw new ShippingBadRequestException(
                    "Trạng thái vận đơn trong callback GHN không được hỗ trợ.");
            }

            internalStatus = mappedStatus;
        }

        return Task.FromResult(new ShippingWebhookResult(
            providerOrderCode,
            clientOrderCode,
            eventType,
            $"{ProviderName}:{eventType}:{providerStatus}",
            description,
            occurredAt,
            internalStatus,
            eventType == "update_fee"
                ? ReadRequiredInt32(payload, "TotalFee")
                : null));
    }

    private async Task<int> ResolveServiceTypeAsync(
        Order order,
        Shipment shipment,
        int totalWeight,
        CancellationToken cancellationToken)
    {
        var recipientDistrictId = ParseDistrictId(
            order.ShippingAddress.DistrictCode, "DistrictCode");
        var expectedTypeId = ResolveRequestedServiceType(shipment, totalWeight);

        var response = await SendAsync<GhnAvailableService[]>(
            HttpMethod.Post,
            "v2/shipping-order/available-services",
            new GhnAvailableServicesRequest
            {
                ShopId = RequireShopId(),
                FromDistrict = RequirePickupDistrictId(),
                ToDistrict = recipientDistrictId
            },
            cancellationToken,
            requirePickupDistrict: true,
            operationName: "available-services");
        if (response.Data is null ||
            !response.Data.Any(service => service.ServiceTypeId == expectedTypeId))
        {
            throw new ShippingProviderException(
                $"GHN không cung cấp service_type_id {expectedTypeId} cho tuyến này.");
        }

        return expectedTypeId;
    }

    private static int ResolveRequestedServiceType(
        Shipment shipment,
        int totalWeight)
    {
        var expectedTypeId = totalWeight < 20_000
            ? LightServiceTypeId
            : HeavyServiceTypeId;
        if (!string.IsNullOrWhiteSpace(shipment.ServiceCode) &&
            (!int.TryParse(
                shipment.ServiceCode,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var requestedTypeId) ||
             requestedTypeId != expectedTypeId))
        {
            throw new ShippingBadRequestException(
                $"ServiceCode phải khớp service_type_id {expectedTypeId} theo trọng lượng đơn.");
        }

        return expectedTypeId;
    }

    private async Task<GhnEnvelope<TData>> SendAsync<TData>(
        HttpMethod method,
        string relativeUri,
        object? body,
        CancellationToken cancellationToken,
        bool requirePickupDistrict = false,
        string? operationName = null)
    {
        var baseUri = ValidateApiSettings(requirePickupDistrict);
        using var request = new HttpRequestMessage(
            method, new Uri(baseUri, relativeUri));
        request.Headers.TryAddWithoutValidation("Token", _settings.ApiToken.Trim());
        request.Headers.TryAddWithoutValidation(
            "ShopId", RequireShopId().ToString(CultureInfo.InvariantCulture));
        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body, JsonOptions),
                Encoding.UTF8,
                "application/json");
        }

        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ShippingProviderException(
                "GHN không phản hồi trước thời hạn yêu cầu.");
        }
        catch (HttpRequestException)
        {
            throw new ShippingProviderException(
                "Không thể kết nối đến GHN Sandbox.");
        }

        using (httpResponse)
        {
            var responseBody = await httpResponse.Content.ReadAsStringAsync(
                cancellationToken);
            GhnEnvelope<TData> envelope;
            try
            {
                envelope = JsonSerializer.Deserialize<GhnEnvelope<TData>>(
                    responseBody, JsonOptions)
                    ?? throw new JsonException("Empty GHN response.");
            }
            catch (JsonException)
            {
                throw new ShippingProviderException(
                    "GHN trả về phản hồi JSON không hợp lệ.");
            }

            if (!httpResponse.IsSuccessStatusCode)
            {
                var errorDetail = !string.IsNullOrWhiteSpace(envelope.CodeMessageValue)
                    ? envelope.CodeMessageValue
                    : !string.IsNullOrWhiteSpace(envelope.Message)
                        ? envelope.Message
                        : null;

                if (httpResponse.StatusCode == HttpStatusCode.BadRequest ||
                    envelope.Code == StatusCodes.Status400BadRequest)
                {
                    throw new ShippingBadRequestException(
                        errorDetail is not null
                            ? $"GHN từ chối yêu cầu vận chuyển" +
                              (operationName is null ? string.Empty : $" tại {operationName}") +
                              $": {errorDetail}"
                            : "GHN từ chối yêu cầu vận chuyển (HTTP 400).");
                }

                throw new ShippingProviderException(
                    errorDetail is not null
                        ? $"GHN trả về HTTP {(int)httpResponse.StatusCode}: {errorDetail}"
                        : $"GHN trả về HTTP {(int)httpResponse.StatusCode}.");
            }

            if (envelope.Code != StatusCodes.Status200OK)
            {
                var errorDetail = !string.IsNullOrWhiteSpace(envelope.CodeMessageValue)
                    ? envelope.CodeMessageValue
                    : !string.IsNullOrWhiteSpace(envelope.Message)
                        ? envelope.Message
                        : null;

                if (envelope.Code == StatusCodes.Status400BadRequest)
                {
                    throw new ShippingBadRequestException(
                        errorDetail is not null
                            ? $"GHN từ chối dữ liệu vận chuyển" +
                              (operationName is null ? string.Empty : $" tại {operationName}") +
                              $": {errorDetail}"
                            : "GHN từ chối dữ liệu vận chuyển.");
                }

                throw new ShippingProviderException(
                    errorDetail is not null
                        ? $"GHN trả về mã lỗi {envelope.Code}: {errorDetail}"
                        : $"GHN trả về mã lỗi {envelope.Code?.ToString(CultureInfo.InvariantCulture) ?? "không xác định"}.");
            }

            return envelope;
        }
    }

    private Uri ValidateApiSettings(bool requirePickupDistrict)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiToken))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:ApiToken.");
        }

        _ = RequireShopId();
        if (requirePickupDistrict)
        {
            _ = RequirePickupDistrictId();
        }

        if (!Uri.TryCreate(_settings.ApiBaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(
                baseUri.Host,
                "dev-online-gateway.ghn.vn",
                StringComparison.OrdinalIgnoreCase) ||
            baseUri.AbsolutePath.TrimEnd('/') != "/shiip/public-api" ||
            !string.IsNullOrEmpty(baseUri.UserInfo) ||
            !string.IsNullOrEmpty(baseUri.Query) ||
            !string.IsNullOrEmpty(baseUri.Fragment))
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:ApiBaseUrl phải là URL HTTPS hợp lệ của GHN.");
        }

        var normalized = baseUri.AbsoluteUri.EndsWith(
            "/", StringComparison.Ordinal)
            ? baseUri.AbsoluteUri
            : $"{baseUri.AbsoluteUri}/";
        return new Uri(normalized, UriKind.Absolute);
    }

    private int RequireShopId()
    {
        if (!_settings.ShopId.HasValue || _settings.ShopId.Value <= 0)
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:ShopId phải là số nguyên dương.");
        }

        return _settings.ShopId.Value;
    }

    private int RequirePickupDistrictId()
    {
        if (!_settings.PickupDistrictId.HasValue ||
            _settings.PickupDistrictId.Value <= 0)
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:PickupDistrictId phải là GHN DistrictID dương của kho gửi.");
        }

        return _settings.PickupDistrictId.Value;
    }

    private void ValidateSenderAddressSettings()
    {
        if (string.IsNullOrWhiteSpace(_settings.FromAddress))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:FromAddress.");
        }

        if (string.IsNullOrWhiteSpace(_settings.FromWardName))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:FromWardName.");
        }

        if (string.IsNullOrWhiteSpace(_settings.FromDistrictName))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:FromDistrictName.");
        }

        if (string.IsNullOrWhiteSpace(_settings.FromProvinceName))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:FromProvinceName.");
        }
    }

    private void ValidateWebhookSecret()
    {
        if (string.IsNullOrWhiteSpace(_settings.WebhookSecret))
        {
            throw new ShippingProviderUnavailableException(
                "Thiếu cấu hình Ghn:WebhookSecret.");
        }

        var expected = Encoding.UTF8.GetBytes(_settings.WebhookSecret);
        if (expected.Length < 32)
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:WebhookSecret cần có ít nhất 32 byte và phải khớp custom header trong GHN Webhook.");
        }

        var headerName = _settings.WebhookHeaderName;
        if (string.IsNullOrWhiteSpace(headerName))
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:WebhookHeaderName phải được cấu hình.");
        }

        var request = httpContextAccessor.HttpContext?.Request
            ?? throw new InvalidOperationException(
                "Không thể đọc header xác thực callback GHN.");
        var supplied = Encoding.UTF8.GetBytes(request.Headers[headerName].ToString());
        var expectedHash = SHA256.HashData(expected);
        var suppliedHash = SHA256.HashData(supplied);
        if (!CryptographicOperations.FixedTimeEquals(
                suppliedHash, expectedHash))
        {
            throw new UnauthorizedAccessException(
                "Callback GHN thiếu hoặc có custom header không hợp lệ.");
        }

        if (!_settings.ShopId.HasValue || _settings.ShopId.Value <= 0)
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:ShopId phải được cấu hình để xác thực callback GHN.");
        }
    }

    private void ValidateCancelReasonCode()
    {
        _ = ValidateApiSettings(requirePickupDistrict: false);
        if (string.IsNullOrWhiteSpace(_settings.CancelReasonCode) ||
            _settings.CancelReasonCode.Trim() is not (
                "GHN-CO001" or "GHN-CO002" or "GHN-CO003" or
                "GHN-CANCEL-OTHER"))
        {
            throw new ShippingProviderUnavailableException(
                "Ghn:CancelReasonCode phải là mã hủy GHN được hỗ trợ.");
        }
    }

    private static GhnItem[] BuildItems(Order order)
    {
        if (order.Items.Count == 0)
        {
            throw new ShippingBadRequestException(
                "Đơn hàng không có sản phẩm để tạo vận đơn GHN.");
        }

        return order.Items.Select(item =>
        {
            var variant = item.Variant;
            if (variant is null ||
                item.Quantity <= 0 ||
                variant.WeightGrams <= 0 ||
                variant.LengthCm <= 0 ||
                variant.WidthCm <= 0 ||
                variant.HeightCm <= 0)
            {
                throw new ShippingBadRequestException(
                    $"Sản phẩm '{item.SkuSnapshot}' thiếu số lượng, trọng lượng hoặc kích thước hợp lệ.");
            }

            var unitPrice = ToGhnInteger(item.UnitPrice, "đơn giá sản phẩm");
            return new GhnItem(
                string.IsNullOrWhiteSpace(item.ProductNameSnapshot)
                    ? item.SkuSnapshot
                    : item.ProductNameSnapshot,
                item.SkuSnapshot,
                item.Quantity,
                unitPrice,
                CeilingDimension(variant.LengthCm),
                CeilingDimension(variant.WidthCm),
                CeilingDimension(variant.HeightCm),
                variant.WeightGrams);
        }).ToArray();
    }

    private static int CalculateTotalWeight(IReadOnlyCollection<GhnItem> items)
    {
        var totalWeight = items.Aggregate(
            0L,
            (total, item) => checked(total + (long)item.Weight * item.Quantity));
        if (totalWeight is < 1 or > MaximumOrderWeightGrams)
        {
            throw new ShippingBadRequestException(
                $"Tổng khối lượng phải nằm trong khoảng 1 đến {MaximumOrderWeightGrams} gram.");
        }

        return checked((int)totalWeight);
    }

    private static ParcelDimensions ResolveParcelDimensions(
        IReadOnlyCollection<GhnItem> items,
        ShippingCreationOptions options)
    {
        var suppliedDimensions = new[]
        {
            options.ParcelLengthCm,
            options.ParcelWidthCm,
            options.ParcelHeightCm
        };
        if (suppliedDimensions.Any(value => value.HasValue) &&
            suppliedDimensions.Any(value => !value.HasValue))
        {
            throw new ShippingBadRequestException(
                "Khi nhập kích thước kiện, phải nhập đủ chiều dài, rộng và cao.");
        }

        if (suppliedDimensions.All(value => value.HasValue))
        {
            var dimensions = new ParcelDimensions(
                options.ParcelLengthCm!.Value,
                options.ParcelWidthCm!.Value,
                options.ParcelHeightCm!.Value);
            ValidateDimensions(dimensions);
            return dimensions;
        }

        var candidates = new[]
        {
            new ParcelDimensions(
                SumDimension(items, static item => item.Length),
                MaxDimension(items, static item => item.Width),
                MaxDimension(items, static item => item.Height)),
            new ParcelDimensions(
                MaxDimension(items, static item => item.Length),
                SumDimension(items, static item => item.Width),
                MaxDimension(items, static item => item.Height)),
            new ParcelDimensions(
                MaxDimension(items, static item => item.Length),
                MaxDimension(items, static item => item.Width),
                SumDimension(items, static item => item.Height))
        };
        var selected = candidates
            .OrderBy(dimensions => (long)dimensions.Length *
                                   dimensions.Width *
                                   dimensions.Height)
            .First();
        ValidateDimensions(selected);
        return selected;
    }

    private static int SumDimension(
        IEnumerable<GhnItem> items,
        Func<GhnItem, int> selector)
    {
        var value = items.Aggregate(
            0L,
            (total, item) => checked(
                total + (long)selector(item) * item.Quantity));
        return value > int.MaxValue
            ? throw new ShippingBadRequestException(
                "Kích thước kiện vượt giới hạn cho phép.")
            : (int)value;
    }

    private static int MaxDimension(
        IEnumerable<GhnItem> items,
        Func<GhnItem, int> selector) =>
        items.Max(selector);

    private static void ValidateDimensions(ParcelDimensions dimensions)
    {
        if (dimensions.Length is < 1 or > MaximumDimensionCm ||
            dimensions.Width is < 1 or > MaximumDimensionCm ||
            dimensions.Height is < 1 or > MaximumDimensionCm)
        {
            throw new ShippingBadRequestException(
                $"Mỗi chiều kiện hàng phải nằm trong khoảng 1 đến {MaximumDimensionCm} cm.");
        }
    }

    private static int CeilingDimension(decimal value)
    {
        var rounded = decimal.Ceiling(value);
        if (rounded is < 1 or > MaximumDimensionCm)
        {
            throw new ShippingBadRequestException(
                $"Kích thước sản phẩm phải nằm trong khoảng 1 đến {MaximumDimensionCm} cm.");
        }

        return decimal.ToInt32(rounded);
    }

    private static void ValidateRecipient(
        OrderShippingAddress recipient)
    {
        if (string.IsNullOrWhiteSpace(recipient.ReceiverName) ||
            string.IsNullOrWhiteSpace(recipient.ReceiverPhone) ||
            string.IsNullOrWhiteSpace(recipient.AddressLine) ||
            string.IsNullOrWhiteSpace(recipient.Province) ||
            string.IsNullOrWhiteSpace(recipient.District) ||
            string.IsNullOrWhiteSpace(recipient.Ward) ||
            string.IsNullOrWhiteSpace(recipient.DistrictCode) ||
            string.IsNullOrWhiteSpace(recipient.WardCode))
        {
            throw new ShippingBadRequestException(
                "Địa chỉ giao hàng thiếu tên, số điện thoại hoặc thông tin phường/quận/tỉnh.");
        }

        if (!int.TryParse(
                recipient.DistrictCode,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var districtId) ||
            districtId <= 0)
        {
            throw new ShippingBadRequestException(
                "DistrictCode phải là GHN DistrictID dương.");
        }

    }

    private static void ValidateRequiredNote(string? requiredNote)
    {
        if (requiredNote is not (
                "KHONGCHOXEMHANG" or
                "CHOXEMHANGKHONGTHU" or
                "CHOTHUHANG"))
        {
            throw new ShippingBadRequestException(
                "RequiredNote phải là một giá trị giao hàng GHN hỗ trợ.");
        }
    }

    private static void ValidateCodAmount(int codAmount)
    {
        if (codAmount is < 0 or > MaximumCodAmount)
        {
            throw new ShippingBadRequestException(
                $"Tiền thu hộ phải nằm trong khoảng 0 đến {MaximumCodAmount} đồng.");
        }
    }

    private static int ParseDistrictId(string value, string fieldName)
    {
        if (!int.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var districtId) ||
            districtId <= 0)
        {
            throw new ShippingBadRequestException(
                $"{fieldName} phải là GHN DistrictID dương.");
        }

        return districtId;
    }

    private static int ToGhnInteger(decimal value, string fieldName)
    {
        if (value < 0 || value != decimal.Truncate(value) ||
            value > int.MaxValue)
        {
            throw new ShippingBadRequestException(
                $"{fieldName} phải là số nguyên không âm trong giới hạn GHN.");
        }

        return decimal.ToInt32(value);
    }

    private static string FormatAddress(
        OrderShippingAddress address) =>
        string.Join(
            ", ",
            new[]
            {
                address.AddressLine.Trim(),
                address.Ward.Trim(),
                address.District.Trim(),
                address.Province.Trim()
            });

    private static bool IsSupportedEventType(string eventType) =>
        eventType is "create" or "switch_status" or "update_weight" or
            "update_cod" or "update_fee" or "update_payment_type" or
            "cod" or "update_partial_return";

    private static bool TryMapStatus(
        string status,
        out ShipmentStatus internalStatus)
    {
        internalStatus = status.ToLowerInvariant() switch
        {
            "ready_to_pick" or "picking" or "money_collect_picking" =>
                ShipmentStatus.ReadyForPickup,
            "picked" => ShipmentStatus.PickedUp,
            "storing" or "sorting" or "transporting" =>
                ShipmentStatus.InTransit,
            "delivering" or "money_collect_delivering" =>
                ShipmentStatus.Delivering,
            "delivered" => ShipmentStatus.Delivered,
            "delivery_fail" or "exception" or "lost" or "damage" or "scrap" =>
                ShipmentStatus.DeliveryFailed,
            "waiting_to_return" or "return" or "return_transporting" or
                "return_sorting" or "returning" or "return_fail" =>
                ShipmentStatus.Returning,
            "returned" => ShipmentStatus.Returned,
            "cancel" => ShipmentStatus.Cancelled,
            _ => (ShipmentStatus)(-1)
        };
        return Enum.IsDefined(internalStatus);
    }

    private static string ReadRequiredString(
        JsonElement payload,
        string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(property.GetString()))
        {
            throw new ShippingBadRequestException(
                $"Payload callback GHN thiếu trường '{propertyName}'.");
        }

        return property.GetString()!.Trim();
    }

    private static string? ReadOptionalString(
        JsonElement payload,
        string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property) ||
            property.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return property.ValueKind == JsonValueKind.String
            ? property.GetString()?.Trim()
            : throw new ShippingBadRequestException(
                $"Trường '{propertyName}' trong callback GHN phải là chuỗi.");
    }

    private static string ReadPresentString(
        JsonElement payload,
        string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            throw new ShippingBadRequestException(
                $"Payload callback GHN thiếu trường chuỗi '{propertyName}'.");
        }

        return property.GetString()?.Trim() ?? string.Empty;
    }

    private static int ReadRequiredInt32(
        JsonElement payload,
        string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.Number ||
            !property.TryGetInt32(out var value))
        {
            throw new ShippingBadRequestException(
                $"Payload callback GHN thiếu trường số nguyên '{propertyName}'.");
        }

        return value;
    }

    private static DateTime ReadRequiredDateTime(
        JsonElement payload,
        string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String ||
            !property.TryGetDateTimeOffset(out var value))
        {
            throw new ShippingBadRequestException(
                $"Payload callback GHN thiếu thời điểm ISO 8601 hợp lệ '{propertyName}'.");
        }

        return value.UtcDateTime;
    }

    private sealed record GhnEnvelope<TData>(
        [property: JsonPropertyName("code")] int? Code,
        [property: JsonPropertyName("message")] string? Message,
        [property: JsonPropertyName("code_message_value")] string? CodeMessageValue,
        [property: JsonPropertyName("data")] TData? Data);

    private sealed class GhnCreateOrderRequest
    {
        [JsonPropertyName("from_address")]
        public string FromAddress { get; init; } = string.Empty;

        [JsonPropertyName("from_ward_name")]
        public string FromWardName { get; init; } = string.Empty;

        [JsonPropertyName("from_district_name")]
        public string FromDistrictName { get; init; } = string.Empty;

        [JsonPropertyName("from_province_name")]
        public string FromProvinceName { get; init; } = string.Empty;

        [JsonPropertyName("is_new_from_address")]
        public bool IsNewFromAddress { get; init; }

        [JsonPropertyName("payment_type_id")]
        public int PaymentTypeId { get; init; }

        [JsonPropertyName("required_note")]
        public string RequiredNote { get; init; } = string.Empty;

        [JsonPropertyName("client_order_code")]
        public string ClientOrderCode { get; init; } = string.Empty;

        [JsonPropertyName("to_name")]
        public string ToName { get; init; } = string.Empty;

        [JsonPropertyName("to_phone")]
        public string ToPhone { get; init; } = string.Empty;

        [JsonPropertyName("to_address")]
        public string ToAddress { get; init; } = string.Empty;

        [JsonPropertyName("to_ward_name")]
        public string ToWardName { get; init; } = string.Empty;

        [JsonPropertyName("to_district_name")]
        public string ToDistrictName { get; init; } = string.Empty;

        [JsonPropertyName("to_province_name")]
        public string ToProvinceName { get; init; } = string.Empty;

        [JsonPropertyName("to_district_id")]
        public int ToDistrictId { get; init; }

        [JsonPropertyName("to_ward_code")]
        public string ToWardCode { get; init; } = string.Empty;

        [JsonPropertyName("is_new_to_address")]
        public bool IsNewToAddress { get; init; }

        [JsonPropertyName("cod_amount")]
        public int CodAmount { get; init; }

        [JsonPropertyName("service_type_id")]
        public int ServiceTypeId { get; init; }

        [JsonPropertyName("weight")]
        public int Weight { get; init; }

        [JsonPropertyName("length")]
        public int Length { get; init; }

        [JsonPropertyName("width")]
        public int Width { get; init; }

        [JsonPropertyName("height")]
        public int Height { get; init; }

        [JsonPropertyName("items")]
        public IReadOnlyList<GhnCreateOrderItem> Items { get; init; } =
            Array.Empty<GhnCreateOrderItem>();
    }

    private sealed class GhnCreateOrderItem
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("code")]
        public string Code { get; init; } = string.Empty;

        [JsonPropertyName("quantity")]
        public int Quantity { get; init; }

        [JsonPropertyName("price")]
        public int Price { get; init; }

        [JsonPropertyName("length")]
        public int Length { get; init; }

        [JsonPropertyName("width")]
        public int Width { get; init; }

        [JsonPropertyName("height")]
        public int Height { get; init; }

        [JsonPropertyName("weight")]
        public int Weight { get; init; }
    }

    private sealed class GhnAvailableServicesRequest
    {
        [JsonPropertyName("shop_id")]
        public int ShopId { get; init; }

        [JsonPropertyName("from_district")]
        public int FromDistrict { get; init; }

        [JsonPropertyName("to_district")]
        public int ToDistrict { get; init; }
    }

    private sealed record GhnAvailableService(
        [property: JsonPropertyName("service_type_id")] int ServiceTypeId);

    private sealed record GhnCreateOrderData(
        [property: JsonPropertyName("order_code")] string? OrderCode,
        [property: JsonPropertyName("total_fee")] int? TotalFee,
        [property: JsonPropertyName("expected_delivery_time")] DateTimeOffset? ExpectedDeliveryTime);

    private sealed class GhnFeeCalculationRequest
    {
        [JsonPropertyName("from_district_id")]
        public int FromDistrictId { get; init; }

        [JsonPropertyName("from_ward_code")]
        public string FromWardCode { get; init; } = string.Empty;

        [JsonPropertyName("to_district_id")]
        public int ToDistrictId { get; init; }

        [JsonPropertyName("to_ward_code")]
        public string ToWardCode { get; init; } = string.Empty;

        [JsonPropertyName("service_type_id")]
        public int ServiceTypeId { get; init; }

        [JsonPropertyName("weight")]
        public int Weight { get; init; }

        [JsonPropertyName("length")]
        public int Length { get; init; }

        [JsonPropertyName("width")]
        public int Width { get; init; }

        [JsonPropertyName("height")]
        public int Height { get; init; }

        [JsonPropertyName("cod_value")]
        public int CodValue { get; init; }

        [JsonPropertyName("items")]
        public IReadOnlyList<GhnFeeItem> Items { get; init; } =
            Array.Empty<GhnFeeItem>();
    }

    private sealed class GhnFeeItem
    {
        [JsonPropertyName("name")]
        public string Name { get; init; } = string.Empty;

        [JsonPropertyName("code")]
        public string Code { get; init; } = string.Empty;

        [JsonPropertyName("quantity")]
        public int Quantity { get; init; }

        [JsonPropertyName("length")]
        public int Length { get; init; }

        [JsonPropertyName("width")]
        public int Width { get; init; }

        [JsonPropertyName("height")]
        public int Height { get; init; }

        [JsonPropertyName("weight")]
        public int Weight { get; init; }
    }

    private sealed record GhnFeeData(
        [property: JsonPropertyName("total")] int? Total);

    private sealed class GhnCancelOrderRequest
    {
        [JsonPropertyName("order_codes")]
        public IReadOnlyList<string> OrderCodes { get; init; } =
            Array.Empty<string>();

        [JsonPropertyName("reason_code")]
        public string ReasonCode { get; init; } = string.Empty;
    }

    private sealed record GhnCancelOrderData(
        [property: JsonPropertyName("order_code")] string OrderCode,
        [property: JsonPropertyName("result")] bool Result,
        [property: JsonPropertyName("message")] string? Message);

    private sealed record GhnOrderInfo(
        [property: JsonPropertyName("order_code")] string OrderCode,
        [property: JsonPropertyName("status")] string Status,
        [property: JsonPropertyName("updated_date")] DateTimeOffset? UpdatedDate,
        [property: JsonPropertyName("leadtime")] DateTimeOffset? LeadTime,
        [property: JsonPropertyName("description")] string? Description);

    private sealed record GhnItem(
        string Name,
        string Code,
        int Quantity,
        int Price,
        int Length,
        int Width,
        int Height,
        int Weight);

    private sealed record ParcelDimensions(int Length, int Width, int Height);
}
