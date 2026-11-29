using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Salinlahi.Core;
using Salinlahi.Player;
using Salinlahi.Audio;

namespace Salinlahi.Transitions
{
    public enum MatchProp { Proof, Envelope }

    /// Prop-centred match shots (screenplay §3). The camera dollies to a lock pose defined in the
    /// prop's own space, freezes, and the incoming room — rendered by a second camera at the same
    /// prop-relative pose — melts in from the prop's contact point. Inside the prop's silhouette
    /// the blend is by time only, so its outline, framing, angle and scale never change.
    public class MatchShotDirector : MonoBehaviour
    {
        public static MatchShotDirector I { get; private set; }

        public Camera incomingCamera;
        public RawImage overlay;
        public Volume focusVolume;          // global volume carrying the DOF used at lock
        public bool Running { get; private set; }

        public const float VerticalFov = 60f; // fill figures assume 60° (screenplay)
        Material _mat;
        RenderTexture _rt;
        DepthOfField _dof;

        // timing (seconds from hold completion)
        const float DollyEnd = 1.2f, LockEnd = 1.5f, CueAt = 1.5f, MeltStart = 2.0f, MeltEndIn = 3.6f, MeltEndOut = 3.2f;
        const float HoldAfter = 0.3f, ReleaseDur = 0.9f;

        void Awake()
        {
            I = this;
            if (overlay)
            {
                _mat = new Material(Shader.Find("Salinlahi/MatchComposite"));
                overlay.material = _mat;
                overlay.enabled = false;
                overlay.raycastTarget = false;
            }
            if (incomingCamera) incomingCamera.enabled = false;
            if (focusVolume && focusVolume.profile && focusVolume.profile.TryGet(out _dof)) focusVolume.weight = 0;
        }

        /// The constant lock matrix in a prop's local space: 40° above the surface, long edge
        /// upright (proof, 40 % of frame height) or level (envelope, 30 % of frame width).
        public static PoseTR LockPose(Transform prop, MatchProp kind, float aspect, Vector3 preferFrom)
        {
            var mf = prop.GetComponentInChildren<MeshFilter>();
            Bounds lb = mf && mf.sharedMesh ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, new Vector3(0.15f, 0.001f, 0.23f));
            Transform mt = mf ? mf.transform : prop;
            Vector3 centre = mt.TransformPoint(lb.center);
            // the two largest local axes span the sheet; the larger is the long edge
            Vector3 size = lb.size;
            int[] order = { 0, 1, 2 };
            Array.Sort(order, (a, b) => size[b].CompareTo(size[a]));
            Vector3 axL = Vector3.zero; axL[order[0]] = 1;
            Vector3 axS = Vector3.zero; axS[order[1]] = 1;
            Vector3 longW = mt.TransformVector(axL); float axisScale = longW.magnitude; longW /= Mathf.Max(axisScale, 1e-6f);
            float longLen = size[order[0]] * axisScale;   // world length of the long edge
            Vector3 shortW = mt.TransformVector(axS).normalized;
            Vector3 up = Vector3.up;
            Vector3 along = kind == MatchProp.Proof ? Vector3.ProjectOnPlane(longW, up).normalized : Vector3.ProjectOnPlane(shortW, up).normalized;
            // look from the side nearest the player so the dolly is short
            Vector3 toCam = Vector3.ProjectOnPlane(centre - preferFrom, up);
            if (Vector3.Dot(along, toCam) < 0) along = -along;
            float el = 40f * Mathf.Deg2Rad;
            Vector3 dir = (along * Mathf.Cos(el) - up * Mathf.Sin(el)).normalized;
            float t30 = Mathf.Tan(VerticalFov * 0.5f * Mathf.Deg2Rad);
            float dist = kind == MatchProp.Proof
                ? longLen * Mathf.Sin(el) / (2f * 0.40f * t30)
                : longLen / (2f * 0.30f * t30 * aspect);
            var world = new PoseTR(centre - dir * dist, Quaternion.LookRotation(dir, up));
            // express in prop space so both rooms share the exact same relative pose
            return PoseTR.Of(prop).Inverse().Mul(world);
        }

