namespace InfinityElectronics.Api.Models;

public sealed record ProductDetailResponse(
    string Id,
    string Title,
    decimal Price,
    string Description,
    string? Image,
    CategoryDto? Category,
    DateTime LastSyncedAt);

public sealed record ProductSummary(
    string Id,
    string Title,
    decimal Price,
    string? Image,
    string? CategoryName);

public sealed record ProductListResponse(
    IReadOnlyList<ProductSummary> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record CategoryDto(string Id, string Name);

public sealed record ProblemResponse(string Error);
