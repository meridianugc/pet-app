using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Where a city's car dealership stands: its middle on the sidewalk line, which way it looks, how big, and where its cars go.
    /// Across (u) runs to the right as you walk in, in (v) from the sidewalk to the back wall.
    public class CarLot
    {
        public CityDealer Who; public Vector3 O; public float Yaw, Wide, Deep, Fore; public int SolidsFrom, SolidsTo; public bool Curb = true /* a raised sidewalk in front */; public Quaternion Q;
        public readonly List<(Vector3 at, float yaw, bool inside)> Spots = new List<(Vector3, float, bool)>();
        public Vector3 W(float u, float y, float v) => O + Q * new Vector3(u, y, v);
        public Rect R(float u0, float v0, float u1, float v1) { var a = W(u0, 0, v0); var b = W(u1, 0, v1); return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)); }
        public Rect Area => R(-Wide / 2, -2.6f, Wide / 2, Deep);
        public Rect Hall => R(-Wide / 2, Fore, Wide / 2, Deep);
        public Vector3 Middle => W(0, 0, Deep / 2);
        /// A car you take out for a drive, or just bought, waits out front with its nose to the street.
        public Vector3 Exit => W(0, 0, Fore * 0.5f); public float ExitYaw => Yaw + 180;
        /// Where they sell you one, and where you stand for it.
        public Vector3 Desk => W(Wide / 2 - 5.2f, 0, Deep - 2.6f); public Vector3 DeskStand => W(Wide / 2 - 5.2f, 0, Deep - 4.3f);
        public const float High = 5.2f, Slab = 6.3f, Door = 2.6f;

        public CarLot(CityDealer who, Vector3 o, float yaw, float wide, float deep)
        {
            Who = who; O = o; Yaw = yaw; Wide = wide; Deep = deep; Q = Quaternion.Euler(0, yaw, 0); Fore = Mathf.Clamp(deep * 0.27f, 7.2f, 8.8f);
            // Out front on both sides of the way in, behind the glass, and the good one on the round stand in the middle.
            float hall = deep - Fore; Spots.Add((W(0, 0.16f, Fore + hall * 0.56f), yaw + 205, true));
            for (float u = 7.4f; u < wide / 2 - 1.7f; u += 5.9f) foreach (int e in new[] { -1, 1 }) Spots.Add((W(e * u, 0.06f, Fore + 3.9f), yaw + 180 + e * 24, true));
            for (float u = 8; u < wide / 2 - 1.6f; u += 5.2f) foreach (int e in new[] { -1, 1 }) Spots.Add((W(e * u, 0.03f, Fore * 0.5f), yaw + 180 - e * 18, false));
            if (hall > 20) foreach (int e in new[] { -1, 1 }) Spots.Add((W(e * 8.6f, 0.06f, Fore + 11.2f), yaw + (e < 0 ? 118 : 242), true));
        }
    }

    public partial class Town
    {
        /// A dealership: an open forecourt with flags and lights, and a hall behind glass. What stands on top of it is the city's own
        /// kind of building. k takes what you see from afar; the furniture comes as you get close (CarLotInside).
        public static void CarLotShell(Kit k, CarLot c, string look, Action<Rect> solid, Action<Vector3, float, string, string, float, float> letters, Func<Vector3, Transform> at, bool pictures = true)
        {
            var s = euroLooks.TryGetValue(look ?? "", out var l) ? l : euroLooks["noble"]; var own = look != null && lotStyles.TryGetValue(look, out var mine) ? mine : null; var wall = own != null ? own.Paint : s.Paint(2); var trim = Pt(own?.Trim ?? s.Trim, 0.3f); var foot = Surf.Get("ashlar", own?.Foot ?? s.Foot ?? s.Trim, 1.4f);
            var black = Pt("#17191D", 0.55f); var accent = Pt(c.Who.Hex, 0.5f); var neon = Shapes.Glow(Shapes.Hex(c.Who.Hex)); var lamp = Shapes.Glow(Shapes.Hex("#FFF4E2")); var steel = Surf.Get("brushed", "#A9AFB6"); var paint = Pt("#F1EFE8", 0.2f);
            float half = c.Wide / 2, F = c.Fore, D = c.Deep, H = CarLot.High, T = CarLot.Slab, door = CarLot.Door; var q = c.Q;
            void B(Material m, float u0, float u1, float y0, float y1, float v0, float v1) { if (u1 - u0 > 0.004f && y1 - y0 > 0.004f && v1 - v0 > 0.004f) k.Box(m, c.W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(u1 - u0, y1 - y0, v1 - v0), q, Vector2.one * 0.5f, true, true); }
            void Floor(Material m, float u0, float v0, float u1, float v1, float y, float uv = 0.5f) { var r = c.R(u0, v0, u1, v1); k.Ground(m, r, c.O.y + y, uv); }
            void Pane2(float u0, float u1, float y0, float y1, float v0, float v1) { var mid = c.W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2); var t = at(mid); var g = Shapes.Box(t, t.InverseTransformPoint(mid), new Vector3(u1 - u0, y1 - y0, v1 - v0), Pane, "Showroom glass"); g.transform.rotation = q; g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // ----- Out front: dark paving with the bays painted on it, a pale way in, and a ramp over the sidewalk's curb.
            var laid = Kit.Laid; Kit.Laid = null;
            Floor(Surf.Get("concrete", "#6E7074"), -half, 0, half, F, 0.027f); Floor(Surf.Get("slabs", "#D9D3C6"), -door - 1, 0, door + 1, F, 0.032f); if (c.Curb) Floor(Surf.Get("concrete", "#8A8C90"), -door - 1, -2.7f, door + 1, 0, 0.118f);
            foreach (int e in new[] { -1, 1 }) { B(accent, e * (door + 1) - 0.06f, e * (door + 1) + 0.06f, 0, 0.042f, 0, F); for (float u = 5.4f; u < half - 0.3f; u += 5.2f) B(paint, e * u - 0.05f, e * u + 0.05f, 0, 0.037f, 0.9f, F - 0.9f); }
            // ----- The hall's floor: big polished tiles, a dark way through the middle, the round stand.
            float stand = F + (D - F) * 0.56f; Floor(Surf.Get("marble", "#E6E2DA"), -half + 0.3f, F, half - 0.3f, D - 0.3f, 0.034f, 0.35f); Floor(Surf.Get("terrazzo", "#54575D"), -door, F, door, D - 0.3f, 0.038f); Kit.Laid = laid;
            var st = c.W(0, 0, stand); k.Cyl(black, st, 3.2f, 0.09f, 56); k.Cyl(neon, st + Vector3.up * 0.09f, 3.14f, 0.022f, 56); k.Cyl(steel, st + Vector3.up * 0.112f, 3.06f, 0.04f, 56);
            foreach (var (p, yaw, inside) in c.Spots) if (inside && p.y < c.O.y + 0.1f) { var t = Quaternion.Euler(0, yaw, 0); var g = new Vector3(p.x, c.O.y, p.z); k.Box(neon, g + Vector3.up * 0.045f, new Vector3(2.66f, 0.016f, 5.5f), t, Vector2.one * 0.5f); k.Box(Pt("#22252A", 0.8f), g + Vector3.up * 0.05f, new Vector3(2.56f, 0.02f, 5.4f), t, Vector2.one * 0.5f); }

            // ----- Walls: the back and the sides in the city's own plaster, white inside.
            var white = Surf.Get("plaster", "#EFEDE8"); const float Th = 0.3f;
            B(wall, -half, half, 0, T, D - 0.12f, D); B(white, -half + Th, half - Th, 0, H, D - Th, D - 0.12f); B(foot, -half - 0.03f, half + 0.03f, 0, 0.8f, D - 0.1f, D + 0.05f); solid(c.R(-half, D - Th, half, D + 0.05f));
            foreach (int e in new[] { -1, 1 }) { float a = e * half, b = e * (half - 0.12f), i = e * (half - Th); B(wall, Mathf.Min(a, b), Mathf.Max(a, b), 0, T, F, D); B(white, Mathf.Min(b, i), Mathf.Max(b, i), 0, H, F + Th, D - Th); B(foot, Mathf.Min(a + e * 0.03f, b), Mathf.Max(a + e * 0.03f, b), 0, 0.8f, F, D); solid(c.R(Mathf.Min(a, i), F, Mathf.Max(a, i), D)); }
            // The ceiling with long lines of light, and the floor over it.
            B(Surf.Get("plaster", "#E2E0DA"), -half, half, H, H + 0.12f, F + 0.05f, D - 0.05f); B(wall, -half, half, H + 0.12f, T, F + 0.08f, D - 0.05f);
            for (float v = F + 2.2f; v < D - 1.2f; v += 3.4f) { B(black, -half + 1.2f, half - 1.2f, H - 0.07f, H, v - 0.13f, v + 0.13f); B(lamp, -half + 1.25f, half - 1.25f, H - 0.085f, H - 0.06f, v - 0.09f, v + 0.09f); }
            for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18; k.Box(lamp, st + new Vector3(Mathf.Cos(a) * 2.7f, H - 0.42f, Mathf.Sin(a) * 2.7f), new Vector3(0.49f, 0.05f, 0.14f), Quaternion.Euler(0, 90 - a * Mathf.Rad2Deg, 0), Vector2.one * 0.5f, true, true); } for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.6f; var p = st + new Vector3(Mathf.Cos(a) * 2.7f, 0, Mathf.Sin(a) * 2.7f); k.Tube(steel, p + Vector3.up * (H - 0.4f), p + Vector3.up * H, 0.014f, 5, false); }

            // ----- The front: pillars of the city's stone, glass from floor to ceiling between them, and a way in that's always open.
            var posts = new List<float> { -half + 0.45f, -door - 0.35f, door + 0.35f, half - 0.45f }; float room = half - door - 0.8f; int n = Mathf.Max(1, Mathf.RoundToInt(room / 6.4f)); for (int i = 1; i < n; i++) foreach (int e in new[] { -1, 1 }) posts.Add(e * (door + 0.35f + (half - 0.45f - door - 0.35f) * i / n)); posts.Sort();
            foreach (float u in posts) { bool way = Mathf.Abs(u) < door + 1; float w = way ? 0.34f : 0.42f; B(way ? accent : wall, u - w, u + w, 0, H, F - 0.12f, F + 0.5f); if (!way) { B(foot, u - w - 0.06f, u + w + 0.06f, 0, 0.75f, F - 0.18f, F + 0.55f); B(trim, u - w - 0.08f, u + w + 0.08f, H - 0.34f, H, F - 0.2f, F + 0.55f); } solid(c.R(u - w - 0.06f, F - 0.18f, u + w + 0.06f, F + 0.55f)); }
            for (int i = 0; i + 1 < posts.Count; i++)
            {
                float a = posts[i] + 0.3f, b = posts[i + 1] - 0.3f; bool way = a < 0 && b > 0;
                if (way) { B(black, a, b, 3.5f, 3.66f, F + 0.08f, F + 0.26f); Pane2(a, b, 3.66f, H, F + 0.16f, F + 0.18f); foreach (int e in new[] { -1, 1 }) { float u = e * (door - 0.05f); B(steel, u - 0.05f, u + 0.05f, 0, 3.5f, F + 0.2f, F + 0.9f); } continue; }
                B(black, a, b, 0, 0.16f, F + 0.06f, F + 0.28f); B(black, a, b, H - 0.16f, H, F + 0.06f, F + 0.28f); int cells = Mathf.Max(1, Mathf.RoundToInt((b - a) / 2.3f)); for (int j = 1; j < cells; j++) { float u = Mathf.Lerp(a, b, j / (float)cells); B(black, u - 0.035f, u + 0.035f, 0.16f, H - 0.16f, F + 0.08f, F + 0.26f); }
                Pane2(a, b, 0.16f, H - 0.16f, F + 0.16f, F + 0.18f); solid(c.R(a, F + 0.06f, b, F + 0.28f));
            }
            // The board over it all, with the name in lights, and a canopy over the way in.
            B(black, -half, half, H, T, F - 0.28f, F + 0.08f); B(neon, -half, half, H - 0.05f, H, F - 0.3f, F - 0.24f); B(neon, -half, half, T, T + 0.05f, F - 0.3f, F - 0.24f); B(trim, -half - 0.1f, half + 0.1f, T + 0.05f, T + 0.24f, F - 0.42f, F + 0.3f);
            B(black, -door - 1.2f, door + 1.2f, 3.9f, 4.06f, F - 2.4f, F - 0.1f); B(neon, -door - 1.2f, door + 1.2f, 3.94f, 4.0f, F - 2.44f, F - 2.4f); for (int i = -2; i <= 2; i++) B(lamp, i * 1.25f - 0.12f, i * 1.25f + 0.12f, 3.88f, 3.9f, F - 1.4f, F - 1.16f); foreach (int e in new[] { -1, 1 }) k.Tube(steel, c.W(e * (door + 0.9f), 4.05f, F - 2.2f), c.W(e * (door + 0.9f), H + 0.3f, F - 0.2f), 0.03f, 6);
            float yawOut = c.Yaw + 180; letters(c.W(0, (H + T) / 2, F - 0.33f), yawOut, c.Who.Name, "#FFF6E6", Mathf.Min(c.Wide * 0.5f, 17), 1.3f);
            if (c.Who.Sub != null && c.Wide > 27) foreach (int e in new[] { -1, 1 }) letters(c.W(e * (c.Wide * 0.25f + 4.4f), (H + T) / 2, F - 0.33f), yawOut, c.Who.Sub, c.Who.Hex, Mathf.Min(8, half - c.Wide * 0.25f + 2), 0.62f);

            // Lines of light along both side walls, and the cars they sell in big lit frames.
            foreach (int e in new[] { -1, 1 }) { float w0 = e * (half - 0.3f), w1 = e * (half - 0.36f); B(neon, Mathf.Min(w0, w1), Mathf.Max(w0, w1), 4.62f, 4.68f, F + 0.7f, D - 0.6f); B(neon, Mathf.Min(w0, w1), Mathf.Max(w0, w1), 0.16f, 0.2f, F + 0.7f, D - 0.6f); }
            if (pictures) foreach (var _ in CarLotPictures(k, c, at, false)) { }
            // ----- The sign at the street, flags on both sides, and strings of bulbs over the cars.
            foreach (int e in new[] { -1, 1 })
            {
                float u = e * (half - 0.5f); var p = c.W(u, 0, 0.7f); k.Cyl(steel, p, 0.16f, 0.5f, 12); k.Cyl(steel, p, 0.055f, 7.4f, 10); solid(new Rect(p.x - 0.16f, p.z - 0.16f, 0.32f, 0.32f));
                B(accent, Mathf.Min(u, u - e * 1.15f), Mathf.Max(u, u - e * 1.15f), 4.3f, 7.2f, 0.685f, 0.715f); B(Pt("#F4F1EA", 0.3f), Mathf.Min(u, u - e * 1.15f), Mathf.Max(u, u - e * 1.15f), 5.35f, 6.1f, 0.675f, 0.725f);
            }
            { float u = door + 1.9f; B(black, u - 0.5f, u + 0.5f, 0, 0.3f, 0.35f, 1.05f); B(black, u - 0.42f, u + 0.42f, 0.3f, 4.1f, 0.5f, 0.9f); B(neon, u - 0.46f, u + 0.46f, 4.1f, 4.18f, 0.46f, 0.94f); B(accent, u - 0.44f, u + 0.44f, 2.9f, 3.9f, 0.47f, 0.93f); solid(c.R(u - 0.5f, 0.35f, u + 0.5f, 1.05f)); k.Box(Pt("#F4F1EA", 0.4f), c.W(u, 3.4f, 0.45f), new Vector3(0.6f, 0.16f, 0.03f), q, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#F4F1EA", 0.4f), c.W(u + e * 0.2f, 3.27f, 0.47f), c.W(u + e * 0.2f, 3.27f, 0.43f), 0.09f, 12); k.Box(Pt("#F4F1EA", 0.4f), c.W(u, 3.52f, 0.45f), new Vector3(0.34f, 0.13f, 0.03f), q, Vector2.one * 0.5f, true, true); }
        }

        /// The cars they sell, in big lit frames along both side walls: one a step, for each picture has to be read in.
        static IEnumerable<int> CarLotPictures(Kit k, CarLot c, Func<Vector3, Transform> at, bool aside = true)
        {
            float half = c.Wide / 2; var q = c.Q; var black = Pt("#17191D", 0.55f); var neon = Shapes.Glow(Shapes.Hex(c.Who.Hex)); void B(Material m, float u0, float u1, float y0, float y1, float v0, float v1) { if (u1 - u0 > 0.004f && y1 - y0 > 0.004f && v1 - v0 > 0.004f) k.Box(m, c.W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(u1 - u0, y1 - y0, v1 - v0), q, Vector2.one * 0.5f, true, true); }
            var models = c.Who.Models; int hung = 0; foreach (var (e, v) in CarLotFrames(c))
            {
                if (models.Length == 0) break; string kit = Car.Lineup[models[hung % models.Length]].Kit; if (aside) foreach (var _ in CarTiles.Fetch(kit)) yield return hung; var pic = CarTiles.Get(kit); hung++; if (pic == null) continue; yield return hung; float w0 = e * (half - 0.3f), w1 = e * (half - 0.38f); B(black, Mathf.Min(w0, w1), Mathf.Max(w0, w1), 1.5f, 3.9f, v - 1.75f, v + 1.75f); B(neon, Mathf.Min(w0, w1 - e * 0.01f), Mathf.Max(w0, w1 - e * 0.01f), 1.42f, 1.5f, v - 1.75f, v + 1.75f);
                var spot = c.W(e * (half - 0.45f), 2.7f, v); CarFrame(at(spot), spot, c.Yaw + e * 90, pic, c.Who.Hex);
                yield return hung;
            }
        }

        /// What you see once you're near: the desk, somewhere to sit, coffee, the wheel wall, plants and strings of lights.
        public static void CarLotInside(Kit k, CarLot c)
        {
            float half = c.Wide / 2, F = c.Fore, D = c.Deep, H = CarLot.High; var black = Pt("#17191D", 0.55f); var steel = Surf.Get("brushed", "#A9AFB6"); var neon = Shapes.Glow(Shapes.Hex(c.Who.Hex)); var accent = Pt(c.Who.Hex, 0.5f); var wood = Surf.Get("timber", "#8A5F3A"); var marble = Surf.Get("marble", "#F0EDE6"); var lamp = Shapes.Glow(Shapes.Hex("#FFF4E2")); var leaf = Pt("#3F7A45", 0.25f); var leaf2 = Pt("#5B9A55", 0.25f); var pot = Surf.Get("concrete", "#B9B4AA"); var cloth = Pt("#3A4250", 0.2f); var cream = Pt("#E9E2D4", 0.25f);
            void B(Material m, float u0, float u1, float y0, float y1, float v0, float v1) => k.Box(m, c.W((u0 + u1) / 2, (y0 + y1) / 2, (v0 + v1) / 2), new Vector3(Mathf.Abs(u1 - u0), y1 - y0, Mathf.Abs(v1 - v0)), c.Q, Vector2.one * 0.5f, true, true);
            void Tube(Material m, float u0, float y0, float v0, float u1, float y1, float v1, float r, int sides = 8) => k.Tube(m, c.W(u0, y0, v0), c.W(u1, y1, v1), r, sides);
            float b = D - 0.3f;
            // Slats across the back wall, with a dark board for the name in the middle.
            for (float u = -half + 0.6f; u < half - 0.5f; u += 0.42f) if (Mathf.Abs(u) > 5.2f) B(wood, u - 0.08f, u + 0.08f, 0.1f, H - 0.1f, b - 0.15f, b); B(black, -5.1f, 5.1f, 1.5f, 4.5f, b - 0.14f, b); B(neon, -5.14f, 5.14f, 4.5f, 4.55f, b - 0.16f, b); B(neon, -5.14f, 5.14f, 1.45f, 1.5f, b - 0.16f, b); foreach (int e in new[] { -1, 1 }) B(neon, e * 5.12f - 0.03f, e * 5.12f + 0.03f, 1.45f, 4.55f, b - 0.16f, b);
            // The desk: timber front, marble top, two screens, a key tray and a card stand.
            float du = half - 5.2f, dv = D - 2.6f; B(black, du - 1.9f, du + 1.9f, 0.03f, 0.12f, dv - 0.35f, dv + 0.35f); B(wood, du - 2, du + 2, 0.12f, 1.0f, dv - 0.42f, dv + 0.42f); B(marble, du - 2.1f, du + 2.1f, 1.0f, 1.07f, dv - 0.5f, dv + 0.5f); B(neon, du - 2, du + 2, 0.16f, 0.2f, dv - 0.44f, dv - 0.42f);
            foreach (int e in new[] { -1, 1 }) { B(black, du + e * 1.1f - 0.32f, du + e * 1.1f + 0.32f, 1.2f, 1.6f, dv + 0.08f, dv + 0.11f); B(steel, du + e * 1.1f - 0.03f, du + e * 1.1f + 0.03f, 1.07f, 1.25f, dv + 0.11f, dv + 0.14f); B(black, du + e * 1.1f - 0.12f, du + e * 1.1f + 0.12f, 1.07f, 1.085f, dv + 0.03f, dv + 0.2f); B(Shapes.Glow(Shapes.Hex("#BFD8EE")), du + e * 1.1f - 0.29f, du + e * 1.1f + 0.29f, 1.23f, 1.57f, dv + 0.11f, dv + 0.113f); } B(accent, du - 0.25f, du + 0.25f, 1.07f, 1.1f, dv - 0.3f, dv - 0.05f); for (int i = 0; i < 4; i++) B(i % 2 == 0 ? steel : black, du - 0.18f + i * 0.1f, du - 0.12f + i * 0.1f, 1.1f, 1.115f, dv - 0.26f, dv - 0.12f);
            // Somewhere to sit in the other corner: a sofa, two chairs, a low table with catalogs on a rug.
            float su = -half + 4.2f, sv = D - 3.4f; B(Pt("#7A3B34", 0.1f), su - 2.4f, su + 2.4f, 0.035f, 0.05f, sv - 1.7f, sv + 1.5f); B(accent, su - 2.2f, su + 2.2f, 0.05f, 0.054f, sv - 1.5f, sv + 1.3f); B(Pt("#E9E2D4", 0.1f), su - 2.05f, su + 2.05f, 0.054f, 0.058f, sv - 1.35f, sv + 1.15f);
            B(cloth, su - 1.5f, su + 1.5f, 0.14f, 0.42f, sv + 1.5f, sv + 2.4f); B(cloth, su - 1.5f, su + 1.5f, 0.42f, 0.86f, sv + 2.14f, sv + 2.4f); foreach (int e in new[] { -1, 1 }) { B(cloth, su + e * 1.5f - 0.13f, su + e * 1.5f + 0.13f, 0.14f, 0.62f, sv + 1.5f, sv + 2.4f); B(cream, su + e * 0.7f - 0.66f, su + e * 0.7f + 0.66f, 0.42f, 0.5f, sv + 1.53f, sv + 2.12f); B(accent, su + e * 1.05f - 0.2f, su + e * 1.05f + 0.2f, 0.5f, 0.86f, sv + 2.0f, sv + 2.12f); foreach (float v in new[] { 1.6f, 2.3f }) B(steel, su + e * 1.4f - 0.03f, su + e * 1.4f + 0.03f, 0.03f, 0.14f, sv + v - 0.03f, sv + v + 0.03f); }
            B(wood, su - 0.7f, su + 0.7f, 0.36f, 0.41f, sv - 0.35f, sv + 0.35f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Tube(black, su + e * 0.62f, 0.03f, sv + f * 0.27f, su + e * 0.55f, 0.37f, sv + f * 0.22f, 0.02f, 6); for (int i = 0; i < 3; i++) B(i == 0 ? accent : i == 1 ? cream : black, su - 0.45f + i * 0.02f, su - 0.15f + i * 0.02f, 0.41f + i * 0.012f, 0.422f + i * 0.012f, sv - 0.2f, sv + 0.2f); k.Cyl(cream, c.W(su + 0.3f, 0.41f, sv), 0.045f, 0.09f, 12);
            // The coffee bar by the side wall: machine, cups, two stools. The wheel wall across from it.
            float cu = -half + 0.75f, cv = F + (D - F) * 0.56f; B(wood, cu - 0.35f, cu + 0.35f, 0.03f, 1.02f, cv - 1.4f, cv + 1.4f); B(marble, cu - 0.42f, cu + 0.42f, 1.02f, 1.08f, cv - 1.5f, cv + 1.5f); B(steel, cu - 0.25f, cu + 0.2f, 1.08f, 1.5f, cv - 0.9f, cv - 0.2f); B(black, cu + 0.2f, cu + 0.3f, 1.32f, 1.48f, cv - 0.85f, cv - 0.25f); foreach (int e in new[] { -1, 1 }) { Tube(black, cu + 0.27f, 1.26f, cv - 0.55f + e * 0.16f, cu + 0.27f, 1.33f, cv - 0.55f + e * 0.16f, 0.03f); k.Cyl(cream, c.W(cu + 0.26f, 1.08f, cv - 0.55f + e * 0.16f), 0.036f, 0.07f, 10); } for (int i = 0; i < 8; i++) k.Cyl(cream, c.W(cu - 0.1f + i % 2 * 0.1f, 1.08f + i / 4 * 0.06f, cv + 0.2f + i % 4 * 0.11f), 0.036f, 0.065f, 10); foreach (float v in new[] { -0.7f, 0.7f }) { var p = c.W(cu + 1.05f, 0.03f, cv + v); k.Cyl(steel, p, 0.2f, 0.02f, 16); k.Cyl(steel, p, 0.025f, 0.68f, 8); k.Cyl(accent, p + Vector3.up * 0.68f, 0.18f, 0.07f, 16); } for (int i = 0; i < 2; i++) { B(wood, cu - 0.44f, cu - 0.2f, 1.9f + i * 0.5f, 1.94f + i * 0.5f, cv - 1.3f, cv + 1.3f); for (int j = 0; j < 9; j++) k.Cyl(j % 3 == 0 ? accent : j % 3 == 1 ? cream : steel, c.W(cu - 0.32f, 1.94f + i * 0.5f, cv - 1.1f + j * 0.27f), 0.045f, 0.12f + j % 2 * 0.06f, 10); }
            float wu = half - 0.3f; B(black, wu - 0.05f, wu, 0.7f, 4.3f, cv - 3.1f, cv + 3.1f); B(neon, wu - 0.07f, wu, 4.3f, 4.34f, cv - 3.1f, cv + 3.1f); string[] rims = { "#C9CDD2", "#2A2C30", "#B88A3A", "#8E949B", "#E8E6E0", "#6E2A2A" };
            for (int i = 0; i < 8; i++)
            {
                float v = cv - 2.3f + i % 4 * 1.53f, y = 1.55f + i / 4 * 1.6f; var rim = Pt(rims[i % rims.Length], 0.8f); Tube(Pt("#1B1C1E", 0.25f), wu - 0.05f, y, v, wu - 0.27f, y, v, 0.66f, 28); Tube(rim, wu - 0.27f, y, v, wu - 0.285f, y, v, 0.47f, 28); Tube(black, wu - 0.285f, y, v, wu - 0.288f, y, v, 0.42f, 28); int arms = 5 + i % 4 * 2; for (int j = 0; j < arms; j++) { float a = j * Mathf.PI * 2 / arms; Tube(rim, wu - 0.3f, y, v, wu - 0.3f, y + Mathf.Sin(a) * 0.43f, v + Mathf.Cos(a) * 0.43f, 0.03f + 0.02f * (9 - arms) / 4f, 6); } Tube(rim, wu - 0.27f, y, v, wu - 0.34f, y, v, 0.085f, 12);
            }
            // Plants in tubs by the pillars, and a rope of bulbs over the cars outside.
            void Plant(float u, float v, float y, int seed) { var p = c.W(u, y, v); k.Cyl(pot, p, 0.26f, 0.5f, 14, true, 0.5f, 0.33f); k.Cyl(Pt("#3A2A1C", 0.1f), p + Vector3.up * 0.47f, 0.3f, 0.04f, 14); for (int i = 0; i < 16; i++) { float a = i * 2.4f + seed, h = 0.8f + i % 5 * 0.2f, r = 0.25f + i % 4 * 0.12f; var top = p + new Vector3(Mathf.Cos(a) * r, 0.5f + h, Mathf.Sin(a) * r); var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.07f; var low = p + new Vector3(Mathf.Cos(a) * 0.06f, 0.5f, Mathf.Sin(a) * 0.06f); var bend = Vector3.Lerp(low, top, 0.62f) + Vector3.up * 0.1f; var m = i % 2 == 0 ? leaf : leaf2; foreach (int f in new[] { 1, -1 }) { k.Quad(m, low - side * 0.3f * f, bend - side * f, bend + side * f, low + side * 0.3f * f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(m, bend - side * f, top, bend + side * f, Vector2.zero, Vector2.up, Vector2.right); } } }
            foreach (int e in new[] { -1, 1 }) { Plant(e * (CarLot.Door + 1.35f), F + 1.1f, 0.03f, 3 + e); Plant(e * (half - 0.9f), D - 0.95f, 0.03f, 8 + e); Plant(e * (CarLot.Door + 1.5f), F - 0.75f, 0.02f, 12 + e); var a = c.W(e * (half - 0.5f), 4.2f, 0.7f); var z = c.W(e * (CarLot.Door + 1.2f), 4.0f, F - 2.3f); BulbString(k, a, z, 0.5f); BulbString(k, a, c.W(e * (half - 0.5f), 4.7f, F - 0.2f), 0.35f); }
        }

        /// Where the lit frames hang: what's left of the side walls next to the wheels and the coffee bar.
        static IEnumerable<(int side, float v)> CarLotFrames(CarLot c)
        {
            float cv = c.Fore + (c.Deep - c.Fore) * 0.56f; foreach (int e in new[] { -1, 1 }) { float free = e > 0 ? 3.3f : 1.8f; for (float v = cv - free - 1.95f; v > c.Fore + 2.3f; v -= 3.9f) yield return (e, v); for (float v = cv + free + 1.95f; v < c.Deep - 2.1f; v += 3.9f) yield return (e, v); }
        }
        /// One of their pictures, lit, on a wall.
        static void CarFrame(Transform on, Vector3 at, float yaw, Sprite pic, string hex)
        {
            var go = new GameObject("Picture", typeof(RectTransform)); go.transform.SetParent(on, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace; var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(330, 220); rt.localScale = Vector3.one * 0.01f;
            var bg = Ui.Panel("Back", rt, Color.Lerp(Shapes.Hex(hex), Color.black, 0.55f), false, 3f); Ui.Stretch(bg.rectTransform); var im = new GameObject("Car", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>(); im.transform.SetParent(rt, false); im.sprite = pic; im.preserveAspect = true; im.raycastTarget = false; Ui.Place(im.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(316, 206));
        }

        /// What stops you in there: the same things as above.
        public static IEnumerable<Rect> CarLotSolids(CarLot c)
        {
            float half = c.Wide / 2, F = c.Fore, D = c.Deep, du = half - 5.2f, dv = D - 2.6f, su = -half + 4.2f, sv = D - 3.4f, cv = F + (D - F) * 0.56f;
            yield return c.R(du - 2, dv - 0.42f, du + 2, dv + 0.42f); yield return c.R(su - 1.63f, sv + 1.5f, su + 1.63f, sv + 2.4f); yield return c.R(su - 0.65f, sv - 0.32f, su + 0.65f, sv + 0.32f); yield return c.R(-half + 0.35f, cv - 1.4f, -half + 1.1f, cv + 1.4f);
            foreach (int e in new[] { -1, 1 }) foreach (var (u, v) in new[] { (e * (CarLot.Door + 1.35f), F + 1.1f), (e * (half - 0.9f), D - 0.95f), (e * (CarLot.Door + 1.5f), F - 0.75f) }) yield return c.R(u - 0.24f, v - 0.24f, u + 0.24f, v + 0.24f);
        }
    }
}
