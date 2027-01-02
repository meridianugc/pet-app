using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The car dealerships of the West: one or more in every city out there, each with the cars people drive in that place.
    /// They stand on a block like the gas stations do (WestGas.cs): the shops make way, nothing else may stand on the lot.
    public static partial class West
    {
        /// Where they stand in the world, for Life (LifeCityDealer.cs).
        public static readonly List<CarLot> Lots = new List<CarLot>();

        /// After the stations, so both never want the same block.
        static void PlanDeals()
        {
            Lots.Clear(); foreach (var d in CityDealer.Western) if (!FindGas(d.Place, d.X, d.Z, LookCity, d)) GasMissed.Add(d.Name);
            foreach (var g in GasSites) if (g.Deal != null) { var p = W(g.At(0, -g.Size.y / 2)); Lots.Add(new CarLot(g.Deal, new Vector3(p.x, g.Y + 0.012f, p.z), Mathf.Repeat(g.Yaw + Yaw, 360), g.Size.x, g.Size.y) { Curb = false }); }
        }
        /// Shops you can buy and the ramps of their garages stay where they are.
        static bool DealFree(Rect pad)
        {
            foreach (var f in WestEstate.Fronts) if (f.At.x > pad.xMin - 12 && f.At.x < pad.xMax + 12 && f.At.z > pad.yMin - 12 && f.At.z < pad.yMax + 12) return false;
            for (float x = pad.xMin; x <= pad.xMax; x += 3) for (float z = pad.yMin; z <= pad.yMax; z += 3) if (AtRamp(x, z, 2)) return false; return true;
        }
    }

    public partial class Town
    {
        /// What a dealership is made of where no European house stands on it: its walls, and what its roof and its corner look like.
        class LotStyle { public string Set, Wall, Trim, Foot, Sky; public Material Made; public Material Paint => Made != null ? Made : Made = Surf.Get(Set, Wall); }
        static readonly Dictionary<string, LotStyle> lotStyles = new Dictionary<string, LotStyle>
        {
            ["exotic"] = new LotStyle { Set = "plaster", Wall = "#F4F2EC", Trim = "#1B1D21", Foot = "#2A2D31", Sky = "fins" },
            ["valley"] = new LotStyle { Set = "stucco", Wall = "#E9DCC4", Trim = "#C8452F", Foot = "#8E8A80", Sky = "pylon" },
            ["imports"] = new LotStyle { Set = "brick", Wall = "#3A3D44", Trim = "#FF3E7F", Foot = "#1D2026", Sky = "pylon" },
            ["desert"] = new LotStyle { Set = "stucco", Wall = "#D9B48A", Trim = "#A8552F", Foot = "#9A6A44", Sky = "pylon" },
            ["texas"] = new LotStyle { Set = "ashlar", Wall = "#D9C8A4", Trim = "#7A4A2A", Foot = "#B49C74", Sky = "star" },
            ["lodge"] = new LotStyle { Set = "timber", Wall = "#7A5238", Trim = "#3B2A1E", Foot = "#7E848C", Sky = "gables" },
            ["bay"] = new LotStyle { Set = "brick", Wall = "#9A4B38", Trim = "#EFE9DD", Foot = "#6E6A64", Sky = "saw" },
            ["palm"] = new LotStyle { Set = "stucco", Wall = "#F6D9CC", Trim = "#2FA5A0", Foot = "#F4F0E6", Sky = "fins" },
        };

        /// The roof of a dealership that stands on its own, and the tall sign on its corner.
        static void CarLotRoof(Kit k, CarLot c, string look, System.Action<Rect> solid, System.Action<Vector3, float, string, string, float, float> letters)
        {
            var s = lotStyles[look]; var wall = s.Paint; var trim = Pt(s.Trim, 0.4f); var black = Pt("#17191D", 0.55f); var steel = Surf.Get("brushed", "#A9AFB6"); var accent = Pt(c.Who.Hex, 0.5f); var neon = Shapes.Glow(Shapes.Hex(c.Who.Hex)); var lamp = Shapes.Glow(Shapes.Hex("#FFF4E2")); var pale = Pt("#E6E4DE", 0.3f); var grille = Pt("#54585E", 0.4f);
            float half = c.Wide / 2, F = c.Fore, D = c.Deep, T = CarLot.Slab;
            void B(Material m, float u0, float u1, float y0, float y1, float v0, float v1, bool under = false) { if (Mathf.Abs(u1 - u0) > 0.004f && y1 > y0 && v1 > v0) k.Box(m, c.W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(Mathf.Abs(u1 - u0), y1 - y0, v1 - v0), c.Q, Vector2.one * 0.5f, true, under); }
            void Tube(Material m, float u0, float y0, float v0, float u1, float y1, float v1, float r, int sides = 8, float r2 = -1) => k.Tube(m, c.W(u0, y0, v0), c.W(u1, y1, v1), r, sides, true, r2);
            // The flat part: gravel, a wall round it with a cap, and everything that hums up there.
            k.Ground(Surf.Get("gravel", "#A9A498"), c.R(-half + 0.2f, F + 0.2f, half - 0.2f, D - 0.2f), c.O.y + T + 0.03f); float P = s.Sky == "gables" ? 0.5f : 1.15f;
            B(wall, -half, half, T, T + P, F + 0.02f, F + 0.3f); B(wall, -half, half, T, T + P, D - 0.3f, D); foreach (int e in new[] { -1, 1 }) B(wall, e * half, e * (half - 0.28f), T, T + P, F + 0.3f, D - 0.3f); B(trim, -half - 0.08f, half + 0.08f, T + P, T + P + 0.14f, F - 0.06f, F + 0.38f); B(trim, -half - 0.08f, half + 0.08f, T + P, T + P + 0.14f, D - 0.38f, D + 0.08f); foreach (int e in new[] { -1, 1 }) B(trim, e * (half + 0.08f), e * (half - 0.36f), T + P, T + P + 0.14f, F + 0.38f, D - 0.38f);
            if (s.Sky != "gables") for (int i = 0; i < 3; i++)
            {
                float u = -half * 0.55f + i * half * 0.5f, v = F + (D - F) * (0.5f + i % 2 * 0.2f); B(steel, u - 1.3f, u + 1.3f, T + 0.03f, T + 0.2f, v - 0.9f, v + 0.9f); B(pale, u - 1.2f, u + 1.2f, T + 0.2f, T + 1.5f, v - 0.8f, v + 0.8f); for (int j = 0; j < 7; j++) B(grille, u - 1.1f, u + 1.1f, T + 0.4f + j * 0.14f, T + 0.44f + j * 0.14f, v - 0.83f, v - 0.8f); k.Cyl(black, c.W(u - 0.55f, T + 1.5f, v), 0.46f, 0.1f, 18); k.Cyl(black, c.W(u + 0.55f, T + 1.5f, v), 0.46f, 0.1f, 18); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 3; j++) { float a = j * Mathf.PI / 3; Tube(steel, u + e * 0.55f - Mathf.Cos(a) * 0.4f, T + 1.62f, v - Mathf.Sin(a) * 0.4f, u + e * 0.55f + Mathf.Cos(a) * 0.4f, T + 1.62f, v + Mathf.Sin(a) * 0.4f, 0.02f, 4); } Tube(steel, u + 1.2f, T + 0.6f, v, u + 2.6f, T + 0.6f, v, 0.16f, 10); Tube(steel, u + 2.6f, T + 0.02f, v, u + 2.6f, T + 0.72f, v, 0.16f, 10);
            }

            void Star(Material m, Vector3 at, float r, float deep)
            {
                // Five points, both faces.
                for (int i = 0; i < 5; i++) { float a = Mathf.PI / 2 + i * Mathf.PI * 0.4f, d = Mathf.PI / 5; Vector3 R(float t, float q, float z) => at + c.Q * new Vector3(Mathf.Cos(t) * q, Mathf.Sin(t) * q, z); foreach (int e in new[] { -1, 1 }) { var mid = R(0, 0, e * deep); var l = R(a + d, r * 0.4f, e * deep * 0.3f); var tip = R(a, r, e * deep * 0.3f); var q = R(a - d, r * 0.4f, e * deep * 0.3f); if (e < 0) k.Quad(m, mid, l, tip, q, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(m, mid, q, tip, l, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
            }
            // A tall sign on the corner of the street, both sides of it lit: you see it from blocks away.
            void Pylon(float high, string board)
            {
                float u = -half + 3.4f, v = 0.62f, w = 6.2f; var face = Pt(board, 0.5f); foreach (int e in new[] { -1, 1 }) { Tube(steel, u + e * 1.1f, 0, v, u + e * 1.1f, high, v, 0.14f, 12); k.Cyl(Surf.Get("concrete", "#B9B4AA"), c.W(u + e * 1.1f, 0, v), 0.24f, 0.5f, 14); solid(c.R(u + e * 1.1f - 0.24f, v - 0.24f, u + e * 1.1f + 0.24f, v + 0.24f)); }
                float x0 = u - 1.9f, x1 = x0 + w; B(face, x0, x1, high - 3.3f, high, v - 0.28f, v + 0.28f, true); B(neon, x0 - 0.05f, x1 + 0.05f, high, high + 0.07f, v - 0.32f, v + 0.32f, true); B(neon, x0 - 0.05f, x1 + 0.05f, high - 3.37f, high - 3.3f, v - 0.32f, v + 0.32f, true); B(accent, x0 + 0.4f, x1 - 0.4f, high - 4.7f, high - 3.7f, v - 0.2f, v + 0.2f, true);
                foreach (int e in new[] { 0, 1 }) { float o = e == 0 ? v - 0.31f : v + 0.31f, turn = c.Yaw + (e == 0 ? 180 : 0); letters(c.W((x0 + x1) / 2, high - 1.65f, o), turn, c.Who.Board, "#FFF6E6", w - 0.5f, 2.6f); letters(c.W((x0 + x1) / 2, high - 4.2f, e == 0 ? v - 0.23f : v + 0.23f), turn, c.Who.Sub, "#FFFFFF", w - 1.2f, 0.7f); }
                for (int i = 0; i <= 12; i++) foreach (float y in new[] { high - 0.12f, high - 3.18f }) foreach (int e in new[] { -1, 1 }) k.Dome(lamp, c.W(Mathf.Lerp(x0 + 0.12f, x1 - 0.12f, i / 12f), y - 0.05f, v + e * 0.3f), 0.07f, 0.08f, 6, 2);
            }
            // The fellow made of air who dances by the road.
            void AirMan(float u, string hex, int seed)
            {
                var skin = Pt(hex, 0.25f); float v = 1.1f; k.Cyl(black, c.W(u, 0.03f, v), 0.42f, 0.34f, 16); solid(c.R(u - 0.36f, v - 0.36f, u + 0.36f, v + 0.36f)); Vector3 At(float t) => new Vector3(u + Mathf.Sin(t * 3.4f + seed) * 0.5f * t, 0.35f + t * 4.6f, v + Mathf.Sin(t * 2.3f + seed * 2) * 0.25f * t);
                for (int i = 0; i < 12; i++) { var a = At(i / 12f); var b = At((i + 1) / 12f); Tube(skin, a.x, a.y, a.z, b.x, b.y, b.z, 0.27f, 12, 0.27f); } var top = At(1); k.Dome(skin, c.W(top.x, top.y, top.z), 0.27f, 0.3f, 12, 4); var arm = At(0.68f); foreach (int e in new[] { -1, 1 }) { Tube(skin, arm.x, arm.y, arm.z, arm.x + e * 0.8f, arm.y + 0.5f + e * 0.2f, arm.z, 0.12f, 8, 0.1f); Tube(skin, arm.x + e * 0.8f, arm.y + 0.5f + e * 0.2f, arm.z, arm.x + e * 1.1f, arm.y + 1.25f, arm.z, 0.1f, 8, 0.05f); }
                var eye = At(0.93f); foreach (int e in new[] { -1, 1 }) Tube(black, eye.x + e * 0.1f, eye.y, eye.z - 0.24f, eye.x + e * 0.1f, eye.y, eye.z - 0.28f, 0.045f, 8); Tube(black, eye.x - 0.1f, eye.y - 0.22f, eye.z - 0.27f, eye.x + 0.1f, eye.y - 0.22f, eye.z - 0.27f, 0.025f, 6);
            }
            switch (s.Sky)
            {
                case "pylon": Pylon(12.5f, "#1B1D21"); AirMan(half - 2.2f, c.Who.Hex, 1); AirMan(-CarLot.Door - 2.3f, "#F2C230", 4); break;
                case "star":
                {
                    Pylon(13.5f, "#5E2A1C"); // A stone gable over the way in with the star in it, and the biggest flag in the county.
                    float gw = 6.4f; B(wall, -gw, gw, T, T + 2.2f, F - 0.35f, F + 0.5f); k.Gable(Surf.Get("brushed", "#8E949B"), wall, c.W(0, T + 2.2f, F + 2.2f), 5.2f, gw * 2, 2.6f, c.Yaw + 90, 0.5f); Star(Pt("#E9E4D8", 0.6f), c.W(0, T + 2.3f, F - 0.55f), 1.5f, 0.16f);
                    float u = half - 1.7f, v = 0.95f, high = 24; k.Tube(steel, c.W(u, 0, v), c.W(u, high, v), 0.17f, 12, true, 0.08f); k.Dome(Pt("#D9B24A", 0.9f), c.W(u, high, v), 0.24f, 0.4f, 12, 4); k.Cyl(Surf.Get("ashlar", "#B49C74"), c.W(u, 0, v), 0.7f, 0.55f, 16); solid(c.R(u - 0.6f, v - 0.6f, u + 0.6f, v + 0.6f)); const float FW = 9, FH = 6; const int N = 12; Vector3 W(float t, float y) => c.W(u - 0.12f - t * FW, high - 0.5f - y * FH - t * t * 0.5f, v + Mathf.Sin(t * 7.5f) * 0.38f * t);
                    void Cloth(Material m, float t0, float t1, float y0, float y1, float off = 0) { for (int i = 0; i < N; i++) { float a = Mathf.Lerp(t0, t1, i / (float)N), b = Mathf.Lerp(t0, t1, (i + 1f) / N); foreach (int e in new[] { -1, 1 }) { var o = c.Q * new Vector3(0, 0, e * (0.008f + off)); if (e < 0) k.Quad(m, W(b, y1) + o, W(b, y0) + o, W(a, y0) + o, W(a, y1) + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(m, W(a, y1) + o, W(a, y0) + o, W(b, y0) + o, W(b, y1) + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } } }
                    var blue = Pt("#1F3568", 0.15f); var red = Pt("#B3262B", 0.15f); var cream = Pt("#F7F5EF", 0.15f); Cloth(blue, 0, 1 / 3f, 0, 1); Cloth(cream, 1 / 3f, 1, 0, 0.5f); Cloth(red, 1 / 3f, 1, 0.5f, 1); Star(cream, W(1 / 6f, 0.5f), 1.15f, 0.13f); AirMan(-CarLot.Door - 2.3f, "#D9382E", 2); break;
                }
                case "gables":
                {
                    // Three steep roofs side by side with snow on them, beams in front.
                    var snow = Surf.Get("snow", "#F4F7FA"); float w = c.Wide / 3; for (int i = 0; i < 3; i++) { float u = -half + (i + 0.5f) * w; k.Gable(snow, wall, c.W(u, T + 0.2f, (F + D) / 2), D - F, w, i == 1 ? 5.2f : 4.2f, c.Yaw + 90, 0.55f); float rise = i == 1 ? 5.2f : 4.2f; foreach (int e in new[] { -1, 1 }) Tube(trim, u + e * w * 0.49f, T + 0.25f, F - 0.4f, u, T + 0.2f + rise, F - 0.4f, 0.16f, 6); Tube(trim, u, T + 0.3f, F - 0.35f, u, T + rise, F - 0.35f, 0.13f, 6); Tube(trim, u - w * 0.26f, T + 0.2f + rise * 0.46f, F - 0.35f, u + w * 0.26f, T + 0.2f + rise * 0.46f, F - 0.35f, 0.13f, 6); foreach (int e in new[] { -1, 1 }) B(lamp, u + e * w * 0.13f - 0.5f, u + e * w * 0.13f + 0.5f, T + 0.55f, T + 0.1f + rise * 0.4f, F - 0.03f, F + 0.01f); }
                    Pylon(9.5f, "#3B2A1E"); break;
                }
                case "fins":
                {
                    // A white crown that rises over the way in, with lines of light, and a slim tower with the name.
                    for (int i = 0; i < 9; i++) { float u = -8 + i * 2f, h = 1.6f + 2.2f * Mathf.Cos((i - 4) * 0.34f); B(wall, u - 0.16f, u + 0.16f, T, T + h, F - 0.9f, F + 0.6f); B(neon, u - 0.18f, u + 0.18f, T + h, T + h + 0.05f, F - 0.92f, F + 0.62f); } Pylon(11, s.Trim == "#1B1D21" ? "#1B1D21" : "#2FA5A0"); break;
                }
                case "saw":
                {
                    // An old works by the harbor: a saw-tooth roof with slanting glass.
                    var tin = Surf.Get("corrugated", "#7E868C"); var glass = Shapes.Mat(Shapes.Hex("#9FBCCB"), 0.9f); int n = 5; float w = (c.Wide - 1.2f) / n; for (int i = 0; i < n; i++) { float a = -half + 0.6f + i * w, b = a + w, z0 = F + 1, z1 = D - 1, y0 = T + 0.1f, y1 = T + 2.9f; var A = c.W(a, y0, z0); var A2 = c.W(a, y0, z1); var H1 = c.W(b - 0.5f, y1, z0); var H2 = c.W(b - 0.5f, y1, z1); var E1 = c.W(b, y0, z0); var E2 = c.W(b, y0, z1); k.Quad(tin, A, A2, H2, H1, Vector2.zero, new Vector2(0, 8), new Vector2(3, 8), new Vector2(3, 0)); k.Quad(glass, H1, H2, E2, E1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(wall, A, H1, E1, E1, Vector2.zero, Vector2.up, Vector2.right, Vector2.right); k.Quad(wall, E2, H2, A2, A2, Vector2.zero, Vector2.up, Vector2.right, Vector2.right); Tube(steel, b - 0.5f, y1, z0, b - 0.5f, y1, z1, 0.07f, 6); for (float z = z0; z <= z1 + 0.01f; z += (z1 - z0) / 8) Tube(steel, b - 0.5f, y1, z, b, y0, z, 0.035f, 4); }
                    Pylon(11.5f, "#22303E"); break;
                }
            }
        }

        /// One that stands by itself, in the frame of the piece it's built in: c is measured there too.
        IEnumerator LoneLotSteps(CarLot c, string look, float walk, float seat)
        {
            // The first one here has every surface to read in: one a step, or it holds the picture up (383 ms on the test machine).
            euroLooks.TryGetValue(look ?? "", out _); yield return null;
            var hang = new List<string>(); foreach (var _ in CarLotFrames(c)) if (hang.Count < c.Who.Models.Length) hang.Add(Car.Lineup[c.Who.Models[hang.Count]].Kit); yield return null; foreach (var kit in hang) { CarTiles.Ask(kit); yield return null; }
            // All here before anything else is read: reading one thing at once waits for everything that's on its way.
            for (int i = 0; i < 300 && !hang.TrueForAll(CarTiles.Here); i++) { Pace.Waiting = true; yield return null; } foreach (var kit in hang) { CarTiles.Get(kit); yield return null; }
            foreach (var (surface, hex) in new[] { ("concrete", "#6E7074"), ("slabs", "#D9D3C6"), ("marble", "#E6E2DA"), ("terrazzo", "#54575D"), ("plaster", "#EFEDE8"), ("brushed", "#A9AFB6") }) { Surf.Get(surface, hex); yield return null; }
            Surf.Get("ashlar", "#C2BCAF", 1.4f); yield return null;
            var area = c.R(-c.Wide / 2, 0, c.Wide / 2, c.Deep); var k = new Kit { Chart = true }; var fronts = OpenFronts(area); var hold = new GameObject("Dealership").transform; hold.SetParent(root, false); hold.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            void Say(Vector3 at, float yaw, string text, string hex, float w, float h) => Jet.Letters(hold, at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.045f, yaw, text, hex, w, h);      // a little further off the board: far from the middle of the world it would sink in
            yield return null; CarLotShell(k, c, look, r => Solids.Add(r), Say, p => hold, false); yield return null;
            foreach (var _ in CarLotPictures(k, c, p => hold)) yield return null;
            Say(c.W(0, 3.35f, c.Deep - 0.52f), c.Yaw + 180, c.Who.Name, "#FFF6E6", 9, 0.9f); Say(c.W(0, 2.2f, c.Deep - 0.52f), c.Yaw + 180, c.Who.Sub, c.Who.Hex, 9, 0.5f); foreach (var r in CarLotSolids(c)) Solids.Add(r);
            CarLotRoof(k, c, look, r => Solids.Add(r), Say); yield return null; fronts.Details.Add(d => CarLotInside(d, c));
            // In over the sidewalk: concrete, sloping down to the street and to the lot.
            if (walk > 0)
            {
                var conc = Surf.Get("concrete", "#C2BCAF"); const float Top = 0.104f, W = 3.8f; void Strip(float va, float ya, float vb, float yb) { Vector3 A(float u, float v, float y) { var p = c.W(u, 0, v); p.y = y; return p; } k.Quad(conc, A(-W, va, ya), A(-W, vb, yb), A(W, vb, yb), A(W, va, ya), new Vector2(-W, va) / 2, new Vector2(-W, vb) / 2, new Vector2(W, vb) / 2, new Vector2(W, va) / 2); }
                Strip(-walk - 0.9f, seat, -walk + 0.05f, Top); Strip(-walk + 0.05f, Top, 0, Top); Strip(0, Top, 0.9f, c.O.y + 0.036f);
            }
            var steps = k.BuildSteps(hold, "Dealership", true, true); while (steps.MoveNext()) yield return null; var close = CloseFrontsSteps(fronts, new Kit(), new Kit(), "Dealership"); while (close.MoveNext()) yield return null;
        }

        /// The dealerships of Silver Bay, Palm Shores and Pinecrest, for Life.
        public static readonly List<CarLot> TownLots = new List<CarLot>();
        /// Puts one up in a town at home: o is the middle of its front on the sidewalk line, yaw the way you walk in.
        CarLot PutTownLot(string town, Vector3 o, float yaw)
        {
            var d = System.Array.Find(CityDealer.Home, x => x.Place == town); o.y = 0.014f; var c = new CarLot(d, o, yaw, 42, 33) { Curb = false }; TownLots.RemoveAll(x => x.Who == d); TownLots.Add(c); var steps = LoneLotSteps(c, d.Look, 0, 0); while (steps.MoveNext()) { }
            var fore = c.R(-c.Wide / 2, 0, c.Wide / 2, c.Fore); Map.Add((fore, MapLot, 2)); Map.Add((c.Hall, MapBlock, 3)); Parking.Add(fore); var p = c.W(0, 0, c.Fore); Pins.Add((new Vector2(p.x, p.z), Shapes.Hex(d.Hex), d.Name)); return c;
        }
        static bool AtTownLot(float x, float z, float pad) { foreach (var c in TownLots) { var r = c.Area; if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true; } return false; }

        /// From far off: the hall, its glass and its board.
        static void FarLot(Kit k, CarLot c, string look, float y)
        {
            var s = lotStyles[look]; Vector3 A(float v) { var p = c.W(0, 0, v); p.y = y; return p; } float hall = c.Deep - c.Fore; bool side = Mathf.Abs(Mathf.Sin(c.Yaw * Mathf.Deg2Rad)) > 0.5f; Vector3 S(float w, float h, float d) => new Vector3(w, h, d);
            k.Block(Pt(s.Wall, 0.2f), A(c.Fore + hall / 2 + 0.5f), S(c.Wide - 0.8f, CarLot.Slab + 0.9f, hall - 1.4f), c.Yaw); k.Block(Pt("#5F7A88", 0.8f), A(c.Fore + 0.6f), S(c.Wide - 1, CarLot.High, 0.5f), c.Yaw); var b = A(c.Fore + 0.5f); b.y = y + CarLot.High; k.Block(Pt("#17191D", 0.4f), b, S(c.Wide - 0.6f, 1, 0.6f), c.Yaw);
        }
    }
}
