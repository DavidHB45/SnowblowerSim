using System.Collections;
using System.Diagnostics;
using NUnit.Framework;
using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using SnowSim.Snow;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace SnowSim.Tests.PlayMode
{
    public class SnowPerfTests
    {
        public const float FrameBudgetMs = 4f;

        /// <summary>The worst storm frame: snowfall, settle/melt, one drift sub-step and slump all due.</summary>
        private static StormFrame WorstFrame() => new StormFrame
        {
            AirTempC = -5f, Wind = new Float2(7f, 3f), SlumpPasses = 1,
            SnowfallDue = true, PrecipRate = 3f / 3600f, SnowfallDt = 5f, SnowfallTempC = -5f, SnowfallWindSpeed = 7.6f,
            SettleDue = true, SettleDt = 60f, SettleTempC = -5f,
            DriftSubSteps = 1, DriftDt = 10f, DriftSnowTempC = -5f, DriftWind = new Float2(7f, 3f),
        };

        [UnityTest]
        public IEnumerator FullFrameOfJobs_On200x200_IsUnderBudget()
        {
            var g = SnowWorldTests.Yard(200);
            for (int k = 0; k < 6; k++) SnowPiles.DropColumn(g, g.CellCenter(30 + 25 * k, 100), 1f, 0.6f, 300f);
            var f = WorstFrame();
            var times = new double[25];
            using (var p = new PinnedGrid(g))
            {
                for (int k = 0; k < 3; k++) SnowSteps.ScheduleFrame(p, f, default).Complete(); // Burst warm-up
                var sw = new Stopwatch();
                for (int k = 0; k < times.Length; k++)
                {
                    sw.Restart();
                    SnowSteps.ScheduleFrame(p, f, default).Complete();
                    sw.Stop();
                    times[k] = sw.Elapsed.TotalMilliseconds;
                }
                var slumpOnly = new StormFrame { AirTempC = -5f, SlumpPasses = 1 };
                sw.Restart();
                for (int k = 0; k < 10; k++) SnowSteps.ScheduleFrame(p, slumpOnly, default).Complete();
                sw.Stop();
                System.Array.Sort(times);
                double median = times[times.Length / 2];
                float ceiling = FrameBudgetMs * PerfScale.Value;
                Debug.Log($"[SnowPerf] 200x200 worst frame: median {median:F2} ms, min {times[0]:F2}, max {times[times.Length - 1]:F2}; " +
                          $"slump-only frame {sw.Elapsed.TotalMilliseconds / 10:F2} ms; ceiling {ceiling:F1} ms (scale {PerfScale.Value})");
                Assert.Less(median, ceiling, $"median frame {median:F2} ms");
            }
            yield return null;
        }

        [Test]
        public void PerfScale_ReadsEnvThenArgThenDefault()
        {
            Assert.AreEqual(3f, PerfScale.Resolve("3", new[] { "-snowsimPerfScale", "4" }));
            Assert.AreEqual(4f, PerfScale.Resolve(null, new[] { "Unity", "-snowsimPerfScale", "4" }));
            Assert.AreEqual(1f, PerfScale.Resolve("", new[] { "Unity" }));
            Assert.AreEqual(1f, PerfScale.Resolve("-2", null));
        }
    }
}
