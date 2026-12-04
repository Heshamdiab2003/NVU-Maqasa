using System.Text;
using Maqasa.Application.Common.Options;
using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Infrastructure.Persistence;
using Maqasa.Infrastructure.Services;
using Microsoft.Extensions.Options;

namespace Maqasa.Tests;

public sealed class EquivalencyTests
{
    private readonly NormalizationService _normalizer = new();
    private readonly TextSimilarityService _similarity = new();
    private readonly IOptions<EquivalencyConfig> _config = Options.Create(new EquivalencyConfig());

    private DocumentExtractor CreateExtractor() => new(_normalizer, _config);
    private EquivalencyMatcher CreateMatcher() => new(_normalizer, _similarity, _config);

    [Fact]
    public void ArabicNormalization_RemovesDiacriticsTatweelAndUnifiesLetters()
    {
        var input = "إدارةُ المَوَارِدِ البَشَرِيَّـةِ — أَحْمَدُ";
        var normalized = _normalizer.NormalizeText(input);

        Assert.Equal("اداره الموارد البشريه احمد", normalized);
        Assert.Equal("CSC115", _normalizer.NormalizeCode(" csc 115 "));
    }

    [Theory]
    [InlineData("A", "Passed")]
    [InlineData("D", "Passed")]
    [InlineData("60%", "Passed")]
    [InlineData("85", "Passed")]
    [InlineData("ناجح", "Passed")]
    [InlineData("F", "Failed")]
    [InlineData("FF", "Failed")]
    [InlineData("W", "Failed")]
    [InlineData("FW", "Failed")]
    [InlineData("S", "Failed")]
    [InlineData("US", "Failed")]
    [InlineData("I", "Failed")]
    [InlineData("راسب", "Failed")]
    [InlineData("حرمان", "Failed")]
    [InlineData("منسحب", "Failed")]
    [InlineData("غير مكتمل", "Failed")]
    [InlineData("59%", "Failed")]
    [InlineData("Pass*", "Unrecognized")]
    [InlineData("", "Unrecognized")]
    public void GradeEvaluation_ClassifiesPassedFailedAndUnrecognized(string grade, string expectedStatus)
    {
        var result = _normalizer.EvaluateGrade(grade, 60.0);
        Assert.Equal(expectedStatus, result.Status);
    }

    [Fact]
    public void ColumnDetection_WorksForArabicAndEnglishHeaders()
    {
        var extractor = CreateExtractor();

        var arMap = extractor.DetectColumns(["الكود", "اسم المادة", "الساعات المعتمدة", "الوصف", "التقدير"]);
        Assert.Equal(0, arMap.CodeCol);
        Assert.Equal(1, arMap.NameCol);
        Assert.Equal(2, arMap.CreditHoursCol);
        Assert.Equal(3, arMap.DescriptionCol);
        Assert.Equal(4, arMap.GradeCol);

        var enMap = extractor.DetectColumns(["Code", "Course Name", "Credit Hours", "Description", "Grade"]);
        Assert.Equal(0, enMap.CodeCol);
        Assert.Equal(1, enMap.NameCol);
        Assert.Equal(2, enMap.CreditHoursCol);
        Assert.Equal(3, enMap.DescriptionCol);
        Assert.Equal(4, enMap.GradeCol);
    }

    [Fact]
    public void CatalogDefaults_HaveExact13CoursesAnd17_18_35Hours()
    {
        var courses = SampleDataGenerator.GetDefaultCatalogCourses();
        Assert.Equal(13, courses.Count);

        int s1 = courses.Where(c => c.Semester == "L1S1").Sum(c => c.CreditHours);
        int s2 = courses.Where(c => c.Semester == "L1S2").Sum(c => c.CreditHours);
        Assert.Equal(17, s1);
        Assert.Equal(18, s2);
        Assert.Equal(35, s1 + s2);
    }

    [Fact]
    public void MergeLogic_LinksByCodeThenNormalizedName_AndFlagsUnlinked()
    {
        var matcher = CreateMatcher();
        var curriculum = new List<ExtractedCourseRowDto>
        {
            new("a1", "BAS112", "Calculus", 3, "Differentiation and integration", ""),
            new("a2", "OTHER", "Linear Algebra", 3, "Matrices and vector spaces", "")
        };
        var transcript = new List<ExtractedCourseRowDto>
        {
            new("b1", "bas 112", "Calc I", 3, "", "B+", PassStatus: "Passed"),
            new("b2", "MATH2", "أَلْجَبْرَا الخطية", 3, "", "C", PassStatus: "Passed"),
            new("b3", "LIN", "linear algebra", 3, "", "A", PassStatus: "Passed")
        };

        var merged = matcher.MergeDocuments(curriculum, transcript);

        Assert.Equal(3, merged.MergedCourses.Count);
        Assert.Equal("Differentiation and integration", merged.MergedCourses[0].Description);
        Assert.Equal("Matrices and vector spaces", merged.MergedCourses[2].Description);
        Assert.Single(merged.NeedsManualLinking);
        Assert.Equal("b2", merged.NeedsManualLinking[0].RowId);
    }

