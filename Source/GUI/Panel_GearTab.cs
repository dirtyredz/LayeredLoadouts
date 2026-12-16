using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace LayeredLoadouts {

    public static class Panel_GearTab {

        public static void DrawTags(Pawn p, ref float curY, float width) {
            if (!p.IsValidLoadoutHolder()) return;
            
            var header = new Rect(0, curY, width, UIC.LIST_SEP_HEIGHT);
            LoadoutStyle.Heading(ref header, Strings.TagLoadoutComposition);
            curY += UIC.LIST_SEP_HEIGHT;
            DrawButtons(new Rect(0, curY, width, 30), p);
            curY += 34;
            DrawProsthetics(p, ref curY, width);
        }

        // [ Icon ] [ Field hand 1/2: Surgery awaiting approval ], one row per prosthetic of the active tags
        private static void DrawProsthetics(Pawn p, ref float curY, float width) {
            var loadout = p.TryGetComp<LoadoutComponent>().Loadout;
            var items = loadout.Items.Where(item => item.IsProsthetic).Distinct().ToList();
            if (items.Count == 0) return;

            var slots = loadout.HypotheticalProsthetics(loadout.ActiveStates, p.RaceProps.body);
            foreach (var item in items) {
                var row = new Rect(0, curY, width, 30);
                curY += 32;
                var def = item.RepresentativeDef;
                var count = Mathf.Min(ProstheticUtility.SatisfiedCount(p, def), item.Quantity);
                var status = ProstheticStatus(p, loadout, slots, item, count, out var conflict);
                var label = $"{def.LabelCap} {count}/{item.Quantity}";
                if (conflict) Widgets.DrawBoxSolid(row, LoadoutStyle.Selected);
                else Widgets.DrawLightHighlight(row);
                GUIUtility.DrawItemIcon(row.PopLeftPartPixels(30), item, false);
                TooltipHandler.TipRegion(row, $"{label}: {status}");
                var title = row.PopLeftPartPixels(Mathf.Min(row.width * .48f, label.GetWidthCached() + 10));
                LoadoutStyle.Label(title.ContractedBy(4, 0), label);
                var tint = conflict ? LoadoutStyle.Alert : count >= item.Quantity ? LoadoutStyle.Installed : Color.white;
                LoadoutStyle.Label(row.ContractedBy(4, 0), conflict ? "▲ " + status : status, tint, TextAnchor.MiddleRight);
            }
        }

        // where the prosthetic is at, from installed, through queued, to what's stopping it being queued
        private static string ProstheticStatus(Pawn p, Loadout loadout, ProstheticSlots slots, Item item, int count, out bool conflict) {
            conflict = false;
            var def = item.RepresentativeDef;
            if (count >= item.Quantity) {
                return ProstheticUtility.InstalledCount(p, def) >= item.Quantity ? Strings.StatusInstalled : Strings.StatusHasBetter;
            }

            var recipes = ProstheticUtility.InstallRecipesFor(def);
            var bills = p.BillStack.Bills.Where(bill => recipes.Contains(bill.recipe)).ToList();
            if (bills.Any(bill => !bill.suspended)) return Strings.StatusSurgeryQueued;
            if (bills.Any()) return Strings.SurgeryAwaitingApproval;

            if (slots.Conflicting(item)) {
                conflict = true;
                var blocker = slots.Conflicts[item];
                return blocker == null ? Strings.StatusNoRoom : Strings.StatusConflicts(blocker.name);
            }

            if (!ProstheticUtility.CanEverInstall(p, def)) return Strings.StatusCantEverInstall;
            if (loadout.Declined(def)) return Strings.StatusDeclined;
            if (ModBase.settings.autoSurgery == AutoSurgery.Off) return Strings.StatusAutoSurgeryOff;

            return Strings.StatusWaitingForPart;
        }

        public static void DrawButtons(Rect rect, Pawn p) {
            if (LoadoutStyle.Button(rect.LeftHalf().ContractedBy(2, 0), Strings.EditXLoadout(p.LabelShort))) {
                Find.WindowStack.Add(new Dialog_LoadoutEditor(p));
            }

            if (LoadoutStyle.Button(rect.RightHalf().ContractedBy(2, 0), Strings.EditOrCreateTags, false)) {
                Find.WindowStack.Add(new Dialog_TagEditor());
            }
        }

    }

}