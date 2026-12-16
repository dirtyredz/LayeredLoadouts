using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {

    // A pawn's state membership, by stable state id. Manual states are the player's; automatic states are pushed by
    // a driver; while panicking, the panic state (or nothing) stands in for the manual states, which are kept and
    // come back when panic ends. Automatic states keep applying throughout. Game-free so it can be tested alone.
    public sealed class PawnStates {

        public const int NoState = -1;

        private readonly SortedSet<int> manual = new SortedSet<int>();
        private readonly SortedSet<int> automatic = new SortedSet<int>();
        private bool inPanic;
        private int panicState = NoState;
        private SortedSet<int> effective;

        public IReadOnlySet<int> Manual => manual;
        public IReadOnlySet<int> Automatic => automatic;
        public bool InPanic => inPanic;
        public int PanicState => panicState;

        // the states applied tag conditions test against; a new set after every change, so callers may keep one
        public IReadOnlySet<int> Effective {
            get {
                if (effective != null) return effective;

                effective = new SortedSet<int>(inPanic ? PanicOverride() : manual);
                effective.UnionWith(automatic);
                return effective;
            }
        }

        private IEnumerable<int> PanicOverride() {
            if (panicState != NoState) yield return panicState;
        }

        // false if nothing changed, including while panicking, when manual states can't be changed
        public bool SetManual(int id, bool member) {
            if (inPanic || id < 0) return false;
            return Changed(member ? manual.Add(id) : manual.Remove(id));
        }

        public bool ReplaceManual(IEnumerable<int> ids) {
            if (inPanic) return false;
            return Replace(manual, ids);
        }

        // the driver's path, which works during panic too
        public bool SetAutomatic(IEnumerable<int> ids) => Replace(automatic, ids);

        // `id` may be NoState, panicking into no manual state at all
        public bool EnterPanic(int id) {
            if (inPanic && panicState == id) return false;
            inPanic = true;
            panicState = id < 0 ? NoState : id;
            return Changed(true);
        }

        public bool ExitPanic() {
            if (!inPanic) return false;
            inPanic = false;
            panicState = NoState;
            return Changed(true);
        }

        // drops a deleted state everywhere; a pawn panicking into it keeps panicking, into no state
        public bool Forget(int id) {
            var changed = manual.Remove(id) | automatic.Remove(id);
            if (panicState == id) {
                panicState = NoState;
                changed = true;
            }
            return Changed(changed);
        }

        // persistence: manual membership and panic only, automatic membership belongs to the driver
        public List<int> ManualForSaving() => manual.ToList();

        public void Load(IEnumerable<int> manualIds, bool panicking, int panic) {
            manual.Clear();
            if (manualIds != null) manual.UnionWith(manualIds.Where(id => id >= 0));
            inPanic = panicking;
            panicState = panicking && panic >= 0 ? panic : NoState;
            effective = null;
        }

        private bool Replace(SortedSet<int> set, IEnumerable<int> ids) {
            var next = new SortedSet<int>((ids ?? Enumerable.Empty<int>()).Where(id => id >= 0));
            if (next.SetEquals(set)) return false;

            set.Clear();
            set.UnionWith(next);
            return Changed(true);
        }

        private bool Changed(bool changed) {
            if (changed) effective = null;
            return changed;
        }
    }

}
