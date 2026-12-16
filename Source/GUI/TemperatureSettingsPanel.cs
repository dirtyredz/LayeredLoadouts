using UnityEngine;
using Verse;

namespace LayeredLoadouts {
    internal sealed class TemperatureSettingsPanel {
        private static bool Fahrenheit => Prefs.TemperatureMode == TemperatureDisplayMode.Fahrenheit;
        private static string Unit => Fahrenheit ? "°F" : "°C";
        private readonly LoadoutState cold = new("Cold", TemperatureBand.ColdStateId, StateKind.Automatic);
        private readonly LoadoutState hot = new("Hot", TemperatureBand.HotStateId, StateKind.Automatic);
        private bool? editingFahrenheit;
        private string coldOn, coldOff, hotOn, hotOff;

        public static string Format(float celsius) => $"{TemperatureThresholds.Display(celsius, Fahrenheit):0.##} {Unit}";

        private void Begin(TemperatureThresholds t) {
            editingFahrenheit = Fahrenheit;
            coldOn = TemperatureThresholds.Input(t.ColdEnter, Fahrenheit);
            coldOff = TemperatureThresholds.Input(t.ColdExit, Fahrenheit);
            hotOn = TemperatureThresholds.Input(t.HotEnter, Fahrenheit);
            hotOff = TemperatureThresholds.Input(t.HotExit, Fahrenheit);
        }

        public void Draw(Rect rect, Settings settings) {
            if (editingFahrenheit != Fahrenheit) Begin(settings.Thresholds);
            LoadoutStyle.Heading(ref rect, "LL_Temperature".TranslateSimple() + "  " + Unit);
            var col = rect.width / 3;
            var header = rect.PopTopPartPixels(24);
            foreach (var key in new[] { "LL_State", "LL_Activate", "LL_Clear" })
                LoadoutStyle.Label(header.PopLeftPartPixels(col), key.TranslateSimple(), LoadoutStyle.Detail);

            var t = settings.Thresholds;
            Row(rect.PopTopPartPixels(34), cold, "≤", "≥", ref coldOn, ref coldOff);
            Row(rect.PopTopPartPixels(34), hot, "≥", "≤", ref hotOn, ref hotOff);
            var coldEnter = TemperatureThresholds.Parse(coldOn, t.ColdEnter, Fahrenheit);
            var coldExit = TemperatureThresholds.Parse(coldOff, t.ColdExit, Fahrenheit);
            var hotExit = TemperatureThresholds.Parse(hotOff, t.HotExit, Fahrenheit);
            var hotEnter = TemperatureThresholds.Parse(hotOn, t.HotEnter, Fahrenheit);
            bool valid = TemperatureThresholds.Valid(coldEnter, coldExit, hotExit, hotEnter);
            if (valid) settings.Thresholds = new TemperatureThresholds(coldEnter, coldExit, hotExit, hotEnter);

            GUIUtility.WithModifiers(() => Widgets.Label(rect.TopPartPixels(44),
                (valid ? "LL_Deadband" : "LL_Order").TranslateSimple()),
                color: valid ? LoadoutStyle.Detail : LoadoutStyle.Alert, font: GameFont.Tiny);
            rect.PopTopPartPixels(44);
            if (LoadoutStyle.Button(rect.PopTopPartPixels(28), "LL_ResetTemperature".TranslateSimple(), false)) {
                settings.Thresholds = TemperatureThresholds.Default;
                Begin(settings.Thresholds);
                GUI.FocusControl(null);
            }
        }

        private static void Row(Rect row, LoadoutState state, string enter, string exit, ref string on, ref string off) {
            var col = row.width / 3;
            Widgets.DrawLightHighlight(row);
            LoadoutStyle.Badge(row.PopLeftPartPixels(col).ContractedBy(3), state);
            on = Field(row.PopLeftPartPixels(col), enter, on);
            off = Field(row, exit, off);
        }

        private static string Field(Rect rect, string op, string text) {
            LoadoutStyle.Label(rect.PopLeftPartPixels(22), op, anchor: TextAnchor.MiddleCenter);
            return Widgets.TextField(rect.ContractedBy(3), text);
        }
    }
}
