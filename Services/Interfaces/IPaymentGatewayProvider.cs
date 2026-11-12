using Microsoft.AspNetCore.Http;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Payment;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IPaymentGatewayProvider
{
    string ProviderName { get; }

    Task<PaymentInitiationResult> CreatePaymentUrlAsync(
        Payment payment,
        Order order,
        HttpContext httpContext,
        CancellationToken cancellationToken);

    Task<PaymentWebhookResult> ProcessWebhookAsync(
        PaymentEvent paymentEvent, CancellationToken cancellationToken);
}
