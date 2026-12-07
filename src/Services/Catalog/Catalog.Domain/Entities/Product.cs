using Catalog.Domain.Exceptions;

namespace Catalog.Domain.Entities;

public sealed class Product
{
    public const int MaxNameLength = 200;
    public const int MaxDescriptionLength = 1000;
    public const int MaxSkuLength = 64;

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public Guid CategoryId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // EF Core materialization için parametresiz private constructor.
    private Product()
    {
    }

    private Product(
        Guid id,
        string name,
        string? description,
        decimal price,
        Guid categoryId,
        string sku,
        DateTime createdAt)
    {
        Id = id;
        SetName(name);
        SetDescription(description);
        UpdatePrice(price);
        SetCategory(categoryId);
        SetSku(sku);
        IsActive = true;
        CreatedAt = createdAt;
    }

    public static Product Create(
        string name,
        string? description,
        decimal price,
        Guid categoryId,
        string sku)
    {
        return new Product(
            Guid.NewGuid(),
            name,
            description,
            price,
            categoryId,
            sku,
            DateTime.UtcNow);
    }

    public void UpdateDetails(
        string name,
        string? description,
        Guid categoryId,
        string sku)
    {
        SetName(name);
        SetDescription(description);
        SetCategory(categoryId);
        SetSku(sku);
    }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice <= 0)
        {
            throw new CatalogDomainException("Product price must be greater than zero.");
        }

        Price = newPrice;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new CatalogDomainException("Product name cannot be empty.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new CatalogDomainException($"Product name cannot exceed {MaxNameLength} characters.");
        }

        Name = trimmed;
    }

    private void SetDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            Description = null;
            return;
        }

        var trimmed = description.Trim();

        if (trimmed.Length > MaxDescriptionLength)
        {
            throw new CatalogDomainException($"Product description cannot exceed {MaxDescriptionLength} characters.");
        }

        Description = trimmed;
    }

    private void SetCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty)
        {
            throw new CatalogDomainException("CategoryId cannot be empty.");
        }

        CategoryId = categoryId;
    }

    private void SetSku(string sku)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new CatalogDomainException("Product SKU cannot be empty.");
        }

        var normalized = sku.Trim().ToUpperInvariant();

        if (normalized.Length > MaxSkuLength)
        {
            throw new CatalogDomainException($"Product SKU cannot exceed {MaxSkuLength} characters.");
        }

        Sku = normalized;
    }
}
