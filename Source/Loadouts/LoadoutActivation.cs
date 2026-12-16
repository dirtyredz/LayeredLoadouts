using System;
using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {

    public enum ActiveCondition : byte {
        StateInactive = 0,
        StateActive = 1
    }

    // Whether an applied tag is active for a set of states, and which tags a change switched on or off.
    // Game-free so it can be tested alone.
    public static class LoadoutActivation {

        // `stateId` NoState is "any", always active; otherwise the state must be in (or out of) the set
        public static bool IsActive(int stateId, ActiveCondition condition, IReadOnlySet<int> states) {
            if (stateId == PawnStates.NoState) return true;

            var member = states.Contains(stateId);
            return condition == ActiveCondition.StateActive ? member : !member;
        }

        // runs `mutate`, comparing the active elements before and after; nothing is compared if it changed nothing
        public static ActivationChange<T> Transition<T>(Func<IEnumerable<T>> activeElements, Func<bool> mutate) where T : class {
            var before = activeElements().ToList();
            if (!mutate()) return ActivationChange<T>.None;

            return Compare(before, activeElements());
        }

        // an activation always asks for a resolve (the pawn must act on what just switched on); deactivation-only
        // changes (put-away churn) wait for the pawn's own timer unless `resolveNow` or the setting says otherwise
        public static bool ShouldResolve<T>(ActivationChange<T> change, bool resolveNow, bool settingImmediate) {
            if (!change.Any) return false;
            return change.Activated.Count > 0 || resolveNow || settingImmediate;
        }

        public static ActivationChange<T> Compare<T>(IEnumerable<T> before, IEnumerable<T> after) where T : class {
            var beforeSet = new HashSet<T>(before);
            var afterSet = new HashSet<T>(after);
            return new ActivationChange<T>(
                afterSet.Where(e => !beforeSet.Contains(e)).ToList(),
                beforeSet.Where(e => !afterSet.Contains(e)).ToList());
        }
    }

    public sealed class ActivationChange<T> {

        public static readonly ActivationChange<T> None = new ActivationChange<T>(new List<T>(), new List<T>());

        public IReadOnlyList<T> Activated { get; }
        public IReadOnlyList<T> Deactivated { get; }
        public bool Any => Activated.Count > 0 || Deactivated.Count > 0;

        public ActivationChange(IReadOnlyList<T> activated, IReadOnlyList<T> deactivated) {
            Activated = activated;
            Deactivated = deactivated;
        }
    }

}
