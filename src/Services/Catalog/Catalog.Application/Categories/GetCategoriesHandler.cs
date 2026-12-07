using Catalog.Application.Abstractions;
using Catalog.Application.Contracts;

namespace Catalog.Application.Categories;

public sealed class GetCategoriesHandler(ICategoryRepository categoryRepository)
{
    public async Task<IReadOnlyList<CategoryResponse>> HandleAsync(CancellationToken cancellationToken = default)
    {
        var categories = await categoryRepository.GetAllAsync(cancellationToken);

        return categories
            .Select(c => new CategoryResponse(c.Id, c.Name))
            .ToList();
    }
}
