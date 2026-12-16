using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public class Dialog_ItemSpecifier : Window {

        private static readonly List<StatDef> armorStats;
        internal static readonly List<StatDef> baseWeaponStats;
        internal static readonly List<StatDef> meleeWeaponStats;
        internal static readonly List<StatDef> rangedWeaponStats;
        private static readonly List<StatDef> generalItemStats;

        private ThingDef stuffPreview;
        private readonly Item item;
        private readonly Filter filter;
        private ItemMember member;

        private QualityCategory qualityPreview = QualityCategory.Normal;

        private string stuffScrollViewFilter = String.Empty;
        private Vector2 stuffScrollPosition = Vector2.zero;

        private Vector2 statScrollPosition = Vector2.zero;

        public override Vector2 InitialSize => item.Members.Any(m => m.Def.MadeFromStuff)
            ? new Vector2(910, 690) : new Vector2(590, 505);

        static Dialog_ItemSpecifier() {
            armorStats = new List<StatDef>() {
                StatDefOf.MaxHitPoints,
                StatDefOf.ArmorRating_Sharp,
                StatDefOf.ArmorRating_Blunt,
                StatDefOf.ArmorRating_Heat,
                StatDefOf.Insulation_Cold,
                StatDefOf.Insulation_Heat,
                StatDefOf.Mass,
            };

            baseWeaponStats = new List<StatDef>() {
                StatDefOf.MaxHitPoints,
                StatDefOf.MeleeWeapon_AverageDPS,
                InvStatDefOf.MeleeWeapon_AverageArmorPenetration,
                StatDefOf.Mass,
            };

            meleeWeaponStats = new List<StatDef>() {
                StatDefOf.MeleeWeapon_CooldownMultiplier,
            };

            rangedWeaponStats = new List<StatDef>() {
                StatDefOf.RangedWeapon_Cooldown,
            };

            generalItemStats = new List<StatDef>() {
                StatDefOf.MaxHitPoints,
                StatDefOf.MarketValue,
                StatDefOf.Mass,
            };
        }

        // `filter` (quality/hp) is shared by the item, stuff is set per `member`
        public Dialog_ItemSpecifier(Item item, ItemMember member) {
            this.item = item;
            this.filter = item.Filter;
            this.member = member;
            closeOnClickedOutside = true;
            doCloseX = true;
        }

        public override void DoWindowContents(Rect canvas) {
            if (Event.current.type == EventType.Layout) return;
            Text.Font = GameFont.Small;
            var heading = canvas;
            if (item.HasAlternatives) {
                var selector = heading.PopRightPartPixels(heading.width * .43f).TopPartPixels(36);
                selector.xMax -= 22;
                DrawMemberSelector(selector);
            }
            LoadoutStyle.Heading(ref heading, Strings.Customize + " " + member.Def.LabelCap, true);
            canvas.yMin = heading.y;
            if (member.Def.MadeFromStuff) {
                var materials = canvas.PopLeftPartPixels(canvas.width * .34f);
                canvas.PopLeftPartPixels(16);
                LoadoutStyle.Label(materials.PopTopPartPixels(30), Strings.MouseOverDetails, LoadoutStyle.Detail);
                var quality = materials.PopBottomPartPixels(35);
                DrawMaterials(materials);
                DrawPreviewQuality(quality);
            } else {
                LoadoutStyle.Label(canvas.PopTopPartPixels(30), Strings.MouseOverDetails, LoadoutStyle.Detail);
            }
            LoadoutStyle.Heading(ref canvas, Strings.Statistics);
            var controls = canvas.PopBottomPartPixels(136);
            DrawStats(canvas);
            DrawSliders(controls.LeftPartPixels(Mathf.Min(350, controls.width)).CenteredOnXIn(controls));
        }

        private void DrawMemberSelector(Rect rect) {
            if (LoadoutStyle.Button(rect, Strings.EditingAlternative(member.Def.LabelCap) + " ▾")) {
                var options = item.Members.Select(m => new FloatMenuOption(m.Def.LabelCap, () => {
                    member = m;
                    stuffPreview = null;
                    stuffScrollViewFilter = "";
                    stuffScrollPosition = statScrollPosition = Vector2.zero;
                })).ToList();
                Find.WindowStack.Add(new FloatMenu(options));
            }
            TooltipHandler.TipRegion(rect, Strings.EditingAlternativeDesc);
        }

        private void DrawSliders(Rect rect) {
            bool hp = member.Def.useHitPoints;
            bool quality = member.Def.HasComp(typeof(CompQuality));
            if (hp) {
                var range = filter.HpRange;
                Widgets.FloatRange(rect.PopTopPartPixels(38), GetHashCode() * 2, ref range, 0f, 1f,
                    Strings.HitPointsAmount, ToStringStyle.PercentZero);
                filter.SetHpRange(range);
            }
            if (quality) {
                var range = filter.QualityRange;
                Widgets.QualityRange(rect.PopTopPartPixels(38), GetHashCode() * 2 + 1, ref range);
                filter.SetQualityRange(range);
            }
            if (hp && quality && LoadoutStyle.Button(rect.PopTopPartPixels(34), Strings.SetDefault)) {
                ModBase.settings.defaultHitpoints = filter.HpRange;
                ModBase.settings.defaultQualityRange = filter.QualityRange;
                ModBase.settings.Write();
            }
        }

        private void DrawPreviewQuality(Rect rect) {
            LoadoutStyle.Label(rect.PopLeftPartPixels(rect.width * .46f), Strings.PreviewQuality, LoadoutStyle.Detail);
            if (LoadoutStyle.Button(rect.PopLeftPartPixels(30).ContractedBy(1, 3), "‹"))
                qualityPreview = qualityPreview.Previous();
            if (LoadoutStyle.Button(rect.PopRightPartPixels(30).ContractedBy(1, 3), "›"))
                qualityPreview = qualityPreview.Next();
            LoadoutStyle.Label(rect, qualityPreview.GetLabel(), anchor: TextAnchor.MiddleCenter);
        }

        private void DrawMaterials(Rect rect) {
            var search = rect.PopTopPartPixels(34).ContractedBy(0, 1);
            var previous = stuffScrollViewFilter;
            GUIUtility.InputField(search, Strings.StuffFilter, ref stuffScrollViewFilter);
            if (previous != stuffScrollViewFilter) {
                stuffScrollPosition = Vector2.zero;
                stuffPreview = null;
            }
            if (stuffScrollViewFilter.Length == 0)
                LoadoutStyle.Label(search.ContractedBy(8, 0), "LL_Search".TranslateSimple(), LoadoutStyle.Detail);

            var materials = GenStuff.AllowedStuffsFor(member.Def)
                .Where(d => EditorSelection.Matches(d.LabelCap.ToString(), stuffScrollViewFilter))
                .OrderBy(d => d.defName).ToList();
            if (materials.Count == 0) {
                LoadoutStyle.Label(rect, Strings.NoMaterial, LoadoutStyle.Detail, TextAnchor.MiddleCenter);
                return;
            }
            var current = member.RepresentativeStuff;
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, materials.Count * 30);
            Widgets.BeginScrollView(rect, ref stuffScrollPosition, view);
            foreach (var stuff in materials) {
                var row = view.PopTopPartPixels(30);
                if (row.yMax < stuffScrollPosition.y || row.y > stuffScrollPosition.y + rect.height) continue;
                if (Mouse.IsOver(row)) stuffPreview = stuff;
                if (stuff == (stuffPreview ?? current)) {
                    Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                    Widgets.DrawBoxSolid(row.LeftPartPixels(3), LoadoutStyle.Alert);
                } else if ((int)row.y % 60 == 0) Widgets.DrawLightHighlight(row);

                var wrapped = new SafeDef(stuff);
                var allowed = member.AllowedStuffs.Contains(wrapped);
                if (GUIUtility.DraggableCheckbox(row, row.RightPartPixels(30).ContractedBy(5), ref allowed)) {
                    if (allowed) member.AllowedStuffs.Add(wrapped);
                    else member.AllowedStuffs.Remove(wrapped);
                }
                Widgets.DefIcon(row.LeftPartPixels(30).ContractedBy(2), stuff);
                LoadoutStyle.Label(row.ContractedBy(30, 0), stuff.LabelCap, anchor: TextAnchor.MiddleCenter);
            }
            Widgets.EndScrollView();
        }

        private void DrawStats(Rect rect) {
            var def = member.Def;
            var stats = def.IsApparel ? armorStats :
                def.IsMeleeWeapon ? baseWeaponStats.Union(meleeWeaponStats).ToList() :
                def.IsRangedWeapon ? baseWeaponStats.Union(rangedWeaponStats).ToList() : generalItemStats;
            var current = member.RepresentativeStuff;
            bool compare = stuffPreview != null && stuffPreview != current;
            var view = new Rect(0, 0, rect.width - UIC.SCROLL_WIDTH, 31 * (stats.Count + 1));
            Widgets.BeginScrollView(rect, ref statScrollPosition, view);
            var header = view.PopTopPartPixels(31);
            float labelWidth = view.width * .37f;
            float columnWidth = (view.width - labelWidth) / 2;
            header.PopLeftPartPixels(labelWidth);
            DrawColumnHeader(header.PopLeftPartPixels(columnWidth), current);
            if (compare) DrawColumnHeader(header, stuffPreview);

            foreach (var stat in stats) {
                var row = view.PopTopPartPixels(31);
                Widgets.DrawHighlightIfMouseover(row);
                var name = row.PopLeftPartPixels(labelWidth);
                LoadoutStyle.Label(name, stat.LabelCap, LoadoutStyle.Detail, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(name, stat.description);
                var first = ReadStat(stat, current);
                var second = compare ? ReadStat(stat, stuffPreview) : default;
                DrawValue(row.PopLeftPartPixels(columnWidth), first, second);
                if (compare) DrawValue(row, second, first);
            }
            Widgets.EndScrollView();
        }

        private void DrawColumnHeader(Rect rect, ThingDef stuff) {
            if (Widgets.ButtonImage(rect.PopRightPartPixels(25).ContractedBy(2, 5), TexButton.Info))
                Find.WindowStack.Add(new Dialog_InfoCard(member.Def, stuff));
            LoadoutStyle.Label(rect, stuff?.LabelAsStuff.CapitalizeFirst() ?? "LL_Value".TranslateSimple(),
                anchor: TextAnchor.MiddleCenter);
        }

        private readonly Dictionary<(ThingDef, ThingDef, QualityCategory, StatDef), StatCell> statsByMaterial = new();

        private struct StatCell {
            public float? Value;
            public string Text;
            public string Tip;
        }

        private StatCell ReadStat(StatDef stat, ThingDef stuff) {
            var key = (member.Def, stuff, qualityPreview, stat);
            if (statsByMaterial.TryGetValue(key, out var cell)) return cell;
            var request = StatRequest.For(member.Def, stuff, qualityPreview);
            if (stat.Worker.ShouldShowFor(request) || stat == StatDefOf.MaxHitPoints ||
                stat == StatDefOf.MeleeWeapon_CooldownMultiplier) {
                cell.Value = stat.Worker.GetValue(request);
                cell.Tip = stat.Worker.GetExplanationFull(request, stat.toStringNumberSense, cell.Value.Value);
            }
            cell.Text = EditorSelection.StatText(cell.Value, v => stat.Worker.ValueToString(v, true, stat.toStringNumberSense));
            return statsByMaterial[key] = cell;
        }

        private static void DrawValue(Rect rect, StatCell cell, StatCell other) {
            var best = cell.Value >= other.Value;
            LoadoutStyle.Label(rect, cell.Text, best ? Color.green : Color.white, TextAnchor.MiddleCenter);
            if (cell.Tip != null) TooltipHandler.TipRegion(rect, cell.Tip);
        }
    }
}
