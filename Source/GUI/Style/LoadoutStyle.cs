using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    internal static class LoadoutStyle {
        internal static readonly Color Detail = new(.74f, .76f, .77f);
        internal static readonly Color Panel = new(.10f, .11f, .11f);
        internal static readonly Color Edge = new(.34f, .34f, .32f);
        internal static readonly Color Selected = new(.34f, .26f, .18f);
        internal static readonly Color Alert = new(1f, .65f, .36f);
        internal static readonly Color Gold = new(1f, .8f, .5f);
        internal static readonly Color Panic = new(1f, .44f, .38f);
        internal static readonly Color Installed = new(.74f, .86f, .54f);
        private static readonly Color Ice = new(.56f, .89f, 1f);
        private static string Auto => "LL_Auto".TranslateSimple();

        public static void Label(Rect rect, string text, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft) {
            if (rect.width < 5) return;
            var clipped = text.Truncate(rect.width);
            GUIUtility.WithModifiers(rect, clipped, color: color, anchor: anchor);
            if (clipped != text) TooltipHandler.TipRegion(rect, text);
        }

        public static void Heading(ref Rect rect, string title, bool large = false) {
            var row = rect.PopTopPartPixels(large ? 42 : 30);
            GUIUtility.WithModifiers(() => Label(row, large ? title : title.ToUpper(), large ? Color.white : Detail),
                font: large ? GameFont.Medium : GameFont.Tiny);
            Widgets.DrawBoxSolid(new Rect(row.x, row.yMax - 1, row.width, 1), Edge);
            rect.PopTopPartPixels(5);
        }

        public static void ButtonFace(Rect rect, bool gold) {
            Widgets.DrawBoxSolidWithOutline(rect, gold ? new Color(.46f, .33f, .19f) : new Color(.24f, .25f, .25f),
                gold ? new Color(.75f, .59f, .32f) : Edge);
            Widgets.DrawHighlightIfMouseover(rect);
        }

        public static bool Button(Rect rect, string text, bool gold = true) {
            ButtonFace(rect, gold);
            Label(rect.ContractedBy(3, 0), text, anchor: TextAnchor.MiddleCenter);
            return Widgets.ButtonInvisible(rect);
        }

        public static void Badge(Rect rect, LoadoutState state, string caption = null) {
            Widgets.DrawBoxSolidWithOutline(rect, new Color(.14f, .22f, .24f), new Color(.31f, .46f, .5f));
            var label = $"{caption ?? state.name} {Auto}";
            if (rect.width >= label.GetWidthCached() + 21 && state.id is TemperatureBand.ColdStateId or TemperatureBand.HotStateId) {
                var center = rect.PopLeftPartPixels(18).center;
                bool sun = state.id == TemperatureBand.HotStateId;
                var count = sun ? 8 : 6;
                if (sun) Widgets.DrawBoxSolid(new Rect(center.x - 2, center.y - 2, 4, 4), Ice);
                for (int i = 0; i < count; i++) {
                    var angle = Mathf.PI * 2 * i / count;
                    var ray = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    Widgets.DrawLine(center + ray * (sun ? 4 : 0), center + ray * 6, Ice, 1);
                }
            }
            GUIUtility.WithModifiers(() => Label(rect, rect.width >= 63 ? label : Auto, Ice, TextAnchor.MiddleCenter),
                font: rect.width < label.GetWidthCached() + 4 ? GameFont.Tiny : GameFont.Small);
        }

        public static void States(Rect rect, IReadOnlySet<int> ids, string empty, string hint = null) {
            var states = LoadoutManager.States.Where(s => ids.Contains(s.id)).ToList();
            var roles = states.Where(s => s.IsManual).Select(s => s.name);
            var automatic = states.Where(s => !s.IsManual).ToList();
            var full = StateSelection.Label(roles, automatic.Select(s => s.name), empty, Auto);
            TooltipHandler.TipRegion(rect, hint == null ? full : full + "\n" + hint);
            var manual = string.Join(" + ", roles);
            if (automatic.Count == 0) {
                Label(rect, full);
                return;
            }

            var space = Mathf.Min(rect.width, automatic.Sum(s => (s.name + " " + Auto).GetWidthCached() + 24));
            if (manual.Length > 0 && rect.width > 48) {
                var prefix = rect.PopLeftPartPixels(Mathf.Max(rect.width - space, Mathf.Min(44, rect.width - 42)));
                Label(prefix.PopRightPartPixels(15), "+");
                Label(prefix, manual);
            }
            var width = Mathf.Min(132, rect.width / automatic.Count);
            foreach (var state in automatic) Badge(rect.PopLeftPartPixels(width).ContractedBy(1), state);
        }

        public static string Threshold(int id, bool enter) {
            var t = ModBase.settings.Thresholds;
            return id switch {
                TemperatureBand.ColdStateId => enter ? $"≤ {TemperatureSettingsPanel.Format(t.ColdEnter)}" : $"≥ {TemperatureSettingsPanel.Format(t.ColdExit)}",
                TemperatureBand.HotStateId => enter ? $"≥ {TemperatureSettingsPanel.Format(t.HotEnter)}" : $"≤ {TemperatureSettingsPanel.Format(t.HotExit)}",
                _ => "—"
            };
        }

        public static void TagChip(Rect rect, Tag tag, string label, float alpha, float reserve = 0) {
            var strip = Panel_ShowCoverage.GetColorForTag(tag);
            strip.a = alpha;
            var edge = Edge;
            edge.a = alpha;
            Widgets.DrawBoxSolidWithOutline(rect, new Color(.18f, .19f, .19f, alpha), edge);
            Widgets.DrawBoxSolid(rect.PopLeftPartPixels(5), strip);
            rect.width -= reserve;
            Label(rect.ContractedBy(5, 0), label, new Color(1, 1, 1, alpha));
        }

        public static void Chip(Rect rect, Tag tag, int index) {
            Widgets.DrawBoxSolidWithOutline(rect, new Color(.18f, .19f, .19f), Edge);
            Widgets.DrawBoxSolid(rect.PopLeftPartPixels(5), Panel_ShowCoverage.GetColorForTagAtIndex(index));
            Label(rect.ContractedBy(5, 0), $"{tag.name}  #{index + 1}");
        }

        public static void Conflict(Rect rect, string text) {
            Widgets.DrawBoxSolidWithOutline(rect, new Color(.28f, .2f, .15f), new Color(.58f, .39f, .24f));
            Label(rect.ContractedBy(6, 0), "▲  " + text, Alert);
        }
    }
}
