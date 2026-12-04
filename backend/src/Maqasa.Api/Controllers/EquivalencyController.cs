using System.Security.Claims;
using System.Text.Json;
using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Application.Equivalency.Services;
using Maqasa.Domain.Entities;
using Maqasa.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Maqasa.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class EquivalencyController(
    IDocumentExtractor extractor,
    IEquivalencyMatcher matcher,
    ICatalogRepository catalogRepo,
    IEquivalencyCaseRepository caseRepo,
    IUnitOfWork unitOfWork,
    IWebHostEnvironment env) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };

    [HttpPost("extract")]
    public async Task<ActionResult<DocumentExtractionResultDto>> ExtractDocument(
        IFormFile file,
        [FromForm] string documentKind = "curriculum",
        [FromForm] string? manualMappingJson = null,
        CancellationToken ct = default)
    {
        if (file is null)
            return BadRequest(new { message = "لم يتم اختيار ملف." });

        ColumnMappingDto? mapping = null;
        if (!string.IsNullOrWhiteSpace(manualMappingJson))
        {
            mapping = JsonSerializer.Deserialize<ColumnMappingDto>(manualMappingJson, JsonOpts);
        }

        await using var stream = file.OpenReadStream();
        var result = await extractor.ExtractAsync(stream, file.FileName, file.Length, documentKind, mapping, ct);
        return result.Success ? Ok(result) : BadRequest(new { message = result.ErrorMessage });
    }

    [HttpPost("load-sample")]
    public async Task<ActionResult<SampleDocumentsLoadResponse>> LoadSampleDocuments(CancellationToken ct)
    {
        var repoRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", ".."));
        var sampleDir = Path.Combine(repoRoot, "sample_data");
        var curriculumPath = Path.Combine(sampleDir, "student_curriculum_sample.pdf");
        var transcriptPath = Path.Combine(sampleDir, "student_transcript_sample.pdf");

        if (!System.IO.File.Exists(curriculumPath) || !System.IO.File.Exists(transcriptPath))
            return NotFound(new { message = "ملفات العينة غير موجودة في sample_data." });

        await using var cStream = System.IO.File.OpenRead(curriculumPath);
        var curriculum = await extractor.ExtractAsync(cStream, "student_curriculum_sample.pdf", new FileInfo(curriculumPath).Length, "curriculum", null, ct);

        await using var tStream = System.IO.File.OpenRead(transcriptPath);
        var transcript = await extractor.ExtractAsync(tStream, "student_transcript_sample.pdf", new FileInfo(transcriptPath).Length, "transcript", null, ct);

        return Ok(new SampleDocumentsLoadResponse(curriculum, transcript));
    }

    [HttpPost("merge")]
    public ActionResult<MergeResultDto> Merge([FromBody] MergeRequest req)
    {
        var result = matcher.MergeDocuments(req.CurriculumCourses, req.TranscriptCourses);
        return Ok(result);
    }

    [HttpPost("compare")]
    public async Task<ActionResult<ComparisonResultDto>> Compare([FromBody] CompareRequest req, CancellationToken ct)
    {
        var catalog = await catalogRepo.GetAllCoursesAsync(ct);
        var result = matcher.Compare(
            req.CurriculumCourses,
            req.TranscriptCourses,
            catalog,
            req.ReviewDecisions,
            req.ManualCatalogOverrides);

        return Ok(result);
    }

    [HttpGet("cases")]
    public async Task<ActionResult<IReadOnlyList<EquivalencyCaseSummaryDto>>> GetCases(
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Student";
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var userId);

        var cases = role is "Admin" or "Staff"
            ? await caseRepo.GetAllAsync(ct)
            : await caseRepo.GetBySubmitterAsync(userId, ct);

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            cases = cases.Where(c => c.Status.Equals(status, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return Ok(cases.Select(c => new EquivalencyCaseSummaryDto(
            c.Id,
            c.StudentName,
            c.UniversityName,
            c.Status,
            c.SubmittedByName,
            c.AdminNotes,
            c.ReviewedByName,
            c.ReviewedAtUtc,
            c.CreatedAtUtc,
            c.MatchedHours,
            c.PendingReviewHours,
            c.RemainingHours)).ToList());
    }

    [HttpGet("cases/{id:int}")]
    public async Task<ActionResult<EquivalencyCaseDetailDto>> GetCaseDetail(int id, CancellationToken ct)
    {
        var entity = await caseRepo.GetByIdAsync(id, ct);
        if (entity is null) return NotFound(new { message = "الطلب غير موجود." });

        var role = User.FindFirstValue(ClaimTypes.Role) ?? "Student";
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int.TryParse(userIdStr, out var userId);

        if (role == "Student" && entity.SubmittedByUserId != userId)
            return Forbid();

        var curriculum = JsonSerializer.Deserialize<List<ExtractedCourseRowDto>>(entity.CurriculumCoursesJson, JsonOpts) ?? [];
        var transcript = JsonSerializer.Deserialize<List<ExtractedCourseRowDto>>(entity.TranscriptCoursesJson, JsonOpts) ?? [];
        var decisions = JsonSerializer.Deserialize<Dictionary<string, string>>(entity.DecisionsJson, JsonOpts) ?? [];
        var overrides = JsonSerializer.Deserialize<Dictionary<string, int>>(entity.ManualOverridesJson, JsonOpts) ?? [];

        var catalog = await catalogRepo.GetAllCoursesAsync(ct);
        var comparison = matcher.Compare(curriculum, transcript, catalog, decisions, overrides);

        return Ok(new EquivalencyCaseDetailDto(
            entity.Id,
            entity.StudentName,
            entity.UniversityName,
            entity.Status,
            entity.SubmittedByName,
            entity.AdminNotes,
            entity.ReviewedByName,
            entity.ReviewedAtUtc,
            entity.CreatedAtUtc,
            curriculum,
            transcript,
            decisions,
            overrides,
            comparison));
    }

    [HttpPost("cases")]
    public async Task<ActionResult<EquivalencyCaseSummaryDto>> SaveCase([FromBody] SaveCaseRequest req, CancellationToken ct)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int? userId = int.TryParse(userIdStr, out var uid) ? uid : null;
        var fullName = User.FindFirstValue("full_name") ?? User.FindFirstValue(ClaimTypes.Name) ?? "مستخدم";

        var catalog = await catalogRepo.GetAllCoursesAsync(ct);
        var comparison = matcher.Compare(
            req.CurriculumCourses,
            req.TranscriptCourses,
            catalog,
            req.ReviewDecisions,
            req.ManualCatalogOverrides);

        var entity = new EquivalencyCase
        {
            StudentName = req.StudentName.Trim(),
            UniversityName = req.UniversityName.Trim(),
            Status = "PendingReview",
            SubmittedByUserId = userId,
            SubmittedByName = fullName,
            CreatedAtUtc = DateTime.UtcNow,
            ConfirmedCoursesJson = JsonSerializer.Serialize(req.ConfirmedCourses, JsonOpts),
            CurriculumCoursesJson = JsonSerializer.Serialize(req.CurriculumCourses, JsonOpts),
            TranscriptCoursesJson = JsonSerializer.Serialize(req.TranscriptCourses, JsonOpts),
            DecisionsJson = JsonSerializer.Serialize(req.ReviewDecisions, JsonOpts),
            ManualOverridesJson = JsonSerializer.Serialize(req.ManualCatalogOverrides ?? [], JsonOpts),
            ComparisonResultJson = JsonSerializer.Serialize(comparison, JsonOpts),
            MatchedHours = comparison.Summary.MatchedHours,
            PendingReviewHours = comparison.Summary.PendingReviewHours,
            RemainingHours = comparison.Summary.RemainingHours
        };

        await caseRepo.AddAsync(entity, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Ok(new EquivalencyCaseSummaryDto(
            entity.Id,
            entity.StudentName,
            entity.UniversityName,
            entity.Status,
            entity.SubmittedByName,
            entity.AdminNotes,
            entity.ReviewedByName,
            entity.ReviewedAtUtc,
            entity.CreatedAtUtc,
            entity.MatchedHours,
            entity.PendingReviewHours,
            entity.RemainingHours));
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("cases/{id:int}/review")]
    public async Task<ActionResult<EquivalencyCaseDetailDto>> ReviewCase(
        int id,
        [FromBody] ReviewCaseRequest req,
        CancellationToken ct)
    {
        var entity = await caseRepo.GetByIdAsync(id, ct);
        if (entity is null) return NotFound(new { message = "الطلب غير موجود." });

        var curriculum = JsonSerializer.Deserialize<List<ExtractedCourseRowDto>>(entity.CurriculumCoursesJson, JsonOpts) ?? [];
        var transcript = JsonSerializer.Deserialize<List<ExtractedCourseRowDto>>(entity.TranscriptCoursesJson, JsonOpts) ?? [];
        var decisions = req.ReviewDecisions ?? [];
        var overrides = req.ManualCatalogOverrides ?? [];

        var catalog = await catalogRepo.GetAllCoursesAsync(ct);
        var comparison = matcher.Compare(curriculum, transcript, catalog, decisions, overrides);

        var reviewerName = User.FindFirstValue("full_name") ?? User.FindFirstValue(ClaimTypes.Name) ?? "أدمن المقاصة";

        entity.Status = req.Status;
        entity.AdminNotes = req.AdminNotes.Trim();
        entity.ReviewedByName = reviewerName;
        entity.ReviewedAtUtc = DateTime.UtcNow;
        entity.DecisionsJson = JsonSerializer.Serialize(decisions, JsonOpts);
        entity.ManualOverridesJson = JsonSerializer.Serialize(overrides, JsonOpts);
        entity.ComparisonResultJson = JsonSerializer.Serialize(comparison, JsonOpts);
        entity.MatchedHours = comparison.Summary.MatchedHours;
        entity.PendingReviewHours = comparison.Summary.PendingReviewHours;
        entity.RemainingHours = comparison.Summary.RemainingHours;

        caseRepo.Update(entity);
        await unitOfWork.SaveChangesAsync(ct);

        return Ok(new EquivalencyCaseDetailDto(
            entity.Id,
            entity.StudentName,
            entity.UniversityName,
            entity.Status,
            entity.SubmittedByName,
            entity.AdminNotes,
            entity.ReviewedByName,
            entity.ReviewedAtUtc,
            entity.CreatedAtUtc,
            curriculum,
            transcript,
            decisions,
            overrides,
            comparison));
    }
}

