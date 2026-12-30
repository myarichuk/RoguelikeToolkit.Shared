using Godot;

namespace GodotDungeon;

/// <summary>Draws the tile set in code, so the sample needs no art. Each tile comes lit and, one row down, remembered.</summary>
public static class HexTiles
{
    public const int SourceId = 0;

    private static readonly Vector2I Size = new(28, 32);

    private static readonly Color[] Colors =
    [
        new(0.36f, 0.36f, 0.44f), // wall
        new(0.62f, 0.56f, 0.46f), // floor
        new(0.72f, 0.42f, 0.18f), // door
        new(0.35f, 0.75f, 0.85f), // exit
    ];

    public static TileSet Create()
    {
        var image = Image.CreateEmpty(Size.X * Colors.Length, Size.Y * 2, false, Image.Format.Rgba8);
        for (var column = 0; column < Colors.Length; column++)
        {
            DrawHexagon(image, new Vector2I(column, 0), Colors[column]);
            DrawHexagon(image, new Vector2I(column, 1), Colors[column].Darkened(0.65f));
        }

        var atlas = new TileSetAtlasSource { Texture = ImageTexture.CreateFromImage(image), TextureRegionSize = Size };
        for (var column = 0; column < Colors.Length; column++)
        {
            atlas.CreateTile(new Vector2I(column, 0));
            atlas.CreateTile(new Vector2I(column, 1));
        }

        // With "stairs right", x runs east and y runs south-east. Those are Hex.Q and Hex.R, so tile and hex coordinates are the
        // same numbers.
        var tiles = new TileSet
        {
            TileShape = TileSet.TileShapeEnum.Hexagon,
            TileOffsetAxis = TileSet.TileOffsetAxisEnum.Horizontal,
            TileLayout = TileSet.TileLayoutEnum.StairsRight,
            TileSize = Size,
        };
        tiles.AddSource(atlas, SourceId);
        return tiles;
    }

    private static void DrawHexagon(Image image, Vector2I tile, Color color)
    {
        var half = new Vector2(Size.X, Size.Y) / 2;
        for (var y = 0; y < Size.Y; y++)
        {
            for (var x = 0; x < Size.X; x++)
            {
                // Distances from the center, as a fraction of the half size. The slanted sides fall by a half over the width.
                var dx = Mathf.Abs(x + 0.5f - half.X) / half.X;
                var dy = Mathf.Abs(y + 0.5f - half.Y) / half.Y;
                if (dx < 0.95f && dy + (dx / 2) < 0.97f)
                {
                    image.SetPixel((tile.X * Size.X) + x, (tile.Y * Size.Y) + y, color);
                }
            }
        }
    }
}
