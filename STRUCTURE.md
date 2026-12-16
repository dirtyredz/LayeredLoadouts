# STRUCTURE - Layered Loadouts

<!-- Last layout refresh: 2026-12-16 -->

Standalone repo for the Layered Loadouts RimWorld 1.7 mod, a fork of Compositable Loadouts (see NOTICE.md).
The repo root is the mod folder layout RimWorld loads; the build writes the DLL into the ignored `1.7/Assemblies/`.

## Layout

- `./` - `LICENSE` (LGPL-3.0), `NOTICE.md`, `README.md`,
  `LayeredLoadouts.sln`, `LoadFolders.xml` (1.7 only), `Analyzer.xml` (method list for the in-game analyzer), git config.
- `About/` - `About.xml` (identity, dependencies, incompatibilities, credits) and preview images.
- `Defs/` - job, think tree, bill mode, key binding, main button and pawn column Defs (inherited `CL_*` names).
- `Patches/` - XML patch adding the loadout columns to the Assign pawn table.
- `Languages/English/Keyed/` - UI strings (inherited `CompositableLoadouts.` keys).
- `Textures/` - UI icons (Madman666).
- `Source/` - C# project `LayeredLoadouts.csproj`:
  - `AI/` - think node that realises loadouts, unload job, prosthetic surgery queueing.
  - `Bills/` - per-tag bill repeat mode.
  - `GUI/` - loadout/tag editors, overview tab, gear tab panels, alerts. `GUI/AssignTable/` - the Assign table's loadout
    columns, copy/paste, the forced-apparel clear button, and removal of the vanilla apparel policy column.
    `GUI/Style/LoadoutStyle.cs` draws state badges, priority chips and conflict markers. `Dialog_StateChecklist`
    handles manual assignment, scoped copying and the pawn editor's local `StateSelection` preview. The preview
    defaults to the effective set and drives stats, apparel (Layers, Paper doll, By slot, Compare) and Body parts.
    Compare isolates one selected state's positive conditions alongside the remaining and combined sets.
    `Dialog_TagEditor` owns selection, creation and default conditions. Its `GUI/TagEditor/` partials handle required
    rows and ranked alternatives (`RequiredItems`), category search and sorting (`ItemPicker`), and painting exact
    tag conditions across maps (`MassAssignment`). `Dialog_DeleteTag` confirms shared removal. `Dialog_ItemSpecifier`
    edits per-alternative materials and shared ranges. Both dialogs use game-free `EditorSelection` for picker logic.
    `MainTabWindow_LoadoutOverview` owns scope, focus, sorting and preview. Its `GUI/Overview/` partials draw the
    table and group actions (`Table`), tag conditions and menus (`Chips`) and drop targets and feedback (`Drag`).
    `PawnColumnWorker_TagSummary` shares the chip renderer with the overview for the optional Numbers column.
    `TemperatureSettingsPanel` edits the four limits in C or F. `Panel_InterGameSettingsPanel` and
    `Dialog_ConfirmSettings` handle tag transfers. `Panel_BillConfig` and `Panel_GearTab` draw inside game tabs.
  - `Loadouts/` - `Loadout`, `LoadoutElement`, `LoadoutState`, `LoadoutManager` (game component), `LoadoutComponent`,
    `LoadoutActivation` (game-free: condition test against a state set, before/after transition compare),
    `ApparelProjection` (game-free: ranked winners and blockers for the same preview, using `Utility/ApparelUtility` slots),
    `ApparelPriority` (game-free: strict row > rank > vanilla score), `ApparelAuthority` (the loadout, not the vanilla
    apparel policy, decides what governed pawns wear; on only when `Patches/Apparel/AuthorityDecision` (game-free)
    sees our optimizer transpiler attached and the expected policy-check count; logs `[Layered Loadouts] authority:`).
  - `States/` - `PawnStates` (game-free: manual + automatic membership, panic override of the manual subset, save
    form), `StateKind`, `AutomaticStates` (provider seam; restores silently after load, transitions otherwise),
    `TemperatureBand` (game-free: threshold ordering, unit conversion, deadbands, transitions and reserved ids),
    `MapTemperatureTracker` (MapComponent: samples outdoor temperature every 250 ticks, saves the committed band,
    syncs the map's pawns on a flip), `TemperatureStates` (the registered provider; adds the Cold/Hot states).
    Automatic states can't be renamed, deleted, toggled by hand or chosen as the panic state.
  - `Patches/` - Harmony patches into vanilla and integrations (BPC, BWM, PUAH, RPG Inventory). `Patches/Apparel/` -
    the apparel optimizer patches and `PolicyPatchAnchors` (game-free, checked against the installed DLL by the tests).
  - `Tags/` - `Tag`, `Item`, `Filter`, presets. `Tags/Import/` - one-way Compositable Loadouts import: `ClTagReader`
    (game-free: reads tags, states and pawn rows out of a CL save or CL's settings file, read-only, no CL assembly),
    `ClTagMapper` (game-free: plan with name conflicts incl. reserved Cold/Hot, missing defs, unresolved refs, singleton
    manual set from `currentState`/`priorState`), `ClImportApplier` (creates fresh states/tags, applies mapped pawns).
    `GUI/Dialog_ImportClTags` picks the file, previews, takes renames and explicit pawn mapping; opened from Loadout States.
  - `Utility/` - DefOfs, strings, textures, apparel/prosthetic slot helpers.
  - `ModBase.cs`, `Settings.cs` - mod entry (Harmony registration) and settings. Limits persist in Celsius.
    Invalid edits retain the last valid set. Invalid saved limits revert to defaults on load. Maps use new values at the next sample.
- `Tests/` - `LayeredLoadouts.Tests.csproj` (net8.0, xunit): pure tests over the game-free files, linked in. `Tests/Fixtures/`
  holds a trimmed Compositable Loadouts save (`ClImportTests`; set `LL_CL_SAVE_COPY` to a local save copy for the whole-save check).

Ignored local data: `1.7/Assemblies/`, `Source/bin/`, `Source/obj/`, `dist/`, `.tmp/`, logs.
