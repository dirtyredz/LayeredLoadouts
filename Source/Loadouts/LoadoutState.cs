using RimWorld;
using Verse;

namespace LayeredLoadouts {

    public class LoadoutState : IExposable, ILoadReferenceable {

        public string name;
        // stable for the state's life, kept across renames; states are the same state when their ids are
        public int id = -1;
        public StateKind kind = StateKind.Manual;

        public bool IsManual => kind == StateKind.Manual;

        // for creating instances when loading/saving
        public LoadoutState() { }

        public LoadoutState(string name, StateKind kind = StateKind.Manual) {
            this.name = name;
            this.kind = kind;
            this.id = LoadoutManager.GetNextStateId();
        }

        // a driver-owned state, whose id is reserved rather than numbered
        public LoadoutState(string name, int id, StateKind kind) {
            this.name = name;
            this.id = id;
            this.kind = kind;
        }

        public override bool Equals(object obj) {
            return obj is LoadoutState ls && ls.id == id;
        }

        public override int GetHashCode() {
            return id;
        }

        public string GetUniqueLoadID() {
            return "LoadoutState-" + id;
        }

        public void ExposeData() {
            Scribe_Values.Look(ref id, nameof(id));
            Scribe_Values.Look(ref name, nameof(name));
            Scribe_Values.Look(ref kind, nameof(kind), StateKind.Manual);
        }

    }

}
