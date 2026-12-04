using Maqasa.Domain.Entities;

namespace Maqasa.Domain.Repositories;

public interface ICatalogRepository
{
    Task<IReadOnlyList<CatalogCourse>> GetAllCoursesAsync(CancellationToken ct = default);
    Task<CatalogCourse?> GetCourseByIdAsync(int id, CancellationToken ct = default);
    Task AddCourseAsync(CatalogCourse course, CancellationToken ct = default);
    void UpdateCourse(CatalogCourse course);
    void DeleteCourse(CatalogCourse course);
    Task ReplaceAllCoursesAsync(IEnumerable<CatalogCourse> courses, CancellationToken ct = default);
    Task<IReadOnlyList<CatalogConflict>> GetAllConflictsAsync(CancellationToken ct = default);
}
