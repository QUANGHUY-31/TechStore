using System.Text.Json;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Shipping;

namespace TechStoreWebApi.Services.Interfaces;

public interface IShipmentService
{
    Task<ShipmentDetailResponse> CreateAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken);

    Task<PagedResult<ShipmentDetailResponse>> ListAllAsync(
        PagedQuery query,
        string? status,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ShipmentDetailResponse>> GetForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<ShipmentDetailResponse> GetByIdAsync(
        Guid shipmentId,
        CancellationToken cancellationToken);

    Task<ShipmentTrackingResponse> GetTrackingAsync(
        string trackingCode,
        CancellationToken cancellationToken);

    Task<ShipmentDetailResponse> UpdateStatusAsync(
        Guid shipmentId,
        UpdateShipmentStatusRequest request,
        CancellationToken cancellationToken);

    Task CancelAsync(Guid shipmentId, CancellationToken cancellationToken);

    Task<ShipmentWebhookResponse> ProcessWebhookAsync(
        string provider,
        JsonElement payload,
        CancellationToken cancellationToken);
}
