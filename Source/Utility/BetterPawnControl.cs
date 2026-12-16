using System.Linq;
using Verse;

namespace LayeredLoadouts {

    // Support for Better Pawn Control mod to get/set an active loadout for a pawn. BPC stores one id per pawn, so
    // it sees the pawn's first manual state, and setting one makes it the pawn's only manual state.
    public static class BetterPawnControl {

        public static int GetLoadoutId(Pawn pawn) {
            var manual = pawn.TryGetComp<LoadoutComponent>()?.Loadout.ManualStates;
            return manual is { Count: > 0 } ? manual.First() : -1;
        }

        public static void SetLoadoutById(Pawn pawn, int id) {
            var states = LoadoutManager.States.Where(state => state.id == id);
            pawn.SetManualStates(states, immediatelyResolve: BetterPawnControl_EmergencyToggle_Patch.emergencyActive);
        }
    }
}
