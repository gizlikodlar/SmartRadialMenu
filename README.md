# Smart Radial Menu

[![Version](https://img.shields.io/github/v/release/gizlikodlar/SmartRadialMenu?style=flat&label=Version&labelColor=41454a&color=28679b)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)
[![Total Downloads](https://img.shields.io/github/downloads/gizlikodlar/SmartRadialMenu/SmartRadialMenu.dll?label=Total%20Downloads&displayAssetName=false&color=18743a)](https://github.com/gizlikodlar/SmartRadialMenu/releases)
[![Latest Downloads](https://img.shields.io/github/downloads/gizlikodlar/SmartRadialMenu/latest/SmartRadialMenu.dll?label=Latest%20Downloads&displayAssetName=false&color=28679b)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)
[![Stars](https://img.shields.io/github/stars/gizlikodlar/SmartRadialMenu.svg?style=flat&label=Stars&labelColor=41454a&color=925c00)](https://github.com/gizlikodlar/SmartRadialMenu/stargazers)
[![Watchers](https://img.shields.io/github/watchers/gizlikodlar/SmartRadialMenu.svg?style=flat&label=Watchers&labelColor=41454a&color=6741a6)](https://github.com/gizlikodlar/SmartRadialMenu/watchers)

**More choices. Less inventory.**

Reach more of your food, drinks, and medical supplies from The Long Dark’s radial menu. Scroll over a slot to swap what it shows, then use the item from the same menu. The game’s original icons, item details, and layout are used throughout.

[![Download Latest Release — Stable](https://img.shields.io/badge/Download%20Latest%20Release-Stable-18743a?style=flat&labelColor=41454a)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)

## How to use

1. Hold **Space**, or your assigned radial menu key, and open **Food**, **Drink**, or **First Aid**.
2. If every item slot is occupied and a compatible alternative is available, hover over a slot and scroll in either direction. The list wraps and includes the slot’s starting item. Items already displayed in other slots are excluded.
3. Keep holding the radial key and move your mouse to another slot to customize it. Your previous choice is kept as soon as you move on.
4. Release the radial key to keep your selections, or left-click to save and use the item under the pointer through the game’s regular interaction.

Food, Drink, and First Aid draw from their own game-provided inventory lists. Scroll through beverages and water in Drink. First Aid follows the game’s classification, which includes medicinal teas. Empty slots and menus without a hidden alternative follow the game’s regular behavior. Saved choices return to the same slots when the menu is full and the items are available. Survival preferences are stored per career under `UserData/SmartRadialMenu`.

## Installation

The stable release was tested with **The Long Dark 2.61 on Steam** and **MelonLoader 0.7.2** for IL2CPP. MelonLoader is the only required modding dependency.

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.2) for The Long Dark.
2. Download `SmartRadialMenu.dll` from the latest release, or extract the DLL from the release ZIP. [Latest release](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)
3. Place one copy of `SmartRadialMenu.dll` in the game’s `Mods` folder and launch the game.

In **TLD Mod Manager**, use **Add Mod** and enter `https://github.com/gizlikodlar/SmartRadialMenu` as the repository. The release includes a standalone MelonLoader DLL and a ZIP with the DLL at its root. You can also install either asset from disk and connect it to the repository for updates.

## Compatibility and removal

The mod targets the game’s Food, Drink, and First Aid radial menus. Other mods that replace these same menus may affect compatibility. Mouse-wheel editing uses a keyboard and mouse.

To uninstall, close the game and remove `SmartRadialMenu.dll` from `Mods`, or uninstall it through TLD Mod Manager. The optional `UserData/SmartRadialMenu` folder holds only this mod’s preferences. Removing it clears the saved layouts.

## Building from source

Run the game once with MelonLoader so it generates the IL2CPP interop assemblies, then build with the .NET 6 SDK:

```powershell
.\Build.ps1 -GameDir '<The Long Dark installation folder>'
```

The optimized build writes `dist/SmartRadialMenu.dll`. With the .NET 6 runtime and a separate Roslyn compiler, pass its `csc.dll` using `-Compiler`.

## License

Smart Radial Menu is free for personal use under the [project license](LICENSE).
