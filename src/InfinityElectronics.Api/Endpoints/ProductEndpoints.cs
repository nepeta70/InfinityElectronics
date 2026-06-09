using InfinityElectronics.Api.Models;
using InfinityElectronics.Core.Interfaces;
using Microsoft.AspNetCore.Http.HttpResults;

namespace InfinityElectronics.Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/v1/products")
            .WithTags("Products")
            .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(60)).SetVaryByQuery("*"));

        group.MapGet("/", ListProducts)
            .WithName("ListProducts")
            .WithSummary("List products")
            .WithDescription("Returns a paginated, filterable list of products.");

        group.MapGet("/{id}", GetProduct)
            .WithName("GetProduct")
            .WithSummary("Get product by ID")
            .WithDescription("Returns full product details including category.")
            .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(120)));

        return app;
    }

    // ── Handlers ─────────────────────────────────────────────────────────────

    internal static async Task<Results<Ok<ProductListResponse>, BadRequest<ProblemResponse>>> ListProducts(
        IProductRepository repo,
        string? categoryId = null,
        string? search = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int page = 1,
        int pageSize = 24,
        CancellationToken ct = default)
    {
        if (page < 1)
            return TypedResults.BadRequest(new ProblemResponse("page must be >= 1"));

        if (pageSize is < 1 or > 100)
            return TypedResults.BadRequest(new ProblemResponse("pageSize must be between 1 and 100"));

        if (minPrice > maxPrice)
            return TypedResults.BadRequest(new ProblemResponse("minPrice must be <= maxPrice"));

        var query = new ProductQuery(categoryId, search, minPrice, maxPrice, page, pageSize);
        var (items, total) = await repo.GetProductsAsync(query, ct);

        var summaries = items
            .Select(p => new ProductSummary(p.Id, p.Title, p.Price, p.Image, p.Category?.Name))
            .ToList();

        return TypedResults.Ok(new ProductListResponse(
            summaries,
            page,
            pageSize,
            total,
            TotalPages: (int)Math.Ceiling((double)total / pageSize)));
    }

    internal static async Task<Results<Ok<ProductDetailResponse>, NotFound<ProblemResponse>>> GetProduct(
        string id,
        IProductRepository repo,
        CancellationToken ct = default)
    {
        var product = await repo.GetByIdAsync(id, ct);

        if (product is null)
            return TypedResults.NotFound(new ProblemResponse($"Product '{id}' not found."));

        var category = product.Category is { } cat
            ? new CategoryDto(cat.Id, cat.Name)
            : null;

        return TypedResults.Ok(new ProductDetailResponse(
            product.Id,
            product.Title,
            product.Price,
            product.Description,
            product.Image,
            category,
            product.LastSyncedAt));
    }
}
