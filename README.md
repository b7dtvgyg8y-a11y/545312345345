# FieldPack

**A Tarkov-like extraction gameplay mod project for Roshutsu_H.**

FieldPack is a BepInEx 6 (Unity IL2CPP) mod for Roshutsu_H. The current release expands the inventory and shop layer alongside the home-base experience: aquarium collection and display, three-slot pan cooking, figurine snapshots, and related UI improvements.

- **Game:** Roshutsu_H
- **Version:** 0.9.2.3
- **Loader:** BepInEx 6 (Unity IL2CPP)
- **Source code:** included in this repository; compiled runtime builds are available under **Releases**.

## Downloads

Download the latest `FieldPack-v0.9.2.3-BepInEx.zip` from **Releases**.

## Installation

1. Back up your save files first.
2. Make sure your game has a compatible **BepInEx 6 (Unity IL2CPP)** installation. The first launch may take a little longer while BepInEx generates the IL2CPP interop assemblies.
3. Extract the ZIP into your game root directory and merge the `BepInEx` folder. The resulting layout should look similar to:

```text
BepInEx/
└── plugins/
    └── FieldPack/
        ├── FieldPack.dll
        └── ...
```

4. Launch the game. If the mod does not appear to load, restart the game once and check `BepInEx/LogOutput.log` for FieldPack entries.

To uninstall, close the game and remove the `FieldPack` folder under `BepInEx/plugins/`. Back up your saves before doing so.

## Features in 0.9.2.3

- Inventory and shop quality-of-life features, including expanded food handling.
- Aquarium residents with collection, display, and save support.
- Three-slot frying pan cooking with 10 fixed recipes and a progressive recipe collection.
- Figurine capture and glass-cabinet display.
- UI and input interaction improvements.

See [CHANGELOG.md](CHANGELOG.md) for more details.

## Source layout

All source files are in the repository root:

- `Inventory.cs`, `FoodUpdate.cs` — inventory, food, and shop unlock logic
- `Aquarium.cs`, `AquariumDisplay.cs` — aquarium residents, models, and persistence
- `PanCooking.cs` — three-slot cooking and recipe collection
- `Core.cs`, `World.cs`, `UI.cs`, `Plugin.cs` — world objects, UI, and plugin entry point
- `FieldPack.csproj` — .NET 6 project file

To rebuild locally, configure the reference paths in the project file for your own game and BepInEx installation. Game assemblies and BepInEx runtime files are not included in this repository.

## Compatibility and notes

- Built for the version of Roshutsu_H supported by the current source. Game updates may break IL2CPP interop or hooks and require retesting.
- Other mods that change the inventory, shop, scene furniture, or save fields may conflict. Test FieldPack on its own first.
- This is an unofficial fan mod and is not affiliated with the original game or the BepInEx project.
- Only distribute your own code and permitted assets. Do not upload the game itself, paid content, or private assets from others.
- A source-code license has not been finalized yet. Until one is added, all rights are reserved by the author.
