using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// How a garage is dressed so it belongs on its street: brick and white trim on Maple Lane, steel and glass
    /// downtown, stucco and clay tiles by the sea, logs in the mountains, a stone arch in Italy, red timber in the
    /// Swedish islands. The building part is TownBasement.cs.
    public class GarageStyle
    {
        public enum Rails { Brass, Iron, Glass, Timber, Guard, Stone }
        public enum Gate { None, Iron, Gable, Canopy, Arch, Beams, Logs }
        public enum Plants { None, Hedge, Flowers, Cactus, Heather }

        public string Wall = "ashlar", Trim = "ashlar", TrimHex = "#EAE3D3";      // the walls of the cut and their caps
        public Rails Rail; public string RailHex = "#C9A45C";
        public Gate Over; public string GateHex = "#23262C", RoofSet = "shingle", RoofHex = "#4A4640";
        public Plants On; public string BloomHex = "#C8322B";
        public string Metal = "#C9A45C", Glow = "#FFC98A";
        public string Inside = "concrete", InsideHex = "#D5D2CA", Slats = "#8A5E3C", Lobby = "marble", LobbyHex = "#ECE7DC";

        public static readonly Dictionary<string, GarageStyle> All = new Dictionary<string, GarageStyle>
        {
            // The Vantage downtown keeps its stone and brass.
            ["tower"] = new GarageStyle(),
            // Maple Lane and Willow: brick piers, white caps, a little shingled roof over the way in.
            ["lane"] = new GarageStyle { Wall = "brick", TrimHex = "#F0ECE2", Rail = Rails.Iron, RailHex = "#1E2124", Over = Gate.Gable, GateHex = "#F2EFE6", RoofHex = "#4B4F55", On = Plants.Hedge, Metal = "#2A2D31", Inside = "brick", InsideHex = "#D9D4CA", Slats = "#9C6B43", Lobby = "terrazzo", LobbyHex = "#DAD5C9" },
            // Main Street: old brick, and an iron arch with bulbs along it.
            ["main"] = new GarageStyle { Wall = "brick", TrimHex = "#E4DCCB", Rail = Rails.Iron, RailHex = "#1E2A26", Over = Gate.Iron, GateHex = "#1E2A26", On = Plants.Flowers, BloomHex = "#D8574A", Metal = "#B08A4A", Inside = "brick", InsideHex = "#C9A894", Slats = "#7A4E31", Lobby = "terrazzo", LobbyHex = "#D6CDBC" },
            // A stone cottage: fieldstone and weathered timber.
            ["cottage"] = new GarageStyle { TrimHex = "#B9B3A6", Rail = Rails.Timber, RailHex = "#6E5640", Over = Gate.Gable, GateHex = "#6E5640", RoofHex = "#5C5348", On = Plants.Flowers, BloomHex = "#E98BB0", Metal = "#3A332C", Slats = "#8A6440", Lobby = "slabs", LobbyHex = "#CFC6B4" },
            // Maple City and Silver Bay: smooth concrete, glass and a steel canopy with a line of light.
            ["city"] = new GarageStyle { Wall = "concrete", Trim = "concrete", TrimHex = "#E3E5E6", Rail = Rails.Glass, RailHex = "#AEB6BE", Over = Gate.Canopy, GateHex = "#23282E", On = Plants.Hedge, Metal = "#AEB6BE", Glow = "#DDEBFF", InsideHex = "#DDE0E2", Slats = "#3C444D", Lobby = "terrazzo", LobbyHex = "#C9CED2" },
            // The docks: raw concrete, crash rail, corrugated steel.
            ["port"] = new GarageStyle { Wall = "concrete", Trim = "concrete", TrimHex = "#C9C7C0", Rail = Rails.Guard, RailHex = "#A8AEB2", Over = Gate.Canopy, GateHex = "#C2701E", Metal = "#8C949A", Glow = "#FFE0A8", Inside = "concrete", InsideHex = "#C4C3BD", Slats = "#5B6670", Lobby = "concrete", LobbyHex = "#B4B6B6" },
            // Palm Shores: white stucco, clay tiles, a soft arch.
            ["shore"] = new GarageStyle { Wall = "stucco", Trim = "slabs", TrimHex = "#E9DCC2", Rail = Rails.Stone, Over = Gate.Arch, GateHex = "#F7F2E6", RoofSet = "rooftile", RoofHex = "#B8623E", On = Plants.Flowers, BloomHex = "#D8408A", Metal = "#C9A45C", Glow = "#FFD9A0", Inside = "stucco", InsideHex = "#F1EADB", Slats = "#B48A5C", Lobby = "tile", LobbyHex = "#E7D9C0" },
            // Pinecrest: fieldstone and whole logs, with room for the snow on top.
            ["pine"] = new GarageStyle { TrimHex = "#A39C8E", Rail = Rails.Timber, RailHex = "#6B4528", Over = Gate.Logs, GateHex = "#7A5030", RoofHex = "#3E4A3E", On = Plants.Heather, BloomHex = "#8E3B2E", Metal = "#2B2622", Inside = "ashlar", InsideHex = "#C4BCAC", Slats = "#8A5E3C", Lobby = "slabs", LobbyHex = "#B9AE9C" },
            // The Flats and the desert road: adobe, round beams and a neon line.
            ["desert"] = new GarageStyle { Wall = "stucco", Trim = "stucco", TrimHex = "#D9B48A", Rail = Rails.Stone, Over = Gate.Beams, GateHex = "#C99A6E", RoofHex = "#6B4A32", On = Plants.Cactus, Metal = "#8A5A3C", Glow = "#FFB070", Inside = "stucco", InsideHex = "#E0C6A2", Slats = "#8A5E3C", Lobby = "tile", LobbyHex = "#C98A62" },
            // Texas: limestone, cedar rails and a barn's gable, bluebonnets on the wall.
            ["ranch"] = new GarageStyle { TrimHex = "#D9CBAE", Rail = Rails.Timber, RailHex = "#6E4A2E", Over = Gate.Gable, GateHex = "#8A2E22", RoofHex = "#5B5F62", On = Plants.Flowers, BloomHex = "#4F5FB8", Metal = "#2B2622", Glow = "#FFC98A", Inside = "ashlar", InsideHex = "#DCCFB4", Slats = "#8A5A36", Lobby = "slabs", LobbyHex = "#CDBFA4" },
            // Rome and the lagoon: pale stone, an arch with a keystone, black iron.
            ["roma"] = new GarageStyle { TrimHex = "#EFE6D2", Rail = Rails.Iron, RailHex = "#1C1D1F", Over = Gate.Arch, GateHex = "#E2CFA8", RoofSet = null, On = Plants.Flowers, BloomHex = "#C8322B", Metal = "#B08D4C", Inside = "stucco", InsideHex = "#E9D3AE", Slats = "#6B4A32", Lobby = "marble", LobbyHex = "#E8DFCE" },
            // The hills and the coast: rough golden stone under clay tiles.
            ["toscana"] = new GarageStyle { TrimHex = "#D8C29A", Rail = Rails.Stone, Over = Gate.Arch, GateHex = "#C9A97A", RoofSet = "rooftile", RoofHex = "#A85A3A", On = Plants.Flowers, BloomHex = "#7A5CB8", Metal = "#5A4632", Inside = "ashlar", InsideHex = "#D9C39C", Slats = "#6B4A32", Lobby = "tile", LobbyHex = "#B9694A" },
            // The old town in Sweden: granite, warm plaster and a green copper edge.
            ["stan"] = new GarageStyle { TrimHex = "#8E8A84", Rail = Rails.Iron, RailHex = "#22282A", Over = Gate.Arch, GateHex = "#D9A05A", RoofSet = "brushed", RoofHex = "#6FA08C", On = Plants.Heather, BloomHex = "#B06AA8", Metal = "#6FA08C", Inside = "stucco", InsideHex = "#E6CFA2", Slats = "#A9825A", Lobby = "slabs", LobbyHex = "#A8A59E" },
            // The islands and the lakes: red boards, white corners, dark roof.
            ["stuga"] = new GarageStyle { TrimHex = "#A7A39B", Rail = Rails.Timber, RailHex = "#F1EEE6", Over = Gate.Gable, GateHex = "#9C2F22", RoofHex = "#2F3133", On = Plants.Heather, BloomHex = "#B06AA8", Metal = "#2B2E30", Inside = "boards", InsideHex = "#E9E4D8", Slats = "#C9A67A", Lobby = "slabs", LobbyHex = "#B4B1AA" },
        };
        public static GarageStyle Of(Basement b) => All.TryGetValue(b.Style, out var s) ? s : All["tower"];
    }

    public partial class Town
    {
        /// What stands along the cut, on its caps: from a to z on side s.
        static void GarageRail(Kit k, GarageStyle st, float mid, float a, float z, bool post)
        {
            var m = st.Rail == GarageStyle.Rails.Timber ? Surf.Get("timber", st.RailHex) : st.Rail == GarageStyle.Rails.Guard ? Shapes.Mat(Shapes.Hex(st.RailHex), 0.6f) : Shapes.Mat(Shapes.Hex(st.RailHex), 0.7f); float len = z - a, c = (a + z) / 2;
            switch (st.Rail)
            {
                case GarageStyle.Rails.Brass: k.Tube(m, V(mid, 1.18f, a), V(mid, 1.18f, z), 0.035f, 8, false); if (post) k.Cyl(m, V(mid, 0.85f, a), 0.022f, 0.33f, 8); break;
                case GarageStyle.Rails.Iron:
                    foreach (float y in new[] { 0.95f, 1.36f }) k.Box(m, V(mid, y, c), V(0.035f, 0.03f, len), 0, 0.5f, true, true);
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.24f)); for (int i = 0; i < n; i++) k.Cyl(m, V(mid, 0.85f, a + (i + 0.5f) * len / n), 0.012f, 0.6f, 5, true, 0.5f, 0.004f);
                    if (post) { k.Box(m, V(mid, 1.15f, a), V(0.06f, 0.6f, 0.06f)); k.Dome(m, V(mid, 1.45f, a), 0.05f, 0.08f, 8, 3); }
                    break;
                case GarageStyle.Rails.Glass:
                    k.Box(GarageGlass, V(mid, 1.13f, c), V(0.02f, 0.46f, len - 0.05f)); k.Box(m, V(mid, 1.38f, c), V(0.06f, 0.035f, len), 0, 0.5f, true, true); k.Box(m, V(mid, 0.88f, c), V(0.08f, 0.06f, len), 0, 0.5f, true, false);
                    break;
                case GarageStyle.Rails.Timber:
                    foreach (float y in new[] { 1.04f, 1.3f }) k.Box(m, V(mid, y, c), V(0.06f, 0.12f, len), 0, 0.5f, true, true); if (post) k.Box(m, V(mid, 1.13f, a), V(0.13f, 0.56f, 0.13f));
                    break;
                case GarageStyle.Rails.Guard:
                    foreach (float y in new[] { 1.05f, 1.2f }) k.Tube(m, V(mid, y, a), V(mid, y, z), 0.055f, 6, false); k.Box(m, V(mid, 1.125f, c), V(0.03f, 0.3f, len), 0, 0.5f, true, true); if (post) k.Box(m, V(mid, 1.05f, a), V(0.1f, 0.4f, 0.14f));
                    break;
                default: break;      // the wall itself is the parapet
            }
        }
        static readonly Material GarageGlass = Shapes.Mat(new Color(0.78f, 0.88f, 0.9f, 0.32f), 0.95f);

        /// What stands at the top of the ramp: posts, lamps and the gate over the way in. Everything is over the caps
        /// of the walls or 3.4 m up, so it's never in a car's way.
        void GarageGate(Basement b, GarageStyle st, Transform g, Kit k, float yaw)
        {
            float X = b.RampX, W = b.Wall, z = b.RampA - 0.1f, half = W + 0.2f; var stone = Surf.Get(st.Wall, b.Stone); var trim = Surf.Get(st.Trim, st.TrimHex); var dark = Shapes.Mat(Shapes.Hex("#23262C"), 0.5f); var warm = Shapes.Glow(Shapes.Hex(st.Glow)); var metal = Shapes.Mat(Shapes.Hex(st.Metal), 0.7f);
            void Lantern(Vector3 foot, float s = 1)
            {
                k.Box(dark, foot + V(0, 0.04f, 0) * s, V(0.3f, 0.08f, 0.3f) * s); k.Box(warm, foot + V(0, 0.27f, 0) * s, V(0.22f, 0.38f, 0.22f) * s, 0, 0.5f, true, true); k.Cyl(dark, foot + V(0, 0.46f, 0) * s, 0.24f * s, 0.16f * s, 4, true, 0.5f, 0.03f);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(dark, foot + V(e * 0.13f, 0.27f, f * 0.13f) * s, V(0.025f, 0.38f, 0.025f) * s);
            }
            void Hung(float x, float y, float at) { k.Tube(dark, V(x, y, at), V(x, y - 0.3f, at), 0.012f, 5, false); Lantern(V(x, y - 0.78f, at), 0.8f); }
            // The name on the gate, seen from the street.
            void Name(float y, float at, float w, float h) => Sign(g.TransformPoint(V(X, y, at)), 180 + yaw, b.Sign, b.Accent, w, h, g);
            float roof = 3.5f;
            switch (st.Over)
            {
                case GarageStyle.Gate.None:
                    foreach (int s in new[] { -1, 1 }) { float px = X + s * half; k.Box(stone, V(px, 0.75f, z), V(0.62f, 1.6f, 0.62f)); k.Box(trim, V(px, 1.6f, z), V(0.74f, 0.1f, 0.74f), 0, 0.5f, true, true); Lantern(V(px, 1.65f, z)); }
                    break;
                case GarageStyle.Gate.Iron:
                {
                    var iron = Shapes.Mat(Shapes.Hex(st.GateHex), 0.55f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        float px = X + s * half; k.Box(stone, V(px, 0.95f, z), V(0.66f, 2.0f, 0.66f)); foreach (float y in new[] { 0.28f, 1.95f }) k.Box(trim, V(px, y, z), V(0.78f, 0.12f, 0.78f), 0, 0.5f, true, true);
                        foreach (int e in new[] { -1, 1 }) k.Box(iron, V(px, 2.75f, z + e * 0.16f), V(0.07f, 1.5f, 0.07f)); for (int i = 0; i < 3; i++) k.Box(iron, V(px, 2.25f + i * 0.45f, z), V(0.05f, 0.05f, 0.34f), 0, 0.5f, true, true); Lantern(V(px, 3.5f, z), 0.8f);
                    }
                    // Two ribs in a flat arch, bars between them, and a bulb every half meter.
                    Vector3 L(float t, float up, float e) => V(X + Mathf.Lerp(-half, half, t), 3.42f + 0.75f * Mathf.Sin(t * Mathf.PI) + up, z + e); const int n = 14;
                    for (int i = 0; i < n; i++)
                    {
                        float t0 = i / (float)n, t1 = (i + 1) / (float)n; foreach (int e in new[] { -1, 1 }) foreach (float up in new[] { 0f, 0.42f }) k.Tube(iron, L(t0, up, e * 0.16f), L(t1, up, e * 0.16f), 0.028f, 6, false);
                        if (i > 0) { foreach (int e in new[] { -1, 1 }) k.Tube(iron, L(t0, 0, e * 0.16f), L(t0, 0.42f, e * 0.16f), 0.014f, 5, false); k.Tube(iron, L(t0, 0.42f, -0.16f), L(t0, 0.42f, 0.16f), 0.014f, 5, false); }
                        k.Dome(warm, L(t0 + 0.5f / n, 0.45f, -0.16f), 0.05f, 0.09f, 8, 3);
                    }
                    Name(4.5f, z - 0.24f, 3.0f, 0.62f); k.Box(iron, V(X, 4.5f, z - 0.17f), V(3.1f, 0.72f, 0.05f), 0, 0.5f, true, true);
                    break;
                }
                case GarageStyle.Gate.Gable:
                {
                    var wood = b.Style == "cottage" ? Surf.Get("timber", st.GateHex) : Surf.Get("boards", st.GateHex); var edge = b.Style == "stuga" ? Look.Paint("#F4F1E9") : wood; var tiles = Surf.Get(st.RoofSet, st.RoofHex); const float deep = 1.3f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float px = X + s * half; k.Box(stone, V(px, 0.62f, z + 0.3f), V(0.66f, 1.34f, deep)); k.Box(trim, V(px, 1.33f, z + 0.3f), V(0.78f, 0.1f, deep + 0.12f), 0, 0.5f, true, true);
                        foreach (float e in new[] { -0.4f, 1.0f }) { k.Box(edge, V(px, (1.38f + roof) / 2, z + e), V(0.18f, roof - 1.38f, 0.18f)); k.Tube(edge, V(px, roof - 0.75f, z + e), V(px - s * 0.7f, roof - 0.05f, z + e), 0.055f, 6, false); }
                        Hung(px - s * 0.42f, roof - 0.02f, z - 0.4f);
                    }
                    foreach (float e in new[] { -0.4f, 1.0f }) k.Box(edge, V(X, roof + 0.1f, z + e), V(half * 2 + 0.5f, 0.24f, 0.2f), 0, 0.5f, true, true);
                    k.Gable(tiles, wood, V(X, roof + 0.22f, z + 0.3f), deep + 0.2f, half * 2 + 0.4f, 1.15f, 90, 0.35f);
                    foreach (int s in new[] { -1, 1 }) k.Box(edge, V(X + s * (half + 0.2f) / 2, roof + 0.22f + 0.6f, z - 0.68f), V(Mathf.Sqrt((half + 0.55f) * (half + 0.55f) + 1.3f * 1.3f), 0.16f, 0.06f), Quaternion.Euler(0, 0, -s * Mathf.Atan2(1.15f, half + 0.2f) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true);
                    Name(roof + 0.1f, z - 0.53f, Mathf.Min(4.2f, half * 1.6f), 0.4f);
                    break;
                }
                case GarageStyle.Gate.Canopy:
                {
                    var steel = Shapes.Mat(Shapes.Hex(st.GateHex), 0.6f); const float deep = 1.7f; bool port = b.Style == "port";
                    foreach (int s in new[] { -1, 1 })
                    {
                        float px = X + s * half; k.Box(stone, V(px, 0.5f, z + 0.4f), V(0.5f, 1.1f, deep)); foreach (float e in new[] { -0.3f, 1.1f }) { k.Box(steel, V(px, (1.05f + roof) / 2, z + e), V(0.14f, roof - 1.05f, 0.2f)); k.Box(metal, V(px, 1.07f, z + e), V(0.3f, 0.04f, 0.36f), 0, 0.5f, true, true); }
                        k.Box(warm, V(px - s * 0.08f, 2.2f, z - 0.3f), V(0.02f, 2.1f, 0.06f), 0, 0.5f, true, true);      // a line of light up each leg
                        if (port) for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? Shapes.Mat(Shapes.Hex("#F2C230"), 0.4f) : dark, V(px, 1.2f + i * 0.16f, z - 0.41f), V(0.15f, 0.16f, 0.02f), 0, 0.5f, true, true);
                    }
                    k.Box(steel, V(X, roof + 0.18f, z + 0.4f), V(half * 2 + 1.0f, 0.34f, deep + 0.6f), 0, 0.5f, true, true); k.Box(metal, V(X, roof + 0.37f, z + 0.4f), V(half * 2 + 1.06f, 0.05f, deep + 0.66f), 0, 0.5f, true, true);
                    foreach (float e in new[] { -0.6f, 1.4f }) k.Box(warm, V(X, roof, z + e), V(half * 2 + 0.6f, 0.02f, 0.06f), 0, 0.5f, false, true); if (port) k.Box(Surf.Get("corrugated", "#B9BEC1"), V(X, roof + 0.44f, z + 0.4f), V(half * 2 + 1.2f, 0.08f, deep + 0.8f), 0, 0.5f, true, true);
                    Name(roof + 0.75f, z - 0.42f, Mathf.Min(4.6f, half * 1.7f), 0.66f); foreach (int s in new[] { -1, 1 }) k.Box(steel, V(X + s * 1.2f, roof + 0.55f, z - 0.34f), V(0.06f, 0.5f, 0.06f));
                    break;
                }
                case GarageStyle.Gate.Arch:
                {
                    var wall = st.Wall == "stucco" || b.Style == "stan" || b.Style == "roma" ? Surf.Get("stucco", st.GateHex) : Surf.Get(st.Wall, st.GateHex); const float thick = 0.62f, high = 4.35f; const int n = 14;
                    float Curve(float t) => 2.7f + 1.0f * Mathf.Sqrt(Mathf.Max(0, 1 - (t * 2 - 1) * (t * 2 - 1))); float w = half - 0.3f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float px = X + s * half; k.Box(wall, V(px, high / 2, z), V(0.62f, high, thick)); k.Box(stone, V(px, 0.55f, z), V(0.74f, 1.1f, thick + 0.12f)); k.Box(trim, V(px, 1.13f, z), V(0.8f, 0.08f, thick + 0.18f), 0, 0.5f, true, true); k.Box(trim, V(px, 2.66f, z), V(0.72f, 0.12f, thick + 0.1f), 0, 0.5f, true, true);
                        k.Tube(dark, V(px, 2.5f, z - thick / 2), V(px, 2.5f, z - thick / 2 - 0.32f), 0.02f, 6); Lantern(V(px, 1.92f, z - thick / 2 - 0.32f), 0.9f);
                    }
                    for (int i = 0; i < n; i++)
                    {
                        float t0 = i / (float)n, t1 = (i + 1) / (float)n, x0 = X + Mathf.Lerp(-w, w, t0), x1 = X + Mathf.Lerp(-w, w, t1), y0 = Curve(t0), y1 = Curve(t1); Vector2 T(float x, float y) => new Vector2(x, y) / 2;
                        // Front, back, and the underside of the arch.
                        float f = z - thick / 2, r = z + thick / 2; k.Quad(wall, V(x0, y0, f), V(x0, high, f), V(x1, high, f), V(x1, y1, f), T(x0, y0), T(x0, high), T(x1, high), T(x1, y1)); k.Quad(wall, V(x1, y1, r), V(x1, high, r), V(x0, high, r), V(x0, y0, r), T(x1, y1), T(x1, high), T(x0, high), T(x0, y0));
                        k.Quad(wall, V(x0, y0, r), V(x0, y0, f), V(x1, y1, f), V(x1, y1, r), T(r, x0), T(f, x0), T(f, x1), T(r, x1));
                        // The stones of the arch stand a little proud.
                        var c = V((x0 + x1) / 2, (y0 + y1) / 2 + 0.14f, f - 0.02f); k.Box(trim, c, V(new Vector2(x1 - x0, y1 - y0).magnitude + 0.01f, 0.28f, 0.06f), Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true);
                    }
                    k.Box(trim, V(X, 3.93f, z - thick / 2 - 0.05f), V(0.36f, 0.6f, 0.12f), 0, 0.5f, true, true);
                    if (st.RoofSet == null) { k.Box(trim, V(X, high + 0.07f, z), V(half * 2 + 0.9f, 0.16f, thick + 0.3f), 0, 0.5f, true, true); k.Box(trim, V(X, high + 0.21f, z), V(half * 2 + 1.1f, 0.12f, thick + 0.46f), 0, 0.5f, true, true); }
                    else { k.Box(trim, V(X, high + 0.05f, z), V(half * 2 + 0.8f, 0.12f, thick + 0.2f), 0, 0.5f, true, true); k.Gable(Surf.Get(st.RoofSet, st.RoofHex), wall, V(X, high + 0.1f, z), half * 2 + 0.7f, thick + 0.1f, 0.34f, 0, 0.18f); }
                    break;
                }
                case GarageStyle.Gate.Beams:
                {
                    var adobe = Surf.Get("stucco", st.GateHex); var log = Surf.Get("timber", st.RoofHex); var neon = Shapes.Glow(Shapes.Hex("#FF5A3C")); var cool = Shapes.Glow(Shapes.Hex("#2FD6C8"));
                    foreach (int s in new[] { -1, 1 }) { float px = X + s * half; k.Cyl(adobe, V(px, 0, z), 0.5f, 3.75f, 12, true, 0.5f, 0.36f); k.Dome(adobe, V(px, 3.74f, z), 0.36f, 0.16f, 12, 3); Lantern(V(px, 1.6f, z - 0.62f), 0.8f); k.Tube(dark, V(px, 2.16f, z - 0.62f), V(px, 2.3f, z - 0.3f), 0.02f, 6); }
                    foreach (float e in new[] { -0.22f, 0.22f }) k.Tube(log, V(X - half - 0.8f, 3.5f, z + e), V(X + half + 0.8f, 3.5f, z + e), 0.13f, 10); for (float x = X - half + 0.4f; x < X + half; x += 0.62f) k.Tube(log, V(x, 3.68f, z - 0.75f), V(x, 3.68f, z + 0.75f), 0.06f, 7);
                    // The name in a neon frame.
                    Name(4.3f, z - 0.1f, Mathf.Min(4.4f, half * 1.7f), 0.7f); k.Box(dark, V(X, 4.3f, z), V(Mathf.Min(4.6f, half * 1.75f), 0.86f, 0.1f), 0, 0.5f, true, true); float nw = Mathf.Min(4.6f, half * 1.75f) / 2 + 0.05f;
                    foreach (int s in new[] { -1, 1 }) { k.Tube(neon, V(X - nw, 4.3f + s * 0.48f, z - 0.06f), V(X + nw, 4.3f + s * 0.48f, z - 0.06f), 0.025f, 6); k.Tube(cool, V(X + s * nw, 3.82f, z - 0.06f), V(X + s * nw, 4.78f, z - 0.06f), 0.025f, 6); k.Box(dark, V(X + s * 1.1f, 3.75f, z), V(0.06f, 0.3f, 0.06f)); }
                    break;
                }
                case GarageStyle.Gate.Logs:
                {
                    var log = Surf.Get("timber", st.GateHex); var tiles = Surf.Get(st.RoofSet, st.RoofHex); float rise = 1.7f, eave = roof + 0.1f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        float px = X + s * half; k.Box(stone, V(px, 0.6f, z + 0.3f), V(0.72f, 1.3f, 1.4f)); k.Box(trim, V(px, 1.28f, z + 0.3f), V(0.84f, 0.1f, 1.52f), 0, 0.5f, true, true); foreach (float e in new[] { -0.3f, 0.9f }) k.Tube(log, V(px, 1.3f, z + e), V(px, eave + 0.1f, z + e), 0.17f, 12);
                        k.Tube(log, V(px, eave, z - 0.75f), V(px, eave, z + 1.35f), 0.15f, 12);
                        // The rafters cross at the top, as on the lodges.
                        foreach (float e in new[] { -0.45f, 1.05f }) k.Tube(log, V(px + s * 0.55f, eave - 0.18f, z + e), V(X - s * 0.35f, eave + rise + 0.25f, z + e), 0.13f, 10);
                    }
                    foreach (float e in new[] { -0.45f, 1.05f }) { k.Tube(log, V(X - half - 0.5f, eave + 0.05f, z + e), V(X + half + 0.5f, eave + 0.05f, z + e), 0.15f, 12); k.Tube(log, V(X, eave, z + e), V(X, eave + rise - 0.1f, z + e), 0.1f, 10); }
                    k.Gable(tiles, null, V(X, eave + 0.12f, z + 0.3f), 1.9f, half * 2 + 0.7f, rise, 90, 0.3f); foreach (int s in new[] { -1, 1 }) Hung(X + s * (half - 0.7f), eave - 0.08f, z - 0.45f);
                    Name(eave + 0.55f, z - 0.63f, Mathf.Min(3.4f, half * 1.3f), 0.5f); k.Box(log, V(X, eave + 0.55f, z - 0.57f), V(Mathf.Min(3.6f, half * 1.36f), 0.62f, 0.06f), 0, 0.5f, true, true);
                    break;
                }
            }
        }

        /// A trough of what grows here, on the wall over the doorway.
        static void GaragePlants(Basement b, GarageStyle st, Kit k)
        {
            if (st.On == GarageStyle.Plants.None) return;
            float X = b.RampX, w = b.Wall * 2 - 0.4f, z = b.Roof + 0.2f, y = 0.96f; var pot = st.On == GarageStyle.Plants.Cactus ? Surf.Get("stucco", "#B8653E") : Surf.Get(st.Trim, st.TrimHex); var leaf = Shapes.Mat(Shapes.Hex(st.On == GarageStyle.Plants.Heather ? "#4E5E48" : st.On == GarageStyle.Plants.Cactus ? "#5E8A5A" : "#3F6B3A"), 0.12f); var bloom = Shapes.Mat(Shapes.Hex(st.BloomHex), 0.2f); var soil = Surf.Get("dirt");
            k.Box(pot, V(X, y + 0.14f, z), V(w, 0.28f, 0.42f), 0, 0.5f, false, false); k.Box(soil ?? leaf, V(X, y + 0.2f, z), V(w - 0.08f, 0.1f, 0.34f), 0, 0.5f, true, false); float top = y + 0.24f;
            float R(int i, int j) { float v = Mathf.Sin(i * 12.9898f + j * 78.233f + b.Id * 3.7f) * 43758.547f; return v - Mathf.Floor(v); }
            if (st.On == GarageStyle.Plants.Hedge) { BayHedge(k, V(X - w / 2 + 0.05f, top, z), V(X + w / 2 - 0.05f, top, z), 0.5f, 0.34f, b.Id); return; }
            int n = Mathf.RoundToInt(w / (st.On == GarageStyle.Plants.Cactus ? 0.55f : 0.24f));
            for (int i = 0; i < n; i++)
            {
                float x = X - w / 2 + (i + 0.5f) * w / n, dz = (R(i, 1) - 0.5f) * 0.14f, h = 0.2f + R(i, 2) * 0.2f;
                if (st.On == GarageStyle.Plants.Cactus)
                {
                    if (i % 3 == 1) { for (int a = 0; a < 9; a++) { float d = a * 40 * Mathf.Deg2Rad; k.Tube(leaf, V(x, top, z + dz), V(x + Mathf.Cos(d) * 0.24f, top + 0.26f, z + dz + Mathf.Sin(d) * 0.16f), 0.035f, 5, true, 0.004f); } continue; }
                    k.Cyl(leaf, V(x, top - 0.02f, z + dz), 0.085f, 0.35f + h, 9, false); k.Dome(leaf, V(x, top + 0.33f + h, z + dz), 0.085f, 0.08f, 9, 3); if (i % 3 == 0) { k.Tube(leaf, V(x, top + 0.25f, z + dz), V(x + 0.16f, top + 0.27f, z + dz), 0.045f, 7); k.Tube(leaf, V(x + 0.16f, top + 0.24f, z + dz), V(x + 0.16f, top + 0.46f, z + dz), 0.045f, 7); }
                    continue;
                }
                k.Dome(leaf, V(x, top - 0.04f, z + dz), 0.17f, h, 8, 3);
                for (int j = 0; j < 7; j++) { float a = R(i, 10 + j) * 6.28f, o = 0.05f + R(i, 20 + j) * 0.11f; k.Dome(bloom, V(x + Mathf.Cos(a) * o, top + h * (1.0f - o * 3.2f), z + dz + Mathf.Sin(a) * o), 0.032f, 0.04f, 5, 2); }
            }
        }
    }
}
