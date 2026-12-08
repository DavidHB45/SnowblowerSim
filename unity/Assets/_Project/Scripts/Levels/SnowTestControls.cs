using SnowSim.Core.Maths;
using SnowSim.Core.Snow;
using SnowSim.Snow;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SnowSim.Levels
{
    /// <summary>
    /// SnowTest debug keys: P drops a 1 m pile of snow at the cursor's ground point (watch it
    /// slump), [ / ] step the game-clock speed, O toggles the overlay, N toggles night.
    /// Grid edits go through SnowWorld.OnMainThreadTick, never straight from Update (R2).
    /// </summary>
    public sealed class SnowTestControls : MonoBehaviour
    {
        public const float PileHeight = 1f, PileRadius = 0.5f, PileDensity = 300f;

        private SnowWorld _world;
        private SnowTestLighting _lighting;
        private bool _overlay = true;
        private bool _hasPile;
        private Float2 _pileAt;
        private double _massKg;
        private float _massAge = 99f, _fps;

        public static SnowTestControls Attach(SnowWorld world, SnowTestLighting lighting)
        {
            var c = world.gameObject.AddComponent<SnowTestControls>();
            c._world = world;
            c._lighting = lighting;
            world.OnMainThreadTick += c.OnTick;
            return c;
        }

        private void OnDestroy()
        {
            if (_world != null) _world.OnMainThreadTick -= OnTick;
        }

        private void OnTick(float realDt, float gameDt)
        {
            if (!_hasPile) return;
            _hasPile = false;
            SnowPiles.DropColumn(_world.MainThreadGrid, _pileAt, PileHeight, PileRadius, PileDensity);
        }

        private void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.pKey.wasPressedThisFrame) QueuePileAtCursor();
            if (kb.leftBracketKey.wasPressedThisFrame) _world.Clock.StepScale(-1);
            if (kb.rightBracketKey.wasPressedThisFrame) _world.Clock.StepScale(+1);
            if (kb.oKey.wasPressedThisFrame) _overlay = !_overlay;
            if (kb.nKey.wasPressedThisFrame && _lighting != null) _lighting.Toggle();
#endif
        }

        private void QueuePileAtCursor()
        {
#if ENABLE_INPUT_SYSTEM
            var cam = Camera.main;
            if (cam == null || Mouse.current == null) return;
            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            // Jobs may be running: read the grid only after they complete (it's a debug key).
            _world.CompleteJobs();
            var o = new Float3(ray.origin.x, ray.origin.y, ray.origin.z);
            var d = new Float3(ray.direction.x, ray.direction.y, ray.direction.z);
            if (!GridRaycast.Raycast(_world.MainThreadGrid, o, d, 120f, out var hit)) return;
            _pileAt = new Float2(hit.x, hit.z);
            _hasPile = true;
#endif
        }

        private void OnGUI()
        {
            if (!_overlay || _world == null) return;
            _massAge += Time.unscaledDeltaTime;
            if (_massAge > 0.5f && !_world.JobsPending) { _massKg = _world.MainThreadGrid.TotalMass(); _massAge = 0f; }
            var s = _world.Storm;
            float h = _world.Schedule != null ? _world.Schedule.Hours : 0f;
            var c = _world.Conditions;
            string text =
                $"SnowTest  {_fps:F0} fps\n" +
                $"storm {(s != null ? s.Type.ToString() : "none")}  {(int)h}:{(int)((h % 1f) * 60f):00} h  x{_world.Clock.Scale:F0}\n" +
                $"precip {(s != null ? s.PrecipRate(h) : 0f):F1} mm/h  air {c.AirTempC:F1} °C  wind {Float2.Length(c.Wind):F1} m/s\n" +
                $"snow mass {_massKg:F0} kg  plow passes {_world.PlowPassesDone}\n" +
                "[P] pile  [ / ] speed  [O] overlay  [N] night  [F9] mode";
            GUI.Box(new Rect(10, 10, 380, 96), GUIContent.none);
            GUI.Label(new Rect(18, 14, 370, 92), text);
        }
    }
}
