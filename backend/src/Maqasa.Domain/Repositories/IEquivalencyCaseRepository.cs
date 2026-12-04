using Maqasa.Domain.Entities;

namespace Maqasa.Domain.Repositories;

public interface IEquivalencyCaseRepository
{
    Task<IReadOnlyList<EquivalencyCase>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<EquivalencyCase>> GetBySubmitterAsync(int userId, CancellationToken ct = default);
    Task<EquivalencyCase?> GetByIdAsync(int id, CancellationToken ct = default);
    Task AddAsync(EquivalencyCase entity, CancellationToken ct = default);
    void Update(EquivalencyCase entity);
}
