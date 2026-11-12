namespace TechStoreWebApi.DTOs.Common;

/// <summary>A page of results with paging metadata.</summary>
/// <param name="Items">The items on the current page.</param>
/// <param name="PageNumber">The one-based current page number.</param>
/// <param name="PageSize">The maximum number of items on this page.</param>
/// <param name="TotalCount">The total number of matching items.</param>
/// <param name="TotalPages">The number of pages in the result.</param>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    /// <summary>Whether a previous page is available.</summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>Whether a following page is available.</summary>
    public bool HasNextPage => PageNumber < TotalPages;
}
