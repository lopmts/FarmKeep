using StardewModdingAPI;
using StardewValley;
using FarmKeep.Config;
using FarmKeep.Models;
using FarmKeep.Services;

namespace FarmKeep.Core;

/// <summary>Facade coordinating container discovery, aggregation, search, transfers, persistence, and multiplayer sync.</summary>
public sealed class StorageManager
{
    private readonly StorageScanner _scanner;
    private readonly StorageRegistry _registry;
    private readonly ItemAggregator _aggregator;
    private readonly InventorySearchService _search;
    private readonly TransferService _transfer;
    private readonly StoragePersistenceService _persistence;
    private readonly NotificationService _notifications;
    private readonly LocalizationService _i18n;
    private readonly IModHelper _helper;
    private readonly IMonitor _monitor;
    private readonly string _modId;

    private ModConfig _config;
    private List<StoredItem> _cachedItems = new();

    public event Action? StateChanged;

    public StorageManager(
        StorageScanner scanner,
        StorageRegistry registry,
        ItemAggregator aggregator,
        InventorySearchService search,
        TransferService transfer,
        StoragePersistenceService persistence,
        NotificationService notifications,
        LocalizationService i18n,
        IModHelper helper,
        IMonitor monitor,
        string modId,
        ModConfig config)
    {
        this._scanner = scanner;
        this._registry = registry;
        this._aggregator = aggregator;
        this._search = search;
        this._transfer = transfer;
        this._persistence = persistence;
        this._notifications = notifications;
        this._i18n = i18n;
        this._helper = helper;
        this._monitor = monitor;
        this._modId = modId;
        this._config = config;
    }

    public ModConfig Config => this._config;
    public IReadOnlyList<StorageContainer> Containers => this._registry.All;
    public IReadOnlyList<StoredItem> AllAggregatedItems => this._cachedItems;

    public void UpdateConfig(ModConfig config)
    {
        config.Validate();
        this._config = config;
        this._helper.WriteConfig(config);
        this.RefreshNow();
    }

    public void RefreshNow()
    {
        if (!Context.IsWorldReady)
            return;

        IReadOnlyList<StorageContainer> containers = this._scanner.ScanNow(this._config);
        this._cachedItems = this._aggregator.Aggregate(containers);
        this._monitor.Log(
            this._i18n.Get("log.scan_completed", new { count = containers.Count, items = this._cachedItems.Count }),
            LogLevel.Trace);
        this.StateChanged?.Invoke();
    }

    public void MarkDirty() => this._scanner.MarkDirty();

    public void OnUpdateTicked()
    {
        this._scanner.OnUpdateTicked(this._config);
    }

    public IReadOnlyList<StorageContainer> GetContainersForScope(SidebarScope scope)
        => this._registry.FilterByScope(scope);

    public IReadOnlyList<StoredItem> GetFilteredItems(
        SidebarScope scope,
        string? searchQuery,
        StorageCategory category,
        InventorySortMode sortMode)
    {
        IReadOnlyList<StorageContainer> scopedContainers = this._registry.FilterByScope(scope);
        List<StoredItem> items = scope is SidebarScope.AllStorage or SidebarScope.AllItems
            ? this._cachedItems
            : this._aggregator.Aggregate(scopedContainers);

        return this._search.FilterAndSort(items, searchQuery, category, sortMode);
    }

    public TransferResult RequestTransfer(
        string sourceId,
        string destId,
        StoredItem item,
        int quantity)
    {
        if (!Context.IsMainPlayer)
        {
            // Multiplayer farmhands delegate authoritative transfers to the host.
            var msg = new TransferRequestMessage
            {
                SourceContainerId = sourceId,
                DestinationContainerId = destId,
                QualifiedItemId = item.QualifiedItemId,
                Quality = item.Quality,
                RequestedQuantity = quantity,
                MoveAllInContainer = false
            };

            this._helper.Multiplayer.SendMessage(
                msg,
                TransferService.TransferRequestMessageType,
                modIDs: new[] { this._modId },
                playerIDs: new[] { Game1.MasterPlayer.UniqueMultiplayerID });

            this._notifications.ShowInfo(this._i18n.Get("ui.host_only_pending"));
            return new TransferResult { Success = true, Requested = quantity, Moved = 0 };
        }

        TransferResult result = this._transfer.TransferItem(
            sourceId,
            destId,
            item.QualifiedItemId,
            item.Quality,
            quantity,
            item.SampleItem);

        this.ReportTransferResult(result, item.DisplayName, destId);

        if (result.Success && this._config.RefreshAfterTransfer)
            this.RefreshNow();

        return result;
    }

