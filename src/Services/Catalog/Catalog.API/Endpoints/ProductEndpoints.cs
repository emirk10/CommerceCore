using Catalog.Application.Contracts;
using Catalog.Application.Products;

namespace Catalog.API.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products");

        group.MapGet("/", async (
            GetProductsHandler handler,
            int page = 1,
            int pageSize = 12,
            Guid? categoryId = null,
            string? search = null,
            bool? isActive = true,
            string? sort = "newest",
            CancellationToken cancellationToken = default) =>
        {
            var query = new GetProductsQuery(
                Page: page,
                PageSize: pageSize,
                CategoryId: categoryId,
                Search: search,
                IsActive: isActive,
                Sort: sort);

            var result = await handler.HandleAsync(query, cancellationToken);
            return TypedResults.Ok(result);
        })
        .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id:guid}", async (
            Guid id,
            GetProductByIdHandler handler,
            CancellationToken cancellationToken) =>
        {
            var product = await handler.HandleAsync(id, cancellationToken);
            return TypedResults.Ok(product);
        })
        .WithName("GetProductById")
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            CreateProductRequest request,
            CreateProductHandler handler,
            CancellationToken cancellationToken) =>
        {
            var created = await handler.HandleAsync(request, cancellationToken);
            return TypedResults.CreatedAtRoute(created, "GetProductById", new { id = created.Id });
        })
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateProductRequest request,
            UpdateProductHandler handler,
            CancellationToken cancellationToken) =>
        {
            var updated = await handler.HandleAsync(id, request, cancellationToken);
            return TypedResults.Ok(updated);
        })
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id:guid}/status", async (
            Guid id,
            UpdateProductStatusRequest request,
            UpdateProductStatusHandler handler,
            CancellationToken cancellationToken) =>
        {
            await handler.HandleAsync(id, request, cancellationToken);
            return TypedResults.NoContent();
        })
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
