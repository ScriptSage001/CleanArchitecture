namespace Application.Common.Models;

/// <summary>
/// Encapsulates a single page of query results together with the metadata
/// needed to drive pagination UI or API response envelopes.
/// </summary>
/// <typeparam name="T">The entity or projection type.</typeparam>
public sealed class PagedResult<T>
{
    /// <summary>
    /// The items on the current page.
    /// </summary>
    public IReadOnlyList<T> Items { get; init; } = [];

    /// <summary>
    /// 1-based page number.
    /// </summary>
    public int PageNumber { get; init; }

    /// <summary>
    /// Maximum number of items per page.
    /// </summary>
    public int PageSize { get; init; }

    /// <summary>
    /// Total number of items across all pages.
    /// </summary>
    public long TotalCount { get; init; }

    /// <summary>
    /// Total number of pages.
    /// </summary>
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;

    /// <summary>
    /// Whether a previous page exists.
    /// </summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>
    /// Whether a next page exists.
    /// </summary>
    public bool HasNextPage => PageNumber < TotalPages;

    /// <summary>
    /// Creates an empty result — useful as a safe default.
    /// </summary>
    public static PagedResult<T> Empty(int pageNumber = 1, int pageSize = 20) => new()
    {
        Items = [],
        PageNumber = pageNumber,
        PageSize = pageSize,
        TotalCount = 0
    };
}