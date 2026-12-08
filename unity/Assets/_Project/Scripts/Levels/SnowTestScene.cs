using SnowSim.Core.App;
using SnowSim.CoreRuntime;
using SnowSim.Snow;
using UnityEngine;

namespace SnowSim.Levels
{
    /// <summary>
    /// SnowTest mode (-mode=SnowTest, or F9): a 20 × 20 m yard where snow falls, settles, drifts
    /// behind a car and slumps from dropped piles. Registered with Bootstrap at load (R4).
    /// </summary>
    public static class SnowTestScene
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => Bootstrap.Register(AppMode.SnowTest, root => Build(root));

        /// <summary>Build the whole SnowTest scene under `root`. Returns its SnowWorld.</summary>
        public static SnowWorld Build(Transform root)
        {
            var sun = BootstrapScene.CreateSun(root);
            sun.intensity = 0.9f;
            sun.transform.rotation = Quaternion.Euler(38f, -40f, 0f);

            var grid = SnowTestYard.BuildGrid();
            var world = SnowWorld.Create(root, grid, SnowTestYard.TestStorm());
            world.LoopStorm = true;
            SnowSurfaceTexture.Attach(world);
            SnowSurfaceMesh.Build(root, grid, SceneLayers.Environment);
            SnowTestYard.BuildCar(root, grid);

            var orbit = OrbitCamera.Create(root, new Vector3(0f, 0.6f, -1f));
            var lighting = SnowTestLighting.Create(root, sun, orbit.Camera, SnowTestYard.CurbHeight);
            Snowfall.Create(root, world);
            SnowTestControls.Attach(world, lighting);
            return world;
        }
    }
}
