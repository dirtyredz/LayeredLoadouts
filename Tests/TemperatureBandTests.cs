using System;
using Xunit;

namespace LayeredLoadouts.Tests {

    public class TemperatureBandTests {

        private static readonly TemperatureThresholds Limits = TemperatureThresholds.Default;

        private static OutdoorBand After(OutdoorBand start, params float[] readings) {
            var band = start;
            foreach (var reading in readings) band = TemperatureBand.Next(band, reading, Limits);
            return band;
        }

        [Fact]
        public void DefaultsAreTheAgreedThresholds() {
            Assert.Equal(5f, Limits.ColdEnter);
            Assert.Equal(12f, Limits.ColdExit);
            Assert.Equal(24f, Limits.HotExit);
            Assert.Equal(30f, Limits.HotEnter);
        }

        [Theory]
        [InlineData(5f, OutdoorBand.Cold)]     // entry is inclusive
        [InlineData(5.01f, OutdoorBand.Mild)]
        [InlineData(-40f, OutdoorBand.Cold)]
        [InlineData(30f, OutdoorBand.Hot)]     // entry is inclusive
        [InlineData(29.99f, OutdoorBand.Mild)]
        [InlineData(45f, OutdoorBand.Hot)]
        [InlineData(18f, OutdoorBand.Mild)]
        public void MildEntersABandOnlyAtItsEntryTemperature(float celsius, OutdoorBand expected) {
            Assert.Equal(expected, TemperatureBand.Next(OutdoorBand.Mild, celsius, Limits));
        }

        [Theory]
        [InlineData(11.99f, OutdoorBand.Cold)]
        [InlineData(12f, OutdoorBand.Mild)]    // exit is inclusive
        [InlineData(20f, OutdoorBand.Mild)]
        public void ColdLeavesAtItsExitTemperature(float celsius, OutdoorBand expected) {
            Assert.Equal(expected, TemperatureBand.Next(OutdoorBand.Cold, celsius, Limits));
        }

        [Theory]
        [InlineData(24.01f, OutdoorBand.Hot)]
        [InlineData(24f, OutdoorBand.Mild)]    // exit is inclusive
        [InlineData(15f, OutdoorBand.Mild)]
        public void HotLeavesAtItsExitTemperature(float celsius, OutdoorBand expected) {
            Assert.Equal(expected, TemperatureBand.Next(OutdoorBand.Hot, celsius, Limits));
        }

        [Fact]
        public void HoveringAroundTheEntryTemperatureDoesNotFlipFlop() {
            // once Cold at 5C, readings wandering between 4 and 11.9 keep it Cold
            var band = OutdoorBand.Mild;
            var flips = 0;
            foreach (var reading in new[] { 5f, 6f, 4.5f, 8f, 5.5f, 11.9f, 4f, 7f }) {
                var next = TemperatureBand.Next(band, reading, Limits);
                if (next != band) flips++;
                band = next;
            }
            Assert.Equal(OutdoorBand.Cold, band);
            Assert.Equal(1, flips);

            // and once Hot at 30C, readings between 24.1 and 29.9 keep it Hot
            Assert.Equal(OutdoorBand.Hot, After(OutdoorBand.Mild, 30f, 29f, 25f, 29.9f, 24.1f, 28f));
        }

        [Fact]
        public void InsideADeadbandWithNoHistoryStaysMild() {
            Assert.Equal(OutdoorBand.Mild, After(OutdoorBand.Mild, 8f, 11f, 6f));
            Assert.Equal(OutdoorBand.Mild, After(OutdoorBand.Mild, 25f, 29f, 27f));
        }

        [Fact]
        public void JumpsAcrossBothThresholdsGoStraightToTheOtherBand() {
            Assert.Equal(OutdoorBand.Hot, TemperatureBand.Next(OutdoorBand.Cold, 35f, Limits));
            Assert.Equal(OutdoorBand.Cold, TemperatureBand.Next(OutdoorBand.Hot, -10f, Limits));
        }

        [Fact]
        public void ColdAndHotAreNeverBothApplied() {
            foreach (var start in new[] { OutdoorBand.Mild, OutdoorBand.Cold, OutdoorBand.Hot }) {
                for (var celsius = -60f; celsius <= 60f; celsius += 0.5f) {
                    var ids = TemperatureBand.StateIds(TemperatureBand.Next(start, celsius, Limits));
                    Assert.True(ids.Count <= 1);
                }
            }
        }

        [Fact]
        public void AReadingWhichIsNotANumberKeepsTheBand() {
            Assert.Equal(OutdoorBand.Cold, TemperatureBand.Next(OutdoorBand.Cold, float.NaN, Limits));
            Assert.Equal(OutdoorBand.Mild, TemperatureBand.Next(OutdoorBand.Mild, float.NaN, Limits));
        }

        [Fact]
        public void EachBandStandsForItsOwnAutomaticState() {
            Assert.Empty(TemperatureBand.StateIds(OutdoorBand.Mild));
            Assert.Equal(new[] { TemperatureBand.ColdStateId }, TemperatureBand.StateIds(OutdoorBand.Cold));
            Assert.Equal(new[] { TemperatureBand.HotStateId }, TemperatureBand.StateIds(OutdoorBand.Hot));
            Assert.NotEqual(TemperatureBand.ColdStateId, TemperatureBand.HotStateId);
        }

        [Theory]
        [InlineData(12f, 5f, 24f, 30f)]   // cold enter above cold exit
        [InlineData(5f, 12f, 12f, 30f)]   // cold exit equal to hot exit
        [InlineData(5f, 12f, 31f, 30f)]   // hot exit above hot enter
        [InlineData(5f, 25f, 24f, 30f)]   // overlapping bands
        [InlineData(float.NaN, 12f, 24f, 30f)]
        [InlineData(5f, 12f, 24f, float.PositiveInfinity)]
        public void ThresholdsMustBeFiniteAndOrdered(float coldEnter, float coldExit, float hotExit, float hotEnter) {
            Assert.Throws<ArgumentException>(() => new TemperatureThresholds(coldEnter, coldExit, hotExit, hotEnter));
        }

        [Fact]
        public void CustomThresholdsAreHonoured() {
            var limits = new TemperatureThresholds(-5f, 0f, 20f, 25f);
            Assert.Equal(OutdoorBand.Mild, TemperatureBand.Next(OutdoorBand.Mild, 5f, limits));
            Assert.Equal(OutdoorBand.Cold, TemperatureBand.Next(OutdoorBand.Mild, -5f, limits));
            Assert.Equal(OutdoorBand.Hot, TemperatureBand.Next(OutdoorBand.Mild, 25f, limits));
        }
    }

}
