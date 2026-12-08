using SnowSim.Core.Gameplay;
using SnowSim.Core.Maths;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using Xunit;

namespace SnowSim.Core.Tests.Gameplay
{
    public class PricingGradingTests
    {
        private static Lot House(float width, float length, int tier = 2) => new Lot
        {
            Kind = LotKind.Residential, DrivewayWidth = width, DrivewayLength = length, WalkWidth = 1f, ValueTier = tier,
            Bounds = OrientedRect.FromMinMax(0f, 0f, 18f, 34f), HasSidePath = true,
        };

        [Fact]
        public void ResidentialPrices_InRealRange_AndScaleWithWork()
        {
            float single = Pricing.MarketPerPush(House(3f, 11f), ServicePackage.Driveway);
            float dbl = Pricing.MarketPerPush(House(6f, 10f), ServicePackage.Driveway);
            float full = Pricing.MarketPerPush(House(6f, 10f), ServicePackage.Full);
            Assert.InRange(single, 40f, 75f);
            Assert.True(dbl > single && full > dbl);
            Assert.InRange(full, 70f, 150f);
            Assert.True(Pricing.MarketPerPush(House(3f, 11f, 3), ServicePackage.Driveway) > single);
            Assert.InRange(Pricing.MarketSeasonal(House(3f, 11f), ServicePackage.Driveway), 10f * single, 13f * single);
        }

        [Fact]
        public void AcceptChance_PriceAndReputation()
        {
            Assert.InRange(Pricing.AcceptChance(50f, 50f, 4f), 0.55f, 0.75f);
            Assert.True(Pricing.AcceptChance(65f, 50f, 4f) < 0.2f);
            Assert.True(Pricing.AcceptChance(50f, 50f, 4.8f) > Pricing.AcceptChance(50f, 50f, 4f) + 0.15f);
        }

        private static Client PerPush(float price = 50f) => new Client { PricePerPush = price, Contract = ContractType.PerPush, Pickiness = 0.5f, ValueTier = 2 };

        private static JobMeasure Clean(float coverage = 1f) => new JobMeasure
        {
            MustClearCells = 1000, ClearedCells = (int)(1000 * coverage), BareCells = (int)(900 * coverage), ApronCells = 40, ApronCleared = 40,
        };

        [Fact]
        public void PerfectJob_FiveStars_FullPay()
        {
            var rng = new Rng(1);
            var g = Grading.Grade(Clean(), PerPush(), 10f, ref rng);
            Assert.Equal(5f, g.Stars, 2);
            Assert.Equal(50f, g.Pay, 1);
        }

        [Fact]
        public void Deductions_Coverage_Lateness_Windrow_Street_Damage()
        {
            var rng = new Rng(1);
            Assert.InRange(Grading.Grade(Clean(0.85f), PerPush(), 10f, ref rng).Stars, 3f, 4f);
            var late = Clean(); late.MinutesLate = 90f;
            Assert.Equal(3f, Grading.Grade(late, PerPush(), 10f, ref rng).Stars, 2);
            var ridge = Clean(); ridge.ApronCleared = 10;
            Assert.Equal(4f, Grading.Grade(ridge, PerPush(), 10f, ref rng).Stars, 2);
            var road = Clean(); road.StreetKg = 300f;
            var g = Grading.Grade(road, PerPush(), 10f, ref rng);
            Assert.Equal(Grading.StreetFine, g.Fines, 1);
            var stone = Clean(); stone.DamageHits = 1;
            g = Grading.Grade(stone, PerPush(), 10f, ref rng);
            Assert.True(g.DamageClaims > 0f && g.Stars <= 3f);
            var buried = Clean(); buried.OnCarsKg = 40f;
            Assert.Equal(4f, Grading.Grade(buried, PerPush(), 10f, ref rng).Stars, 2);
        }

        [Fact]
        public void TerribleJob_NoPay_DeepStorm_Surcharge_Seasonal_PaidMonthly()
        {
            var rng = new Rng(2);
            Assert.Equal(0f, Grading.Grade(Clean(0.3f), PerPush(), 10f, ref rng).Pay, 2);
            Assert.Equal(62f, Grading.Grade(Clean(), PerPush(), 20f, ref rng).Pay, 0);
            var seasonal = new Client { Contract = ContractType.Seasonal, SeasonalPrice = 600f };
            Assert.Equal(0f, Grading.Grade(Clean(), seasonal, 10f, ref rng).Pay, 2);
            var shop = new Client { Contract = ContractType.Commercial, PricePerPush = 400f };
            var late = Clean(); late.MinutesLate = 20f;
            Assert.Equal(300f, Grading.Grade(late, shop, 10f, ref rng).Pay, 0);
        }

        [Fact]
        public void CoverageStars_Monotonic()
        {
            float prev = -1f;
            for (float c = 0f; c <= 1.0001f; c += 0.01f)
            {
                float s = Grading.CoverageStars(c);
                Assert.True(s >= prev - 1e-4f);
                prev = s;
            }
        }

        [Fact]
        public void Deadlines_NextMorningAfterTheSnowStops()
        {
            var overnight = new Storm { StartClock = 22f, DurationH = 8f };
            Assert.Equal(9f, Jobs.DeadlineHours(overnight, 7f), 3);
            var morning = new Storm { StartClock = 2f, DurationH = 6f };
            Assert.Equal(29f, Jobs.DeadlineHours(morning, 7f), 3);
            Assert.Equal("06:30", Jobs.Clock(overnight, 8.5f));
        }

        [Fact]
        public void Reputation_FollowsRecentWork()
        {
            var r = Reputation.Starting;
            for (int i = 0; i < 40; i++) r.Add(5f);
            Assert.True(r.Rating > 4.9f);
            for (int i = 0; i < 10; i++) r.Add(2f);
            Assert.True(r.Rating < 4f);
        }

        [Fact]
        public void BadJobs_LoseClients_GoodJobs_KeepThem()
        {
            int lostBad = 0, lostGood = 0;
            for (ulong s = 0; s < 200; s++)
            {
                var rng = new Rng(s);
                if (ClientDynamics.AfterJob(PerPush(), new JobGrade { Stars = 1f }, 1f, ref rng)) lostBad++;
                if (ClientDynamics.AfterJob(PerPush(), new JobGrade { Stars = 5f }, 1f, ref rng)) lostGood++;
            }
            Assert.InRange(lostBad, 60, 140);
            Assert.Equal(0, lostGood);
        }
    }
}
