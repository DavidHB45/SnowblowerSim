using SnowSim.Core.Machine;
using SnowSim.Core.Maths;

namespace SnowSim.Core.Career
{
    /// <summary>Buying, upgrading, servicing and selling.</summary>
    public sealed partial class Company
    {
        public bool CanBuy(MachineSpec spec) => spec.UnlockTier <= Tier && Cash >= spec.Price;

        public OwnedMachine? BuyMachine(MachineSpec spec)
        {
            if (spec.UnlockTier > Tier || !Spend(spec.Price, LedgerCategory.MachinePurchase, spec.Name)) return null;
            return AddMachine(spec);
        }

        public bool BuyUpgrade(OwnedMachine m, UpgradeTrack t)
        {
            int next = m.Upgrades.Level(t) + 1;
            if (next > UpgradeState.MaxLevel) return false;
            float price = UpgradeTable.Price(m.Spec, t, next);
            if (!Spend(price, LedgerCategory.Upgrade, $"{m.Spec.Name} {t} L{next}")) return false;
            m.Upgrades = m.Upgrades.With(t, next);
            return true;
        }

        public bool BuyAccessory(OwnedMachine m, Accessory a)
        {
            if (m.Upgrades.Has(a) || !UpgradeTable.Fits(m.Spec, a)) return false;
            if (!Spend(UpgradeTable.Price(m.Spec, a), LedgerCategory.Upgrade, $"{m.Spec.Name} {a}")) return false;
            m.Upgrades.Accessories |= a;
            return true;
        }

        public bool ServiceMachine(OwnedMachine m)
        {
            float cost = m.Spec.ServiceCost + m.BrokenShearPins * VehicleCatalog.ShearPinCost;
            if (!Spend(cost, LedgerCategory.Service, m.Spec.Name)) return false;
            m.HoursSinceService = 0f;
            m.BrokenShearPins = 0;
            return true;
        }

        public float SellMachine(OwnedMachine m)
        {
            if (!Fleet.Remove(m)) return 0f;
            float v = m.ResaleValue();
            Earn(v, LedgerCategory.MachineSale, m.Spec.Name);
            foreach (var e in Crew) if (e.MachineUid == m.Uid) e.MachineUid = 0;
            return v;
        }

        public bool BuyVehicle(Vehicles v)
        {
            if ((Vehicles & v) != 0) return false;
            if (v != Vehicles.Pickup && (Vehicles & Vehicles.Pickup) == 0) return false; // trailers need a truck
            if (!Spend(VehicleCatalog.Price(v), LedgerCategory.VehiclePurchase, v.ToString())) return false;
            Vehicles |= v;
            return true;
        }

        private static readonly string[] FirstNames = { "Sam", "Jo", "Alex", "Riley", "Casey", "Morgan", "Jesse", "Drew", "Taylor", "Quinn" };

        /// <summary>Hire someone. Better hands cost more per hour. Needs Small Business tier.</summary>
        public Employee? Hire(ref Rng rng)
        {
            if (Tier < 3) return null;
            float skill = rng.Range(0.55f, 0.92f);
            float wage = (float)System.Math.Round(18f + 14f * (skill - 0.5f) / 0.45f, 1);
            return AddEmployee(FirstNames[rng.Range(0, FirstNames.Length)], skill, wage);
        }

        /// <summary>Monthly insurance: general liability plus per employee and per ride-on machine.</summary>
        public float MonthlyInsurance()
        {
            float ins = 90f + 60f * Crew.Count + 4f * ActiveClientCount;
            foreach (var m in Fleet) if (m.Spec.RideOn) ins += 40f;
            if ((Vehicles & Vehicles.Pickup) != 0) ins += 110f; // commercial auto
            return ins;
        }

        /// <summary>A rented yard to park trailers and machines once you're a real business.</summary>
        public float MonthlyYardRent() => Tier >= 3 ? 650f : 0f;
    }
}
