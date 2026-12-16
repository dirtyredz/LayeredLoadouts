namespace LayeredLoadouts {

    // Game-free: loadouts decide apparel only while the transpiler is attached and found exactly the expected checks.
    public static class AuthorityDecision {

        public static bool Decide(bool transpilerAttached, int? checksFound, int expectedChecks) {
            return transpilerAttached && checksFound == expectedChecks;
        }

    }

}
