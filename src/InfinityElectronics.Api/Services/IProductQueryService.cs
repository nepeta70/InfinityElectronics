using InfinityElectronics.Api.Models;

namespace InfinityElectronics.Api.Services;

public interface IProductQueryService
{
    Task<ProductDetailResponse?> GetProductDetailAsync(string id, CancellationToken cancellationToken = default);
    Task<PagedResult<ProductSummary>> GetProductsAsync(
        GetProductsRequest request,
        CancellationToken cancellationToken = default);
}
