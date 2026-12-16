using Xunit;

namespace LayeredLoadouts.Tests {
    public class EditorSelectionTests {
        [Fact]
        public void UnassignOnlyThePaintedCondition() {
            var rows = new[] { "Soldier active", "Cold inactive", "Cold active" };
            Assert.Equal("Cold active", EditorSelection.Assignment(rows, row => row == "Cold active"));
        }

        [Fact]
        public void MaterialSearchIgnoresCase() {
            Assert.True(EditorSelection.Matches("Devilstrand", "STRAND"));
        }

        [Fact]
        public void MissingAssignmentLeavesOtherStatesAlone() {
            Assert.Null(EditorSelection.Assignment(new[] { "Cold inactive" }, row => row == "Cold active"));
        }

        [Theory]
        [InlineData(true, "ABZ")]
        [InlineData(false, "ZBA")]
        public void SortNames(bool ascending, string order) {
            Assert.Equal(order, string.Concat(EditorSelection.Sorted(new[] { "Z", "A", "B" }, x => x, null, ascending)));
        }

        [Theory]
        [InlineData(true, "CABD")]
        [InlineData(false, "ABCD")]
        public void StatsKeepMissingLastAndBreakTiesByName(bool ascending, string order) {
            float? Value(string row) => row switch { "D" => null, "C" => -1, _ => 0 };
            Assert.Equal(order, string.Concat(EditorSelection.Sorted(new[] { "B", "D", "A", "C" }, x => x, Value, ascending)));
        }

        [Fact]
        public void StatTextPreservesGameUnitsAndNegativeValues() {
            Assert.Equal("—", EditorSelection.StatText(null, _ => "unused"));
            Assert.Equal("-1 kg", EditorSelection.StatText(-1, x => $"{x} kg"));
        }
    }
}
