#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.Actions
{
    /// <summary>
    /// What a creature carries: a limited number of slots, where equal items can share one.
    /// <para>Not thread-safe.</para>
    /// </summary>
    /// <typeparam name="TItem">
    /// What an item is. Equal items are interchangeable, so for potions this can be their kind, while a sword with scratches of
    /// its own should only be equal to itself. Equality must not change while an item is carried.
    /// </typeparam>
    public sealed class Inventory<TItem>
        where TItem : notnull
    {
        private readonly List<ItemStack<TItem>> _stacks = new List<ItemStack<TItem>>();

        /// <summary>Creates an empty inventory.</summary>
        /// <param name="slots">How many stacks fit.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="slots"/> is negative.</exception>
        public Inventory(int slots)
        {
            if (slots < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(slots), slots, "Must not be negative.");
            }

            Slots = slots;
            Stacks = _stacks.AsReadOnly();
        }

        /// <summary>Gets how many stacks fit.</summary>
        public int Slots { get; }

        /// <summary>Gets what is in the used slots, the oldest first. This is also what belongs in a save file.</summary>
        public IReadOnlyList<ItemStack<TItem>> Stacks { get; }

        /// <summary>Returns how many of an item there are, in all slots together.</summary>
        /// <param name="item">The item.</param>
        /// <returns>The number, 0 when there are none.</returns>
        public int CountOf(TItem item)
        {
            var count = 0;
            foreach (var stack in _stacks)
            {
                count += Same(stack.Item, item) ? stack.Count : 0;
            }

            return count;
        }

        /// <summary>Puts in as many as fit, first on top of equal items and then into free slots.</summary>
        /// <param name="item">The item.</param>
        /// <param name="count">How many.</param>
        /// <param name="maxStack">How many of this item share a slot.</param>
        /// <returns>How many went in. The rest stays where it was, for example on the floor.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="item"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="count"/> or <paramref name="maxStack"/> is not positive.
        /// </exception>
        public int Add(TItem item, int count = 1, int maxStack = 1)
        {
            if (item is null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            ThrowIfNotPositive(count, nameof(count));
            ThrowIfNotPositive(maxStack, nameof(maxStack));

            var left = count;
            for (var i = 0; i < _stacks.Count && left > 0; i++)
            {
                var stack = _stacks[i];
                if (stack.Count < maxStack && Same(stack.Item, item))
                {
                    var moved = Math.Min(left, maxStack - stack.Count);
                    _stacks[i] = new ItemStack<TItem>(stack.Item, stack.Count + moved);
                    left -= moved;
                }
            }

            while (left > 0 && _stacks.Count < Slots)
            {
                var moved = Math.Min(left, maxStack);
                _stacks.Add(new ItemStack<TItem>(item, moved));
                left -= moved;
            }

            return count - left;
        }

        /// <summary>Takes items out, all of them or none. An emptied slot is free again, and later ones move up.</summary>
        /// <param name="item">The item.</param>
        /// <param name="count">How many.</param>
        /// <returns>False when there are not enough, and then nothing was taken.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is not positive.</exception>
        public bool TryRemove(TItem item, int count = 1)
        {
            ThrowIfNotPositive(count, nameof(count));
            if (CountOf(item) < count)
            {
                return false;
            }

            // From the back, so that the fullest stacks, which are the oldest, stay full.
            for (var i = _stacks.Count - 1; count > 0; i--)
            {
                var stack = _stacks[i];
                if (!Same(stack.Item, item))
                {
                    continue;
                }

                if (stack.Count > count)
                {
                    _stacks[i] = new ItemStack<TItem>(stack.Item, stack.Count - count);
                }
                else
                {
                    _stacks.RemoveAt(i);
                }

                count -= Math.Min(count, stack.Count);
            }

            return true;
        }

        /// <summary>Replaces everything with saved stacks. When it throws, nothing has changed.</summary>
        /// <param name="stacks">What <see cref="Stacks"/> returned, or the same from a save file.</param>
        /// <exception cref="ArgumentNullException"><paramref name="stacks"/> is null.</exception>
        /// <exception cref="ArgumentException">There are more stacks than slots, or an item is null or its count not positive.</exception>
        public void Restore(IEnumerable<ItemStack<TItem>> stacks)
        {
            var restored = new List<ItemStack<TItem>>(stacks ?? throw new ArgumentNullException(nameof(stacks)));
            if (restored.Count > Slots || restored.Exists(stack => stack.Item is null || stack.Count < 1))
            {
                throw new ArgumentException($"More than {Slots} stacks, or a stack without an item.", nameof(stacks));
            }

            _stacks.Clear();
            _stacks.AddRange(restored);
        }

        private static bool Same(TItem left, TItem right) => EqualityComparer<TItem>.Default.Equals(left, right);

        private static void ThrowIfNotPositive(int value, string name)
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive.");
            }
        }
    }
}
