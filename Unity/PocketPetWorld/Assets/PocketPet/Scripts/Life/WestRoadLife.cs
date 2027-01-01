using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What grows and stands right beside the hill roads of the coast, and what people bring to the lawns of the parks.
    public partial class Town
    {
        void PlanRoadLife()
        {
            foreach (var r in new[] { West.Incline, West.Canyon, West.Chautauqua, West.Bluffs, West.Sunset, West.Neilson, West.Topanga, West.TopangaOn, West.MulHwy, West.MalibuCanyon, West.Tyler, West.Westward, West.Entrada, West.SunsetOn, West.Mulholland, West.Laurel, West.Coldwater, West.Glen })
            {
                if (r == null) continue; for (float s = 0; s < r.Len - 5; s += 70) { var road = r; float a = s, b = Mathf.Min(s + 70, r.Len); var m = r.At((a + b) / 2, out _); Put("Verge " + r.Name, m.x - 40, m.z - 40, m.x + 40, m.z + 40, 230, 0, t => t.VergeSteps(road, a, b)); }
            }
        }

        static readonly string[] Golden = { "C9AE62", "B79B52", "D6BE78", "A9A05A" };

        /// Seventy metres of a hill road: golden grass, sage, poppies, prickly pear and agave on both sides, wires on poles along one.
        IEnumerator VergeSteps(West.Road r, float s0, float s1)
        {
            var mid = r.At((s0 + s1) / 2, out _); var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(mid.x - 40, mid.z - 40, mid.x + 40, mid.z + 40)); var rng = new System.Random((int)(s0 * 3 + r.Len * 7)); float R() => (float)rng.NextDouble(); float edge = r.Half + r.Walk;
            bool Open(float x, float z, float pad)
            {
                if (West.RoadAt(x, z, pad) != null || West.InVillage(x, z, 1) || West.AtMouth(x, z, 3) || West.InLA(x, z, 2) || West.AtGas(x, z, 2) || West.StreetAt(x, z, pad) || West.AtShelf(x, z, 1) || West.AtLongStairs(x, z, 2) || x > -796 && x < 1062 && z > 60 && z < West.InlandEnd + 6 && r != West.Neilson || x < -2100 && West.PadAt(x, z - West.C(x)) > 0.1f) return false;
                foreach (var h in West.Homes) { var l = Quaternion.Euler(0, -h.Turn, 0) * (V(x, 0, z) - h.At); if (Mathf.Abs(l.x) < 12.5f && l.z > -29 && l.z < h.Gap + 3) return false; } float y = West.Ground(x, z); return y > 0.3f && Mathf.Abs(West.Ground(x + 0.6f, z) - y) < 0.75f && Mathf.Abs(West.Ground(x, z + 0.6f) - y) < 0.75f;
            }
            Vector3 Beside(float s, float lat, out Vector3 dir) { var p = r.At(s, out _); dir = r.Dir(s); dir.y = 0; dir.Normalize(); var q = p + V(dir.z, 0, -dir.x) * lat; q.y = West.Ground(q.x, q.z); return q; }
            foreach (int side in new[] { -1, 1 })
            {
                var tufts = new List<(Vector3 at, int kind, int seed)>(); for (float s = s0; s < s1; s += 1.15f) { if (Pace.Long) yield return null; for (int row = 0; row < 3; row++) { float lat = edge + 0.55f + row * 1.7f + R() * 1.5f; var q = Beside(s + R() * 1.1f, side * lat, out _); int kind = rng.Next(20), seed = rng.Next(999); if (Open(q.x, q.z, 0.35f)) tufts.Add((q, kind, seed)); } }
                for (int part = 0; part < tufts.Count; part += 45) { int from = part; fronts.Details.Add(d => { for (int i = from; i < Mathf.Min(from + 45, tufts.Count); i++) Tuft(d, tufts[i].at, tufts[i].kind, tufts[i].seed); }); }
                yield return null;
            }
            // Wires on wooden poles along the longer roads, a bend sign where it turns.
            if (r == West.Sunset || r == West.Topanga || r == West.TopangaOn || r == West.MulHwy || r == West.Mulholland || r == West.Laurel || r == West.SunsetOn || r == West.MalibuCanyon || r == West.Canyon)
            {
                const float U = 38, High = 9; var wood = Sf("timber", "#6E5540"); var wire = Pt("#1B1D1F", 0.2f); bool At(int j, out Vector3 at, out Quaternion q) { float s = j * U + 14; at = Vector3.zero; q = Quaternion.identity; if (s > r.Len - 8) return false; at = Beside(s, edge + 1.3f, out var dir); q = Quaternion.LookRotation(dir); return Open(at.x, at.z, 0.8f); }
                for (int j = Mathf.Max(0, Mathf.CeilToInt((s0 - 14) / U)); j * U + 14 < s1; j++)
                {
                    if (!At(j, out var at, out var q)) continue; var spot = at - Vector3.up * 0.3f; k.Beside(t => PocketPet.Pole.Stand(t, "power", spot, q, High + 0.6f, Vector3.forward, null, (post, bulb, glare) => { post.Cyl(wood, -Vector3.up, 0.16f, High + 1.6f, 9, true, 0.5f, 0.12f); post.Box(wood, V(0, High, 0.13f), V(2.3f, 0.14f, 0.11f), 0, 0.5f, true, true); foreach (float x in new[] { -1.02f, 0.35f, 1.02f }) post.Cyl(Pt("#7C95A0", 0.7f), V(x, High + 0.07f, 0.13f), 0.055f, 0.17f, 6); }));
                    for (int n = j + 1; n <= j + 2; n++) { if (!At(n, out var to, out var q2)) continue; to -= Vector3.up * 0.3f; foreach (float x in new[] { -1.02f, 0.35f, 1.02f }) { Vector3 a = spot + q * V(x, High + 0.25f, 0.13f), b = to + q2 * V(x, High + 0.25f, 0.13f); var last = a; for (int m = 1; m <= 6; m++) { float u = m / 6f; var p = Vector3.Lerp(a, b, u) - Vector3.up * (4 * u * (1 - u) * (b - a).magnitude * 0.02f); k.Tube(wire, last, p, 0.02f, 3, false); last = p; } } break; } if (Pace.Long) yield return null;
                }
            }
            for (float s = Mathf.Ceil(s0 / 45) * 45; s < s1; s += 45) { if (s + 22 > r.Len || s < 22) continue; Vector3 a = r.Dir(s - 16), b = r.Dir(s + 20); float bend = Vector3.SignedAngle(V(a.x, 0, a.z), V(b.x, 0, b.z), Vector3.up); if (Mathf.Abs(bend) < 24) continue; var q = Beside(s, -Mathf.Sign(bend) * (edge + 0.7f), out var dir); if (!Open(q.x, q.z, 0.3f)) continue; var post = Pt("#A9B0B4", 0.6f); k.Tube(post, q - Vector3.up * 0.2f, q + V(0, 2.2f, 0), 0.04f, 7); float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; var face = Quaternion.Euler(0, yaw, 0); k.Box(Pt("#F2C230", 0.4f), q + V(0, 1.8f, 0), V(0.62f, 0.76f, 0.03f), yaw, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { float w = Mathf.Sign(bend) * 0.14f; var c = q + V(0, 1.8f, 0) + face * V(0, 0, f * 0.02f); Vector3 p0 = c + face * V(-w, e * 0.27f, 0), p1 = c + face * V(w, 0, 0), t = V(0, 0.085f, 0); Sheet(k, Pt("#1B1D1F", 0.3f), p0 - t, p1 - t, p1 + t, p0 + t); } }
            var close = CloseFrontsSteps(fronts, k, lit, "Verge"); while (close.MoveNext()) yield return null;
        }

        /// One plant of the dry hills. Mostly grass gone gold; poppies come in patches.
        static void Tuft(Kit d, Vector3 at, int kind, int seed)
        {
            float R(int n) { float v = Mathf.Sin(n * 12.9898f + seed * 7.13f) * 43758.547f; return v - Mathf.Floor(v); } var o = Vector2.zero;
            void Blades(string hex, int n, float high, float wide) { var m = LeafMat(hex); for (int i = 0; i < n; i++) { float a = i * 2.4f + seed, lean = wide * (0.4f + R(i) * 0.7f); var dir = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-dir.z, 0, dir.x) * 0.035f; var foot = at + dir * R(i + 40) * 0.16f - Vector3.up * 0.05f; var tip = at + dir * lean + Vector3.up * high * (0.6f + R(i + 20) * 0.5f); d.Tri(m, foot - s, tip, foot + s, o, Vector2.up, Vector2.right); d.Tri(m, foot + s, tip, foot - s, Vector2.right, Vector2.up, o); } }
            if (kind < 11) Blades(Golden[seed % 4], 9, 0.42f + R(7) * 0.35f, 0.34f);
            else if (kind < 14) { var m = LeafMat(seed % 2 == 0 ? "8F9A72" : "7E8C60"); float r = 0.32f + R(3) * 0.3f; d.Dome(m, at - Vector3.up * 0.08f, r, r * 1.05f, 8, 3); d.Dome(m, at + V(r * 0.6f, -0.08f, r * 0.3f), r * 0.7f, r * 0.8f, 7, 3); }
            else if (kind < 17) { Blades("7FA05A", 5, 0.26f, 0.2f); var pop = Pt(seed % 5 == 0 ? "#F2C23A" : "#F07A1E", 0.2f); for (int i = 0; i < 5; i++) { float a = i * 1.3f + seed; var c = at + V(Mathf.Cos(a) * 0.22f, 0.26f + R(i) * 0.1f, Mathf.Sin(a) * 0.22f); d.Dome(pop, c + Vector3.up * 0.05f, 0.055f, -0.06f, 6, 2); d.Dome(pop, c + Vector3.up * 0.045f, 0.05f, 0.012f, 6, 1); } }
            else if (kind == 17) Agave(PenAt(d, at), 0, 0, 0.7f + R(4) * 0.4f, seed);
            else if (kind == 18) { var m = Pt("#7E9A5C", 0.2f); for (int i = 0; i < 6; i++) { float a = i * 1.1f + seed, y = i < 3 ? 0.16f : 0.46f; var c = at + V(Mathf.Cos(a) * (0.14f + i * 0.03f), y, Mathf.Sin(a) * 0.14f); var turn = Quaternion.Euler(R(i) * 30 - 15, a * 57, R(i + 5) * 40 - 20); for (int j = 0; j < 8; j++) { Vector3 P(float t) => c + turn * V(Mathf.Cos(t) * 0.16f, Mathf.Sin(t) * 0.21f, 0); float u = j * Mathf.PI / 4; d.Tri(m, c, P(u), P(u + Mathf.PI / 4), o, Vector2.up, Vector2.right); d.Tri(m, c, P(u + Mathf.PI / 4), P(u), o, Vector2.right, Vector2.up); } if (i > 2) d.Dome(Pt("#C2387E", 0.3f), c + V(0, 0.2f, 0), 0.03f, 0.06f, 5, 2); } }
            else Boulder(d, at - Vector3.up * 0.12f, 0.24f + R(2) * 0.25f, 0.22f + R(9) * 0.2f, seed % 99, "#B79A6C");
        }

        // ---------- Lawns ----------

        /// Somebody's afternoon on the grass: blankets with a basket, tables, a ball, a kite, a bike laid down, daisies all over.
        void LawnLife(Kit k, CityFronts fronts, Rect r, float y, System.Func<float, float, float, bool> free, int seed)
        {
            var rng = new System.Random(seed * 37 + 11); float R() => (float)rng.NextDouble(); string[] cloth = { "#C8452F", "#2F6FA8", "#F0B03C", "#4E7A5E", "#D85A9A", "#7A5AA0" }; string[] bloom = { "#D85A9A", "#F0B03C", "#E8452F", "#F4EFE2", "#8A62C8" }; int n = 0;
            for (float x = r.xMin + 3; x < r.xMax - 2; x += 8.5f) for (float z = r.yMin + 3; z < r.yMax - 2; z += 8.5f)
            {
                var at = V(Mathf.Min(x + R() * 3.5f, r.xMax - 2.6f), y, Mathf.Min(z + R() * 3.5f, r.yMax - 2.6f)); int kind = rng.Next(9), s = rng.Next(999); float yaw = R() * 360; n++; if (!free(at.x, at.z, 2.4f)) continue;
                if (kind == 0) Solids.Add(new Rect(at.x - 0.95f, at.z - 0.85f, 1.9f, 1.7f)); if (kind == 1) Solids.Add(new Rect(at.x - 1.1f, at.z - 1.1f, 2.2f, 2.2f));
                fronts.Details.Add(d =>
                {
                    var p = PenAt(d, at, yaw); var g = new System.Random(s); float Q() => (float)g.NextDouble(); var white = Pt("#FBF8F0", 0.2f); for (int i = 0; i < 22; i++) { var c = at + V(Q() * 7 - 3.5f, 0.05f, Q() * 7 - 3.5f); if (free(c.x, c.z, 0.4f)) { d.Dome(i % 5 == 0 ? Pt("#F2C23A", 0.2f) : white, c, 0.045f, 0.03f, 5, 1); } }
                    if (kind == 0) PicnicTable(d, at, Mathf.Round(yaw / 180) * 180 + 4, s);
                    else if (kind == 1) { d.Ring(Sf("ashlar", "#CFC6B6"), at, 1.5f, 0.18f, 22); d.Disc(Sf("dirt", "#5A4634"), at + V(0, 0.1f, 0), 1.45f, 20); var q = PenAt(d, at); for (int m = 0; m < 12; m++) { float a = m * Mathf.PI / 6; Shrub(q, Mathf.Cos(a) * 1.05f, Mathf.Sin(a) * 1.05f, 0.26f, "6F9444", bloom[(s + m % 2) % 5], m + s, 0.08f); } Shrub(q, 0, 0, 0.55f, "5B8B45", bloom[(s + 2) % 5], s, 0.08f); }
                    else if (kind < 5) { var a = Sf("weave", cloth[s % 6]); var b = Sf("weave", "#F4EFE2"); for (int i = 0; i < 6; i++) for (int j = 0; j < 5; j++) p.Box((i + j) % 2 == 0 ? a : b, -1 + i * 0.4f, 0.02f, -0.8f + j * 0.4f, 0.4f, 0.016f, 0.4f, true); p.Box(Sf("weave", "#B08B5E"), 0.55f, 0.16f, 0.5f, 0.5f, 0.28f, 0.34f, true); p.Tube(Sf("timber", "#8E6B42"), V(0.32f, 0.3f, 0.5f), V(0.55f, 0.52f, 0.5f), 0.015f, 5); p.Tube(Sf("timber", "#8E6B42"), V(0.55f, 0.52f, 0.5f), V(0.78f, 0.3f, 0.5f), 0.015f, 5); d.Cyl(Pt("#2F6B3A", 0.7f), p.P(0.1f, 0.03f, 0.55f), 0.045f, 0.26f, 8); d.Cyl(white, p.P(-0.2f, 0.03f, 0.3f), 0.13f, 0.02f, 12); d.Dome(Pt("#D9432E", 0.5f), p.P(-0.2f, 0.05f, 0.3f), 0.05f, 0.08f, 7, 3); SeatAt(p.P(-0.45f, 0.03f, -0.55f), yaw, Rest.Towel); }
                    else if (kind == 5) { BeachBall(d, at + V(0, 0.2f, 0), 0.2f, s); d.Cyl(Pt("#E8452F", 0.5f), at + V(1.4f, 0.03f, 0.6f), 0.14f, 0.025f, 14); }
                    else if (kind == 6) { var c = at + V(0, 0.05f, 0); d.Tube(Sf("timber", "#A8794C"), c - V(0.5f, 0, 0), c + V(0.5f, 0.02f, 0), 0.012f, 5); Sheet(d, Pt(cloth[s % 6], 0.2f), c - V(0.5f, 0, 0), c - V(0, 0, 0.7f), c + V(0.5f, 0.01f, 0), c + V(0, 0.02f, 0.4f)); for (int i = 0; i < 5; i++) d.Box(Pt(cloth[(s + i) % 6], 0.2f), c + V(0.05f * i, 0, -0.85f - i * 0.22f), V(0.14f, 0.01f, 0.08f), i * 30); }
                    else if (kind == 7) Bench(p, 0, 0, 0);
                    else { var q = PenAt(d, at); Shrub(q, 0, 0, 0.6f, "5B8B45", bloom[s % 5], s); Shrub(q, 0.9f, 0.3f, 0.42f, "6F8F4A", null, s + 1); Shrub(q, -0.7f, 0.5f, 0.36f, "7E9A56", bloom[(s + 1) % 5], s + 2); }
                });
            }
        }
    }
}
