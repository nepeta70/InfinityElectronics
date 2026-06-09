using InfinityElectronics.Api.Models;
using InfinityElectronics.Core.Interfaces;

namespace InfinityElectronics.Api.Endpoints;

public class ProductQueryValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Extract the ProductQuery object from the parameters
        var query = context.Arguments.OfType<ProductQuery>().FirstOrDefault();

        if (query is null)
        {
            return TypedResults.BadRequest(new ProblemResponse("Invalid request payload."));
        }

        // 1. Validation Logic
        if (query.Page < 1)
            return TypedResults.BadRequest(new ProblemResponse("page must be >= 1"));

        if (query.PageSize is < 1 or > 100)
            return TypedResults.BadRequest(new ProblemResponse("pageSize must be between 1 and 100"));

        if (query.MinPrice > query.MaxPrice)
            return TypedResults.BadRequest(new ProblemResponse("minPrice must be <= maxPrice"));

        // 2. Sanitization Logic (Example: Trimming search inputs safely)
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var sanitizedSearch = query.Search.Trim();

            // Reconstruct the argument with sanitized data if changes are needed
            var sanitizedQuery = query with { Search = sanitizedSearch };

            // Update the context argument index where ProductQuery lives
            int index = context.Arguments.IndexOf(query);
            context.Arguments[index] = sanitizedQuery;
        }

        // Validation passed and input sanitized -> proceed to the endpoint handler
        return await next(context);
    }
}