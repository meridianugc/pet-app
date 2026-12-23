using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The wooden houses of the north: red cottages with white corners, painted town houses,
    /// villas with glassed verandas, saunas and boathouses, with grass or half a meter of snow
    /// round them. Made of the house parts in TownHouses.cs, put up and taken down by TownEuro.cs.
    public partial class Town
    {
        class EuroCot { public int Front; public float Along; public string Sign, Ink, Board; }
        static readonly Dictionary<Rect, EuroCot> euroCots = new Dictionary<Rect, EuroCot>();

        /// r is the footprint (from the country's middle), front the side its door is on (0 S, 1 N, 2 W, 3 E).
        /// floors 1 or 2; porch 0 none, 1 a little gable on posts, 2 a glassed veranda.
        public static void EuroCottage(Abroad.Land l, Rect r, float y, int front, string wall, int floors, int porch, int seed, bool snow)
        {
            float w = front < 2 ? r.width : r.height, d = front < 2 ? r.height : r.width;
            var at = front == 0 ? l.W(r.center.x, y, r.yMin) : front == 1 ? l.W(r.center.x, y, r.yMax) : front == 2 ? l.W(r.xMin, y, r.center.y) : l.W(r.xMax, y, r.center.y);
            string[] doors = { "#2F4F3E", "#24405E", "#6B2F28", "#3A2E26", "#8A5A2E" };
            var paint = new HousePaint { Wall = "boards", WallHex = wall, Trim = "#F3F0E8", Sash = "#F3F0E8", Accent = wall, Roof = snow ? "#F1F5F9" : seed % 3 == 0 ? "#8E4A36" : "#33363A", RoofSet = snow ? "snow" : seed % 3 == 0 ? "rooftile" : "shingle", Door = doors[seed % 5], Base = "#8E8A84", BaseSet = "ashlar", Across = 2, Up = 3, Porch = "#8A7E6E" };
            var cot = new EuroCot { Front = front, Along = front < 2 ? at.x : at.z };
            EuroHome(l, at, front == 0 ? 0 : front == 1 ? 180 : front == 2 ? 90 : 270, paint, seed, Mathf.Max(w, d) + 2, 12, p => p.Cottage(w, d, floors, porch, snow, cot));
            var world = l.R(r.xMin, r.yMin, r.xMax, r.yMax); l.Solid(world); euroCots[world] = cot;
        }

        partial class Plot
        {
            public void Cottage(float w, float d, int floors, int porch, bool snow, EuroCot cot)
            {
                const float f0 = 0.16f; float x0 = -w / 2, x1 = w / 2, eave = f0 + (floors > 1 ? 5.3f : 2.75f), rise = d * 0.46f; bool small = w < 7;
                Foot(x0, x1, 0, d, f0); Walls(C.W, x0, x1, 0, d, f0, eave);
                Gable(x0, x1, 0, d, eave, rise, true, 0.42f, 0.34f);
                // A white board between the floors and under the eaves.
                if (!Near) { if (floors > 1) for (int s = 0; s < 4; s++) WallBox(C.T, s, s == 0 ? 0 : s == 1 ? d : s == 2 ? x0 : x1, s < 2 ? x0 : 0, s < 2 ? x1 : d, f0 + 2.68f, f0 + 2.84f, 0, 0.05f); foreach (int s in new[] { 0, 1 }) WallBox(C.T, s, s == 0 ? 0 : d, x0, x1, eave - 0.2f, eave, 0, 0.04f); }
                float room = porch == 2 ? 2.1f : 1.15f; int n = Mathf.Max(0, Mathf.FloorToInt((w / 2 - room) / 1.75f));
                for (int f = 0; f < floors; f++)
                {
                    float sill = f0 + 0.82f + f * 2.75f; const float ww = 0.95f, hh = 1.3f; var kind = f == 0 ? Trimmed.Hood : Trimmed.Plain;
                    for (int i = 0; i < n; i++) { float x = room + (i + 0.5f) * (w / 2 - room - 0.25f) / n; foreach (int e in new[] { -1, 1 }) Window(0, 0, e * x, sill, ww, hh, kind); }
                    if (f > 0) Window(0, 0, 0, sill, ww, hh, kind);
                    int back = Mathf.Max(1, Mathf.FloorToInt((w - 1) / 2.3f)); for (int i = 0; i < back; i++) Window(1, d, x0 + (i + 0.5f) * w / back, sill, ww, hh, kind);
                    int side = Mathf.Max(1, Mathf.FloorToInt((d - 1) / 3)); for (int i = 0; i < side; i++) { Window(2, x0, (i + 0.5f) * d / side, sill, ww, hh, kind); Window(3, x1, (i + 0.5f) * d / side, sill, ww, hh, kind); }
                }
                if (rise > 2.4f) foreach (int s in new[] { 2, 3 }) Window(s, s == 2 ? x0 : x1, d / 2, eave + 0.4f, 0.75f, 0.95f, Trimmed.Plain);
                Door(0, f0, 0, false, false, porch == 2 ? -1 : 1);
                float ridge = eave + rise + 0.17f; if (!small) Chimney(w * 0.18f, d / 2, 0.62f, 0.62f, eave + rise * 0.6f, ridge + 0.95f, "#8A4A3A"); else Chimney(x1 - 0.9f, d * 0.62f, 0.4f, 0.4f, eave, ridge + 0.6f, "#8A4A3A");
                var white = C.T; var stone = Surf.Get("slabs", "#A8A296"); var cold = Surf.Get("snow", "#F4F7FA"); var logs = Pt("#8A6A48", 0.1f); var cut = Pt("#E0C598", 0.1f);
                float px = porch == 2 ? 1.9f : 1.25f, pz = porch == 2 ? 2.3f : 1.7f;
                if (!Near && porch > 0)
                {
                    Box(Surf.Get("planks", C.Porch), -px, px, 0, 0.1f, -pz, 0); float top = f0 + 2.5f;
                    foreach (int e in new[] { -1, 1 }) { Box(white, e * (px - 0.1f) - 0.07f, e * (px - 0.1f) + 0.07f, 0.1f, top, -pz + 0.03f, -pz + 0.17f); Box(white, e * (px - 0.1f) - 0.07f, e * (px - 0.1f) + 0.07f, 0.1f, top, -0.07f, 0.0f); Box(white, e * (px - 0.1f) - 0.05f, e * (px - 0.1f) + 0.05f, top - 0.16f, top, -pz, 0, true, true); }
                    Box(white, -px, px, top - 0.16f, top, -pz + 0.03f, -pz + 0.15f, true, true); Gable(-px, px, -pz, 0, top, px * 0.72f, false, 0.22f, 0.2f, C.W, true, false);
                    if (porch == 2)
                    {
                        // Panes from waist to eave, with a gap to walk in by.
                        var pane = Pt("#5E7480", 0.9f); foreach (int e in new[] { -1, 1 }) { float s = e * (px - 0.1f); Box(C.W, s - 0.04f, s + 0.04f, 0.1f, 0.85f, -pz + 0.1f, 0); Box(pane, s - 0.015f, s + 0.015f, 0.85f, top - 0.16f, -pz + 0.1f, 0); float a = e < 0 ? -px + 0.1f : 0.62f, b = e < 0 ? -0.62f : px - 0.1f; Box(C.W, a, b, 0.1f, 0.85f, -pz + 0.05f, -pz + 0.13f); Box(pane, a, b, 0.85f, top - 0.16f, -pz + 0.075f, -pz + 0.105f); }
                    }
                }
                if (Near && porch > 0)
                {
                    float top = f0 + 2.5f; foreach (int e in new[] { -1, 1 })
                    {
                        // Fretwork in the corners, a little rail, a turned finial.
                        for (int i = 0; i < 5; i++) { float a = i * Mathf.PI / 10; Bit(white, e * (px - 0.14f - Mathf.Sin(a) * 0.42f), top - 0.2f - (1 - Mathf.Cos(a)) * 0f - Mathf.Cos(a) * 0.4f + 0.04f, -pz + 0.1f, 0.09f, 0.09f, 0.05f, 0, 0, 45); }
                        if (porch == 1) { for (int i = 0; i < 7; i++) Bit(white, e * (px - 0.1f), 0.5f, -pz + 0.3f + i * 0.2f, 0.035f, 0.72f, 0.035f); Bit(white, e * (px - 0.1f), 0.9f, -pz / 2, 0.07f, 0.06f, pz - 0.2f); }
                        else { for (int i = 1; i < 4; i++) Bit(white, e * (px - 0.1f), 1.65f, -pz + 0.1f + i * (pz - 0.1f) / 4, 0.06f, 1.65f, 0.04f); for (int i = 0; i < 3; i++) { Bit(white, e * (0.62f + i * (px - 0.72f) / 2), 1.65f, -pz + 0.09f, 0.045f, 1.65f, 0.06f); } Bit(white, e * (px - 0.1f), 1.95f, -pz / 2, 0.06f, 0.05f, pz - 0.2f); Bit(white, e * (px + 0.5f) / 2, 1.95f, -pz + 0.09f, px - 0.62f, 0.05f, 0.06f); }
                    }
                    for (int i = 0; i < 9; i++) Bit(white, -px + 0.2f + i * (px * 2 - 0.4f) / 8, top - 0.24f, -pz + 0.02f, 0.13f, 0.13f, 0.03f, 0, 0, 45);
                }
                if (!Near)
                {
                    Box(stone, -0.9f, 0.9f, 0, 0.07f, -pz - 1.0f, -(porch > 0 ? pz : 0));
                    if (snow)
                    {
                        // What the wind left against the walls.
                        for (int i = 0; i < 9; i++) { float u = (i * 37 + Seed * 11) % 100 / 100f; int s = i % 4; float x = s < 2 ? Mathf.Lerp(x0 + 0.8f, x1 - 0.8f, u) : s == 2 ? x0 - 0.2f : x1 + 0.2f, z = s == 0 ? -0.2f : s == 1 ? d + 0.2f : u * d; if (s == 0 && Mathf.Abs(x) < px + 0.9f) continue; Dome(cold, x, -0.06f, z, 0.8f + i % 3 * 0.35f, 0.35f + i % 4 * 0.09f, 9, 3); }
                        if (!small) Box(cold, w * 0.18f - 0.36f, w * 0.18f + 0.36f, ridge + 1.04f, ridge + 1.2f, d / 2 - 0.36f, d / 2 + 0.36f);
                    }
                    return;
                }
                // Up close: the sweep's ladder, wood by the wall, a bench, pots or icicles, skis or a rake.
                var iron = Pt("#25282B", 0.4f); float slope = rise / (d / 2), ex = w * 0.18f - 0.8f; if (!small) for (int e = -1; e <= 1; e += 2) { var a = new Vector3(ex + e * 0.2f, eave + 0.2f, 0.02f); var b = new Vector3(ex + e * 0.2f, ridge + 0.05f, d / 2 - 0.1f); Bar(iron, a, b, 0.04f, 0.04f); if (e < 0) for (int i = 0; i < 10; i++) { var c = Vector3.Lerp(a, b, (i + 0.5f) / 10); Bit(iron, ex, c.y + 0.02f, c.z, 0.4f, 0.03f, 0.03f); } }
                float wz = d * 0.2f, wl = Mathf.Min(2.4f, d * 0.4f); for (int row = 0; row < 6; row++) for (int i = 0; i < wl / 0.17f; i++) { float z = wz + (i + row % 2 * 0.5f) * 0.17f, r = 0.075f + (i * 7 + row * 3) % 4 * 0.006f, y = 0.12f + row * 0.145f; Tube(logs, new Vector3(x1 + 0.08f, y, z), new Vector3(x1 + 0.46f, y, z), r, 7); Tube(cut, new Vector3(x1 + 0.45f, y, z), new Vector3(x1 + 0.468f, y, z), r * 0.88f, 7); }
                if (snow) Bit(cold, x1 + 0.27f, 1.03f, wz + wl / 2, 0.5f, 0.12f, wl + 0.2f);
                if (n > 0) { float bx = -(room + w / 2) / 2; for (int i = 0; i < 3; i++) Bit(white, bx, 0.44f, -0.3f - i * 0.13f, 1.4f, 0.035f, 0.11f); Bit(white, bx, 0.72f, -0.18f, 1.4f, 0.1f, 0.03f); foreach (int e in new[] { -1, 1 }) Bit(white, bx + e * 0.6f, 0.22f, -0.42f, 0.06f, 0.44f, 0.4f); }
                if (snow)
                {
                    float low = eave - 0.42f * slope; for (int i = 0; i < w * 3.2f; i++) { int g = (i * 53 + Seed) % 17; if (g > 11) continue; float x = x0 + 0.1f + i / 3.2f; Cyl(Pt("#DCEBF4", 0.9f), x, low - 0.12f - g * 0.03f, -0.46f, 0.003f, 0.14f + g * 0.03f, 5, 0.024f); }
                    foreach (int e in new[] { 0, 1 }) { float x = px + 0.5f + e * 0.16f; Bit(Pt(Seed % 2 == 0 ? "#C8322E" : "#2D5DA8", 0.5f), x, 1.0f, -0.12f, 0.08f, 1.9f, 0.02f, 0, -4); Bit(iron, x, 1.05f, -0.15f, 0.07f, 0.05f, 0.24f); }
                    Tube(logs, new Vector3(-px - 0.4f, 0.1f, -0.3f), new Vector3(-px - 0.35f, 1.4f, -0.08f), 0.018f, 6); Bit(iron, -px - 0.41f, 0.22f, -0.34f, 0.36f, 0.4f, 0.03f, 0, -10);
                }
                else
                {
                    string[] petals = { "#D9455F", "#F1ECE4", "#E0B330", "#7D6BC0" }; foreach (int e in new[] { -1, 1 }) { float x = e * (px + 0.35f); Cyl(Pt("#A65C40", 0.2f), x, 0, -0.35f, 0.15f, 0.3f, 10, 0.2f); for (int i = 0; i < 9; i++) { float a = i * 0.698f, r = i % 3 * 0.06f; Dome(Pt("#4C7A38", 0.1f), x + Mathf.Cos(a) * r, 0.28f, -0.35f + Mathf.Sin(a) * r, 0.12f, 0.17f, 6, 2); Dome(Pt(petals[(Seed + e + 2) % 4], 0.2f), x + Mathf.Cos(a) * (r + 0.06f), 0.42f + i % 2 * 0.04f, -0.35f + Mathf.Sin(a) * (r + 0.06f), 0.05f, 0.05f, 6, 2); } }
                    // Hollyhocks along the wall.
                    for (int i = 0; i < 7; i++) { float x = x0 + 0.4f + i * 0.33f; if (x > -px - 0.7f) break; float h = 0.9f + (i * 5 + Seed) % 4 * 0.2f; Tube(Pt("#55803E", 0.1f), new Vector3(x, 0, -0.14f), new Vector3(x + 0.02f, h, -0.18f), 0.012f, 4); for (int j = 0; j < 6; j++) Dome(Pt(petals[(i + Seed) % 4], 0.2f), x + (j % 2 - 0.5f) * 0.07f, h * (0.45f + j * 0.1f), -0.2f, 0.055f, 0.06f, 6, 2); }
                }
                if (cot == null || cot.Sign == null || Holder == null) return;
                float sy = f0 + (porch > 0 ? 2.42f : 2.75f), sz = porch > 0 ? -pz - 0.02f : -0.06f; Bit(Pt(cot.Board, 0.4f), 0, sy, sz, 2.5f, 0.42f, 0.06f);
                var t = new GameObject("House name").transform; t.SetParent(Holder, false); t.SetPositionAndRotation(P(0, sy, sz - 0.04f), R); Letters(t, Vector3.zero, cot.Sign, Shapes.Hex(cot.Ink), 2.3f, 0.34f);
            }
        }

        /// A board fence of upright pickets from a to b.
        public static void EuroFence(Abroad.Land l, Vector3 a, Vector3 b, string hex, bool snow)
        {
            var d = b - a; float len = d.magnitude; if (len < 0.5f) return; var turn = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up));
            EuroSwap(l, (a + b) / 2, len / 2, 1.2f, (k, p) => k.Box(Pt(hex, 0.2f), p + Vector3.up * 0.5f, V(len, 0.8f, 0.03f), turn, Vector2.one * 0.5f), (k, p) =>
            {
                var m = Pt(hex, 0.25f); var s = p - d / 2; foreach (float y in new[] { 0.3f, 0.75f }) k.Box(m, p + Vector3.up * y, V(len, 0.07f, 0.03f), turn, Vector2.one * 0.5f, true, true);
                for (float t = 0.05f; t < len; t += 0.16f) { var c = s + d * (t / len); k.Box(m, c + Vector3.up * 0.5f + turn * V(0, 0, -0.025f), V(0.08f, 0.9f, 0.02f), turn, Vector2.one * 0.5f, true); if (snow) k.Dome(Surf.Get("snow", "#F4F7FA"), c + Vector3.up * 0.95f, 0.05f, 0.05f, 5, 1); }
            });
        }
    }
}
