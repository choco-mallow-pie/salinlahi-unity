using UnityEngine;
using UnityEngine.InputSystem;
using Salinlahi.Core;

namespace Salinlahi.Player
{
    /// Seated first-person camera (production default) with a compatible standing vantage.
    /// Look is smoothed and limited around the seat's forward. Directors and the match-shot
    /// system can blend in a cinematic override pose without fighting the player's look.
    [DefaultExecutionOrder(100)]
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig I { get; private set; }

        public Camera cam;
        public Transform seatAnchor;     // eye position + forward when seated (per room)
        public Transform standAnchor;    // eye position + forward when standing (per room)

        [Header("Limits (deg)")]
        public Vector2 seatedYaw = new Vector2(-78, 78);
        public Vector2 seatedPitch = new Vector2(-64, 32);
        public Vector2 standingYaw = new Vector2(-120, 120);
        public Vector2 standingPitch = new Vector2(-72, 42);
        [Header("Feel")]
        public float mouseDegPerCount = 0.075f;
        public float stickDegPerSec = 115f;
        public float lookLambda = 16f;

        float _yaw, _pitch, _tYaw, _tPitch;
        Vector3 _anchorPos; Quaternion _anchorRot;
        bool _hasAnchor;
        PoseTR _override; float _overrideW, _overrideTarget, _overrideLambda = 4f;
        float _fovOverride; float _fovW;
        bool _focusAssist; float _assistYaw, _assistPitch;
        public bool Standing => GameSettings.Data.standing;
        public float Yaw => _yaw;
        public float Pitch => _pitch;

        void Awake()
        {
            I = this;
            if (!cam) cam = GetComponentInChildren<Camera>();
            GameInput.Ensure();
        }

        public void SetAnchors(Transform seat, Transform stand, bool snap)
        {
            seatAnchor = seat;
            standAnchor = stand;
            var a = Standing && stand ? stand : seat;
            if (snap && a)
            {
                _anchorPos = a.position; _anchorRot = a.rotation;
                _hasAnchor = true;
            }
        }

        /// Point the view (relative to the anchor) immediately.
        public void SetLook(float yaw, float pitch, bool snap)
        {
            _tYaw = yaw; _tPitch = pitch;
            if (snap) { _yaw = yaw; _pitch = pitch; }
        }

        /// Smoothly turn toward a world point (keyboard focus, idle hint, opening "eyes lift").
        public void FocusOn(Vector3 world, bool snap = false)
        {
            var a = CurrentAnchor;
            if (!a) return;
            Vector3 local = Quaternion.Inverse(a.rotation) * (world - a.position);
            float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            var ylim = Standing ? standingYaw : seatedYaw;
            var plim = Standing ? standingPitch : seatedPitch;
            _tYaw = Mathf.Clamp(yaw, ylim.x, ylim.y);
            _tPitch = Mathf.Clamp(pitch, plim.x, plim.y);
            if (snap) { _yaw = _tYaw; _pitch = _tPitch; }
        }

        public Transform CurrentAnchor => Standing && standAnchor ? standAnchor : seatAnchor;

        /// Blend the camera toward a fixed world pose (weight 0..1) — match shots, cinematics.
        public void SetOverride(PoseTR pose, float weight)
        {
            _override = pose;
            _overrideW = Mathf.Clamp01(weight);
            _overrideTarget = _overrideW;
        }
        public void ReleaseOverride(float lambda = 4f) { _overrideTarget = 0; _overrideLambda = lambda; }
        public float OverrideWeight => _overrideW;
        public void SetFovOverride(float fov, float w) { _fovOverride = fov; _fovW = Mathf.Clamp01(w); }

        /// Pose the rig would have with no override (used by transitions to aim the release).
        public PoseTR RigPose()
        {
            var a = CurrentAnchor;
            if (!a) return PoseTR.Of(cam.transform);
            return new PoseTR(a.position, a.rotation * Quaternion.Euler(_pitch, _yaw, 0));
        }

        public void ToggleStance()
        {
            GameSettings.Mutate(d => d.standing = !d.standing);
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            var s = GameSettings.Data;
            if (!InputGate.LookBlocked && Time.timeScale > 0)
            {
                Vector2 d = Vector2.zero;
                if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
                    d += Mouse.current.delta.ReadValue() * mouseDegPerCount;
                if (Gamepad.current != null)
                    d += Gamepad.current.rightStick.ReadValue() * stickDegPerSec * dt;
                if (Keyboard.current != null)
                {
                    var k = Keyboard.current;
                    Vector2 kv = new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0),
                                             (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
                    d += kv * stickDegPerSec * 0.8f * dt;
                }
                d *= s.sensitivity;
                if (d.sqrMagnitude > 0) { _tYaw += d.x; _tPitch -= (s.invertY ? -d.y : d.y); }
            }
            var ylim = Standing ? standingYaw : seatedYaw;
            var plim = Standing ? standingPitch : seatedPitch;
            _tYaw = Mathf.Clamp(_tYaw, ylim.x, ylim.y);
            _tPitch = Mathf.Clamp(_tPitch, plim.x, plim.y);
            float lam = s.reducedMotion ? lookLambda * 1.6f : lookLambda;
            _yaw = Ease.Damp(_yaw, _tYaw, lam, dt);
            _pitch = Ease.Damp(_pitch, _tPitch, lam, dt);

            var a = CurrentAnchor;
            if (a)
            {
                if (!_hasAnchor) { _anchorPos = a.position; _anchorRot = a.rotation; _hasAnchor = true; }
                // stance changes glide rather than cut
                _anchorPos = Ease.Damp(_anchorPos, a.position, 5f, dt);
                _anchorRot = Ease.Damp(_anchorRot, a.rotation, 5f, dt);
            }
            Vector3 pos = _anchorPos;
            Quaternion rot = _anchorRot * Quaternion.Euler(_pitch, _yaw, 0);
            if (!s.reducedMotion)
            {
                float t = Time.time;
                pos += rot * new Vector3(0, Mathf.Sin(t * 1.55f) * 0.0018f, 0);
                rot *= Quaternion.Euler(Mathf.Sin(t * 1.55f + 0.6f) * 0.12f, Mathf.Sin(t * 0.37f) * 0.08f, 0);
            }
            _overrideW = Ease.Damp(_overrideW, _overrideTarget, _overrideLambda, dt);
            if (_overrideW > 0.0005f)
            {
                pos = Vector3.Lerp(pos, _override.pos, _overrideW);
                rot = Quaternion.Slerp(rot, _override.rot, _overrideW);
            }
            cam.transform.SetPositionAndRotation(pos, rot);
            float fov = s.fov;
            if (_fovW > 0) fov = Mathf.Lerp(fov, _fovOverride, _fovW);
            cam.fieldOfView = fov;
        }

        /// Force the override weight immediately (match-shot lock, title shot).
        public void ForceOverride(PoseTR pose, float weight)
        {
            _override = pose; _overrideW = weight; _overrideTarget = weight;
        }
    }
}
