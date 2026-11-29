using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.Hands
{
    /// One first-person arm: analytic two-bone IK (shoulder → elbow → wrist), wrist swing limits,
    /// partial forearm pronation, and per-joint finger articulation from a HandPose.
    /// All axes are derived from the imported bind pose at runtime, so the rig is independent of
    /// the FBX axis convention. Drive it with a grip-socket target (where the palm/pinch should be).
    [DefaultExecutionOrder(200)]
    public class HandRig : MonoBehaviour
    {
        public enum Socket { Grip, Pinch, Pen, Palm }

        [Header("Bones (auto-found by name if empty)")]
        public bool isRight = true;
        public Transform root;
        public Transform upperArm, forearm, hand;
        public Transform thumb1, thumb2, thumb3;
        public Transform[] fingers = new Transform[12]; // index1..3, middle1..3, ring1..3, pinky1..3

        [Header("Behaviour")]
        public float poseLambda = 14f;
        public float microMotion = 1f;
        public float maxWristSwing = 72f;
        [Range(0, 1)] public float pronationShare = 0.5f;

        // targets (world)
        public Vector3 ShoulderWorld { get; set; }
        public Vector3 ElbowHintWorld { get; set; }
        public PoseTR SocketTarget { get; private set; }
        public Socket ActiveSocket { get; private set; } = Socket.Grip;
        public HandPose TargetPose { get; set; } = Poses.Relaxed;
        public HandPose CurrentPose => _pose;
        public bool Initialised => _init;

        // sockets (children of the hand bone)
        public Transform GripSocket { get; private set; }
        public Transform PinchSocket { get; private set; }
        public Transform PenSocket { get; private set; }
        public Transform PalmSocket { get; private set; }

        HandPose _pose;
        bool _init;
        float _lenA, _lenB;
        Quaternion _upperRest, _foreRest, _handRestLocalToFore;
        Vector3 _u0, _hinge0; // in root space
        Quaternion _rootRestLocal;
        readonly Quaternion[] _fingerRest = new Quaternion[12];
        readonly Vector3[] _curlAxis = new Vector3[12];
        readonly Vector3[] _spreadAxis = new Vector3[4];
        Quaternion[] _thumbRest = new Quaternion[3];
        Vector3[] _thumbFlexAxis = new Vector3[3];
        Vector3 _thumbAbdAxis, _thumbOppAxis;
        float _noiseSeed;

        // Blender bind-pose flexion (hands.py) subtracted so poses are absolute angles.
        static readonly Vector3[] RestFlex = { new Vector3(12, 14, 7), new Vector3(14, 18, 8), new Vector3(17, 21, 9), new Vector3(21, 24, 10) };
        static readonly Vector3 ThumbRestFlex = new Vector3(8, 12, 10);
        static readonly float[] SpreadFan = { -1f, -0.25f, 0.55f, 1f };

        void Awake() => Init();

        public void Init()
        {
            if (_init) return;
            if (root == null) root = transform;
            string s = isRight ? "_R" : "_L";
            if (!upperArm) upperArm = Find("UpperArm" + s);
            if (!forearm) forearm = Find("Forearm" + s);
            if (!hand) hand = Find("Hand" + s);
            if (!thumb1) thumb1 = Find("Thumb1" + s);
            if (!thumb2) thumb2 = Find("Thumb2" + s);
            if (!thumb3) thumb3 = Find("Thumb3" + s);
            string[] names = { "Index", "Middle", "Ring", "Pinky" };
            for (int f = 0; f < 4; f++)
                for (int j = 0; j < 3; j++)
                    if (!fingers[f * 3 + j]) fingers[f * 3 + j] = Find(names[f] + (j + 1) + s);
            if (upperArm == null || forearm == null || hand == null)
            {
                Debug.LogError($"[HandRig] {name}: bones not found");
                enabled = false;
                return;
            }
            _noiseSeed = isRight ? 11.3f : 47.9f;
            _rootRestLocal = root.localRotation;

            Vector3 sh = upperArm.position, el = forearm.position, wr = hand.position;
            _lenA = Vector3.Distance(sh, el);
            _lenB = Vector3.Distance(el, wr);

            // hand frame at rest: forward = toward middle knuckle, back = dorsal normal
            Vector3 mid = fingers[3] ? fingers[3].position : wr + root.forward * 0.1f;
            Vector3 idx = fingers[0] ? fingers[0].position : mid;
            Vector3 pnk = fingers[9] ? fingers[9].position : mid;
            Vector3 fwd = (mid - wr).normalized;
            Vector3 thumbSide = (idx - pnk).normalized;
            Vector3 back = (isRight ? Vector3.Cross(thumbSide, fwd) : Vector3.Cross(fwd, thumbSide)).normalized;
            if (Vector3.Dot(back, root.up) < 0 && Vector3.Dot(back, Vector3.up) < 0) back = -back; // modelled palm-down
            Quaternion handFrame = Quaternion.LookRotation(fwd, back);

            // arm rest frames (root space)
            _u0 = root.InverseTransformDirection((el - sh).normalized);
            Vector3 up0 = root.InverseTransformDirection(back);
            _hinge0 = Vector3.Cross(_u0, up0).normalized;
            _upperRest = Quaternion.Inverse(root.rotation) * upperArm.rotation;
            _foreRest = Quaternion.Inverse(root.rotation) * forearm.rotation;
            _handRestLocalToFore = Quaternion.Inverse(forearm.rotation) * hand.rotation;

            // sockets
            Vector3 palmCentre = (wr + idx + pnk + mid) * 0.25f - back * 0.016f;
            GripSocket = MakeSocket("Grip", palmCentre + fwd * 0.006f, handFrame);
            PalmSocket = MakeSocket("Palm", palmCentre - back * 0.004f, handFrame);
            Vector3 thumbTip = thumb3 ? thumb3.position + (thumb3.position - (thumb2 ? thumb2.position : thumb3.position)).normalized * 0.026f : idx;
            Vector3 indexTip = fingers[2] ? fingers[2].position + (fingers[2].position - fingers[1].position).normalized * 0.019f : idx;
            PinchSocket = MakeSocket("Pinch", Vector3.Lerp(idx + fwd * 0.055f - back * 0.03f, (thumbTip + indexTip) * 0.5f, 0.35f), handFrame);
            PenSocket = MakeSocket("Pen", idx + fwd * 0.045f - back * 0.028f + thumbSide * 0.004f, handFrame);

            // finger axes
            for (int f = 0; f < 4; f++)
            {
                for (int j = 0; j < 3; j++)
                {
                    var b = fingers[f * 3 + j];
                    if (!b) continue;
                    _fingerRest[f * 3 + j] = b.localRotation;
                    Vector3 dir = ChildDir(f, j, b, fwd);
                    Vector3 axisW = Vector3.Cross(back, dir).normalized;
                    _curlAxis[f * 3 + j] = Quaternion.Inverse(b.rotation) * axisW;
                    if (j == 0) _spreadAxis[f] = Quaternion.Inverse(b.rotation) * back;
                }
                // sign check: positive curl must move the fingertip toward the palm (against back)
                var b0 = fingers[f * 3];
                var tipB = fingers[f * 3 + 2];
                if (b0 && tipB)
                {
                    Vector3 before = tipB.position;
                    b0.localRotation = _fingerRest[f * 3] * Quaternion.AngleAxis(20f, _curlAxis[f * 3]);
                    float moved = Vector3.Dot(tipB.position - before, back);
                    b0.localRotation = _fingerRest[f * 3];
                    if (moved > 0) for (int j = 0; j < 3; j++) _curlAxis[f * 3 + j] = -_curlAxis[f * 3 + j];
                }
            }
            // thumb axes
            if (thumb1 && thumb2 && thumb3)
            {
                _thumbRest[0] = thumb1.localRotation; _thumbRest[1] = thumb2.localRotation; _thumbRest[2] = thumb3.localRotation;
                Transform[] tb = { thumb1, thumb2, thumb3 };
                Vector3 palmPoint = palmCentre - back * 0.01f + fwd * 0.02f;
                for (int j = 0; j < 3; j++)
                {
                    Vector3 dir = j < 2 ? (tb[j + 1].position - tb[j].position).normalized : (tb[2].position - tb[1].position).normalized;
                    Vector3 pal = (palmPoint - tb[j].position);
                    Vector3 axisW = Vector3.Cross(dir, Vector3.ProjectOnPlane(pal, dir)).normalized;
                    _thumbFlexAxis[j] = Quaternion.Inverse(tb[j].rotation) * axisW;
                }
                _thumbAbdAxis = Quaternion.Inverse(thumb1.rotation) * back;
                _thumbOppAxis = Quaternion.Inverse(thumb1.rotation) * fwd;
                // signs: abduction moves tip away from index knuckle; opposition moves tip toward palm
                Vector3 t0 = thumb3.position;
                thumb1.localRotation = _thumbRest[0] * Quaternion.AngleAxis(15f, _thumbAbdAxis);
                if (Vector3.Distance(thumb3.position, idx) < Vector3.Distance(t0, idx)) _thumbAbdAxis = -_thumbAbdAxis;
                thumb1.localRotation = _thumbRest[0] * Quaternion.AngleAxis(15f, _thumbOppAxis);
                if (Vector3.Dot(thumb3.position - t0, back) > 0) _thumbOppAxis = -_thumbOppAxis;
                thumb1.localRotation = _thumbRest[0];
            }
            _pose = Poses.Relaxed;
            SocketTarget = new PoseTR(GripSocket.position, GripSocket.rotation);
            ShoulderWorld = upperArm.position;
            _init = true;
        }

        Vector3 ChildDir(int f, int j, Transform b, Vector3 fallback)
        {
            if (j < 2 && fingers[f * 3 + j + 1]) return (fingers[f * 3 + j + 1].position - b.position).normalized;
            if (j == 2 && fingers[f * 3 + 1]) return (b.position - fingers[f * 3 + 1].position).normalized;
            return fallback;
        }

        Transform MakeSocket(string n, Vector3 worldPos, Quaternion worldRot)
        {
            var t = new GameObject(n + "Socket").transform;
            t.SetParent(hand, false);
            t.position = worldPos;
            t.rotation = worldRot;
            return t;
        }

        Transform Find(string bone)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == bone || t.name.EndsWith(bone)) return t;
            return null;
        }

        public Transform SocketTransform(Socket s) => s == Socket.Pinch ? PinchSocket : s == Socket.Pen ? PenSocket : s == Socket.Palm ? PalmSocket : GripSocket;

        /// Set where the chosen socket should be (world space).
        public void SetTarget(PoseTR socketWorld, Socket socket)
        {
            SocketTarget = socketWorld;
            ActiveSocket = socket;
        }

        /// Current world pose of a socket (after last solve).
        public PoseTR SocketPose(Socket s) => PoseTR.Of(SocketTransform(s));

        void LateUpdate()
        {
            if (!_init) return;
            float dt = Time.deltaTime;
            float mm = GameSettings.Data.reducedMotion ? 0.3f : microMotion;
            float tt = Time.time + _noiseSeed;
            _pose = BlendPose(_pose, TargetPose, 1f - Mathf.Exp(-poseLambda * dt));

            // place the armature so the shoulder sits where the torso wants it
            root.position += ShoulderWorld - upperArm.position;

            // desired hand bone pose from the socket target
            var sock = SocketTransform(ActiveSocket);
            Quaternion sockLocalRot = Quaternion.Inverse(hand.rotation) * sock.rotation;
            Vector3 sockLocalOff = Quaternion.Inverse(hand.rotation) * (sock.position - hand.position);
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(tt * 0.31f, 0) - .5f, Mathf.PerlinNoise(0, tt * 0.27f) - .5f, Mathf.PerlinNoise(tt * 0.23f, 7) - .5f) * 0.0025f * mm;
            Quaternion handRot = SocketTarget.rot * Quaternion.Inverse(sockLocalRot);
            Vector3 handPos = SocketTarget.pos + jitter - handRot * sockLocalOff;

            Solve(handPos, handRot);
            ApplyFingers(tt, mm);
        }

        void Solve(Vector3 wristTarget, Quaternion handRot)
        {
            Vector3 s = upperArm.position;
            Vector3 toT = wristTarget - s;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(_lenA - _lenB) + 1e-3f, (_lenA + _lenB) * 0.9995f);
            Vector3 dir = toT.normalized;
            float cosA = Mathf.Clamp((_lenA * _lenA + d * d - _lenB * _lenB) / (2 * _lenA * d), -1, 1);
            float sinA = Mathf.Sqrt(1 - cosA * cosA);
            Vector3 pole = ElbowHintWorld - s;
            Vector3 perp = Vector3.ProjectOnPlane(pole, dir);
            if (perp.sqrMagnitude < 1e-8f) perp = Vector3.ProjectOnPlane(-root.up, dir);
            perp.Normalize();
            Vector3 e = s + dir * (_lenA * cosA) + perp * (_lenA * sinA);
            Vector3 w = s + dir * d;
            Vector3 u = (e - s).normalized;
            Vector3 f = (w - e).normalized;
            Vector3 hinge = Vector3.Cross(u, f);
            if (hinge.sqrMagnitude < 1e-8f) hinge = root.rotation * _hinge0;
            hinge.Normalize();

            Quaternion rootRot = root.rotation;
            Vector3 u0 = rootRot * _u0, h0 = rootRot * _hinge0;
            Quaternion restFrame = Quaternion.LookRotation(u0, h0);
            upperArm.rotation = Quaternion.LookRotation(u, hinge) * Quaternion.Inverse(restFrame) * (rootRot * _upperRest);
            forearm.rotation = Quaternion.LookRotation(f, hinge) * Quaternion.Inverse(restFrame) * (rootRot * _foreRest);

            // wrist: clamp swing relative to forearm, share twist with the forearm (pronation)
            Quaternion foreRot = forearm.rotation;
            Quaternion rel = Quaternion.Inverse(foreRot * _handRestLocalToFore) * handRot;
            Vector3 twistAxis = Quaternion.Inverse(foreRot * _handRestLocalToFore) * f;
            SwingTwist(rel, twistAxis, out Quaternion swing, out Quaternion twist);
            swing.ToAngleAxis(out float sa, out Vector3 sx);
            if (sa > 180) sa -= 360;
            if (Mathf.Abs(sa) > maxWristSwing) swing = Quaternion.AngleAxis(Mathf.Sign(sa) * maxWristSwing, sx);
            twist.ToAngleAxis(out float ta, out Vector3 tx);
            if (ta > 180) ta -= 360;
            Quaternion share = Quaternion.AngleAxis(ta * pronationShare, f);
            forearm.rotation = share * forearm.rotation;
            hand.rotation = forearm.rotation * _handRestLocalToFore * Quaternion.AngleAxis(ta * (1 - pronationShare), tx) * swing;
        }

        static void SwingTwist(Quaternion q, Vector3 axis, out Quaternion swing, out Quaternion twist)
        {
            Vector3 r = new Vector3(q.x, q.y, q.z);
            Vector3 p = Vector3.Project(r, axis);
            twist = new Quaternion(p.x, p.y, p.z, q.w);
            float m = Mathf.Sqrt(twist.x * twist.x + twist.y * twist.y + twist.z * twist.z + twist.w * twist.w);
            if (m < 1e-6f) twist = Quaternion.identity;
            else twist = new Quaternion(twist.x / m, twist.y / m, twist.z / m, twist.w / m);
            swing = q * Quaternion.Inverse(twist);
        }

        void ApplyFingers(float tt, float mm)
        {
            for (int f = 0; f < 4; f++)
            {
                Vector3 c = _pose.Finger(f) - RestFlex[f];
                float n = (Mathf.PerlinNoise(tt * 0.4f + f * 3.1f, f) - 0.5f) * 4f * mm;
                for (int j = 0; j < 3; j++)
                {
                    var b = fingers[f * 3 + j];
                    if (!b) continue;
                    float ang = (j == 0 ? c.x : j == 1 ? c.y : c.z) + n * (j == 0 ? 1f : 0.6f);
                    Quaternion q = _fingerRest[f * 3 + j] * Quaternion.AngleAxis(ang, _curlAxis[f * 3 + j]);
                    if (j == 0)
                    {
                        float sp = (_pose.spread - 0.3f) * 9f * SpreadFan[f];
                        q *= Quaternion.AngleAxis(isRight ? sp : -sp, _spreadAxis[f]);
                    }
                    b.localRotation = q;
                }
            }
            if (thumb1 && thumb2 && thumb3)
            {
                float tn = (Mathf.PerlinNoise(tt * 0.35f, 9) - 0.5f) * 3f * mm;
                thumb1.localRotation = _thumbRest[0]
                    * Quaternion.AngleAxis(_pose.thumbAbduct - 8f, _thumbAbdAxis)
                    * Quaternion.AngleAxis(_pose.thumbOppose, _thumbOppAxis)
                    * Quaternion.AngleAxis(_pose.thumb1 - ThumbRestFlex.x + tn, _thumbFlexAxis[0]);
                thumb2.localRotation = _thumbRest[1] * Quaternion.AngleAxis(_pose.thumb2 - ThumbRestFlex.y, _thumbFlexAxis[1]);
                thumb3.localRotation = _thumbRest[2] * Quaternion.AngleAxis(_pose.thumb3 - ThumbRestFlex.z, _thumbFlexAxis[2]);
            }
        }

        static HandPose BlendPose(HandPose a, HandPose b, float t) => HandPose.Lerp(a, b, t);

        /// Snap pose immediately (used on restart only).
        public void SnapPose(HandPose p) => _pose = TargetPose = p;
    }
}
