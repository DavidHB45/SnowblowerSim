using UnityEngine;

namespace SnowSim.Snow
{
    /// <summary>
    /// Falling snow you can see: a ParticleSystem built entirely in C#, emitting in a box above
    /// the camera. Rate follows the storm's precipitation, flakes drift with the wind. Decoration
    /// only: the snow that lands on the grid comes from the sim (SnowfallKernel).
    /// </summary>
    public sealed class Snowfall : MonoBehaviour
    {
        public const string ShaderName = "SnowSim/SnowFlake";
        /// <summary>Flakes per second per mm/h of water equivalent.</summary>
        public const float FlakesPerMmH = 900f;
        public const float FallSpeed = 1.0f;     // m/s, typical dry snowflake
        public const float BoxSize = 36f;        // m, square around the camera
        public const float BoxHeight = 10f;      // m above the camera

        private SnowWorld _world;
        private ParticleSystem _ps;
        public ParticleSystem Particles => _ps;

        public static Snowfall Create(Transform parent, SnowWorld world)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Snowfall>();
            s._world = world;
            s._ps = Build(go);
            return s;
        }

        private static ParticleSystem Build(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = 14f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.maxParticles = 12000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(BoxSize, 0.5f, BoxSize);
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); // all three axes in TwoConstants mode
            vel.y = new ParticleSystem.MinMaxCurve(-FallSpeed * 1.2f, -FallSpeed * 0.8f);
            vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var shader = Shader.Find(ShaderName);
            if (shader != null) r.sharedMaterial = new Material(shader) { name = "SnowFlake (code)", hideFlags = HideFlags.DontSave };
            else Debug.LogError($"[Snowfall] Shader '{ShaderName}' not found.");
            ps.Play();
            return ps;
        }

        private void LateUpdate()
        {
            if (_world == null || _ps == null) return;
            var cam = Camera.main;
            if (cam != null)
            {
                var p = cam.transform.position;
                transform.position = new Vector3(p.x, p.y + BoxHeight, p.z);
            }
            var f = _world.LastFrame;
            float mmH = _world.Storm != null ? _world.Storm.PrecipRate(_world.Schedule.Hours) : 0f;
            var emission = _ps.emission;
            emission.rateOverTime = mmH * FlakesPerMmH;
            var vel = _ps.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(f.Wind.x * 0.7f, f.Wind.x * 1.0f);
            vel.z = new ParticleSystem.MinMaxCurve(f.Wind.y * 0.7f, f.Wind.y * 1.0f);
        }
    }
}
