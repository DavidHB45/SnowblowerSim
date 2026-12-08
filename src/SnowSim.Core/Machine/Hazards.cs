using SnowSim.Core.Data;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Machine
{
    /// <summary>Things buried in the snow on a lot.</summary>
    public enum HazardKind : byte { Newspaper, Doormat, GardenHose, IceChunk, BuriedToy, ExtensionCord }

    public enum HazardOutcome : byte
    {
        /// <summary>Shredded and thrown; nothing happens.</summary>
        Ingested,
        /// <summary>Wrapped the paddles/auger: chute fully clogged and the engine stalls.</summary>
        Jammed,
        /// <summary>Two-stage auger shear pin snapped: that half stops feeding.</summary>
        ShearPinBroken,
    }

    /// <summary>What happens when the intake runs over a buried object.</summary>
    public static class Hazards
    {
        /// <summary>Probability that a strike breaks a shear pin (auger machines only).</summary>
        public static float ShearPinChance(HazardKind k, MachineClass c, float rpm)
        {
            if (c == MachineClass.SingleStage) return 0f;
            float heavy = c == MachineClass.RideOn || c == MachineClass.Airport ? 0.3f : 1f;
            float p = k switch
            {
                HazardKind.IceChunk => 0.35f,
                HazardKind.Doormat => 0.5f,
                HazardKind.Newspaper => 0.25f,
                HazardKind.BuriedToy => 0.4f,
                _ => 0.1f,
            };
            return p * heavy * M.InvLerp(0.5f, 1f, rpm);
        }

        /// <summary>Probability the object wraps the rotor and jams it.</summary>
        public static float JamChance(HazardKind k, MachineClass c)
        {
            bool paddles = c == MachineClass.SingleStage;
            return k switch
            {
                HazardKind.GardenHose => 0.8f,
                HazardKind.ExtensionCord => 0.8f,
                HazardKind.Newspaper => paddles ? 0.7f : 0.3f,
                HazardKind.Doormat => paddles ? 0.9f : 0.2f,
                HazardKind.BuriedToy => paddles ? 0.5f : 0.1f,
                _ => paddles ? 0.1f : 0f,
            };
        }

        public static HazardOutcome Strike(HazardKind k, MachineClass c, float rpm, ref Rng rng)
        {
            float roll = rng.NextFloat();
            float pin = ShearPinChance(k, c, rpm);
            if (roll < pin) return HazardOutcome.ShearPinBroken;
            if (roll < pin + JamChance(k, c) * (1f - pin)) return HazardOutcome.Jammed;
            return HazardOutcome.Ingested;
        }

        public static void Apply(ref MachineState st, HazardOutcome o)
        {
            switch (o)
            {
                case HazardOutcome.Jammed:
                    st.Clog = 1f;
                    st.EngineOn = false;
                    st.Rpm = 0f;
                    break;
                case HazardOutcome.ShearPinBroken:
                    if (st.BrokenShearPins < 2) st.BrokenShearPins++;
                    break;
            }
        }
    }
}
