using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public partial class Town
    {
        public static partial class Fit
        {
            /// The outside of a room that stands in the open, like the buildings at Camp Ironwood: painted block walls with
            /// real windows and a doorway you see through, corner posts, a stoop, and a metal roof with its gutters.
            /// RoomSkin shows it while you're outside.
            public static GameObject Barrack(Transform root, float w, float d, RoomLook s, List<Gap> gaps, string sign, float door)
            {
                const float T = 0.14f; float H = s.H, eave = H + 0.12f;
                var k = new Kit { Chart = true };
                Material wall = Finish("plaster", s.WallHex), low = Finish("concrete", s.DadoHex), trim = Pt(s.Trim, 0.4f), block = Finish("concrete", "#8E8C82"), metal = Finish("corrugated", "#5F6B4C"), steel = Pt("#7D8478", 0.6f), glass = Pt("#9FB6BE", 0.92f);
                for (int side = 0; side < 4; side++)
                {
                    // The wall from outside: x along it, y up, you on the -z side.
                    var p = side == 0 ? new Pen(k, w, d + T, 180) : side == 1 ? new Pen(k, 0, -T) : side == 2 ? new Pen(k, -T, d, 90) : new Pen(k, w + T, 0, 270);
                    float len = side < 2 ? w : d; var holes = new List<Rect>(); var open = new List<Gap>();
                    foreach (var g in gaps) if (g.Side == side) { float c = side == 0 ? w - g.At : side == 2 ? d - g.At : g.At; holes.Add(Rect.MinMaxRect(c - g.W / 2, g.Y0, c + g.W / 2, g.Y1)); open.Add(g); }
                    var sorted = new List<Rect>(holes); sorted.Sort((a, b) => a.xMin.CompareTo(b.xMin));
                    foreach (var r in Solid(len, 0.3f, 1.05f, sorted)) Sheet(p, low, r.xMin, r.xMax, r.yMin, r.yMax);
                    foreach (var r in Solid(len, 1.05f, eave, sorted)) Sheet(p, wall, r.xMin, r.xMax, r.yMin, r.yMax);
                    foreach (var r in Solid(len, 0, 0.3f, sorted)) p.Box(block, r.center.x, 0.15f, 0.03f, r.width, 0.3f, 0.16f);
                    foreach (var r in Solid(len, 1.02f, 1.09f, sorted)) if (r.height > 0.05f) p.Box(trim, r.center.x, 1.055f, -0.01f, r.width, 0.05f, 0.04f, true);
                    foreach (int e in new[] { 0, 1 }) p.Box(trim, e * len + (e == 0 ? -1 : 1) * (T / 2 - 0.04f), eave / 2, T / 2 - 0.05f, T + 0.1f, eave, T + 0.02f);
                    // Pilasters between the windows on the long runs.
                    for (int i = 0; i < open.Count; i++)
                    {
                        var r = holes[i]; float cx = r.center.x, x0 = r.xMin, x1 = r.xMax, y0 = r.yMin, y1 = r.yMax;
                        // The depth of the wall, seen through the opening.
                        foreach (int e in new[] { -1, 1 }) p.Box(trim, cx + e * (r.width / 2 + 0.03f), (y0 + y1) / 2, 0.055f, 0.1f, y1 - y0 + 0.12f, 0.17f, true);
                        p.Box(trim, cx, y1 + 0.03f, 0.055f, r.width + 0.16f, 0.1f, 0.17f, true);
                        if (!open[i].Window) continue;
                        p.Box(block, cx, y0 - 0.04f, 0.01f, r.width + 0.26f, 0.08f, 0.26f, true);
                        p.Box(trim, cx, (y0 + y1) / 2, 0.06f, 0.05f, y1 - y0, 0.04f, true); p.Box(trim, cx, y0 + (y1 - y0) * 0.52f, 0.06f, r.width, 0.05f, 0.04f, true);
                        // A blind half down, and a sheen along the glass under it.
                        p.Box(Pt("#D8D2BE", 0.15f), cx, y1 - 0.17f, 0.1f, r.width - 0.02f, 0.34f, 0.01f, true); for (int n = 0; n < 6; n++) p.Box(Pt("#B9B29C", 0.15f), cx, y1 - 0.03f - n * 0.056f, 0.092f, r.width - 0.02f, 0.008f, 0.01f, true);
                        p.Box(glass, x0 + 0.1f, y0 + 0.28f, 0.085f, 0.03f, 0.42f, 0.004f, true); p.Box(glass, x0 + 0.17f, y0 + 0.24f, 0.085f, 0.015f, 0.3f, 0.004f, true);
                    }
                    if (side < 2) continue;
                    // The gable ends, with a louvered vent.
                    float rise = 1.15f, mid = len / 2; k.Tri(wall, p.P(-T, eave, 0), p.P(mid, eave + rise, 0), p.P(len + T, eave, 0), new Vector2(0, 0), new Vector2(mid, rise) * 0.5f, new Vector2(len, 0) * 0.5f);
                    p.Box(trim, mid, eave + 0.45f, -0.01f, 0.7f, 0.5f, 0.05f, true); for (int n = 0; n < 6; n++) p.Box(steel, mid, eave + 0.26f + n * 0.075f, -0.045f, 0.58f, 0.03f, 0.05f, true);
                    p.Box(steel, len - 0.45f, 1.6f, -0.06f, 0.32f, 0.5f, 0.14f, true); p.Tube(steel, V(len - 0.45f, 1.85f, -0.05f), V(len - 0.45f, eave, -0.05f), 0.02f);      // meter box
                }
                // The roof: two slopes of ribbed metal along x, with a ridge cap, fascia, gutters and downpipes.
                float over = 0.4f, half = d / 2 + T + over, up = 1.15f * half / (d / 2 + T), y = eave + 1.15f + 0.05f; float xa = -T - over, xb = w + T + over;
                foreach (int e in new[] { -1, 1 }) foreach (float lift in new[] { 0f, -0.06f })
                    {
                        Vector3 a = V(xa, y - up + lift, d / 2 + e * half), b = V(xa, y + lift, d / 2), c = V(xb, y + lift, d / 2), f = V(xb, y - up + lift, d / 2 + e * half); float run = Mathf.Sqrt(half * half + up * up);
                        Vector2 ua = new Vector2(xa, 0) * 0.5f, ub = new Vector2(xa, run) * 0.5f, uc = new Vector2(xb, run) * 0.5f, uf = new Vector2(xb, 0) * 0.5f;
                        if ((e < 0) == (lift == 0)) k.Quad(lift == 0 ? metal : trim, a, b, c, f, ua, ub, uc, uf); else k.Quad(lift == 0 ? metal : trim, f, c, b, a, uf, uc, ub, ua);
                    }
                k.Tube(steel, V(xa, y + 0.02f, d / 2), V(xb, y + 0.02f, d / 2), 0.07f, 8);
                foreach (int e in new[] { -1, 1 })
                {
                    float z = d / 2 + e * half; k.Box(trim, V((xa + xb) / 2, y - up - 0.05f, z), V(xb - xa, 0.16f, 0.04f), 0, 0.5f, true, true); k.Tube(steel, V(xa, y - up - 0.03f, z + e * 0.07f), V(xb, y - up - 0.03f, z + e * 0.07f), 0.06f, 8);
                    foreach (float x in new[] { 0.12f, w - 0.12f }) { float zw = e < 0 ? -T - 0.05f : d + T + 0.05f; k.Tube(steel, V(x, y - up - 0.05f, z), V(x, y - up - 0.3f, zw), 0.035f); k.Tube(steel, V(x, y - up - 0.3f, zw), V(x, 0.12f, zw), 0.035f); }
                    foreach (float x in new[] { xa, xb }) k.Tube(trim, V(x, y - 0.03f, d / 2), V(x, y - up - 0.03f, z), 0.05f, 4);
                }
                // The way in: a stoop, a small canopy on brackets and a caged lamp.
                var o = new Pen(k, door, -T); float dw = 1.6f;
                o.Box(block, 0, 0.02f, -0.45f, dw + 0.8f, 0.04f, 0.9f); o.Box(Pt("#2B2A26", 0.1f), 0, 0.045f, -0.4f, 1.1f, 0.02f, 0.6f);
                o.Box(metal, 0, 2.62f, -0.42f, dw + 0.6f, 0.05f, 0.86f, true); o.Box(trim, 0, 2.6f, -0.86f, dw + 0.6f, 0.1f, 0.03f, true);
                foreach (int e in new[] { -1, 1 }) o.Tube(steel, V(e * (dw / 2 + 0.2f), 2.2f, -0.01f), V(e * (dw / 2 + 0.2f), 2.58f, -0.8f), 0.02f);
                o.Box(steel, dw / 2 + 0.32f, 1.95f, -0.05f, 0.12f, 0.2f, 0.1f, true); o.Ball(Shapes.Glow(Shapes.Hex("#FFE9B8")), dw / 2 + 0.32f, 1.86f, -0.13f, 0.06f);
                var go = k.Build(root, "Outside of " + sign, true, true);
                Town.Sign(root.TransformPoint(V(door, 2.92f, -T - 0.08f)), 180, sign, "#3E4A2E", Mathf.Min(w - 1.2f, 4.6f), 0.42f, go.transform);
                return go;
            }
        }
    }
}
