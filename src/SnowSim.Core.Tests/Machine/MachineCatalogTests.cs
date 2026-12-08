using System.Linq;
using SnowSim.Core.Data;
using SnowSim.Core.Machine;
using Xunit;

namespace SnowSim.Core.Tests.Machine
{
    public class MachineCatalogTests
    {
        [Fact]
        public void Catalog_IsDavesRoster_InOrder_WithPublishedSpecs()
        {
            var all = MachineCatalog.All;
            Assert.Equal(MachineRoster.All.Count, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                var r = MachineRoster.All[i];
                Assert.Equal(r.Id, all[i].Id);
                Assert.Equal(r.Class, all[i].Class);
                Assert.Equal(r.Drive, all[i].Drive);
                Assert.Equal(r.ClearingWidth, all[i].ClearingWidth, 3);
                if (r.IntakeHeight.HasValue) Assert.Equal(r.IntakeHeight.Value, all[i].IntakeHeight, 3);
                if (i > 0)
                {
                    Assert.True(all[i].Price > all[i - 1].Price, all[i].Id);
                    Assert.True(all[i].UnlockTier >= all[i - 1].UnlockTier, all[i].Id);
                }
            }
        }

        [Fact]
        public void Throws_AreEightyPercentOfPublishedMax()
        {
            foreach (var m in MachineCatalog.All)
            {
                var pub = m.Roster!.ThrowDistance;
                if (!pub.HasValue) continue;
                float r = SnowSim.Core.Throw.ThrowModel.NominalRange(SpecResolver.Resolve(m, default, 0f), 150f, -6f, 45f * SnowSim.Core.Maths.M.Deg2Rad);
                Assert.InRange(r, 0.72f * pub.Value, 0.88f * pub.Value);
            }
        }

        [Fact]
        public void Starter_IsTheCordedWestinghouse_MatchingP0Geometry()
        {
            Assert.Same(MachineCatalog.WSnow18D, MachineCatalog.Starter);
            Assert.Equal(MachineRoster.Starter.Id, MachineCatalog.Starter.Id);
            Assert.Equal(BlowerGeometry.WSnow18D.HousingWidth, MachineCatalog.Starter.ClearingWidth, 3);
            Assert.Equal(BlowerGeometry.WSnow18D.HousingHeight, MachineCatalog.Starter.IntakeHeight, 3);
            Assert.True(MachineCatalog.Starter.Electric);
            Assert.Equal(MachineCatalog.Toro38475, MachineCatalog.Find("toro-38475"));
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
            Assert.True(MachineCatalog.Toro39961.OverallWidth < gate);
            Assert.True(MachineCatalog.HondaHsm1336i.OverallWidth > gate);
            Assert.True(MachineCatalog.Mammoth36.OverallWidth > gate);
        }
    }

    public class SpecResolverTests
    {
        [Fact]
        public void Upgrades_ChangeTheRightNumbers()
        {
            var m = MachineCatalog.Ariens920036;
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
            var two = SpecResolver.Resolve(MachineCatalog.Toro39961,
                new UpgradeState { Accessories = Accessory.DriftCutters | Accessory.PolySkidShoes | Accessory.TireChains }, 0f);
            var stock = SpecResolver.Resolve(MachineCatalog.Toro39961, default, 0f);
            Assert.Equal(stock.IntakeHeight * 1.3f, two.IntakeHeight, 3);
            Assert.True(two.GripMu > stock.GripMu);
            Assert.True(two.ResidualDepth > stock.ResidualDepth);
            var single = SpecResolver.Resolve(MachineCatalog.Toro38475, new UpgradeState { Accessories = Accessory.PolySkidShoes }, 0f);
            Assert.False(single.GravelSafe); // shoes don't fit a single-stage
        }

        [Fact]
        public void OverdueService_CostsUpToFifteenPercentPower()
        {
            var m = MachineCatalog.Toro39961;
            Assert.Equal(1f, SpecResolver.WearPowerFactor(m, m.ServiceIntervalH), 3);
            Assert.Equal(0.85f, SpecResolver.WearPowerFactor(m, m.ServiceIntervalH * 3f), 3);
            Assert.True(SpecResolver.Resolve(m, default, 80f).ClogFactor > SpecResolver.Resolve(m, default, 0f).ClogFactor);
        }

        [Fact]
        public void UpgradePrices_RiseWithLevel()
        {
            var m = MachineCatalog.Toro39961;
            for (int l = 2; l <= UpgradeState.MaxLevel; l++)
                Assert.True(UpgradeTable.Price(m, UpgradeTrack.Engine, l) > UpgradeTable.Price(m, UpgradeTrack.Engine, l - 1));
            Assert.Equal(0f, UpgradeTable.Price(m, UpgradeTrack.Engine, 4), 3);
        }
    }
}
