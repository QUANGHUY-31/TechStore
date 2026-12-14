using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;

namespace TechStoreWebApi.Services.Interfaces;

public interface IGoodsReceiptService
{
    Task<PagedResult<GoodsReceiptResponse>> ListAsync(
        PagedQuery query, GoodsReceiptQueryFilter filter, CancellationToken cancellationToken);
    Task<GoodsReceiptDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<GoodsReceiptDetailResponse> CreateAsync(CreateGoodsReceiptRequest request, CancellationToken cancellationToken);
    Task<GoodsReceiptDetailResponse> UpdateAsync(Guid id, UpdateGoodsReceiptRequest request, CancellationToken cancellationToken);
    Task<GoodsReceiptDetailResponse> CompleteAsync(Guid id, CancellationToken cancellationToken);
    Task CancelAsync(Guid id, CancellationToken cancellationToken);
}
