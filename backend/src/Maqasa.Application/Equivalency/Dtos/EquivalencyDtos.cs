namespace Maqasa.Application.Equivalency.Dtos;

public sealed record CatalogCourseDto(
    int Id,
    string Code,
    string NameEn,
    int LectureHours,
    int PracticalHours,
    int CreditHours,
    string Prerequisites,
    string Semester,
    string Description,
    string Notes,
    string SourcePages,
    bool NeedsAdminDecision);

public sealed record CatalogConflictDto(
    int Id,
    string Course,
    string Issue,
    string VersionsFound,
    string DefaultUsedInCatalog,
    string AdminDecision);

public sealed record CatalogHoursCheckDto(
    int Semester1Calculated,
    int Semester1Expected,
    int Semester2Calculated,
    int Semester2Expected,
    int TotalCalculated,
    int TotalExpected,
    int CourseCount,
    bool IsValid);

public sealed record CatalogOverviewDto(
    IReadOnlyList<CatalogCourseDto> Courses,
    IReadOnlyList<CatalogConflictDto> Conflicts,
    CatalogHoursCheckDto HoursCheck,
    IReadOnlyList<string> Warnings);

public sealed record ExtractedCourseRowDto(
    string RowId,
    string Code,
    string Name,
    double? CreditHours,
    string Description,
    string Grade,
    string RawRowText = "",
    string PassStatus = "Unknown", // Passed | Failed | Unrecognized | Unknown
    string ExcludeReason = "",
    bool IncludeDespiteExcluded = false,
    bool NeedsManualFix = false,
    string LinkedCurriculumRowId = "");

public sealed record ColumnMappingDto(
    int? CodeCol,
    int? NameCol,
    int? CreditHoursCol,
    int? DescriptionCol,
    int? GradeCol);

public sealed record DocumentExtractionResultDto(
    bool Success,
    string ErrorMessage,
    bool IsScannedPdf,
    bool HasReversedArabic,
    bool AutoColumnsDetected,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<string> RawHeaders,
    IReadOnlyList<IReadOnlyList<string>> RawRows,
    ColumnMappingDto? DetectedMapping,
    IReadOnlyList<ExtractedCourseRowDto> Courses,
    IReadOnlyList<string> NeedsManualFixRows);

public sealed record MergeResultDto(
    IReadOnlyList<ExtractedCourseRowDto> MergedCourses,
    IReadOnlyList<ExtractedCourseRowDto> NeedsManualLinking,
    IReadOnlyList<ExtractedCourseRowDto> ExcludedCourses,
    bool PassFailUnknownNotice);

public sealed record ScoreBreakdownDto(
    double CodeScore,
    double NameScore,
    double DescriptionScore,
    double CreditHoursScore,
    bool HoursGapFlag);

public sealed record MatchResultRowDto(
    string StudentRowId,
    string StudentCode,
    string StudentName,
    double? StudentCreditHours,
    string StudentGrade,
    int? CatalogCourseId,
    string CatalogCode,
    string CatalogNameEn,
    int CatalogCreditHours,
    string CatalogSemester,
    string CatalogPrerequisites,
    double TotalScore,
    ScoreBreakdownDto Breakdown,
    string Classification, // Matched | Partial | NotMatched
    string ReviewDecision, // Pending | Approved | Rejected
    string Note);

public sealed record ComparisonSummaryDto(
    int MatchedHours,
    int PendingReviewHours,
    int RemainingHours,
    int TotalCatalogHours,
    bool PreliminaryNoDescription,
    bool PassFailUnknownNotice);

public sealed record ComparisonResultDto(
    IReadOnlyList<MatchResultRowDto> Matched,
    IReadOnlyList<MatchResultRowDto> NeedsReview,
    IReadOnlyList<MatchResultRowDto> NotMatched,
    IReadOnlyList<CatalogCourseDto> RemainingCatalogCourses,
    IReadOnlyList<ExtractedCourseRowDto> ExcludedCourses,
    ComparisonSummaryDto Summary);
