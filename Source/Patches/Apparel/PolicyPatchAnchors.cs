namespace LayeredLoadouts {

    // Game-free: the vanilla method shape the apparel-policy patch relies on, shared with the anchor test that reads
    // the installed Assembly-CSharp, so a game update that moves these fails a test rather than silently
    // re-enabling the policy.
    //
    // RimWorld 1.7 `JobGiver_OptimizeApparel.TryGiveJob(Pawn)` asks the pawn's apparel policy twice, in this order:
    //   1. worn apparel the policy disallows is taken off (a `RemoveApparel` job);
    //   2. apparel on the map the policy disallows is never a candidate to put on.
    // Both are `callvirt ThingFilter.Allows(Thing)` on `currentApparelPolicy.filter`, and no other call to it exists.
    public static class PolicyPatchAnchors {

        public const string OptimizerType = "RimWorld.JobGiver_OptimizeApparel";
        public const string OptimizerMethod = "TryGiveJob";
        public const string OptimizerParameterType = "Verse.Pawn";

        public const string FilterType = "Verse.ThingFilter";
        public const string FilterMethod = "Allows";
        public const string FilterParameterType = "Verse.Thing";

        public const int PolicyChecks = 2;
        public const int WornCheck = 0;
        public const int CandidateCheck = 1;

        // the Assign table column (and the gap after it) removed once the patch is in place
        public const string AssignTable = "Assign";
        public const string PolicyColumn = "Outfit";
        public const string PolicyColumnGap = "GapTiny";

    }

}
