using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.Audio
{
    /// A looping room bed (wind in the embrasure, rain on shutters...). Registered with the
    /// AudioDirector, which fades whole rooms in and out during match shots.
    [RequireComponent(typeof(AudioSource))]
    public class AmbienceBed : MonoBehaviour
    {
        public RoomId room;
        [Range(0, 1)] public float baseVolume = 0.6f;
        public bool positional = true;
        public AudioSource Source => GetComponent<AudioSource>();

        void Awake()
        {
            var s = Source;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = positional ? 0.75f : 0f;   // partly spatial: present but not pinpoint
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f; s.maxDistance = 30f;
            s.dopplerLevel = 0;
            s.volume = 0;
        }
    }
}
