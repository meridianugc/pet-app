using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The roads of the countries you fly to. A road is named and laid out once (EuroRoad), then
    /// EuroRoads draws them all: a gravel shoulder, asphalt with edge lines and a dashed middle,
    /// rounded mouths where one meets another, give-way teeth, reflector posts and signs. The
    /// same list draws the map and guides the blue line.
    public partial class Town
    {
        public const int WayStreet = 0, WayCountry = 1, WayGravel = 2, WaySnow = 3;

        /// Lays out a road through local points; corners are rounded off as far as the legs allow.
        public static Abroad.Way EuroRoad(Abroad.Land l, string name, int kind, float width, bool main, params Vector2[] at)
        {
            var w = new Abroad.Way { Name = name, Kind = kind, Width = width, Main = main };
            void Add(Vector2 p) { var q = l.Origin + p; if (w.P.Count == 0 || (w.P[w.P.Count - 1] - q).sqrMagnitude > 0.04f) w.P.Add(q); }
            void Line(Vector2 a, Vector2 b) { int n = kind == WayStreet ? 1 : Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 10)); for (int i = 1; i <= n; i++) Add(Vector2.Lerp(a, b, i / (float)n)); }
            Add(at[0]); var from = at[0];
            for (int i = 1; i + 1 < at.Length; i++)
            {
                var d0 = at[i] - at[i - 1]; var d1 = at[i + 1] - at[i]; float turn = Vector2.Angle(d0, d1);
                float cut = Mathf.Min(Mathf.Min(d0.magnitude, d1.magnitude) * 0.48f, 24 + turn * 0.4f);
                var a = at[i] - d0.normalized * cut; var b = at[i] + d1.normalized * cut;
                Line(from, a);
                int n = Mathf.Max(2, Mathf.CeilToInt(turn / 6));
                for (int k = 1; k <= n; k++) { float t = k / (float)n; Add(Vector2.Lerp(Vector2.Lerp(a, at[i], t), Vector2.Lerp(at[i], b, t), t)); }
                from = b;
            }
            Line(from, at[at.Length - 1]);
            w.Close(); l.Ways.Add(w);
            return w;
        }

        /// A straight city street from a to b, left out where a square, park or great building takes the ground.
        public static void EuroStreet(Abroad.Land l, string name, float width, bool main, Vector2 a, Vector2 b, List<Rect> taken)
        {
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y); float at = alongX ? a.y : a.x, from = alongX ? a.x : a.y, to = alongX ? b.x : b.y;
            var gaps = new List<Vector2>();
            foreach (var r in taken) if (at > (alongX ? r.yMin : r.xMin) + 1 && at < (alongX ? r.yMax : r.xMax) - 1) gaps.Add(alongX ? new Vector2(r.xMin - 3, r.xMax + 3) : new Vector2(r.yMin - 3, r.yMax + 3));
            gaps.Sort((p, q) => p.x.CompareTo(q.x)); gaps.Add(new Vector2(to, to));
            foreach (var g in gaps)
            {
                float end = Mathf.Min(g.x, to);
                if (end - from > 5) EuroRoad(l, name, WayStreet, width, main, alongX ? new Vector2(from, at) : new Vector2(at, from), alongX ? new Vector2(end, at) : new Vector2(at, end));
                from = Mathf.Max(from, g.y);
            }
        }

        /// What the drawing needs to know about a place's ground and its look.
        public class EuroRoadLook
        {
            public Material Tracks, Asphalt, Shoulder, Line, Gravel, Snow, Post, Glint, Sign, Pole, Wire;
            public string Board = "#1F5FA8", Ink = "#F6F7F9";   // direction signs
            public bool Yellow;                                 // speed and warning signs with a yellow face
        }

        /// Draws every road laid out so far: markings on the city's streets, the whole road out in the country.
        public static IEnumerator EuroRoads(Abroad.Land l, Func<float, float, Kit> K, Func<float, float, float> Height, EuroRoadLook look)
        {
            Vector3 W(Vector2 q, float up) => new Vector3(q.x, Height(q.x - l.Origin.x, q.y - l.Origin.y) + up, q.y);
            Kit Of(Vector2 q) => K(q.x - l.Origin.x, q.y - l.Origin.y);
            void Flat(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector2 U(Vector3 p) => new Vector2(p.x - l.Origin.x, p.z - l.Origin.y) * 0.25f;
                if (Vector3.Cross(b - a, d - a).y > 0) k.Quad(m, a, b, c, d, U(a), U(b), U(c), U(d)); else k.Quad(m, a, d, c, b, U(a), U(d), U(c), U(b));
            }
            int done = 0;
            foreach (var w in l.Ways)
            {
                float half = w.Width / 2; bool street = w.Kind == WayStreet; bool paved = w.Kind <= WayCountry;
                var near = l.Ways.FindAll(o => o != w && o.Box.xMin < w.Box.xMax + 30 && o.Box.xMax > w.Box.xMin - 30 && o.Box.yMin < w.Box.yMax + 30 && o.Box.yMax > w.Box.yMin - 30);
                // The road each end runs into, if any.
                Abroad.Way Meets(Vector2 q) => near.Find(o => o.Gap(q, out float s) < 0.5f && s > o.Width && s < o.Len - o.Width);
                var end0 = Meets(w.P[0]); var end1 = Meets(w.P[w.P.Count - 1]);
                Vector2 Side(Vector2 d) => new Vector2(d.y, -d.x);
                // Streets sit almost flush; a country road rises onto its bed and comes down to meet a street.
                float Up(float s)
                {
                    if (street) return 0.02f + w.Lift;
                    // On a slope the road sits a little higher, clear of the coarser ground under it.
                    var g0 = w.At(Mathf.Max(0, s - 3), out _); var g1 = w.At(Mathf.Min(w.Len, s + 3), out _);
                    float u = 0.075f + Mathf.Min(0.09f, Mathf.Abs(Height(g0.x - l.Origin.x, g0.y - l.Origin.y) - Height(g1.x - l.Origin.x, g1.y - l.Origin.y)) / 6);
                    if (end0 != null && end0.Kind == WayStreet) u = Mathf.Min(u, Mathf.Lerp(0.018f, 0.075f, (s - end0.Width / 2) / 14));
                    if (end1 != null && end1.Kind == WayStreet) u = Mathf.Min(u, Mathf.Lerp(0.018f, 0.075f, (w.Len - s - end1.Width / 2) / 14));
                    return u;
                }
                // Does a line at q break for another road? The bigger road's middle line runs on past a side road.
                bool Cut(Vector2 q, bool middle, float pad)
                {
                    foreach (var o in near)
                    {
                        if (o.Gap(q) > pad) continue;
                        if (middle && !street && (o.Width < w.Width - 0.1f || o.Kind > w.Kind) && o != end0 && o != end1) continue;
                        return true;
                    }
                    return false;
                }

                if (!street)
                {
                    var bed = w.Kind == WayCountry ? look.Asphalt : w.Kind == WayGravel ? look.Gravel : look.Snow;
                    float berm = w.Kind == WayCountry ? 1.3f : 0.7f;
                    for (int i = 0; i + 1 < w.P.Count; i++)
                    {
                        Vector2 N(int j) => Side((w.P[Mathf.Min(j + 1, w.P.Count - 1)] - w.P[Mathf.Max(j - 1, 0)]).normalized);
                        // Steep ground needs shorter pieces.
                        float h0 = Height(w.P[i].x - l.Origin.x, w.P[i].y - l.Origin.y), h1 = Height(w.P[i + 1].x - l.Origin.x, w.P[i + 1].y - l.Origin.y);
                        int cut = Mathf.Abs(h0 - h1) > 0.02f ? Mathf.CeilToInt((w.S[i + 1] - w.S[i]) / 3) : 1;
                        for (int c = 0; c < cut; c++)
                        {
                            float f0 = c / (float)cut, f1 = (c + 1) / (float)cut;
                            var p0 = Vector2.Lerp(w.P[i], w.P[i + 1], f0); var p1 = Vector2.Lerp(w.P[i], w.P[i + 1], f1); var n0 = Vector2.Lerp(N(i), N(i + 1), f0); var n1 = Vector2.Lerp(N(i), N(i + 1), f1);
                            float u0 = Up(Mathf.Lerp(w.S[i], w.S[i + 1], f0)), u1 = Up(Mathf.Lerp(w.S[i], w.S[i + 1], f1)); var k = Of((p0 + p1) / 2);
                            Flat(k, bed, W(p0 - n0 * half, u0), W(p0 + n0 * half, u0), W(p1 + n1 * half, u1), W(p1 - n1 * half, u1));
                            foreach (int e in new[] { -1, 1 })
                                Flat(k, look.Shoulder, W(p0 + n0 * e * (half - 0.05f), u0 - 0.004f), W(p0 + n0 * e * (half + berm), 0.012f), W(p1 + n1 * e * (half + berm), 0.012f), W(p1 + n1 * e * (half - 0.05f), u1 - 0.004f));
                        }
                    }
                }

                void Dash(float s0, float s1, float off, float wide, Material paint = null)
                {
                    // A painted stroke that bends with the road.
                    int n = Mathf.Max(1, Mathf.CeilToInt((s1 - s0) / 10));
                    for (int i = 0; i < n; i++)
                    {
                        float a = Mathf.Lerp(s0, s1, i / (float)n), b = Mathf.Lerp(s0, s1, (i + 1) / (float)n);
                        var p = w.At(a, out var d0); var q = w.At(b, out var d1); var n0 = Side(d0); var n1 = Side(d1);
                        Flat(Of(p), paint ?? look.Line, W(p + n0 * (off - wide / 2), Up(a) + 0.014f), W(p + n0 * (off + wide / 2), Up(a) + 0.014f), W(q + n1 * (off + wide / 2), Up(b) + 0.014f), W(q + n1 * (off - wide / 2), Up(b) + 0.014f));
                    }
                }
                // Where the wheels have worn the snow down to the ice.
                if (look.Tracks != null) foreach (int e in new[] { -1, 1 }) foreach (float wheel in new[] { -0.75f, 0.75f }) Dash(0, w.Len, e * w.Width / 4 + wheel, 0.42f, look.Tracks);
                // A motorway: a concrete wall down the middle with a gap at every junction, lanes, and a hard shoulder.
                if (w.Fast)
                {
                    for (float s = 0; s < w.Len - 0.5f; s += 5)
                    {
                        float t = Mathf.Min(w.Len, s + 5); var p = w.At(s, out var d0); var q = w.At(t, out var d1); bool open = Cut(p, false, 13) || Cut(q, false, 13); var k = Of((p + q) / 2);
                        foreach (int e in new[] { -1, 1 }) { if (!open) Dash(s, t, e * 1.6f, 0.15f); if (!Cut((p + q) / 2 + Side(d0) * e * half, false, 5)) Dash(s, t, e * 10.3f, 0.3f); if (Mathf.RoundToInt(s / 5) % 3 == 0) Dash(s, t, e * 5.9f, 0.15f); }
                        if (open) continue; var a = W(p, 0.06f); var b = W(q, 0.06f); var turn = Quaternion.LookRotation(b - a); float len = (b - a).magnitude + 0.04f; var mid = (a + b) / 2;
                        k.Box(look.Sign, mid + Vector3.up * 0.13f, new Vector3(0.62f, 0.26f, len), turn, Vector2.one, true); k.Box(look.Sign, mid + Vector3.up * 0.58f, new Vector3(0.26f, 0.66f, len), turn, Vector2.one, true); if (Mathf.RoundToInt(s / 5) % 5 == 0) k.Box(look.Glint, mid + Vector3.up * 0.97f, new Vector3(0.1f, 0.12f, 0.14f), turn, Vector2.one, true);
                        bool straight = Mathf.Abs(a.x - b.x) < 0.05f || Mathf.Abs(a.z - b.z) < 0.05f; int n = straight ? 1 : 6; for (int i = 0; i < n; i++) { var u = Vector3.Lerp(a, b, i / (float)n); var v = Vector3.Lerp(a, b, (i + 1) / (float)n); l.Solid(Rect.MinMaxRect(Mathf.Min(u.x, v.x) - 0.28f, Mathf.Min(u.z, v.z) - 0.28f, Mathf.Max(u.x, v.x) + 0.28f, Mathf.Max(u.z, v.z) + 0.28f)); }
                    }
                }
                else if (w.Track) { foreach (int e in new[] { -1, 1 }) for (float s = 0; s < w.Len - 0.5f; s += 10) { var p = w.At(s + 5, out var d); if (!Cut(p + Side(d) * e * half, false, 4)) Dash(s, Mathf.Min(w.Len, s + 10), e * (half - 0.25f), 0.2f); } }
                else if (paved && w.Width >= 6.4f && !(street && l.Id == "zermatt"))
                {
                    float gap = street ? 9 : 12, on = street ? 3 : 4;
                    for (float s = 2; s + on < w.Len; s += gap)
                    {
                        var p = w.At(s, out _); var q = w.At(s + on, out _); float pad = street ? 3.4f : 2.5f;
                        if (!Cut(p, true, pad) && !Cut(q, true, pad)) Dash(s, s + on, 0, 0.14f);
                    }
                    if (!street)
                        foreach (int e in new[] { -1, 1 })
                        {
                            // The edge line, in runs between the side roads.
                            const float step = 5; float run = -1;
                            for (float s = 0; ; s += step)
                            {
                                bool last = s >= w.Len; float at = Mathf.Min(s, w.Len); var p = w.At(at, out var d);
                                bool open = !Cut(p + Side(d) * e * (half - 0.3f), false, 5);
                                if (open && run < 0) run = at;
                                if (run >= 0 && (!open || last)) { float to = open ? at : at - step; if (to > run + 1) Dash(run, to, e * (half - 0.3f), 0.13f); run = -1; }
                                if (last) break;
                            }
                        }
                }

                // The mouth: rounded corners, teeth across your lane and a give-way sign.
                foreach (bool first in new[] { true, false })
                {
                    var o = first ? end0 : end1; if (o == null || street) continue;
                    float s0 = first ? 0 : w.Len; var c = w.At(s0, out var away); if (!first) away = -away;
                    o.Gap(c, out float os); o.At(os, out var along); float u = o.Kind == WayStreet ? 0.02f + o.Lift : 0.075f; const float r = 7;
                    var bed = w.Kind == WayCountry && o.Kind <= WayCountry ? look.Asphalt : w.Kind == WaySnow ? look.Snow : w.Kind == WayGravel ? look.Gravel : look.Asphalt;
                    foreach (int e in new[] { -1, 1 })
                    {
                        var t = along * e; var corner = c + away * (o.Width / 2) + t * half; var mid = corner + t * r + away * r; var k = Of(corner);
                        for (int i = 0; i < 6; i++)
                        {
                            Vector2 A(int j) { float g = j * Mathf.PI / 12; return mid - t * (Mathf.Cos(g) * r) - away * (Mathf.Sin(g) * r); }
                            var pa = W(corner - away * 0.2f - t * 0.2f, u - 0.002f); var pb = W(A(i), u - 0.002f); var pc = W(A(i + 1), u - 0.002f);
                            Vector2 U(Vector3 p) => new Vector2(p.x - l.Origin.x, p.z - l.Origin.y) * 0.25f;
                            if (Vector3.Cross(pb - pa, pc - pa).y > 0) k.Tri(bed, pa, pb, pc, U(pa), U(pb), U(pc)); else k.Tri(bed, pa, pc, pb, U(pa), U(pc), U(pb));
                        }
                    }
                    if (w.Kind != WayCountry) continue;
                    // You come up to the crossing on the right-hand side.
                    var into = -away; var right = Side(into); float back = o.Width / 2 + 1.6f; var stop = c + away * back; var kt = Of(stop); float us = Up(first ? back : w.Len - back) + 0.016f;
                    for (float x = 0.5f; x < half - 0.5f; x += 0.75f)
                    {
                        var a = W(stop + right * x + away * 0.7f, us); var b = W(stop + right * (x + 0.5f) + away * 0.7f, us); var tip = W(stop + right * (x + 0.25f), us);
                        if (Vector3.Cross(b - a, tip - a).y > 0) kt.Tri(look.Line, a, b, tip, Vector2.zero, Vector2.right, Vector2.up); else kt.Tri(look.Line, a, tip, b, Vector2.zero, Vector2.up, Vector2.right);
                    }
                    EuroSignPost(l, W(stop + right * (half + 1.7f) + away * 1, 0), into, 0, "", look);
                }

                // Reflector posts down both sides of a country road.
                if ((w.Kind == WayCountry || w.Kind == WaySnow) && !w.Track)
                    for (float s = 25; s < w.Len - 20; s += 50)
                    {
                        var p = w.At(s, out var d); var n = Side(d);
                        foreach (int e in new[] { -1, 1 })
                        {
                            var q = p + n * e * (half + 1.1f); if (Cut(q, false, 6)) continue;
                            var at = W(q, 0); var k = Of(q); float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg; float tall = w.Kind == WaySnow ? 2.1f : 1;
                            k.Box(w.Kind == WaySnow ? look.Glint : look.Post, at + Vector3.up * tall / 2, new Vector3(0.12f, tall, 0.1f), yaw, 0.5f);
                            k.Box(w.Kind == WaySnow ? look.Post : look.Glint, at + Vector3.up * tall * 0.84f, new Vector3(0.124f, 0.13f, 0.104f), yaw, 0.5f);
                        }
                    }
                if (++done % 8 == 0) yield return null;
            }
        }

        /// A sign on a grey post, facing you as you come along `into` (world x, z).
        /// kind 0 give way, 1 speed limit (text = the number), 2 moose or deer ahead, 3 a direction board, 4 bus stop.
        public static void EuroSignPost(Abroad.Land l, Vector3 at, Vector2 into, int kind, string text, EuroRoadLook look)
        {
            float yaw = Mathf.Atan2(-into.x, -into.y) * Mathf.Rad2Deg; var turn = Quaternion.Euler(0, yaw, 0);   // +z looks back at you
            float wide = kind == 3 ? Mathf.Clamp(text.Length * 0.3f + 0.7f, 2.2f, 6.5f) : 0;
            var red = Shapes.Mat(Shapes.Hex("#C4262E"), 0.35f); var face = Shapes.Mat(Shapes.Hex(look.Yellow ? "#F2C62E" : "#F4F4F0"), 0.35f); var ink = Shapes.Mat(Shapes.Hex("#1A1C20"), 0.2f);
            var board = kind == 3 ? Shapes.Mat(Shapes.Hex(look.Board), 0.35f) : null; var rim = kind == 3 ? Shapes.Mat(Shapes.Hex(look.Ink), 0.35f) : null; var blue = Shapes.Mat(Shapes.Hex("#1F5FA8"), 0.35f);
            EuroThing(l, at, Mathf.Max(1, wide / 2), 3.2f, (k, p) =>
            {
                Vector3 A(float x, float y, float z) => p + turn * new Vector3(x, y, z);
                void Tri(Material m, float size, float y, float z, bool down)
                {
                    // A triangle seen from both sides.
                    float s = down ? -1 : 1; var a = A(-size, y - s * size * 0.55f, z); var b = A(size, y - s * size * 0.55f, z); var c = A(0, y + s * size * 1.1f, z);
                    k.Tri(m, a, b, c, Vector2.zero, Vector2.right, Vector2.up); k.Tri(m, a, c, b, Vector2.zero, Vector2.up, Vector2.right);
                }
                if (kind == 3) { foreach (int e in new[] { -1, 1 }) k.Cyl(look.Pole, A(e * wide * 0.36f, 0, 0), 0.05f, 2.9f, 7); k.Box(rim, A(0, 2.35f, 0.07f), new Vector3(wide, 0.84f, 0.03f), turn, Vector2.one, true, true); k.Box(board, A(0, 2.35f, 0.08f), new Vector3(wide - 0.1f, 0.74f, 0.03f), turn, Vector2.one, true, true); k.Box(look.Pole, A(0, 2.35f, 0.05f), new Vector3(wide - 0.02f, 0.82f, 0.02f), turn, Vector2.one, true, true); return; }
                k.Cyl(look.Pole, p, 0.04f, 2.75f, 7);
                if (kind == 0) { Tri(red, 0.5f, 2.35f, 0.06f, true); Tri(face, 0.34f, 2.36f, 0.075f, true); }
                else if (kind == 1) { k.Tube(red, A(0, 2.3f, 0.05f), A(0, 2.3f, 0.08f), 0.4f, 24); k.Tube(face, A(0, 2.3f, 0.05f), A(0, 2.3f, 0.09f), 0.31f, 24); }
                else if (kind == 2)
                {
                    Tri(red, 0.56f, 2.25f, 0.06f, false); Tri(face, 0.41f, 2.24f, 0.075f, false);
                    // The animal: body, neck, head, legs and antlers.
                    void B(float x, float y, float w, float h, float tilt) => k.Box(ink, A(x, y, 0.085f), new Vector3(w, h, 0.012f), turn * Quaternion.Euler(0, 0, tilt), Vector2.one, true, true);
                    B(0.02f, 2.2f, 0.27f, 0.12f, 0); B(-0.13f, 2.28f, 0.07f, 0.14f, 35); B(-0.19f, 2.33f, 0.12f, 0.055f, -14); foreach (float x in new[] { -0.09f, -0.04f, 0.09f, 0.14f }) B(x, 2.07f, 0.024f, 0.17f, x * 60); B(-0.13f, 2.41f, 0.02f, 0.1f, 24); B(-0.1f, 2.45f, 0.1f, 0.022f, 30);
                }
                else { k.Box(blue, A(0, 2.4f, 0.06f), new Vector3(0.62f, 0.62f, 0.03f), turn, Vector2.one, true, true); k.Box(face, A(0, 2.42f, 0.08f), new Vector3(0.4f, 0.26f, 0.012f), turn, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(ink, A(e * 0.12f, 2.26f, 0.07f), A(e * 0.12f, 2.26f, 0.09f), 0.05f, 10); k.Box(look.Pole, A(0, 1.5f, 0.05f), new Vector3(0.34f, 0.5f, 0.04f), turn, Vector2.one, true, true); }
            });
            if (kind == 1 || kind == 3)
            {
                var holder = new GameObject("Sign " + text).transform; holder.SetParent(l.Tile(at), false); holder.position = at + turn * new Vector3(0, kind == 3 ? 2.35f : 2.3f, 0.105f);
                Jet.Letters(holder, Vector3.zero, yaw, text, kind == 3 ? look.Ink : "#1A1C20", kind == 3 ? wide - 0.3f : 0.6f, kind == 3 ? 0.52f : 0.4f);
            }
            l.Solid(new Rect(at.x - 0.15f, at.z - 0.15f, 0.3f, 0.3f));
        }

        /// Wooden poles with two sagging wires beside a road.
        public static void EuroWires(Abroad.Land l, Abroad.Way w, float off, float from, float to, Func<float, float, Kit> K, Func<float, float, float> Height, EuroRoadLook look)
        {
            Vector3 last = Vector3.zero; Vector2 lastSide = Vector2.zero; bool any = false;
            for (float s = from; s <= Mathf.Min(to, w.Len); s += 42)
            {
                var c = w.At(s, out var d); var n = new Vector2(d.y, -d.x); var q = c + n * off; float x = q.x - l.Origin.x, z = q.y - l.Origin.y;
                if (l.OnWater(q) || l.NearWay(q, 1.2f) != null || l.Hit(q)) { any = false; continue; }
                var at = new Vector3(q.x, Height(x, z), q.y); var k = K(x, z);
                k.Cyl(look.Pole, at - Vector3.up * 0.3f, 0.15f, 8.6f, 7, true, 0.5f, 0.1f);
                var arm = new Vector3(n.x, 0, n.y); k.Box(look.Pole, at + Vector3.up * 7.7f, new Vector3(0.12f, 0.12f, 1.7f), Quaternion.LookRotation(arm), Vector2.one, true, true);
                foreach (int e in new[] { -1, 1 }) k.Cyl(look.Post, at + arm * e * 0.72f + Vector3.up * 7.76f, 0.06f, 0.17f, 6);
                l.Solid(new Rect(q.x - 0.2f, q.y - 0.2f, 0.4f, 0.4f));
                if (any)
                    foreach (int e in new[] { -1, 1 })
                    {
                        var a = last + new Vector3(lastSide.x, 0, lastSide.y) * e * 0.72f + Vector3.up * 7.9f; var b = at + arm * e * 0.72f + Vector3.up * 7.9f;
                        Vector3 Sag(float t) => Vector3.Lerp(a, b, t) - Vector3.up * (4 * t * (1 - t) * 0.9f);
                        for (int i = 0; i < 5; i++) k.Tube(look.Wire, Sag(i / 5f), Sag((i + 1) / 5f), 0.022f, 3, false);
                    }
                last = at; lastSide = n; any = true;
            }
        }
    }
}
