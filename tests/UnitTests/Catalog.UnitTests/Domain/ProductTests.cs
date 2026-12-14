using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;

namespace Catalog.UnitTests.Domain;

public sealed class ProductTests
{
    [Fact]
    public void Create_WithValidInputs_NormalizesFieldsAndDefaultsToActive()
    {
        var categoryId = Guid.NewGuid();

        var product = Product.Create(
            name: "  Mekanik Klavye  ",
            description: "  Tactile switch  ",
            price: 2499.90m,
            categoryId: categoryId,
            sku: "  kb-mech-01  ");

        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal("Mekanik Klavye", product.Name);
        Assert.Equal("Tactile switch", product.Description);
        Assert.Equal(2499.90m, product.Price);
        Assert.Equal(categoryId, product.CategoryId);
        Assert.Equal("KB-MECH-01", product.Sku);
        Assert.True(product.IsActive);
        Assert.Equal(DateTimeKind.Utc, product.CreatedAt.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithNullOrWhitespaceDescription_NormalizesDescriptionToNull(string? description)
    {
        var product = Product.Create("Klavye", description, 100m, Guid.NewGuid(), "SKU-01");

        Assert.Null(product.Description);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-150)]
    public void Create_WithNonPositivePrice_ThrowsCatalogDomainException(decimal invalidPrice)
    {
        Assert.Throws<CatalogDomainException>(() =>
            Product.Create("Klavye", null, invalidPrice, Guid.NewGuid(), "SKU-01"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceName_ThrowsCatalogDomainException(string invalidName)
    {
        Assert.Throws<CatalogDomainException>(() =>
            Product.Create(invalidName, null, 100m, Guid.NewGuid(), "SKU-01"));
    }

    [Fact]
    public void Create_WhenNameExceedsMaxLength_ThrowsCatalogDomainException()
    {
        var tooLongName = new string('a', Product.MaxNameLength + 1);

        Assert.Throws<CatalogDomainException>(() =>
            Product.Create(tooLongName, null, 100m, Guid.NewGuid(), "SKU-01"));
    }

    [Fact]
    public void Create_WhenDescriptionExceedsMaxLength_ThrowsCatalogDomainException()
    {
        var tooLongDescription = new string('d', Product.MaxDescriptionLength + 1);

        Assert.Throws<CatalogDomainException>(() =>
            Product.Create("Klavye", tooLongDescription, 100m, Guid.NewGuid(), "SKU-01"));
    }

    [Fact]
    public void Create_WithEmptyCategoryId_ThrowsCatalogDomainException()
    {
        Assert.Throws<CatalogDomainException>(() =>
            Product.Create("Klavye", null, 100m, Guid.Empty, "SKU-01"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceSku_ThrowsCatalogDomainException(string invalidSku)
    {
        Assert.Throws<CatalogDomainException>(() =>
            Product.Create("Klavye", null, 100m, Guid.NewGuid(), invalidSku));
    }

    [Fact]
    public void Create_WhenSkuExceedsMaxLength_ThrowsCatalogDomainException()
    {
        var tooLongSku = new string('s', Product.MaxSkuLength + 1);

        Assert.Throws<CatalogDomainException>(() =>
            Product.Create("Klavye", null, 100m, Guid.NewGuid(), tooLongSku));
    }

    [Fact]
    public void UpdateDetails_And_UpdatePrice_WithValidValues_UpdatesProduct()
    {
        var product = Product.Create("Eski Ad", "Eski Açıklama", 100m, Guid.NewGuid(), "OLD-01");
        var newCategoryId = Guid.NewGuid();

        product.UpdateDetails("  Yeni Ad  ", "  Yeni Açıklama  ", newCategoryId, "  new-02  ");
        product.UpdatePrice(250.75m);

        Assert.Equal("Yeni Ad", product.Name);
        Assert.Equal("Yeni Açıklama", product.Description);
        Assert.Equal(newCategoryId, product.CategoryId);
        Assert.Equal("NEW-02", product.Sku);
        Assert.Equal(250.75m, product.Price);
    }

    [Fact]
    public void UpdatePrice_WithNonPositivePrice_ThrowsAndPreservesExistingPrice()
    {
        var product = Product.Create("Klavye", null, 100m, Guid.NewGuid(), "SKU-01");

        Assert.Throws<CatalogDomainException>(() => product.UpdatePrice(0m));
        Assert.Equal(100m, product.Price);
    }

    [Fact]
    public void Deactivate_And_Activate_TogglesIsActiveState()
    {
        var product = Product.Create("Klavye", null, 100m, Guid.NewGuid(), "SKU-01");

        product.Deactivate();
        Assert.False(product.IsActive);

        product.Activate();
        Assert.True(product.IsActive);
    }
}
