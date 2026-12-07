using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

public sealed class Category
{
    public const int MaxNameLength = 100;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // EF Core materialization için parametresiz private constructor; dışarıdan kuralsız nesne üretilemez.
    private Category()
    {
    }

    private Category(Guid id, string name)
    {
        Id = id;
        SetName(name);
    }

    public static Category Create(string name)
    {
        return new Category(Guid.NewGuid(), name);
    }

    public void Rename(string newName)
    {
        SetName(newName);
    }

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new CatalogDomainException("Category name cannot be empty.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new CatalogDomainException($"Category name cannot exceed {MaxNameLength} characters.");
        }

        Name = trimmed;
    }
}
