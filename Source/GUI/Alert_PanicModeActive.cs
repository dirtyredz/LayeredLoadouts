using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace LayeredLoadouts
{
    public class Alert_PanicModeActive : Alert
    {
        public Alert_PanicModeActive()
        {
            this.defaultLabel = ("▲ " + Strings.PanicStateAlert).Colorize(LoadoutStyle.Panic);
            this.defaultPriority = AlertPriority.Medium;
        }

        public override AlertReport GetReport()
        {
            if ( ModBase.settings.noPanicAlert ) {
                return false;
            }

            if ( !LoadoutManager.ActivePanicState() ) {
                return false;
            }

            var participants = PanicModePawns().ToList();
            defaultExplanation = Strings.PanicStateAlertDesc(LoadoutManager.PanicState) + "\n\n" +
                string.Join(", ", participants.Select(p => p.LabelShortCap.ToString()));
            return AlertReport.CulpritsAre(participants);
        }

        public IEnumerable<Pawn> PanicModePawns() {
            var maps = Find.Maps;
            foreach (var map in maps) {
                var pawns = map.mapPawns.FreeColonistsSpawned.Where(p => p.IsValidLoadoutHolder());
                foreach (var pawn in pawns.Where(p => p.TryGetComp<LoadoutComponent>().Loadout.InPanicMode)) {
                    yield return pawn;
                }
            }
        }
    }
}
