#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.Actions
{
    /// <summary>
    /// Everything that currently changes a creature's numbers: a sword adds to the damage it deals, armor takes from the damage it
    /// suffers, haste shortens its actions. Each modifier belongs to a source, and goes away together with it.
    /// <para>
    /// The order in which modifiers were added makes no difference: first all fixed amounts are added up, then all percentages.
    /// Two bonuses of 50% make 100%, not 125%.
    /// </para>
    /// <para>
    /// There is nothing to save. After loading, set the modifiers again from what the creature wears and suffers from.
    /// </para>
    /// <para>Not thread-safe.</para>
    /// </summary>
    /// <typeparam name="TStat">What names a number, usually an enum of yours.</typeparam>
    /// <typeparam name="TSource">What a modifier comes from: an item, a status.</typeparam>
    public sealed class ModifierSet<TStat, TSource>
        where TStat : notnull
        where TSource : notnull
    {
        private readonly List<Modifier> _modifiers = new List<Modifier>();

        /// <summary>Gets how many modifiers there are.</summary>
        public int Count => _modifiers.Count;

        /// <summary>Sets what a source does to a stat. It replaces what the same source did to the same stat before.</summary>
        /// <param name="stat">The number to change.</param>
        /// <param name="source">Where the change comes from.</param>
        /// <param name="add">A fixed amount, which may be negative.</param>
        /// <param name="percent">A percentage on top: 50 is half as much again, -50 is half, -100 is nothing left.</param>
        /// <exception cref="ArgumentNullException"><paramref name="stat"/> or <paramref name="source"/> is null.</exception>
        public void Set(TStat stat, TSource source, int add = 0, int percent = 0)
        {
            if (stat is null)
            {
                throw new ArgumentNullException(nameof(stat));
            }

            if (source is null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var modifier = new Modifier(stat, source, add, percent);
            var index = _modifiers.FindIndex(m => Same(m.Stat, stat) && Same(m.Source, source));
            if (index < 0)
            {
                _modifiers.Add(modifier);
            }
            else
            {
                _modifiers[index] = modifier;
            }
        }

        /// <summary>Removes everything a source does, for example because the item was taken off or the status ended.</summary>
        /// <param name="source">Where the changes came from.</param>
        /// <returns>False when it did nothing.</returns>
        public bool Remove(TSource source) => _modifiers.RemoveAll(m => Same(m.Source, source)) > 0;

        /// <summary>Applies all modifiers of a stat to a number.</summary>
        /// <param name="stat">Which modifiers to apply.</param>
        /// <param name="value">The number without modifiers, such as rolled damage.</param>
        /// <returns>
        /// (<paramref name="value"/> + amounts) × (100 + percentages) / 100, rounded down. Never negative, and never more than
        /// <see cref="int.MaxValue"/>.
        /// </returns>
        public int Apply(TStat stat, int value)
        {
            long amount = value;
            long percent = 100;
            foreach (var modifier in _modifiers)
            {
                if (Same(modifier.Stat, stat))
                {
                    amount += modifier.Add;
                    percent += modifier.Percent;
                }
            }

            if (amount <= 0 || percent <= 0)
            {
                return 0;
            }

            // Decimal, because the product of two sums can be too much for a long.
            var result = Math.Floor((decimal)amount * percent / 100);
            return (int)Math.Min(result, int.MaxValue);
        }

        private static bool Same<T>(T left, T right) => EqualityComparer<T>.Default.Equals(left, right);

        private readonly struct Modifier
        {
            public Modifier(TStat stat, TSource source, int add, int percent)
            {
                Stat = stat;
                Source = source;
                Add = add;
                Percent = percent;
            }

            public TStat Stat { get; }

            public TSource Source { get; }

            public int Add { get; }

            public int Percent { get; }
        }
    }
}
