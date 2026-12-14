using Catalog.Application.Categories;
using Catalog.Application.Contracts;

namespace Catalog.API.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/categories")
            .WithTags("Categories");

        group.MapGet("/", async (
            GetCategoriesHandler handler,
            CancellationToken cancellationToken) =>
        {
            var categories = await handler.HandleAsync(cancellationToken);
            return TypedResults.Ok(categories);
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            GetCategoryByIdHandler handler,
            CancellationToken cancellationToken) =>
        {
            var category = await handler.HandleAsync(id, cancellationToken);
            return TypedResults.Ok(category);
        })
        .WithName("GetCategoryById")
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            CreateCategoryRequest request,
            CreateCategoryHandler handler,
            CancellationToken cancellationToken) =>
        {
            var created = await handler.HandleAsync(request, cancellationToken);
            return TypedResults.CreatedAtRoute(created, "GetCategoryById", new { id = created.Id });
        })
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateCategoryRequest request,
            UpdateCategoryHandler handler,
            CancellationToken cancellationToken) =>
        {
            var updated = await handler.HandleAsync(id, request, cancellationToken);
            return TypedResults.Ok(updated);
        })
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
