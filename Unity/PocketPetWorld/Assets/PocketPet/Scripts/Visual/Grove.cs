using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// Trees that stand in their hundreds along the streets out west, drawn all the same ones at once instead of one by one: the same
    /// shapes at the same distances, for a handful of draws. Each tree keeps its own renderers (the tests look at them); they just
    /// don't draw. Shadows go in rings round the camera, so a tree across the street isn't drawn into every shadow picture.
    public class Grove : MonoBehaviour
    {
        /// For the tests: every tree draws itself again.
        public static bool Off { get => off; set { if (off == value) return; off = value; foreach (var g in all) g.Show(value); } }
        static bool off;
        static readonly HashSet<Grove> all = new HashSet<Grove>();

        struct Part { public Mesh Mesh; public int Sub; public Material Mat; public Matrix4x4 At; public bool Shade; }
        struct Level { public float Fills; public Part[] Parts; }
        Level[] levels; MeshRenderer[] own; Vector3 mid; float reach, size, seen; bool ready;

        /// Hands a tree over. Its place is read when it's switched on, because a piece of the land is made first and set down after.
        public static void Take(GameObject tree, float seenFrom = 0)
        {
            if (!SystemInfo.supportsInstancing || tree.GetComponent<Grove>() != null) return; var g = tree.AddComponent<Grove>(); g.seen = seenFrom; if (g.isActiveAndEnabled) { g.ready = false; g.Look(); }
        }

        void OnEnable() { all.Add(this); ready = false; Groves.Wake(); }
        void OnDisable() => all.Remove(this);
        void Show(bool on) { if (own != null) foreach (var r in own) if (r != null) r.forceRenderingOff = !on; var l = GetComponentInChildren<LODGroup>(true); if (l != null) l.enabled = on; }

        void Look()
        {
            ready = true; own = GetComponentsInChildren<MeshRenderer>(true); var group = GetComponentInChildren<LODGroup>(true); var some = new List<Level>(); Bounds? box = null;
            Part[] Of(IEnumerable<Renderer> rs)
            {
                var l = new List<Part>(); foreach (var r in rs)
                {
                    if (!(r is MeshRenderer) || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue; var mats = r.sharedMaterials; var at = r.transform.localToWorldMatrix; var b = f.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++) { var p = at.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1))); if (box == null) box = new Bounds(p, Vector3.zero); else { var x = box.Value; x.Encapsulate(p); box = x; } }
                    for (int s = 0; s < f.sharedMesh.subMeshCount && s < mats.Length; s++) if (mats[s] != null) { mats[s].enableInstancing = true; l.Add(new Part { Mesh = f.sharedMesh, Sub = s, Mat = mats[s], At = at, Shade = r.shadowCastingMode != ShadowCastingMode.Off }); }
                }
                return l.ToArray();
            }
            if (group != null) foreach (var l in group.GetLODs()) some.Add(new Level { Fills = l.screenRelativeTransitionHeight, Parts = Of(l.renderers) }); else some.Add(new Level { Fills = 0, Parts = Of(own) });
            levels = some.ToArray(); if (box == null) { levels = null; return; } mid = box.Value.center; reach = box.Value.extents.magnitude; size = group != null ? group.size * Mathf.Max(Mathf.Abs(group.transform.lossyScale.x), Mathf.Abs(group.transform.lossyScale.y), Mathf.Abs(group.transform.lossyScale.z)) : 0; Show(off);
        }

        // ---------- All of them, every frame ----------

        class Batch { public Mesh Mesh; public int Sub; public Material Mat; public ShadowCastingMode Shade; public readonly List<Matrix4x4> At = new List<Matrix4x4>(); public Bounds Box; }
        static readonly Dictionary<(Mesh, int, Material, int), Batch> batches = new Dictionary<(Mesh, int, Material, int), Batch>();
        static readonly Plane[] sides = new Plane[6];

        static void Draw()
        {
            var cam = Camera.main; if (off || all.Count == 0 || cam == null || !cam.isActiveAndEnabled) return;
            GeometryUtility.CalculateFrustumPlanes(cam, sides); var eye = cam.transform.position; float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), lod = QualitySettings.lodBias, shade = QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a ? a.shadowDistance : 90; foreach (var b in batches.Values) b.At.Clear();
            foreach (var g in all)
            {
                if (!g.ready) g.Look(); if (g.levels == null) continue; var to = g.mid - eye; float d = to.magnitude; if (g.seen > 0 && d > g.seen * Reach.Zoom) continue;
                bool inside = true; for (int i = 0; i < 6 && inside; i++) if (sides[i].GetDistanceToPoint(g.mid) < -g.reach) inside = false; bool near = d < shade + g.reach; if (!inside && !near) continue;
                int level = 0; if (g.size > 0) { float fills = g.size * lod / (2 * Mathf.Max(d, 0.1f) * half); while (level < g.levels.Length && fills < g.levels[level].Fills) level++; if (level == g.levels.Length) continue; }
                foreach (var p in g.levels[level].Parts)
                {
                    bool shades = near && p.Shade; if (!inside && !shades) continue; int ring = !shades ? 0 : (d < 14 ? 1 : d < 38 ? 2 : 3) + (inside ? 0 : 3); var key = (p.Mesh, p.Sub, p.Mat, ring);
                    if (!batches.TryGetValue(key, out var b)) batches[key] = b = new Batch { Mesh = p.Mesh, Sub = p.Sub, Mat = p.Mat, Shade = ring == 0 ? ShadowCastingMode.Off : ring < 4 ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly };
                    var box = new Bounds(g.mid, Vector3.one * (g.reach * 2)); if (b.At.Count == 0) b.Box = box; else b.Box.Encapsulate(box); b.At.Add(p.At);
                }
            }
            foreach (var b in batches.Values)
            {
                if (b.At.Count == 0 || b.Mesh == null || b.Mat == null) continue; var how = new RenderParams(b.Mat) { worldBounds = b.Box, shadowCastingMode = b.Shade, receiveShadows = true };
                for (int i = 0; i < b.At.Count; i += 400) Graphics.RenderMeshInstanced(how, b.Mesh, b.Sub, b.At, Mathf.Min(400, b.At.Count - i), i);
            }
        }

        /// Last of all in a frame, when the camera has stopped moving.
        [DefaultExecutionOrder(2000)]
        class Groves : MonoBehaviour
        {
            static Groves one; public static void Wake() { if (one != null) return; var go = new GameObject("Groves"); DontDestroyOnLoad(go); one = go.AddComponent<Groves>(); }
            void LateUpdate() => Draw();
        }
    }
}
