using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Catalog;

/// <summary>Payload for creating a product image reference.</summary>
public sealed record CreateProductImageRequest
{
    /// <summary>The parent product identifier.</summary>
    [Required]
    public Guid ProductId { get; init; }

    /// <summary>The optional product variant identifier.</summary>
    public Guid? VariantId { get; init; }

    /// <summary>The HTTPS image URL hosted on the approved image domain.</summary>
    [Required, StringLength(1000)]
    public required string ImageUrl { get; init; }

    /// <summary>Whether this is the primary image.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>The image display order.</summary>
    [Range(0, int.MaxValue)]
    public int SortOrder { get; init; }
}

/// <summary>Payload for updating a product image reference.</summary>
public sealed record UpdateProductImageRequest
{
    /// <summary>The HTTPS image URL hosted on the approved image domain.</summary>
    [Required, StringLength(1000)]
    public required string ImageUrl { get; init; }

    /// <summary>The optional product variant identifier.</summary>
    public Guid? VariantId { get; init; }

    /// <summary>Whether this is the primary image.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>The image display order.</summary>
    [Range(0, int.MaxValue)]
    public int SortOrder { get; init; }
}

/// <summary>A product image reference returned by the API.</summary>
/// <param name="Id">The image identifier.</param>
/// <param name="ProductId">The parent product identifier.</param>
/// <param name="VariantId">The optional variant identifier.</param>
/// <param name="ImageUrl">The stored image URL.</param>
/// <param name="IsPrimary">Whether this is the primary image.</param>
/// <param name="SortOrder">The image display order.</param>
/// <param name="CreatedAt">The UTC creation timestamp.</param>
public sealed record ProductImageResponse(
    Guid Id,
    Guid ProductId,
    Guid? VariantId,
    string ImageUrl,
    bool IsPrimary,
    int SortOrder,
    DateTimeOffset CreatedAt);
