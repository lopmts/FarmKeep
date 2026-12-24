using StardewModdingAPI;
using FarmKeep.Models;

namespace FarmKeep.Services;

/// <summary>Persiste apenas IDs e metadados no save via SMAPI (sem duplicar inventários).</summary>
public sealed class StoragePersistenceService
{
    private const string SaveKey = "container-metadata";

    private readonly IDataHelper _dataHelper;
    private readonly IMonitor _monitor;
    private readonly LocalizationService _i18n;
    private FarmKeepSaveData _data = new();

    public StoragePersistenceService(IDataHelper dataHelper, IMonitor monitor, LocalizationService i18n)
    {
        this._dataHelper = dataHelper;
        this._monitor = monitor;
        this._i18n = i18n;
    }

    public void Load()
    {
        if (!Context.IsWorldReady)
            return;

        try
        {
            this._data = this._dataHelper.ReadSaveData<FarmKeepSaveData>(SaveKey) ?? new FarmKeepSaveData();
            this._data.Containers ??= new Dictionary<string, ContainerMetadata>(StringComparer.Ordinal);
            this._data.NextChestSequence = Math.Max(1, this._data.NextChestSequence);
            this._data.NextFridgeSequence = Math.Max(1, this._data.NextFridgeSequence);
            this._data.NextSpecialSequence = Math.Max(1, this._data.NextSpecialSequence);
        }
        catch (Exception ex)
        {
            this._monitor.Log(this._i18n.Get("log.persistence_error", new { error = ex.Message }), LogLevel.Error);
            this._data = new FarmKeepSaveData();
        }
    }

    public void Save()
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
            return;

        try
        {
            this._dataHelper.WriteSaveData(SaveKey, this._data);
        }
        catch (Exception ex)
        {
            this._monitor.Log(this._i18n.Get("log.persistence_error", new { error = ex.Message }), LogLevel.Error);
        }
    }

    public void ClearCache() => this._data = new FarmKeepSaveData();

    /// <summary>Gera um novo ID único legível (CH-0001, FR-0001, AG-0001).</summary>
    public string AllocateId(StorageContainerKind kind)
    {
        return kind switch
        {
            StorageContainerKind.Refrigerator or StorageContainerKind.MiniFridge
                => $"FR-{this._data.NextFridgeSequence++:0000}",
            StorageContainerKind.Special
                => $"AG-{this._data.NextSpecialSequence++:0000}",
            _ => $"CH-{this._data.NextChestSequence++:0000}"
        };
    }

    public bool Exists(string stableId) => this._data.Containers.ContainsKey(stableId);

    public ContainerMetadata GetOrCreate(string stableId)
    {
        if (!this._data.Containers.TryGetValue(stableId, out ContainerMetadata? meta))
        {
            meta = new ContainerMetadata { StableId = stableId };
            this._data.Containers[stableId] = meta;
        }
        return meta;
    }

    public void Update(ContainerMetadata meta)
    {
        if (string.IsNullOrWhiteSpace(meta.StableId))
            return;

        this._data.Containers[meta.StableId] = meta;
    }
}