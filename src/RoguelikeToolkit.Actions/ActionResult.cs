#nullable enable

using System;

namespace RoguelikeToolkit.Actions
{
    /// <summary>
    /// What came of an action: it was done and took some time, it was impossible and nothing happened, or another action should
    /// be performed instead. The default value is impossible, without a reason.
    /// </summary>
    /// <typeparam name="TGame">What actions work on, usually the class that holds your game's state.</typeparam>
    public readonly struct ActionResult<TGame>
    {
        private ActionResult(bool isDone, long time, string? reason, IGameAction<TGame>? alternative)
        {
            IsDone = isDone;
            Time = time;
            Reason = reason;
            Alternative = alternative;
        }

        /// <summary>Gets a value indicating whether the action happened.</summary>
        public bool IsDone { get; }

        /// <summary>Gets how long the action took. 0 for a free action, and when it did not happen.</summary>
        public long Time { get; }

        /// <summary>Gets why the action was impossible, to show to the player. Null when there is nothing to say.</summary>
        public string? Reason { get; }

        /// <summary>Gets the action to perform instead, if any.</summary>
        public IGameAction<TGame>? Alternative { get; }

        /// <summary>The action happened.</summary>
        /// <param name="time">How long it took, which is what the actor waits until its next turn. 0 is a free action.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="time"/> is negative.</exception>
        public static ActionResult<TGame> Done(long time)
        {
            if (time < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(time), time, "Must not be negative.");
            }

            return new ActionResult<TGame>(true, time, null, null);
        }

        /// <summary>The action could not be done and changed nothing. It is still the same actor's turn.</summary>
        /// <param name="reason">Why, to show to the player.</param>
        /// <returns>The result.</returns>
        public static ActionResult<TGame> Impossible(string? reason = null) => new ActionResult<TGame>(false, 0, reason, null);

        /// <summary>The action changed nothing, but another one fits. Walking into a goblin becomes an attack.</summary>
        /// <param name="alternative">The action to perform.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="alternative"/> is null.</exception>
        public static ActionResult<TGame> Instead(IGameAction<TGame> alternative) =>
            new ActionResult<TGame>(false, 0, null, alternative ?? throw new ArgumentNullException(nameof(alternative)));
    }
}
