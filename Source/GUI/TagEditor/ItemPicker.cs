using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public partial class Dialog_TagEditor {

        private enum State { Apparel, Melee, Ranged, Medicinal, Items, Textiles, Prosthetics }
        private enum ShowOnly { All, Researched, InColony }

        private State curState;
        private Vector2 curScroll;
        private string defFilter = "";
        private string lastDefFilter;
        private List<ThingDef> lastDefList;
        private List<ThingDef> textiles;
        private ShowOnly showOnly;
        private HashSet<ThingDef> colonyDefs;
        private float colonyDefsTime;
        private bool ascending;
        private StatDef selectedStat;
        private string selectedEffect;
        private readonly Dictionary<ThingDef, float?> statCache = new();

        private void SelectCategory(State state) {
            curState = state;
            lastDefFilter = null;
            curScroll = Vector2.zero;
            selectedStat = null;
            selectedEffect = null;
            statCache.Clear();
            GUI.FocusControl("Def List Filter");
        }

        private void DrawItemColumns(Rect r) {
            var tabs = r.PopTopPartPixels(60);
            var width = tabs.width / 7;
            string category = "";
            void Tab(State state, Texture2D icon, string label) {
                var tab = tabs.PopLeftPartPixels(width).ContractedBy(1);
                if (LoadoutStyle.Button(tab, "", state == curState)) SelectCategory(state);
                if (state == curState) category = label;
                TooltipHandler.TipRegion(tab, state == State.Prosthetics ? Strings.Prosthetics : label);
                var caption = tab.PopBottomPartPixels(21);
                GUIUtility.WithModifiers(() => LoadoutStyle.Label(caption, label, anchor: TextAnchor.MiddleCenter), GameFont.Tiny);
                GUI.DrawTexture(tab.ContractedBy(4), icon, ScaleMode.ScaleToFit);
            }

            Tab(State.Apparel, Textures.ApparelTex, "LL_Apparel".TranslateSimple());
            Tab(State.Melee, Textures.MeleeTex, "LL_Melee".TranslateSimple());
            Tab(State.Ranged, Textures.RangedTex, "LL_Ranged".TranslateSimple());
            Tab(State.Medicinal, Textures.MedicalTex, "LL_Medicine".TranslateSimple());
            Tab(State.Items, Textures.MiscItemsTex, "LL_Items".TranslateSimple());
            Tab(State.Textiles, ThingDefOf.Cloth.uiIcon, "LL_Textiles".TranslateSimple());
            Tab(State.Prosthetics, Textures.ProstheticsTex, "LL_Prosthetics".TranslateSimple());

            if (addingAlternativesTo != null) {
                var banner = r.PopTopPartPixels(36);
                Widgets.DrawBoxSolid(banner, LoadoutStyle.Selected);
                if (LoadoutStyle.Button(banner.PopRightPartPixels(66).ContractedBy(2), Strings.Done)) {
                    addingAlternativesTo = null;
                    return;
                }
                LoadoutStyle.Label(banner.ContractedBy(5, 0),
                    Strings.AddingAlternativesTo(addingAlternativesTo.RepresentativeDef.LabelCap));
            }

            var source = curState switch {
                State.Apparel => Utility.apparelDefs,
                State.Melee => Utility.meleeWeapons,
                State.Ranged => Utility.rangedWeapons,
                State.Medicinal => Utility.medicinalDefs,
                State.Prosthetics => Utility.prostheticDefs,
                State.Textiles => textiles ??= Utility.items.Where(d => d.stuffProps?.categories?.Any(c =>
                    c == StuffCategoryDefOf.Fabric || c == StuffCategoryDefOf.Leathery) == true).ToList(),
                _ => Utility.items
            };
            var toolbar = r.PopTopPartPixels(36).ContractedBy(1, 2);
            var filterLabel = showOnly switch {
                ShowOnly.Researched => "LL_Researched".TranslateSimple(),
                ShowOnly.InColony => "LL_Stored".TranslateSimple(),
                _ => "LL_All".TranslateSimple()
            };
            var filter = toolbar.PopRightPartPixels(Mathf.Min(toolbar.width * .36f, filterLabel.GetWidthCached() + 32));
            bool compact = filter.width < filterLabel.GetWidthCached() + 20;
            var clicked = LoadoutStyle.Button(filter, compact ? "" : filterLabel + " ▾", showOnly != ShowOnly.All);
            if (compact) Widgets.DrawTextureFitted(filter.ContractedBy(4), Textures.FilterByResearchedTex, 1);
            if (clicked) {
                FloatMenuOption Option(string label, ShowOnly mode) => new(label, () => {
                    showOnly = mode;
                    curScroll = Vector2.zero;
                });
                var options = new List<FloatMenuOption> {
                    Option(Strings.ShowAllThings, ShowOnly.All), Option(Strings.ShowResearchedThings, ShowOnly.Researched)
                };
                if (Current.Game != null) options.Add(Option(Strings.ShowThingsInColony, ShowOnly.InColony));
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(filter, filterLabel + "\n" + Strings.ShowOnlyDesc);
            var sortLabel = selectedStat?.LabelCap.ToString() ?? selectedEffect ?? Strings.OverviewName;
            var sort = toolbar.PopRightPartPixels(Mathf.Min(toolbar.width * .45f, sortLabel.GetWidthCached() + 34)).ContractedBy(2, 0);
            var before = defFilter;
            GUIUtility.InputField(toolbar, "Def List Filter", ref defFilter);
            if (before != defFilter) curScroll = Vector2.zero;
            if (defFilter.Length == 0) LoadoutStyle.Label(toolbar.ContractedBy(9, 0), "LL_Search".TranslateSimple(), LoadoutStyle.Detail);
            TooltipHandler.TipRegion(toolbar, Strings.SearchBarDesc);

            var used = curTag.requiredItems.SelectMany(item => item.Defs).ToHashSet();
            var defs = Available(source, used);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1 && Mouse.IsOver(sort)) {
                Event.current.Use();
                SortMenu(source, defs);
                curScroll = Vector2.zero;
            }
            if (LoadoutStyle.Button(sort, sortLabel + (ascending ? " ↑" : " ↓"), false)) {
                ascending = !ascending;
                curScroll = Vector2.zero;
            }
            TooltipHandler.TipRegion(sort, Strings.SortThingsByDesc);
            if ((addingAlternativesTo != null || expanded) && r.height > 115) {
                if (addingAlternativesTo != null)
                    category = (addingAlternativesTo.IsApparel ? "LL_ApparelOnly" : "LL_NonApparel").TranslateSimple();
                LoadoutStyle.Heading(ref r, category + "   /   " + "LL_Results".Translate(defs.Count));
            }
            var preset = curState == State.Medicinal ? ItemPreset.Medicine : curState == State.Items ? ItemPreset.Meals : null;
            if (preset != null && addingAlternativesTo == null && preset.Defs.Any() && !preset.Defs.Any(used.Contains))
                DrawPinnedPreset(r.PopTopPartPixels(27), preset);

            var byStat = selectedStat != null || selectedEffect != null;
            var sorted = EditorSelection.Sorted(defs, d => d.LabelCap.RawText,
                byStat ? d => statCache[d] : null, ascending).ToList();
            DrawResults(r, sorted, byStat);
        }

        private List<ThingDef> Available(List<ThingDef> source, HashSet<ThingDef> used) {
            IEnumerable<ThingDef> defs = source;
            if (!string.IsNullOrWhiteSpace(defFilter)) {
                if (lastDefFilter != defFilter) {
                    bool Match(string text) => EditorSelection.Matches(text, defFilter);
                    bool Stat(StatModifier mod) => Match(mod.stat.LabelCap.ToString());
                    lastDefList = source.Where(d => Match(d.LabelCap.ToString()) || Match(d.modContentPack?.Name)
                        || ((d.IsApparel || d.IsWeapon) && (d.statBases?.Any(Stat) == true || d.equippedStatOffsets?.Any(Stat) == true))
                        || (d.IsApparel && d.apparel.layers.Any(l => Match(l.LabelCap.ToString())))
                        || ProstheticUtility.EffectsOf(d).Keys.Any(Match)).ToList();
                    lastDefFilter = defFilter;
                }
                defs = lastDefList;
            }

            // Slot availability changes while the query stays the same.
            var other = curTag.requiredItems.Where(item => item != addingAlternativesTo && item.IsApparel);
            var slots = ApparelSlotMaker.Create(BodyDefOf.Human, other.SelectMany(item => item.Defs).ToList());
            var prosthetics = new ProstheticSlots(BodyDefOf.Human, curTag.ItemsWithTagMatching(item => item.IsProsthetic));
            defs = defs.Where(d => !used.Contains(d)
                && (!d.IsApparel || !slots.Intersects(ApparelSlotMaker.Create(BodyDefOf.Human, d)))
                && (!ProstheticUtility.IsProsthetic(d) || prosthetics.Fits(d)));
            if (addingAlternativesTo != null)
                defs = defs.Where(d => d.IsApparel == addingAlternativesTo.IsApparel && !ProstheticUtility.IsProsthetic(d));
            if (showOnly == ShowOnly.Researched) {
                var available = DefDatabase<RecipeDef>.AllDefs.Where(recipe => recipe.AvailableNow)
                    .SelectMany(recipe => recipe.products).Select(product => product.thingDef).ToHashSet();
                defs = defs.Where(d => d.IsBuildingArtificial ? d.IsResearchFinished : available.Contains(d));
            } else if (showOnly == ShowOnly.InColony) defs = defs.Where(ColonyDefs().Contains);
            return defs.ToList();
        }

        private void SortMenu(List<ThingDef> source, List<ThingDef> defs) {
            var stats = defs.SelectMany(d => (d.statBases ?? new List<StatModifier>())
                .Concat(d.equippedStatOffsets ?? new List<StatModifier>())).Select(m => m.stat).ToHashSet();
            if (curState is State.Melee or State.Ranged) {
                stats.UnionWith(Dialog_ItemSpecifier.baseWeaponStats);
                stats.UnionWith(curState == State.Melee ? Dialog_ItemSpecifier.meleeWeaponStats : Dialog_ItemSpecifier.rangedWeaponStats);
            }
            var options = new List<FloatMenuOption>();
            foreach (var stat in stats) {
                options.Add(new FloatMenuOption(stat.LabelCap, () => {
                    selectedStat = stat;
                    selectedEffect = null;
                    foreach (var def in source) {
                        var stuff = GenStuff.AllowedStuffsFor(def).FirstOrDefault();
                        var entries = def.SpecialDisplayStats(StatRequest.For(def, stuff))
                            .Concat(StatsReportUtility.StatsToDraw(def, stuff).Where(e => e.ShouldDisplay()));
                        statCache[def] = entries.FirstOrDefault(e => e.stat == stat)?.value;
                    }
                }));
            }
            foreach (var effect in defs.SelectMany(d => ProstheticUtility.EffectsOf(d).Keys).Distinct()) {
                options.Add(new FloatMenuOption(effect, () => {
                    selectedStat = null;
                    selectedEffect = effect;
                    foreach (var def in source)
                        statCache[def] = ProstheticUtility.EffectsOf(def).TryGetValue(effect, out var value) ? value : null;
                }));
            }
            var name = new FloatMenuOption(Strings.OverviewName, () => SelectCategory(curState));
            Find.WindowStack.Add(new FloatMenu(options.OrderBy(o => o.Label).Prepend(name).ToList()));
        }

        private void DrawResults(Rect r, List<ThingDef> defs, bool byStat) {
            ThingDef hoveredDef = null;
            var conflictingApparelColour = LoadoutStyle.Alert;
            var values = byStat ? defs.Select(d => statCache[d]).Where(v => v.HasValue).Select(v => v.Value).ToList() : null;
            var min = values?.Count > 0 ? values.Min() : 0;
            var max = values?.Count > 0 ? values.Max() : 0;
            var height = defs.Count * UIC.DEFAULT_HEIGHT;
            var width = r.width - (r.height > height ? 0 : UIC.SCROLL_WIDTH);
            var viewRect = new Rect(r.x, r.y, width, height);
            Widgets.BeginScrollView(r, ref curScroll, viewRect);
            GUI.BeginGroup(viewRect);

            var rect = new Rect(0, 0, viewRect.width, UIC.DEFAULT_HEIGHT);

            var viewFrustum = r.AtZero();
            viewFrustum.y += curScroll.y;


            var rectCopy = rect;

            for (int i = 0; i < defs.Count; i++) {
                if (!rect.Overlaps(viewFrustum)) {
                    rect.y += UIC.DEFAULT_HEIGHT;
                    continue;
                }

                var rowRect = rect;
                rect.y += UIC.DEFAULT_HEIGHT;

                var def = defs[i];
                if (expanded || addingAlternativesTo != null) {
                    var add = rowRect.PopRightPartPixels(24);
                    LoadoutStyle.Label(add, "+", LoadoutStyle.Alert, TextAnchor.MiddleCenter);
                    if (Widgets.ButtonInvisible(add)) AddDefToTag(def);
                }
                var info = rowRect.PopRightPartPixels(24);
                var descRect = rowRect;
                if (byStat) {
                    var cell = rowRect.PopRightPartPixels(87);
                    var value = statCache[def];
                    var text = EditorSelection.StatText(value, v => selectedStat != null
                        ? selectedStat.Worker.ValueToString(v, true, selectedStat.toStringNumberSense)
                        : selectedEffect == "PartEfficiency".TranslateSimple() ? v.ToString("P0") : v.ToString("0.##"));
                    var color = value.HasValue && max > min ?
                        Color.Lerp(LoadoutStyle.Alert, Color.green, (value.Value - min) / (max - min)) : LoadoutStyle.Detail;
                    LoadoutStyle.Label(cell, text, color, TextAnchor.MiddleRight);
                }
                Widgets.DefIcon(rowRect.PopLeftPartPixels(29), def);
                LoadoutStyle.Label(rowRect, def.LabelCap);
                if (Mouse.IsOver(descRect) && (def.IsApparel || ProstheticUtility.IsProsthetic(def)))
                {
                    hoveredDef = def;
                    conflictingApparelColour.a = (Mathf.Sin((float)(DateTime.Now.TimeOfDay.TotalMilliseconds % 3000) / 3000 * Mathf.PI * 2) * 0.25f) + 0.75f;
                }

                TooltipHandler.TipRegion(descRect, () =>
                {
                    if (def.IsApparel)
                    {
                        return $"{def.DescriptionDetailed}\n\n" + Strings.ApparelOverlapFlavour(def.LabelCap);
                    }

                    if (ProstheticUtility.IsProsthetic(def))
                    {
                        return $"{def.DescriptionDetailed}\n\n" + Strings.InstalledOn(ProstheticUtility.TargetPartsLabel(BodyDefOf.Human, def))
                               + "\n\n" + Strings.ProstheticOverlapFlavour(def.LabelCap);
                    }

                    return def.DescriptionDetailed;
                }, def.GetHashCode());

                if (Widgets.ButtonInvisible(descRect)) {
                    AddDefToTag(def);
                }

                if (Widgets.ButtonImageFitted(info.ContractedBy(2f), TexButton.Info)) {
                    var stuff = def.MadeFromStuff ? GenStuff.AllowedStuffsFor(def).First() : null;
                    Find.WindowStack.Add(new Dialog_InfoCard(def, stuff));
                }

                if (i % 2 == 0)
                    Widgets.DrawLightHighlight(descRect);

                Widgets.DrawHighlightIfMouseover(descRect);
            }

            if (hoveredDef != null)
            {
                var coveringSlots = hoveredDef.IsApparel ? ApparelSlotMaker.Create(BodyDefOf.Human, hoveredDef) : null;

                // apparel covering the same layers, or prosthetics replacing the same body parts
                bool Conflicts(ThingDef otherDef) {
                    if (coveringSlots != null) return otherDef.IsApparel && coveringSlots.Intersects(ApparelSlotMaker.Create(BodyDefOf.Human, otherDef));
                    return ProstheticUtility.IsProsthetic(otherDef) && ProstheticSlots.Overlaps(BodyDefOf.Human, hoveredDef, otherDef);
                }

                void DrawHighlightIfConflicts(ThingDef otherDef, Rect rect)
                {
                    if (!Conflicts(otherDef))
                        return;

                    if (otherDef == hoveredDef)
                        return;

                    GUI.color = conflictingApparelColour;
                    GUI.DrawTexture(rect, TexUI.RectHighlight);
                    GUI.color = Color.white;
                }

                // Do a second pass where we draw a highlight over the "conflicting" apparel;
                foreach (var t in defs)
                {
                    if (!rectCopy.Overlaps(viewFrustum)) {
                        rectCopy.y += UIC.DEFAULT_HEIGHT;
                        continue;
                    }

                    DrawHighlightIfConflicts(t, rectCopy);
                    rectCopy.y += UIC.DEFAULT_HEIGHT;
                }
            }

            GUI.EndGroup();
            Widgets.EndScrollView();
        }

        // the defs of things in storage, or carried, worn or equipped by colonists, on any map. Looked up at most once a
        // second, as there may be thousands of things
        private HashSet<ThingDef> ColonyDefs() {
            if (colonyDefs != null && Time.realtimeSinceStartup - colonyDefsTime < 1f) return colonyDefs;

            colonyDefs = new HashSet<ThingDef>();
            colonyDefsTime = Time.realtimeSinceStartup;
            if (Current.Game == null) return colonyDefs;

            foreach (var map in Find.Maps) {
                foreach (var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).Where(t => t.IsInAnyStorage())) {
                    colonyDefs.Add(thing.def);
                }

                foreach (var pawn in map.mapPawns.FreeColonistsSpawned) {
                    colonyDefs.AddRange(pawn.inventory?.innerContainer.Select(t => t.def) ?? Enumerable.Empty<ThingDef>());
                    colonyDefs.AddRange(pawn.apparel?.WornApparel.Select(t => t.def) ?? Enumerable.Empty<ThingDef>());
                    colonyDefs.AddRange(pawn.equipment?.AllEquipmentListForReading.Select(t => t.def) ?? Enumerable.Empty<ThingDef>());
                }
            }

            return colonyDefs;
        }

        private void DrawPinnedPreset(Rect rowRect, ItemPreset preset) {
            var descRect = rowRect.LeftPart(0.85f);
            Widgets.DefIcon(descRect.LeftPart(.15f), preset.Defs.First());
            LoadoutStyle.Label(descRect.RightPart(.85f), preset.Label, LoadoutStyle.Alert);

            Widgets.DrawLightHighlight(rowRect);
            Widgets.DrawHighlightIfMouseover(rowRect);
            TooltipHandler.TipRegion(rowRect, () => Strings.ItemPresetDesc + "\n\n" + preset.MakeItem().RankedMembersDescription(), preset.GetHashCode());

            if (Widgets.ButtonInvisible(rowRect)) {
                curTag.requiredItems.Add(preset.MakeItem());
            }
        }

        private void AddDefToTag(ThingDef def) {
            if (addingAlternativesTo != null) {
                addingAlternativesTo.AddAlternative(def);
                return;
            }

            curTag.Add(def);
        }
    }
}
