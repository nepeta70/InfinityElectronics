using InfinityElectronics.Domain.Models;

namespace InfinityElectronics.Domain.Ports;

public interface IProductReadRepository
{
    Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> GetProductsAsync(
        ProductQuery query, CancellationToken ct = default);

    Task<ProductDto?> GetByIdAsync(string id, CancellationToken ct = default);
}

public interface IProductWriteRepository
{
    Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default);
}