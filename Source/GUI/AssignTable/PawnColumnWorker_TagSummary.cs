using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts
{
    public class PawnColumnWorker_TagSummary : PawnColumnWorker
    {
        private static float Width(Tag tag) => tag.name.GetWidthCached() + 19;

        public override void DoCell(Rect rect, Pawn pawn, PawnTable table) {
            if (!pawn.IsValidLoadoutHolder()) return;
            var loadout = pawn.TryGetComp<LoadoutComponent>().Loadout;
            var line = rect.MiddlePartPixels(Mathf.Min(26, rect.height));
            foreach (var element in loadout.elements) {
                var chip = line.PopLeftPartPixels(Mathf.Min(line.width, Width(element.Tag)));
                if (chip.width < 20) break;
                LoadoutStyle.TagChip(chip.ContractedBy(1), element.Tag, element.Tag.name,
                    element.Active(loadout.ActiveStates) ? 1f : .5f);
            }
            TooltipHandler.TipRegion(rect, () => string.Join(", ", loadout.elements.Select(e => e.Tag.name)), pawn.thingIDNumber);
        }

        public override int Compare(Pawn a, Pawn b) => PawnColumnWorker_LoadoutState.CompareStates(a, b);
        
        public override int GetMinWidth(PawnTable table) {
            var length = table.cachedPawns.Where(p => p.IsValidLoadoutHolder())
                .Select(p => p.GetComp<LoadoutComponent>().Loadout.elements.Sum(e => Width(e.Tag)))
                .DefaultIfEmpty(0).Max();
            return Mathf.Max(base.GetMinWidth(table), Mathf.CeilToInt(length));
        }

        public override int GetOptimalWidth(PawnTable table) {
            return Mathf.Clamp(239, GetMinWidth(table), GetMaxWidth(table));
        }
    }
}