using System;

namespace LayeredLoadouts {

    // Game-free: the apparel score a loadout gives a garment its active tags ask for, ordered strictly by the row
    // (tag) asking for it, then the garment's rank within its item, then vanilla's own score (quality, warmth, ...).
    // Vanilla compares a candidate's score against the summed scores of the garments it would displace, so a higher
    // row must outweigh several lower-row garments: one row up is worth `RowBase` times as much, and the in-row factor
    // stays in [1, 2), which keeps the order strict while a candidate displaces up to `MaxDisplacedOrderedStrictly`
    // lower-row garments.
    public static class ApparelPriority {

        public const double RowBase = 16;
        public const int MaxDisplacedOrderedStrictly = 7;
        private const int MaxRowPriority = 30; // 16^30 * 2 still fits a float

        // `rowPriority`: 1 for the lowest row of the loadout, rising by one per row above it.
        // `rank`: 0 for the item's best alternative, up to `members - 1`.
        // `rawScore`: vanilla's score; a negative one (can't wear, tainted, ...) is kept as is, so the loadout never
        // overrides vanilla's refusals.
        public static float Score(int rowPriority, int rank, int members, float rawScore) {
            if (rowPriority <= 0) throw new ArgumentOutOfRangeException(nameof(rowPriority));
            if (members <= 0 || rank < 0 || rank >= members) throw new ArgumentOutOfRangeException(nameof(rank));
            if (rawScore < 0) return rawScore;

            var row = Math.Pow(RowBase, Math.Min(rowPriority, MaxRowPriority));
            // rank levels are 1/members apart and vanilla's squashed score stays below one level, so it only orders
            // garments of the same row and rank
            var squashed = rawScore / (rawScore + 1.0);
            var withinRow = 1.0 + (members - 1 - rank + squashed) / members;
            return (float)(row * withinRow);
        }

    }

}
