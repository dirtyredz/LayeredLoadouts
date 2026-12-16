using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace LayeredLoadouts {

    // Hands vanilla's two apparel-policy checks in the optimizer to `ApparelAuthority`, which answers them from the
    // loadout for governed pawns and from the policy for everyone else (see `PolicyPatchAnchors` for the shape):
    //   if (... !currentApparelPolicy.filter.Allows(apparel) ...)            // worn, and candidate
    // becomes
    //   if (... !ApparelAuthority.PolicyAllowsWorn(currentApparelPolicy.filter, apparel, pawn) ...)
    // Recoloring, forced and locked apparel, the vacuum guard and every other check are untouched. If the method does
    // not have exactly the expected checks it is left as it is and the policy keeps its authority.
    [HarmonyPatch(typeof(JobGiver_OptimizeApparel), PolicyPatchAnchors.OptimizerMethod)]
    public static class OptimizeApparel_TryGiveJob_Patch {

        private static readonly MethodInfo allows = AccessTools.Method(typeof(ThingFilter), nameof(ThingFilter.Allows), new[] { typeof(Thing) });

        private static readonly MethodInfo[] replacements = {
            AccessTools.Method(typeof(ApparelAuthority), nameof(ApparelAuthority.PolicyAllowsWorn)),
            AccessTools.Method(typeof(ApparelAuthority), nameof(ApparelAuthority.PolicyAllowsCandidate)),
        };

        // how many policy checks the transpiler saw when it last ran; null until it has run
        public static int? ChecksFound { get; private set; }

        // whether our own transpiler is attached to the optimizer, as Harmony itself reports it
        public static bool IsAttached() {
            var target = AccessTools.Method(typeof(JobGiver_OptimizeApparel), PolicyPatchAnchors.OptimizerMethod, new[] { typeof(Pawn) });
            var info = target == null ? null : Harmony.GetPatchInfo(target);
            return info != null && info.Transpilers.Any(patch => patch.owner == ModBase.harmony?.Id);
        }

        public static IEnumerable<CodeInstruction> Transpiler(MethodBase __originalMethod, IEnumerable<CodeInstruction> instructions) {
            var insts = instructions.ToList();
            var checks = insts.Where(inst => inst.Calls(allows)).ToList();
            ChecksFound = checks.Count;
            Log.Message($"[Layered Loadouts] authority: transpiler ran on {__originalMethod.DeclaringType.Name}.{__originalMethod.Name}, found {checks.Count} policy checks (expected {PolicyPatchAnchors.PolicyChecks}), {(checks.Count == PolicyPatchAnchors.PolicyChecks ? "applying" : "not applying")}");

            if (checks.Count != PolicyPatchAnchors.PolicyChecks) {
                Utility.TranspilerError(__originalMethod,
                    $"Loadouts deciding apparel instead of the apparel policy (found {checks.Count} policy checks, expected {PolicyPatchAnchors.PolicyChecks}); the apparel policy stays in charge");
                return insts;
            }

            var result = new List<CodeInstruction>(insts.Count + checks.Count);
            foreach (var inst in insts) {
                var check = checks.IndexOf(inst);
                if (check < 0) {
                    result.Add(inst);
                    continue;
                }

                // stack: filter, apparel -> filter, apparel, pawn
                result.Add(new CodeInstruction(OpCodes.Ldarg_1).WithLabels(inst.ExtractLabels()).WithBlocks(inst.ExtractBlocks()));
                result.Add(new CodeInstruction(OpCodes.Call, replacements[check]));
            }

            ApparelAuthority.Refresh();
            return result;
        }

    }

}
