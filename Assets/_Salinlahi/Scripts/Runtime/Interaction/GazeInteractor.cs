using System;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;
using Salinlahi.Hands;
using Salinlahi.Player;

namespace Salinlahi.Interaction
{
    /// Look-and-hold. The reticle rests on a prop; holding Act closes the ring over the hold
    /// duration (0.5 / 0.8 / 1.2 s). Letting go early opens the ring again and the hand withdraws:
    /// nothing is saved. A short tap gives the prop's own small touch. One action at a time, the
    /// button must be released between holds, and nothing starts during transitions or first-time cues.
    [DefaultExecutionOrder(120)]
    public class GazeInteractor : MonoBehaviour
    {
        public static GazeInteractor I { get; private set; }

        public Camera cam;
        public float maxDistance = 2.6f;
        public float assistDegrees = 3.2f;
        public LayerMask mask = ~0;
        public float tapMax = 0.28f;
        public float labelDelay = 0.5f;

        public Interactable Target { get; private set; }
        public float Progress { get; private set; }          // 0..1 ring
        public bool Holding { get; private set; }
        public float GazeTime { get; private set; }
        public bool LabelVisible => Target && GazeTime >= labelDelay;
        public RoomId ActiveRoom { get; set; }
        public float LastCompletedHold { get; private set; }
        public event Action<Interactable> Completed;

        bool _needRelease;
        float _pressTime;
        bool _pressed;
        Interactable _holdTarget;
        int _focusIndex = -1;
        readonly HashSet<Interactable> _gazeNotified = new HashSet<Interactable>();
        float _sinceCompleted;
        public float SinceCompleted => _sinceCompleted;

        void Awake() { I = this; GameInput.Ensure(); }

        public void ResetIdleTimer() => _sinceCompleted = 0;
        public void ForgetGaze(Interactable i) => _gazeNotified.Remove(i);
        public void ForgetAllGaze() => _gazeNotified.Clear();

        void Update()
        {
            if (!cam) return;
            float dt = Time.deltaTime;
            _sinceCompleted += dt;
            bool menu = InputGate.Has("menu") || Time.timeScale == 0;
            var t = menu ? null : Pick();
            if (t != Target)
            {
                if (Target) Target.SetFocused(false);
                Target = t;
                GazeTime = 0;
                if (Target) Target.SetFocused(true);
            }
            else if (Target)
            {
                float before = GazeTime;
                GazeTime += dt;
                if (before < labelDelay && GazeTime >= labelDelay && !_gazeNotified.Contains(Target))
                {
                    _gazeNotified.Add(Target);
                    GameEvents.RaiseGazed(Target.room, Target.id);
                    Target.OnGazeFirst?.Invoke();
                }
            }

            bool down = !menu && GameInput.Act.IsPressed();
            if (!down) _needRelease = false;

            if (down && !_pressed)
            {
                _pressed = true;
                _pressTime = 0;
                _holdTarget = Target;
            }
            if (_pressed) _pressTime += dt;

            bool canHold = _holdTarget && _holdTarget == Target && !_needRelease && !InputGate.HoldBlocked && _holdTarget.IsLive();
            if (down && canHold)
            {
                Holding = true;
                Progress += dt / Mathf.Max(0.2f, GameSettings.Data.holdSeconds);
                if (ArmsController.I && _holdTarget.Approach != null)
                    ArmsController.I.SetAnticipation(_holdTarget.rightHand, _holdTarget.Approach(), _holdTarget.approachPose, Mathf.Clamp01(Progress));
                if (Progress >= 1f)
                {
                    Progress = 1f;
                    var done = _holdTarget;
                    Holding = false;
                    _needRelease = true;
                    _pressed = false;
                    _holdTarget = null;
                    _sinceCompleted = 0;
                    LastCompletedHold = Time.time;
                    ArmsController.I?.ClearAnticipation();
                    GameEvents.RaiseHold(done.room, done.id, "Hold");
                    done.OnHold?.Invoke();
                    Completed?.Invoke(done);
                    Progress = 0f;
                }
            }
            else
            {
                if (Holding)
                {
                    // cancelled: ring opens, the hand withdraws, nothing is saved
                    Holding = false;
                    if (_holdTarget) GameEvents.RaiseCancel(_holdTarget.room, _holdTarget.id);
                    ArmsController.I?.ClearAnticipation();
                }
                Progress = Mathf.Max(0, Progress - dt * 3.5f);
            }

            if (!down && _pressed)
            {
                // released
                if (_pressTime <= tapMax && _holdTarget && _holdTarget == Target && !InputGate.Has("transition"))
                {
                    _holdTarget.OnTap?.Invoke();
                    GameEvents.RaiseTap(_holdTarget.room, _holdTarget.id);
                }
                _pressed = false;
                _holdTarget = null;
            }

            if (!menu && !InputGate.LookBlocked)
            {
                if (GameInput.FocusNext.WasPressedThisFrame()) CycleFocus(1);
                if (GameInput.FocusPrev.WasPressedThisFrame()) CycleFocus(-1);
            }
        }

        Interactable Pick()
        {
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            Interactable direct = null;
            if (Physics.Raycast(ray, out var hit, maxDistance, mask, QueryTriggerInteraction.Ignore))
            {
                direct = hit.collider.GetComponentInParent<Interactable>();
                if (direct && direct.room != ActiveRoom) direct = null;
            }
            if (direct) return direct;
            // angular assist toward nearby props (thin objects, small targets)
            Interactable best = null;
            float bestAng = assistDegrees;
            foreach (var i in Interactable.All)
            {
                if (!i || i.room != ActiveRoom || !i.isActiveAndEnabled) continue;
                Vector3 to = i.FocusPosition - ray.origin;
                if (to.magnitude > maxDistance) continue;
                float ang = Vector3.Angle(ray.direction, to);
                if (ang < bestAng)
                {
                    if (Physics.Raycast(ray.origin, to.normalized, out var h2, to.magnitude - 0.02f, mask, QueryTriggerInteraction.Ignore)
                        && h2.collider.GetComponentInParent<Interactable>() != i) continue;
                    bestAng = ang; best = i;
                }
            }
            return best;
        }

        /// Accessible focus: Tab / Q (or shoulder buttons) turn the view to the next usable prop.
        void CycleFocus(int dir)
        {
            var list = new List<Interactable>();
            foreach (var i in Interactable.All)
                if (i && i.room == ActiveRoom && i.isActiveAndEnabled && i.IsLive()) list.Add(i);
            if (list.Count == 0) return;
            var anchor = PlayerRig.I ? PlayerRig.I.CurrentAnchor : cam.transform;
            list.Sort((a, b) => Bearing(anchor, a.FocusPosition).CompareTo(Bearing(anchor, b.FocusPosition)));
            int cur = Target ? list.IndexOf(Target) : -1;
            _focusIndex = cur < 0 ? (dir > 0 ? 0 : list.Count - 1) : (cur + dir + list.Count) % list.Count;
            PlayerRig.I?.FocusOn(list[_focusIndex].FocusPosition);
        }

        static float Bearing(Transform a, Vector3 p)
        {
            Vector3 l = Quaternion.Inverse(a.rotation) * (p - a.position);
            return Mathf.Atan2(l.x, l.z);
        }
    }
}
