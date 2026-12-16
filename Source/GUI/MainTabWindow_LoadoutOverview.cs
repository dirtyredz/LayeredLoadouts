using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    // Every colonist's tags in one table, for managing the tags of a large colony
    // [ Search ] [ Maps ]                          View as if [ State ] were active
    // [ Name ] [ State ] [ Tag ] [ Tag ] [ Tag ] [ + ]            [ Copy ] [ Paste ] [ Edit ]
    public partial class MainTabWindow_LoadoutOverview : MainTabWindow {

        private const float NAME_WIDTH = 130f;
        private const float STATE_WIDTH = 236f;
        // the width of the strip which shows or hides the pawn stats
        private const float COLLAPSE_WIDTH = 16f;
        // how often (in frames) the list of pawns is found again
        private const int REFRESH_INTERVAL = 60;
        // which pawns are listed
        private enum Scope {
            CurrentMap,
            AllMaps,
            // all maps, and caravans
            Everywhere
        }

        private enum SortBy {
            Name,
            State,
            Tags
        }

        // what's shown for a pawn which takes a while to work out, see `InfoFor`
        private class RowInfo {
            public int signature;
            // why a tag is marked, e.g. its prosthetics conflicting with another tag's
            public Dictionary<LoadoutElement, string> warnings = new Dictionary<LoadoutElement, string>();
        }

        private List<Pawn> pawns = new List<Pawn>();
        private int pawnsFoundFrame = -1;
        private Pawn focused = null;
        // the pawns acted on together, see `ActedOn`
        private HashSet<Pawn> selected = new HashSet<Pawn>();
        private Dictionary<Pawn, RowInfo> infos = new Dictionary<Pawn, RowInfo>();

        private QuickSearchWidget search = new QuickSearchWidget();
        private Scope scope = Scope.AllMaps;
        private SortBy sortBy = SortBy.Name;
        private bool descending = false;
        // shows tags as if these states were active, rather than each pawn's own (null)
        private IReadOnlySet<int> previewStates = null;

        private Vector2 tableScroll = Vector2.zero;
        private float tableHeight = 0f;

        private readonly Panel_PawnStats statsPanel;
        private bool showStats = false;

        private IEnumerable<Pawn> Selected => pawns.Where(selected.Contains);

        public override Vector2 RequestedTabSize => new Vector2(1500f, Mathf.Max(480f, 140f + pawns.Count * UIC.SPACED_HEIGHT));

        public MainTabWindow_LoadoutOverview() {
            statsPanel = new Panel_PawnStats(() => focused, () => ShownStatesFor(focused), () => StepFocus(-1), () => StepFocus(1), true);
        }

        public override void PreOpen() {
            FindPawns();
            focused = Find.Selector.SelectedPawns.FirstOrDefault(pawns.Contains) ?? focused;
            if (!pawns.Contains(focused)) {
                focused = pawns.FirstOrDefault();
            }
            selected.Clear();
            if (focused != null) {
                selected.Add(focused);
            }

            // sets the size, so after the pawns are found
            base.PreOpen();
        }

        private void FindPawns() {
            pawnsFoundFrame = Time.frameCount;
            // also catches changes the signatures don't, e.g. to an apparel policy
            infos.Clear();

            var maps = scope == Scope.CurrentMap ? new List<Map> { Find.CurrentMap }.Where(m => m != null) : Find.Maps;
            var found = maps.SelectMany(map => map.mapPawns.AllPawns);
            if (scope == Scope.Everywhere) {
                found = found.Concat(Find.WorldObjects.Caravans.SelectMany(caravan => caravan.PawnsListForReading));
            }

            found = found
                .Where(p => p.IsValidLoadoutHolder())
                .Distinct()
                .Where(p => !search.filter.Active || search.filter.Matches(p.LabelShort)
                    || p.GetComp<LoadoutComponent>().Loadout.AllTags.Any(t => search.filter.Matches(t.name)));

            IOrderedEnumerable<Pawn> sorted = sortBy switch {
                SortBy.State => found.OrderBy(p => p.GetActiveStates().Count == 0 ? string.Empty : p.ActiveStatesLabel()),
                SortBy.Tags => found.OrderBy(p => p.GetComp<LoadoutComponent>().Loadout.elements.Count),
                _ => found.OrderBy(p => p.LabelShort)
            };
            pawns = sorted.ThenBy(p => p.LabelShort).ToList();
            if (descending) {
                pawns.Reverse();
            }

            if (!pawns.Contains(focused)) {
                focused = pawns.FirstOrDefault();
            }
            selected.RemoveWhere(p => !pawns.Contains(p));
        }

        // a change to `pawn` applies to every selected pawn, if it is one of them
        private IEnumerable<Pawn> ActedOn(Pawn pawn) {
            return selected.Contains(pawn) ? pawns.Where(selected.Contains) : new[] { pawn };
        }

        private void Select(Pawn pawn) {
            if (Event.current.control) {
                if (!selected.Remove(pawn)) {
                    selected.Add(pawn);
                }
            } else if (Event.current.shift && focused != null) {
                var from = pawns.IndexOf(focused);
                var to = pawns.IndexOf(pawn);
                for (int i = Mathf.Min(from, to); i <= Mathf.Max(from, to); i++) {
                    selected.Add(pawns[i]);
                }
            } else {
                selected.Clear();
                selected.Add(pawn);
                if (Event.current.clickCount == 2) {
                    CameraJumper.TryJumpAndSelect(pawn);
                }
            }

            focused = pawn;
        }

        // the states the pawn's tags are shown as if they were active
        private IReadOnlySet<int> ShownStatesFor(Pawn pawn) => previewStates ?? pawn?.GetActiveStates();

        // worked out again once the pawn's tags, or the state they're shown in, change
        private RowInfo InfoFor(Pawn pawn) {
            var loadout = pawn.GetComp<LoadoutComponent>().Loadout;
            var state = ShownStatesFor(pawn);
            var signature = loadout.elements.Aggregate(state.Aggregate(17, (hash, id) => hash * 31 + id),
                (hash, e) => (hash * 31 + e.Tag.GetHashCode()) * 31 + (e.State?.GetHashCode() ?? 0) + (int)e.ActiveCondition);

            if (infos.TryGetValue(pawn, out var info) && info.signature == signature) return info;

            info = new RowInfo { signature = signature };
            infos[pawn] = info;

            var prosthetics = loadout.HypotheticalProsthetics(state, pawn.RaceProps.body);
            foreach (var element in loadout.elements.Where(e => e.Active(state))) {
                var reasons = new List<string>();
                foreach (var item in element.Tag.requiredItems.Where(prosthetics.Conflicting)) {
                    var blocker = prosthetics.Conflicts[item];
                    reasons.Add(blocker == null ? Strings.ProstheticNoRoom : Strings.ProstheticConflict(blocker.name));
                }

                var disallowed = element.Tag.requiredItems.Where(item => item.IsApparel).SelectMany(item => item.Defs)
                    .FirstOrDefault(def => ApparelAuthority.PolicyVetoes(pawn, def));
                if (disallowed != null) {
                    reasons.Add(Strings.OutfitDisallowsKit(pawn, pawn.outfits.CurrentApparelPolicy, disallowed, element.Tag));
                }

                if (reasons.Any()) {
                    info.warnings[element] = string.Join("\n", reasons);
                }
            }

            return info;
        }

        private void StepFocus(int by) {
            if (pawns.Count == 0) return;

            var idx = pawns.IndexOf(focused);
            focused = pawns[GenMath.PositiveMod(idx + by, pawns.Count)];
            selected.Clear();
            selected.Add(focused);
        }

        public override void DoWindowContents(Rect inRect) {
            // not while dragging, as rows moving around under the mouse would be confusing
            if (!Dragging && Time.frameCount - pawnsFoundFrame > REFRESH_INTERVAL) {
                FindPawns();
            }

            Text.Font = GameFont.Small;
            mousePosition = Event.current.mousePosition;
            UpdateDrag();

            // [ Stats ] [ < ] [ Toolbar, table ]
            if (showStats) {
                var stats = inRect.PopLeftPartPixels(Panel_PawnStats.WIDTH);
                Widgets.DrawBoxSolidWithOutline(stats, LoadoutStyle.Panel, LoadoutStyle.Edge);
                stats = stats.ContractedBy(5);
                if (focused?.MapHeld != null && stats.height >= 500) {
                    var climate = stats.PopBottomPartPixels(34).ContractedBy(1);
                    var outdoor = TemperatureSettingsPanel.Format(focused.MapHeld.mapTemperature.OutdoorTemp);
                    LoadoutStyle.Label(climate.PopRightPartPixels(84), outdoor, LoadoutStyle.Detail, TextAnchor.MiddleRight);
                    var active = focused.GetActiveStates();
                    var automatic = LoadoutManager.States.FirstOrDefault(s => !s.IsManual && active.Contains(s.id));
                    if (automatic != null) {
                        LoadoutStyle.Badge(climate, automatic);
                        TooltipHandler.TipRegion(climate, "LL_Clear".TranslateSimple() + " " + LoadoutStyle.Threshold(automatic.id, false));
                    }
                }
                statsPanel.Draw(stats);
                inRect.PopLeftPartPixels(GenUI.GapTiny);
            }
            DrawCollapseStrip(inRect.PopLeftPartPixels(COLLAPSE_WIDTH));
            inRect.PopLeftPartPixels(GenUI.GapTiny);

            LoadoutStyle.Heading(ref inRect, "LL_Overview".Translate(pawns.Count), true);
            DrawToolbar(inRect.PopTopPartPixels(UIC.SPACED_HEIGHT));
            inRect.AdjVertBy(GenUI.GapTiny);

            DrawTable(inRect);

            if (Dragging) {
                DrawDragged();
            }
            FinishDrag();
        }

        private void DrawCollapseStrip(Rect rect) {
            if (Mouse.IsOver(rect)) {
                Widgets.DrawHighlight(rect);
            } else {
                Widgets.DrawLightHighlight(rect);
            }

            var iconRect = rect.MiddlePartPixels(COLLAPSE_WIDTH);
            Widgets.DrawTextureFitted(iconRect, showStats ? Textures.PreviousTex : Textures.NextTex, 1f);

            TooltipHandler.TipRegion(rect, showStats ? Strings.OverviewHideStats : Strings.OverviewShowStats);
            if (Widgets.ButtonInvisible(rect)) {
                showStats = !showStats;
            }
        }

        private void DrawToolbar(Rect rect) {
            var searchRect = rect.PopLeftPartPixels(200f).MiddlePartPixels(QuickSearchWidget.WidgetHeight);
            search.OnGUI(searchRect, FindPawns);
            search.noResultsMatched = search.filter.Active && pawns.Count == 0;
            TooltipHandler.TipRegion(searchRect, Strings.OverviewSearchDesc);
            rect.PopLeftPartPixels(GenUI.GapTiny);

            if (LoadoutStyle.Button(rect.PopLeftPartPixels(140f), Strings.OverviewScope(scope))) {
                var options = new[] { Scope.CurrentMap, Scope.AllMaps, Scope.Everywhere }
                    .Select(s => new FloatMenuOption(Strings.OverviewScope(s), () => {
                        scope = s;
                        FindPawns();
                    }))
                    .ToList();
                Find.WindowStack.Add(new FloatMenu(options));
            }

            // View as if [ State ] were active
            var stateLabel = previewStates == null ? Strings.OverviewOwnState : Strings.StatesLabel(previewStates, Strings.DefaultStateName);
            var after = rect.PopRightPartPixels(Strings.WereActive.GetWidthCached() + GenUI.GapTiny);
            var stateRect = rect.PopRightPartPixels(Mathf.Min(stateLabel.GetWidthCached() + UIC.SMALL_GAP * 2, Mathf.Max(60, rect.width - Strings.ViewAsIf.GetWidthCached() - GenUI.GapTiny)));
            var before = rect.PopRightPartPixels(Strings.ViewAsIf.GetWidthCached() + GenUI.GapTiny);

            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(before, Strings.ViewAsIf);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(after.RightPartPixels(after.width - GenUI.GapTiny), Strings.WereActive);
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;

            if (LoadoutStyle.Button(stateRect, stateLabel)) {
                var options = new List<FloatMenuOption> {
                    new FloatMenuOption(Strings.OverviewOwnState, () => previewStates = null),
                    new FloatMenuOption(Strings.DefaultStateName, () => previewStates = new HashSet<int>())
                };
                options.AddRange(LoadoutManager.States.Select(state =>
                    new FloatMenuOption(state.name, () => previewStates = new HashSet<int> { state.id })));
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

    }
}
