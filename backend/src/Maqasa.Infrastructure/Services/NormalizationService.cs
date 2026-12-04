using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Maqasa.Application.Equivalency.Services;

namespace Maqasa.Infrastructure.Services;

public sealed partial class NormalizationService : INormalizationService
{
    private static readonly HashSet<string> PassedGrades = new(StringComparer.OrdinalIgnoreCase)
    {
        "A+", "A", "A-", "B+", "B", "B-", "C+", "C", "C-", "D+", "D",
        "P", "PASS", "PASSED",
        "ناجح", "مقبول", "جيد", "جيد جدا", "جيد جداً", "ممتاز"
    };

    private static readonly Dictionary<string, string> FailedGrades = new(StringComparer.OrdinalIgnoreCase)
    {
        ["F"] = "راسب (F)",
        ["FF"] = "راسب (FF)",
        ["FAIL"] = "راسب (Fail)",
        ["W"] = "منسحب (W)",
        ["FW"] = "منسحب برسوب (FW)",
        ["S"] = "مستبعد (S)",
        ["US"] = "غير مرضي (US)",
        ["I"] = "غير مكتمل (I)",
        ["راسب"] = "راسب",
        ["حرمان"] = "حرمان",
        ["محروم"] = "حرمان",
        ["منسحب"] = "منسحب",
        ["غير مكتمل"] = "غير مكتمل"
    };

    public string NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return string.Empty;
        return WhitespaceRegex().Replace(code, string.Empty).ToUpperInvariant();
    }

    public string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            // Remove Arabic diacritics (tashkeel) and tatweel
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0670' || ch == '\u0640')
                continue;

            var mapped = ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ى' => 'ي',
                'ة' => 'ه',
                _ => char.ToLowerInvariant(ch)
            };

            sb.Append(mapped);
        }

        // Replace punctuation with spaces and collapse whitespace
        var cleaned = PunctuationRegex().Replace(sb.ToString(), " ");
        return WhitespaceRegex().Replace(cleaned, " ").Trim();
    }

    public bool ContainsSuspiciousReversedArabic(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;

        // Detect Arabic Presentation Forms (often produced by reversed PDF text extraction)
        foreach (var ch in text)
        {
            if ((ch >= '\uFB50' && ch <= '\uFDFF') || (ch >= '\uFE70' && ch <= '\uFEFF'))
                return true;
        }
        return false;
    }

    public GradeEvaluationResult EvaluateGrade(string? grade, double passingMinPercent = 60.0)
    {
        if (string.IsNullOrWhiteSpace(grade))
            return new GradeEvaluationResult("Unrecognized", "التقدير فارغ أو غير محدد");

        var trimmed = grade.Trim();

        if (FailedGrades.TryGetValue(trimmed, out var failReason))
            return new GradeEvaluationResult("Failed", failReason);

        if (PassedGrades.Contains(trimmed))
            return new GradeEvaluationResult("Passed", string.Empty);

        // Only normalize Arabic letters/diacritics if there are no unexpected symbols like * or ?
        if (!trimmed.Any(ch => !char.IsLetterOrDigit(ch) && !char.IsWhiteSpace(ch) && ch != '+' && ch != '-' && ch != '%' && ch != '.'))
        {
            var normalizedArabic = NormalizeText(trimmed);
            if (FailedGrades.TryGetValue(normalizedArabic, out failReason))
                return new GradeEvaluationResult("Failed", failReason);
            if (PassedGrades.Contains(normalizedArabic))
                return new GradeEvaluationResult("Passed", string.Empty);
        }

        // Check numeric percentage (e.g. "75", "75%", "58.5")
        var numericCandidate = trimmed.Replace("%", string.Empty).Trim();
        if (double.TryParse(numericCandidate, NumberStyles.Float, CultureInfo.InvariantCulture, out var num))
        {
            if (num >= passingMinPercent && num <= 100.0)
                return new GradeEvaluationResult("Passed", string.Empty);
            if (num >= 0.0 && num < passingMinPercent)
                return new GradeEvaluationResult("Failed", $"درجة أقل من {passingMinPercent}% ({trimmed})");
        }

        return new GradeEvaluationResult("Unrecognized", $"صيغة تقدير غير معروفة: {trimmed}");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"[^\p{L}\p{N}\s]+")]
    private static partial Regex PunctuationRegex();
}
