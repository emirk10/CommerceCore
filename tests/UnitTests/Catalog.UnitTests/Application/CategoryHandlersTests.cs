using Catalog.Application.Categories;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Catalog.UnitTests.Fakes;

namespace Catalog.UnitTests.Application;

public sealed class CategoryHandlersTests
{
    [Fact]
    public async Task CreateCategory_WithValidUniqueName_PersistsAndReturnsResponse()
    {
        var repository = new FakeCategoryRepository();
        var handler = new CreateCategoryHandler(repository);

        var response = await handler.HandleAsync(new CreateCategoryRequest("  Elektronik  "));

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Elektronik", response.Name);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateCategory_WhenDuplicateNameExists_ThrowsConflictException()
    {
        var repository = new FakeCategoryRepository();
        repository.Seed(Category.Create("Elektronik"));
        var handler = new CreateCategoryHandler(repository);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(new CreateCategoryRequest("elektronik")));

        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateCategory_WhenNameViolatesDomainRule_FailsFastWithoutQueryingRepository()
    {
        var repository = new FakeCategoryRepository();
        var handler = new CreateCategoryHandler(repository);

        await Assert.ThrowsAsync<CatalogDomainException>(() =>
            handler.HandleAsync(new CreateCategoryRequest("   ")));

        Assert.Equal(0, repository.ReadCallCount);
        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task GetCategories_ReturnsAlphabeticallyOrderedCategories()
    {
        var repository = new FakeCategoryRepository();
        repository.Seed(Category.Create("Kitap"), Category.Create("Bilgisayar"));
        var handler = new GetCategoriesHandler(repository);

        var result = await handler.HandleAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal("Bilgisayar", result[0].Name);
        Assert.Equal("Kitap", result[1].Name);
    }

    [Fact]
    public async Task GetCategoryById_WhenNotFound_ThrowsNotFoundException()
    {
        var repository = new FakeCategoryRepository();
        var handler = new GetCategoryByIdHandler(repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateCategory_WithSameNameOnOwnRecord_SucceedsWithoutConflict()
    {
        var existing = Category.Create("Elektronik");
        var repository = new FakeCategoryRepository();
        repository.Seed(existing);
        var handler = new UpdateCategoryHandler(repository);

        var updated = await handler.HandleAsync(existing.Id, new UpdateCategoryRequest("Elektronik"));

        Assert.Equal("Elektronik", updated.Name);
        Assert.Equal(1, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateCategory_WhenAnotherCategoryHasTargetName_ThrowsConflictException()
    {
        var first = Category.Create("Elektronik");
        var second = Category.Create("Ev & Yaşam");
        var repository = new FakeCategoryRepository();
        repository.Seed(first, second);
        var handler = new UpdateCategoryHandler(repository);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(second.Id, new UpdateCategoryRequest("elektronik")));

        Assert.Equal(0, repository.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateCategory_WhenCategoryDoesNotExist_ThrowsNotFoundException()
    {
        var repository = new FakeCategoryRepository();
        var handler = new UpdateCategoryHandler(repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(Guid.NewGuid(), new UpdateCategoryRequest("Elektronik")));
    }
}
