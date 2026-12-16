using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace LayeredLoadouts {
    public class Dialog_SetTagLoadoutState : Window {
        private readonly LoadoutElement element;
        private readonly Dialog_LoadoutEditor editor;
        private Vector2 scroll;

        public override Vector2 InitialSize => new(450, 540);

        public Dialog_SetTagLoadoutState(LoadoutElement element, Dialog_LoadoutEditor editor = null) {
            this.element = element;
            this.editor = editor;
            closeOnClickedOutside = true;
            doCloseX = true;
            draggable = true;
            SoundDefOf.FloatMenu_Open.PlayOneShotOnCamera();
        }

        public override void SetInitialSizeAndPosition() {
            base.SetInitialSizeAndPosition();
            var origin = editor?.windowRect ?? new Rect(UI.MousePositionOnUIInverted, Vector2.zero);
            var x = origin.xMax + 8;
            if (x + windowRect.width > UI.screenWidth) x = origin.x - windowRect.width - 8;
            if (x < 0) x = UI.MousePositionOnUIInverted.x - windowRect.width / 2;
            windowRect.x = Mathf.Clamp(x, 0, UI.screenWidth - windowRect.width);
            windowRect.y = Mathf.Clamp(origin.y + 30, 0, UI.screenHeight - windowRect.height);
        }

        private void Change(LoadoutState state, ActiveCondition condition) {
            if (editor == null) element.SetLoadoutState(state, condition);
            else editor.component.Loadout.SetCondition(element, state, condition);
        }

        private static string Name(LoadoutState state) => state == null ? Strings.DefaultStateNameInUse :
            state.IsManual ? state.name : state.name + " " + "LL_Auto".TranslateSimple();

        private static string Condition(LoadoutElement e) =>
            e.ActiveCondition == ActiveCondition.StateActive ? Strings.Active : Strings.Inactive;

        public static void Draw(Rect rect, LoadoutElement element) =>
            DrawSentence(rect, element, element.SetLoadoutState);

        private static void DrawSentence(Rect rect, LoadoutElement e, System.Action<LoadoutState, ActiveCondition> change) {
            LoadoutStyle.Label(rect.PopLeftPartPixels(Strings.ActiveWhen.GetWidthCached() + 6), Strings.ActiveWhen);
            var tail = e.State == null ? Strings.StateActive.GetWidthCached() + 6 :
                Strings.Is.GetWidthCached() + Condition(e).GetWidthCached() + 22;
            var picker = rect.PopLeftPartPixels(Mathf.Max(30, Mathf.Min(rect.width - tail, Name(e.State).GetWidthCached() + 36)));
            if (LoadoutStyle.Button(picker, e.State?.IsManual == false ? "" : Name(e.State))) {
                var options = new List<FloatMenuOption> {
                    new(Strings.Create, () => Find.WindowStack.Add(new Dialog_LoadoutStateEditor(LoadoutManager.States))),
                    new(Strings.DefaultStateNameInUse, () => change(null, ActiveCondition.StateActive))
                };
                options.AddRange(LoadoutManager.States.Select(state =>
                    new FloatMenuOption(Name(state), () => change(state, e.ActiveCondition))));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            if (e.State?.IsManual == false) LoadoutStyle.Badge(picker.ContractedBy(3), e.State);
            rect.PopLeftPartPixels(5);
            if (e.State == null) {
                LoadoutStyle.Label(rect, Strings.StateActive);
                return;
            }
            LoadoutStyle.Label(rect.PopLeftPartPixels(Strings.Is.GetWidthCached() + 5), Strings.Is);
            if (LoadoutStyle.Button(rect.LeftPartPixels(Mathf.Min(rect.width, Condition(e).GetWidthCached() + 22)), Condition(e)))
                change(e.State, e.ActiveCondition == ActiveCondition.StateActive ? ActiveCondition.StateInactive : ActiveCondition.StateActive);
        }

        public override void DoWindowContents(Rect rect) {
            LoadoutStyle.Heading(ref rect, element.Tag.name + "   /   " + "LL_Condition".TranslateSimple(), true);
            DrawSentence(rect.PopTopPartPixels(36), element, Change);
            var pawn = editor?.pawn;
            if (pawn != null) {
                var status = rect.PopTopPartPixels(36);
                if (pawn.MapHeld != null)
                    LoadoutStyle.Label(status.PopRightPartPixels(82), TemperatureSettingsPanel.Format(pawn.MapHeld.mapTemperature.OutdoorTemp));
                var on = element.Active(pawn.GetActiveStates());
                LoadoutStyle.Label(status, (on ? Strings.Active : Strings.Inactive) + " · " + pawn.LabelShortCap,
                    on ? Color.green : LoadoutStyle.Detail);
            }
            LoadoutStyle.Heading(ref rect, "LL_State".TranslateSimple());
            LoadoutStyle.Label(rect.PopBottomPartPixels(35), "LL_ConditionHint".TranslateSimple(), LoadoutStyle.Alert);
            var states = LoadoutManager.States.OrderByDescending(s => s.IsManual).ThenBy(s => s.name);
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, 36 * (LoadoutManager.States.Count + 2));
            Widgets.BeginScrollView(rect, ref scroll, view);
            if (LoadoutStyle.Button(view.PopTopPartPixels(36).ContractedBy(1), "+ " + Strings.Create, false))
                Find.WindowStack.Add(new Dialog_LoadoutStateEditor(LoadoutManager.States, pawn));
            foreach (var state in states.Prepend(null)) {
                var row = view.PopTopPartPixels(36);
                if (state == element.State) Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                else if ((int)row.y % 72 == 0) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                if (Widgets.ButtonInvisible(row)) Change(state, state == null ? ActiveCondition.StateActive : element.ActiveCondition);
                if (state?.IsManual == false) {
                    LoadoutStyle.Badge(row.PopLeftPartPixels(115).ContractedBy(3), state);
                    if (pawn != null) LoadoutStyle.Label(row, pawn.GetActiveStates().Contains(state.id) ?
                        Strings.Active : Strings.Inactive, LoadoutStyle.Detail, TextAnchor.MiddleRight);
                } else LoadoutStyle.Label(row.ContractedBy(5), Name(state));
            }
            Widgets.EndScrollView();
        }
    }
}
