using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Salinlahi.Core;

namespace Salinlahi
{
    /// Per-room colour grade (a local Volume in each room) plus the what-if grade that the
    /// Berlin drawer and Hong Kong bell switch on: colder / flatter light under the same rules.
    public class RoomGrade : MonoBehaviour
    {
        public RoomId room;
        public Volume baseVolume;
        public Volume whatIfVolume;
        static readonly Dictionary<RoomId, RoomGrade> All = new Dictionary<RoomId, RoomGrade>();
        float _target, _w;

        void Awake() { All[room] = this; if (whatIfVolume) whatIfVolume.weight = 0; if (room == RoomId.FortSantiago) ApplyAmbient(room); }

        /// Ambient fill is the only light that does not come from a source in the room, so it is
        /// kept low and tinted per room: warm stone shade in the cell, cold daylight in Berlin,
        /// green-grey wet light in Hong Kong.
        static void ApplyAmbient(RoomId r)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = null;
            switch (r)
            {
                case RoomId.Berlin:
                    RenderSettings.ambientSkyColor = new Color(0.17f, 0.18f, 0.21f);
                    RenderSettings.ambientEquatorColor = new Color(0.11f, 0.11f, 0.12f);
                    RenderSettings.ambientGroundColor = new Color(0.035f, 0.035f, 0.035f);
                    break;
                case RoomId.HongKong:
                    RenderSettings.ambientSkyColor = new Color(0.11f, 0.13f, 0.12f);
                    RenderSettings.ambientEquatorColor = new Color(0.075f, 0.085f, 0.08f);
                    RenderSettings.ambientGroundColor = new Color(0.03f, 0.035f, 0.03f);
                    break;
                default:
                    RenderSettings.ambientSkyColor = new Color(0.09f, 0.09f, 0.10f);
                    RenderSettings.ambientEquatorColor = new Color(0.065f, 0.056f, 0.047f);
                    RenderSettings.ambientGroundColor = new Color(0.028f, 0.024f, 0.019f);
                    break;
            }
        }

        public static void SetWhatIf(RoomId r, bool on)
        {
            if (All.TryGetValue(r, out var g)) g._target = on ? 1 : 0;
        }

        public static void SetActive(RoomId r) => ApplyAmbient(r);

        void Update()
        {
            if (!whatIfVolume) return;
            _w = Mathf.MoveTowards(_w, _target, Time.deltaTime / 2.5f);
            whatIfVolume.weight = Ease.Smooth(_w);
        }
    }
}
