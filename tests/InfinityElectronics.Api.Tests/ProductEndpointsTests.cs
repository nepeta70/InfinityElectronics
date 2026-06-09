using InfinityElectronics.Api.Endpoints;
using InfinityElectronics.Api.Models;
using InfinityElectronics.Core.Interfaces;
using InfinityElectronics.Core.Models;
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
        var repo = new Mock<IProductRepository>();
        repo.Setup(r => r.GetProductsAsync(It.IsAny<ProductQuery>(), default))
            .ReturnsAsync(((IReadOnlyList<Product>)[SampleProduct], 1));

        var result = await ProductEndpoints.ListProducts(repo.Object);

        var ok = Assert.IsType<Ok<ProductListResponse>>(result.Result);
        Assert.Equal(1, ok.Value!.TotalCount);
        Assert.Single(ok.Value.Items);
    }

    [Theory]
    [InlineData(0,  24,  "page must be >= 1")]
    [InlineData(1,  0,   "pageSize must be between 1 and 100")]
    [InlineData(1,  101, "pageSize must be between 1 and 100")]
    public async Task ListProducts_ReturnsBadRequest_ForInvalidPaging(int page, int pageSize, string expectedError)
    {
        var repo = new Mock<IProductRepository>();

        var result = await ProductEndpoints.ListProducts(repo.Object, page: page, pageSize: pageSize);

        var bad = Assert.IsType<BadRequest<ProblemResponse>>(result.Result);
        Assert.Equal(expectedError, bad.Value!.Error);
    }

    [Fact]
    public async Task ListProducts_ReturnsBadRequest_WhenMinPriceExceedsMax()
    {
        var repo = new Mock<IProductRepository>();

        var result = await ProductEndpoints.ListProducts(repo.Object, minPrice: 100, maxPrice: 50);

        Assert.IsType<BadRequest<ProblemResponse>>(result.Result);
    }

    // ── GetProduct ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetProduct_ReturnsDetail_WhenFound()
    {
        var repo = new Mock<IProductRepository>();
        repo.Setup(r => r.GetByIdAsync("el-01", default)).ReturnsAsync(SampleProduct);

        var result = await ProductEndpoints.GetProduct("el-01", repo.Object);

        var ok = Assert.IsType<Ok<ProductDetailResponse>>(result.Result);
        Assert.Equal("el-01", ok.Value!.Id);
        Assert.Equal("Laptops", ok.Value.Category!.Name);
    }

    [Fact]
    public async Task GetProduct_ReturnsNotFound_WhenMissing()
    {
        var repo = new Mock<IProductRepository>();
        repo.Setup(r => r.GetByIdAsync("el-99", default)).ReturnsAsync((Product?)null);

        var result = await ProductEndpoints.GetProduct("el-99", repo.Object);

        var notFound = Assert.IsType<NotFound<ProblemResponse>>(result.Result);
        Assert.Contains("el-99", notFound.Value!.Error);
    }
}
