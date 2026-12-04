using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Maqasa.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(MaqasaDbContext dbContext) : IUserRepository
{
    public async Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct = default) =>
        await dbContext.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower(), ct);

    public async Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<IReadOnlyList<AppUser>> GetAllAsync(CancellationToken ct = default) =>
        await dbContext.Users.OrderBy(u => u.Id).ToListAsync(ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default) =>
        await dbContext.Users.AddAsync(user, ct);

    public void Update(AppUser user) =>
        dbContext.Users.Update(user);
}
