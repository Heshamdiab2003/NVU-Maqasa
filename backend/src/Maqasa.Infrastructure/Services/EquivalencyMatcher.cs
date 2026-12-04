using Maqasa.Application.Common.Options;
using Maqasa.Application.Equivalency.Dtos;
using Maqasa.Application.Equivalency.Services;
using Maqasa.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Maqasa.Infrastructure.Services;

public sealed class EquivalencyMatcher(
    INormalizationService normalizer,
    ITextSimilarityService textSimilarity,
    IOptions<EquivalencyConfig> options) : IEquivalencyMatcher
{
    private const string NotMatchedLevelNote = "قد يكون له مقابل في مستويات لم تُضف بعد";

    public MergeResultDto MergeDocuments(
        IReadOnlyList<ExtractedCourseRowDto> curriculumCourses,
        IReadOnlyList<ExtractedCourseRowDto> transcriptCourses)
    {
        bool hasA = curriculumCourses.Count > 0;
        bool hasB = transcriptCourses.Count > 0;

        // Case 1: Only Curriculum (A) uploaded -> compare all listed courses, pass/fail unknown
        if (hasA && !hasB)
        {
            return new MergeResultDto(
                MergedCourses: curriculumCourses,
                NeedsManualLinking: [],
                ExcludedCourses: [],
                PassFailUnknownNotice: true);
        }

        // Case 2: Only Transcript (B) uploaded -> filter passed, compare without descriptions
        if (!hasA && hasB)
        {
            var (passed, excluded) = SplitPassedAndExcluded(transcriptCourses);
            return new MergeResultDto(
                MergedCourses: passed,
                NeedsManualLinking: [],
                ExcludedCourses: excluded,
                PassFailUnknownNotice: false);
        }

        // Case 3: Both A + B uploaded -> merge B with A (code first, then normalized name)
        if (hasA && hasB)
        {
            var byCode = curriculumCourses
                .Where(c => !string.IsNullOrWhiteSpace(normalizer.NormalizeCode(c.Code)))
                .GroupBy(c => normalizer.NormalizeCode(c.Code))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            var byName = curriculumCourses
                .Where(c => !string.IsNullOrWhiteSpace(normalizer.NormalizeText(c.Name)))
                .GroupBy(c => normalizer.NormalizeText(c.Name))
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            var byId = curriculumCourses.ToDictionary(c => c.RowId, StringComparer.Ordinal);

            var mergedAll = new List<ExtractedCourseRowDto>();
            var needsManualLinking = new List<ExtractedCourseRowDto>();

            foreach (var t in transcriptCourses)
            {
                ExtractedCourseRowDto? matchA = null;

                if (!string.IsNullOrWhiteSpace(t.LinkedCurriculumRowId) &&
                    byId.TryGetValue(t.LinkedCurriculumRowId, out var manualMatch))
                {
                    matchA = manualMatch;
                }
                else
                {
                    var normCode = normalizer.NormalizeCode(t.Code);
                    if (!string.IsNullOrWhiteSpace(normCode) && byCode.TryGetValue(normCode, out var codeMatch))
                    {
                        matchA = codeMatch;
                    }
                    else
                    {
                        var normName = normalizer.NormalizeText(t.Name);
                        if (!string.IsNullOrWhiteSpace(normName) && byName.TryGetValue(normName, out var nameMatch))
                            matchA = nameMatch;
                    }
                }

                if (matchA is not null)
                {
                    mergedAll.Add(t with
                    {
                        Description = !string.IsNullOrWhiteSpace(matchA.Description) ? matchA.Description : t.Description,
                        CreditHours = t.CreditHours ?? matchA.CreditHours,
                        LinkedCurriculumRowId = matchA.RowId
                    });
                }
                else
                {
                    mergedAll.Add(t);
                    needsManualLinking.Add(t);
                }
            }

            var (passed, excluded) = SplitPassedAndExcluded(mergedAll);
            return new MergeResultDto(
                MergedCourses: passed,
                NeedsManualLinking: needsManualLinking,
                ExcludedCourses: excluded,
                PassFailUnknownNotice: false);
        }

        // Neither uploaded
        return new MergeResultDto([], [], [], false);
    }

    public ComparisonResultDto Compare(
        IReadOnlyList<ExtractedCourseRowDto> curriculumCourses,
        IReadOnlyList<ExtractedCourseRowDto> transcriptCourses,
        IReadOnlyList<CatalogCourse> catalogCourses,
        IReadOnlyDictionary<string, string>? reviewDecisions = null,
        IReadOnlyDictionary<string, int>? manualCatalogOverrides = null)
    {
        var merge = MergeDocuments(curriculumCourses, transcriptCourses);
        var coursesToCompare = merge.MergedCourses;

        if (coursesToCompare.Count == 0 || catalogCourses.Count == 0)
        {
            var emptyRemaining = catalogCourses.Select(ToCatalogDto).ToList();
            return new ComparisonResultDto(
                Matched: [],
                NeedsReview: [],
                NotMatched: [],
                RemainingCatalogCourses: emptyRemaining,
                ExcludedCourses: merge.ExcludedCourses,
                Summary: new ComparisonSummaryDto(
                    MatchedHours: 0,
                    PendingReviewHours: 0,
                    RemainingHours: emptyRemaining.Sum(c => c.CreditHours),
                    TotalCatalogHours: emptyRemaining.Sum(c => c.CreditHours),
                    PreliminaryNoDescription: false,
                    PassFailUnknownNotice: merge.PassFailUnknownNotice));
        }

        // Check if any compared course has a description; if none, re-normalize weights
        bool hasAnyDescription = coursesToCompare.Any(c => !string.IsNullOrWhiteSpace(c.Description));
        var cfg = options.Value;
        double wCode = cfg.Weights.Code;
        double wName = cfg.Weights.Name;
        double wDesc = hasAnyDescription ? cfg.Weights.Description : 0.0;
        double wHours = cfg.Weights.CreditHours;

        double wSum = wCode + wName + wDesc + wHours;
        if (wSum > 0)
        {
            wCode /= wSum;
            wName /= wSum;
            wDesc /= wSum;
            wHours /= wSum;
        }

        // Precompute score matrix [studentCount x catalogCount]
        int sCount = coursesToCompare.Count;
        int cCount = catalogCourses.Count;
        var scoreMatrix = new double[sCount, cCount];
        var breakdownMatrix = new ScoreBreakdownDto[sCount, cCount];

        for (int i = 0; i < sCount; i++)
        {
            var s = coursesToCompare[i];
            var sCode = normalizer.NormalizeCode(s.Code);
            var sName = normalizer.NormalizeText(s.Name);
            var sDesc = normalizer.NormalizeText(s.Description);

            for (int j = 0; j < cCount; j++)
            {
                var c = catalogCourses[j];
                var cCode = normalizer.NormalizeCode(c.Code);
                var cName = normalizer.NormalizeText(c.NameEn);
                var cDesc = normalizer.NormalizeText(c.Description);

                // 1. Code match (10%)
                double codeScore = (!string.IsNullOrWhiteSpace(sCode) && sCode == cCode) ? 100.0 : 0.0;

                // 2. Name similarity (30%)
                double nameScore = textSimilarity.ComputeNameSimilarity(sName, cName);

                // 3. Description similarity (50%)
                double descScore = hasAnyDescription
                    ? textSimilarity.ComputeDescriptionSimilarity(sDesc, cDesc)
                    : 0.0;

                // 4. Credit hours (10%): full if equal, reduced as gap grows; gap >= 2 flags review
                double hoursScore = 0.0;
                bool hoursGapFlag = false;
                if (s.CreditHours.HasValue)
                {
                    double gap = Math.Abs(s.CreditHours.Value - c.CreditHours);
                    hoursScore = Math.Max(0.0, 100.0 - gap * 25.0);
                    hoursGapFlag = gap >= 2.0;
                }
                else
                {
                    // Unknown student hours: neutral 50%
                    hoursScore = 50.0;
                }

                double total = Math.Round(
                    codeScore * wCode +
                    nameScore * wName +
                    descScore * wDesc +
                    hoursScore * wHours, 2);

                scoreMatrix[i, j] = total;
                breakdownMatrix[i, j] = new ScoreBreakdownDto(
                    Math.Round(codeScore, 1),
                    Math.Round(nameScore, 1),
                    Math.Round(descScore, 1),
                    Math.Round(hoursScore, 1),
                    hoursGapFlag);
            }
        }

        // Apply manual overrides first by locking those pairs, then run Hungarian on remaining
        var assignedCatalogIdx = Enumerable.Repeat(-1, sCount).ToArray();
        var usedCatalogIndices = new HashSet<int>();

        if (manualCatalogOverrides is not null)
        {
            for (int i = 0; i < sCount; i++)
            {
                if (manualCatalogOverrides.TryGetValue(coursesToCompare[i].RowId, out int targetCatalogId))
                {
                    int cIdx = -1;
                    for (int j = 0; j < cCount; j++)
                    {
                        if (catalogCourses[j].Id == targetCatalogId)
                        {
                            cIdx = j;
                            break;
                        }
                    }

                    if (cIdx >= 0 && !usedCatalogIndices.Contains(cIdx))
                    {
                        assignedCatalogIdx[i] = cIdx;
                        usedCatalogIndices.Add(cIdx);
                    }
                }
            }
        }

        var freeStudents = Enumerable.Range(0, sCount).Where(i => assignedCatalogIdx[i] == -1).ToList();
        var freeCatalogs = Enumerable.Range(0, cCount).Where(j => !usedCatalogIndices.Contains(j)).ToList();

        if (freeStudents.Count > 0 && freeCatalogs.Count > 0)
        {
            var subWeights = new double[freeStudents.Count, freeCatalogs.Count];
            for (int si = 0; si < freeStudents.Count; si++)
                for (int cj = 0; cj < freeCatalogs.Count; cj++)
                    subWeights[si, cj] = scoreMatrix[freeStudents[si], freeCatalogs[cj]];

            var subAssign = HungarianAlgorithm.SolveMaxWeight(subWeights);
            for (int si = 0; si < freeStudents.Count; si++)
            {
                if (subAssign[si] >= 0)
                    assignedCatalogIdx[freeStudents[si]] = freeCatalogs[subAssign[si]];
            }
        }

        var matched = new List<MatchResultRowDto>();
        var needsReview = new List<MatchResultRowDto>();
        var notMatched = new List<MatchResultRowDto>();
        var matchedCatalogIds = new HashSet<int>();

        for (int i = 0; i < sCount; i++)
        {
            var s = coursesToCompare[i];
            int cIdx = assignedCatalogIdx[i];

            if (cIdx < 0)
            {
                notMatched.Add(new MatchResultRowDto(
                    s.RowId, s.Code, s.Name, s.CreditHours, s.Grade,
                    null, "", "", 0, "", "", 0.0,
                    new ScoreBreakdownDto(0, 0, 0, 0, false),
                    "NotMatched", "Pending", NotMatchedLevelNote));
                continue;
            }

            var c = catalogCourses[cIdx];
            double totalScore = scoreMatrix[i, cIdx];
            var breakdown = breakdownMatrix[i, cIdx];
            bool isManualOverride = manualCatalogOverrides?.ContainsKey(s.RowId) == true;

            string classification;
            string note = string.Empty;

            if (totalScore >= cfg.Thresholds.MatchedPercent && !breakdown.HoursGapFlag)
            {
                classification = "Matched";
            }
            else if (totalScore >= cfg.Thresholds.PartialPercent || isManualOverride)
            {
                classification = "Partial";
                if (breakdown.HoursGapFlag)
                    note = "فارق الساعات المعتمدة 2 أو أكثر — يتطلب مراجعة اللجنة";
            }
            else
            {
                classification = "NotMatched";
                note = NotMatchedLevelNote;
            }

            string decision = "Pending";
            if (classification == "Matched")
            {
                decision = "Approved";
            }
            else if (classification == "Partial" &&
                     reviewDecisions is not null &&
                     reviewDecisions.TryGetValue(s.RowId, out var savedDecision))
            {
                decision = savedDecision;
            }

            var rowDto = new MatchResultRowDto(
                StudentRowId: s.RowId,
                StudentCode: s.Code,
                StudentName: s.Name,
                StudentCreditHours: s.CreditHours,
                StudentGrade: s.Grade,
                CatalogCourseId: c.Id,
                CatalogCode: c.Code,
                CatalogNameEn: c.NameEn,
                CatalogCreditHours: c.CreditHours,
                CatalogSemester: c.Semester,
                CatalogPrerequisites: c.Prerequisites,
                TotalScore: totalScore,
                Breakdown: breakdown,
                Classification: classification,
                ReviewDecision: decision,
                Note: note);

            if (classification == "Matched")
            {
                matched.Add(rowDto);
                matchedCatalogIds.Add(c.Id);
            }
            else if (classification == "Partial")
            {
                needsReview.Add(rowDto);
                if (decision == "Approved")
                    matchedCatalogIds.Add(c.Id);
            }
            else
            {
                notMatched.Add(rowDto);
            }
        }

        var remaining = catalogCourses
            .Where(c => !matchedCatalogIds.Contains(c.Id))
            .Select(ToCatalogDto)
            .ToList();

        int matchedHours = matched.Sum(m => m.CatalogCreditHours) +
                           needsReview.Where(r => r.ReviewDecision == "Approved").Sum(r => r.CatalogCreditHours);
        int pendingHours = needsReview.Where(r => r.ReviewDecision == "Pending").Sum(r => r.CatalogCreditHours);
        int remainingHours = remaining.Sum(c => c.CreditHours);
        int totalCatalogHours = catalogCourses.Sum(c => c.CreditHours);

        return new ComparisonResultDto(
            Matched: matched,
            NeedsReview: needsReview,
            NotMatched: notMatched,
            RemainingCatalogCourses: remaining,
            ExcludedCourses: merge.ExcludedCourses,
            Summary: new ComparisonSummaryDto(
                MatchedHours: matchedHours,
                PendingReviewHours: pendingHours,
                RemainingHours: remainingHours,
                TotalCatalogHours: totalCatalogHours,
                PreliminaryNoDescription: !hasAnyDescription,
                PassFailUnknownNotice: merge.PassFailUnknownNotice));
    }

    private static (List<ExtractedCourseRowDto> Passed, List<ExtractedCourseRowDto> Excluded) SplitPassedAndExcluded(
        IEnumerable<ExtractedCourseRowDto> rows)
    {
        var passed = new List<ExtractedCourseRowDto>();
        var excluded = new List<ExtractedCourseRowDto>();

        foreach (var r in rows)
        {
            if (r.PassStatus == "Passed" || r.IncludeDespiteExcluded)
                passed.Add(r);
            else
                excluded.Add(r);
        }

        return (passed, excluded);
    }

    private static CatalogCourseDto ToCatalogDto(CatalogCourse c) =>
        new(c.Id, c.Code, c.NameEn, c.LectureHours, c.PracticalHours, c.CreditHours,
            c.Prerequisites, c.Semester, c.Description, c.Notes, c.SourcePages, c.NeedsAdminDecision);
}
