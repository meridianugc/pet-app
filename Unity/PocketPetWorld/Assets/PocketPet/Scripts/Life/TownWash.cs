using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Sudsy Car Wash from the street: a tunnel you drive your own car through. In under the big sign on the
    /// north street, 28 m south past the soap, brushes, rinse and dryers, out into the court behind the shops, and
    /// from there to either avenue. Everything that moves in the tunnel is DriveWash.
    public partial class Town
    {
        /// The inside of the tunnel. You drive in at yMax and out at yMin.
        public Rect WashTunnel { get; private set; }
        public const float WashHigh = 4.2f;
        /// Meters from the mouth to each station.
        public static readonly float[] WashArches = { 2.2f, 5.4f, 19.6f, 22f }, WashMitters = { 8.4f, 9.6f }, WashBrushes = { 12f, 16.8f }, WashDryers = { 24.4f, 26f };
        public const float WashRoller = 14.4f;

        /// A tiled wash tunnel with a glass office beside it, the vacuum court behind. Faces north.
        void CarWash(Kit k, Rect r, Rect inner)
        {
            var e = new Side(r, 1); var tile = Sf("tile", "#F2F6F7"); var blue = Pt("#1D8FC4", 0.6f); var steel = Surf.Get("brushed", "#B9BEC3"); var dark = Pt("#20262B", 0.4f); var chrome = Pt("#CDD4D8", 0.86f);
            var white = Pt("#E9EEF0", 0.45f); var yellow = Pt("#E8B021", 0.5f); Material Lit(string hex) => Shapes.Glow(Shapes.Hex(hex)); var cyan = Lit("#2EC5FF"); var pink = Lit("#FF5FB0");
            const float high = 5.4f, a = 8.2f, b = 14.2f, top = WashHigh, tunnel = 28;
            float xE = r.xMax - a, xW = r.xMax - b, mid = (xE + xW) / 2, zIn = r.yMax, zBack = r.yMin, zOut = r.yMax - tunnel;
            WashTunnel = Rect.MinMaxRect(xW, zOut, xE, zIn);
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) => k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)), 0, 0.5f, true, under);

            // The building, open at both ends of the tunnel.
            for (int i = 0; i < 4; i++)
            {
                var w = new Side(r, i); bool open = i < 2; float o0 = i == 1 ? a : r.width - b, o1 = o0 + b - a;
                if (open)
                {
                    if (i == 1) { w.Wall(k, tile, 7, a, 0, high); w.Wall(k, tile, 0, 7, 3, high); } else w.Wall(k, tile, 0, o0, 0, high);
                    w.Wall(k, tile, o1, w.Wide, 0, high); w.Wall(k, tile, o0, o1, top, high);
                    w.Box(k, blue, 0, o0, 0, 0.35f, 0.04f); w.Box(k, blue, o1, w.Wide, 0, 0.35f, 0.04f);
                }
                else { w.Wall(k, tile, 0, w.Wide, 0, high); w.Box(k, blue, 0, w.Wide, 0, 0.35f, 0.04f); }
                w.Box(k, blue, 0, w.Wide, high - 0.9f, high, 0.12f); w.Box(k, steel, 0, w.Wide, high, high + 0.12f, 0.18f); w.Box(k, cyan, 0, w.Wide, high - 0.98f, high - 0.92f, 0.1f);
            }
            RoofTop(k, LookOf(RowLooks[0]), r, high + 0.1f, 0.4f, 6, false);

            // Inside the building part: tiled walls with a blue band.
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? xW : xE; B(tile, x, x + s * 0.1f, 0, top, zBack, zIn - 0.02f); B(blue, x - s * 0.02f, x, 1.0f, 1.35f, zBack, zIn - 0.1f); B(yellow, x - s * 0.02f, x, 1.38f, 1.42f, zBack, zIn - 0.1f);
            }

            // The long glass part behind it: five big windows a side, so you can watch the cars from the court.
            const int bays = 5; float bay = (zBack - zOut) / bays, thick = 0.3f;
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? xW : xE, x1 = x + s * thick, half = x + s * thick / 2;
                B(tile, x, x1, 0, 0.95f, zOut, zBack); B(tile, x, x1, 3.3f, top, zOut, zBack); B(blue, x1, x1 + s * 0.04f, 0, 0.35f, zOut, zBack); B(steel, x - s * 0.05f, x1 + s * 0.08f, 0.95f, 1.0f, zOut, zBack);
                for (int i = 0; i <= bays; i++) { float z = zOut + i * bay, z0 = Mathf.Max(zOut, z - 0.35f), z1 = Mathf.Min(zBack, z + 0.35f); B(tile, x, x1, 0.95f, 3.3f, z0, z1); }
                for (int i = 0; i < bays; i++)
                {
                    float z0 = zOut + i * bay + 0.35f, z1 = z0 + bay - 0.7f, zm = (z0 + z1) / 2;
                    foreach (int f in new[] { -1, 1 }) { float q = half + f * 0.01f; if (f > 0) k.Quad(Pane, V(q, 1, z0), V(q, 3.3f, z0), V(q, 3.3f, z1), V(q, 1, z1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); else k.Quad(Pane, V(q, 1, z1), V(q, 3.3f, z1), V(q, 3.3f, z0), V(q, 1, z0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    B(chrome, half - 0.05f, half + 0.05f, 1, 3.3f, z0, z0 + 0.07f); B(chrome, half - 0.05f, half + 0.05f, 1, 3.3f, z1 - 0.07f, z1); B(chrome, half - 0.05f, half + 0.05f, 1, 3.3f, zm - 0.03f, zm + 0.03f); B(chrome, half - 0.05f, half + 0.05f, 3.23f, 3.3f, z0, z1);
                }
                // A blue lip along the roof with a line of light under it.
                B(blue, x1, x1 + s * 0.14f, top - 0.1f, top + 0.65f, zOut - 0.14f, zBack); B(steel, x, x1 + s * 0.2f, top + 0.65f, top + 0.75f, zOut - 0.2f, zBack); B(s < 0 ? pink : cyan, x1, x1 + s * 0.1f, top - 0.18f, top - 0.11f, zOut, zBack);
            }
            B(white, xW - thick, xE + thick, top, top + 0.3f, zOut, zBack); B(Sf("gravel", "#8B867C"), xW - thick, xE + thick, top + 0.3f, top + 0.33f, zOut, zBack, false);
            B(blue, xW - thick, xE + thick, top, top + 0.65f, zOut - 0.14f, zOut); B(steel, xW - thick, xE + thick, top + 0.65f, top + 0.75f, zOut - 0.2f, zOut);
            B(white, xW, xE, top, top + 0.1f, zBack, zIn - 0.02f);
            // On that roof: the blowers' ducts, two water tanks and a row of skylights.
            foreach (float s in WashDryers) { float z = zIn - s; k.Cyl(steel, V(mid - 1.4f, top + 0.33f, z), 0.34f, 0.7f, 14); k.Cyl(steel, V(mid - 1.4f, top + 1.03f, z), 0.48f, 0.12f, 14); k.Tube(steel, V(mid - 1.4f, top + 0.55f, z), V(mid + 1.6f, top + 0.55f, z), 0.2f, 12); }
            for (int i = 0; i < 2; i++) { var p = V(mid + (i * 2 - 1) * 1.3f, top + 0.33f, zBack - 1.6f); k.Cyl(blue, p, 0.75f, 1.2f, 18); k.Dome(blue, p + Vector3.up * 1.2f, 0.75f, 0.25f, 18, 4); k.Cyl(chrome, p + Vector3.up * 0.5f, 0.77f, 0.05f, 18, false); }
            for (int i = 0; i < 3; i++) { float z = zBack - 4.6f - i * 2.2f; B(steel, mid - 0.9f, mid + 0.9f, top + 0.3f, top + 0.5f, z - 0.7f, z + 0.7f); k.Dome(Pt("#CFE3EC", 0.9f), V(mid, top + 0.5f, z), 0.62f, 0.3f, 14, 4); }

            // A lit frame around each end.
            foreach (int f in new[] { 1, -1 })
            {
                float z = f > 0 ? zIn : zOut, z1 = z + f * 0.35f, z2 = z + f * 0.37f; if (f < 0) { z = zOut - 0.14f; z1 = z - 0.3f; z2 = z1 - 0.02f; }
                foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? xW : xE; B(blue, x, x + s * 0.5f, 0, top + 0.1f, z, z1); B(f > 0 ? cyan : pink, x + s * 0.1f, x + s * 0.2f, 0.4f, top - 0.05f, z1, z2); for (int i = 0; i < 4; i++) B(i % 2 == 0 ? yellow : dark, x - s * 0.01f, x + s * 0.51f, 0.05f + i * 0.2f, 0.25f + i * 0.2f, z1, z1 + f * 0.012f); }
                B(blue, xW - 0.5f, xE + 0.5f, top - 0.05f, top + 0.35f, z, z1); B(f > 0 ? cyan : pink, xW - 0.2f, xE + 0.2f, top + 0.1f, top + 0.2f, z1, z2);
                // Short strips along the top keep the spray in.
                if (f > 0) for (int i = 0; i < 24; i++) B(Pt(i % 2 == 0 ? "#2A6FD0" : "#D5E6F4", 0.45f), xW + 0.25f * i + 0.02f, xW + 0.25f * i + 0.23f, top - 0.62f - (i * 7 % 3) * 0.05f, top - 0.02f, zIn - 0.14f - (i % 2) * 0.03f, zIn - 0.12f - (i % 2) * 0.03f);
            }

            // The floor: wet concrete, a drain down the middle, the conveyor and the rails that hold your wheels.
            B(Pt("#59636A", 0.88f), xW, xE, 0.02f, 0.05f, zOut, zIn, false); B(dark, mid - 0.32f, mid + 0.32f, 0.05f, 0.056f, zOut + 0.5f, zIn - 0.8f, false);
            for (float z = zOut + 0.7f; z < zIn - 0.9f; z += 0.45f) B(steel, mid - 0.32f, mid + 0.32f, 0.056f, 0.072f, z, z + 0.1f, false);
            foreach (int s in new[] { -1, 1 })
            {
                float x = mid + s * 1.5f; k.Tube(yellow, V(x, 0.2f, zOut + 0.2f), V(x, 0.2f, zIn - 1.1f), 0.055f, 10); k.Tube(yellow, V(x, 0.2f, zIn - 1.1f), V(x + s * 0.9f, 0.2f, zIn + 0.5f), 0.055f, 10);
                for (float z = zOut + 0.3f; z < zIn - 1; z += 2.2f) { k.Cyl(chrome, V(x, 0.05f, z), 0.05f, 0.15f, 8); B(chrome, x - 0.1f, x + 0.1f, 0.05f, 0.065f, z - 0.1f, z + 0.1f, false); }
            }
            B(dark, mid - 1.22f, mid - 0.86f, 0.05f, 0.055f, zOut + 0.4f, zIn - 0.6f, false);
            for (float z = zOut + 0.6f; z < zIn - 0.8f; z += 0.5f) k.Tube(chrome, V(mid - 1.2f, 0.06f, z), V(mid - 0.88f, 0.06f, z), 0.03f, 6, false);

            // Ceiling: light panels, water and soap pipes with a drop at every station, lines of light down both walls.
            for (float z = zOut + 2; z < zIn - 1; z += 4) { B(chrome, mid - 0.75f, mid + 0.75f, top - 0.07f, top, z - 0.2f, z + 0.2f); B(Lit("#F4FBFF"), mid - 0.68f, mid + 0.68f, top - 0.08f, top - 0.069f, z - 0.14f, z + 0.14f); }
            string[] pipes = { "#1D8FC4", "#FF5FB0", "#E8B021" };
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? xW : xE; for (int i = 0; i < 3; i++) k.Tube(Pt(pipes[i], 0.5f), V(x - s * (0.12f + i * 0.13f), top - 0.12f, zOut + 0.3f), V(x - s * (0.12f + i * 0.13f), top - 0.12f, zIn - 0.4f), 0.045f, 8);
                B(s < 0 ? pink : cyan, x - s * 0.05f, x, 3.4f, 3.48f, zOut + 0.2f, zIn - 0.3f); B(chrome, x - s * 0.035f, x, 3.32f, 3.56f, zOut + 0.2f, zIn - 0.3f);
                foreach (float d in new[] { 2.2f, 5.4f, 19.6f, 22f }) { float z = zIn - d - 0.3f; k.Tube(Pt(pipes[Mathf.RoundToInt(d) % 3], 0.5f), V(x - s * 0.1f, top - 0.14f, z), V(x - s * 0.1f, 0.6f, z), 0.035f, 8); B(dark, x - s * 0.16f, x, 1.5f, 1.75f, z - 0.1f, z + 0.1f); }
            }
            // The arm posts of the brushes and the frames of the blowers.
            foreach (float d in WashBrushes) foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? xW : xE, z = zIn - d; B(yellow, x - s * 0.02f, x - s * 0.24f, 0.05f, top, z - 0.6f, z - 0.42f); B(yellow, x - s * 0.02f, x - s * 0.24f, 0.05f, top, z + 0.42f, z + 0.6f); B(dark, x - s * 0.02f, x - s * 0.3f, 3.0f, 3.3f, z - 0.62f, z + 0.62f); }
            foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? xW : xE, z = zIn - WashRoller; B(yellow, x - s * 0.02f, x - s * 0.24f, 0.05f, top, z - 0.12f, z + 0.12f); }
            for (int i = 0; i < WashDryers.Length; i++) foreach (int s in new[] { -1, 1 }) { float x = s < 0 ? xW : xE, y = 1.12f + i * 0.5f, z = zIn - WashDryers[i]; B(chrome, x - s * 0.4f, x, y - 0.06f, y + 0.06f, z - 0.06f, z + 0.06f); B(chrome, x - s * 0.03f, x, y - 0.2f, y + 0.2f, z - 0.2f, z + 0.2f); }
            // What's coming up, in lights.
            foreach (var (text, d, hex) in new[] { ("PRE-SOAK", 1.7f, "#1D8FC4"), ("FOAM BATH", 4.9f, "#E0479A"), ("SOFT BRUSHES", 11f, "#D8303C"), ("RINSE", 19.1f, "#2E9E5B"), ("HOT WAX", 21.5f, "#D88A12"), ("DRY", 23.6f, "#1D8FC4") }) Sign(V(mid, 3.58f, zIn - d), 0, text, hex, text.Length * 0.27f + 0.5f, 0.42f);

            // The office, the big sign and the menu board.
            k.Quad(ShopWall, e.P(0.2f, 0, -0.02f), e.P(0.2f, 3, -0.02f), e.P(7, 3, -0.02f), e.P(7, 0, -0.02f), new Vector2(18, 0) / 2, new Vector2(18, 3) / 2, new Vector2(24.8f, 3) / 2, new Vector2(24.8f, 0) / 2);
            const float door = 5.6f; e.Box(k, steel, door - 0.6f, door - 0.52f, 0, 2.4f, 0.05f); e.Box(k, steel, door + 0.52f, door + 0.6f, 0, 2.4f, 0.05f); e.Box(k, steel, door - 0.6f, door + 0.6f, 2.4f, 2.5f, 0.05f); e.Box(k, Shapes.Mat(Shapes.Hex("#22303C"), 0.95f), door - 0.52f, door + 0.52f, 0.05f, 2.4f, 0.02f);
            Sign(e.P((a + b) / 2, high - 0.42f, 0.2f), 0, "SUDSY CAR WASH", "#1D8FC4", 8.5f, 0.8f);
            e.Box(k, steel, 15.1f, 20.5f, 1.0f, 3.9f, 0.1f); Sign(e.P(17.8f, 3.45f, 0.24f), 0, "DRIVE RIGHT IN", "#D8303C", 5.0f, 0.7f);
            string[] steps = { "Pre-soak  ·  Foam bath", "Soft brushes  ·  Rinse", "Hot wax  ·  Blow dry" }; for (int i = 0; i < 3; i++) Sign(e.P(17.8f, 2.75f - i * 0.45f, 0.2f), 0, steps[i], "#1F2A33", 5.0f, 0.4f); Sign(e.P(17.8f, 1.35f, 0.24f), 0, "THE WORKS  $18", "#1D8FC4", 5.0f, 0.5f);
            Sign(V(mid, top + 0.15f, zOut - 0.62f), 180, "THANKS!  STAY SHINY", "#1D8FC4", 5.2f, 0.42f);
            // The back of the office, seen from the court: a staff door, a window with a blind and a friendly line.
            var back = new Side(r, 0); float ob = r.width - a; back.Box(k, blue, ob + 1.0f, ob + 1.95f, 0.05f, 2.2f, 0.04f); foreach (float x in new[] { ob + 0.92f, ob + 1.95f }) back.Box(k, steel, x, x + 0.08f, 0, 2.28f, 0.07f); back.Box(k, steel, ob + 0.92f, ob + 2.03f, 2.2f, 2.28f, 0.07f); back.Box(k, chrome, ob + 1.76f, ob + 1.86f, 1.0f, 1.12f, 0.1f); back.Box(k, Lit("#FFF6E2"), ob + 1.3f, ob + 1.65f, 2.45f, 2.55f, 0.16f);
            back.Box(k, Shapes.Mat(Shapes.Hex("#22303C"), 0.95f), ob + 5.0f, ob + 7.4f, 1.1f, 2.4f, 0.02f); for (int i = 0; i < 9; i++) back.Box(k, white, ob + 5.05f, ob + 7.35f, 1.5f + i * 0.1f, 1.53f + i * 0.1f, 0.03f); foreach (var (x0, x1, y0, y1) in new[] { (4.92f, 7.48f, 2.4f, 2.48f), (4.92f, 7.48f, 1.02f, 1.1f), (4.92f, 5.0f, 1.1f, 2.4f), (7.4f, 7.48f, 1.1f, 2.4f) }) back.Box(k, steel, ob + x0, ob + x1, y0, y1, 0.07f);
            Sign(back.P(ob + 4.1f, 3.4f, 0.1f), 180, "HAPPY CAR, HAPPY DAY", "#E0479A", 6.4f, 0.6f);
            // A planter under the menu, bollards at the mouth, the soap drums by the back wall.
            var bush = Pt("#4F7F45", 0.12f); e.Box(k, Sf("concrete", "#A9A49A"), 15.1f, 20.5f, 0, 0.5f, 0.8f); for (int i = 0; i < 9; i++) k.Dome(i % 3 == 1 ? Pt("#6B9A4E", 0.12f) : bush, e.P(15.5f + i * 0.58f, 0.48f, 0.42f), 0.34f, 0.32f + i * 5 % 3 * 0.06f, 10, 4);
            foreach (float x in new[] { a - 0.9f, b + 0.75f }) { var p = e.P(x, 0, 0.8f); k.Cyl(yellow, p, 0.11f, 1.0f, 12); k.Dome(yellow, p + Vector3.up, 0.11f, 0.08f, 12, 3); k.Cyl(dark, p + Vector3.up * 0.7f, 0.113f, 0.12f, 12, false); Solids.Add(new Rect(p.x - 0.15f, p.z - 0.15f, 0.3f, 0.3f)); }
            for (int i = 0; i < 3; i++) { var p = V(xE + 2.75f + i * 0.75f, 0, zBack - 0.45f); k.Cyl(Pt(pipes[i], 0.45f), p, 0.32f, 0.95f, 16); foreach (float y in new[] { 0.3f, 0.62f }) k.Cyl(Pt(pipes[i], 0.45f), p + Vector3.up * y, 0.335f, 0.04f, 16); k.Cyl(dark, p + Vector3.up * 0.95f, 0.06f, 0.05f, 8); k.Tube(dark, p + V(0, 0.98f, 0), V(p.x, 1.7f, zBack - 0.05f), 0.02f, 6); }

            // What cars, people and the camera bump into: the two halves of the building and the glass walls, not the tunnel.
            var office = Rect.MinMaxRect(xE, zBack, r.xMax, zIn); var west = Rect.MinMaxRect(r.xMin, zBack, xW, zIn);
            foreach (var part in new[] { office, west }) { Solids.Add(part); Roofs.Add((part, high)); ShadeFoot(k, part); }
            Solids.Add(Rect.MinMaxRect(xW - thick, zOut, xW, zBack)); Solids.Add(Rect.MinMaxRect(xE, zOut, xE + thick, zBack));
            Map.Add((r, Shapes.Hex("#2EC5FF"), 3)); Map.Add((Rect.MinMaxRect(xW - thick, zOut, xE + thick, zBack), Shapes.Hex("#2EC5FF"), 3));
            shopDoors["carwash"] = (e.P(door, 0), e.P(door, 0, 0.95f));

            WashCourt(k, r, inner, zOut, mid);
        }

        /// Behind the wash: the lane out to both avenues, six vacuum bays under curved roofs, and a strip of garden.
        void WashCourt(Kit k, Rect r, Rect inner, float zOut, float mid)
        {
            var steel = Surf.Get("brushed", "#B9BEC3"); var blue = Pt("#1D8FC4", 0.6f); var white = Pt("#F4F4F0", 0.3f); var dark = Pt("#20262B", 0.4f); var yellow = Pt("#E8B021", 0.5f); var chrome = Pt("#CDD4D8", 0.86f);
            float south = inner.yMin + 14.4f, north = inner.yMax - 14.4f, lane = zOut - 8.6f, curb = Sidewalk + 0.4f;      // lane: the middle of the way out
            var court = Rect.MinMaxRect(inner.xMin, south, inner.xMax, north);
            Look.Ground(root, court, 0.04f, Look.Asphalt(), "Wash court"); Map.Add((court, Shapes.Hex("#6E7486"), 2));
            // The ways in and out, over the sidewalks, with nothing standing in them.
            void Drive(Rect d, bool alongX, float edge)
            {
                Look.Ground(root, d, 0.036f, Look.Asphalt(), "Driveway"); Look.Ground(root, alongX ? new Rect(edge - 0.1f, d.y, 0.2f, d.height) : new Rect(d.x, edge - 0.1f, d.width, 0.2f), 0.104f, Look.Asphalt(), "Dropped curb");
                ParkingGarage.Keep.Add(Rect.MinMaxRect(d.xMin - 0.8f, d.yMin - 0.8f, d.xMax + 0.8f, d.yMax + 0.8f));
            }
            Drive(Rect.MinMaxRect(mid - 3.9f, r.yMax, mid + 3.9f, inner.yMax + curb + 0.4f), false, inner.yMax + curb);
            Drive(Rect.MinMaxRect(inner.xMin - curb - 0.4f, lane - 3.8f, inner.xMin, lane + 3.8f), true, inner.xMin - curb);
            Drive(Rect.MinMaxRect(inner.xMax, lane - 3.8f, inner.xMax + curb + 0.4f, lane + 3.8f), true, inner.xMax + curb);

            const float paint = 0.056f;
            void Flat(Material m, float x0, float z0, float x1, float z1) => k.Face(m, V(x0, paint, z0), V(x0, paint, z1), V(x1, paint, z1), V(x1, paint, z0), Vector2.one * 0.5f);
            void Arrow(float x, float z, Vector2 dir)
            {
                Vector3 L(float along, float across) { var q = new Vector2(x, z) + dir * along + new Vector2(dir.y, -dir.x) * across; return V(q.x, paint, q.y); }
                k.Face(white, L(-1.3f, -0.12f), L(0.4f, -0.12f), L(0.4f, 0.12f), L(-1.3f, 0.12f), Vector2.one); k.Tri(white, L(0.4f, -0.45f), L(1.3f, 0), L(0.4f, 0.45f), Vector2.zero, Vector2.up, Vector2.right);
            }
            Arrow(mid, r.yMax + 1.7f, Vector2.down); Arrow(mid, zOut - 2.4f, Vector2.down); Arrow(mid - 5.5f, lane, Vector2.left); Arrow(mid + 7, lane, Vector2.right); Arrow(mid + 22, lane, Vector2.right);
            foreach (float z in new[] { lane - 3.8f, lane + 3.8f }) for (float x = inner.xMin + 0.5f; x < inner.xMax - 2; x += 3) if (z < lane || x < mid - 4 || x > mid + 22 || x > mid + 3 && x < mid + 9) Flat(white, x, z - 0.06f, x + 1.8f, z + 0.06f);

            // The vacuum bays.
            const int n = 6; const float wide = 3.7f; float x0 = inner.xMax - 2 - n * wide, zb = north - 1.2f, zf = zb - 5.6f;
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + i * wide; Flat(white, x - 0.05f, zf, x + 0.05f, zb);
                foreach (float z in new[] { zf + 0.5f, zb - 0.4f }) { k.Cyl(chrome, V(x, 0, z), 0.09f, 2.9f, 12); k.Cyl(dark, V(x, 0, z), 0.16f, 0.08f, 12); Solids.Add(new Rect(x - 0.15f, z - 0.15f, 0.3f, 0.3f)); }
                k.Tube(chrome, V(x, 2.9f, zf + 0.1f), V(x, 2.9f, zb), 0.07f, 10);
            }
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * wide, xm = x + wide / 2; const int seg = 7; var roof = i % 2 == 0 ? blue : Pt("#EEF3F5", 0.5f);
                Vector3 Bow(int s, float z, float up = 0) { float t = s / (float)seg; return V(Mathf.Lerp(x, x + wide, t), 2.95f + Mathf.Sin(t * Mathf.PI) * 0.75f + up, z); }
                for (int s = 0; s < seg; s++)
                {
                    k.Face(roof, Bow(s, zf, 0.05f), Bow(s, zb, 0.05f), Bow(s + 1, zb, 0.05f), Bow(s + 1, zf, 0.05f), Vector2.one * 0.5f); k.Face(Pt("#DCE6EA", 0.4f), Bow(s + 1, zf), Bow(s + 1, zb), Bow(s, zb), Bow(s, zf), Vector2.one * 0.5f);
                    foreach (float z in new[] { zf, zb }) k.Tube(chrome, Bow(s, z, 0.025f), Bow(s + 1, z, 0.025f), 0.045f, 8);
                }
                k.Box(Shapes.Glow(Shapes.Hex("#F4FBFF")), V(xm, 3.6f, (zf + zb) / 2), V(0.12f, 0.05f, 3.4f), 0, 0.5f, true, true);
                // The vacuum: a yellow canister at the back, an arm over the car and a hose that hangs from it.
                var p = V(xm, 0, zb - 0.35f); k.Cyl(Sf("concrete", "#A9A49A"), p, 0.42f, 0.12f, 16); k.Cyl(yellow, p + Vector3.up * 0.12f, 0.3f, 1.35f, 18); k.Dome(chrome, p + Vector3.up * 1.47f, 0.3f, 0.24f, 18, 5); k.Cyl(blue, p + Vector3.up * 0.95f, 0.306f, 0.18f, 18, false); k.Box(dark, p + V(0, 0.55f, -0.3f), V(0.24f, 0.3f, 0.06f)); k.Box(Shapes.Glow(Shapes.Hex("#8CF06A")), p + V(0, 0.62f, -0.335f), V(0.12f, 0.06f, 0.01f));
                k.Tube(chrome, p + Vector3.up * 1.6f, p + Vector3.up * 2.6f, 0.05f, 8); k.Tube(chrome, p + Vector3.up * 2.6f, p + V(0.9f, 2.6f, -1.6f), 0.045f, 8);
                var from = p + V(0.9f, 2.6f, -1.6f); var to = p + V(0.36f, 1.0f, -0.1f); var last = from; const int links = 12;
                for (int s = 1; s <= links; s++) { float t = s / (float)links; var q = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.75f; k.Tube(s % 2 == 0 ? dark : Pt("#3A4249", 0.4f), last, q, 0.045f, 8, false); last = q; }
                k.Tube(chrome, to, to + V(0, 0.34f, 0), 0.04f, 8, true, 0.055f); Solids.Add(new Rect(p.x - 0.4f, p.z - 0.4f, 0.8f, 0.8f));
                Sign(V(xm, 3.32f, zf - 0.05f), 180, "FREE VACUUM  " + (i + 1), i % 2 == 0 ? "#1D8FC4" : "#D8303C", 2.4f, 0.32f);
            }
            // Between bays: bins, and racks where the floor mats hang.
            for (int i = 1; i < n; i += 2)
            {
                float x = x0 + i * wide; var p = V(x, 0, zb - 1.3f); k.Cyl(Pt("#2E9E5B", 0.4f), p, 0.26f, 0.8f, 14); k.Dome(dark, p + Vector3.up * 0.8f, 0.27f, 0.2f, 14, 4); Solids.Add(new Rect(p.x - 0.26f, p.z - 0.26f, 0.52f, 0.52f));
                var m = V(x, 0, zb - 2.9f); foreach (int s in new[] { -1, 1 }) k.Cyl(chrome, m + V(0, 0, s * 0.75f), 0.035f, 1.35f, 8); k.Tube(chrome, m + V(0, 1.35f, -0.75f), m + V(0, 1.35f, 0.75f), 0.035f, 8); k.Box(Pt("#2B3036", 0.1f), m + V(0.03f, 1.0f, -0.36f), V(0.03f, 0.66f, 0.5f)); k.Box(Pt("#6B2430", 0.1f), m + V(-0.03f, 0.98f, 0.3f), V(0.03f, 0.7f, 0.5f)); Solids.Add(new Rect(m.x - 0.1f, m.z - 0.8f, 0.2f, 1.6f));
            }
            // Someone else's cars being vacuumed.
            Catalog.Spawn(root, new[] { "bl-hatch-lo", "sedan" }, V(x0 + wide * 1.5f, 0.04f, zb - 3.4f), 180, V(2.0f, 1.9f, 4.3f), true, "Vacuum car"); Solids.Add(new Rect(x0 + wide * 1.5f - 1, zb - 5.5f, 2, 4.2f));
            Catalog.Spawn(root, new[] { "bl-suv-lo", "suv" }, V(x0 + wide * 4.5f, 0.04f, zb - 3.4f), 0, V(2.0f, 1.9f, 4.3f), true, "Vacuum car"); Solids.Add(new Rect(x0 + wide * 4.5f - 1, zb - 5.5f, 2, 4.2f));

            // West of the glass: a strip of garden, a bench to watch from, and the tanks that clean the water again.
            var garden = Rect.MinMaxRect(inner.xMin + 0.4f, lane + 4.6f, inner.xMin + 3.4f, r.yMin - 0.6f); k.Ground(Sf("grass", "#86A852"), garden, 0.06f); foreach (int i in new[] { 0, 1, 2, 3 }) { var s = new Side(garden, i); s.Box(k, Sf("concrete", "#A9A49A"), -0.12f, s.Wide + 0.12f, 0, 0.16f, 0.12f, 0); }
            for (float z = garden.yMin + 2.2f; z < garden.yMax - 1; z += 5) Tree(V(garden.center.x, 0, z), 2.6f, 4.8f);
            for (float z = garden.yMin + 0.7f; z < garden.yMax; z += 1.25f) k.Dome(Pt(((int)(z * 3)) % 2 == 0 ? "#4F7F45" : "#6B9A4E", 0.12f), V(garden.xMax - 0.5f, 0.06f, z), 0.42f, 0.5f, 10, 4);
            float bx = garden.xMax + 0.75f, bz = lane + 8.6f; for (int i = 0; i < 4; i++) k.Box(Sf("planks", "#A8794A"), V(bx - 0.18f + i * 0.13f, 0.46f, bz), V(0.11f, 0.04f, 1.8f)); for (int i = 0; i < 3; i++) k.Box(Sf("planks", "#A8794A"), V(bx - 0.27f, 0.62f + i * 0.14f, bz), V(0.04f, 0.11f, 1.8f)); foreach (int s in new[] { -1, 1 }) k.Box(dark, V(bx, 0.23f, bz + s * 0.7f), V(0.44f, 0.46f, 0.06f)); Solids.Add(new Rect(bx - 0.3f, bz - 0.9f, 0.6f, 1.8f));
            for (int i = 0; i < 2; i++) { var p = V(garden.xMax + 1.15f, 0, r.yMin - 1.4f - i * 2.1f); k.Cyl(Sf("concrete", "#A9A49A"), p, 1.0f, 0.14f, 20); k.Cyl(Pt("#2E7F8F", 0.45f), p + Vector3.up * 0.14f, 0.9f, 2.3f, 22); k.Dome(Pt("#2E7F8F", 0.45f), p + Vector3.up * 2.44f, 0.9f, 0.35f, 22, 5); foreach (float y in new[] { 0.7f, 1.5f, 2.2f }) k.Cyl(chrome, p + Vector3.up * y, 0.915f, 0.05f, 22, false); k.Tube(blue, p + V(0.85f, 0.6f, 0), V(WashTunnel.xMin - 0.3f, 0.6f, p.z), 0.07f, 8); Solids.Add(new Rect(p.x - 0.95f, p.z - 0.95f, 1.9f, 1.9f)); }
            Sign(V(garden.xMax + 2.08f, 1.6f, r.yMin - 2.45f), 90, "WE REUSE OUR WATER", "#2E7F8F", 2.2f, 0.4f);
        }
    }
}
