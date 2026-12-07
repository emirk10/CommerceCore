using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Products;

public sealed class GetProductByIdHandler(IProductRepository productRepository)
{
    public async Task<ProductResponse> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await productRepository.GetReadByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with id '{id}' was not found.");
    }
}
