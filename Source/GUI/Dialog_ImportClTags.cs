using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    // One-way import of Compositable Loadouts data: pick a save or CL's settings file, preview what it would create,
    // rename conflicting names, map source pawns to pawns of this game by hand, then import. Nothing is written until
    // the import button; the source file is only ever read.
    public class Dialog_ImportClTags : Window {

        private const float RowHeight = 30;

        private List<FileInfo> files;
        private string sourceName;
        private ClSnapshot snapshot;
        private ClImportPlan plan;
        private readonly ClDestination destination = ClImportApplier.Destination();
        private readonly Dictionary<string, Pawn> pawnMapping = new Dictionary<string, Pawn>();
        private Vector2 scroll;
        private float viewHeight;

        public override Vector2 InitialSize => new(860, 680);

        public Dialog_ImportClTags() {
            doCloseX = true;
            draggable = true;
            absorbInputAroundWindow = true;
        }

        public override void PreOpen() {
            base.PreOpen();
            files = CompositableSettingsFiles().Concat(GenFilePaths.AllSavedGameFiles).ToList();
        }

        // CL keeps its tags for other games in its own mod settings
        private static IEnumerable<FileInfo> CompositableSettingsFiles() {
            var config = new DirectoryInfo(GenFilePaths.ConfigFolderPath);
            if (!config.Exists) return Enumerable.Empty<FileInfo>();
            return config.GetFiles("Mod_*.xml").Where(f => File.ReadAllText(f.FullName).Contains("\"Inventory.Settings\""));
        }

        public override void DoWindowContents(Rect rect) {
            LoadoutStyle.Heading(ref rect, "LL_ImportTitle".TranslateSimple(), true);
            if (snapshot == null) DrawFiles(rect);
            else DrawPreview(rect);
        }

        private void DrawFiles(Rect rect) {
            LoadoutStyle.Label(rect.PopTopPartPixels(40), "LL_ImportPickFile".TranslateSimple(), LoadoutStyle.Detail);
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, files.Count * RowHeight);
            Widgets.BeginScrollView(rect, ref scroll, view);
            foreach (var file in files) {
                var row = view.PopTopPartPixels(RowHeight);
                Widgets.DrawHighlightIfMouseover(row);
                var settings = file.Extension == ".xml";
                LoadoutStyle.Label(row.PopRightPartPixels(200), settings ? "LL_ImportOtherGames".TranslateSimple() : file.LastWriteTime.ToString("g"), LoadoutStyle.Detail);
                LoadoutStyle.Label(row, Path.GetFileNameWithoutExtension(file.Name));
                if (Widgets.ButtonInvisible(row)) Open(file);
            }
            Widgets.EndScrollView();
        }

        private void Open(FileInfo file) {
            try {
                snapshot = ClTagReader.ReadFile(file.FullName);
            } catch (Exception e) {
                Log.Warning($"[Layered Loadouts] Couldn't read {file.FullName}: {e.Message}");
                snapshot = null;
            }
            if (snapshot == null) {
                Messages.Message("LL_ImportNothing".Translate(file.Name), MessageTypeDefOf.RejectInput, false);
                return;
            }
            sourceName = Path.GetFileNameWithoutExtension(file.Name);
            scroll = Vector2.zero;
            Remap();
        }

        private void Remap() => plan = ClTagMapper.Map(snapshot, destination);

        private void DrawPreview(Rect rect) {
            var footer = rect.PopBottomPartPixels(40);
            if (LoadoutStyle.Button(footer.PopLeftPartPixels(140), "LL_ImportBack".TranslateSimple(), false)) {
                snapshot = null;
                plan = null;
                pawnMapping.Clear();
                destination.StateRenames.Clear();
                destination.TagRenames.Clear();
                return;
            }
            var commit = footer.PopRightPartPixels(180);
            if (plan.CanCommit) {
                if (LoadoutStyle.Button(commit, "LL_ImportCommit".TranslateSimple())) Commit();
            } else {
                LoadoutStyle.Conflict(commit, "LL_ImportRenameFirst".TranslateSimple());
            }
            LoadoutStyle.Label(footer.ContractedBy(8, 0), sourceName, LoadoutStyle.Detail);
            rect.PopBottomPartPixels(8);

            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, Mathf.Max(viewHeight, rect.height));
            Widgets.BeginScrollView(rect, ref scroll, view);
            var top = view.y;
            DrawNotes(ref view, "LL_ImportProblems", plan.Problems, LoadoutStyle.Alert);
            DrawNotes(ref view, "LL_ImportExcluded", plan.Excluded, LoadoutStyle.Detail);
            if (plan.States.Any()) {
                LoadoutStyle.Heading(ref view, "LL_ImportStates".TranslateSimple());
                foreach (var state in plan.States) DrawNamed(ref view, state, destination.StateRenames, null);
            }
            LoadoutStyle.Heading(ref view, "LL_ImportTags".TranslateSimple());
            foreach (var tag in plan.Tags) DrawNamed(ref view, tag, destination.TagRenames, ItemsSummary(tag));
            if (plan.Pawns.Any()) {
                LoadoutStyle.Heading(ref view, "LL_ImportPawns".TranslateSimple());
                LoadoutStyle.Label(view.PopTopPartPixels(RowHeight), "LL_ImportPawnsHint".TranslateSimple(), LoadoutStyle.Detail);
                foreach (var pawn in plan.Pawns) DrawPawn(ref view, pawn);
            }
            viewHeight = view.y - top;
            Widgets.EndScrollView();
        }

        private static void DrawNotes(ref Rect view, string heading, List<string> notes, Color color) {
            if (notes.Count == 0) return;
            LoadoutStyle.Heading(ref view, heading.TranslateSimple());
            foreach (var note in notes) LoadoutStyle.Label(view.PopTopPartPixels(24), note, color);
        }

        // the source name, the name it will get (editable), and a summary
        private void DrawNamed(ref Rect view, ClNamedPlan named, Dictionary<int, string> renames, string summary) {
            var row = view.PopTopPartPixels(RowHeight);
            if (named.Conflict) Widgets.DrawBoxSolid(row, new Color(.35f, .17f, .1f));
            LoadoutStyle.Label(row.PopLeftPartPixels(180), named.SourceName);
            var field = row.PopLeftPartPixels(220).ContractedBy(2);
            var edited = Widgets.TextField(field, named.Name);
            if (edited != named.Name) {
                renames[named.SourceId] = edited;
                Remap();
            }
            if (named.Conflict) TooltipHandler.TipRegion(field, "LL_ImportConflict".TranslateSimple());
            if (summary != null) LoadoutStyle.Label(row.ContractedBy(8, 0), summary, LoadoutStyle.Detail);
        }

        private static string ItemsSummary(ClTagPlan tag) {
            if (tag.Items.Count == 0) return "LL_ImportNoItems".TranslateSimple();
            return string.Join(", ", tag.Items.Select(i => {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(i.Members[0].DefName);
                var label = def?.LabelCap.ToString() ?? i.Members[0].DefName;
                if (i.Members.Count > 1) label += $" +{i.Members.Count - 1}";
                return i.Quantity > 1 ? $"{label} x{i.Quantity}" : label;
            }));
        }

        private void DrawPawn(ref Rect view, ClPawnPlan pawn) {
            var row = view.PopTopPartPixels(RowHeight);
            Widgets.DrawLightHighlight(row);
            LoadoutStyle.Label(row.PopLeftPartPixels(140), pawn.Label);
            pawnMapping.TryGetValue(pawn.Ref, out var target);
            var pick = row.PopRightPartPixels(200).ContractedBy(2);
            if (LoadoutStyle.Button(pick, (target?.LabelShortCap.ToString() ?? "LL_ImportSkipPawn".TranslateSimple()) + "  ▾", false)) {
                Find.WindowStack.Add(new FloatMenu(TargetOptions(pawn.Ref)));
            }

            var states = pawn.ManualStates.Select(id => plan.State(id).Name).ToList();
            var rows = pawn.Elements.Select(e => plan.Tag(e.Tag).Name + (e.State is { } id
                ? $" [{(e.Active ? "" : Strings.Not + " ")}{plan.State(id).Name}]" : ""));
            var summary = string.Join(", ", rows);
            if (states.Any()) summary = $"({string.Join(", ", states)})  " + summary;
            LoadoutStyle.Label(row.ContractedBy(8, 0), summary.NullOrEmpty() ? "LL_ImportNoRows".TranslateSimple() : summary, LoadoutStyle.Detail);
        }

        // only pawns not already taken by another source pawn; never matched by name
        private List<FloatMenuOption> TargetOptions(string reference) {
            var options = new List<FloatMenuOption> {
                new("LL_ImportSkipPawn".TranslateSimple(), () => pawnMapping.Remove(reference))
            };
            var taken = pawnMapping.Where(kv => kv.Key != reference).Select(kv => kv.Value).ToHashSet();
            options.AddRange(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists
                .Where(p => p.IsValidLoadoutHolder() && !taken.Contains(p))
                .OrderBy(p => p.LabelShort)
                .Select(p => new FloatMenuOption(p.LabelShortCap, () => pawnMapping[reference] = p)));
            return options;
        }

        private void Commit() {
            var problems = ClImportApplier.Commit(plan, pawnMapping);
            foreach (var problem in problems) Messages.Message(problem, MessageTypeDefOf.CautionInput, false);
            Messages.Message("LL_ImportDone".Translate(plan.Tags.Count, plan.States.Count, pawnMapping.Count), MessageTypeDefOf.TaskCompletion, false);
            Close();
        }
    }

}
