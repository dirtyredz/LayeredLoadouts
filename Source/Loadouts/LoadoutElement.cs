using System.Collections.Generic;
using Verse;

namespace LayeredLoadouts {

    public class LoadoutElement : IExposable {

        private Tag tag;
        internal LoadoutState state;
        // with a state, StateActive means the element is only active while the state is in the pawn's states,
        // StateInactive only while it is not
        private ActiveCondition activeCondition;

        public Tag Tag => tag;
        public LoadoutState State => state;
        public ActiveCondition ActiveCondition => activeCondition;

        public string StateName => State is null ? Strings.DefaultStateNameInUse : (ActiveCondition == ActiveCondition.StateActive ? "" : $"{Strings.Not} ") + State.name;

        public bool Active(IReadOnlySet<int> states) {
            return LoadoutActivation.IsActive(state?.id ?? PawnStates.NoState, activeCondition, states);
        }

        public void SetLoadoutState(LoadoutState state, ActiveCondition activeCondition) {
            this.state = state;
            this.activeCondition = activeCondition;
        }

        // for creating instances when loading/saving
        public LoadoutElement() {

        }
        public LoadoutElement(Tag tag, LoadoutState state, ActiveCondition activeCondition = ActiveCondition.StateActive) {
            this.tag = tag;
            this.state = state;
            this.activeCondition = activeCondition;
        }

        public bool Equivalent(LoadoutElement other)
        {
            return tag == other.tag && state == other.state && activeCondition == other.activeCondition;
        }

        public void ExposeData() {
            Scribe_References.Look(ref tag, nameof(tag));
            Scribe_References.Look(ref state, nameof(state));
            Scribe_Values.Look(ref activeCondition, nameof(activeCondition));

            if (Scribe.mode == LoadSaveMode.LoadingVars) {
                bool? switchValue = null;
                Scribe_Values.Look(ref switchValue, nameof(switchValue));

                if (switchValue is not null) {
                    activeCondition = switchValue.Value ? ActiveCondition.StateActive : ActiveCondition.StateInactive;
                }
            }
        }
    }

}
