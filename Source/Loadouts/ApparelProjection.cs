using System;
using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {
    internal sealed class ApparelProjection<T> where T : class {
        public readonly List<T> Worn = new();
        public readonly List<(T item, T winner)> Blocked = new();

        // Each request is one item, with its alternatives in rank order. Only a winning member reserves slots.
        public ApparelProjection(IEnumerable<IEnumerable<T>> requests, Func<T, T, bool> overlaps) {
            foreach (var alternatives in requests) {
                T first = null;
                T blocker = null;
                foreach (var candidate in alternatives) {
                    var winner = Worn.FirstOrDefault(worn => overlaps(worn, candidate));
                    if (winner == null) {
                        Worn.Add(candidate);
                        blocker = null;
                        break;
                    }
                    first ??= candidate;
                    blocker ??= winner;
                }
                if (blocker != null) Blocked.Add((first, blocker));
            }
        }
    }
}
