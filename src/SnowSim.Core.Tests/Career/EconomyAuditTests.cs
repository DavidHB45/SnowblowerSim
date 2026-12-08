using Xunit;

namespace SnowSim.Core.Tests.Career
{
    /// <summary>
    /// The difficulty audit: a sensible autopilot must be able to grow the company, but not
    /// so fast that the early game is skipped or the whole city is signed.
    /// </summary>
    public class EconomyAuditTests
    {
        [Theory]
        [InlineData(1UL)]
        [InlineData(2UL)]
        [InlineData(3UL)]
        public void FiveSeasons_ArePacedAndWinnable(ulong seed)
        {
            var a = new CareerAutopilot(seed);
            a.PlaySeason();
            Assert.InRange(a.Co.Tier, 1, 2);
            Assert.InRange(a.Co.ActiveClientCount, 8, 30);
            Assert.True(a.Co.Cash > 0f, $"cash {a.Co.Cash}");
            for (int y = 0; y < 4; y++) a.PlaySeason();
            Assert.True(a.Co.Tier >= 3, string.Join(" | ", a.Log));
            Assert.InRange(a.Co.ActiveClientCount, 40, (int)(0.6f * a.Co.City.LotCount));
            Assert.True(a.Co.Rep.Rating >= 4.0f);
            Assert.True(a.Co.Cash > 0f);
        }
    }
}
