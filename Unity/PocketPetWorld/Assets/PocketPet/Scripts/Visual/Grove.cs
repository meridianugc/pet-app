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
        /// For the tests: no trees at all.
        public static bool Gone;
        static readonly HashSet<Grove> all = new HashSet<Grove>();
        /// Is something at a spot, so wide and up to so high, wholly behind a building? Asked for each tree every sixteenth frame.
        public static System.Func<Vector3, float, float, bool> Hid; static int round;

        struct Part { public Mesh Mesh; public int Sub; public Material Mat; public Matrix4x4 At; public bool Shade; }
        struct Level { public float Fills; public Part[] Parts; }
        Level[] levels; bool byMeters, hid; MeshRenderer[] own; Vector3 mid; float reach, size, seen; bool ready;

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
            if (group != null) foreach (var l in group.GetLODs()) some.Add(new Level { Fills = l.screenRelativeTransitionHeight, Parts = Of(l.renderers) }); else { some.Add(new Level { Fills = 0, Parts = Of(own) }); Thinner(some); }
            levels = some.ToArray(); if (box == null) { levels = null; return; } mid = box.Value.center; reach = box.Value.extents.magnitude; size = group != null ? group.size * PocketPet.Num.Max(Mathf.Abs(group.transform.lossyScale.x), Mathf.Abs(group.transform.lossyScale.y), Mathf.Abs(group.transform.lossyScale.z)) : 0; Show(off);
        }

        // ---------- The same tree from down the street ----------

        const float Second = 50, Third = 120;
        static readonly Dictionary<(Mesh, int), Mesh> thin = new Dictionary<(Mesh, int), Mesh>();

        /// Palms come as one shape with every leaflet in it. From down the street a third of the leaflets, each that much wider, fill the
        /// same crown; farther off a sixth do.
        void Thinner(List<Level> some)
        {
            byMeters = false; if (!name.StartsWith("palm")) return; var full = some[0].Parts; foreach (var p in full) if (!p.Mesh.isReadable) return; if (full.Length == 0) return;
            foreach (int keep in new[] { 3, 6 }) { var l = new Part[full.Length]; for (int i = 0; i < l.Length; i++) { l[i] = full[i]; l[i].Mesh = Thin(full[i].Mesh, keep); } some.Add(new Level { Parts = l }); } byMeters = true;
        }

        static Mesh Thin(Mesh m, int keep)
        {
            if (thin.TryGetValue((m, keep), out var made) && made != null) return made; var v = m.vertices; var n = m.normals; var u = m.uv; var up = new int[v.Length]; for (int i = 0; i < up.Length; i++) up[i] = i;
            int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            var subs = new List<int[]>(); for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); subs.Add(t); for (int i = 0; i < t.Length; i += 3) { up[Top(t[i + 1])] = Top(t[i]); up[Top(t[i + 2])] = Top(t[i]); } }
            var leaf = new Dictionary<int, List<int>>(); var order = new List<int>(); foreach (var t in subs) for (int i = 0; i < t.Length; i += 3) { int k = Top(t[i]); if (!leaf.TryGetValue(k, out var l)) { leaf[k] = l = new List<int>(); order.Add(k); } l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]); }
            var gone = new HashSet<int>(); int nth = 0; float wide = keep * 0.85f;
            foreach (int k in order)
            {
                var l = leaf[k]; if (l.Count > 12) continue; if (nth++ % keep != 0) { gone.Add(k); continue; } var c = Vector3.zero; var on = new HashSet<int>(l); foreach (int i in on) c += v[i]; c /= on.Count;
                var a = Vector3.zero; foreach (int i in on) foreach (int j in on) if ((v[i] - v[j]).sqrMagnitude > a.sqrMagnitude) a = v[i] - v[j]; a.Normalize(); foreach (int i in on) { var off = v[i] - c; var along = a * Vector3.Dot(off, a); v[i] = c + along + (off - along) * wide; }
            }
            var map = new Dictionary<int, int>(); var V = new List<Vector3>(); var N = new List<Vector3>(); var U = new List<Vector2>(); var T = new List<List<int>>();
            foreach (var t in subs) { var l = new List<int>(); T.Add(l); for (int i = 0; i < t.Length; i++) { int q = t[i]; if (gone.Contains(Top(q))) continue; if (!map.TryGetValue(q, out int to)) { map[q] = to = V.Count; V.Add(v[q]); if (n.Length > 0) N.Add(n[q]); if (u.Length > 0) U.Add(u[q]); } l.Add(to); } }
            made = new Mesh { name = m.name + " thin " + keep }; made.SetVertices(V); if (N.Count > 0) made.SetNormals(N); if (U.Count > 0) made.SetUVs(0, U); made.subMeshCount = T.Count; for (int s = 0; s < T.Count; s++) made.SetTriangles(T[s], s); made.RecalculateTangents(); made.RecalculateBounds(); made.UploadMeshData(true); return thin[(m, keep)] = made;
        }

        // ---------- All of them, every frame ----------

        class Batch { public Mesh Mesh; public int Sub; public Material Mat; public ShadowCastingMode Shade; public readonly List<Matrix4x4> At = new List<Matrix4x4>(); public Bounds Box; }
        static readonly Dictionary<(Mesh, int, Material, int), Batch> batches = new Dictionary<(Mesh, int, Material, int), Batch>();
        static readonly Plane[] sides = new Plane[6];

        static void Draw()
        {
            var cam = Camera.main; if (off || Gone || all.Count == 0 || cam == null || !cam.isActiveAndEnabled) return;
            GeometryUtility.CalculateFrustumPlanes(cam, sides); var eye = cam.transform.position; float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), lod = QualitySettings.lodBias, shade = QualitySettings.renderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset a ? a.shadowDistance : 90; foreach (var b in batches.Values) b.At.Clear(); round++; int nth = 0;
            foreach (var g in all)
            {
                if (!g.ready) g.Look(); if (g.levels == null) continue; if (((nth++ + round) & 15) == 0) g.hid = Hid != null && Hid(g.mid, g.reach * 0.75f, g.mid.y + g.reach); var to = g.mid - eye; float d = to.magnitude; if (g.seen > 0 && d > g.seen * Reach.Zoom) continue;
                bool inside = true; for (int i = 0; i < 6 && inside; i++) if (sides[i].GetDistanceToPoint(g.mid) < -g.reach) inside = false; if (g.hid && d > 20) inside = false; bool near = d < shade + g.reach; if (!inside && !near) continue;
                int level = 0; if (g.size > 0) { float fills = g.size * lod / (2 * Mathf.Max(d, 0.1f) * half); while (level < g.levels.Length && fills < g.levels[level].Fills) level++; if (level == g.levels.Length) continue; }
                bool light = g.byMeters && d > 14 * Reach.Zoom; if (g.byMeters) { level = d < Second * Reach.Zoom ? 0 : d < Third * Reach.Zoom ? 1 : 2; if (light && near) Put(g, g.levels[2].Parts, d < 38 ? 5 : 6, true); }
                // A leafy tree's shadow past a few steps is thrown by its next lighter shape: on the ground it's the same dapple.
                else if (near && g.size > 0 && d > 18 * Reach.Zoom && level + 1 < g.levels.Length) { light = true; Put(g, g.levels[level + 1].Parts, d < 38 ? 5 : 6, true); }
                foreach (var p in g.levels[level].Parts)
                {
                    bool shades = near && p.Shade && !light; if (!inside && !shades) continue; int ring = !shades ? 0 : (d < 14 ? 1 : d < 38 ? 2 : 3) + (inside ? 0 : 3); var key = (p.Mesh, p.Sub, p.Mat, ring);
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

        /// How many trees there are of each version right now, and how heavy each is (tests).
        public static string Tally()
        {
            var l = new List<(long all, string line)>(); foreach (var kv in batches) { var b = kv.Value; if (b.At.Count == 0 || b.Mesh == null) continue; long one = b.Mesh.GetIndexCount(b.Sub) / 3; l.Add((one * b.At.Count, $"{b.At.Count} x {b.Mesh.name} {one} {(b.Shade == ShadowCastingMode.Off ? "" : b.Shade == ShadowCastingMode.On ? "+shadow" : "shadow only")}")); }
            l.Sort((a, b) => b.all.CompareTo(a.all)); string s = ""; for (int i = 0; i < l.Count && i < 12; i++) s += (i > 0 ? "; " : "") + l[i].line; return s;
        }

        static void Put(Grove g, Part[] parts, int ring, bool shadeOnly)
        {
            foreach (var p in parts)
            {
                if (shadeOnly && !p.Shade) continue; var key = (p.Mesh, p.Sub, p.Mat, ring); if (!batches.TryGetValue(key, out var b)) batches[key] = b = new Batch { Mesh = p.Mesh, Sub = p.Sub, Mat = p.Mat, Shade = ShadowCastingMode.ShadowsOnly };
                var box = new Bounds(g.mid, Vector3.one * (g.reach * 2)); if (b.At.Count == 0) b.Box = box; else b.Box.Encapsulate(box); b.At.Add(p.At);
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
