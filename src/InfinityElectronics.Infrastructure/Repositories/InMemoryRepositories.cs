using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using System.Collections.Concurrent;

namespace InfinityElectronics.Infrastructure.Repositories;

/// <summary>
/// Thread-safe in-memory stores for local development and unit testing.
/// Swap for EF Core / Npgsql-backed implementations in production.
/// </summary>
public sealed class InMemoryProductRepository : IProductReadRepository, IProductWriteRepository
{
    private static readonly ConcurrentDictionary<string, Product> Store = new();

    public Task<(IReadOnlyList<Product> Items, int TotalCount)> GetProductsAsync(
        ProductQuery q, CancellationToken ct = default)
    {
        var query = Store.Values.AsEnumerable();

        if (q.CategoryId is { Length: > 0 } cat)
            query = query.Where(p => p.CategoryId.Equals(cat, StringComparison.OrdinalIgnoreCase));

        if (q.Search is { Length: > 0 } search)
            query = query.Where(p =>
                p.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(search, StringComparison.OrdinalIgnoreCase));

        if (q.MinPrice is { } min) query = query.Where(p => p.Price >= min);
        if (q.MaxPrice is { } max) query = query.Where(p => p.Price <= max);

        var ordered = query.OrderBy(p => p.Title).ToList();
        IReadOnlyList<Product> page = [.. ordered
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)];

        return Task.FromResult((page, ordered.Count));
    }

    public Task<Product?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        Store.TryGetValue(id, out var p);
        return Task.FromResult(p);
    }

    public Task UpsertAsync(IEnumerable<Product> products, CancellationToken ct = default)
    {
        foreach (var p in products) Store[p.Id] = p;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryCategoryRepository : ICategoryWriteRepository, ICategoryReadRepository
{
    private static readonly ConcurrentDictionary<string, Category> Store = new();

    public Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Category>>([.. Store.Values]);

    public Task UpsertAsync(IEnumerable<Category> cats, CancellationToken ct = default)
    {
        foreach (var c in cats) Store[c.Id] = c;
        return Task.CompletedTask;
    }
}
