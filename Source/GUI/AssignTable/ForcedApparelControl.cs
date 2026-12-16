using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    // vanilla's "Clear forced" button and forced apparel tooltip, which lived in the apparel policy column
    public static class ForcedApparelControl {

        // only while loadouts decide apparel, otherwise vanilla's policy column still shows it
        public static bool Shown(Pawn pawn) {
            return ApparelAuthority.Active && (pawn.outfits?.forcedHandler.SomethingIsForced ?? false);
        }

        public static void Draw(Rect rect, Pawn pawn) {
            if (Widgets.ButtonText(rect, "ClearForcedApparel".Translate())) {
                pawn.outfits.forcedHandler.Reset();
            }

            if (Mouse.IsOver(rect)) {
                TooltipHandler.TipRegion(rect, () => "ForcedApparel".Translate() + ":\n"
                    + string.Concat(pawn.outfits.forcedHandler.ForcedApparel.Select(ap => "\n   " + ap.LabelCap)),
                    pawn.GetHashCode() * 612);
            }
        }

    }

}
