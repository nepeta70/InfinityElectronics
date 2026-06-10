using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.ERP.Sync.Ports;
using InfinityElectronics.ERP.Sync.Services;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using StackExchange.Redis;

namespace InfinityElectronics.ERP.Sync.Tests;

public sealed class ProductSyncServiceTests
{
    private readonly Mock<IErpClient> _erp = new();
    private readonly Mock<IProductWriteRepository> _products = new();
    private readonly Mock<ICategoryWriteRepository> _categories = new();
    private readonly Mock<IConnectionMultiplexer> _redis = new();
    private readonly Mock<ILogger<ProductSyncService>> _logger = new();
    private readonly Mock<IDatabase> _cache = new();

    private ProductSyncService CreateSut()
    {
        _redis.Setup(r => r.GetDatabase(It.IsAny<int>(), It.IsAny<object>())).Returns(_cache.Object);
        return new(_erp.Object, _products.Object, _categories.Object, _redis.Object, _logger.Object);
    }

    [Fact]
    public async Task RunAsync_SyncsAllValidProducts()
    {
        _erp.Setup(e => e.FetchCategoriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ErpCategory("cat-01", "Laptops", "Portable computers")]);

        _erp.Setup(e => e.FetchProductsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new("el-01", "UltraThin Laptop", 999.99m, "Sleek laptop", "cat-01", null),
                new("el-02", "Tablet Pro", 599.99m, "Powerful tablet", "cat-01", null),
            ]);

        var upserted = new List<Product>();
        _products.Setup(r => r.UpsertAsync(It.IsAny<IEnumerable<Product>>(), It.IsAny<CancellationToken>()))
                 .Callback<IEnumerable<Product>, CancellationToken>((p, _) => upserted.AddRange(p))
                 .Returns(Task.CompletedTask);
        _categories.Setup(r => r.UpsertAsync(It.IsAny<IEnumerable<Category>>(), It.IsAny<CancellationToken>()))
                   .Returns(Task.CompletedTask);

        var result = await CreateSut().RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, result.ProductsSynced);
        Assert.Equal(1, result.CategoriesSynced);
        Assert.Equal(0, result.Skipped);
        Assert.Contains(upserted, p => p.Id == "el-01");

        _redis.Verify(r => r.GetDatabase(), Times.Once);
    }

    [Fact]
    public async Task RunAsync_SkipsProducts_WithMissingId()
    {
        _erp.Setup(e => e.FetchCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _erp.Setup(e => e.FetchProductsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new("", "No Id", 10m, "Bad", "cat-01", null)]);

        SetupNoopUpserts();

        var result = await CreateSut().RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, result.Skipped);
        Assert.Equal(0, result.ProductsSynced);
    }

    [Fact]
    public async Task RunAsync_WarnsOnOrphanedCategory_ButStillImports()
    {
        _erp.Setup(e => e.FetchCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _erp.Setup(e => e.FetchProductsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new("el-99", "Mystery", 50m, "Unknown cat", "cat-unknown", null)]);

        SetupNoopUpserts();

        var result = await CreateSut().RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, result.ProductsSynced);
        Assert.Equal(1, result.Warnings);
    }

    private void SetupNoopUpserts()
    {
        _products.Setup(r => r.UpsertAsync(It.IsAny<IEnumerable<Product>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _categories.Setup(r => r.UpsertAsync(It.IsAny<IEnumerable<Category>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }
}
