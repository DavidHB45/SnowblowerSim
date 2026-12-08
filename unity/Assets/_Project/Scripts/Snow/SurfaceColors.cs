using UnityEngine;

namespace SnowSim.Snow
{
    /// <summary>
    /// Flat bare-ground colour per World.SurfaceType (sRGB), until S1 brings real materials.
    /// Baked into the surface mesh's vertex colours.
    /// </summary>
    public static class SurfaceColors
    {
        public static Color32 Bare(byte surfaceType)
        {
            switch (surfaceType)
            {
                case 1: return new Color32(46, 47, 50, 255);    // Asphalt
                case 2: return new Color32(150, 148, 142, 255); // Concrete
                case 3: return new Color32(128, 98, 84, 255);   // Pavers
                case 4: return new Color32(118, 110, 98, 255);  // Gravel
                case 5: return new Color32(74, 88, 52, 255);    // Lawn (dormant)
                case 6: return new Color32(60, 44, 34, 255);    // Bed (mulch)
                case 7: return new Color32(84, 66, 50, 255);    // Soil
                default: return new Color32(90, 90, 90, 255);   // None
            }
        }
    }
}
