using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Salinlahi.Core;

namespace Salinlahi
{
    /// Applies the brightness setting (EV offset) to the global volume's post exposure.
    public class ExposureFromSettings : MonoBehaviour
    {
        ColorAdjustments _ca;
        float _base;
        void Start()
        {
            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.isGlobal && v.sharedProfile && v.sharedProfile.TryGet(out _ca)) { _base = _ca.postExposure.value; break; }
            GameSettings.Changed += Apply;
            Apply();
        }
        void OnDestroy() => GameSettings.Changed -= Apply;
        void Apply() { if (_ca != null) _ca.postExposure.Override(_base + GameSettings.Data.brightness); }
    }
}
