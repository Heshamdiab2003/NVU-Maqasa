using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Maqasa.Infrastructure.Persistence.Repositories;

public sealed class ItemRepository(MaqasaDbContext dbContext) : IItemRepository
{
    public Task<Item?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Items.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Item>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Items
            .AsNoTracking()
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Item item, CancellationToken cancellationToken = default) =>
        await dbContext.Items.AddAsync(item, cancellationToken);

    public void Remove(Item item) => dbContext.Items.Remove(item);
}
