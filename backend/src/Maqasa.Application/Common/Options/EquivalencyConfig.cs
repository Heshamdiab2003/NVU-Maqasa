namespace Maqasa.Application.Common.Options;

public sealed class EquivalencyConfig
{
    public const string SectionName = "EquivalencyConfig";

    public ScoringWeights Weights { get; set; } = new();
    public ScoringThresholds Thresholds { get; set; } = new();
    public double PassingMinPercent { get; set; } = 60.0;
    public int MaxFileSizeMb { get; set; } = 10;
    public int ExpectedSemester1Hours { get; set; } = 17;
    public int ExpectedSemester2Hours { get; set; } = 18;
    public int ExpectedTotalLevel1Hours { get; set; } = 35;
}

public sealed class ScoringWeights
{
    public double Code { get; set; } = 0.10;
    public double Name { get; set; } = 0.30;
    public double Description { get; set; } = 0.50;
    public double CreditHours { get; set; } = 0.10;
}

public sealed class ScoringThresholds
{
    public double MatchedPercent { get; set; } = 80.0;
    public double PartialPercent { get; set; } = 50.0;
}
