using System.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    // what the temperature driver pushes into a pawn's states as its map's band moves
    public class TemperatureSyncTests {

        private const int Acolyte = 0;
        private const int Soldier = 1;
        private const int Cold = TemperatureBand.ColdStateId;
        private const int Hot = TemperatureBand.HotStateId;

        private static bool Sync(PawnStates states, OutdoorBand band) => states.SetAutomatic(TemperatureBand.StateIds(band));

        [Fact]
        public void ColdJoinsTheManualStatesAndLeavesThemWhenItGoes() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);

            Assert.True(Sync(states, OutdoorBand.Cold));
            Assert.Equal(new[] { Acolyte, Cold }, states.Effective.ToArray());

            Assert.True(Sync(states, OutdoorBand.Mild));
            Assert.Equal(new[] { Acolyte }, states.Effective.ToArray());
        }

        [Fact]
        public void SyncingTheSameBandAgainChangesNothing() {
            var states = new PawnStates();
            Assert.True(Sync(states, OutdoorBand.Hot));
            Assert.False(Sync(states, OutdoorBand.Hot));
            Assert.False(new PawnStates().SetAutomatic(TemperatureBand.StateIds(OutdoorBand.Mild)));
        }

        [Fact]
        public void AJumpFromColdToHotSwapsOneForTheOther() {
            var states = new PawnStates();
            Sync(states, OutdoorBand.Cold);
            Sync(states, OutdoorBand.Hot);
            Assert.Equal(new[] { Hot }, states.Automatic.ToArray());
        }

        [Fact]
        public void TheBandStillAppliesWhilePanicking() {
            var states = new PawnStates();
            states.SetManual(Acolyte, true);
            states.EnterPanic(Soldier);

            Assert.True(Sync(states, OutdoorBand.Cold));
            Assert.Equal(new[] { Soldier, Cold }, states.Effective.ToArray());

            states.ExitPanic();
            Assert.Equal(new[] { Acolyte, Cold }, states.Effective.ToArray());
        }

        [Fact]
        public void ReplacingManualStatesKeepsTheDriverStates() {
            var states = new PawnStates();
            Sync(states, OutdoorBand.Cold);
            states.ReplaceManual(new[] { Acolyte });
            Assert.Equal(new[] { Acolyte, Cold }, states.Effective.ToArray());
            Assert.DoesNotContain(Cold, states.ManualForSaving());
        }
    }

}
