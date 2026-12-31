# Godot Dungeon

Walk through generated hex dungeons in Godot. It exists to show how the packages of this repo fit together in a real engine, and
that they do.

You need [Godot 4.8 with .NET](https://godotengine.org/download) and the .NET 10 SDK. Open this folder in Godot and press F5.

- **Walk:** `Q` `E` up-left and up-right, `A` `D` left and right, `Z` `C` down-left and down-right.
- **Fight:** walk into a goblin. `S` waits a moment.
- **Items:** walk over them to pick them up, and press `1` to `9` to drink, wield or put on what is in that slot.
- **Travel:** click a hex you have seen. You stop when a goblin comes into view.
- **Goal:** find the blue stairs. They lead to the next level.

Goblins sleep until they see you, then chase you. They are slower than you, each by a different amount, so you can outrun them.
The green ones have a poisoned blade. Every goblin sleeps on an item, and goblins get tougher as you descend.

The `Seed` property of the `Main` node picks the dungeon.

| File | What it does |
|---|---|
| `DungeonGame.cs` | Levels, sight, travel, and what happens over time. Does not use Godot at all. |
| `Actions.cs` | What a creature can do: wait, walk, attack, use an item. Does not use Godot either. |
| `Creature.cs`, `Item.cs` | The player or a goblin, and what lies around. |
| `Main.cs` | Shows the game and turns input into steps. Holds no rules. |
| `HexTiles.cs` | Draws the tile set in code. |

`DungeonGame.cs` is also the place to see the packages work together: `TurnQueue` decides who acts, one `HexGoalMap` leads every
goblin to the player, and `HexFieldOfView` tells which of them have noticed. The player and the goblins use the same `IGameAction`s.
Sword, armor and haste are entries in a `ModifierSet`, and poison is a ticking entry in a `StatusSet`.

Godot's "stairs right" tile layout uses the same axes as `Hex`: tile `x` is `Q` and tile `y` is `R`. Nothing has to be converted.
