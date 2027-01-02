using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the cities of the southeast share: big pale houses with a hall you can walk into, churches with a cross of the eastern kind,
    /// half domes, stairs up a hillside, and blocks of poured concrete with somebody's washing on every floor.
    public abstract partial class EastCity : LusoCity
    {
        protected Material lime, limeD, brickR, brickP, copperG, concrete, concreteD, plaster, ochre, bronze, mosaic, redV, parquet;
        /// The word over a door in the blocks.
        protected virtual string Stairs => "ULAZ";
        protected Site SiteOn(float x, float y, float z, float yaw) => new Site(L, P(x, y, z), yaw);

        // ---------- What the big buildings share ----------

        /// A big old house you can walk into: walls, windows all round, a lobby floor, a chandelier, a roof with a balustrade and a ladder at the back.
        protected Rooftops.Deck Palace(Site s, float W, float D, float H, Material wall, Material trim, Material inner, Material floor, int floors, float door, float high, bool rail = true, bool open = true)
        {
            Vector3 O(float u, float v) => s.W(u, 0, v) - P(0, 0, 0); var a = O(0, 1); var b = O(0, D * 0.5f); var c = O(0, D - 1); var k = K(a.x, a.z); var ki = K(b.x, b.z); var kb = K(c.x, c.z); float Y = s.W(0, 0, 0).y - P(0, 0).y; Shell(k, ki, s, W, D, H, door, high, wall, inner, floor, false, inner); float gap = door + 1.1f; Rows(k, s, -W, -gap, H, wall, trim, floors, 4.4f); Rows(k, s, gap, W, H, wall, trim, floors, 4.4f); Over(k, s, gap, H, high, trim, floors);
            foreach (int e in new[] { -1, 1 }) { s.Box(k, trim, e * (door + 0.35f) - 0.35f, e * (door + 0.35f) + 0.35f, 0, high, -0.3f, 0); s.Solid(e * (door + 0.35f) - 0.35f, e * (door + 0.35f) + 0.35f, -0.3f, 0); } s.Box(k, trim, -door - 1, door + 1, high, high + 0.6f, -0.5f, 0); Rows(e2(k), s.In(-W, 0, D, 90), 0, D, H, wall, trim, floors, 4.4f); Rows(e2(ki), s.In(W, 0, 0, -90), 0, D, H, wall, trim, floors, 4.4f); Rows(kb, s.In(0, 0, D, 180), -W, W, H, wall, trim, floors, 4.4f); Kit e2(Kit q) => ki;
            s.Box(ki, roof, -W, W, H - 0.05f, H + 0.05f, 0, D); if (rail) foreach (var (p, q, m) in new[] { (s.W(-W, H, 0.3f), s.W(W, H, 0.3f), k), (s.W(W - 0.3f, H, 0), s.W(W - 0.3f, H, D), ki), (s.W(-W + 0.3f, H, 0), s.W(-W + 0.3f, H, D), ki), (s.W(-W, H, D - 0.3f), s.W(W, H, D - 0.3f), kb) }) Town.EuroBalusters(m, trim, p, q, 0.95f);
            for (int i = 0; i < 2; i++) { var o = s.W(0, H - 3, D * (0.3f + i * 0.4f)); ki.Tube(gilt, o, o + Vector3.up * 2.4f, 0.03f, 5); ki.Cyl(gilt, o, 1.1f, 0.08f, 14); for (int j = 0; j < 10; j++) { float t = j * Mathf.PI / 5; ki.Dome(warm, o + new Vector3(Mathf.Cos(t), 0.1f, Mathf.Sin(t)), 0.08f, 0.18f, 6, 3); } } foreach (int e in new[] { -1, 1 }) for (float v = 5; v < D - 4; v += 7) { var o = s.W(e * (W - 0.9f), 2.6f, v); ki.Dome(warm, o, 0.13f, 0.26f, 6, 4); ki.Tube(gilt, o - Vector3.up * 0.3f, o, 0.03f, 4); }
            if (!open) return null; var r = Bounds(s, -W, W, 0, D); var deck = High(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y, Y + H, 0.9f); var l = O(W * 0.72f, D + 0.02f); Ladder(l.x, l.z, s.Yaw, H, deck, 1.8f, Y); built.Add(Rect.MinMaxRect(r.xMin - Origin.x, r.yMin - Origin.y, r.xMax - Origin.x, r.yMax - Origin.y)); return deck;
        }
        /// The middle of such a front, over its door: tall windows in line with the rest, each behind a little iron rail, and the same ledges right across.
        void Over(Kit k, Site s, float gap, float H, float high, Material trim, int floors)
        {
            float f = (H - 2.4f) / floors; int first = 0; while (first < floors && 1.5f + first * f < high + 1.3f) first++; Town.EuroLedge(k, trim, s.W(-gap, H - 1.2f, 0), s.W(gap, H - 1.2f, 0), 0.8f, 0.7f);
            if (first >= floors) { if (H > high + 5) Opening(k, s, 0, high + 1.4f, 2.4f, Mathf.Min(3.4f, H - high - 3), true, trim, Paned, 0.3f); return; }
            // Between the door and the first of them: a carved field with a wreath and two sheaves, where a name or a sign may hang.
            float lo = high + 1.1f, top = 1.5f + first * f - 0.9f; if (top - lo > 1.8f)
            {
                float w = gap - 0.5f, mid = (lo + top) / 2, r = Mathf.Min((top - lo) * 0.3f, w * 0.34f); foreach (var (p, q, c, d) in new[] { (-w, w, lo, lo + 0.18f), (-w, w, top - 0.18f, top), (-w, -w + 0.18f, lo, top), (w - 0.18f, w, lo, top) }) s.Box(k, trim, p, q, c, d, -0.16f, 0);
                for (int i = 0; i < 16; i++) { float t = i * Mathf.PI / 8; var at = s.W(Mathf.Cos(t) * r, mid + Mathf.Sin(t) * r, -0.06f); k.Dome(gilt, at, 0.13f * r + 0.04f, 0.16f * r + 0.04f, 6, 3); } k.Tube(trim, s.W(0, mid, 0), s.W(0, mid, -0.14f), r * 0.62f, 16); k.Dome(gilt, s.W(0, mid - r * 0.3f, -0.14f), r * 0.24f, r * 0.55f, 8, 4);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) k.Tube(trim, s.W(e * (r * 1.15f), mid - r * 0.7f, -0.05f), s.W(e * (r * 1.15f + (w - r * 1.4f) * (0.25f + i * 0.16f)), mid + r * (0.9f - i * 0.3f), -0.1f), 0.05f, 4);
            }
            int many = gap > 3.6f ? 3 : 1; float wide = many == 3 ? Mathf.Min(gap * 0.42f, f * 0.5f) : Mathf.Min(gap * 0.95f, f * 0.62f), step = gap * 0.62f;
            for (int j = first; j < floors; j++)
            {
                float y = 1.5f + j * f; if (y - 0.4f > high + 0.8f) s.Box(k, trim, -gap, gap, y - 0.52f, y - 0.28f, -0.32f, 0);
                for (int i = 0; i < many; i++)
                {
                    float u = (i - (many - 1) / 2f) * step, r = wide / 2 + 0.3f; Opening(k, s, u, y, wide, f * 0.72f, false, trim, dark, 0.24f); if (y > 34) continue;
                    s.Box(k, trim, u - r - 0.1f, u + r + 0.1f, y - 0.16f, y, -0.62f, 0); s.Box(k, iron, u - r, u + r, y + 0.86f, y + 0.92f, -0.58f, -0.52f); foreach (int e in new[] { -1, 1 }) s.Box(k, iron, u + e * r - 0.03f, u + e * r + 0.03f, y + 0.86f, y + 0.92f, -0.55f, -0.1f);
                    int bars = Mathf.Max(5, Mathf.RoundToInt(r * 2 / 0.2f)); for (int b = 0; b <= bars; b++) { float x = Mathf.Lerp(u - r, u + r, b / (float)bars); k.Tube(iron, s.W(x, y, -0.55f), s.W(x, y + 0.88f, -0.55f), 0.014f, 3); }
                }
            }
        }
        protected void Pillar(Kit k, Site s, float u, float v, float r, float h, Material m) { Town.EuroColumn(k, m, s.W(u, 0, v), r, h, true, 12); var c = s.W(u, 0, v) - P(0, 0, 0); SolidPoly(c.x, c.z, r + 0.1f, 8, 0); }
        protected void BlockAt(Rooftops.Deck d, Site s, float u, float v, float w) { var c = s.W(u, 0, v); Rooftops.Block(d, c.x, c.z, w, w); }
        /// A cross of the eastern kind, on a ball.
        protected void Cross(Kit k, Vector3 at, float h, float yaw) { var q = Quaternion.Euler(0, yaw, 0); k.Dome(gilt, at, h * 0.12f, h * 0.2f, 10, 5); k.Tube(gilt, at, at + Vector3.up * h, h * 0.035f, 6); k.Tube(gilt, at + q * new Vector3(-h * 0.28f, h * 0.66f, 0), at + q * new Vector3(h * 0.28f, h * 0.66f, 0), h * 0.035f, 6); }
        /// The front of a church: a deep doorway with a saint in gold over it, a round window, tall windows either side.
        protected void Portal(Kit k, Site s, float W, float H, Material trim, Material frame)
        {
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) { float u = e * (2.3f + i * 0.7f); k.Cyl(frame, s.W(u, 0, -0.5f + i * 0.2f), 0.2f, 5.4f, 10); } s.Box(k, trim, e * 2.6f - 0.9f, e * 2.6f + 0.9f, 5.4f, 6, -0.9f, 0); s.Solid(e * 2.6f - 0.7f, e * 2.6f + 0.7f, -0.7f, 0); Opening(k, s, e * (W * 0.5f + 1.6f), H * 0.34f, 1.5f, H * 0.42f, true, trim, glass, 0.3f); s.Box(k, trim, e * (W - 0.5f) - 0.5f, e * (W - 0.5f) + 0.5f, 0, H, -0.3f, 0); s.Solid(e * (W - 0.5f) - 0.5f, e * (W - 0.5f) + 0.5f, -0.3f, 0); }
            ArchCut(k, s, 0, 6, 2.6f, 9.2f, -0.8f, 0, trim); s.Box(k, mosaic, -2.5f, 2.5f, 6, 8.4f, -0.08f, 0); k.Dome(M("#D8B48E"), s.W(0, 7.2f, -0.08f), 0.3f, 0.45f, 9, 4); k.Tube(gilt, s.W(0, 7.5f, 0), s.W(0, 7.5f, -0.12f), 0.6f, 18); Rose(k, s, 0, H - 3.4f, 1.9f, trim, glass); s.Box(k, trim, -W, W, H - 0.8f, H, -0.4f, 0);
        }
        /// Half a dome, open side at the wall.
        protected void HalfDome(Kit k, Material m, Site s, float u, float y, float r, float h)
        {
            const int N = 14, M2 = 5; Vector3 V(int i, int j) { float a = Mathf.PI * i / N, b = Mathf.PI / 2 * j / M2; return s.W(u + Mathf.Cos(a) * Mathf.Cos(b) * r, y + Mathf.Sin(b) * h, -Mathf.Sin(a) * Mathf.Cos(b) * r); } for (int i = 0; i < N; i++) for (int j = 0; j < M2; j++) k.Face(m, V(i + 1, j), V(i + 1, j + 1), V(i, j + 1), V(i, j), Vector2.one * 0.3f);
        }
        protected List<Vector2> HalfRound(Site s, float u, float r) { var l = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float a = Mathf.PI * i / 14; var p = s.W(u + Mathf.Cos(a) * r, 0, -Mathf.Sin(a) * r) - P(0, 0, 0); l.Add(new Vector2(p.x, p.z)); } return l; }

        /// A tower of poured concrete: a band of windows and a row of balconies on every floor, a door in the middle, a roof with a hut on it.
        protected Rooftops.Deck Blok(float x0, float z0, float x1, float z1, int floors, int seed, bool ladder = true)
        {
            const float F = 3; float H = floors * F + 1.2f; bool alongX = x1 - x0 >= z1 - z0; float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; var k = K(cx, cz); B(k, concrete, x0, x1, 0, H, z0, z1); Solid(x0, z0, x1, z1); built.Add(Rect.MinMaxRect(x0, z0, x1, z1)); string[] paint = { "#C8763A", "#4E7A8E", "#A8483A", "#8E9A5A", "#C8A85A" }; var tint = M(paint[seed % 5], 0.15f); foreach (int e in new[] { 0, 1 })
            {
                float len = alongX ? x1 - x0 : z1 - z0; var s = alongX ? At(cx, e == 0 ? z0 : z1, e * 180) : At(e == 0 ? x0 : x1, cz, e == 0 ? 90 : -90); int bays = Mathf.Max(2, Mathf.RoundToInt(len / 6)); float bay = len / bays; for (int f = 1; f < floors; f++) { float y = f * F + 0.5f; s.Box(k, Paned, -len / 2 + 0.5f, len / 2 - 0.5f, y + 0.9f, y + 2.3f, -0.03f, 0.05f); for (int i = 0; i < bays; i++) if ((i + seed) % 2 == 0) { float u = -len / 2 + (i + 0.5f) * bay; s.Box(k, (f + i + seed) % 7 == 0 ? white : concreteD, u - bay * 0.4f, u + bay * 0.4f, y - 0.15f, y, -1.2f, 0); s.Box(k, (i * 3 + seed) % 4 == 0 ? tint : concrete, u - bay * 0.4f, u + bay * 0.4f, y, y + 1, -1.2f, -1.1f); if ((f * 5 + i + seed) % 6 == 0) s.Box(k, M(paint[(f + i) % 5]), u - 0.7f, u + 0.5f, y + 1.02f, y + 1.7f, -1.16f, -1.12f); } }
                for (int i = 0; i <= bays; i++) { float u = -len / 2 + i * bay; s.Box(k, concreteD, u - 0.14f, u + 0.14f, 0, H, -0.22f, 0); } s.Box(k, glass, -len / 2 + 1, len / 2 - 1, 0.6f, 2.7f, -0.05f, 0.05f); s.Box(k, dark, -1.2f, 1.2f, 0, 2.5f, -0.08f, 0); s.Box(k, tint, -2.2f, 2.2f, 2.7f, 3, -1.6f, 0); On(s, 0, 2.85f, -1.62f, Stairs + " " + (seed % 40 + 1), "#F4F1E8", 1.8f, 0.24f);
            }
            var deck = High(x0, z0, x1, z1, H, 0.8f); foreach (var (a, b, c, d) in new[] { (x0, z0, x1, z0 + 0.3f), (x0, z1 - 0.3f, x1, z1), (x0, z0, x0 + 0.3f, z1), (x1 - 0.3f, z0, x1, z1) }) B(k, concreteD, a, c, H, H + 0.8f, b, d); B(k, concreteD, cx - 2, cx + 2, H, H + 2.6f, cz - 2, cz + 2); Rooftops.Block(deck, P(cx, cz).x, P(cx, cz).z, 4, 4); for (int i = 0; i < 4; i++) { float u = (i - 1.5f) * 5; float ax = alongX ? cx + u * 1.6f : cx, az = alongX ? cz : cz + u * 1.6f; if (i is 1 or 2) continue; k.Tube(iron, P(ax, H, az), P(ax, H + 3, az), 0.03f, 4); for (int j = 0; j < 4; j++) k.Tube(iron, P(ax - 0.6f + j * 0.05f, H + 2 + j * 0.25f, az), P(ax + 0.6f - j * 0.05f, H + 2 + j * 0.25f, az), 0.015f, 3); }
            if (ladder) { if (alongX) Ladder(x1 + 0.02f, cz, 90, H, deck, 1.6f); else Ladder(cx, z1 + 0.02f, 0, H, deck, 1.6f); } return deck;
        }

        /// A flight of stone steps between two heights that you walk on as a deck, with a low wall at both sides, and turns.
        protected void Flight(string name, float half, Material tread, float deep, bool walls, params float[] xyz)
        {
            var way = new List<Vector3>(); for (int i = 0; i + 2 < xyz.Length; i += 3) way.Add(new Vector3(xyz[i], xyz[i + 1], xyz[i + 2])); var dk = new Abroad.Deck { Name = name, Half = half - 0.12f, Fill = true }; foreach (var p in way) dk.P.Add(P(p.x, p.y, p.z)); L.Decks.Add(dk.Close()); var u0 = P(0, 0, 0);
            for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector3 a = way[i], b = way[i + 1], f = b - a; float up = f.y; f.y = 0; float len = f.magnitude; f /= len; var o = new Vector3(f.z, 0, -f.x); bool first = i == 0, last = i + 2 == way.Count; float from = first ? 0 : half, to = last ? len : len - half; int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(up) / 0.2f)); if (n == 1) n = Mathf.Max(1, Mathf.RoundToInt(len / 4)); float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
                for (int j = 0; j < n; j++) { float t = (j + 0.5f) / n; var c = a + f * (len * t); float top = a.y + up * (up < 0 ? t - 0.5f / n : t + 0.5f / n) - (up < 0 ? 0.08f : 0.12f); if (Mathf.Abs(up) < 0.01f) top = a.y; float low = Mathf.Min(top - deep, Height(c.x, c.z) - 0.4f); if (top - low > deep * 3) low = top - deep * 3; K(c.x, c.z).Box(tread, P(c.x, (top + low) / 2, c.z), new Vector3(half * 2 - 0.02f, top - low, len / n + 0.02f), yaw, 0.4f, true, true); }
                if (walls) { int m = Mathf.Max(1, Mathf.CeilToInt((to - from) / 2.4f)); for (int j = 0; j < m; j++) foreach (int e in new[] { -1, 1 }) { var mid = a + f * Mathf.Lerp(from, to, (j + 0.5f) / m) + o * e * half; if (Height(mid.x, mid.z) > a.y + up * Mathf.Lerp(from, to, (j + 0.5f) / m) / len + 0.6f) continue; /* under the grass */ Low1(a + f * Mathf.Lerp(from, to, j / (float)m) + o * e * half, a + f * Mathf.Lerp(from, to, (j + 1f) / m) + o * e * half, a.y + up * Mathf.Lerp(from, to, j / (float)m) / len, a.y + up * Mathf.Lerp(from, to, (j + 1f) / m) / len, 0.14f, 0.95f, deep, limeD); } }
                if (last) continue; { var next = way[i + 2] - b; next.y = 0; next.Normalize(); var k = K(b.x, b.z); B(k, tread, b.x - half, b.x + half, b.y - deep, b.y, b.z - half, b.z + half, true); if (walls) foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { if (Vector3.Dot(d, next) > 0.7f || Vector3.Dot(d, -f) > 0.7f) continue; var q = new Vector3(d.z, 0, -d.x) * half; Low1(b + d * half - q, b + d * half + q, b.y, b.y, 0.14f, 0.95f, deep, limeD); } }
            }
        }
        /// A low wall from p to q whose foot goes from height yp to yq, solid only for someone at that height.
        protected void Low1(Vector3 p, Vector3 q, float yp, float yq, float w, float high, float deep, Material m)
        {
            var f = q - p; f.y = 0; f.Normalize(); var g = new Vector3(f.z, 0, -f.x) * w; var k = K((p.x + q.x) / 2, (p.z + q.z) / 2); Vector3 A(Vector3 at, float h, int side) => P(at.x + g.x * side, h, at.z + g.z * side); float d = 0.3f + deep * 0.5f;
            k.Face(m, A(p, yp + high, -1), A(q, yq + high, -1), A(q, yq + high, 1), A(p, yp + high, 1), Vector2.one * 0.5f); k.Face(m, A(p, yp - d, 1), A(p, yp + high, 1), A(q, yq + high, 1), A(q, yq - d, 1), Vector2.one * 0.5f); k.Face(m, A(q, yq - d, -1), A(q, yq + high, -1), A(p, yp + high, -1), A(p, yp - d, -1), Vector2.one * 0.5f);
            Vector3 l0 = A(p, yp - d, -1), r0 = A(p, yp - d, 1), l1 = A(q, yq - d, -1), r1 = A(q, yq - d, 1); float hh = d + high; k.Face(m, l0, l0 + Vector3.up * hh, r0 + Vector3.up * hh, r0, Vector2.one * 0.5f); k.Face(m, r1, r1 + Vector3.up * hh, l1 + Vector3.up * hh, l1, Vector2.one * 0.5f);
            L.Solid(L.R(Mathf.Min(p.x, q.x) - w, Mathf.Min(p.z, q.z) - w, Mathf.Max(p.x, q.x) + w, Mathf.Max(p.z, q.z) + w), Mathf.Min(yp, yq) - 1.4f, Mathf.Max(yp, yq) + 1);
        }
    }
}
