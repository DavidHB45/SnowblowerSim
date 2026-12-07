using System.Collections.Generic;
using SnowSim.Core.Data;
using Xunit;

namespace SnowSim.Core.Tests
{
    public class MachineRosterTests
    {
        [Fact]
        public void HasTenMachinesInTierOrder()
        {
            Assert.Equal(10, MachineRoster.All.Count);
            for (int i = 0; i < MachineRoster.All.Count; i++)
                Assert.Equal(i + 1, MachineRoster.All[i].Tier);
        }

        [Fact]
        public void IdsAreUniqueKebabCase()
        {
            var seen = new HashSet<string>();
            foreach (var m in MachineRoster.All)
            {
                Assert.True(seen.Add(m.Id), m.Id);
                Assert.Matches("^[a-z0-9]+(-[a-z0-9]+)*$", m.Id);
            }
        }

        [Fact]
        public void StarterIsTheWestinghouseAndMatchesItsGeometry()
        {
            var s = MachineRoster.Starter;
            Assert.Equal("westinghouse-wsnow18d", s.Id);
            Assert.Equal(BlowerGeometry.WSnow18D.HousingWidth, s.ClearingWidth, 4);
            Assert.Equal(BlowerGeometry.WSnow18D.HousingHeight, s.IntakeHeight!.Value, 4);
        }

        [Fact]
        public void WidthNeverShrinksUpTheLadderBeyondRounding()
        {
            // Honda HSS1332ATD is 31.9 in after the 32 in Toro; allow that 0.1 in dip.
            for (int i = 1; i < MachineRoster.All.Count; i++)
                Assert.True(MachineRoster.All[i].ClearingWidth >= MachineRoster.All[i - 1].ClearingWidth - 0.003f,
                    MachineRoster.All[i].Id);
        }

        [Fact]
        public void SpecsConvertToMeters()
        {
            var mb4 = MachineRoster.Find("mb-equipment-mb4")!;
            Assert.Equal(2.59f, mb4.ClearingWidth, 2);       // 102 in
            Assert.Equal(45.72f, mb4.ThrowDistance!.Value, 2); // 150 ft
            Assert.Null(MachineRoster.Find("ariens-mammoth-36")!.IntakeHeight);
            Assert.Null(MachineRoster.Find("nope"));
        }
    }
}
