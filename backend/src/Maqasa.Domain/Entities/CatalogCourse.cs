namespace Maqasa.Domain.Entities;

public sealed class CatalogCourse
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int LectureHours { get; set; }
    public int PracticalHours { get; set; }
    public int CreditHours { get; set; }
    public string Prerequisites { get; set; } = string.Empty;
    public string Semester { get; set; } = "L1S1";
    public string Description { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string SourcePages { get; set; } = string.Empty;

    public bool NeedsAdminDecision =>
        Notes.StartsWith("CONFLICT", StringComparison.OrdinalIgnoreCase);
}
