using System;
using System.Collections.Generic;
using System.Globalization;

namespace LayeredLoadouts {

    // The outdoor temperature band a map is committed to. Cold and Hot exclude each other.
    public enum OutdoorBand : byte {
        Mild = 0,
        Cold = 1,
        Hot = 2
    }

    // Entry and exit temperatures (Celsius) of the Cold and Hot bands. Each band is entered at one temperature and
    // left at a milder one, so readings between the two (the deadband) keep whatever band is committed.
    public readonly struct TemperatureThresholds {

        public static readonly TemperatureThresholds Default = new TemperatureThresholds(5f, 12f, 24f, 30f);

        public readonly float ColdEnter;
        public readonly float ColdExit;
        public readonly float HotExit;
        public readonly float HotEnter;

        public static double Display(float celsius, bool fahrenheit) =>
            fahrenheit ? celsius * 1.8d + 32d : celsius;

        public static float Celsius(double value, bool fahrenheit) =>
            (float)(fahrenheit ? (value - 32d) / 1.8d : value);

        public static string Input(float celsius, bool fahrenheit) =>
            Display(celsius, fahrenheit).ToString("0.#######", CultureInfo.InvariantCulture);

        public static float Parse(string text, float current, bool fahrenheit) {
            // An untouched field may show fewer digits than the stored Celsius value.
            if (text == Input(current, fahrenheit)) return current;
            return double.TryParse(text.Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var value) ? Celsius(value, fahrenheit) : float.NaN;
        }

        public static bool Valid(float coldEnter, float coldExit, float hotExit, float hotEnter) =>
            float.IsFinite(coldEnter) && float.IsFinite(coldExit) && float.IsFinite(hotExit) && float.IsFinite(hotEnter)
            && coldEnter < coldExit && coldExit < hotExit && hotExit < hotEnter;

        // requires ColdEnter < ColdExit < HotExit < HotEnter, all finite
        public TemperatureThresholds(float coldEnter, float coldExit, float hotExit, float hotEnter) {
            if (!Valid(coldEnter, coldExit, hotExit, hotEnter)) {
                throw new ArgumentException(
                    $"Temperature thresholds must be finite and ordered cold enter < cold exit < hot exit < hot enter, got {coldEnter} / {coldExit} / {hotExit} / {hotEnter}");
            }

            ColdEnter = coldEnter;
            ColdExit = coldExit;
            HotExit = hotExit;
            HotEnter = hotEnter;
        }
    }

    // Pure band transitions and the automatic state ids each band stands for. Game-free so it can be tested alone.
    public static class TemperatureBand {

        // the driver-owned Cold and Hot states, reserved far above the ids states are numbered with
        public const int ColdStateId = 1_000_001;
        public const int HotStateId = 1_000_002;

        private static readonly int[] None = Array.Empty<int>();
        private static readonly int[] ColdIds = { ColdStateId };
        private static readonly int[] HotIds = { HotStateId };

        // the band after reading `celsius`, given the committed one. A reading which isn't a number changes nothing
        public static OutdoorBand Next(OutdoorBand committed, float celsius, TemperatureThresholds limits) {
            if (float.IsNaN(celsius)) return committed;

            if (celsius <= limits.ColdEnter) return OutdoorBand.Cold;
            if (celsius >= limits.HotEnter) return OutdoorBand.Hot;
            if (committed == OutdoorBand.Cold && celsius < limits.ColdExit) return OutdoorBand.Cold;
            if (committed == OutdoorBand.Hot && celsius > limits.HotExit) return OutdoorBand.Hot;
            return OutdoorBand.Mild;
        }

        public static IReadOnlyList<int> StateIds(OutdoorBand band) => band switch {
            OutdoorBand.Cold => ColdIds,
            OutdoorBand.Hot => HotIds,
            _ => None
        };
    }

}
