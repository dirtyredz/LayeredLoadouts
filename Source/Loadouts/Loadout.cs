using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace LayeredLoadouts {

    public class Loadout : IExposable {
        public List<LoadoutElement> elements;
        private List<Item> itemsToRemove;
        private bool needsUpdate = false;

        // prosthetics whose surgery the player deleted, which aren't queued again until the tags change
        private HashSet<ThingDef> declinedProsthetics = new HashSet<ThingDef>();

        private readonly PawnStates states = new PawnStates();

        public IEnumerable<Tag> AllTags => elements.Select(elem => elem.Tag);
        public IEnumerable<Item> AllItems => AllTags.SelectMany(t => t.requiredItems);
        public IEnumerable<Tag> Tags => TagsWith(ActiveStates);

        public bool NeedsUpdate => needsUpdate;
        public bool InPanicMode => states.InPanic;
        public List<Item> ThingsToRemove => itemsToRemove;

        // the pawn's manual states (kept while panicking) and the effective set tags are tested against
        public IReadOnlySet<int> ManualStates => states.Manual;
        public IReadOnlySet<int> ActiveStates => states.Effective;
        public bool HasState(LoadoutState state) => state != null && ActiveStates.Contains(state.id);

        public IEnumerable<LoadoutElement> AllElements => elements;
        public IEnumerable<LoadoutElement> Elements => ElementsWith(ActiveStates);
        public IEnumerable<LoadoutElement> ElementsWith(IReadOnlySet<int> shown) => elements.Where(e => e.Active(shown));

        public IEnumerable<Tag> TagsWith(IReadOnlySet<int> shown) => ElementsWith(shown).Select(e => e.Tag);
        public IEnumerable<Item> Items => Tags.SelectMany(t => t.requiredItems);
        public IEnumerable<Item> ItemsWith(IReadOnlySet<int> shown) => TagsWith(shown).SelectMany(t => t.requiredItems);

        // the items which are worn or held, i.e. everything but prosthetics, which are installed instead
        public IEnumerable<Item> CarriedItems => Items.Where(item => !item.IsProsthetic);
        public IEnumerable<Item> CarriedItemsWith(IReadOnlySet<int> shown) => ItemsWith(shown).Where(item => !item.IsProsthetic);

        public Loadout() {
            elements = new List<LoadoutElement>();
            itemsToRemove = new List<Item>();
        }

        // adds or removes one manual state; automatic states can't be set by hand, nor manual ones while panicking
        public bool SetManualState(LoadoutState state, bool member, bool resolveNow = false) {
            if (state == null || !state.IsManual || BlockedByPanic()) return false;
            return Transition(() => states.SetManual(state.id, member), resolveNow);
        }

        // replaces every manual state at once, e.g. copying another pawn's or Better Pawn Control's
        public bool SetManualStates(IEnumerable<LoadoutState> manual, bool resolveNow = false) {
            if (BlockedByPanic()) return false;
            var ids = manual.Where(s => s != null && s.IsManual).Select(s => s.id);
            return Transition(() => states.ReplaceManual(ids), resolveNow);
        }

        // the automatic-state driver's path, which keeps working while panicking. A change of active tags is resolved
        // whatever the immediate-resolve setting, as the weather won't wait for the player
        public bool SyncAutomaticStates(IEnumerable<int> automatic) {
            return Transition(() => states.SetAutomatic(automatic), true);
        }

        // automatic membership isn't saved; after loading it is put back without treating it as a change
        public void RestoreAutomaticStates(IEnumerable<int> automatic) {
            states.SetAutomatic(automatic);
        }

        // drops a deleted state from the pawn's states and resets the tags conditioned on it to "any"
        public void ForgetState(LoadoutState state) {
            Transition(() => {
                foreach (var elem in elements.Where(e => state.Equals(e.State))) {
                    elem.SetLoadoutState(null, elem.ActiveCondition);
                }
                states.Forget(state.id);
                return true;
            }, false);
        }

        public void SetCondition(LoadoutElement element, LoadoutState state, ActiveCondition condition) {
            if (!elements.Contains(element)) return;
            Transition(() => {
                element.SetLoadoutState(state, condition);
                return true;
            }, false);
        }

        public void RemoveElement(LoadoutElement element) {
            Transition(() => elements.Remove(element), false);
        }

        private bool BlockedByPanic() {
            if (!states.InPanic) return false;
            Messages.Message(Strings.CantOverridePanicMode, MessageTypeDefOf.CautionInput, false);
            return true;
        }

        // the one path every change to the active tags goes through: puts away the items and apparel of tags which
        // turned inactive (whatever another active item still accepts is kept), and asks for the loadout to be
        // resolved once if any tag changed
        private bool Transition(Func<bool> mutate, bool resolveNow) {
            var change = LoadoutActivation.Transition(() => Elements, mutate);

            foreach (var elem in change.Deactivated) {
                foreach (var item in elem.Tag.requiredItems.Where(item => !item.IsProsthetic)) {
                    AddItemToRemove(item);
                }
            }

            if (LoadoutActivation.ShouldResolve(change, resolveNow, ModBase.settings.immediatelyResolveLoadout)) {
                RequiresUpdate();
            }

            return change.Any;
        }

        public bool Declined(ThingDef prosthetic) => declinedProsthetics.Contains(prosthetic);

        // only prosthetics an active tag asks for can be declined
        public void Decline(ThingDef prosthetic) {
            if (Items.Any(item => item.IsProsthetic && item.RepresentativeDef == prosthetic)) {
                declinedProsthetics.Add(prosthetic);
            }
        }

        public void TagsChanged() {
            declinedProsthetics.Clear();
        }

        public void RequiresUpdate() {
            needsUpdate = true;
        }
        public void Updated() {
            needsUpdate = false;
        }

        private void AddItemToRemove(Item item) {
            itemsToRemove.Add(item);
        }

        public int IndexOf(Tag tag) {
            return elements.FirstIndexOf(le => le.Tag == tag);
        }

        // whether any tag, active or not, asks for apparel: such a pawn wears what their loadout decides, even while
        // none of those tags is active
        public bool ConfiguresApparel => AllItems.Any(item => item.IsApparel);

        // where `apparel` stands in the loadout: the priority of the highest active row asking for it (1 for the last
        // row), the rank of the matching member in that row's item, and whether a better ranked member of the same
        // item is already worn. Null if no active tag asks for it
        public (int row, int rank, int members, bool betterWorn)? ApparelStanding(Pawn pawn, Apparel apparel) {
            foreach (var elem in Elements) {
                var item = elem.Tag.requiredItems.FirstOrDefault(i => i.IsApparel && i.Allows(apparel));
                if (item == null) continue;

                var rank = item.RankOf(apparel);
                var betterWorn = pawn.apparel.WornApparel
                    .Any(worn => worn != apparel && item.Allows(worn) && item.RankOf(worn) < rank);
                return (elements.Count - elements.IndexOf(elem), rank, item.Members.Count, betterWorn);
            }

            return null;
        }

        // which of `pawnGear` counts towards each of the active items, and which is surplus
        public GearAssignment AssignGear(Pawn pawn, List<Thing> pawnGear) {
            return new GearAssignment(pawn, CarriedItems, pawnGear);
        }

        public bool Desires(Thing thing, bool allTags = false) {
            return (allTags ? AllTags : Tags).Any(t => t.ItemsMatching(item => !item.IsProsthetic && item.Allows(thing)).Any());
        }

        public IEnumerable<Item> ItemsAccepting(Thing thing) {
            return Tags.SelectMany(t => t
                .ItemsMatching(item => !item.IsProsthetic && item.Allows(thing)));
        }

        // (item, tag it came from, def chosen to be worn for the item)
        public IEnumerable<Tuple<Item, Tag, ThingDef>> HypotheticalWornApparel(IReadOnlySet<int> shown, BodyDef def) {
            return ApparelUtility.Project(def, ElementsWith(shown)).Worn
                .Select(choice => Tuple.Create(choice.Item, choice.Tag, choice.Def));
        }

        // where the prosthetics of the tags active for `shown` would go, higher priority tags first
        public ProstheticSlots HypotheticalProsthetics(IReadOnlySet<int> shown, BodyDef body) {
            var items = TagsWith(shown).SelectMany(t => t.ItemsWithTagMatching(item => item.IsProsthetic));
            return new ProstheticSlots(body, items);
        }

        public IEnumerable<Item> DesiredItems(List<Thing> heldThings) {
            var desiredThings = CarriedItems.Where(t => !t.IsApparel);
            foreach (var thing in desiredThings) {
                var count = heldThings.Where(heldThing => thing.Allows(heldThing))
                    .Sum(heldThing => heldThing.stackCount);

                if (count >= thing.Quantity)
                    continue;

                yield return thing;
            }
        }

        // the panic state (or none) stands in for the manual states, automatic states keep applying. True if the
        // pawn's active tags changed, i.e. it is worth interrupting what they're doing
        public bool ActivatePanicMode(LoadoutState panicState) {
            return Transition(() => states.EnterPanic(panicState?.id ?? PawnStates.NoState), true);
        }

        // brings back the manual states, alongside whatever automatic states apply now
        public void DeactivatePanicMode() {
            Transition(() => states.ExitPanic(), true);
        }

        public void ExposeData() {
            Scribe_Values.Look(ref needsUpdate, nameof(needsUpdate), false);
            Scribe_Collections.Look(ref elements, nameof(elements), LookMode.Deep);
            Scribe_Collections.Look(ref itemsToRemove, nameof(itemsToRemove), LookMode.Deep);

            var manualStates = Scribe.mode == LoadSaveMode.Saving ? states.ManualForSaving() : null;
            var panicMode = states.InPanic;
            var panicState = states.PanicState;
            Scribe_Collections.Look(ref manualStates, nameof(manualStates), LookMode.Value);
            Scribe_Values.Look(ref panicMode, nameof(panicMode));
            Scribe_Values.Look(ref panicState, nameof(panicState), PawnStates.NoState);
            if (Scribe.mode == LoadSaveMode.LoadingVars) {
                states.Load(manualStates, panicMode, panicState);
            }

            Scribe_Collections.Look(ref declinedProsthetics, nameof(declinedProsthetics), LookMode.Def);

            // pending removals are kept, so gear a pawn was about to put away is still put away after loading. Any
            // whose things no longer exist (a removed mod) are dropped, as tags drop such items
            itemsToRemove ??= new List<Item>();
            if (Scribe.mode == LoadSaveMode.PostLoadInit) {
                itemsToRemove.RemoveAll(item => item?.members == null || item.members.All(member => member.Def == null));
                itemsToRemove.ForEach(item => item.members.RemoveAll(member => member.Def == null));
            }
            elements ??= new List<LoadoutElement>();
            declinedProsthetics ??= new HashSet<ThingDef>();
            // a prosthetic from a removed mod loads as null
            declinedProsthetics.Remove(null);
        }
    }

}
