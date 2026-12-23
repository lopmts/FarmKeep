namespace FarmKeep.Models;

/// <summary>High-level item category used for filtering and organization.</summary>
public enum StorageCategory
{
    All,
    Resources,
    Minerals,
    Fish,
    Crops,
    Forage,
    Artisan,
    Cooking,
    Animal,
    Weapons,
    Tools,
    Seeds,
    Other
}

/// <summary>Logical type of a discovered storage container.</summary>
public enum StorageContainerKind
{
    Chest,
    BigChest,
    Refrigerator,
    MiniFridge,
    JunimoChest,
    Special,
    PlayerInventory
}

/// <summary>Sidebar navigation scope filtering containers and items.</summary>
public enum SidebarScope
{
    AllStorage,
    AllItems,
    Chests,
    Refrigerators,
    OtherContainers,
    Farmhouse,
    Barn,
    Coop,
    Shed,
    Farm,
    OtherLocations,
    Favorites
}

/// <summary>Sorting mode for aggregated inventory items.</summary>
public enum InventorySortMode
{
    NameAsc,
    QuantityDesc,
    QuantityAsc,
    Category,
    ContainersDesc,
    RecentlyAccessed
}
