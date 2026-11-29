using UnityEngine;
using Salinlahi.Player;
using Salinlahi.Core;

namespace Salinlahi
{
    /// His breath shows once in the cold Berlin room: a soft puff in front of the camera.
    public class BreathFX : MonoBehaviour
    {
        static BreathFX _i;
        public ParticleSystem puff;
        void Awake() { _i = this; }

        public static void Puff()
        {
            if (!_i || !_i.puff || PlayerRig.I == null) return;
            if (GameSettings.Data.reducedMotion) return;
            var c = PlayerRig.I.cam.transform;
            _i.puff.transform.SetPositionAndRotation(c.position + c.forward * 0.12f - c.up * 0.06f, Quaternion.LookRotation(c.forward));
            _i.puff.Play();
        }
    }
}
