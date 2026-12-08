using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;
using Xunit;

namespace SnowSim.Core.Tests.Machine
{
    public class DynamicsTests
    {
        private static MachineStats S(MachineSpec m) => SpecResolver.Resolve(m, default, 0f);

        [Fact]
        public void LightLoad_HoldsRatedRpm_HeavyLoadSags_HugeLoadStalls()
        {
            var s = S(MachineCatalog.Toro39961);
            Assert.Equal(1f, MachineDynamics.SteadyRpm(s, 3f, 120f, 100f, 0.5f), 3);
            float sag = MachineDynamics.SteadyRpm(s, 18f, 200f, 200f, 0.6f);
            float sagMore = MachineDynamics.SteadyRpm(s, 35f, 200f, 200f, 0.6f);
            Assert.InRange(sag, 0.6f, 0.99f);
            Assert.True(sagMore <= sag); // past impeller capacity the extra backs up in the housing
            Assert.True(MachineDynamics.SteadyRpm(s, 30f, 450f, 300f, 0.6f) < 0.75f);
        }

        [Fact]
        public void BogSpeed_FootOfSnow_TwoStageAboutOneMph()
        {
            // Fastest walk into 30 cm of settled snow that keeps the engine above 85% rpm.
            var s = S(MachineCatalog.Toro39961);
            float best = 0f;
            for (float v = 0.05f; v < 3f; v += 0.01f)
            {
                float rate = s.ClearingWidth * 0.30f * v * 150f;
                float res = MachineDynamics.Resistance(s, 0.30f, 150f, 0f);
                if (MachineDynamics.SteadyRpm(s, rate, 150f, res, v) >= 0.85f) best = v;
            }
            Assert.InRange(best, 0.35f, 0.75f); // 0.8–1.7 mph
        }

        [Fact]
        public void Tracks_GripWhereWheelsSpin()
        {
            var wheels = S(MachineCatalog.Toro39961);
            var tracks = S(MachineCatalog.HondaHss1332);
            var w = MachineDynamics.Drive(wheels, wheels.MaxGroundSpeed, 0.35f, 250f, 0f, 0.6f);
            var t = MachineDynamics.Drive(tracks, tracks.MaxGroundSpeed, 0.35f, 250f, 0f, 0.6f);
            Assert.True(w.Slipping);
            Assert.False(t.Slipping);
        }

        [Fact]
        public void Uphill_AddsResistance()
        {
            var s = S(MachineCatalog.Ariens920036);
            Assert.True(MachineDynamics.Resistance(s, 0.1f, 150f, 0.1f) > MachineDynamics.Resistance(s, 0.1f, 150f, 0f) + 50f);
        }

        [Fact]
        public void Clog_WetSnowNearFreezingWhenLugging_NotColdPowder()
        {
            var s = S(MachineCatalog.Ariens920036);
            float wetSlow = MachineDynamics.ClogRate(s, 10f, 10f, 350f, 0f, 0.6f * s.ExitSpeed, 0.6f);
            float wetFast = MachineDynamics.ClogRate(s, 10f, 10f, 350f, 0f, s.ExitSpeed, 1f);
            float powder = MachineDynamics.ClogRate(s, 10f, 10f, 90f, -10f, 0.6f * s.ExitSpeed, 0.6f);
            Assert.True(wetSlow > 3f * wetFast);
            Assert.True(powder <= 0f);
            var chute3 = SpecResolver.Resolve(MachineCatalog.Ariens920036, new UpgradeState { Chute = 3 }, 0f);
            Assert.True(MachineDynamics.ClogRate(chute3, 10f, 10f, 350f, 0f, 0.6f * s.ExitSpeed, 0.6f) < wetSlow);
        }

        [Fact]
        public void Step_StallsWhenOverfed_AndRestarts()
        {
            var s = S(MachineCatalog.Toro38475);
            var st = MachineState.Fresh(s);
            var drive = new DriveResult { GroundSpeed = 1f, ResistanceN = 200f, SnowAhead = true };
            for (int i = 0; i < 500 && st.EngineOn; i++)
                MachineDynamics.Step(ref st, s, MachineDynamics.HousingSpace(st, s), 300f, -2f, drive, 0.02f);
            Assert.False(st.EngineOn);
            Assert.True(MachineDynamics.Restart(ref st));
        }

        [Fact]
        public void Step_ThrowsWhatItTakes_AtLightLoad()
        {
            var s = S(MachineCatalog.Ariens920036);
            var st = MachineState.Fresh(s);
            float thrown = 0f;
            for (int i = 0; i < 200; i++) thrown += MachineDynamics.Step(ref st, s, 0.1f, 150f, -5f, default, 0.02f).ThrownKg;
            Assert.Equal(20f, thrown + st.HousingKg, 2);
            Assert.True(st.FuelL < s.FuelTankL);
        }

        [Fact]
        public void ClearClog_OnlyWithIntakeDisengaged()
        {
            var s = S(MachineCatalog.Ariens920036);
            var st = MachineState.Fresh(s);
            st.Clog = 1f;
            Assert.False(MachineDynamics.ClearClog(ref st, s, true, 1f));
            for (int i = 0; i < 7; i++) MachineDynamics.ClearClog(ref st, s, false, 1f);
            Assert.Equal(0f, st.Clog, 3);
        }

        [Fact]
        public void Hazards_PaddlesJam_AugersSnapPins_Deterministic()
        {
            int jams = 0, pins = 0;
            var rng = new Rng(7);
            for (int i = 0; i < 1000; i++)
                if (Hazards.Strike(HazardKind.Newspaper, MachineClass.SingleStage, 1f, ref rng) == HazardOutcome.Jammed) jams++;
            for (int i = 0; i < 1000; i++)
                if (Hazards.Strike(HazardKind.IceChunk, MachineClass.TwoStage, 1f, ref rng) == HazardOutcome.ShearPinBroken) pins++;
            Assert.InRange(jams, 620, 780);
            Assert.InRange(pins, 290, 410);
            Assert.Equal(0f, Hazards.ShearPinChance(HazardKind.IceChunk, MachineClass.SingleStage, 1f), 4);
        }
    }
}
