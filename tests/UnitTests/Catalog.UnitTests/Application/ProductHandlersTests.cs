using Catalog.Application.Common;
using Catalog.Application.Contracts;
using Catalog.Application.Exceptions;
using Catalog.Application.Products;
using Catalog.Domain.Entities;
using Catalog.Domain.Exceptions;
using Catalog.UnitTests.Fakes;

namespace Catalog.UnitTests.Application;

public sealed class ProductHandlersTests
{
    [Fact]
    public async Task CreateProduct_WithValidRequest_PersistsAndReturnsProductWithCategoryName()
    {
        var category = Category.Create("Bilgisayar");
        var categoryRepo = new FakeCategoryRepository();
        categoryRepo.Seed(category);
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new CreateProductHandler(productRepo, categoryRepo);

        var response = await handler.HandleAsync(new CreateProductRequest(
            Name: "  Mekanik Klavye  ",
            Description: "Hot-swap",
            Price: 2499.90m,
            CategoryId: category.Id,
            Sku: "  kb-001  "));

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Mekanik Klavye", response.Name);
        Assert.Equal("KB-001", response.Sku);
        Assert.Equal("Bilgisayar", response.CategoryName);
        Assert.True(response.IsActive);
        Assert.Equal(1, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateProduct_WhenPriceInvalid_FailsFastWithoutQueryingRepositories()
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new CreateProductHandler(productRepo, categoryRepo);

        await Assert.ThrowsAsync<CatalogDomainException>(() =>
            handler.HandleAsync(new CreateProductRequest("Klavye", null, 0m, Guid.NewGuid(), "KB-001")));

        Assert.Equal(0, categoryRepo.ReadCallCount);
        Assert.Equal(0, productRepo.ReadCallCount);
        Assert.Equal(0, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateProduct_WhenCategoryDoesNotExist_ThrowsNotFoundException()
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new CreateProductHandler(productRepo, categoryRepo);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(new CreateProductRequest("Klavye", null, 1500m, Guid.NewGuid(), "KB-001")));

        Assert.Equal(0, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task CreateProduct_WhenSkuAlreadyExists_ThrowsConflictException()
    {
        var category = Category.Create("Bilgisayar");
        var categoryRepo = new FakeCategoryRepository();
        categoryRepo.Seed(category);
        var productRepo = new FakeProductRepository(categoryRepo);
        productRepo.Seed(Product.Create("Mevcut Klavye", null, 1000m, category.Id, "KB-001"));
        var handler = new CreateProductHandler(productRepo, categoryRepo);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(new CreateProductRequest("Yeni Klavye", null, 1200m, category.Id, "  kb-001  ")));

        Assert.Equal(0, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task GetProductById_WhenMissing_ThrowsNotFoundException()
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new GetProductByIdHandler(productRepo);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.HandleAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetProducts_WhenPageIsLessThanOne_ThrowsValidationException(int invalidPage)
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new GetProductsHandler(productRepo);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(new GetProductsQuery(Page: invalidPage)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task GetProducts_WhenPageSizeOutOfRange_ThrowsValidationException(int invalidPageSize)
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new GetProductsHandler(productRepo);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(new GetProductsQuery(PageSize: invalidPageSize)));
    }

    [Fact]
    public async Task GetProducts_WhenSortIsUnsupported_ThrowsValidationException()
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new GetProductsHandler(productRepo);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.HandleAsync(new GetProductsQuery(Sort: "popular")));
    }

    [Fact]
    public async Task GetProducts_WithValidQuery_NormalizesSearchAndSortBeforeQuerying()
    {
        var categoryRepo = new FakeCategoryRepository();
        var productRepo = new FakeProductRepository(categoryRepo);
        var handler = new GetProductsHandler(productRepo);

        await handler.HandleAsync(new GetProductsQuery(
            Page: 1,
            PageSize: 12,
            Search: "  klavye  ",
            Sort: "  PRICE_ASC  "));

        Assert.NotNull(productRepo.LastQuery);
        Assert.Equal("klavye", productRepo.LastQuery!.Search);
        Assert.Equal("price_asc", productRepo.LastQuery.Sort);
    }

    [Fact]
    public async Task UpdateProduct_KeepingOwnSku_UpdatesAndSavesWithoutConflict()
    {
        var category = Category.Create("Bilgisayar");
        var categoryRepo = new FakeCategoryRepository();
        categoryRepo.Seed(category);

        var existing = Product.Create("Eski Klavye", "Eski", 1000m, category.Id, "KB-001");
        var productRepo = new FakeProductRepository(categoryRepo);
        productRepo.Seed(existing);

        var handler = new UpdateProductHandler(productRepo, categoryRepo);

        var updated = await handler.HandleAsync(
            existing.Id,
            new UpdateProductRequest("Pro Klavye", "Yeni", 1500m, category.Id, "kb-001"));

        Assert.Equal("Pro Klavye", updated.Name);
        Assert.Equal(1500m, updated.Price);
        Assert.Equal("KB-001", updated.Sku);
        Assert.Equal(1, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateProduct_WhenChangingSkuToAnotherProductsSku_ThrowsConflictException()
    {
        var category = Category.Create("Bilgisayar");
        var categoryRepo = new FakeCategoryRepository();
        categoryRepo.Seed(category);

        var first = Product.Create("Klavye 1", null, 1000m, category.Id, "KB-001");
        var second = Product.Create("Klavye 2", null, 1200m, category.Id, "KB-002");
        var productRepo = new FakeProductRepository(categoryRepo);
        productRepo.Seed(first, second);

        var handler = new UpdateProductHandler(productRepo, categoryRepo);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.HandleAsync(second.Id, new UpdateProductRequest("Klavye 2", null, 1200m, category.Id, "KB-001")));

        Assert.Equal(0, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public async Task UpdateProductStatus_TogglesStatusAndSaves()
    {
        var category = Category.Create("Bilgisayar");
        var categoryRepo = new FakeCategoryRepository();
        categoryRepo.Seed(category);

        var product = Product.Create("Klavye", null, 1000m, category.Id, "KB-001");
        var productRepo = new FakeProductRepository(categoryRepo);
        productRepo.Seed(product);

        var handler = new UpdateProductStatusHandler(productRepo);

        await handler.HandleAsync(product.Id, new UpdateProductStatusRequest(false));
        Assert.False(product.IsActive);

        await handler.HandleAsync(product.Id, new UpdateProductStatusRequest(true));
        Assert.True(product.IsActive);
        Assert.Equal(2, productRepo.SaveChangesCallCount);
    }

    [Fact]
    public void PagedResponse_CalculatesTotalPagesCorrectly()
    {
        var response = new PagedResponse<string>([], Page: 1, PageSize: 12, TotalCount: 25);

        Assert.Equal(3, response.TotalPages);
    }
}
