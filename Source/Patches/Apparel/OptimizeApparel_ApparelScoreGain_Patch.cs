using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    // Apparel an active tag asks for outscores everything else, and competing garments are ordered by the row asking
    // for them, then their rank, then vanilla's score (see `ApparelPriority`). Apparel no active tag asks for keeps
    // vanilla's score.
    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreRaw))]
    public static class OptimizeApparel_ApparelScoreGain_Patch {

        public static void Postfix(Pawn pawn, Apparel ap, ref float __result) {
            var standing = pawn?.GetComp<LoadoutComponent>()?.Loadout.ApparelStanding(pawn, ap);
            if (standing is not { } s) return;

            if (s.betterWorn) {
                // a better member of the same item is worn, never swap back to this one
                __result = -1000f;
                return;
            }

            var raw = __result;
            if (raw >= 0 && ModBase.settings.biasLoadBearingItems && Utility.massBoostingClothes.TryGetValue(ap.def, out var func)) {
                var hasQuality = ap.TryGetQuality(out var quality);
                var score = func(hasQuality ? quality : QualityCategory.Normal);
                raw += Mathf.Lerp(0.16f, 0.24f, score / 135f);
            }

            __result = ApparelPriority.Score(s.row, s.rank, s.members, raw);
        }

    }

}
