using Microsoft.Xna.Framework;

namespace FarmKeep.Models;

/// <summary>Tracks how many units of a specific item stack key live inside one container.</summary>
public sealed class ItemLocation
{
    public string ContainerId { get; init; } = string.Empty;
    public string ContainerName { get; init; } = string.Empty;
    public StorageContainerKind ContainerKind { get; init; }
    public string LocationName { get; init; } = string.Empty;
    public string LocationDisplayName { get; init; } = string.Empty;
    public Point TileLocation { get; init; }
    public int Quantity { get; set; }
    public int StackCount { get; set; }
    public bool IsFavorite { get; init; }
}
