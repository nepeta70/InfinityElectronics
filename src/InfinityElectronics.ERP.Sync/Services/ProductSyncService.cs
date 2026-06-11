using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.ERP.Sync.Ports;
using InfinityElectronics.Infrastructure.CacheKeys;
using InfinityElectronics.Infrastructure.Data;
using StackExchange.Redis;

namespace InfinityElectronics.ERP.Sync.Services;

/// <summary>
/// Orchestrates a full ERP → database sync run.
///
/// Strategy:
///   1. Fetch and upsert categories first (products reference them).
///   2. Fetch products, validate each one, collect warnings for bad refs.
///   3. Bulk-upsert in batches of <see cref="BatchSize"/> to control memory.
///
/// ERP is always the source of truth — every run is a full overwrite (upsert).
/// A failed run is logged and retried at the next interval; it never crashes callers.
/// </summary>
public sealed class ProductSyncService
{
    private const int BatchSize = 100; // In production it should be configurable
    private readonly IDatabase _cache;
    private readonly IErpClient _erp;
    private readonly IProductWriteRepository _products;
    private readonly ICategoryWriteRepository _categoryWriteRepo;
    private readonly ILogger<ProductSyncService> _logger;

    public ProductSyncService(
        IErpClient erp,
        IProductWriteRepository products,
        ICategoryWriteRepository categoryWriteRepo,
        IConnectionMultiplexer redis,
        ILogger<ProductSyncService> logger)
    {
        _erp = erp;
        _products = products;
        _categoryWriteRepo = categoryWriteRepo;
        _cache = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<SyncResult> RunAsync(CancellationToken ct = default)
    {
        var syncedAt = DateTime.UtcNow;
        _logger.LogInformation("ERP sync started at {Time:O}", syncedAt);

        // ── 1. Categories ────────────────────────────────────────────────────
        var erpCategories = await _erp.FetchCategoriesAsync(ct);
        _logger.LogInformation("Fetched {Count} categories", erpCategories.Count);

        var categoryModels = erpCategories
            .Select(c => new Category { Id = c.Id, Name = c.Name, Description = c.Description, LastSyncedAt = syncedAt })
            .ToList();

        await _categoryWriteRepo.UpsertAsync(categoryModels, ct);

        await _cache.KeyDeleteAsync(CacheKeys.CategoryAll);

        var categoryById = categoryModels
            .ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

        var validCategoryIds = categoryById.Keys
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // ── 2. Products ──────────────────────────────────────────────────────
        var erpProducts = await _erp.FetchProductsAsync(ct);
        _logger.LogInformation("Fetched {Count} products", erpProducts.Count);

        var result = new SyncResult { CategoriesSynced = categoryModels.Count };
        var valid = new List<Product>(erpProducts.Count);

        foreach (var p in erpProducts)
        {
            if (string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.Title))
            {
                _logger.LogWarning("Skipping product — missing Id or Title: {@Product}", p);
                result = result with { Skipped = result.Skipped + 1 };
                continue;
            }

            var categoryId = p.Category;
            if (!validCategoryIds.Contains(p.Category))
            {
                categoryId = Categories.UncategorizedCategoryId;
                _logger.LogWarning("Product {Id} references unknown category '{Cat}' — importing without category link", p.Id, p.Category);
                result = result with { Warnings = result.Warnings + 1 };
            }

            valid.Add(new Product
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Description = p.Description,
                CategoryId = categoryId,
                Image = p.Image,
                LastSyncedAt = syncedAt,
                UpdatedAt = syncedAt,
            });
        }

        // ── 3. Batch upsert ──────────────────────────────────────────────────
        foreach (var batch in valid.Chunk(BatchSize))
        {
            await _products.UpsertAsync(batch, ct);
            result = result with { ProductsSynced = result.ProductsSynced + batch.Length };
            _logger.LogDebug("Upserted batch of {Count}", batch.Length);
        }

        _logger.LogInformation(
            "Sync complete — categories: {C}, products: {P}, skipped: {S}, warnings: {W}",
            result.CategoriesSynced, result.ProductsSynced, result.Skipped, result.Warnings);

        // 1. Evict the global product tracker key
        await _cache.KeyDeleteAsync(CacheKeys.ProductAll);

        // 2. Evict the list endpoint key
        await _cache.KeyDeleteAsync(CacheKeys.ProductList);
        _logger.LogInformation("Output cache invalidated for tag 'products'");

        return result;
    }
}

public sealed record SyncResult
{
    public int CategoriesSynced { get; init; }
    public int ProductsSynced { get; init; }
    public int Skipped { get; init; }
    public int Warnings { get; init; }
}
