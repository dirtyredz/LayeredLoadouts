using System.Collections.Generic;
using System.Linq;
using Verse;

namespace LayeredLoadouts {

    // Supplies the automatic states that currently apply to a pawn, e.g. Cold from its map's temperature.
    public interface IAutomaticStateProvider {
        IEnumerable<int> StatesFor(Pawn pawn);
    }

    // The registered provider (the temperature driver, set at startup) and the pawn-side sync.
    public static class AutomaticStates {

        private sealed class NoAutomaticStates : IAutomaticStateProvider {
            public IEnumerable<int> StatesFor(Pawn pawn) => Enumerable.Empty<int>();
        }

        public static IAutomaticStateProvider Provider { get; set; } = new NoAutomaticStates();

        // brings the pawn's automatic membership in line with the provider, through the loadout's transition path.
        // After loading, membership is only restored: the pawn already wears what it had when the game was saved
        public static void Sync(Pawn pawn, bool afterLoad = false) {
            var loadout = pawn?.TryGetComp<LoadoutComponent>()?.Loadout;
            if (loadout == null) return;

            var states = Provider.StatesFor(pawn);
            if (afterLoad) {
                loadout.RestoreAutomaticStates(states);
            } else {
                loadout.SyncAutomaticStates(states);
            }
        }
    }

}
