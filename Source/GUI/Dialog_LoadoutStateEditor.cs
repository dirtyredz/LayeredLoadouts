using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    public class Dialog_LoadoutStateEditor : Window {
        private readonly List<LoadoutState> states;
        private readonly Pawn pawn;
        private string name = "";
        private LoadoutState editing;
        private string draft;
        private Vector2 scroll;

        public override Vector2 InitialSize => new(850, 440);

        public Dialog_LoadoutStateEditor(List<LoadoutState> states, Pawn pawn = null) {
            this.states = states;
            this.pawn = pawn ?? Find.Selector.SingleSelectedThing as Pawn;
            doCloseX = true;
            draggable = true;
        }

        public override void DoWindowContents(Rect rect) {
            LoadoutStyle.Heading(ref rect, Strings.ModifyStates, true);
            var left = rect.PopLeftPartPixels(rect.width * .43f);
            rect.PopLeftPartPixels(12);
            Widgets.DrawBoxSolidWithOutline(left, LoadoutStyle.Panel, LoadoutStyle.Edge);
            Widgets.DrawBoxSolidWithOutline(rect, LoadoutStyle.Panel, LoadoutStyle.Edge);
            DrawManual(left.ContractedBy(10));
            DrawTemperature(rect.ContractedBy(10));
        }

        private void DrawManual(Rect rect) {
            var panic = rect.PopTopPartPixels(32);
            TooltipHandler.TipRegion(panic, Strings.PanicStateDesc);
            LoadoutStyle.Label(panic.PopLeftPartPixels(100), Strings.PanicState);
            if (LoadoutStyle.Button(panic, (LoadoutManager.PanicState?.name ?? Strings.DefaultStateName) + "  ▾")) {
                var options = new List<FloatMenuOption> {
                    new(Strings.DefaultStateName, () => LoadoutManager.SetPanicState(null))
                };
                options.AddRange(states.Where(s => s.IsManual)
                    .Select(s => new FloatMenuOption(s.name, () => LoadoutManager.SetPanicState(s))));
                Find.WindowStack.Add(new FloatMenu(options));
            }

            rect.PopTopPartPixels(12);
            var create = rect.PopTopPartPixels(32);
            if (LoadoutStyle.Button(create.PopRightPartPixels(100), Strings.Create)) {
                if (string.IsNullOrWhiteSpace(name)) Messages.Message(Strings.InvalidStateName, MessageTypeDefOf.RejectInput);
                else {
                    states.Add(new LoadoutState(name.Trim()));
                    name = "";
                }
            }
            create.width -= 8;
            GUIUtility.InputField(create, "NameLoadoutState", ref name);
            rect.PopTopPartPixels(8);
            if (LoadoutStyle.Button(rect.PopBottomPartPixels(32), "LL_ImportOpen".TranslateSimple(), false)) {
                Find.WindowStack.Add(new Dialog_ImportClTags());
            }
            rect.PopBottomPartPixels(8);
            var roles =states.Where(s => s.IsManual).OrderByDescending(s => s.name).ToList();
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, roles.Count * 44);
            Widgets.BeginScrollView(rect, ref scroll, view);
            foreach (var state in roles) {
                var row = view.PopTopPartPixels(44);
                if ((int)row.y % 88 != 0) Widgets.DrawLightHighlight(row);
                var delete = row.PopRightPartPixels(32).MiddlePartPixels(24);
                var rename = row.PopRightPartPixels(32).MiddlePartPixels(24);
                if (Widgets.ButtonImageFitted(delete, TexButton.Delete)) {
                    LoadoutManager.RemoveState(state);
                    if (editing == state) editing = null;
                    continue;
                }
                if (editing == state) {
                    var field = row.ContractedBy(4);
                    GUIUtility.InputField(field, "RenameField-" + state.id, ref draft);
                    if ((Event.current.type == EventType.MouseDown && !Mouse.IsOver(field)) ||
                        (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return)) FinishRename();
                } else LoadoutStyle.Label(row.ContractedBy(4), state.name);
                if (Widgets.ButtonImageFitted(rename, TexButton.Rename)) {
                    FinishRename();
                    editing = state;
                    draft = state.name;
                }
            }
            Widgets.EndScrollView();
        }

        private void FinishRename() {
            if (editing != null && !string.IsNullOrWhiteSpace(draft)) editing.name = draft.Trim();
            editing = null;
        }

        public override void PostClose() {
            FinishRename();
            base.PostClose();
        }

        private void DrawTemperature(Rect rect) {
            LoadoutStyle.Heading(ref rect, "LL_Temperature".TranslateSimple());
            var col = rect.width / 3;
            var header = rect.PopTopPartPixels(32);
            foreach (var key in new[] { "LL_State", "LL_Activate", "LL_Clear" })
                LoadoutStyle.Label(header.PopLeftPartPixels(col), key.TranslateSimple());
            var automatic = states.Where(s => !s.IsManual).ToList();
            foreach (var state in automatic) {
                var row = rect.PopTopPartPixels(42);
                TooltipHandler.TipRegion(row, Strings.AutomaticStateDesc);
                Widgets.DrawLightHighlight(row);
                LoadoutStyle.Badge(row.PopLeftPartPixels(col).ContractedBy(6), state);
                LoadoutStyle.Label(row.PopLeftPartPixels(col), LoadoutStyle.Threshold(state.id, true));
                LoadoutStyle.Label(row, LoadoutStyle.Threshold(state.id, false));
            }
            LoadoutStyle.Label(rect.PopTopPartPixels(35), "LL_Deadband".TranslateSimple(), LoadoutStyle.Detail);
            var map = pawn == null ? Find.CurrentMap : pawn.MapHeld;
            var location = pawn?.LabelShortCap.ToString() ?? Strings.Map;
            if (map != null) location += $"  /  {TemperatureSettingsPanel.Format(map.mapTemperature.OutdoorTemp)}";
            LoadoutStyle.Heading(ref rect, location);
            var active = pawn != null ? pawn.GetActiveStates().AsEnumerable() :
                TemperatureBand.StateIds(map?.GetComponent<MapTemperatureTracker>()?.Band ?? OutdoorBand.Mild);
            foreach (var state in automatic) {
                var row = rect.PopTopPartPixels(40);
                LoadoutStyle.Badge(row.PopLeftPartPixels(col).ContractedBy(5), state);
                LoadoutStyle.Label(row, active.Contains(state.id)
                    ? Strings.Active + " · " + "LL_Clear".TranslateSimple() + " " + LoadoutStyle.Threshold(state.id, false)
                    : Strings.Inactive, LoadoutStyle.Detail);
            }
        }
    }
}
