using System;
using SnowSim.Core.Data;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using Unity.Jobs;
using UnityEngine;

namespace SnowSim.Snow
{
    /// <summary>
    /// One per scene. Owns the Core SnowGrid (the only copy of the snow), its PinnedGrid views,
    /// the GameClock and the storm, and runs the Locked frame order every Update:
    ///   1. complete last frame's snow jobs
    ///   2. OnMainThreadTick (machine sub-steps, landing queue: other systems register here)
    ///   3. plow passes due (PlowPass.Apply, main thread)
    ///   4. schedule this frame's snow jobs (slump every frame; snowfall, settle/melt, drift on
    ///      the StormSchedule cadence)
    /// The height texture packs in LateUpdate after completing the jobs (SnowSurfaceTexture).
    /// </summary>
    public sealed partial class SnowWorld : MonoBehaviour
    {
        public SnowGrid Grid { get; private set; }
        public PinnedGrid Pinned { get; private set; }
        public GameClock Clock { get; private set; }
        public Storm Storm { get; private set; }
        public StormSchedule Schedule { get; private set; }
        public StormCadence Cadence { get; private set; } = StormCadence.Realtime;

        /// <summary>Weather at the start of the current frame.</summary>
        public Conditions Conditions { get; private set; }
        /// <summary>What the storm ran this frame.</summary>
        public StormFrame LastFrame { get; private set; }
        public int PlowPassesDone { get; private set; }
        /// <summary>Restart the storm when it's over (SnowTest).</summary>
        public bool LoopStorm { get; set; }

        /// <summary>Raised on the main thread with no snow job running: (realDt, gameDt).</summary>
        public event Action<float, float> OnMainThreadTick;

        private JobHandle _jobs;
        private bool _jobsPending;

        /// <summary>Make a SnowWorld for `grid`. The grid is pinned until the world is destroyed.</summary>
        public static SnowWorld Create(Transform parent, SnowGrid grid, Storm storm, float startHours = 0f)
        {
            var go = new GameObject("SnowWorld");
            go.transform.SetParent(parent, false);
            var world = go.AddComponent<SnowWorld>();
            world.Init(grid, storm, startHours);
            return world;
        }

        public void Init(SnowGrid grid, Storm storm, float startHours = 0f)
        {
            if (Grid != null) throw new InvalidOperationException("SnowWorld is already initialised.");
            Grid = grid;
            Pinned = new PinnedGrid(grid);
            Clock = new GameClock(startHours);
            SetStorm(storm, startHours);
        }

        /// <summary>Start (or replace) the storm at `startHours`. Completes running jobs first.</summary>
        public void SetStorm(Storm storm, float startHours = 0f)
        {
            CompleteJobs();
            Storm = storm;
            Schedule = storm != null ? new StormSchedule(storm, Cadence, startHours) : null;
            Conditions = Schedule != null ? Schedule.ConditionsNow : new Conditions { AirTempC = -5f };
        }

        private void Update() => Tick(Time.deltaTime);

        /// <summary>One frame of the frame order. Update calls it; tests may call it directly.</summary>
        public void Tick(float realDt)
        {
            CompleteJobs();
            float gameDt = Clock.Tick(realDt);
            var f = Schedule != null ? Schedule.Advance(gameDt) : SlumpOnly(gameDt);
            LastFrame = f;
            Conditions = f.Conditions;
            RaiseMainThreadTick(realDt, gameDt);
            for (int k = 0; k < f.PlowPasses; k++)
            {
                AssertNoJobsRunning();
                PlowPass.Apply(Grid);
                PlowPassesDone++;
            }
            _jobs = SnowSteps.ScheduleFrame(Pinned, f, default);
            _jobsPending = true;
            JobHandle.ScheduleBatchedJobs();
            if (LoopStorm && Storm != null && Schedule.Hours > Storm.DurationH + 2f) RestartStorm();
        }

        private StormFrame SlumpOnly(float gameDt) => new StormFrame
        {
            AirTempC = Conditions.AirTempC, Wind = Conditions.Wind, SlumpPasses = Cadence.SlumpPassesPerFrame,
        };

        private void RestartStorm()
        {
            Clock = new GameClock { Scale = Clock.Scale, Paused = Clock.Paused };
            SetStorm(Storm, 0f);
        }

        internal void RaiseMainThreadTick(float realDt, float gameDt)
        {
            AssertNoJobsRunning();
            OnMainThreadTick?.Invoke(realDt, gameDt);
        }

        private void OnDestroy()
        {
            CompleteJobs();
            Pinned?.Dispose();
            Pinned = null;
        }
    }
}
