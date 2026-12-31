#nullable enable

namespace RoguelikeToolkit.Turns
{
    /// <summary>One actor waiting in a <see cref="TurnQueue{TActor}"/>, as stored in a save file.</summary>
    /// <typeparam name="TActor">What identifies an actor.</typeparam>
    public readonly struct ScheduledTurn<TActor>
        where TActor : notnull
    {
        /// <summary>Creates an entry.</summary>
        /// <param name="actor">Who acts.</param>
        /// <param name="time">When the actor acts.</param>
        public ScheduledTurn(TActor actor, long time)
        {
            Actor = actor;
            Time = time;
        }

        /// <summary>Gets who acts.</summary>
        public TActor Actor { get; }

        /// <summary>Gets when the actor acts, on the clock of <see cref="TurnQueue{TActor}.Now"/>.</summary>
        public long Time { get; }
    }
}
