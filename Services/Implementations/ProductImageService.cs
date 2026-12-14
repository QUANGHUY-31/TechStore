using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ProductImageService(
    IProductImageRepository repository,
    ICloudinaryService cloudinaryService,
    ICurrentUserService currentUserService)
    : CatalogServiceBase, IProductImageService
{
    public async Task<PagedResult<ProductImageResponse>> ListAsync(
        PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken, bool admin = false)
    {
        var result = await repository.ListAsync(query, productId, variantId, cancellationToken, admin);
        return Page(new CatalogPageResult<ProductImageResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<ProductImageResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var image = admin ? await repository.GetByIdAsync(id, cancellationToken)
            : await repository.GetActiveByIdAsync(id, cancellationToken);
        return image is null ? null : ToResponse(image);
    }

    public async Task<ProductImageResponse> CreateAsync(
        CreateProductImageRequest request, CancellationToken cancellationToken)
    {
        if (!await repository.ProductExistsAsync(request.ProductId, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy sản phẩm.", nameof(request.ProductId));
        }
        await ValidateVariantAsync(request.VariantId, request.ProductId, cancellationToken);
        var image = new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            VariantId = request.VariantId,
            ImageUrl = ValidateImageUrl(request.ImageUrl, nameof(request.ImageUrl), allowNull: false)!,
            IsPrimary = request.IsPrimary,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };
        await repository.AddAsync(image, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(image);
    }

    public async Task<ProductImageResponse> UploadAndCreateAsync(
        UploadProductImageRequest request, CancellationToken cancellationToken)
    {
        RequireAdministrator();

        if (!await repository.ProductExistsAsync(request.ProductId, cancellationToken))
        {
            throw new CatalogNotFoundException("Không tìm thấy sản phẩm.");
        }

        await ValidateVariantAsync(request.VariantId, request.ProductId, cancellationToken);
        var imageUrl = await cloudinaryService.UploadImageAsync(
            request.File, cancellationToken: cancellationToken);
        var image = new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            VariantId = request.VariantId,
            ImageUrl = ValidateImageUrl(imageUrl, nameof(request.File), allowNull: false)!,
            IsPrimary = request.IsPrimary,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };
        await repository.AddAsync(image, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(image);
    }

    public async Task<ProductImageResponse?> UpdateAsync(
        Guid id, UpdateProductImageRequest request, CancellationToken cancellationToken)
    {
        var image = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (image is null)
        {
            return null;
        }
        await ValidateVariantAsync(request.VariantId, image.ProductId, cancellationToken);
        image.ImageUrl = ValidateImageUrl(request.ImageUrl, nameof(request.ImageUrl), allowNull: false)!;
        image.VariantId = request.VariantId;
        image.IsPrimary = request.IsPrimary;
        image.SortOrder = request.SortOrder;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(image);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var image = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (image is null)
        {
            return false;
        }
        repository.Remove(image);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ValidateVariantAsync(
        Guid? variantId, Guid productId, CancellationToken cancellationToken)
    {
        if (variantId.HasValue &&
            !await repository.VariantBelongsToProductAsync(
                variantId.Value, productId, cancellationToken))
        {
            throw new ArgumentException(
                "Biến thể phải tồn tại và thuộc đúng sản phẩm.",
                nameof(variantId));
        }
    }

    private void RequireAdministrator()
    {
        if (!currentUserService.IsInRole("OWNER") &&
            !currentUserService.IsInRole("ADMIN"))
        {
            throw new CatalogForbiddenException(
                "Chỉ OWNER hoặc ADMIN mới được upload ảnh sản phẩm.");
        }
    }
}
