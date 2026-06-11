using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InfinityElectronics.Infrastructure.Repositories;

public sealed class ProductRepository(AppDbContext db)
    : IProductReadRepository, IProductWriteRepository
{
    private const string InsertSql = @"
            INSERT INTO products (id, title, price, description, category_id, image, last_synced_at, updated_at)
            SELECT * FROM unnest(
                @ids::text[],
                @titles::text[],
                @prices::numeric[],
                @descriptions::text[],
                @categoryIds::text[],
                @images::text[],
                @lastSyncedAts::timestamptz[],
                @updatedAts::timestamptz[]
            ) AS t(id, title, price, description, category_id, image, last_synced_at, updated_at)
            ON CONFLICT (id) DO UPDATE
                SET title          = EXCLUDED.title,
                    price          = EXCLUDED.price,
                    description    = EXCLUDED.description,
                    category_id    = EXCLUDED.category_id,
                    image          = EXCLUDED.image,
                    last_synced_at = EXCLUDED.last_synced_at,
                    updated_at     = EXCLUDED.updated_at
            ";
    public async Task<(IReadOnlyList<ProductDto> Items, int TotalCount)> GetProductsAsync(
        ProductQuery query, CancellationToken ct = default)
    {
        IQueryable<Product> q = db.Products
            .AsNoTracking();

        // --- Filtering ---
        if (!string.IsNullOrWhiteSpace(query.CategoryId))
            q = q.Where(p => p.CategoryId == query.CategoryId);

        if (query.MinPrice.HasValue)
            q = q.Where(p => p.Price >= query.MinPrice.Value);

        if (query.MaxPrice.HasValue)
            q = q.Where(p => p.Price <= query.MaxPrice.Value);

        if (!string.IsNullOrWhiteSpace(query.Search))
            q = q.Where(p =>
                EF.Functions.ILike(p.Title, $"%{query.Search}%") ||
                EF.Functions.ILike(p.Description, $"%{query.Search}%"));

        // --- Total count before pagination ---
        var totalCount = await q.CountAsync(ct);

        // --- Sorting ---
        q = q.OrderBy(p => p.Title); // Default sort

        // --- Pagination ---
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.Title, p.Price, p.Description, p.Image, p.CategoryId, p.LastSyncedAt))
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<ProductDto?> GetByIdAsync(string id, CancellationToken ct = default)
        => await db.Products
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDto(
                Id: p.Id,
                Title: p.Title,
                Price: p.Price,
                Description: p.Description,
                Image: p.Image,
                CategoryId: p.CategoryId,
                LastSyncedAt: p.LastSyncedAt
            ))
            .FirstOrDefaultAsync(ct);

    public async Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default)
    {
        var incoming = products.ToList();
        if (incoming.Count == 0) return;

        NpgsqlParameter[] parameters =
            [
                new("ids",           incoming.Select(p => p.Id).ToArray()),
                new("titles",        incoming.Select(p => p.Title).ToArray()),
                new("prices",        incoming.Select(p => p.Price).ToArray()),
                new("descriptions",  incoming.Select(p => p.Description ?? string.Empty).ToArray()),
                new("categoryIds",   incoming.Select(p => p.CategoryId).ToArray()),
                new("images",        incoming.Select(p => p.Image).ToArray()),
                new("lastSyncedAts", incoming.Select(p => p.LastSyncedAt).ToArray()),
                new("updatedAts",    incoming.Select(p => p.UpdatedAt).ToArray())
            ];

        await db.Database.ExecuteSqlRawAsync(InsertSql, parameters, ct);
    }
}
