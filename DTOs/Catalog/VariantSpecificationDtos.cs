using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Catalog;

/// <summary>Payload for creating a variant specification.</summary>
public sealed record CreateVariantSpecificationRequest
{
    /// <summary>The product variant identifier.</summary>
    [Required]
    public Guid VariantId { get; init; }

    /// <summary>The specification name.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string SpecName { get; init; }

    /// <summary>The specification value.</summary>
    [Required, StringLength(500, MinimumLength = 1)]
    public required string SpecValue { get; init; }

    /// <summary>The optional unit of measurement.</summary>
    [StringLength(50)]
    public string? Unit { get; init; }
}

/// <summary>Payload for updating a variant specification.</summary>
public sealed record UpdateVariantSpecificationRequest
{
    /// <summary>The specification name.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string SpecName { get; init; }

    /// <summary>The specification value.</summary>
    [Required, StringLength(500, MinimumLength = 1)]
    public required string SpecValue { get; init; }

    /// <summary>The optional unit of measurement.</summary>
    [StringLength(50)]
    public string? Unit { get; init; }
}

/// <summary>A variant specification returned by the API.</summary>
/// <param name="Id">The specification identifier.</param>
/// <param name="VariantId">The product variant identifier.</param>
/// <param name="SpecName">The specification name.</param>
/// <param name="SpecValue">The specification value.</param>
/// <param name="Unit">The optional unit of measurement.</param>
public sealed record VariantSpecificationResponse(
    Guid Id,
    Guid VariantId,
    string SpecName,
    string SpecValue,
    string? Unit);
