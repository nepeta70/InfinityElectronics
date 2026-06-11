using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InfinityElectronics.Infrastructure.Repositories;

public sealed class CategoryRepository(AppDbContext db)
    : ICategoryReadRepository, ICategoryWriteRepository
{
    // Single INSERT … ON CONFLICT DO UPDATE statement.
    // ERP is the source of truth — every field is overwritten unconditionally.
    // No read, no change tracking, no N+1.
    const string INSERT_QUERY = @"
            INSERT INTO categories (id, name, description, last_synced_at)
            VALUES ({0}, {1}, {2}, {3})
            ON CONFLICT (id) DO UPDATE
                SET name           = EXCLUDED.name,
                    description    = EXCLUDED.description,
                    last_synced_at = EXCLUDED.last_synced_at
            ";

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default)
        => await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync(ct);

    public async Task UpsertAsync(IEnumerable<Category> categories, CancellationToken ct = default)
    {
        var incoming = categories.ToList();
        if (incoming.Count == 0) return;

        foreach (var c in incoming)
            await db.Database.ExecuteSqlRawAsync(INSERT_QUERY, [c.Id, c.Name, c.Description, c.LastSyncedAt], ct);
    }
}