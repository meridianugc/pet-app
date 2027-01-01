using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The shipyard: puts a ship together out of decks, walls, stairs and rails. Every call draws the part and tells the
    /// ship's Vessel where you can walk, so the two never disagree. A ship comes in three layers: the shell (always there:
    /// hull, walls, decks), what's near (small things on deck) and the rooms (furniture, people, lamps), which go up a
    /// piece per frame as you walk up and come down again when you're gone.
    public partial class Town
    {
        /// A hole in a wall. Kind 0 a doorway, 1 a window, 2 a porthole.
        struct Notch { public float At, W, Y0, Y1; public int Kind; }
        static Notch DoorCut(float at, float w = 1.0f, float h = 2.1f) => new Notch { At = at, W = w, Y0 = 0, Y1 = h };
        static Notch Pan(float at, float w = 1.1f, float y0 = 1.0f, float y1 = 1.95f) => new Notch { At = at, W = w, Y0 = y0, Y1 = y1, Kind = 1 };
        static Notch Port(float at, float y = 1.55f, float r = 0.2f) => new Notch { At = at, W = r * 2, Y0 = y - r, Y1 = y + r, Kind = 2 };

        class ShipYard
        {
            public ShipStop S; public Vessel V; public Transform G; public Kit K = new Kit { Chart = true }, Glass = new Kit();
            /// While the rooms go up what's put down goes with them; before that it's part of the ship.
            public int Layer; public string Id; int things;
            public Material Frame, Tread, Steel, Lit;
            const float T = 0.05f;

            public ShipYard(ShipStop s, Transform g) { S = s; V = s.V; G = g; Id = "ship-" + V.Id + "-"; Frame = Pt("#D9DBD8", 0.5f); Tread = Pt("#6B7076", 0.45f); Steel = Pt("#C4C9CD", 0.8f); Lit = Shapes.Glow(Shapes.Hex("#FFF3DC")); }

            public Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);
            public void Box(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => Slab(K, m, Mathf.Min(x0, x1), Mathf.Max(x0, x1), y0, y1, Mathf.Min(z0, z1), Mathf.Max(z0, z1), under);
            public void Tube(Material m, Vector3 a, Vector3 b, float r, int n = 8) => K.Tube(m, a, b, r, n, n > 5);
            /// Something you can't walk through that's already drawn.
            public void Stop(float x0, float x1, float y0, float y1, float z0, float z1) => (Layer == 0 ? V.Blocks : Layer == 1 ? V.Deckside : V.Loose).Add(new Vessel.Block { R = Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1)), Y0 = y0, Y1 = y1 });
            /// A box that's in your way.
            public void Bulk(Material m, float x0, float x1, float y0, float y1, float z0, float z1) { Box(m, x0, x1, y0, y1, z0, z1); Stop(x0, x1, y0, y1, z0, z1); }

            // ---------- Decks ----------

            /// A deck at height y: `half` says how far out it reaches at z (null: all of r), `holes` are left open for stairs.
            public void Deck(Material top, Material under, Rect r, float y, Func<float, float> half = null, Rect[] holes = null, bool walk = true, float thick = 0.12f, float uv = 0.5f)
            {
                var cuts = new List<float> { r.yMin, r.yMax }; if (half != null) for (float z = Mathf.Ceil(r.yMin); z < r.yMax; z += 1) cuts.Add(z);
                if (holes != null) foreach (var h in holes) { cuts.Add(Mathf.Clamp(h.yMin, r.yMin, r.yMax)); cuts.Add(Mathf.Clamp(h.yMax, r.yMin, r.yMax)); }
                cuts.Sort();
                for (int i = 0; i + 1 < cuts.Count; i++)
                {
                    float a = cuts[i], b = cuts[i + 1], m = (a + b) / 2; if (b - a < 0.002f) continue;
                    float ha = half == null ? 1e6f : half(a), hb = half == null ? 1e6f : half(b);
                    var spans = new List<(float x0, float x1, bool e0, bool e1)> { (r.xMin, r.xMax, true, true) };
                    if (holes != null) foreach (var h in holes)
                        {
                            if (m < h.yMin || m > h.yMax) continue;
                            var left = new List<(float, float, bool, bool)>(); foreach (var s in spans) { if (h.xMax <= s.x0 || h.xMin >= s.x1) { left.Add(s); continue; } if (h.xMin > s.x0) left.Add((s.x0, h.xMin, s.e0, false)); if (h.xMax < s.x1) left.Add((h.xMax, s.x1, false, s.e1)); } spans = left;
                        }
                    foreach (var s in spans)
                    {
                        float a0 = Mathf.Clamp(s.x0, -ha, ha), a1 = Mathf.Clamp(s.x1, -ha, ha), b0 = Mathf.Clamp(s.x0, -hb, hb), b1 = Mathf.Clamp(s.x1, -hb, hb); if (a1 - a0 < 0.001f && b1 - b0 < 0.001f) continue;
                        Vector3 A(float x, float h) => new Vector3(x, h, a); Vector3 B(float x, float h) => new Vector3(x, h, b); Vector2 U(float x, float z) => new Vector2(x, z) * uv;
                        K.Quad(top, A(a0, y), B(b0, y), B(b1, y), A(a1, y), U(a0, a), U(b0, b), U(b1, b), U(a1, a));
                        if (under != null) K.Quad(under, A(a1, y - thick), B(b1, y - thick), B(b0, y - thick), A(a0, y - thick), U(a1, a), U(b1, b), U(b0, b), U(a0, a));
                        if (thick > 0.02f)
                        {
                            var edge = under ?? top; K.Quad(edge, B(b0, y - thick), B(b0, y), A(a0, y), A(a0, y - thick), U(b, 0), U(b, thick), U(a, thick), U(a, 0)); K.Quad(edge, A(a1, y - thick), A(a1, y), B(b1, y), B(b1, y - thick), U(a, 0), U(a, thick), U(b, thick), U(b, 0));
                        }
                    }
                }
                if (thick > 0.02f)
                {
                    var edge = under ?? top; void End(float z, float x0, float x1, bool front) { float h = half == null ? 1e6f : half(z); x0 = Mathf.Max(x0, -h); x1 = Mathf.Min(x1, h); if (x1 - x0 < 0.01f) return; if (front) K.Quad(edge, new Vector3(x0, y - thick, z), new Vector3(x0, y, z), new Vector3(x1, y, z), new Vector3(x1, y - thick, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else K.Quad(edge, new Vector3(x1, y - thick, z), new Vector3(x1, y, z), new Vector3(x0, y, z), new Vector3(x0, y - thick, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    End(r.yMin, r.xMin, r.xMax, true); End(r.yMax, r.xMin, r.xMax, false); if (holes != null) foreach (var h in holes) { End(h.yMin, h.xMin, h.xMax, false); End(h.yMax, h.xMin, h.xMax, true); }
                }
                if (!walk) { V.Roofs.Add(new Vessel.Block { R = r, Y0 = y - thick, Y1 = y }); return; }
                var parts = new List<Rect> { r }; if (holes != null) foreach (var h in holes) parts = Basement.Without(parts, h);
                foreach (var p in parts) V.Floors.Add(new Vessel.Floor { R = p, Y0 = y, Half = half });
            }

            // ---------- Walls ----------

            /// A wall from a to b, along z at x = at (or along x at z = at), standing on y0. `low` faces the smaller side
            /// of `at`, `high` the larger. Heights of its holes count from y0.
            public void Wall(Material low, Material high, bool alongZ, float at, float a, float b, float y0, float y1, params Notch[] gaps)
            {
                void Piece(Material m, float s0, float s1, float u0, float u1, float h0, float h1) { if (u1 - u0 < 0.002f || h1 - h0 < 0.002f) return; if (alongZ) Slab(K, m, s0, s1, h0, h1, u0, u1, h0 > y0 + 0.01f); else Slab(K, m, u0, u1, h0, h1, s0, s1, h0 > y0 + 0.01f); }
                void Both(float u0, float u1, float h0, float h1) { Piece(low, at - T, at, u0, u1, h0, h1); Piece(high, at, at + T, u0, u1, h0, h1); }
                void Bar(Material m, float reach, float u0, float u1, float h0, float h1) { if (alongZ) Box(m, at - T - reach, at + T + reach, h0, h1, u0, u1); else Box(m, u0, u1, h0, h1, at - T - reach, at + T + reach); }
                void Block(float u0, float u1, float h0, float h1) { if (u1 - u0 < 0.01f || h1 - h0 < 0.01f) return; if (alongZ) Stop(at - T, at + T, h0, h1, u0, u1); else Stop(u0, u1, h0, h1, at - T, at + T); }
                var list = new List<Notch>(gaps); list.Sort((p, q) => p.At.CompareTo(q.At)); float u = a, solid = a;
                foreach (var g in list)
                {
                    float g0 = g.At - g.W / 2, g1 = g.At + g.W / 2, h0 = y0 + g.Y0, h1 = y0 + g.Y1; Both(u, g0, y0, y1); if (g.Kind != 0) Both(g0, g1, y0, h0); Both(g0, g1, h1, y1); u = g1;
                    if (g.Kind == 0)
                    {
                        Block(solid, g0, y0, y1); Block(g0, g1, h1, y1); solid = g1; foreach (float e in new[] { g0 - 0.03f, g1 + 0.03f }) Bar(Frame, 0.015f, e - 0.04f, e + 0.04f, y0, h1 + 0.07f); Bar(Frame, 0.015f, g0 - 0.07f, g1 + 0.07f, h1 - 0.012f, h1 + 0.07f);
                    }
                    else if (g.Kind == 1)
                    {
                        foreach (float e in new[] { g0 + 0.02f, g1 - 0.02f }) Bar(Frame, 0.012f, e - 0.03f, e + 0.03f, h0, h1); foreach (float e in new[] { h0 + 0.02f, h1 - 0.02f }) Bar(Frame, 0.012f, g0, g1, e - 0.03f, e + 0.03f);
                        var c = alongZ ? new Vector3(at, (h0 + h1) / 2, g.At) : new Vector3(g.At, (h0 + h1) / 2, at); Glass.Box(Pane, c, alongZ ? new Vector3(0.012f, h1 - h0, g.W) : new Vector3(g.W, h1 - h0, 0.012f));
                    }
                    else
                    {
                        // Round: a brass ring on both faces, the corners filled in.
                        float r = g.W / 2, mid = (h0 + h1) / 2; Vector3 P(float s, float du, float dy) => alongZ ? new Vector3(s, mid + dy, g.At + du) : new Vector3(g.At + du, mid + dy, s); const int n = 16; var brass = Pt("#C9A24E", 0.8f);
                        foreach (int f in new[] { -1, 1 })
                        {
                            var m = f < 0 ? low : high; float s = at + f * T;
                            for (int i = 0; i < n; i++)
                            {
                                float p = i * Mathf.PI * 2 / n, q = (i + 1) * Mathf.PI * 2 / n, pm = (p + q) / 2; float cp = Mathf.Cos(p), sp = Mathf.Sin(p), cq = Mathf.Cos(q), sq = Mathf.Sin(q); float Out(float c, float d) => r / Mathf.Max(Mathf.Abs(c), Mathf.Abs(d));
                                Vector3 A = P(s, cp * r, sp * r), B = P(s, cq * r, sq * r), C = P(s, cq * Out(cq, sq), sq * Out(cq, sq)), D = P(s, cp * Out(cp, sp), sp * Out(cp, sp)); bool flip = (f > 0) == alongZ; if (flip) K.Quad(m, A, B, C, D, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero); else K.Quad(m, D, C, B, A, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                                K.Tube(brass, P(s + f * 0.01f, cp * r, sp * r), P(s + f * 0.01f, cq * r, sq * r), 0.022f, 5, false);
                            }
                        }
                        Glass.Box(Pane, P(at, 0, 0), alongZ ? new Vector3(0.01f, r * 1.9f, r * 1.9f) : new Vector3(r * 1.9f, r * 1.9f, 0.01f));
                    }
                }
                Both(u, b, y0, y1); Block(solid, b, y0, y1);
            }

            /// Four walls round a rectangle, their holes counted along each: south (low z), north, west (low x), east.
            public void House(Material outside, Material inside, Rect r, float y0, float y1, Notch[] south = null, Notch[] north = null, Notch[] west = null, Notch[] east = null)
            {
                var no = new Notch[0]; Wall(outside, inside, false, r.yMin, r.xMin - T, r.xMax + T, y0, y1, south ?? no); Wall(inside, outside, false, r.yMax, r.xMin - T, r.xMax + T, y0, y1, north ?? no); Wall(outside, inside, true, r.xMin, r.yMin + T, r.yMax - T, y0, y1, west ?? no); Wall(inside, outside, true, r.xMax, r.yMin + T, r.yMax - T, y0, y1, east ?? no);
            }

            /// Paneling round a room up to `high`, a rail on top, a strip at the ceiling. `doors` are gaps: (side 0 south 1 north 2 west 3 east, from, to).
            public void Panel(Material m, Material trim, Rect r, float y, float top, float high = 0.92f, params (int side, float a, float b)[] doors)
            {
                for (int s = 0; s < 4; s++)
                {
                    float a = s < 2 ? r.xMin : r.yMin, b = s < 2 ? r.xMax : r.yMax, at = s == 0 ? r.yMin : s == 1 ? r.yMax : s == 2 ? r.xMin : r.xMax, d = s == 0 || s == 2 ? 1 : -1; void P(Material w, float p, float q, float y0, float y1, float t) { if (q - p < 0.02f) return; if (s < 2) Box(w, p, q, y0, y1, at, at + d * t); else Box(w, at, at + d * t, y0, y1, p, q); }
                    float u = a; foreach (var (side, da, db) in doors) { if (side != s) continue; P(m, u, da, y, y + high, 0.02f); P(trim, u, da, y + high, y + high + 0.05f, 0.04f); P(trim, u, da, y, y + 0.1f, 0.035f); u = db; }
                    P(m, u, b, y, y + high, 0.02f); P(trim, u, b, y + high, y + high + 0.05f, 0.04f); P(trim, u, b, y, y + 0.1f, 0.035f); float ua = a; foreach (var (side, da, db) in doors) if (side == s && db - da > 1.9f) { P(trim, ua, da, top - 0.09f, top, 0.05f); ua = db; } P(trim, ua, b, top - 0.09f, top, 0.05f); // an open passage has none
                }
            }

            // ---------- Stairs, gangways, rails ----------

            /// Steps filling r from height y0 at its low end to y1 at its high end, along z (or x), with a rail each side.
            public void Stair(Rect r, bool alongZ, float y0, float y1, Material tread = null, bool rails = true, bool closed = false)
            {
                tread ??= Tread; int n = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(y1 - y0) / 0.2f)); float len = alongZ ? r.height : r.width, from = alongZ ? r.yMin : r.xMin; V.Floors.Add(new Vessel.Floor { R = r, Y0 = y0, Y1 = y1, Along = alongZ ? 1 : 2 });
                Vector3 P(float across, float y, float u) => alongZ ? new Vector3(across, y, u) : new Vector3(u, y, across); float s0 = alongZ ? r.xMin : r.yMin, s1 = alongZ ? r.xMax : r.yMax;
                for (int i = 0; i < n; i++)
                {
                    float a = from + len * i / n, b = from + len * (i + 1) / n, y = Mathf.Lerp(y0, y1, (i + 0.5f) / n); if (alongZ) Box(tread, s0 + 0.03f, s1 - 0.03f, y - 0.045f, y, a - 0.02f, b + 0.02f); else Box(tread, a - 0.02f, b + 0.02f, y - 0.045f, y, s0 + 0.03f, s1 - 0.03f);
                    if (closed) { float e = y1 > y0 ? a : b; if (alongZ) Box(tread, s0 + 0.03f, s1 - 0.03f, y - (Mathf.Abs(y1 - y0) / n), y - 0.045f, e - 0.01f, e + 0.01f); else Box(tread, e - 0.01f, e + 0.01f, y - (Mathf.Abs(y1 - y0) / n), y - 0.045f, s0 + 0.03f, s1 - 0.03f); }
                }
                foreach (float s in new[] { s0 + 0.02f, s1 - 0.02f })
                {
                    Tube(Steel, P(s, y0 - 0.08f, from), P(s, y1 - 0.08f, from + len), 0.055f, 6); if (!rails) continue;
                    Tube(Steel, P(s, y0 + 0.95f, from), P(s, y1 + 0.95f, from + len), 0.022f); Tube(Steel, P(s, y0 + 0.5f, from), P(s, y1 + 0.5f, from + len), 0.013f, 5); for (int i = 0; i <= 3; i++) { float u = i / 3f; Tube(Steel, P(s, Mathf.Lerp(y0, y1, u), from + len * u), P(s, Mathf.Lerp(y0, y1, u) + 0.95f, from + len * u), 0.018f, 6); }
                }
            }

            /// The way aboard over the side, across x: from (x0, y0) on the quay to (x1, y1) on deck, at z, with a net under it.
            public void Gangway(float x0, float y0, float x1, float y1, float z, float w = 1.1f)
            {
                float a = Mathf.Min(x0, x1), b = Mathf.Max(x0, x1), ya = x0 < x1 ? y0 : y1, yb = x0 < x1 ? y1 : y0; var alu = Pt("#C9CED2", 0.7f); var plank = Sf("planks", "#A98658"); V.Floors.Add(new Vessel.Floor { R = Rect.MinMaxRect(a, z - w / 2, b, z + w / 2), Y0 = ya, Y1 = yb, Along = 2 });
                var d = new Vector3(b - a, yb - ya, 0); var turn = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); var mid = new Vector3((a + b) / 2, (ya + yb) / 2, z); K.Box(plank, mid - turn * Vector3.up * 0.03f, new Vector3(d.magnitude, 0.06f, w - 0.06f), turn, Vector2.one * 0.5f, true, true);
                int n = Mathf.RoundToInt(d.magnitude / 0.45f); for (int i = 1; i < n; i++) K.Box(alu, Vector3.Lerp(new Vector3(a, ya, z), new Vector3(b, yb, z), i / (float)n) + Vector3.up * 0.015f, new Vector3(0.04f, 0.03f, w - 0.1f), turn, Vector2.one * 0.5f);
                foreach (int e in new[] { -1, 1 })
                {
                    float s = z + e * (w / 2 - 0.02f); Vector3 L(float t, float up) => new Vector3(Mathf.Lerp(a, b, t), Mathf.Lerp(ya, yb, t) + up, s); K.Box(alu, L(0.5f, -0.03f), new Vector3(d.magnitude, 0.14f, 0.05f), turn, Vector2.one * 0.5f, true, true); Tube(alu, L(0, 1.0f), L(1, 1.0f), 0.024f); Tube(alu, L(0, 0.5f), L(1, 0.5f), 0.014f, 5); int p = Mathf.Max(2, Mathf.RoundToInt(d.magnitude / 1.4f)); for (int i = 0; i <= p; i++) Tube(alu, L(i / (float)p, 0), L(i / (float)p, 1.0f), 0.02f, 6);
                    Stop(a + 0.25f, b - 0.2f, Mathf.Min(ya, yb), Mathf.Max(ya, yb) + 1, s - 0.01f, s + 0.01f);
                }
                foreach (int e in new[] { -1, 1 }) K.Tube(Pt("#2B2E33", 0.3f), new Vector3(x0, y0 + 0.07f, z + e * w * 0.3f - 0.05f), new Vector3(x0, y0 + 0.07f, z + e * w * 0.3f + 0.05f), 0.08f, 12);
                float g = x0 < x1 ? 1 : -1; V.Gates.Add(Rect.MinMaxRect(Mathf.Min(x0 - g * 1.2f, x0 + g * 1.1f), z - w / 2 - 0.1f, Mathf.Max(x0 - g * 1.2f, x0 + g * 1.1f), z + w / 2 + 0.1f));
            }

            /// A rail with wires between posts. Straight ones stop you too.
            public void Rail(Material post, Vector3 a, Vector3 b, float high = 1.05f, int wires = 2, float gap = 1.5f, bool stop = true)
            {
                Tube(post, a + Vector3.up * high, b + Vector3.up * high, 0.024f); for (int i = 1; i <= wires; i++) K.Tube(post, a + Vector3.up * high * i / (wires + 1), b + Vector3.up * high * i / (wires + 1), 0.011f, 4, false);
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / gap)); for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); K.Tube(post, p, p + Vector3.up * high, 0.019f, 6, false); }
                if (stop) Stop(a.x - 0.01f, b.x + 0.01f, a.y, a.y + high, Mathf.Min(a.z, b.z) - 0.01f, Mathf.Max(a.z, b.z) + 0.01f);
            }
            /// The same along the ship's side, following its curve.
            public void SideRail(Material post, Func<float, float> half, Func<float, float> y, float z0, float z1, int e, float high = 1.05f, float step = 1.5f) { for (float z = z0; z < z1 - 0.01f; z += step) { float q = Mathf.Min(z + step, z1); Rail(post, new Vector3(e * half(z), y(z), z), new Vector3(e * half(q), y(q), q), high, 2, step, false); } }

            // ---------- The hull ----------

            /// From z0 (stern) to z1 (bow): half widths at the rail and at the waterline, the height of the rail, how far the
            /// bow leans forward. `inside` lines the bulwark down to height `floor`.
            public void Hull(Material boot, Material band, Material side, Material cap, float z0, float z1, Func<float, float> rail, Func<float, float> water, Func<float, float> top, float rake, float keel, Material inside = null, Func<float, float> floor = null, int n = 28)
            {
                var o = Vector2.zero; float Zu(int i) => Mathf.Lerp(z0, z1, i / (float)n); float Zw(int i, float up) => Zu(i) - rake * Mathf.Pow(i / (float)n, 3) * (1 - up);
                for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 })
                    {
                        Vector3 Low(int j) => new Vector3(e * water(Zu(j)) * 0.86f, -keel, Zw(j, -0.2f)); Vector3 Line(int j, float y) { float u = Mathf.Clamp01(y / top(Zu(j))); return new Vector3(e * Mathf.Lerp(water(Zu(j)), rail(Zu(j)), Mathf.Pow(u, 0.8f)), y, Zw(j, u)); } Vector3 Up(int j) => Line(j, top(Zu(j)));
                        void Q(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Vector2 U(Vector3 p) => new Vector2(p.z, p.y) / 2; if (e > 0) K.Quad(m, a, b, c, d, U(a), U(b), U(c), U(d)); else K.Quad(m, d, c, b, a, U(d), U(c), U(b), U(a)); }
                        float y1 = 0.12f, y2 = y1 + (band != null ? 0.14f : 0); Q(boot, Low(i), Line(i, y1), Line(i + 1, y1), Low(i + 1)); if (band != null) Q(band, Line(i, y1), Line(i, y2), Line(i + 1, y2), Line(i + 1, y1));
                        Vector3 Mid(int j) => Line(j, Mathf.Lerp(y2, top(Zu(j)), 0.5f)); Q(side, Line(i, y2), Mid(i), Mid(i + 1), Line(i + 1, y2)); Q(side, Mid(i), Up(i), Up(i + 1), Mid(i + 1)); if (cap != null) K.Tube(cap, Up(i), Up(i + 1), 0.055f, 6, false);
                        if (inside != null) { Vector3 In(int j, float y) => new Vector3(e * Mathf.Max(0.01f, rail(Zu(j)) - 0.1f), y, Zu(j)); float fa = floor(Zu(i)), fb = floor(Zu(i + 1)); Vector3 a = In(i, fa), b = In(i, top(Zu(i))), c = In(i + 1, top(Zu(i + 1))), d = In(i + 1, fb); if (e < 0) K.Quad(inside, a, b, c, d, o, o, o, o); else K.Quad(inside, d, c, b, a, o, o, o, o); Q(cap ?? side, Up(i), b, c, Up(i + 1)); }
                    }
                // The stern, flat across.
                float w = water(z0), r = rail(z0), t = top(z0); K.Quad(boot, new Vector3(-w * 0.86f, -keel, z0), new Vector3(-w, 0.12f, z0), new Vector3(w, 0.12f, z0), new Vector3(w * 0.86f, -keel, z0), o, Vector2.up, Vector2.one, Vector2.right); K.Quad(side, new Vector3(-w, 0.12f, z0), new Vector3(-r, t, z0), new Vector3(r, t, z0), new Vector3(w, 0.12f, z0), new Vector2(-w, 0), new Vector2(-r, t / 2), new Vector2(r, t / 2), new Vector2(w, 0));
                // The stem, where both sides meet: a narrow flat face.
                float sr = rail(z1), sw = water(z1), st = top(z1), zw = z1 - rake; if (sr > 0.02f) { K.Quad(side, new Vector3(sr, st, z1), new Vector3(-sr, st, z1), new Vector3(-sw - 0.01f, 0.12f, zw), new Vector3(sw + 0.01f, 0.12f, zw), new Vector2(sr, st) / 2, new Vector2(-sr, st) / 2, o, o); K.Quad(side, new Vector3(sw + 0.01f, 0.12f, zw), new Vector3(-sw - 0.01f, 0.12f, zw), new Vector3(-sr, st, z1), new Vector3(sr, st, z1), o, o, o, o); if (cap != null) K.Tube(cap, new Vector3(-sr, st, z1), new Vector3(sr, st, z1), 0.055f, 6, false); if (inside != null) { float f1 = floor(z1), si = sr - 0.1f; K.Quad(inside, new Vector3(si, f1, z1 - 0.1f), new Vector3(si, st, z1 - 0.1f), new Vector3(-si, st, z1 - 0.1f), new Vector3(-si, f1, z1 - 0.1f), o, o, o, o); } }
                if (inside != null) { float f = floor(z0); K.Quad(inside, new Vector3(r, f, z0 + 0.1f), new Vector3(r, t, z0 + 0.1f), new Vector3(-r, t, z0 + 0.1f), new Vector3(-r, f, z0 + 0.1f), o, o, o, o); if (cap != null) K.Tube(cap, new Vector3(-r, t, z0), new Vector3(r, t, z0), 0.055f, 6, false); }
            }

            // ---------- Furniture, people, lamps ----------

            /// A piece of furniture from the shops' catalog (Fit.Make), standing at height y. solid: you walk round it.
            /// Furniture is in your way at once; the piece itself goes up a moment later, one a step, as a new kind can take a while to read.
            public void Put(string name, float x, float y, float z, float yaw, float w, float h, float d, bool solid = true)
            {
                int seed = Mathf.RoundToInt(x * 3 + z * 7); void Go() { if (G != null) Fit.Make(G, name, new Vector3(x, y, z), yaw, new Vector3(w, h, d), seed); }
                if (shipLater) shipPuts.Enqueue((name, Go, Fit.Ready(name, new Vector3(w, h, d), seed))); else Go(); if (!solid) return;
                bool turn = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float hx = (turn ? d : w) / 2, hz = (turn ? w : d) / 2; Stop(x - hx, x + hx, y, y + h, z - hz, z + hz);
            }

            public Pen At(float x, float y, float z, float yaw = 0) => new Pen(K, x, z, yaw, y);

            /// Something to do: its box, where you stand for it on deck height y, and which way you look.
            public Thing Use(string id, string title, Vector3 at, Vector3 size, Vector3 stand, float face, float? seat = null, Vector3? sit = null, float sitFace = 0)
            {
                var t = I.MainThing(G, Id + id + (things++), title, at, size, stand, face + V.Yaw); if (seat.HasValue) { var p = sit ?? at; t.Seat = V.World(p.x, seat.Value, p.z); t.SeatYaw = Mathf.Repeat(sitFace + V.Yaw, 360); t.SeatHeight = t.Seat.y; }
                Vessel.Things.Add(t); if (S.Own != null) S.Own(id, t); return t;
            }

            public Avatar Hand(string model, int look, float x, float y, float z, float yaw, bool sit = false, Gesture.Kind kind = Gesture.Kind.None, Vector3? touch = null, float seat = 0.48f) => I.MainPerson(G, model, look % 6, look % 7, (look * 5 + 2) % 10, look % 8, new Vector3(x, y, z), yaw, sit, kind, touch, seat);

            /// A light panel under a ceiling, and the real lamp with it.
            public void Lamp(float x, float y, float z, float range = 7, float power = 2.2f, string hex = "#FFEBCB", bool panel = true)
            {
                if (panel) { Box(Pt("#DADCDD", 0.4f), x - 0.5f, x + 0.5f, y - 0.05f, y, z - 0.13f, z + 0.13f); Box(Lit, x - 0.45f, x + 0.45f, y - 0.06f, y - 0.05f, z - 0.09f, z + 0.09f); }
                var l = new GameObject("Ship lamp").AddComponent<Light>(); l.transform.SetParent(G, false); l.transform.localPosition = new Vector3(x, y - 0.35f, z); l.type = LightType.Point; l.range = range; l.intensity = power; l.shadows = LightShadows.None; l.color = Shapes.Hex(hex); l.enabled = false; S.Lamps.Add(l);
            }

            public void Say(string text, float x, float y, float z, float yaw, float w, float h, string hex) => Letters(G, new Vector3(x, y, z), text, Shapes.Hex(hex), w, h, yaw);

            /// Puts up what's drawn so far, a shape a frame, and starts a new sheet.
            public IEnumerator Up(string name, bool shadows = true)
            {
                for (var b = K.BuildSteps(G, name, shadows, true); b.MoveNext();) yield return null; K = new Kit { Chart = true };
                for (var b = Glass.BuildSteps(G, name + " glass", false, true); b.MoveNext();) yield return null; Glass = new Kit();
            }
        }

        // ---------- Near and far ----------

        class ShipStop
        {
            public Vessel V; public Transform G; public Func<ShipYard, IEnumerator> Near, Room; public GameObject NearGo, RoomGo; public bool NearUp, RoomUp, Follows, WasOut; public Action<string, Thing> Own; public readonly List<Light> Lamps = new List<Light>(); public float RoomAt = 40, NearAt = 90;
            /// A big ship: nothing under this height (over the waterline) shows from ashore. 0 = she's small, all of her rooms count.
            public float Below; public List<(Renderer r, float lo, float hi, UnityEngine.Rendering.ShadowCastingMode mode)> Held; public int HeldFor; public float HeldAt;
        }
        /// Aboard a big ship the rooms two decks away, and from ashore everything inside the hull and the shadows indoors, can't be
        /// seen by anyone: they aren't drawn. All of it is back the moment it could be.
        static void ShipSee(ShipStop s, Vector3 cam)
        {
            if (s.Below == 0) return; bool aboard = Vessel.Here == s.V, roofed = aboard && Vessel.Under(cam); float feet = ParkingGarage.FootY - s.V.Origin.y;
            int now = !aboard ? -1000 : Mathf.RoundToInt(feet * 2) * 2 + (roofed ? 1 : 0); bool fresh = s.Held == null || s.HeldAt > 0 && Time.time > s.HeldAt; if (!fresh && now == s.HeldFor) return;
            if (fresh)
            {
                // Once when the rooms are up, and once more a little later: people dress in their own time.
                bool first = s.Held == null; if (!first) ShipShow(s); s.HeldAt = first ? Time.time + 3 : 0; s.Held = new List<(Renderer, float, float, UnityEngine.Rendering.ShadowCastingMode)>();
                foreach (var r in s.RoomGo.GetComponentsInChildren<Renderer>(true)) { if (r.forceRenderingOff) continue; var b = r.bounds; s.Held.Add((r, b.min.y - s.V.Origin.y, b.max.y - s.V.Origin.y, r.shadowCastingMode)); }
            }
            s.HeldFor = now;
            foreach (var (r, lo, hi, mode) in s.Held)
            {
                if (r == null) continue; bool only = mode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                bool off = aboard ? hi < feet - 5.7f || roofed && lo > feet + 5.4f : hi < s.Below + 0.05f || only; if (r.forceRenderingOff != off) r.forceRenderingOff = off;
                if (!only && mode != UnityEngine.Rendering.ShadowCastingMode.Off) { var m = aboard ? mode : UnityEngine.Rendering.ShadowCastingMode.Off; if (r.shadowCastingMode != m) r.shadowCastingMode = m; }
            }
        }
        static void ShipShow(ShipStop s) { foreach (var (r, _, _, mode) in s.Held) if (r != null) { r.forceRenderingOff = false; r.shadowCastingMode = mode; } }
        static readonly List<ShipStop> shipStops = new List<ShipStop>();
        static ShipStop shipMaking; static IEnumerator shipSteps; static Transform shipHolder; static bool shipRoom; static Vector3 shipCam;
        static (float took, string what) shipLongest; static string shipDid; static readonly List<(float took, string what)> shipSlow = new List<(float, string)>();
        /// The steps that took over 15 ms, longest first, and which they were: for the tours.
        public static string ShipSlow() { shipSlow.Sort((a, b) => b.took.CompareTo(a.took)); string all = ""; for (int i = 0; i < shipSlow.Count && i < 8; i++) all += (i > 0 ? "; " : "") + (shipSlow[i].took * 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " " + shipSlow[i].what; shipSlow.Clear(); return all; }
        static string ShipStepName() { if (shipDid != null) return shipDid; string n = shipRoom ? "rooms" : "deck"; foreach (var j in shipWithin) n += " " + j.GetType().Name; var at = shipSteps.GetType().GetField("<>1__state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); return n + " part " + (at != null ? at.GetValue(shipSteps) : "?"); }
        /// The longest single step so far, for the tours, and start counting again.
        public static string ShipLongest() { var a = shipLongest; shipLongest = default; return (a.took * 1000).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms, " + a.what; }

        /// A ship at her berth: the shell goes up now, the rest when you come near.
        static ShipStop Moor(Transform parent, Vessel v, Action<ShipYard> shell, Func<ShipYard, IEnumerator> near, Func<ShipYard, IEnumerator> room, float roomAt = 40, float below = 0)
        {
            var g = new GameObject(v.Name).transform; g.SetParent(parent, false); g.SetPositionAndRotation(v.Origin, Quaternion.Euler(0, v.Yaw, 0)); var s = new ShipStop { V = v, G = g, Near = near, Room = room, RoomAt = roomAt, Below = below };
            var y = new ShipYard(s, g); shell(y); y.K.Build(g, "Shell", true, true); y.Glass.Build(g, "Shell glass", false, true); v.Ready(); shipStops.Add(s); return s;
        }

        /// A boat of your own: she's part of her Car, so she goes out with it.
        public static Vessel MoorYours(Transform body, string name, int kind, float len, string hull, int seed, int e, float shore, Action<string, Thing> own)
        {
            var s = MoorBoat(body, "yours" + kind, name, body.position, body.eulerAngles.y, kind, len, hull, seed, e, shore); s.G.localPosition = Vector3.zero; s.G.localRotation = Quaternion.identity; s.Follows = true; s.Own = own; return s.V;
        }

        /// One step of a job whose steps can be jobs of their own (a sheet of shapes going up is one). False when it's all done.
        static readonly Stack<IEnumerator> shipWithin = new Stack<IEnumerator>(); static IEnumerator shipOf; static readonly Queue<(string name, Action go, IEnumerator ready)> shipPuts = new Queue<(string name, Action go, IEnumerator ready)>(); static bool shipLater;
        static bool Deeper(IEnumerator job)
        {
            if (shipOf != job) { shipWithin.Clear(); shipPuts.Clear(); shipOf = job; }
            if (shipPuts.Count > 0) { var put = shipPuts.Peek(); shipDid = put.name; if (!put.ready.MoveNext()) { shipPuts.Dequeue(); put.go(); } return true; }
            shipLater = true; shipDid = null;
            try
            {
                while (shipWithin.Count > 0) { var top = shipWithin.Peek(); if (!top.MoveNext()) { shipWithin.Pop(); continue; } if (top.Current is IEnumerator sub) { shipWithin.Push(sub); continue; } return true; }
                if (!job.MoveNext()) { if (shipPuts.Count > 0) return true; shipOf = null; return false; }
                if (job.Current is IEnumerator within) shipWithin.Push(within);
                return true;
            }
            finally { shipLater = false; }
        }

        /// Once a frame, at home and abroad.
        public static void ShipLod(Vector3 cam)
        {
            bool jumped = Flat2(cam - shipCam).magnitude > 40; shipCam = cam; DozeTick(cam);
            for (int i = shipStops.Count - 1; i >= 0; i--) if (shipStops[i].G == null) { var v = shipStops[i].V; if (shipMaking == shipStops[i]) { shipMaking = null; shipSteps = null; } shipStops.RemoveAt(i); Vessel.Clear(q => q == v); }
            if (shipSteps != null)
            {
                float far = shipMaking.V.Far(cam); bool now = (jumped || shipJump) && far < 24, more = true; float until = Time.realtimeSinceStartup + (far < 12 ? 0.008f : 0.003f); if (now) shipJump = true;
                while (more && (now || Time.realtimeSinceStartup < until)) { float t = Time.realtimeSinceStartup; more = Deeper(shipSteps); t = Time.realtimeSinceStartup - t; if (t > shipLongest.took) shipLongest = (t, (shipRoom ? "rooms" : "deck things") + " of " + shipMaking.V.Name); if (t > 0.015f && shipSlow.Count < 200) shipSlow.Add((t, ShipStepName())); }
                if (!more) { Reach.Sort(shipHolder); if (shipRoom) shipMaking.RoomUp = true; else shipMaking.NearUp = true; shipSteps = null; }
            }
            ShipStop next = null; float best = 1e9f; bool room = false;
            foreach (var s in shipStops)
            {
                if (s.Follows)
                {
                    // A boat of your own goes where her Car goes. Back in the slip her rooms go up afresh: what's in them knows where it stands.
                    if (!s.V.Out && !s.WasOut) { var at = s.G.position; float turn = s.G.eulerAngles.y; if ((at - s.V.Origin).sqrMagnitude > 0.0001f || Mathf.Abs(Mathf.DeltaAngle(turn, s.V.Yaw)) > 0.05f) s.V.Move(at, turn); }
                    if (s.V.Out) { s.WasOut = true; continue; }
                    if (s.WasOut) { s.WasOut = false; if (shipSteps != null && shipMaking == s) { shipSteps = null; if (shipHolder != null) UnityEngine.Object.Destroy(shipHolder.gameObject); } foreach (var g in new[] { s.NearGo, s.RoomGo }) if (g != null) TakeIn(g); s.NearGo = s.RoomGo = null; s.NearUp = s.RoomUp = false; s.Held = null; s.V.Deckside.Clear(); s.V.Loose.Clear(); s.Lamps.Clear(); Vessel.Things.RemoveWhere(t => t == null); }
                }
                float d = s.V.Far(cam) + Mathf.Max(0, cam.y - 45); bool making = shipSteps != null && shipMaking == s;
                if (d > s.NearAt + 60 && s.NearGo != null && !making) { TakeIn(s.NearGo); s.NearGo = null; s.NearUp = false; s.V.Deckside.Clear(); }
                if (d > s.RoomAt + 50 && s.RoomGo != null && !making) { TakeIn(s.RoomGo); s.RoomGo = null; s.RoomUp = false; s.Held = null; s.V.Loose.Clear(); s.Lamps.Clear(); Vessel.Things.RemoveWhere(t => t == null); }
                if (s.Room != null && s.RoomGo == null && d < s.RoomAt && d < best) { best = d; next = s; room = true; }
                else if (s.Near != null && s.NearGo == null && d < s.NearAt && d + 20 < best) { best = d + 20; next = s; room = false; }
                if (s.RoomUp) { bool on = d < s.RoomAt + 10; if (s.RoomGo.activeSelf != on) s.RoomGo.SetActive(on); if (on) ShipSee(s, cam); foreach (var l in s.Lamps) { bool lit = d < 26 && (Vessel.Here != s.V || Mathf.Abs(l.transform.position.y - cam.y) < 4.5f); if (l.enabled != lit) l.enabled = lit; } }
            }
            if (Vessel.Here != null && Vessel.Here.Dry.width > 0) { var v = Vessel.Here; var c = v.World(v.Dry.center.x, 0, v.Dry.center.y); float a = v.Yaw * Mathf.Deg2Rad; Shader.SetGlobalVector("_DryHull", new Vector4(c.x, c.z, Mathf.Cos(a), Mathf.Sin(a))); Shader.SetGlobalVector("_DrySize", new Vector4(v.Dry.width / 2, v.Dry.height / 2, 0, 0)); dryOn = true; }
            else if (dryOn) { dryOn = false; Shader.SetGlobalVector("_DrySize", Vector4.zero); }
            if (shipSteps != null) return; if (next == null) { shipMaking = null; shipJump = false; return; }
            shipMaking = next; shipRoom = room; shipHolder = new GameObject(room ? "Rooms" : "On deck").transform; shipHolder.SetParent(next.G, false); var y = new ShipYard(next, shipHolder) { Layer = room ? 2 : 1 }; if (room) { next.RoomGo = shipHolder.gameObject; shipSteps = next.Room(y); } else { next.NearGo = shipHolder.gameObject; shipSteps = next.Near(y); }
        }
        /// One ship on her own with everything up, for the preview tool: bow to +z, waterline at y 0, a quay 1.4 m up.
        public static IEnumerator ShipPreview(Transform root, string id)
        {
            var s = ShipFor(root, id); s.NearGo = new GameObject("On deck"); s.NearGo.transform.SetParent(s.G, false); if (s.Near != null) yield return s.Near(new ShipYard(s, s.NearGo.transform) { Layer = 1 });
            s.RoomGo = new GameObject("Rooms"); s.RoomGo.transform.SetParent(s.G, false); if (s.Room != null) yield return s.Room(new ShipYard(s, s.RoomGo.transform) { Layer = 2 });
        }
        static ShipStop VesperPreview(Transform root) { I.VesperTop(root); var s = shipStops[shipStops.Count - 1]; s.G.position = Vector3.zero; s.G.rotation = Quaternion.identity; return s; }
        static ShipStop Berthed(Action make) { make(); return shipStops[shipStops.Count - 1]; }
        static ShipStop ShipFor(Transform root, string id) => id.StartsWith("yacht") && float.TryParse(id.Substring(5), out float yl) ? MoorBoat(root, id, id, Vector3.zero, 0, 1, yl, "#F4F1EA", 6, 1, 1.35f) : id.StartsWith("sail") && float.TryParse(id.Substring(4), out float sl) ? MoorBoat(root, id, id, Vector3.zero, 0, 0, sl, "#1F3A5F", 3, 1, 1.35f) : id switch { "sail" => MoorBoat(root, id, id, Vector3.zero, 0, 0, 11, "#1F3A5F", 3, 1, 1.35f), "yacht" => MoorBoat(root, id, id, Vector3.zero, 0, 1, 13, "#F4F1EA", 6, 1, 1.35f), "big" => MoorBoat(root, id, id, Vector3.zero, 0, 1, 28, "#1E2A3A", 6, 1, 1.35f), "vesper" => VesperPreview(root), "super" => Berthed(() => MoorSuper(root, id, Vector3.zero, 0, "#1F2A3A", "#C9A24E", 3, 1.35f)), "yaka" => Berthed(() => MoorYaka(root, id, Vector3.zero, 0, 1, 1, TourGap(1.4f, false), 1.4f, false)), "barge" => Berthed(() => MoorBarge(root, id, "BARKA ALCHEMIA", Vector3.zero, 0, "#22303A", 3, 1, BarGap(4), 4)), "liner" => Berthed(() => MoorLiner(root, id, Vector3.zero, 0, "#F4F6F7", "#1F3A6E", 1, 1.4f)), "ferry" => Berthed(() => MoorFerry(root, Vector3.up * 0, 0, 1, 3.55f, 0)), "tall" => Berthed(() => MoorTall(root, Vector3.zero, 6.4f)), "war" => MoorStalwart(root, Vector3.zero, 1.6f), "sub" => MoorSub(root, Vector3.zero, 1.6f), "patrol" => MoorPatrol(root, id, "Patrol Boat 14", Vector3.zero, 1.6f, -1), "fish" => MoorBoat(root, id, id, Vector3.zero, 0, 2, 9, "#2E7F86", 4, 1, 1.35f), "stern" => MoorBoat(root, id, id, Vector3.zero, 0, 1, 15, "#F4F6F7", 6, 1, 1.5f, SternGap(false)), "sternbig" => MoorBoat(root, id, id, Vector3.zero, 0, 1, 26, "#22303A", 7, -1, 1.5f, SternGap(false)), "sternsail" => MoorBoat(root, id, id, Vector3.zero, 0, 0, 11, "#1F3A5F", 3, 1, 1.5f, SternGap(true)), "sternrail" => MoorBoat(root, id, id, Vector3.zero, 0, 1, 15, "#F4F6F7", 6, 1, 3.9f, SternGap(false, 5), true), "home" => Moor(root, new Vessel(id, id, Vector3.zero, 0, 1.6f), y => HomeShell(y, "#23402F", "#D9C9A8", 6, 1, HomeGap(1.6f, false), false, id), y => HomeThings(y, 1, 6), y => HomeRooms(y, 6), 16), "homerail" => Moor(root, new Vessel(id, id, Vector3.zero, 0, 2.2f), y => HomeShell(y, "#5A2A24", "#8E5A3A", 7, -1, HomeGap(2.2f, true), true, id), y => HomeThings(y, -1, 7), y => HomeRooms(y, 7), 16), "smack" => Berthed(() => MoorSmack(root, id, Vector3.zero, 0, "#1F3F6E", "#F4F1E8", 1, 1, SmackGap(1.3f, false), 1.3f, false)), "smackrail" => Berthed(() => MoorSmack(root, id, Vector3.zero, 0, "#8E2F2A", "#F2EFE6", 4, -1, SmackGap(4, true), 4, true)), "tour" => Berthed(() => MoorTour(root, id, Vector3.zero, 0, "#1F3F6E", 2, 1, TourGap(1.5f, false), 1.5f, false)), "tourrail" => Berthed(() => MoorTour(root, id, Vector3.zero, 0, "#8E1F24", 5, -1, TourGap(2.5f, true), 2.5f, true)), "wood" => MoorBoat(root, id, id, Vector3.zero, 0, 3, 8.5f, "#F4F1EA", 5, 1, 1.35f), _ => MoorCargo(root, Vector3.zero, 0, 1.4f) };
        static bool dryOn, shipJump;
        /// For the tours: is everything near the camera up?
        public static bool ShipsBusy => shipSteps != null;
        /// For the tours: stop drawing one ship (or all of them, for null). Gives back what it switched off.
        public static List<Renderer> ShipsHide(Vessel one) { var off = new List<Renderer>(); foreach (var s in shipStops) if (s.G != null && (one == null || s.V == one)) foreach (var r in s.G.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; off.Add(r); } return off; }
    }
}
