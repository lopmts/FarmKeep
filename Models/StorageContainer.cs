using Microsoft.Xna.Framework;
using StardewValley;
using FarmKeep.Adapters;

namespace FarmKeep.Models;

/// <summary>Represents a discovered storage container backed by a live adapter.</summary>
public sealed class StorageContainer
{
    public string StableId { get; init; } = string.Empty;
    public string DefaultName { get; init; } = string.Empty;
    public string DisplayName => !string.IsNullOrWhiteSpace(this.Metadata.CustomName) ? this.Metadata.CustomName! : this.DefaultName;
    public StorageContainerKind Kind { get; init; }
    public string LocationName { get; init; } = string.Empty;
    public string LocationDisplayName { get; init; } = string.Empty;
    public string LocationGroup { get; init; } = "Other";
    public Point TileLocation { get; init; }
    public int Capacity { get; init; }
    public int OccupiedSlots { get; init; }
    public int UniqueItemCount { get; init; }
    public bool IsGlobalInventory { get; init; }
    public string? GlobalInventoryId { get; init; }
    public bool IsFull => this.Capacity > 0 && this.OccupiedSlots >= this.Capacity;
    public ContainerMetadata Metadata { get; set; } = new();
    public IStorageAdapter Adapter { get; init; } = null!;

    public IList<Item?> GetLiveItems() => this.Adapter.GetItems();
}
