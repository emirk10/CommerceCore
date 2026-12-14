using Catalog.Application.Abstractions;
using Catalog.Domain.Entities;

namespace Catalog.UnitTests.Fakes;

internal sealed class FakeCategoryRepository : ICategoryRepository
{
    private readonly List<Category> _categories = [];

    public int ReadCallCount { get; private set; }
    public int SaveChangesCallCount { get; private set; }

    public void Seed(params Category[] categories)
    {
        _categories.AddRange(categories);
    }

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        var category = _categories.FirstOrDefault(c => c.Id == id);
        return Task.FromResult(category);
    }

    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        IReadOnlyList<Category> ordered = _categories
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Task.FromResult(ordered);
    }

    public Task<bool> ExistsByNameAsync(
        string name,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        ReadCallCount++;
        var trimmed = name.Trim();
        var exists = _categories.Any(c =>
            string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase) &&
            (!excludeId.HasValue || c.Id != excludeId.Value));

        return Task.FromResult(exists);
    }

    public Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        _categories.Add(category);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}
