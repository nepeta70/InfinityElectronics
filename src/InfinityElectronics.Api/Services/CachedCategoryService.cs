
using InfinityElectronics.Domain.Models;
using InfinityElectronics.Domain.Ports;
using InfinityElectronics.Infrastructure.CacheKeys;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace InfinityElectronics.Api.Services;

public sealed class CachedCategoryService(
    ICategoryReadRepository repository,
    IDistributedCache cache,
    ILogger<CachedCategoryService> logger)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyDictionary<string, CategoryDto>> GetLookupAsync(CancellationToken ct = default)
    {
        var cached = await cache.GetStringAsync(CacheKeys.CategoryAll, ct);

        if (cached is not null)
        {
            var deserialized = JsonSerializer.Deserialize<List<CategoryDto>>(cached);
            if (deserialized is not null)
                return deserialized.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
        }

        logger.LogInformation("Category cache miss — loading from database");

        var categories = await repository.GetAllAsync(ct);

        await cache.SetStringAsync(CacheKeys.CategoryAll, JsonSerializer.Serialize(categories), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = Ttl
        }, ct);

        return categories.ToDictionary(c => c.Id, StringComparer.OrdinalIgnoreCase);
    }

    public Task InvalidateAsync(CancellationToken ct = default)
        => cache.RemoveAsync(CacheKeys.CategoryAll, ct);
}