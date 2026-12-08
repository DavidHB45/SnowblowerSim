using System;
using System.Collections;
using NUnit.Framework;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Snow;
using UnityEngine;
using UnityEngine.TestTools;

namespace SnowSim.Tests.PlayMode
{
    public class SnowWorldTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) UnityEngine.Object.DestroyImmediate(_root);
        }

        /// <summary>A flat 20 × 20 m yard (asphalt west half, lawn east), 10 cm of snow at 120 kg/m³.</summary>
        internal static SnowGrid Yard(int cells = 200)
        {
            var g = new SnowGrid(cells, cells);
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++) g.Surface[g.Index(x, y)] = (byte)(x < cells / 2 ? 1 : 5);
            g.FillUniform(0.10f, 120f);
            return g;
        }

        /// <summary>Calm, short and warming: snow, then rain and melt.</summary>
        internal static Storm WarmingStorm() => new Storm
        {
            Id = 2, DurationH = 0.12f, TotalSweMm = 3f, TempStartC = -1f, TempEndC = 6f, WindSpeed = 0f,
        };

        private SnowWorld MakeWorld(SnowGrid g, Storm storm)
        {
            _root = new GameObject("SnowWorldTestRoot");
            return SnowWorld.Create(_root.transform, g, storm);
        }

        [UnityTest]
        public IEnumerator MainThreadHook_WhileJobsAreScheduled_FailsLoudly()
        {
            var world = MakeWorld(Yard(40), WarmingStorm());
            int calls = 0;
            bool sawPending = false;
            world.OnMainThreadTick += (r, g) => { calls++; sawPending |= world.JobsPending; };
            yield return null;
            yield return null;
            Assert.Greater(calls, 0, "Update should raise OnMainThreadTick");
            Assert.IsFalse(sawPending, "OnMainThreadTick ran while snow jobs were scheduled");
            Assert.Greater(world.Clock.GameSeconds, 0.0);

            Assert.IsTrue(world.JobsPending, "Update leaves this frame's jobs scheduled");
            int before = calls;
            Assert.Throws<InvalidOperationException>(() => world.RaiseMainThreadTick(0.016f, 0.16f));
            Assert.Throws<InvalidOperationException>(() => { var _ = world.MainThreadGrid; });
            Assert.AreEqual(before, calls, "the hook must not run while jobs are scheduled");

            world.CompleteJobs();
            Assert.DoesNotThrow(() => world.RaiseMainThreadTick(0.016f, 0.16f));
            Assert.AreEqual(before + 1, calls);
            Assert.AreSame(world.Grid, world.MainThreadGrid);
        }

        [UnityTest]
        public IEnumerator SixtyRealSeconds_MassIsSnowfallInMinusMeltOut()
        {
            var g = Yard();
            var world = MakeWorld(g, WarmingStorm());
            world.enabled = false; // drive frames directly: 60 s of 60 fps without waiting a minute
            double cellArea = g.CellSize * g.CellSize, expected = g.TotalMass(), fell = 0, melted = 0;
            double heatSum = 0;
            for (int i = 0; i < g.Count; i++) heatSum += SettleKernel.SurfaceHeat(g.Surface[i]);

            for (int frame = 0; frame < 60 * 60; frame++)
            {
                world.Tick(1f / 60f);
                var f = world.LastFrame;
                if (f.SnowfallDue && SnowfallKernel.Prepare(f.PrecipRate, f.SnowfallTempC, f.SnowfallWindSpeed,
                        f.SnowfallDt, out float snow, out float rain, out _))
                    fell += (snow + rain) * g.Count * cellArea;
                if (f.SettleDue)
                    melted += SnowFormulas.MeltRate(f.SettleTempC, 1f) * f.SettleDt * heatSum * cellArea;
            }
            world.CompleteJobs();
            expected += fell - melted;

            Assert.Greater(fell, 0.0, "the test storm must snow");
            Assert.Greater(melted, 0.0, "the test storm must melt");
            Assert.AreEqual(600.0, world.Clock.GameSeconds, 1.0, "60 real s at 10x");
            Assert.AreEqual(expected, g.TotalMass(), expected * 1e-3, "mass in − mass out (≤ 0.1%)");
            yield return null;
        }
    }
}
