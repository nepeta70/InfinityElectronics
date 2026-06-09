using InfinityElectronics.Domain.Models;

namespace InfinityElectronics.Domain.Ports;

public interface IProductReadRepository
{
    Task<(IReadOnlyList<Product> Items, int TotalCount)> GetProductsAsync(
        ProductQuery query, CancellationToken ct = default);

    Task<Product?> GetByIdAsync(string id, CancellationToken ct = default);
}

public interface IProductWriteRepository
{
    Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default);
}