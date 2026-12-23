using StardewValley;

namespace FarmKeep.Models;

/// <summary>Virtual aggregated view entry referencing a representative live item sample (never duplicating inventory).</summary>
public sealed class StoredItem
{
    public string GroupKey { get; init; } = string.Empty;
    public string QualifiedItemId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public int Quality { get; init; }
    public int TotalQuantity { get; set; }
    public StorageCategory Category { get; init; }
    public string CategoryDisplayName { get; init; } = string.Empty;
    public HashSet<string> ContextTags { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public Item SampleItem { get; init; } = null!;
    public List<ItemLocation> Locations { get; init; } = new();
    public long LastAccessedUnixMs { get; set; }
    public int ContainerCount => this.Locations.Count;
}
