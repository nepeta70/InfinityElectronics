using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Models;
using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using Xunit;

namespace InfinityElectronics.Api.Tests;

public sealed class ProductEndpointsTests
{
    private static readonly Category Laptops = new()
        { Id = "cat-01", Name = "Laptops", Description = "Portable computers" };

    private static readonly Product SampleProduct = new()
    {
        Id = "el-01", Title = "UltraThin Laptop", Price = 999.99m,
        Description = "Sleek laptop", CategoryId = "cat-01",
        Category = Laptops, LastSyncedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
    };

    // ── ListProducts ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ListProducts_ReturnsOk_WithPaginatedItems()
    {
        var repo = new Mock<IProductReadRepository>();
        repo.Setup(r => r.GetProductsAsync(It.IsAny<ProductQuery>(), default))
            .ReturnsAsync(((IReadOnlyList<Product>)[SampleProduct], 1));

        var result = await ProductEndpoints.ListProducts(new GetProductsRequest(), repo.Object, TestContext.Current.CancellationToken);

        var ok = Assert.IsType<Ok<PagedResult<ProductSummary>>>(result.Result);
        Assert.Equal(1, ok.Value!.TotalCount);
        Assert.Single(ok.Value.Items);
    }

    // ── GetProduct ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetProduct_ReturnsDetail_WhenFound()
    {
        var repo = new Mock<IProductReadRepository>();
        repo.Setup(r => r.GetByIdAsync("el-01", default)).ReturnsAsync(SampleProduct);

        var result = await ProductEndpoints.GetProduct("el-01", repo.Object, TestContext.Current.CancellationToken);

        var ok = Assert.IsType<Ok<ProductDetailResponse>>(result.Result);
        Assert.Equal("el-01", ok.Value!.Id);
        Assert.Equal("Laptops", ok.Value.Category!.Name);
    }

    [Fact]
    public async Task GetProduct_ReturnsNotFound_WhenMissing()
    {
        var repo = new Mock<IProductReadRepository>();
        repo.Setup(r => r.GetByIdAsync("el-99", default)).ReturnsAsync((Product?)null);

        var result = await ProductEndpoints.GetProduct("el-99", repo.Object, TestContext.Current.CancellationToken);

        var notFound = Assert.IsType<NotFound<ProblemResponse>>(result.Result);
        Assert.Contains("el-99", notFound.Value!.Error);
    }
}
