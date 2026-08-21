namespace BookLending.Application.Common;

/// <summary>One page of results plus enough context for a client to ask for the next one.</summary>
/// <typeparam name="T">The item type on this page.</typeparam>
/// <param name="Items">The items on this page.</param>
/// <param name="Page">1-based page number that produced these items.</param>
/// <param name="PageSize">How many items a full page holds.</param>
/// <param name="TotalCount">How many items match the query in total, across all pages.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;

    /// <summary>Projects the items while carrying the paging numbers across untouched.</summary>
    /// <typeparam name="TResult">The projected item type.</typeparam>
    /// <param name="selector">Projection applied to each item.</param>
    public PagedResult<TResult> Map<TResult>(Func<T, TResult> selector) =>
        new([.. Items.Select(selector)], Page, PageSize, TotalCount);
}
