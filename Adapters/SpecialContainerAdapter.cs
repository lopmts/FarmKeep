using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using FarmKeep.Models;
using StardewModdingAPI;

namespace FarmKeep.Adapters;

/// <summary>Adapter for special containers (dressers, auto-grabbers, stone chests, mini-shipping bins, or player backpack).</summary>
public sealed class SpecialContainerAdapter : IStorageAdapter
{
    private readonly Func<IList<Item?>> _itemsAccessor;
    private readonly Func<int> _capacityAccessor;
    private readonly Func<bool> _accessibilityCheck;
    private readonly Func<Item, Item?> _addItemHandler;
    private readonly Func<Item, bool>? _acceptsFilter;

    public SpecialContainerAdapter(
        string stableId,
        StorageContainerKind kind,
        GameLocation? location,
        Point tileLocation,
        Func<IList<Item?>> itemsAccessor,
        Func<int> capacityAccessor,
        Func<bool> accessibilityCheck,
        Func<Item, Item?> addItemHandler,
        Func<Item, bool>? acceptsFilter = null)
    {
        this.StableId = stableId;
        this.Kind = kind;
        this.Location = location;
        this.TileLocation = tileLocation;
        this._itemsAccessor = itemsAccessor;
        this._capacityAccessor = capacityAccessor;
        this._accessibilityCheck = accessibilityCheck;
        this._addItemHandler = addItemHandler;
        this._acceptsFilter = acceptsFilter;
    }

    public string StableId { get; }
    public StorageContainerKind Kind { get; }
    public GameLocation? Location { get; }
    public Point TileLocation { get; }

    public int GetCapacity() => Math.Max(0, this._capacityAccessor());

    public bool IsAccessible() => this._accessibilityCheck();

    public bool CanAcceptItem(Item item)
    {
        if (!this.IsAccessible() || item is null)
            return false;

        if (this._acceptsFilter is not null && !this._acceptsFilter(item))
            return false;

        IList<Item?> items = this._itemsAccessor();
        int capacity = this.GetCapacity();

        foreach (Item? existing in items)
        {
            if (existing is null)
                return true;
            if (existing.canStackWith(item) && existing.Stack < existing.maximumStackSize())
                return true;
        }

        return items.Count < capacity;
    }

    public IList<Item?> GetItems() => this._itemsAccessor();

    public Item? AddItem(Item item) => this._addItemHandler(item);

    public void ConsolidateAndSort()
    {
        IList<Item?> items = this._itemsAccessor();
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
    }

    public void ClearEmptySlots()
    {
        IList<Item?> items = this._itemsAccessor();
        if (items is StardewValley.Inventories.Inventory inv)
        {
            inv.RemoveEmptySlots();
        }
    }

    /// <summary>Factory helper wrapping a Stardew Valley Auto-Grabber held chest.</summary>
    public static SpecialContainerAdapter ForAutoGrabber(string stableId, StardewValley.Object machine, Chest heldChest, GameLocation location, Point tile)
    {
        return new SpecialContainerAdapter(
            stableId,
            StorageContainerKind.Special,
            location,
            tile,
            () => heldChest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),
            () => Math.Max(0, heldChest.GetActualCapacity()),
            () => location.Objects.TryGetValue(tile.ToVector2(), out var current) && ReferenceEquals(current, machine),
            item => heldChest.addItem(item)
        );
    }

    /// <summary>Factory helper wrapping the current player's backpack when enabled in config.</summary>
    public static SpecialContainerAdapter ForPlayerInventory(Farmer player)
    {
        return new SpecialContainerAdapter(
            $"player:{player.UniqueMultiplayerID}",
            StorageContainerKind.PlayerInventory,
            player.currentLocation,
            player.TilePoint,
            () => player.Items,
            () => player.MaxItems,
            () => Context.IsWorldReady,
            item => player.addItemToInventory(item)
        );
    }
}
