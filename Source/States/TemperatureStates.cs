using System.Collections.Generic;
using System.Linq;
using Verse;

namespace LayeredLoadouts {

    // The Cold and Hot automatic states: their definitions in the state list, and which one a pawn is in, read from
    // the band its map is committed to. Only pawns on a map are synced, so caravans keep their last automatic states.
    public sealed class TemperatureStates : IAutomaticStateProvider {

        public IEnumerable<int> StatesFor(Pawn pawn) {
            var tracker = pawn?.MapHeld?.GetComponent<MapTemperatureTracker>();
            return TemperatureBand.StateIds(tracker?.Band ?? OutdoorBand.Mild);
        }

        // adds Cold and Hot to `states` if missing; existing ones keep their names, but are always automatic
        public static void EnsureDefined(List<LoadoutState> states) {
            Ensure(states, TemperatureBand.ColdStateId, "Cold");
            Ensure(states, TemperatureBand.HotStateId, "Hot");
        }

        private static void Ensure(List<LoadoutState> states, int id, string name) {
            var existing = states.FirstOrDefault(s => s.id == id);
            if (existing != null) {
                existing.kind = StateKind.Automatic;
                return;
            }
            states.Add(new LoadoutState(name, id, StateKind.Automatic));
        }
    }

}
