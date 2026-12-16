using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {

    // What an import would create, keyed by the CL file's own ids. Game-free; `ClImportApplier` turns it into tags,
    // states and pawn elements with fresh ids. Committing is only allowed while no name conflicts remain.
    public sealed class ClImportPlan {
        public readonly List<ClNamedPlan> States = new List<ClNamedPlan>();
        public readonly List<ClTagPlan> Tags = new List<ClTagPlan>();
        public readonly List<ClPawnPlan> Pawns = new List<ClPawnPlan>();
        // unsupported data, missing defs and unresolved references, each dropped from the plan
        public readonly List<string> Problems = new List<string>();
        // data left behind on purpose
        public readonly List<string> Excluded = new List<string>();

        public bool CanCommit => States.All(s => !s.Conflict) && Tags.All(t => !t.Conflict);

        public ClNamedPlan State(int sourceId) => States.FirstOrDefault(s => s.SourceId == sourceId);
        public ClTagPlan Tag(int sourceId) => Tags.FirstOrDefault(t => t.SourceId == sourceId);
    }

    public class ClNamedPlan {
        public int SourceId;
        public string SourceName;
        // the name it will be created with, the source name unless renamed
        public string Name;
        // the name is empty, already taken in this game, reserved or used twice by the import: it must be renamed
        public bool Conflict;
    }

    public sealed class ClTagPlan : ClNamedPlan {
        public readonly List<ClItemPlan> Items = new List<ClItemPlan>();
    }

    public sealed class ClItemPlan {
        public readonly List<ClMember> Members = new List<ClMember>();
        public float HpMin, HpMax = 1f;
        // `QualityCategory` values, Awful (0) to Legendary (6)
        public int QualityMin, QualityMax = ClTagMapper.Qualities.Length - 1;
        public int Quantity;
    }

    public sealed class ClPawnPlan {
        public string Ref;
        public string Label;
        // in the pawn's priority order, highest first
        public readonly List<ClElementPlan> Elements = new List<ClElementPlan>();
        // source state ids: a CL pawn has one current state, so this holds at most one
        public readonly List<int> ManualStates = new List<int>();
    }

    public sealed class ClElementPlan {
        public int Tag;
        // null applies in any state
        public int? State;
        public bool Active = true;
    }

}
