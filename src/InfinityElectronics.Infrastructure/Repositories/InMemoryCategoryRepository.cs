using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using System.Collections.Concurrent;

namespace InfinityElectronics.Infrastructure.Repositories;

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
