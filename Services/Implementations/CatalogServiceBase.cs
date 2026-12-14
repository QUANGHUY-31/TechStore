using System.Globalization;
using System.Text;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public abstract class CatalogServiceBase
{
    protected const string Active = "ACTIVE";
    protected const string Inactive = "INACTIVE";
    private const string AllowedImageHost = "res.cloudinary.com";

    protected static PagedResult<T> Page<T>(
        CatalogPageResult<T> result, PagedQuery query) =>
        new(result.Items, query.PageNumber, query.PageSize, result.TotalItems,
            (int)Math.Ceiling(result.TotalItems / (double)query.PageSize));

    protected static string RequiredTrimmed(string value, string parameterName)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed)
            ? throw new ArgumentException("Giá trị không được để trống.", parameterName)
            : trimmed;
    }

    protected static string? OptionalTrimmed(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    protected static string NormalizeStatus(string status)
    {
        var normalized = RequiredTrimmed(status, nameof(status)).ToUpperInvariant();
        return normalized is Active or Inactive
            ? normalized
            : throw new ArgumentException("Status phải là ACTIVE hoặc INACTIVE.", nameof(status));
    }

    protected static string CreateSlug(string value)
    {
        var normalized = value.Replace('Đ', 'D').Replace('đ', 'd')
            .Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        var previousWasSeparator = false;
        foreach (var character in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(character);
            if (lower is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(lower);
                previousWasSeparator = false;
            }
            else if (!previousWasSeparator && builder.Length > 0)
            {
                builder.Append('-');
                previousWasSeparator = true;
            }
        }

        return builder.ToString().Trim('-') is { Length: > 0 } slug ? slug : "item";
    }

    protected static async Task<string> CreateUniqueSlugAsync(
        string name,
        int maxLength,
        Func<string, CancellationToken, Task<bool>> slugExists,
        CancellationToken cancellationToken)
    {
        var baseSlug = CreateSlug(name);
        for (var suffix = 1; suffix < int.MaxValue; suffix++)
        {
            var suffixText = suffix == 1 ? string.Empty : $"-{suffix}";
            var candidateLength = maxLength - suffixText.Length;
            if (candidateLength <= 0)
            {
                break;
            }

            var candidateBase = baseSlug[..Math.Min(baseSlug.Length, candidateLength)].TrimEnd('-');
            var candidate = $"{candidateBase}{suffixText}";
            if (!await slugExists(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Không thể tạo slug duy nhất.");
    }

    protected static string? ValidateImageUrl(string? value, string parameterName, bool allowNull)
    {
        var normalized = OptionalTrimmed(value);
        if (normalized is null)
        {
            return allowNull
                ? null
                : throw new ArgumentException("ImageUrl là bắt buộc.", parameterName);
        }

        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.IdnHost, AllowedImageHost, StringComparison.OrdinalIgnoreCase) ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new ArgumentException(
                $"URL ảnh phải là HTTPS trên host {AllowedImageHost}.",
                parameterName);
        }

        return uri.ToString();
    }

    protected static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utcValue);
    }

    protected static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.Slug, category.ParentId, category.Status,
            ToUtcOffset(category.CreatedAt), ToUtcOffset(category.UpdatedAt), category.SortOrder);

    protected static BrandResponse ToResponse(Brand brand) =>
        new(brand.Id, brand.Name, brand.Slug, brand.LogoUrl, brand.Status,
            ToUtcOffset(brand.CreatedAt), ToUtcOffset(brand.UpdatedAt));

    protected static ProductResponse ToResponse(Product product) =>
        new(product.Id, product.CategoryId, product.BrandId, product.Name, product.Slug,
            product.Description, product.WarrantyMonths, product.Status,
            ToUtcOffset(product.CreatedAt), ToUtcOffset(product.UpdatedAt));

    protected static ProductVariantResponse ToResponse(ProductVariant variant) =>
        new(variant.Id, variant.ProductId, variant.Sku, variant.VariantName, variant.Price,
            variant.WeightGrams, variant.LengthCm, variant.WidthCm, variant.HeightCm,
            variant.Status, ToUtcOffset(variant.CreatedAt), ToUtcOffset(variant.UpdatedAt));

    protected static ProductImageResponse ToResponse(ProductImage image) =>
        new(image.Id, image.ProductId, image.VariantId, image.ImageUrl, image.IsPrimary,
            image.SortOrder, ToUtcOffset(image.CreatedAt));

    protected static VariantSpecificationResponse ToResponse(VariantSpecification specification) =>
        new(specification.Id, specification.VariantId, specification.SpecName,
            specification.SpecValue, specification.Unit);
}
