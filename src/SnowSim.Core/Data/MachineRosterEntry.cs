namespace SnowSim.Core.Data
{
    public enum MachineClass
    {
        SingleStage = 0,
        TwoStage = 1,
        RideOn = 2,
        Airport = 3,
    }

    public enum MachineDrive
    {
        /// <summary>Not self-propelled; the auger pulls a little, the operator pushes.</summary>
        Push = 0,
        Wheels = 1,
        Tracks = 2,
        FourWheelDrive = 3,
    }

    /// <summary>
    /// One real machine the company can own. Published specs, converted to SI.
    /// Null means the manufacturer doesn't publish the figure; tuning fills it in later.
    /// </summary>
    public sealed class MachineRosterEntry
    {
        /// <summary>Unlock order, 1 = starter.</summary>
        public int Tier { get; }
        /// <summary>Stable kebab-case key; also the model folder name under Art/Models/Machines/.</summary>
        public string Id { get; }
        public string Make { get; }
        public string Model { get; }
        public MachineClass Class { get; }
        public MachineDrive Drive { get; }
        /// <summary>Clearing width, m.</summary>
        public float ClearingWidth { get; }
        /// <summary>Intake (housing) height, m.</summary>
        public float? IntakeHeight { get; }
        /// <summary>Manufacturer's maximum throw distance, m.</summary>
        public float? ThrowDistance { get; }
        /// <summary>Power plant as published (display text, not used by the sim).</summary>
        public string Engine { get; }

        public MachineRosterEntry(int tier, string id, string make, string model,
            MachineClass machineClass, MachineDrive drive, float clearingWidth,
            float? intakeHeight, float? throwDistance, string engine)
        {
            Tier = tier;
            Id = id;
            Make = make;
            Model = model;
            Class = machineClass;
            Drive = drive;
            ClearingWidth = clearingWidth;
            IntakeHeight = intakeHeight;
            ThrowDistance = throwDistance;
            Engine = engine;
        }

        public string DisplayName => Make + " " + Model;
    }
}
