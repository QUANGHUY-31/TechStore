using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Common;

/// <summary>Common paging, search, and sorting parameters for list endpoints.</summary>
public sealed record PagedQuery
{
    /// <summary>The one-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>The maximum number of items on a page.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Optional search text.</summary>
    [MaxLength(200)]
    public string? SearchTerm { get; init; }

    /// <summary>The permitted resource property used for sorting.</summary>
    [MaxLength(40)]
    public string? SortBy { get; init; }

    /// <summary>Whether to sort in descending order.</summary>
    public bool IsDescending { get; init; }
}
