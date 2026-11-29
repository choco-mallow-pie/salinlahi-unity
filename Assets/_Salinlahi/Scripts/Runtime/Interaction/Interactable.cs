using System;
using System.Collections.Generic;
using UnityEngine;
using Salinlahi.Core;
using Salinlahi.Hands;

namespace Salinlahi.Interaction
{
    /// A prop the player can look at, tap and hold. Directors assign the behaviour delegates;
    /// the component itself owns only targeting (collider), labels and the focus cue.
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public string id;
        public RoomId room;
        [Tooltip("Localization key for the gaze label (optional).")]
        public string labelKey;
        public Transform focusPoint;
        public bool rightHand = true;

        // behaviour, assigned by the room director
        public Func<bool> IsLive = () => false;          // can a hold start?
        public Func<string> Label;                        // dynamic label override
        public Action OnHold;                             // hold completed
        public Action OnTap;                              // short tap: a small touch, saves nothing
        public Action OnGazeFirst;                        // gaze settled (once per arming)
        public Func<PoseTR> Approach;                     // where the hand leans while the ring closes
        public HandPose approachPose = Poses.Hover;
        public bool ShowLabelWhenInert = true;

        Renderer[] _renderers;
        MaterialPropertyBlock _mpb;
        float _focus, _focusTarget, _swell;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        public Vector3 FocusPosition => focusPoint ? focusPoint.position : (_renderers != null && _renderers.Length > 0 ? _renderers[0].bounds.center : transform.position);
        public string CurrentLabel => Label != null ? Label() : (string.IsNullOrEmpty(labelKey) ? "" : Loc.Get(labelKey));

        void Awake()
        {
            var list = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                string n = r.name;
                if (n.Contains("Flame") || n.Contains("Glass") || n.Contains("Chimney") || r is ParticleSystemRenderer) continue;
                list.Add(r);
            }
            _renderers = list.ToArray();
            _mpb = new MaterialPropertyBlock();
            EnsureCollider();
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void EnsureCollider()
        {
            if (GetComponent<Collider>()) return;
            var rs = GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var bc = gameObject.AddComponent<BoxCollider>();
            // bounds in local space (approximate for rotated props: use renderer local bounds of the first mesh)
            var mf = GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh)
            {
                var lb = mf.sharedMesh.bounds;
                bc.center = lb.center;
                Vector3 size = lb.size;
                // thin props (paper) get a comfortable minimum thickness for gaze
                for (int i = 0; i < 3; i++) size[i] = Mathf.Max(size[i], 0.018f / Mathf.Max(1e-4f, transform.lossyScale[i]));
                bc.size = size;
            }
            else
            {
                bc.center = transform.InverseTransformPoint(b.center);
                bc.size = transform.InverseTransformVector(b.size);
            }
            bc.isTrigger = false;
        }

        public void SetFocused(bool f) => _focusTarget = f ? 1f : 0f;
        /// "The light swells once on whatever can be used next" (idle hint).
        public void Swell() => _swell = 1f;

        void Update()
        {
            float dt = Time.deltaTime;
            _focus = Ease.Damp(_focus, _focusTarget * (IsLive() ? 1f : 0.35f), 10f, dt);
            _swell = Mathf.Max(0, _swell - dt / 2.2f);
            float s = Mathf.Sin(Mathf.Clamp01(1 - _swell) * Mathf.PI) * (_swell > 0 ? 1 : 0);
            float k = _focus * 0.05f + s * 0.16f;
            if (_renderers == null) return;
            Color c = new Color(1f, 0.86f, 0.62f) * k;
            foreach (var r in _renderers)
            {
                if (!r) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionId, c);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
