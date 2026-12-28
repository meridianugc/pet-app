using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Real fur on an animal from the art packs: rounds off its corners, then lays thin see-through skins
    /// over it, each with the cut ends of thousands of hairs (Shaders/Fur.shader). Bones and clips stay as they were.
    public static class Fur
    {
        class Skin
        {
            public List<Vector3> P = new List<Vector3>();
            public List<Dictionary<int, float>> W = new List<Dictionary<int, float>>();
            public List<int> T = new List<int>();     // three corners each
            public List<int> Zone = new List<int>();  // one per triangle
        }

        const int Skins = 14;
        static readonly Dictionary<string, (Mesh body, Mesh coat, int[] zones)> made = new Dictionary<string, (Mesh, Mesh, int[])>();

        /// length: how long the coat is, as a part of the animal's length.
        public static bool Grow(GameObject model, float length, System.Func<string, Color> color, System.Func<string, float> boneLength)
        {
            var smr = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) return false;
            var mats = smr.sharedMaterials; var template = Resources.Load<Material>("PocketPet/Fur");
            if (template == null) return false;
            string Name(int i) => i < mats.Length && mats[i] != null ? mats[i].name.Replace(" (Instance)", "") : "";
            bool Bare(int zone) { var n = Name(zone); return n.StartsWith("Eyes") || n == "Black"; }

            if (!made.TryGetValue(model.name, out var cut) || cut.body == null)
            {
                var src = smr.sharedMesh; var bones = smr.bones; var binds = src.bindposes;
                var round = Halve(Weld(src)); var fine = Halve(round);
                var size = src.bounds.size; float whole = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), hair = whole * length;

                // Which way the coat lies: from the head to the tail, and down.
                Vector3 At(string bone)
                {
                    for (int i = 0; i < bones.Length && i < binds.Length; i++) if (bones[i] != null && bones[i].name == bone) return binds[i].inverse.MultiplyPoint3x4(Vector3.zero);
                    return Vector3.zero;
                }
                Vector3 back = (At("Tail1") - At("Neck1")).normalized, down = (At("FrontLowerLeg.L") - At("FrontShoulder.L")).normalized;

                // The nose tip, for the short velvet of the muzzle.
                Vector3 nose = Vector3.zero; int seen = 0;
                for (int t = 0; t < round.Zone.Count; t++) if (Name(round.Zone[t]) == "Black") { nose += round.P[round.T[t * 3]]; seen++; }
                if (seen > 0) nose /= seen;

                float Long(Skin s, int v)
                {
                    float l = 0; foreach (var w in s.W[v]) l += w.Value * (w.Key < bones.Length && bones[w.Key] != null ? boneLength(bones[w.Key].name) : 1);
                    if (seen > 0) l *= Mathf.Lerp(0.16f, 1, Mathf.SmoothStep(0, 1, (s.P[v] - nose).magnitude / (whole * 0.17f)));
                    return l;
                }
                Color[] Paint(Skin s)
                {
                    var sum = new Color[s.P.Count]; var n = new float[s.P.Count];
                    for (int t = 0; t < s.Zone.Count; t++)
                    {
                        var c = Bare(s.Zone[t]) ? Color.clear : color(Name(s.Zone[t])).linear; float k = Bare(s.Zone[t]) ? 0.001f : 1;
                        for (int j = 0; j < 3; j++) { int v = s.T[t * 3 + j]; sum[v] += c * k; n[v] += k; }
                    }
                    for (int i = 0; i < sum.Length; i++) { sum[i] /= Mathf.Max(n[i], 0.0001f); sum[i].a = 1; }
                    return sum;
                }

                // The animal itself, rounded twice, one part per material.
                var body = new Mesh { name = model.name + " (rounded)", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                body.SetVertices(fine.P); body.SetColors(Paint(fine)); body.boneWeights = Weights(fine);
                var rest = new List<Vector4>(); foreach (var p in fine.P) rest.Add(new Vector4(p.x / whole, p.y / whole, p.z / whole, 0));
                body.SetUVs(0, rest); body.bindposes = binds; body.subMeshCount = src.subMeshCount;
                for (int z = 0; z < src.subMeshCount; z++)
                {
                    var tris = new List<int>();
                    for (int t = 0; t < fine.Zone.Count; t++) if (fine.Zone[t] == z) { tris.Add(fine.T[t * 3]); tris.Add(fine.T[t * 3 + 1]); tris.Add(fine.T[t * 3 + 2]); }
                    body.SetTriangles(tris, z);
                }
                body.SetNormals(Normals(fine)); body.RecalculateBounds(); body.UploadMeshData(true);

                // The coat: the once-rounded shape again and again, a little farther out each time.
                var normals = Normals(round); var paint = Paint(round); var weights = Weights(round); int count = round.P.Count;
                var cp = new List<Vector3>(count * Skins); var cn = new List<Vector3>(count * Skins); var cc = new List<Color>(count * Skins); var cu = new List<Vector4>(count * Skins); var cw = new BoneWeight[count * Skins]; var ct = new List<int>();
                var lens = new float[count]; for (int i = 0; i < count; i++) lens[i] = Long(round, i);
                var bare = new bool[count];
                for (int t = 0; t < round.Zone.Count; t++) if (Bare(round.Zone[t])) for (int j = 0; j < 3; j++) bare[round.T[t * 3 + j]] = true;
                for (int k = 0; k < Skins; k++)
                {
                    float h = (k + 1f) / Skins;
                    for (int i = 0; i < count; i++)
                    {
                        var n = normals[i]; float l = bare[i] ? 0 : hair * lens[i];
                        var lay = back + down * 0.55f; lay -= n * Vector3.Dot(lay, n);
                        cp.Add(round.P[i] + n * (l * h * (1 - 0.35f * h)) + lay * (l * h * h * 0.85f));
                        cn.Add(n); cc.Add(paint[i]);
                        cu.Add(new Vector4(round.P[i].x / whole, round.P[i].y / whole, round.P[i].z / whole, h));
                        cw[k * count + i] = weights[i];
                    }
                }
                // Every fourth skin first, then every second, then the rest: from a few steps away the skins sit closer together
                // than the dots of the screen, and the engine stops after the first seven or the first four of them.
                int quarter = 0, half = 0;
                for (int pass = 0; pass < 3; pass++)
                {
                    for (int k = Skins - 1; k >= 0; k--)
                    {
                        int turn = (Skins - 1 - k) % 4; if ((turn == 0 ? 0 : turn == 2 ? 1 : 2) != pass) continue;
                        for (int t = 0; t < round.Zone.Count; t++)
                            if (!Bare(round.Zone[t])) for (int j = 0; j < 3; j++) ct.Add(round.T[t * 3 + j] + k * count);
                    }
                    if (pass == 0) quarter = ct.Count; else if (pass == 1) half = ct.Count;
                }
                var coat = new Mesh { name = model.name + " (coat)", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                coat.SetVertices(cp); coat.SetNormals(cn); coat.SetColors(cc); coat.SetUVs(0, cu); coat.boneWeights = cw; coat.bindposes = binds;
                coat.SetTriangles(ct, 0); coat.RecalculateBounds();
                float r = coat.bounds.extents.magnitude; MeshThin.Steps(coat, 9 * r, 2.2f, r, ct.Count, half, quarter);   // Mochi: about 4 and 9 meters
                coat.UploadMeshData(true);
                made[model.name] = cut = (body, coat, null);
            }

            // Wet eyes and nose, short undercoat everywhere else.
            var under = new Material(template) { name = "Undercoat" }; under.SetFloat("_Under", 1);
            for (int i = 0; i < mats.Length; i++)
            {
                string n = Name(i);
                if (!Bare(i)) { mats[i] = under; continue; }
                var wet = Resources.Load<Material>("PocketPet/PersonEye"); if (wet == null) continue;
                wet = new Material(wet) { name = n };
                wet.SetColor("_BaseColor", Shapes.Hex(n == "Eyes_White" ? "#4A3220" : n == "Eyes_Pupil" ? "#2E1A0E" : n == "Black" ? "#1B1819" : "#100B09"));
                wet.SetFloat("_Gain", 1); wet.SetFloat("_Bump", 0); wet.SetFloat("_Smoothness", n == "Black" ? 0.62f : 0.95f);
                mats[i] = wet;
            }
            smr.sharedMesh = cut.body; smr.sharedMaterials = mats;

            var go = new GameObject("Coat"); go.transform.SetParent(smr.transform.parent, false);
            go.transform.localPosition = smr.transform.localPosition; go.transform.localRotation = smr.transform.localRotation; go.transform.localScale = smr.transform.localScale;
            var hairs = go.AddComponent<SkinnedMeshRenderer>();
            hairs.sharedMesh = cut.coat; hairs.bones = smr.bones; hairs.rootBone = smr.rootBone; hairs.localBounds = smr.localBounds;
            hairs.sharedMaterial = new Material(template) { name = "Coat" };
            hairs.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The hairs themselves only when you can make them out.
            var group = model.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.05f, new Renderer[] { smr, hairs }), new LOD(0.004f, new Renderer[] { smr }) });
            group.RecalculateBounds();
            return true;
        }

        /// Joins corners that sit in the same place, so the skin is one closed sheet.
        static Skin Weld(Mesh m)
        {
            var s = new Skin(); var v = m.vertices; var bw = m.boneWeights; float grid = 1f / (m.bounds.size.magnitude * 2e-5f);
            var at = new Dictionary<Vector3Int, int>(); var map = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(v[i].x * grid), Mathf.RoundToInt(v[i].y * grid), Mathf.RoundToInt(v[i].z * grid));
                if (!at.TryGetValue(key, out int to))
                {
                    at[key] = to = s.P.Count; s.P.Add(v[i]);
                    var w = new Dictionary<int, float>();
                    void Add(int b, float k) { if (k > 0) { w.TryGetValue(b, out float was); w[b] = was + k; } }
                    if (i < bw.Length) { Add(bw[i].boneIndex0, bw[i].weight0); Add(bw[i].boneIndex1, bw[i].weight1); Add(bw[i].boneIndex2, bw[i].weight2); Add(bw[i].boneIndex3, bw[i].weight3); }
                    s.W.Add(w);
                }
                map[i] = to;
            }
            for (int z = 0; z < m.subMeshCount; z++)
            {
                var t = m.GetTriangles(z);
                for (int i = 0; i < t.Length; i += 3)
                {
                    int a = map[t[i]], b = map[t[i + 1]], c = map[t[i + 2]];
                    if (a == b || b == c || a == c) continue;
                    s.T.Add(a); s.T.Add(b); s.T.Add(c); s.Zone.Add(z);
                }
            }
            return s;
        }

        /// Loop subdivision: four triangles from each, corners eased toward their neighbors.
        static Skin Halve(Skin s)
        {
            var o = new Skin(); int n = s.P.Count;
            var edges = new Dictionary<long, (int a, int b, int c, int d)>();
            long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            for (int t = 0; t < s.T.Count; t += 3)
                for (int j = 0; j < 3; j++)
                {
                    int a = s.T[t + j], b = s.T[t + (j + 1) % 3], c = s.T[t + (j + 2) % 3]; var k = Key(a, b);
                    edges[k] = edges.TryGetValue(k, out var e) ? (e.a, e.b, e.c, c) : (a, b, c, -1);
                }
            var sum = new Vector3[n]; var num = new int[n]; var rim = new Vector3[n]; var rims = new int[n];
            foreach (var e in edges.Values)
            {
                sum[e.a] += s.P[e.b]; num[e.a]++; sum[e.b] += s.P[e.a]; num[e.b]++;
                if (e.d < 0) { rim[e.a] += s.P[e.b]; rims[e.a]++; rim[e.b] += s.P[e.a]; rims[e.b]++; }
            }
            for (int i = 0; i < n; i++)
            {
                if (rims[i] >= 2) o.P.Add(s.P[i] * 0.75f + rim[i] / rims[i] * 0.25f);
                else if (num[i] < 3) o.P.Add(s.P[i]);
                else { float beta = num[i] == 3 ? 0.1875f : 3f / (8 * num[i]); o.P.Add(s.P[i] * (1 - num[i] * beta) + sum[i] * beta); }
                o.W.Add(s.W[i]);
            }
            var mid = new Dictionary<long, int>();
            foreach (var kv in edges)
            {
                var e = kv.Value; mid[kv.Key] = o.P.Count;
                o.P.Add(e.d < 0 ? (s.P[e.a] + s.P[e.b]) * 0.5f : (s.P[e.a] + s.P[e.b]) * 0.375f + (s.P[e.c] + s.P[e.d]) * 0.125f);
                var w = new Dictionary<int, float>();
                foreach (var x in s.W[e.a]) w[x.Key] = x.Value * 0.5f;
                foreach (var x in s.W[e.b]) { w.TryGetValue(x.Key, out float was); w[x.Key] = was + x.Value * 0.5f; }
                o.W.Add(w);
            }
            for (int t = 0; t < s.Zone.Count; t++)
            {
                int a = s.T[t * 3], b = s.T[t * 3 + 1], c = s.T[t * 3 + 2], ab = mid[Key(a, b)], bc = mid[Key(b, c)], ca = mid[Key(c, a)];
                void Tri(int x, int y, int z) { o.T.Add(x); o.T.Add(y); o.T.Add(z); o.Zone.Add(s.Zone[t]); }
                Tri(a, ab, ca); Tri(ab, b, bc); Tri(ca, bc, c); Tri(ab, bc, ca);
            }
            return o;
        }

        static Vector3[] Normals(Skin s)
        {
            // The model can be tiny in its own units: work at a size where its small faces still have a direction.
            var n = new Vector3[s.P.Count]; float big = 0; foreach (var p in s.P) big = Mathf.Max(big, p.magnitude); big = 100 / Mathf.Max(big, 1e-9f);
            for (int t = 0; t < s.T.Count; t += 3)
            {
                int a = s.T[t], b = s.T[t + 1], c = s.T[t + 2]; var f = Vector3.Cross((s.P[b] - s.P[a]) * big, (s.P[c] - s.P[a]) * big);
                n[a] += f; n[b] += f; n[c] += f;
            }
            for (int i = 0; i < n.Length; i++) n[i] = n[i].normalized;
            return n;
        }

        static BoneWeight[] Weights(Skin s)
        {
            var o = new BoneWeight[s.P.Count]; var list = new List<KeyValuePair<int, float>>();
            for (int i = 0; i < o.Length; i++)
            {
                list.Clear(); list.AddRange(s.W[i]); list.Sort((x, y) => y.Value.CompareTo(x.Value));
                float sum = 0; for (int k = 0; k < 4 && k < list.Count; k++) sum += list[k].Value; if (sum <= 0) sum = 1;
                var w = new BoneWeight();
                if (list.Count > 0) { w.boneIndex0 = list[0].Key; w.weight0 = list[0].Value / sum; }
                if (list.Count > 1) { w.boneIndex1 = list[1].Key; w.weight1 = list[1].Value / sum; }
                if (list.Count > 2) { w.boneIndex2 = list[2].Key; w.weight2 = list[2].Value / sum; }
                if (list.Count > 3) { w.boneIndex3 = list[3].Key; w.weight3 = list[3].Value / sum; }
                o[i] = w;
            }
            return o;
        }
    }
}
