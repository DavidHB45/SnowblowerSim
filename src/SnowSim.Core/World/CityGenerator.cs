using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    /// <summary>
    /// The whole service area from one seed: the starting street, more suburbs, a hillside
    /// neighborhood, main street and commercial properties, ordered by distance from the yard.
    /// </summary>
    public static class CityGenerator
    {
        public static City Generate(ulong seed, string name = "Pine Hollow")
        {
            var city = new City { Name = name, Seed = seed };
            ushort id = 1;
            var rng = Rng.Derive(seed, 1);
            city.Districts.Add(DistrictGenerator.Residential("Maple Heights", DistrictKind.Suburban, 8, 0.3f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Lakeside", DistrictKind.Suburban, 10, 1.8f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Ridgeview", DistrictKind.Hillside, 7, 3.5f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Downtown("Old Town", 9, 2.6f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Orchard Park", DistrictKind.Suburban, 12, 4.2f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Birchwood", DistrictKind.Suburban, 12, 3.0f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Fox Run", DistrictKind.Hillside, 8, 5.5f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Residential("Elm Grove", DistrictKind.Suburban, 14, 6.0f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Downtown("Station Square", 8, 4.8f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Commercial("Northgate", 5.0f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Commercial("Riverside", 6.5f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Commercial("Eastfield", 8.0f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Commercial("Westbrook", 7.2f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Commercial("Harbor Point", 9.0f, ref id, ref rng));
            city.Districts.Add(DistrictGenerator.Airport("Pine Hollow", 11.0f, ref id, ref rng));
            return city;
        }
    }
}
