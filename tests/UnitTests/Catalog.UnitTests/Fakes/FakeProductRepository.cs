using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Application.Contracts;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.Fakes;

internal sealed class FakeProductRepository(FakeCategoryRepository categoryRepository) : IProductRepository
{
    private readonly List<Product> _products = [];

    public int ReadCallCount { get; private set; }
    public int SaveChangesCallCount { get; private set; }
    public GetProductsQuery? LastQuery { get; private set; }

    public void Seed(params Product[] products)
    {
        _products.AddRange(products);
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        var product = _products.FirstOrDefault(p => p.Id == id);
        return Task.FromResult(product);
    }

    public async Task<ProductResponse?> GetReadByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        var product = _products.FirstOrDefault(p => p.Id == id);
        if (product is null)
        {
            return null;
        }

        var categories = await categoryRepository.GetAllAsync(cancellationToken);
        var category = categories.FirstOrDefault(c => c.Id == product.CategoryId);
        if (category is null)
        {
            return null;
        }

        return new ProductResponse(
            product.Id,
            product.Name,
            product.Description,
            product.Price,
            product.CategoryId,
            category.Name,
            product.Sku,
            product.IsActive,
            product.CreatedAt);
    }

    public async Task<PagedResponse<ProductResponse>> GetPagedAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        LastQuery = query;

        var categories = (await categoryRepository.GetAllAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);

        var filtered = _products
            .Where(p => categories.ContainsKey(p.CategoryId));

        if (query.CategoryId.HasValue)
        {
            filtered = filtered.Where(p => p.CategoryId == query.CategoryId.Value);
        }

        if (query.IsActive.HasValue)
        {
            filtered = filtered.Where(p => p.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(query.Search, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(query.Search, StringComparison.OrdinalIgnoreCase));
        }

        var list = filtered.ToList();
        var items = list
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new ProductResponse(
                p.Id,
                p.Name,
                p.Description,
                p.Price,
                p.CategoryId,
                categories[p.CategoryId],
                p.Sku,
                p.IsActive,
                p.CreatedAt))
            .ToList();

        return new PagedResponse<ProductResponse>(items, query.Page, query.PageSize, list.Count);
    }

    public Task<bool> ExistsBySkuAsync(
        string sku,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        var normalized = sku.Trim().ToUpperInvariant();
        var exists = _products.Any(p =>
            string.Equals(p.Sku, normalized, StringComparison.Ordinal) &&
            (!excludeId.HasValue || p.Id != excludeId.Value));

        return Task.FromResult(exists);
    }

    public Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        _products.Add(product);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}
