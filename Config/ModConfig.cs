using StardewModdingAPI;

namespace FarmKeep.Config;

/// <summary>Persistent mod configuration saved to config.json.</summary>
public sealed class ModConfig
{
    // General
    public bool Enabled { get; set; } = true;
    public SButton ToggleKey { get; set; } = SButton.K;
    public bool OpenOnStartup { get; set; } = false;
    public bool ShowNotifications { get; set; } = true;
    public bool ConfirmBulkTransfers { get; set; } = true;

    // Storage discovery
    public bool ScanFarmLocations { get; set; } = true;
    public bool ScanFarmBuildings { get; set; } = true;
    public bool ScanFarmhouse { get; set; } = true;
    public bool ScanOtherLocations { get; set; } = false;
    public bool IncludeRefrigerators { get; set; } = true;
    public bool IncludeSpecialContainers { get; set; } = true;
    public bool IncludePlayerInventory { get; set; } = false;

    // Interface
    public bool ShowItemIcons { get; set; } = true;
    public bool ShowTotalQuantity { get; set; } = true;
    public bool ShowContainerLocations { get; set; } = true;
    public bool ShowItemDetails { get; set; } = true;
    public bool CompactMode { get; set; } = false;
    public int ItemsPerPage { get; set; } = 48;
    public float MenuScale { get; set; } = 1.0f;

    // Performance
    public int ScanIntervalTicks { get; set; } = 120;
    public bool RefreshAfterTransfer { get; set; } = true;
    public bool RefreshAfterContainerChange { get; set; } = true;

    /// <summary>Clamp numeric configuration values to safe operational bounds.</summary>
    public void Validate()
    {
        if (this.ToggleKey == SButton.None)
            this.ToggleKey = SButton.K;

        this.ItemsPerPage = Math.Clamp(this.ItemsPerPage, 12, 120);
        this.MenuScale = Math.Clamp(this.MenuScale, 0.75f, 1.35f);
        this.ScanIntervalTicks = Math.Clamp(this.ScanIntervalTicks, 30, 3600);
    }
}
