using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace LayeredLoadouts {

    // Reads Compositable Loadouts data out of a save (.rws) or CL's mod settings file, without loading CL's assembly.
    // The file is opened for reading only and shared, so a running game can keep writing its own files.
    public static class ClTagReader {

        private const string ManagerClass = "Inventory.LoadoutManager";
        private const string SettingsClass = "Inventory.Settings";

        public static ClSnapshot ReadFile(string path) {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return Read(XDocument.Load(stream));
        }

        // null when the document holds no CL data
        public static ClSnapshot Read(XDocument doc) {
            var manager = doc.Descendants().FirstOrDefault(e => (string)e.Attribute("Class") == ManagerClass);
            if (manager != null) return ReadSave(doc, manager);

            var settings = doc.Descendants().FirstOrDefault(e => (string)e.Attribute("Class") == SettingsClass);
            if (settings == null) return null;

            var snapshot = new ClSnapshot { FromSettings = true };
            foreach (var li in Children(settings.Element("genericTags"))) snapshot.Tags.Add(ReadTag(li));
            return snapshot;
        }

        private static ClSnapshot ReadSave(XDocument doc, XElement manager) {
            var snapshot = new ClSnapshot();
            foreach (var li in Children(manager.Element("tags"))) snapshot.Tags.Add(ReadTag(li));
            foreach (var li in Children(manager.Element("states"))) {
                snapshot.States.Add(new ClState { Id = Int(li.Element("id")), Name = (string)li.Element("name") });
            }

            var bills = Children(manager.Element("billToTag")?.Element("keys")).Count();
            if (bills > 0) snapshot.Excluded.Add($"billToTag: {bills} per-tag bill(s)");
            var panic = Ref(manager.Element("panicState"));
            if (panic != null) snapshot.Excluded.Add($"panicState: {panic}");

            // a pawn's comp writes `loadout` straight into the pawn's node, beside the pawn's own `id`
            foreach (var loadout in doc.Descendants("loadout").Where(l => l.Element("elements") != null)) {
                var owner = loadout.Parent;
                var id = (string)owner?.Element("id");
                if (id == null) continue;
                snapshot.Pawns.Add(ReadPawn("Thing_" + id, owner, loadout, snapshot));
            }

            return snapshot;
        }

        private static ClPawn ReadPawn(string reference, XElement owner, XElement loadout, ClSnapshot snapshot) {
            var name = owner.Element("name");
            var label = new[] { "nick", "first", "last" }.Select(n => (string)name?.Element(n))
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? reference;

            var pawn = new ClPawn {
                Ref = reference,
                Label = label,
                CurrentState = Ref(loadout.Element("currentState")),
                PriorState = Ref(loadout.Element("priorState")),
                PanicMode = Bool(loadout.Element("panicMode")) ?? false
            };

            foreach (var li in Children(loadout.Element("elements"))) {
                var condition = (string)li.Element("activeCondition");
                pawn.Elements.Add(new ClElement {
                    Tag = Ref(li.Element("tag")),
                    State = Ref(li.Element("state")),
                    Active = condition != null ? condition == "StateActive" : Bool(li.Element("switchValue"))
                });
            }

            var removals = Children(loadout.Element("itemsToRemove")).Count();
            if (removals > 0) snapshot.Excluded.Add($"{label}: {removals} pending removal(s)");
            var declined = Children(loadout.Element("declinedProsthetics")).Count();
            if (declined > 0) snapshot.Excluded.Add($"{label}: {declined} declined prosthetic(s)");
            return pawn;
        }

        private static ClTag ReadTag(XElement li) {
            var tag = new ClTag { Id = Int(li.Element("uniqueId")), Name = (string)li.Element("name") ?? "" };
            foreach (var item in Children(li.Element("requiredItems"))) tag.Items.Add(ReadItem(item));
            return tag;
        }

        private static ClItem ReadItem(XElement li) {
            var filter = li.Element("filter");
            var item = new ClItem {
                HpRange = (string)filter?.Element("allowedHpRange"),
                Qualities = (string)filter?.Element("allowedQualities"),
                Quantity = li.Element("quantity") is { } q ? Int(q) : 1
            };

            var members = li.Element("members");
            if (members != null) {
                foreach (var m in Children(members)) item.Members.Add(Member((string)m.Element("def"), m.Element("stuffs")));
            } else if (li.Element("def") != null) {
                // saved before alternatives existed: one def, its stuffs kept inside the filter
                item.Members.Add(Member((string)li.Element("def"), filter?.Element("stuffs")));
            }
            return item;
        }

        private static ClMember Member(string defName, XElement stuffs) {
            var member = new ClMember { DefName = defName };
            member.Stuffs.AddRange(Children(stuffs).Select(s => s.Value.Trim()));
            return member;
        }

        private static System.Collections.Generic.IEnumerable<XElement> Children(XElement list) {
            return list?.Elements("li") ?? Enumerable.Empty<XElement>();
        }

        // Scribe writes a null reference as "null", and leaves out a default int (so a missing id is 0)
        private static string Ref(XElement e) {
            var value = e?.Value.Trim();
            return string.IsNullOrEmpty(value) || value == "null" ? null : value;
        }

        private static int Int(XElement e) => e != null && int.TryParse(e.Value.Trim(), out var v) ? v : 0;

        private static bool? Bool(XElement e) => e != null && bool.TryParse(e.Value.Trim(), out var v) ? v : null;
    }

}
