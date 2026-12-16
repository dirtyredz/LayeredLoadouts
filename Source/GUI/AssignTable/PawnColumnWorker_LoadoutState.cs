using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public class PawnColumnWorker_LoadoutState : PawnColumnWorker {

        private const float HEADER_BUTTON_HEIGHT = 32f;
        private const float FORCED_BUTTON_WIDTH = 90f;

        public override void DoHeader(Rect rect, PawnTable table) {
            Text.Font = GameFont.Small;
            TooltipHandler.TipRegion(rect, () => Strings.StatesExplanation, 39482492);
            base.DoHeader(rect, table);

            if (LoadoutStyle.Button(rect.PopTopPartPixels(HEADER_BUTTON_HEIGHT), Strings.ModifyStates)) {
                Find.WindowStack.Add(new Dialog_LoadoutStateEditor(LoadoutManager.States));
            }
        }

        private Pawn pressed;
        private bool painting;

        public override void DoCell(Rect rect, Pawn pawn, PawnTable table) {
            if (!pawn.IsValidLoadoutHolder()) return;
            LoadoutCopyPaste.Draw(rect.PopLeftPartPixels(LoadoutCopyPaste.Width(rect.height * 0.8f)), pawn);
            var edit = rect.PopRightPartPixels(50).ContractedBy(2);
            if (ForcedApparelControl.Shown(pawn))
                ForcedApparelControl.Draw(rect.PopRightPartPixels(FORCED_BUTTON_WIDTH).ContractedBy(2), pawn);

            var button = rect.ContractedBy(2);
            var ev = Event.current;
            if (ev.type == EventType.MouseDown && Mouse.IsOver(button)) {
                if (ev.button == 1) Find.WindowStack.Add(new Dialog_StateChecklist(pawn, mass: true));
                if (ev.button == 0) {
                    pressed = pawn;
                    painting = false;
                }
                ev.Use();
            }
            if (pressed != null && ev.type == EventType.MouseDrag && ev.button == 0 && Mouse.IsOver(button) && pressed != pawn) {
                painting = true;
                var ids = ManualStatesOf(pressed);
                if (!ids.SetEquals(ManualStatesOf(pawn)))
                    pawn.SetManualStates(LoadoutManager.States.Where(s => s.IsManual && ids.Contains(s.id)));
                ev.Use();
            }
            if (pressed == pawn && ev.rawType == EventType.MouseUp && ev.button == 0) {
                pressed = null;
                if (!painting && Mouse.IsOver(button)) Find.WindowStack.Add(new Dialog_StateChecklist(pawn));
            }
            if (ev.type == EventType.Repaint && !Input.GetMouseButton(0)) pressed = null;

            LoadoutStyle.Button(button, "");
            var label = button.ContractedBy(4, 1);
            if (label.width > 90) LoadoutStyle.Label(label.PopRightPartPixels(14), "▾");
            LoadoutStyle.States(label, pawn.GetActiveStates(), Strings.DefaultStateName, "LL_Paint".TranslateSimple());
            TooltipHandler.TipRegion(edit, Strings.EditLoadoutDesc(pawn));
            if (LoadoutStyle.Button(edit, "AssignTabEdit".TranslateSimple()))
                Find.WindowStack.Add(new Dialog_LoadoutEditor(pawn));
        }

        public static IReadOnlySet<int> ManualStatesOf(Pawn p) => p.TryGetComp<LoadoutComponent>().Loadout.ManualStates;

        // clears the manual states, or toggles one of them; the pawn keeps the others
        public static IEnumerable<Widgets.DropdownMenuElement<IReadOnlySet<int>>> GenerateMenuFor(Pawn p) {
            yield return new Widgets.DropdownMenuElement<IReadOnlySet<int>>() {
                option = new FloatMenuOption(Strings.DefaultStateName, () => p.SetManualStates(Enumerable.Empty<LoadoutState>())),
                payload = null
            };

            var manual = ManualStatesOf(p);
            foreach (var state in LoadoutManager.States.Where(s => s.IsManual))
                yield return new Widgets.DropdownMenuElement<IReadOnlySet<int>>() {
                    option = new FloatMenuOption((manual.Contains(state.id) ? "[x] " : "[ ] ") + state.name, () => p.ToggleManualState(state)),
                    payload = null
                };
        }

        // pawns without states last
        public override int Compare(Pawn a, Pawn b) => CompareStates(a, b);

        public static int CompareStates(Pawn a, Pawn b) {
            var aEmpty = a.GetActiveStates().Count == 0;
            var bEmpty = b.GetActiveStates().Count == 0;
            if (aEmpty || bEmpty) return aEmpty.CompareTo(bEmpty);

            return String.Compare(a.ActiveStatesLabel(), b.ActiveStatesLabel(), StringComparison.Ordinal);
        }

        public override int GetMinWidth(PawnTable table) {
            return Mathf.Max(base.GetMinWidth(table), Mathf.CeilToInt(165f + (ApparelAuthority.Active ? FORCED_BUTTON_WIDTH : 0) + (LoadoutCopyPaste.Primed ? 26 : 0)));
        }

        public override int GetOptimalWidth(PawnTable table) {
            // room for the forced apparel button the apparel policy column used to hold
            var optimal = 335 + (ApparelAuthority.Active ? Mathf.CeilToInt(FORCED_BUTTON_WIDTH) : 0);
            return Mathf.Clamp(optimal, GetMinWidth(table), GetMaxWidth(table));
        }

        public override int GetMinHeaderHeight(PawnTable table) {
            return Mathf.Max(base.GetMinHeaderHeight(table), 65);
        }

    }

}
