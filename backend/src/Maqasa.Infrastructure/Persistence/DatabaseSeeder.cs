using ClosedXML.Excel;
using Maqasa.Domain.Entities;

namespace Maqasa.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        MaqasaDbContext dbContext,
        string? sampleDataDir = null,
        CancellationToken cancellationToken = default)
    {
        if (sampleDataDir is not null)
        {
            SampleDataGenerator.EnsureSampleFiles(sampleDataDir);
        }

        if (!dbContext.CatalogCourses.Any())
        {
            var courses = TryReadCatalogFromExcel(sampleDataDir)
                ?? SampleDataGenerator.GetDefaultCatalogCourses();

            await dbContext.CatalogCourses.AddRangeAsync(courses, cancellationToken);
        }

        if (!dbContext.CatalogConflicts.Any())
        {
            var conflicts = TryReadConflictsFromExcel(sampleDataDir)
                ?? SampleDataGenerator.GetDefaultConflicts();

            await dbContext.CatalogConflicts.AddRangeAsync(conflicts, cancellationToken);
        }

        if (!dbContext.Users.Any())
        {
            var auth = new Services.AuthService();
            await dbContext.Users.AddRangeAsync(
            [
                new CatalogUserSeedHelper().Create("د. أحمد محمود", "admin", "Admin@123", "Admin", auth),
                new CatalogUserSeedHelper().Create("سارة علي (شؤون الطلاب)", "staff", "Staff@123", "Staff", auth),
                new CatalogUserSeedHelper().Create("عمر حسن (طالب محول)", "student", "Student@123", "Student", auth)
            ], cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed class CatalogUserSeedHelper
    {
        public AppUser Create(string fullName, string username, string password, string role, Services.AuthService auth) =>
            new()
            {
                FullName = fullName,
                Username = username,
                PasswordHash = auth.HashPassword(password),
                Role = role,
                IsActive = true
            };
    }

    private static IReadOnlyList<CatalogCourse>? TryReadCatalogFromExcel(string? sampleDataDir)
    {
        if (string.IsNullOrWhiteSpace(sampleDataDir)) return null;
        var path = Path.Combine(sampleDataDir, "nvu_level1_catalog.xlsx");
        if (!File.Exists(path)) return null;

        try
        {
            using var wb = new XLWorkbook(path);
            if (!wb.TryGetWorksheet("Catalog", out var ws)) return null;

            var list = new List<CatalogCourse>();
            var rows = ws.RangeUsed()?.RowsUsed().Skip(1);
            if (rows is null) return null;

            foreach (var row in rows)
            {
                var code = row.Cell(1).GetString().Trim();
                if (string.IsNullOrWhiteSpace(code)) continue;

                list.Add(new CatalogCourse
                {
                    Code = code,
                    NameEn = row.Cell(2).GetString().Trim(),
                    LectureHours = TryInt(row.Cell(3).GetString()),
                    PracticalHours = TryInt(row.Cell(4).GetString()),
                    CreditHours = TryInt(row.Cell(5).GetString()),
                    Prerequisites = row.Cell(6).GetString().Trim(),
                    Semester = row.Cell(7).GetString().Trim(),
                    Description = row.Cell(8).GetString().Trim(),
                    Notes = row.Cell(9).GetString().Trim(),
                    SourcePages = row.Cell(10).GetString().Trim()
                });
            }

            return list.Count > 0 ? list : null;
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyList<CatalogConflict>? TryReadConflictsFromExcel(string? sampleDataDir)
    {
        if (string.IsNullOrWhiteSpace(sampleDataDir)) return null;
        var path = Path.Combine(sampleDataDir, "nvu_level1_catalog.xlsx");
        if (!File.Exists(path)) return null;

        try
        {
            using var wb = new XLWorkbook(path);
            if (!wb.TryGetWorksheet("Conflicts", out var ws)) return null;

            var list = new List<CatalogConflict>();
            var rows = ws.RangeUsed()?.RowsUsed().Skip(1);
            if (rows is null) return null;

            foreach (var row in rows)
            {
                var course = row.Cell(1).GetString().Trim();
                if (string.IsNullOrWhiteSpace(course)) continue;

                list.Add(new CatalogConflict
                {
                    Course = course,
                    Issue = row.Cell(2).GetString().Trim(),
                    VersionsFound = row.Cell(3).GetString().Trim(),
                    DefaultUsedInCatalog = row.Cell(4).GetString().Trim(),
                    AdminDecision = row.Cell(5).GetString().Trim()
                });
            }

            return list.Count > 0 ? list : null;
        }
        catch
        {
            return null;
        }
    }

    private static int TryInt(string value) =>
        int.TryParse(value.Trim(), out var parsed) ? parsed : 0;
}
