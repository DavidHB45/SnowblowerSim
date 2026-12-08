using System.Collections.Generic;

namespace SnowSim.Core.Career
{
    public enum LedgerCategory : byte
    {
        JobPay, Tip, Seasonal, Commercial, MachineSale,
        Fuel, Service, ShearPins, MachinePurchase, Upgrade, VehiclePurchase, Wages, Insurance, Fine, DamageClaim, Marketing,
    }

    public struct LedgerEntry
    {
        public int Day;
        public float Amount;
        public LedgerCategory Category;
        public string Memo;
    }

    /// <summary>Every dollar in and out. Positive = income.</summary>
    public sealed class Ledger
    {
        public readonly List<LedgerEntry> Entries = new List<LedgerEntry>();

        public void Add(int day, float amount, LedgerCategory cat, string memo = "") =>
            Entries.Add(new LedgerEntry { Day = day, Amount = amount, Category = cat, Memo = memo });

        public float Sum(LedgerCategory cat, int fromDay = int.MinValue, int toDay = int.MaxValue)
        {
            float s = 0f;
            foreach (var e in Entries) if (e.Category == cat && e.Day >= fromDay && e.Day <= toDay) s += e.Amount;
            return s;
        }

        public float Income(int fromDay = int.MinValue, int toDay = int.MaxValue)
        {
            float s = 0f;
            foreach (var e in Entries) if (e.Amount > 0f && e.Day >= fromDay && e.Day <= toDay) s += e.Amount;
            return s;
        }

        public float Expenses(int fromDay = int.MinValue, int toDay = int.MaxValue)
        {
            float s = 0f;
            foreach (var e in Entries) if (e.Amount < 0f && e.Day >= fromDay && e.Day <= toDay) s -= e.Amount;
            return s;
        }
    }
}
