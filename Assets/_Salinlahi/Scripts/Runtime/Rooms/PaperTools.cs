using System.Collections;
using UnityEngine;
using Salinlahi.Core;

namespace Salinlahi.Rooms
{
    /// Maps a paper sheet's front-face UV (0..1) to local positions, by reading the generated grid.
    public class PaperUV
    {
        public Vector3 origin, uAxis, vAxis, normal;
        public bool valid;

        public PaperUV(Mesh m)
        {
            var verts = m.vertices; var uvs = m.uv; var nrm = m.normals;
            if (uvs == null || uvs.Length != verts.Length) return;
            // the front face has the largest "up" normal component; corners at uv (0,0), (1,0), (0,1)
            int i00 = -1, i10 = -1, i01 = -1;
            float best00 = -9, best10 = -9, best01 = -9;
            Vector3 up = Vector3.up;
            for (int i = 0; i < verts.Length; i++)
            {
                float upness = nrm != null && nrm.Length == verts.Length ? Vector3.Dot(nrm[i], up) : verts[i].y;
                if ((uvs[i] - new Vector2(0, 0)).sqrMagnitude < 1e-6f && upness > best00) { best00 = upness; i00 = i; }
                if ((uvs[i] - new Vector2(1, 0)).sqrMagnitude < 1e-6f && upness > best10) { best10 = upness; i10 = i; }
                if ((uvs[i] - new Vector2(0, 1)).sqrMagnitude < 1e-6f && upness > best01) { best01 = upness; i01 = i; }
            }
            if (i00 < 0 || i10 < 0 || i01 < 0) return;
            origin = verts[i00]; uAxis = verts[i10] - origin; vAxis = verts[i01] - origin;
            normal = Vector3.Cross(vAxis, uAxis).normalized;
            if (Vector3.Dot(normal, Vector3.up) < 0) normal = -normal;
            valid = true;
        }

        public Vector3 Local(float u, float v, float lift = 0.0004f) => origin + uAxis * u + vAxis * v + normal * lift;
    }

    /// The handwritten last line, revealed left-to-right as the pen moves (F04).
    public class LastLineReveal : MonoBehaviour
    {
        Material _mat;
        Transform _quad;
        float _width;
        public float Progress { get; private set; }

        public static LastLineReveal Create(Transform page, Material inkLine, Vector2 uvMin, Vector2 uvMax)
        {
            var mf = page.GetComponent<MeshFilter>();
            if (!mf) return null;
            var map = new PaperUV(mf.sharedMesh);
            if (!map.valid) return null;
            var go = new GameObject("LastLineReveal");
            go.transform.SetParent(page, false);
            var r = go.AddComponent<LastLineReveal>();
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "LastLineInk";
            q.transform.SetParent(go.transform, false);
            Vector3 a = map.Local(uvMin.x, uvMin.y), b = map.Local(uvMax.x, uvMin.y), c = map.Local(uvMin.x, uvMax.y);
            Vector3 right = (b - a), upv = (c - a);
            r._width = right.magnitude;
            // quad pivot at the left edge so scaling grows to the right
            go.transform.localPosition = a + upv * 0.5f;
            go.transform.localRotation = Quaternion.LookRotation(-map.normal, upv.normalized) ;
            q.transform.localPosition = new Vector3(-r._width * 0.5f, 0, 0);
            q.transform.localScale = new Vector3(r._width, upv.magnitude, 1);
            // orient so +X of the quad runs along the line
            go.transform.localRotation = Quaternion.LookRotation(-map.normal, upv.normalized);
            if (Vector3.Dot(go.transform.localRotation * Vector3.left, right) < 0)
                q.transform.localPosition = new Vector3(r._width * 0.5f, 0, 0);
            r._quad = q.transform;
            r._mat = new Material(inkLine);
            q.GetComponent<MeshRenderer>().sharedMaterial = r._mat;
            q.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.SetProgress(0);
            return r;
        }

