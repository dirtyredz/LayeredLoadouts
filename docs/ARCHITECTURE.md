# Architecture

Map only; file-level layout is in [STRUCTURE.md](../STRUCTURE.md).

- **State sets** (`Source/States/PawnStates`, game-free): each pawn holds manual and automatic state membership. Panic
  overrides only the manual subset; deleting the panic state restores participants. One transition path
  (`LoadoutActivation`) compares before/after sets and tests tag conditions against the active set.
- **Temperature driver** (`TemperatureBand`, `MapTemperatureTracker`, `TemperatureStates`): a MapComponent samples outdoor
  temperature every 250 ticks and commits a Cold/Hot band using deadbands. A flip syncs that map's pawns; the committed
  band is saved and restored silently after load. Limits persist in Celsius. `AutomaticStates` is the provider seam.
- **Apparel authority** (`Loadouts/ApparelAuthority`, `ApparelPriority`, `ApparelProjection`, `Patches/Apparel/`): a
  transpiler on `JobGiver_OptimizeApparel` makes two policy checks defer to the loadout. Ranking is strict: row, then
  rank, then vanilla score. The patch is on only if `PolicyPatchAnchors` verified its IL anchors; tests check the anchors
  against the installed game DLL.
- **Realisation**: `AI/ThinkNode_LoadoutRealisation` fetches missing items and unloads surplus (inherited from upstream).
- **Import** (`Tags/Import/`): `ClTagReader` reads a Compositable Loadouts save or settings file read-only (no CL
  assembly), `ClTagMapper` builds a plan with name conflicts and missing defs, `ClImportApplier` creates fresh states and
  tags. One-way; no CL save compatibility.
- **Tests**: game-free files are linked into `Tests/` (net8.0, xunit) and must not reference Verse/RimWorld/Unity.
