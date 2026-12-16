using System.Collections.Generic;
using Xunit;

namespace LayeredLoadouts.Tests {
    public class LoadoutUiTests {
        [Theory]
        [InlineData("AB", "BA", true, true)]
        [InlineData("AB", "AB", true, false)]
        [InlineData("A", "AB", false, false)]
        [InlineData("B", "A", false, true)]
        public void ReplaceRespectsPriorityAndAddPreservesExistingRows(string copied, string current, bool replace, bool changes) {
            Assert.Equal(changes, TagPaste.Changes(copied.ToCharArray(), current.ToCharArray(), replace, (a, b) => a == b));
        }

        [Fact]
        public void LabelSeparatesRolesFromDriverOwnedStates() {
            Assert.Equal("Soldier + Acolyte + Cold AUTO", StateSelection.Label(
                new[] { "Soldier", "Acolyte" }, new[] { "Cold" }, "Default", "AUTO"));
            Assert.Equal("Hot AUTO", StateSelection.Label(new string[0], new[] { "Hot" }, "Default", "AUTO"));
            Assert.Equal("Default", StateSelection.Label(new string[0], new string[0], "Default", "AUTO"));
        }

        [Fact]
        public void PreviewSnapshotsEffectiveMembershipAndNeverWritesBack() {
            var live = new HashSet<int> { 1, TemperatureBand.ColdStateId };
            var selection = new StateSelection();
            Assert.Same(live, selection.Shown(live));
            selection.Toggle(2, live);
            selection.Toggle(TemperatureBand.ColdStateId, live);
            Assert.True(selection.Shown(live).SetEquals(new[] { 1, 2 }));
            Assert.True(live.SetEquals(new[] { 1, TemperatureBand.ColdStateId }));
            selection.Clear();
            Assert.Empty(selection.Shown(live));
            Assert.False(selection.Live);
            selection.Reset();
            Assert.Same(live, selection.Shown(live));
        }

        [Fact]
        public void CompareIgnoresUnselectedDefinitions() {
            var order = new[] { 1, 2, TemperatureBand.ColdStateId, TemperatureBand.HotStateId };
            Assert.Equal(TemperatureBand.ColdStateId, StateSelection.Focus(order, new HashSet<int> { 1, TemperatureBand.ColdStateId }));
            Assert.Equal(2, StateSelection.Focus(order, new HashSet<int> { 1, 2 }));
            Assert.Equal(PawnStates.NoState, StateSelection.Focus(order, new HashSet<int>()));
        }

        [Fact]
        public void BlockedGarmentDoesNotReserveItsOtherSlots() {
            var projection = new ApparelProjection<string>(
                new[] { new[] { "torso" }, new[] { "torso legs" }, new[] { "legs" } },
                (a, b) => b.Contains(a) || a.Contains(b));
            Assert.Equal(new[] { "torso", "legs" }, projection.Worn);
            Assert.Equal(("torso legs", "torso"), Assert.Single(projection.Blocked));
        }

        [Fact]
        public void RankedFallbackCountsAsWornOnceAndCanBlockLaterRows() {
            var projection = new ApparelProjection<string>(
                new[] { new[] { "coat" }, new[] { "cape", "vest", "hat" }, new[] { "shirt", "cape" } },
                (a, b) => (a == "coat" && b == "cape") || (a == "vest" && b == "shirt"));
            Assert.Equal(new[] { "coat", "vest" }, projection.Worn);
            Assert.Equal(("shirt", "vest"), Assert.Single(projection.Blocked));
        }
    }
}
