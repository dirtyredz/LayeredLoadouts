using Xunit;

namespace LayeredLoadouts.Tests {
    public class TemperatureSettingsTests {
        [Theory]
        [InlineData(-40, -40)]
        [InlineData(0, 32)]
        [InlineData(5, 41)]
        [InlineData(12, 53.6)]
        [InlineData(24, 75.2)]
        [InlineData(30, 86)]
        public void DisplayAndInputRoundTrip(float c, double f) {
            Assert.Equal(f, TemperatureThresholds.Display(c, true), 6);
            Assert.Equal(c, TemperatureThresholds.Celsius(f, true));
            Assert.Equal(c, TemperatureThresholds.Display(c, false));
            Assert.Equal(c, TemperatureThresholds.Celsius(c, false));
        }

        [Theory]
        [InlineData(5, 5, 24, 30)]
        [InlineData(5, 25, 24, 30)]
        [InlineData(5, 12, 30, 30)]
        [InlineData(float.NegativeInfinity, 12, 24, 30)]
        [InlineData(5, float.NaN, 24, 30)]
        [InlineData(5, 12, 24, float.PositiveInfinity)]
        public void RejectInvalidEdits(float a, float b, float c, float d) =>
            Assert.False(TemperatureThresholds.Valid(a, b, c, d));

        [Theory]
        [InlineData("53.6", true, 12)]
        [InlineData("53,6", true, 12)]
        [InlineData("-12.5", false, -12.5f)]
        public void AcceptSignedDecimalInput(string text, bool fahrenheit, float expected) =>
            Assert.Equal(expected, TemperatureThresholds.Parse(text, 5, fahrenheit));

        [Theory]
        [InlineData("")]
        [InlineData("-")]
        [InlineData("1,2.3")]
        [InlineData("NaN")]
        public void IncompleteOrMalformedInputCannotBeCommitted(string text) =>
            Assert.False(float.IsFinite(TemperatureThresholds.Parse(text, 5, true)));

        [Fact]
        public void EditingAnotherFieldPreservesStoredPrecision() {
            const float value = .0123456789f;
            var display = TemperatureThresholds.Input(value, true);
            Assert.Equal(value, TemperatureThresholds.Parse(display, value, true));
        }

        [Fact]
        public void NextSampleUsesEditedLimitsAndResetRestoresDefaults() {
            var edited = new TemperatureThresholds(8, 14, 21, 27);
            Assert.Equal(OutdoorBand.Cold, TemperatureBand.Next(OutdoorBand.Mild, 8, edited));
            Assert.Equal(OutdoorBand.Hot, TemperatureBand.Next(OutdoorBand.Cold, 27, edited));
            Assert.Equal(OutdoorBand.Mild, TemperatureBand.Next(OutdoorBand.Hot, 23, TemperatureThresholds.Default));
        }
    }
}
