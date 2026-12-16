using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace LayeredLoadouts {
    public class Dialog_LoadoutEditor : Window {
        public const float WIDTH = 532;
        public const float HEIGHT = 738;
        internal readonly Pawn pawn;
        internal readonly LoadoutComponent component;
        private readonly StateSelection preview = new();
        internal IReadOnlySet<int> ShownStates => preview.Shown(component.Loadout.ActiveStates);
        internal ApparelProjection<ApparelChoice> Apparel { get; private set; }
        private readonly Panel_ShowCoverage coverage;
        private readonly Panel_PawnStats stats;
        private readonly Rect? previous;
        private Vector2 tagScroll;
        private Vector2 statScroll;
        private LoadoutElement dragging;

        public override Vector2 InitialSize => new(Mathf.Min(UI.screenWidth, WIDTH +
            (stats.ShouldDraw ? Panel_PawnStats.WIDTH : 0) + (coverage.ShouldDraw ? Panel_ShowCoverage.MIN_WIDTH : 0)),
            Mathf.Min(HEIGHT, UI.screenHeight));

        public Dialog_LoadoutEditor(Pawn pawn) : this(pawn, null) { }

        public Dialog_LoadoutEditor(Pawn pawn, Dialog_LoadoutEditor old) {
            this.pawn = pawn;
            component = pawn.GetComp<LoadoutComponent>();
            coverage = new Panel_ShowCoverage(this, old?.coverage.ShouldDraw ?? false) {
                Tab = old?.coverage.Tab ?? Panel_ShowCoverage.CoverageTab.Apparel
            };
            stats = new Panel_PawnStats(this, old?.stats.ShouldDraw ?? false);
            doCloseX = true;
            draggable = true;
            previous = old?.windowRect;
        }

        public override void SetInitialSizeAndPosition() {
            base.SetInitialSizeAndPosition();
            if (previous.HasValue) windowRect = previous.Value;
            Resize();
        }

        private void Resize() {
            windowRect.width = InitialSize.x;
            windowRect.x = Mathf.Clamp(windowRect.x, 0, UI.screenWidth - windowRect.width);
        }

        public override void PostClose() {
            EndDrag();
            base.PostClose();
        }

        public override void DoWindowContents(Rect rect) {
            Text.Font = GameFont.Small;
            var ev = Event.current;
            if (ev.type == EventType.KeyDown) {
                if (ev.keyCode == KeyCode.LeftArrow || ev.keyCode == KeyCode.Comma) {
                    ev.Use();
                    ThingSelectionUtility.SelectPreviousColonist();
                    return;
                }
                if (ev.keyCode == KeyCode.RightArrow || ev.keyCode == KeyCode.Period) {
                    ev.Use();
                    ThingSelectionUtility.SelectNextColonist();
                    return;
                }
            }
            var showCoverage = coverage.ShouldDraw;
            if (stats.ShouldDraw) stats.Draw(rect.PopLeftPartPixels(Panel_PawnStats.WIDTH));
            var middle = rect.PopLeftPartPixels(WIDTH - Margin * 2);
            DrawHeader(ref middle);
            var footer = middle.PopBottomPartPixels(48);
            var tagsHeight = component.Loadout.elements.Sum(RowHeight);
            var tags = middle.PopTopPartPixels(Mathf.Min(tagsHeight + 40, Mathf.Max(90, middle.height - 210)));
            DrawTags(tags);
            Apparel = ApparelUtility.Project(pawn.RaceProps.body, component.Loadout.ElementsWith(ShownStates));
            if (Apparel.Blocked.Count > 0) {
                var (item, winner) = Apparel.Blocked[0];
                LoadoutStyle.Conflict(middle.PopTopPartPixels(34), BlockedText(item, winner));
            }
            DrawStatistics(middle);
            DrawCurrent(footer);

            if (showCoverage && rect.width > 100) {
                rect.PopLeftPartPixels(14);
                coverage.Draw(rect);
            }
        }

        internal static string BlockedText(ApparelChoice item, ApparelChoice winner) =>
            "LL_Blocks".Translate(winner.Def.LabelCap, winner.Tag.name, item.Def.LabelCap, item.Tag.name);

        private void DrawHeader(ref Rect rect) {
            var title = rect.PopTopPartPixels(44);
            title.width -= 30;
            if (Widgets.ButtonImageFitted(title.PopLeftPartPixels(28).MiddlePartPixels(24), Textures.PreviousTex))
                ThingSelectionUtility.SelectPreviousColonist();
            Widgets.ThingIcon(title.PopLeftPartPixels(36), pawn);
            if (Widgets.ButtonImageFitted(title.PopRightPartPixels(28).MiddlePartPixels(24), Textures.NextTex))
                ThingSelectionUtility.SelectNextColonist();
            GUIUtility.WithModifiers(() => LoadoutStyle.Label(title, Strings.EditXLoadout(pawn.LabelShortCap)), GameFont.Medium);

            var tabs = rect.PopTopPartPixels(38);
            var w = tabs.width / 3;
            if (LoadoutStyle.Button(tabs.PopLeftPartPixels(w).ContractedBy(1), Strings.PawnStats, stats.ShouldDraw)) {
                windowRect.x += stats.ShouldDraw ? Panel_PawnStats.WIDTH : -Panel_PawnStats.WIDTH;
                stats.ShouldDraw = !stats.ShouldDraw;
                if (stats.ShouldDraw && UI.screenWidth < WIDTH + Panel_PawnStats.WIDTH + 315) coverage.ShouldDraw = false;
                Resize();
            }
            if (LoadoutStyle.Button(tabs.PopLeftPartPixels(w).ContractedBy(1), Strings.AddTag, false))
                Find.WindowStack.Add(new Dialog_TagSelector(LoadoutManager.Tags.Except(component.Loadout.AllTags).ToList(),
                    tag => component.AddTag(tag)));
            if (LoadoutStyle.Button(tabs.ContractedBy(1), Strings.Coverage, coverage.ShouldDraw)) {
                coverage.ShouldDraw = !coverage.ShouldDraw;
                if (coverage.ShouldDraw && UI.screenWidth < WIDTH + Panel_PawnStats.WIDTH + 315) stats.ShouldDraw = false;
                Resize();
            }

            var row = rect.PopTopPartPixels(48).ContractedBy(1, 6);
            LoadoutStyle.Label(row.PopRightPartPixels(Strings.WereActive.GetWidthCached() + 8), Strings.WereActive,
                LoadoutStyle.Detail, TextAnchor.MiddleRight);
            LoadoutStyle.Label(row.PopLeftPartPixels(Strings.ViewAsIf.GetWidthCached() + 8), Strings.ViewAsIf, LoadoutStyle.Detail);
            if (LoadoutStyle.Button(row, "")) Find.WindowStack.Add(new Dialog_StateChecklist(pawn, preview));
            var inside = row.ContractedBy(5, 3);
            LoadoutStyle.Label(inside.PopRightPartPixels(16), "▾");
            LoadoutStyle.States(inside, ShownStates, "LL_None".TranslateSimple());
        }

        private void DrawCurrent(Rect rect) {
            Widgets.DrawBoxSolidWithOutline(rect, LoadoutStyle.Panel, LoadoutStyle.Edge);
            rect = rect.ContractedBy(6);
            LoadoutStyle.Label(rect.PopLeftPartPixels(104), "LL_Current".TranslateSimple(), LoadoutStyle.Detail);
            var live = component.Loadout.ActiveStates;
            var automatic = LoadoutManager.States.FirstOrDefault(s => !s.IsManual && live.Contains(s.id));
            if (!preview.Live) LoadoutStyle.Label(rect.PopRightPartPixels(78), "LL_Preview".TranslateSimple(), LoadoutStyle.Alert);
            else if (automatic != null) LoadoutStyle.Label(rect.PopRightPartPixels(115),
                "LL_Clear".TranslateSimple() + " " + LoadoutStyle.Threshold(automatic.id, false), LoadoutStyle.Detail);
            LoadoutStyle.States(rect, live, Strings.DefaultStateName);
        }

        private static float RowHeight(LoadoutElement e) => 10 + 34 * Mathf.Max(1, Mathf.CeilToInt(e.Tag.requiredItems.Count / 4f));

        private void DrawTags(Rect rect) {
            LoadoutStyle.Heading(ref rect, Strings.AppliedTags);
            var elements = component.Loadout.elements;
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, elements.Sum(RowHeight));
            var implants = component.Loadout.HypotheticalProsthetics(ShownStates, pawn.RaceProps.body);
            Widgets.BeginScrollView(rect, ref tagScroll, view);
            LoadoutElement remove = null;
            var destination = -1;
            for (int index = 0; index < elements.Count; index++) {
                var element = elements[index];
                var tag = element.Tag;
                var row = view.PopTopPartPixels(RowHeight(element));
                if (Mouse.IsOver(row)) {
                    destination = index;
                    Widgets.DrawHighlight(row);
                }
                if (dragging == element) Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                var grip = row.PopLeftPartPixels(16);
                Widgets.DrawBoxSolid(grip, Panel_ShowCoverage.GetColorForTagAtIndex(index));
                GUIUtility.WithModifiers(() => Widgets.DrawTextureFitted(grip.MiddlePartPixels(24), Textures.DraggableTex, 1f),
                    color: Color.black);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && Mouse.IsOver(grip)) {
                    dragging = element;
                    GUIUtility.SetDragCursor();
                    Event.current.Use();
                }
                var active = element.Active(ShownStates);
                var controls = row.TopPartPixels(40);
                var edit = controls.PopRightPartPixels(30).ContractedBy(3);
                if (Widgets.ButtonImageFitted(edit, Textures.EditTex)) Find.WindowStack.Add(new Dialog_TagEditor(tag));
                TooltipHandler.TipRegion(edit, tag.name);
                if (Widgets.ButtonImageFitted(controls.PopRightPartPixels(30).ContractedBy(4), TexButton.Delete)) remove = element;
                LoadoutStyle.Label(controls.PopLeftPartPixels(109).ContractedBy(5, 0), tag.name, active ? Color.white : Color.gray);
                var icons = controls.PopLeftPartPixels(136);
                var auto = element.State?.IsManual == false;
                var button = controls.ContractedBy(4);
                if (LoadoutStyle.Button(button, auto ? "" : element.StateName, active))
                    Find.WindowStack.Add(new Dialog_SetTagLoadoutState(element, this));
                if (auto) LoadoutStyle.Badge(button.ContractedBy(3), element.State, element.StateName);
                TooltipHandler.TipRegion(button, element.StateName);
                for (var i = 0; i < tag.requiredItems.Count; i++) {
                    var icon = new Rect(icons.x + i % 4 * 34, icons.y + i / 4 * 34 + 3, 34, 34);
                    var item = tag.requiredItems[i];
                    GUIUtility.WithModifiers(() => GUIUtility.DrawItemIcon(icon, item), color: active ? Color.white : Color.gray);
                    if (active && implants.Conflicting(item)) GUIUtility.ProstheticConflictOverlay(icon, implants.Conflicts[item]);
                }
            }
            Widgets.EndScrollView();
            if (remove != null) component.RemoveTag(remove);
            if (dragging != null && Event.current.type == EventType.MouseDrag && destination >= 0 &&
                elements.IndexOf(dragging) != destination && elements.Remove(dragging)) {
                elements.Insert(destination, dragging);
                component.Loadout.TagsChanged();
                if (ModBase.settings.immediatelyResolveLoadout) component.Loadout.RequiresUpdate();
                SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
                Event.current.Use();
            }
            if (Event.current.rawType == EventType.MouseUp || !Input.GetMouseButton(0)) EndDrag();
        }

        private void EndDrag() {
            if (dragging != null) GUIUtility.ResetCursor();
            dragging = null;
        }

        private void DrawStatistics(Rect rect) {
            LoadoutStyle.Heading(ref rect, Strings.LoadoutStatistics);
            var gear = Apparel.Worn.Select(a => (item: a.Item, def: a.Def))
                .Concat(component.Loadout.CarriedItemsWith(ShownStates).Where(i => !i.IsApparel)
                    .Select(i => (item: i, def: i.RepresentativeDef))).ToList();
            var (mass, capacity) = Utility.HypotheticalWeight(pawn, gear);
            GUIUtility.BarWithOverlay(rect.PopTopPartPixels(34).ContractedBy(0, 2),
                capacity > 0 ? Mathf.Clamp01(mass / capacity) : 0,
                (mass > capacity ? Textures.ValvetTex : Textures.RWPrimaryTex) as Texture2D, Strings.Weight,
                $"{mass:0.#}/{capacity.ToStringMass()}", Strings.WeightOverCapacity);
            var offsets = gear.Where(g => g.def.equippedStatOffsets != null)
                .SelectMany(g => g.def.equippedStatOffsets.Select(mod => (g.item, g.def, mod)))
                .GroupBy(entry => entry.mod.stat).ToList();
            if (offsets.Count == 0) return;
            TooltipHandler.TipRegion(rect.TopPartPixels(30), Strings.EquippedStatOffsetsDesc);
            LoadoutStyle.Heading(ref rect, Strings.EquippedStatOffsets);
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, offsets.Count * 30);
            Widgets.BeginScrollView(rect, ref statScroll, view);
            foreach (var group in offsets) {
                var stat = group.Key;
                var row = view.PopTopPartPixels(30);
                if ((int)row.y % 60 == 0) Widgets.DrawLightHighlight(row);
                Widgets.DrawHighlightIfMouseover(row);
                LoadoutStyle.Label(row.PopLeftPartPixels(row.width * .51f), stat.LabelCap, LoadoutStyle.Detail);
                LoadoutStyle.Label(row.PopLeftPartPixels(94), stat.Worker.ValueToString(group.Sum(g => g.mod.value), false));
                foreach (var (item, def, mod) in group) {
                    if (row.width < 28) {
                        TooltipHandler.TipRegion(row, string.Join("\n", group.Select(g => g.def.LabelCap.ToString())));
                        break;
                    }
                    GUIUtility.DrawItemIcon(row.PopRightPartPixels(28), item, false,
                        def.LabelCap + " " + stat.Worker.ValueToString(mod.value, false), item.MemberFor(def));
                }
            }
            Widgets.EndScrollView();
        }
    }
}
