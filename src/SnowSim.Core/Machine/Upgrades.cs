using System;
using SnowSim.Core.Data;

namespace SnowSim.Core.Machine
{
    public enum UpgradeTrack : byte { Engine, Impeller, Drive, Chute }

    [Flags]
    public enum Accessory : byte
    {
        None = 0,
        /// <summary>Taller intake for deep snow (+30% intake height).</summary>
        DriftCutters = 1,
        /// <summary>Poly skid shoes: two-stage machines ride higher, safe on gravel.</summary>
        PolySkidShoes = 2,
        /// <summary>Wheel chains: more grip (wheels only).</summary>
        TireChains = 4,
        /// <summary>LED light bar: work in the dark (Unity reads this).</summary>
        LedLight = 8,
        /// <summary>Clean-out tool on the handle: clears a clogged chute twice as fast.</summary>
        CleanOutTool = 16,
    }

    /// <summary>Per-machine upgrades. Levels 0..MaxLevel on each track.</summary>
    public struct UpgradeState
    {
        public const int MaxLevel = 3;
        public byte Engine;
        public byte Impeller;
        public byte Drive;
        public byte Chute;
        public Accessory Accessories;

        public int Level(UpgradeTrack t) => t switch
        {
            UpgradeTrack.Engine => Engine,
            UpgradeTrack.Impeller => Impeller,
            UpgradeTrack.Drive => Drive,
            _ => Chute,
        };

        public UpgradeState With(UpgradeTrack t, int level)
        {
            var s = this;
            byte l = (byte)Math.Max(0, Math.Min(MaxLevel, level));
            switch (t)
            {
                case UpgradeTrack.Engine: s.Engine = l; break;
                case UpgradeTrack.Impeller: s.Impeller = l; break;
                case UpgradeTrack.Drive: s.Drive = l; break;
                default: s.Chute = l; break;
            }
            return s;
        }

        public bool Has(Accessory a) => (Accessories & a) == a;
    }

    /// <summary>Upgrade effects and prices. Tuning data; the difficulty audit tests read it.</summary>
    public static class UpgradeTable
    {
        public const float EnginePowerPerLevel = 0.12f;
        public const float ImpellerSpeedPerLevel = 0.07f;
        public const float DriveSpeedPerLevel = 0.10f;
        public const float DriveGripPerLevel = 0.04f;
        public const float ChuteClogPerLevel = 0.20f;
        public const float ChuteDeflectorDegPerLevel = 4f;

        private static readonly float[] TrackPriceFraction = { 0.14f, 0.22f, 0.34f };

        /// <summary>Price to go from level-1 to `level` on a track.</summary>
        public static float Price(MachineSpec m, UpgradeTrack t, int level)
        {
            if (level < 1 || level > UpgradeState.MaxLevel) return 0f;
            float trackScale = t == UpgradeTrack.Engine ? 1.0f : t == UpgradeTrack.Impeller ? 0.8f : 0.6f;
            return (float)Math.Round(m.Price * TrackPriceFraction[level - 1] * trackScale / 5f) * 5f;
        }

        public static float Price(MachineSpec m, Accessory a)
        {
            float scale = m.RideOn ? 3f : 1f;
            return a switch
            {
                Accessory.DriftCutters => 45f * scale,
                Accessory.PolySkidShoes => 35f * scale,
                Accessory.TireChains => 70f * scale,
                Accessory.LedLight => 60f * scale,
                Accessory.CleanOutTool => 15f,
                _ => 0f,
            };
        }

        public static bool Fits(MachineSpec m, Accessory a) => a switch
        {
            Accessory.PolySkidShoes => m.Class != MachineClass.SingleStage,
            Accessory.TireChains => m.Drive == MachineDrive.Wheels || m.Drive == MachineDrive.FourWheelDrive,
            _ => true,
        };
    }
}
