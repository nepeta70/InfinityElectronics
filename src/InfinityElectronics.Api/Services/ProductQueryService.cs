using InfinityElectronics.Api.Models;
using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;

namespace InfinityElectronics.Api.Services;

public sealed class ProductQueryService(IProductReadRepository productRepository, CachedCategoryService categoryService) : IProductQueryService
{
    public async Task<ProductDetailResponse?> GetProductDetailAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var categories = await categoryService.GetLookupAsync(cancellationToken);
        categories.TryGetValue(product.CategoryId, out var category);

        return new ProductDetailResponse(
            product.Id,
            product.Title,
            product.Price,
            product.Description,
            product.Image,
            category,
            product.LastSyncedAt);
    }

    public async Task<PagedResult<ProductSummary>> GetProductsAsync(
        GetProductsRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = new ProductQuery(
            request.CategoryId?.Trim(),
            request.Search?.Trim(),
            request.MinPrice,
            request.MaxPrice,
            request.Page,
            request.PageSize
        );

        var (items, totalCount) = await productRepository.GetProductsAsync(query, cancellationToken);

        var categories = await categoryService.GetLookupAsync(cancellationToken);

        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var summaries = items
            .Select(p => new ProductSummary(p.Id, p.Title, p.Price, p.Image, categories.GetValueOrDefault(p.CategoryId)?.Name))
            .ToList();

        return new PagedResult<ProductSummary>(
            summaries,
            Math.Max(request.Page, 1),
            pageSize,
            totalCount,
            totalPages);
    }
}
