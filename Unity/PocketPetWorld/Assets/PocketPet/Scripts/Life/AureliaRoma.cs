using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public static partial class Aurelia
    {
        /// Stairs in the city you walk up: the great steps and the terrace over them, the basilica's, and the Rotonda's porch. 0 = the street.
        static float Steps(float x, float z)
        {
            if (x > -85 && x < -15 && z > 518 && z < 676) { if (z >= 600) return 15.5f; float w = z < 545.85f ? 30 : z < 572.25f ? 24 : 20; return Mathf.Abs(x + 50) > w ? 0 : Mathf.Clamp01((z - 518.9f) / 79) * 15.5f; }
            if (z > 360 && z < 486 && x > 589 && x < 711) { if (z > 390 && Mathf.Abs(x - 650) > 50) return 0; return Mathf.Min(1.6f, (z - 360) / 8.4f * 1.6f); }
            float dx = x + 150, dz = z - 42; if (dx * dx + dz * dz < 18.5f * 18.5f) return 0.51f; if (Mathf.Abs(dx) < 17.5f && dz > 0 && dz < 37.5f) return Mathf.Min(0.51f, (37.5f - dz) / 1.1f * 0.51f); return 0;
        }
    }

    /// Rome was built before the other cities, so it borrows their hands: this dresses its squares, and builds what's behind the doors of the
    /// Rotonda and the basilica.
    public class Roma : EuroCity
    {
        public override string Id => "italy"; public override string Name => "Roma"; public override Vector2 Origin => new Vector2(L.Origin.x, L.Origin.y); public override Rect Ground => City;
        protected override Rect City => Rect.MinMaxRect(-1300, -1300, 1300, 1100); public override bool Rails => false; protected override float SX => 0; protected override float SZ => 0; protected override string Paving => "#6E6862"; protected override int Things => 320; protected override bool PingPong => false;
        protected override void Plan() { } protected override void Spots() { } protected override float Land(float x, float z) => Aurelia.Height(x, z);
        protected override Town.EuroPlant YardTree => Town.EuroPlant.Umbrella; protected override Town.EuroPlant StreetTree => Town.EuroPlant.Plane;
        /// The parade comes by the basilica, and the Arena has shows of its own.
        protected override Rect[] Clear => new[] { Rect.MinMaxRect(640, 103, 660, 372), Rect.MinMaxRect(-76, 498, -24, 520), Rect.MinMaxRect(-226, 440, -212, 456), Rect.MinMaxRect(-257, 403, -243, 436), Rect.MinMaxRect(170, 800, 190, 1100), Rect.MinMaxRect(2, 938, 354, 958) };
        static readonly List<Rect> Grand2 = new List<Rect> { Rect.MinMaxRect(-198, 2, -102, 198), Rect.MinMaxRect(-98, -398, -2, -102), Rect.MinMaxRect(-298, 402, -202, 498), Rect.MinMaxRect(-598, 2, -402, 398), Rect.MinMaxRect(-98, 502, -2, 698), Rect.MinMaxRect(502, 102, 798, 498), Rect.MinMaxRect(2, 802, 354, 1098) };
        Material trav, gilt, porph, verde, giallo, tint;
        const float Cx = 650, Cz = 455, Fl = 1.62f;

        protected override void Hushed() { foreach (var d in Aurelia.Doors.Values) quiet.Add(d.Stand); foreach (var d in Aurelia.Jobs.Values) quiet.Add(d.Stand); foreach (var (_, d) in Aurelia.Counters) quiet.Add(d.Stand); }

        public IEnumerator Work(Abroad.Land land)
        {
            var laid = Kit.Laid; Into(land); var o = L.Origin; laid?.RemoveAll(q => !Grand2.Exists(g => g.Contains(q.r.center - o)));      // the squares and the park; the courtyards have their own gardens
             Strolls.AddRange(Aurelia.Strolls); Kit.Laid = laid; yield return Guarded(Dress()); Kit.Laid = null; yield return Guarded(Sights()); yield return Abroad.FlushKits(L, Kits, Name);
        }

        protected override IEnumerator Sights()
        {
            trav = EuroTex.Stone("#DCCFB4"); gilt = M("#D0A54A", 0.75f); porph = Surf.Get("marble", "#8E4A48", 1) ?? M("#8E4A48", 0.6f); verde = Surf.Get("marble", "#6E8A78", 1) ?? M("#6E8A78", 0.6f); giallo = Surf.Get("marble", "#DDB878", 1) ?? M("#DDB878", 0.6f); tint = EuroTex.Stucco("#D8CCB4");
            Standing(Terrace); yield return null; Under(); yield return null; yield return Nave(); yield return null; Cross(); yield return null;
        }

        // ---------- The great steps ----------

        /// The terrace over the steps: a parapet all round, painters, lamps, benches with the whole city below.
        void Terrace()
        {
            foreach (float e in new[] { -1f, 1f }) { foreach (var (w, z0, z1) in new[] { (30.6f, 518.6f, 545.8f), (24.6f, 545.4f, 572.2f), (20.6f, 571.8f, 600) }) Solid(-50 + e * w - 0.5f, z0, -50 + e * w + 0.5f, z1); Solid(-50 + e * 27.6f - 3.4f, 545, -50 + e * 27.6f + 3.4f, 545.8f); Solid(-50 + e * 22.6f - 2.4f, 571.4f, -50 + e * 22.6f + 2.4f, 572.2f); Solid(-50 + e * 27.7f - 7.5f, 599.8f, -50 + e * 27.7f + 7.5f, 600.8f); float x = -50 + e * 34.6f; Solid(x - 0.5f, 600, x + 0.5f, 630); Solid(x - e * 1.1f - 0.5f, 630, x - e * 1.1f + 0.5f, 676); void Rail(float at, float z0, float z1) => Town.EuroBalusters(K(at, z0), trav, P(at, 15.5f, e < 0 ? z0 : z1), P(at, 15.5f, e < 0 ? z1 : z0), 1.1f); Rail(x, 600.5f, 630); Rail(x - e * 1.1f, 630, 675); B(K(x, 630), trav, Mathf.Min(x - e * 1.3f, x + e * 0.2f), Mathf.Max(x - e * 1.3f, x + e * 0.2f), 15.5f, 16.7f, 629.6f, 630.2f); }
            Solid(-85, 674.6f, -15, 675.6f); Solid(-66.6f, 648.6f, -33.4f, 675); foreach (float x in new[] { -72f, -28 }) Solid(x - 4.1f, 647.9f, x + 4.1f, 656.1f); Solid(-51.6f, 626.4f, -48.4f, 629.6f);
            K(-50, 620).Ground(EuroTex.Cobble("#857D73"), L.R(-84, 601, -16, 649), 15.52f, 0.5f); for (int i = 0; i < 8; i++) K(-50, 620).Ground(EuroTex.Slabs("#E9DFCB"), L.R(-81 + i * 8.7f, 601, -80.2f + i * 8.7f, 649), 15.53f, 0.5f); for (int i = 0; i < 6; i++) K(-50, 620).Ground(EuroTex.Slabs("#E9DFCB"), L.R(-84, 604 + i * 8.6f, -16, 604.8f + i * 8.6f), 15.535f, 0.5f); foreach (float x in new[] { -80f, -62, -38, -20 }) Town.EuroLamp(L, P(x, 15.5f, 602.6f), 1, 0); foreach (float x in new[] { -76f, -66, -34, -24 }) Town.EuroBenchAt(L, P(x, 15.5f, 604), 180, false);
            for (int i = 0; i < 4; i++) { float x = new[] { -79f, -74, -26, -20 }[i]; Put(11, x, 15.52f, 634 + i % 2 * 5, i < 2 ? 90 : 270, 31 + i * 7); } Put(7, -68, 15.52f, 640, 90, 12); Put(10, -36, 15.52f, 614, 200, 5); Put(12, -60, 15.52f, 620, 0, 9); foreach (float x in new[] { -81f, -19 }) foreach (float z in new[] { 612f, 624, 646 }) { var k = K(x, z); k.Cyl(M("#B4623F", 0.15f), P(x, 15.5f, z), 0.5f, 0.8f, 12, true, 0.5f, 0.75f); Town.EuroTree(L, P(x, 16.2f, z), Town.EuroPlant.Oleander, 1.5f); Solid(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f); }
            // People who came up for the evening, sitting on the steps with an ice cream.
            for (int i = 0; i < 12; i++) { int s = 2 + i * 5 % 31; float w = s < 12 ? 26 : s < 24 ? 20 : 16, z = 520 + s * 2.2f, x = -50 + Mathf.Sin(i * 2.4f) * w; Someone(x, s * 0.42f + 0.05f, z - 1, 180 + Mathf.Sin(i * 1.7f) * 24, true); }
            Someone(-55, 15.52f, 606, 180); Someone(-44, 15.52f, 605, 160);
        }

        // ---------- The Rotonda ----------

        /// A surface you see from inside: from ring (r0, y0) up to ring (r1, y1), one piece of it per side.
        void Inner(Kit k, Material m, Vector3 c, float r0, float y0, float r1, float y1, int n, System.Func<int, bool> want = null, float from = 0)
        {
            for (int i = 0; i < n; i++) { if (want != null && !want(i)) continue; float a = from + i * Mathf.PI * 2 / n, b = from + (i + 1) * Mathf.PI * 2 / n; Vector3 A(float t, float r, float y) => c + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); float s = (y1 - y0 + Mathf.Abs(r1 - r0)) * 0.5f; k.Quad(m, A(b, r0, y0), A(b, r1, y1), A(a, r1, y1), A(a, r0, y0), new Vector2(b * r0 * 0.5f, 0), new Vector2(b * r1 * 0.5f, s), new Vector2(a * r1 * 0.5f, s), new Vector2(a * r0 * 0.5f, 0)); }
        }

        /// Under the dome with the hole in it: colored marble, seven niches, and a circle of daylight that wanders across the floor.
        void Under()
        {
            const float cx = -150, cz = 42, R0 = 17.6f, D = 2.3f; var k = K(cx, cz); var c = P(cx, 0, cz); const int N = 48; bool Door(int i) => i is 11 or 12; var dusk = M("#B9AD98", 0.15f); var deep = M("#9A8F7C", 0.1f); var sky = M("#DDEEFA", 0.3f); var bronze = M("#5E5236", 0.65f);
            // The ring of wall, in strips, with the doorway in the north.
            for (int i = -21; i < 21; i++) { float m = i < 0 ? i + 1 : i, far = i < 0 ? i : i + 1, wo = Mathf.Sqrt(Mathf.Max(0, 441 - far * far)), wi = Mathf.Abs(m) < R0 ? Mathf.Sqrt(R0 * R0 - m * m) : 0; if (wo < 0.3f) continue; float gap = i > 0 && wi < D ? D : wi; if (gap <= 0) { Solid(cx - wo, cz + i, cx + wo, cz + i + 1); continue; } if (wo - gap < 0.1f) continue; Solid(cx - wo, cz + i, cx - gap, cz + i + 1); Solid(cx + gap, cz + i, cx + wo, cz + i + 1); }
            foreach (int e in new[] { -1, 1 }) { Solid(cx + e * 3 - 0.7f, cz + 17, cx + e * 3 + 0.7f, cz + 22); B(k, trav, cx + e * 17.1f - 0.4f, cx + e * 17.1f + 0.4f, 0, 1.3f, cz + 20, cz + 36); Solid(cx + e * 17.1f - 0.4f, cz + 20, cx + e * 17.1f + 0.4f, cz + 36); B(k, trav, Mathf.Min(cx + e * D, cx + e * 5.7f), Mathf.Max(cx + e * D, cx + e * 5.7f), 0, 11, cz + 16.9f, cz + 21.2f); var leaf = At(cx + e * (D - 0.12f), cz + 18.9f, 0); leaf.Box(k, bronze, -0.08f, 0.08f, 0.52f, 7.9f, -1.9f, 1.9f); for (int p = 0; p < 4; p++) leaf.Box(k, M("#7A6A44", 0.7f), -0.11f, 0.11f, 1 + p * 1.75f, 2.4f + p * 1.75f, -1.5f, 1.5f); foreach (float x in new[] { -14f, -6, 6, 14 }) if (x * e > 0) foreach (float z in new[] { 25f, 30 }) Solid(cx + x - 0.75f, cz + z - 0.75f, cx + x + 0.75f, cz + z + 0.75f); }
            B(k, trav, cx - 5.7f, cx + 5.7f, 8, 11, cz + 17.4f, cz + 21.2f); foreach (int e in new[] { -1, 1 }) B(k, marble, cx + e * 2.7f - 0.4f, cx + e * 2.7f + 0.4f, 0.5f, 8.4f, cz + 21.1f, cz + 21.6f); B(k, marble, cx - 3.3f, cx + 3.3f, 8, 8.9f, cz + 21.1f, cz + 21.7f); K(cx, cz + 19).Ground(marble, L.R(cx - D, cz + 16.9f, cx + D, cz + 22), 0.53f, 0.4f);
            // The floor: squares and rounds of stone from every end of the empire.
            k.Disc(EuroTex.Slabs("#D9CDB6"), c + Vector3.up * 0.53f, R0, 48, 0.4f); for (int a = -5; a <= 5; a++) for (int b = -5; b <= 5; b++) { var o = c + new Vector3(a * 3, 0.545f, b * 3); if (new Vector2(a * 3, b * 3).magnitude > 15.4f) continue; var m = (Mathf.Abs(a * 3 + b) % 3) switch { 0 => porph, 1 => giallo, _ => verde }; if ((a + b) % 2 == 0) k.Disc(m, o, 1.15f, 24, 0.5f); else k.Box(m, o, new Vector3(2.1f, 0.01f, 2.1f)); k.Flat(M("#EDE6D6", 0.5f), o + Vector3.up * 0.007f, 1.4f, 1.5f, 4); } k.Disc(M("#FFF4D2", 0.9f), c + new Vector3(-5, 0.565f, 3), 3.1f, 32); k.Flat(M("#F6E2B4", 0.8f), c + new Vector3(-5, 0.562f, 3), 3.1f, 3.6f, 32);
            // The wall: a marble dado, niches with columns, two ledges with gold between them.
            Inner(k, giallo, c, R0, 0.5f, R0, 8.2f, N, i => !Door(i)); Inner(k, trav, c, R0, 8.2f, R0, 12, N); foreach (var (y, h, r) in new[] { (0.5f, 0.5f, 0.16f), (8.2f, 0.9f, 0.7f), (11.6f, 0.7f, 0.6f) }) { Inner(k, marble, c, R0 - r, y, R0 - r, y + h, N, i => y > 1 || !Door(i)); k.Flat(marble, c + Vector3.up * (y + h), R0 - r, R0, N); if (y > 1) Inner(k, dusk, c, R0, y - 0.3f, R0 - r, y, N); } Inner(k, gilt, c, R0 - 0.06f, 9.3f, R0 - 0.06f, 9.5f, N);
            for (int i = 0; i < 16; i++) { float a = (i * 22.5f + 11.25f) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = Quaternion.LookRotation(d); var at = c + d * (R0 - 0.1f); k.Box(porph, at + Vector3.up * 10.4f, new Vector3(3, 1.6f, 0.2f), q, Vector2.one * 0.5f); if (d.z > 0.9f) continue; Town.EuroColumn(k, i % 2 == 0 ? porph : verde, at - d * 0.55f + Vector3.up * 0.5f, 0.42f, 7.6f, true, 14); }
            string[] who = { "CAESAR", "MARS", "VENVS", "IVPPITER", "APOLLO", "DIANA", "NEPTVNVS" };
            for (int i = 0; i < 7; i++)
            {
                float a = (135 + i * 45) * Mathf.Deg2Rad; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var o = c + d * (R0 - 0.35f); var s = new Site(L, o, yaw); bool altar = i == 3;
                Opening(k, s, 0, 0.55f, 4.2f, 7.2f, true, marble, dusk, 0.3f); s.Box(k, marble, -1.3f, 1.3f, 0.5f, 1.9f, -1.5f, -0.2f); s.Box(k, trav, -1.5f, 1.5f, 1.9f, 2.1f, -1.65f, -0.1f); var f = s.W(0, 0, -0.8f) - P(0, 0, 0); SolidPoly(f.x, f.z, 1.6f, 8, 0);
                if (!altar) { Town.EuroStatue(k, marble, s.W(0, 2.1f, -0.8f), 3.6f, yaw + 180, i); Letters(s.W(0, 1.3f, -1.53f), yaw + 180, who[i], "#6E5A30", 2, 0.34f); } else { k.Tube(gilt, s.W(0, 4.4f, -0.45f), s.W(0, 4.4f, -0.3f), 1, 28); for (int j = 0; j < 20; j++) { float t = j * Mathf.PI / 10; k.Tube(gilt, s.W(Mathf.Cos(t) * 1.05f, 4.4f + Mathf.Sin(t) * 1.05f, -0.4f), s.W(Mathf.Cos(t) * (j % 2 == 0 ? 1.9f : 1.5f), 4.4f + Mathf.Sin(t) * (j % 2 == 0 ? 1.9f : 1.5f), -0.4f), 0.07f, 5, true, 0.01f); } for (int j = 0; j < 6; j++) { float u = -1.05f + j * 0.42f; k.Cyl(gilt, s.W(u, 2.1f, -1.3f), 0.05f, 0.5f, 7); k.Cyl(white, s.W(u, 2.6f, -1.3f), 0.035f, 0.35f, 6); k.Dome(glow, s.W(u, 2.95f, -1.3f), 0.03f, 0.1f, 5, 2); } }
                foreach (int e in new[] { -1, 1 }) { var l = s.W(e * 1.9f, 0, -1.9f); k.Cyl(gilt, l + Vector3.up * 0.5f, 0.035f, 1, 6); k.Dome(gilt, l + Vector3.up * 1.5f, 0.06f, 0.1f, 6, 3); } k.Tube(porph, s.W(-1.9f, 1.36f, -1.9f), s.W(0, 1.18f, -1.9f), 0.03f, 5, false); k.Tube(porph, s.W(0, 1.18f, -1.9f), s.W(1.9f, 1.36f, -1.9f), 0.03f, 5, false);
            }
            // The dome: five rings of sunken squares, the eye, and the sky in it.
            const float Y0 = 12.3f; const int C = 28; Vector2 Q(float t) => new Vector2(Mathf.Cos(t) * R0, Y0 + Mathf.Sin(t) * (R0 - 0.3f)); float[] belt = { 0, 0.21f, 0.42f, 0.62f, 0.81f, 0.98f }; for (int r = 0; r < 5; r++) { var a = Q(belt[r]); var b = Q(belt[r + 1]); Inner(k, dusk, c, a.x, a.y, b.x, b.y, C * 2); for (int lay = 0; lay < 2; lay++) { float g = 0.16f + lay * 0.14f; var a1 = Q(Mathf.Lerp(belt[r], belt[r + 1], g)); var b1 = Q(Mathf.Lerp(belt[r], belt[r + 1], 1 - g)); for (int i = 0; i < C; i++) { float t0 = (i + g) * Mathf.PI * 2 / C, t1 = (i + 1 - g) * Mathf.PI * 2 / C; Vector3 A(float t, Vector2 p) => c + new Vector3(Mathf.Cos(t) * (p.x - 0.05f - lay * 0.04f), p.y - 0.04f - lay * 0.03f, Mathf.Sin(t) * (p.x - 0.05f - lay * 0.04f)); k.Face(lay == 0 ? deep : tint, A(t1, a1), A(t1, b1), A(t0, b1), A(t0, a1), Vector2.one * 0.4f); } } }
            { var a = Q(0.98f); var b = Q(1.34f); Inner(k, dusk, c, a.x, a.y, b.x, b.y, C * 2); Inner(k, bronze, c, b.x, b.y - 0.1f, b.x, b.y + 0.7f, C * 2); var o = c + Vector3.up * (b.y + 0.68f); for (int i = 0; i < 24; i++) { float t0 = i * Mathf.PI / 12, t1 = t0 + Mathf.PI / 12; k.Tri(sky, o, o + new Vector3(Mathf.Cos(t0), 0, Mathf.Sin(t0)) * b.x, o + new Vector3(Mathf.Cos(t1), 0, Mathf.Sin(t1)) * b.x, Vector2.zero, Vector2.up, Vector2.one); } }
            for (int i = 0; i < 6; i++) { float a = (i * 57 + 200) * Mathf.Deg2Rad; Someone(cx + Mathf.Cos(a) * (6 + i % 3 * 2.6f), 0.54f, cz + Mathf.Sin(a) * (6 + i % 3 * 2.6f), i * 83); } foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { float x = cx + e * 4.6f, z = cz - 3 - i * 2.4f; B(k, wood, x - 1.9f, x + 1.9f, 0.96f, 1.04f, z - 0.25f, z + 0.25f); B(k, wood, x - 1.9f, x + 1.9f, 1.04f, 1.5f, z + 0.25f, z + 0.32f); foreach (float q in new[] { -1.8f, 1.8f }) B(k, wood, x + q - 0.06f, x + q + 0.06f, 0.52f, 0.96f, z - 0.25f, z + 0.3f); Solid(x - 1.9f, z - 0.25f, x + 1.9f, z + 0.33f); }
        }

        // ---------- The basilica ----------

        Vector3 N0(float x, float y, float z) => P(Cx + x, y, z);

        /// Four bays of arches on each side, a barrel of gold over them, side chapels behind.
        IEnumerator Nave()
        {
            const float W = 14, Aisle = 20, Z0 = 392, Z1 = 441.5f, Spring = 19; var ivory = EuroTex.Stucco("#EFE6D2"); var k = K(Cx, 410); var kb = K(Cx, 455);
            // Walls you bump into: the front with its door, the flanks, the back, the piers.
            foreach (int e in new[] { -1, 1 })
            {
                void S(float a, float b, float z0, float z1) => Solid(Cx + Mathf.Min(e * a, e * b), z0, Cx + Mathf.Max(e * a, e * b), z1);
                S(2.6f, 59, 379.6f, 390); S(Aisle, 50, 390, 486); S(58, 61, 366, 380); S(W, Aisle, 438.6f, Z1); S(W, Aisle, 468.5f, 486); B(k, trav, Cx + e * 59.6f - 1.2f, Cx + e * 59.6f + 1.2f, 0, 3.4f, 365, 380); Town.EuroStatue(k, marble, N0(e * 59.6f, 3.4f, 368), 4.4f, 180, e + 3); foreach (float x in new[] { 7f, 21, 35, 49 }) S(x - 1.6f, x + 1.6f, 377, 380);
                B(kb, ivory, Mathf.Min(Cx + e * W, Cx + e * Aisle), Mathf.Max(Cx + e * W, Cx + e * Aisle), 1.5f, 33, 438.6f, Z1); B(kb, ivory, Mathf.Min(Cx + e * W, Cx + e * Aisle), Mathf.Max(Cx + e * W, Cx + e * Aisle), 1.5f, 33, 468.5f, 478); B(k, ivory, Mathf.Min(Cx + e * W, Cx + e * Aisle), Mathf.Max(Cx + e * W, Cx + e * Aisle), 1.5f, 33, 390, Z0);
                // The arches, seen from both sides, flat columns between them, a ledge you could walk on.
                Vector3 a0 = N0(e * W, 1.6f, e < 0 ? Z0 : 438.6f), b0 = N0(e * W, 1.6f, e < 0 ? 438.6f : Z0); Town.EuroArches(k, ivory, a0, b0, Spring - 1.6f, 4, 0.64f, 8, 1, 2, null, marble, true); Town.EuroLedge(k, marble, a0 + Vector3.up * (Spring - 2.6f), b0 + Vector3.up * (Spring - 2.6f), 1, 1.1f); k.Tube(gilt, a0 + Vector3.up * (Spring - 3.1f) - Vector3.right * e * 0.1f, b0 + Vector3.up * (Spring - 3.1f) - Vector3.right * e * 0.1f, 0.09f, 6, false);
                for (int i = 0; i <= 4; i++) { float z = Z0 + i * 11.65f; float s0 = i == 0 ? z : z - 2.1f, s1 = i == 4 ? z : z + 2.1f; S(W, W + 2, s0, s1); foreach (float d in new[] { -1.1f, 1.1f }) { float q = z + (i == 0 ? 1 + d * 0.6f : i == 4 ? -1 + d * 0.6f : d); B(k, i % 2 == 0 ? porph : verde, Cx + e * (W - 0.15f) - 0.2f, Cx + e * (W - 0.15f) + 0.2f, 2.6f, 14.8f, q - 0.45f, q + 0.45f); B(k, gilt, Cx + e * (W - 0.15f) - 0.3f, Cx + e * (W - 0.15f) + 0.3f, 14.8f, 15.8f, q - 0.6f, q + 0.6f); B(k, marble, Cx + e * (W - 0.15f) - 0.3f, Cx + e * (W - 0.15f) + 0.3f, 1.6f, 2.6f, q - 0.6f, q + 0.6f); } }
                // The chapels along the aisle: an altar and a picture in each, a lamp on a chain.
                B(k, ivory, Mathf.Min(Cx + e * W, Cx + e * Aisle), Mathf.Max(Cx + e * W, Cx + e * Aisle), 15, 15.3f, Z0, 438.6f); string[] hue = { "#3E5E8A", "#8A4A3E", "#4E6E4A", "#7A5A8A" };
                for (int i = 0; i < 4; i++)
                {
                    float z = Z0 + (i + 0.5f) * 11.65f; var s = new Site(L, N0(e * Aisle, 1.6f, z), e * 90); Opening(k, s, 0, 0.1f, 6, 10.5f, true, marble, giallo, 0.4f); s.Box(k, marble, -1.9f, 1.9f, 0, 1.1f, -1.5f, -0.4f); s.Box(k, white, -2, 2, 1.1f, 1.16f, -1.6f, -0.35f); s.Solid(-2, 2, -1.6f, 0);
                    s.Box(k, gilt, -1.5f, 1.5f, 2, 6.2f, -0.62f, -0.5f); s.Box(k, M(hue[i], 0.3f), -1.25f, 1.25f, 2.25f, 5.95f, -0.66f, -0.6f); for (int j = 0; j < 3; j++) { float u = (j - 1) * 0.7f; k.Dome(M(new[] { "#C8A060", "#E6D8B8", "#A8503E" }[(i + j) % 3], 0.2f), s.W(u, 2.5f, -0.68f), 0.34f, 1.5f + (j == 1 ? 0.5f : 0), 8, 4); k.Dome(M("#D8A888", 0.2f), s.W(u, 4 + (j == 1 ? 0.5f : 0), -0.72f), 0.17f, 0.36f, 8, 4); } k.Ring(gilt, s.W(0, 5.2f, -0.72f), 0.3f, 0.03f, 16);
                    for (int j = 0; j < 4; j++) { float u = -1.5f + j; k.Cyl(gilt, s.W(u, 1.16f, -1.1f), 0.05f, 0.4f, 6); k.Cyl(white, s.W(u, 1.56f, -1.1f), 0.035f, 0.3f, 6); k.Dome(glow, s.W(u, 1.86f, -1.1f), 0.03f, 0.1f, 5, 2); } k.Tube(gilt, N0(e * 17, 15, z), N0(e * 17, 7.4f, z), 0.02f, 4, false); k.Dome(porph, N0(e * 17, 7, z), 0.24f, 0.4f, 8, 4); k.Dome(glow, N0(e * 17, 7.36f, z), 0.1f, 0.2f, 6, 3);
                }
                // Benches to both sides of the walk.
                for (int i = 0; i < 9; i++) { float z = 404 + i * 2.6f; B(k, wood, Cx + e * 6.3f - 4, Cx + e * 6.3f + 4, 2.04f, 2.1f, z - 0.25f, z + 0.25f); B(k, wood, Cx + e * 6.3f - 4, Cx + e * 6.3f + 4, 2.1f, 2.62f, z - 0.33f, z - 0.25f); foreach (float d in new[] { -3.9f, 0, 3.9f }) B(k, wood, Cx + e * 6.3f + d - 0.06f, Cx + e * 6.3f + d + 0.06f, 1.62f, 2.04f, z - 0.33f, z + 0.25f); S(2.3f, 10.3f, z - 0.34f, z + 0.26f); if (i % 3 == 1) Someone(Cx + e * (4 + i * 0.6f), 2.06f, z, 0, true); }
            }
            Solid(Cx - 50, 478, Cx + 50, 486); yield return null;
            // The barrel: coffers with a gold rosette, gold ribs at every pier.
            const int N = 14; Vector3 V(int i, float z, float r) { float a = Mathf.PI * i / N; return N0(-Mathf.Cos(a) * r, Spring + Mathf.Sin(a) * r, z); }
            void Barrel(Kit kk, float z0, float z1, int cells) { float d = (z1 - z0) / cells; for (int j = 0; j < cells; j++) for (int i = 0; i < N; i++) { float a = z0 + j * d, b = a + d; kk.Face(ivory, V(i + 1, a, W), V(i + 1, b, W), V(i, b, W), V(i, a, W), Vector2.one * 0.4f); var m = (V(i, a, W - 0.05f) + V(i + 1, b, W - 0.05f)) / 2; var inn = (N0(0, Spring, (a + b) / 2) - m).normalized; Vector3 C(int q, float t) => m + (V(q, t, W) - (V(i, a, W) + V(i + 1, b, W)) / 2) * 0.72f + inn * 0.04f; kk.Face(giallo, C(i + 1, a), C(i + 1, b), C(i, b), C(i, a), Vector2.one * 0.5f); kk.Tube(gilt, m, m + inn * 0.16f, 0.42f, 8, true, 0.1f); } }
            Barrel(k, 390, Z1, 16); Barrel(kb, 468.5f, 478, 3); foreach (float z in new[] { 390.3f, 403.6f, 415.3f, 427, 438.6f, 441.3f, 468.7f }) for (int i = 0; i < N; i++) (z < 430 ? k : kb).Tube(gilt, V(i, z, W - 0.06f), V(i + 1, z, W - 0.06f), 0.2f, 6, false); yield return null;
            // The floor: pale marble, a runner of dark stone, great rounds down the middle.
            for (int i = 0; i < 2; i++) K(Cx, 410 + i * 44).Ground(Surf.Get("marble", "#E2D8C6", 1) ?? marble, L.R(Cx - Aisle, i == 0 ? 390 : 434, Cx + Aisle, i == 0 ? 434 : 478), Fl, 0.3f); K(Cx, 385).Ground(marble, L.R(Cx - 2.6f, 378, Cx + 2.6f, 390), Fl, 0.3f); foreach (float x in new[] { -2f, 2 }) k.Ground(porph, L.R(Cx + x - 0.15f, 390, Cx + x + 0.15f, 441), Fl + 0.02f, 0.5f); for (int i = 0; i < 9; i++) { k.Disc(i % 2 == 0 ? porph : verde, N0(0, Fl + 0.021f, 395 + i * 5), 1.5f, 24); k.Flat(giallo, N0(0, Fl + 0.022f, 395 + i * 5), 1.5f, 1.75f, 24); }
            // The bronze doors stand open; over them, inside, the dedication in letters a yard high.
            foreach (int e in new[] { -1, 1 }) { B(k, M("#5E5236", 0.65f), Cx + e * 2.5f - 0.08f, Cx + e * 2.5f + 0.08f, 1.6f, 10, 381, 384.6f); for (int i = 0; i < 4; i++) B(k, gilt, Cx + e * 2.42f - 0.06f, Cx + e * 2.42f + 0.06f, 2.3f + i * 2, 3.7f + i * 2, 381.5f, 384.1f); var w = N0(e * 8, 1.6f, 393.4f); k.Cyl(marble, w, 0.3f, 0.9f, 10, false, 0.5f, 0.2f); k.Cyl(marble, w + Vector3.up * 0.9f, 0.3f, 0.3f, 14, true, 0.5f, 0.7f); k.Disc(water, w + Vector3.up * 1.21f, 0.6f, 14); SolidPoly(Cx + e * 8, 393.4f, 0.75f, 8, 0); } Letters(N0(0, 15.6f, 390.1f), 0, "IN HONOREM PRINCIPIS AVRELII", "#B08A3A", 22, 1.3f);
            Someone(Cx - 1, Fl, 399, 20); Someone(Cx + 16.6f, Fl, 412, 90); Someone(Cx - 16.4f, Fl, 424, 270); Someone(Cx + 17, Fl, 434, 60);
        }

        /// Where the arms meet: the canopy on its four twisted columns, the drum of windows, the dome, and the sun behind the last altar.
        void Cross()
        {
            const float W = 14, H = 13.5f, Spring = 19, Top = 33; var k = K(Cx, Cz); var c = P(Cx, 0, Cz); var ivory = EuroTex.Stucco("#EFE6D2"); var blue = M("#4A6A96", 0.2f); var bronze = M("#4E3E28", 0.7f);
            // From the square down below to the round up there.
            const int N = 48; Vector3 Sq(float a) { float x = Mathf.Cos(a), z = Mathf.Sin(a), t = Mathf.Min(W / Mathf.Max(0.0001f, Mathf.Abs(x)), H / Mathf.Max(0.0001f, Mathf.Abs(z))); x *= t; z *= t; float off = Mathf.Abs(Mathf.Abs(x) - W) < 0.01f ? z : x; return c + new Vector3(x, Spring + Mathf.Sqrt(Mathf.Max(0, W * W - off * off)) - 0.02f, z); } Vector3 Ro(float a, float r, float y) => c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N + Mathf.PI / 4, b = a + Mathf.PI * 2 / N; k.Face(i / 6 % 2 == 0 ? ivory : ivory, Sq(b), Ro(b, H, Top), Ro(a, H, Top), Sq(a), Vector2.one * 0.4f); }
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) { float a = Mathf.Atan2(ez, ex); var m = (Sq(a) + Ro(a, H, Top)) / 2; var inn = (c + Vector3.up * 24 - m).normalized; k.Tube(gilt, m, m + inn * 0.2f, 2.3f, 28); k.Tube(blue, m + inn * 0.2f, m + inn * 0.26f, 2, 28); k.Dome(giallo, m + inn * 0.3f - Vector3.up * 1.4f, 0.7f, 1.9f, 10, 4); k.Dome(M("#D8A888", 0.2f), m + inn * 0.4f + Vector3.up * 0.4f, 0.36f, 0.8f, 8, 4); }
            foreach (var (y, h, r) in new[] { (Top, 1.2f, 0.6f), (41.6f, 0.9f, 0.5f) }) { Inner(k, marble, c, H - r, y, H - r, y + h, N); k.Flat(marble, c + Vector3.up * (y + h), H - r, H, N); Inner(k, ivory, c, H, y - 0.2f, H - r, y, N); } Inner(k, gilt, c, H - 0.64f, Top + 0.25f, H - 0.64f, Top + 0.95f, N); Inner(k, ivory, c, H, Top, H, 42.5f, N);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; var q = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); if (i % 2 == 0) { k.Box(marble, Ro(a, H - 0.05f, 38), new Vector3(0.2f, 5.6f, 2.9f), q, Vector2.one * 0.5f); k.Box(M("#CFE4F2", 0.9f), Ro(a, H - 0.16f, 38), new Vector3(0.1f, 5, 2.3f), q, Vector2.one); foreach (float t in new[] { -0.02f, 0.06f }) k.Box(marble, Ro(a + (t > 0 ? 0 : 0), H - 0.22f, 38 + (t > 0 ? 1 : -1)), new Vector3(0.06f, 0.1f, 2.3f), q, Vector2.one); } else foreach (float d in new[] { -0.07f, 0.07f }) k.Box(porph, Ro(a + d, H - 0.1f, 38), new Vector3(0.3f, 6.6f, 0.6f), q, Vector2.one * 0.5f); }
            for (int r = 0; r < 7; r++) { float a = r * 0.2f, b = (r + 1) * 0.2f, Ry = 11; Inner(k, r % 2 == 0 ? blue : giallo, c, Mathf.Cos(a) * H, 42.5f + Mathf.Sin(a) * Ry, Mathf.Cos(b) * H, 42.5f + Mathf.Sin(b) * Ry, 32); for (int i = 0; i < 16; i++) { float t = i * Mathf.PI / 8; k.Tube(gilt, Ro(t, Mathf.Cos(a) * H - 0.05f, 42.5f + Mathf.Sin(a) * Ry), Ro(t, Mathf.Cos(b) * H - 0.05f, 42.5f + Mathf.Sin(b) * Ry), 0.16f, 5, false); if (r is > 0 and < 5) { float m = (a + b) / 2, u = t + Mathf.PI / 16; k.Dome(r % 2 == 0 ? gilt : blue, Ro(u, Mathf.Cos(m) * H - 0.3f, 42.2f + Mathf.Sin(m) * Ry), 0.4f, 0.8f, 8, 3); } } } { float r1 = Mathf.Cos(1.4f) * H; for (int i = 0; i < 20; i++) { float t0 = i * Mathf.PI / 10, t1 = t0 + Mathf.PI / 10; var o = c + Vector3.up * 53.3f; k.Tri(Shapes.Glow(Shapes.Hex("#FFF0C0")), o, Ro(t0, r1, 53.3f), Ro(t1, r1, 53.3f), Vector2.zero, Vector2.up, Vector2.one); } }
            // The canopy.
            for (int i = 0; i < 3; i++) k.Cyl(i == 2 ? porph : marble, c + Vector3.up * (1.6f + i * 0.16f), 7 - i * 0.5f, 0.16f, 8); SolidPoly(Cx, Cz, 6.9f, 8, 0); const float P0 = 2.08f; foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 })
            {
                var f = c + new Vector3(ex * 3.6f, P0, ez * 3.6f); k.Box(marble, f + Vector3.up * 0.9f, new Vector3(1.7f, 1.8f, 1.7f)); k.Box(gilt, f + Vector3.up * 1.85f, new Vector3(1.9f, 0.14f, 1.9f), 0, 0.5f, true, true); k.Cyl(bronze, f + Vector3.up * 1.9f, 0.48f, 9.2f, 14, false); for (int s = 0; s < 2; s++) for (int j = 0; j < 36; j++) { Vector3 T(float t) => f + new Vector3(Mathf.Cos(t * 15 + s * Mathf.PI) * 0.44f, 1.95f + t * 9, Mathf.Sin(t * 15 + s * Mathf.PI) * 0.44f); k.Tube(j % 9 == 0 ? gilt : bronze, T(j / 36f), T((j + 1) / 36f), 0.27f, 6, false); } k.Cyl(gilt, f + Vector3.up * 11, 0.5f, 0.9f, 14, true, 0.5f, 0.9f); Town.EuroStatue(k, gilt, f + Vector3.up * 13.6f, 2.2f, ez < 0 ? 180 : 0, ex + 2);
                k.Tube(bronze, f + Vector3.up * 13.6f, c + Vector3.up * 20, 0.3f, 7, false, 0.2f);
            }
            k.Box(bronze, c + Vector3.up * 14.8f, new Vector3(9, 1.7f, 9), 0, 0.5f, true, true); foreach (float y in new[] { 14, 15.7f }) k.Box(gilt, c + Vector3.up * y, new Vector3(9.4f, 0.24f, 9.4f), 0, 0.5f, true, true); for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); for (int i = 0; i < 8; i++) { var o = c + q * new Vector3(-3.9f + i * 1.11f, 13.2f, 4.5f); k.Box(i % 2 == 0 ? bronze : porph, o + Vector3.up * 0.3f, new Vector3(1, 1.1f, 0.1f), q, Vector2.one); k.Dome(gilt, o - Vector3.up * 0.45f, 0.13f, 0.3f, 6, 3); } } k.Dome(gilt, c + Vector3.up * 19.8f, 0.8f, 1.5f, 12, 5); k.Tube(gilt, c + Vector3.up * 21, c + Vector3.up * 23, 0.1f, 6); k.Tube(gilt, c + new Vector3(-0.6f, 22.3f, 0), c + new Vector3(0.6f, 22.3f, 0), 0.1f, 6);
            k.Box(marble, c + Vector3.up * (P0 + 0.6f), new Vector3(3.4f, 1.2f, 1.5f)); k.Box(white, c + Vector3.up * (P0 + 1.24f), new Vector3(3.7f, 0.08f, 1.7f)); for (int i = 0; i < 6; i++) { var o = c + new Vector3(-1.5f + i * 0.6f, P0 + 1.28f, 0.3f); k.Cyl(gilt, o, 0.07f, 0.5f, 7); k.Cyl(white, o + Vector3.up * 0.5f, 0.04f, 0.4f, 6); k.Dome(glow, o + Vector3.up * 0.9f, 0.035f, 0.12f, 5, 2); }
            // The sun of gold over the last altar, and four old men of bronze holding up the chair.
            var w = new Site(L, N0(0, 1.6f, 478), 0); w.Box(k, ivory, -W, W, 0, 33, -0.06f, 0.3f); w.Box(k, porph, -7, 7, 0, 13, -0.3f, 0); k.Tube(Shapes.Glow(Shapes.Hex("#FFD873")), w.W(0, 15, -0.5f), w.W(0, 15, -0.3f), 1.7f, 28); k.Ring(gilt, w.W(0, 15, -0.6f), 1.8f, 0.1f, 28); for (int i = 0; i < 44; i++) { float a = i * Mathf.PI / 22, r = i % 2 == 0 ? 6.2f : 4.4f; k.Tube(gilt, w.W(Mathf.Cos(a) * 1.8f, 15 + Mathf.Sin(a) * 1.8f, -0.4f), w.W(Mathf.Cos(a) * r, 15 + Mathf.Sin(a) * r, -0.35f), 0.2f, 5, true, 0.02f); } for (int i = 0; i < 18; i++) { float a = i * 2.4f, r = 2.6f + i % 4 * 0.6f; k.Dome(i % 3 == 0 ? gilt : giallo, w.W(Mathf.Cos(a) * r, 14.6f + Mathf.Sin(a) * r, -0.6f), 0.5f, 0.7f, 8, 3); }
            w.Box(k, marble, -4, 4, 0, 1.3f, -3.6f, -0.3f); w.Solid(-4.2f, 4.2f, -3.8f, 0); w.Box(k, gilt, -1.2f, 1.2f, 5.4f, 5.8f, -2.6f, -0.8f); w.Box(k, gilt, -1.2f, 1.2f, 5.8f, 9, -1, -0.7f); foreach (int e in new[] { -1, 1 }) { w.Box(k, gilt, e * 1.2f - 0.15f, e * 1.2f + 0.15f, 4.4f, 7, -2.6f, -0.8f); Town.EuroStatue(k, bronze, w.W(e * 2.9f, 1.3f, -2.4f), 4.2f, 180 + e * 25, e + 1); Town.EuroStatue(k, bronze, w.W(e * 1.6f, 1.3f, -1.4f), 3.9f, 180 - e * 20, e + 2); k.Tube(gilt, w.W(e * 2.4f, 4.6f, -2.2f), w.W(e * 1.1f, 5.4f, -1.7f), 0.1f, 6); }
            // The short arms: a marble giant at the end of each, and the famous mother behind her glass.
            foreach (int e in new[] { -1, 1 }) { var s = new Site(L, N0(e * 20, 1.6f, Cz), e * 90); Opening(k, s, 0, 0.1f, 9, 17, true, marble, giallo, 0.4f); s.Box(k, marble, -2.2f, 2.2f, 0, 2.2f, -3.2f, -0.5f); s.Solid(-2.4f, 2.4f, -3.4f, 0); if (e < 0) { Town.EuroStatue(k, marble, s.W(0, 2.2f, -1.7f), 3.4f, s.Yaw + 180, 2); k.Tube(marble, s.W(-1.2f, 3.4f, -2.3f), s.W(1.1f, 3.2f, -2.3f), 0.3f, 8, true, 0.2f); k.Face(glass, s.W(-2.2f, 2.2f, -3.1f), s.W(-2.2f, 2.4f, -3.1f), s.W(2.2f, 2.4f, -3.1f), s.W(2.2f, 2.2f, -3.1f), Vector2.one); } else Town.EuroStatue(k, marble, s.W(0, 2.2f, -1.8f), 7, s.Yaw + 180, 4); foreach (int d in new[] { -1, 1 }) { var l = s.W(d * 3.6f, 0, -3.4f); k.Cyl(gilt, l, 0.3f, 0.12f, 10); k.Cyl(gilt, l, 0.05f, 2.2f, 6); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; var o = l + new Vector3(Mathf.Cos(a) * 0.35f, 2.2f, Mathf.Sin(a) * 0.35f); k.Cyl(white, o, 0.035f, 0.3f, 5); k.Dome(glow, o + Vector3.up * 0.3f, 0.03f, 0.1f, 5, 2); } } }
            Someone(Cx - 9, Fl, 448, 40); Someone(Cx - 16, Fl, 451.5f, 300); Someone(Cx - 15.4f, Fl, 456, 262); Someone(Cx + 9.4f, Fl, 449, 320); Someone(Cx + 10, Fl, 463, 230);
        }
    }
}
