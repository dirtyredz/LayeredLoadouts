using RimWorld;
using Verse;

namespace LayeredLoadouts {

    // Once loadouts decide apparel (`ApparelAuthority`), the Assign table's apparel policy column goes, and with it
    // the "Manage apparel policies" button and policy dropdown, vanilla 1.7's only ways into apparel policies. The
    // column's definition stays for other tables and mods; forced apparel is cleared from the loadout column instead
    // (`ForcedApparelControl`). Medical care, food and drug policies are untouched.
    [StaticConstructorOnStartup]
    public static class AssignTablePolicyColumn {

        static AssignTablePolicyColumn() => Apply();

        // run at startup and again when a game starts or loads; a no-op once the column is gone
        internal static void Apply() {
            ApparelAuthority.Refresh();
            if (!ApparelAuthority.Active) {
                Log.Message("[Layered Loadouts] authority: Active=false, Assign table apparel policy column left in place");
                return;
            }

            var table = DefDatabase<PawnTableDef>.GetNamedSilentFail(PolicyPatchAnchors.AssignTable);
            var column = DefDatabase<PawnColumnDef>.GetNamedSilentFail(PolicyPatchAnchors.PolicyColumn);
            if (table == null || column == null) return;

            var index = table.columns.IndexOf(column);
            if (index < 0) return;

            table.columns.RemoveAt(index);
            Log.Message("[Layered Loadouts] authority: Active=true, Assign table apparel policy column removed");
            // the gap which separated it from the next column
            if (index < table.columns.Count && table.columns[index].defName == PolicyPatchAnchors.PolicyColumnGap) {
                table.columns.RemoveAt(index);
            }
        }

    }

}
