using SnowSim.Core.Data;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Sim
{
    /// <summary>
    /// The game clock: real frame time in, compressed game time out. Storm hours, deadlines and
    /// plow times read it; machine physics never does (it runs in real seconds). Pure, no Unity.
    /// </summary>
    public sealed class GameClock
    {
        private float _scale = TimeScale.GameSecondsPerRealSecond;
        private float _fastForward = 1f;

        /// <summary>Game seconds since the storm started.</summary>
        public double GameSeconds { get; private set; }
        public float StormHours => (float)(GameSeconds / 3600.0);
        public bool Paused { get; set; }

        /// <summary>Game seconds per real second (1–3600).</summary>
        public float Scale
        {
            get => _scale;
            set => _scale = M.Clamp(value, 1f, 3600f);
        }

        /// <summary>Extra multiplier on top of Scale (e.g. while a fast-forward key is held), 1–60.</summary>
        public float FastForward
        {
            get => _fastForward;
            set => _fastForward = M.Clamp(value, 1f, 60f);
        }

        public float EffectiveScale => Paused ? 0f : _scale * _fastForward;

        public GameClock(float startHours = 0f) => GameSeconds = startHours * 3600.0;

        /// <summary>Advance by one real frame. Returns this frame's game dt in seconds.</summary>
        public float Tick(float realDt)
        {
            float dt = GameDt(realDt);
            GameSeconds += dt;
            return dt;
        }

        /// <summary>What Tick would return, without advancing.</summary>
        public float GameDt(float realDt)
        {
            if (Paused || realDt <= 0f) return 0f;
            return M.Min(realDt, TimeScale.MaxRealDt) * EffectiveScale;
        }

        /// <summary>Real seconds until `gameSeconds` more have passed at the current speed (∞ when paused).</summary>
        public float RealSecondsFor(float gameSeconds) =>
            EffectiveScale <= 0f ? float.PositiveInfinity : gameSeconds / EffectiveScale;

        /// <summary>Move along the debug speed ladder: +1 faster, -1 slower. Returns the new scale.</summary>
        public float StepScale(int direction)
        {
            var ladder = TimeScale.DebugLadder;
            int at = 0;
            for (int k = 0; k < ladder.Length; k++)
                if (ladder[k] <= _scale + 1e-3f) at = k;
            if (direction < 0 && ladder[at] < _scale - 1e-3f) direction = 0; // off-ladder: snap down
            Scale = ladder[M.Clamp(at + direction, 0, ladder.Length - 1)];
            return _scale;
        }
    }
}
