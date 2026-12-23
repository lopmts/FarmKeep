using FarmKeep.Models;

namespace FarmKeep.Core;

/// <summary>Maintains the cached snapshot of discovered containers indexed by stable ID.</summary>
public sealed class StorageRegistry
{
    private readonly Dictionary<string, StorageContainer> _byId = new(StringComparer.Ordinal);
    private List<StorageContainer> _ordered = new();

    public IReadOnlyList<StorageContainer> All => this._ordered;

    public void ReplaceAll(IEnumerable<StorageContainer> containers)
    {
        this._byId.Clear();
        this._ordered = new List<StorageContainer>();

        foreach (StorageContainer container in containers)
        {
            if (this._byId.ContainsKey(container.StableId))
                continue;

            this._byId[container.StableId] = container;
            this._ordered.Add(container);
        }
    }

    public bool TryGet(string stableId, out StorageContainer? container)
    {
        if (this._byId.TryGetValue(stableId, out StorageContainer? found))
        {
            if (found.Adapter.IsAccessible())
            {
                container = found;
                return true;
            }
            // Invalidate stale container reference safely.
            this._byId.Remove(stableId);
            this._ordered.Remove(found);
        }

        container = null;
        return false;
    }

    public IReadOnlyList<StorageContainer> FilterByScope(SidebarScope scope) => scope switch
    {
        SidebarScope.Chests => this._ordered.Where(c => c.Kind is StorageContainerKind.Chest or StorageContainerKind.BigChest or StorageContainerKind.JunimoChest).ToList(),
        SidebarScope.Refrigerators => this._ordered.Where(c => c.Kind is StorageContainerKind.Refrigerator or StorageContainerKind.MiniFridge).ToList(),
        SidebarScope.OtherContainers => this._ordered.Where(c => c.Kind is StorageContainerKind.Special or StorageContainerKind.PlayerInventory).ToList(),
        SidebarScope.Farmhouse => this._ordered.Where(c => c.LocationGroup == "Farmhouse").ToList(),
        SidebarScope.Barn => this._ordered.Where(c => c.LocationGroup == "Barn").ToList(),
        SidebarScope.Coop => this._ordered.Where(c => c.LocationGroup == "Coop").ToList(),
        SidebarScope.Shed => this._ordered.Where(c => c.LocationGroup == "Shed").ToList(),
        SidebarScope.Farm => this._ordered.Where(c => c.LocationGroup == "Farm").ToList(),
        SidebarScope.OtherLocations => this._ordered.Where(c => c.LocationGroup == "Other").ToList(),
        SidebarScope.Favorites => this._ordered.Where(c => c.Metadata.IsFavorite).ToList(),
        _ => this._ordered
    };

    public void Clear()
    {
        this._byId.Clear();
        this._ordered.Clear();
    }
}
