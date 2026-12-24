# Changelog

## 1.2.0

- Group hot and cold items separately in Food, Drink, and First Aid using the game's own hot status.
- Regroup cooled items when the radial reopens while keeping manual selections tied to the physical item.

## 1.1.1

- Preserve the customized positions of automatic groups and manual selections when the radial reopens, including partially filled layouts.
- Keep automatic refilling of temporarily cleared slots within available inventory quantities.

## 1.1.0

- Group identical item types automatically, including items with different conditions, and show their quantity using the native radial count label.
- Allow scrolling in filled and empty slots and moving available physical items or stack units out of groups.
- Include an empty choice in the scroll cycle so slots can be cleared temporarily and automatically populated again when the radial reopens.
- Prefer item types that are currently absent from the radial when scrolling toward the player.
- Reserve physical inventory identities and stack quantities independently of item names and condition.
- Restore existing type-only preferences within available inventory quantities and preserve manual selections.

## 1.0.2

- Each filled Food, Drink, and First Aid slot can scroll through the category’s eligible items independently.
- The same item type can appear in several slots. Saved choices are restored independently when the radial menu reopens.
- Wheel input follows the game’s selected radial segment. Scrolling in the center or outside the visible ring leaves the selection unchanged.

## 1.0.1

- Food, Drink, and First Aid use their respective game-provided inventory lists.
