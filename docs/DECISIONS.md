# Decisions

- 2026-12-16: Forked from Compositable Loadouts @8c5d910 (LGPL-3.0, history kept); 1.7 only; declared incompatible with CL.
- 2026-12-16: Pawns have state sets (manual plus automatic Cold/Hot) rather than one active state; panic overrides manual only.
- 2026-12-16: Temperature uses deadband hysteresis (5/12 C, 30/24 C) to avoid flapping; limits stored in Celsius.
- 2026-12-16: The loadout is the single apparel authority, via a transpiler on `JobGiver_OptimizeApparel`, gated on verified IL anchors.
- 2026-12-16: No CL save compatibility; a one-way read-only import instead.
- 2026-12-16: csproj targets net8.0 with the .NET 10 reference pack (only SDK 8 is installed; the game runs .NET 10).
- 2026-12-16: Inherited `CL_*` Defs and `CompositableLoadouts.` keys stay for now; new Defs use `LL_`.
