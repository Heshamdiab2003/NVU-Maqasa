using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Maqasa.Infrastructure.Persistence;

public sealed class MaqasaDbContext(DbContextOptions<MaqasaDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<CatalogCourse> CatalogCourses => Set<CatalogCourse>();
    public DbSet<CatalogConflict> CatalogConflicts => Set<CatalogConflict>();
    public DbSet<EquivalencyCase> EquivalencyCases => Set<EquivalencyCase>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MaqasaDbContext).Assembly);
        modelBuilder.Entity<AppUser>().HasIndex(u => u.Username).IsUnique();
        base.OnModelCreating(modelBuilder);
    }
}
