using UnityEngine;

namespace Salinlahi
{
    /// Keeps a quad (the lamp flame) facing the camera around its vertical axis.
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var c = Camera.main;
            if (!c) return;
            Vector3 to = c.transform.position - transform.position;
            to.y = 0;
            if (to.sqrMagnitude < 1e-6f) return;
            transform.rotation = Quaternion.LookRotation(-to.normalized, Vector3.up);
        }
    }
}
