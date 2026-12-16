using System.Collections.Generic;

namespace LayeredLoadouts {

    // What a Compositable Loadouts save or settings file held, as read from its XML. Game-free: defs, pawns, tags and
    // states are kept as the names and reference strings the file used, and resolved only by the mapper.
    public sealed class ClSnapshot {
        public readonly List<ClTag> Tags = new List<ClTag>();
        public readonly List<ClState> States = new List<ClState>();
        public readonly List<ClPawn> Pawns = new List<ClPawn>();
        // references the import leaves behind on purpose (bills, pending removals, declined surgery, panic setup)
        public readonly List<string> Excluded = new List<string>();
        public bool FromSettings;
    }

    public sealed class ClTag {
        public int Id;
        public string Name;
        public readonly List<ClItem> Items = new List<ClItem>();
    }

    public sealed class ClItem {
        // best ranked first, the order is the alternatives' rank
        public readonly List<ClMember> Members = new List<ClMember>();
        public string HpRange;
        public string Qualities;
        public int Quantity = 1;
    }

    public sealed class ClMember {
        public string DefName;
        public readonly List<string> Stuffs = new List<string>();
    }

    public sealed class ClState {
        public int Id;
        public string Name;
    }

    public sealed class ClPawn {
        // the save's reference, e.g. "Thing_Human378"
        public string Ref;
        public string Label;
        public readonly List<ClElement> Elements = new List<ClElement>();
        public string CurrentState;
        public string PriorState;
        public bool PanicMode;
    }

    public sealed class ClElement {
        public string Tag;
        // null for "any state"
        public string State;
        // null when the file held neither `activeCondition` nor the legacy `switchValue` (CL's default: active)
        public bool? Active;
    }

}
