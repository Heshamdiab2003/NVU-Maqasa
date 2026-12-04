using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Maqasa.Infrastructure.Persistence.Repositories;

public sealed class EquivalencyCaseRepository(MaqasaDbContext dbContext) : IEquivalencyCaseRepository
{
    public async Task<IReadOnlyList<EquivalencyCase>> GetAllAsync(CancellationToken ct = default) =>
        await dbContext.EquivalencyCases.OrderByDescending(c => c.CreatedAtUtc).ToListAsync(ct);

    public async Task<IReadOnlyList<EquivalencyCase>> GetBySubmitterAsync(int userId, CancellationToken ct = default) =>
        await dbContext.EquivalencyCases
            .Where(c => c.SubmittedByUserId == userId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<EquivalencyCase?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await dbContext.EquivalencyCases.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(EquivalencyCase entity, CancellationToken ct = default) =>
        await dbContext.EquivalencyCases.AddAsync(entity, ct);

    public void Update(EquivalencyCase entity) =>
        dbContext.EquivalencyCases.Update(entity);
}
