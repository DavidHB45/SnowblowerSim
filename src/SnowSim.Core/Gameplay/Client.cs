using SnowSim.Core.World;

namespace SnowSim.Core.Gameplay
{
    public enum ContractType : byte
    {
        /// <summary>Paid each storm that reaches the trigger depth.</summary>
        PerPush,
        /// <summary>Flat price for the season in monthly installments, however much it snows.</summary>
        Seasonal,
        /// <summary>Commercial: per push, strict opening deadline, penalty clauses.</summary>
        Commercial,
    }

    /// <summary>A customer and their property.</summary>
    public sealed class Client
    {
        public int Id;
        public string Name = "";
        public ushort LotId;
        public string District = "";
        public ServicePackage Package;
        public ContractType Contract;
        /// <summary>Snowfall (cm) that triggers service.</summary>
        public float TriggerCm = 5f;
        /// <summary>Local hour the client needs it done by (e.g. 7.0 = 7:00 AM).</summary>
        public float DeadlineClock = 7f;
        public float PricePerPush;
        public float SeasonalPrice;
        /// <summary>0..1, starts neutral-positive. Drives churn and tips.</summary>
        public float Satisfaction = 0.75f;
        /// <summary>0..1: how much bare pavement, clean edges and tidy throwing matter to them.</summary>
        public float Pickiness = 0.5f;
        public int ValueTier = 2;
        public bool Active = true;
        public int Pushes;
        public float LastStars;
        /// <summary>Assigned crew member id (0 = the owner does it).</summary>
        public int AssignedTo;
    }
}
