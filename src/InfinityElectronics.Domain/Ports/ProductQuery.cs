namespace InfinityElectronics.Domain.Ports;

/// <summary>Encapsulates all filtering/paging for product queries.</summary>
public sealed record ProductQuery(
    string? CategoryId = null,
    string? Search = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    int Page = 1,
    int PageSize = 20);
