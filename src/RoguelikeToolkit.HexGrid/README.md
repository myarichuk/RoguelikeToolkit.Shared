# RoguelikeToolkit.HexGrid

Hex maps for turn-based games: coordinates, storage, symmetric field of view and pathfinding. Zero dependencies,
`netstandard2.1` (Unity 2021.2+), and no reference to any engine.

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

In Godot, a hexagonal `TileSet` with the "stairs right" layout and a horizontal offset axis has the same axes: tile `x` is `Q` and
tile `y` is `R`. See the [sample](https://github.com/myarichuk/RoguelikeToolkit.Shared/tree/master/samples/GodotDungeon).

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

## Pathfinding

```csharp
readonly struct Walking : IHexCost
{
    private readonly HexGrid<int> _terrain;      // 1 floor, 3 rubble, 0 wall
    public Walking(HexGrid<int> terrain) => _terrain = terrain;
    public int CostToEnter(Hex hex) => _terrain[hex];
}

// One actor, one destination.
var pathfinder = new HexPathfinder(area);        // keep both and reuse them
var path = new List<Hex>();
if (pathfinder.TryFindPath(new Walking(terrain), player, stairs, minimumCost: 1, path, out var cost))
{
    player = path[0];                            // the start is not part of the path
}

// Many actors, the same destination.
var chase = new HexGoalMap(area);
chase.AddGoal(player);
chase.Compute(new Walking(terrain));
if (chase.TryGetNext(goblin, out var step)) { goblin = step; }
```

- **A cost is what it takes to enter a hex**, as a positive integer. 0 means it cannot be entered.
- **An actor may stand where nobody can enter**, so a rule can treat occupied hexes as closed. The destination must be
  open: when chasing someone, let the rule accept their hex.
- **`minimumCost`** is the cheapest hex on the map. Too low only costs time. Too high would give wrong paths, so a cheaper hex
  throws when the search meets it.
- **Ties are a contract.** The same map gives the same path on every platform, so replays match.
- **Goal values** make one goal less attractive than another: with a value of 5, it is chosen only when it is more than 5
  cheaper to reach.

Apache-2.0.
