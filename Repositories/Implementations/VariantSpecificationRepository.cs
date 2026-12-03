using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class VariantSpecificationRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), IVariantSpecificationRepository
{
    public async Task<CatalogPageResult<VariantSpecification>> ListAsync(
        PagedQuery query, Guid? variantId, CancellationToken cancellationToken)
    {
        var specifications = DbContext.VariantSpecifications.AsNoTracking();
        if (variantId.HasValue)
        {
            specifications = specifications.Where(
                specification => specification.VariantId == variantId.Value);
        }
        else
        {
            specifications = specifications.Where(specification => specification.Variant.Status == "ACTIVE" &&
                specification.Variant.Product.Status == "ACTIVE" &&
                specification.Variant.Product.Category.Status == "ACTIVE" &&
                specification.Variant.Product.Brand.Status == "ACTIVE");
        }
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            specifications = specifications.Where(specification =>
                specification.SpecName.Contains(search) || specification.SpecValue.Contains(search));
        }
        specifications = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("specvalue", false) => specifications.OrderBy(specification => specification.SpecValue),
            ("specvalue", true) => specifications.OrderByDescending(specification => specification.SpecValue),
            (_, true) => specifications.OrderByDescending(specification => specification.SpecName),
            _ => specifications.OrderBy(specification => specification.SpecName)
        };
        var totalItems = await specifications.CountAsync(cancellationToken);
        var items = await specifications.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<VariantSpecification?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.VariantSpecifications.AsNoTracking().FirstOrDefaultAsync(specification =>
            specification.Id == id && specification.Variant.Status == "ACTIVE" &&
            specification.Variant.Product.Status == "ACTIVE" &&
            specification.Variant.Product.Category.Status == "ACTIVE" &&
            specification.Variant.Product.Brand.Status == "ACTIVE", cancellationToken);

    public Task<VariantSpecification?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.VariantSpecifications.FirstOrDefaultAsync(
            specification => specification.Id == id, cancellationToken);

    public Task<bool> ActiveVariantExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AnyAsync(variant => variant.Id == id &&
            variant.Status == "ACTIVE" && variant.Product.Status == "ACTIVE" &&
            variant.Product.Category.Status == "ACTIVE" &&
            variant.Product.Brand.Status == "ACTIVE", cancellationToken);

    public Task<bool> NameExistsAsync(
        Guid variantId, string name, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.VariantSpecifications.AnyAsync(specification =>
            specification.VariantId == variantId && specification.SpecName == name &&
            (!exceptId.HasValue || specification.Id != exceptId.Value), cancellationToken);

    public Task AddAsync(VariantSpecification specification, CancellationToken cancellationToken) =>
        DbContext.VariantSpecifications.AddAsync(specification, cancellationToken).AsTask();

    public void Remove(VariantSpecification specification) =>
        DbContext.VariantSpecifications.Remove(specification);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
