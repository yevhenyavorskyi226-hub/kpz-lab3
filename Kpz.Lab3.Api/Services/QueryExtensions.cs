using System.Linq.Expressions;
using Kpz.Lab3.Api.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Kpz.Lab3.Api.Services;

public static class QueryExtensions
{
    public static IOrderedQueryable<T> OrderBy<T, TKey>(
        this IQueryable<T> query, Expression<Func<T, TKey>> key, SortDirection direction)
        => direction == SortDirection.Asc ? query.OrderBy(key) : query.OrderByDescending(key);

    public static IOrderedQueryable<T> ThenBy<T, TKey>(
        this IOrderedQueryable<T> query, Expression<Func<T, TKey>> key, SortDirection direction)
        => direction == SortDirection.Asc ? query.ThenBy(key) : query.ThenByDescending(key);

    /// <summary>Рахує загальну кількість і вибирає одну сторінку (два запити до БД).</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query, PageQuery page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(ct);
        return new PagedResult<T>(items, page.Page, page.PageSize, total);
    }
}
