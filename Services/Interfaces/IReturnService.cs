using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Return;

namespace TechStoreWebApi.Services.Interfaces;

public interface IReturnService
{
    Task<ReturnDetailResponse> CreateAsync(
        CreateReturnRequest request, CancellationToken cancellationToken);

    Task<PagedResult<ReturnResponse>> ListMyReturnsAsync(
        PagedQuery query, string? status, CancellationToken cancellationToken);

    Task<PagedResult<ReturnResponse>> ListAllAsync(
        PagedQuery query, ReturnQueryFilter filter, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> GetByIdAsync(
        Guid id, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> ApproveAsync(Guid id, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> RejectAsync(
        Guid id, RejectReturnRequest request, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> MarkReturningAsync(
        Guid id, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> ReceiveAsync(
        Guid id, ReceiveReturnRequest request, CancellationToken cancellationToken);

    Task<ReturnDetailResponse> CompleteAsync(
        Guid id, CancellationToken cancellationToken);
}
