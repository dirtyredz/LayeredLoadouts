using Xunit;

namespace LayeredLoadouts.Tests {

    public class AuthorityDecisionTests {

        [Theory]
        [InlineData(true, 2, true)]
        [InlineData(false, 2, false)]
        [InlineData(true, 1, false)]
        [InlineData(true, 3, false)]
        public void NeedsAttachedTranspilerAndExpectedChecks(bool attached, int found, bool expected) {
            Assert.Equal(expected, AuthorityDecision.Decide(attached, found, PolicyPatchAnchors.PolicyChecks));
        }

        [Fact]
        public void TranspilerThatHasNotRunLeavesThePolicyInCharge() {
            Assert.False(AuthorityDecision.Decide(true, null, PolicyPatchAnchors.PolicyChecks));
        }

    }

}
