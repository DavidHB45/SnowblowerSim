using UnityEngine;
using UnityEngine.Rendering;

namespace SnowSim.Levels
{
    /// <summary>
    /// SnowTest's day/night switch (N). Day: overcast sun and sky. Night (most storms, U0 R7): the
    /// sun goes down, the sky goes dark, and one 4000 K point light on a pole lights the driveway.
    /// </summary>
    public sealed class SnowTestLighting : MonoBehaviour
    {
        public const float PoleLightKelvin = 4000f;
        public static readonly Vector3 PoleBase = new Vector3(2.4f, 0f, -3f);
        public static readonly Vector3 LampPosition = new Vector3(0.9f, 4.5f, -3f);

        private static readonly Color DaySky = new Color(0.62f, 0.67f, 0.74f);
        private static readonly Color NightSky = new Color(0.012f, 0.014f, 0.024f);
        private static readonly Color DayAmbient = new Color(0.48f, 0.52f, 0.60f);
        private static readonly Color NightAmbient = new Color(0.025f, 0.03f, 0.05f);

        public Light Sun { get; private set; }
        public Light Lamp { get; private set; }
        public bool Night { get; private set; }
        private Camera _camera;

        public static SnowTestLighting Create(Transform parent, Light sun, Camera camera, float groundY)
        {
            var go = new GameObject("SnowTestLighting");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<SnowTestLighting>();
            l.Sun = sun;
            l._camera = camera;
            l.BuildPole(go.transform, groundY);
            l.SetNight(false);
            return l;
        }

        private void BuildPole(Transform parent, float groundY)
        {
            var pole = Primitive(PrimitiveType.Cylinder, parent, "Pole",
                new Vector3(PoleBase.x, groundY + 2.4f, PoleBase.z), new Vector3(0.12f, 2.4f, 0.12f));
            pole.GetComponent<Renderer>().material.color = new Color(0.2f, 0.2f, 0.2f);
            var arm = Primitive(PrimitiveType.Cube, parent, "Arm",
                new Vector3((PoleBase.x + LampPosition.x) * 0.5f, groundY + LampPosition.y + 0.15f, PoleBase.z),
                new Vector3(PoleBase.x - LampPosition.x + 0.1f, 0.08f, 0.08f));
            arm.GetComponent<Renderer>().material.color = new Color(0.2f, 0.2f, 0.2f);

            var lampGo = new GameObject("PoleLight");
            lampGo.transform.SetParent(parent, false);
            lampGo.transform.localPosition = new Vector3(LampPosition.x, groundY + LampPosition.y, LampPosition.z);
            Lamp = lampGo.AddComponent<Light>();
            Lamp.type = LightType.Point;
            Lamp.color = Mathf.CorrelatedColorTemperatureToRGB(PoleLightKelvin);
            Lamp.intensity = 30f;
            Lamp.range = 20f;
            Lamp.shadows = LightShadows.Soft;
        }

        private static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            return go;
        }

        public void Toggle() => SetNight(!Night);

        public void SetNight(bool night)
        {
            Night = night;
            if (Sun != null) Sun.enabled = !night;
            if (Lamp != null) Lamp.enabled = night;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = night ? NightAmbient : DayAmbient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = night ? 0.02f : 0.012f;
            RenderSettings.fogColor = night ? NightSky : DaySky;
            if (_camera != null)
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = night ? NightSky : DaySky;
            }
        }
    }
}
