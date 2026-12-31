#nullable enable

namespace RoguelikeToolkit.Actions
{
    /// <summary>What happens when a creature gets a status it already has.</summary>
    public enum StatusStacking
    {
        /// <summary>The longer time and the greater strength win. A second haste potion is mostly wasted.</summary>
        KeepBest,

        /// <summary>The times add up, and the greater strength wins. Each drink keeps you drunk for longer.</summary>
        AddTime,

        /// <summary>The strengths add up, and the longer time wins. Each bite makes the poison worse.</summary>
        AddStrength,
    }
}
