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
    public const string ModDataIdKey = "Matias.FarmKeep/ContainerId";

    private static readonly HashSet<string> DefaultChestNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Chest",
        "Big Chest",
        "Stone Chest",
        "Big Stone Chest",
        "Mini-Fridge",
        "Junimo Chest"
    };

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
        var seenIds = new HashSet<string>(StringComparer.Ordinal);

        if (!Context.IsWorldReady)
            return results;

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
                try
                {
                    if (location is FarmHouse farmHouse)
                    {
                        Chest? fridge = farmHouse.GetFridge();
                        if (fridge is not null)
                        {
                            string legacyId = $"fridge:{location.NameOrUniqueName}";
                            string stableId = this.ResolveStableId(fridge, StorageContainerKind.Refrigerator, legacyId, seenIds);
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
                        string legacyId = $"fridge:{location.NameOrUniqueName}";
                        string stableId = this.ResolveStableId(islandFridge, StorageContainerKind.Refrigerator, legacyId, seenIds);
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
                catch (Exception ex)
                {
                    this._monitor.Log($"Failed to read fridge at {location.NameOrUniqueName}: {ex.Message}", LogLevel.Warn);
                }
            }

            // 2. Placed objects inside the location (Chests, Big Chests, Junimo Chests, Mini-Fridges, Auto-Grabbers).
            foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.Objects.Pairs)
            {
                Point tile = pair.Key.ToPoint();
                StardewValley.Object obj = pair.Value;

                try
                {
                    if (obj is Chest chest)
                    {
                        this.TryAddChest(chest, location, locDisplay, locGroup, tile, config, seenGlobalIds, seenIds, results);
                    }
                    else if (config.IncludeSpecialContainers && obj.QualifiedItemId == "(BC)165" && obj.heldObject.Value is Chest grabberChest)
                    {
                        string legacyId = $"autograbber:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
                        string stableId = this.ResolveStableId(obj, StorageContainerKind.Special, legacyId, seenIds);
                        var adapter = SpecialContainerAdapter.ForAutoGrabber(stableId, obj, grabberChest, location, tile);
                        results.Add(this.BuildContainer(
                            stableId,
                            $"{obj.DisplayName} ({tile.X}, {tile.Y})",
                            StorageContainerKind.Special,
                            location.NameOrUniqueName,
                            locDisplay,
                            locGroup,
                            tile,
                            adapter,
                            null));
                    }
                }
                catch (Exception ex)
                {
                    this._monitor.Log($"Skipped container at {location.NameOrUniqueName} ({tile.X}, {tile.Y}): {ex.Message}", LogLevel.Warn);
                }
            }

            return true;
        }, includeInteriors: true, includeGenerated: false);

        if (config.IncludePlayerInventory && Context.IsWorldReady)
        {
            var playerAdapter = SpecialContainerAdapter.ForPlayerInventory(Game1.player);
            if (seenIds.Add(playerAdapter.StableId))
            {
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
        HashSet<string> seenIds,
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
            string legacyId = $"minifridge:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            stableId = this.ResolveStableId(chest, kind, legacyId, seenIds);
            adapter = new RefrigeratorStorageAdapter(stableId, chest, location, tile, isMainFridge: false);
        }
        else if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest || chest.GlobalInventoryId == "JunimoChests")
        {
            kind = StorageContainerKind.JunimoChest;
            stableId = $"global:{chest.GlobalInventoryId ?? "JunimoChests"}";
            if (!seenIds.Add(stableId))
                return;
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else if (chest.SpecialChestType == Chest.SpecialChestTypes.BigChest || chest.QualifiedItemId is "(BC)BigChest" or "(BC)BigStoneChest")
        {
            kind = StorageContainerKind.BigChest;
            string legacyId = $"chest:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            stableId = this.ResolveStableId(chest, kind, legacyId, seenIds);
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else if (chest.SpecialChestType != Chest.SpecialChestTypes.None)
        {
            kind = StorageContainerKind.Special;
            string legacyId = $"special:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            stableId = this.ResolveStableId(chest, kind, legacyId, seenIds);
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }
        else
        {
            kind = StorageContainerKind.Chest;
            string legacyId = $"chest:{location.NameOrUniqueName}:{tile.X},{tile.Y}";
            stableId = this.ResolveStableId(chest, kind, legacyId, seenIds);
            adapter = new ChestStorageAdapter(stableId, chest, location, tile, kind);
        }

        string defaultName = !string.IsNullOrWhiteSpace(chest.Name) && !DefaultChestNames.Contains(chest.Name)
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

    /// <summary>
    /// Reads persistent container ID from modData. Never reuses duplicate IDs.
    /// If missing, reuses an existing legacy ID only when confirmed in saved metadata;
    /// otherwise allocates a new sequential ID on the host (CH-0001, FR-0001, AG-0001).
    /// </summary>
    private string ResolveStableId(
        StardewValley.Object obj,
        StorageContainerKind kind,
        string legacyId,
        HashSet<string> seenIds)
    {
        if (obj.modData.TryGetValue(ModDataIdKey, out string? existingId)
            && !string.IsNullOrWhiteSpace(existingId)
            && seenIds.Add(existingId))
        {
            return existingId;
        }

        // Farmhands do not allocate new persistent IDs to avoid divergence with the host.
        if (!Context.IsMainPlayer)
        {
            seenIds.Add(legacyId);
            return legacyId;
        }

        string resolvedId;
        if (this._persistence.Exists(legacyId) && !seenIds.Contains(legacyId))
        {
            resolvedId = legacyId;
        }
        else
        {
            resolvedId = this._persistence.AllocateId(kind);
            while (seenIds.Contains(resolvedId) || this._persistence.Exists(resolvedId))
                resolvedId = this._persistence.AllocateId(kind);
        }

        obj.modData[ModDataIdKey] = resolvedId;
        seenIds.Add(resolvedId);
        return resolvedId;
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