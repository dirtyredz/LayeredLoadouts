using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public partial class MainTabWindow_LoadoutOverview : MainTabWindow {
        private void DrawTable(Rect rect) {
            Widgets.DrawBoxSolid(rect, LoadoutStyle.Panel);
            var headerRect = rect.PopTopPartPixels(30);
            Widgets.DrawLightHighlight(headerRect);
            DrawHeader(headerRect);

            // ends with the rows, rather than over their scrollbar
            GUI.color = Widgets.SeparatorLineColor;
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width - UIC.SCROLL_WIDTH);
            GUI.color = Color.white;
            rect.AdjVertBy(2f);

            if (pawns.Count == 0) {
                GUI.color = Color.gray;
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(rect.TopPartPixels(UIC.SPACED_HEIGHT), Strings.OverviewNoPawns);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                return;
            }

            // scroll while dragging a tag near the top or bottom
            if (Dragging && Event.current.type == EventType.Repaint && Mouse.IsOver(rect.ExpandedBy(0, SCROLL_MARGIN))) {
                var y = Event.current.mousePosition.y;
                var direction = y < rect.y + SCROLL_MARGIN ? -1 : y > rect.yMax - SCROLL_MARGIN ? 1 : 0;
                tableScroll.y = Mathf.Clamp(tableScroll.y + direction * SCROLL_SPEED * Time.deltaTime, 0, Mathf.Max(0, tableHeight - rect.height));
            }

            if (selected.Count > 1) {
                DrawSelectionBar(rect.PopBottomPartPixels(UIC.SPACED_HEIGHT));
                rect.PopBottomPartPixels(GenUI.GapTiny);
            }

            var viewRect = new Rect(rect.x, rect.y, rect.width - UIC.SCROLL_WIDTH, tableHeight);
            Widgets.BeginScrollView(rect, ref tableScroll, viewRect);

            var visible = rect;
            visible.y += tableScroll.y;

            var height = 0f;
            var rowsRect = viewRect;
            for (int i = 0; i < pawns.Count; i++) {
                var pawn = pawns[i];
                var chipsWidth = ChipsWidth(viewRect.width);
                LayoutChips(pawn.GetComp<LoadoutComponent>().Loadout.elements, chipsWidth, out var rowHeight);

                var rowRect = rowsRect.PopTopPartPixels(rowHeight);
                height += rowHeight;
                if (!rowRect.Overlaps(visible)) continue;

                DrawRow(rowRect, pawn, i);
            }

            Widgets.EndScrollView();
            tableHeight = height;
        }

        // [ 3 selected ] [ Add tag ] [ Remove tag ] [ Paste ]
        private void DrawSelectionBar(Rect rect) {
            GUI.color = Widgets.SeparatorLineColor;
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width - UIC.SCROLL_WIDTH);
            GUI.color = Color.white;
            rect = rect.ContractedBy(0, 2f);

            var chosen = Selected.ToList();
            var components = chosen.Select(p => p.GetComp<LoadoutComponent>()).ToList();

            var label = Strings.OverviewSelectedCount(chosen.Count);
            LoadoutStyle.Label(rect.PopLeftPartPixels(label.GetWidthCached() + UIC.SMALL_GAP), label, LoadoutStyle.Gold);

            bool Button(string text, bool primary = false) {
                var buttonRect = rect.PopLeftPartPixels(Mathf.Max(100f, text.GetWidthCached() + UIC.SMALL_GAP * 2));
                rect.PopLeftPartPixels(GenUI.GapTiny);
                return LoadoutStyle.Button(buttonRect, text, primary);
            }

            if (Button(Strings.AddTag, true)) {
                Find.WindowStack.Add(new Dialog_TagSelector(LoadoutManager.Tags, tag => {
                    foreach (var component in components.Where(c => !c.Loadout.AllTags.Contains(tag))) {
                        component.AddTag(tag, insertAtStart: false);
                    }
                }));
            }

            if (Button(Strings.OverviewRemoveTags)) {
                var tags = components.SelectMany(c => c.Loadout.AllTags).Distinct().ToList();
                Find.WindowStack.Add(new Dialog_TagSelector(tags, tag => {
                    foreach (var component in components) {
                        var element = component.Loadout.elements.FirstOrDefault(e => e.Tag == tag);
                        if (element != null) {
                            component.RemoveTag(element);
                        }
                    }
                }));
            }

            var pasteTo = chosen.Where(LoadoutCopyPaste.CanPasteTo).ToList();
            if (pasteTo.Any() && Button(Strings.OverviewPasteToSelected(pasteTo.Count))) {
                pasteTo.ForEach(LoadoutCopyPaste.PasteTo);
            }
            if (rect.width > 180)
                LoadoutStyle.Label(rect, "LL_SelectionHint".TranslateSimple(), LoadoutStyle.Detail, TextAnchor.MiddleRight);
        }

        private void DrawHeader(Rect rect) {
            rect.width -= UIC.SCROLL_WIDTH;

            void Column(Rect columnRect, string label, SortBy by) {
                Widgets.DrawHighlightIfMouseover(columnRect);
                GUI.color = sortBy == by ? Color.white : Color.gray;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(columnRect, label);
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;

                if (sortBy == by) {
                    var iconRect = new Rect(columnRect.x + label.GetWidthCached() + GenUI.GapTiny, columnRect.y, columnRect.height, columnRect.height);
                    Widgets.DrawTextureFitted(iconRect, descending ? Textures.SortByStatDscTex : Textures.SortByStatAscTex, 0.8f);
                }

                TooltipHandler.TipRegion(columnRect, Strings.OverviewSortDesc);
                if (!Widgets.ButtonInvisible(columnRect)) return;

                descending = sortBy == by && !descending;
                sortBy = by;
                FindPawns();
            }

            Column(rect.PopLeftPartPixels(NAME_WIDTH).RightPartPixels(NAME_WIDTH - UIC.SMALL_ICON - GenUI.GapTiny), Strings.OverviewName, SortBy.Name);
            Column(rect.PopLeftPartPixels(STATE_WIDTH), Strings.OverviewState, SortBy.State);
            rect.PopRightPartPixels(ButtonsWidth);
            Column(rect, Strings.OverviewTags, SortBy.Tags);
        }

        // the width left over for a row's tags, after its other columns
        private static float ChipsWidth(float rowWidth) => rowWidth - NAME_WIDTH - STATE_WIDTH - GenUI.GapTiny - ButtonsWidth;

        // copy (and paste, once something is copied) & edit
        private static float ButtonsWidth => LoadoutCopyPaste.Width(UIC.SMALL_ICON) + GenUI.GapTiny + UIC.SPACED_HEIGHT;

        private void DrawRow(Rect rect, Pawn pawn, int idx) {
            if (selected.Contains(pawn)) {
                Widgets.DrawBoxSolid(rect, LoadoutStyle.Selected);
                Widgets.DrawBoxSolid(rect.LeftPartPixels(2), LoadoutStyle.Alert);
            } else if (idx % 2 == 1) {
                Widgets.DrawLightHighlight(rect);
            }
            Widgets.DrawHighlightIfMouseover(rect);

            var line = rect.TopPartPixels(UIC.SPACED_HEIGHT);
            DrawName(line.PopLeftPartPixels(NAME_WIDTH), pawn);

            var component = pawn.GetComp<LoadoutComponent>();
            var stateRect = line.PopLeftPartPixels(STATE_WIDTH).ContractedBy(GenUI.GapTiny, 2f);
            Widgets.Dropdown(stateRect, pawn, PawnColumnWorker_LoadoutState.ManualStatesOf,
                PawnColumnWorker_LoadoutState.GenerateMenuFor, "");
            LoadoutStyle.ButtonFace(stateRect, true);
            var stateLabel = stateRect.ContractedBy(4, 0);
            LoadoutStyle.Label(stateLabel.PopRightPartPixels(14), "▾");
            LoadoutStyle.States(stateLabel, pawn.GetActiveStates(), Strings.DefaultStateName);
            line.PopLeftPartPixels(GenUI.GapTiny);

            var buttons = line.PopRightPartPixels(ButtonsWidth);
            var editRect = buttons.PopRightPartPixels(UIC.SPACED_HEIGHT).ContractedBy(2f);
            if (Widgets.ButtonImageFitted(editRect, Textures.EditTex)) {
                Find.WindowStack.Add(new Dialog_LoadoutEditor(pawn));
            }
            TooltipHandler.TipRegion(editRect, () => Strings.EditLoadoutDesc(pawn), 388492);
            var info = InfoFor(pawn);

            buttons.PopRightPartPixels(GenUI.GapTiny);
            var copyPasteRect = buttons.RightPartPixels(LoadoutCopyPaste.Width(UIC.SMALL_ICON)).MiddlePartPixels(UIC.SMALL_ICON);
            LoadoutCopyPaste.Draw(copyPasteRect, pawn);

            var state = ShownStatesFor(pawn);
            var chipsRect = new Rect(line.x, rect.y, line.width, rect.height);
            var elements = component.Loadout.elements;
            var chips = LayoutChips(elements, chipsRect.width, out _);
            foreach (var (element, i) in elements.ToList().WithIndex()) {
                var chipRect = chips[i];
                chipRect.position += chipsRect.position;
                DrawChip(chipRect, pawn, element, element.Active(state), info.warnings.TryGetValue(element));
            }

            if (Dragging && Mouse.IsOver(rect)) {
                FindDropTarget(rect, chipsRect, pawn, chips);
            }

            var addRect = chips[chips.Count - 1];
            addRect.position += chipsRect.position;
            LoadoutStyle.ButtonFace(addRect, false);
            if (Widgets.ButtonImageFitted(addRect.ContractedBy(4f), TexButton.Plus)) {
                Find.WindowStack.Add(new Dialog_TagSelector(LoadoutManager.Tags.Except(component.Loadout.AllTags).ToList(),
                    tag => component.AddTag(tag, insertAtStart: false)));
            }
            TooltipHandler.TipRegion(addRect, Strings.AddTag);
        }

        private void DrawName(Rect rect, Pawn pawn) {
            var iconRect = rect.PopLeftPartPixels(UIC.SMALL_ICON).MiddlePartPixels(UIC.SMALL_ICON);
            Widgets.ThingIcon(iconRect, pawn);
            rect.PopLeftPartPixels(GenUI.GapTiny);

            // pawns away from a map, e.g. in a caravan
            if (!pawn.Spawned) {
                GUI.color = Color.gray;
            }
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(rect, pawn.LabelShortCap.Truncate(rect.width));
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            var clickRect = rect;
            clickRect.xMin -= UIC.SMALL_ICON + GenUI.GapTiny;
            if (Widgets.ButtonInvisible(clickRect)) {
                Select(pawn);
            }
            TooltipHandler.TipRegion(clickRect, Strings.OverviewSelectDesc);
        }

    }
}
