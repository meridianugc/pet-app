using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PocketPet
{
    /// What grows wild between the cities out west: creosote, sage and straw on the desert floor, chaparral on the hills. Thousands
    /// of bushes, always the same ones on the same spots, all of one kind drawn at once, in three shapes by distance. Nothing stands
    /// for them in the scene, they stop nobody, and a square of land only costs something the first time you come near it.
    public partial class Town
    {
        const float ScrubCell = 40, ScrubReach = 340; const int ScrubKinds = 8, ScrubBits = 7;
        class ScrubSquare { public readonly List<Matrix4x4>[] On = new List<Matrix4x4>[ScrubKinds]; public Vector3 Mid; public Bounds Box; public int Next; public bool Done, Any, Hid; public List<Rect> Keep; public float Seen; }
        readonly Dictionary<(int, int), ScrubSquare> scrubLand = new Dictionary<(int, int), ScrubSquare>(); ScrubSquare scrubNow; (int, int) scrubKey; int scrubTurn;
        static Mesh[,] scrubMesh; static Material[][] scrubMat; readonly List<Matrix4x4>[,] scrubLot = new List<Matrix4x4>[ScrubKinds, 3]; static readonly Plane[] scrubSides = new Plane[6];
        /// For the tests: none of it.
        public static bool ScrubOff, ScrubRush;

        // Creosote, sage, straw, rabbitbrush; then chamise, white sage, toyon; last the tufts and stones between them.
        static readonly string[][] ScrubHue = { new[] { "#7B8048", "#8D9156", "#676C3A" }, new[] { "#A3A890", "#B3B7A0", "#8D937C" }, new[] { "#D2BD84", "#C2AB70", "#DECB98" }, new[] { "#A59C50", "#B8AC5C", "#8A8446" }, new[] { "#5F7040", "#6F804A", "#4E5E35" }, new[] { "#8E9B78", "#9EAA88", "#7C8868" }, new[] { "#4C6237", "#5B7342", "#3F532E" }, new[] { "#CDB87E", "#B59A78", "#C0AA6C" } };

        static void ScrubShapes()
        {
            if (scrubMesh != null && scrubMesh[0, 0] != null) return; scrubMesh = new Mesh[ScrubKinds, 3]; scrubMat = new Material[ScrubKinds][];
            for (int kind = 0; kind < ScrubKinds; kind++)
            {
                scrubMat[kind] = new Material[3]; for (int c = 0; c < 3; c++) scrubMat[kind][c] = new Material(Pt(ScrubHue[kind][c], 0.05f)) { name = "Scrub " + kind + c, enableInstancing = true };
                for (int lod = 0; lod < 3; lod++) scrubMesh[kind, lod] = ScrubShape(kind, lod);
            }
        }

        static Mesh ScrubShape(int kind, int lod)
        {
            var rng = new System.Random(kind * 7 + 5); float R() => (float)rng.NextDouble(); int colors = 3 - lod; var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>[colors]; for (int i = 0; i < colors; i++) t[i] = new List<int>();
            void Tri(int c, Vector3 a, Vector3 b, Vector3 d) { var mid = new Vector3(0, 0.1f, 0); for (int side = 0; side < 2; side++) { int k = v.Count; v.Add(a); v.Add(b); v.Add(d); n.Add((a - mid).normalized); n.Add((b - mid).normalized); n.Add((d - mid).normalized); if (side == 0) { t[c].Add(k); t[c].Add(k + 1); t[c].Add(k + 2); } else { t[c].Add(k); t[c].Add(k + 2); t[c].Add(k + 1); } } }
            bool straw = kind == 2 || kind == ScrubBits;
            if (straw)
            {
                int blades = lod == 0 ? 26 : lod == 1 ? 10 : 5; float fat = lod == 0 ? 0.035f : lod == 1 ? 0.08f : 0.16f;
                for (int i = 0; i < blades; i++) { float a = R() * 6.28f, lean = 0.15f + R() * 0.75f; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x) * fat; Vector3 b = o * 0.12f * R(), tip = o * lean + Vector3.up * (1.15f - lean * 0.5f) * (0.7f + 0.4f * R()); Tri(kind == ScrubBits ? 0 : i % colors, b - s, tip, b + s); }
                if (kind == ScrubBits && lod == 0) for (int i = 0; i < 4; i++) { float a = i * 1.7f + 0.6f, far = 1 + i * 0.7f, r = 0.12f + R() * 0.28f; var c = V(Mathf.Cos(a) * far, 0, Mathf.Sin(a) * far); var top = c + V(0.1f * r, r * 0.6f, 0); for (int q = 0; q < 6; q++) { Vector3 P(int j) => c + V(Mathf.Cos(j * 1.047f) * r * (0.8f + 0.3f * (j * 5 % 6) / 6f), -0.05f, Mathf.Sin(j * 1.047f) * r); Tri(1, P(q), top, P((q + 1) % 6)); } }
            }
            else
            {
                // Leaves in a low dome, fuller outside; the same bush with fewer, larger ones farther off. Creosote is open, toyon thick.
                float open = kind == 0 ? 0.75f : 1, tall = kind == 0 ? 1.15f : kind == 6 ? 1.3f : 0.9f; int leaves = Mathf.RoundToInt((lod == 0 ? 84 : lod == 1 ? 20 : 7) * open); float size = lod == 0 ? 0.15f : lod == 1 ? 0.3f : 0.5f;
                if (lod == 0) for (int i = 0; i < 6; i++) { float a = i * 1.05f + R(); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-o.z, 0, o.x) * 0.03f; Tri(2, -s, o * 0.6f + Vector3.up * tall * 0.6f, s); }
                for (int i = 0; i < leaves; i++)
                {
                    float a = R() * 6.28f, u = Mathf.Sqrt(R()), up = (1 - u * u * 0.8f) * (0.1f + 0.9f * Mathf.Sqrt(R())); var c = V(Mathf.Cos(a) * u, up * tall, Mathf.Sin(a) * u) * (1 - size * 0.4f); var q = Quaternion.Euler(R() * 120 - 60, R() * 360, R() * 360); float s = size * (0.8f + R() * 0.5f); Vector3 x = q * V(s, 0, 0), y = q * V(0, s * 0.6f, 0); int hue = i % colors; Tri(hue, c - x, c + y, c + x); Tri(hue, c - x, c + x, c - y);
                }
            }
            var m = new Mesh { name = "Scrub " + kind + " " + lod }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, new Vector2[v.Count]); m.subMeshCount = colors; for (int i = 0; i < colors; i++) m.SetTriangles(t[i], i); m.RecalculateTangents(); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }

        /// How high the hillside's ground lies as it's drawn: straight between the rows it was measured at.
        static float ScrubY(float x, float z)
        {
            float d = z - West.C(x); if (d < 480 || z > 2900) return West.Ground(x, z); float row = d < 800 ? 16 : d < 1100 ? 32 : 36, from = d < 800 ? 480 : d < 1100 ? 800 : 1100, a = from + Mathf.Floor((d - from) / row) * row; return Mathf.Lerp(West.Ground(x, z - d + a), West.Ground(x, z - d + a + row), (d - a) / row);
        }

        /// One possible bush: where it would stand, whether it may, and which it is.
        void ScrubSpot(ScrubSquare s, int cx, int cz, int i)
        {
            var rng = new System.Random(cx * 7919 + cz * 104729 + i * 31); float R() => (float)rng.NextDouble(); R(); const int Across = 8; const float Step = ScrubCell / Across; float x = cx * ScrubCell + (i % Across + R()) * Step, z = cz * ScrubCell + (i / Across + R()) * Step, pick = R(), dice = R(), turn = R() * 360, big = R();
            int kind; float size, y; Vector3 up = Vector3.up; bool dry = West.InDesert(x, z);
            if (dry)
            {
                float drift = Mathf.PerlinNoise(x * 0.013f + 60, z * 0.013f + 30); if (dice > 0.25f + drift * 0.75f || !West.DzOpen(x, z, 2.2f)) return;
                kind = pick < 0.42f ? 0 : pick < 0.66f ? 1 : pick < 0.86f ? 2 : 3; size = (kind == 0 ? 0.75f : kind == 2 ? 0.45f : 0.5f) + big * big * 0.8f; y = West.Ground(x, z) - 0.08f;
            }
            else
            {
                if (x > -796 || z > 4100 || z - West.C(x) < 64 || West.InLA(x, z, 8) || West.InArroyo(x, z, 2) || West.PassCut(x, z, true) || West.AtShelf(x, z, 2) || West.InVillage(x, z, 4)) return; float brush = Mathf.PerlinNoise(x * 0.011f + 90, z * 0.011f + 90) * 0.65f + Mathf.PerlinNoise(x * 0.037f + 20, z * 0.037f + 50) * 0.35f;
                if (dice > (brush > 0.5f ? 0.85f : brush > 0.42f ? 0.45f : 0.14f) || West.RoadAt(x, z, 5.2f) != null || x < -2100 && West.PadAt(x, z - West.C(x)) > 0.15f || West.AtMouth(x, z, 4)) return; if (s.Keep != null) foreach (var q in s.Keep) if (q.Contains(new Vector2(x, z))) return;
                foreach (var h in West.Homes) { if (Mathf.Abs(h.At.x - x) > 34 || Mathf.Abs(h.At.z - z) > 34) continue; var l = Quaternion.Euler(0, -h.Turn, 0) * (V(x, 0, z) - h.At); if (Mathf.Abs(l.x) < 14 && l.z > -30 && l.z < h.Gap + 2) return; }
                y = ScrubY(x, z); if (y < West.TownY + 0.8f && z > West.InlandEnd) return; float ex = ScrubY(x + 2, z) - ScrubY(x - 2, z), ez = ScrubY(x, z + 2) - ScrubY(x, z - 2); if (ex * ex + ez * ez > 20) return; up = V(-ex, 6, -ez).normalized;
                kind = brush > 0.5f ? pick < 0.5f ? 4 : pick < 0.8f ? 5 : 6 : pick < 0.4f ? 2 : pick < 0.7f ? 5 : 4; size = (kind == 6 ? 1.3f : kind == 2 ? 0.5f : 0.8f) + big * big * 1.1f; y -= 0.15f * size;
            }
            void Put(int k, float px, float py, float pz, float r, float yaw) { var at = West.W(px, py, pz); (s.On[k] ??= new List<Matrix4x4>()).Add(Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, West.W(up) - West.W(Vector3.zero)) * Quaternion.Euler(0, yaw, 0), V(r, r * (0.85f + 0.3f * (yaw % 7) / 7), r))); var b = new Bounds(at, Vector3.one * r * 3); if (s.Any) s.Box.Encapsulate(b); else { s.Box = b; s.Any = true; } }
            Put(kind, x, y, z, size, turn); if (dry) for (int j = 0; j < 2; j++) { float a = R() * 6.28f, far = size + 0.5f + R() * 1.2f; Put(ScrubBits, x + Mathf.Cos(a) * far, y + 0.03f, z + Mathf.Sin(a) * far, 0.28f + R() * 0.25f, R() * 360); }
        }

        /// Makes the squares round you a little at a time, nearest first, and draws what you see of them.
        void ScrubTick(Vector3 eye)
        {
            var cam = Camera.main; if (ScrubOff || cam == null || !cam.isActiveAndEnabled || !SystemInfo.supportsInstancing) return; var me = West.S(eye.x, eye.z); if (me.y > West.TxFrom + ScrubReach || eye.y > 700) return; ScrubShapes();
            int mx = Mathf.FloorToInt(me.x / ScrubCell), mz = Mathf.FloorToInt(me.y / ScrubCell), wide = Mathf.CeilToInt(ScrubReach / ScrubCell); var clock = System.Diagnostics.Stopwatch.StartNew(); double most = ScrubRush ? 300 : 1.2; ScrubRush = false;
            while (clock.Elapsed.TotalMilliseconds < most)
            {
                if (scrubNow == null)
                {
                    float best = 1e9f; for (int a = -wide; a <= wide; a++) for (int b = -wide; b <= wide; b++) { float d = a * a + b * b; if (d < best && d <= wide * wide && !scrubLand.ContainsKey((mx + a, mz + b))) { best = d; scrubKey = (mx + a, mz + b); } }
                    if (best > 1e8f) break; if (best < 9) most = 4; scrubNow = new ScrubSquare(); scrubLand[scrubKey] = scrubNow; float x0 = scrubKey.Item1 * ScrubCell, z0 = scrubKey.Item2 * ScrubCell; scrubNow.Mid = West.W(x0 + ScrubCell / 2, 0, z0 + ScrubCell / 2);
                    if (!West.InDesert(x0 + ScrubCell / 2, z0 + ScrubCell / 2, ScrubCell))
                    {
                        if (x0 > -796 || West.InLA(x0 + ScrubCell / 2, z0 + ScrubCell / 2, -ScrubCell)) { scrubNow.Done = true; scrubNow = null; continue; }
                        Vector3 p = West.W(x0, 0, z0), q = West.W(x0 + ScrubCell, 0, z0 + ScrubCell); var mine = Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.z, q.z), Mathf.Max(p.x, q.x), Mathf.Max(p.z, q.z));
                        foreach (var o in WestParcels) { if (!o.Box.Overlaps(mine) || o.Box.width > 190 && o.Box.height > 190) continue; var name = o.Name; if (name.StartsWith("Hillside") || name.StartsWith("Malibu ground") || name.StartsWith("LA far") || name.StartsWith("Verge") || name.StartsWith("Roadside") || name.StartsWith("Highway") || name.StartsWith("Power") || name.StartsWith("Edge") || name.StartsWith("Mountain road")) continue; Vector2 a = West.S(o.Box.xMin, o.Box.yMin), b = West.S(o.Box.xMax, o.Box.yMax); (scrubNow.Keep ??= new List<Rect>()).Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 1, Mathf.Min(a.y, b.y) - 1, Mathf.Max(a.x, b.x) + 1, Mathf.Max(a.y, b.y) + 1)); }
                    }
                }
                ScrubSpot(scrubNow, scrubKey.Item1, scrubKey.Item2, scrubNow.Next++); if (scrubNow.Next >= 64) { scrubNow.Done = true; scrubNow.Keep = null; scrubNow = null; }
            }
            // What lies far behind is forgotten; it comes back just the same.
            if (scrubLand.Count > 900) { var old = new List<(int, int)>(); foreach (var k in scrubLand.Keys) if (Mathf.Abs(k.Item1 - mx) > wide + 4 || Mathf.Abs(k.Item2 - mz) > wide + 4) old.Add(k); foreach (var k in old) { if (scrubLand[k] == scrubNow) scrubNow = null; scrubLand.Remove(k); } }
            for (int k = 0; k < ScrubKinds; k++) for (int l = 0; l < 3; l++) { if (scrubLot[k, l] == null) scrubLot[k, l] = new List<Matrix4x4>(); else scrubLot[k, l].Clear(); }
            GeometryUtility.CalculateFrustumPlanes(cam, scrubSides); scrubTurn++; int nth = 0; var from = cam.transform.position; var all = new Bounds(from, Vector3.one * ScrubReach * 2.4f);
            foreach (var s in scrubLand.Values)
            {
                if (!s.Any) continue; float dx = s.Mid.x - from.x, dz = s.Mid.z - from.z, d = Mathf.Sqrt(dx * dx + dz * dz); if (d > ScrubReach) continue; if (((nth++ + scrubTurn) & 15) == 0) s.Hid = d > 60 && WestSight.Behind(s.Mid, ScrubCell * 0.72f, s.Box.max.y);
                if (s.Hid || !GeometryUtility.TestPlanesAABB(scrubSides, s.Box)) continue; int lod = d < 48 ? 0 : d < 135 ? 1 : 2; for (int k = 0; k < ScrubKinds; k++) if (s.On[k] != null && (k != ScrubBits || lod == 0 || lod == 1 && d < 90)) scrubLot[k, lod].AddRange(s.On[k]);
            }
            for (int k = 0; k < ScrubKinds; k++) for (int l = 0; l < 3; l++)
                {
                    var lot = scrubLot[k, l]; if (lot.Count == 0) continue; var mesh = scrubMesh[k, l];
                    for (int c = 0; c < mesh.subMeshCount; c++) { var how = new RenderParams(scrubMat[k][c]) { worldBounds = all, shadowCastingMode = l == 0 && c == 0 && k != ScrubBits ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true }; for (int i = 0; i < lot.Count; i += 400) Graphics.RenderMeshInstanced(how, mesh, c, lot, Mathf.Min(400, lot.Count - i), i); }
                }
        }
    }
}
