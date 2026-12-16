using System;
using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {
    internal static class TagPaste {
        public static bool Changes<T>(IReadOnlyList<T> copied, IReadOnlyList<T> current, bool replace,
                Func<T, T, bool> equivalent) {
            if (replace) {
                if (copied.Count != current.Count) return true;
                for (var i = 0; i < copied.Count; i++)
                    if (!equivalent(current[i], copied[i])) return true;
                return false;
            }
            return !copied.All(t => current.Any(e => equivalent(e, t)));
        }
    }
}
