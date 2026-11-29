using System;
using System.Collections;
using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.Hands
{
    /// Drives both arms. Owns the torso/shoulder anchors (from the camera), idle rest poses,
    /// hold anticipation (the hand leans in while the ring closes and withdraws on release), and
    /// scripted motion: minimum-jerk reaches with arcs, exact attach/place so props never snap.
    [DefaultExecutionOrder(150)]
    public class ArmsController : MonoBehaviour
    {
        public static ArmsController I { get; private set; }

        public HandRig right, left;
        public Transform eye;                    // the player camera
        [Tooltip("Body yaw follows the camera by this fraction (shoulders turn less than the head).")]
        public float torsoYawFollow = 0.35f;
        public float shoulderWidth = 0.19f, shoulderDrop = 0.26f, shoulderBack = 0.07f;

        public class Arm
        {
            public HandRig rig;
            public bool scripted;
            public PoseTR rest;
            public HandPose restPose = Poses.Relaxed;
            public PoseTR approach;
            public HandPose approachPose = Poses.Hover;
            public float anticipation;           // 0..1 from the hold ring
            public PoseTR smooth;
            public HandRig.Socket idleSocket = HandRig.Socket.Grip;
            public bool hidden;
            public bool hasRest, hasApproach;
        }

        public Arm R { get; private set; }
        public Arm L { get; private set; }
        public Vector3 SeatForward { get; set; } = Vector3.forward;
        public bool Visible { get; private set; } = true;

        void Awake()
        {
            I = this;
            R = new Arm { rig = right };
            L = new Arm { rig = left };
        }

        void Start()
        {
            foreach (var a in new[] { R, L })
            {
                if (!a.rig) continue;
                a.rig.Init();
                a.smooth = a.rig.SocketPose(HandRig.Socket.Grip);
                if (!a.hasRest) { a.rest = a.smooth; a.hasRest = true; }
            }
        }

        public Arm Of(HandRig rig) => rig == right ? R : L;
        public Arm Of(bool rightHand) => rightHand ? R : L;

        public void SetVisible(bool v)
        {
            Visible = v;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = v;
        }

        /// Room directors call this to place the idle hands on the table.
        public void SetRest(bool rightHand, PoseTR socketPose, HandPose pose, HandRig.Socket socket = HandRig.Socket.Grip, bool snap = false)
        {
            var a = Of(rightHand);
            a.rest = socketPose;
            a.hasRest = true;
            a.restPose = pose;
            a.idleSocket = socket;
            if (snap && a.rig)
            {
                a.smooth = socketPose;
                a.rig.SetTarget(socketPose, socket);
                a.rig.SnapPose(pose);
            }
        }

        public void SetAnticipation(bool rightHand, PoseTR approach, HandPose pose, float amount)
        {
            var a = Of(rightHand);
            a.approach = approach;
            a.hasApproach = true;
            a.approachPose = pose;
            a.anticipation = amount;
        }

        public void ClearAnticipation()
        {
            R.anticipation = 0; L.anticipation = 0;
        }

        void LateUpdate()
        {
            if (!eye) return;
            float dt = Time.deltaTime;
            // torso: sits at the eye, turns partly with the head, never pitches
            Vector3 camFwd = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (camFwd.sqrMagnitude < 0.01f) camFwd = SeatForward;
            Vector3 bodyFwd = Vector3.Slerp(SeatForward, camFwd, torsoYawFollow).normalized;
            Quaternion body = Quaternion.LookRotation(bodyFwd, Vector3.up);
            Vector3 chest = eye.position + body * new Vector3(0, -shoulderDrop, -shoulderBack);
            float breathe = GameSettings.Data.reducedMotion ? 0 : Mathf.Sin(Time.time * 1.6f) * 0.0025f;
            foreach (var a in new[] { R, L })
            {
                if (!a.rig || !a.rig.Initialised) continue;
                float side = a == R ? 1 : -1;
                a.rig.ShoulderWorld = chest + body * new Vector3(side * shoulderWidth, breathe, 0);
                a.rig.ElbowHintWorld = a.rig.ShoulderWorld + body * new Vector3(side * 0.30f, -0.42f, -0.18f);
                if (a.scripted) continue;
                float k = Ease.Smooth(a.anticipation) * 0.38f;
                var desired = PoseTR.Lerp(a.rest, a.hasApproach ? a.approach : a.rest, k);
                desired.pos += Vector3.up * breathe * 0.6f;
                a.smooth = new PoseTR(Ease.Damp(a.smooth.pos, desired.pos, 9f, dt), Ease.Damp(a.smooth.rot, desired.rot, 9f, dt));
                a.rig.SetTarget(a.smooth, a.idleSocket);
                a.rig.TargetPose = HandPose.Lerp(a.restPose, a.approachPose, Ease.Smooth(a.anticipation) * 0.6f);
            }
        }

        // ------------------------------------------------------------------ scripted motion API

        /// Begin a scripted action on one arm. Returns false if that arm is already acting.
        public bool Claim(bool rightHand)
        {
            var a = Of(rightHand);
            if (a.scripted) return false;
            a.scripted = true;
            a.anticipation = 0;
            return true;
        }

        /// End a scripted action: the idle spring continues from wherever the hand is.
        public void Release(bool rightHand)
        {
            var a = Of(rightHand);
            a.smooth = a.rig.SocketPose(a.idleSocket);
            a.scripted = false;
        }

        /// Move a socket to a (possibly moving) target with a minimum-jerk profile and an optional arc.
        public IEnumerator Move(bool rightHand, Func<PoseTR> target, HandRig.Socket socket, HandPose pose, float duration,
                                float arc = 0.025f, Action<float> onProgress = null, Func<float, float> ease = null)
        {
            var a = Of(rightHand);
            var rig = a.rig;
            ease ??= Ease.MinJerk;
            PoseTR start = rig.SocketPose(socket);
            HandPose p0 = rig.CurrentPose;
            float t = 0;
            duration = Mathf.Max(0.01f, duration * Pace);
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / duration);
                float e = ease(t);
                var tgt = target();
                var p = PoseTR.Lerp(start, tgt, e);
                p.pos += Vector3.up * (Ease.Arc(t) * arc);
                rig.SetTarget(p, socket);
                rig.TargetPose = HandPose.Lerp(p0, pose, Ease.Smooth(Mathf.Clamp01(t * 1.25f)));
                onProgress?.Invoke(t);
                yield return null;
            }
            rig.SetTarget(target(), socket);
        }

        /// Hold a pose for a while (fingers keep the given pose).
        public IEnumerator Hold(bool rightHand, Func<PoseTR> target, HandRig.Socket socket, HandPose pose, float duration, Action<float> onProgress = null)
        {
            var rig = Of(rightHand).rig;
            float t = 0;
            duration *= Pace;
            while (t < duration)
            {
                t += Time.deltaTime;
                rig.SetTarget(target(), socket);
                rig.TargetPose = pose;
                onProgress?.Invoke(Mathf.Clamp01(t / Mathf.Max(duration, 1e-3f)));
                yield return null;
            }
        }

        /// Return the hand to its idle rest.
        public IEnumerator Retract(bool rightHand, float duration = 0.6f)
        {
            var a = Of(rightHand);
            yield return Move(rightHand, () => a.rest, a.idleSocket, a.restPose, duration, 0.02f);
            Release(rightHand);
        }

        /// Attach a prop to a socket preserving its current world pose (no snap).
        public void Attach(Transform prop, bool rightHand, HandRig.Socket socket)
        {
            prop.SetParent(Of(rightHand).rig.SocketTransform(socket), true);
        }

        /// Detach a prop into a parent preserving world pose.
        public void Detach(Transform prop, Transform parent) => prop.SetParent(parent, true);

        /// The socket pose that puts an attached prop exactly at propWorld.
        public PoseTR SocketForProp(Transform prop, bool rightHand, HandRig.Socket socket, PoseTR propWorld)
        {
            var s = Of(rightHand).rig.SocketTransform(socket);
            Quaternion lr = Quaternion.Inverse(s.rotation) * prop.rotation;
            Vector3 lp = Quaternion.Inverse(s.rotation) * (prop.position - s.position);
            Quaternion sr = propWorld.rot * Quaternion.Inverse(lr);
            return new PoseTR(propWorld.pos - sr * lp, sr);
        }

        /// Global pace multiplier (reduced motion slows nothing; QA may speed it up).
        public static float Pace = 1f;

        /// A grip frame on a prop: hand forward along 'fingerDir', back of hand toward 'backDir'.
        public static PoseTR Frame(Vector3 pos, Vector3 fingerDir, Vector3 backDir) =>
            new PoseTR(pos, Quaternion.LookRotation(fingerDir.normalized, backDir.normalized));
    }
}
