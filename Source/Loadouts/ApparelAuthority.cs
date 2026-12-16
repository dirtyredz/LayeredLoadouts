using RimWorld;
using Verse;

namespace LayeredLoadouts {

    // The loadout is the only thing deciding what a governed pawn wears: the pawn's vanilla apparel policy neither
    // strips nor withholds apparel from them. The policy itself (`pawn.outfits`) is left in place and untouched, so
    // vanilla and other mods reading it keep working; only its two checks in the apparel optimizer are answered here.
    // Authority is on only while Harmony reports our transpiler attached to the optimizer and it found both checks;
    // otherwise the policy keeps its say (and its column). It is decided again when a game starts or loads.
    public static class ApparelAuthority {

        public static bool Active { get; private set; }

        internal static void Refresh() {
            var attached = OptimizeApparel_TryGiveJob_Patch.IsAttached();
            var found = OptimizeApparel_TryGiveJob_Patch.ChecksFound;
            var active = AuthorityDecision.Decide(attached, found, PolicyPatchAnchors.PolicyChecks);
            if (active == Active) return;

            Active = active;
            Log.Message($"[Layered Loadouts] authority: Active={Active} (transpiler attached={attached}, policy checks found={found?.ToString() ?? "not yet run"})");
        }

        // spawned player colonists holding a loadout; quest lodgers and pawns with locked apparel stay vanilla
        public static bool Governs(Pawn pawn) {
            return Active && pawn.Spawned && pawn.IsValidLoadoutHolder() && pawn.TryGetComp<LoadoutComponent>() != null;
        }

        // vanilla's check of worn apparel: a governed pawn is never stripped by their policy. Garments the loadout no
        // longer wants are taken off by `ThinkNode_LoadoutRealisation` instead
        public static bool PolicyAllowsWorn(ThingFilter filter, Thing apparel, Pawn pawn) {
            return Governs(pawn) || filter.Allows(apparel);
        }

        // vanilla's check of apparel to put on: a governed pawn whose loadout asks for apparel only puts on what its
        // active tags ask for (even when none is active), one whose loadout asks for none may put on anything
        public static bool PolicyAllowsCandidate(ThingFilter filter, Thing apparel, Pawn pawn) {
            if (!Governs(pawn)) return filter.Allows(apparel);

            var loadout = pawn.GetComp<LoadoutComponent>().Loadout;
            return !loadout.ConfiguresApparel || loadout.Desires(apparel);
        }

        // whether the pawn's policy stops them wearing what their loadout asks for, which only happens while the
        // policy still has a say
        public static bool PolicyVetoes(Pawn pawn, Thing apparel) {
            return !Active && pawn.outfits?.CurrentApparelPolicy is { } policy && !policy.filter.Allows(apparel);
        }

        public static bool PolicyVetoes(Pawn pawn, ThingDef def) {
            return !Active && pawn.outfits?.CurrentApparelPolicy is { } policy && !policy.filter.Allows(def);
        }

    }

}
