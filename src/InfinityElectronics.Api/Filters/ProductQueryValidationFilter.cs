using InfinityElectronics.Api.Models;

namespace InfinityElectronics.Api.Filters;

public class ProductRequestValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<GetProductsRequest>().FirstOrDefault();

        if (request is null)
        {
            return TypedResults.BadRequest(new ProblemResponse("Invalid request structure."));
        }

        // 1. Decoupled Validation
        if (request.Page < 1)
            return TypedResults.BadRequest(new ProblemResponse("page must be >= 1"));

        if (request.PageSize is < 1 or > 100)
            return TypedResults.BadRequest(new ProblemResponse("pageSize must be between 1 and 100"));

        if (request.MinPrice > request.MaxPrice)
            return TypedResults.BadRequest(new ProblemResponse("minPrice must be <= maxPrice"));

        return await next(context);
    }
}