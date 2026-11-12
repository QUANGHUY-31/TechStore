using Microsoft.AspNetCore.Http;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations.Providers;

public sealed class CodPaymentProvider : IPaymentGatewayProvider
{
    public string ProviderName => "COD";

    public Task<PaymentInitiationResult> CreatePaymentUrlAsync(
        Payment payment,
        Order order,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new PaymentInitiationResult(
            null, "Thanh toán tiền mặt khi nhận hàng đã được khởi tạo."));
    }

    public Task<PaymentWebhookResult> ProcessWebhookAsync(
        PaymentEvent paymentEvent, CancellationToken cancellationToken) =>
        throw new PaymentBadRequestException(
            "COD không tiếp nhận webhook từ cổng thanh toán.");
}
