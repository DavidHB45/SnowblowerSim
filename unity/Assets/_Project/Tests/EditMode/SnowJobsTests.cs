using System;
using NUnit.Framework;
using SnowSim.Core.Data;
using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using SnowSim.Snow;
using Unity.Collections;
using Unity.Jobs;

namespace SnowSim.Tests.EditMode
{
    /// <summary>The Burst job chains on a PinnedGrid against SnowGrid's reference steps.</summary>
    public class SnowJobsTests
    {
        private delegate void CoreStep(SnowGrid g);
        private delegate JobHandle JobStep(PinnedGrid p);

        private static void Compare(CoreStep core, JobStep jobs, ulong seed = 11UL)
        {
            var a = TestYards.Seeded(seed);
            var b = TestYards.Seeded(seed);
            core(a);
            using (var p = new PinnedGrid(b)) jobs(p).Complete();
            TestYards.AssertClose(a.Swe, b.Swe, "Swe");
            TestYards.AssertClose(a.Depth, b.Depth, "Depth");
        }

        [Test]
        public void Snowfall_MatchesCore() => Compare(
            g => g.StepSnowfall(4f / 3600f, 0.3f, 6f, 300f),
            p => SnowSteps.ScheduleSnowfall(p, 4f / 3600f, 0.3f, 6f, 300f, default));

        [Test]
        public void SettleMelt_MatchesCore() => Compare(
            g => g.StepSettleAndMelt(1.5f, 900f),
            p => SnowSteps.ScheduleSettleMelt(p, 1.5f, 900f, default));

        [Test]
        public void Slump_MatchesCore() => Compare(
            g => g.StepSlump(-4f, 3),
            p => SnowSteps.ScheduleSlump(p, -4f, 3, default));

        [Test]
        public void Drift_MatchesCore() => Compare(
            g => g.StepDrift(new Float2(9f, -4f), -6f, 120f),
            p => SnowSteps.ScheduleDrift(p, new Float2(9f, -4f), -6f, 120f, default));

        [Test]
        public void StormFrame_MatchesStormRunnerOrder()
        {
            var storm = new SnowSim.Core.Weather.Storm
            {
                Id = 1, DurationH = 6f, TotalSweMm = 15f, TempStartC = -5f, TempEndC = 0.5f, WindSpeed = 8f, WindToward = 0.7f,
            };
            var f = new StormSchedule(storm, StormCadence.EveryStep, 1f).AdvanceHours(0.25f);
            Assert.IsTrue(f.SnowfallDue && f.SettleDue && f.DriftSubSteps == 3);
            f.PlowPasses = 0; // plows are main-thread Core; compare the grid steps only
            Compare(g => StormRunner.Run(g, f), p => SnowSteps.ScheduleFrame(p, f, default));
        }

        [Test]
        public void SlumpAndDrift_ConserveMass()
        {
            var g = TestYards.Seeded(5UL, walled: true);
            double before = g.TotalMass();
            using (var p = new PinnedGrid(g))
            {
                var h = SnowSteps.ScheduleSlump(p, -3f, 20, default);
                for (int k = 0; k < 10; k++) h = SnowSteps.ScheduleDrift(p, new Float2(-11f, 6f), -8f, 60f, h);
                h.Complete();
            }
            Assert.AreEqual(before, g.TotalMass(), before * 1e-5);
            Assert.Greater(before, 0.0);
        }

        [Test]
        public void Dispose_ReleasesEverything()
        {
            var g = TestYards.Seeded(3UL, 32, 24);
            var p = new PinnedGrid(g);
            NativeArray<float> view = p.Swe, scratch = p.Tan;
            SnowSteps.ScheduleSlump(p, -5f, 1, default).Complete();
            p.Dispose();
            Assert.IsTrue(p.IsDisposed);
            Assert.IsFalse(p.Tan.IsCreated || p.Swe.IsCreated || p.DDepth.IsCreated);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            Assert.Throws<ObjectDisposedException>(() => { float _ = view[0]; }, "view's safety handle not released");
            Assert.Throws<ObjectDisposedException>(() => { float _ = scratch[0]; }, "scratch not disposed");
#endif
            p.Dispose(); // idempotent
            g.AddSnow(0, 1f, 100f); // the managed arrays are still the grid's
            Assert.Greater(g.Swe[0], 0f);
        }
    }
}
