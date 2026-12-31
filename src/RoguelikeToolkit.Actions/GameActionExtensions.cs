#nullable enable

using System;

namespace RoguelikeToolkit.Actions
{
    /// <summary>Runs actions.</summary>
    public static class GameActionExtensions
    {
        private const int MaxAlternatives = 100;

        /// <summary>Performs an action, or what it says to do instead, until one is done or impossible.</summary>
        /// <typeparam name="TGame">What actions work on.</typeparam>
        /// <param name="action">The action to start with.</param>
        /// <param name="game">The game to act in.</param>
        /// <returns>The last result. It never has an <see cref="ActionResult{TGame}.Alternative"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="action"/> is null.</exception>
        /// <exception cref="InvalidOperationException">The actions keep pointing at each other.</exception>
        public static ActionResult<TGame> Run<TGame>(this IGameAction<TGame> action, TGame game)
        {
            if (action is null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            var current = action;
            for (var i = 0; i <= MaxAlternatives; i++)
            {
                var result = current.Perform(game);
                if (result.Alternative is null)
                {
                    return result;
                }

                current = result.Alternative;
            }

            throw new InvalidOperationException(
                $"'{action}' led to more than {MaxAlternatives} alternatives, the last one '{current}'. They probably point at each other.");
        }
    }
}
