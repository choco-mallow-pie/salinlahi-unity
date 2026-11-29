using System;
using UnityEngine;

namespace Salinlahi.Hands
{
    /// Finger articulation in degrees. Curl is flexion toward the palm (MCP, PIP, DIP).
    /// Spread fans the fingers (0 = closed together, 1 = splayed). Thumb: abduction (away from
    /// the index in the palm plane), opposition (rolls under the palm), then three flexions.
    [Serializable]
    public struct HandPose
    {
        public Vector3 index, middle, ring, pinky;
        public float spread;
        public float thumbAbduct, thumbOppose, thumb1, thumb2, thumb3;

        public static HandPose Lerp(HandPose a, HandPose b, float t)
        {
            return new HandPose
            {
                index = Vector3.LerpUnclamped(a.index, b.index, t),
                middle = Vector3.LerpUnclamped(a.middle, b.middle, t),
                ring = Vector3.LerpUnclamped(a.ring, b.ring, t),
                pinky = Vector3.LerpUnclamped(a.pinky, b.pinky, t),
                spread = Mathf.LerpUnclamped(a.spread, b.spread, t),
                thumbAbduct = Mathf.LerpUnclamped(a.thumbAbduct, b.thumbAbduct, t),
                thumbOppose = Mathf.LerpUnclamped(a.thumbOppose, b.thumbOppose, t),
                thumb1 = Mathf.LerpUnclamped(a.thumb1, b.thumb1, t),
                thumb2 = Mathf.LerpUnclamped(a.thumb2, b.thumb2, t),
                thumb3 = Mathf.LerpUnclamped(a.thumb3, b.thumb3, t),
            };
        }

        public Vector3 Finger(int i) => i == 0 ? index : i == 1 ? middle : i == 2 ? ring : pinky;
    }

    /// Authored pose library. Values were tuned by eye in the seated first-person view.
    public static class Poses
    {
        static HandPose P(Vector3 i, Vector3 m, Vector3 r, Vector3 p, float spread, float abd, float opp, float t1, float t2, float t3)
            => new HandPose { index = i, middle = m, ring = r, pinky = p, spread = spread, thumbAbduct = abd, thumbOppose = opp, thumb1 = t1, thumb2 = t2, thumb3 = t3 };

        /// Resting on the table: soft natural cascade, pinky most curled.
        public static readonly HandPose Relaxed = P(new Vector3(14, 22, 10), new Vector3(18, 26, 12), new Vector3(22, 30, 14), new Vector3(26, 32, 16), 0.25f, 8, 12, 6, 12, 8);
        /// Palm flat on paper (page refusal, notebook).
        public static readonly HandPose Flat = P(new Vector3(0, 4, 2), new Vector3(0, 4, 2), new Vector3(2, 5, 3), new Vector3(4, 6, 3), 0.45f, 18, 0, 0, 2, 2);
        /// Open, slightly cupped, approaching an object.
        public static readonly HandPose Open = P(new Vector3(6, 10, 6), new Vector3(6, 10, 6), new Vector3(8, 12, 7), new Vector3(10, 14, 8), 0.55f, 28, 8, 4, 6, 4);
        /// Writing grip: tripod (thumb, index, middle), ring and little finger tucked.
        public static readonly HandPose PenTripod = P(new Vector3(30, 34, 18), new Vector3(42, 52, 28), new Vector3(58, 72, 40), new Vector3(64, 78, 44), 0.05f, 6, 38, 18, 22, 16);
        /// Thumb-index pinch for a paper corner or a slip.
        public static readonly HandPose PinchPaper = P(new Vector3(28, 40, 22), new Vector3(34, 46, 26), new Vector3(46, 60, 34), new Vector3(52, 66, 40), 0.15f, 4, 42, 20, 18, 12);
        /// Holding a sheet up to read: thumb over, fingers behind.
        public static readonly HandPose HoldSheet = P(new Vector3(12, 18, 10), new Vector3(14, 20, 10), new Vector3(18, 24, 12), new Vector3(22, 26, 14), 0.2f, 2, 30, 12, 8, 4);
        /// Small domed lid: fingertips around the knob.
        public static readonly HandPose LidPinch = P(new Vector3(36, 48, 30), new Vector3(40, 52, 32), new Vector3(48, 62, 38), new Vector3(56, 70, 44), 0.3f, 10, 48, 24, 26, 18);
        /// Wide cylinder (stove drum, bag): fingers wrap, thumb opposes.
        public static readonly HandPose Cylinder = P(new Vector3(40, 48, 30), new Vector3(42, 50, 32), new Vector3(46, 54, 34), new Vector3(50, 58, 36), 0.35f, 36, 30, 16, 18, 12);
        /// Bell handle: power grip, thumb wrapped.
        public static readonly HandPose PowerGrip = P(new Vector3(62, 70, 40), new Vector3(66, 74, 44), new Vector3(70, 78, 46), new Vector3(74, 80, 48), 0.05f, 14, 52, 28, 34, 24);
        /// Palm toward the lamp glass, fingers loosely open.
        public static readonly HandPose Warm = P(new Vector3(4, 8, 4), new Vector3(4, 8, 4), new Vector3(6, 10, 6), new Vector3(8, 12, 6), 0.6f, 24, 6, 4, 4, 2);
        /// Folded paper held between thumb and fingers at the lower left of frame.
        public static readonly HandPose HoldFolded = P(new Vector3(26, 36, 20), new Vector3(30, 40, 22), new Vector3(40, 52, 30), new Vector3(46, 58, 34), 0.15f, 6, 40, 16, 14, 10);
        /// Two fingers pressing into the stove hollow.
        public static readonly HandPose PressTwoFingers = P(new Vector3(8, 14, 8), new Vector3(10, 16, 8), new Vector3(60, 78, 44), new Vector3(66, 80, 46), 0.05f, 6, 42, 22, 28, 20);
        /// Receiving hands of the relative: open, palms up (applied to the relative rig).
        public static readonly HandPose Receive = P(new Vector3(10, 16, 8), new Vector3(12, 18, 8), new Vector3(14, 20, 10), new Vector3(16, 22, 10), 0.35f, 30, 10, 6, 8, 4);
        /// Hover: index leads slightly, others relaxed (used while a hold is anticipated).
        public static readonly HandPose Hover = P(new Vector3(8, 12, 6), new Vector3(14, 20, 10), new Vector3(20, 26, 12), new Vector3(24, 30, 14), 0.3f, 16, 14, 6, 10, 6);
    }
}
