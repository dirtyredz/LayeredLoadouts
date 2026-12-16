using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    internal sealed class Dialog_StateChecklist : Window {
        private readonly Pawn pawn;
        private readonly StateSelection preview;
        private readonly HashSet<int> group;
        private Vector2 scroll;

        public Dialog_StateChecklist(Pawn pawn, StateSelection preview = null, bool mass = false) {
            this.pawn = pawn;
            this.preview = preview;
            if (mass) group = new HashSet<int>(PawnColumnWorker_LoadoutState.ManualStatesOf(pawn));
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
            doCloseX = true;
        }

        public override Vector2 InitialSize => new(365, Mathf.Min(510, 248 + 34 * LoadoutManager.States.Count));

        public override void SetInitialSizeAndPosition() {
            base.SetInitialSizeAndPosition();
            var mouse = UI.MousePositionOnUIInverted;
            windowRect.x = Mathf.Clamp(mouse.x - 120, 0, UI.screenWidth - windowRect.width);
            windowRect.y = Mathf.Clamp(mouse.y, 0, UI.screenHeight - windowRect.height);
        }

        public override void DoWindowContents(Rect rect) {
            var live = pawn.GetActiveStates();
            var manual = group ?? preview?.Shown(live) ?? PawnColumnWorker_LoadoutState.ManualStatesOf(pawn);
            var title = group != null ? "LL_Group" : preview != null ? "LL_Preview" : "LL_Manual";
            LoadoutStyle.Heading(ref rect, title.TranslateSimple() + "  /  " + pawn.LabelShortCap);
            var actions = rect.PopBottomPartPixels(group != null ? 104 : 40);
            var states = LoadoutManager.States;
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, 34 * states.Count + 35);
            Widgets.BeginScrollView(rect, ref scroll, view);
            foreach (var state in states.Where(s => s.IsManual).OrderBy(s => s.name)) {
                var row = view.PopTopPartPixels(34);
                Widgets.DrawHighlightIfMouseover(row);
                bool on = manual.Contains(state.id);
                Widgets.CheckboxLabeled(row.ContractedBy(4), state.name.Truncate(row.width - 40), ref on);
                if (on == manual.Contains(state.id)) continue;
                if (group != null) {
                    if (on) group.Add(state.id);
                    else group.Remove(state.id);
                } else if (preview != null) preview.Toggle(state.id, live);
                else pawn.ToggleManualState(state);
            }

            LoadoutStyle.Heading(ref view, "LL_Automatic".TranslateSimple());
            foreach (var state in states.Where(s => !s.IsManual)) {
                var row = view.PopTopPartPixels(34);
                LoadoutStyle.Badge(row.PopLeftPartPixels(112).ContractedBy(2), state);
                if (preview == null) {
                    LoadoutStyle.Label(row, (live.Contains(state.id) ? Strings.Active : Strings.Inactive)
                        + " · " + "LL_ReadOnly".TranslateSimple(), LoadoutStyle.Detail);
                } else {
                    var on = preview.Shown(live).Contains(state.id);
                    Widgets.CheckboxLabeled(row.ContractedBy(4), "LL_Preview".TranslateSimple(), ref on);
                    if (on != preview.Shown(live).Contains(state.id)) preview.Toggle(state.id, live);
                }
            }
            Widgets.EndScrollView();

            var buttons = actions.PopTopPartPixels(38);
            if (LoadoutStyle.Button(buttons.PopLeftPartPixels(105).ContractedBy(2),
                    preview == null ? Strings.DefaultStateName : "LL_None".TranslateSimple(), false)) {
                if (group != null) group.Clear();
                else if (preview != null) preview.Clear();
                else pawn.SetManualStates(Enumerable.Empty<LoadoutState>());
            }
            if (preview != null && LoadoutStyle.Button(buttons.PopLeftPartPixels(90).ContractedBy(2),
                    "LL_Live".TranslateSimple(), preview.Live)) preview.Reset();
            if (LoadoutStyle.Button(buttons.ContractedBy(2), "+ " + Strings.Create, false))
                Find.WindowStack.Add(new Dialog_LoadoutStateEditor(states, pawn));
            if (group == null) return;

            var caravan = pawn.GetCaravan();
            var targets = (caravan?.PawnsListForReading ?? pawn.MapHeld?.mapPawns.AllPawns)
                ?.Where(p => p.IsValidLoadoutHolder()).ToList();
            if (targets == null || targets.Count == 0) return;
            LoadoutStyle.Label(actions.PopTopPartPixels(28), "LL_Local".TranslateSimple(), LoadoutStyle.Detail);
            var scope = caravan == null ? Strings.Map : Strings.Caravan;
            if (LoadoutStyle.Button(actions.ContractedBy(2), "LL_Apply".Translate(scope, targets.Count))) {
                var selected = states.Where(s => s.IsManual && group.Contains(s.id)).ToList();
                foreach (var target in targets) target.SetManualStates(selected, true);
                Close();
            }
        }
    }
}
