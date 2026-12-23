using StardewModdingAPI;
using FarmKeep.Config;
using FarmKeep.Models;
using FarmKeep.Services;

namespace FarmKeep.Core;

/// <summary>Coordinates cached world scanning on controlled ticks and events rather than per UI frame.</summary>
public sealed class StorageScanner
{
    private readonly ContainerDiscoveryService _discovery;
    private readonly StorageRegistry _registry;
    private readonly LocalizationService _i18n;
    private readonly IMonitor _monitor;
    private int _ticksSinceLastScan;
    private bool _dirty = true;

    public StorageScanner(
        ContainerDiscoveryService discovery,
        StorageRegistry registry,
        LocalizationService i18n,
        IMonitor monitor)
    {
        this._discovery = discovery;
        this._registry = registry;
        this._i18n = i18n;
        this._monitor = monitor;
    }

    public void MarkDirty() => this._dirty = true;

    public void OnUpdateTicked(ModConfig config)
    {
        if (!Context.IsWorldReady || !config.Enabled)
            return;

        this._ticksSinceLastScan++;
        if (this._dirty || this._ticksSinceLastScan >= config.ScanIntervalTicks)
        {
            this.ScanNow(config);
        }
    }

    public IReadOnlyList<StorageContainer> ScanNow(ModConfig config)
    {
        this._dirty = false;
        this._ticksSinceLastScan = 0;

        this._monitor.Log(this._i18n.Get("log.scan_started"), LogLevel.Trace);
        List<StorageContainer> discovered = this._discovery.DiscoverAll(config);
        this._registry.ReplaceAll(discovered);
        return this._registry.All;
    }
}