    [Fact]
    public void Comparison_EmptyState_ReturnsCleanResultWith35RemainingHours()
    {
        var matcher = CreateMatcher();
        var catalog = SampleDataGenerator.GetDefaultCatalogCourses()
            .Select((c, idx) => { c.Id = idx + 1; return c; })
            .ToList();

        var result = matcher.Compare([], [], catalog);

        Assert.Empty(result.Matched);
        Assert.Empty(result.NeedsReview);
        Assert.Empty(result.NotMatched);
        Assert.Equal(13, result.RemainingCatalogCourses.Count);
        Assert.Equal(35, result.Summary.RemainingHours);
    }

    [Fact]
    public void Comparison_SupportsOnlyCurriculum_OnlyTranscript_AndBoth()
    {
        var matcher = CreateMatcher();
        var catalog = SampleDataGenerator.GetDefaultCatalogCourses()
            .Select((c, idx) => { c.Id = idx + 1; return c; })
            .ToList();

        var onlyA = new List<ExtractedCourseRowDto>
        {
            new("a1", "BAS112", "Calculus", 3, catalog[1].Description, "")
        };
        var resA = matcher.Compare(onlyA, [], catalog);
        Assert.True(resA.Summary.PassFailUnknownNotice);
        Assert.Single(resA.Matched);

        var onlyB = new List<ExtractedCourseRowDto>
        {
            new("b1", "BAS112", "Calculus", 3, "", "A", PassStatus: "Passed")
        };
        var resB = matcher.Compare([], onlyB, catalog);
        Assert.True(resB.Summary.PreliminaryNoDescription);
        Assert.False(resB.Summary.PassFailUnknownNotice);
        Assert.Single(resB.Matched);

        var resBoth = matcher.Compare(onlyA, onlyB, catalog);
        Assert.False(resBoth.Summary.PreliminaryNoDescription);
        Assert.Single(resBoth.Matched);
        Assert.Equal(3, resBoth.Summary.MatchedHours);
        Assert.Equal(32, resBoth.Summary.RemainingHours);
    }

    [Fact]
    public async Task BadFiles_ReturnCleanArabicErrorsWithoutCrashing()
    {
        var extractor = CreateExtractor();

        // Wrong extension
        using var txtStream = new MemoryStream(Encoding.UTF8.GetBytes("hello"));
        var wrongType = await extractor.ExtractAsync(txtStream, "notes.txt", 5, "curriculum");
        Assert.False(wrongType.Success);
        Assert.Contains("غير مدعوم", wrongType.ErrorMessage);

        // Empty file
        using var emptyStream = new MemoryStream();
        var emptyRes = await extractor.ExtractAsync(emptyStream, "empty.pdf", 0, "curriculum");
        Assert.False(emptyRes.Success);
        Assert.Contains("فارغ", emptyRes.ErrorMessage);

        // Corrupted PDF
        using var badPdf = new MemoryStream(Encoding.UTF8.GetBytes("not a valid pdf content"));
        var corruptRes = await extractor.ExtractAsync(badPdf, "corrupt.pdf", 25, "transcript");
        Assert.False(corruptRes.Success);
        Assert.Contains("تعذر قراءة الملف", corruptRes.ErrorMessage);
    }

    [Fact]
    public async Task SamplePdfs_GenerateExtractMergeAndCompareEndToEnd()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "maqasa_test_" + Guid.NewGuid().ToString("N"));
        try
        {
            SampleDataGenerator.EnsureSampleFiles(tempDir);
            var currPath = Path.Combine(tempDir, "student_curriculum_sample.pdf");
            var transPath = Path.Combine(tempDir, "student_transcript_sample.pdf");

            Assert.True(File.Exists(Path.Combine(tempDir, "nvu_level1_catalog.xlsx")));
            Assert.True(File.Exists(currPath));
            Assert.True(File.Exists(transPath));

            var extractor = CreateExtractor();
            await using var cs = File.OpenRead(currPath);
            var currRes = await extractor.ExtractAsync(cs, "student_curriculum_sample.pdf", new FileInfo(currPath).Length, "curriculum");

            await using var ts = File.OpenRead(transPath);
            var transRes = await extractor.ExtractAsync(ts, "student_transcript_sample.pdf", new FileInfo(transPath).Length, "transcript");

            Assert.True(currRes.Success);
            Assert.True(transRes.Success);
            Assert.True(currRes.Courses.Count >= 8);
            Assert.True(transRes.Courses.Count >= 10);

            var catalog = SampleDataGenerator.GetDefaultCatalogCourses()
                .Select((c, idx) => { c.Id = idx + 1; return c; })
                .ToList();

            var matcher = CreateMatcher();
            var comparison = matcher.Compare(currRes.Courses, transRes.Courses, catalog);

            Assert.True(comparison.Matched.Count >= 3);
            Assert.True(comparison.ExcludedCourses.Count >= 3);
            Assert.Equal(35, comparison.Summary.TotalCatalogHours);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
