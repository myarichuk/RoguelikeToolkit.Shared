#nullable enable

using System.Collections.Generic;

namespace RoguelikeToolkit.Turns
{
    /// <summary>The whole state of a <see cref="TurnQueue{TActor}"/>, for save files.</summary>
    /// <typeparam name="TActor">What identifies an actor.</typeparam>
    public readonly struct TurnQueueSnapshot<TActor>
        where TActor : notnull
    {
        /// <summary>Creates a snapshot, usually from loaded data.</summary>
        /// <param name="now">The clock.</param>
        /// <param name="turns">Everyone waiting, in the order they will act.</param>
        public TurnQueueSnapshot(long now, IReadOnlyList<ScheduledTurn<TActor>> turns)
        {
            Now = now;
            Turns = turns;
        }

        /// <summary>Gets the clock.</summary>
        public long Now { get; }

        /// <summary>
        /// Gets everyone waiting, in the order they will act. The order matters for actors with the same time, so save it.
        /// </summary>
        public IReadOnlyList<ScheduledTurn<TActor>> Turns { get; }
    }
}
