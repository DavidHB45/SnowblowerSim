using SnowSim.Core.Maths;
using SnowSim.Core.World;

namespace SnowSim.Core.Gameplay
{
    /// <summary>Market prices. Tuning data in 2020s US dollars.</summary>
    public static class Pricing
    {
        public const float ExpectedPushesPerSeason = 14f;
        public const float SeasonalDiscount = 0.85f;

        /// <summary>Area (m²) the client expects cleared, estimated from the lot.</summary>
        public static float EstimateArea(Lot lot, ServicePackage p)
        {
            switch (lot.Kind)
            {
                case LotKind.Storefront:
                    return lot.Bounds.Half.x * 2f * 2.7f;
                case LotKind.Commercial:
                    return lot.DrivewayLength * (lot.Bounds.Half.x * 2f - 4f) + 3f * (lot.Bounds.Half.x * 2f - 4f);
            }
            float a = lot.DrivewayWidth * (lot.DrivewayLength + 0.5f);
            if (p == ServicePackage.DrivewayAndWalks || p == ServicePackage.Full) a += lot.WalkWidth * 9f + 2f;
            if (p == ServicePackage.Full) a += 1.5f * lot.Bounds.Half.x * 2f + (lot.HasSidePath ? 9f : 0f);
            return a;
        }

        /// <summary>Going rate for one push at normal depth.</summary>
        public static float MarketPerPush(Lot lot, ServicePackage p)
        {
            float area = EstimateArea(lot, p);
            float tier = lot.ValueTier == 1 ? 0.9f : lot.ValueTier == 3 ? 1.2f : 1f;
            float price = lot.Kind switch
            {
                LotKind.Storefront => 40f + 1.2f * area,
                LotKind.Commercial => 150f + 0.12f * area,
                _ => 30f + 0.55f * area,
            };
            return Round(price * tier);
        }

        /// <summary>Surcharge multiplier for deep storms (per-push clients only).</summary>
        public static float DepthSurcharge(float depthCm) => depthCm > 30f ? 1.6f : depthCm > 15f ? 1.25f : 1f;

        public static float MarketSeasonal(Lot lot, ServicePackage p) =>
            Round(MarketPerPush(lot, p) * ExpectedPushesPerSeason * SeasonalDiscount, 25f);

        /// <summary>Chance a prospect signs at `price` given the going rate and your reputation.</summary>
        public static float AcceptChance(float price, float market, float reputation)
        {
            float ratio = price / M.Max(market, 1f);
            float z = -8f * (ratio - 1f) + 1.6f * (reputation - 4f) + 0.6f;
            return 1f / (1f + M.Exp(-z));
        }

        public static float Round(float v, float step = 5f) => (float)System.Math.Round(v / step) * step;
    }
}
