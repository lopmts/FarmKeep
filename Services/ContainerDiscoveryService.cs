using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Objects;
using FarmKeep.Adapters;
using FarmKeep.Config;
using FarmKeep.Models;

namespace FarmKeep.Services;

/// <summary>Discovers storage containers across Stardew Valley 1.6 locations using Utility.ForEachLocation.</summary>
public sealed class ContainerDiscoveryService
{
    private readonly StoragePersistenceService _persistence;
    private readonly LocalizationService _i18n;
    private readonly IMonitor _monitor;

    public ContainerDiscoveryService(
        StoragePersistenceService persistence,
        LocalizationService i18n,
        IMonitor monitor)
    {
        this._persistence = persistence;
        this._i18n = i18n;
        this._monitor = monitor;
    }

    public List<StorageContainer> DiscoverAll(ModConfig config)
    {
        var results = new List<StorageContainer>();
        var seenGlobalIds = new HashSet<string>(StringComparer.Ordinal);

        Utility.ForEachLocation(location =>
        {
            if (location is null)
                return true;

            if (!this.ShouldScanLocation(location, config))
                return true;

            string locGroup = ResolveLocationGroup(location);
            string locDisplay = string.IsNullOrWhiteSpace(location.DisplayName) ? location.NameOrUniqueName : location.DisplayName;

            // 1. Main Farmhouse or Island Farmhouse refrigerator.
            if (config.IncludeRefrigerators)
            {
                if (location is FarmHouse farmHouse)
                {
                    Chest? fridge = farmHouse.GetFridge();
                    if (fridge is not null)
                    {
                        string stableId = $"fridge:{location.NameOrUniqueName}";
                        var adapter = new RefrigeratorStorageAdapter(stableId, fridge, location, farmHouse.fridgePosition, isMainFridge: true);
                        results.Add(this.BuildContainer(
                            stableId,
                            this._i18n.GetContainerTypeName(StorageContainerKind.Refrigerator),
                            StorageContainerKind.Refrigerator,
                            location.NameOrUniqueName,
                            locDisplay,
                            locGroup,
                            farmHouse.fridgePosition,
                            adapter,
                            fridge.GlobalInventoryId));
                    }
                }
                else if (location is IslandFarmHouse islandHouse && islandHouse.fridge.Value is Chest islandFridge)
                {
                    string stableId = $"fridge:{location.NameOrUniqueName}";
                    var adapter = new RefrigeratorStorageAdapter(stableId, islandFridge, location, islandHouse.fridgePosition, isMainFridge: true);
                    results.Add(this.BuildContainer(
                        stableId,
                        this._i18n.GetContainerTypeName(StorageContainerKind.Refrigerator),
                        StorageContainerKind.Refrigerator,
                        location.NameOrUniqueName,
                        locDisplay,
                        locGroup,
                        islandHouse.fridgePosition,
                        adapter,
                        islandFridge.GlobalInventoryId));
                }
            }

            // 2. Placed objects inside the location (Chests, Big Chests, Junimo Chests, Mini-Fridges, Auto-Grabbers).
            foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
            {
                Point tile = pair.Key.ToPoint();
                StardewValley.Object obj = pair.Value;

                if (obj is Chest chest)
                {
                    this.TryAddChest(chest, location, locDisplay, locGroup, tile, config, seenGlobalIds, results);
                }
                else if (config.IncludeSpecialContainers && obj.QualifiedItemId == "(BC)165" && obj.heldObject.Value is Chest grabberChest)
                {
                    // Auto-Grabber machine stores harvested items in its heldObject Chest.
                    string stableId = $"autograbber:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
                    var adapter = SpecialContainerAdapter.ForAutoGrabber(stableId, obj, grabberChest, location, tile);
                    results.Add(this.BuildContainer(
                        stableId,
                        obj.DisplayName,
                        StorageContainerKind.Special,
                        location.NameOrUniqueName,
                        locDisplay,
                        locGroup,
                        tile,
                        adapter,
                        null));
                }
            }

            return true;
        }, includeInteriors: true, includeGenerated: false);

        if (config.IncludePlayerInventory && Context.IsWorldReady)
        {
            var playerAdapter = SpecialContainerAdapter.ForPlayerInventory(Game1.player);
            results.Add(this.BuildContainer(
                playerAdapter.StableId,
                this._i18n.GetContainerTypeName(StorageContainerKind.PlayerInventory),
                StorageContainerKind.PlayerInventory,
                Game1.player.currentLocation?.NameOrUniqueName ?? "Farm",
                Game1.player.currentLocation?.DisplayName ?? "Farm",
                "Other",
                Game1.player.TilePoint,
                playerAdapter,
                null));
        }

        return results;
    }

