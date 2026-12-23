using StardewValley;
using StardewValley.Tools;
using FarmKeep.Models;
using FarmKeep.Services;

namespace FarmKeep.Core;

/// <summary>Aggregates live container contents into a virtual global view without duplicating Item instances.</summary>
public sealed class ItemAggregator
{
    private readonly LocalizationService _i18n;

    public ItemAggregator(LocalizationService i18n)
    {
        this._i18n = i18n;
    }

    public List<StoredItem> Aggregate(IEnumerable<StorageContainer> containers)
    {
        var groups = new Dictionary<string, StoredItem>(StringComparer.Ordinal);
        var compatibilityBuckets = new Dictionary<string, List<StoredItem>>(StringComparer.Ordinal);

        foreach (StorageContainer container in containers)
        {
            if (!container.Adapter.IsAccessible())
                continue;

            IList<Item?> liveItems = container.GetLiveItems();
            foreach (Item? item in liveItems)
            {
                if (item is null || item.Stack <= 0)
                    continue;

                string baseKey = $"{item.QualifiedItemId}#{item.Quality}";
                if (!compatibilityBuckets.TryGetValue(baseKey, out List<StoredItem>? bucket))
                {
                    bucket = new List<StoredItem>();
                    compatibilityBuckets[baseKey] = bucket;
                }

                // Never merge two items that Stardew Valley considers non-stack-compatible (e.g., dyed clothing, flavored goods, metadata).
                StoredItem? targetGroup = bucket.FirstOrDefault(g => g.SampleItem.canStackWith(item));
                if (targetGroup is null)
                {
                    string groupKey = $"{baseKey}#{bucket.Count}";
                    StorageCategory category = ClassifyItem(item);
                    targetGroup = new StoredItem
                    {
                        GroupKey = groupKey,
                        QualifiedItemId = item.QualifiedItemId,
                        DisplayName = item.DisplayName,
                        Quality = item.Quality,
                        Category = category,
                        CategoryDisplayName = this._i18n.GetCategoryName(category),
                        ContextTags = new HashSet<string>(item.GetContextTags(), StringComparer.OrdinalIgnoreCase),
                        SampleItem = item,
                        LastAccessedUnixMs = container.Metadata.LastAccessedUnixMs
                    };

                    bucket.Add(targetGroup);
                    groups[groupKey] = targetGroup;
                }
                else
                {
                    targetGroup.LastAccessedUnixMs = Math.Max(targetGroup.LastAccessedUnixMs, container.Metadata.LastAccessedUnixMs);
                }

                targetGroup.TotalQuantity += item.Stack;

                ItemLocation? loc = targetGroup.Locations.FirstOrDefault(l => l.ContainerId == container.StableId);
                if (loc is null)
                {
                    loc = new ItemLocation
                    {
                        ContainerId = container.StableId,
                        ContainerName = container.DisplayName,
                        ContainerKind = container.Kind,
                        LocationName = container.LocationName,
                        LocationDisplayName = container.LocationDisplayName,
                        TileLocation = container.TileLocation,
                        Quantity = item.Stack,
                        StackCount = 1,
                        IsFavorite = container.Metadata.IsFavorite
                    };
                    targetGroup.Locations.Add(loc);
                }
                else
                {
                    loc.Quantity += item.Stack;
                    loc.StackCount++;
                }
            }
        }

        return groups.Values.ToList();
    }

    public static StorageCategory ClassifyItem(Item item)
    {
        if (item is MeleeWeapon or Slingshot)
            return StorageCategory.Weapons;

        if (item is Tool)
            return StorageCategory.Tools;

        return item.Category switch
        {
            StardewValley.Object.buildingResources => StorageCategory.Resources,
            StardewValley.Object.GemCategory or StardewValley.Object.mineralsCategory or StardewValley.Object.metalResources => StorageCategory.Minerals,
            StardewValley.Object.FishCategory => StorageCategory.Fish,
            StardewValley.Object.VegetableCategory or StardewValley.Object.FruitsCategory or StardewValley.Object.flowersCategory => StorageCategory.Crops,
            StardewValley.Object.GreensCategory => StorageCategory.Forage,
            StardewValley.Object.artisanGoodsCategory => StorageCategory.Artisan,
            StardewValley.Object.CookingCategory or StardewValley.Object.ingredientsCategory => StorageCategory.Cooking,
            StardewValley.Object.MilkCategory or StardewValley.Object.EggCategory or StardewValley.Object.meatCategory => StorageCategory.Animal,
            StardewValley.Object.SeedsCategory => StorageCategory.Seeds,
            _ => ClassifyByContextTags(item)
        };
    }

    private static StorageCategory ClassifyByContextTags(Item item)
    {
        if (item.HasContextTag("wood_item") || item.HasContextTag("stone_item") || item.HasContextTag("fiber_item"))
            return StorageCategory.Resources;
        if (item.HasContextTag("forage_item"))
            return StorageCategory.Forage;
        if (item.HasContextTag("cooking_ingredient"))
            return StorageCategory.Cooking;
        if (item.HasContextTag("artisan_item"))
            return StorageCategory.Artisan;
        return StorageCategory.Other;
    }
}
