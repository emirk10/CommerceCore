using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;

namespace Catalog.UnitTests.Domain;

public sealed class CategoryTests
{
    [Fact]
    public void Create_WithValidName_TrimsNameAndGeneratesId()
    {
        var category = Category.Create("  Elektronik  ");

        Assert.NotEqual(Guid.Empty, category.Id);
        Assert.Equal("Elektronik", category.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyOrWhitespaceName_ThrowsCatalogDomainException(string invalidName)
    {
        Assert.Throws<CatalogDomainException>(() => Category.Create(invalidName));
    }

    [Fact]
    public void Create_WhenNameExceedsMaxLength_ThrowsCatalogDomainException()
    {
        var tooLongName = new string('a', Category.MaxNameLength + 1);

        Assert.Throws<CatalogDomainException>(() => Category.Create(tooLongName));
    }

    [Fact]
    public void Rename_WithValidName_UpdatesAndTrimsName()
    {
        var category = Category.Create("Elektronik");

        category.Rename("  Bilgisayar & Elektronik  ");

        Assert.Equal("Bilgisayar & Elektronik", category.Name);
    }

    [Fact]
    public void Rename_WithInvalidName_ThrowsAndPreservesExistingName()
    {
        var category = Category.Create("Elektronik");

        Assert.Throws<CatalogDomainException>(() => category.Rename("   "));
        Assert.Equal("Elektronik", category.Name);
    }
}
