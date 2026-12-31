#nullable enable

namespace RoguelikeToolkit.Actions
{
    /// <summary>Some of the same item in one slot of an <see cref="Inventory{TItem}"/>.</summary>
    /// <typeparam name="TItem">What an item is.</typeparam>
    public readonly struct ItemStack<TItem>
        where TItem : notnull
    {
        /// <summary>Creates a value. <see cref="Inventory{TItem}.Restore"/> checks it.</summary>
        /// <param name="item">The item.</param>
        /// <param name="count">How many of it.</param>
        public ItemStack(TItem item, int count)
        {
            Item = item;
            Count = count;
        }

        /// <summary>Gets the item.</summary>
        public TItem Item { get; }

        /// <summary>Gets how many of it there are.</summary>
        public int Count { get; }
    }
}
