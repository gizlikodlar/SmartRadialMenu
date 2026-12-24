# Smart Radial Menu

[![Version](https://img.shields.io/github/v/release/gizlikodlar/SmartRadialMenu?style=flat&label=Version&labelColor=41454a&color=28679b)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)
[![Total Downloads](https://img.shields.io/github/downloads/gizlikodlar/SmartRadialMenu/SmartRadialMenu.dll?label=Total%20Downloads&displayAssetName=false&color=18743a)](https://github.com/gizlikodlar/SmartRadialMenu/releases)
[![Latest Downloads](https://img.shields.io/github/downloads/gizlikodlar/SmartRadialMenu/latest/SmartRadialMenu.dll?label=Latest%20Downloads&displayAssetName=false&color=28679b)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)
[![Stars](https://img.shields.io/github/stars/gizlikodlar/SmartRadialMenu.svg?style=flat&label=Stars&labelColor=41454a&color=925c00)](https://github.com/gizlikodlar/SmartRadialMenu/stargazers)
[![Watchers](https://img.shields.io/github/watchers/gizlikodlar/SmartRadialMenu.svg?style=flat&label=Watchers&labelColor=41454a&color=6741a6)](https://github.com/gizlikodlar/SmartRadialMenu/watchers)

**More choices. Less inventory.**

Reach more of your food, drinks, and medical supplies from The Long Dark’s radial menu. Scroll over a slot to swap what it shows, then use the item from the same menu. The game’s original icons, item details, and layout are used throughout.

[![Download Latest Release — Stable](https://img.shields.io/badge/Download%20Latest%20Release-Stable-18743a?style=flat&labelColor=41454a)](https://github.com/gizlikodlar/SmartRadialMenu/releases/latest)

## Automatic grouping and manual slots

- Items of the same type and heat status share one radial slot by default, even when their conditions differ. The existing count label shows the number of items or stack units in that slot.
- Scroll over a filled or empty segment to move an available item into that slot. You can split a group across several slots when you have enough physical items.
- Scroll toward yourself to browse item types that are not currently shown first, or scroll away from yourself to reach the empty choice first and return items to a group. Cleared slots are available for automatic grouping again when you reopen the radial.
- Each physical item or stack unit belongs to one slot at a time, so the quantity shown matches the items allocated to that slot.
- Your customized layout is remembered, including the positions of automatically grouped items, even when fewer than eight slots can be filled. The radial updates when inventory quantities change.
- Food, Drink, and First Aid use the game's own category lists and item icons. Left-clicking uses the selected item through the normal game interaction.

### Hot and cold items

Keep a hot drink within reach when you want the warming bonus. If you carry one hot coffee and one cold coffee, each gets its own slot when space is available. The same rule applies to heated food and medicinal teas in **Food**, **Drink**, and **First Aid**.

The mod uses the game’s own hot status. When the coffee cools, reopen the radial to see both cups grouped together with a count of **2**. Manually separated items keep their assigned slots. Items that cannot be heated still group as usual.

### Grouped quantities

Four pieces of cooked venison with different conditions share one slot. The number **4** beside its icon shows the total quantity.

While hovering over a grouped slot, keep scrolling to cycle between individual pieces of the same item type. Each piece keeps its own condition and other item details. Select the piece you want to eat, then left-click to use it directly from the radial. Item types that are currently hidden are still offered first when scrolling toward yourself.

![Four cooked venison items grouped in one radial slot](docs/images/grouped-food.jpg)

### Split and regroup

Scroll over an empty slot to move one piece of venison into it. The original group now displays **3**, while the separate piece shows its own condition when hovered. Scroll to the empty choice to return that piece to the group.

![Three pieces of cooked venison grouped and a separate piece at 55% condition](docs/images/split-food.jpg)

### Clear a slot and automatically refill the radial

Scroll away from yourself once over a filled slot to select the empty option. The separated venison returns to its group, restoring the count to **4**. This makes it easy to tidy up the menu.

![The separate venison slot has been cleared and its group shows four again](docs/images/regrouped-food.jpg)

Clearing a slot is temporary. Release the radial key to close the menu, then open it again. Available inventory items automatically fill cleared slots whenever there are eligible items to display. The positions of existing groups and manually selected items are preserved within the available quantities. If there are too few items to fill every slot, your previous arrangement stays in place.

### Reach more inventory items

When the radial is full, scroll toward yourself to see types currently outside the menu first. In this example, the first scroll replaces the venison group with an available MRE. Other physical items remain available as you continue scrolling.

| Before scrolling | After one scroll toward yourself |
| --- | --- |
| ![Full food radial before scrolling](docs/images/full-food-before.jpg) | ![MRE selected from the hidden alternatives](docs/images/hidden-food-choice.jpg) |

## How to use

1. Hold **Space**, or your assigned radial menu key, and open **Food**, **Drink**, or **First Aid**.
2. Hover over a filled or empty slot and scroll in either direction. Hot and cold items are grouped separately, and individual physical items or available stack units can be moved from a group into separate slots.
3. Keep holding the radial key and move your mouse to another slot to customize it. Your previous choice is kept as soon as you move on.
4. Release the radial key to keep your layout, or left-click to save it and use the selected item through the normal game interaction. Temporarily cleared slots are populated again where possible on the next opening.

Food, Drink, and First Aid draw from their own game-provided inventory lists. Scroll through beverages and water in Drink. First Aid follows the game’s classification, which includes medicinal teas. Scroll only while the pointer is on a valid item segment. The center and outside of the wheel leave slots unchanged. Older type-only selections are restored within the available quantities. Survival preferences are stored per career under `UserData/SmartRadialMenu`.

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
