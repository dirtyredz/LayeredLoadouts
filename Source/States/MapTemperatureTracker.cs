using Verse;

namespace LayeredLoadouts {

    // Commits each map to a Cold, Hot or mild band from its outdoor temperature, and moves the map's pawns into the
    // matching automatic state when the band changes. The committed band is saved with the map.
    public class MapTemperatureTracker : MapComponent {

        public const int SampleInterval = 250;

        private OutdoorBand band = OutdoorBand.Mild;

        public OutdoorBand Band => band;

        public MapTemperatureTracker(Map map) : base(map) { }

        public override void MapComponentTick() {
            if (Find.TickManager.TicksGame % SampleInterval != 0) return;

            var next = TemperatureBand.Next(band, map.mapTemperature.OutdoorTemp, ModBase.settings.Thresholds);
            if (next == band) return;

            band = next;
            foreach (var pawn in map.mapPawns.AllPawnsSpawned) {
                AutomaticStates.Sync(pawn);
            }
        }

        public override void ExposeData() {
            Scribe_Values.Look(ref band, nameof(band), OutdoorBand.Mild);
        }
    }

}
