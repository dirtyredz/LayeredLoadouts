using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LayeredLoadouts {

    // The game the import goes into: the names already taken, which defs exist, and the player's renames.
    public sealed class ClDestination {
        public IEnumerable<string> StateNames = Enumerable.Empty<string>();
        public IEnumerable<string> TagNames = Enumerable.Empty<string>();
        public Func<string, bool> DefExists = _ => true;
        public readonly Dictionary<int, string> StateRenames = new Dictionary<int, string>();
        public readonly Dictionary<int, string> TagRenames = new Dictionary<int, string>();
    }

    // Translates a CL snapshot into an import plan. Game-free. A CL pawn's single current state becomes a one-element
    // manual set (none for null); a pawn caught mid-panic gets back the state it panicked from. Conditions keep their
    // polarity, and an element without a state applies in any. Automatic membership is the destination's to decide.
    public static class ClTagMapper {

        public static readonly string[] Qualities = { "Awful", "Poor", "Normal", "Good", "Excellent", "Masterwork", "Legendary" };

        // the automatic states' names, taken even before the game has defined them
        private static readonly string[] ReservedStateNames = { "Cold", "Hot" };

        public static ClImportPlan Map(ClSnapshot source, ClDestination destination) {
            var plan = new ClImportPlan();
            plan.Excluded.AddRange(source.Excluded);

            foreach (var state in source.States) {
                if (plan.State(state.Id) != null) {
                    plan.Problems.Add($"State \"{state.Name}\" repeats id {state.Id}; only the first is imported");
                    continue;
                }
                plan.States.Add(Named(new ClNamedPlan(), state.Id, state.Name, destination.StateRenames));
            }

            foreach (var tag in source.Tags) {
                if (plan.Tag(tag.Id) != null) {
                    plan.Problems.Add($"Tag \"{tag.Name}\" repeats id {tag.Id}; only the first is imported");
                    continue;
                }
                var tagPlan = Named(new ClTagPlan(), tag.Id, tag.Name, destination.TagRenames);
                tagPlan.Items.AddRange(tag.Items.Select(i => MapItem(i, tag.Name, destination.DefExists, plan.Problems)).Where(i => i != null));
                plan.Tags.Add(tagPlan);
            }

            MarkConflicts(plan.States, destination.StateNames.Concat(ReservedStateNames));
            MarkConflicts(plan.Tags, destination.TagNames);

            foreach (var pawn in source.Pawns) plan.Pawns.Add(MapPawn(pawn, plan));
            return plan;
        }

        private static T Named<T>(T named, int id, string name, Dictionary<int, string> renames) where T : ClNamedPlan {
            named.SourceId = id;
            named.SourceName = name ?? "";
            named.Name = renames.TryGetValue(id, out var rename) ? rename.Trim() : named.SourceName.Trim();
            return named;
        }

        private static void MarkConflicts(IEnumerable<ClNamedPlan> imported, IEnumerable<string> taken) {
            var takenNames = new HashSet<string>(taken.Where(n => n != null).Select(n => n.Trim()), StringComparer.OrdinalIgnoreCase);
            var list = imported.ToList();
            foreach (var named in list) {
                named.Conflict = named.Name.Length == 0 || takenNames.Contains(named.Name) ||
                    list.Count(o => string.Equals(o.Name, named.Name, StringComparison.OrdinalIgnoreCase)) > 1;
            }
        }

        private static ClItemPlan MapItem(ClItem item, string tagName, Func<string, bool> defExists, List<string> problems) {
            var plan = new ClItemPlan { Quantity = Math.Max(1, item.Quantity) };
            foreach (var member in item.Members) {
                if (string.IsNullOrEmpty(member.DefName) || !defExists(member.DefName)) {
                    problems.Add($"{tagName}: missing def {member.DefName ?? "(none)"}, alternative dropped");
                    continue;
                }
                var kept = new ClMember { DefName = member.DefName };
                foreach (var stuff in member.Stuffs) {
                    if (defExists(stuff)) kept.Stuffs.Add(stuff);
                    else problems.Add($"{tagName}: missing stuff {stuff} for {member.DefName}, dropped");
                }
                plan.Members.Add(kept);
            }
            if (plan.Members.Count == 0) {
                problems.Add($"{tagName}: an item with no remaining defs was dropped");
                return null;
            }

            if (item.HpRange != null && !TryRange(item.HpRange, float.Parse, out plan.HpMin, out plan.HpMax)) {
                problems.Add($"{tagName}: unreadable hit point range \"{item.HpRange}\", using any");
                (plan.HpMin, plan.HpMax) = (0f, 1f);
            }
            if (item.Qualities != null && !TryRange(item.Qualities, ParseQuality, out plan.QualityMin, out plan.QualityMax)) {
                problems.Add($"{tagName}: unreadable quality range \"{item.Qualities}\", using any");
                (plan.QualityMin, plan.QualityMax) = (0, Qualities.Length - 1);
            }
            return plan;
        }

        private static int ParseQuality(string name, NumberStyles _, IFormatProvider __) {
            var index = Array.IndexOf(Qualities, name);
            if (index < 0) throw new FormatException(name);
            return index;
        }

        // Scribe writes ranges as "min~max"
        private static bool TryRange<T>(string text, Func<string, NumberStyles, IFormatProvider, T> parse, out T min, out T max) {
            min = max = default;
            var parts = text.Split('~');
            if (parts.Length != 2) return false;
            try {
                min = parse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
                max = parse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
                return true;
            } catch (FormatException) {
                return false;
            }
        }

        private static ClPawnPlan MapPawn(ClPawn pawn, ClImportPlan plan) {
            var mapped = new ClPawnPlan { Ref = pawn.Ref, Label = pawn.Label };

            foreach (var element in pawn.Elements) {
                var tagId = RefId(element.Tag, "Tag_");
                if (tagId == null || plan.Tag(tagId.Value) == null) {
                    plan.Problems.Add($"{pawn.Label}: unresolved tag {element.Tag ?? "(none)"}, row dropped");
                    continue;
                }

                var elementPlan = new ClElementPlan { Tag = tagId.Value, Active = element.Active ?? true };
                if (element.State != null) {
                    var stateId = ResolveState(element.State, plan);
                    if (stateId == null) {
                        plan.Problems.Add($"{pawn.Label}: unresolved state {element.State} on {plan.Tag(tagId.Value).SourceName}, applies in any state");
                    } else {
                        elementPlan.State = stateId;
                    }
                }
                mapped.Elements.Add(elementPlan);
            }

            // while panicking CL swaps the panic state into `currentState` and keeps the pawn's own in `priorState`
            var manual = pawn.PanicMode ? pawn.PriorState : pawn.CurrentState;
            if (manual != null) {
                var stateId = ResolveState(manual, plan);
                if (stateId == null) plan.Problems.Add($"{pawn.Label}: unresolved current state {manual}, no state set");
                else mapped.ManualStates.Add(stateId.Value);
            }
            return mapped;
        }

        private static int? ResolveState(string reference, ClImportPlan plan) {
            var id = RefId(reference, "LoadoutState-");
            return id != null && plan.State(id.Value) != null ? id : null;
        }

        // "Tag_7" -> 7, "LoadoutState-0" -> 0
        private static int? RefId(string reference, string prefix) {
            if (reference == null || !reference.StartsWith(prefix, StringComparison.Ordinal)) return null;
            return int.TryParse(reference.Substring(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
    }

}
