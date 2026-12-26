#nullable enable

using System;

namespace RoguelikeToolkit.HexGrid
{
    /// <summary>
    /// A binary heap of cell indexes. No two different entries compare equal, so the order they come out in depends only on
    /// what was put in, never on the shape of the heap. That is what makes ties in the pathfinding a contract.
    /// </summary>
    internal sealed class HexQueue
    {
        private Entry[] _entries = new Entry[64];
        private int _count;

        public void Clear() => _count = 0;

        public void Enqueue(in Entry entry)
        {
            if (_count == _entries.Length)
            {
                Array.Resize(ref _entries, _count * 2);
            }

            var slot = _count++;
            while (slot > 0)
            {
                var parent = (slot - 1) / 2;
                if (!entry.IsBefore(_entries[parent]))
                {
                    break;
                }

                _entries[slot] = _entries[parent];
                slot = parent;
            }

            _entries[slot] = entry;
        }

        public bool TryDequeue(out Entry first)
        {
            if (_count == 0)
            {
                first = default;
                return false;
            }

            first = _entries[0];
            var moved = _entries[--_count];
            var slot = 0;
            for (var child = 1; child < _count; child = (2 * slot) + 1)
            {
                if (child + 1 < _count && _entries[child + 1].IsBefore(_entries[child]))
                {
                    child++;
                }

                if (!_entries[child].IsBefore(moved))
                {
                    break;
                }

                _entries[slot] = _entries[child];
                slot = child;
            }

            _entries[slot] = moved;
            return true;
        }

        /// <summary>Ordered by estimated total, then by estimated remaining cost, then by cell index.</summary>
        internal readonly struct Entry
        {
            public Entry(long total, long remaining, int index)
            {
                Total = total;
                Remaining = remaining;
                Index = index;
            }

            public long Total { get; }

            public long Remaining { get; }

            public int Index { get; }

            public bool IsBefore(in Entry other)
            {
                if (Total != other.Total)
                {
                    return Total < other.Total;
                }

                return Remaining != other.Remaining ? Remaining < other.Remaining : Index < other.Index;
            }
        }
    }
}