        public IEnumerator Run(Transform propOut, Transform propIn, MatchProp kind, bool entering,
                               string incomingCueClip, Func<Transform> onSwapGetAnchor, Action onSwap, Action onReleased,
                               RoomId fromRoom, RoomId toRoom)
        {
            Running = true;
            InputGate.Block("transition");
            var rig = PlayerRig.I;
            var mainCam = rig.cam;
            float aspect = mainCam.aspect;
            GameEvents.RaiseTransition(fromRoom, toRoom, kind.ToString());

            PoseTR lockLocal = LockPose(propOut, kind, aspect, mainCam.transform.position);
            PoseTR startPose = PoseTR.Of(mainCam.transform);
            float startFov = mainCam.fieldOfView;
            bool reduced = GameSettings.Data.reducedMotion;

            // incoming camera at the same prop-relative pose
            EnsureRT(mainCam);
            incomingCamera.enabled = true;
            incomingCamera.fieldOfView = VerticalFov;
            incomingCamera.targetTexture = _rt;
            CopyCameraData(mainCam, incomingCamera);

            float t = 0;
            bool cueFired = false, swapped = false, bedIn = false;
            float meltEnd = entering ? MeltEndIn : MeltEndOut;
            float seed = UnityEngine.Random.Range(0f, 100f);
            var audio = AudioDirector.I;
            if (audio) audio.FadeBed(fromRoom, 0.7f, 1.2f);
            while (t < meltEnd + HoldAfter)
            {
                t += Time.deltaTime;
                PoseTR lockW = PoseTR.Of(propOut).Mul(lockLocal);
                PoseTR inW = PoseTR.Of(propIn).Mul(lockLocal);
                incomingCamera.transform.SetPositionAndRotation(inW.pos, inW.rot);

                if (t < DollyEnd)
                {
                    float e = Ease.InOutCubic(t / DollyEnd);
                    rig.ForceOverride(PoseTR.Lerp(startPose, lockW, e), 1f);
                    rig.SetFovOverride(VerticalFov, e);
                    if (_dof != null) { focusVolume.weight = e * 0.6f; _dof.focusDistance.value = Vector3.Distance(lockW.pos, propOut.position); }
                }
                else
                {
                    rig.ForceOverride(lockW, 1f);
                    rig.SetFovOverride(VerticalFov, 1f);
                    float k = Mathf.Clamp01((t - DollyEnd) / (LockEnd - DollyEnd));
                    if (_dof != null) focusVolume.weight = reduced ? 0.6f : Mathf.Lerp(0.6f, 1f, k);
                }
                if (!cueFired && t >= CueAt)
                {
                    cueFired = true;
                    if (audio && !string.IsNullOrEmpty(incomingCueClip)) audio.Play(incomingCueClip, null, 0.9f, Bus.Sfx);
                    if (audio) { audio.FadeBed(fromRoom, 0f, 2.8f - CueAt); }
                }
                if (!bedIn && t >= MeltStart) { bedIn = true; if (audio) audio.FadeBed(toRoom, 1f, 3.0f - MeltStart); }

                // melt
                float m = Mathf.Clamp01((t - MeltStart) / (meltEnd - MeltStart));
                if (t >= MeltStart - 0.05f)
                {
                    overlay.enabled = true;
                    overlay.texture = _rt;
                    Vector2 origin = mainCam.WorldToViewportPoint(propOut.position);
                    _mat.SetVector("_Origin", origin);
                    _mat.SetFloat("_Aspect", aspect);
                    _mat.SetFloat("_Seed", seed);
                    _mat.SetFloat("_Radius", reduced ? Ease.Smooth(m) * 2.2f : Ease.InCubic(m) * 0.6f + Ease.Smooth(m) * 1.7f);
                    _mat.SetFloat("_Soft", reduced ? 0.35f : 0.07f);
                    _mat.SetFloat("_TimeBlend", Ease.Smooth(m));
                    SetQuad(mainCam, propOut);
                }
                if (!swapped && m >= 1f)
                {
                    swapped = true;
                    onSwap?.Invoke();
                    // the main camera takes over the incoming view at the identical pose
                    rig.SetAnchors(onSwapGetAnchor(), null, true);
                    rig.ForceOverride(inW, 1f);
                }
                if (swapped) rig.ForceOverride(inW, 1f);
                yield return null;
            }
            // main camera now renders the new room from the same pose: drop the overlay
            yield return new WaitForEndOfFrame();
            overlay.enabled = false;
            incomingCamera.enabled = false;
            if (audio) { audio.SetBedImmediate(fromRoom, 0f); }

            // release: ease to the seat/standing mark, focus opens
            rig.FocusOn(propIn.position, true);
            rig.ReleaseOverride(reduced ? 8f : 5.2f);
            float r = 0;
            onReleased?.Invoke();
            float inputAt = (entering ? 4.8f : 4.4f) - (meltEnd + HoldAfter);
            while (r < Mathf.Max(ReleaseDur, inputAt))
            {
                r += Time.deltaTime;
                float k = Mathf.Clamp01(r / ReleaseDur);
                rig.SetFovOverride(VerticalFov, 1f - Ease.Smooth(k));
                if (_dof != null) focusVolume.weight = 1f - Ease.Smooth(k);
                yield return null;
            }
            rig.SetFovOverride(VerticalFov, 0f);
            if (_dof != null) focusVolume.weight = 0;
            InputGate.Unblock("transition");
            Running = false;
            GameEvents.RaiseRoomEntered(toRoom);
        }

