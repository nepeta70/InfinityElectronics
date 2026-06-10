using FluentValidation;
using InfinityElectronics.Api.Models;
using InfinityElectronics.Api.Services;
using InfinityElectronics.Api.Validators;
using InfinityElectronics.Infrastructure.CacheKeys;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace InfinityElectronics.Api.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/v1/products")
            .WithTags("Products");

        group.MapGet("/", ListProducts)
            .WithName("ListProducts")
            .WithSummary("List products")
            .WithDescription("Returns a paginated, filterable list of products.")
            .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(60))
                           .SetVaryByQuery("*")
                           .Tag(CacheKeys.ProductAll)
                           .Tag(CacheKeys.ProductList));

        group.MapGet("/{id}", GetProduct)
            .WithName("GetProduct")
            .WithSummary("Get product by ID")
            .WithDescription("Returns full product details including category.")
            .CacheOutput(p => p.Expire(TimeSpan.FromSeconds(120))
                .Tag(CacheKeys.ProductAll));

        return app;
    }

    internal static async Task<Results<Ok<PagedResult<ProductSummary>>, BadRequest<ProblemResponse>>> ListProducts(
        [AsParameters] GetProductsRequest request,
        [FromServices] IProductQueryService service,
        CancellationToken ct = default)
    {
        var validationResult = new GetProductsRequestValidator().Validate(request);
        if (!validationResult.IsValid)
        {
            return TypedResults.BadRequest(new ProblemResponse("Invalid request parameters."));
        }

        var result = await service.GetProductsAsync(request, ct);

        return TypedResults.Ok(result);
    }

    internal static async Task<Results<Ok<ProductDetailResponse>, NotFound<ProblemResponse>>> GetProduct(
        string id,
        [FromServices] IProductQueryService service,
        CancellationToken ct = default)
    {
        var product = await service.GetProductDetailAsync(id, ct);

        if (product is null)
            return TypedResults.NotFound(new ProblemResponse($"Product '{id}' not found."));

        return TypedResults.Ok(product);
    }
}
