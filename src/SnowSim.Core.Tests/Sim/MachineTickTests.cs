using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using SnowSim.Core.Sim;
using SnowSim.Core.Snow;
using Xunit;

namespace SnowSim.Core.Tests.Sim
{
    public class MachineTickTests
    {
        private static (SnowGrid g, MachineRig rig) Setup(MachineSpec m, float depth, float density)
        {
            var g = new SnowGrid(240, 160); // 24 m × 16 m
            g.FillUniform(depth, density);
            for (int i = 0; i < g.Count; i++) if (g.CellCenter(i % g.Width, i / g.Width).y < 4.6f) { g.Swe[i] = 0f; g.Depth[i] = 0f; }
            var pose = new MachinePose { Position = new Float2(4f, 4f), Heading = 0f, ChuteYaw = M.Pi / 2f, Deflector = 40f * M.Deg2Rad };
            return (g, new MachineRig(m, default, 0f, pose, 42));
        }

        private static void Drive(SnowGrid g, MachineRig rig, float speed, float seconds, float tempC = -6f, bool feather = false)
        {
            var input = new OperatorInput { DriveSpeed = speed, IntakeEngaged = true, ChuteYawTarget = M.Pi / 2f, DeflectorTarget = 40f * M.Deg2Rad };
            var wx = new Conditions { AirTempC = tempC };
            for (float t = 0f; t < seconds; t += 0.02f)
            {
                // A skilled operator eases off the drive when the engine starts to lug.
                if (feather) input.DriveSpeed = speed * M.InvLerp(0.75f, 0.92f, rig.State.Rpm);
                MachineTick.Run(g, rig, input, wx, 0.02f);
            }
        }

        [Fact]
        public void SingleStage_ClearsItsPath_ThrowsSideways_ConservesMass()
        {
            var (g, rig) = Setup(MachineCatalog.Toro38475, 0.15f, 120f);
            double before = g.TotalMass();
            Drive(g, rig, 0.5f, 16f);

            Assert.True(rig.Pose.Position.y > 10f, $"moved to {rig.Pose.Position.y}");
            for (float y = 5f; y < rig.Pose.Position.y - 0.5f; y += 0.5f)
            {
                g.WorldToCell(new Float2(4f, y), out int x, out int yy);
                Assert.True(g.Depth[g.Index(x, yy)] <= SnowGrid.ClearDepth, $"y={y} depth={g.Depth[g.Index(x, yy)]}");
            }
            double after = g.TotalMass() + rig.State.HousingKg + rig.Tally.OffGridKg;
            Assert.InRange(after, before * 0.995, before * 1.005);

            // Thrown snow landed off to the right, about a throw-length away.
            float best = 0f; int bestX = 0;
            g.WorldToCell(new Float2(0f, 8f), out _, out int row);
            for (int x = 0; x < g.Width; x++) if (g.Depth[g.Index(x, row)] > best) { best = g.Depth[g.Index(x, row)]; bestX = x; }
            float lateral = g.CellCenter(bestX, row).x - 4f;
            Assert.InRange(lateral, 4.5f, 10f);
        }

        [Fact]
        public void SingleStage_ShovedIntoDeepWetSnow_Stalls_FeatheredTwoStageCopes()
        {
            var (g1, small) = Setup(MachineCatalog.Toro38475, 0.40f, 260f);
            Drive(g1, small, 1.2f, 10f, -0.5f);
            Assert.True(small.Stalls > 0 || small.Pose.Position.y < 6f, $"stalls {small.Stalls} y {small.Pose.Position.y}");

            var (g2, big) = Setup(MachineCatalog.Toro39961, 0.40f, 260f);
            Drive(g2, big, 0.3f, 30f, -0.5f, feather: true);
            Assert.Equal(0, big.Stalls);
            Assert.True(big.Pose.Position.y > 6.8f, $"y {big.Pose.Position.y}"); // ~0.25 mph through 10 cm of water-equivalent
        }

        [Fact]
        public void BootsPackSnow_WhereTheOperatorWalksOnUncleared()
        {
            var g = new SnowGrid(50, 50);
            g.FillUniform(0.1f, 100f);
            var rig = new MachineRig(MachineCatalog.Ariens920036, default, 0f,
                new MachinePose { Position = new Float2(2.5f, 2.5f) }, 1);
            // Drive with the intake off: wheels and boots pack the snow.
            var input = new OperatorInput { DriveSpeed = 0.5f };
            for (int i = 0; i < 50; i++) MachineTick.Run(g, rig, input, new Conditions { AirTempC = -5f }, 0.02f);
            float wheelX = 2.5f + 0.4f * MachineCatalog.Ariens920036.ClearingWidth;
            g.WorldToCell(new Float2(wheelX, 2.7f), out int x, out int y);
            Assert.True(g.Density(g.Index(x, y)) >= SnowFormulas.PackedDensity, "wheel track");
            g.WorldToCell(new Float2(2.5f, 1.8f), out x, out y);
            Assert.InRange(g.Density(g.Index(x, y)), 250f, 320f); // boot prints
        }

        [Fact]
        public void Newspaper_JamsAPaddleMachine()
        {
            var (g, rig) = Setup(MachineCatalog.Toro38475, 0.10f, 120f);
            int jams = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                var (gg, r) = Setup(MachineCatalog.Toro38475, 0.10f, 120f);
                r.Rng = new Rng(seed);
                r.Hazards.Add(new HazardSite { Position = new Float2(4f, 6f), Kind = HazardKind.Newspaper });
                Drive(gg, r, 0.5f, 8f);
                jams += r.Jams;
            }
            Assert.InRange(jams, 8, 19);
        }
    }
}
