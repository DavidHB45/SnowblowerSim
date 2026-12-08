using System.Collections.Generic;
using SnowSim.Core.Machine;
using SnowSim.Core.Maths;

namespace SnowSim.Core.World
{
    public enum DistrictKind : byte { Suburban, Hillside, Downtown, Commercial, Airport }
    public enum LotKind : byte { Residential, Storefront, Commercial }

    public struct HazardPlacement
    {
        public Float2 Position;
        public HazardKind Kind;
    }

    /// <summary>A property a client could hire you for.</summary>
    public sealed class Lot
    {
        public ushort Id;
        public LotKind Kind;
        public string Address = "";
        public OrientedRect Bounds;
        /// <summary>+1: lot is on the +Y side of its street; -1: on the -Y side.</summary>
        public int StreetSide;
        public float DrivewayWidth;
        public float DrivewayLength;
        /// <summary>Driveway grade (rise/run); hillside lots climb from the street.</summary>
        public float DrivewayGrade;
        public SurfaceType DrivewaySurface;
        public bool HasCar;
        /// <summary>Narrowest walkway on the front walk (m).</summary>
        public float WalkWidth;
        public bool HasSidePath;
        /// <summary>Clear width of the side gate on the path to the back door (m).</summary>
        public float GateWidth;
        /// <summary>1 = modest, 2 = typical, 3 = upscale: sets price and expectations.</summary>
        public int ValueTier;
        public Float2 DoorPosition;
        /// <summary>Rival company serving this property now (-1 = nobody / the player).</summary>
        public sbyte Incumbent = -1;
        public readonly List<HazardPlacement> Hazards = new List<HazardPlacement>();
    }

    /// <summary>One neighborhood: a street (or lot) with its properties, in district-local meters.</summary>
    public sealed class District
    {
        public string Name = "";
        public DistrictKind Kind;
        /// <summary>Driving distance from the company yard (km).</summary>
        public float DistanceKm;
        public OrientedRect Bounds;
        public readonly List<Feature> Features = new List<Feature>();
        public readonly List<Lot> Lots = new List<Lot>();
        /// <summary>Street carriageways the city plows (windrows land along their edges).</summary>
        public readonly List<OrientedRect> Streets = new List<OrientedRect>();

        public Lot? FindLot(ushort id)
        {
            foreach (var l in Lots) if (l.Id == id) return l;
            return null;
        }
    }

    public sealed class City
    {
        public string Name = "";
        public ulong Seed;
        public readonly List<District> Districts = new List<District>();

        public int LotCount
        {
            get { int n = 0; foreach (var d in Districts) n += d.Lots.Count; return n; }
        }
    }
}
