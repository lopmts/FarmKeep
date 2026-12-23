using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Objects;
using FarmKeep.Models;

namespace FarmKeep.Adapters;

/// <summary>Adapter for vanilla Chests, Big Chests, and Junimo Chests using SDV 1.6 inventory APIs.</summary>
public sealed class ChestStorageAdapter : IStorageAdapter
{
    private readonly Chest _chest;

    public ChestStorageAdapter(string stableId, Chest chest, GameLocation location, Point tileLocation, StorageContainerKind kind)
    {
        this.StableId = stableId;
        this._chest = chest;
        this.Location = location;
        this.TileLocation = tileLocation;
        this.Kind = kind;
    }

    public string StableId { get; }
    public StorageContainerKind Kind { get; }
    public GameLocation? Location { get; }
    public Point TileLocation { get; }
    public Chest UnderlyingChest => this._chest;

    public int GetCapacity() => Math.Max(0, this._chest.GetActualCapacity());

    public bool IsAccessible()
    {
        if (this.Location is null)
            return false;

        if (!this._chest.playerChest.Value && this._chest.SpecialChestType == Chest.SpecialChestTypes.None)
            return false;

        if (this._chest.GlobalInventoryId is not null)
            return true;

        return this.Location.Objects.TryGetValue(this.TileLocation.ToVector2(), out StardewValley.Object obj)
               && ReferenceEquals(obj, this._chest);
    }

    public bool CanAcceptItem(Item item)
    {
        if (!this.IsAccessible() || item is null)
            return false;

        if (this._chest.SpecialChestType == Chest.SpecialChestTypes.MiniShippingBin)
            return item.canBeShipped();

        IInventory items = this._chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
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

    public IList<Item?> GetItems()
    {
        return this._chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
    }

    public Item? AddItem(Item item)
    {
        return this._chest.addItem(item);
    }

    public void ConsolidateAndSort()
    {
        this._chest.clearNulls();
        IInventory items = this._chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);

        // Merge compatible stacks safely without losing item metadata.
        for (int i = 0; i < items.Count; i++)
        {
            Item? target = items[i];
            if (target is null)
                continue;

            int maxStack = target.maximumStackSize();
            if (target.Stack >= maxStack)
                continue;

            for (int j = i + 1; j < items.Count; j++)
            {
                Item? source = items[j];
                if (source is null || !target.canStackWith(source))
                    continue;

                int moved = target.addToStack(source);
                source.Stack -= moved;
                if (source.Stack <= 0)
                    items[j] = null;

                if (target.Stack >= maxStack)
                    break;
            }
        }

        this._chest.clearNulls();
        var sorted = items
            .Where(i => i is not null)
            .OrderBy(i => i!.Category)
            .ThenBy(i => i!.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenByDescending(i => i!.Quality)
            .ThenByDescending(i => i!.Stack)
            .ToList();

        items.OverwriteWith(sorted);
    }

    public void ClearEmptySlots()
    {
        this._chest.clearNulls();
    }
}
