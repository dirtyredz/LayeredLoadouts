using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace LayeredLoadouts {

    // Commits an import plan into this game: fresh manual states and tags, then the rows and manual state of each
    // source pawn the player mapped to one of their pawns. Rows go after the pawn's own, in the source's order.
    public static class ClImportApplier {

        // the destination's view of what an import can use
        public static ClDestination Destination() => new ClDestination {
            StateNames = LoadoutManager.States.Select(s => s.name),
            TagNames = LoadoutManager.Tags.Select(t => t.name),
            DefExists = defName => DefDatabase<ThingDef>.GetNamedSilentFail(defName) != null
        };

        // returns what couldn't be applied, e.g. a pawn which is panicking
        public static List<string> Commit(ClImportPlan plan, IReadOnlyDictionary<string, Pawn> pawnMapping) {
            var problems = new List<string>();
            var states = plan.States.ToDictionary(s => s.SourceId, s => {
                var state = new LoadoutState(s.Name);
                LoadoutManager.States.Add(state);
                return state;
            });
            var tags = plan.Tags.ToDictionary(t => t.SourceId, t => {
                var tag = new Tag(t.Name);
                tag.requiredItems.AddRange(t.Items.Select(MakeItem));
                LoadoutManager.AddTag(tag);
                return tag;
            });

            foreach (var source in plan.Pawns) {
                if (!pawnMapping.TryGetValue(source.Ref, out var pawn) || pawn == null) continue;
                var component = pawn.TryGetComp<LoadoutComponent>();
                if (component == null) {
                    problems.Add("LL_ImportNoLoadout".Translate(pawn.LabelShort));
                    continue;
                }

                foreach (var element in source.Elements) {
                    var state = element.State is { } id ? states[id] : null;
                    var condition = element.Active ? ActiveCondition.StateActive : ActiveCondition.StateInactive;
                    component.AddElement(new LoadoutElement(tags[element.Tag], state, condition));
                }
                foreach (var id in source.ManualStates) {
                    if (component.Loadout.InPanicMode) problems.Add("LL_ImportPanicking".Translate(pawn.LabelShort, states[id].name));
                    else component.Loadout.SetManualState(states[id], true);
                }
            }
            return problems;
        }

        private static Item MakeItem(ClItemPlan plan) {
            var item = new Item { quantity = plan.Quantity, filter = new Filter() };
            item.filter.SetHpRange(new FloatRange(plan.HpMin, plan.HpMax));
            item.filter.SetQualityRange(new QualityRange((QualityCategory)plan.QualityMin, (QualityCategory)plan.QualityMax));
            item.members = plan.Members
                .Select(m => new ItemMember(new SafeDef(DefDatabase<ThingDef>.GetNamed(m.DefName)),
                    m.Stuffs.Select(s => new SafeDef(DefDatabase<ThingDef>.GetNamed(s))).ToHashSet()))
                .ToList();
            return item;
        }
    }

}
