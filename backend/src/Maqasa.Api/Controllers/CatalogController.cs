using System.Text;
using ClosedXML.Excel;
using Maqasa.Application.Common.Options;
using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Application.Equivalency.Services;
using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Maqasa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CatalogController(
    ICatalogRepository catalogRepo,
    IUnitOfWork unitOfWork,
    INormalizationService normalizer,
    IOptions<EquivalencyConfig> options) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CatalogOverviewDto>> GetOverview(CancellationToken ct)
    {
        var courses = await catalogRepo.GetAllCoursesAsync(ct);
        var conflicts = await catalogRepo.GetAllConflictsAsync(ct);
        return Ok(BuildOverview(courses, conflicts));
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("courses")]
    public async Task<ActionResult<CatalogCourseDto>> CreateCourse([FromBody] UpsertCatalogCourseRequest req, CancellationToken ct)
    {
        var entity = new CatalogCourse
        {
            Code = req.Code.Trim(),
            NameEn = req.NameEn.Trim(),
            LectureHours = req.LectureHours,
            PracticalHours = req.PracticalHours,
            CreditHours = req.CreditHours,
            Prerequisites = req.Prerequisites.Trim(),
            Semester = req.Semester.Trim(),
            Description = req.Description.Trim(),
            Notes = req.Notes.Trim(),
            SourcePages = req.SourcePages.Trim()
        };

        await catalogRepo.AddCourseAsync(entity, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Ok(ToDto(entity));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("courses/{id:int}")]
    public async Task<ActionResult<CatalogCourseDto>> UpdateCourse(int id, [FromBody] UpsertCatalogCourseRequest req, CancellationToken ct)
    {
        var entity = await catalogRepo.GetCourseByIdAsync(id, ct);
        if (entity is null) return NotFound();

        entity.Code = req.Code.Trim();
        entity.NameEn = req.NameEn.Trim();
        entity.LectureHours = req.LectureHours;
        entity.PracticalHours = req.PracticalHours;
        entity.CreditHours = req.CreditHours;
        entity.Prerequisites = req.Prerequisites.Trim();
        entity.Semester = req.Semester.Trim();
        entity.Description = req.Description.Trim();
        entity.Notes = req.Notes.Trim();
        entity.SourcePages = req.SourcePages.Trim();

        catalogRepo.UpdateCourse(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Ok(ToDto(entity));
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("courses/{id:int}")]
    public async Task<IActionResult> DeleteCourse(int id, CancellationToken ct)
    {
        var entity = await catalogRepo.GetCourseByIdAsync(id, ct);
        if (entity is null) return NotFound();

        catalogRepo.DeleteCourse(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("import")]
    public async Task<ActionResult<CatalogOverviewDto>> ImportCatalog(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "الملف المرفوع فارغ." });

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not ".xlsx" and not ".csv")
            return BadRequest(new { message = "يرجى رفع ملف Excel (.xlsx) أو CSV (.csv) فقط." });

        var imported = new List<CatalogCourse>();
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        ms.Position = 0;

        if (ext == ".xlsx")
        {
            using var wb = new XLWorkbook(ms);
            var ws = wb.Worksheets.FirstOrDefault(w => w.Name.Equals("Catalog", StringComparison.OrdinalIgnoreCase))
                     ?? wb.Worksheets.FirstOrDefault();
            if (ws is null) return BadRequest(new { message = "ملف Excel لا يحتوي على أوراق عمل." });

            var rows = ws.RangeUsed()?.RowsUsed().Skip(1) ?? [];
            foreach (var r in rows)
            {
                var code = r.Cell(1).GetString().Trim();
                var name = r.Cell(2).GetString().Trim();
                if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(name)) continue;

                imported.Add(new CatalogCourse
                {
                    Code = code,
                    NameEn = name,
                    LectureHours = TryParseInt(r.Cell(3).GetString()),
                    PracticalHours = TryParseInt(r.Cell(4).GetString()),
                    CreditHours = TryParseInt(r.Cell(5).GetString()),
                    Prerequisites = r.Cell(6).GetString().Trim(),
                    Semester = string.IsNullOrWhiteSpace(r.Cell(7).GetString()) ? "L1S1" : r.Cell(7).GetString().Trim(),
                    Description = r.Cell(8).GetString().Trim(),
                    Notes = r.Cell(9).GetString().Trim(),
                    SourcePages = r.Cell(10).GetString().Trim()
                });
            }
        }
        else
        {
            using var reader = new StreamReader(ms, Encoding.UTF8, true);
            await reader.ReadLineAsync(ct); // header
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var cols = line.Split(',');
                if (cols.Length < 5) continue;
                imported.Add(new CatalogCourse
                {
                    Code = cols[0].Trim(),
                    NameEn = cols[1].Trim(),
                    LectureHours = TryParseInt(cols[2]),
                    PracticalHours = TryParseInt(cols[3]),
                    CreditHours = TryParseInt(cols[4]),
                    Prerequisites = cols.Length > 5 ? cols[5].Trim() : "",
                    Semester = cols.Length > 6 && !string.IsNullOrWhiteSpace(cols[6]) ? cols[6].Trim() : "L1S1",
                    Description = cols.Length > 7 ? cols[7].Trim() : "",
                    Notes = cols.Length > 8 ? cols[8].Trim() : "",
                    SourcePages = cols.Length > 9 ? cols[9].Trim() : ""
                });
            }
        }

        if (imported.Count == 0)
            return BadRequest(new { message = "لم يتم العثور على مواد صالحة للاستيراد في الملف." });

        await catalogRepo.ReplaceAllCoursesAsync(imported, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var courses = await catalogRepo.GetAllCoursesAsync(ct);
        var conflicts = await catalogRepo.GetAllConflictsAsync(ct);
        return Ok(BuildOverview(courses, conflicts));
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportCatalog(CancellationToken ct)
    {
        var courses = await catalogRepo.GetAllCoursesAsync(ct);
        var conflicts = await catalogRepo.GetAllConflictsAsync(ct);
        var overview = BuildOverview(courses, conflicts);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Catalog");
        string[] headers = ["code", "name_en", "lecture_hours", "practical_hours", "credit_hours", "prerequisites", "semester", "description", "notes", "source_pages"];
        for (int c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];

        for (int i = 0; i < courses.Count; i++)
        {
            var c = courses[i];
            int r = i + 2;
            ws.Cell(r, 1).Value = c.Code;
            ws.Cell(r, 2).Value = c.NameEn;
            ws.Cell(r, 3).Value = c.LectureHours;
            ws.Cell(r, 4).Value = c.PracticalHours;
            ws.Cell(r, 5).Value = c.CreditHours;
            ws.Cell(r, 6).Value = c.Prerequisites;
            ws.Cell(r, 7).Value = c.Semester;
            ws.Cell(r, 8).Value = c.Description;
            ws.Cell(r, 9).Value = c.Notes;
            ws.Cell(r, 10).Value = c.SourcePages;
        }

        var wsChecks = wb.Worksheets.Add("Checks");
        wsChecks.Cell(1, 1).Value = "item"; wsChecks.Cell(1, 2).Value = "calculated_hours"; wsChecks.Cell(1, 3).Value = "expected_hours"; wsChecks.Cell(1, 4).Value = "status";
        wsChecks.Cell(2, 1).Value = "Semester 1 (L1S1)"; wsChecks.Cell(2, 2).Value = overview.HoursCheck.Semester1Calculated; wsChecks.Cell(2, 3).Value = overview.HoursCheck.Semester1Expected; wsChecks.Cell(2, 4).Value = overview.HoursCheck.Semester1Calculated == overview.HoursCheck.Semester1Expected ? "OK" : "MISMATCH";
        wsChecks.Cell(3, 1).Value = "Semester 2 (L1S2)"; wsChecks.Cell(3, 2).Value = overview.HoursCheck.Semester2Calculated; wsChecks.Cell(3, 3).Value = overview.HoursCheck.Semester2Expected; wsChecks.Cell(3, 4).Value = overview.HoursCheck.Semester2Calculated == overview.HoursCheck.Semester2Expected ? "OK" : "MISMATCH";
        wsChecks.Cell(4, 1).Value = "Total Level 1"; wsChecks.Cell(4, 2).Value = overview.HoursCheck.TotalCalculated; wsChecks.Cell(4, 3).Value = overview.HoursCheck.TotalExpected; wsChecks.Cell(4, 4).Value = overview.HoursCheck.IsValid ? "OK" : "MISMATCH";

        var wsConf = wb.Worksheets.Add("Conflicts");
        wsConf.Cell(1, 1).Value = "course"; wsConf.Cell(1, 2).Value = "issue"; wsConf.Cell(1, 3).Value = "versions_found"; wsConf.Cell(1, 4).Value = "default_used_in_Catalog"; wsConf.Cell(1, 5).Value = "admin_decision";
        for (int i = 0; i < conflicts.Count; i++)
        {
            var cf = conflicts[i];
            int r = i + 2;
            wsConf.Cell(r, 1).Value = cf.Course;
            wsConf.Cell(r, 2).Value = cf.Issue;
            wsConf.Cell(r, 3).Value = cf.VersionsFound;
            wsConf.Cell(r, 4).Value = cf.DefaultUsedInCatalog;
            wsConf.Cell(r, 5).Value = cf.AdminDecision;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "nvu_level1_catalog_export.xlsx");
    }

    private CatalogOverviewDto BuildOverview(IReadOnlyList<CatalogCourse> courses, IReadOnlyList<CatalogConflict> conflicts)
    {
        var cfg = options.Value;
        int s1 = courses.Where(c => c.Semester.Equals("L1S1", StringComparison.OrdinalIgnoreCase)).Sum(c => c.CreditHours);
        int s2 = courses.Where(c => c.Semester.Equals("L1S2", StringComparison.OrdinalIgnoreCase)).Sum(c => c.CreditHours);
        int total = s1 + s2;

        var warnings = new List<string>();
        var emptyDesc = courses.Where(c => string.IsNullOrWhiteSpace(c.Description)).Select(c => c.Code).ToList();
        if (emptyDesc.Count > 0)
            warnings.Add($"مقررات بدون توصيف: {string.Join("، ", emptyDesc)}");

        var duplicates = courses
            .GroupBy(c => normalizer.NormalizeCode(c.Code))
            .Where(g => !string.IsNullOrWhiteSpace(g.Key) && g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (duplicates.Count > 0)
            warnings.Add($"أكواد مقررات مكررة: {string.Join("، ", duplicates)}");

        var invalidHours = courses.Where(c => c.CreditHours <= 0).Select(c => c.Code).ToList();
        if (invalidHours.Count > 0)
            warnings.Add($"مقررات بساعات معتمدة غير صالحة (<= 0): {string.Join("، ", invalidHours)}");

        var check = new CatalogHoursCheckDto(
            s1, cfg.ExpectedSemester1Hours,
            s2, cfg.ExpectedSemester2Hours,
            total, cfg.ExpectedTotalLevel1Hours,
            courses.Count,
            s1 == cfg.ExpectedSemester1Hours && s2 == cfg.ExpectedSemester2Hours && total == cfg.ExpectedTotalLevel1Hours);

        return new CatalogOverviewDto(
            courses.Select(ToDto).ToList(),
            conflicts.Select(c => new CatalogConflictDto(c.Id, c.Course, c.Issue, c.VersionsFound, c.DefaultUsedInCatalog, c.AdminDecision)).ToList(),
            check,
            warnings);
    }

    private static CatalogCourseDto ToDto(CatalogCourse c) =>
        new(c.Id, c.Code, c.NameEn, c.LectureHours, c.PracticalHours, c.CreditHours,
            c.Prerequisites, c.Semester, c.Description, c.Notes, c.SourcePages, c.NeedsAdminDecision);

    private static int TryParseInt(string val) =>
        int.TryParse(val.Trim(), out var res) ? res : 0;
}

public sealed record UpsertCatalogCourseRequest(
    string Code,
    string NameEn,
    int LectureHours,
    int PracticalHours,
    int CreditHours,
    string Prerequisites,
    string Semester,
    string Description,
    string Notes,
    string SourcePages);
