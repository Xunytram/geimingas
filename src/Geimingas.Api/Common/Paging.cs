using Geimingas.Contracts;
using Microsoft.EntityFrameworkCore;

namespace Geimingas.Api.Common;

public static class Paging
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 50;

    // Keeps (page - 1) * pageSize from overflowing int.
    private const int MaxPage = int.MaxValue / MaxPageSize;

    /// <summary>
    /// Runs the query for one page and wraps it with totals and prev/next links.
    /// Out-of-range values are clamped instead of rejected. The links keep the
    /// request's other query parameters (filters).
    /// </summary>
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query, int page, int pageSize, HttpRequest request, CancellationToken ct)
    {
        page = Math.Clamp(page, 1, MaxPage);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var totalCount = await query.CountAsync(ct);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        var links = new List<Link> { PageLink("self", page) };
        if (page > 1)
        {
            links.Add(PageLink("prev", page - 1));
        }
        if (page < totalPages)
        {
            links.Add(PageLink("next", page + 1));
        }

        return new PagedResponse<T>(items, page, pageSize, totalCount, totalPages, links);

        Link PageLink(string rel, int targetPage)
        {
            var parameters = request.Query.ToDictionary(
                q => q.Key, q => (string?)q.Value.ToString(), StringComparer.OrdinalIgnoreCase);
            parameters["page"] = targetPage.ToString();
            parameters["pageSize"] = pageSize.ToString();

            return new Link(rel, $"{request.PathBase}{request.Path}{QueryString.Create(parameters)}", "GET");
        }
    }
}
