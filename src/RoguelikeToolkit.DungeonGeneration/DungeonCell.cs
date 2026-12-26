#nullable enable

namespace RoguelikeToolkit.DungeonGeneration
{
    /// <summary>What a hex of a generated dungeon is. The numeric values are a contract, so saved maps stay valid.</summary>
    public enum DungeonCell : byte
    {
        /// <summary>Solid rock.</summary>
        Wall = 0,

        /// <summary>Open ground of a room or corridor.</summary>
        Floor = 1,

        /// <summary>A gap in a room's wall, with walls on both sides, where a door fits.</summary>
        Door = 2,
    }
}
