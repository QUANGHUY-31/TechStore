using Microsoft.AspNetCore.Http;
using System.Text.Json;
using TechStoreWebApi.DTOs.Payment;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentInitiationResponse> InitiateAsync(
        InitiatePaymentRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentResponse>> GetForOrderAsync(
        Guid orderId, CancellationToken cancellationToken);
    Task<PaymentDetailResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken);
    Task<PaymentResponse> ConfirmCodCollectedAsync(
        Guid id, ConfirmCodPaymentRequest request, CancellationToken cancellationToken);
    Task<PaymentWebhookResponse> ProcessWebhookAsync(
        string provider, JsonElement payload, CancellationToken cancellationToken);
    Task<VnPayIpnResponse> ProcessVnPayIpnAsync(
        IQueryCollection query, CancellationToken cancellationToken);
    Task<VnPayReturnResponse> GetVnPayReturnResultAsync(
        IQueryCollection query, CancellationToken cancellationToken);
}
