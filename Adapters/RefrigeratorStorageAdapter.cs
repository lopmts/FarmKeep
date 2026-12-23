using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Locations;
using StardewValley.Objects;
using FarmKeep.Models;

namespace FarmKeep.Adapters;

/// <summary>Adapter for Farmhouse refrigerators (FarmHouse.GetFridge()) and placed Mini-Fridges.</summary>
public sealed class RefrigeratorStorageAdapter : IStorageAdapter
{
    private readonly Chest _fridge;
    private readonly bool _isMainFridge;

    public RefrigeratorStorageAdapter(
        string stableId,
        Chest fridge,
        GameLocation location,
        Point tileLocation,
        bool isMainFridge)
    {
        this.StableId = stableId;
        this._fridge = fridge;
        this.Location = location;
        this.TileLocation = tileLocation;
        this._isMainFridge = isMainFridge;
        this.Kind = isMainFridge ? StorageContainerKind.Refrigerator : StorageContainerKind.MiniFridge;
    }

    public string StableId { get; }
    public StorageContainerKind Kind { get; }
    public GameLocation? Location { get; }
    public Point TileLocation { get; }

    public int GetCapacity() => Math.Max(0, this._fridge.GetActualCapacity());

    public bool IsAccessible()
    {
        if (this.Location is null)
            return false;

        if (this._isMainFridge)
        {
            if (this.Location is FarmHouse fh)
                return ReferenceEquals(fh.GetFridge(), this._fridge);
            if (this.Location is IslandFarmHouse ifh)
                return ReferenceEquals(ifh.fridge.Value, this._fridge);
            return false;
        }

        return this.Location.Objects.TryGetValue(this.TileLocation.ToVector2(), out StardewValley.Object obj)
               && ReferenceEquals(obj, this._fridge);
    }

    public bool CanAcceptItem(Item item)
    {
        if (!this.IsAccessible() || item is null)
            return false;

        IInventory items = this._fridge.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
        int capacity = this.GetCapacity();

        for (int i = 0; i < items.Count; i++)
        {
            Item? existing = items[i];
            if (existing is null)
                return true;
            if (existing.canStackWith(item) && existing.Stack < existing.maximumStackSize())
                return true;
        }

        return items.Count < capacity;
    }

    public IList<Item?> GetItems() => this._fridge.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);

    public Item? AddItem(Item item) => this._fridge.addItem(item);

    public void ConsolidateAndSort()
    {
        this._fridge.clearNulls();
        IInventory items = this._fridge.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
        for (int i = 0; i < items.Count; i++)
        {
            Item? target = items[i];
            if (target is null)
                continue;

            int maxStack = target.maximumStackSize();
            for (int j = i + 1; j < items.Count && target.Stack < maxStack; j++)
            {
                Item? source = items[j];
                if (source is null || !target.canStackWith(source))
                    continue;

                int moved = target.addToStack(source);
                source.Stack -= moved;
                if (source.Stack <= 0)
                    items[j] = null;
            }
        }

        this._fridge.clearNulls();
        var sorted = items
            .Where(i => i is not null)
            .OrderBy(i => i!.Category)
            .ThenBy(i => i!.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenByDescending(i => i!.Quality)
            .ToList();

        items.OverwriteWith(sorted);
    }

    public void ClearEmptySlots() => this._fridge.clearNulls();
}
