using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Products;

public sealed class UpdateProductHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository)
{
    public async Task<ProductResponse> HandleAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with id '{id}' was not found.");

        product.UpdateDetails(
            request.Name,
            request.Description,
            request.CategoryId,
            request.Sku);

        product.UpdatePrice(request.Price);

        var category = await categoryRepository.GetByIdAsync(product.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with id '{product.CategoryId}' was not found.");

        if (await productRepository.ExistsBySkuAsync(product.Sku, excludeId: id, cancellationToken))
        {
            throw new ConflictException($"Product with SKU '{product.Sku}' already exists.");
        }

        await productRepository.SaveChangesAsync(cancellationToken);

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
}
