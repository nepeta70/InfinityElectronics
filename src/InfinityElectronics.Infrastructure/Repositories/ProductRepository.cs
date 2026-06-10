using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InfinityElectronics.Infrastructure.Repositories;

public sealed class ProductRepository(AppDbContext db)
    : IProductReadRepository, IProductWriteRepository
{
    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetProductsAsync(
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
        {
            var term = query.Search.ToLower();
            q = q.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Description.ToLower().Contains(term));
        }

        // --- Total count before pagination ---
        var totalCount = await q.CountAsync(ct);

        // --- Sorting ---
        q = q.OrderBy(p => p.Title); // Default sort
        //q = query.SortBy switch
        //{
        //    ProductSortBy.PriceAsc => q.OrderBy(p => p.Price),
        //    ProductSortBy.PriceDesc => q.OrderByDescending(p => p.Price),
        //    _ => q.OrderBy(p => p.Title)
        //};

        // --- Pagination ---
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<Product?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        return await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default)
    {
        var incoming = products.ToList();
        if (incoming.Count == 0) return;

        var ids = incoming.Select(p => p.Id).ToHashSet();

        var existing = await db.Products
            .Where(p => ids.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, ct);

        foreach (var product in incoming)
        {
            if (existing.TryGetValue(product.Id, out var tracked))
            {
                db.Entry(tracked).CurrentValues.SetValues(product);
            }
            else
            {
                db.Products.Add(product);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}