using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;

namespace Catalog.Application.Categories;

public sealed class GetCategoryByIdHandler(ICategoryRepository categoryRepository)
{
    public async Task<CategoryResponse> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with id '{id}' was not found.");

        return new CategoryResponse(category.Id, category.Name);
    }
}
