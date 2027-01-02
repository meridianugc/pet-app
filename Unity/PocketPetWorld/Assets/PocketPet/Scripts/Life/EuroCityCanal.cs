using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities of canals share (Amsterdam, Bruges and whoever comes next): the water between its brick walls, the
    /// bridges over it, houseboats, glass-roofed boats, parked bicycles and the rows of trees along the edge.
    public abstract partial class EuroCity
    {
        readonly List<Rect> canals = new List<Rect>(); readonly List<Rect> spans = new List<Rect>();

        /// A canal: goes in Plan(). They may touch (a side canal, a corner), never overlap, and lie on the 8 m squares.
        protected void Canal(float x0, float z0, float x1, float z1) { if (canals.Count > 0 && canalOf != L) { canals.Clear(); spans.Clear(); } canalOf = L; canals.Add(Rect.MinMaxRect(x0, z0, x1, z1)); Wet(x0, z0, x1, z1); }
        Abroad.Land canalOf;
        protected List<Rect> Crossings() => spans;

        /// The water, the walls down to it and the low rail on the edge, once every Span() is there. What of its edge is left open is where the sea or a river meets it.
        protected void CanalWalls(float level, Material wall, Material cope, params Rect[] open)
        {
            foreach (var r in canals)
            {
                Sea(r, level); foreach (int side in new[] { 0, 1, 2, 3 })
                {
                    bool alongX = side < 2; float at = side == 0 ? r.yMin : side == 1 ? r.yMax : side == 2 ? r.xMin : r.xMax, from = alongX ? r.xMin : r.yMin, to = alongX ? r.xMax : r.yMax; int into = side == 0 || side == 2 ? 1 : -1;
                    float Bank(float t) { float o = at - into * 0.6f; return Mathf.Max(0, alongX ? Height(t, o) : Height(o, t)); } bool Banked(float s, float e) { for (float t = s; t <= e + 0.05f; t += 4) if (Bank(Mathf.Min(t, e)) > 0.05f) return true; return false; }
                    // Where another canal carries on there's no wall; where a bridge lands there's no rail.
                    var gaps = new List<(float a, float b)>(); void Meet(Rect q) { bool touch = alongX ? q.yMin <= at + 0.05f && q.yMax >= at - 0.05f : q.xMin <= at + 0.05f && q.xMax >= at - 0.05f; float a = Mathf.Max(from, alongX ? q.xMin : q.yMin), b = Mathf.Min(to, alongX ? q.xMax : q.yMax); if (touch && b > a + 0.05f) gaps.Add((a, b)); }
                    foreach (var q in canals) if (q != r) Meet(q); foreach (var q in open) Meet(q); gaps.Sort((p, q) => p.a.CompareTo(q.a)); var walls = Cut(from, to, gaps.ToArray());
                    foreach (var (a, b) in walls) for (float s = a; s < b - 0.05f; s += 40)
                    {
                        float e = Mathf.Min(b, s + 40); Vector3 W(float t, float y) => alongX ? P(t, y, at) : P(at, y, t); var k = alongX ? K((s + e) / 2, at - into) : K(at - into, (s + e) / 2);
                        if (side == 0 || side == 3) k.Face(wall, W(e, level - 0.6f), W(e, 0), W(s, 0), W(s, level - 0.6f), Vector2.one * 0.5f); else k.Face(wall, W(s, level - 0.6f), W(s, 0), W(e, 0), W(e, level - 0.6f), Vector2.one * 0.5f);
                        // Where the bank climbs, the wall climbs with it.
                        if (Banked(s, e)) for (float t = s; t < e - 0.05f; t += 4) { float n = Mathf.Min(e, t + 4), h0 = Bank(t), h1 = Bank(n); if (h0 < 0.05f && h1 < 0.05f) continue; if (side == 0 || side == 3) k.Face(wall, W(n, 0), W(n, h1), W(t, h0), W(t, 0), Vector2.one * 0.5f); else k.Face(wall, W(t, 0), W(t, h0), W(n, h1), W(n, 0), Vector2.one * 0.5f); }
                    }
                    foreach (var q in spans) Meet(q); gaps.Sort((p, q) => p.a.CompareTo(q.a));
                    foreach (var (a, b) in Cut(from, to, gaps.ToArray())) for (float s = a; s < b - 0.05f; s += 40)
                    {
                        float e = Mathf.Min(b, s + 40), c = at - into * 0.25f; var k = alongX ? K((s + e) / 2, c) : K(c, (s + e) / 2); Vector3 W(float t, float y) => alongX ? P(t, y, c) : P(c, y, t);
                        if (Banked(s, e)) { if (alongX) Solid(s, c - 0.3f, e, c + 0.3f); else Solid(c - 0.3f, s, c + 0.3f, e); for (float t = s; t < e - 0.05f; t += 4) { float n = Mathf.Min(e, t + 4), h0 = Bank(t), h1 = Bank(n); k.Tube(cope, W(t, h0), W(n, h1), 0.3f, 7); foreach (float y in new[] { 0.55f, 0.95f }) k.Tube(iron, W(t, h0 + y), W(n, h1 + y), 0.04f, 5, false); k.Cyl(iron, W(t, h0), 0.045f, 1, 5, false); k.Cyl(iron, W((t + n) / 2, (h0 + h1) / 2), 0.045f, 1, 5, false); } continue; }
                        if (alongX) { B(k, cope, s, e, -0.1f, 0.16f, c - 0.3f, c + 0.3f, false); Solid(s, c - 0.3f, e, c + 0.3f); } else { B(k, cope, c - 0.3f, c + 0.3f, -0.1f, 0.16f, s, e, false); Solid(c - 0.3f, s, c + 0.3f, e); }
                        k.Tube(iron, W(s, 0.62f), W(e, 0.62f), 0.04f, 5, false); for (float t = s + 0.4f; t < e; t += 2.4f) k.Cyl(iron, W(t, 0.1f), 0.035f, 0.52f, 5, false);
                    }
                }
            }
        }

        /// A bridge over a canal. alongX: you cross it going east or west. kind 0 brick arches with an iron rail, 1 the same with lights on its arches, 2 a white wooden drawbridge.
        protected Rect Span(string name, float x0, float z0, float x1, float z1, bool alongX, float level, int kind, Material wall)
        {
            var r = Rect.MinMaxRect(x0, z0, x1, z1); spans.Add(r); var w = L.R(x0, z0, x1, z1); L.Dry.Add(w); L.Roads.Add(w); L.Map.Add((w, Shapes.Hex("#F3E9D6"), 3)); float cx = r.center.x, cz = r.center.y, len = alongX ? r.width : r.height, wide = alongX ? r.height : r.width; var k = K(cx, cz); var cope = EuroTex.Stone("#CFC8BA"); float low = level - 1; int n = kind == 2 ? 1 : len > 20 ? 3 : 1;
            // t runs along the bridge from its west or south end, u across it.
            Vector3 A(float t, float y, float u) => alongX ? P(x0 + t, y, cz + u) : P(cx - u, y, z0 + t);
            void Bx(Material m, float t0, float t1, float y0, float y1, float u0, float u1) { var a = A(t0, y0, u0); var b = A(t1, y1, u1); k.Box(m, (a + b) / 2, new Vector3(Mathf.Abs(a.x - b.x), y1 - y0, Mathf.Abs(a.z - b.z)), Quaternion.identity, Vector2.one * 0.5f, true, true); }
            void Fence(float u) { if (alongX) Solid(x0 - 0.4f, cz + u - 0.12f, x1 + 0.4f, cz + u + 0.12f); else Solid(cx - u - 0.12f, z0 - 0.4f, cx - u + 0.12f, z1 + 0.4f); }
            if (kind < 2)
            {
                k.Ground(cobble, alongX ? L.R(x0 - 0.5f, z0, x1 + 0.5f, z1) : L.R(x0, z0 - 0.5f, x1, z1 + 0.5f), 0.02f, 0.5f); Bx(wall, 0, len, -0.55f, -0.02f, -wide / 2, wide / 2);
                // Its two faces: a is the left end as you look at it.
                foreach (int e in new[] { -1, 1 }) { float u = e * wide / 2; Town.EuroArches(k, wall, e < 0 ? A(0, low, u) : A(len, low, u), e < 0 ? A(len, low, u) : A(0, low, u), -low - 0.02f, n, 0.82f, Mathf.Max(0.7f, -low - 0.5f - len / n * 0.36f), 1, wide / 2, null, cope); Bx(cope, -0.4f, len + 0.4f, -0.08f, 0.2f, u - 0.2f, u + 0.2f); foreach (float y in new[] { 0.55f, 1.02f }) k.Tube(iron, A(-0.3f, y, u), A(len + 0.3f, y, u), 0.035f, 5, false); for (float t = -0.3f; t <= len + 0.4f; t += 1.3f) k.Cyl(iron, A(t, 0.15f, u), 0.035f, 0.9f, 5, false); foreach (float t in new[] { 0f, len }) k.Block(cope, A(t, 0, u), new Vector3(0.6f, 1.25f, 0.6f)); Fence(u); }
                for (int i = 1; i < n; i++) foreach (int e in new[] { -1, 1 }) k.Cyl(cope, A(i * len / n, low, e * wide / 2), len / n * 0.11f, -low - 1, 8, true, 0.5f, len / n * 0.08f);
                if (kind == 1) foreach (int e in new[] { -1, 1 }) for (int i = 0; i < n; i++) for (int j = 0; j <= 12; j++) { float a = j * Mathf.PI / 12, half = len / n * 0.41f; k.Box(glow, A((i + 0.5f) * len / n + Mathf.Cos(a) * half, Mathf.Min(-0.3f, level + 0.15f + Mathf.Sin(a) * (-level - 0.45f)), e * (wide / 2 + 0.12f)), Vector3.one * 0.13f, 0, 1, true, true); }
                Town.EuroLamp(L, A(1, 0, -wide / 2 + 0.6f), 2, 0); Town.EuroLamp(L, A(len - 1, 0, wide / 2 - 0.6f), 2, 0);
            }
            else
            {
                // The white one: timber piles, a deck of planks, and the two gates with the beams that lift it.
                var w0 = M("#F4F2EC", 0.2f); var plank = PocketPet.Look.Wood("#8E7A5E"); Bx(plank, -0.5f, len + 0.5f, -0.3f, 0.04f, -wide / 2, wide / 2); for (float t = 2; t < len - 1; t += (len - 4) / 3) foreach (int e in new[] { -1, 0, 1 }) k.Cyl(w0, A(t, low, e * wide * 0.4f), 0.22f, -low - 0.3f, 8, false);
                foreach (int e in new[] { -1, 1 }) { float u = e * (wide / 2 - 0.15f); foreach (float y in new[] { 0.5f, 1.05f }) Bx(w0, -0.3f, len + 0.3f, y - 0.05f, y + 0.05f, u - 0.05f, u + 0.05f); for (float t = -0.2f; t < len + 0.4f; t += 1.6f) Bx(w0, t - 0.06f, t + 0.06f, 0, 1.12f, u - 0.06f, u + 0.06f); Fence(u); for (float t = 0.4f; t < len; t += 0.8f) k.Box(glow, A(t, 1.16f, u), Vector3.one * 0.09f, 0, 1, true, true); }
                foreach (int g in new[] { -1, 1 })
                {
                    float t = len / 2 + g * len * 0.27f, far = len / 2 + g * 0.6f, back = t + g * len * 0.2f; foreach (int e in new[] { -1, 1 }) { float u = e * (wide / 2 - 0.35f); Bx(w0, t - 0.2f, t + 0.2f, 0, 6.6f, u - 0.2f, u + 0.2f); k.Tube(w0, A(far, 7.1f, u), A(back, 6.5f, u), 0.17f, 4); k.Tube(iron, A(far, 7.1f, u), A(far, 1.1f, u), 0.03f, 4, false); if (alongX) Solid(x0 + t - 0.25f, cz + u - 0.25f, x0 + t + 0.25f, cz + u + 0.25f); else Solid(cx - u - 0.25f, z0 + t - 0.25f, cx - u + 0.25f, z0 + t + 0.25f); for (int i = 0; i < 5; i++) k.Box(glow, Vector3.Lerp(A(far, 7.35f, u), A(back, 6.75f, u), i / 4f), Vector3.one * 0.12f, 0, 1, true, true); }
                    Bx(w0, t - 0.2f, t + 0.2f, 6.2f, 6.7f, -wide / 2 + 0.15f, wide / 2 - 0.15f); Bx(w0, back - 0.45f, back + 0.45f, 6, 6.9f, -wide / 2 + 0.2f, wide / 2 - 0.2f); foreach (int e in new[] { -1, 1 }) k.Tube(w0, A(t, 5, e * (wide / 2 - 0.35f)), A(t, 6.3f, e * (wide / 2 - 1.6f)), 0.1f, 4);
                }
            }
            if (name != null) Road(name, Town.WayStreet, Mathf.Min(wide - 2.6f, 8), wide > 12, alongX ? new[] { x0 - 7, cz, x1 + 7, cz } : new[] { cx, z0 - 7, cx, z1 + 7 }); return r;
        }

        /// Somebody's home on the water: a long hull with a cabin on it, plants and chairs on the roof. yaw 0 lies north and south.
        protected void Houseboat(float x, float level, float z, float yaw, string hull, string cabin, int seed, System.Action plain = null) { if (AutoYards) homeboats.Add((x, level, z, yaw, hull, cabin, seed, plain)); else if (plain != null) plain(); else HouseboatOut(x, level, z, yaw, hull, cabin, seed); }
        protected void HouseboatOut(float x, float level, float z, float yaw, string hull, string cabin, int seed) => Town.EuroThing(L, P(x, level, z), 12, 5, (k, at) => HouseboatDraw(k, at, yaw, hull, cabin, seed));
        void HouseboatDraw(Kit k, Vector3 at, float yaw, string hull, string cabin, int seed)
        {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => at + q * new Vector3(a, b, c); void Bx(Material m, float a, float b, float c, float sx, float sy, float sz) => k.Box(m, A(a, b, c), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true); var h = M(hull, 0.35f); var w = seed % 3 == 0 ? PocketPet.Look.Wood(cabin) : M(cabin, 0.25f); var deck = PocketPet.Look.Wood("#9A7E5A");
                if (seed % 2 == 0) { Town.EuroHull(k, at - Vector3.up * 0.2f, q, h, deck, 20, 4.8f, 1.3f, 0.7f, 0.2f, 0.45f); Bx(M("#E9E4D8"), 0, 1.02f, 0, 4.86f, 0.12f, 13); } else { Bx(M("#8E8B84", 0.1f), 0, 0.35f, 0, 5, 1.3f, 17); Bx(deck, 0, 1.03f, 0, 5.1f, 0.08f, 17.2f); }
                Bx(w, 0, 2.1f, -0.6f, 3.9f, 2.1f, 12); Bx(seed % 4 == 1 ? lawn : dark, 0, 3.2f, -0.6f, 4.3f, 0.14f, 12.5f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float c = -5.3f + i * 2.35f; Bx(white, e * 1.96f, 2.2f, c, 0.08f, 1.24f, 1.6f); Bx(Paned, e * 1.99f, 2.2f, c, 0.08f, 1.04f, 1.4f); if ((i + seed) % 3 == 0) { Bx(wood, e * 2.12f, 1.5f, c, 0.24f, 0.2f, 1.4f); for (int f = 0; f < 5; f++) k.Dome(M(new[] { "#E05A7A", "#F2C230", "#F4F0E6" }[(f + seed) % 3], 0.1f), A(e * 2.14f, 1.6f, c - 0.5f + f * 0.25f), 0.12f, 0.17f, 6, 2); } }
                Bx(M(seed % 2 == 0 ? "#8E2F2A" : "#1F4E3C", 0.3f), 0, 1.95f, 5.42f, 0.95f, 1.8f, 0.08f); for (int i = 0; i < 4; i++) { k.Cyl(M(i % 2 == 0 ? "#B8643E" : "#3F6E8C", 0.2f), A(-1.4f + i * 0.9f, 1.06f, 6.6f), 0.2f, 0.36f, 8, true, 0.5f, 0.26f); k.Dome(M("#4F8A3E", 0.1f), A(-1.4f + i * 0.9f, 1.4f, 6.6f), 0.32f, 0.5f, 7, 3); } k.Cyl(iron, A(1.2f, 3.26f, -4.6f), 0.11f, 0.8f, 7); k.Cyl(iron, A(1.2f, 4.05f, -4.6f), 0.2f, 0.08f, 7);
                if (seed % 3 == 1) for (int i = 0; i < 2; i++) { Bx(M("#E8E2D4"), -0.5f + i, 3.55f, 2, 0.6f, 0.08f, 1.5f); Bx(M(i == 0 ? "#E0702A" : "#2F6CA8"), -0.5f + i, 3.75f, 1.3f, 0.6f, 0.5f, 0.08f); } else for (int i = 0; i < 3; i++) Bx(M("#22324E", 0.8f), 0, 3.42f, -3 + i * 1.8f, 2.6f, 0.06f, 1.5f);
        }

        /// The long low boat with a glass roof that shows visitors round.
        protected void GlassBoat(float x, float level, float z, float yaw, string hull)
        {
            if (AutoYards) { tours.Add((x, level, z, yaw, hull)); return; } GlassBoatOut(x, level, z, yaw, hull);
        }
        void GlassBoatOut(float x, float level, float z, float yaw, string hull)
        {
            Town.EuroThing(L, P(x, level, z), 12, 4, (k, at) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => at + q * new Vector3(a, b, c); void Bx(Material m, float a, float b, float c, float sx, float sy, float sz) => k.Box(m, A(a, b, c), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true); Town.EuroHull(k, at - Vector3.up * 0.3f, q, M(hull, 0.5f), PocketPet.Look.Wood("#A8814F"), 20, 4.2f, 1.3f, 0.3f, 0.1f, 0.4f);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float c = -6.6f + i * 1.7f; k.Tube(white, A(e * 1.75f, 0.9f, c), A(e * 1.4f, 2.1f, c), 0.05f, 4, false); Bx(M(i % 2 == 0 ? "#A8322E" : "#2F5D8A"), e * 0.95f, 1.15f, c, 0.8f, 0.35f, 0.5f); } Bx(M("#BFD8E2", 0.95f), 0, 2.16f, -0.6f, 2.9f, 0.08f, 13.4f); foreach (int e in new[] { -1, 1 }) Bx(Paned, e * 1.6f, 1.55f, -0.6f, 0.06f, 1, 13.2f); Bx(white, 0, 1.6f, 6.6f, 2.4f, 1.3f, 0.12f);
            });
        }

        /// Upright bicycles against the rail, black mostly, some with a crate in front. The row runs along yaw (0 = north).
        protected void Bicycles(float x, float z, float yaw, int many, int seed)
        {
            L.Standing?.Add(G(x, z));
            Town.EuroThing(L, P(x, z), 4, 1.2f, null, (k, at) =>
            {
                for (int i = 0; i < many; i++)
                {
                    var q = Quaternion.Euler(0, yaw + 78 + (i * 7 + seed) % 5 * 5, 0); var o = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, (i - many / 2f) * 0.62f); Vector3 A(float f, float y) => o + q * new Vector3(0, y, f); int c = (i * 5 + seed) % 7; var m = M(c == 0 ? "#B8322E" : c == 1 ? "#2F6CA8" : c == 2 ? "#E8E4DA" : "#1C1D20", 0.5f);
                    foreach (float f in new[] { -0.53f, 0.53f }) for (int j = 0; j < 10; j++) { float a = j * Mathf.PI / 5, b = a + Mathf.PI / 5; k.Tube(dark, A(f + Mathf.Cos(a) * 0.34f, 0.35f + Mathf.Sin(a) * 0.34f), A(f + Mathf.Cos(b) * 0.34f, 0.35f + Mathf.Sin(b) * 0.34f), 0.022f, 3, false); }
                    k.Tube(m, A(-0.53f, 0.35f), A(-0.05f, 0.32f), 0.02f, 4, false); k.Tube(m, A(-0.05f, 0.32f), A(-0.2f, 0.9f), 0.022f, 4, false); k.Tube(m, A(-0.05f, 0.32f), A(0.38f, 0.8f), 0.024f, 4, false); k.Tube(m, A(-0.53f, 0.35f), A(-0.18f, 0.8f), 0.016f, 4, false); k.Tube(m, A(0.53f, 0.35f), A(0.34f, 1.05f), 0.022f, 4, false); k.Box(dark, A(-0.2f, 0.95f), new Vector3(0.18f, 0.07f, 0.26f), q, Vector2.one, true, true); k.Box(dark, A(0.3f, 1.06f), new Vector3(0.56f, 0.035f, 0.05f), q, Vector2.one, true, true); if (c == 3 || c == 2) k.Box(PocketPet.Look.Wood("#A8814F"), A(0.6f, 0.86f), new Vector3(0.4f, 0.26f, 0.32f), q, Vector2.one, true, true);
                }
            });
        }

        /// Everything along the edge of a canal: trees, lamps, bicycles, benches; every step meters, clear of the bridges. side: which way the houses are.
        protected void CanalEdge(float x0, float z0, float x1, float z1, float step, int seed, Town.EuroPlant tree)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = alongX ? x1 - x0 : z1 - z0; int n = Mathf.FloorToInt(len / step);
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) * step; void Put(float s, System.Action<float, float> what) { float x = alongX ? x0 + s : x0, z = alongX ? z0 : z0 + s; foreach (var q in spans) if (new Rect(q.xMin - 3, q.yMin - 3, q.width + 6, q.height + 6).Contains(new Vector2(x, z))) return; foreach (var q in up) if (alongX && Mathf.Abs(x - q.at) < q.wide / 2 + 0.6f) return; foreach (var q in across) if (!alongX && Mathf.Abs(z - q.at) < q.wide / 2 + 0.6f) return; what(x, z); }
                Put(t, (x, z) => { Town.EuroTree(L, P(x, z), tree, 8.6f + (i * 5 + seed) % 4 * 0.6f); Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f); });
                if ((i + seed) % 4 != 1) Put(t + step * 0.3f, (x, z) => Bicycles(x, z, alongX ? 90 : 0, 3 + (i * 3 + seed) % 4, i + seed)); else Put(t + step * 0.3f, (x, z) => Town.EuroBenchAt(L, P(x, z), alongX ? 0 : 90, false)); Put(t + step * 0.55f, (x, z) => { if ((i + seed) % 2 == 0) Town.EuroLamp(L, P(x, z), 2, 0); });
            }
        }
    }
}
