using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The room itself: a floor, walls with paneling, skirting and moldings, windows you can see a
    /// street or a garden through, a real ceiling and the lamps that hang from it.
    public partial class Town
    {
        /// How a room is finished. Surfaces are names from Surf; colors are what you want to see.
        public class RoomLook
        {
            public string Floor = "planks", FloorHex = "#8E6A48"; public float FloorZoom = 1;
            public string Wall = "plaster", WallHex = "#E6DDCD";
            public string Back, BackHex;                       // a feature wall at the back
            public string Dado = "panel", DadoHex = "#D8CDB8"; public float DadoH = 1.0f;   // panel, boards, tile, paint, or null for none
            public string Trim = "#EFE8DA", Frame = "#2B3134";
            public string Ceil = "plaster", CeilHex = "#F1ECE0"; public float H = 3.5f;     // plaster, grid, beams, truss
            public string Lamp = "dome", LampHex = "#2E3B34"; public string Glow = "#FFE6BE", Light = "#FFDDAE"; public float Power = 2.4f;
            public string View = "street";                     // street, garden, or null for no windows to the outside
            public bool BareLeft, BareRight, LiftLeft;                   // no prints on that wall
            public bool Shop = true;                           // big shop windows at the front, or sash windows at home
            public float[] FrontAt, RightAt, LeftAt, BackAt;   // window middles; null for the usual ones
            public Decor Decor = new Decor();
        }

        /// A gap in a wall: 0 back, 1 front, 2 left, 3 right. At is along the room (x or z).
        public struct Gap { public int Side; public float At, W, Y0, Y1; public bool Window; }

        public static partial class Fit
        {
            static Material Finish(string set, string hex, float zoom = 1) => Sf(set, hex, zoom);

            /// The wall's own space: x along it, y up, the room on the -z side.
            static Pen WallPen(Kit k, int side, float w, float d) => side == 0 ? new Pen(k, 0, d) : side == 1 ? new Pen(k, w, 0, 180) : side == 2 ? new Pen(k, 0, 0, 270) : new Pen(k, w, d, 90);
            static float Along(int side, float at, float w, float d) => side == 1 ? w - at : side == 3 ? d - at : at;

            static void Sheet(Pen p, Material m, float x0, float x1, float y0, float y1, float z = 0)
            {
                if (x1 - x0 < 0.002f || y1 - y0 < 0.002f) return;
                Vector2 U(float a, float b) => new Vector2(a, b) * 0.5f;
                p.K.Quad(m, p.P(x0, y0, z), p.P(x0, y1, z), p.P(x1, y1, z), p.P(x1, y0, z), U(x0, y0), U(x0, y1), U(x1, y1), U(x1, y0));
            }

            /// The solid parts of a wall between two heights, with the gaps left out.
            static List<Rect> Solid(float len, float y0, float y1, List<Rect> gaps)
            {
                var list = new List<Rect>(); float x = 0;
                void Add(float a, float b, float c, float d) { if (b - a > 0.002f && d - c > 0.002f) list.Add(Rect.MinMaxRect(a, c, b, d)); }
                foreach (var g in gaps)
                {
                    Add(x, g.xMin, y0, y1); Add(g.xMin, g.xMax, y0, Mathf.Min(y1, g.yMin)); Add(g.xMin, g.xMax, Mathf.Max(y0, g.yMax), y1); x = g.xMax;
                }
                Add(x, len, y0, y1);
                return list;
            }

            static void Side(Kit k, int side, float w, float d, RoomLook s, List<Gap> all)
            {
                var p = WallPen(k, side, w, d); float len = side < 2 ? w : d, H = s.H;
                var gaps = new List<Rect>(); var open = new List<Gap>();
                foreach (var g in all) if (g.Side == side) { float c = Along(side, g.At, w, d); gaps.Add(Rect.MinMaxRect(c - g.W / 2, g.Y0, c + g.W / 2, g.Y1)); open.Add(g); }
                gaps.Sort((a, b) => a.xMin.CompareTo(b.xMin));
                var trim = Pt(s.Trim, 0.4f); bool feature = side == 0 && s.Back != null;
                var wall = feature ? Finish(s.Back, s.BackHex) : Finish(s.Wall, s.WallHex);
                float dado = s.Dado == null || feature ? 0 : s.DadoH;
                foreach (var r in Solid(len, dado, H, gaps)) Sheet(p, wall, r.xMin, r.xMax, r.yMin, r.yMax);
                if (dado > 0)
                {
                    var m = s.Dado == "tile" ? Finish("tile", s.DadoHex, 1.4f) : s.Dado == "boards" ? Finish("timber", s.DadoHex) : Pt(s.DadoHex, 0.4f);
                    foreach (var r in Solid(len, 0, dado, gaps))
                    {
                        Sheet(p, m, r.xMin, r.xMax, r.yMin, r.yMax, -0.012f);
                        if (r.height < 0.3f || s.Dado == "tile" || s.Dado == "paint") continue;
                        if (s.Dado == "boards") { var gap = Pt("#2A1F18", 0.1f); for (float x = Mathf.Ceil(r.xMin / 0.14f) * 0.14f; x < r.xMax; x += 0.14f) Sheet(p, gap, x - 0.004f, x + 0.004f, r.yMin + 0.12f, r.yMax, -0.0135f); }
                        else
                        {
                            int n = Mathf.Max(1, Mathf.RoundToInt(r.width / 0.7f)); float pw = r.width / n, top = r.yMax - 0.09f, low = r.yMin + 0.2f;
                            for (int i = 0; i < n; i++)
                            {
                                float x = r.xMin + pw * (i + 0.5f); if (pw < 0.24f || top - low < 0.15f) continue;
                                foreach (int e in new[] { -1, 1 }) { p.Box(m, x + e * (pw / 2 - 0.075f), (top + low) / 2, -0.018f, 0.022f, top - low, 0.016f, true); p.Box(m, x, (top + low) / 2 + e * (top - low) / 2, -0.018f, pw - 0.13f, 0.022f, 0.016f, true); }
                            }
                        }
                    }
                    foreach (var r in Solid(len, dado - 0.01f, dado + 0.05f, gaps)) { if (r.height < 0.05f) continue; p.Box(s.Dado == "boards" ? m : trim, r.center.x, dado + 0.015f, -0.022f, r.width, 0.05f, 0.044f, true); p.Box(s.Dado == "boards" ? m : trim, r.center.x, dado - 0.02f, -0.014f, r.width, 0.025f, 0.028f, true); }
                }
                var foot = s.Dado == "boards" ? Finish("timber", s.DadoHex) : trim;
                foreach (var r in Solid(len, 0, 0.13f, gaps)) if (r.height > 0.12f) { p.Box(foot, r.center.x, 0.06f, -0.016f, r.width, 0.12f, 0.032f); p.Box(foot, r.center.x, 0.127f, -0.011f, r.width, 0.014f, 0.022f); }
                if (s.Ceil != "truss") foreach (var (cy, cz, ch) in new[] { (H - 0.03f, 0.05f, 0.06f), (H - 0.085f, 0.032f, 0.05f), (H - 0.125f, 0.018f, 0.03f) }) p.Box(trim, len / 2, cy, -cz, len, ch, cz * 2, true);
                foreach (var g in open) Opening(p, Along(side, g.At, w, d), g, s, trim);
            }

            /// The lining, casing, sash and glass of a gap.
            static void Opening(Pen p, float x, Gap g, RoomLook s, Material trim)
            {
                const float deep = 0.2f; float x0 = x - g.W / 2, x1 = x + g.W / 2, y0 = g.Y0, y1 = g.Y1; var frame = Pt(s.Frame, 0.5f);
                void Lining(Vector3 a, Vector3 b, Vector3 o) => Face4(p.K, trim, p.P(a.x, a.y, 0), p.P(b.x, b.y, 0), p.P(b.x, b.y, deep), p.P(a.x, a.y, deep), p.Turn * o);
                Lining(V(x0, y0, 0), V(x0, y1, 0), Vector3.right); Lining(V(x1, y0, 0), V(x1, y1, 0), Vector3.left); Lining(V(x0, y1, 0), V(x1, y1, 0), Vector3.down); if (g.Window) Lining(V(x0, y0, 0), V(x1, y0, 0), Vector3.up);
                foreach (int e in new[] { -1, 1 }) p.Box(trim, x + e * (g.W / 2 + 0.045f), (y0 + y1) / 2, -0.016f, 0.09f, y1 - y0, 0.032f, true);
                p.Box(trim, x, y1 + 0.055f, -0.02f, g.W + 0.22f, 0.11f, 0.04f, true); p.Box(trim, x, y1 + 0.12f, -0.03f, g.W + 0.28f, 0.03f, 0.06f, true);
                if (!g.Window) return;
                p.Box(trim, x, y0 - 0.015f, -0.045f, g.W + 0.26f, 0.035f, 0.13f, true); p.Box(trim, x, y0 - 0.07f, -0.014f, g.W + 0.18f, 0.08f, 0.028f, true);
                float z = deep - 0.05f; foreach (int e in new[] { -1, 1 }) { p.Box(frame, x + e * (g.W / 2 - 0.025f), (y0 + y1) / 2, z, 0.05f, y1 - y0, 0.05f); p.Box(frame, x, (y0 + y1) / 2 + e * ((y1 - y0) / 2 - 0.025f), z, g.W, 0.05f, 0.05f, true); }
                int n = Mathf.Max(1, Mathf.RoundToInt(g.W / (s.Shop ? 1.3f : 0.62f))); for (int i = 1; i < n; i++) p.Box(frame, x0 + g.W * i / n, (y0 + y1) / 2, z, 0.035f, y1 - y0, 0.04f);
                float bar = s.Shop ? y1 - 0.5f : (y0 + y1) / 2; p.Box(frame, x, bar, z, g.W, 0.04f, 0.045f, true);
                Sheet(p, Pane, x0, x1, y0, y1, z + 0.01f);
                if (s.Shop) return;
                // Curtains on a rod, gathered to each side.
                var c = Cloth(s.Decor.Accent); p.Tube(Brass, V(x0 - 0.22f, y1 + 0.18f, -0.1f), V(x1 + 0.22f, y1 + 0.18f, -0.1f), 0.012f, 8);
                foreach (int e in new[] { -1, 1 }) { p.Ball(Brass, x + e * (g.W / 2 + 0.24f), y1 + 0.165f, -0.1f, 0.025f, 8); for (int i = 0; i < 6; i++) { float cx = x + e * (g.W / 2 + 0.15f - i * 0.055f); p.Box(c, cx, (y1 + 0.17f + 0.2f) / 2 + 0.0f, -0.09f - (i % 2) * 0.028f, 0.06f, y1 + 0.17f - 0.2f, 0.022f); } }
            }

            // ---------- The ceiling ----------

            static void Ceiling(Kit k, float w, float d, RoomLook s)
            {
                float H = s.H; var m = s.Ceil == "truss" ? Finish("corrugated", s.CeilHex) : Finish("plaster", s.CeilHex);
                k.Quad(m, V(0, H, 0), V(w, H, 0), V(w, H, d), V(0, H, d), Vector2.zero, new Vector2(w, 0) * 0.5f, new Vector2(w, d) * 0.5f, new Vector2(0, d) * 0.5f);
                var steel = Pt("#C9CDD0", 0.55f); var dark = Pt("#2B2E33", 0.4f);
                void Vent(float x, float z) { k.Box(Pt("#E4E6E4", 0.4f), V(x, H - 0.012f, z), V(0.58f, 0.02f, 0.58f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(dark, V(x, H - 0.024f, z - 0.2f + i * 0.08f), V(0.46f, 0.006f, 0.025f), 0, 0.5f, true, true); }
                void Smoke(float x, float z) { k.Cyl(Pt("#F1F1EC", 0.4f), V(x, H - 0.045f, z), 0.045f, 0.045f, 16, false, 0.5f, 0.06f); k.Tube(Pt("#F1F1EC", 0.4f), V(x, H - 0.046f, z), V(x, H - 0.044f, z), 0.045f, 16); k.Dome(Shapes.Glow(Shapes.Hex("#E2463A")), V(x + 0.025f, H - 0.05f, z), 0.006f, 0.006f, 6, 2); }
                switch (s.Ceil)
                {
                    case "grid":
                        var bar = Pt("#D5D8D6", 0.4f); for (float x = 0.6f; x < w; x += 0.6f) k.Box(bar, V(x, H - 0.004f, d / 2), V(0.022f, 0.012f, d), 0, 0.5f, false, true); for (float z = 0.6f; z < d; z += 0.6f) k.Box(bar, V(w / 2, H - 0.004f, z), V(w, 0.012f, 0.022f), 0, 0.5f, false, true);
                        for (float x = 2.7f; x < w; x += 6) for (float z = 3.3f; z < d; z += 5.4f) Vent(x, z);
                        for (float x = 4.5f; x < w; x += 4.8f) for (float z = 2.1f; z < d; z += 4.2f) { k.Tube(steel, V(x, H, z), V(x, H - 0.05f, z), 0.012f, 8); k.Cyl(steel, V(x, H - 0.055f, z), 0.03f, 0.006f, 10); }
                        break;
                    case "beams":
                        var wood = Finish("timber", s.Decor.Wood); int n = Mathf.Max(2, Mathf.RoundToInt(w / 2.6f));
                        for (int i = 0; i <= n; i++) { float x = Mathf.Clamp(w * i / n, 0.09f, w - 0.09f); k.Box(wood, V(x, H - 0.13f, d / 2), V(0.18f, 0.26f, d), 0, 0.5f, false, true); }
                        k.Box(wood, V(w / 2, H - 0.2f, d * 0.5f), V(w, 0.24f, 0.22f), 0, 0.5f, true, true);
                        for (float z = 0.35f; z < d; z += 0.7f) k.Box(wood, V(w / 2, H - 0.03f, z), V(w, 0.06f, 0.08f), 0, 0.5f, false, true);
                        break;
                    case "truss":
                        for (float x = 1.5f; x < w; x += 3)
                        {
                            foreach (var y in new[] { H - 0.04f, H - 0.42f }) k.Box(steel, V(x, y, d / 2), V(0.07f, 0.05f, d), 0, 0.5f, true, true);
                            int bays = Mathf.RoundToInt(d / 0.6f); for (int i = 0; i < bays; i++) { float a = d * i / bays, b = d * (i + 1) / bays; k.Tube(steel, V(x, i % 2 == 0 ? H - 0.42f : H - 0.05f, a), V(x, i % 2 == 0 ? H - 0.05f : H - 0.42f, b), 0.014f, 6, false); }
                        }
                        // A round air duct with seams and grilles, and pipes along the wall.
                        float dz = d * 0.62f; k.Tube(Steel, V(0, H - 0.72f, dz), V(w, H - 0.72f, dz), 0.24f, 20, false); for (float x = 0.6f; x < w; x += 1.2f) k.Tube(steel, V(x, H - 0.72f, dz), V(x + 0.04f, H - 0.72f, dz), 0.255f, 20);
                        for (float x = 2.4f; x < w; x += 3.6f) { k.Box(dark, V(x, H - 0.9f, dz - 0.17f), V(0.7f, 0.14f, 0.02f), Quaternion.Euler(-40, 0, 0), Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(dark, V(x + e * 1.2f, H, dz), V(x + e * 1.2f, H - 0.5f, dz), 0.006f, 4, false); }
                        foreach (var (pz, r, hex) in new[] { (0.3f, 0.045f, "#B23A2E"), (0.46f, 0.03f, "#C9CDD0"), (0.56f, 0.02f, "#C9CDD0") }) k.Tube(Pt(hex, 0.45f), V(0, H - 0.3f, d - pz), V(w, H - 0.3f, d - pz), r, 10, false);
                        break;
                    default:
                        // A shallow border molding that frames the ceiling.
                        var line = Pt(s.Trim, 0.4f); foreach (int e in new[] { 0, 1 }) { k.Box(line, V(w / 2, H - 0.012f, e == 0 ? 0.7f : d - 0.7f), V(w - 1.4f, 0.024f, 0.06f), 0, 0.5f, false, true); k.Box(line, V(e == 0 ? 0.7f : w - 0.7f, H - 0.012f, d / 2), V(0.06f, 0.024f, d - 1.4f), 0, 0.5f, false, true); }
                        Vent(w - 1.6f, d - 1.6f); break;
                }
                Smoke(w * 0.5f, d * 0.36f); if (w > 14) Smoke(w * 0.84f, d * 0.7f);
            }

            /// The lamps, and where real lights go.
            static void Lamps(Kit k, float w, float d, RoomLook s)
            {
                float H = s.Ceil == "beams" ? s.H - 0.26f : s.H; var glow = Shapes.Glow(Shapes.Hex(s.Glow)); var body = Pt(s.LampHex, 0.55f); var cord = Pt("#26282C");
                float gap = s.Lamp == "panel" ? 2.4f : s.Lamp == "bay" ? 4.4f : 3.0f; int nx = Mathf.Max(2, Mathf.RoundToInt(w / gap)), nz = Mathf.Max(2, Mathf.RoundToInt(d / gap));
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                    {
                        float x = w * (i + 0.5f) / nx, z = d * (j + 0.5f) / nz;
                        switch (s.Lamp)
                        {
                            case "none": break;
                            case "panel":
                                x = Mathf.Round(x / 0.6f) * 0.6f; z = (Mathf.Floor(z / 0.6f) + 0.5f) * 0.6f; k.Box(Pt("#E9EBEA", 0.4f), V(x, H - 0.012f, z), V(1.2f, 0.03f, 0.6f), 0, 0.5f, false, true); k.Box(glow, V(x, H - 0.03f, z), V(1.12f, 0.006f, 0.52f), 0, 0.5f, false, true); foreach (int e in new[] { -1, 0, 1 }) k.Box(Pt("#E9EBEA", 0.4f), V(x + e * 0.28f, H - 0.034f, z), V(0.012f, 0.008f, 0.52f), 0, 0.5f, false, true); break;
                            case "bay":
                                k.Tube(cord, V(x, H, z), V(x, H - 0.75f, z), 0.008f, 5, false); k.Cyl(body, V(x, H - 0.92f, z), 0.1f, 0.18f, 14, true, 0.5f, 0.07f); k.Cyl(body, V(x, H - 1.14f, z), 0.32f, 0.23f, 22, false, 0.5f, 0.1f); Under(k, body, V(x, H - 1.14f, z), 0.32f, 0.1f, 0.23f); k.Tube(glow, V(x, H - 1.1f, z), V(x, H - 1.09f, z), 0.26f, 22); break;
                            case "globe":
                                k.Tube(cord, V(x, H, z), V(x, H - 0.55f, z), 0.006f, 5, false); k.Cyl(Brass, V(x, H - 0.03f, z), 0.06f, 0.03f, 16); k.Cyl(Brass, V(x, H - 0.58f, z), 0.045f, 0.06f, 14, true, 0.5f, 0.03f); Globe(k, glow, V(x, H - 0.7f, z), 0.14f); break;
                            case "spot":
                                // A cluster of three small lights set into the ceiling.
                                foreach (int e in new[] { -1, 0, 1 }) { var at = V(x + e * 0.34f, H, z); k.Tube(Pt("#F4F1EA", 0.5f), at, at + V(0, -0.012f, 0), 0.075f, 18); k.Tube(cord, at + V(0, -0.012f, 0), at + V(0, -0.014f, 0), 0.056f, 16); k.Tube(glow, at + V(0, -0.014f, 0), at + V(0, -0.017f, 0), 0.042f, 14); } break;
                            case "lantern":
                                k.Tube(cord, V(x, H, z), V(x, H - 0.4f, z), 0.007f, 5, false); k.Cyl(body, V(x, H - 0.46f, z), 0.13f, 0.08f, 4, true, 0.5f, 0.04f); k.Box(body, V(x, H - 0.75f, z), V(0.21f, 0.02f, 0.21f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(body, V(x + e * 0.09f, H - 0.61f, z + f * 0.09f), V(0.014f, 0.28f, 0.014f)); k.Cyl(Pt("#EFE6D2", 0.3f), V(x, H - 0.74f, z), 0.022f, 0.12f, 9); Globe(k, glow, V(x, H - 0.59f, z), 0.028f); break;
                            case "track":
                                if (j == 0) k.Box(cord, V(x, H - 0.03f, d / 2), V(0.04f, 0.04f, d - 1), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { var a = V(x, H - 0.05f, z + e * 0.5f); var b = a + V(e * 0.05f, -0.2f, 0.07f); k.Tube(cord, a, a + V(0, -0.07f, 0), 0.01f, 6); k.Tube(body, a + V(0, -0.07f, 0), b, 0.05f, 14, true, 0.06f); k.Tube(glow, b, b + (b - a).normalized * 0.004f, 0.048f, 14); } break;
                            default:
                                k.Tube(cord, V(x, H, z), V(x, H - 0.72f, z), 0.007f, 5, false); k.Cyl(cord, V(x, H - 0.025f, z), 0.055f, 0.025f, 14); k.Cyl(body, V(x, H - 0.95f, z), 0.22f, 0.21f, 22, false, 0.5f, 0.045f); Under(k, Pt("#F4EEDD", 0.4f), V(x, H - 0.95f, z), 0.215f, 0.04f, 0.2f); Globe(k, glow, V(x, H - 0.9f, z), 0.05f); break;
                        }
                    }
            }

            /// The inside of a lampshade, seen from below.
            static void Under(Kit k, Material m, Vector3 foot, float r, float top, float h)
            {
                const int n = 22; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 P(float t, float q, float y) => foot + V(Mathf.Cos(t) * q, y, Mathf.Sin(t) * q); Face4(k, m, P(a, r, 0), P(a, top, h), P(b, top, h), P(b, r, 0), V(-Mathf.Cos(a), -0.4f, -Mathf.Sin(a))); }
            }

            static void Globe(Kit k, Material m, Vector3 c, float r, int sides = 14, int rings = 5)
            {
                k.Dome(m, c, r, r, sides, rings);
                for (int j = 0; j < rings; j++) for (int i = 0; i < sides; i++)
                    { float p0 = j * Mathf.PI / 2 / rings, p1 = (j + 1) * Mathf.PI / 2 / rings, a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides; Vector3 P(float t, float q) => c + V(Mathf.Cos(t) * Mathf.Cos(q), -Mathf.Sin(q), Mathf.Sin(t) * Mathf.Cos(q)) * r; Face4(k, m, P(a, p0), P(a, p1), P(b, p1), P(b, p0), P((a + b) / 2, (p0 + p1) / 2) - c); }
            }

            // ---------- What's outside the windows ----------

            /// Across the street: a sidewalk, the road, and a row of buildings. In a wall's own space, outside at +z.
            static void Street(Pen p, float len, Material sky, int seed)
            {
                const float out0 = 0.25f, y = -0.16f; float x0 = -14, x1 = len + 14;
                void Flat(Material m, float z0, float z1, float yy) => Face4(p.K, m, p.P(x0, yy, z0), p.P(x0, yy, z1), p.P(x1, yy, z1), p.P(x1, yy, z0), Vector3.up);
                Flat(Sf("paving", "#A9A498"), out0, 2.6f, y); p.Box(Sf("concrete", "#A29E94"), (x0 + x1) / 2, y - 0.06f, 2.68f, x1 - x0, 0.14f, 0.16f); Flat(Sf("asphalt", "#4A4B4E"), 2.7f, 10.4f, y - 0.13f);
                for (float x = x0; x < x1; x += 3) p.Box(Pt("#D9B24A", 0.2f), x, y - 0.127f, 6.55f, 1.5f, 0.004f, 0.1f);
                p.Box(Sf("concrete", "#A29E94"), (x0 + x1) / 2, y - 0.06f, 10.5f, x1 - x0, 0.14f, 0.16f); Flat(Sf("paving", "#A9A498"), 10.58f, 13.4f, y);
                string[] set = { "brick", "stucco", "brick", "ashlar", "stucco" }, hex = { "#8E4C3A", "#D9C6A3", "#6E3F33", "#B9AD98", "#A9B7B0" }, awn = { "#2F5A45", "#A8402F", "#3B4F73", "#C28A2E", "#5A3E5E" };
                int n = 0; for (float x = x0; x < x1 - 2; n++)
                {
                    int i = (n + seed) % 5; float w = 6.2f + (i * 3 % 5) * 0.8f, h = 7.2f + (i * 2 % 4) * 2.9f, z = 13.4f; var wall = Sf(set[i], hex[i]); var trim = Sf("concrete", "#D8D0BF"); float c = x + w / 2;
                    p.Box(wall, c, h / 2, z + 2, w - 0.02f, h + 0.4f, 4); p.Box(trim, c, h + 0.1f, z - 0.12f, w + 0.1f, 0.3f, 0.3f, true); p.Box(trim, c, 3.5f, z - 0.05f, w, 0.22f, 0.16f, true);
                    // The shop at street level.
                    var fr = Pt(awn[i], 0.4f); p.Box(fr, c, 1.6f, z - 0.03f, w - 0.7f, 3.3f, 0.1f); foreach (int e in new[] { -1, 1 }) ShopWindow(p, c + e * w * 0.23f, z - 0.08f, w * 0.32f, n * 2 + e + seed);
                    p.Box(Pt("#3A2C22", 0.4f), c, 1.15f, z - 0.09f, 0.95f, 2.3f, 0.03f); p.Box(sky, c, 1.45f, z - 0.11f, 0.6f, 1.3f, 0.01f);
                    for (int st = 0; st < 10; st++) { float aw = (w - 0.8f) / 10, ax = c - (w - 0.8f) / 2 + aw * (st + 0.5f); var am = Sf("weave", st % 2 == 0 ? awn[i] : "#EDE6D6"); Face4(p.K, am, p.P(ax - aw / 2, 3.2f, z - 0.1f), p.P(ax + aw / 2, 3.2f, z - 0.1f), p.P(ax + aw / 2, 2.6f, z - 1.2f), p.P(ax - aw / 2, 2.6f, z - 1.2f), p.Turn * V(0, 1, -1)); Face4(p.K, am, p.P(ax - aw / 2, 2.6f, z - 1.2f), p.P(ax + aw / 2, 2.6f, z - 1.2f), p.P(ax + aw / 2, 2.38f, z - 1.2f), p.P(ax - aw / 2, 2.38f, z - 1.2f), p.Turn * Vector3.back); }
                    // Windows upstairs.
                    int cols = Mathf.RoundToInt(w / 1.9f); for (float fy = 4.2f; fy + 1.9f < h; fy += 2.9f) for (int q = 0; q < cols; q++)
                        { float wx = x + w * (q + 0.5f) / cols; p.Box(trim, wx, fy + 0.85f, z - 0.02f, 1.14f, 1.9f, 0.08f, true); p.Box((q * 3 + n + (int)fy) % 4 == 0 ? LateRoom : (q + n) % 3 == 0 ? Pt("#8FA6B2", 0.8f) : Pt("#4E626E", 0.82f), wx, fy + 0.85f, z - 0.07f, 0.92f, 1.66f, 0.02f); p.Box(trim, wx, fy + 0.85f, z - 0.085f, 0.92f, 0.05f, 0.02f, true); p.Box(trim, wx, fy + 0.85f, z - 0.085f, 0.04f, 1.66f, 0.02f); p.Box(trim, wx, fy - 0.08f, z - 0.1f, 1.3f, 0.09f, 0.2f, true); }
                    x += w;
                }
                for (float x = x0 + 5; x < x1; x += 8.5f) { Tree(p, x, 11.4f, y, 4.2f, seed + (int)x); p.Tube(Pt("#23272A", 0.5f), V(x + 4, y, 11.1f), V(x + 4, 3.6f, 11.1f), 0.05f, 8); Globe(p.K, LateRoom, p.P(x + 4, 3.75f, 11.1f), 0.17f); }
            }

            /// A shop window over the road: a dim room, goods on the sill and on a shelf, and a price card.
            static void ShopWindow(Pen p, float x, float z, float w, int seed)
            {
                seed = Mathf.Abs(seed); p.Box(LateRoom, x, 1.6f, z, w, 2.0f, 0.02f); p.Box(Pt("#6E5642", 0.3f), x, 1.72f, z - 0.03f, w - 0.1f, 0.04f, 0.05f, true); p.Box(Pt("#8A6C50", 0.3f), x, 0.66f, z - 0.03f, w, 0.12f, 0.05f, true);
                string[] c = { "#B5532F", "#D9B24A", "#4F7D8A", "#E4DCCB", "#7A8F5A", "#8E4C6A" }; int m = Mathf.Max(4, Mathf.RoundToInt(w / 0.26f));
                for (int i = 0; i < m; i++) foreach (var (y, k) in new[] { (0.72f, 3), (1.74f, 5) }) { int j = (i * k + seed) % 6; float h = 0.2f + (i * k + seed) % 4 * 0.13f; if ((i + seed + k) % 5 != 0) p.Box(Pt(c[j], 0.3f), x - w / 2 + (i + 0.5f) * w / m, y + h / 2, z - 0.03f, w / m * 0.7f, h, 0.05f); }
                p.Box(Pt("#5E7682", 0.8f), x, 2.52f, z - 0.02f, w, 0.16f, 0.03f);
            }

            /// A yard: lawn, a hedge, a picket fence, flower beds and trees.
            /// Out the window in the mountains: snow, a log fence and firs weighed down with it.
            static void Winter(Pen p, float len, int seed)
            {
                float x0 = -12, x1 = len + 12; const float y = -0.2f; var snow = Sf("snow", "#E4EAF2") ?? Pt("#E4EAF2", 0.2f); var log = Sf("timber", "#6B4A32"); Material[] fir = { Pt("#24402F", 0.05f), Pt("#2E4F39", 0.05f) };
                Face4(p.K, snow, p.P(x0, y, 0.25f), p.P(x0, y, 24), p.P(x1, y, 24), p.P(x1, y, 0.25f), Vector3.up);
                for (float x = x0; x < x1; x += 1.7f) { int i = Mathf.Abs(Mathf.RoundToInt(x * 5) + seed); p.K.Dome(snow, p.P(x, y, 1.6f + i % 3 * 0.5f), 0.9f + i % 4 * 0.2f, 0.28f + i % 3 * 0.08f, 12, 3); }
                foreach (var ry in new[] { 0.25f, 0.62f }) { p.Box(log, (x0 + x1) / 2, ry, 6.4f, x1 - x0, 0.11f, 0.11f, true); p.Box(snow, (x0 + x1) / 2, ry + 0.07f, 6.4f, x1 - x0, 0.05f, 0.13f, true); }
                for (float x = x0; x < x1; x += 2.4f) { p.K.Cyl(log, p.P(x, y, 6.4f), 0.09f, 1.15f, 8); p.K.Dome(snow, p.P(x, y + 1.15f, 6.4f), 0.13f, 0.1f, 8, 2); }
                for (int n = 0; x0 + n * 2.3f < x1; n++)
                {
                    int i = Mathf.Abs(n * 7 + seed); float x = x0 + n * 2.3f + i % 5 * 0.3f, z = 9.5f + i % 4 * 3.1f, h = 5.2f + i % 5 * 0.9f; p.K.Cyl(log, p.P(x, y, z), 0.14f, 1.0f, 8);
                    for (int t = 0; t < 6; t++) { float at = 0.7f + t * h * 0.145f, r = (1 - t / 6.5f) * h * 0.25f; p.K.Cyl(fir[(t + n) % 2], p.P(x, y + at, z), r, h * 0.24f, 11, true, 0.5f, r * 0.16f); p.K.Cyl(snow, p.P(x, y + at + h * 0.1f, z), r * 0.66f, h * 0.145f, 11, false, 0.5f, r * 0.12f); }
                }
            }

            static void Garden(Pen p, float len, int seed)
            {
                float x0 = -12, x1 = len + 12; const float y = -0.2f;
                Face4(p.K, Sf("grass", "#6E8F45"), p.P(x0, y, 0.25f), p.P(x0, y, 15), p.P(x1, y, 15), p.P(x1, y, 0.25f), Vector3.up);
                var hedge = Pt("#4C7038", 0.1f); var hedge2 = Pt("#5B8243", 0.1f); for (float x = x0; x < x1; x += 0.55f) { int i = Mathf.RoundToInt(x * 7) + seed; p.K.Dome(i % 2 == 0 ? hedge : hedge2, p.P(x, y, 9.5f + (i % 3) * 0.12f), 0.62f, 1.5f + (i % 4) * 0.07f, 9, 4); }
                var white = Pt("#F1EEE4", 0.3f); foreach (var ry in new[] { 0.12f, 0.55f }) p.Box(white, (x0 + x1) / 2, ry, 7.6f, x1 - x0, 0.07f, 0.03f, true); for (float x = x0; x < x1; x += 0.17f) p.Box(white, x, 0.28f, 7.57f, 0.085f, 0.95f, 0.02f);
                for (float x = x0; x < x1; x += 0.42f) { int i = Mathf.Abs(Mathf.RoundToInt(x * 5) + seed); p.K.Dome(hedge2, p.P(x, y, 1.5f + (i % 3) * 0.25f), 0.24f, 0.34f, 7, 2); for (int f = 0; f < 4; f++) p.K.Dome(Pt(Petals[(i + f / 2) % 6], 0.2f), p.P(x + (f % 2 - 0.5f) * 0.2f, y + 0.27f + (f % 3) * 0.05f, 1.4f + (i % 3) * 0.25f + (f / 2 - 0.5f) * 0.2f), 0.055f, 0.055f, 7, 2); }
                for (float x = x0 + 2; x < x1; x += 6.5f) Tree(p, x, 12.2f, y, 6.2f, seed + (int)x);
            }

            /// A street tree: a trunk that forks, and a crown of leaf clumps with ragged edges.
            static void Tree(Pen p, float x, float z, float y, float h, int seed)
            {
                seed = Mathf.Abs(seed); var bark = Sf("bark", "#5E4A38") ?? Sf("timber", "#5E4A38"); Material[] g = { Pt("#3C6331", 0.06f), Pt("#4D7A3A", 0.08f), Pt("#658F45", 0.1f) }; var rng = new System.Random(seed * 31 + 7); float R() => (float)rng.NextDouble();
                float fork = h * 0.36f, crown = h * 0.3f; var mid = V(x, y + h * 0.68f, z); p.Cyl(bark, x, y, z, h * 0.032f, fork, 10, h * 0.022f);
                for (int i = 0; i < 5; i++) { float t = i * 1.257f + R(); p.Tube(bark, V(x, y + fork - 0.05f, z), mid + V(Mathf.Cos(t) * crown * 0.6f, R() * crown * 0.4f, Mathf.Sin(t) * crown * 0.6f), h * 0.011f, 6); }
                for (int i = 0; i < 24; i++)
                {
                    float up = 1 - 2 * (i + 0.5f) / 24, t = i * 2.4f, ring = Mathf.Sqrt(1 - up * up), far = 0.62f + R() * 0.26f; var at = mid + V(Mathf.Cos(t) * ring * crown, up * crown * 0.95f, Mathf.Sin(t) * ring * crown) * far; float r = crown * (0.3f + R() * 0.16f);
                    Globe(p.K, g[up < -0.25f ? 0 : up < 0.4f ? 1 : 2], p.P(at.x, at.y, at.z), r);
                    for (int q = 0; q < 14; q++)
                    {
                        var dir = V(R() - 0.5f, R() - 0.5f, R() - 0.5f).normalized; var c = at + dir * r * 1.03f; var u = Vector3.Cross(dir, V(R() - 0.5f, R() - 0.5f, R() - 0.5f)).normalized * r * 0.3f; var v = (Vector3.Cross(dir, u).normalized + dir * (0.5f + R())).normalized * r * 0.3f; var m = g[Mathf.Clamp((dir.y > 0.2f ? 1 : 0) + (up > 0 ? 1 : 0), 0, 2)];
                        Vector3 W(Vector3 k) => p.P(k.x, k.y, k.z); foreach (var side in new[] { p.Turn * dir, p.Turn * -dir }) Face4(p.K, m, W(c - u), W(c + v), W(c + u), W(c - v), side);
                    }
                }
            }

            // ---------- Putting the room together ----------

            public static readonly string[] Sides = { "Back", "Front", "Left", "Right" };

            /// Builds the whole room under root with its corner at o. Returns what hides and shows its walls.
            public static RoomSkin Room(Transform root, Vector3 o, float w, float d, RoomLook s, List<Gap> gaps, Material sky, int seed)
            {
                var g = new GameObject("Room"); g.transform.SetParent(root, false); g.transform.localPosition = o; var skin = g.AddComponent<RoomSkin>(); skin.W = w; skin.D = d; skin.H = s.H;
                // The floor runs under the walls and out to the sill, so there's never a crack.
                var fk = new Kit { Chart = true }; fk.Box(Sf("concrete", "#6E7072"), V(w / 2, -0.27f, d / 2), V(w + 0.5f, 0.5f, d + 0.5f)); fk.Ground(Finish(s.Floor, s.FloorHex, s.FloorZoom), new Rect(0, 0, w, d), 0.0f); fk.Build(g.transform, "Floor", false, true);
                for (int i = 0; i < 4; i++)
                {
                    var k = new Kit { Chart = true }; Side(k, i, w, d, s, gaps); skin.Walls[i] = k.Build(g.transform, Sides[i] + " wall", false, true);
                    bool see = false; foreach (var q in gaps) see |= q.Side == i && q.Window; if (!see || s.View == null) continue;
                    int at = i; skin.Later.Add(() =>
                    {
                        var b = new Kit { Chart = true }; var p = WallPen(b, at, w, d); if (s.View == "garden") Garden(p, at < 2 ? w : d, seed + at); else if (s.View == "snow") Winter(p, at < 2 ? w : d, seed + at); else if (s.View == "sea") Sea(p, at < 2 ? w : d, seed + at); else if (s.View == "sky") HighUp(p, at < 2 ? w : d, seed + at); else Street(p, at < 2 ? w : d, sky, seed + at);
                        skin.Outside.Add(b.Build(g.transform, "Outside " + Sides[at], false, true));
                    });
                }
                var ck = new Kit { Chart = true }; Ceiling(ck, w, d, s); Lamps(ck, w, d, s); skin.Ceiling = ck.Build(g.transform, "Ceiling", false, true);
                // The walls and roof as the sun sees them: it only comes in through the windows.
                var sk = new Kit(); var plain = Shapes.Mat(Color.gray, 0.1f);
                for (int i = 0; i < 4; i++) { var p = WallPen(sk, i, w, d); float len = i < 2 ? w : d; var rs = new List<Rect>(); foreach (var q in gaps) if (q.Side == i && q.Window) { float c = Along(i, q.At, w, d); rs.Add(Rect.MinMaxRect(c - q.W / 2, q.Y0, c + q.W / 2, q.Y1)); } rs.Sort((a, b) => a.xMin.CompareTo(b.xMin)); foreach (var r in Solid(len, 0, s.H, rs)) p.Box(plain, r.center.x, r.center.y, 0.12f, r.width, r.height, 0.2f, true); }
                sk.Box(plain, V(w / 2, s.H + 0.1f, d / 2), V(w + 0.5f, 0.2f, d + 0.5f), 0, 0.5f, true, true);
                var shade = sk.Build(g.transform, "Shade", true, true); foreach (var r in shade.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                Lights(g.transform, w, d, s);
                return skin;
            }

            /// Only a ceiling and its lamps, for places that build their own walls. It lifts off when you look from above.
            public static RoomSkin Overhead(Transform root, Vector3 o, float w, float d, RoomLook s)
            {
                var g = new GameObject("Overhead"); g.transform.SetParent(root, false); g.transform.localPosition = o; var skin = g.AddComponent<RoomSkin>(); skin.W = w; skin.D = d; skin.H = s.H;
                var ck = new Kit { Chart = true }; Ceiling(ck, w, d, s); Lamps(ck, w, d, s); skin.Ceiling = ck.Build(g.transform, "Ceiling", false, true);
                return skin;
            }

            /// Real lights, spread over the room. No more than six, so every surface gets all of them.
            public static void Lights(Transform g, float w, float d, RoomLook s)
            {
                if (s.Power <= 0) return;   // the room brings its own
                int nx = w > 20 ? 3 : w > 9 ? 3 : 2, nz = 2; float range = Mathf.Max(w / nx, d / nz) * 1.6f;
                for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++)
                    {
                        var l = new GameObject("Lamp light").AddComponent<Light>(); l.transform.SetParent(g, false); l.transform.localPosition = V(w * (i + 0.5f) / nx, s.H - 0.95f, d * (j + 0.5f) / nz);
                        l.type = LightType.Point; l.range = Mathf.Max(8, range); l.intensity = s.Power; l.color = Shapes.Hex(s.Light); l.shadows = LightShadows.None;
                    }
            }

            // ---------- Doors ----------

            /// A paneled door in its frame, facing -z, hung on a wall whose face is at z = 0.
            public static GameObject Door(Transform parent, Vector3 at, float yaw, string hex, bool glass, string plate, string plateHex, float w = 1.0f, float h = 2.15f)
            {
                var k = new Kit { Chart = true }; var p = new Pen(k, 0, 0); var m = Paintish(hex); var trim = Pt("#EFE8DA", 0.4f);
                p.Box(m, 0, h / 2, -0.02f, w, h, 0.045f, true); foreach (int e in new[] { -1, 1 }) p.Box(trim, e * (w / 2 + 0.055f), h / 2, -0.025f, 0.1f, h, 0.06f, true); p.Box(trim, 0, h + 0.055f, -0.025f, w + 0.22f, 0.11f, 0.06f, true); p.Box(trim, 0, h + 0.12f, -0.035f, w + 0.28f, 0.03f, 0.08f, true);
                float low = h * 0.42f; foreach (int e in new[] { -1, 1 }) Panel(p, m, e * w * 0.23f, low * 0.52f, -0.042f, w * 0.38f, low * 0.78f, 0.05f);
                if (glass) { p.Box(LateRoom, 0, h * 0.7f, -0.044f, w * 0.72f, h * 0.44f, 0.004f); p.Box(Pt("#A9C4CE", 0.88f), 0, h * 0.7f, -0.047f, w * 0.72f, h * 0.44f, 0.003f); foreach (int e in new[] { -1, 1 }) { p.Box(m, e * w * 0.37f, h * 0.7f, -0.05f, 0.03f, h * 0.46f, 0.02f, true); p.Box(m, 0, h * 0.7f + e * h * 0.225f, -0.05f, w * 0.77f, 0.03f, 0.02f, true); } p.Box(m, 0, h * 0.7f, -0.05f, 0.02f, h * 0.44f, 0.014f); }
                else foreach (int e in new[] { -1, 1 }) Panel(p, m, e * w * 0.23f, h * 0.7f, -0.042f, w * 0.38f, h * 0.44f, 0.05f);
                p.Box(Brass, w * 0.41f, 1.03f, -0.046f, 0.05f, 0.2f, 0.008f, true); p.Tube(Brass, V(w * 0.41f, 1.04f, -0.04f), V(w * 0.41f, 1.04f, -0.095f), 0.01f, 8); p.Tube(Brass, V(w * 0.42f, 1.04f, -0.09f), V(w * 0.29f, 1.04f, -0.09f), 0.01f, 8);
                foreach (var y in new[] { 0.25f, 1.05f, h - 0.25f }) p.Tube(Brass, V(-w / 2, y - 0.05f, -0.048f), V(-w / 2, y + 0.05f, -0.048f), 0.009f, 8);
                p.Box(Brass, 0, 0.1f, -0.045f, w - 0.08f, 0.16f, 0.004f); p.Box(Dark, 0, 0.004f, -0.05f, w, 0.008f, 0.14f);
                var go = k.Build(parent, "Door leaf", true, true); go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                if (plate == "EXIT")
                {
                    var q = new Kit { Chart = true }; q.Box(Pt("#EDEFEA", 0.4f), V(0, h + 0.36f, -0.05f), V(0.5f, 0.22f, 0.06f), 0, 0.5f, true, true); q.Box(Shapes.Glow(Shapes.Hex("#1F9D5C")), V(0, h + 0.36f, -0.082f), V(0.46f, 0.18f, 0.004f)); var e = q.Build(go.transform, "Exit sign", false, true); Letters(go.transform, V(0, h + 0.36f, -0.087f), "EXIT", Color.white, 0.4f, 0.15f);
                }
                else if (plate != null)
                {
                    var q = new Kit { Chart = true }; q.Box(Pt(plateHex, 0.4f), V(0, h * 0.7f, -0.064f), V(Mathf.Min(w * 0.6f, 0.62f), 0.17f, 0.012f), 0, 0.5f, true, true); q.Build(go.transform, "Plate", false, true); Letters(go.transform, V(0, h * 0.7f, -0.072f), plate, Color.white, Mathf.Min(w * 0.54f, 0.56f), 0.12f);
                }
                return go;
            }
        }
    }

    /// Shows a room the way you need to see it. Standing inside, all of it. From above or outside, the
    /// ceiling and the walls between you and the room step out of the way, like a dollhouse.
    public class RoomSkin : MonoBehaviour
    {
        public float W, D, H;
        public readonly GameObject[] Walls = new GameObject[4];
        public GameObject Ceiling;
        public GameObject Outer;           // a building that stands out in the open: what you see of it from outside
        public static Transform Player;    // for Outer
        public readonly List<GameObject> Outside = new List<GameObject>();   // only seen through the windows
        public readonly List<GameObject> Tall = new List<GameObject>();      // full-height walls between rooms
        public readonly List<GameObject> Low = new List<GameObject>();       // the knee-high ones that stand in for them
        public readonly List<System.Action> Later = new List<System.Action>();   // what's outside, made the first time you look out
        public bool Lift, LiftLeft;         // an elevator opens off the right-hand wall, or the left
        Camera cam;

        static void Show(GameObject g, bool on) { if (g != null && g.activeSelf != on) g.SetActive(on); }

        void LateUpdate()
        {
            if (cam == null) { cam = Camera.main; if (cam == null) return; }
            Look(transform.InverseTransformPoint(cam.transform.position));
        }

        public void Look(Vector3 p)
        {
            if (LiftLeft && p.x < 0 && p.x > -2.3f) p.x = 0;
            if (Lift && p.x > W && p.x < W + 2.3f) p.x = W;      // in its cab you still see out into the room
            bool under = p.y < H, inside = under && p.x > -0.3f && p.x < W + 0.3f && p.z > -0.3f && p.z < D + 0.3f;
            Show(Ceiling, under);
            if (Outer != null)
            {
                // From outside, on foot, the building is whole. Once you're in, or from high up, you look into it.
                var who = Player; bool isIn = inside; if (who != null) { var q = transform.InverseTransformPoint(who.position); isIn = q.x > -0.05f && q.x < W + 0.05f && q.z > -0.05f && q.z < D + 0.05f; }
                Show(Outer, p.y < H + 2 && !isIn);
            }
            Show(Walls[0], p.z < D + 0.05f); Show(Walls[1], under && p.z > -0.05f); Show(Walls[2], p.x > -0.05f); Show(Walls[3], p.x < W + 0.05f);
            if (inside && Later.Count > 0) { foreach (var make in Later) make(); Later.Clear(); }
            foreach (var g in Outside) Show(g, inside);
            foreach (var g in Tall) Show(g, under);
            foreach (var g in Low) Show(g, !under);
        }
    }
}
