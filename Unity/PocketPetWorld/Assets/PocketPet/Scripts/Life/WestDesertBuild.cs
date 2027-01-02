using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Makes the desert: the valley the pass runs through, the Joshua trees, creosote and stones of the open squares, and what stands
    /// along the streets of its two towns. The towns' blocks are built by the makers of Los Angeles (WestLABlocks.cs).
    public partial class Town
    {
        static readonly Material DesertBark = Surf.Get("bark", "#8B7A63", 1) ?? Pt("#8B7A63", 0.1f);

        /// The ground along the pass, laid along the road: the land's own squares are too wide for a road cut into a hillside.
        IEnumerator PassGroundSteps(Transform holder)
        {
            foreach (var hill in West.HillRoads)
            {
            var r = hill.R; float H = r.Half, Cut = hill.Cut; var lat = new List<float>(); foreach (float q in new[] { 5f, H + 0.45f, H + 0.55f, 12.3f, 15, 16.4f, 19, 23, 28, 34, 41, 48, 57, 67, 78, 92, 112 }) { if (q > Cut + 42) break; lat.Add(q); lat.Add(-q); } lat.Add(0); lat.Sort();
            // It overlaps the land at both ends by a car's length.
            float from = 0, to = r.Len; for (int i = 0; i < r.P.Count; i++) { if (r.P[i].x > hill.X0 + 14) from = r.L[i]; if (r.P[i].x > hill.X1 - 14) to = r.L[i]; } if (hill.Z0 > -1e8f) for (int i = 0; i < r.P.Count; i++) { if (r.P[i].z < hill.Z0 - 14) from = r.L[i]; if (r.P[i].z < hill.Z1 + 14) to = r.L[i]; }
            const float Step = 5; int all = Mathf.CeilToInt((to - from) / Step);
            for (int part = 0; part < all; part += 40)
            {
                // From the far end back, so that it runs the way the land does.
                int n = Mathf.Min(40, all - part) + 1; var p = new Vector3[n, lat.Count];
                for (int i = 0; i < n; i++)
                {
                    float s = Mathf.Clamp(to - (part + i) * Step, from, to); var c = r.At(s, out _); var d = r.Dir(s - 3) + r.Dir(s + 3); d.y = 0; d.Normalize(); var right = V(d.z, 0, -d.x);
                    for (int j = 0; j < lat.Count; j++) { var q = c + right * lat[j]; float a = Mathf.Abs(lat[j]); float closer = a; foreach (var o in West.HillRoads) if (o != hill && o.R.Near(q.x, q.z, 60)) closer = Mathf.Min(closer, o.R.Off(q.x, q.z, out _, out _)); q.y = a < H + 0.5f && closer > a - 0.01f ? c.y - 0.35f : West.Ground(q.x, q.z) - (a > Cut + 10 ? (a - Cut - 8) * 0.09f : 0.02f) - Mathf.Clamp((a - closer) * 0.16f, 0, 4); p[i, j] = q; if (Pace.Long) yield return null; }
                }
                var skin = new LandSkin(); var lay = skin.AddSteps(p, (i, j, c, m) => { float a = Mathf.Abs((lat[j] + lat[j + 1]) / 2); return a < H + 0.5f ? WestRoad : a < 15 ? WestShoulder : m.y < 0.86f ? WestCliff : m.y < 0.93f ? WestScree : c.x < -2640 ? WestDesertSand : WestDry; }); while (lay.MoveNext()) yield return null; lay = skin.BuildSteps(holder, r.Name + " land " + part, true); while (lay.MoveNext()) yield return null; yield return null;
            }
            }
        }

        // ---------- What grows here ----------

        /// A Joshua tree: a shaggy trunk that forks again and again, each arm ending in a ball of daggers over its skirt of dead ones.
        static void JoshuaTree(Kit k, Vector3 at, float high, int seed)
        {
            var rng = new System.Random(seed); float R() => (float)rng.NextDouble(); var bark = DesertBark; var leaf = LeafMat(seed % 3 == 0 ? "6E8450" : seed % 3 == 1 ? "7C8C55" : "647A4B"); var dead = LeafMat("A8946A");
            void Tuft(Vector3 c, Vector3 up, float size)
            {
                up.Normalize(); var side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var other = Vector3.Cross(up, side); int n = 11;
                for (int ring = 0; ring < 3; ring++) for (int i = 0; i < n; i++)
                    {
                        float a = (i + ring * 0.37f) * Mathf.PI * 2 / n, tilt = ring == 0 ? 0.35f : ring == 1 ? 0.95f : -0.55f; var o = side * Mathf.Cos(a) + other * Mathf.Sin(a); var d = (o + up * tilt).normalized; var w = Vector3.Cross(d, up).normalized * size * 0.075f; float len = size * (ring == 2 ? 0.8f : 1) * (0.85f + 0.3f * R()); var root = c + up * (ring == 2 ? -0.12f : 0.06f) * size; var tip = root + d * len;
                        k.Tri(ring == 2 ? dead : leaf, root - w, tip, root + w, Vector2.zero, Vector2.up, Vector2.right); k.Tri(ring == 2 ? dead : leaf, root + w, tip, root - w, Vector2.right, Vector2.up, Vector2.zero);
                    }
            }
            void Arm(Vector3 a, Vector3 dir, float len, float r, int left)
            {
                var b = a + dir * len; k.Tube(bark, a, b, r, 7, false, r * 0.82f); if (left == 0) { Tuft(b, dir, 0.42f + 0.1f * R()); return; }
                int n = left > 1 && R() < 0.35f ? 3 : 2; float turn = R() * 6.28f; for (int i = 0; i < n; i++) { float q = turn + i * 6.28f / n + R() * 0.7f; var d = (dir * 0.75f + V(Mathf.Cos(q), 0.42f + 0.4f * R(), Mathf.Sin(q)) * 0.75f).normalized; Arm(b - dir * 0.03f, d, len * (0.62f + 0.25f * R()), r * 0.78f, left - 1); }
            }
            int forks = high < 3.4f ? 1 : high < 5.4f ? 2 : 3; float thick = 0.1f + high * 0.026f; Arm(at - Vector3.up * 0.15f, V(R() * 0.16f - 0.08f, 1, R() * 0.16f - 0.08f).normalized, high * (forks == 1 ? 0.6f : 0.4f), thick, forks);
        }

        /// The same from afar: a trunk and a few dark balls.
        static void FarJoshua(Kit k, West.Joshua j)
        {
            float h = j.High; k.Tube(FarBark, j.At, j.At + Vector3.up * h * 0.55f, 0.14f + h * 0.02f, 3, false); int n = h < 4 ? 2 : 4; for (int i = 0; i < n; i++) { float a = j.Seed + i * 6.28f / n; k.Dome(FarSpikes, j.At + V(Mathf.Cos(a) * h * 0.2f, h * (0.5f + 0.13f * (i % 3)), Mathf.Sin(a) * h * 0.2f), h * 0.15f + 0.15f, h * 0.24f, 5, 2); }
        }
        static readonly Material FarBark = Pt("#7E6E58", 0.05f), FarSpikes = Pt("#6B7A4B", 0.05f);

        /// A square of open desert: its Joshua trees, creosote and sage, tufts of dry grass, stones.
        IEnumerator DesertSquareSteps(West.Cell c)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(c.N * 17 + 3); float R() => (float)rng.NextDouble(); foreach (var j in West.JoshuasOf(c)) { JoshuaTree(k, j.At, j.High, j.Seed); yield return null; }
            var small = new Kit { Chart = true }; int n = 58; for (int i = 0; i < n; i++)
            {
                if (Pace.Long) yield return null; float x = c.R.xMin + R() * c.R.width, z = c.R.yMin + R() * c.R.height; if (!West.DzOpen(x, z, 0.7f)) continue; int seed = rng.Next(1000);
                if (i % 9 == 8) { float s = 0.25f + R() * R() * 1.3f; Boulder(small, V(x, -0.08f, z), s, s * 0.8f, seed, seed % 2 == 0 ? "#A98B6B" : "#B79A78"); if (s > 0.8f) Solids.Add(new Rect(x - s * 0.8f, z - s * 0.8f, s * 1.6f, s * 1.6f)); }
                if (i % 8 == 7) yield return null;   // the bushes between them are drawn all at once (WestScrub.cs)
            }
            var steps = k.BuildSteps(root, "Joshua trees", true, true); while (steps.MoveNext()) yield return null; steps = small.BuildSteps(root, "Brush", false, true); while (steps.MoveNext()) yield return null;
        }

        /// Creosote (green and airy), sage (gray) or a tuft of straw: a fan of thin stems with leaves at their ends.
        static void DesertBush(Kit k, Vector3 at, float r, int seed)
        {
            var rng = new System.Random(seed); float R() => (float)rng.NextDouble(); int kind = seed % 5; var m = LeafMat(kind < 2 ? "76804A" : kind < 4 ? "9AA08A" : "CDB87C"); int n = 13;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.28f / n + R() * 0.4f, lean = 0.25f + R() * 0.75f, h = r * (1.35f - lean * 0.6f); var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = V(-o.z, 0, o.x) * r * (kind == 4 ? 0.06f : 0.3f); Vector3 a0 = at + o * 0.04f, tip = at + o * r * lean + Vector3.up * h, mid = Vector3.Lerp(a0, tip, 0.6f) + Vector3.up * h * 0.12f;
                k.Quad(m, a0, mid - side, tip, mid + side, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, a0, mid + side, tip, mid - side, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
            }
        }

        /// The sidewalks of Palmdale and Lancaster: lamps, a thin mesquite now and then, gravel beds with agaves where there are shops.
        IEnumerator DesertSidewalks(Kit k, CityFronts fronts, West.Cell c)
        {
            var r = c.R; int step = 0; var agaves = new List<Vector3>(); var gaps = new List<(Vector3 at, float turn)>(); foreach (int side in new[] { 0, 1, 2, 3 })
            {
                float walk = side == 0 ? c.X0 : side == 1 ? c.X1 : side == 2 ? c.Z0 : c.Z1; if (walk <= 0) continue; bool country = walk < 2; bool alongZ = side < 2; float at = side == 0 ? r.xMin - walk + 0.85f : side == 1 ? r.xMax + walk - 0.85f : side == 2 ? r.yMin - walk + 0.85f : r.yMax + walk - 0.85f, a = alongZ ? r.yMin : r.xMin, b = alongZ ? r.yMax : r.xMax; var over = alongZ ? V(side == 0 ? -1 : 1, 0, 0) : V(0, 0, side == 2 ? -1 : 1);
                for (float q = a + 9; q < b - 5; q += 16, step++) { if (Pace.Long) yield return null; var p = alongZ ? V(at, 0.1f, q) : V(q, 0.1f, at); if (West.AtGas(p.x, p.z, 0.3f)) continue; if (step % 3 == 0) RoadLamp(k, p, over, 8.2f); else if (!country && step % 3 == 1) StreetTree(p, c.N * 5 + step); else if (!country && c.Busy) agaves.Add(p); if (!country && c.Kind != West.Lot.Homes && q + 8 < b - 5) gaps.Add((p + (alongZ ? V(0, 0.02f, 8) : V(8, 0.02f, 0)), alongZ ? side == 0 ? 90 : 270 : side == 2 ? 0 : 180)); }
            }
            CurbLife(fronts, gaps, DryCurb, c.N, c.Busy);
            fronts.Details.Add(d => { var p = PenAt(d, V(0, 0.1f, 0)); int i = 0; foreach (var q in agaves) Agave(p, q.x, q.z, 0.8f + i % 3 * 0.15f, i++); });
        }
    }
}
