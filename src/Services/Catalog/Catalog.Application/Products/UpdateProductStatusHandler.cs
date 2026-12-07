using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Products;

public sealed class UpdateProductStatusHandler(IProductRepository productRepository)
{
    public async Task HandleAsync(
        Guid id,
        UpdateProductStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with id '{id}' was not found.");

        if (request.IsActive)
        {
            product.Activate();
        }
        else
        {
            product.Deactivate();
        }

        await productRepository.SaveChangesAsync(cancellationToken);
    }
}
