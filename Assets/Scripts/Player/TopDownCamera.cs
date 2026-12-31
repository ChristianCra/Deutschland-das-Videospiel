using Deutschland.Core;
using Deutschland.Dialogue;
using Deutschland.UI;
using UnityEngine;

namespace Deutschland.Player
{
    /// <summary>Maus-Orbit mit stabilem Blickwinkel und gedämpfter Ausweichbewegung an Wänden.</summary>
    public class TopDownCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 16f, -11f);
        public float smoothTime = 0.15f;
        public float zoom = 1f;

        const float MouseDegreesPerPixel = 0.21f;
        const float Radius = 0.28f;
        readonly RaycastHit[] _hits = new RaycastHit[32];
        float _yaw, _desiredYaw, _pitch = 39f, _desiredPitch = 39f;
        float _wallPitch, _distance;
        Vector3 _followVelocity, _pivot;
        bool _initialized, _captured;
        CursorLockMode _previousLock;
        bool _previousVisibility;

        public Vector3 PlanarForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;

        void OnDisable() => ReleaseCursor();

        void OnApplicationFocus(bool focused)
        {
            if (!focused) ReleaseCursor();
        }

        void LateUpdate()
        {
            ReadOrbit();
            if (target == null) return;

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            float aimBlend = 1f - Mathf.Exp(-dt * 22f);
            _yaw = Mathf.LerpAngle(_yaw, _desiredYaw, aimBlend);
            _pitch = Mathf.Lerp(_pitch, _desiredPitch, aimBlend);

            var focus = target.position + Vector3.up * 0.62f;
            bool reset = !_initialized || (focus - _pivot).sqrMagnitude > 64f;
            if (reset)
            {
                _pivot = focus;
                _followVelocity = Vector3.zero;
                _initialized = true;
            }
            _pivot = Vector3.SmoothDamp(_pivot, focus, ref _followVelocity, smoothTime, Mathf.Infinity, dt);

            float desiredDistance = Mathf.Clamp(offset.magnitude * 0.48f * zoom * GameSettings.CameraDistance01, 4.5f, 25f);
            float openDistance = Clearance(_pivot, OrbitDirection(_yaw, _pitch), desiredDistance);
            float upPitch = Mathf.Min(81f, _pitch + 24f);
            float tilt = 0f;
            if (openDistance < desiredDistance - 0.15f)
            {
                float raisedDistance = Clearance(_pivot, OrbitDirection(_yaw, upPitch), desiredDistance);
                tilt = (upPitch - _pitch) * Mathf.InverseLerp(0.15f, 2f, raisedDistance - openDistance);
            }
            // Wände ändern Neigung und Abstand. Der von der Maus gewählte Kompasswinkel bleibt erhalten.
            _wallPitch = reset ? tilt : Mathf.Lerp(_wallPitch, tilt, 1f - Mathf.Exp(-dt * 9f));
            var direction = OrbitDirection(_yaw, _pitch + _wallPitch);
            float clear = Clearance(_pivot, direction, desiredDistance);
            // Etwas Spielraum zum Abbremsen. Die letzte Begrenzung hält die Linse vor der Wand.
            float safeDistance = Mathf.Min(desiredDistance, Mathf.Max(0.35f, clear - 0.6f));
            if (clear >= desiredDistance) safeDistance = desiredDistance;
            _distance = reset ? safeDistance : Mathf.Lerp(_distance, safeDistance, 1f - Mathf.Exp(-dt * 10f));
            _distance = Mathf.Min(_distance, clear);
            transform.SetPositionAndRotation(_pivot + direction * _distance, Quaternion.LookRotation(-direction, Vector3.up));
        }

        void ReadOrbit()
        {
            var game = GameManager.Instance;
            bool available = target != null && Application.isFocused && game != null &&
                !game.InCharacterSelect && !game.Paused && !InputReader.Typing &&
                (MenuSystem.Instance == null || !MenuSystem.Instance.IsOpen) &&
                (DialogueManager.Instance == null || !DialogueManager.Instance.BlocksInput) &&
                (MapScreen.Instance == null || !MapScreen.Instance.WantsPointer) &&
                FactionScreen.Instance?.IsOpen != true &&
                !(InputReader.MapPointerHeld && HUD.Instance?.HasPhotoPrompt == true);
            if (!available)
            {
                ReleaseCursor();
                return;
            }

            if (!_captured)
            {
                _previousLock = Cursor.lockState;
                _previousVisibility = Cursor.visible;
                _captured = true;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }

            var delta = InputReader.OrbitDelta;
            _desiredYaw = Mathf.Repeat(_desiredYaw + delta.x * MouseDegreesPerPixel, 360f);
            _desiredPitch = Mathf.Clamp(_desiredPitch - delta.y * MouseDegreesPerPixel, 9f, 79f);
        }

        void ReleaseCursor()
        {
            if (!_captured) return;
            _captured = false;
            Cursor.lockState = _previousLock;
            Cursor.visible = _previousVisibility;
        }

        static Vector3 OrbitDirection(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f) * Vector3.back;

        float Clearance(Vector3 pivot, Vector3 direction, float distance)
        {
            int count = Physics.SphereCastNonAlloc(pivot, Radius, direction, _hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float clear = distance;
            for (int i = 0; i < count; i++)
            {
                var hit = _hits[i];
                var part = hit.collider.transform;
                if (part.IsChildOf(target) || part.GetComponentInParent<Vehicles.Vehicle>() != null ||
                    part.GetComponentInParent<World.ParkedCarAppearance>() != null ||
                    part.GetComponentInParent<Npcs.NPC>() != null) continue;
                clear = Mathf.Min(clear, Mathf.Max(0.35f, hit.distance - 0.18f));
            }

            return clear;
        }
    }
}
