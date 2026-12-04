using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Maqasa.Infrastructure.Persistence.Repositories;

public sealed class CatalogRepository(MaqasaDbContext dbContext) : ICatalogRepository
{
    public async Task<IReadOnlyList<CatalogCourse>> GetAllCoursesAsync(CancellationToken ct = default) =>
        await dbContext.CatalogCourses
            .OrderBy(c => c.Semester)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);

    public async Task<CatalogCourse?> GetCourseByIdAsync(int id, CancellationToken ct = default) =>
        await dbContext.CatalogCourses.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddCourseAsync(CatalogCourse course, CancellationToken ct = default) =>
        await dbContext.CatalogCourses.AddAsync(course, ct);

    public void UpdateCourse(CatalogCourse course) =>
        dbContext.CatalogCourses.Update(course);

    public void DeleteCourse(CatalogCourse course) =>
        dbContext.CatalogCourses.Remove(course);

    public async Task ReplaceAllCoursesAsync(IEnumerable<CatalogCourse> courses, CancellationToken ct = default)
    {
        var existing = await dbContext.CatalogCourses.ToListAsync(ct);
        dbContext.CatalogCourses.RemoveRange(existing);
        await dbContext.CatalogCourses.AddRangeAsync(courses, ct);
    }

    public async Task<IReadOnlyList<CatalogConflict>> GetAllConflictsAsync(CancellationToken ct = default) =>
        await dbContext.CatalogConflicts.OrderBy(c => c.Id).ToListAsync(ct);
}
