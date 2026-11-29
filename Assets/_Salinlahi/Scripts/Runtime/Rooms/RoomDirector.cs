using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;
using Salinlahi.Hands;
using Salinlahi.Interaction;
using Salinlahi.Audio;
using Salinlahi.Player;

namespace Salinlahi.Rooms
{
    /// Base for the three rooms. Binds props by name, runs one physical action at a time (input
    /// is gated while a hand moves), writes state on completion, owns the idle hint and lighting.
    public abstract class RoomDirector : MonoBehaviour
    {
        public RoomId id;
        public Transform seatEye, standEye;
        public string hintKey;              // T04 / T05 / T06
        public string cardKey;              // T01 / T02 / T03

        protected ArmsController Arms => ArmsController.I;
        protected AudioDirector Snd => AudioDirector.I;
        protected GameState S => GameStore.State;
        protected readonly Dictionary<string, Interactable> props = new Dictionary<string, Interactable>();
        readonly Dictionary<string, Transform> _cache = new Dictionary<string, Transform>();

        public bool Busy { get; private set; }
        public bool Active { get; private set; }
        bool _hintShown;
        float _visitTime;

        public static event Action<string> HintRequested;   // UI shows the idle hint caption
        public static event Action<string, float> CardRequested; // location card key, seconds

        protected virtual void Awake() { }

        // ------------------------------------------------------------------ lookup
        public Transform T(string objName)
        {
            if (_cache.TryGetValue(objName, out var t) && t) return t;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
                if (tr.name == objName) { _cache[objName] = tr; return tr; }
            Debug.LogWarning($"[{id}] missing object {objName}");
            return null;
        }

        protected Interactable Bind(string objName, string propId, string labelKey, bool rightHand,
                                    Func<bool> live, Action hold, Action tap = null, Func<PoseTR> approach = null,
                                    HandPose? approachPose = null)
        {
            var tr = T(objName);
            if (!tr) return null;
            var it = tr.GetComponent<Interactable>();
            if (!it) it = tr.gameObject.AddComponent<Interactable>();
            it.id = propId; it.room = id; it.labelKey = labelKey; it.rightHand = rightHand;
            it.IsLive = () => Active && !Busy && live();
            it.OnHold = () => { if (Active && !Busy) hold(); };
            it.OnTap = tap;
            it.Approach = approach;
            if (approachPose.HasValue) it.approachPose = approachPose.Value;
            props[propId] = it;
            return it;
        }

        // ------------------------------------------------------------------ lifecycle
        public virtual void OnEnter(bool firstVisit)
        {
            Active = true;
            _hintShown = false;
            _visitTime = 0;
            if (GazeInteractor.I) { GazeInteractor.I.ActiveRoom = id; GazeInteractor.I.ResetIdleTimer(); GazeInteractor.I.ForgetAllGaze(); }
            PlaceIdleHands(true);
        }

        public virtual void OnExit() { Active = false; }

        /// Make every prop, light and sound reflect saved state (load, revisit, restart).
        public abstract void ApplyState();

        /// Where the idle hands rest in this room.
        public abstract void PlaceIdleHands(bool snap);

        /// Props the idle hint should swell on.
        protected abstract IEnumerable<Interactable> NextUsable();

        protected void Card(string key, float secs) => CardRequested?.Invoke(key, secs);

        protected virtual void Update()
        {
            if (!Active) return;
            _visitTime += Time.deltaTime;
            var g = GazeInteractor.I;
            if (!_hintShown && !Busy && !InputGate.HoldBlocked && g && g.SinceCompleted > 10f && _visitTime > 10f && HintAllowed())
            {
                _hintShown = true;
                HintRequested?.Invoke(hintKey);
                GameEvents.RaiseIdleHint(id);
                foreach (var i in NextUsable()) if (i) i.Swell();
            }
        }

        protected virtual bool HintAllowed() => true;

        // ------------------------------------------------------------------ actions
        /// Run a physical action. Input is gated for its duration; state is written inside it
        /// (when the hand finishes), never by a timer.
        protected void Run(IEnumerator body, string propId, string op)
        {
            if (Busy) return;
            StartCoroutine(RunRoutine(body, propId, op));
        }

        IEnumerator RunRoutine(IEnumerator body, string propId, string op)
        {
            Busy = true;
            InputGate.Block("action");
            GameEvents.RaiseHold(id, propId, op);
            yield return body;
            Busy = false;
            InputGate.Unblock("action");
            GameEvents.RaiseAction(id, propId, op);
            if (GazeInteractor.I) GazeInteractor.I.ResetIdleTimer();
        }

