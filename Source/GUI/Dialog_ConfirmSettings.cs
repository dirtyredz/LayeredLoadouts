using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace LayeredLoadouts
{
    public struct Warning
    {
        public enum Severity : int { Note = 0, Warn = 1 };

        public string message;
        public string tooltip;
        public Severity severity;
    }

    public class Dialog_ConfirmSettings : Window
    {
        Action onAccept;
        string operationStr;
        List<Warning> warningStrs;
        Vector2 scrollPos;
        float height = 0;

        public Dialog_ConfirmSettings(Action ifAccepted, string operationString, List<Warning> warnings) {
            onAccept = ifAccepted;
            operationStr = operationString;
            warningStrs = warnings;
            warningStrs.SortByDescending(w => (int)w.severity);
            height = warningStrs.Sum(w => RowHeight(w, 500 - 2 * Margin - UIC.SCROLL_WIDTH));
        }

        private static float RowHeight(Warning warning, float width) =>
            Text.CalcHeight(warning.message, width - 28) + 14;

        public override Vector2 InitialSize => new Vector2(500, Mathf.Clamp(height + 200, 240, 560));

        public override void DoWindowContents(Rect rect) {
            LoadoutStyle.Heading(ref rect, "LL_Review".TranslateSimple(), true);
            var buttons = rect.PopBottomPartPixels(34);
            var width = rect.width - UIC.SCROLL_WIDTH;
            var titleHeight = Text.CalcHeight(operationStr, width) + 12;
            var view = new Rect(0, 0, width, titleHeight + warningStrs.Sum(w => RowHeight(w, width)));
            Widgets.BeginScrollView(rect, ref scrollPos, view);
            Widgets.Label(view.PopTopPartPixels(titleHeight), operationStr);
            foreach (var warning in warningStrs) {
                var row = view.PopTopPartPixels(RowHeight(warning, width)).ContractedBy(0, 2);
                var warn = warning.severity == Warning.Severity.Warn;
                Widgets.DrawBoxSolid(row, warn ? LoadoutStyle.Selected : LoadoutStyle.Panel);
                TooltipHandler.TipRegion(row, warning.tooltip);
                var marker = row.PopLeftPartPixels(22);
                if (warn) LoadoutStyle.Label(marker, "▲", LoadoutStyle.Alert, TextAnchor.MiddleCenter);
                GUIUtility.WithModifiers(row.ContractedBy(3, 5), warning.message,
                    color: warn ? Color.white : LoadoutStyle.Detail);
            }
            Widgets.EndScrollView();

            if (LoadoutStyle.Button(buttons.LeftPartPixels(120), "LL_Deny".TranslateSimple(), false)) Close();
            if (LoadoutStyle.Button(buttons.RightPartPixels(120), "LL_Confirm".TranslateSimple())) {
                onAccept();
                Close();
            }
        }
    }
}
