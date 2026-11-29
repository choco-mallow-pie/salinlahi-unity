using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi
{
    /// Gentle oil-lamp flame motion: scale breathing and a slight sway, never a strobe.
    public class FlameFlicker : MonoBehaviour
    {
        Vector3 _s0; Quaternion _r0;
        void Awake() { _s0 = transform.localScale; _r0 = transform.localRotation; }
        void Update()
        {
            float t = Time.time;
            float rm = GameSettings.Data.reducedMotion ? 0.3f : 1f;
            float n = Mathf.PerlinNoise(t * 2.7f, 0.1f);
            transform.localScale = new Vector3(_s0.x * (0.96f + 0.06f * n * rm), _s0.y * (0.92f + 0.14f * Mathf.PerlinNoise(t * 4.1f, 3f) * rm), _s0.z * (0.96f + 0.06f * n * rm));
            transform.localRotation = _r0 * Quaternion.Euler((Mathf.PerlinNoise(t * 1.3f, 7f) - .5f) * 6f * rm, 0, (Mathf.PerlinNoise(t * 1.1f, 9f) - .5f) * 6f * rm);
        }
    }
}
