using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class SupplierService(ISupplierRepository repository) : ISupplierService
{
    public async Task<PagedResult<SupplierResponse>> ListAsync(
        PagedQuery query, SupplierQueryFilter filter, CancellationToken cancellationToken)
    {
        if (filter.Status is not (null or "ACTIVE" or "INACTIVE"))
        {
            throw new SupplierBadRequestException("Trạng thái nhà cung cấp không hợp lệ.");
        }

        var (items, totalCount) = await repository.ListAsync(query, filter, cancellationToken);
        return new PagedResult<SupplierResponse>(items.Select(ToResponse).ToArray(),
            query.PageNumber, query.PageSize, totalCount,
            (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<SupplierResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        ToResponse(await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new SupplierNotFoundException("Không tìm thấy nhà cung cấp."));

    public async Task<SupplierResponse> CreateAsync(
        CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var supplier = new Supplier
        {
            Name = RequiredName(request.Name),
            Phone = NormalizeOptional(request.Phone),
            Email = NormalizeOptional(request.Email),
            Address = NormalizeOptional(request.Address),
            Status = "ACTIVE",
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddAsync(supplier, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(supplier);
    }

    public async Task<SupplierResponse> UpdateAsync(
        Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken)
    {
        var supplier = await repository.GetTrackedByIdAsync(id, cancellationToken)
            ?? throw new SupplierNotFoundException("Không tìm thấy nhà cung cấp.");
        if (request.Status is not ("ACTIVE" or "INACTIVE"))
        {
            throw new SupplierBadRequestException("Trạng thái nhà cung cấp không hợp lệ.");
        }

        supplier.Name = RequiredName(request.Name);
        supplier.Phone = NormalizeOptional(request.Phone);
        supplier.Email = NormalizeOptional(request.Email);
        supplier.Address = NormalizeOptional(request.Address);
        supplier.Status = request.Status;
        supplier.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(supplier);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var supplier = await repository.GetTrackedByIdAsync(id, cancellationToken)
            ?? throw new SupplierNotFoundException("Không tìm thấy nhà cung cấp.");
        supplier.Status = "INACTIVE";
        supplier.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
    }

    internal static SupplierResponse ToResponse(Supplier supplier) =>
        new(supplier.Id, supplier.Name, supplier.Phone, supplier.Email, supplier.Address,
            supplier.Status, new DateTimeOffset(DateTime.SpecifyKind(supplier.CreatedAt, DateTimeKind.Utc)),
            new DateTimeOffset(DateTime.SpecifyKind(supplier.UpdatedAt, DateTimeKind.Utc)));

    private static string RequiredName(string value) =>
        string.IsNullOrWhiteSpace(value) || value.Trim().Length > 200
            ? throw new SupplierBadRequestException("Tên nhà cung cấp phải có từ 1 đến 200 ký tự.")
            : value.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
