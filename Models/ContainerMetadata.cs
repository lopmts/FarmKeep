namespace FarmKeep.Models;

/// <summary>Persisted user customization for a single storage container, keyed by stable ID.</summary>
public sealed class ContainerMetadata
{
    public string StableId { get; set; } = string.Empty;
    public string? CustomName { get; set; }
    public StorageCategory? AssignedCategory { get; set; }
    public string? CustomLabel { get; set; }
    public bool IsFavorite { get; set; }
    public long LastAccessedUnixMs { get; set; }
}