        public void SetProgress(float p)
        {
            Progress = Mathf.Clamp01(p);
            if (!_quad) return;
            bool flipped = _quad.localPosition.x > 0;
            float w = Mathf.Max(0.0001f, _width * Progress);
            _quad.localScale = new Vector3(w, _quad.localScale.y, 1);
            _quad.localPosition = new Vector3((flipped ? 1 : -1) * w * 0.5f, 0, 0);
            if (_mat.HasProperty("_BaseMap_ST")) _mat.SetVector("_BaseMap_ST", new Vector4(Progress, 1, flipped ? 1 - Progress : 0, 0));
            _quad.gameObject.SetActive(Progress > 0.001f);
        }

        /// Local position (page space) of the pen tip for a given progress along the line.
        public Vector3 PenPointWorld(float p)
        {
            bool flipped = _quad && _quad.localPosition.x > 0;
            Vector3 local = new Vector3((flipped ? 1 : -1) * _width * Mathf.Clamp01(p), 0, 0);
            return transform.TransformPoint(local);
        }
    }

    /// Runtime fold rig: the page becomes hinged panels so it can fold in half and in half again.
    public class PaperFolder : MonoBehaviour
    {
        Transform _panelA, _panelB, _hinge;
        Material _front, _back;
        Vector3 _o, _u, _v, _n;

        public static PaperFolder Create(Transform page)
        {
            var mf = page.GetComponent<MeshFilter>();
            var mr = page.GetComponent<MeshRenderer>();
            if (!mf || !mr) return null;
            var map = new PaperUV(mf.sharedMesh);
            if (!map.valid) return null;
            var pf = new GameObject("PageFoldRig").AddComponent<PaperFolder>();
            pf.transform.SetParent(page.parent, false);
            pf.transform.SetPositionAndRotation(page.position, page.rotation);
            pf.transform.localScale = page.localScale;
            pf._front = mr.sharedMaterials[0];
            pf._back = mr.sharedMaterials.Length > 1 ? mr.sharedMaterials[1] : mr.sharedMaterials[0];
            pf._o = map.origin; pf._u = map.uAxis; pf._v = map.vAxis; pf._n = map.normal;
            return pf;
        }

