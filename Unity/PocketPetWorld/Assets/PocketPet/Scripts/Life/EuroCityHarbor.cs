using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What cities by the sea share: a harbor wall, moats, tall ships, windmills, fairground rides and copper spires.
    public abstract partial class EuroCity
    {
        /// Open water over a rectangle (local), in squares no larger than the ground is switched on and off by.
        protected void Sea(Rect r, float level)
        {
            for (float x = r.xMin; x < r.xMax - 0.1f; x += 100) for (float z = r.yMin; z < r.yMax - 0.1f; z += 100) { float xe = Mathf.Min(r.xMax, x + 100), ze = Mathf.Min(r.yMax, z + 100); K((x + xe) / 2, (z + ze) / 2).Ground(water, L.R(x, z, xe, ze), level, 0.06f); }
        }

        /// A quay wall that runs north from (x, z0) to z1 with the water west (side -1) or east (1) of it, an iron rail on top, mooring posts and
        /// ladders. The gaps are where a canal or a pier meets it.
        protected void Quay(float x, float z0, float z1, int side, float level, bool rail, params (float a, float b)[] gaps)
        {
            var wall = EuroTex.Stone("#8E8A82", 1.2f); var cope = EuroTex.Stone("#C4BDB0"); var cuts = new List<(float a, float b)>(gaps) { (z1, z1) }; cuts.Sort((p, q) => p.a.CompareTo(q.a)); float from = z0;
            foreach (var (a, b) in cuts)
            {
                for (float z = from; z < a - 0.1f; z += 40)
                {
                    float e = Mathf.Min(a, z + 40), f = x - side * 0.2f; var k = K(x - side, (z + e) / 2); if (side > 0) k.Face(wall, P(x, level - 1, z), P(x, 0, z), P(x, 0, e), P(x, level - 1, e), Vector2.one * 0.5f); else k.Face(wall, P(x, level - 1, e), P(x, 0, e), P(x, 0, z), P(x, level - 1, z), Vector2.one * 0.5f);
                    B(k, cope, x - 0.5f, x + 0.5f, -0.1f, 0.12f, z, e, false); if (rail) { foreach (float y in new[] { 0.55f, 1.02f }) k.Tube(iron, P(f, y, z), P(f, y, e), 0.03f, 5, false); for (float q = z + 1; q < e; q += 2) k.Tube(iron, P(f, 0.1f, q), P(f, 1.02f, q), 0.03f, 5, false); }
                    else
                    {
                        // A working quay: stout posts with two chains between them.
                        int n = Mathf.Max(1, Mathf.RoundToInt((e - z) / 4)); float w = (e - z) / n; for (int i = 0; i < n; i++) { float q = z + i * w; k.Cyl(iron, P(f, 0.1f, q), 0.1f, 0.98f, 8, true, 0.3f, 0.08f); foreach (float y in new[] { 0.52f, 0.96f }) for (int j = 0; j < 4; j++) k.Tube(iron, P(f, y - Mathf.Sin(j * Mathf.PI / 4) * 0.09f, q + j * w / 4), P(f, y - Mathf.Sin((j + 1) * Mathf.PI / 4) * 0.09f, q + (j + 1) * w / 4), 0.025f, 4, false); }
                    }
                    for (float q = z + 6; q < e - 2; q += 14) { k.Cyl(iron, P(x - side * 1.5f, 0, q), 0.2f, 0.5f, 10); k.Cyl(iron, P(x - side * 1.5f, 0.5f, q), 0.31f, 0.14f, 10); Solid(x - side * 1.5f - 0.25f, q - 0.25f, x - side * 1.5f + 0.25f, q + 0.25f); }
                    foreach (float q in new[] { 0f, 0.5f }) k.Tube(iron, P(x + side * 0.08f, level - 0.4f, z + 3 + q), P(x + side * 0.08f, 0.3f, z + 3 + q), 0.03f, 5); for (float y = level; y < 0; y += 0.35f) k.Tube(iron, P(x + side * 0.08f, y, z + 3), P(x + side * 0.08f, y, z + 3.5f), 0.02f, 4);
                }
                if (a - from > 0.5f) Solid(x - 0.35f, from, x + 0.35f, a); from = b;
            }
        }

        /// A sunken pool or moat: walls all round r, an island of the same height in the middle of it if there is one, water between.
        protected void Moat(Rect r, Rect island, float level, string hex, params (float a, float b)[] south)
        {
            var wall = EuroTex.Stone(hex, 1.1f); var cope = EuroTex.Stone("#C9C2B4"); bool ring = island.width > 0;
            void Side(float ax, float az, float bx, float bz) { var k = K((ax + bx) / 2, (az + bz) / 2); k.Face(wall, P(ax, level - 0.5f, az), P(ax, 0, az), P(bx, 0, bz), P(bx, level - 0.5f, bz), Vector2.one * 0.5f); }
            Side(r.xMin, r.yMin, r.xMin, r.yMax); Side(r.xMin, r.yMax, r.xMax, r.yMax); Side(r.xMax, r.yMax, r.xMax, r.yMin); Side(r.xMax, r.yMin, r.xMin, r.yMin);
            if (ring) { Side(island.xMin, island.yMax, island.xMin, island.yMin); Side(island.xMin, island.yMin, island.xMax, island.yMin); Side(island.xMax, island.yMin, island.xMax, island.yMax); Side(island.xMax, island.yMax, island.xMin, island.yMax); }
            foreach (var w in ring ? Without(r, new List<Rect> { island }) : new List<Rect> { r }) Sea(w, level);
            void Curb(Rect q, int o)
            {
                float y = 0.34f; foreach (var (a, b) in Cut(q.xMin, q.xMax, south)) { var k = K((a + b) / 2, q.yMin); float z = q.yMin - o * 0.3f; B(k, cope, a, b, -0.1f, y, z - 0.3f, z + 0.3f); Solid(a, z - 0.3f, b, z + 0.3f); }
                { float z = q.yMax + o * 0.3f; B(K(q.center.x, z), cope, q.xMin, q.xMax, -0.1f, y, z - 0.3f, z + 0.3f); Solid(q.xMin, z - 0.3f, q.xMax, z + 0.3f); } foreach (int e in new[] { -1, 1 }) { float x = (e < 0 ? q.xMin : q.xMax) + e * o * 0.3f; B(K(x, q.center.y), cope, x - 0.3f, x + 0.3f, -0.1f, y, q.yMin - (o > 0 ? 0.6f : 0), q.yMax + (o > 0 ? 0.6f : 0)); Solid(x - 0.3f, q.yMin, x + 0.3f, q.yMax); }
            }
            Curb(r, 1); if (ring) Curb(island, -1);
        }
        protected static List<(float a, float b)> Cut(float a, float b, (float a, float b)[] gaps) { var l = new List<(float, float)>(); float from = a; foreach (var g in gaps) { if (g.a > from) l.Add((from, g.a)); from = Mathf.Max(from, g.b); } if (b > from) l.Add((from, b)); return l; }

        /// A tall ship at rest with her sails furled: hull, gun stripe, deckhouses, masts, yards and rigging.
        protected void TallShip(float x, float level, float z, float yaw, string hull, string stripe, float len = 46, int masts = 3)
        {
            Town.EuroThing(L, P(x, level, z), len * 0.6f, len, (k, at) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); float s = len / 46; Vector3 A(float a, float b, float c) => at + q * (new Vector3(a, b, c) * s); var h = M(hull, 0.4f); var band = M(stripe, 0.4f); var deck = PocketPet.Look.Wood("#B08A5E"); var spar = PocketPet.Look.Wood("#A87A48"); var rope = M("#3A342C", 0.1f); var sail = M("#EDE6D4", 0.05f);
                Town.EuroHull(k, at - Vector3.up * 0.8f * s, q, M("#6E2E24"), deck, len * 0.97f, 7.6f * s, 1.4f * s, 0.1f, 0.1f); Town.EuroHull(k, at + Vector3.up * 0.4f * s, q, h, deck, len, 8 * s, 2.8f * s, 1.4f * s, 0.8f * s);
                foreach (int e in new[] { -1, 1 }) { k.Tube(band, A(e * 4.02f, 2.1f, -16), A(e * 4.02f, 2.1f, 11), 0.22f * s, 5); for (int i = 0; i < 9; i++) k.Tube(dark, A(e * 3.98f, 2.1f, -14 + i * 2.9f), A(e * 4.26f, 2.1f, -14 + i * 2.9f), 0.26f * s, 8); for (int i = 0; i < 16; i++) k.Tube(h, A(e * 3.6f, 3.1f, -18 + i * 2.2f), A(e * 3.6f, 4.1f, -18 + i * 2.2f), 0.04f, 4, false); k.Tube(spar, A(e * 3.6f, 4.15f, -18), A(e * 3.6f, 4.15f, 15), 0.07f, 5); }
                foreach (var (c, w, l) in new[] { (-15f, 4.4f, 6f), (-3f, 3f, 4.6f), (8f, 3f, 4f) }) { k.Box(M("#F1ECE0", 0.3f), A(0, 4, c), new Vector3(w, 2, l) * s, q, Vector2.one * 0.5f); k.Box(spar, A(0, 5.1f, c), new Vector3(w + 0.4f, 0.16f, l + 0.4f) * s, q, Vector2.one * 0.5f, true, true); for (int i = -1; i <= 1; i++) foreach (int e in new[] { -1, 1 }) k.Box(dark, A(e * w / 2, 4.2f, c + i * l * 0.3f), new Vector3(0.08f, 0.8f, 0.8f) * s, q, Vector2.one); }
                k.Tube(spar, A(0, 4.4f, 20), A(0, 7.6f, 33), 0.3f * s, 8, true, 0.1f);
                for (int m = 0; m < masts; m++)
                {
                    float c = masts == 1 ? 1 : Mathf.Lerp(-13, 13, m / (masts - 1f)), high = 30 + (m == masts / 2 ? 5 : 0); k.Tube(spar, A(0, 3, c), A(0, 3 + high * 0.55f, c), 0.34f * s, 8, false, 0.25f * s); k.Tube(spar, A(0, 3 + high * 0.5f, c + 0.3f), A(0, 3 + high, c + 0.3f), 0.2f * s, 7, true, 0.06f); k.Cyl(spar, A(0, 3 + high * 0.5f, c), 1.1f * s, 0.12f, 10);
                    for (int y = 0; y < 4; y++) { float yy = 3 + high * (0.34f + y * 0.17f), w = 8.6f - y * 1.7f; foreach (int e in new[] { -1, 1 }) { k.Tube(spar, A(0, yy, c + 0.4f), A(e * w, yy, c + 0.4f), 0.15f * s, 6, true, 0.05f); k.Tube(rope, A(e * w, yy, c + 0.4f), A(0, Mathf.Min(3 + high, yy + 4), c), 0.018f, 3, false); for (int i = 0; i < 3; i++) k.Tube(sail, A(e * i * w * 0.3f, yy + 0.22f, c + 0.42f), A(e * (i + 1) * w * 0.3f, yy + 0.22f, c + 0.42f), (i % 2 == 0 ? 0.24f : 0.17f) * s, 7, false, (i % 2 == 0 ? 0.17f : 0.24f) * s); } }
                    foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) k.Tube(rope, A(e * 3.8f, 3.8f, c - 2 + i), A(e * 0.3f, 3 + high * 0.5f, c), 0.022f, 3, false); for (int i = 1; i < 9; i++) k.Tube(rope, Vector3.Lerp(A(e * 3.8f, 3.8f, c - 2), A(e * 0.3f, 3 + high * 0.5f, c), i / 10f), Vector3.Lerp(A(e * 3.8f, 3.8f, c + 1), A(e * 0.3f, 3 + high * 0.5f, c), i / 10f), 0.013f, 3, false); }
                    k.Tube(rope, A(0, 3 + high, c), m == masts - 1 ? A(0, 7.6f, 33) : A(0, 3 + high * 0.5f, c + 13), 0.02f, 3, false);
                }
            });
        }

        /// A white ferry or cruise ship at rest, heading yaw.
        protected void Ship(Vector3 at, float yaw, string hull, string band, float len)
        {
            if (AutoYards) { liners.Add((at - L.W(0, 0, 0), yaw, hull, band, len)); return; } ShipOut(at, yaw, hull, band, len);
        }
        protected void ShipOut(Vector3 at, float yaw, string hull, string band, float len)
        {
            Town.EuroThing(L, at, len * 0.4f, len, (k, p) =>
            {
                float s = len / 62; var q = Quaternion.Euler(0, yaw, 0); var h = M(hull, 0.5f); var b = M(band, 0.5f); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z) * s; void Bx(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, A(x, y, z), new Vector3(sx, sy, sz) * s, q, Vector2.one * 0.5f, true, true);
                Town.EuroHull(k, p, q, h, M("#8E9AA0"), len, 13 * s, 5.4f * s, 1.6f * s, 0.2f, 0.62f); Bx(b, 0, 4.4f, -4, 13.1f, 0.6f, 44); Bx(h, 0, 7, -4, 11.4f, 3.4f, 40); Bx(h, 0, 10.2f, -4, 10, 3, 32); Bx(h, 0, 13, 6, 9, 2.6f, 9); Bx(dark, 0, 13.3f, 10.55f, 8.4f, 1.3f, 0.1f);
                foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 16; i++) { Bx(dark, e * 5.72f, 7.2f, -22 + i * 2.4f, 0.06f, 1.2f, 1.6f); if (i < 13) Bx(dark, e * 5.02f, 10.4f, -18 + i * 2.4f, 0.06f, 1.1f, 1.6f); } for (int i = 0; i < 3; i++) Bx(M("#E8762C"), e * 5.3f, 9.4f, -16 + i * 7, 1.4f, 1.2f, 4.6f); }
                Bx(b, 0, 15.2f, -10, 4, 5.4f, 5); Bx(dark, 0, 18, -10, 3.4f, 0.4f, 4.4f); k.Tube(steel, A(0, 14, 0), A(0, 21, 0), 0.12f * s, 6);
            });
        }

        /// A floor over the water or the sand that you walk on at its own height: a pier, or the deck of a bathhouse.
        protected void Pier(string name, Vector3 a, Vector3 b, float half) { var d = new Abroad.Deck { Name = name, Half = half }; d.P.Add(a); d.P.Add(b); L.Decks.Add(d.Close()); }

        /// Trees scattered in a ring round (x, z), clear of roads.
        protected void Grove(float x, float z, float from, float to, int n, int seed, params Town.EuroPlant[] kinds)
        {
            var r = new System.Random(seed); for (int i = 0; i < n; i++) { float a = (float)r.NextDouble() * Mathf.PI * 2, d = Mathf.Lerp(from, to, Mathf.Sqrt((float)r.NextDouble())), tx = x + Mathf.Cos(a) * d, tz = z + Mathf.Sin(a) * d; var g = Ground; if (tx < g.xMin + 6 || tx > g.xMax - 6 || tz < g.yMin + 6 || tz > g.yMax - 6 || City.Contains(new Vector2(tx, tz)) || IsWet(Rect.MinMaxRect(tx - 3, tz - 3, tx + 3, tz + 3)) || NearWay(tx, tz, 7)) continue; Trees(kinds[i % kinds.Length], 9, tx, tz); }
        }
        protected bool NearWay(float x, float z, float pad)
        {
            var w = P(x, z); foreach (var way in L.Ways) for (int i = 0; i + 1 < way.P.Count; i++) { Vector2 a = way.P[i], d = way.P[i + 1] - a, q = new Vector2(w.x, w.z) - a; float t = Mathf.Clamp01(Vector2.Dot(q, d) / Mathf.Max(1e-4f, d.sqrMagnitude)); if ((q - d * t).magnitude < pad + way.Width / 2) return true; }
            return false;
        }

        /// A wooden sloop or fishing smack with one or two masts, for the canals.
        protected void Smack(float x, float level, float z, float yaw, string hull, string trim)
        {
            if (AutoYards) { smacks.Add((x, level, z, yaw, hull, trim)); return; } SmackOut(x, level, z, yaw, hull, trim);
        }
        void SmackOut(float x, float level, float z, float yaw, string hull, string trim)
        {
            Town.EuroThing(L, P(x, level, z), 11, 16, (k, at) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => at + q * new Vector3(a, b, c); var deck = PocketPet.Look.Wood("#B08A5E"); var spar = PocketPet.Look.Wood("#B98A50"); var rope = M("#3A342C", 0.1f); Town.EuroHull(k, at - Vector3.up * 0.3f, q, M(hull, 0.45f), deck, 15, 4.2f, 1.7f, 0.9f, 0.4f); foreach (int e in new[] { -1, 1 }) k.Tube(M(trim, 0.4f), A(e * 2.1f, 1.35f, -5), A(e * 2.1f, 1.35f, 3), 0.09f, 6);
                k.Box(M(trim, 0.3f), A(0, 2, -3), new Vector3(2, 1.4f, 3.2f), q, Vector2.one * 0.5f, true, true); k.Box(spar, A(0, 2.75f, -3), new Vector3(2.3f, 0.12f, 3.5f), q, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) k.Tube(dark, A(e * 0.98f, 2.15f, -3.8f + i * 1.6f), A(e * 1.03f, 2.15f, -3.8f + i * 1.6f), 0.26f, 10);
                k.Tube(spar, A(0, 1.3f, 1), A(0, 14.5f, 0.7f), 0.15f, 7, true, 0.06f); k.Tube(spar, A(0, 3.3f, 0.8f), A(0, 3.7f, -6), 0.09f, 6); k.Tube(M("#A8462F", 0.05f), A(0, 3.62f, 0.4f), A(0, 3.95f, -5.6f), 0.24f, 7); k.Tube(spar, A(0, 1.8f, 6), A(0, 2.7f, 10), 0.09f, 6); k.Tube(rope, A(0, 14.3f, 0.7f), A(0, 2.7f, 10), 0.018f, 3, false); k.Tube(rope, A(0, 14.3f, 0.7f), A(0, 1.9f, -7), 0.018f, 3, false); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) k.Tube(rope, A(0, 12, 0.8f), A(e * 2, 1.5f, 0.2f + i * 1.4f), 0.018f, 3, false);
            });
        }

        /// A Dutch windmill: brick or shingle body, a gallery, a cap and four laced sails that look down yaw.
        protected void Windmill(float x, float z, float yaw, string body, string cap, float high = 15)
        {
            float y = Height(x, z); var k = K(x, z); var at = P(x, y, z); var q = Quaternion.Euler(0, yaw, 0); var w = EuroTex.Brick(body); var c = M(cap, 0.3f); var timber = PocketPet.Look.Wood("#F0E8D6"); k.Cyl(w, at - Vector3.up * 0.5f, 5.2f, high + 0.5f, 8, false, 0.5f, 3.4f); float g = high * 0.42f, gr = Mathf.Lerp(5.2f, 3.4f, 0.42f) + 1.5f; k.Cyl(wood, at + Vector3.up * g, gr, 0.2f, 16); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; Vector3 C(float r, float t, float yy) => at + new Vector3(Mathf.Cos(t) * r, yy, Mathf.Sin(t) * r); k.Tube(timber, C(gr - 0.1f, a, g + 0.2f), C(gr - 0.1f, a, g + 1.2f), 0.05f, 5); k.Tube(timber, C(gr - 0.1f, a, g + 1.2f), C(gr - 0.1f, b, g + 1.2f), 0.05f, 5, false); if (i % 2 == 0) k.Tube(wood, C(gr - 0.3f, a, g), C(gr - 1.6f, a, g - 1.6f), 0.09f, 5); }
            k.Cyl(c, at + Vector3.up * high, 3.7f, 0.5f, 12); k.Dome(c, at + Vector3.up * (high + 0.5f), 3.5f, 3, 12, 4); var hub = at + Vector3.up * (high + 1.4f) + q * Vector3.back * 4.6f; k.Tube(wood, at + Vector3.up * (high + 1.4f), hub, 0.35f, 8);
            for (int s = 0; s < 4; s++) { var t = q * Quaternion.Euler(0, 0, 22 + s * 90); Vector3 S(float a, float b) => hub + t * new Vector3(a, b, 0); k.Tube(wood, S(0, 0), S(0, 11.4f), 0.16f, 6, true, 0.09f); foreach (float e in new[] { 0.9f, 1.8f }) k.Tube(timber, S(e, 2), S(e, 11.2f), 0.04f, 4, false); for (int i = 0; i <= 11; i++) k.Tube(timber, S(-0.3f, 2 + i * 0.83f), S(1.85f, 2 + i * 0.83f), 0.035f, 4, false); }
            for (int i = 0; i < 3; i++) for (int f = 0; f < 4; f++) { float a = f * Mathf.PI / 2 + yaw * -Mathf.Deg2Rad - Mathf.PI / 2, yy = 2 + i * 4.4f, r = Mathf.Lerp(5.2f, 3.4f, yy / high) * 0.93f; k.Box(i == 0 && f == 0 ? wood : white, at + new Vector3(Mathf.Cos(a) * r, yy, Mathf.Sin(a) * r), new Vector3(0.5f, i == 0 && f == 0 ? 3 : 1.5f, 1.2f), -a * Mathf.Rad2Deg); if (i > 0 || f > 0) k.Box(dark, at + new Vector3(Mathf.Cos(a) * r, yy, Mathf.Sin(a) * r), new Vector3(0.56f, 1.2f, 0.9f), -a * Mathf.Rad2Deg); }
            Solid(x - 4.8f, z - 2.2f, x + 4.8f, z + 2.2f); Solid(x - 2.2f, z - 4.8f, x + 2.2f, z + 4.8f); Solid(x - 3.7f, z - 3.7f, x + 3.7f, z + 3.7f);
        }

        // ---------- A pleasure garden ----------

        /// A big wheel that faces south, r meters to its rim, with bulbs at every joint.
        protected void Wheel(float x, float z, float r, string rim, params string[] cabins)
        {
            var c = P(x, r + 4, z); var k = K(x, z); var m = M(rim, 0.45f); int n = Mathf.RoundToInt(r); Vector3 C(float g, float d, float o) => c + new Vector3(Mathf.Cos(g) * d, Mathf.Sin(g) * d, o);
            for (int s = 0; s < n; s++)
            {
                float a = s * Mathf.PI * 2 / n, b = (s + 1) * Mathf.PI * 2 / n; foreach (int e in new[] { -1, 1 }) { k.Tube(m, C(a, r, e * 1.5f), C(b, r, e * 1.5f), 0.15f, 5, false); k.Tube(m, C(a, r * 0.88f, e * 1.5f), C(b, r * 0.88f, e * 1.5f), 0.09f, 4, false); k.Tube(m, C(a, r * 0.88f, e * 1.5f), C(b, r, e * 1.5f), 0.05f, 4, false); k.Tube(steel, C(a, 1, e * 2), C(a, r, e * 1.5f), 0.06f, 4, false); k.Box(glow, C(a, r, e * 1.75f), Vector3.one * 0.28f); }
                var p = C(a, r, 0) + Vector3.down * 0.4f; var paint = M(cabins[s % cabins.Length], 0.5f); k.Tube(m, C(a, r, -1.5f), C(a, r, 1.5f), 0.11f, 5); k.Cyl(paint, p - Vector3.up * 0.9f, 1.35f, 0.5f, 10, true, 0.5f, 0.2f); k.Cyl(paint, p - Vector3.up * 2.7f, 0.95f, 0.85f, 10, true, 0.5f, 1.15f); for (int i = 0; i < 4; i++) { float g = i * 1.571f; var o = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)); k.Tube(m, p + o * 1.05f - Vector3.up * 1.9f, p + o * 1.1f - Vector3.up * 0.9f, 0.035f, 4, false); }
            }
            k.Tube(m, c - Vector3.forward * 2.7f, c + Vector3.forward * 2.7f, 1.1f, 14); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { k.Tube(steel, P(x + f * r * 0.5f, 0, z + e * 3.4f), c + Vector3.forward * e * 2.5f, 0.45f, 8, false, 0.3f); k.Block(pale, P(x + f * r * 0.5f, 0, z + e * 3.4f), new Vector3(1.8f, 0.7f, 1.8f)); }
            B(k, wood, x - 5, x + 5, 0, 0.5f, z - 2.4f, z + 2.4f); Solid(x - r * 0.5f - 1, z - 4.4f, x + r * 0.5f + 1, z + 4.4f);
            // The white fence that keeps people out from under it.
            foreach (var (a, b) in new[] { (P(x - r * 0.5f - 1, 0, z - 4.4f), P(x + r * 0.5f + 1, 0, z - 4.4f)), (P(x + r * 0.5f + 1, 0, z - 4.4f), P(x + r * 0.5f + 1, 0, z + 4.4f)), (P(x + r * 0.5f + 1, 0, z + 4.4f), P(x - r * 0.5f - 1, 0, z + 4.4f)), (P(x - r * 0.5f - 1, 0, z + 4.4f), P(x - r * 0.5f - 1, 0, z - 4.4f)) })
            {
                int posts = Mathf.CeilToInt((b - a).magnitude / 1.8f); foreach (float y in new[] { 0.35f, 1f }) k.Tube(m, a + Vector3.up * y, b + Vector3.up * y, 0.045f, 6, false); for (int i = 0; i < posts; i++) k.Cyl(m, Vector3.Lerp(a, b, i / (float)posts), 0.06f, 1.12f, 6);
            }
        }

        /// A wooden roller coaster round an oval: twin rails on trestles, with a train on its way down.
        protected void Coaster(float cx, float cz, float rx, float rz, float high, string rail, string train)
        {
            Vector3 T(float t) { float a = t * Mathf.PI * 2; return P(cx + Mathf.Cos(a) * rx, 4 + high * (0.5f + 0.32f * Mathf.Sin(a * 3) + 0.18f * Mathf.Sin(a)), cz + Mathf.Sin(a) * rz); } var m = M(rail, 0.45f); var post = PocketPet.Look.Wood("#E9E0CC"); var car = M(train, 0.55f); int n = Mathf.RoundToInt((rx + rz) * 1.2f); var up = Vector3.up;
            for (int s = 0; s < n; s++)
            {
                Vector3 a = T(s / (float)n), b = T((s + 1f) / n), d = (b - a).normalized, side = Vector3.Cross(up, d).normalized, next = Vector3.Cross(up, (T((s + 2f) / n) - b).normalized).normalized; var k = K((a.x + b.x) / 2 - L.Origin.x, (a.z + b.z) / 2 - L.Origin.y); foreach (int e in new[] { -1, 1 }) { k.Tube(m, a + side * e * 0.6f, b + next * e * 0.6f, 0.08f, 5, false); k.Tube(post, a + side * e * 0.8f - up * 0.25f, b + next * e * 0.8f - up * 0.25f, 0.13f, 4, false); } for (int j = 0; j < 2; j++) { var c = Vector3.Lerp(a, b, j / 2f); k.Tube(post, c - side * 1.1f - up * 0.2f, c + side * 1.1f - up * 0.2f, 0.07f, 4); }
                if (s % 2 == 0) { foreach (int e in new[] { -1, 1 }) { var foot = new Vector3(a.x, 0, a.z) + side * e * 1.7f; k.Tube(post, foot, a + side * e * 0.9f - up * 0.3f, 0.12f, 4, false); if (s % 4 == 0) L.Solid(new Rect(foot.x - 0.2f, foot.z - 0.2f, 0.4f, 0.4f)); } for (float y = 2.8f; y < a.y - 1; y += 3) { float w = Mathf.Lerp(1.7f, 0.9f, y / a.y); k.Tube(post, new Vector3(a.x, y, a.z) - side * w, new Vector3(a.x, Mathf.Min(a.y, y + 2.6f), a.z) + side * w, 0.06f, 4, false); } }
                if (s >= n / 5 && s < n / 5 + 10 && s % 2 == 0) { var t = Quaternion.LookRotation(d); k.Box(car, a + up * 0.55f, new Vector3(1.3f, 0.7f, 2.4f), t, Vector2.one * 0.5f, true, true); foreach (float z in new[] { -0.7f, 0.3f }) k.Box(dark, a + up * 1.05f + d * z, new Vector3(1.1f, 0.8f, 0.2f), t, Vector2.one * 0.5f, true, true); }
            }
        }

        /// A merry-go-round with a striped top.
        protected void Carousel(float x, float z, string a1, string a2)
        {
            var k = K(x, z); var at = P(x, 0, z); var red = M(a1, 0.5f); var cream = M(a2, 0.4f); var up = Vector3.up; k.Cyl(cream, at, 8.4f, 0.3f, 24); k.Cyl(wood, at + up * 0.3f, 8, 0.25f, 24); k.Cyl(gold, at + up * 0.55f, 1.6f, 4.8f, 12, false);
            for (int i = 0; i < 24; i++) { float g = i * Mathf.PI / 12, h = g + Mathf.PI / 12; Vector3 C(float t, float r, float y) => at + new Vector3(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); var m = i % 2 == 0 ? red : cream; k.Face(m, C(h, 8.7f, 5.4f), C(h, 0.6f, 8), C(g, 0.6f, 8), C(g, 8.7f, 5.4f), Vector2.one); k.Face(cream, C(g, 8.7f, 5.38f), C(g, 0.6f, 5.5f), C(h, 0.6f, 5.5f), C(h, 8.7f, 5.38f), Vector2.one); k.Face(i % 2 == 0 ? gold : red, C(h, 8.7f, 4.7f), C(h, 8.7f, 5.4f), C(g, 8.7f, 5.4f), C(g, 8.7f, 4.7f), Vector2.one); k.Box(glow, C(g, 8.75f, 5.4f), Vector3.one * 0.2f); }
            string[] coats = { "#F1ECE0", "#6B4A34", "#D9D6CE", "#2B2723" }; for (int s = 0; s < 14; s++) { float g = s * Mathf.PI / 7; var o = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)); var p = at + o * (s % 2 == 0 ? 6.6f : 4.4f) + up * (1.2f + s % 4 * 0.2f); var t = Quaternion.LookRotation(new Vector3(-o.z, 0, o.x)); var skin = M(coats[s % 4], 0.4f); Vector3 H(float a, float b, float c) => p + t * new Vector3(a, b, c); k.Tube(gold, new Vector3(p.x, 0.5f, p.z), new Vector3(p.x, 5.4f, p.z), 0.05f, 5, false); k.Tube(skin, H(0, 0, -0.5f), H(0, 0.05f, 0.45f), 0.24f, 8); k.Tube(skin, H(0, 0.1f, 0.45f), H(0, 0.75f, 0.8f), 0.19f, 7, true, 0.13f); k.Tube(skin, H(0, 0.75f, 0.72f), H(0, 0.6f, 1.12f), 0.13f, 6, true, 0.08f); foreach (int e in new[] { -1, 1 }) foreach (float c in new[] { -0.4f, 0.4f }) k.Tube(skin, H(e * 0.13f, -0.1f, c), H(e * 0.13f, -0.7f, c + 0.25f), 0.07f, 5, true, 0.05f); k.Box(red, H(0, 0.24f, 0), new Vector3(0.42f, 0.1f, 0.5f), t, Vector2.one, true, true); }
            Solid(x - 8, z - 4, x + 8, z + 4); Solid(x - 4, z - 8, x + 4, z + 8); Solid(x - 6, z - 6, x + 6, z + 6);
        }

        /// A little fairground booth with a striped awning, open to the south (yaw 0).
        protected void Booth(float x, float z, float yaw, string stripe)
        {
            var s = At(x, z, yaw); var k = K(x, z); var m = M(stripe, 0.3f); s.Box(k, wood, -2, 2, 0, 1, -0.2f, 0.4f); s.Box(k, m, -2, 2, 0, 3, 2.6f, 2.8f); foreach (int e in new[] { -1, 1 }) s.Box(k, m, e < 0 ? -2.1f : 1.95f, e < 0 ? -1.95f : 2.1f, 0, 3, -0.2f, 2.8f);
            for (int i = 0; i < 8; i++) { float a = -2.2f + i * 0.55f; k.Face(i % 2 == 0 ? m : white, s.W(a, 2.5f, -1.4f), s.W(a, 3.5f, 1.2f), s.W(a + 0.55f, 3.5f, 1.2f), s.W(a + 0.55f, 2.5f, -1.4f), Vector2.one); k.Face(i % 2 == 0 ? m : white, s.W(a + 0.55f, 3.02f, 2.9f), s.W(a + 0.55f, 3.5f, 1.2f), s.W(a, 3.5f, 1.2f), s.W(a, 3.02f, 2.9f), Vector2.one); k.Box(warm, s.W(a + 0.27f, 2.46f, -1.4f), Vector3.one * 0.12f); } for (int i = 0; i < 6; i++) k.Dome(M(new[] { "#E8B93A", "#C8322E", "#4F8F5A", "#5B7FD0" }[i % 4], 0.3f), s.W(-1.6f + i * 0.64f, 1, 0.1f), 0.2f, 0.34f, 7, 3);
            // Its back and sides: boards, a chalkboard, crates stacked behind.
            for (int i = 0; i < 8; i++) s.Box(k, white, -2 + i * 0.5f + 0.23f, -2 + i * 0.5f + 0.27f, 0.12f, 2.9f, 2.8f, 2.83f); foreach (float y in new[] { 0.12f, 1.5f, 2.84f }) s.Box(k, wood, -2.12f, 2.12f, y - 0.07f, y + 0.07f, 2.8f, 2.87f); foreach (int e in new[] { -1, 1 }) foreach (float y in new[] { 0.12f, 1.5f, 2.84f }) s.Box(k, wood, e < 0 ? -2.16f : 2.1f, e < 0 ? -2.1f : 2.16f, y - 0.07f, y + 0.07f, -0.2f, 2.86f); s.Box(k, dark, 0.35f, 1.55f, 1.1f, 2.5f, 2.84f, 2.9f); for (int i = 0; i < 4; i++) s.Box(k, white, 0.5f, 1.4f - i * 23 % 5 * 0.08f, 2.2f - i * 0.26f, 2.25f - i * 0.26f, 2.9f, 2.91f); foreach (var (u, y) in new[] { (-1.55f, 0f), (-0.95f, 0f), (-1.3f, 0.36f) }) { s.Box(k, wood, u - 0.28f, u + 0.28f, y, y + 0.33f, 2.92f, 3.34f); s.Box(k, green, u - 0.23f, u + 0.23f, y + 0.33f, y + 0.38f, 2.97f, 3.29f); }
            s.Solid(-2.1f, 2.1f, -0.2f, 2.8f);
        }

        /// A copper-green spire over a square tower: a bulb, a lantern and a needle.
        protected void CopperTop(Kit k, Material copper, Vector3 foot, float half, float high)
        {
            k.Cyl(copper, foot, half * 1.42f, half * 1.3f, 8, false, 0.5f, half * 0.75f); k.Cyl(copper, foot + Vector3.up * half * 1.3f, half * 0.8f, 0.3f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(copper, foot + new Vector3(Mathf.Cos(a) * half * 0.6f, half * 1.3f, Mathf.Sin(a) * half * 0.6f), half * 0.09f, half * 0.9f, 6, false); }
            float y = half * 2.2f; k.Cyl(copper, foot + Vector3.up * y, half * 0.82f, 0.3f, 8); k.Dome(copper, foot + Vector3.up * (y + 0.3f), half * 0.7f, half * 0.7f, 8, 4); k.Cyl(copper, foot + Vector3.up * (y + half * 0.9f), half * 0.3f, high - y - half * 0.9f, 8, false, 0.5f, 0.05f); k.Dome(gold, foot + Vector3.up * high, 0.35f, 0.5f, 8, 3);
        }
    }
}
