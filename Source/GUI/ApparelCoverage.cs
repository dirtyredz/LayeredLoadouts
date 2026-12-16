using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    public class ApparelCoverage {
        private enum View { Layers, Doll, Slots, Compare }
        private View mode;
        private readonly Dialog_LoadoutEditor parent;
        private Vector2 scroll;
        private bool showEmpty;
        private int focus = PawnStates.NoState;
        private ApparelProjection<ApparelChoice> Projection => parent.Apparel;
        private Loadout Loadout => parent.component.Loadout;
        private readonly List<BodyPartGroup> groups;
        private readonly List<ApparelLayerDef> layers;
        private readonly List<(BodyPartGroupDef group, ApparelLayerDef layer)> slots;

        public ApparelCoverage(Dialog_LoadoutEditor parent) {
            this.parent = parent;
            groups = ApparelUtility.GetBodyPartGroupFor(parent.pawn.RaceProps.body).children
                .SelectMany(g => g.children.Prepend(g)).ToList();
            layers = groups.SelectMany(g => g.layers).Distinct().OrderByDescending(l => l.drawOrder).ToList();
            slots = groups.SelectMany(g => g.layers.OrderByDescending(l => l.drawOrder).Select(l => (g.def, l))).ToList();
        }

        public void Draw(Rect rect, BodyDef body) {
            var tabs = rect.PopTopPartPixels(36);
            var width = Mathf.Min(tabs.width / 4, 104);
            foreach (var option in new[] { View.Layers, View.Doll, View.Slots, View.Compare }) {
                if (LoadoutStyle.Button(tabs.PopLeftPartPixels(width).ContractedBy(2),
                        ("LL_" + option).TranslateSimple(), mode == option)) {
                    scroll = Vector2.zero;
                    mode = option;
                }
            }
            LoadoutStyle.Heading(ref rect, Strings.ApparelTab + "   /   " + (mode == View.Compare ?
                "LL_Compare".TranslateSimple() : Projection.Worn.Count + " " + "LL_Worn".TranslateSimple()));
            var footer = rect.PopBottomPartPixels(46).ContractedBy(0, 3);
            if (mode == View.Compare) {
                DrawCompare(rect, footer, body);
                return;
            }

            if (mode != View.Slots) DrawLegend(rect.PopBottomPartPixels(37));
            if (mode == View.Layers) DrawLayers(rect);
            else if (mode == View.Slots) DrawSlots(rect);
            else DrawDoll(rect);

            if (Projection.Blocked.Count == 0) LoadoutStyle.Label(footer, "LL_NoConflict".TranslateSimple(), LoadoutStyle.Detail);
            else {
                var reasons = Projection.Blocked.Select(b => Dialog_LoadoutEditor.BlockedText(b.item, b.winner)).ToList();
                LoadoutStyle.Conflict(footer, reasons[0]);
                TooltipHandler.TipRegion(footer, string.Join("\n", reasons));
            }
        }

        private void DrawLegend(Rect rect) {
            var blocked = Projection.Blocked.Count;
            if (blocked > 0) LoadoutStyle.Label(rect.PopRightPartPixels(110), $"▲ {blocked} " + "LL_Blocked".TranslateSimple(),
                LoadoutStyle.Alert, TextAnchor.MiddleRight);
            var tags = Projection.Worn.Select(w => w.Tag).Distinct().ToList();
            if (tags.Count == 0) return;
            var width = Mathf.Min(120, rect.width / tags.Count);
            if (width < 42) {
                LoadoutStyle.Label(rect, string.Join(", ", tags.Select(t => t.name)));
                return;
            }
            foreach (var tag in tags) LoadoutStyle.Chip(rect.PopLeftPartPixels(width).ContractedBy(2), tag, Loadout.IndexOf(tag));
        }

        private Rect Begin(Rect rect, float minWidth, float height) {
            var view = new Rect(0, 0, Mathf.Max(rect.width - UIC.SCROLL_WIDTH, minWidth), height);
            Widgets.BeginScrollView(rect, ref scroll, view);
            return view;
        }

        private void DrawLayers(Rect rect) {
            var view = Begin(rect, 122 + layers.Count * 72, (groups.Count + 1) * 30);
            var width = (view.width - 122) / Mathf.Max(1, layers.Count);
            var header = view.PopTopPartPixels(30);
            LoadoutStyle.Label(header.PopLeftPartPixels(122), Strings.BodyGroup, LoadoutStyle.Detail);
            foreach (var layer in layers)
                LoadoutStyle.Label(header.PopLeftPartPixels(width), layer.LabelCap, LoadoutStyle.Detail, TextAnchor.MiddleCenter);
            foreach (var group in groups) {
                var row = view.PopTopPartPixels(30);
                var name = row.PopLeftPartPixels(122);
                if (group.parent.def != null) name.xMin += 12;
                LoadoutStyle.Label(name, group.def.LabelCap);
                foreach (var layer in layers) {
                    var cell = row.PopLeftPartPixels(width).ContractedBy(1);
                    if (!group.layers.Contains(layer)) continue;
                    Widgets.DrawBoxSolidWithOutline(cell, LoadoutStyle.Panel, LoadoutStyle.Edge);
                    var winner = WinnerAt(Projection, group.def, layer);
                    var blocked = Projection.Blocked.Where(b => b.item.Slot.Intersects(group.def, layer)).ToList();
                    if (winner != null) {
                        GUIUtility.WithModifiers(() => GUI.DrawTexture(cell.LeftPartPixels(cell.height), Textures.CornerTex),
                            color: Panel_ShowCoverage.GetColorForTagAtIndex(Loadout.IndexOf(winner.Tag)));
                        var icon = new Rect(cell.center.x - (blocked.Count > 0 ? 26 : 13), cell.y + 1, 26, 26);
                        GUIUtility.DrawItemIcon(icon, winner.Item, false, "", winner.Item.MemberFor(winner.Def));
                    }
                    if (blocked.Count > 0) {
                        var icon = new Rect(cell.center.x - (winner == null ? 12 : 0), cell.y + 2, 24, 24);
                        Widgets.DrawBoxSolidWithOutline(icon, LoadoutStyle.Panel, Color.red);
                        Widgets.DefIcon(icon.ContractedBy(2), blocked[0].item.Def, color: Color.gray);
                    }
                    var tips = blocked.Select(b => Dialog_LoadoutEditor.BlockedText(b.item, b.winner)).ToList();
                    if (winner != null) tips.Insert(0, Describe(winner));
                    if (tips.Count > 0) TooltipHandler.TipRegion(cell, string.Join("\n", tips));
                }
            }
            Widgets.EndScrollView();
        }

        private static string Describe(ApparelChoice a) => $"{a.Def.LabelCap} · {a.Tag.name}\n" +
            string.Join(", ", a.Def.apparel.bodyPartGroups.Select(g => g.LabelCap)) +
            (a.Item.HasAlternatives ? "\n" + a.Item.RankedMembersDescription() : "");

        private static ApparelChoice WinnerAt(ApparelProjection<ApparelChoice> projection, BodyPartGroupDef group, ApparelLayerDef layer)
            => projection.Worn.FirstOrDefault(a => a.Slot.Intersects(group, layer));

        private static void Garment(Rect rect, ApparelChoice a) {
            if (a == null) {
                LoadoutStyle.Label(rect, "—", LoadoutStyle.Detail);
                return;
            }
            var icon = rect.PopLeftPartPixels(32).MiddlePartPixels(32);
            GUIUtility.DrawItemIcon(icon, a.Item, false, Describe(a), a.Item.MemberFor(a.Def));
            LoadoutStyle.Label(rect, a.Def.LabelCap);
        }

        private void DrawSlots(Rect rect) {
            Widgets.CheckboxLabeled(rect.PopTopPartPixels(30).LeftPartPixels(185), "LL_Empty".TranslateSimple(), ref showEmpty);
            var empty = showEmpty ? slots.Where(s => WinnerAt(Projection, s.group, s.layer) == null &&
                !Projection.Blocked.Any(b => b.item.Slot.Intersects(s.group, s.layer))).ToList() : new();
            var view = Begin(rect, 630, (1 + Projection.Worn.Count + Projection.Blocked.Count + empty.Count) * 40);
            var col = view.width / 5;
            var header = view.PopTopPartPixels(40);
            foreach (var title in new[] { Strings.BodyGroup, "LL_Layer".TranslateSimple(), "LL_Item".TranslateSimple(),
                         "LL_Source".TranslateSimple(), "LL_Result".TranslateSimple() })
                LoadoutStyle.Label(header.PopLeftPartPixels(col), title, LoadoutStyle.Detail);

            void Row(ApparelChoice a, bool blocked, bool wins) {
                var row = view.PopTopPartPixels(40);
                if (blocked || wins) Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                else Widgets.DrawLightHighlight(row.ContractedBy(0, 1));
                LoadoutStyle.Label(row.PopLeftPartPixels(col), string.Join(", ", a.Def.apparel.bodyPartGroups.Select(g => g.LabelCap)));
                LoadoutStyle.Label(row.PopLeftPartPixels(col), string.Join(", ", a.Def.apparel.layers.Select(l => l.LabelCap)));
                Garment(row.PopLeftPartPixels(col), a);
                LoadoutStyle.Chip(row.PopLeftPartPixels(col).ContractedBy(4), a.Tag, Loadout.IndexOf(a.Tag));
                if (blocked) LoadoutStyle.Conflict(row, "LL_Blocked".TranslateSimple());
                else LoadoutStyle.Label(row, (wins ? "LL_Wins" : "LL_Worn").TranslateSimple());
            }

            foreach (var a in Projection.Worn.OrderBy(a => slots.FindIndex(s => a.Slot.Intersects(s.group, s.layer)))) {
                var losers = Projection.Blocked.Where(b => b.winner == a).ToList();
                Row(a, false, losers.Count != 0);
                foreach (var loser in losers) Row(loser.item, true, false);
            }
            foreach (var (group, layer) in empty) {
                var row = view.PopTopPartPixels(40);
                LoadoutStyle.Label(row.PopLeftPartPixels(col), group.LabelCap);
                LoadoutStyle.Label(row.PopLeftPartPixels(col), layer.LabelCap);
                LoadoutStyle.Label(row, "LL_Free".TranslateSimple(), LoadoutStyle.Detail);
            }
            Widgets.EndScrollView();
        }

        private void DrawCompare(Rect rect, Rect footer, BodyDef body) {
            var shown = parent.ShownStates;
            var selected = LoadoutManager.States.Where(s => shown.Contains(s.id)).OrderByDescending(s => s.IsManual).ToList();
            if (selected.Count == 0) {
                LoadoutStyle.Label(rect.TopPartPixels(40), "LL_NoSelected".TranslateSimple());
                return;
            }
            if (!selected.Any(s => s.id == focus)) focus = StateSelection.Focus(selected.Select(s => s.id), shown);
            var state = selected.First(s => s.id == focus);
            var controls = rect.PopTopPartPixels(34);
            LoadoutStyle.Label(controls.PopLeftPartPixels(74), "LL_Isolate".TranslateSimple());
            if (LoadoutStyle.Button(controls.LeftPartPixels(170), state.name + "  ▾")) {
                Find.WindowStack.Add(new FloatMenu(selected.Select(s => new FloatMenuOption(s.name, () => focus = s.id)).ToList()));
            }
            TooltipHandler.TipRegion(controls, "LL_CompareHint".TranslateSimple());
            var baseline = new HashSet<int>(shown);
            baseline.Remove(focus);
            var before = ApparelUtility.Project(body, Loadout.ElementsWith(baseline));
            var only = ApparelUtility.Project(body, Loadout.ElementsWith(shown).Where(e => e.State?.id == focus));
            var rows = slots.Select(s => (s.group, s.layer, first: WinnerAt(before, s.group, s.layer),
                    middle: WinnerAt(only, s.group, s.layer), last: WinnerAt(Projection, s.group, s.layer)))
                .Where(s => s.first != null || s.middle != null || s.last != null)
                .GroupBy(s => (s.layer, s.first, s.middle, s.last)).ToList();
            var view = Begin(rect, 596, rows.Count * 50 + 40);
            var col = view.width / 4;
            var header = view.PopTopPartPixels(40);
            LoadoutStyle.Label(header.PopLeftPartPixels(col), Strings.BodyGroup);
            LoadoutStyle.Label(header.PopLeftPartPixels(col), Strings.StatesLabel(baseline, "LL_None".TranslateSimple()));
            LoadoutStyle.Label(header.PopLeftPartPixels(col), "LL_Only".Translate(state.name));
            LoadoutStyle.Label(header, string.Join(" + ", selected.Select(s => s.name)), LoadoutStyle.Alert);
            var changes = 0;
            foreach (var group in rows) {
                var (layer, first, middle, last) = group.Key;
                var row = view.PopTopPartPixels(50);
                if (first?.Def != last?.Def || first?.Tag != last?.Tag) {
                    changes += group.Count();
                    Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                } else Widgets.DrawLightHighlight(row.ContractedBy(0, 1));
                var label = row.PopLeftPartPixels(col);
                LoadoutStyle.Label(label.PopTopPartPixels(25), string.Join(", ", group.Select(s => s.group.LabelCap)));
                LoadoutStyle.Label(label, layer.LabelCap, LoadoutStyle.Detail);
                Garment(row.PopLeftPartPixels(col), first);
                Garment(row.PopLeftPartPixels(col), middle);
                Garment(row, last);
            }
            Widgets.EndScrollView();
            LoadoutStyle.Label(footer, "LL_Changes".Translate(changes), LoadoutStyle.Alert);
            TooltipHandler.TipRegion(footer, "LL_CompareHint".TranslateSimple());
        }

        // The live portrait would show what the pawn is wearing now. Place projected gear on a neutral figure.
        private ApparelChoice DrawFigure(Rect rect) {
            float scale = Mathf.Min(rect.width / 180, rect.height / 346);
            Rect At(float x, float y, float w, float h) =>
                new(rect.center.x + x * scale, rect.y + y * scale, w * scale, h * scale);
            var outline = new Color(.33f, .36f, .37f);
            var fill = new Color(.19f, .21f, .22f);
            foreach (var side in new[] { -1, 1 }) {
                var shoulder = At(side * 39, 86, 0, 0).position;
                var wrist = At(side * 67, 193, 0, 0).position;
                Widgets.DrawLine(shoulder, wrist, outline, 23 * scale);
                Widgets.DrawLine(shoulder, wrist, fill, 20 * scale);
                Widgets.DrawBoxSolidWithOutline(At(side * 24 - 18, 191, 36, 120), fill, outline);
                Widgets.DrawBoxSolidWithOutline(At(side * 27 - 22, 305, 44, 26), fill, outline);
            }
            Widgets.DrawBoxSolidWithOutline(At(-44, 74, 88, 127), fill, outline);
            Widgets.DrawBoxSolidWithOutline(At(-27, 22, 54, 49), fill, outline);
            Widgets.DrawBoxSolid(At(-12, 54, 4, 7), Color.black);
            Widgets.DrawBoxSolid(At(8, 54, 4, 7), Color.black);

            ApparelChoice hover = null;
            void DrawAt(Rect region, params string[] parts) {
                var item = Projection.Worn.Where(a => a.Def.apparel.bodyPartGroups.Any(g => parts.Contains(g.defName)))
                    .OrderByDescending(a => a.Def.apparel.layers.Select(l => l.drawOrder).DefaultIfEmpty().Max()).FirstOrDefault();
                if (item == null) return;
                GUIUtility.DrawItemIcon(region, item.Item, false, Describe(item), item.Item.MemberFor(item.Def));
                if (Mouse.IsOver(region)) hover = item;
            }

            DrawAt(At(-38, 0, 76, 54), "UpperHead", "FullHead");
            DrawAt(At(-43, 205, 86, 85), "Legs");
            DrawAt(At(-85, 172, 40, 46), "Hands", "LeftHand");
            DrawAt(At(45, 172, 40, 46), "Hands", "RightHand");
            DrawAt(At(-47, 289, 94, 57), "Feet");
            DrawAt(At(-65, 68, 130, 130), "Torso");
            return hover;
        }

        private void DrawDoll(Rect rect) {
            var stacks = groups.Select(g => (group: g.def, items: Projection.Worn
                    .Where(a => a.Def.apparel.bodyPartGroups.Contains(g.def))
                    .OrderByDescending(a => a.Def.apparel.layers.Select(l => l.drawOrder).DefaultIfEmpty().Max()).ToList()))
                .Where(g => g.items.Count > 0).ToList();
            var split = (stacks.Count + 1) / 2;
            var view = Begin(rect, 540, Mathf.Max(rect.height - UIC.SCROLL_WIDTH,
                Mathf.Max(stacks.Take(split).Sum(g => 35 + g.items.Count * 48), stacks.Skip(split).Sum(g => 35 + g.items.Count * 48))));
            var left = view.PopLeftPartPixels(view.width / 3);
            var right = view.PopRightPartPixels(left.width);
            var center = view.TopPartPixels(Mathf.Min(view.height, 395)).ContractedBy(6);
            var hover = DrawFigure(center);
            var column = left;
            for (int i = 0; i < stacks.Count; i++) {
                if (i == split) column = right;
                var (group, items) = stacks[i];
                LoadoutStyle.Heading(ref column, group.LabelCap);
                foreach (var item in items) {
                    var row = column.PopTopPartPixels(48);
                    if (hover == item || Projection.Blocked.Any(b => b.winner == item))
                        Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                    Garment(row.PopTopPartPixels(26), item);
                    LoadoutStyle.Label(row, string.Join(", ", item.Def.apparel.layers.Select(l => l.LabelCap)), LoadoutStyle.Detail);
                }
            }
            Widgets.EndScrollView();
        }
    }
}
