using System;
using System.Collections.Generic;
using System.Linq;

namespace LayeredLoadouts {
    internal static class EditorSelection {
        public static T Assignment<T>(IEnumerable<T> rows, Func<T, bool> equivalent) where T : class =>
            rows.FirstOrDefault(equivalent);

        public static bool Matches(string label, string query) =>
            label?.Contains(query.Trim(), StringComparison.CurrentCultureIgnoreCase) == true;

        public static IEnumerable<T> Sorted<T>(IEnumerable<T> source, Func<T, string> name,
                Func<T, float?> value, bool ascending) {
            if (value == null) return ascending ? source.OrderBy(name) : source.OrderByDescending(name);
            return source.OrderBy(row => !value(row).HasValue)
                .ThenBy(row => ascending ? value(row) : -value(row)).ThenBy(name);
        }

        public static string StatText(float? value, Func<float, string> format) =>
            value.HasValue ? format(value.Value) : "—";
    }
}
