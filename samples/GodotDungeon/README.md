# Godot Dungeon

Walk through generated hex dungeons in Godot. It exists to show how the packages of this repo fit together in a real engine, and
that they do.

You need [Godot 4.8 with .NET](https://godotengine.org/download) and the .NET 10 SDK. Open this folder in Godot and press F5.

- **Walk:** `Q` `E` up-left and up-right, `A` `D` left and right, `Z` `C` down-left and down-right.
- **Travel:** click a hex you have seen.
- **Goal:** find the blue stairs. They lead to the next level.

The `Seed` property of the `Main` node picks the dungeon.

| File | What it does |
|---|---|
| `DungeonGame.cs` | The rules: levels, steps, sight, travel. Does not use Godot at all. |
| `Main.cs` | Shows the game and turns input into steps. Holds no rules. |
| `HexTiles.cs` | Draws the tile set in code. |

Godot's "stairs right" tile layout uses the same axes as `Hex`: tile `x` is `Q` and tile `y` is `R`. Nothing has to be converted.
