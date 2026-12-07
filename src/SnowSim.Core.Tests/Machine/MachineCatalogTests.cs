using System.Linq;
using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using Xunit;

namespace SnowSim.Core.Tests.Machine
{
    public class MachineCatalogTests
    {
        [Fact]
        public void TenMachines_UniqueIds_LadderGrows()
        {
            var all = MachineCatalog.All;
            Assert.Equal(10, all.Count);
            Assert.Equal(10, all.Select(m => m.Id).Distinct().Count());
            for (int i = 1; i < all.Count; i++)
            {
                Assert.True(all[i].Price > all[i - 1].Price, all[i].Id);
                Assert.True(all[i].ClearingWidth > all[i - 1].ClearingWidth, all[i].Id);
                Assert.True(all[i].RatedPowerW > all[i - 1].RatedPowerW, all[i].Id);
                Assert.True(all[i].UnlockTier >= all[i - 1].UnlockTier, all[i].Id);
            }
        }

        [Fact]
        public void Starter_MatchesP0Geometry()
        {
            Assert.Equal(BlowerGeometry.SingleStage22.HousingWidth, MachineCatalog.Squall22.ClearingWidth, 3);
            Assert.Equal(MachineCatalog.Squall22, MachineCatalog.Find("ss22"));
        }

        [Fact]
        public void SingleStage_ScrapesToPavement_ButNotGravelSafe()
        {
            foreach (var m in MachineCatalog.All.Where(m => m.Class == MachineClass.SingleStage))
            {
                Assert.Equal(0f, m.ResidualDepth, 4);
                Assert.False(m.GravelSafe);
            }
        }

        [Fact]
        public void BigMachines_DoNotFitAGardenGate()
        {
            const float gate = 0.9f;
            Assert.True(MachineCatalog.Summit28.OverallWidth < gate);
            Assert.True(MachineCatalog.Tundra36.OverallWidth > gate);
            Assert.True(MachineCatalog.Ranchhand50.OverallWidth > gate);
        }
    }

    public class SpecResolverTests
    {
        [Fact]
        public void Upgrades_ChangeTheRightNumbers()
        {
            var m = MachineCatalog.Drift24;
            var stock = SpecResolver.Resolve(m, default, 0f);
            var up = SpecResolver.Resolve(m, new UpgradeState { Engine = 3, Impeller = 2, Drive = 1, Chute = 3 }, 0f);
            Assert.Equal(stock.PowerW * 1.36f, up.PowerW, 0);
            Assert.Equal(stock.ExitSpeed * 1.14f, up.ExitSpeed, 2);
            Assert.True(up.MaxGroundSpeed > stock.MaxGroundSpeed);
            Assert.True(up.ClogFactor < stock.ClogFactor);
            Assert.True(up.DeflectorMaxRad > stock.DeflectorMaxRad);
        }

        [Fact]
        public void Accessories_DriftCuttersShoesChains()
        {
            var two = SpecResolver.Resolve(MachineCatalog.Ridge26,
                new UpgradeState { Accessories = Accessory.DriftCutters | Accessory.PolySkidShoes | Accessory.TireChains }, 0f);
            var stock = SpecResolver.Resolve(MachineCatalog.Ridge26, default, 0f);
            Assert.Equal(stock.IntakeHeight * 1.3f, two.IntakeHeight, 3);
            Assert.True(two.GripMu > stock.GripMu);
            Assert.True(two.ResidualDepth > stock.ResidualDepth);
            var single = SpecResolver.Resolve(MachineCatalog.Squall22, new UpgradeState { Accessories = Accessory.PolySkidShoes }, 0f);
            Assert.False(single.GravelSafe); // shoes don't fit a single-stage
        }

        [Fact]
        public void OverdueService_CostsUpToFifteenPercentPower()
        {
            var m = MachineCatalog.Summit28;
            Assert.Equal(1f, SpecResolver.WearPowerFactor(m, m.ServiceIntervalH), 3);
            Assert.Equal(0.85f, SpecResolver.WearPowerFactor(m, m.ServiceIntervalH * 3f), 3);
            Assert.True(SpecResolver.Resolve(m, default, 80f).ClogFactor > SpecResolver.Resolve(m, default, 0f).ClogFactor);
        }

        [Fact]
        public void UpgradePrices_RiseWithLevel()
        {
            var m = MachineCatalog.Summit28;
            for (int l = 2; l <= UpgradeState.MaxLevel; l++)
                Assert.True(UpgradeTable.Price(m, UpgradeTrack.Engine, l) > UpgradeTable.Price(m, UpgradeTrack.Engine, l - 1));
            Assert.Equal(0f, UpgradeTable.Price(m, UpgradeTrack.Engine, 4), 3);
        }
    }
}
