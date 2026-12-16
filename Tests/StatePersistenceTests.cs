using System.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    // The values Loadout.ExposeData scribes (manualStates, panicMode, panicState) round-trip through PawnStates.
    public class StatePersistenceTests {

        private static PawnStates RoundTrip(PawnStates saved) {
            var loaded = new PawnStates();
            loaded.Load(saved.ManualForSaving(), saved.InPanic, saved.PanicState);
            return loaded;
        }

        [Fact]
        public void ManualStatesRoundTripInOrderIncludingIdZero() {
            var saved = new PawnStates();
            saved.ReplaceManual(new[] { 7, 0, 3 });

            Assert.Equal(new[] { 0, 3, 7 }, saved.ManualForSaving());
            var loaded = RoundTrip(saved);
            Assert.Equal(new[] { 0, 3, 7 }, loaded.Manual.ToArray());
            Assert.False(loaded.InPanic);
        }

        [Fact]
        public void PanicRoundTripsAndStillRestoresTheManualStates() {
            var saved = new PawnStates();
            saved.ReplaceManual(new[] { 1, 2 });
            saved.EnterPanic(0);

            var loaded = RoundTrip(saved);
            Assert.True(loaded.InPanic);
            Assert.Equal(new[] { 0 }, loaded.Effective.ToArray());

            loaded.ExitPanic();
            Assert.Equal(new[] { 1, 2 }, loaded.Effective.ToArray());
        }

        [Fact]
        public void PanicIntoNoStateRoundTrips() {
            var saved = new PawnStates();
            saved.SetManual(1, true);
            saved.EnterPanic(PawnStates.NoState);

            var loaded = RoundTrip(saved);
            Assert.True(loaded.InPanic);
            Assert.Empty(loaded.Effective);
        }

        [Fact]
        public void AutomaticStatesAreNotSaved() {
            var saved = new PawnStates();
            saved.SetManual(1, true);
            saved.SetAutomatic(new[] { 10 });

            Assert.Equal(new[] { 1 }, RoundTrip(saved).Effective.ToArray());
        }

        [Fact]
        public void LoadingDeduplicatesAndDropsInvalidIds() {
            var loaded = new PawnStates();
            loaded.Load(new[] { 4, 4, -1, 0 }, false, PawnStates.NoState);
            Assert.Equal(new[] { 0, 4 }, loaded.Manual.ToArray());
        }

        [Fact]
        public void LoadingNothingGivesNoStates() {
            var loaded = new PawnStates();
            loaded.SetManual(3, true);
            loaded.Load(null, false, 5);
            Assert.Empty(loaded.Effective);
            Assert.False(loaded.InPanic);
        }
    }

}
