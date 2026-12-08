using System.Collections.Generic;
using SnowSim.Core.Gameplay;
using SnowSim.Core.Machine;
using SnowSim.Core.World;

namespace SnowSim.Core.Career
{
    /// <summary>A crew member who runs a machine on their own route.</summary>
    public sealed class Employee
    {
        public int Id;
        public string Name = "";
        /// <summary>0.5–0.95: speed, coverage and tidiness.</summary>
        public float Skill;
        public float WagePerHour;
        public int MachineUid;
    }

    /// <summary>The player's snow removal company: everything that persists between storms.</summary>
    public sealed partial class Company
    {
        public string Name = "";
        public City City = null!;
        public float Cash;
        public Reputation Rep = Reputation.Starting;
        public readonly Ledger Ledger = new Ledger();
        public readonly List<OwnedMachine> Fleet = new List<OwnedMachine>();
        public Vehicles Vehicles;
        public readonly List<Employee> Crew = new List<Employee>();
        public readonly List<Client> Clients = new List<Client>();
        public readonly Market Market = new Market();
        public int Tier;
        public int SeasonYear = 1;
        public int Day;
        public int JobsDone;
        private int _nextUid = 1;
        private int _nextClientId = 1;
        private int _nextEmployeeId = 1;

        public int NextClientId() => _nextClientId++;
        public int ActiveClientCount { get { int n = 0; foreach (var c in Clients) if (c.Active) n++; return n; } }
        public bool HasCommercial { get { foreach (var c in Clients) if (c.Active && c.Contract == ContractType.Commercial) return true; return false; } }

        public HashSet<ushort> ClientLots()
        {
            var s = new HashSet<ushort>();
            foreach (var c in Clients) if (c.Active) s.Add(c.LotId);
            return s;
        }

        public bool Spend(float amount, LedgerCategory cat, string memo = "")
        {
            if (amount > Cash) return false;
            Cash -= amount;
            Ledger.Add(Day, -amount, cat, memo);
            return true;
        }

        /// <summary>Costs that happen whether or not you can afford them (fines, claims, wages).</summary>
        public void Charge(float amount, LedgerCategory cat, string memo = "")
        {
            Cash -= amount;
            Ledger.Add(Day, -amount, cat, memo);
        }

        public void Earn(float amount, LedgerCategory cat, string memo = "")
        {
            if (amount <= 0f) return;
            Cash += amount;
            Ledger.Add(Day, amount, cat, memo);
        }

        public OwnedMachine? FindMachine(int uid)
        {
            foreach (var m in Fleet) if (m.Uid == uid) return m;
            return null;
        }

        public (District d, Lot lot)? FindLot(ushort id)
        {
            foreach (var d in City.Districts)
            {
                var l = d.FindLot(id);
                if (l != null) return (d, l);
            }
            return null;
        }

        internal OwnedMachine AddMachine(MachineSpec spec)
        {
            var m = new OwnedMachine { Uid = _nextUid++, SpecId = spec.Id };
            Fleet.Add(m);
            return m;
        }

        internal Employee AddEmployee(string name, float skill, float wage)
        {
            var e = new Employee { Id = _nextEmployeeId++, Name = name, Skill = skill, WagePerHour = wage };
            Crew.Add(e);
            return e;
        }
    }
}
