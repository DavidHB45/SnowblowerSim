using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Core.Weather;
using SnowSim.Core.World;
using UnityEngine;

namespace SnowSim.Levels
{
    /// <summary>
    /// SnowTest's 20 × 20 m yard, in world metres (grid origin −10, −10): a street along the south
    /// edge, a 15 cm curb, an asphalt driveway running north on a 2% grade, lawn either side with
    /// the east lawn rising gently, a parked car on the driveway (solid cells + a grey box), 10 cm
    /// of starting snow, and a looping test storm with wind blowing mostly toward +X.
    /// </summary>
    public static class SnowTestYard
    {
        public const int Cells = 200;
        public const float Origin = -10f;
        public const float CurbZ = -7.5f, CurbDepth = 0.2f, CurbHeight = 0.15f;
        public const float DriveHalfWidth = 1.6f;
        public static readonly Rect Car = new Rect(-0.9f, 1.0f, 1.8f, 4.5f); // x, z, width, length
        public const float CarHeight = 1.45f;

        public static SnowGrid BuildGrid()
        {
            var g = new SnowGrid(Cells, Cells, SnowGrid.DefaultCellSize, new Float2(Origin, Origin));
            for (int y = 0; y < Cells; y++)
            for (int x = 0; x < Cells; x++)
            {
                var c = g.CellCenter(x, y);
                int i = g.Index(x, y);
                Paint(g, i, c.x, c.y);
            }
            g.FillUniform(0.10f, 110f);
            return g;
        }

        private static void Paint(SnowGrid g, int i, float wx, float wz)
        {
            if (wz < CurbZ)
            {
                g.Ground[i] = 0f;
                g.Surface[i] = (byte)SurfaceType.Asphalt;
                g.Feature[i] = (byte)FeatureKind.Street;
                return;
            }
            if (wz < CurbZ + CurbDepth)
            {
                g.Ground[i] = CurbHeight;
                g.Surface[i] = (byte)SurfaceType.Concrete;
                g.Feature[i] = (byte)FeatureKind.Curb;
                return;
            }
            float up = wz - (CurbZ + CurbDepth);
            bool drive = Mathf.Abs(wx) <= DriveHalfWidth;
            g.Ground[i] = CurbHeight + 0.02f * up + (wx > DriveHalfWidth + 0.5f ? 0.06f * (wx - DriveHalfWidth - 0.5f) : 0f);
            g.Surface[i] = (byte)(drive ? SurfaceType.Asphalt : SurfaceType.Lawn);
            g.Feature[i] = (byte)(drive ? FeatureKind.Driveway : FeatureKind.Lawn);
            if (Car.Contains(new Vector2(wx, wz)))
            {
                g.Solid[i] = 1;
                g.Feature[i] = (byte)FeatureKind.Car;
            }
        }

        /// <summary>The car's grey box, standing on the driveway over its solid cells.</summary>
        public static GameObject BuildCar(Transform parent, SnowGrid g)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Car";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            // Solid cells start with no snow, so the surface under the car is its ground.
            GridRaycast.SurfaceAt(g, Car.center.x, Car.center.y, out float ground);
            go.transform.localPosition = new Vector3(Car.center.x, ground + CarHeight * 0.5f, Car.center.y);
            go.transform.localScale = new Vector3(Car.width, CarHeight, Car.height);
            var r = go.GetComponent<Renderer>();
            r.material.color = new Color(0.32f, 0.34f, 0.38f);
            return go;
        }

        /// <summary>A six-hour moderate storm, −7 → −3 °C, 8 m/s wind toward east-north-east.</summary>
        public static Storm TestStorm() => new Storm
        {
            Id = 7, Type = StormType.Moderate, DurationH = 6f, TotalSweMm = 20f,
            TempStartC = -7f, TempEndC = -3f, WindSpeed = 8f, WindToward = 1.35f,
        };
    }
}
