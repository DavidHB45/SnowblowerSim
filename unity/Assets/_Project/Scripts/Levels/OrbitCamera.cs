using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SnowSim.Levels
{
    /// <summary>
    /// A simple mouse orbit camera for test scenes: drag with the right (or left) button to orbit,
    /// scroll to zoom. U2's CameraRig replaces it in play modes.
    /// </summary>
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Vector3 Target = new Vector3(0f, 0.5f, 0f);
        public float Yaw = 35f, Pitch = 28f, Distance = 16f;
        public const float MinDistance = 2f, MaxDistance = 45f;

        public Camera Camera { get; private set; }

        public static OrbitCamera Create(Transform parent, Vector3 target)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 250f;
            cam.fieldOfView = 55f;
            var orbit = go.AddComponent<OrbitCamera>();
            orbit.Camera = cam;
            orbit.Target = target;
            orbit.Apply();
            return orbit;
        }

        private void LateUpdate()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed || mouse.leftButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    Yaw += d.x * 0.25f;
                    Pitch = Mathf.Clamp(Pitch - d.y * 0.2f, 3f, 85f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    Distance = Mathf.Clamp(Distance * (scroll > 0f ? 0.9f : 1.1f), MinDistance, MaxDistance);
            }
#endif
            Apply();
        }

        private void Apply()
        {
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.SetPositionAndRotation(Target - rot * Vector3.forward * Distance, rot);
        }
    }
}
