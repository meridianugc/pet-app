using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where the pier stops: the sign that ends Route 66, a compass laid into the boards, the bait hut, the harbor's flags,
    /// a table for cleaning the catch, crab pots, and palms in tubs.
    public partial class Town
    {
        IEnumerator PierEndSteps()
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(-13, West.PierTip, 16, -262)); var white = Pt("#F6F4EE", 0.4f); var black = Pt("#1D2026", 0.35f); var blue = Pt("#1F5FA8", 0.45f); var wood = Sf("timber", "#A5835A"); var old = Sf("timber", "#7A6650"); var steel = Pt("#C9CDD0", 0.75f); var brass = Pt("#C9A24B", 0.7f); var o = Vector2.zero;
            // The end of the trail, both ways round.
            {
                var at = V(0, 0.03f, -271); k.Block(wood, at, V(1.5f, 0.45f, 1.0f)); k.Block(black, at, V(0.16f, 5.3f, 0.16f)); Solids.Add(new Rect(-0.8f, -271.55f, 1.6f, 1.1f)); k.Dome(brass, at + V(0, 5.3f, 0), 0.13f, 0.16f, 12, 4); Tag(4.75f, 2.5f, 0.62f); Tag(2.0f, 2.3f, 0.52f);
                void Tag(float y, float w, float h) { k.Box(white, at + V(0, y, 0), V(w + 0.12f, h + 0.12f, 0.2f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) Sign(at + V(0, y, e * 0.13f), e > 0 ? 0 : 180, y > 3 ? "SANTA MONICA" : "END OF THE TRAIL", "#1D2026", w, h, root); }
                // The highway shield: round shoulders, a point at the foot.
                var edge = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; edge.Add(new Vector2(Mathf.Lerp(-0.62f, 0.62f, t), 0.62f + 0.12f * Mathf.Sin(t * Mathf.PI * 2 + Mathf.PI / 2) - 0.06f)); } for (int i = 0; i <= 9; i++) { float t = i / 9f; edge.Add(new Vector2(0.62f + 0.2f * Mathf.Sin(t * Mathf.PI) - 0.62f * t * t, 0.5f - 1.35f * t)); } for (int i = 1; i <= 9; i++) { float t = 1 - i / 9f; edge.Add(new Vector2(-(0.62f + 0.2f * Mathf.Sin(t * Mathf.PI) - 0.62f * t * t), 0.5f - 1.35f * t)); }
                foreach (int e in new[] { -1, 1 }) for (int l = 0; l < 2; l++) for (int i = 0; i < edge.Count; i++) { Vector2 a = edge[i] * (l == 0 ? 1.12f : 1), b = edge[(i + 1) % edge.Count] * (l == 0 ? 1.12f : 1); float z = e * (0.11f + l * 0.012f); var c = at + V(0, 3.45f, z); var m = l == 0 ? white : black; Vector3 p = at + V(a.x, 3.45f + a.y, z), q = at + V(b.x, 3.45f + b.y, z); if (e > 0) { k.Tri(m, c, q, p, o, o, o); k.Tri(m, c, p, q, o, o, o); } else { k.Tri(m, c, p, q, o, o, o); k.Tri(m, c, q, p, o, o, o); } }
                foreach (int e in new[] { -1, 1 }) { Letters(at + V(0, 3.36f, e * 0.14f), e > 0 ? 0 : 180, "66", 0.95f, 0.75f); Letters(at + V(0, 3.88f, e * 0.14f), e > 0 ? 0 : 180, "ROUTE", 0.85f, 0.24f); }
                void Letters(Vector3 p, float yaw, string text, float w, float h) => Sign(p, yaw, text, "#1D2026", w, h, root);
            }
            yield return null;
            // A compass in the boards, the way out to sea marked.
            {
                var c = V(0, 0.042f, -288); void Ring(Material m, float r0, float r1, float y) { for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20, b = a + Mathf.PI / 20; Vector3 P(float t, float r) => c + V(Mathf.Cos(t) * r, y, Mathf.Sin(t) * r); k.Quad(m, P(a, r0), P(b, r0), P(b, r1), P(a, r1), o, o, o, o); } } Ring(old, 0.01f, 3.6f, 0); Ring(brass, 3.35f, 3.5f, 0.006f); Ring(brass, 1.2f, 1.28f, 0.006f);
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, len = i % 4 == 0 ? 3.2f : i % 2 == 0 ? 2.3f : 1.5f, h = Mathf.PI / (i % 4 == 0 ? 11 : 15); Vector3 P(float t, float r) => c + V(Mathf.Sin(t) * r, 0.012f + (i % 4 == 0 ? 0.008f : i % 2 == 0 ? 0.004f : 0), Mathf.Cos(t) * r); float near = 0.62f; k.Tri(i % 4 == 0 ? blue : Pt("#2FA3A8", 0.45f), c + Vector3.up * 0.02f, P(a - h, near), P(a, len), o, o, o); k.Tri(white, c + Vector3.up * 0.02f, P(a, len), P(a + h, near), o, o, o); }
            }
            // Bait and tackle, its counter toward the middle.
            {
                var r = Rect.MinMaxRect(9, -309.4f, 14.6f, -299); const float high = 3.6f; var c = V(r.center.x, 0, r.center.y); k.Block(white, c, V(r.width, high, r.height)); Solids.Add(r); for (float y = 0.3f; y < high; y += 0.3f) k.Box(Pt("#E4E3DB", 0.3f), c + Vector3.up * y, V(r.width + 0.03f, 0.02f, r.height + 0.03f), 0, 0.5f, true, true); foreach (float y in new[] { 0f, high - 0.2f }) k.Block(blue, c + Vector3.up * y, V(r.width + 0.12f, 0.22f, r.height + 0.12f)); k.Hip(Sf("shingle", "#5E6A6C"), V(c.x, high, c.z), r.width + 1, r.height + 1, 1.9f, 0, 0.4f);
                PierHut(k, fronts, r, Vector3.zero, true, -1); Sign(V(r.xMin - 0.12f, high - 0.55f, r.center.y), 270, "BAIT & TACKLE", "#1F5FA8", 4.6f, 0.6f, root); foreach (float z in new[] { r.yMin, r.yMax }) { float e = z < c.z ? -1 : 1; k.Box(blue, V(c.x, 1.75f, z + e * 0.03f), V(2.3f, 1.55f, 0.06f), 0, 0.5f, true, true); k.Box(FarPane, V(c.x, 1.75f, z + e * 0.06f), V(2.05f, 1.3f, 0.04f), 0, 0.5f, true, true); }
                // A catch board and a marlin over the land end.
                var fish = Pt("#2F6E9C", 0.6f); var belly = Pt("#DDE6EA", 0.5f); var f = V(c.x, 3.05f, r.yMax + 0.16f); k.Tube(fish, f + V(-1.2f, 0, 0), f + V(0.1f, 0.05f, 0), 0.07f, 10, true, 0.2f); k.Tube(fish, f + V(0.1f, 0.05f, 0), f + V(0.95f, 0.02f, 0), 0.2f, 10, true, 0.12f); k.Tube(belly, f + V(0.95f, 0.02f, 0), f + V(1.7f, 0.06f, 0), 0.05f, 7, true, 0.008f); foreach (int e in new[] { -1, 1 }) k.Tube(fish, f + V(-1.15f, 0, 0), f + V(-1.6f, e * 0.42f, 0), 0.05f, 6, true, 0.02f); k.Tube(fish, f + V(0.45f, 0.15f, 0), f + V(0.1f, 0.5f, 0), 0.05f, 6, true, 0.015f);
            }
            yield return null;
            // Where the catch is cleaned: a steel table with a tap, a scale, and a gull's idea of a buffet.
            {
                var p = PenAt(k, V(-4, 0.03f, -309.6f)); p.Box(steel, 0, 0.92f, 0, 3.0f, 0.06f, 0.9f); p.Box(steel, 0, 1.12f, -0.43f, 3.0f, 0.36f, 0.04f); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -0.35f, 0.35f }) p.Box(steel, e * 1.38f, 0.46f, z, 0.07f, 0.92f, 0.07f); p.Box(Pt("#EDE7D8", 0.3f), -0.7f, 0.965f, 0.05f, 0.9f, 0.03f, 0.55f); p.Tube(steel, V(0.6f, 0.95f, -0.32f), V(0.6f, 1.35f, -0.32f), 0.025f, 7); p.Tube(steel, V(0.6f, 1.35f, -0.32f), V(0.6f, 1.28f, -0.05f), 0.025f, 7); Solids.Add(new Rect(-5.55f, -310.1f, 3.1f, 1.0f));
                fronts.Details.Add(d => { var q = PenAt(d, V(-4, 0.03f, -309.6f)); for (int i = 0; i < 3; i++) { float x = -0.95f + i * 0.26f; d.Tube(Pt(i == 1 ? "#8FA3AD" : "#6E8794", 0.7f), q.P(x, 1.01f, -0.12f), q.P(x + 0.03f, 1.01f, 0.18f), 0.045f, 8, true, 0.03f); d.Tube(Pt("#6E8794", 0.7f), q.P(x, 1.01f, -0.12f), q.P(x, 1.01f, -0.22f), 0.012f, 5, true, 0.05f); } q.Box(Pt("#C8452F", 0.4f), -0.35f, 0.99f, 0.12f, 0.03f, 0.02f, 0.13f); q.Box(steel, -0.35f, 0.99f, -0.04f, 0.03f, 0.006f, 0.2f); q.Cyl(Pt("#F2B91D", 0.4f), 1.15f, 0, 0.1f, 0.17f, 0.36f, 14); });
            }
            // Crab pots and coiled rope by the hut, life rings on posts, tubs with a palm in each, two flags at the tip.
            fronts.Details.Add(d =>
            {
                for (int i = 0; i < 5; i++) { var a = V(8.0f - i % 3 * 0.1f, 0.03f + i / 3 * 0.44f, -297.6f + i % 3 * 0.86f + i / 3 * 0.4f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) d.Box(old, a + V(e * 0.36f, 0.2f, f * 0.36f), V(0.04f, 0.4f, 0.04f)); foreach (float y in new[] { 0.02f, 0.4f }) { foreach (int e in new[] { -1, 1 }) { d.Box(old, a + V(e * 0.36f, y, 0), V(0.04f, 0.04f, 0.76f)); d.Box(old, a + V(0, y, e * 0.36f), V(0.76f, 0.04f, 0.04f)); } } for (int j = 0; j < 5; j++) { d.Box(Pt("#3F6B4A", 0.3f), a + V(-0.3f + j * 0.15f, 0.4f, 0), V(0.012f, 0.012f, 0.72f)); d.Box(Pt("#3F6B4A", 0.3f), a + V(0, 0.4f, -0.3f + j * 0.15f), V(0.72f, 0.012f, 0.012f)); } }
                for (int i = 0; i < 4; i++) d.Cyl(Sf("weave", "#D9C79E"), V(6.6f, 0.03f + i * 0.06f, -308.8f), 0.36f - i * 0.03f, 0.055f, 18);
            });
            Solids.Add(Rect.MinMaxRect(7.4f, -298.1f, 8.4f, -295.4f));
            foreach (float x in new[] { -11.5f, 7 }) { k.Block(white, V(x, 0.03f, -310.6f), V(0.14f, 1.75f, 0.14f)); var c = V(x, 1.45f, -310.48f); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; k.Tube(i / 2 % 2 == 0 ? Pt("#E2463F", 0.45f) : white, c + V(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.3f, c + V(Mathf.Cos(b), Mathf.Sin(b), 0) * 0.3f, 0.07f, 7, false); } }
            foreach (var at in new[] { V(-8.4f, 0.03f, -268), V(8.4f, 0.03f, -268), V(-8.4f, 0.03f, -283), V(8.4f, 0.03f, -283) }) { k.Cyl(wood, at, 0.62f, 0.7f, 14, true, 0.5f, 0.74f); foreach (float y in new[] { 0.14f, 0.52f }) k.Cyl(black, at + V(0, y, 0), 0.68f, 0.05f, 14, false, 0.5f, 0.69f); Solids.Add(new Rect(at.x - 0.7f, at.z - 0.7f, 1.4f, 1.4f)); Palm(at + V(0, 0.5f, 0), 4.6f); }
            for (int i = 0; i < 2; i++) { var at = V(-2 + i * 4, 0.03f, -311.2f); k.Cyl(white, at, 0.07f, 8.6f, 10, true, 0.5f, 0.045f); k.Dome(brass, at + V(0, 8.6f, 0), 0.09f, 0.1f, 10, 3); FlagOn(k, at + V(0, 8.3f, 0), Vector3.right, i == 0 ? "#1F5FA8" : "#E2463F"); Solids.Add(new Rect(at.x - 0.15f, at.z - 0.15f, 0.3f, 0.3f)); }
            var close = CloseFrontsSteps(fronts, k, lit, "Pier end"); while (close.MoveNext()) yield return null;
        }
    }
}
