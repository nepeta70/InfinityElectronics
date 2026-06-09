using InfinityElectronics.Core.Models;

namespace InfinityElectronics.Core.Interfaces;

public interface IProductRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetProductsAsync(
        ProductQuery query, CancellationToken ct = default);

    Task<Product?> GetByIdAsync(string id, CancellationToken ct = default);

    Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default);
    Task UpsertAsync(IEnumerable<Category> categories, CancellationToken ct = default);
}

/// <summary>Encapsulates all filtering/paging for product queries.</summary>
public sealed record ProductQuery(
    string? CategoryId = null,
    string? Search = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    int Page = 1,
    int PageSize = 24);
