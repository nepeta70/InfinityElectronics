using InfinityElectronics.Domain.Models;

namespace InfinityElectronics.Domain.Ports;

public interface ICategoryReadRepository
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken ct = default);
}


public interface ICategoryWriteRepository
{
    Task UpsertAsync(IEnumerable<Category> categories, CancellationToken ct = default);
}