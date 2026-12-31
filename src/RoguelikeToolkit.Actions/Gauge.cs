#nullable enable

using System;

namespace RoguelikeToolkit.Actions
{
    /// <summary>An amount between 0 and a maximum, such as health, mana or food.</summary>
    public sealed class Gauge
    {
        /// <summary>Creates a full gauge.</summary>
        /// <param name="max">The maximum.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative.</exception>
        public Gauge(int max)
            : this(max, max)
        {
        }

        /// <summary>Creates a gauge, for example from a save file.</summary>
        /// <param name="current">The amount.</param>
        /// <param name="max">The maximum.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="max"/> is negative, or <paramref name="current"/> is not between 0 and <paramref name="max"/>.
        /// </exception>
        public Gauge(int current, int max)
        {
            ThrowIfNegative(max, nameof(max));
            if (current < 0 || current > max)
            {
                throw new ArgumentOutOfRangeException(nameof(current), current, $"Must be between 0 and {max}.");
            }

            Current = current;
            Max = max;
        }

        /// <summary>Gets the amount.</summary>
        public int Current { get; private set; }

        /// <summary>Gets the maximum.</summary>
        public int Max { get; private set; }

        /// <summary>Gets a value indicating whether nothing is left.</summary>
        public bool IsEmpty => Current == 0;

        /// <summary>Takes some away, down to 0.</summary>
        /// <param name="amount">How much to take.</param>
        /// <returns>How much was really taken, which is less when there was not enough.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is negative.</exception>
        public int Reduce(int amount)
        {
            ThrowIfNegative(amount, nameof(amount));
            var taken = Math.Min(amount, Current);
            Current -= taken;
            return taken;
        }

        /// <summary>Gives some back, up to the maximum.</summary>
        /// <param name="amount">How much to give.</param>
        /// <returns>How much was really given, which is less when it was almost full.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="amount"/> is negative.</exception>
        public int Restore(int amount)
        {
            ThrowIfNegative(amount, nameof(amount));
            var given = Math.Min(amount, Max - Current);
            Current += given;
            return given;
        }

        /// <summary>Changes the maximum. What no longer fits is lost.</summary>
        /// <param name="max">The new maximum.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="max"/> is negative.</exception>
        public void SetMax(int max)
        {
            ThrowIfNegative(max, nameof(max));
            Max = max;
            Current = Math.Min(Current, max);
        }

        /// <inheritdoc/>
        public override string ToString() => $"{Current}/{Max}";

        private static void ThrowIfNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must not be negative.");
            }
        }
    }
}
