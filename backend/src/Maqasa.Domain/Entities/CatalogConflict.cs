namespace Maqasa.Domain.Entities;

public sealed class CatalogConflict
{
    public int Id { get; set; }
    public string Course { get; set; } = string.Empty;
    public string Issue { get; set; } = string.Empty;
    public string VersionsFound { get; set; } = string.Empty;
    public string DefaultUsedInCatalog { get; set; } = string.Empty;
    public string AdminDecision { get; set; } = string.Empty;
}
