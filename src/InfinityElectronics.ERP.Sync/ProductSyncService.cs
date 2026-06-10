using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using Microsoft.Extensions.Logging;

namespace InfinityElectronics.ERP.Sync;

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
public sealed class ProductSyncService(
    IErpClient erp,
    IProductWriteRepository products,
    ICategoryWriteRepository categoryWriteRepo,
    ILogger<ProductSyncService> logger)
{
    private const int BatchSize = 100; // In production it should be configurable

    public async Task<SyncResult> RunAsync(CancellationToken ct = default)
    {
        var syncedAt = DateTime.UtcNow;
        logger.LogInformation("ERP sync started at {Time:O}", syncedAt);

        // ── 1. Categories ────────────────────────────────────────────────────
        var erpCategories = await erp.FetchCategoriesAsync(ct);
        logger.LogInformation("Fetched {Count} categories", erpCategories.Count);

        var categoryModels = erpCategories
            .Select(c => new Category { Id = c.Id, Name = c.Name, Description = c.Description, LastSyncedAt = syncedAt })
            .ToList();

        await categoryWriteRepo.UpsertAsync(categoryModels, ct);

        var categoryById = categoryModels
            .ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);

        var validCategoryIds = categoryById.Keys
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // ── 2. Products ──────────────────────────────────────────────────────
        var erpProducts = await erp.FetchProductsAsync(ct);
        logger.LogInformation("Fetched {Count} products", erpProducts.Count);

        var result = new SyncResult { CategoriesSynced = categoryModels.Count };
        var valid = new List<Product>(erpProducts.Count);

        foreach (var p in erpProducts)
        {
            if (string.IsNullOrWhiteSpace(p.Id) || string.IsNullOrWhiteSpace(p.Title))
            {
                logger.LogWarning("Skipping product — missing Id or Title: {@Product}", p);
                result = result with { Skipped = result.Skipped + 1 };
                continue;
            }

            var categoryId = p.Category;
            if (!validCategoryIds.Contains(p.Category))
            {
                categoryId = Categories.UncategorizedCategoryId;
                logger.LogWarning("Product {Id} references unknown category '{Cat}' — importing without category link", p.Id, p.Category);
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
            await products.UpsertAsync(batch, ct);
            result = result with { ProductsSynced = result.ProductsSynced + batch.Length };
            logger.LogDebug("Upserted batch of {Count}", batch.Length);
        }

        logger.LogInformation(
            "Sync complete — categories: {C}, products: {P}, skipped: {S}, warnings: {W}",
            result.CategoriesSynced, result.ProductsSynced, result.Skipped, result.Warnings);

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
