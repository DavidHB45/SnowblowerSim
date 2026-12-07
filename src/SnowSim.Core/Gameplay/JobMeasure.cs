using SnowSim.Core.Snow;
using SnowSim.Core.Throw;
using SnowSim.Core.World;

namespace SnowSim.Core.Gameplay
{
    /// <summary>Raw facts about a finished job, measured from the grid and the throw tally.</summary>
    public struct JobMeasure
    {
        public int MustClearCells;
        public int ClearedCells;
        public int BareCells;
        /// <summary>Must-clear cells left with packed snow (boot prints, tire tracks): slippery.</summary>
        public int SlickCells;
        public int ApronCells;
        public int ApronCleared;
        public float StreetKg;
        /// <summary>Snow thrown onto anything that isn't the client's (neighbors, public sidewalk).</summary>
        public float NeighborKg;
        public float OnCarsKg;
        public float OnBuildingsKg;
        /// <summary>Snow dumped on the client's beds and shrubs.</summary>
        public float OnBedsKg;
        /// <summary>Stones that hit a car, window or siding.</summary>
        public int DamageHits;
        public float MinutesLate;
        /// <summary>Must-clear parts the machine could not reach (fit trap), as a fraction.</summary>
        public float UnreachableFraction;
        /// <summary>All snow thrown on the job (kg); sets how much stray spray is forgivable.</summary>
        public float ThrownKg;

        public float Coverage => MustClearCells == 0 ? 1f : ClearedCells / (float)MustClearCells;
        public float BareFraction => MustClearCells == 0 ? 1f : BareCells / (float)MustClearCells;
        public float SlickFraction => MustClearCells == 0 ? 0f : SlickCells / (float)MustClearCells;
        public float ApronFraction => ApronCells == 0 ? 1f : ApronCleared / (float)ApronCells;

        /// <summary>Measure a job from the grid (snow state at grading time) and where thrown snow landed.</summary>
        public static JobMeasure From(SnowGrid g, byte[] zones, ushort lotId, LandingTally tally)
        {
            var m = new JobMeasure();
            for (int i = 0; i < g.Count; i++)
            {
                if (zones[i] != (byte)ZoneClass.MustClear) continue;
                m.MustClearCells++;
                float d = g.Depth[i];
                bool cleared = d <= SnowGrid.ClearDepth;
                if (cleared) m.ClearedCells++;
                if (d <= SnowGrid.BareDepth) m.BareCells++;
                else if (cleared && g.Density(i) >= SnowFormulas.PackedDensity) m.SlickCells++;
                if (g.Feature[i] == (byte)FeatureKind.Apron && g.Lot[i] == lotId)
                {
                    m.ApronCells++;
                    if (cleared) m.ApronCleared++;
                }
            }
            m.StreetKg = tally.ByFeature[(int)FeatureKind.Street];
            m.OnCarsKg = tally.ByFeature[(int)FeatureKind.Car];
            m.OnBuildingsKg = tally.ByFeature[(int)FeatureKind.House] + tally.ByFeature[(int)FeatureKind.Garage]
                + tally.ByFeature[(int)FeatureKind.Storefront];
            float noThrow = tally.Zones != null ? tally.ByZone[(int)ZoneClass.NoThrow] : 0f;
            m.NeighborKg = noThrow > 0f ? System.Math.Max(0f, noThrow - m.StreetKg - m.OnCarsKg - m.OnBuildingsKg) : 0f;
            m.OnBedsKg = tally.ByFeature[(int)FeatureKind.GardenBed] + tally.ByFeature[(int)FeatureKind.Shrub];
            m.ThrownKg = tally.TotalKg;
            return m;
        }
    }
}
