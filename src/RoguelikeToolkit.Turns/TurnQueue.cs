#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.Turns
{
    /// <summary>
    /// Decides who acts next when actions take different amounts of time. Every actor waits for a moment on a shared clock;
    /// the earliest one has the turn. A slow action, or a slow actor, simply waits longer until the next one.
    /// <para>
    /// Actors with the same time act in the order they were scheduled. That is part of the contract, so replays match. The
    /// clock is a whole number for the same reason.
    /// </para>
    /// <para>Not thread-safe.</para>
    /// </summary>
    /// <typeparam name="TActor">
    /// What identifies an actor: an entity, an id, or a type of your own that also covers things like a poison tick. Its
    /// equality must not change while it is scheduled.
    /// </typeparam>
    public sealed class TurnQueue<TActor>
        where TActor : notnull
    {
        // A binary heap that knows where each actor is, so an actor can be moved or removed without searching for it.
        private readonly List<Entry> _heap = new List<Entry>();
        private readonly Dictionary<TActor, int> _slots = new Dictionary<TActor, int>();
        private long _nextOrder;

        /// <summary>Gets the clock: the time of the last turn that started. It never runs backwards.</summary>
        public long Now { get; private set; }

        /// <summary>Gets how many actors are scheduled, including the one whose turn it is.</summary>
        public int Count => _heap.Count;

        /// <summary>
        /// Lets an actor act once <paramref name="delay"/> has passed. Use it to add an actor, and to end its turn with what the
        /// action took. An actor is only scheduled once, so this replaces the time it was waiting for.
        /// </summary>
        /// <param name="actor">Who acts.</param>
        /// <param name="delay">Time from <see cref="Now"/>. With 0 it still acts after everyone already waiting for this moment.</param>
        /// <exception cref="ArgumentNullException"><paramref name="actor"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay"/> is negative.</exception>
        /// <exception cref="OverflowException">The clock would run past <see cref="long.MaxValue"/>.</exception>
        public void Schedule(TActor actor, long delay)
        {
            if (delay < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(delay), delay, "Must not be negative.");
            }

            var time = checked(Now + delay);
            Remove(actor);
            Add(actor, time);
        }

        /// <summary>
        /// Starts the next turn: moves the clock to it and returns whose it is. It stays that actor's turn, however often this
        /// is called, until the actor is scheduled again or removed. So a game can stop here to wait for the player, or to save.
        /// </summary>
        /// <param name="actor">Whose turn it is.</param>
        /// <returns>False when nobody is scheduled.</returns>
        public bool TryStartTurn(out TActor actor)
        {
            if (_heap.Count == 0)
            {
                actor = default!;
                return false;
            }

            Now = _heap[0].Time;
            actor = _heap[0].Actor;
            return true;
        }

        /// <summary>Takes an actor out, for example because it died. Also works during its own turn.</summary>
        /// <param name="actor">Who leaves.</param>
        /// <returns>False when the actor was not scheduled.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="actor"/> is null.</exception>
        public bool Remove(TActor actor)
        {
            if (!_slots.Remove(actor, out var slot))
            {
                return false;
            }

            var last = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            if (slot < _heap.Count)
            {
                // The last entry fills the gap. It may belong above or below it, and at most one of these moves it.
                MoveUp(slot, last);
                MoveDown(_slots[last.Actor], last);
            }

            return true;
        }

        /// <summary>Removes everyone and sets the clock to 0.</summary>
        public void Clear()
        {
            _heap.Clear();
            _slots.Clear();
            _nextOrder = 0;
            Now = 0;
        }

        /// <summary>Copies the whole state, for a save file or to show who acts next.</summary>
        /// <returns>The clock, and everyone scheduled in the order they will act.</returns>
        public TurnQueueSnapshot<TActor> Capture()
        {
            var entries = _heap.ToArray();
            Array.Sort(entries, (a, b) => a.IsBefore(b) ? -1 : b.IsBefore(a) ? 1 : 0);
            return new TurnQueueSnapshot<TActor>(Now, Array.ConvertAll(entries, e => new ScheduledTurn<TActor>(e.Actor, e.Time)));
        }

        /// <summary>Replaces the whole state with a captured one. When it throws, nothing has changed.</summary>
        /// <param name="snapshot">A value from <see cref="Capture"/>, or built from loaded data.</param>
        /// <exception cref="ArgumentException">
        /// The turns are missing, out of order or before the clock, or an actor is null or there twice.
        /// </exception>
        public void Restore(TurnQueueSnapshot<TActor> snapshot)
        {
            if (snapshot.Turns is null)
            {
                throw new ArgumentException("The snapshot has no turns.", nameof(snapshot));
            }

            var actors = new HashSet<TActor>();
            var earliest = snapshot.Now;
            foreach (var turn in snapshot.Turns)
            {
                if (turn.Time < earliest)
                {
                    throw new ArgumentException("The turns are out of order, or before the clock.", nameof(snapshot));
                }

                if (turn.Actor is null || !actors.Add(turn.Actor))
                {
                    throw new ArgumentException($"Actor '{turn.Actor}' is null or scheduled twice.", nameof(snapshot));
                }

                earliest = turn.Time;
            }

            Clear();
            Now = snapshot.Now;
            foreach (var turn in snapshot.Turns)
            {
                Add(turn.Actor, turn.Time);
            }
        }

        private void Add(TActor actor, long time)
        {
            var entry = new Entry(actor, time, _nextOrder++);
            _heap.Add(entry);
            MoveUp(_heap.Count - 1, entry);
        }

        private void MoveUp(int slot, Entry entry)
        {
            while (slot > 0)
            {
                var parent = (slot - 1) / 2;
                if (!entry.IsBefore(_heap[parent]))
                {
                    break;
                }

                Put(slot, _heap[parent]);
                slot = parent;
            }

            Put(slot, entry);
        }

        private void MoveDown(int slot, Entry entry)
        {
            for (var child = (2 * slot) + 1; child < _heap.Count; child = (2 * slot) + 1)
            {
                if (child + 1 < _heap.Count && _heap[child + 1].IsBefore(_heap[child]))
                {
                    child++;
                }

                if (!_heap[child].IsBefore(entry))
                {
                    break;
                }

                Put(slot, _heap[child]);
                slot = child;
            }

            Put(slot, entry);
        }

        private void Put(int slot, Entry entry)
        {
            _heap[slot] = entry;
            _slots[entry.Actor] = slot;
        }

        private readonly struct Entry
        {
            private readonly long _order;

            public Entry(TActor actor, long time, long order)
            {
                Actor = actor;
                Time = time;
                _order = order;
            }

            public TActor Actor { get; }

            public long Time { get; }

            public bool IsBefore(in Entry other) => Time != other.Time ? Time < other.Time : _order < other._order;
        }
    }
}
