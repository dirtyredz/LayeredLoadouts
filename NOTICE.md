# NOTICE

Layered Loadouts is a modified version of **Compositable Loadouts** by Wiri (simplyWiri).

- Upstream: https://github.com/simplyWiri/Loadout-Compositing
- Forked from upstream commit `8c5d910657afe592d5190e9d0c3a9625422fd3bf` (2026-10-28, "Add binary"),
  with full upstream history kept in this repository.
- Fork maintainer: dirtyredz. Fork started 2026-12-16.
- License: GNU LGPL-3.0, unchanged (see `LICENSE`). Upstream credits are kept in `About/About.xml`:
  Wiri; DrowsyCorgi (NotooShabby) for Awesome Inventory; Madman666 for the textures.

## Changes from upstream

The full record is `git log 8c5d910..HEAD`. In summary, as of 2026-12-16:

- Identity: mod name, `packageId`, Harmony id, assembly name and C# namespace renamed
  (`About/About.xml`, `Source/**/*.cs`, `Defs/*.xml`, `Analyzer.xml`).
- Packaging: RimWorld 1.7 only (`About/About.xml`, `LoadFolders.xml`); declared incompatible with
  Compositable Loadouts; tracked compiled DLLs and `About/PublishedFileId.txt` removed.
- Build: `Source/LayeredLoadouts.csproj` and `LayeredLoadouts.sln` replace `Source/Inventory.csproj`
  and `Loadout-Compositing.sln`.
- Docs: `NOTICE.md`, `STRUCTURE.md`, `docs/ARCHITECTURE.md`, `docs/DECISIONS.md`, a rewritten `README.md`.
