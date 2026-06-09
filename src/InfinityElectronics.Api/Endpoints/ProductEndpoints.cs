using InfinityElectronics.Api.Filters;
using InfinityElectronics.Api.Models;
using InfinityElectronics.Domain.Ports;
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
            .WithDescription("Returns a paginated, filterable list of products.")
            .AddEndpointFilter<ProductRequestValidationFilter>();

        group.MapGet("/{id}", GetProduct)
            .WithName("GetProduct")
            .WithSummary("Get product by ID")
            .WithDescription("Returns full product details including category.")
            .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(120)));

        return app;
    }

    // ── Handlers ─────────────────────────────────────────────────────────────

    internal static async Task<Results<Ok<PagedResult<ProductSummary>>, BadRequest<ProblemResponse>>> ListProducts(
        [AsParameters] GetProductsRequest request,
        IProductReadRepository repo,
        CancellationToken ct = default)
    {
        // Explicitly map the sanitized public DTO parameters to your internal domain query
        var query = new ProductQuery(
            request.CategoryId?.Trim(),
            request.Search?.Trim(),
            request.MinPrice,
            request.MaxPrice,
            request.Page,
            request.PageSize
        );

        // Send the internal query to your repository
        var (items, total) = await repo.GetProductsAsync(query, ct);

        var summaries = items
            .Select(p => new ProductSummary(p.Id, p.Title, p.Price, p.Image, p.Category?.Name))
            .ToList();

        return TypedResults.Ok(new PagedResult<ProductSummary>(
            summaries,
            request.Page,
            request.PageSize,
            total,
            TotalPages: (int)Math.Ceiling((double)total / request.PageSize)));
    }

    internal static async Task<Results<Ok<ProductDetailResponse>, NotFound<ProblemResponse>>> GetProduct(
        string id,
        IProductReadRepository repo,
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
