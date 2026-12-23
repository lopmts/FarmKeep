using StardewModdingAPI;
using StardewValley;
using FarmKeep.Models;
using FarmKeep.Services;

namespace FarmKeep.Core;

/// <summary>Result of a single or bulk transfer operation.</summary>
public sealed class TransferResult
{
    public bool Success { get; init; }
    public int Requested { get; init; }
    public int Moved { get; init; }
    public int StacksAffected { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public bool IsPartial => this.Moved > 0 && this.Moved < this.Requested;
}

/// <summary>Serializable multiplayer transfer request routed to the host for authoritative execution.</summary>
public sealed class TransferRequestMessage
{
    public string RequestId { get; set; } = Guid.NewGuid().ToString("N");
    public string SourceContainerId { get; set; } = string.Empty;
    public string DestinationContainerId { get; set; } = string.Empty;
    public string QualifiedItemId { get; set; } = string.Empty;
    public int Quality { get; set; }
    public int RequestedQuantity { get; set; }
    public bool MoveAllInContainer { get; set; }
    public StorageCategory? CategoryFilter { get; set; }
}

/// <summary>Serializable multiplayer transfer outcome returned by the host.</summary>
public sealed class TransferResponseMessage
{
    public string RequestId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int Requested { get; set; }
    public int Moved { get; set; }
    public int StacksAffected { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

/// <summary>Transactional item transfer service preventing duplication, loss, and invalid stack states.</summary>
public sealed class TransferService
{
    public const string TransferRequestMessageType = "TransferRequest";
    public const string TransferResponseMessageType = "TransferResponse";

    private readonly StorageRegistry _registry;
    private readonly LocalizationService _i18n;
    private readonly IMonitor _monitor;

    public TransferService(StorageRegistry registry, LocalizationService i18n, IMonitor monitor)
    {
        this._registry = registry;
        this._i18n = i18n;
        this._monitor = monitor;
    }

    public TransferResult TransferItem(
        string sourceContainerId,
        string destinationContainerId,
        string qualifiedItemId,
        int quality,
        int requestedQuantity,
        Item? referenceSample = null)
    {
        if (requestedQuantity <= 0)
            return Failure(requestedQuantity, this._i18n.Get("ui.invalid_quantity"));

        if (sourceContainerId == destinationContainerId)
            return Failure(requestedQuantity, this._i18n.Get("ui.same_container_error"));

        if (!this._registry.TryGet(sourceContainerId, out StorageContainer? source) || source is null ||
            !this._registry.TryGet(destinationContainerId, out StorageContainer? dest) || dest is null)
            return Failure(requestedQuantity, this._i18n.Get("ui.container_missing_error"));

        IList<Item?> sourceItems = source.GetLiveItems();
        int remaining = requestedQuantity;
        int movedTotal = 0;
        int stacksAffected = 0;
        bool foundAny = false;
        bool blockedByDestination = false;

        for (int i = sourceItems.Count - 1; i >= 0 && remaining > 0; i--)
        {
            Item? candidate = sourceItems[i];
            if (candidate is null || candidate.Stack <= 0)
                continue;

            if (candidate.QualifiedItemId != qualifiedItemId || candidate.Quality != quality)
                continue;

            if (referenceSample is not null && !referenceSample.canStackWith(candidate))
                continue;

            foundAny = true;

            if (!dest.Adapter.CanAcceptItem(candidate))
            {
                blockedByDestination = true;
                continue;
            }

            int takeAmount = Math.Min(remaining, candidate.Stack);
            bool movingFullStack = takeAmount == candidate.Stack;

            Item toInsert = movingFullStack
                ? candidate
                : candidate.getOne();

            if (!movingFullStack)
                toInsert.Stack = takeAmount;

            Item? leftover = dest.Adapter.AddItem(toInsert);
            int leftoverCount = leftover?.Stack ?? 0;
            int actualMoved = takeAmount - leftoverCount;

            if (actualMoved <= 0)
            {
                blockedByDestination = true;
                break;
            }

            if (movingFullStack)
            {
                if (leftover is null || leftover.Stack <= 0)
                    sourceItems[i] = null;
                else
                    sourceItems[i] = leftover;
            }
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

        if (!foundAny)
            return Failure(requestedQuantity, this._i18n.Get("ui.item_missing_error"));

        if (movedTotal == 0)
        {
            string reason = blockedByDestination
                ? this._i18n.Get("ui.container_is_full")
                : this._i18n.Get("ui.transfer_blocked_error");
            return Failure(requestedQuantity, reason);
        }

        source.Adapter.ClearEmptySlots();
        dest.Adapter.ClearEmptySlots();

        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        source.Metadata.LastAccessedUnixMs = now;
        dest.Metadata.LastAccessedUnixMs = now;

        this._monitor.Log(
            this._i18n.Get("log.transfer_completed", new
            {
                moved = movedTotal,
                itemId = qualifiedItemId,
                source = source.StableId,
                destination = dest.StableId
            }),
            LogLevel.Debug);

        return new TransferResult
        {
            Success = true,
            Requested = requestedQuantity,
            Moved = movedTotal,
            StacksAffected = stacksAffected
        };
    }

    public TransferResult TransferBulk(
        string sourceContainerId,
        string destinationContainerId,
        StorageCategory? categoryFilter = null)
    {
        if (sourceContainerId == destinationContainerId)
            return Failure(0, this._i18n.Get("ui.same_container_error"));

        if (!this._registry.TryGet(sourceContainerId, out StorageContainer? source) || source is null ||
            !this._registry.TryGet(destinationContainerId, out StorageContainer? dest) || dest is null)
            return Failure(0, this._i18n.Get("ui.container_missing_error"));

        IList<Item?> sourceItems = source.GetLiveItems();
        int requestedTotal = 0;
        int movedTotal = 0;
        int stacksAffected = 0;

        for (int i = sourceItems.Count - 1; i >= 0; i--)
        {
            Item? candidate = sourceItems[i];
            if (candidate is null || candidate.Stack <= 0)
                continue;

            if (categoryFilter is not null && categoryFilter != StorageCategory.All &&
                ItemAggregator.ClassifyItem(candidate) != categoryFilter)
                continue;

            requestedTotal += candidate.Stack;

            if (!dest.Adapter.CanAcceptItem(candidate))
                continue;

            int originalStack = candidate.Stack;
            Item? leftover = dest.Adapter.AddItem(candidate);
            int leftoverCount = leftover?.Stack ?? 0;
            int moved = originalStack - leftoverCount;

            if (moved <= 0)
                continue;

            if (leftover is null || leftover.Stack <= 0)
                sourceItems[i] = null;
            else
                sourceItems[i] = leftover;

            movedTotal += moved;
            stacksAffected++;
        }

        source.Adapter.ClearEmptySlots();
        dest.Adapter.ClearEmptySlots();

        if (movedTotal == 0)
            return Failure(requestedTotal, this._i18n.Get("ui.container_is_full"));

        return new TransferResult
        {
            Success = true,
            Requested = requestedTotal,
            Moved = movedTotal,
            StacksAffected = stacksAffected
        };
    }

    private static TransferResult Failure(int requested, string message) => new()
    {
        Success = false,
        Requested = requested,
        Moved = 0,
        StacksAffected = 0,
        ErrorMessage = message
    };
}
