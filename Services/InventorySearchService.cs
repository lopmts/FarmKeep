using FarmKeep.Models;

namespace FarmKeep.Services;

/// <summary>Filters and sorts aggregated items without rescanning world locations.</summary>
public sealed class InventorySearchService
{
    public IReadOnlyList<StoredItem> FilterAndSort(
        IEnumerable<StoredItem> items,
        string? searchQuery,
        StorageCategory category,
        InventorySortMode sortMode)
    {
        IEnumerable<StoredItem> query = items;

        if (category != StorageCategory.All)
            query = query.Where(item => item.Category == category);

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string trimmed = searchQuery.Trim();
            query = query.Where(item => Matches(item, trimmed));
        }

        query = sortMode switch
        {
            InventorySortMode.QuantityDesc => query
                .OrderByDescending(i => i.TotalQuantity)
                .ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase),
            InventorySortMode.QuantityAsc => query
                .OrderBy(i => i.TotalQuantity)
                .ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase),
            InventorySortMode.Category => query
                .OrderBy(i => i.CategoryDisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase),
            InventorySortMode.ContainersDesc => query
                .OrderByDescending(i => i.ContainerCount)
                .ThenByDescending(i => i.TotalQuantity),
            InventorySortMode.RecentlyAccessed => query
                .OrderByDescending(i => i.LastAccessedUnixMs)
                .ThenBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase),
            _ => query
                .OrderBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenByDescending(i => i.Quality)
        };

        return query.ToList();
    }

    private static bool Matches(StoredItem item, string term)
    {
        if (item.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase))
            return true;

        if (item.QualifiedItemId.Contains(term, StringComparison.OrdinalIgnoreCase))
            return true;

        if (item.CategoryDisplayName.Contains(term, StringComparison.OrdinalIgnoreCase))
            return true;

        return item.ContextTags.Any(tag => tag.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
