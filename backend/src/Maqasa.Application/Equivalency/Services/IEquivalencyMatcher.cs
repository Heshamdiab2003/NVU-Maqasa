using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Domain.Entities;

namespace Maqasa.Application.Equivalency.Services;

public interface IEquivalencyMatcher
{
    MergeResultDto MergeDocuments(
        IReadOnlyList<ExtractedCourseRowDto> curriculumCourses,
        IReadOnlyList<ExtractedCourseRowDto> transcriptCourses);

    ComparisonResultDto Compare(
        IReadOnlyList<ExtractedCourseRowDto> curriculumCourses,
        IReadOnlyList<ExtractedCourseRowDto> transcriptCourses,
        IReadOnlyList<CatalogCourse> catalogCourses,
        IReadOnlyDictionary<string, string>? reviewDecisions = null,
        IReadOnlyDictionary<string, int>? manualCatalogOverrides = null);
}
