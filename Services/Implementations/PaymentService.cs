using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using TechStoreWebApi.DTOs.Payment;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class PaymentService(
    IPaymentRepository repository,
    ICurrentUserService currentUserService,
    IEnumerable<IPaymentGatewayProvider> gatewayProviders,
    IShippingFeeCalculatorService shippingFeeCalculator,
    IVnPayPaymentProvider vnPayProvider,
    IHttpContextAccessor httpContextAccessor) : IPaymentService
{
    private readonly IReadOnlyDictionary<string, IPaymentGatewayProvider> _providers =
        gatewayProviders.ToDictionary(
            provider => provider.ProviderName,
            StringComparer.OrdinalIgnoreCase);

    public Task<PaymentInitiationResponse> InitiateAsync(
        InitiatePaymentRequest request, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var order = await repository.GetOrderTrackedAsync(request.OrderId, ct);
            if (order is null || order.CustomerId != userId)
            {
                throw new PaymentNotFoundException("Không tìm thấy đơn hàng.");
            }

            if (order.Status != OrderStatus.PendingPayment)
            {
                throw new PaymentConflictException(
                    "Chỉ có thể thanh toán đơn hàng đang chờ thanh toán.");
            }

            var now = DateTime.UtcNow;
            if (order.PaymentExpiresAt.HasValue && order.PaymentExpiresAt.Value <= now)
            {
                throw new PaymentConflictException("Đơn hàng đã hết hạn thanh toán.");
            }

            var providerName = request.Method switch
            {
                PaymentMethod.Cod => "COD",
                PaymentMethod.Online => "VNPAY",
                _ => throw new PaymentBadRequestException("Phương thức thanh toán không hợp lệ.")
            };
            if (!_providers.TryGetValue(providerName, out var provider))
            {
                throw new PaymentGatewayUnavailableException(
                    $"Chưa đăng ký provider thanh toán {providerName}.");
            }

            foreach (var pendingPayment in order.Payments.Where(
                         payment => payment.Status == PaymentStatus.Pending))
            {
                pendingPayment.Status = PaymentStatus.Expired;
                pendingPayment.UpdatedAt = now;
                await repository.AddEventAsync(new PaymentEvent
                {
                    Id = Guid.NewGuid(),
                    PaymentId = pendingPayment.Id,
                    ProviderEventId = $"PAYMENT-SESSION-RESTARTED:{Guid.NewGuid():N}",
                    EventType = "PAYMENT_SESSION_RESTARTED",
                    SignatureValid = false,
                    ProcessingStatus = "SUPERSEDED",
                    PayloadJson = JsonSerializer.Serialize(new
                    {
                        message = "Khách hàng khởi tạo lại phiên thanh toán",
                        initiatedByUserId = userId,
                        replacementMethod = request.Method.ToString(),
                        occurredAtUtc = now
                    }),
                    ReceivedAt = now,
                    ProcessedAt = now
                }, ct);
            }

            var shippingFee = request.Method == PaymentMethod.Cod
                ? await CalculateCodShippingFeeAsync(order, ct)
                : await shippingFeeCalculator.CalculateAsync(
                    CreateShippingFeeRequest(order, codValue: 0m), ct);
            if (shippingFee < 0)
            {
                throw new PaymentConflictException(
                    "GHN trả về phí vận chuyển không hợp lệ.");
            }

            order.ShippingFee = shippingFee;
            order.GrandTotal = checked(
                order.Subtotal - order.DiscountTotal + shippingFee);
            if (order.GrandTotal < 0)
            {
                throw new PaymentConflictException(
                    "Tổng tiền đơn hàng sau khi tính phí GHN không hợp lệ.");
            }
            order.UpdatedAt = now;

            var payment = new Payment
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Method = request.Method,
                Provider = provider.ProviderName,
                Status = PaymentStatus.Pending,
                Amount = order.GrandTotal,
                PaymentReference = CreatePaymentReference(provider.ProviderName, now),
                ExpiresAt = request.Method == PaymentMethod.Cod
                    ? null
                    : order.PaymentExpiresAt,
                CreatedAt = now,
                UpdatedAt = now
            };

            var httpContext = httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException("Không tìm thấy HTTP context hiện tại.");
            var initiation = await provider.CreatePaymentUrlAsync(
                payment, order, httpContext, ct);

            if (request.Method == PaymentMethod.Cod)
            {
                order.Status = OrderStatus.Confirmed;
                order.ConfirmedAt = now;
                order.UpdatedAt = now;
                order.StatusHistories.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    FromStatus = OrderStatus.PendingPayment,
                    ToStatus = OrderStatus.Confirmed,
                    ChangedByUserId = userId,
                    Source = "SYSTEM",
                    Note = "Đơn hàng được xác nhận sau khi chọn thanh toán COD.",
                    CreatedAt = now
                });
            }

            await repository.AddPaymentAsync(payment, ct);
            await repository.SaveChangesAsync(ct);
            return new PaymentInitiationResponse(
                ToResponse(payment),
                initiation.PaymentUrl,
                initiation.Message);
        }, cancellationToken);

    private async Task<decimal> CalculateCodShippingFeeAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var codValue = order.GrandTotal;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var shippingFee = await shippingFeeCalculator.CalculateAsync(
                CreateShippingFeeRequest(order, codValue), cancellationToken);
            if (shippingFee < 0)
            {
                throw new PaymentConflictException(
                    "GHN trả về phí vận chuyển không hợp lệ.");
            }

            var calculatedGrandTotal = checked(
                order.Subtotal - order.DiscountTotal + shippingFee);
            if (calculatedGrandTotal == codValue)
            {
                return shippingFee;
            }

            codValue = calculatedGrandTotal;
        }

        throw new PaymentConflictException(
            "Không thể ổn định số tiền COD theo phí GHN. Vui lòng thử lại.");
    }

    private static ShippingFeeCalculationRequest CreateShippingFeeRequest(
        Order order,
        decimal codValue)
    {
        var address = order.ShippingAddress
            ?? throw new PaymentConflictException(
                "Đơn hàng chưa có địa chỉ giao hàng để tính phí GHN.");
        var items = order.Items.Select(item =>
        {
            var variant = item.Variant
                ?? throw new PaymentConflictException(
                    $"Không tìm thấy thông tin vận chuyển cho sản phẩm '{item.SkuSnapshot}'.");
            return new ShippingFeeItem(
                item.ProductNameSnapshot,
                item.SkuSnapshot,
                item.Quantity,
                variant.WeightGrams,
                variant.LengthCm,
                variant.WidthCm,
                variant.HeightCm);
        }).ToArray();

        return new ShippingFeeCalculationRequest(
            address.ProvinceCode,
            address.DistrictCode,
            address.WardCode,
            items,
            codValue);
    }

    public async Task<IReadOnlyList<PaymentResponse>> GetForOrderAsync(
        Guid orderId, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        IReadOnlyList<Payment> payments;
        if (IsAdministrator())
        {
            payments = await repository.GetForOrderAsync(orderId, cancellationToken);
            if (payments.Count == 0 &&
                !await repository.OrderExistsAsync(orderId, cancellationToken))
            {
                throw new PaymentNotFoundException("Không tìm thấy đơn hàng.");
            }
        }
        else
        {
            if (await repository.GetOrderForCustomerAsync(
                    orderId, userId, cancellationToken) is null)
            {
                throw new PaymentNotFoundException("Không tìm thấy đơn hàng.");
            }

            payments = await repository.GetForCustomerOrderAsync(
                orderId, userId, cancellationToken);
        }

        return payments.Select(ToResponse).ToArray();
    }

    public async Task<PaymentDetailResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        EnsureAdministrator();
        var payment = await repository.GetByIdWithEventsAsync(id, cancellationToken);
        return payment is null ? null : ToDetailResponse(payment);
    }

    public Task<PaymentResponse> ConfirmCodCollectedAsync(
        Guid id,
        ConfirmCodPaymentRequest request,
        CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            EnsureAdministratorOrShipper();
            var payment = await repository.GetTrackedByIdAsync(id, ct)
                ?? throw new PaymentNotFoundException("Không tìm thấy giao dịch thanh toán.");
            if (payment.Method != PaymentMethod.Cod ||
                !string.Equals(payment.Provider, "COD", StringComparison.OrdinalIgnoreCase))
            {
                throw new PaymentConflictException(
                    "Chỉ giao dịch COD mới được xác nhận đã thu tiền.");
            }

            if (payment.Status == PaymentStatus.Paid)
            {
                return ToResponse(payment);
            }

            if (payment.Status != PaymentStatus.Pending ||
                payment.Order.Status != OrderStatus.Delivered)
            {
                throw new PaymentConflictException(
                    "Chỉ có thể xác nhận thu tiền COD khi đơn hàng đã giao thành công.");
            }

            var now = DateTime.UtcNow;
            var userId = RequireUserId();
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = now;
            payment.UpdatedAt = now;
            await repository.AddEventAsync(new PaymentEvent
            {
                Id = Guid.NewGuid(),
                PaymentId = payment.Id,
                ProviderEventId = $"COD-COLLECTED:{payment.Id}:{Guid.NewGuid():N}",
                EventType = "COD_COLLECTED",
                SignatureValid = false,
                ProcessingStatus = "MANUALLY_CONFIRMED",
                PayloadJson = JsonSerializer.Serialize(new
                {
                    request.Note,
                    confirmedByUserId = userId,
                    confirmedAtUtc = now
                }),
                ReceivedAt = now,
                ProcessedAt = now
            }, ct);
            await repository.SaveChangesAsync(ct);
            return ToResponse(payment);
        }, cancellationToken);

    public Task<PaymentWebhookResponse> ProcessWebhookAsync(
        string providerName,
        JsonElement payload,
        CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            if (!_providers.TryGetValue(providerName, out var provider))
            {
                throw new PaymentNotFoundException("Không tìm thấy provider thanh toán.");
            }

            var paymentReference = ReadRequiredString(payload, "paymentReference");
            var providerEventId = ReadRequiredString(payload, "providerEventId");
            var eventType = ReadRequiredString(payload, "eventType");
            var storedEventId = $"{provider.ProviderName}:{providerEventId}";
            if (storedEventId.Length > 150 || eventType.Length > 100)
            {
                throw new PaymentBadRequestException(
                    "Mã sự kiện hoặc loại sự kiện vượt quá độ dài cho phép.");
            }

            if (await repository.PaymentEventExistsAsync(storedEventId, ct))
            {
                return new PaymentWebhookResponse(
                    true, "DUPLICATE", "Sự kiện này đã được tiếp nhận trước đó.");
            }

            var payment = await repository.GetTrackedByReferenceAsync(
                provider.ProviderName, paymentReference, ct);
            if (payment is null)
            {
                throw new PaymentNotFoundException("Không tìm thấy giao dịch thanh toán.");
            }

            var now = DateTime.UtcNow;
            var paymentEvent = new PaymentEvent
            {
                Id = Guid.NewGuid(),
                PaymentId = payment.Id,
                ProviderEventId = storedEventId,
                EventType = eventType,
                SignatureValid = false,
                ProcessingStatus = "RECEIVED",
                PayloadJson = payload.GetRawText(),
                ReceivedAt = now
            };
            var result = await provider.ProcessWebhookAsync(paymentEvent, ct);
            if (!string.Equals(result.PaymentReference, payment.PaymentReference,
                    StringComparison.Ordinal) ||
                !string.Equals(result.ProviderEventId, providerEventId,
                    StringComparison.Ordinal))
            {
                throw new PaymentBadRequestException(
                    "Thông tin sự kiện webhook không nhất quán.");
            }

            paymentEvent.SignatureValid = result.SignatureValid;
            paymentEvent.ProcessedAt = now;
            if (!result.SignatureValid)
            {
                paymentEvent.ProcessingStatus = "INVALID_SIGNATURE";
                await repository.AddEventAsync(paymentEvent, ct);
                await repository.SaveChangesAsync(ct);
                return new PaymentWebhookResponse(
                    false, paymentEvent.ProcessingStatus, "Chữ ký webhook không hợp lệ.");
            }

            if (result.Amount != payment.Amount)
            {
                paymentEvent.ProcessingStatus = "AMOUNT_MISMATCH";
                await repository.AddEventAsync(paymentEvent, ct);
                await repository.SaveChangesAsync(ct);
                return new PaymentWebhookResponse(
                    false, paymentEvent.ProcessingStatus,
                    "Số tiền webhook không khớp giao dịch.");
            }

            var status = result.Status.Trim().ToUpperInvariant();
            var canProcessPayment = payment.Status == PaymentStatus.Pending;
            if (canProcessPayment &&
                (payment.ExpiresAt.HasValue && payment.ExpiresAt.Value <= now ||
                 payment.Order.Status != OrderStatus.PendingPayment))
            {
                payment.Status = PaymentStatus.Expired;
                payment.UpdatedAt = now;
                paymentEvent.ProcessingStatus = "PAYMENT_NOT_PAYABLE";
                await repository.AddEventAsync(paymentEvent, ct);
                await repository.SaveChangesAsync(ct);
                return new PaymentWebhookResponse(
                    false, paymentEvent.ProcessingStatus,
                    "Giao dịch đã hết hạn hoặc đơn hàng không còn chờ thanh toán.");
            }

            if (canProcessPayment && status is ("PAID" or "SUCCESS" or "COMPLETED"))
            {
                payment.Status = PaymentStatus.Paid;
                payment.PaidAt = now;
                payment.ProviderTransactionId = NormalizeOptional(result.ProviderTransactionId);
                paymentEvent.ProcessingStatus = "PROCESSED";
                payment.Order.Status = OrderStatus.Confirmed;
                payment.Order.ConfirmedAt = now;
                payment.Order.UpdatedAt = now;
                payment.Order.StatusHistories.Add(new OrderStatusHistory
                {
                    Id = Guid.NewGuid(),
                    OrderId = payment.OrderId,
                    FromStatus = OrderStatus.PendingPayment,
                    ToStatus = OrderStatus.Confirmed,
                    ChangedByUserId = null,
                    Source = "SYSTEM",
                    Note = $"Đơn hàng được xác nhận sau webhook {provider.ProviderName}.",
                    CreatedAt = now
                });
            }
            else if (canProcessPayment && status is ("FAILED" or "FAILURE"))
            {
                payment.Status = PaymentStatus.Failed;
                payment.ProviderTransactionId = NormalizeOptional(result.ProviderTransactionId);
                payment.UpdatedAt = now;
                paymentEvent.ProcessingStatus = "PROCESSED";
            }
            else if (canProcessPayment && status == "EXPIRED")
            {
                payment.Status = PaymentStatus.Expired;
                payment.ProviderTransactionId = NormalizeOptional(result.ProviderTransactionId);
                payment.UpdatedAt = now;
                paymentEvent.ProcessingStatus = "PROCESSED";
            }
            else if (payment.Status == PaymentStatus.Paid && status == "REFUNDED")
            {
                payment.Status = PaymentStatus.Refunded;
                payment.ProviderTransactionId = NormalizeOptional(result.ProviderTransactionId);
                payment.UpdatedAt = now;
                paymentEvent.ProcessingStatus = "PROCESSED";
            }
            else
            {
                paymentEvent.ProcessingStatus = canProcessPayment
                    ? "UNSUPPORTED_STATUS"
                    : "ALREADY_FINAL";
            }

            await repository.AddEventAsync(paymentEvent, ct);
            await repository.SaveChangesAsync(ct);
            return new PaymentWebhookResponse(
                true, paymentEvent.ProcessingStatus, "Webhook đã được tiếp nhận.");
        }, cancellationToken);

    public Task<VnPayIpnResponse> ProcessVnPayIpnAsync(
        IQueryCollection query,
        CancellationToken cancellationToken)
    {
        var callback = vnPayProvider.VerifyIpn(query);
        if (!callback.SignatureValid || !callback.TmnCodeMatches)
        {
            return Task.FromResult(new VnPayIpnResponse("97", "Invalid signature"));
        }

        if (!callback.PayloadValid ||
            !Guid.TryParseExact(callback.TxnRef, "N", out var paymentId) ||
            callback.Amount is null ||
            callback.TransactionNo is null ||
            callback.ResponseCode is null ||
            callback.TransactionStatus is null)
        {
            return Task.FromResult(new VnPayIpnResponse("99", "Invalid input data"));
        }

        return ProcessVerifiedVnPayIpnAsync(
            callback, paymentId, cancellationToken);
    }

    public async Task<VnPayReturnResponse> GetVnPayReturnResultAsync(
        IQueryCollection query,
        CancellationToken cancellationToken)
    {
        var callback = vnPayProvider.VerifyReturn(query);
        if (!callback.SignatureValid || !callback.PayloadValid ||
            !callback.TmnCodeMatches ||
            !Guid.TryParseExact(callback.TxnRef, "N", out var paymentId) ||
            callback.Amount is null)
        {
            return new VnPayReturnResponse(
                false, null, "Thông tin trả về từ VNPAY không hợp lệ.");
        }

        var payment = await repository.GetByIdWithEventsAsync(
            paymentId, cancellationToken);
        if (payment is null ||
            payment.Method != PaymentMethod.Online ||
            !string.Equals(payment.Provider, "VNPAY", StringComparison.Ordinal))
        {
            return new VnPayReturnResponse(
                true, null, "Không tìm thấy giao dịch thanh toán.");
        }

        if (!TryGetVnPayAmount(payment.Amount, out var expectedAmount) ||
            !long.TryParse(callback.Amount,
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out var returnedAmount) ||
            returnedAmount != expectedAmount)
        {
            return new VnPayReturnResponse(
                false, null, "Số tiền trả về không khớp giao dịch.");
        }

        var message = payment.Status switch
        {
            PaymentStatus.Paid => "Thanh toán đã được xác nhận.",
            PaymentStatus.Failed => "Giao dịch thanh toán không thành công.",
            PaymentStatus.Expired => "Giao dịch thanh toán đã hết hạn.",
            _ => "Đang chờ IPN xác nhận kết quả thanh toán."
        };
        return new VnPayReturnResponse(
            true, payment.Status.ToString(), message);
    }

    private async Task<VnPayIpnResponse> ProcessVerifiedVnPayIpnAsync(
        VnPayCallbackData callback,
        Guid paymentId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await InTransactionAsync(async ct =>
            {
                var payment = await repository.GetTrackedByIdAsync(paymentId, ct);
                if (payment is null ||
                    payment.Method != PaymentMethod.Online ||
                    !string.Equals(payment.Provider, "VNPAY", StringComparison.Ordinal))
                {
                    return new VnPayIpnResponse("01", "Order not found");
                }

                if (await repository.PaymentEventExistsAsync(callback.EventId, ct))
                {
                    return new VnPayIpnResponse("02", "Order already confirmed");
                }

                var now = DateTime.UtcNow;
                var paymentEvent = new PaymentEvent
                {
                    Id = Guid.NewGuid(),
                    PaymentId = payment.Id,
                    ProviderEventId = callback.EventId,
                    EventType = "VNPAY_IPN",
                    SignatureValid = true,
                    ProcessingStatus = "RECEIVED",
                    PayloadJson = callback.PayloadJson,
                    ReceivedAt = now,
                    ProcessedAt = now
                };
                if (!TryGetVnPayAmount(payment.Amount, out var expectedAmount) ||
                    !long.TryParse(callback.Amount,
                        System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out var receivedAmount) ||
                    receivedAmount != expectedAmount)
                {
                    paymentEvent.ProcessingStatus = "AMOUNT_MISMATCH";
                    await repository.AddEventAsync(paymentEvent, ct);
                    await repository.SaveChangesAsync(ct);
                    return new VnPayIpnResponse("04", "Invalid amount");
                }

                if (payment.Status != PaymentStatus.Pending ||
                    payment.Order.Status != OrderStatus.PendingPayment)
                {
                    paymentEvent.ProcessingStatus = "ALREADY_FINAL";
                    await repository.AddEventAsync(paymentEvent, ct);
                    await repository.SaveChangesAsync(ct);
                    return new VnPayIpnResponse("02", "Order already confirmed");
                }

                if (payment.ExpiresAt.HasValue &&
                    payment.ExpiresAt.Value <= now)
                {
                    payment.Status = PaymentStatus.Expired;
                    payment.UpdatedAt = now;
                    paymentEvent.ProcessingStatus = "PAYMENT_EXPIRED";
                    await repository.AddEventAsync(paymentEvent, ct);
                    await repository.SaveChangesAsync(ct);
                    return new VnPayIpnResponse("02", "Order already confirmed");
                }

                payment.ProviderTransactionId = callback.TransactionNo;
                payment.UpdatedAt = now;
                if (callback.ResponseCode == "00" &&
                    callback.TransactionStatus == "00")
                {
                    payment.Status = PaymentStatus.Paid;
                    payment.PaidAt = now;
                    paymentEvent.ProcessingStatus = "PROCESSED";
                    payment.Order.Status = OrderStatus.Confirmed;
                    payment.Order.ConfirmedAt = now;
                    payment.Order.UpdatedAt = now;
                    payment.Order.StatusHistories.Add(new OrderStatusHistory
                    {
                        Id = Guid.NewGuid(),
                        OrderId = payment.OrderId,
                        FromStatus = OrderStatus.PendingPayment,
                        ToStatus = OrderStatus.Confirmed,
                        ChangedByUserId = null,
                        Source = "SYSTEM",
                        Note = "Đơn hàng được xác nhận sau IPN hợp lệ từ VNPAY.",
                        CreatedAt = now
                    });
                }
                else
                {
                    payment.Status = PaymentStatus.Failed;
                    paymentEvent.ProcessingStatus = "PROCESSED";
                }

                await repository.AddEventAsync(paymentEvent, ct);
                await repository.SaveChangesAsync(ct);
                return new VnPayIpnResponse("00", "Confirm Success");
            }, cancellationToken);
        }
        catch (PaymentConflictException)
        {
            if (await repository.PaymentEventExistsAsync(
                    callback.EventId, cancellationToken))
            {
                return new VnPayIpnResponse("02", "Order already confirmed");
            }

            throw;
        }
    }

    private static bool TryGetVnPayAmount(decimal amount, out long vnPayAmount)
    {
        vnPayAmount = 0;
        try
        {
            var minorUnits = checked(amount * 100m);
            if (amount <= 0 ||
                minorUnits != decimal.Truncate(minorUnits) ||
                minorUnits > 999_999_999_999m)
            {
                return false;
            }

            vnPayAmount = decimal.ToInt64(minorUnits);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private Task<TResult> InTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(operation, cancellationToken);

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException("Không xác định được người dùng hiện tại.");

    private bool IsAdministrator() =>
        currentUserService.IsInRole("OWNER") || currentUserService.IsInRole("ADMIN");

    private void EnsureAdministrator()
    {
        if (!IsAdministrator())
        {
            throw new PaymentForbiddenException(
                "Chỉ quản trị viên mới được xem chi tiết giao dịch.");
        }
    }

    private void EnsureAdministratorOrShipper()
    {
        if (!IsAdministrator() && !currentUserService.IsInRole("SHIPPER"))
        {
            throw new PaymentForbiddenException(
                "Chỉ quản trị viên hoặc nhân viên giao hàng mới được xác nhận thu COD.");
        }
    }

    private static string CreatePaymentReference(string provider, DateTime now) =>
        $"PAY-{provider}-{now:yyyyMMdd}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(8))}";

    private static string ReadRequiredString(JsonElement payload, string propertyName)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new PaymentBadRequestException("Payload webhook phải là một JSON object.");
        }

        foreach (var property in payload.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName,
                    StringComparison.OrdinalIgnoreCase))
            {
                var value = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    _ => null
                };
                return string.IsNullOrWhiteSpace(value)
                    ? throw new PaymentBadRequestException(
                        $"Webhook thiếu trường {propertyName}.")
                    : value;
            }
        }

        throw new PaymentBadRequestException($"Webhook thiếu trường {propertyName}.");
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PaymentResponse ToResponse(Payment payment) =>
        new(
            payment.Id,
            payment.OrderId,
            payment.Method.ToString(),
            payment.Provider,
            payment.Status.ToString(),
            payment.Amount,
            payment.PaymentReference,
            payment.ProviderTransactionId,
            AsUtcOffset(payment.ExpiresAt),
            AsUtcOffset(payment.PaidAt),
            AsUtcOffset(payment.CreatedAt),
            AsUtcOffset(payment.UpdatedAt));

    private static PaymentDetailResponse ToDetailResponse(Payment payment) =>
        new(
            ToResponse(payment),
            payment.Events
                .OrderByDescending(paymentEvent => paymentEvent.ReceivedAt)
                .Select(paymentEvent => new PaymentEventResponse(
                    paymentEvent.ProviderEventId,
                    paymentEvent.EventType,
                    paymentEvent.SignatureValid,
                    paymentEvent.ProcessingStatus,
                    paymentEvent.PayloadJson,
                    AsUtcOffset(paymentEvent.ReceivedAt),
                    AsUtcOffset(paymentEvent.ProcessedAt)))
                .ToArray());

    private static DateTimeOffset? AsUtcOffset(DateTime? value) =>
        value.HasValue ? AsUtcOffset(value.Value) : null;

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
