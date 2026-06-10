using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Models;
using InfinityElectronics.Api.Services;
using InfinityElectronics.Domain.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using Xunit;

namespace InfinityElectronics.Api.Tests;

public sealed class ProductEndpointsTests
{
    private static readonly Category Laptops = new()
    { Id = "cat-01", Name = "Laptops", Description = "Portable computers" };

    private static readonly ProductSummary SampleProductSummary = new(
        "el-01",
        "UltraThin Laptop",
        999.99m,
        "Sleek laptop.png",
        Laptops.Name
    );

    private static readonly ProductDetailResponse SampleProduct = new(
        "el-01",
        "UltraThin Laptop",
        999.99m,
        "UltraThin Laptop",
        "Sleek laptop.png",
        new CategoryDto("cat-01", "Laptops"),
        DateTime.UtcNow
    );

    // ── ListProducts ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ListProducts_ReturnsOk_WithPaginatedItems()
    {
        var service = new Mock<IProductQueryService>();
        service.Setup(r => r.GetProductsAsync(It.IsAny<GetProductsRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<ProductSummary>(
            [SampleProductSummary],
            Math.Max(1, 1),
            1,
            1,
            1));
        var result = await ProductEndpoints.ListProducts(new GetProductsRequest(), service.Object, TestContext.Current.CancellationToken);

        var ok = Assert.IsType<Ok<PagedResult<ProductSummary>>>(result.Result);
        Assert.Equal(1, ok.Value!.TotalCount);
        Assert.Single(ok.Value.Items);
    }

    // ── GetProduct ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetProduct_ReturnsDetail_WhenFound()
    {
        var service = new Mock<IProductQueryService>();
        service.Setup(r => r.GetProductDetailAsync("el-01", It.IsAny<CancellationToken>())).ReturnsAsync(SampleProduct);

        var result = await ProductEndpoints.GetProduct("el-01", service.Object, TestContext.Current.CancellationToken);

        var ok = Assert.IsType<Ok<ProductDetailResponse>>(result.Result);
        Assert.Equal("el-01", ok.Value!.Id);
        Assert.Equal("Laptops", ok.Value.Category!.Name);
    }

    [Fact]
    public async Task GetProduct_ReturnsNotFound_WhenMissing()
    {
        var service = new Mock<IProductQueryService>();
        service.Setup(r => r.GetProductDetailAsync("el-99", It.IsAny<CancellationToken>())).ReturnsAsync((ProductDetailResponse?)null);

        var result = await ProductEndpoints.GetProduct("el-99", service.Object, TestContext.Current.CancellationToken);

        var notFound = Assert.IsType<NotFound<ProblemResponse>>(result.Result);
        Assert.Contains("el-99", notFound.Value!.Error);
    }
}
