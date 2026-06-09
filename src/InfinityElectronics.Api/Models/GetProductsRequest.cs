namespace InfinityElectronics.Api.Models;

public record GetProductsRequest(
    string? CategoryId = null,
    string? Search = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    int Page = 1,
    int PageSize = 24
);
