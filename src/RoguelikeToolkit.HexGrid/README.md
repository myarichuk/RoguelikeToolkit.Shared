# RoguelikeToolkit.HexGrid

Hex maps for turn-based games: coordinates, storage and symmetric field of view. Zero dependencies, `netstandard2.1`
(Unity 2021.2+), and no reference to any engine.

```csharp
using RoguelikeToolkit.HexGrid;

readonly struct Walls : IHexOpacity
{
    private readonly HexGrid<bool> _walls;
    public Walls(HexGrid<bool> walls) => _walls = walls;
    public bool BlocksSight(Hex hex) => _walls[hex];
}

var area = new HexArea(80, 50);
var walls = new HexGrid<bool>(area);
var seen = new HexVisibility(area);          // keep it and reuse it every turn

HexFieldOfView.Compute(new Walls(walls), player, radius: 8, seen);
if (seen.IsVisible(goblin)) { /* and the goblin sees the player */ }
```

## Coordinates

`Hex` is axial: `Q` grows to the east, `R` to the south-east. That is for hexes with a point at the top and y pointing
down. The offset rows that make a map rectangular exist only inside `HexArea`, so game code never sees them.

`HexArea` indexes hexes row by row from the top-left. That order is a contract, so `HexGrid<T>.Cells` can go straight into a
save file.

## Field of view

- **Sight is mutual.** If one hex that does not block sight sees another, the other sees it too. Nothing can shoot you from
  a hex you cannot see.
- **Open hexes** are visible when the line between the two centers is clear. It may brush past walls on one side, but it
  cannot slip between two that touch it from opposite sides.
- **Walls** are revealed as soon as any part of them is in view.
- **The edge of the area blocks sight**, and your rule is never asked about a hex outside it.
- **Exact.** Slopes are integer fractions, so every platform gets the same answer.
- `HexVisibility` is scratch memory for one viewer at a time. Hexes the player has explored are game state: keep them in a
  `HexGrid<bool>` of your own.

The method is [Albert Ford's symmetric shadowcasting](https://www.albertford.com/shadowcasting/) (CC0), adapted to six sectors.

Apache-2.0.
