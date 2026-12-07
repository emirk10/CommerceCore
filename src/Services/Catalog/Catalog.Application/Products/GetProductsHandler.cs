using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Products;

public sealed class GetProductsHandler(IProductRepository productRepository)
{
    public const int MinPage = 1;
    public const int MinPageSize = 1;
    public const int MaxPageSize = 50;

    private static readonly HashSet<string> AllowedSorts = new(StringComparer.OrdinalIgnoreCase)
    {
        "newest",
        "price_asc",
        "price_desc",
        "name_asc"
    };

    public async Task<PagedResponse<ProductResponse>> HandleAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < MinPage)
        {
            throw new ValidationException($"Page must be greater than or equal to {MinPage}.");
        }

        if (query.PageSize is < MinPageSize or > MaxPageSize)
        {
            throw new ValidationException($"PageSize must be between {MinPageSize} and {MaxPageSize}.");
        }

        var normalizedSort = string.IsNullOrWhiteSpace(query.Sort)
            ? "newest"
            : query.Sort.Trim().ToLowerInvariant();

        if (!AllowedSorts.Contains(normalizedSort))
        {
            throw new ValidationException("Sort must be one of: newest, price_asc, price_desc, name_asc.");
        }

        var normalizedSearch = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim();

        var normalizedQuery = query with
        {
            Search = normalizedSearch,
            Sort = normalizedSort
        };

        return await productRepository.GetPagedAsync(normalizedQuery, cancellationToken);
    }
}
