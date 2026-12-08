using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// Plays a storm onto a grid: snowfall, settling, melt, drifting, slumping, and the city
    /// plow at its scheduled times. Unity runs the same steps as jobs while the player works.
    /// </summary>
    public sealed class StormRunner
    {
        public readonly Storm Storm;
        private readonly SnowGrid _g;
        private readonly System.Collections.Generic.List<float> _plow;
        private int _nextPlow;
        public float Hours { get; private set; }
        public int PlowPasses { get; private set; }

        public StormRunner(SnowGrid g, Storm storm)
        {
            _g = g;
            Storm = storm;
            _plow = storm.PlowTimes();
        }

        public Conditions ConditionsNow => new Conditions { AirTempC = Storm.TempAt(Hours), Wind = Storm.WindAt(Hours) };

        /// <summary>Advance by dtHours (use ≤ 0.25 h steps for stable drifting).</summary>
        public void Advance(float dtHours)
        {
            float dt = dtHours * 3600f;
            float t = Storm.TempAt(Hours);
            Float2 wind = Storm.WindAt(Hours);
            float precip = Storm.PrecipRate(Hours + 0.5f * dtHours) / 3600f; // mm/h → kg/m²/s
            _g.StepSnowfall(precip, t, Float2.Length(wind), dt);
            _g.StepSettleAndMelt(t, dt);
            int sub = (int)System.Math.Ceiling(dt / 300f);
            for (int k = 0; k < sub; k++) _g.StepDrift(wind, M.Min(t, 0f), dt / sub);
            _g.StepSlump(M.Min(t, 0f), 2);
            Hours += dtHours;
            while (_nextPlow < _plow.Count && _plow[_nextPlow] <= Hours)
            {
                PlowPass.Apply(_g);
                PlowPasses++;
                _nextPlow++;
            }
        }

        /// <summary>Run until `hours` from storm start.</summary>
        public void RunTo(float hours, float stepHours = 0.25f)
        {
            while (Hours < hours - 1e-4f) Advance(M.Min(stepHours, hours - Hours));
        }
    }
}
