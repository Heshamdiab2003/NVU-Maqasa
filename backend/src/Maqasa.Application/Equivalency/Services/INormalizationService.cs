namespace Maqasa.Application.Equivalency.Services;

public interface INormalizationService
{
    string NormalizeCode(string? code);
    string NormalizeText(string? text);
    bool ContainsSuspiciousReversedArabic(string? text);
    GradeEvaluationResult EvaluateGrade(string? grade, double passingMinPercent = 60.0);
}

public sealed record GradeEvaluationResult(string Status, string Reason);
