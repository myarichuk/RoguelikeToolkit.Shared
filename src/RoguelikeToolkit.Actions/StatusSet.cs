#nullable enable

using System;
using System.Collections.Generic;

namespace RoguelikeToolkit.Actions
{
    /// <summary>
    /// The statuses a creature has for a while: poisoned, hasted, blind. It only keeps the time. What a status does is up to the
    /// game, which asks for what happened with <see cref="TryAdvance"/>.
    /// <para>
    /// Times are whole numbers on a clock of the game's own, such as <c>TurnQueue.Now</c>. That clock must not go back to 0 while
    /// anyone has a status.
    /// </para>
    /// <para>Not thread-safe.</para>
    /// </summary>
    /// <typeparam name="TStatus">What names a status: an enum, an id, or a definition object of yours.</typeparam>
    public sealed class StatusSet<TStatus>
        where TStatus : notnull
    {
        /// <summary>A time that never comes, for a status that lasts until it is removed.</summary>
        public const long Never = long.MaxValue;

        // A creature has a handful at most, so searching a list beats anything clever.
        private readonly List<ActiveStatus<TStatus>> _active = new List<ActiveStatus<TStatus>>();

        /// <summary>Creates an empty set.</summary>
        public StatusSet() => Active = _active.AsReadOnly();

        /// <summary>Gets all statuses, the oldest first. This is also what belongs in a save file.</summary>
        public IReadOnlyList<ActiveStatus<TStatus>> Active { get; }

        /// <summary>Returns whether the creature has a status.</summary>
        /// <param name="status">The status.</param>
        /// <returns>True until <see cref="TryAdvance"/> has reported its end.</returns>
        public bool Has(TStatus status) => IndexOf(status) >= 0;

        /// <summary>
        /// Gives the creature a status, or more of one that it has. A status that already ticks keeps its rhythm, so getting
        /// it again does not put off the next tick.
        /// </summary>
        /// <param name="status">The status.</param>
        /// <param name="now">The time on the game's clock.</param>
        /// <param name="duration">How long it lasts, or <see cref="Never"/>.</param>
        /// <param name="period">
        /// Time between ticks, or 0 for none. The first tick comes after one period, and the last one can fall on the end: a
        /// duration of 500 with a period of 100 makes 5 ticks.
        /// </param>
        /// <param name="strength">How strong it is. What that means is up to the game.</param>
        /// <param name="stacking">What to do when the creature already has it.</param>
        /// <exception cref="ArgumentNullException"><paramref name="status"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="now"/> or <paramref name="period"/> is negative, <paramref name="duration"/> or
        /// <paramref name="strength"/> is not positive, or <paramref name="stacking"/> is unknown.
        /// </exception>
        /// <exception cref="InvalidOperationException">
        /// Something happened up to <paramref name="now"/> that <see cref="TryAdvance"/> has not reported yet.
        /// </exception>
        public void Apply(
            TStatus status,
            long now,
            long duration,
            long period = 0,
            int strength = 1,
            StatusStacking stacking = StatusStacking.KeepBest)
        {
            if (status is null)
            {
                throw new ArgumentNullException(nameof(status));
            }

            ThrowIfLess(now, 0, nameof(now));
            ThrowIfLess(duration, 1, nameof(duration));
            ThrowIfLess(period, 0, nameof(period));
            ThrowIfLess(strength, 1, nameof(strength));
            if (stacking < StatusStacking.KeepBest || stacking > StatusStacking.AddStrength)
            {
                throw new ArgumentOutOfRangeException(nameof(stacking), stacking, "Unknown value.");
            }

            var next = IndexOfNextEvent();
            if (next >= 0 && _active[next].NextEventAt <= now)
            {
                // Otherwise a status that ended long ago would come back to life, or old ticks would get the new strength.
                throw new InvalidOperationException($"Call {nameof(TryAdvance)} until it returns false first, up to the time {now}.");
            }

            var endsAt = Add(now, duration);
            var nextTickAt = period == 0 ? Never : Add(now, period);
            var index = IndexOf(status);
            if (index < 0)
            {
                _active.Add(new ActiveStatus<TStatus>(status, strength, endsAt, period, nextTickAt));
                return;
            }

            var old = _active[index];
            _active[index] = new ActiveStatus<TStatus>(
                old.Status,
                stacking == StatusStacking.AddStrength
                    ? (int)Math.Min((long)old.Strength + strength, int.MaxValue)
                    : Math.Max(old.Strength, strength),
                stacking == StatusStacking.AddTime ? Add(old.EndsAt, duration) : Math.Max(old.EndsAt, endsAt),
                period,
                period == 0 ? Never : Math.Min(old.NextTickAt, nextTickAt));
        }

        /// <summary>
        /// Reports the next thing that happened up to now, in the order it happened. Call it until it returns false. A status that
        /// ended is already gone when this reports it.
        /// </summary>
        /// <param name="now">The time on the game's clock.</param>
        /// <param name="happened">A status that ticked or ended.</param>
        /// <returns>False when nothing else happened yet.</returns>
        public bool TryAdvance(long now, out StatusEvent<TStatus> happened)
        {
            var index = IndexOfNextEvent();
            if (index < 0 || _active[index].NextEventAt > now || _active[index].NextEventAt == Never)
            {
                happened = default;
                return false;
            }

            var status = _active[index];
            if (status.NextTickAt <= status.EndsAt)
            {
                happened = new StatusEvent<TStatus>(status.Status, status.Strength, status.NextTickAt, hasEnded: false);
                _active[index] = new ActiveStatus<TStatus>(
                    status.Status, status.Strength, status.EndsAt, status.Period, Add(status.NextTickAt, status.Period));
            }
            else
            {
                happened = new StatusEvent<TStatus>(status.Status, status.Strength, status.EndsAt, hasEnded: true);
                _active.RemoveAt(index);
            }

            return true;
        }

        /// <summary>Takes a status away early, for example with an antidote. <see cref="TryAdvance"/> does not report it.</summary>
        /// <param name="status">The status.</param>
        /// <returns>False when the creature did not have it.</returns>
        public bool Remove(TStatus status)
        {
            var index = IndexOf(status);
            if (index < 0)
            {
                return false;
            }

            _active.RemoveAt(index);
            return true;
        }

        /// <summary>Takes all statuses away.</summary>
        public void Clear() => _active.Clear();

        /// <summary>Replaces all statuses with saved ones. When it throws, nothing has changed.</summary>
        /// <param name="statuses">What <see cref="Active"/> returned, or the same from a save file.</param>
        /// <exception cref="ArgumentNullException"><paramref name="statuses"/> is null.</exception>
        /// <exception cref="ArgumentException">A status is null, there twice, or has impossible values.</exception>
        public void Restore(IEnumerable<ActiveStatus<TStatus>> statuses)
        {
            var restored = new List<ActiveStatus<TStatus>>(statuses ?? throw new ArgumentNullException(nameof(statuses)));
            var seen = new HashSet<TStatus>();
            foreach (var status in restored)
            {
                var ticks = status.Period > 0;
                if (status.Status is null || status.Strength < 1 || status.EndsAt < 0 || status.Period < 0 || status.NextTickAt < 0
                    || (!ticks && status.NextTickAt != Never) || !seen.Add(status.Status))
                {
                    throw new ArgumentException($"Status '{status.Status}' is there twice or has impossible values.", nameof(statuses));
                }
            }

            _active.Clear();
            _active.AddRange(restored);
        }

        private static long Add(long time, long duration) => duration > Never - time ? Never : time + duration;

        private static void ThrowIfLess(long value, long least, string name)
        {
            if (value < least)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be at least {least}.");
            }
        }

        private int IndexOf(TStatus status) => _active.FindIndex(s => EqualityComparer<TStatus>.Default.Equals(s.Status, status));

        // The earliest, and among equals the one the creature has had longest.
        private int IndexOfNextEvent()
        {
            var next = -1;
            for (var i = 0; i < _active.Count; i++)
            {
                if (next < 0 || _active[i].NextEventAt < _active[next].NextEventAt)
                {
                    next = i;
                }
            }

            return next;
        }
    }
}
