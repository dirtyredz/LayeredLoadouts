using System.Linq;
using Xunit;

namespace LayeredLoadouts.Tests {

    public class ApparelPriorityTests {

        // vanilla's gain for a candidate: its score less the scores of the garments it displaces
        private static float Gain(float candidate, params float[] displaced) => candidate - displaced.Sum();

        [Fact]
        public void HigherRowWinsWhateverVanillaThinksOfIt() {
            // Soldier (row 2) asks for a flak jacket, Winter (row 1) for a parka vanilla rates far higher in the cold
            var flak = ApparelPriority.Score(2, 0, 1, 0.1f);
            var parka = ApparelPriority.Score(1, 0, 1, 50f);

            Assert.True(flak > parka);
            Assert.True(Gain(flak, parka) > 0);
            Assert.True(Gain(parka, flak) < 0);
        }

        [Fact]
        public void HigherRowStillWinsWhenDisplacingSeveralLowerRowGarments() {
            var worst = ApparelPriority.Score(2, 3, 4, 0f);
            var best = ApparelPriority.Score(1, 0, 4, 1000f);
            var displaced = Enumerable.Repeat(best, ApparelPriority.MaxDisplacedOrderedStrictly).ToArray();

            Assert.True(Gain(worst, displaced) > 0);
        }

        [Fact]
        public void WithinARowTheBetterRankWins() {
            var firstChoice = ApparelPriority.Score(3, 0, 3, 0.01f);
            var secondChoice = ApparelPriority.Score(3, 1, 3, 500f);

            Assert.True(firstChoice > secondChoice);
        }

        [Fact]
        public void WithinARowAndRankVanillaScoreDecides() {
            var better = ApparelPriority.Score(2, 1, 3, 1.4f);
            var worse = ApparelPriority.Score(2, 1, 3, 1.2f);

            Assert.True(better > worse);
        }

        [Fact]
        public void VanillaRefusalsAreKept() {
            Assert.Equal(-10f, ApparelPriority.Score(5, 0, 1, -10f));
        }

        [Fact]
        public void TopRowsStayOrderedAndFinite() {
            var top = ApparelPriority.Score(40, 0, 1, 10f);
            Assert.False(float.IsInfinity(top));
            Assert.True(ApparelPriority.Score(29, 0, 1, 10f) > ApparelPriority.Score(28, 0, 1, 10f));
        }

    }

}
