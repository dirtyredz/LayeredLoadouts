using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    public class LoadoutActivationTests {

        private const int Acolyte = 0;
        private const int Soldier = 1;
        private const int Cold = 10;

        // stands in for an applied tag (LoadoutElement): one optional state and a polarity
        private sealed class Row {
            public readonly string name;
            public readonly int state;
            public readonly ActiveCondition condition;

            public Row(string name, int state = PawnStates.NoState, ActiveCondition condition = ActiveCondition.StateActive) {
                this.name = name;
                this.state = state;
                this.condition = condition;
            }

            public bool Active(IReadOnlySet<int> states) => LoadoutActivation.IsActive(state, condition, states);
            public override string ToString() => name;
        }

        private static readonly Row AcolyteRow = new Row("Acolyte", Acolyte);
        private static readonly Row WinterRow = new Row("Winter", Cold);
        private static readonly Row SummerRow = new Row("Summer", Cold, ActiveCondition.StateInactive);
        private static readonly Row StandardRow = new Row("Standard");
        private static readonly List<Row> NomiRows = new List<Row> { AcolyteRow, WinterRow, SummerRow, StandardRow };

        private static IEnumerable<Row> ActiveRows(PawnStates states) => NomiRows.Where(r => r.Active(states.Effective));

        private static IReadOnlySet<int> Set(params int[] ids) => new HashSet<int>(ids);

        [Theory]
        // any
        [InlineData(PawnStates.NoState, ActiveCondition.StateActive, new int[0], true)]
        [InlineData(PawnStates.NoState, ActiveCondition.StateInactive, new[] { Acolyte }, true)]
        // X is active
        [InlineData(Acolyte, ActiveCondition.StateActive, new[] { Acolyte, Cold }, true)]
        [InlineData(Acolyte, ActiveCondition.StateActive, new[] { Soldier, Cold }, false)]
        [InlineData(Acolyte, ActiveCondition.StateActive, new int[0], false)]
        // X is inactive
        [InlineData(Cold, ActiveCondition.StateInactive, new[] { Acolyte }, true)]
        [InlineData(Cold, ActiveCondition.StateInactive, new[] { Acolyte, Cold }, false)]
        public void ConditionTestsMembershipOfTheSet(int state, ActiveCondition condition, int[] states, bool active) {
            Assert.Equal(active, LoadoutActivation.IsActive(state, condition, Set(states)));
        }

        [Fact]
        public void AcolyteAndColdRowsAreBothActiveTogether() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);
            states.SetAutomatic(new[] { Cold });

            Assert.Equal(new[] { AcolyteRow, WinterRow, StandardRow }, ActiveRows(states).ToArray());
        }

        [Fact]
        public void ColdArrivingSwitchesWinterOnAndSummerOffAndLeavesAcolyte() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);

            var change = LoadoutActivation.Transition(() => ActiveRows(states), () => states.SetAutomatic(new[] { Cold }));

            Assert.True(change.Any);
            Assert.Equal(new[] { WinterRow }, change.Activated);
            Assert.Equal(new[] { SummerRow }, change.Deactivated);
        }

        [Fact]
        public void RemovingAManualStateIsARemovalOnlyTransition() {
            var states = new PawnStates();
            states.ReplaceManual(new[] { Acolyte, Soldier });

            var change = LoadoutActivation.Transition(() => ActiveRows(states), () => states.SetManual(Acolyte, false));

            Assert.Empty(change.Activated);
            Assert.Equal(new[] { AcolyteRow }, change.Deactivated);
        }

        [Fact]
        public void AStateNoRowUsesChangesMembershipButNoRows() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);

            var change = LoadoutActivation.Transition(() => ActiveRows(states), () => states.SetManual(Soldier, true));

            Assert.False(change.Any);
            Assert.Contains(Soldier, states.Effective);
        }

        [Fact]
        public void NothingIsComparedWhenTheMutationChangedNothing() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);
            var calls = 0;

            var change = LoadoutActivation.Transition(() => { calls++; return ActiveRows(states); }, () => states.SetManual(Acolyte, true));

            Assert.Same(ActivationChange<Row>.None, change);
            Assert.Equal(1, calls);
        }

        [Fact]
        public void PanicEntryAndExitCompareBothWays() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            states.SetAutomatic(new[] { Cold });

            var enter = LoadoutActivation.Transition(() => ActiveRows(states), () => states.EnterPanic(Acolyte));
            Assert.Equal(new[] { AcolyteRow }, enter.Activated);
            Assert.Empty(enter.Deactivated);

            // the weather turns while panicking
            states.SetAutomatic(new int[0]);

            var exit = LoadoutActivation.Transition(() => ActiveRows(states), () => states.ExitPanic());
            Assert.Empty(exit.Activated);
            Assert.Equal(new[] { AcolyteRow }, exit.Deactivated);
            Assert.Equal(new[] { Soldier }, states.Effective.ToArray());
        }

        [Fact]
        public void RemovedRowsCountAsDeactivated() {
            var rows = new List<Row> { AcolyteRow, StandardRow };
            var none = Set();

            var change = LoadoutActivation.Transition(() => rows.Where(r => r.Active(none)), () => rows.Remove(StandardRow));

            Assert.Equal(new[] { StandardRow }, change.Deactivated);
        }

        [Fact]
        public void ShouldResolveFollowsActivationsAndOtherwiseTheFlagsAndSetting() {
            var activated = new ActivationChange<string>(new[] { "a" }, new string[0]);
            var removed = new ActivationChange<string>(new string[0], new[] { "a" });

            Assert.True(LoadoutActivation.ShouldResolve(activated, false, false));
            Assert.False(LoadoutActivation.ShouldResolve(removed, false, false));
            Assert.True(LoadoutActivation.ShouldResolve(removed, true, false));
            Assert.True(LoadoutActivation.ShouldResolve(removed, false, true));
            Assert.False(LoadoutActivation.ShouldResolve(ActivationChange<string>.None, true, true));
        }
    }

}
