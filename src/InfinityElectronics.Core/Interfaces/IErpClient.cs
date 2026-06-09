namespace InfinityElectronics.Core.Interfaces;

public interface IErpClient
{
    Task<IReadOnlyList<ErpProduct>> FetchProductsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ErpCategory>> FetchCategoriesAsync(CancellationToken ct = default);
}

public sealed record ErpProduct(
    string Id,
    string Title,
    decimal Price,
    string Description,
    string Category,
    string? Image);

public sealed record ErpCategory(
    string Id,
    string Name,
    string Description);
