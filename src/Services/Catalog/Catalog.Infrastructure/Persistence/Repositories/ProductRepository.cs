using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;
using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Catalog.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(CatalogDbContext dbContext) : IProductRepository
{
    public async Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<ProductResponse?> GetReadByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await (
            from product in dbContext.Products.AsNoTracking()
            join category in dbContext.Categories.AsNoTracking()
                on product.CategoryId equals category.Id
            where product.Id == id
            select new ProductResponse(
                product.Id,
                product.Name,
                product.Description,
                product.Price,
                product.CategoryId,
                category.Name,
                product.Sku,
                product.IsActive,
                product.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResponse<ProductResponse>> GetPagedAsync(
        GetProductsQuery query,
        CancellationToken cancellationToken = default)
    {
        var queryable =
            from product in dbContext.Products.AsNoTracking()
            join category in dbContext.Categories.AsNoTracking()
                on product.CategoryId equals category.Id
            select new { Product = product, CategoryName = category.Name };

        if (query.CategoryId.HasValue)
        {
            queryable = queryable.Where(x => x.Product.CategoryId == query.CategoryId.Value);
        }

        if (query.IsActive.HasValue)
        {
            queryable = queryable.Where(x => x.Product.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var searchLower = query.Search.ToLower();
            queryable = queryable.Where(x =>
                x.Product.Name.ToLower().Contains(searchLower) ||
                x.Product.Sku.ToLower().Contains(searchLower));
        }

        var totalCount = await queryable.CountAsync(cancellationToken);

        queryable = query.Sort switch
        {
            "price_asc" => queryable.OrderBy(x => x.Product.Price).ThenBy(x => x.Product.Id),
            "price_desc" => queryable.OrderByDescending(x => x.Product.Price).ThenBy(x => x.Product.Id),
            "name_asc" => queryable.OrderBy(x => x.Product.Name).ThenBy(x => x.Product.Id),
            _ => queryable.OrderByDescending(x => x.Product.CreatedAt).ThenBy(x => x.Product.Id)
        };

        var items = await queryable
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new ProductResponse(
                x.Product.Id,
                x.Product.Name,
                x.Product.Description,
                x.Product.Price,
                x.Product.CategoryId,
                x.CategoryName,
                x.Product.Sku,
                x.Product.IsActive,
                x.Product.CreatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResponse<ProductResponse>(
            items,
            query.Page,
            query.PageSize,
            totalCount);
    }

    public async Task<bool> ExistsBySkuAsync(
        string sku,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSku = sku.Trim().ToUpperInvariant();

        return await dbContext.Products
            .AsNoTracking()
            .AnyAsync(
                p => p.Sku == normalizedSku && (!excludeId.HasValue || p.Id != excludeId.Value),
                cancellationToken);
    }

    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        await dbContext.Products.AddAsync(product, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A product with the same SKU already exists.");
        }
    }
}