    public TransferResult RequestBulkTransfer(
        string sourceId,
        string destId,
        StorageCategory? categoryFilter = null)
    {
        if (!Context.IsMainPlayer)
        {
            var msg = new TransferRequestMessage
            {
                SourceContainerId = sourceId,
                DestinationContainerId = destId,
                MoveAllInContainer = true,
                CategoryFilter = categoryFilter
            };

            this._helper.Multiplayer.SendMessage(
                msg,
                TransferService.TransferRequestMessageType,
                modIDs: new[] { this._modId },
                playerIDs: new[] { Game1.MasterPlayer.UniqueMultiplayerID });

            this._notifications.ShowInfo(this._i18n.Get("ui.host_only_pending"));
            return new TransferResult { Success = true };
        }

        TransferResult result = this._transfer.TransferBulk(sourceId, destId, categoryFilter);
        string destName = this._registry.TryGet(destId, out var dest) && dest is not null ? dest.DisplayName : destId;

        if (result.Success)
            this._notifications.ShowSuccess(this._i18n.Get("notify.bulk_completed", new { moved = result.Moved, stacks = result.StacksAffected, destination = destName }));
        else
            this._notifications.ShowWarning(this._i18n.Get("notify.transfer_failed", new { reason = result.ErrorMessage }));

        if (result.Success && this._config.RefreshAfterTransfer)
            this.RefreshNow();

        return result;
    }

    public void HandleMultiplayerRequest(long fromPlayerId, TransferRequestMessage req)
    {
        if (!Context.IsMainPlayer)
            return;

        this._monitor.Log(
            this._i18n.Get("log.mp_request_received", new { requestId = req.RequestId, playerId = fromPlayerId }),
            LogLevel.Debug);

        TransferResult result = req.MoveAllInContainer
            ? this._transfer.TransferBulk(req.SourceContainerId, req.DestinationContainerId, req.CategoryFilter)
            : this._transfer.TransferItem(req.SourceContainerId, req.DestinationContainerId, req.QualifiedItemId, req.Quality, req.RequestedQuantity);

        var response = new TransferResponseMessage
        {
            RequestId = req.RequestId,
            Success = result.Success,
            Requested = result.Requested,
            Moved = result.Moved,
            StacksAffected = result.StacksAffected,
            ErrorMessage = result.ErrorMessage
        };

        this._helper.Multiplayer.SendMessage(
            response,
            TransferService.TransferResponseMessageType,
            modIDs: new[] { this._modId },
            playerIDs: new[] { fromPlayerId });

        if (result.Success && this._config.RefreshAfterTransfer)
            this.RefreshNow();
    }

    public void SaveConfig()
    {
        this._helper.WriteConfig(this.Config);
        this.StateChanged?.Invoke();
    }

    public void HandleMultiplayerResponse(TransferResponseMessage res)
    {
        if (res.Success)
            this.RefreshNow();
        else
            this._notifications.ShowWarning(this._i18n.Get("notify.transfer_failed", new { reason = res.ErrorMessage }));
    }

    public void OrganizeContainer(string containerId)
    {
        if (!this._registry.TryGet(containerId, out StorageContainer? container) || container is null)
            return;

        int before = container.GetLiveItems().Count(i => i is not null);
        container.Adapter.ConsolidateAndSort();
        int after = container.GetLiveItems().Count(i => i is not null);
        int merged = Math.Max(0, before - after);

        this._notifications.ShowSuccess(this._i18n.Get("notify.organized", new { container = container.DisplayName, merged }));
        this.RefreshNow();
    }

    public void RenameContainer(string containerId, string newName)
    {
        ContainerMetadata meta = this._persistence.GetOrCreate(containerId);
        meta.CustomName = string.IsNullOrWhiteSpace(newName) ? null : newName.Trim();
        this._persistence.Update(meta);
        this._persistence.Save();
        this._notifications.ShowInfo(this._i18n.Get("notify.container_renamed", new { name = meta.CustomName ?? containerId }));
        this.RefreshNow();
    }

    public void ToggleFavorite(string containerId)
    {
        ContainerMetadata meta = this._persistence.GetOrCreate(containerId);
        meta.IsFavorite = !meta.IsFavorite;
        this._persistence.Update(meta);
        this._persistence.Save();
        this.RefreshNow();
    }

    public void SetContainerCategory(string containerId, StorageCategory? category, string? customLabel)
    {
        ContainerMetadata meta = this._persistence.GetOrCreate(containerId);
        meta.AssignedCategory = category;
        meta.CustomLabel = string.IsNullOrWhiteSpace(customLabel) ? null : customLabel.Trim();
        this._persistence.Update(meta);
        this._persistence.Save();
        this.RefreshNow();
    }

    public IReadOnlyList<StoredItem> FindDuplicates()
        => this._cachedItems.Where(i => i.ContainerCount > 1).OrderByDescending(i => i.ContainerCount).ThenByDescending(i => i.TotalQuantity).ToList();