    private void TryAddChest(
        Chest chest,
        GameLocation location,
        string locDisplay,
        string locGroup,
        Point tile,
        ModConfig config,
        HashSet<string> seenGlobalIds,
        List<StorageContainer> results)
    {
        if (!chest.playerChest.Value && chest.SpecialChestType == Chest.SpecialChestTypes.None)
            return;

        // Avoid double-counting linked GlobalInventoryId chests (e.g., Junimo Chests).
        if (!string.IsNullOrEmpty(chest.GlobalInventoryId))
        {
            if (!config.IncludeSpecialContainers)
                return;
            if (!seenGlobalIds.Add(chest.GlobalInventoryId))
                return;
        }

        if (chest.SpecialChestType == Chest.SpecialChestTypes.MiniShippingBin && !config.IncludeSpecialContainers)
            return;

        bool isMiniFridge = chest.QualifiedItemId == "(BC)216";
        if (isMiniFridge && !config.IncludeRefrigerators)
            return;

        StorageContainerKind kind;
        IStorageAdapter adapter;
        string stableId;

        if (isMiniFridge)
        {
            kind = StorageContainerKind.MiniFridge;
            stableId = $"minifridge:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            adapter = new RefrigeratorStorageAdapter(stableId, chest, location, tile, isMainFridge: false);
        }
        else if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest || chest.GlobalInventoryId == "JunimoChests")
        {
            kind = StorageContainerKind.JunimoChest;
            stableId = $"global:{chest.GlobalInventoryId ?? "JunimoChests"}";
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else if (chest.SpecialChestType == Chest.SpecialChestTypes.BigChest || chest.QualifiedItemId is "(BC)BigChest" or "(BC)BigStoneChest")
        {
            kind = StorageContainerKind.BigChest;
            stableId = $"chest:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else if (chest.SpecialChestType != Chest.SpecialChestTypes.None)
        {
            kind = StorageContainerKind.Special;
            stableId = $"special:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else
        {
            kind = StorageContainerKind.Chest;
            stableId = $"chest:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }

        string defaultName = !string.IsNullOrWhiteSpace(chest.Name) && chest.Name != "Chest"
            ? chest.Name
            : $"{this._i18n.GetContainerTypeName(kind)} ({tile.X}, {tile.Y})";

        results.Add(this.BuildContainer(
            stableId,
            defaultName,
            kind,
            location.NameOrUniqueName,
            locDisplay,
            locGroup,
            tile,
            adapter,
            chest.GlobalInventoryId));
    }

    private StorageContainer BuildContainer(
        string stableId,
        string defaultName,
        StorageContainerKind kind,
        string locationName,
        string locationDisplayName,
        string locationGroup,
        Point tile,
        IStorageAdapter adapter,
        string? globalInventoryId)
    {
        IList<Item?> items = adapter.GetItems();
        int occupied = 0;
        var uniqueIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (Item? item in items)
        {
            if (item is null || item.Stack <= 0)
                continue;
            occupied++;
            uniqueIds.Add($"{item.QualifiedItemId}#{item.Quality}");
        }

        ContainerMetadata metadata = this._persistence.GetOrCreate(stableId);

        return new StorageContainer
        {
            StableId = stableId,
            DefaultName = defaultName,
            Kind = kind,
            LocationName = locationName,
            LocationDisplayName = locationDisplayName,
            LocationGroup = locationGroup,
            TileLocation = tile,
            Capacity = adapter.GetCapacity(),
            OccupiedSlots = occupied,
            UniqueItemCount = uniqueIds.Count,
            IsGlobalInventory = !string.IsNullOrEmpty(globalInventoryId),
            GlobalInventoryId = globalInventoryId,
            Metadata = metadata,
            Adapter = adapter
        };
    }

    private bool ShouldScanLocation(GameLocation location, ModConfig config)
    {
        if (location is Farm)
            return config.ScanFarmLocations;

        if (location is FarmHouse or IslandFarmHouse)
            return config.ScanFarmhouse;

        if (location.ParentBuilding is Building)
            return config.ScanFarmBuildings;

        return config.ScanOtherLocations;
    }

    private static string ResolveLocationGroup(GameLocation location)
    {
        if (location is FarmHouse or IslandFarmHouse)
            return "Farmhouse";

        if (location is Farm)
            return "Farm";

        string name = location.ParentBuilding?.buildingType.Value ?? location.NameOrUniqueName;
        if (name.Contains("Barn", StringComparison.OrdinalIgnoreCase))
            return "Barn";
        if (name.Contains("Coop", StringComparison.OrdinalIgnoreCase))
            return "Coop";
        if (name.Contains("Shed", StringComparison.OrdinalIgnoreCase))
            return "Shed";

        return "Other";
    }
}
