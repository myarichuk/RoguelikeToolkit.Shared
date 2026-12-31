#nullable enable

namespace RoguelikeToolkit.Actions
{
    /// <summary>A status ticked, such as poison doing its damage, or ended.</summary>
    /// <typeparam name="TStatus">What names a status.</typeparam>
    public readonly struct StatusEvent<TStatus>
        where TStatus : notnull
    {
        internal StatusEvent(TStatus status, int strength, long time, bool hasEnded)
        {
            Status = status;
            Strength = strength;
            Time = time;
            HasEnded = hasEnded;
        }

        /// <summary>Gets the status.</summary>
        public TStatus Status { get; }

        /// <summary>Gets how strong it is, or was when it ended.</summary>
        public int Strength { get; }

        /// <summary>Gets when it happened.</summary>
        public long Time { get; }

        /// <summary>Gets a value indicating whether the status ended. Otherwise it ticked.</summary>
        public bool HasEnded { get; }
    }
}
