namespace InfinityElectronics.Domain.Models;

public sealed class Category
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public DateTime LastSyncedAt { get; init; }
}

public sealed record CategoryDto(string Id, string Name);