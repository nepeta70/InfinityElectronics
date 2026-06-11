namespace InfinityElectronics.Domain.Models;

public sealed class Product
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public decimal Price { get; init; }
    public required string Description { get; init; }
    public required string CategoryId { get; init; }
    public string? Image { get; init; }
    public Category? Category { get; init; }
    public DateTime LastSyncedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}

public sealed record ProductDto(
    string Id,
    string Title,
    decimal Price,
    string Description,
    string? Image,
    string CategoryId,
    DateTime LastSyncedAt);