public sealed record SampleDocumentsLoadResponse(
    DocumentExtractionResultDto Curriculum,
    DocumentExtractionResultDto Transcript);

public sealed record MergeRequest(
    IReadOnlyList<ExtractedCourseRowDto> CurriculumCourses,
    IReadOnlyList<ExtractedCourseRowDto> TranscriptCourses);

public sealed record CompareRequest(
    IReadOnlyList<ExtractedCourseRowDto> CurriculumCourses,
    IReadOnlyList<ExtractedCourseRowDto> TranscriptCourses,
    Dictionary<string, string>? ReviewDecisions = null,
    Dictionary<string, int>? ManualCatalogOverrides = null);

public sealed record SaveCaseRequest(
    string StudentName,
    string UniversityName,
    IReadOnlyList<ExtractedCourseRowDto> ConfirmedCourses,
    IReadOnlyList<ExtractedCourseRowDto> CurriculumCourses,
    IReadOnlyList<ExtractedCourseRowDto> TranscriptCourses,
    Dictionary<string, string> ReviewDecisions,
    Dictionary<string, int>? ManualCatalogOverrides = null);

public sealed record ReviewCaseRequest(
    string Status,
    string AdminNotes,
    Dictionary<string, string>? ReviewDecisions = null,
    Dictionary<string, int>? ManualCatalogOverrides = null);

public sealed record EquivalencyCaseSummaryDto(
    int Id,
    string StudentName,
    string UniversityName,
    string Status,
    string SubmittedByName,
    string AdminNotes,
    string ReviewedByName,
    DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc,
    int MatchedHours,
    int PendingReviewHours,
    int RemainingHours);

public sealed record EquivalencyCaseDetailDto(
    int Id,
    string StudentName,
    string UniversityName,
    string Status,
    string SubmittedByName,
    string AdminNotes,
    string ReviewedByName,
    DateTime? ReviewedAtUtc,
    DateTime CreatedAtUtc,
    IReadOnlyList<ExtractedCourseRowDto> CurriculumCourses,
    IReadOnlyList<ExtractedCourseRowDto> TranscriptCourses,
    Dictionary<string, string> ReviewDecisions,
    Dictionary<string, int> ManualCatalogOverrides,
    ComparisonResultDto Comparison);
