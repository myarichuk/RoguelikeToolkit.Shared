# RoguelikeToolkit.DungeonGeneration

Seeded dungeons on a hex map: hexagonal rooms, corridors, doors, an entrance and an exit. Built on `RoguelikeToolkit.HexGrid` and
`RoguelikeToolkit.Determinism`, `netstandard2.1` (Unity 2021.2+), and no reference to any engine.

```csharp
using RoguelikeToolkit.Determinism;
using RoguelikeToolkit.DungeonGeneration;
using RoguelikeToolkit.HexGrid;

var world = new DeterministicRandom(seed: 42);
var level = RoomsAndCorridors.Generate(
    new HexArea(60, 36), new RoomsAndCorridorsOptions { RoomCount = 10 }, world.Derive("level:1"));

var player = level.Entrance;
foreach (var room in level.Rooms) { /* put something at room.Center */ }
if (level.Cells[player] == DungeonCell.Floor) { /* always true */ }
```

## What you can rely on

- **Every open hex can be reached** from every other.
- **One seed gives one dungeon.** The same area, options and random state give the same result on every platform. A save file can
  store the seed, plus whatever the player changed. The result only changes in a major version.
- **The outermost hexes are walls**, so nothing walks off the map.
- **Rooms never touch.** There is at least one wall between any two.
- **Doors have a wall on both sides** and never stand next to each other. A few openings do not qualify and stay plain floor.
- **The exit is the longest walk** from the entrance that ends in a room.

`RoomCount` is a target: when rooms do not fit, there are fewer, but always at least one. An area too small for the smallest room
throws.

The generator decides structure only. Which monster lives in a room is the game's business.

Apache-2.0.
