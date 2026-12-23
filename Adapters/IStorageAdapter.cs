using Microsoft.Xna.Framework;
using StardewValley;
using FarmKeep.Models;

namespace FarmKeep.Adapters;

/// <summary>Abstraction over heterogeneous Stardew Valley 1.6 storage containers.</summary>
public interface IStorageAdapter
{
    string StableId { get; }
    StorageContainerKind Kind { get; }
    GameLocation? Location { get; }
    Point TileLocation { get; }
    int GetCapacity();
    bool IsAccessible();
    bool CanAcceptItem(Item item);
    IList<Item?> GetItems();
    Item? AddItem(Item item);
    void ConsolidateAndSort();
    void ClearEmptySlots();
}
