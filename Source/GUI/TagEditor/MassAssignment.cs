using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    public partial class Dialog_TagEditor {
        private Vector2 pawnListScroll;
        private float panelHeight = 280;
        private bool expanded;
        private bool draggingDivider;
        private LoadoutElement assignment;

        private bool resizeCursor;

        private void SetResizeCursor(bool show) {
            if (resizeCursor == show) return;
            resizeCursor = show;
            if (show) GUIUtility.SetDragCursor();
            else GUIUtility.ResetCursor();
        }

        public override void PostClose() {
            SetResizeCursor(false);
            base.PostClose();
        }

        private void DrawRightColumn(Rect rect) {
            const float barHeight = 34;
            var maxHeight = Mathf.Max(100, rect.height - (addingAlternativesTo == null ? 190 : 232));
            var mouse = Event.current.mousePosition;
            if (draggingDivider && Input.GetMouseButton(0))
                panelHeight = Mathf.Clamp(rect.yMax - mouse.y - barHeight / 2, 100, maxHeight);
            else draggingDivider = false;

            var panel = rect.PopBottomPartPixels(expanded ? Mathf.Min(panelHeight, maxHeight) : 0);
            var bar = rect.PopBottomPartPixels(barHeight);
            DrawItemColumns(rect);

            SetResizeCursor(expanded && Mouse.IsOver(bar.LeftPartPixels(bar.width - 32)) && !ModBase.settings.disableCustomScroll);
            Widgets.DrawBoxSolid(bar.TopPartPixels(1), LoadoutStyle.Edge);
            var toggle = bar.PopRightPartPixels(32).ContractedBy(2);
            if (LoadoutStyle.Button(toggle, expanded ? "−" : "+", expanded)) {
                expanded = !expanded;
                return;
            }
            LoadoutStyle.Label(bar.ContractedBy(4, 0), Strings.MassAssign, LoadoutStyle.Detail);
            Widgets.DrawHighlightIfMouseover(bar);
            if (!expanded) {
                if (Widgets.ButtonInvisible(bar)) expanded = true;
                return;
            }
            if (Mouse.IsOver(bar) && Input.GetMouseButtonDown(0)) draggingDivider = true;
            DrawPawnList(panel);
        }

        private void DrawPawnList(Rect rect) {
            Widgets.DrawBoxSolidWithOutline(rect, LoadoutStyle.Panel, LoadoutStyle.Edge);
            rect = rect.ContractedBy(5);
            assignment ??= new LoadoutElement(curTag, null);
            Dialog_SetTagLoadoutState.Draw(rect.PopTopPartPixels(30), assignment);
            LoadoutStyle.Heading(ref rect, "LL_AllMaps".TranslateSimple());

            var pawns = Find.Maps.SelectMany(map => map.mapPawns.AllPawns.Where(p => p.IsValidLoadoutHolder())
                .OrderBy(p => p.LabelShort)).ToList();
            int columns = rect.width >= 355 ? 2 : 1;
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, 30 * ((pawns.Count + columns - 1) / columns));
            Widgets.BeginScrollView(rect, ref pawnListScroll, view);
            for (int i = 0; i < pawns.Count; i++) {
                var pawn = pawns[i];
                var width = view.width / columns;
                var row = new Rect(i % columns * width, i / columns * 30, width, 30).ContractedBy(1);
                if (row.yMax < pawnListScroll.y || row.y > pawnListScroll.y + rect.height) continue;
                if (i / columns % 2 == 0) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                var component = pawn.GetComp<LoadoutComponent>();
                var match = EditorSelection.Assignment(component.Loadout.AllElements, e => e.Equivalent(assignment));
                var assigned = match != null;
                var box = row.LeftPartPixels(28).ContractedBy(4);
                if (GUIUtility.DraggableCheckbox(row, box, ref assigned)) {
                    if (assigned) component.AddTag(curTag, assignment.State, assignment.ActiveCondition);
                    else component.RemoveTag(match);
                }
                row.PopLeftPartPixels(28);
                var map = row.PopRightPartPixels(row.width * .46f);
                LoadoutStyle.Label(row, pawn.LabelShortCap);
                GUIUtility.WithModifiers(() => LoadoutStyle.Label(map, pawn.MapHeld?.Parent.LabelCap ?? "",
                    LoadoutStyle.Detail, TextAnchor.MiddleRight), GameFont.Tiny);
            }
            Widgets.EndScrollView();
        }
    }
}
