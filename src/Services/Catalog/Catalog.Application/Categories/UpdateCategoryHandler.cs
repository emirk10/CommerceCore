using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Categories;

public sealed class UpdateCategoryHandler(ICategoryRepository categoryRepository)
{
    public async Task<CategoryResponse> HandleAsync(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with id '{id}' was not found.");

        category.Rename(request.Name);

        if (await categoryRepository.ExistsByNameAsync(category.Name, excludeId: id, cancellationToken))
        {
            throw new ConflictException($"Category '{category.Name}' already exists.");
        }

        await categoryRepository.SaveChangesAsync(cancellationToken);

        return new CategoryResponse(category.Id, category.Name);
    }
}