    private void ReportTransferResult(TransferResult result, string itemName, string destId)
    {
        string destName = this._registry.TryGet(destId, out var dest) && dest is not null ? dest.DisplayName : destId;

        if (!result.Success)
            this._notifications.ShowWarning(this._i18n.Get("notify.transfer_failed", new { reason = result.ErrorMessage }));
        else if (result.IsPartial)
            this._notifications.ShowWarning(this._i18n.Get("notify.transfer_partial", new { moved = result.Moved, requested = result.Requested, item = itemName, destination = destName }));
        else
            this._notifications.ShowSuccess(this._i18n.Get("notify.transfer_completed", new { moved = result.Moved, item = itemName, destination = destName }));
    }

    /// <summary>Retira a quantidade selecionada do baú de origem e coloca na mochila do jogador.</summary>
    /// <summary>Retira a quantidade selecionada do baú de origem e coloca na mochila do jogador.</summary>
    /// <summary>Takes the selected quantity from the source container and puts it into the player's backpack.</summary>
    public TransferResult TakeToPlayer(string sourceContainerId, StoredItem item, int requestedQuantity)
    {
        if (requestedQuantity <= 0)
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = this._i18n.Get("ui.invalid_quantity") };

        if (!this._registry.TryGet(sourceContainerId, out StorageContainer? source) || source is null)
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = this._i18n.Get("ui.container_missing_error") };

        if (source.Kind == StorageContainerKind.PlayerInventory)
        {
            this._notifications.ShowWarning(this._i18n.Get("notify.item_already_in_backpack"));
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = this._i18n.Get("ui.already_in_backpack_error") };
        }

        if (!Context.IsMainPlayer)
        {
            string mpMsg = this._i18n.Get("notify.mp_take_unsupported");
            this._notifications.ShowWarning(mpMsg);
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = mpMsg };
        }

        if (Game1.player.freeSpotsInInventory() == 0 && !CanStackInPlayerInventory(item.SampleItem))
        {
            this._notifications.ShowWarning(this._i18n.Get("notify.backpack_full"));
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = this._i18n.Get("ui.backpack_full_error") };
        }

        IList<Item?> sourceItems = source.GetLiveItems();
        int remaining = requestedQuantity;
        int movedTotal = 0;
        int stacksAffected = 0;
        bool foundMatch = false;
        bool inventoryRejected = false;
        bool isStackable = item.SampleItem.maximumStackSize() > 1;

        for (int i = sourceItems.Count - 1; i >= 0 && remaining > 0; i--)
        {
            Item? candidate = sourceItems[i];
            if (candidate is null || candidate.Stack <= 0)
                continue;

            if (candidate.QualifiedItemId != item.QualifiedItemId || candidate.Quality != item.Quality)
                continue;

            if (isStackable && candidate.maximumStackSize() > 1 && !item.SampleItem.canStackWith(candidate))
                continue;

            foundMatch = true;

            int takeAmount = Math.Min(remaining, candidate.Stack);
            bool movingFullStack = takeAmount == candidate.Stack;

            Item toInsert = movingFullStack ? candidate : candidate.getOne();
            if (!movingFullStack)
                toInsert.Stack = takeAmount;

            Item? leftover = Game1.player.addItemToInventory(toInsert);
            int leftoverCount = leftover?.Stack ?? 0;
            int actualMoved = takeAmount - leftoverCount;

            if (actualMoved <= 0)
            {
                inventoryRejected = true;
                break;
            }

            if (movingFullStack)
                sourceItems[i] = (leftover is null || leftover.Stack <= 0) ? null : leftover;
            else
            {
                candidate.Stack -= actualMoved;
                if (candidate.Stack <= 0)
                    sourceItems[i] = null;
            }

            movedTotal += actualMoved;
            remaining -= actualMoved;
            stacksAffected++;
        }

        if (!foundMatch)
        {
            string missingMsg = this._i18n.Get("ui.item_missing_error");
            this._notifications.ShowWarning(missingMsg);
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = missingMsg };
        }

        if (movedTotal == 0)
        {
            string reason = inventoryRejected
                ? this._i18n.Get("notify.backpack_full")
                : this._i18n.Get("notify.take_failed");
            this._notifications.ShowWarning(reason);
            return new TransferResult { Success = false, Requested = requestedQuantity, ErrorMessage = reason };
        }

        source.Adapter.ClearEmptySlots();
        source.Metadata.LastAccessedUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        if (movedTotal < requestedQuantity)
            this._notifications.ShowWarning(this._i18n.Get("notify.item_taken_partial", new { moved = movedTotal, requested = requestedQuantity, item = item.DisplayName }));
        else
            this._notifications.ShowSuccess(this._i18n.Get("notify.item_taken", new { moved = movedTotal, item = item.DisplayName }));

        if (this._config.RefreshAfterTransfer)
            this.RefreshNow();

        return new TransferResult
        {
            Success = true,
            Requested = requestedQuantity,
            Moved = movedTotal,
            StacksAffected = stacksAffected
        };
    }

    private static bool CanStackInPlayerInventory(Item sample)
    {
        foreach (Item? invItem in Game1.player.Items)
        {
            if (invItem is not null && invItem.canStackWith(sample) && invItem.getRemainingStackSpace() > 0)
                return true;
        }
        return false;
    }
}
