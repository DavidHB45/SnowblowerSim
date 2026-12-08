using System;
using System.Diagnostics;
using SnowSim.Core.Snow;

namespace SnowSim.Snow
{
    // Job fence for the shared grid (R2). The safety system can't see main-thread Core writes
    // through the managed arrays, so a missed CompleteJobs() would be a silent data race.
    // Every main-thread Core call on the grid goes through AssertNoJobsRunning (or MainThreadGrid).
    public sealed partial class SnowWorld
    {
        /// <summary>True between scheduling the frame's jobs and the next CompleteJobs().</summary>
        public bool JobsPending => _jobsPending;

        /// <summary>Block until this frame's snow jobs are done. Cheap when there are none.</summary>
        public void CompleteJobs()
        {
            if (!_jobsPending) return;
            _jobs.Complete();
            _jobsPending = false;
        }

        /// <summary>
        /// Throws in the Editor and dev builds (collections checks on) if snow jobs may still be running. Call before any
        /// main-thread Core call on the grid (MachineTick, PlowPass, ThrowPlanner, JobMeasure).
        /// </summary>
        [Conditional("UNITY_EDITOR"), Conditional("ENABLE_UNITY_COLLECTIONS_CHECKS")]
        public void AssertNoJobsRunning()
        {
            if (_jobsPending)
                throw new InvalidOperationException(
                    "SnowWorld: main-thread grid access while snow jobs are scheduled. Call CompleteJobs() first " +
                    "(or do the work in OnMainThreadTick).");
        }

        /// <summary>The grid for main-thread Core calls: asserts no job is running first.</summary>
        public SnowGrid MainThreadGrid
        {
            get
            {
                AssertNoJobsRunning();
                return Grid;
            }
        }
    }
}
