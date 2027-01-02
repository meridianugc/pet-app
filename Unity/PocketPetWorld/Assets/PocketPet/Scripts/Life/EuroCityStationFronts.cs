using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The stations that aren't built by their own city: each gets its walls, its middle, its ends and its roof from a line here,
    /// after the real one. Moscow's green and white with its little domes, Haydarpaşa's two pointed towers over the water,
    /// Rossio's clock, Atocha's great iron window, a timber gable with flowers in the Alps.
    public abstract partial class EuroCity
    {
        enum Mid { Pediment, Attic, Fan, Turret, Tower, Chalet }
        enum Ends { None, Points, Pavilions, Domes }
        sealed class Facade { public string Wall, Trim, Roof; public char Kind; public Mid Mid; public Ends Ends; public string Cap = "#5A6470"; }
        static Facade F(char kind, string wall, string trim, Mid mid, Ends ends, string roof, string cap = "#5A6470") => new Facade { Kind = kind, Wall = wall, Trim = trim, Mid = mid, Ends = ends, Roof = roof, Cap = cap };
        static readonly Dictionary<string, Facade> facades = new Dictionary<string, Facade>
        {
            ["barcelona"] = F('s', "#E0CDA6", "#F4ECD8", Mid.Fan, Ends.Domes, null, "#4E6A78"), ["madrid"] = F('b', "#B5654A", "#E6DCC6", Mid.Fan, Ends.Pavilions, null), ["seville"] = F('b', "#C08A56", "#F0E2C4", Mid.Fan, Ends.None, "#B4573A"),
            ["lisbon"] = F('s', "#EFE6D2", "#FBF6EA", Mid.Turret, Ends.Domes, null, "#8E8A80"), ["belgrade"] = F('p', "#E8C66A", "#F8F2E0", Mid.Pediment, Ends.Pavilions, "#8A4A34", "#8A4A34"), ["bucharest"] = F('s', "#D9D2C2", "#EFEADC", Mid.Attic, Ends.None, null),
            ["chamonix"] = F('p', "#F4EFE2", "#6E4A2E", Mid.Chalet, Ends.None, "#5A524C"), ["garmisch"] = F('p', "#F2E3BC", "#5E3B24", Mid.Chalet, Ends.None, "#7A4A34"), ["hakone"] = F('p', "#F4F1E8", "#4A3226", Mid.Chalet, Ends.Pavilions, "#3E444C", "#3E444C"),
            ["istanbul"] = F('s', "#C9B48E", "#EADFC6", Mid.Fan, Ends.Points, "#6A5A50"), ["modena"] = F('p', "#E3B866", "#F5EFDF", Mid.Turret, Ends.None, "#B5603E", "#B5603E"), ["riviera"] = F('b', "#B86A4E", "#F2EAD8", Mid.Turret, Ends.Pavilions, "#5A6470"), ["vesuvius"] = F('p', "#D98C6A", "#F6EEDC", Mid.Pediment, Ends.None, null),
            ["tallinn"] = F('s', "#CFC9B8", "#EAE6DA", Mid.Tower, Ends.None, "#A2492E", "#A2492E"), ["riga"] = F('s', "#D8C9A8", "#F0E9D8", Mid.Tower, Ends.Pavilions, null, "#4F8A72"), ["vilnius"] = F('p', "#EBD9A8", "#F8F3E4", Mid.Pediment, Ends.None, "#8A4A34"), ["luxembourg"] = F('s', "#D9B98A", "#EFE0C4", Mid.Tower, Ends.Pavilions, "#4E5660", "#4E5660"),
            ["bern"] = F('s', "#B4B8A0", "#D6D8C8", Mid.Turret, Ends.Pavilions, null, "#4F8A72"), ["vaduz"] = F('p', "#F4EFE2", "#6E4A2E", Mid.Chalet, Ends.None, "#8A4A34"), ["bratislava"] = F('p', "#F0D890", "#FBF6E8", Mid.Attic, Ends.Pavilions, null, "#4F8A72"), ["ljubljana"] = F('p', "#F2D9A0", "#FBF5E6", Mid.Pediment, Ends.Pavilions, "#A2492E", "#A2492E"),
            ["zagreb"] = F('p', "#E9DFC6", "#FAF6EA", Mid.Pediment, Ends.Domes, null, "#4F8A72"), ["sarajevo"] = F('p', "#E9E2D2", "#F8F5EC", Mid.Attic, Ends.Domes, "#9A4E34", "#4F8A72"), ["podgorica"] = F('p', "#E6D3A8", "#F8F2E2", Mid.Turret, Ends.None, "#A2492E", "#A2492E"), ["tirana"] = F('p', "#E58A5A", "#FAF1E0", Mid.Turret, Ends.Pavilions, null, "#B5483A"),
            ["skopje"] = F('s', "#C9C4B8", "#E4E0D6", Mid.Attic, Ends.Domes, null, "#4F8A72"), ["pristina"] = F('p', "#C8553E", "#F4EADA", Mid.Turret, Ends.None, "#7A4A3A", "#7A4A3A"), ["sofia"] = F('s', "#D8CFB4", "#EFE9D8", Mid.Fan, Ends.Domes, null, "#C9A24A"), ["chisinau"] = F('s', "#EFE6D0", "#FBF7EC", Mid.Fan, Ends.Points, "#8A4A34", "#8A4A34"),
            ["minsk"] = F('s', "#D8CDB0", "#EFE8D4", Mid.Attic, Ends.Points, null, "#8E8672"), ["moscow"] = F('p', "#7FB59A", "#F8F6EE", Mid.Pediment, Ends.Domes, "#5E7A6A", "#4E8A72"), ["kyiv"] = F('s', "#CFC7B4", "#ECE6D6", Mid.Fan, Ends.Pavilions, null, "#4F8A72"),
        };
        Facade Own => facades.TryGetValue(Id, out var f) ? f : null;
        Material OwnWall { get { var f = Own; return f == null ? pale : f.Kind == 'b' ? EuroTex.Brick(f.Wall) : f.Kind == 'p' ? EuroTex.Stucco(f.Wall) : EuroTex.Stone(f.Wall); } }
        Material OwnTrim { get { var f = Own; return f == null ? marble : f.Mid == Mid.Chalet ? PocketPet.Look.Wood(f.Trim) : EuroTex.Stucco(f.Trim); } }

        void Facing(Facade f, Kit k, float x0, float x1, float z, float H)
        {
            Material wall = HallWall, trim = HallTrim, cap = f.Kind == 'x' ? roof : f.Cap == "#4F8A72" || f.Cap == "#4E8A72" || f.Cap == "#C9A24A" ? M(f.Cap, 0.35f) : EuroTex.RoofTile(f.Cap), lead = M("#3E444C", 0.4f); var up = Vector3.up; bool timber = f.Mid == Mid.Chalet, giant = f.Mid == Mid.Pediment || f.Mid == Mid.Attic; string name = Net.Station.ToUpperInvariant(); float mid0 = SX - 16, mid1 = SX + 16; bool capped = f.Ends != Ends.None;

            // ---------- The wall: flat columns between the arches, two ledges, framed windows with a small roof on each ----------
            for (float x = x0; x <= x1 + 0.1f; x += 8)
            {
                if (capped && (x < x0 + 7 || x > x1 - 7)) continue; bool inner = x > mid0 - 1 && x < mid1 + 1; float c = Mathf.Clamp(x, x0 + 0.5f, x1 - 0.5f); if (inner && giant) continue;
                B(k, trim, c - 0.45f, c + 0.45f, 0, 8.9f, z - 0.3f, z); B(k, trim, c - 0.6f, c + 0.6f, 0, 1, z - 0.45f, z); B(k, trim, c - 0.62f, c + 0.62f, 8.3f, 8.95f, z - 0.45f, z); if (f.Mid == Mid.Fan && inner && x > mid0 + 1 && x < mid1 - 1) continue; B(k, trim, c - 0.4f, c + 0.4f, 9.6f, H - 0.3f, z - 0.25f, z);
            }
            Town.EuroLedge(k, trim, P(x0, 9, z), P(x1, 9, z), 0.6f, 0.6f); Town.EuroLedge(k, trim, P(x0, H - 0.3f, z), P(x1, H - 0.3f, z), 0.9f, 0.9f);
            for (int i = 0; i < 14; i++)
            {
                float x = x0 + 4 + i * 8; bool inner = i > 4 && i < 9; if (capped && (i == 0 || i == 13) || f.Mid == Mid.Fan && inner) continue; const float lo = 10.3f; float hi = H - 1.9f;
                foreach (int e in new[] { -1, 1 })
                {
                    float c = x + e * 1.45f, w = 0.95f; B(k, trim, c - w - 0.22f, c + w + 0.22f, lo - 0.25f, hi + 0.22f, z - 0.14f, z); B(k, Town.Fit.HouseGlass, c - w, c + w, lo, hi, z - 0.17f, z - 0.14f); B(k, trim, c - 0.05f, c + 0.05f, lo, hi, z - 0.23f, z - 0.14f); foreach (float y in new[] { 0.36f, 0.7f }) B(k, trim, c - w, c + w, Mathf.Lerp(lo, hi, y) - 0.04f, Mathf.Lerp(lo, hi, y) + 0.04f, z - 0.23f, z - 0.14f);
                    if (timber) foreach (int s in new[] { -1, 1 }) { B(k, M("#3E6A4A", 0.2f), c + s * (w + 0.22f) - 0.0f - (s < 0 ? 0.5f : 0), c + s * (w + 0.22f) + (s > 0 ? 0.5f : 0), lo - 0.1f, hi + 0.1f, z - 0.12f, z); } B(k, trim, c - w - 0.35f, c + w + 0.35f, lo - 0.42f, lo - 0.22f, z - 0.34f, z);
                }
                if (timber || i % 2 == 0) { B(k, M("#4A3626"), x - 2.5f, x + 2.5f, lo - 0.25f, lo + 0.02f, z - 0.62f, z - 0.34f); for (int j = 0; j < 11; j++) { k.Dome(green, P(x - 2.3f + j * 0.46f, lo - 0.02f, z - 0.5f), 0.25f, 0.24f, 5, 2); k.Dome(M(j % 3 == 0 ? "#F4F1E8" : "#D8324A"), P(x - 2.3f + j * 0.46f, lo + 0.15f, z - 0.56f), 0.13f, 0.13f, 5, 2); } }
                if (!timber) { if (i % 2 == 0) Town.EuroPediment(k, trim, trim, P(x - 2.3f, hi + 0.5f, z - 0.16f), P(x + 2.3f, hi + 0.5f, z - 0.16f), 0.62f, 0.16f); else { B(k, trim, x - 2.8f, x + 2.8f, hi + 0.42f, hi + 0.66f, z - 0.42f, z); } }
                if (!inner) { k.Tube(trim, P(x, 7.95f, z), P(x, 7.95f, z - 0.16f), 0.62f, 18); k.Tube(f.Kind == 'b' ? M("#2F6E9A", 0.6f) : gold, P(x, 7.95f, z - 0.16f), P(x, 7.95f, z - 0.24f), 0.36f, 14); }
            }

            // ---------- The roof over it all, or a stone railing ----------
            float skirt = H + 0.9f; if (f.Roof != null) { var tiles = EuroTex.RoofTile(f.Roof); float midZ = z + 17; k.Hip(tiles, P(SX, skirt, midZ), 112, 34, timber ? 8.5f : 6.5f, 0, timber ? 1.6f : 0.7f); for (int i = 0; i < 12; i++) { float x = x0 + 14 + i * 7.6f; if (x > mid0 - 2 && x < mid1 + 2) continue; var o = P(x, skirt + 1.1f, z + 3.4f); k.Block(wall, o, new Vector3(1.7f, 1.7f, 2.6f)); k.Gable(tiles, trim, o + up * 1.7f, 2.6f, 1.7f, 0.8f, 90, 0.18f); k.Block(Town.Fit.HouseGlass, o + new Vector3(0, 0.3f, -1.32f), new Vector3(1, 1.1f, 0.04f)); } }
            else foreach (var (a, b) in new[] { (capped ? x0 + 8.6f : x0, mid0 - 1.4f), (mid1 + 1.4f, capped ? x1 - 8.6f : x1) }) { Town.EuroBalusters(k, trim, P(a, H + 0.9f, z + 0.1f), P(b, H + 0.9f, z + 0.1f), 1.1f); for (float x = a + 4; x < b; x += 8) { k.Cyl(trim, P(x, H + 2, z + 0.1f), 0.2f, 0.25f, 8); k.Dome(trim, P(x, H + 2.2f, z + 0.1f), 0.36f, 0.6f, 10, 4); } }

            // ---------- The ends ----------
            if (capped) foreach (int e in new[] { -1, 1 })
            {
                float a = e < 0 ? x0 - 0.5f : x1 - 8, b = e < 0 ? x0 + 8 : x1 + 0.5f, c = (a + b) / 2, half = (b - a) / 2, front = z - 0.7f, deep = half * 2, top = f.Ends == Ends.Points ? H + 9 : f.Ends == Ends.Domes ? H + 3.6f : H + 2.4f; Solid(a, front, b, z + 0.2f);
                B(k, wall, a, b, 0, top, front, front + deep); B(k, trim, a - 0.12f, b + 0.12f, 0, 1, front - 0.12f, front); foreach (float x in new[] { a + 0.5f, b - 0.5f }) for (float y = 1; y < top - 1; y += 1.3f) B(k, trim, x - 0.5f, x + 0.5f, y, y + 0.95f, front - 0.14f, front); foreach (float y in new[] { 9f, H - 0.3f, top - 0.5f }) foreach (var (p, q) in new[] { (P(a, y, front), P(b, y, front)), (P(b, y, front), P(b, y, front + deep)), (P(a, y, front + deep), P(a, y, front)) }) if (y > H || p.z == q.z) Town.EuroLedge(k, trim, p, q, 0.6f, 0.55f);
                void Tall(float y, float w, float h) { Opening(k, At(c, front, 0), 0, y, w, h, true, trim, Town.Fit.HouseGlass, 0.3f); } Tall(1.6f, 2.8f, 5.6f); Tall(10.2f, 2.2f, H - 12.4f); B(k, trim, c - 2, c + 2, 9.9f, 10.1f, front - 0.9f, front); Town.EuroBalusters(k, iron, P(c - 1.9f, 10.1f, front - 0.8f), P(c + 1.9f, 10.1f, front - 0.8f), 0.9f, true);
                var head = P(c, top, front + half); if (f.Ends == Ends.Points)
                {
                    for (int s = 0; s < 4; s++) { var q = Quaternion.Euler(0, s * 90, 0); foreach (int t in new[] { -1, 0, 1 }) { var o = P(c, H + 2.6f, front + half) + q * new Vector3(t * 1.9f, 0, -half); k.Box(trim, o + up * 1.9f + q * new Vector3(0, 0, -0.04f), new Vector3(1.4f, 4, 0.12f), q, Vector2.one, true, true); k.Box(Town.Fit.HouseGlass, o + up * 1.9f + q * new Vector3(0, 0, -0.12f), new Vector3(0.95f, 3.5f, 0.06f), q, Vector2.one, true, true); } }
                    k.Cyl(cap, head, half * 1.3f, 9.5f, 8, false, 0.5f, 0.12f); k.Cyl(gold, head + up * 9.4f, 0.16f, 1.6f, 8, true, 0.5f, 0.03f); k.Dome(gold, head + up * 9.3f, 0.34f, 0.6f, 8, 4); foreach (int u in new[] { -1, 1 }) foreach (int v in new[] { -1, 1 }) { var o = head + new Vector3(u * (half - 0.5f), 0, v * (half - 0.5f)); k.Cyl(trim, o, 0.42f, 1.4f, 8); k.Cyl(cap, o + up * 1.4f, 0.56f, 1.7f, 8, false, 0.5f, 0.03f); }
                }
                else if (f.Ends == Ends.Pavilions)
                {
                    k.Cyl(cap, head, half * 1.47f, 0.01f, 4, false); for (int s = 0; s < 4; s++) { var q = Quaternion.Euler(0, s * 90, 0); float r = half + 0.35f, n = half - 1.5f; Vector3 V(float x, float y, float d) => head + q * new Vector3(x, y, -d); k.Face(cap, V(-r, 0, r), V(-n, 3.6f, n), V(n, 3.6f, n), V(r, 0, r), Vector2.one * 0.5f); k.Face(cap, V(-n, 3.6f, n), V(0, 4.9f, 0), V(0, 4.9f, 0), V(n, 3.6f, n), Vector2.one * 0.5f); k.Tube(iron, V(-n, 4.3f, n), V(n, 4.3f, n), 0.04f, 5); for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-n, n, i / 6f); k.Tube(iron, V(x, 3.6f, n), V(x, 4.55f, n), 0.03f, 4, true, 0.01f); } }
                    k.Block(trim, head + new Vector3(0, 0, -half - 0.1f), new Vector3(2, 2.4f, 1.8f)); k.Block(Town.Fit.HouseGlass, head + new Vector3(0, 0.45f, -half - 1.02f), new Vector3(1.2f, 1.6f, 0.05f)); Town.EuroPediment(k, trim, cap, head + new Vector3(-1.1f, 2.4f, -half - 1), head + new Vector3(1.1f, 2.4f, -half - 1), 0.8f, 2);
                }
                else
                {
                    k.Cyl(wall, head, half * 0.82f, 2.2f, 20, false); for (int i = 0; i < 10; i++) { float t = i * Mathf.PI / 5; var d = new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)); k.Cyl(trim, head + d * half * 0.84f, 0.16f, 2.1f, 6, false); k.Box(Town.Fit.HouseGlass, head + new Vector3(Mathf.Cos(t + 0.314f), 0, Mathf.Sin(t + 0.314f)) * half * 0.81f + up * 1.1f, new Vector3(0.9f, 1.4f, 0.1f), -(t + 0.314f) * Mathf.Rad2Deg + 90, 1); } k.Cyl(trim, head + up * 2.1f, half * 0.95f, 0.35f, 20);
                    k.Dome(cap, head + up * 2.4f, half * 0.88f, half * 0.95f, 20, 7); for (int i = 0; i < 10; i++) { float t = i * Mathf.PI / 5; Vector3 D(float g) => head + up * 2.4f + new Vector3(Mathf.Cos(t) * Mathf.Cos(g) * half * 0.9f, Mathf.Sin(g) * half * 0.97f, Mathf.Sin(t) * Mathf.Cos(g) * half * 0.9f); for (int j = 0; j < 4; j++) k.Tube(cap, D(j * 0.38f), D((j + 1) * 0.38f), 0.08f, 4, false); } var l = head + up * (2.3f + half * 0.94f); k.Cyl(trim, l, 0.6f, 1.2f, 10); k.Dome(cap, l + up * 1.2f, 0.72f, 0.7f, 10, 4); k.Cyl(gold, l + up * 1.8f, 0.07f, 1.6f, 6, true, 0.5f, 0.02f); k.Dome(gold, l + up * 2, 0.2f, 0.38f, 8, 4);
                }
            }

            // ---------- The middle ----------
            switch (f.Mid)
            {
                case Mid.Pediment:
                case Mid.Attic:
                {
                    // Tall columns from the pavement to the roof stand before the piers between the doors.
                    for (int i = 0; i <= 4; i++) { float x = mid0 + i * 8; Solid(x - 1, z - 2, x + 1, z + 0.1f); B(k, trim, x - 0.95f, x + 0.95f, 0, 1.1f, z - 2, z); if (f.Mid == Mid.Pediment) Town.EuroColumn(k, trim, P(x, 1.1f, z - 1.05f), 0.68f, H - 2.1f, true, 16); else { B(k, trim, x - 0.7f, x + 0.7f, 1.1f, H - 1, z - 1.75f, z); B(k, wall, x - 0.42f, x + 0.42f, 1.8f, H - 1.8f, z - 1.82f, z - 1.75f); } }
                    B(k, trim, mid0 - 1.1f, mid1 + 1.1f, H - 1, H + 0.6f, z - 2.1f, z + 0.5f); Town.EuroLedge(k, trim, P(mid0 - 1.1f, H + 0.5f, z - 2.1f), P(mid1 + 1.1f, H + 0.5f, z - 2.1f), 0.5f, 0.6f); B(k, wall, mid0 - 1, mid1 + 1, H + 0.9f, H + 3.4f, z - 1.9f, z + 3); Letters(P(SX, H + 2.1f, z - 1.96f), 180, name, f.Kind == 'p' ? "#FFFFFF" : "#3B3128", 24, 1.35f);
                    if (f.Mid == Mid.Pediment) { Town.EuroPediment(k, trim, f.Roof != null ? EuroTex.RoofTile(f.Roof) : lead, P(mid0 - 1, H + 3.6f, z - 2), P(mid1 + 1, H + 3.6f, z - 2), 5.2f, 6); Clock(k, At(SX, z - 2, 0), H + 5.5f, 1.25f, white); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 7; j++) k.Dome(gold, P(SX + e * (2.2f + j * 0.75f), H + 4.2f + Mathf.Sin(j * 0.5f) * 0.25f, z - 2.1f), 0.3f - j * 0.02f, 0.42f - j * 0.03f, 6, 3); }
                    else { Town.EuroLedge(k, trim, P(mid0 - 1, H + 3.3f, z - 1.9f), P(mid1 + 1, H + 3.3f, z - 1.9f), 0.7f, 0.8f); B(k, wall, SX - 5, SX + 5, H + 4, H + 7, z - 1.6f, z + 2.6f); Town.EuroLedge(k, trim, P(SX - 5, H + 6.9f, z - 1.6f), P(SX + 5, H + 6.9f, z - 1.6f), 0.5f, 0.6f); Clock(k, At(SX, z - 1.6f, 0), H + 5.5f, 1.15f, white); foreach (float x in new[] { -15f, -9, 9, 15 }) { B(k, trim, SX + x - 0.9f, SX + x + 0.9f, H + 4, H + 4.9f, z - 1.6f, z + 0.2f); Town.EuroStatue(k, trim, P(SX + x, H + 4.9f, z - 0.7f), 3, 180, (int)Mathf.Abs(x) % 4 + (x > 0 ? 1 : 0)); } }
                    break;
                }
                case Mid.Fan:
                {
                    // One great half round of iron and glass over the doors, as wide as three of them.
                    float top = H + 7.4f, cy = 10.2f, r = 10.6f; var q = P(SX, cy, z - 0.9f); Vector3 R(float t, float d, float o) => q + new Vector3(Mathf.Cos(t) * d, Mathf.Sin(t) * d, -o); B(k, wall, mid0, mid1, 9.6f, H + 0.9f, z - 0.9f, z); const int N = 24;
                    B(k, wall, mid0, mid1, H + 0.9f, top, z - 0.9f, z + 4); foreach (int e in new[] { -1, 1 }) { float c = SX + e * 14.9f; B(k, trim, c - 1.1f, c + 1.1f, 9.6f, top + 0.6f, z - 1.25f, z - 0.3f); k.Block(trim, P(c, top + 0.6f, z - 0.3f), new Vector3(2.6f, 0.5f, 2.2f)); k.Dome(f.Kind == 'b' ? lead : gold, P(c, top + 1.1f, z - 0.3f), 0.8f, 1.5f, 12, 5); }
                    for (int i = 0; i < N; i++) { float a = i * Mathf.PI / N, b = a + Mathf.PI / N; k.Tri(Town.Fit.HouseGlass, R(0, 0, 0.05f), R(b, r, 0.05f), R(a, r, 0.05f), new Vector2(0.5f, 0), new Vector2(0.5f + Mathf.Cos(b) / 2, Mathf.Sin(b) / 2), new Vector2(0.5f + Mathf.Cos(a) / 2, Mathf.Sin(a) / 2)); k.Tube(trim, R(a, r + 0.35f, 0), R(b, r + 0.35f, 0), 0.5f, 7, false); k.Tube(iron, R(a, r * 0.66f, 0.08f), R(b, r * 0.66f, 0.08f), 0.07f, 5, false); k.Tube(iron, R(a, r * 0.33f, 0.08f), R(b, r * 0.33f, 0.08f), 0.07f, 5, false); if (i % 2 == 0 && i > 0) k.Tube(iron, R(a, 0, 0.08f), R(a, r, 0.08f), i % 6 == 0 ? 0.13f : 0.06f, 5, false); if (i % 2 == 1) k.Box(f.Kind == 'b' ? trim : wall, R((a + b) / 2, r + 1.35f, 0.04f), new Vector3(0.9f, 1.5f, 0.3f), Quaternion.Euler(0, 0, (a + b) / 2 * Mathf.Rad2Deg - 90), Vector2.one, true, true); }
                    B(k, trim, mid0, mid1, 9.55f, 10.25f, z - 1.3f, z - 0.5f); Town.EuroLedge(k, trim, P(mid0 + 2.2f, top - 0.2f, z - 0.9f), P(mid1 - 2.2f, top - 0.2f, z - 0.9f), 0.8f, 0.8f); Clock(k, At(SX, z - 1.1f, 0), top + 2.1f, 1.3f, white); B(k, wall, SX - 2.4f, SX + 2.4f, top + 0.6f, top + 3.8f, z - 0.95f, z + 1.4f); Town.EuroPediment(k, trim, lead, P(SX - 2.5f, top + 3.9f, z - 1), P(SX + 2.5f, top + 3.9f, z - 1), 1.3f, 2.4f);
                    B(k, dark, mid0 + 3, mid1 - 3, 7.32f, 8.72f, z - 4.72f, z - 4.58f); B(k, gold, mid0 + 2.9f, mid1 - 2.9f, 8.72f, 8.82f, z - 4.76f, z - 4.54f); Letters(P(SX, 8.02f, z - 4.78f), 180, name, "#F6E7BE", 24, 1); break;
                }
                case Mid.Turret:
                {
                    B(k, wall, mid0 + 1, mid1 - 1, H + 0.9f, H + 3.6f, z - 0.4f, z + 4); Town.EuroLedge(k, trim, P(mid0 + 1, H + 3.4f, z - 0.4f), P(mid1 - 1, H + 3.4f, z - 0.4f), 0.6f, 0.7f); Letters(P(SX, H + 2.1f, z - 0.48f), 180, name, f.Kind == 'p' || f.Kind == 'b' ? "#FFFFFF" : "#3B3128", 24, 1.35f);
                    foreach (int e in new[] { -1, 1 }) { for (int j = 0; j < 6; j++) { float a = j * 0.26f, b = a + 0.26f; Vector3 C(float t) => P(SX + e * (3.4f + 6.4f * Mathf.Sin(t)), H + 4 + 4 * (1 - Mathf.Sin(t)) * Mathf.Cos(t), z + 0.6f); k.Tube(trim, C(a), C(b), 0.42f, 7); } k.Cyl(trim, P(SX + e * 13.6f, H + 4, z + 0.6f), 0.5f, 0.8f, 10); k.Dome(trim, P(SX + e * 13.6f, H + 4.8f, z + 0.6f), 0.7f, 1.1f, 12, 5); }
                    B(k, wall, SX - 3, SX + 3, H + 4, H + 9.4f, z - 0.6f, z + 5); foreach (int e in new[] { -1, 1 }) { B(k, trim, SX + e * 2.6f - 0.45f, SX + e * 2.6f + 0.45f, H + 4, H + 9.4f, z - 0.8f, z - 0.6f); } Clock(k, At(SX, z - 0.6f, 0), H + 6.8f, 1.7f, white); foreach (var (p, q) in new[] { (P(SX - 3, H + 9.2f, z - 0.6f), P(SX + 3, H + 9.2f, z - 0.6f)), (P(SX + 3, H + 9.2f, z - 0.6f), P(SX + 3, H + 9.2f, z + 5)), (P(SX - 3, H + 9.2f, z + 5), P(SX - 3, H + 9.2f, z - 0.6f)) }) Town.EuroLedge(k, trim, p, q, 0.6f, 0.6f);
                    k.Hip(cap, P(SX, H + 9.8f, z + 2.2f), 6, 5.6f, 2.6f, 0, 0.5f); var o = P(SX, H + 11.6f, z + 2.2f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; k.Cyl(trim, o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.95f, 0.12f, 2, 6, false); } k.Dome(gold, o + up * 1, 0.42f, 0.62f, 10, 4); k.Cyl(trim, o + up * 2, 1.25f, 0.2f, 12); k.Dome(cap, o + up * 2.2f, 1.2f, 1.3f, 12, 5); k.Cyl(gold, o + up * 3.4f, 0.07f, 1.6f, 6, true, 0.5f, 0.02f); break;
                }
                case Mid.Tower:
                {
                    // The clock tower stands off to one side, as on the real ones.
                    B(k, wall, mid0 + 1, mid1 - 1, H + 0.9f, H + 3.4f, z - 0.4f, z + 3); Town.EuroLedge(k, trim, P(mid0 + 1, H + 3.2f, z - 0.4f), P(mid1 - 1, H + 3.2f, z - 0.4f), 0.6f, 0.7f); Letters(P(SX, H + 2.1f, z - 0.48f), 180, name, "#3B3128", 24, 1.3f); for (int i = 0; i < 5; i++) { float x = SX - 12 + i * 6; if (i == 2) { Town.EuroPediment(k, trim, lead, P(x - 3, H + 4, z - 0.3f), P(x + 3, H + 4, z - 0.3f), 1.8f, 2); continue; } k.Dome(trim, P(x, H + 3.8f, z + 0.3f), 0.5f, 1, 10, 4); }
                    float tx = SX + 24, tz = z + 3.4f, w = 4, h = H + 21; var t = K(tx, tz); B(t, wall, tx - w, tx + w, H - 1, h, tz - w, tz + w); foreach (float y in new[] { H + 7f, H + 14, h - 0.4f }) foreach (int s in new[] { 0, 1, 2, 3 }) { var q = Quaternion.Euler(0, s * 90, 0); Town.EuroLedge(t, trim, P(tx, y, tz) + q * new Vector3(-w, 0, -w), P(tx, y, tz) + q * new Vector3(w, 0, -w), 0.7f, 0.6f); }
                    for (int s = 0; s < 4; s++) { float yaw = s * 90; var q = Quaternion.Euler(0, yaw, 0); var g = new Site(L, P(tx, 0, tz) + q * new Vector3(0, 0, -w), yaw); Clock(t, g, H + 17.6f, 2.3f, white); foreach (float u in new[] { -1.9f, 0, 1.9f }) Opening(t, g, u, H + 8.6f, 1.1f, 4.2f, true, trim, Town.Fit.HouseGlass, 0.25f); if (s != 2) Opening(t, g, 0, H + 2, 1.8f, 3.8f, true, trim, Town.Fit.HouseGlass, 0.25f); foreach (int e in new[] { -1, 1 }) t.Box(trim, P(tx, (H + h) / 2, tz) + q * new Vector3(e * (w - 0.4f), 0, -w - 0.05f), new Vector3(0.8f, h - H, 0.24f), q, Vector2.one * 0.5f, true, true); }
                    var hat = P(tx, h + 0.3f, tz); t.Cyl(cap, hat, w * 1.48f, 3.2f, 8, false, 0.5f, w * 0.72f); t.Cyl(trim, hat + up * 3.2f, w * 0.78f, 0.3f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; t.Cyl(trim, hat + up * 3.5f + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w * 0.62f, 0.2f, 2.6f, 6, false); } t.Dome(gold, hat + up * 4.2f, 0.8f, 1.1f, 12, 4); t.Cyl(cap, hat + up * 6.1f, w * 0.86f, 7, 8, false, 0.5f, 0.1f); t.Cyl(gold, hat + up * 13, 0.12f, 1.8f, 6, true, 0.5f, 0.02f); t.Dome(gold, hat + up * 12.9f, 0.3f, 0.5f, 8, 4); break;
                }
                case Mid.Chalet:
                {
                    // A wide timber gable with a balcony full of flowers under it.
                    var tiles = EuroTex.RoofTile(f.Roof); float y0 = H + 0.9f, rise = 8.5f, half = 15, o = z - 1.2f; B(k, wall, mid0 + 1, mid1 - 1, 9.6f, y0, o, z); k.Tri(wall, P(SX - half, y0, o), P(SX, y0 + rise, o), P(SX + half, y0, o), Vector2.zero, new Vector2(7.5f, 4.2f), new Vector2(15, 0));
                    k.Gable(tiles, null, P(SX, y0, z + 7), 19, half * 2, rise, 90, 1.7f); for (int i = 1; i < 10; i++) { float x = -half + i * half / 5, h = rise * (1 - Mathf.Abs(x) / half); B(k, trim, SX + x - 0.16f, SX + x + 0.16f, y0, y0 + h - 0.15f, o - 0.12f, o); } foreach (float v in new[] { 0.3f, 0.62f }) B(k, trim, SX - half * (1 - v) + 0.3f, SX + half * (1 - v) - 0.3f, y0 + rise * v - 0.16f, y0 + rise * v + 0.16f, o - 0.16f, o); foreach (int e in new[] { -1, 1 }) { var a = P(SX + e * (half + 1.5f), y0 - 0.9f, o - 1.5f); var b = P(SX, y0 + rise - 0.05f, o - 1.5f); var d = b - a; k.Box(trim, (a + b) / 2, new Vector3(0.22f, 0.62f, d.magnitude), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true); for (int i = 0; i < 4; i++) { float x = SX + e * (3 + i * 3.6f); k.Tube(trim, P(x, y0 - 1.9f, o), P(x, y0 - 0.5f, o - 1.4f), 0.11f, 5); } }
                    B(k, trim, mid0 + 1, mid1 - 1, 9.5f, 9.75f, o - 1.3f, o); B(k, trim, mid0 + 1, mid1 - 1, 10.65f, 10.78f, o - 1.34f, o - 1.2f); for (float x = mid0 + 1.2f; x < mid1 - 1; x += 0.42f) B(k, trim, x - 0.11f, x + 0.11f, 9.75f, 10.65f, o - 1.3f, o - 1.25f); for (float x = mid0 + 1.5f; x < mid1 - 1.2f; x += 0.5f) { k.Dome(green, P(x, 10.7f, o - 1.45f), 0.3f, 0.3f, 6, 2); k.Dome(M((int)(x * 2) % 3 == 0 ? "#F4F1E8" : "#D8243A"), P(x + 0.1f, 10.72f, o - 1.58f), 0.22f, 0.26f, 6, 2); }
                    for (int i = 0; i < 5; i++) { float x = SX - 11.2f + i * 5.6f; B(k, trim, x - 1.05f, x + 1.05f, 9.8f, 13.4f, o - 0.1f, o); foreach (int e in new[] { -1, 1 }) { B(k, Town.Fit.HouseGlass, x + e * 0.47f - 0.4f, x + e * 0.47f + 0.4f, 10, 13.2f, o - 0.14f, o - 0.1f); B(k, M("#3E6A4A", 0.2f), x + e * 1.45f - 0.38f, x + e * 1.45f + 0.38f, 9.8f, 13.4f, o - 0.1f, o); } }
                    B(k, trim, SX - 11, SX + 11, y0 + 0.5f, y0 + 2.1f, o - 0.3f, o - 0.1f); Letters(P(SX, y0 + 1.3f, o - 0.36f), 180, name, "#F6E7BE", 20, 1.15f); Clock(k, At(SX, o - 0.1f, 0), y0 + 4.1f, 1.25f, white); break;
                }
            }

            // ---------- A roof of iron and glass over the doors ----------
            if (!giant)
            {
                float out_ = 4.6f, y = 7.15f; for (int i = 0; i < 16; i++) { float a = mid0 + i * 2, b = a + 2; Vector3 U(float x, float d) => P(x, y + 0.9f * (1 - d / out_), z - d); k.Quad(glass, U(a, out_), U(a, 0.1f), U(b, 0.1f), U(b, out_), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(glass, U(b, out_), U(b, 0.1f), U(a, 0.1f), U(a, out_), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tube(iron, U(a, 0), U(a, out_), i % 4 == 0 ? 0.09f : 0.04f, 5); if (i % 4 == 0) { k.Tube(iron, P(a, y - 1.5f, z), P(a, y + 0.1f, z - out_ * 0.7f), 0.07f, 5); k.Dome(warm, P(a + 4, y - 0.62f, z - out_ + 0.25f), 0.2f, 0.34f, 8, 3); k.Tube(iron, P(a + 4, y - 0.3f, z - out_ + 0.25f), P(a + 4, y + 0.05f, z - out_ + 0.25f), 0.025f, 4); } k.Tri(iron, P(a + 0.1f, y, z - out_ - 0.02f), P(b - 0.1f, y, z - out_ - 0.02f), P(a + 1, y - 0.42f, z - out_ - 0.02f), Vector2.zero, Vector2.right, Vector2.up); k.Tri(iron, P(b - 0.1f, y, z - out_ - 0.02f), P(a + 0.1f, y, z - out_ - 0.02f), P(a + 1, y - 0.42f, z - out_ - 0.02f), Vector2.zero, Vector2.right, Vector2.up); }
                B(k, iron, mid0 - 0.05f, mid1 + 0.05f, y - 0.06f, y + 0.16f, z - out_ - 0.06f, z - out_ + 0.06f); k.Tube(iron, P(mid1, y + 0.9f, z), P(mid1, y, z - out_), 0.09f, 5);
            }
        }
    }
}
