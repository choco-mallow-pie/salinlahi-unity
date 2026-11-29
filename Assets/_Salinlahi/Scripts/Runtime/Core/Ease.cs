using UnityEngine;

namespace Salinlahi.Core
{
    public static class Ease
    {
        /// Minimum-jerk profile: the natural speed curve of a human reach (Flash & Hogan 1985).
        public static float MinJerk(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (10f + t * (-15f + 6f * t));
        }
        public static float InOutCubic(float t) { t = Mathf.Clamp01(t); return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; }
        public static float OutCubic(float t) { t = Mathf.Clamp01(t); return 1 - Mathf.Pow(1 - t, 3); }
        public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float OutBack(float t, float s = 1.4f) { t = Mathf.Clamp01(t) - 1; return t * t * ((s + 1) * t + s) + 1; }
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// Bell: 0 at ends, 1 at middle (for arcs).
        public static float Arc(float t) { t = Mathf.Clamp01(t); return 4f * t * (1f - t); }

        public static float Damp(float current, float target, float lambda, float dt) =>
            Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        public static Vector3 Damp(Vector3 current, Vector3 target, float lambda, float dt) =>
            Vector3.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        public static Quaternion Damp(Quaternion current, Quaternion target, float lambda, float dt) =>
            Quaternion.Slerp(current, target, 1f - Mathf.Exp(-lambda * dt));
    }

    public struct PoseTR
    {
        public Vector3 pos;
        public Quaternion rot;
        public PoseTR(Vector3 p, Quaternion r) { pos = p; rot = r; }
        public static PoseTR Of(Transform t) => new PoseTR(t.position, t.rotation);
        public PoseTR Mul(PoseTR local) => new PoseTR(pos + rot * local.pos, rot * local.rot);
        public PoseTR Inverse() { var ir = Quaternion.Inverse(rot); return new PoseTR(ir * -pos, ir); }
        public static PoseTR Lerp(PoseTR a, PoseTR b, float t) => new PoseTR(Vector3.LerpUnclamped(a.pos, b.pos, t), Quaternion.SlerpUnclamped(a.rot, b.rot, t));
        public static PoseTR Identity => new PoseTR(Vector3.zero, Quaternion.identity);
    }
}
