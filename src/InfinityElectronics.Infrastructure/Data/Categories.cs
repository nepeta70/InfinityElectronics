using InfinityElectronics.Domain.Models;

namespace InfinityElectronics.Infrastructure.Data;

public static class Categories
{
    public const string UncategorizedCategoryId = "uncategorized";
    public static readonly Category UncategorizedCategory = new()
    {
        Id = UncategorizedCategoryId, // Match the type of your ID (string/Guid/int)
        Name = "Uncategorized",
        Description = "Fallback category for products with missing or invalid ERP categories",
        LastSyncedAt = DateTime.UtcNow
    };
}