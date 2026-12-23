using StardewModdingAPI;
using FarmKeep.Models;

namespace FarmKeep.Services;

/// <summary>Persists container metadata (custom names, categories, favorites, labels) inside the save file via SMAPI.</summary>
public sealed class StoragePersistenceService
{
    private const string SaveKey = "container-metadata";
    private readonly IDataHelper _data;
    private readonly IMonitor _monitor;
    private readonly LocalizationService _i18n;
    private Dictionary<string, ContainerMetadata> _metadata = new(StringComparer.Ordinal);

    public StoragePersistenceService(IDataHelper data, IMonitor monitor, LocalizationService i18n)
    {
        this._data = data;
        this._monitor = monitor;
        this._i18n = i18n;
    }

    public void Load()
    {
        try
        {
            if (!Context.IsMainPlayer && !Context.IsWorldReady)
            {
                this._metadata = new Dictionary<string, ContainerMetadata>(StringComparer.Ordinal);
                return;
            }

            var loaded = this._data.ReadSaveData<Dictionary<string, ContainerMetadata>>(SaveKey);
            this._metadata = loaded is not null
                ? new Dictionary<string, ContainerMetadata>(loaded, StringComparer.Ordinal)
                : new Dictionary<string, ContainerMetadata>(StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            this._monitor.Log(this._i18n.Get("log.persistence_error", new { error = ex.Message }), LogLevel.Error);
            this._metadata = new Dictionary<string, ContainerMetadata>(StringComparer.Ordinal);
        }
    }

    public void Save()
    {
        if (!Context.IsWorldReady)
            return;

        try
        {
            this._data.WriteSaveData(SaveKey, this._metadata);
        }
        catch (Exception ex)
        {
            this._monitor.Log(this._i18n.Get("log.persistence_error", new { error = ex.Message }), LogLevel.Error);
        }
    }

    public ContainerMetadata GetOrCreate(string stableId)
    {
        if (!this._metadata.TryGetValue(stableId, out ContainerMetadata? meta))
        {
            meta = new ContainerMetadata { StableId = stableId };
            this._metadata[stableId] = meta;
        }
        return meta;
    }

    public void Update(ContainerMetadata metadata)
    {
        this._metadata[metadata.StableId] = metadata;
    }

    public void ClearCache()
    {
        this._metadata.Clear();
    }
}
