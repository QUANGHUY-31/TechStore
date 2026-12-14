using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Catalog;

/// <summary>Payload for creating a category.</summary>
public sealed record CreateCategoryRequest
{
    /// <summary>The category display name.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>The optional parent category identifier.</summary>
    public Guid? ParentId { get; init; }

    [Range(0, int.MaxValue)]
    public int SortOrder { get; init; }
}

/// <summary>Payload for updating a category.</summary>
public sealed record UpdateCategoryRequest
{
    /// <summary>The category display name.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>The optional parent category identifier.</summary>
    public Guid? ParentId { get; init; }

    [Range(0, int.MaxValue)]
    public int SortOrder { get; init; }

    /// <summary>The category status.</summary>
    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }
}

/// <summary>A category returned by the API.</summary>
/// <param name="Id">The category identifier.</param>
/// <param name="Name">The category display name.</param>
/// <param name="Slug">The SEO-friendly category slug.</param>
/// <param name="ParentId">The optional parent category identifier.</param>
/// <param name="Status">The category status.</param>
/// <param name="CreatedAt">The UTC creation timestamp.</param>
/// <param name="UpdatedAt">The UTC last-update timestamp.</param>
/// <param name="SortOrder">Display order among sibling categories, starting at zero.</param>
public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    Guid? ParentId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int SortOrder);

public sealed record CategoryTreeNode(
    Guid Id, string Name, string Slug, Guid? ParentId, string Status,
    int SortOrder, bool IsVisible, IReadOnlyList<CategoryTreeNode> Children);

public sealed record CategoryBreadcrumbItem(Guid Id, string Name, string Slug);
