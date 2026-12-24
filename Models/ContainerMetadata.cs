namespace FarmKeep.Models;

/// <summary>Metadados persistidos por ID único do recipiente (nunca duplica itens reais).</summary>
public sealed class ContainerMetadata
{
    public string StableId { get; set; } = string.Empty;
    public string? CustomName { get; set; }
    public StorageCategory? AssignedCategory { get; set; }
    public string? CustomLabel { get; set; }
    public string? ColorHex { get; set; }
    public bool IsFavorite { get; set; }
    public long LastAccessedUnixMs { get; set; }
}

/// <summary>Envelope salvo no save via SMAPI Helper.Data.</summary>
public sealed class FarmKeepSaveData
{
    public int NextChestSequence { get; set; } = 1;
    public int NextFridgeSequence { get; set; } = 1;
    public int NextSpecialSequence { get; set; } = 1;
    public Dictionary<string, ContainerMetadata> Containers { get; set; } = new(StringComparer.Ordinal);
}