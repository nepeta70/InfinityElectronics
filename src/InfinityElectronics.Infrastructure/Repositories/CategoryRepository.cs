using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InfinityElectronics.Infrastructure.Repositories;

public sealed class CategoryRepository(AppDbContext db)
    : ICategoryReadRepository, ICategoryWriteRepository
{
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

        var ids = incoming.Select(c => c.Id).ToHashSet();

        var existing = await db.Categories
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        foreach (var category in incoming)
        {
            if (existing.TryGetValue(category.Id, out var tracked))
            {
                // Entity has init-only properties, so we replace via entry.
                db.Entry(tracked).CurrentValues.SetValues(category);
            }
            else
            {
                db.Categories.Add(category);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}