        Transform Panel(string n, Vector2 uv0, Vector2 uv1, Transform parent, Vector3 pivotLocal)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pivotLocal;
            var m = new Mesh();
            Vector3 P(float u, float v, float lift) => _o + _u * u + _v * v + _n * lift - pivotLocal;
            var verts = new[] { P(uv0.x, uv0.y, 0.0001f), P(uv1.x, uv0.y, 0.0001f), P(uv1.x, uv1.y, 0.0001f), P(uv0.x, uv1.y, 0.0001f),
                                P(uv0.x, uv0.y, -0.0001f), P(uv1.x, uv0.y, -0.0001f), P(uv1.x, uv1.y, -0.0001f), P(uv0.x, uv1.y, -0.0001f) };
            var uv = new[] { new Vector2(uv0.x, uv0.y), new Vector2(uv1.x, uv0.y), new Vector2(uv1.x, uv1.y), new Vector2(uv0.x, uv1.y),
                             new Vector2(1 - uv0.x, uv0.y), new Vector2(1 - uv1.x, uv0.y), new Vector2(1 - uv1.x, uv1.y), new Vector2(1 - uv0.x, uv1.y) };
            m.vertices = verts; m.uv = uv;
            m.subMeshCount = 2;
            bool upFacing = Vector3.Dot(Vector3.Cross(_u, _v), _n) > 0;
            m.SetTriangles(upFacing ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }, 0);
            m.SetTriangles(upFacing ? new[] { 4, 6, 5, 4, 7, 6 } : new[] { 4, 5, 6, 4, 6, 7 }, 1);
            m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { _front, _back };
            return go.transform;
        }

        /// Fold once across: the top half (v 0.5..1) rotates over the bottom half.
        public IEnumerator FoldOnce(float dur)
        {
            Vector3 hingeL = _o + _v * 0.5f;
            _panelA = Panel("Bottom", new Vector2(0, 0), new Vector2(1, 0.5f), transform, Vector3.zero);
            _hinge = new GameObject("Hinge1").transform; _hinge.SetParent(transform, false); _hinge.localPosition = hingeL;
            _panelB = Panel("Top", new Vector2(0, 0.5f), new Vector2(1, 1), _hinge, hingeL);
            Vector3 axis = _u.normalized;
            Vector3 c = (_o + _u * 0.5f + _v * 0.75f) - hingeL;
            float sgn = Vector3.Dot(Quaternion.AngleAxis(10f, axis) * c, _n) > 0 ? 1f : -1f;
            yield return Rotate(_hinge, axis, 178f * sgn, dur);
            _hinge.localPosition += _n * 0.0004f;
        }

        /// Fold again: the right half of the folded stack (u 0.5..1) rotates over the left.
        public IEnumerator FoldTwice(float dur)
        {
            var h2 = new GameObject("Hinge2").transform; h2.SetParent(transform, false);
            Vector3 hingeL = _o + _u * 0.5f;
            h2.localPosition = hingeL;
            // re-parent right halves of both layers under the second hinge
            foreach (var p in new[] { _panelA, _panelB })
            {
                var right = Split(p);
                right.SetParent(h2, true);
            }
            Vector3 c = (_o + _u * 0.75f + _v * 0.25f) - hingeL;
            float sgn = Vector3.Dot(Quaternion.AngleAxis(10f, _v.normalized) * c, _n) > 0 ? 1f : -1f;
            yield return Rotate(h2, _v.normalized, 178f * sgn, dur);
        }

        Transform Split(Transform panel)
        {
            // build the right half as its own panel copy and shrink the original to the left half
            var mf = panel.GetComponent<MeshFilter>();
            var src = mf.sharedMesh;
            var v = src.vertices; var uv = src.uv;
            var left = Instantiate(src); var right = Instantiate(src);
            var lv = left.vertices; var rv = right.vertices;
            var luv = left.uv; var ruv = right.uv;
            Vector3 c = (v[0] + v[1]) * 0.5f, c2 = (v[3] + v[2]) * 0.5f;
            Vector3 c4 = (v[4] + v[5]) * 0.5f, c6 = (v[7] + v[6]) * 0.5f;
            lv[1] = c; lv[2] = c2; lv[5] = c4; lv[6] = c6;
            rv[0] = c; rv[3] = c2; rv[4] = c4; rv[7] = c6;
            Vector2 mu = (uv[0] + uv[1]) * 0.5f, mu2 = (uv[3] + uv[2]) * 0.5f, mu4 = (uv[4] + uv[5]) * 0.5f, mu6 = (uv[7] + uv[6]) * 0.5f;
            luv[1] = mu; luv[2] = mu2; luv[5] = mu4; luv[6] = mu6;
            ruv[0] = mu; ruv[3] = mu2; ruv[4] = mu4; ruv[7] = mu6;
            left.vertices = lv; left.uv = luv; left.RecalculateBounds();
            right.vertices = rv; right.uv = ruv; right.RecalculateBounds();
            mf.sharedMesh = left;
            var go = new GameObject(panel.name + "_R");
            go.transform.SetParent(panel.parent, false);
            go.transform.localPosition = panel.localPosition; go.transform.localRotation = panel.localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = right;
            go.AddComponent<MeshRenderer>().sharedMaterials = panel.GetComponent<MeshRenderer>().sharedMaterials;
            return go.transform;
        }

        static IEnumerator Rotate(Transform t, Vector3 axisLocalParent, float deg, float dur)
        {
            var r0 = t.localRotation;
            for (float k = 0; k < 1;)
            {
                k = Mathf.Min(1, k + Time.deltaTime / Mathf.Max(0.01f, dur));
                t.localRotation = Quaternion.AngleAxis(deg * Ease.InOutCubic(k), axisLocalParent) * r0;
                yield return null;
            }
        }
    }
}
