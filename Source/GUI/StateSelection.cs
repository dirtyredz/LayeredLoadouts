using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {
    internal sealed class StateSelection {
        private HashSet<int> preview;
        public bool Live => preview == null;
        public IReadOnlySet<int> Shown(IReadOnlySet<int> effective) => preview ?? effective;
        public void Reset() => preview = null;
        public void Clear() => preview = new HashSet<int>();

        public void Toggle(int id, IReadOnlySet<int> effective) {
            preview ??= new HashSet<int>(effective);
            if (!preview.Remove(id)) preview.Add(id);
        }

        public static string Label(IEnumerable<string> manual, IEnumerable<string> automatic, string empty, string badge) {
            var label = string.Join(" + ", manual.Concat(automatic.Select(name => $"{name} {badge}")));
            return label.Length == 0 ? empty : label;
        }

        // The last selected state is isolated in Compare. Prefer an automatic state to show its contribution.
        public static int Focus(IEnumerable<int> ordered, IReadOnlySet<int> shown) =>
            ordered.Where(shown.Contains).DefaultIfEmpty(PawnStates.NoState).Last();
    }
}
