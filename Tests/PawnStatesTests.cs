using System.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    public class PawnStatesTests {

        private const int Acolyte = 0; // id zero is a real state, not "none"
        private const int Soldier = 1;
        private const int HighArchist = 2;
        private const int Cold = 10;
        private const int Hot = 11;

        private static int[] Ids(PawnStates states) => states.Effective.ToArray();

        [Fact]
        public void NewPawnHasNoStates() {
            Assert.Empty(new PawnStates().Effective);
        }

        [Fact]
        public void ManualStatesAreIndependent() {
            var states = new PawnStates();
            Assert.True(states.SetManual(Soldier, true));
            Assert.True(states.SetManual(HighArchist, true));
            Assert.True(states.SetManual(Acolyte, true));
            Assert.Equal(new[] { Acolyte, Soldier, HighArchist }, Ids(states));

            Assert.True(states.SetManual(Soldier, false));
            Assert.Equal(new[] { Acolyte, HighArchist }, Ids(states));
        }

        [Fact]
        public void AddingAHeldStateOrRemovingAMissingOneChangesNothing() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            Assert.False(states.SetManual(Soldier, true));
            Assert.False(states.SetManual(HighArchist, false));
            Assert.False(states.SetManual(PawnStates.NoState, true));
        }

        [Fact]
        public void EffectiveIsManualPlusAutomatic() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);
            Assert.True(states.SetAutomatic(new[] { Cold }));
            Assert.Equal(new[] { Acolyte, Cold }, Ids(states));
            Assert.Equal(new[] { Acolyte }, states.Manual.ToArray());

            Assert.False(states.SetAutomatic(new[] { Cold }));
            Assert.True(states.SetAutomatic(new int[0]));
            Assert.Equal(new[] { Acolyte }, Ids(states));
        }

        [Fact]
        public void ReplaceManualSetsExactlyTheGivenStates() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            states.SetAutomatic(new[] { Cold });
            Assert.True(states.ReplaceManual(new[] { HighArchist, Acolyte, Acolyte }));
            Assert.Equal(new[] { Acolyte, HighArchist, Cold }, Ids(states));
            Assert.False(states.ReplaceManual(new[] { Acolyte, HighArchist }));
        }

        [Fact]
        public void EffectiveSetTakenEarlierIsNotChangedLater() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            var before = states.Effective;
            states.SetManual(Acolyte, true);
            Assert.Equal(new[] { Soldier }, before.ToArray());
            Assert.Same(states.Effective, states.Effective);
        }

        [Fact]
        public void PanicReplacesOnlyTheManualStates() {
            var states = new PawnStates();
            states.ReplaceManual(new[] { Soldier, HighArchist });
            states.SetAutomatic(new[] { Cold });

            Assert.True(states.EnterPanic(Acolyte));
            Assert.True(states.InPanic);
            Assert.Equal(new[] { Acolyte, Cold }, Ids(states));
            Assert.Equal(new[] { Soldier, HighArchist }, states.Manual.ToArray());
        }

        [Fact]
        public void ManualChangesAreBlockedWhilePanicking() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            states.EnterPanic(Acolyte);

            Assert.False(states.SetManual(HighArchist, true));
            Assert.False(states.SetManual(Soldier, false));
            Assert.False(states.ReplaceManual(new int[0]));
            Assert.Equal(new[] { Soldier }, states.Manual.ToArray());
        }

        [Fact]
        public void AutomaticStatesKeepChangingDuringPanicAndExitRestoresManualAlongsideTheLatest() {
            var states = new PawnStates();
            states.ReplaceManual(new[] { Soldier, HighArchist });
            states.SetAutomatic(new[] { Cold });
            states.EnterPanic(Acolyte);

            Assert.True(states.SetAutomatic(new[] { Hot }));
            Assert.Equal(new[] { Acolyte, Hot }, Ids(states));

            Assert.True(states.ExitPanic());
            Assert.False(states.InPanic);
            Assert.Equal(new[] { Soldier, HighArchist, Hot }, Ids(states));
            Assert.False(states.ExitPanic());
        }

        [Fact]
        public void PanickingIntoNoStateLeavesOnlyAutomaticStates() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            states.SetAutomatic(new[] { Cold });

            Assert.True(states.EnterPanic(PawnStates.NoState));
            Assert.Equal(new[] { Cold }, Ids(states));
        }

        [Fact]
        public void RepeatedPanicEntryWithTheSameStateChangesNothing() {
            var states = new PawnStates();
            Assert.True(states.EnterPanic(Acolyte));
            Assert.False(states.EnterPanic(Acolyte));
        }

        [Fact]
        public void ForgettingAStateRemovesItEverywhereAndKeepsTheRest() {
            var states = new PawnStates();
            states.ReplaceManual(new[] { Acolyte, Soldier });
            states.SetAutomatic(new[] { Cold });

            Assert.True(states.Forget(Acolyte));
            Assert.Equal(new[] { Soldier, Cold }, Ids(states));
            Assert.False(states.Forget(Acolyte));
        }

        [Fact]
        public void ForgettingThePanicStateKeepsPanickingIntoNoState() {
            var states = new PawnStates();
            states.SetManual(Soldier, true);
            states.EnterPanic(Acolyte);

            Assert.True(states.Forget(Acolyte));
            Assert.True(states.InPanic);
            Assert.Empty(states.Effective);

            states.ExitPanic();
            Assert.Equal(new[] { Soldier }, Ids(states));
        }
    }

}
