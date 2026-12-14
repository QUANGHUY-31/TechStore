using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ProductVariantService(IProductVariantRepository repository)
    : CatalogServiceBase, IProductVariantService
{
    public async Task<PagedResult<ProductVariantResponse>> ListAsync(
        PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken, bool admin = false)
    {
        var result = await repository.ListAsync(query, productId, status, cancellationToken, admin);
        return Page(new CatalogPageResult<ProductVariantResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<ProductVariantResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var variant = admin ? await repository.GetByIdAsync(id, cancellationToken)
            : await repository.GetActiveByIdAsync(id, cancellationToken);
        return variant is null ? null : ToResponse(variant);
    }

    public async Task<ProductVariantResponse> CreateAsync(
        CreateProductVariantRequest request, CancellationToken cancellationToken)
    {
        if (!await repository.ProductExistsAsync(request.ProductId, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy sản phẩm.", nameof(request.ProductId));
        }
        var sku = RequiredTrimmed(request.Sku, nameof(request.Sku));
        if (await repository.SkuExistsAsync(sku, null, cancellationToken))
        {
            throw new CatalogConflictException("SKU đã được sử dụng.");
        }

        var now = DateTime.UtcNow;
        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            Sku = sku,
            VariantName = RequiredTrimmed(request.VariantName, nameof(request.VariantName)),
            Price = request.Price,
            WeightGrams = request.WeightGrams,
            LengthCm = request.LengthCm,
            WidthCm = request.WidthCm,
            HeightCm = request.HeightCm,
            Status = Active,
            CreatedAt = now,
            UpdatedAt = now
        };
        variant.Inventory = new Inventory
        {
            VariantId = variant.Id,
            OnHand = 0,
            Reserved = 0,
            LowStockThreshold = 0,
            Version = 0,
            UpdatedAt = now,
            Variant = variant
        };
        await repository.AddAsync(variant, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(variant);
    }

    public async Task<ProductVariantResponse?> UpdateAsync(
        Guid id, UpdateProductVariantRequest request, CancellationToken cancellationToken)
    {
        var variant = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (variant is null)
        {
            return null;
        }
        var sku = RequiredTrimmed(request.Sku, nameof(request.Sku));
        if (await repository.SkuExistsAsync(sku, id, cancellationToken))
        {
            throw new CatalogConflictException("SKU đã được sử dụng.");
        }
        variant.Sku = sku;
        variant.VariantName = RequiredTrimmed(request.VariantName, nameof(request.VariantName));
        variant.Price = request.Price;
        variant.WeightGrams = request.WeightGrams;
        variant.LengthCm = request.LengthCm;
        variant.WidthCm = request.WidthCm;
        variant.HeightCm = request.HeightCm;
        variant.Status = NormalizeStatus(request.Status);
        variant.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(variant);
    }

    public async Task<ProductVariantResponse?> UpdateStatusAsync(
        Guid id, string status, CancellationToken cancellationToken)
    {
        var variant = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (variant is null)
        {
            return null;
        }
        variant.Status = NormalizeStatus(status);
        variant.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(variant);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var variant = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (variant is null)
        {
            return false;
        }
        variant.Status = Inactive;
        variant.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
