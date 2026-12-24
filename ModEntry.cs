using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using FarmKeep.Config;
using FarmKeep.Core;
using FarmKeep.Services;
using FarmKeep.UI;

namespace FarmKeep;

/// <summary>SMAPI entry point for FarmKeep (Matias.FarmKeep).</summary>
public sealed class ModEntry : Mod
{
    private IModHelper _helper = null!;
    private ModConfig _config = new();
    private LocalizationService _i18n = null!;
    private StoragePersistenceService _persistence = null!;
    private StorageManager _manager = null!;

    public override void Entry(IModHelper helper)
    {
        this._helper = helper;
        this._config = helper.ReadConfig<ModConfig>();
        this._config.Validate();

        this._i18n = new LocalizationService(helper.Translation);
        var notifications = new NotificationService(() => this._config);
        this._persistence = new StoragePersistenceService(helper.Data, this.Monitor, this._i18n);
        var discovery = new ContainerDiscoveryService(this._persistence, this._i18n, this.Monitor);
        var registry = new StorageRegistry();
        var aggregator = new ItemAggregator(this._i18n);
        var search = new InventorySearchService();
        var transfer = new TransferService(registry, this._i18n, this.Monitor);
        var scanner = new StorageScanner(discovery, registry, this._i18n, this.Monitor);

        this._manager = new StorageManager(
            scanner,
            registry,
            aggregator,
            search,
            transfer,
            this._persistence,
            notifications,
            this._i18n,
            helper,
            this.Monitor,
            this.ModManifest.UniqueID,
            this._config);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.Saving += this.OnSaving;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.World.ObjectListChanged += this.OnWorldChanged;
        helper.Events.World.BuildingListChanged += this.OnWorldChanged;
        helper.Events.Multiplayer.ModMessageReceived += this.OnModMessageReceived;

        this.Monitor.Log(this._i18n.Get("log.mod_loaded", new { key = this._config.ToggleKey }), LogLevel.Info);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.Monitor.Log($"Initialized {this.ModManifest.Name} v{this.ModManifest.Version}", LogLevel.Trace);
        this.RegisterGenericModConfigMenu();
    }

    private void RegisterGenericModConfigMenu()
    {
        var configMenu = this._helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu is null)
            return;

        configMenu.Register(
            this.ModManifest,
            reset: () =>
            {
                this._config = new ModConfig();
                this._config.Validate();
            },
            save: () =>
            {
                this._config.Validate();
                this._manager.UpdateConfig(this._config);
            });

        configMenu.AddSectionTitle(this.ModManifest, () => "FarmKeep");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.Enabled,
            value => this._config.Enabled = value,
            () => "Enabled");

        configMenu.AddKeybind(
            this.ModManifest,
            () => this._config.ToggleKey,
            value => this._config.ToggleKey = value,
            () => "Toggle key");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.OpenOnStartup,
            value => this._config.OpenOnStartup = value,
            () => "Open when a save is loaded");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.ShowItemIcons,
            value => this._config.ShowItemIcons = value,
            () => "Show item icons");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.ShowTotalQuantity,
            value => this._config.ShowTotalQuantity = value,
            () => "Show total quantities");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.ShowItemDetails,
            value => this._config.ShowItemDetails = value,
            () => "Show item details");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.IncludeRefrigerators,
            value => this._config.IncludeRefrigerators = value,
            () => "Include refrigerators");

        configMenu.AddBoolOption(
            this.ModManifest,
            () => this._config.IncludeSpecialContainers,
            value => this._config.IncludeSpecialContainers = value,
            () => "Include special containers");

        configMenu.AddNumberOption(
            this.ModManifest,
            () => this._config.ItemsPerPage,
            value => this._config.ItemsPerPage = value,
            () => "Items per page",
            min: 12,
            max: 120,
            interval: 12);

        configMenu.AddNumberOption(
            this.ModManifest,
            () => this._config.ScanIntervalTicks,
            value => this._config.ScanIntervalTicks = value,
            () => "Scan interval",
            min: 30,
            max: 3600,
            interval: 30);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this._persistence.Load();
        this._manager.RefreshNow();

        if (this._config.OpenOnStartup && this._config.Enabled && Context.IsPlayerFree)
            Game1.activeClickableMenu = new StorageMenu(this._manager, this._i18n, this._helper.DirectoryPath);
    }

    private void OnSaving(object? sender, SavingEventArgs e)
    {
        this._persistence.Save();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this._persistence.ClearCache();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !this._config.Enabled)
            return;

        this._manager.OnUpdateTicked();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !this._config.Enabled)
            return;

        if (e.Button != this._config.ToggleKey)
            return;

        if (Game1.activeClickableMenu is StorageMenu)
        {
            Game1.exitActiveMenu();
            this.Monitor.Log("FarmKeep menu closed.", LogLevel.Trace);
            return;
        }

        if (!Context.IsPlayerFree)
            return;

        this._manager.RefreshNow();
        try
        {
            Game1.activeClickableMenu = new StorageMenu(this._manager, this._i18n, this._helper.DirectoryPath);
            this.Monitor.Log("FarmKeep menu opened.", LogLevel.Trace);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Could not open FarmKeep menu: {ex}", LogLevel.Error);
        }
    }

    private void OnWorldChanged(object? sender, EventArgs e)
    {
        if (this._config.RefreshAfterContainerChange)
            this._manager.MarkDirty();
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != this.ModManifest.UniqueID)
            return;

        if (e.Type == TransferService.TransferRequestMessageType && Context.IsMainPlayer)
        {
            var req = e.ReadAs<TransferRequestMessage>();
            this._manager.HandleMultiplayerRequest(e.FromPlayerID, req);
        }
        else if (e.Type == TransferService.TransferResponseMessageType)
        {
            var res = e.ReadAs<TransferResponseMessage>();
            this._manager.HandleMultiplayerResponse(res);
        }
    }

    public interface IGenericModConfigMenuApi
    {
        void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);
        void AddSectionTitle(IManifest mod, Func<string> text, Func<string>? tooltip = null);
        void AddBoolOption(IManifest mod, Func<bool> getValue, Action<bool> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
        void AddKeybind(IManifest mod, Func<SButton> getValue, Action<SButton> setValue, Func<string> name, Func<string>? tooltip = null, string? fieldId = null);
        void AddNumberOption(
            IManifest mod,
            Func<int> getValue,
            Action<int> setValue,
            Func<string> name,
            Func<string>? tooltip = null,
            int? min = null,
            int? max = null,
            int? interval = null,
            Func<int, string>? formatValue = null,
            string? fieldId = null);
        void AddNumberOption(
            IManifest mod,
            Func<float> getValue,
            Action<float> setValue,
            Func<string> name,
            Func<string>? tooltip = null,
            float? min = null,
            float? max = null,
            float? interval = null,
            Func<float, string>? formatValue = null,
            string? fieldId = null);
    }
}
