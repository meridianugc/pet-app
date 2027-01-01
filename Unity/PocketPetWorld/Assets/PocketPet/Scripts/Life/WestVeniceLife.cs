using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The wide sand of Venice: green islands with palms and drummers between the walk and the bike path, nets and umbrellas toward
    /// the water. And the foot of Howelsen Hill on a jumping day: stands, nets, a judges' tower, flags.
    public partial class Town
    {
        /// What already stands on Venice's sand (x from, x to), between the walk and the bike path.
        static readonly (float a, float b)[] VeniceTaken = { (618, 690), (692, 746), (774, 806) };

        void PlanVeniceLife()
        {
            for (int i = -17; i < -1; i++) { int n = i; float x1 = -60 * i, x0 = x1 - 60; Put("Sand life " + n, x0, -122, x1, -48, 170, 0, t => t.SandLifeSteps(n)); }
            for (int i = 0; i < 17; i++) { int n = i; float x0 = 150 + i * 53.5f; Put("Venice sand " + n, x0, -92, x0 + 53.5f, -16, 200, 0, t => t.VeniceSandSteps(n)); }
            Put("Howelsen day", -4790, 5460, -4600, 5680, 420, West.TownY, t => t.HowelsenDaySteps()).Hi = 1e5f;
        }

        IEnumerator VeniceSandSteps(int n)
        {
            float x0 = 150 + n * 53.5f, x1 = x0 + 53.5f; var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(x0, -92, x1, -16)); var rng = new System.Random(n * 71 + 3); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); float G(float x, float z) => West.Ground(x, z);
            bool Flat(float x, float z, float r) { if (West.StreetAt(x, z, r)) return false; float a = G(x, z), lo = a, hi = a; foreach (int e in new[] { -1, 1 }) { float p = G(x + e * r, z), q = G(x, z + e * r); lo = Mathf.Min(lo, Mathf.Min(p, q)); hi = Mathf.Max(hi, Mathf.Max(p, q)); } return a > -0.4f && a < 1.2f && hi - lo < 0.4f; }
            // A green island: thick lawn inside a low curb, palms, a bench, people on the grass.
            float ix = (x0 + x1) / 2 + R(-3, 3), iz = -31, w = R(17, 21), d = 9.5f; bool taken = false; foreach (var (a, b) in VeniceTaken) if (ix + w > a - 2 && ix - w < b + 2) taken = true;
            if (!taken && Flat(ix, iz, 12))
            {
                float y = G(ix, iz) + 0.12f; var lawn = Sf("grass", "#7FA64C"); var curb = Sf("concrete", "#D8D0C0"); const int N = 40; Vector3 E(int i, float o) { float a = i * Mathf.PI * 2 / N, wob = 1 + 0.08f * Mathf.Sin(a * 3 + n); return V(ix + Mathf.Cos(a) * (w * wob + o), y, iz + Mathf.Sin(a) * (d * wob + o)); }
                for (int i = 0; i < N; i++) { Vector3 a = E(i, 0), b = E(i + 1, 0), c = V(ix, y, iz); k.Quad(lawn, c, b, a, c, V2(c), V2(b), V2(a), V2(c)); k.Tube(curb, a, b, 0.16f, 6, false); if (Pace.Long) yield return null; }
                for (int i = 0; i < 5; i++) { var p = V(ix - w * 0.72f + i * w * 0.36f, y - 0.05f, iz + (i % 2 == 0 ? 3.4f : -3.6f) + R(-1, 1)); Palm(p, 11 + (i * 3 + n) % 6); } yield return null;
                int kind = n % 5; if (kind == 0)
                {
                    // The drum circle.
                    for (int i = 0; i < 9; i++) { float a = i * 0.698f; var p = V(ix + Mathf.Cos(a) * 3.4f, y, iz + Mathf.Sin(a) * 3.4f); float face = 270 - a * Mathf.Rad2Deg; k.Cyl(Sf("timber", "#8A6A4C"), p, 0.2f, 0.45f, 9); if (i % 4 != 3) SeatAt(p + V(0, 0.45f, 0), face, Rest.Chair); else SeatAt(p + V(0.6f, 0, 0), face, Rest.Stand); var o = p + V(-Mathf.Cos(a) * 0.62f, 0, -Mathf.Sin(a) * 0.62f); k.Cyl(Sf("timber", i % 2 == 0 ? "#8E3B2E" : "#A8794C"), o, 0.12f, 0.62f, 12, true, 0.5f, 0.2f); k.Disc(Pt("#EFE4CC", 0.3f), o + V(0, 0.625f, 0), 0.185f, 12); k.Ring(Pt("#D9B24A", 0.6f), o + V(0, 0.55f, 0), 0.195f, 0.014f, 12); }
                }
                else if (kind == 1)
                {
                    // Slack lines between posts, mats under them.
                    foreach (int e in new[] { -1, 1 }) { var a = V(ix - 5, y, iz + e * 2.2f); foreach (float u in new[] { 0, 10f }) { k.Cyl(Sf("timber", "#6E5236"), a + V(u, 0, 0), 0.13f, 1.3f, 9); Spot(a + V(u, 0, 0), 0.13f); } k.Tube(Pt(e > 0 ? "#F0502A" : "#2FB5A8", 0.4f), a + V(0, 0.7f, 0), a + V(10, 0.7f, 0), 0.025f, 5, false); k.Box(Pt("#2F5A8C", 0.2f), a + V(5, 0.05f, 0), V(5, 0.1f, 1.4f), 0, 0.5f, true, true); } SeatAt(V(ix + 1, y, iz), 90, Rest.Stand);
                }
                else if (kind == 2) for (int i = 0; i < 3; i++) { var p = V(ix - 7 + i * 7, y, iz); PicnicTable(k, p, i * 25, n + i); Spot(p, 0.85f); foreach (int e in new[] { -1, 1 }) if ((i + e) % 2 == 0) SeatAt(p + Quaternion.Euler(0, i * 25, 0) * V(0.3f, 0.45f, e * 0.76f), i * 25 + (e > 0 ? 180 : 0), Rest.Chair); }
                else if (kind == 3) for (int i = 0; i < 6; i++) { var p = V(ix - 6 + i % 3 * 6, y + 0.02f, iz - 2.4f + i / 3 * 4.8f); k.Box(Pt(new[] { "#7A5AA0", "#2F7F86", "#D85A9A", "#F0B03C" }[i & 3], 0.2f), p, V(0.65f, 0.02f, 1.8f), 0, 0.5f, true, true); if (i != 2) SeatAt(p, 0, i % 2 == 0 ? Rest.Stand : Rest.Towel); }
                else { var p = V(ix, y, iz); for (int i = 0; i < 9; i++) { float a = i * 0.7f; k.Tube(Pt(new[] { "#E8452F", "#F0B03C", "#2F6FA8" }[i % 3], 0.5f), p + V(Mathf.Cos(a) * 1.3f, 0, Mathf.Sin(a) * 1.3f), p + V(Mathf.Cos(a + 1.9f) * 0.9f, 3.6f + i % 3 * 0.5f, Mathf.Sin(a + 1.9f) * 0.9f), 0.11f, 8, true, 0.06f); } SolidRound(new Vector2(ix, iz), 1.2f, 1.2f); }
                fronts.Details.Add(g => { var p = PenAt(g, Vector3.zero); for (int i = 0; i < N; i += 4) { var q = E(i, -1.1f); Shrub(p, q.x, q.z, 0.42f, i % 8 == 0 ? "6E8F4A" : "4E7A3C", i % 12 == 0 ? "#E8452F" : i % 8 == 0 ? "#F0B03C" : null, i, y); } });
            }
            yield return null;
            // Toward the water: a volleyball net with a game on, then umbrellas, towels and coolers in loose rows.
            bool Skate(float x, float z) => x > 764 && x < 836 && z < -60; float nx = x0 + 15, nz = -63; if (n % 2 == 0 && !Skate(nx - 9, nz - 5) && !Skate(nx + 9, nz - 5) && Flat(nx, nz, 9))
            {
                float y = G(nx, nz); foreach (int e in new[] { -1, 1 }) { var p = V(nx, y, nz + e * 4.8f); k.Cyl(Pt("#2F6FA8", 0.4f), p, 0.09f, 2.6f, 10); Spot(p, 0.1f); } var net = Pt("#F4F1E8", 0.2f); for (int i = 0; i <= 5; i++) k.Tube(net, V(nx, y + 1.5f + i * 0.19f, nz - 4.8f), V(nx, y + 1.5f + i * 0.19f, nz + 4.8f), i % 5 == 0 ? 0.03f : 0.008f, 4, false); for (int i = 0; i < 32; i++) k.Tube(net, V(nx, y + 1.5f, nz - 4.65f + i * 0.3f), V(nx, y + 2.45f, nz - 4.65f + i * 0.3f), 0.007f, 3, false); var tape = Pt("#2F6FA8", 0.3f); foreach (int e in new[] { -1, 1 }) { k.Box(tape, V(nx + e * 8, G(nx + e * 8, nz) + 0.03f, nz), V(0.06f, 0.02f, 9), 0); for (int i = 0; i < 4; i++) { float x = nx - 6 + i * 4; k.Box(tape, V(x, G(x, nz + e * 4.5f) + 0.03f, nz + e * 4.5f), V(4, 0.02f, 0.06f), 0); } } foreach (var (px, pz, yaw) in new[] { (-5f, -2f, 90f), (-3, 2, 80), (4.5f, -1.6f, 270), (2.6f, 2.4f, 260) }) SeatAt(V(nx + px, G(nx + px, nz + pz), nz + pz), yaw, Rest.Stand); k.Dome(Pt("#F0D24A", 0.4f), V(nx + 0.8f, y + 3.1f, nz + 0.6f), 0.11f, 0.11f, 10, 3); k.Dome(Pt("#F0D24A", 0.4f), V(nx + 0.8f, y + 3.1f, nz + 0.6f), 0.11f, -0.11f, 10, 3);
            }
            string[] hue = { "#E8452F", "#2F6FA8", "#F0B03C", "#2FB5A8", "#D85A9A", "#F4EFE2" }; for (int i = 0; i < 9; i++)
            {
                float x = x0 + 4 + i % 5 * 10.4f + R(-1.5f, 1.5f), z = (i < 5 ? -73 : -83) + R(-2, 2); if (Skate(x, z) || !Flat(x, z, 1.4f)) continue; float y = G(x, z), yaw = 180 + R(-25, 25); int s = i + n * 3; var q = Quaternion.Euler(0, yaw, 0); if (i % 3 != 1) { k.Tube(Pt("#F4F1E8", 0.5f), V(x, y - 0.2f, z), V(x, y + 2.1f, z), 0.025f, 6); for (int j = 0; j < 8; j++) { float a = j * Mathf.PI / 4, b = a + Mathf.PI / 4; Vector3 e0 = V(x + Mathf.Cos(a) * 1.35f, y + 1.8f, z + Mathf.Sin(a) * 1.35f), e1 = V(x + Mathf.Cos(b) * 1.35f, y + 1.8f, z + Mathf.Sin(b) * 1.35f), top = V(x, y + 2.25f, z); Sheet(k, Sf("weave", j % 2 == 0 ? hue[s % 6] : "#F4ECDB"), e0, e1, top, top); } }
                foreach (int e in new[] { -1, 1 }) { if (e > 0 && s % 4 == 0) continue; var c = V(x, 0, z) + q * V(e * 0.75f, 0, 0.5f); c.y = G(c.x, c.z) + 0.03f; k.Box(Sf("weave", hue[(s + e + 2) % 6]), c, V(0.85f, 0.03f, 1.85f), yaw, 0.5f, true, true); if ((s + e) % 3 != 0) SeatAt(c + V(0, 0.02f, 0), yaw, Rest.Towel); } fronts.Details.Add(g => { var c = V(x, 0, z) + q * V(0, 0, -0.9f); c.y = G(c.x, c.z); g.Box(Pt(s % 2 == 0 ? "#C8202F" : "#2F6FA8", 0.4f), c + V(0, 0.18f, 0), V(0.5f, 0.32f, 0.32f), yaw + 8, 0.5f, true, true); g.Box(Pt("#F7F5EF", 0.4f), c + V(0, 0.37f, 0), V(0.52f, 0.07f, 0.34f), yaw + 8, 0.5f, true, true); if (s % 3 == 0) { g.Cyl(Pt("#F0B03C", 0.4f), c + q * V(1.1f, 0, 0.4f), 0.11f, 0.22f, 10, false, 0.5f, 0.14f); g.Dome(tread ?? Pt("#C2A877", 0.05f), c + q * V(1.5f, 0, 0.7f), 0.3f, 0.24f, 9, 3); } }); if (Pace.Long) yield return null;
            }
            var done = Done(k, lit, fronts, "Venice sand"); while (done.MoveNext()) yield return null;
            static Vector2 V2(Vector3 p) => new Vector2(p.x, p.z) / 2;
        }

        IEnumerator HowelsenDaySteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-4790, 5460, -4700, 5680)); float G(float x, float z) => West.Ground(x, z) - West.TownY; Vector3 On(float x, float z, float up = 0) => V(x, G(x, z) + up, z); var orange = Pt("#F0702A", 0.3f); var blue = Pt("#2F6FA8", 0.35f); var steel = Pt("#8E969E", 0.6f); var white = Pt("#F7F5EF", 0.3f); var wood = Sf("timber", "#7E5B3B");
            // Orange nets up both sides of the hill, bending with it.
            foreach (float z in new[] { 5497.5f, 5642.5f }) for (float x = -4770; x < -4620; x += 5) { Vector3 a = On(x, z), b = On(x + 5, z); k.Tube(steel, a - V(0, 0.4f, 0), a + V(0, 1.5f, 0), 0.03f, 5); foreach (float y in new[] { 0.25f, 0.65f, 1.05f, 1.45f }) k.Tube(orange, a + V(0, y, 0), b + V(0, y, 0), y > 1.4f ? 0.022f : 0.012f, 4, false); for (int i = 0; i < 10; i++) { var p = Vector3.Lerp(a, b, i / 10f); k.Tube(orange, p + V(0, 0.25f, 0), Vector3.Lerp(a, b, (i + 1) / 10f) + V(0, 1.45f, 0), 0.008f, 3, false); } if (Pace.Long) yield return null; }
            // Two stands full of people, banners in front, flags of the clubs, a finish arch.
            foreach (var (z, s) in new[] { (5470f, 1), (5666f, 2) }) { if (Mathf.Abs(G(-4776, z)) < 1.2f) Bleacher(k, On(-4776, z), 270, 14, 5, 16, s); yield return null; }
            string[] hue = { "#C8202F", "#2F6FA8", "#F0B03C", "#2F5A45", "#7A5AA0", "#F7F5EF" }; for (int i = 0; i < 12; i++) { var p = On(-4781, 5502 + i * 12.4f); if (West.RoadAt(p.x, p.z, 2) != null || Mathf.Abs(p.z - 5560) < 12) continue; FairFlag(k, p, 7, hue[i % 6], hue[(i + 5) % 6]); }
            { Vector3 a = On(-4764, 5582), b = On(-4764, 5604); foreach (var p in new[] { a, b }) { k.Block(blue, p - V(0, 0.3f, 0), V(1, 5.6f, 1)); Spot(p, 0.5f); } k.Box(blue, (a + b) / 2 + V(0, 5.5f, 0), V(1, 1.3f, 23), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign((a + b) / 2 + V(e * 0.56f, 5.5f, 0), e * 90, "HOWELSEN HILL", "#2F6FA8", 12, 1.05f, root); }
            // The judges' tower beside the big jump, lit windows and a clock.
            { var p = On(-4648, 5633); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Tube(wood, p + V(a * 2, -1.5f, b * 1.8f), p + V(a * 1.7f, 9, b * 1.5f), 0.16f, 7); Spot(p + V(a * 2, 0, b * 1.8f), 0.55f); } for (int i = 0; i < 3; i++) foreach (int b in new[] { -1, 1 }) k.Tube(wood, p + V(-1.9f, i * 3, b * 1.7f), p + V(1.9f, i * 3 + 3, b * 1.6f), 0.07f, 5); for (int j = 0; j < 2; j++) { float y = 6 + j * 3; k.Box(wood, p + V(0, y, 0), V(5, 0.2f, 4.4f), 0, 0.5f, true, true); k.Box(Sf("boards", "#8E3B2E"), p + V(0, y + 0.6f, 0), V(4.6f, 1, 4), 0, 0.5f, true, true); lit.Box(Shapes.Glow(Shapes.Hex("#FFE3AE")), p + V(0, y + 1.7f, 0), V(4.4f, 1.1f, 3.8f), 0, 0.5f, true, true); k.Box(wood, p + V(0, y + 2.4f, 0), V(4.8f, 0.3f, 4.2f), 0, 0.5f, true, true); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 0, 1 }) k.Block(wood, p + V(a * 2.25f, y + 1.1f, b * 1.9f), V(0.14f, 1.2f, 0.14f)); } k.Gable(Sf("rooftile", "#3E5A4A", 1), wood, p + V(0, 11.6f, 0), 5.4f, 5.6f, 1.8f, 0, 0.3f); k.Box(PineSnow, p + V(0, 13.2f, 0), V(1.6f, 0.3f, 5.4f), 0, 0.5f, true, true); k.Tube(white, p + V(-2.36f, 7.1f, 0), p + V(-2.46f, 7.1f, 0), 0.7f, 20); foreach (var (dy, dz) in new[] { (0.45f, 0f), (0, 0.32f) }) k.Tube(Pt("#14161A", 0.3f), p + V(-2.5f, 7.1f, 0), p + V(-2.5f, 7.1f + dy, dz), 0.03f, 5); }
            yield return null;
            // People at the rope, a warm hut, hay bales round the outrun, snow guns quiet by day.
            foreach (int e in new[] { -1, 1 }) { float z = 5570 + e * 74.6f; for (int i = 0; i < 8; i++) SeatAt(On(-4767 + i * 4.3f, z + e * (0.9f + i % 3 * 0.4f)), (e > 0 ? 180 : 0) + i * 17 % 40 - 20, Rest.Stand); for (float x = -4768; x < -4736; x += 8) Ropes(k, On(x, z), On(x + 8, z)); }
            WestStand(k, fronts, On(-4780, 5650), "#8E3B2E", "HOT COCOA", 9); WestStand(k, fronts, On(-4780, 5492), "#2F5A45", "WAFFLES", 2); FireRing(k, lit, On(-4781, 5640), 5);
            for (int i = 0; i < 14; i++) { var p = On(-4758 + i % 2 * 1.1f, 5500 + i * 10.4f); if (Mathf.Abs(p.z - 5570) < 56) continue; HayRoll(k, p, 90); Spot(p, 0.75f); fronts.Details.Add(d => d.Dome(PineSnow, p + V(0, 1.45f, 0), 0.62f, 0.3f, 9, 3)); }
            var done = Done(k, lit, fronts, "Howelsen day"); while (done.MoveNext()) yield return null;
        }
    }
}
