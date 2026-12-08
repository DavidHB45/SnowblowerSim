using System.Collections.Generic;
using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// Turns game time into storm work: given a game dt, says what runs this frame (snowfall,
    /// settle/melt and drift on their cadence, drift split into ≤ 300 s sub-steps, slump passes,
    /// plow passes due). Pure bookkeeping, no grid. StormRunner (tests, crews) and Unity's
    /// SnowWorld both drive the grid from it, so they agree on order and weather.
    /// </summary>
    public sealed class StormSchedule
    {
        public readonly Storm Storm;
        public readonly StormCadence Cadence;
        private readonly List<float> _plow;
        private int _nextPlow;
        private Interval _snow, _settle, _drift;

        public float Hours { get; private set; }
        public int PlowPassesDone => _nextPlow;

        public StormSchedule(Storm storm, StormCadence cadence, float startHours = 0f)
        {
            Storm = storm;
            Cadence = cadence;
            _plow = storm.PlowTimes();
            Hours = startHours;
            _snow.Reset(startHours);
            _settle.Reset(startHours);
            _drift.Reset(startHours);
            while (_nextPlow < _plow.Count && _plow[_nextPlow] <= startHours) _nextPlow++;
        }

        public Conditions ConditionsNow => new Conditions { AirTempC = Storm.TempAt(Hours), Wind = Storm.WindAt(Hours) };

        /// <summary>Advance by `gameDt` game seconds.</summary>
        public StormFrame Advance(float gameDt) => Step(gameDt / 3600f, gameDt);

        /// <summary>Advance by `dtHours` storm hours (StormRunner's coarse steps).</summary>
        public StormFrame AdvanceHours(float dtHours) => Step(dtHours, dtHours * 3600f);

        private StormFrame Step(float dtHours, float dtS)
        {
            var f = new StormFrame
            {
                StartHours = Hours,
                AirTempC = Storm.TempAt(Hours),
                Wind = Storm.WindAt(Hours),
                SlumpPasses = Cadence.SlumpPassesPerFrame,
            };
            _snow.Add(dtHours, dtS);
            _settle.Add(dtHours, dtS);
            _drift.Add(dtHours, dtS);
            Hours += dtHours;
            f.EndHours = Hours;

            if (_snow.Due(Cadence.SnowfallEveryS))
            {
                f.SnowfallDue = true;
                f.PrecipRate = Storm.PrecipRate(_snow.StartH + 0.5f * _snow.AccH) / 3600f; // mm/h → kg/m²/s
                f.SnowfallDt = _snow.AccS;
                f.SnowfallTempC = Storm.TempAt(_snow.StartH);
                f.SnowfallWindSpeed = Float2.Length(Storm.WindAt(_snow.StartH));
                _snow.Reset(Hours);
            }
            if (_settle.Due(Cadence.SettleEveryS))
            {
                f.SettleDue = true;
                f.SettleDt = _settle.AccS;
                f.SettleTempC = Storm.TempAt(_settle.StartH);
                _settle.Reset(Hours);
            }
            if (_drift.Due(Cadence.DriftEveryS))
            {
                float dt = _drift.AccS;
                f.DriftSubSteps = (int)System.Math.Ceiling(dt / Cadence.DriftMaxSubStepS);
                f.DriftDt = dt / f.DriftSubSteps;
                f.DriftSnowTempC = M.Min(Storm.TempAt(_drift.StartH), 0f);
                f.DriftWind = Storm.WindAt(_drift.StartH);
                _drift.Reset(Hours);
            }
            while (_nextPlow < _plow.Count && _plow[_nextPlow] <= Hours)
            {
                f.PlowPasses++;
                _nextPlow++;
            }
            return f;
        }

        /// <summary>Game time accumulated toward one cadenced step.</summary>
        private struct Interval
        {
            public float StartH, AccH, AccS;
            public void Reset(float h) { StartH = h; AccH = 0f; AccS = 0f; }
            public void Add(float dtH, float dtS) { AccH += dtH; AccS += dtS; }
            public bool Due(float everyS) => AccS > 0f && AccS >= everyS;
        }
    }
}
