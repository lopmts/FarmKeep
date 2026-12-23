# FarmKeep (`Matias.FarmKeep`)

Centralized inventory management mod for **Stardew Valley 1.6** built with **SMAPI 4.x** and native MonoGame `IClickableMenu` UI.

## Features

- **Unified Global Inventory:** Aggregates quantities across Chests, Big Chests, Junimo Chests, Farmhouse Refrigerators, Mini-Fridges, and Auto-Grabbers using `QualifiedItemId`, quality, and `Item.canStackWith(...)`.
- **Zero Duplication:** The global view is strictly virtual; live game containers remain the single source of truth.
- **Safe Transfers:** Single, stack, custom quantity, and bulk category transfers validate destination capacity and report partial transfers accurately.
- **Multiplayer-Aware:** Farmhands route transfer requests to the host via SMAPI's `Helper.Multiplayer.SendMessage` API.
- **Native Localization:** Follows Stardew Valley's configured language via SMAPI `i18n/` (`default.json` English & `pt.json` Brazilian Portuguese) with identical translation keys.
- **Safe Metadata Persistence:** Saves custom names, categories, labels, and favorites in SMAPI save data without duplicating actual inventories.

## Build Instructions

Requires **.NET 6 SDK**, **Stardew Valley 1.6+**, and **SMAPI 4.1+**.

```bash
cd FarmKeep
dotnet build -c Release
```

`Pathoschild.Stardew.ModBuildConfig` (4.4.0) automatically locates your Stardew Valley installation, compiles `FarmKeep.dll`, and copies the ready-to-run mod folder into `Stardew Valley/Mods/FarmKeep/`:

```
Stardew Valley/
└── Mods/
    └── FarmKeep/
        ├── manifest.json
        ├── FarmKeep.dll
        ├── config.json
        └── i18n/
            ├── default.json
            └── pt.json
```

> **Note:** Pre-built `.dll` binaries are intentionally not bundled here because compiling requires local Stardew Valley game assemblies on your machine.

## Running Unit Tests

```bash
dotnet test FarmKeep.Tests
```

## Testing Checklist (In-Game with SMAPI)

1. Launch Stardew Valley via SMAPI and load a save with chests, a big chest, a farmhouse fridge, and a shed chest.
2. Press **K** (configurable in `config.json`) to open FarmKeep.
3. Verify `Wood` aggregates across all chests with identical `QualifiedItemId` while preserving Regular/Silver/Gold/Iridium separation.
4. Transfer items between containers including a nearly full chest (verify partial transfer reporting and zero item loss).
5. Switch Stardew Valley's language between English and Português (BR) and verify all UI text updates automatically.
6. Test host + farmhand transfer synchronization in co-op.
