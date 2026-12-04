namespace Maqasa.Domain.Entities;

public sealed class EquivalencyCase
{
    public int Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string UniversityName { get; set; } = string.Empty;
    public string Status { get; set; } = "PendingReview"; // PendingReview | Approved | Rejected | NeedsRevision
    public int? SubmittedByUserId { get; set; }
    public string SubmittedByName { get; set; } = string.Empty;
    public string AdminNotes { get; set; } = string.Empty;
    public string ReviewedByName { get; set; } = string.Empty;
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string ConfirmedCoursesJson { get; set; } = "[]";
    public string CurriculumCoursesJson { get; set; } = "[]";
    public string TranscriptCoursesJson { get; set; } = "[]";
    public string DecisionsJson { get; set; } = "{}";
    public string ManualOverridesJson { get; set; } = "{}";
    public string ComparisonResultJson { get; set; } = "{}";
    public int MatchedHours { get; set; }
    public int PendingReviewHours { get; set; }
    public int RemainingHours { get; set; }
}
