using System.Net.Http.Json;
using InfinityElectronics.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InfinityElectronics.ERP.Sync;

public sealed class ErpClientOptions
{
    public required string ProductsUrl { get; init; }
    public required string CategoriesUrl { get; init; }
}

public sealed class ErpHttpClient(
    HttpClient http,
    IOptions<ErpClientOptions> options,
    ILogger<ErpHttpClient> logger) : IErpClient
{
    private readonly ErpClientOptions _opts = options.Value;

    public async Task<IReadOnlyList<ErpProduct>> FetchProductsAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching products from ERP: {Url}", _opts.ProductsUrl);

        var dtos = await http.GetFromJsonAsync<List<ErpProductDto>>(_opts.ProductsUrl, ct) ?? [];
        return [.. dtos.Select(d => new ErpProduct(d.Id, d.Title, d.Price, d.Description, d.Category, d.Image))];
    }

    public async Task<IReadOnlyList<ErpCategory>> FetchCategoriesAsync(CancellationToken ct = default)
    {
        logger.LogInformation("Fetching categories from ERP: {Url}", _opts.CategoriesUrl);

        var dtos = await http.GetFromJsonAsync<List<ErpCategoryDto>>(_opts.CategoriesUrl, ct) ?? [];
        return [.. dtos.Select(d => new ErpCategory(d.Id, d.Name, d.Description))];
    }

    // Private DTOs that mirror the ERP JSON shape exactly
    private sealed record ErpProductDto(string Id, string Title, decimal Price, string Description, string Category, string? Image);
    private sealed record ErpCategoryDto(string Id, string Name, string Description);
}
