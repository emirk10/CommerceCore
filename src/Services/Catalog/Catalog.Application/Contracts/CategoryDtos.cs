namespace Catalog.Application.Contracts;

public sealed record CreateCategoryRequest(string Name);

public sealed record UpdateCategoryRequest(string Name);

public sealed record CategoryResponse(Guid Id, string Name);
