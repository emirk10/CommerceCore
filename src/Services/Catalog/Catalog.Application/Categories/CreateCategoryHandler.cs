using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;
using Catalog.Domain.Entities;

namespace Catalog.Application.Categories;

public sealed class CreateCategoryHandler(ICategoryRepository categoryRepository)
{
    public async Task<CategoryResponse> HandleAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        // Önce domain kurallarını (boşluk, trim, uzunluk) bellekte çalıştır; geçersizse DB'ye hiç gitme.
        var category = Category.Create(request.Name);

        if (await categoryRepository.ExistsByNameAsync(category.Name, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"Category '{category.Name}' already exists.");
        }

        await categoryRepository.AddAsync(category, cancellationToken);
        await categoryRepository.SaveChangesAsync(cancellationToken);

        return new CategoryResponse(category.Id, category.Name);
    }
}
