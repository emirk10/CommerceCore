namespace Catalog.Application.Contracts;

public sealed record CreateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string Sku);

public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string Sku);

public sealed record UpdateProductStatusRequest(bool IsActive);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string? Description,
    decimal Price,
    Guid CategoryId,
    string CategoryName,
    string Sku,
    bool IsActive,
    DateTime CreatedAt);

public sealed record GetProductsQuery(
    int Page = 1,
    int PageSize = 12,
    Guid? CategoryId = null,
    string? Search = null,
    bool? IsActive = true,
    string? Sort = "newest");
