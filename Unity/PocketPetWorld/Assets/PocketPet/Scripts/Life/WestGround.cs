using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The West's land and roads as shapes: bluffs, beach, canyons and mountains as one surface with no seams, and
    /// the asphalt, curbs, lines and sidewalks laid over it. All in shore metres (West.cs).
    public partial class Town
    {
        /// A surface over a grid of points, with ground patterns laid in metres. Where grass, dirt and sand meet they run into each other
        /// across a square: the neighbour's ground is laid over it once more, fading out (Soil.shader).
        class LandSkin
        {
            static readonly Dictionary<Material, (int rank, Material over)> soils = new Dictionary<Material, (int rank, Material over)>(); static Material soil; static bool looked;

            /// The fading twin of a natural ground, null for roads, paving and water, which end in a clean line.
            static Material Over(Material m, out int rank)
            {
                rank = -1; if (m == null) return null; if (!looked) { looked = true; soil = Resources.Load<Material>("PocketPet/Soil"); } if (soil == null) return null;
                if (!soils.TryGetValue(m, out var s) || s.rank >= 0 && s.over == null)
                {
                    bool soft = m.name == "Surf grass" || m.name == "Surf dirt" || m.name == "Surf sand" || m.name == "Surf snow" || m.name == "Surf rock" || m.name == "Surf gravel";
                    s = (soft ? s.rank > 0 ? s.rank : soils.Count + 1 : -1, null); if (soft) s.over = new Material(m) { name = "Soil " + m.name, shader = soil.shader, renderQueue = 2005 + Mathf.Min(s.rank, 90) }; soils[m] = s;
                }
                rank = s.rank; return s.over;
            }

            readonly List<Color32> tint = new List<Color32>(); bool blended;

            readonly Dictionary<Material, List<int>> parts = new Dictionary<Material, List<int>>();
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> u = new List<Vector2>();

            /// p[i, j]: i along +x, j along +z. pick gives the ground of each square, null for a hole.
            public void Add(Vector3[,] p, System.Func<int, int, Vector3, Vector3, Material> pick) { var all = AddSteps(p, pick); while (all.MoveNext()) { } }
            public IEnumerator AddSteps(Vector3[,] p, System.Func<int, int, Vector3, Vector3, Material> pick)
            {
                int w = p.GetLength(0), h = p.GetLength(1), at = v.Count;
                for (int i = 0; i < w; i++)
                {
                    if (Pace.Long) yield return null; float along = 0;
                    for (int j = 0; j < h; j++)
                    {
                        if (j > 0) { var d = p[i, j] - p[i, j - 1]; along += Mathf.Sqrt(d.y * d.y + d.z * d.z); }
                        var a = p[Mathf.Min(i + 1, w - 1), j] - p[Mathf.Max(i - 1, 0), j]; var b = p[i, Mathf.Min(j + 1, h - 1)] - p[i, Mathf.Max(j - 1, 0)];
                        var nn = Vector3.Cross(b, a); v.Add(p[i, j]); n.Add(nn.sqrMagnitude > 1e-8f ? nn.normalized : Vector3.up); u.Add(new Vector2(p[i, j].x, along + p[i, 0].z) / 2);
                    }
                }
                // What lies on every square, and what lies just past the edge, so that the next piece agrees about the seam.
                var on = new Material[w + 1, h + 1];
                for (int i = -1; i < w; i++)
                    for (int j = -1; j < h; j++)
                    {
                        if (Pace.Long) yield return null; int I = Mathf.Clamp(i, 0, w - 2), J = Mathf.Clamp(j, 0, h - 2); Vector3 a = p[I, J], b = p[I, J + 1], c = p[I + 1, J + 1], d = p[I + 1, J], mid = (a + b + c + d) / 4;
                        if (i != I) mid += (d - a) * (i - I); if (j != J) mid += (b - a) * (j - J); on[i + 1, j + 1] = pick(I, J, mid, Vector3.Cross(c - a, d - b).normalized);
                    }
                // Level ground with nothing else laid over it: a row of such squares is one long piece, which looks the same.
                bool Flat(int k) => n[k].y > 0.99999f;
                bool Even(int i, int j)
                {
                    int a = at + i * h + j, b = a + 1, c = a + h + 1, d = a + h; float y = v[a].y; if (!Flat(a) || !Flat(b) || !Flat(c) || !Flat(d) || Mathf.Abs(v[b].y - y) > 0.0005f || Mathf.Abs(v[c].y - y) > 0.0005f || Mathf.Abs(v[d].y - y) > 0.0005f || Mathf.Abs(v[a].x - v[b].x) > 0.0005f || Mathf.Abs(v[c].x - v[d].x) > 0.0005f) return false;
                    var mine = on[i + 1, j + 1]; if (Over(mine, out _) == null) return true; for (int x = i; x <= i + 2; x++) for (int z = j; z <= j + 2; z++) { var o = on[x, z]; if (o != null && o != mine && Over(o, out _) != null) return false; } return true;
                }
                void Long(Material m, List<int> t, int a, int b, int step) { int c = b + step, d = a + step; t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); if (Twin) Afar(m, a, b, c, d, false); }
                var rest = Twin ? new bool[w, h] : null; var under = Shade(p, on, w, h); while (under.MoveNext()) yield return null;
                for (int i = 0; i + 1 < w; i++)
                    for (int j = 0; j + 1 < h; j++)
                    {
                        if (Pace.Long) yield return null; Vector3 a = p[i, j], b = p[i, j + 1], c = p[i + 1, j + 1], d = p[i + 1, j]; var m = on[i + 1, j + 1]; if (m == null) continue;
                        if (!parts.TryGetValue(m, out var t)) parts[m] = t = new List<int>();
                        int k = at + i * h + j; if (Even(i, j)) { int r = j + 1; while (r + 1 < h && on[i + 1, r + 1] == m && Even(i, r)) r++; Long(m, t, k, k + r - j, h); j = r - 1; continue; }
                        bool flip = Mathf.Abs(a.y - c.y) > Mathf.Abs(b.y - d.y);
                        if (flip) { t.Add(k); t.Add(k + 1); t.Add(k + h); t.Add(k + 1); t.Add(k + h + 1); t.Add(k + h); }
                        else { t.Add(k); t.Add(k + 1); t.Add(k + h + 1); t.Add(k); t.Add(k + h + 1); t.Add(k + h); }
                        Blend(on, i, j, m, at, h, flip); if (rest != null) rest[i, j] = true;
                    }
                if (rest == null) yield break;
                // The simple copy: four squares in a row, or two, are one wherever the land between them runs straight to within a few centimetres.
                for (int j = 0; j + 1 < h; j++)
                    for (int i = 0; i + 1 < w;)
                    {
                        if (Pace.Long) yield return null; if (!rest[i, j]) { i++; continue; } var m = on[i + 1, j + 1]; int run = 1;
                        for (int want = 4; want > 1 && run == 1; want /= 2)
                        {
                            if (i % want != 0 || i + want >= w) continue; bool fits = true;
                            for (int q = 1; q < want && fits; q++) { float f = q / (float)want; fits = rest[i + q, j] && on[i + q + 1, j + 1] == m && Mathf.Abs(Mathf.Lerp(p[i, j].y, p[i + want, j].y, f) - p[i + q, j].y) < 0.07f && Mathf.Abs(Mathf.Lerp(p[i, j + 1].y, p[i + want, j + 1].y, f) - p[i + q, j + 1].y) < 0.07f; }
                            if (fits) run = want;
                        }
                        int k = at + i * h + j, e = k + run * h; Afar(m, k, k + 1, e + 1, e, Mathf.Abs(v[k].y - v[e + 1].y) > Mathf.Abs(v[k + 1].y - v[e].y)); i += run;
                    }
            }

            /// Also make the simple copy that stands in when you're far away: every ground in its average color, all in one go instead of a dozen.
            public bool Twin; Material ink; readonly List<Vector3> av = new List<Vector3>(), an = new List<Vector3>(); readonly List<Vector2> au = new List<Vector2>(); readonly List<int> aTri = new List<int>(); readonly Dictionary<(int, Material), int> aAt = new Dictionary<(int, Material), int>();
            void Afar(Material m, int ka, int kb, int kc, int kd, bool flip)
            {
                if (!Kit.FarInk(m, out var shared, out var dot)) return; ink = ink != null ? ink : shared;
                int P(int q) { if (aAt.TryGetValue((q, m), out int i)) return i; aAt[(q, m)] = i = av.Count; av.Add(v[q]); an.Add(n[q]); au.Add(dot); return i; }
                int a = P(ka), b = P(kb), c = P(kc), d = P(kd); if (flip) { aTri.Add(a); aTri.Add(b); aTri.Add(d); aTri.Add(b); aTri.Add(c); aTri.Add(d); } else { aTri.Add(a); aTri.Add(b); aTri.Add(c); aTri.Add(a); aTri.Add(c); aTri.Add(d); }
            }
            public GameObject BuildAfar(Transform parent, string name)
            {
                if (ink == null || aTri.Count == 0) return null; Kit.InkDry(); var mesh = new Mesh { name = Kit.KitMesh, indexFormat = av.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(av); mesh.SetNormals(an); mesh.SetUVs(0, au); mesh.SetTriangles(aTri, 0); mesh.RecalculateBounds(); MeshPack.Early(mesh);
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = ink; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.SetActive(false); return go;
            }

            readonly List<Vector3> dark = new List<Vector3>(); readonly List<int> darkAt = new List<int>();

            /// What throws the land's shadow: one plain surface of every other point, a little lower, instead of every ground and every blend of two grounds.
            IEnumerator Shade(Vector3[,] p, Material[,] on, int w, int h)
            {
                int[] Every(int n) { var l = new List<int>(); for (int i = 0; i < n - 1; i += 2) l.Add(i); l.Add(n - 1); return l.ToArray(); } int[] x = Every(w), z = Every(h); int at = dark.Count;
                // Ground that lies level for a way round has nothing below it to throw a shadow on.
                bool Level(int a0, int a1, int b0, int b1) { float lo = 1e9f, hi = -1e9f; for (int a = Mathf.Max(0, a0 - 2); a <= Mathf.Min(w - 1, a1 + 2); a++) for (int b = Mathf.Max(0, b0 - 2); b <= Mathf.Min(h - 1, b1 + 2); b++) { float y = p[a, b].y; if (y < lo) lo = y; if (y > hi) hi = y; } return hi - lo < 0.25f; }
                foreach (int i in x) foreach (int j in z) dark.Add(p[i, j] + Vector3.down * 0.3f);
                for (int i = 0; i + 1 < x.Length; i++) for (int j = 0; j + 1 < z.Length; j++)
                {
                    if (Pace.Long) yield return null; bool whole = true; for (int a = x[i]; a < x[i + 1]; a++) for (int b = z[j]; b < z[j + 1]; b++) if (on[a + 1, b + 1] == null) whole = false; if (!whole || Level(x[i], x[i + 1], z[j], z[j + 1])) continue;
                    int k = at + i * z.Length + j, q = k + z.Length; darkAt.Add(k); darkAt.Add(k + 1); darkAt.Add(q + 1); darkAt.Add(k); darkAt.Add(q + 1); darkAt.Add(q);
                }
            }

            readonly List<(int rank, Material m, Material over)> near = new List<(int rank, Material m, Material over)>();

            /// Lays the grounds of the squares around square i, j over it, each as strong at a corner as its share of the squares that meet there.
            void Blend(Material[,] on, int i, int j, Material mine, int at, int h, bool flip)
            {
                if (Over(mine, out int own) == null) return; near.Clear();
                for (int x = i; x <= i + 2; x++) for (int z = j; z <= j + 2; z++) { var o = on[x, z]; if (o == mine || o == null) continue; var over = Over(o, out int rank); if (over != null && !near.Exists(q => q.m == o)) near.Add((rank, o, over)); }
                if (near.Count == 0) return; near.Sort((a, b) => a.rank.CompareTo(b.rank)); while (tint.Count < v.Count) tint.Add(new Color32(255, 0, 0, 255)); blended = true;
                float Share(int cx, int cz, Material m) { int n = 0; for (int x = 0; x < 2; x++) for (int z = 0; z < 2; z++) if (on[i + cx + x, j + cz + z] == m) n++; return n; }
                for (int q = 0; q < near.Count; q++)
                {
                    var (rank, m, over) = near[q]; int k = v.Count;
                    for (int cx = 0; cx < 2; cx++)
                        for (int cz = 0; cz < 2; cz++)
                        {
                            // Later grounds are laid over earlier ones, so each only needs its share of what is there so far.
                            float s = Share(cx, cz, m), under = Share(cx, cz, mine); for (int e = 0; e < q; e++) under += Share(cx, cz, near[e].m);
                            int from = at + (i + cx) * h + j + cz; v.Add(v[from]); n.Add(n[from]); u.Add(u[from]); tint.Add(new Color32((byte)Mathf.RoundToInt(255 * s / (s + under)), (byte)(rank > own ? 255 : 0), 0, 255));
                        }
                    if (!parts.TryGetValue(over, out var t)) parts[over] = t = new List<int>();
                    if (flip) { t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k + 1); t.Add(k + 3); t.Add(k + 2); }
                    else { t.Add(k); t.Add(k + 1); t.Add(k + 3); t.Add(k); t.Add(k + 3); t.Add(k + 2); }
                }
            }

            /// Leaves the ground open where a ramp goes down to a garage.
            IEnumerator OpenCuts()
            {
                while (blended && tint.Count < v.Count) tint.Add(new Color32(255, 0, 0, 255));
                Rect all = default; { float x0 = 1e9f, x1 = -1e9f, z0 = 1e9f, z1 = -1e9f; foreach (var p in v) { if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x; if (p.z < z0) z0 = p.z; if (p.z > z1) z1 = p.z; } if (x1 > x0) all = Rect.MinMaxRect(x0, z0, x1, z1); }
                foreach (var (hole, y) in Kit.Cuts)
                {
                    if (!hole.Overlaps(all)) continue;
                    foreach (var t in parts.Values)
                    {
                        int count = t.Count, kept = 0; var add = new List<int>();
                        for (int i = 0; i < count; i += 3)
                        {
                            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                            if (a.x > hole.xMax && b.x > hole.xMax && c.x > hole.xMax || a.x < hole.xMin && b.x < hole.xMin && c.x < hole.xMin || a.z > hole.yMax && b.z > hole.yMax && c.z > hole.yMax || a.z < hole.yMin && b.z < hole.yMin && c.z < hole.yMin || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > y + 1.5f) { t[kept++] = t[i]; t[kept++] = t[i + 1]; t[kept++] = t[i + 2]; continue; }
                            // What lies past each side of the hole stays; what's left after four sides is the hole.
                            var rest = new List<int> { t[i], t[i + 1], t[i + 2] };
                            for (int side = 0; side < 4 && rest.Count > 2; side++)
                            {
                                float Past(Vector3 w) => side == 0 ? hole.xMin - w.x : side == 1 ? w.x - hole.xMax : side == 2 ? hole.yMin - w.z : w.z - hole.yMax;
                                var beyond = new List<int>(); var within = new List<int>();
                                for (int j = 0; j < rest.Count; j++)
                                {
                                    int f = rest[j], g = rest[(j + 1) % rest.Count]; float p = Past(v[f]), q = Past(v[g]); if (p >= 0) beyond.Add(f); if (p <= 0) within.Add(f);
                                    if (p > 0 && q < 0 || p < 0 && q > 0) { float s = p / (p - q); beyond.Add(v.Count); within.Add(v.Count); v.Add(Vector3.Lerp(v[f], v[g], s)); Between(f, g, s); }
                                }
                                for (int j = 1; j + 1 < beyond.Count; j++) { add.Add(beyond[0]); add.Add(beyond[j]); add.Add(beyond[j + 1]); } rest = within;
                            }
                        }
                        t.RemoveRange(kept, count - kept); t.AddRange(add); if (Pace.Long) yield return null;
                    }
                }
                void Between(int f, int g, float s) { n.Add(Vector3.Lerp(n[f], n[g], s).normalized); u.Add(Vector2.Lerp(u[f], u[g], s)); if (blended) tint.Add(Color32.Lerp(tint[f], tint[g], s)); }
            }

            public GameObject Built;
            public GameObject Build(Transform parent, string name, bool shade = false) { var all = BuildSteps(parent, name, shade); while (all.MoveNext()) { } return Built; }
            public IEnumerator BuildSteps(Transform parent, string name, bool shade = false)
            {
                if (Kit.Cuts != null) { var open = OpenCuts(); while (open.MoveNext()) yield return null; }
                var mesh = new Mesh { name = Kit.KitMesh, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, u); if (Pace.Long) yield return null; if (blended) { while (tint.Count < v.Count) tint.Add(new Color32(255, 0, 0, 255)); mesh.SetColors(tint); } mesh.subMeshCount = parts.Count; int s = 0; var mats = new List<Material>();
                foreach (var kv in parts) { mesh.SetTriangles(kv.Value, s++); mats.Add(kv.Key); if (Pace.Long) yield return null; }
                mesh.RecalculateTangents(); if (Pace.Long) yield return null; mesh.RecalculateBounds(); MeshPack.Early(mesh);
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (shade && darkAt.Count > 0)
                {
                    if (Pace.Long) yield return null;
                    var low = new Mesh { name = Kit.KitMesh, indexFormat = dark.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; low.SetVertices(dark); low.SetTriangles(darkAt, 0); low.RecalculateNormals(); low.RecalculateBounds(); MeshPack.Early(low);
                    var s2 = new GameObject(name + " shade"); s2.transform.SetParent(go.transform, false); s2.AddComponent<MeshFilter>().sharedMesh = low; var t = s2.AddComponent<MeshRenderer>(); t.sharedMaterial = WestPaved; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
                Built = go;
            }
        }

        static float[] westRows;
        /// Metres from the highway at which the land is measured: close together on the bluffs, wide apart far away.
        static float[] WestRows()
        {
            if (westRows != null) return westRows;
            var l = new List<float> { -620, -420, -300, -270, -255, -240, -228, -214, -200, -175, -160, -150, -143, -136, -129, -122, -110, -95, -80, -65, -52, -40, -28, -18, -14, -6, 6, 14, 16, 17.5f };
            for (float d = 19; d < 50; d += 1.5f) l.Add(d); for (float d = 50; d < 104; d += 4.5f) l.Add(d); l.Add(104); l.Add(104);
            for (float d = 108; d < 240; d += 5) l.Add(d); for (float d = 240; d < 480; d += 6) l.Add(d); for (float d = 480; d < 800; d += 16) l.Add(d); for (float d = 800; d < 1100; d += 32) l.Add(d); for (float d = 1100; d < 3800; d += 36) l.Add(d); foreach (float d in new[] { 3800f, 3806, 3811, 3816, 3844, 3872, 3877, 3882, 3890 }) l.Add(d); foreach (float d in new[] { 3950f, 4020, 4090, 4160, 4170 }) l.Add(d);
            return westRows = l.ToArray();
        }

        static Material WestLand(Vector3 c, Vector3 n)
        {
            float d = c.z - West.C(c.x), x = c.x; float steep = 1 - n.y; if (West.InDesert(x, c.z)) return Mathf.PerlinNoise(x * 0.006f + 40, c.z * 0.006f + 12) > 0.6f ? WestDesertPale : WestDesertSand;
            if (West.OnOceanHill(x, c.z)) return steep > 0.16f ? WestSage : WestLawn;
            // South of the marina the city gives way to the Ballona wetlands: low green and gold, as far as you see.
            if (x > West.MarinaX1 + 4 && d > 17.4f && d < 480) return Mathf.PerlinNoise(x * 0.006f + 33, c.z * 0.011f + 71) > 0.52f ? WestDry : WestSage;
            if (x > 470 && d > -14 && d < 480) return WestPaved;
            if (d < -14) return d < -132 ? WetSand : WestSand;
            if (d < 17.4f) return WestShoulder;
            if (West.InArroyo(x, c.z)) return steep > 0.1f ? WestSage : Mathf.PerlinNoise(x * 0.03f + 5, c.z * 0.03f + 9) > 0.5f ? WestLawn : WestDry;
            // North of the last streets by the river nothing is paved: grass and brush up to the hills.
            if (x < -714 && x > -1120 && c.z > (x < -915 ? 3045 : 3215) && c.z < 4170 && !(x > West.NorthFlat.xMin && x < West.NorthFlat.xMax && c.z > West.NorthFlat.yMin && c.z < West.NorthFlat.yMax) && West.InLA(x, c.z)) return Mathf.PerlinNoise(x * 0.02f + 11, c.z * 0.02f + 47) > 0.56f ? WestSage : WestDry;
            if (c.z > West.InlandEnd && West.InLA(x, c.z)) return c.z > 3804 && c.z < 3886 && x > -800 ? WestWalk : WestRoad;
            if (d > 480)
            {
                // Chaparral in dark drifts over the slopes, thicker in the draws; gold grass on the easy ground, bare earth where it's steepest.
                float brush = Mathf.PerlinNoise(x * 0.011f + 90, c.z * 0.011f + 90) * 0.65f + Mathf.PerlinNoise(x * 0.037f + 20, c.z * 0.037f + 50) * 0.35f;
                return steep > 0.14f ? brush > 0.47f || steep < 0.24f && brush > 0.4f ? WestSage : WestScree : brush > 0.53f ? WestSage : WestDry;
            }
            if (steep > 0.13f) return c.y - West.Top(x) * 0.6f > 3 && steep < 0.2f ? WestDry : WestCliff;
            if (x > -790 && x < 330)
            {
                // Beside the highway's cut the bank ends in dry grass, and nothing is paved at its foot.
                if (c.y < West.Top(x) - 1.5f) return d < 60 ? WestShoulder : WestDry;
                return d < 56 && x < 60 ? WestLawn : West.CutSide(x, c.z) < 40 ? WestDry : WestPaved;
            }
            if (West.InVillage(x, c.z)) return West.Built(x, c.z) ? WestPaved : WestLawn;
            if (x < -2100 && MalibuGround(x, d, c.y) is Material malibu) return malibu;
            return x < -1000 && x > -1640 && d < 128 ? WestLawn : WestDry;
        }

        static readonly Material WestSand = Surf.Get("sand", "#E6D2A6", 1, true), WestShoulder = Surf.Get("dirt", "#B7A488", 1, true), WestCliff = Surf.Get("dirt", "#C2A06F", 0.7f, true), WestScree = Surf.Get("dirt", "#9C8A64", 0.4f, true),
            WestDry = Surf.Get("grass", "#A3A062", 1, true), WestSage = Surf.Get("grass", "#73804C", 0.6f, true), WestLawn = Surf.Get("grass", "#7FA24C", 1, true), WestPaved = Surf.Get("paving", "#CFC8BB"), WestWalk = Surf.Get("concrete", "#CDC6B8"),
            WestRoad = Surf.Get("asphalt", "#55575B"), WestDesertSand = Surf.Get("dirt", "#D2B78A", 0.5f, true), WestDesertPale = Surf.Get("dirt", "#DCC69C", 0.4f, true), WestCurb = Surf.Get("concrete", "#B9B3A6"), WestSea = Surf.Water("#1F6F86", 0.05f);

        /// The land from the sea bed to the mountains, a strip of coast at a time.
        IEnumerator WestLandSteps(Transform holder)
        {
            westFar.Clear(); westAfar.Clear(); farTowns.Clear(); farTownOf.Clear(); farRows.Clear(); farRowOf.Clear(); WestStage = "ground"; foreach (var m in new[] { WestDry, WestSage, TxGrass, TxGreen, TxStraw, PoppyGround }) if (m != null) Meadow.Country.Add(m); const float x0 = -2100;
            // (from, to, step): fine along the city, coarse beyond it. Malibu's fine ground goes up piece by piece (WestMalibuGround).
            var strips = new List<(float a, float b, float step)>();
            for (float x = -9620; x < West.GroundX0 - 1; x += 780) strips.Add((x, Mathf.Min(x + 780, West.GroundX0), 60)); for (float x = West.GroundX0; x < x0 - 1; x += 200) strips.Add((x, x + 200, 25)); for (float x = x0; x < 1300; x += 100) strips.Add((x, x + 100, 4)); for (float x = 1300; x < 3900; x += 725) strips.Add((x, x + 725, 29));
            foreach (var (a, b, step) in strips)
            {
                var made = new GameObject[1]; var one = WestStrip(holder, a, b, step, made); while (one.MoveNext()) yield return null; if (b <= x0 + 1 && a >= West.GroundX0 - 1) westFar["ground" + Mathf.RoundToInt(a)] = made[0]; yield return null;
            }
            for (float x = ValleyA; x < ValleyB - 1; x += 100) { var one = WestStrip(holder, x, x + 100, 4, new GameObject[1], ValleyD); while (one.MoveNext()) yield return null; yield return null; }
            WestStage = "pass"; { var pass = PassGroundSteps(holder); while (pass.MoveNext()) yield return null; }
            WestStage = "sea";
            var sea = new LandSkin(); var q = new Vector3[53, 21];
            for (int i = 0; i <= 52; i++) for (int j = 0; j <= 20; j++) q[i, j] = V(-9500 + i * 250, West.SeaY, -4600 + 4490 * (1 - Mathf.Pow(1 - j / 20f, 2)) + West.C(Mathf.Min(-9500 + i * 250, 0)) * j / 20f);
            sea.Add(q, (i, j, c, n) => WestSea); var go = sea.Build(holder, "Pacific"); go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// Strips of coast and their simple copies: which one stands depends on how far along the coast you are from it.
        readonly List<(GameObject near, GameObject afar, float a, float b)> westAfar = new List<(GameObject, GameObject, float, float)>();
        void LandTick(Vector3 cam)
        {
            var s = West.S(cam.x, cam.z); float x = s.x, up = Mathf.Max(0, cam.y - West.TownY - 20);
            // Between the houses of downtown the street hides the land a few blocks on.
            float far = s.y > 62 && s.y < West.InlandEnd && x > -1000 && x < 160 ? cam.y < West.TownY + 9 ? 110 : 190 : s.y >= West.InlandEnd && cam.y < West.TownY + 9 && West.InLA(x, s.y) ? 130 : 300;
            foreach (var (near, afar, a, b) in westAfar) { if (near == null || afar == null) continue; float d = Mathf.Max(0, Mathf.Max(a - x, x - b)) + up; bool on = near.activeSelf ? d < far : d < far - 30; if (near.activeSelf != on) { near.SetActive(on); afar.SetActive(!on); } }
        }

        /// Where Malibu's coarse land gives way to a finer one, for the Valley in the mountains behind it: along the coast, and metres inland.
        const float ValleyA = -2900, ValleyB = -2100, ValleyD = 800;
        /// One strip of the land, from a to b along the coast. fine: only from so many metres inland on.
        IEnumerator WestStrip(Transform holder, float a, float b, float step, GameObject[] made, float fine = -1)
        {
            var rows = WestRows(); if (fine > 0) rows = System.Array.FindAll(rows, q => q >= fine - 0.5f); bool deep = step < 5 && b > West.Arroyo.xMin && a < West.Arroyo.xMax; var extra = new HashSet<float>(); if (deep) { var more = new List<float>(rows); for (float q = 3583; q < 3799; q += 6) { bool near = false; foreach (float o in rows) if (Mathf.Abs(o - q) < 1) near = true; if (!near) { more.Add(q); extra.Add(q); } } more.Sort(); rows = more.ToArray(); } int h = rows.Length;
            {
                int w = Mathf.RoundToInt((b - a) / step) + 1; var p = new Vector3[w, h];
                for (int i = 0; i < w; i++)
                {
                    float x = a + (b - a) * i / (w - 1), c = West.C(x);
                    for (int j = 0; j < h; j++)
                    {
                        if (Pace.Long) yield return null;
                        // The last rows straighten out and end where the net of the east begins (WestTexasBuild.cs), the very last one under its edge.
                        float z = rows[j] < 3000 ? c + rows[j] : rows[j] + c * Mathf.Clamp01((West.TxFrom - rows[j]) / (West.TxFrom - 3000)), y = j == h - 1 ? West.NetX0 < x && x < West.NetX1 ? West.East(x, West.TxFrom) - 6 : West.East(x, West.TxFrom) - 0.06f : West.Ground(x, z, j + 1 < h && rows[j + 1] == rows[j]);
                        // Under a road the land dips out of the way.
                        if (rows[j] > -16 && rows[j] < 480 && (Mathf.Abs(rows[j]) < 13.8f && x < 120 || West.Bedded(x, z)) || z > West.InlandEnd + 4 && West.InLA(x, z) && (z < 3800 || z > 3890 && West.InEastLA(x, z, -1) || West.InPasadena(x, z)) || West.InOceanPark(x, z) || West.OnRunway(x, z)) y -= 0.35f; else if (West.InDesert(x, z)) y -= 0.06f;
                        // Its first row lies on the edge of the coarse land, straight from point to point.
                        if (fine > 0 && j == 0) { float x0 = a + Mathf.Floor((x - a) / 25 + 0.001f) * 25, u = (x - x0) / 25; y = Mathf.Lerp(West.Ground(x0, West.C(x0) + rows[0]), West.Ground(x0 + 25, West.C(x0 + 25) + rows[0]), u); z = Mathf.Lerp(West.C(x0), West.C(x0 + 25), u) + rows[0]; }
                        p[i, j] = V(x, y, z);
                    }
                    // Where the next strip has only the coarse rows, the finer ones between them lie on its straight edge.
                    if (deep && (i == 0 && a < West.Arroyo.xMin || i == w - 1 && b > West.Arroyo.xMax)) for (int j = 1; j < h - 1; j++) { if (!extra.Contains(rows[j])) continue; int u = j - 1, d = j + 1; while (extra.Contains(rows[u])) u--; while (extra.Contains(rows[d])) d++; p[i, j] = Vector3.Lerp(p[i, u], p[i, d], (rows[j] - rows[u]) / (rows[d] - rows[u])); }
                    if (i % 3 == 2) yield return null;
                }
                var skin = new LandSkin { Twin = step < 5 && (a >= -2101 || fine > 0) };
                var lay = skin.AddSteps(p, (i, j, c, n) => c.x > 900 && (West.InCanal(c.x, c.z) || West.InBasin(c.x, c.z)) || step < 5 && c.x < -4100 && West.InLagoon(c.x, c.z - West.C(c.x)) ? null : rows[j] == rows[j + 1] && Mathf.Abs(c.x - West.TubeX) < 27 ? null : West.PassCut(c.x, c.z) ? null : fine < 0 && c.x > ValleyA && c.x < ValleyB && rows[j] >= ValleyD - 1 ? null : rows[j + 1] <= 104 && rows[j + 1] > 99 && Mathf.Abs(c.x - West.TubeX) < 27 && rows[j] == rows[j + 1] ? null : WestLand(c, n)); while (lay.MoveNext()) yield return null;
                lay = skin.BuildSteps(holder, "Coast " + a, true); while (lay.MoveNext()) yield return null; made[0] = skin.Built; if (skin.Twin) { yield return null; var afar = skin.BuildAfar(holder, "Coast afar " + a); if (afar != null) westAfar.Add((made[0], afar, a, b)); }
            }
        }

        // ---------- Roads ----------

        /// The road from s0 to s1: asphalt, lines, curbs, sidewalks and crosswalks.
        IEnumerator WestRoadSteps(West.Road r, float s0, float s1)
        {
            var k = new Kit { Chart = true }; int rank = West.Roads.IndexOf(r) % 23; float up = r.Rise >= 0 ? r.Rise : 0.036f - rank * 0.0016f, H = r.Half; var white = Pt("#F1EFE8", 0.2f); var yellow = Pt("#F2B92E", 0.25f);
            // The same street under its next name is no corner.
            bool Other(West.Road o) => o != r && o != r.Prev && o != r.Next;
            // Four metres at a time, one near a corner, so curbs and sidewalks end right where the other street begins.
            var pts = new List<(Vector3 p, Vector3 right, float s)>(); var stops = new List<float> { s0 };
            while (stops[stops.Count - 1] < s1 - 0.01f)
            {
                if (Pace.Long) yield return null; float s = stops[stops.Count - 1]; var p = r.At(s, out _); bool corner = false;
                foreach (var o in West.Roads) { if (!Other(o)) continue; float reach = o.Half + H + 12; if (p.x < o.Box.xMin - reach || p.x > o.Box.xMax + reach || p.z < o.Box.yMin - reach || p.z > o.Box.yMax + reach) continue; if (o.Off(p.x, p.z, out _, out _) < reach) { corner = true; break; } }
                float to = s + (corner ? 0.8f : 4); stops.Add(to > s1 - 0.3f ? s1 : to);
            }
            int n = stops.Count - 1;
            for (int i = 0; i <= n; i++) { float s = stops[i]; var p = r.At(s, out _); var d0 = r.Dir(s - 2); var d1 = r.Dir(s + 2); var d = d0 + d1; d.y = 0; d.Normalize(); pts.Add((p, V(d.z, 0, -d.x), s)); }
            Vector3 At((Vector3 p, Vector3 right, float s) q, float lat, float y) { var at = q.p + q.right * lat; if (r.Onto.Length > 0) at.y = r.Lie(at.x, at.z, at.y); at.y += y; return at; }
            void Strip(Material m, int i, float l0, float y0, float l1, float y1) { var a = pts[i]; var b = pts[i + 1]; k.Quad(m, At(a, l0, y0), At(b, l0, y0), At(b, l1, y1), At(a, l1, y1), new Vector2(l0, a.s) / 2, new Vector2(l0, b.s) / 2, new Vector2(l1, b.s) / 2, new Vector2(l1, a.s) / 2); }
            // Another road here? Then no curb, no sidewalk and no lines run through it.
            bool Met(Vector3 q, float pad) { foreach (var o in West.Roads) { if (!Other(o)) continue; float reach = o.Half + pad; if (q.x < o.Box.xMin - reach || q.x > o.Box.xMax + reach || q.z < o.Box.yMin - reach || q.z > o.Box.yMax + reach) continue; if (o.Off(q.x, q.z, out float y, out float along) >= reach || Mathf.Abs(y - q.y) >= 2) continue; if (along < 0.01f && Behind(o, q, 0) > 1.5f || along > o.Len - 0.01f && Behind(o, q, o.Len) > 1.5f) continue; return true; } return false; }
            // How far past a street's end: across the road it opens onto, the far sidewalk runs on.
            static float Behind(West.Road o, Vector3 q, float end) { var e = o.At(end, out _); var d = o.Dir(end < 1 ? 2 : end - 2); return ((q.x - e.x) * d.x + (q.z - e.z) * d.z) * (end < 1 ? -1 : 1); }
            // Grass keeps right out of every other street, its sidewalks and its own strip of grass.
            bool Open(Vector3 q) { foreach (var o in West.Roads) { if (!Other(o)) continue; float reach = o.Half + o.Walk + 2.2f; if (q.x < o.Box.xMin - reach || q.x > o.Box.xMax + reach || q.z < o.Box.yMin - reach || q.z > o.Box.yMax + reach) continue; if (o.Off(q.x, q.z, out _, out _) < reach) return false; } return true; }
            static bool Dash(float s) => Mathf.FloorToInt((s + 0.01f) / 4) % 3 == 0;
            for (int i = 0; i < n; i++)
            {
                var a = pts[i]; var b = pts[i + 1]; var mid = (a.p + b.p) / 2; bool tube = r == West.Pch && mid.z > West.PortalZ;
                Strip(WestRoad, i, -H, up, H, up); bool met = Met(mid, 1.5f);
                foreach (int e in new[] { -1, 1 })
                {
                    var side = mid + a.right * e * (H + 1); if (Met(side, 0.2f)) continue; float w = tube ? 0.6f : r.Walk;
                    void S(Material m, float l0, float y0, float l1, float y1) { if (e > 0) Strip(m, i, l0, y0, l1, y1); else Strip(m, i, -l1, y1, -l0, y0); }
                    // Out in the country there is no curb: gravel, and the desert.
                    if (r.Country) { S(WestShoulder, H - 0.02f, up, H + w, 0.01f); S(WestShoulder, H + w, 0.01f, H + w + 1.2f, -0.25f); if (!met) S(white, H - 0.45f, up + 0.008f, H - 0.32f, up + 0.008f); continue; }
                    S(WestCurb, H - 0.02f, up, H, 0.14f); S(WestCurb, H, 0.14f, H + 0.3f, 0.14f); S(WestWalk, H + 0.3f, 0.14f, H + w, 0.13f); S(WestCurb, H + w, 0.13f, H + w + 0.7f, -0.6f);
                    // Grass right up to the sidewalk, laid along it, over the edge of the land behind.
                    if (r.Verge && !r.Townlike(mid.x) && Open(mid + a.right * e * (H + w)) && Open(mid + a.right * e * (H + w + 3.4f)))
                    {
                        var spot = mid + a.right * e * (H + w + 2); var grass = WestLand(V(spot.x, Mathf.Max(spot.y, West.Top(spot.x)), spot.z), Vector3.up);
                        if (r == West.Incline) grass = WestDry; if (grass != WestPaved) { S(grass, H + w - 0.02f, 0.1f, H + w + 2.2f, 0.05f); S(grass, H + w + 2.2f, 0.05f, H + w + 3.4f, -0.6f); }
                    }
                    if (!met) S(white, H - 0.45f, up + 0.008f, H - 0.32f, up + 0.008f);
                }
                if (met) { if (Pace.Long) yield return null; continue; }
                float y = up + 0.008f;
                if (r == West.Pch)
                {
                    // Two lanes each way with a turning lane between: solid yellow outside, dashes inside.
                    foreach (int e in new[] { -1, 1 }) { Strip(yellow, i, e * 1.7f - 0.06f, y, e * 1.7f + 0.06f, y); if (Dash(a.s)) { Strip(yellow, i, e * 1.45f - 0.06f, y, e * 1.45f + 0.06f, y); Strip(white, i, e * 5.6f - 0.07f, y, e * 5.6f + 0.07f, y); } }
                }
                else
                {
                    foreach (int e in new[] { -1, 1 }) Strip(yellow, i, e * 0.13f - 0.055f, y, e * 0.13f + 0.055f, y);
                    if (r.Lanes == 4 && Dash(a.s)) foreach (int e in new[] { -1, 1 }) Strip(white, i, e * (H * 0.46f) - 0.06f, y, e * (H * 0.46f) + 0.06f, y);
                }
                if (i % 12 == 11 || Pace.Long) yield return null;
            }
            // Where a street opens onto another its asphalt runs on under that one, whatever angle they meet at.
            foreach (int e in new[] { 0, 1 })
            {
                if (e == 0 ? s0 > 0.1f || r.Prev != null : s1 < r.Len - 0.1f || r.Next != null) continue; var q = pts[e == 0 ? 0 : n]; var on = r.Dir(e == 0 ? 2 : r.Len - 2) * (e == 0 ? -1 : 1); on.y = 0; on.Normalize();
                foreach (var o in West.Roads)
                {
                    if (!Other(o)) continue; float reach = o.Half + 5; if (q.p.x < o.Box.xMin - reach || q.p.x > o.Box.xMax + reach || q.p.z < o.Box.yMin - reach || q.p.z > o.Box.yMax + reach) continue; float d = o.Off(q.p.x, q.p.z, out float y, out _); if (d > reach || d < o.Half - 2.5f || Mathf.Abs(y - q.p.y) > 1.5f) continue;
                    var far = (q.p + on * (d - o.Half + 3), q.right, q.s); Vector3 a = At(q, -H, up), b = At(q, H, up), c = At(far, H, up), f = At(far, -H, up); if (e == 1) k.Quad(WestRoad, a, f, c, b, V2(-H, 0), V2(-H, 4), V2(H, 4), V2(H, 0)); else k.Quad(WestRoad, f, a, b, c, V2(-H, 0), V2(-H, 4), V2(H, 4), V2(H, 0)); break;
                }
            }
            // Crosswalks where a street meets it.
            Vector3 lo = pts[0].p, hi = lo; foreach (var q in pts) { lo = Vector3.Min(lo, q.p); hi = Vector3.Max(hi, q.p); }
            foreach (var o in West.Roads)
            {
                if (Pace.Long) yield return null; if (!o.Box.Overlaps(Rect.MinMaxRect(lo.x - o.Half - 3, lo.z - o.Half - 3, hi.x + o.Half + 3, hi.z + o.Half + 3)) && !(o.Box.width < 0.01f || o.Box.height < 0.01f)) continue; if (!Other(o) || West.Free(o) || r == West.Pch && (o == West.Incline || o == West.Neilson) || r == West.Neilson && (o == West.Pch || o == West.Ocean)) continue;
                for (int i = 0; i < n; i++)
                {
                    var a = pts[i]; var b = pts[i + 1]; if (!o.Near(a.p.x, a.p.z, o.Half + 2.3f) && !o.Near(b.p.x, b.p.z, o.Half + 2.3f)) continue; if (Pace.Long) yield return null; float da = o.Off(a.p.x, a.p.z, out _, out _), db = o.Off(b.p.x, b.p.z, out _, out _), edge = o.Half + 2.2f;
                    if ((da - edge) * (db - edge) > 0) continue; float t = Mathf.Abs(da - edge) / Mathf.Max(Mathf.Abs(da - db), 0.01f); var c = Vector3.Lerp(a.p, b.p, t); c.y = r.Lie(c.x, c.z, c.y); var f = (b.p - a.p).normalized;
                    for (float l = -H + 0.7f; l < H - 0.4f; l += 1.2f) { var q = c + a.right * l + Vector3.up * (up + 0.012f); var x = a.right * 0.28f; var z = f * 1.4f; k.Quad(white, q - x - z, q - x + z, q + x + z, q + x - z, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                }
            }
            var build = k.BuildSteps(root, r.Name, false, true); while (build.MoveNext()) yield return null; PaintNear(k.Built, white, yellow);
        }

        /// The painted lines are as wide as a hand: from more than 420 metres that's a third of a dot, so they aren't drawn there.
        static void PaintNear(GameObject g, Material white, Material yellow)
        {
            if (g != null) foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterial == white || r.sharedMaterial == yellow) r.gameObject.layer = Reach.Fine;
        }

        /// A tall street light with its arm over the road.
        void RoadLamp(Kit k, Vector3 at, Vector3 over, float high = 9)
        {
            k.Beside(t => PocketPet.Pole.Stand(t, "coast" + high, at, Quaternion.LookRotation(over), high + 0.3f, Vector3.forward, LampGlows, (post, bulb, glare) =>
            {
                var steel = Pt("#A9B0B4", 0.6f); post.Cyl(Sf("concrete", "#B9B3A6"), Vector3.zero, 0.26f, 0.5f, 10); post.Cyl(steel, V(0, 0.5f, 0), 0.1f, high - 1, 10, false, 0.5f, 0.065f);
                Vector3 a = V(0, high - 0.6f, 0), b = V(0, high, 0.7f), c = V(0, high + 0.12f, 2.6f); post.Tube(steel, a, b, 0.05f, 8, false); post.Tube(steel, b, c, 0.045f, 8, false); post.Box(steel, c + V(0, 0, 0.35f), V(0.3f, 0.12f, 0.8f)); post.Box(Pt("#EDE9DC", 0.7f), c + V(0, -0.07f, 0.35f), V(0.22f, 0.03f, 0.62f), 0, 0.5f, true, true);
                bulb.Box(Shapes.Glow(Shapes.Hex("#FFE6BA")), c + V(0, -0.075f, 0.35f), V(0.23f, 0.035f, 0.63f), 0, 0.5f, true, true);
                glare.Quad(LampPool, V(-6.5f, 0.08f, -4), V(-6.5f, 0.08f, 9.5f), V(6.5f, 0.08f, 9.5f), V(6.5f, 0.08f, -4), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }));
        }
    }
}