        // ------------------------------------------------------------------ prop helpers
        public static IEnumerator Tween(Transform t, PoseTR to, float dur, Func<float, float> ease = null, float arc = 0f)
        {
            ease ??= Ease.MinJerk;
            var from = PoseTR.Of(t);
            float k = 0;
            dur *= ArmsController.Pace;
            while (k < 1)
            {
                k = Mathf.Min(1, k + Time.deltaTime / Mathf.Max(0.01f, dur));
                var p = PoseTR.Lerp(from, to, ease(k));
                p.pos += Vector3.up * Ease.Arc(k) * arc;
                t.SetPositionAndRotation(p.pos, p.rot);
                yield return null;
            }
        }

        /// Small "touch of its own" for taps: a lift-and-settle around a pivot.
        public static IEnumerator Nudge(Transform t, Vector3 axisWorld, float degrees, float dur = 0.35f, Vector3? pivot = null)
        {
            var p0 = t.position; var r0 = t.rotation;
            Vector3 pv = pivot ?? t.position;
            float k = 0;
            while (k < 1)
            {
                k += Time.deltaTime / dur;
                float a = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * degrees * (1 - 0.3f * k);
                t.SetPositionAndRotation(p0, r0);
                t.RotateAround(pv, axisWorld, a);
                yield return null;
            }
            t.SetPositionAndRotation(p0, r0);
        }

        public static IEnumerator Rattle(Transform t, float amp = 0.0015f, float dur = 0.25f)
        {
            var p0 = t.localPosition;
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                t.localPosition = p0 + new Vector3(UnityEngine.Random.Range(-amp, amp), UnityEngine.Random.Range(0, amp), UnityEngine.Random.Range(-amp, amp));
                yield return null;
            }
            t.localPosition = p0;
        }

        protected Vector3 Up => transform.up;
        /// Hand frame helper: fingers along 'dir' (projected flat-ish), back of hand up.
        protected static PoseTR Grip(Vector3 pos, Vector3 fingerDir, float pitchDown = 20f, float roll = 0f)
        {
            Vector3 f = Vector3.ProjectOnPlane(fingerDir, Vector3.up).normalized;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, f);
            Quaternion q = Quaternion.LookRotation(f, Vector3.up);
            q = Quaternion.AngleAxis(pitchDown, right) * q;
            q = Quaternion.AngleAxis(roll, q * Vector3.forward) * q;
            return new PoseTR(pos, q);
        }

        protected Vector3 Eye => PlayerRig.I ? PlayerRig.I.cam.transform.position : transform.position + Vector3.up * 1.2f;
        protected Transform Cam => PlayerRig.I ? PlayerRig.I.cam.transform : null;

        /// Camera-relative reading pose: in front of the eye, tilted toward the face.
        protected PoseTR ReadingPose(float forward = 0.30f, float down = 0.07f, float side = 0f, float tiltToFace = 25f)
        {
            // built from the body's level forward and a clamped look-down, so a player who happens to be
            // looking at the ceiling still reads at chest height instead of holding the sheet overhead
            var c = Cam;
            Vector3 body = Vector3.ProjectOnPlane(c.forward, Vector3.up);
            if (body.sqrMagnitude < 1e-4f) body = Vector3.ProjectOnPlane(c.up, Vector3.up);
            body.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, body).normalized;
            float pitch = Mathf.Clamp(Vector3.SignedAngle(body, c.forward, right), 10f, 35f);
            Quaternion q = Quaternion.AngleAxis(pitch, right);
            Vector3 f = q * body, u = q * Vector3.up;
            Vector3 pos = c.position + f * forward - u * down + right * side;
            Quaternion rot = Quaternion.LookRotation(-f, u);  // sheet faces the eye
            rot = rot * Quaternion.Euler(-90 + tiltToFace, 0, 0);
            return new PoseTR(pos, rot);
        }

        /// Lower-left-of-frame holding pose for evidence kept in hand.
        protected PoseTR LowerLeftHold()
        {
            var c = Cam;
            Vector3 body = Vector3.ProjectOnPlane(c.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, body);
            Vector3 pos = c.position + body * 0.30f - Vector3.up * 0.30f - right * 0.17f;
            return new PoseTR(pos, Quaternion.LookRotation(body + Vector3.up * 0.3f, Vector3.up));
        }

        protected IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        protected IEnumerator Say(string cue, bool quieter = false)
        {
            bool done = false;
            Snd?.Cue(cue, quieter, () => done = true);
            if (Snd == null) yield break;
            while (!done) yield return null;
        }

        protected void SayAsync(string cue, bool quieter = false) => Snd?.Cue(cue, quieter);
    }
}
