using Catalog.Application.Common;
using Catalog.Application.Contracts;
using Catalog.Domain.Entities;

namespace Catalog.Application.Abstractions;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProductResponse?> GetReadByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResponse<ProductResponse>> GetPagedAsync(GetProductsQuery query, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySkuAsync(string sku, Guid? excludeId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
