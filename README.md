# Layered Loadouts

A RimWorld 1.7 mod that assigns apparel, weapons and items to colonists through reusable **tags**, layered into per-pawn
**loadouts** that change with **states**. States are either set by hand (for example a "Raid" or "Hauling" state) or
switched automatically by outdoor temperature (Cold and Hot).

Layered Loadouts is a fork of [Compositable Loadouts](https://github.com/simplyWiri/Loadout-Compositing) by Wiri
(simplyWiri). It replaces Compositable Loadouts, so do not run both. It is packaged for RimWorld 1.7 only. What changed
from upstream is listed in [NOTICE.md](NOTICE.md).

## Features

- **Tags and loadouts** (from upstream): a tag lists required items with ranked alternatives, quantities and quality/HP
  ranges. A pawn's loadout is a set of tags; pawns fetch what is missing and unload surplus.
- **State sets**: each pawn has manual states plus automatic ones. A tag can be limited to certain states, so one pawn
  can carry different gear for different situations.
- **Cold and Hot automatic states**: a per-map tracker samples outdoor temperature and flips the state with deadband
  hysteresis (defaults 5/12 C for cold, 30/24 C for hot). The limits are editable in C or F in the mod settings.
- **Panic state**: one click moves pawns to a chosen state; leaving it restores their previous manual states.
- **Loadout as apparel authority**: for pawns with a loadout, the loadout, not the vanilla apparel policy, decides what
  is worn.
- **Overview and editors**: an overview tab with drag and drop, a tag editor, state badges, a projected paper doll,
  coverage comparisons, alerts and per-tag bills.
- **Import**: one-way import of Compositable Loadouts tags, states and pawn assignments (Loadout States, Import).
  There is no save compatibility with Compositable Loadouts.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077) (`brrainz.harmony`)
- Not compatible with Compositable Loadouts, Awesome Inventory (forked), Combat Extended or Space Base Decorative
  (see `About/About.xml`).

## Install

1. Remove Compositable Loadouts if you have it.
2. Copy this folder to `RimWorld/Mods/LayeredLoadouts` (it must contain `About/`, `Defs/` and the built
   `1.7/Assemblies/LayeredLoadouts.dll`; see "Build" below if the DLL is missing).
3. Enable **Layered Loadouts** (after Harmony) in the mod list.

## Using it

- Open the **Loadouts** overview (enable its main-bar button in the mod settings, or bind "Open Loadout Overview" in
  the key bindings). Drag tags onto colonists, or between colonists, to assign them.
- Use the tag editor to define what a tag requires and under which states it applies.
- Assign states per pawn from the Assign table's loadout columns or the overview; automatic Cold/Hot states cannot be
  renamed, deleted or set by hand.
- Optional key bindings (Main tabs): Open Loadout Editor, Open Tag Editor, Open Loadout Overview, Panic Button.

## Build

Requires the .NET SDK (8 or newer) and a RimWorld install for the game and Harmony references.

```powershell
dotnet build -c Release                                        # from the repo root; writes 1.7/Assemblies/
dotnet test Tests/LayeredLoadouts.Tests.csproj -c Release      # game-free unit tests
```

See [STRUCTURE.md](STRUCTURE.md), [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) and
[docs/DECISIONS.md](docs/DECISIONS.md) for the code layout and design notes.

## Credits and license

- **Wiri (simplyWiri)** - [Compositable Loadouts](https://github.com/simplyWiri/Loadout-Compositing), the base of this mod.
- **DrowsyCorgi (NotooShabby)** - Awesome Inventory, which Compositable Loadouts builds on.
- **Madman666** - textures.

Licensed under the GNU LGPL-3.0 (see [LICENSE](LICENSE)), unchanged from upstream. This is a modified version;
see [NOTICE.md](NOTICE.md).