        void SetQuad(Camera cam, Transform prop)
        {
            var mf = prop.GetComponentInChildren<MeshFilter>();
            if (!mf || !mf.sharedMesh) return;
            var b = mf.sharedMesh.bounds;
            Vector3 size = b.size;
            int thin = size.x < size.y ? (size.x < size.z ? 0 : 2) : (size.y < size.z ? 1 : 2);
            Vector3 e0 = Vector3.zero, e1 = Vector3.zero;
            int a0 = (thin + 1) % 3, a1 = (thin + 2) % 3;
            e0[a0] = size[a0] * 0.5f * 1.03f; e1[a1] = size[a1] * 0.5f * 1.03f;
            Vector3 c = b.center;
            Vector2 P(Vector3 l) => cam.WorldToViewportPoint(mf.transform.TransformPoint(l));
            Vector2 p0 = P(c - e0 - e1), p1 = P(c + e0 - e1), p2 = P(c + e0 + e1), p3 = P(c - e0 + e1);
            _mat.SetVector("_Q01", new Vector4(p0.x, p0.y, p1.x, p1.y));
            _mat.SetVector("_Q23", new Vector4(p2.x, p2.y, p3.x, p3.y));
        }

        void EnsureRT(Camera main)
        {
            int w = Mathf.Max(64, main.pixelWidth), h = Mathf.Max(64, main.pixelHeight);
            if (_rt && _rt.width == w && _rt.height == h) return;
            if (_rt) { _rt.Release(); Destroy(_rt); }
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "MatchIncoming", antiAliasing = 1 };
            _rt.Create();
        }

        static void CopyCameraData(Camera from, Camera to)
        {
            to.nearClipPlane = from.nearClipPlane;
            to.farClipPlane = from.farClipPlane;
            to.cullingMask = from.cullingMask;
            to.clearFlags = from.clearFlags;
            to.backgroundColor = from.backgroundColor;
            var a = from.GetUniversalAdditionalCameraData();
            var b = to.GetUniversalAdditionalCameraData();
            b.renderPostProcessing = a.renderPostProcessing;
            b.antialiasing = a.antialiasing;
            b.volumeLayerMask = a.volumeLayerMask;
            b.renderShadows = true;
        }
    }
}
