#nullable enable

namespace RoguelikeToolkit.Actions
{
    /// <summary>
    /// Something a creature can do: walk, attack, drink. The player's input and the monsters' AI both only choose an action, so
    /// the rules are in one place and are the same for everyone.
    /// </summary>
    /// <typeparam name="TGame">What actions work on, usually the class that holds your game's state.</typeparam>
    public interface IGameAction<TGame>
    {
        /// <summary>
        /// Checks whether the action is possible, and does it. Unless it returns <see cref="ActionResult{TGame}.Done"/>, it must
        /// not have changed anything. Call <see cref="GameActionExtensions.Run"/> instead, which also follows alternatives.
        /// </summary>
        /// <param name="game">The game to act in.</param>
        /// <returns>What came of it.</returns>
        ActionResult<TGame> Perform(TGame game);
    }
}
