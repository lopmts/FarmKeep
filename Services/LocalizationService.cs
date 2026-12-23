using StardewModdingAPI;
using FarmKeep.Models;

namespace FarmKeep.Services;

/// <summary>Wraps SMAPI's translation helper with typed helpers following the game's active locale.</summary>
public sealed class LocalizationService
{
    private readonly ITranslationHelper _translations;

    public LocalizationService(ITranslationHelper translations)
    {
        this._translations = translations;
    }

    public string Get(string key) => this._translations.Get(key).ToString();

    public string Get(string key, object tokens) => this._translations.Get(key, tokens).ToString();

    public string GetCategoryName(StorageCategory category) => category switch
    {
        StorageCategory.All => this.Get("category.all"),
        StorageCategory.Resources => this.Get("category.resources"),
        StorageCategory.Minerals => this.Get("category.minerals"),
        StorageCategory.Fish => this.Get("category.fish"),
        StorageCategory.Crops => this.Get("category.crops"),
        StorageCategory.Forage => this.Get("category.forage"),
        StorageCategory.Artisan => this.Get("category.artisan"),
        StorageCategory.Cooking => this.Get("category.cooking"),
        StorageCategory.Animal => this.Get("category.animal"),
        StorageCategory.Weapons => this.Get("category.weapons"),
        StorageCategory.Tools => this.Get("category.tools"),
        StorageCategory.Seeds => this.Get("category.seeds"),
        _ => this.Get("category.other")
    };

    public string GetContainerTypeName(StorageContainerKind kind) => kind switch
    {
        StorageContainerKind.Chest => this.Get("container_type.chest"),
        StorageContainerKind.BigChest => this.Get("container_type.big_chest"),
        StorageContainerKind.Refrigerator => this.Get("container_type.refrigerator"),
        StorageContainerKind.MiniFridge => this.Get("container_type.mini_fridge"),
        StorageContainerKind.JunimoChest => this.Get("container_type.junimo_chest"),
        StorageContainerKind.PlayerInventory => this.Get("container_type.player"),
        _ => this.Get("container_type.special")
    };

    public string GetQualityName(int quality) => quality switch
    {
        1 => this.Get("quality.silver"),
        2 => this.Get("quality.gold"),
        4 => this.Get("quality.iridium"),
        _ => this.Get("quality.normal")
    };

    public string GetSortName(InventorySortMode mode) => mode switch
    {
        InventorySortMode.NameAsc => this.Get("sort.name_asc"),
        InventorySortMode.QuantityDesc => this.Get("sort.qty_desc"),
        InventorySortMode.QuantityAsc => this.Get("sort.qty_asc"),
        InventorySortMode.Category => this.Get("sort.category"),
        InventorySortMode.ContainersDesc => this.Get("sort.containers_desc"),
        InventorySortMode.RecentlyAccessed => this.Get("sort.recent"),
        _ => this.Get("sort.name_asc")
    };
}
