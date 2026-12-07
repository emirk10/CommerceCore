using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;
using Catalog.Domain.Entities;

namespace Catalog.Application.Products;

public sealed class CreateProductHandler(
    IProductRepository productRepository,
    ICategoryRepository categoryRepository)
{
    public async Task<ProductResponse> HandleAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        // Önce domain kurallarını (fiyat > 0, SKU normalizasyonu vb.) bellekte doğrula; geçersizse DB'ye gitme.
        var product = Product.Create(
            request.Name,
            request.Description,
            request.Price,
            request.CategoryId,
            request.Sku);

        var category = await categoryRepository.GetByIdAsync(product.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with id '{product.CategoryId}' was not found.");

        if (await productRepository.ExistsBySkuAsync(product.Sku, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Product with SKU '{product.Sku}' already exists.");
        }

        await productRepository.AddAsync(product, cancellationToken);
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
