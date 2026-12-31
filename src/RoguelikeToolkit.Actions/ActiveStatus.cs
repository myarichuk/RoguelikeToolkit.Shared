#nullable enable

namespace RoguelikeToolkit.Actions
{
    /// <summary>A status that a creature has, as shown on screen or stored in a save file.</summary>
    /// <typeparam name="TStatus">What names a status.</typeparam>
    public readonly struct ActiveStatus<TStatus>
        where TStatus : notnull
    {
        /// <summary>Creates a value. <see cref="StatusSet{TStatus}.Restore"/> checks it.</summary>
        /// <param name="status">The status.</param>
        /// <param name="strength">How strong it is.</param>
        /// <param name="endsAt">When it ends, or <see cref="StatusSet{TStatus}.Never"/>.</param>
        /// <param name="period">Time between ticks, or 0 when it does not tick.</param>
        /// <param name="nextTickAt">When it ticks next, or <see cref="StatusSet{TStatus}.Never"/>.</param>
        public ActiveStatus(TStatus status, int strength, long endsAt, long period, long nextTickAt)
        {
            Status = status;
            Strength = strength;
            EndsAt = endsAt;
            Period = period;
            NextTickAt = nextTickAt;
        }

        /// <summary>Gets the status.</summary>
        public TStatus Status { get; }

        /// <summary>Gets how strong it is.</summary>
        public int Strength { get; }

        /// <summary>Gets when it ends, or <see cref="StatusSet{TStatus}.Never"/>.</summary>
        public long EndsAt { get; }

        /// <summary>Gets the time between ticks, or 0 when it does not tick.</summary>
        public long Period { get; }

        /// <summary>Gets when it ticks next, or <see cref="StatusSet{TStatus}.Never"/>.</summary>
        public long NextTickAt { get; }

        internal long NextEventAt => NextTickAt < EndsAt ? NextTickAt : EndsAt;
    }
}
