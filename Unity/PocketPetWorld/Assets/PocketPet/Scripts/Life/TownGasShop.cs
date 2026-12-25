using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// The shop at a gas station. You walk straight in: a clerk behind the counter on the right, coffee, slushies
    /// and hot dogs down the left wall, shelves in the middle, cold cases across the back. Truck stops have a
    /// bigger one with booths by the window. Put together as you walk up, a piece per frame.
    public partial class Town
    {
        const float GasDoor = 0.9f, GasCeil = 3.2f;
        static readonly string[] Snacks = { "#D9452E", "#E9B32E", "#2F6FB5", "#4F9A4A", "#E5762A", "#8A4FA8", "#C9304E", "#F1E6CE" };

        /// Where the shelves in the middle stand, and how long they are.
        static (float[] x, float z0, float z1) GasAisles(GasStop s) => s.Plan == GasLayout.Truck ? (new[] { -4.3f, -1.9f, 0.5f, 2.9f }, 3.6f, 7.0f) : (new[] { -1.7f, 0.5f }, 2.6f, 5.3f);

        /// What you can't walk through in there, in meters from the middle of the shop's front.
        static void GasRoomSolids(GasStop s, System.Action<float, float, float, float> solid)
        {
            float w = s.Plan.Hall.x - 0.2f, deep = s.Plan.Hall.y - 0.2f;
            solid(w - 2.2f, w - 1.5f, 1.3f, 4.5f); solid(w - 0.35f, w, 1.0f, 4.8f);
            solid(-w, -w + 0.7f, 1.2f, 5.0f);
            var (xs, z0, z1) = GasAisles(s); foreach (var x in xs) solid(x - 0.38f, x + 0.38f, z0 - 0.36f, z1);
            solid(-w, w, deep - 0.78f, deep);
            if (s.Plan == GasLayout.Truck) foreach (var x in GasBooths) solid(x - 0.95f, x + 0.95f, 0.75f, 1.85f);
        }
        static readonly float[] GasBooths = { -5.0f, -2.6f, 2.6f };

        IEnumerator GasRoom(GasStop s, Transform holder)
        {
            var l = s.Look; bool truck = s.Plan == GasLayout.Truck; float w = s.Plan.Hall.x - 0.2f, deep = s.Plan.Hall.y - 0.2f;
            // In here everything is measured from the middle of the shop's front.
            var g = new GameObject("Shop").transform; g.SetParent(holder, false); g.localPosition = V(s.Plan.Shop.x, 0, s.Plan.Shop.y);
            var k = new Kit { Chart = true }; var glass = new Kit();
            var wall = Surf.Get("plaster", l.InWall); var back = Surf.Get("plaster", l.InBack); var skirt = Pt("#EFE8DA", 0.4f); var dark = Pt("#2B3036", 0.5f); var steel = Nickel;
            Slab(k, Surf.Get(l.Floor, l.FloorHex), -w, w, 0, 0.046f, 0.2f, deep);
            foreach (int e in new[] { -1, 1 })
            {
                Slab(k, wall, e < 0 ? -w : w - 0.02f, e < 0 ? -w + 0.02f : w, 0, GasCeil, 0.2f, deep); Slab(k, skirt, e < 0 ? -w + 0.02f : w - 0.04f, e < 0 ? -w + 0.04f : w - 0.02f, 0.046f, 0.18f, 0.2f, deep);
                Slab(k, Pt(l.Band, 0.4f), e < 0 ? -w + 0.02f : w - 0.03f, e < 0 ? -w + 0.03f : w - 0.02f, 2.55f, 2.8f, 0.2f, deep); Slab(k, Pt(l.Second, 0.4f), e < 0 ? -w + 0.02f : w - 0.03f, e < 0 ? -w + 0.03f : w - 0.02f, 2.46f, 2.53f, 0.2f, deep);
            }
            Slab(k, back, -w, w, 0, GasCeil, deep - 0.02f, deep); Slab(k, wall, -w, w, 2.95f, GasCeil, 0.2f, 0.22f);
            foreach (int e in new[] { -1, 1 }) { Slab(k, wall, e < 0 ? -w : w - 0.3f, e < 0 ? -w + 0.3f : w, 0, GasCeil, 0.2f, 0.22f); }
            // Ceiling tiles on a grid, light panels, a sprinkler and vents.
            Slab(k, Surf.Get("plaster", "#F0ECE2"), -w, w, GasCeil, GasCeil + 0.05f, 0.2f, deep, true);
            for (float x = -w + 1.2f; x < w; x += 1.2f) k.Box(Pt("#C9C6BC", 0.3f), V(x, GasCeil - 0.004f, deep / 2), V(0.02f, 0.008f, deep - 0.4f), 0, 0.5f, false, true);
            for (float z = 1.2f; z < deep; z += 1.2f) k.Box(Pt("#C9C6BC", 0.3f), V(0, GasCeil - 0.004f, z), V(2 * w, 0.008f, 0.02f), 0, 0.5f, false, true);
            var tube = Shapes.Glow(Shapes.Hex(l.Charge ? "#F2F8FF" : "#FFF3DC"));
            for (float z = 1.8f; z < deep - 0.6f; z += 2.4f) for (float x = -w + 1.8f; x < w - 0.8f; x += 2.4f) { k.Box(Pt("#DADCDD", 0.4f), V(x, GasCeil - 0.015f, z), V(1.18f, 0.03f, 0.58f), 0, 0.5f, false, true); k.Box(tube, V(x, GasCeil - 0.032f, z), V(1.08f, 0.006f, 0.48f), 0, 0.5f, false, true); }
            k.Box(Surf.Get("corrugated", "#D9DCDD", 4), V(-w + 0.7f, GasCeil - 0.01f, deep - 1.6f), V(0.6f, 0.02f, 0.6f), 0, 0.5f, false, true);
            for (int i = 0; i < (truck ? 4 : 2); i++)
            {
                var a = new GameObject("Shop light").AddComponent<Light>(); a.transform.SetParent(g, false); a.transform.localPosition = truck ? V(i % 2 * 7 - 3.5f, 2.8f, 2.6f + i / 2 * 4.6f) : V(0, 2.8f, 2.2f + i * 3.6f);
                a.type = LightType.Point; a.range = 9; a.intensity = 2.8f; a.shadows = LightShadows.None; a.color = Shapes.Hex(l.Charge ? "#EAF2FF" : "#FFEBCB"); a.enabled = false; s.Inside.Lamps.Add(a);
            }
            for (var b = k.BuildSteps(g, "Walls", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };

            // The counter, with the clerk behind it.
            float cx = w - 1.85f; var till = new Pen(k, cx, 2.9f, 90);      // its front looks at the shoppers, toward -x
            till.Box(Pt(l.Band, 0.45f), 0, 0.5f, 0, 3.2f, 0.92f, 0.6f); till.Box(Pt(l.Second, 0.45f), 0, 0.62f, -0.31f, 3.2f, 0.12f, 0.02f); till.Box(dark, 0, 0.09f, -0.29f, 3.18f, 0.1f, 0.04f); till.Box(Surf.Get("marble", "#D8D3C8"), 0, 0.985f, 0, 3.26f, 0.05f, 0.72f, true);
            var clerkPen = till;
            clerkPen.Box(dark, 0.1f, 1.03f, 0.12f, 0.4f, 0.08f, 0.36f); clerkPen.Box(dark, 0.1f, 1.22f, 0.1f, 0.36f, 0.27f, 0.03f, true); clerkPen.Box(Shapes.Glow(Shapes.Hex("#CFE8FF")), 0.1f, 1.22f, 0.118f, 0.32f, 0.23f, 0.004f); clerkPen.Box(dark, -0.35f, 1.06f, -0.18f, 0.1f, 0.05f, 0.16f); clerkPen.Box(Pt("#58D68D"), -0.35f, 1.088f, -0.16f, 0.07f, 0.004f, 0.06f);
            // Scratch tickets under a clear lid, gum and lighters, a jar for tips, warm pretzels turning in their case.
            for (int i = 0; i < 10; i++) { float x = 0.62f + i % 5 * 0.16f, y = 1.1f + i / 5 * 0.2f; till.Box(Pt(Snacks[i % 8], 0.5f), x, y, -0.14f, 0.13f, 0.17f, 0.01f); till.Box(Pt("#F2D36B", 0.7f), x, y - 0.03f, -0.147f, 0.09f, 0.06f, 0.003f); }
            glass.Box(Pane, till.P(0.94f, 1.2f, -0.17f), V(0.86f, 0.42f, 0.008f), till.Turn, Vector2.one * 0.5f); till.Box(steel, 0.94f, 1.42f, -0.14f, 0.88f, 0.02f, 0.08f, true); Letters(g, till.P(0.94f, 1.5f, -0.16f), "SCRATCH & WIN", Shapes.Hex(l.Band), 0.9f, 0.13f, 90);
            yield return null;
            for (int r = 0; r < 3; r++) for (int i = 0; i < 9; i++) till.Box(Pt(Snacks[(i + r * 3) % 8], 0.5f), -1.45f + i * 0.09f, 1.05f + r * 0.07f, -0.24f + r * 0.07f, 0.075f, 0.09f, 0.03f);
            for (int r = 0; r < 4; r++) { till.Box(Pt("#D5D8D6", 0.5f), -0.95f, 0.2f + r * 0.19f, -0.36f, 1.0f, 0.015f, 0.12f, true); for (int i = 0; i < 9; i++) till.Box(Pt(Snacks[(i * 3 + r) % 8], 0.5f), -1.38f + i * 0.107f, 0.265f + r * 0.19f, -0.36f, 0.09f, 0.11f, 0.05f); }
            till.Cyl(Pt("#DDE7E8", 0.9f), -0.62f, 1.01f, -0.16f, 0.06f, 0.15f, 12); till.Cyl(Pt("#7FA567", 0.3f), -0.62f, 1.012f, -0.16f, 0.05f, 0.05f, 10);
            yield return null;
            // Behind the clerk: shelves to the ceiling band, a clock, a screen with today's gas.
            for (int i = 0; i < 2; i++) { Shelf(new Pen(k, w - 0.2f, 1.95f + i * 1.9f, 90), 1.86f, 2.2f, Snacks, s.Seed + i + 3, i == 0 ? 2 : 0, "#D5D8D6"); yield return null; }
            k.Tube(Pt("#F7F5EE", 0.4f), V(w - 0.02f, 3.0f, 2.9f), V(w - 0.05f, 3.0f, 2.9f), 0.17f, 24); k.Ring(dark, V(w - 0.04f, 3.0f, 2.9f), 0.001f, 0.001f, 3); k.Box(dark, V(w - 0.055f, 3.04f, 2.9f), V(0.008f, 0.1f, 0.015f)); k.Box(dark, V(w - 0.055f, 3.0f, 2.94f), V(0.008f, 0.015f, 0.09f));
            Letters(g, V(w - 0.045f, 2.68f, 2.9f), truck ? "Checkout  ·  Showers  ·  Scales" : "Checkout", Shapes.Hex(l.Letter), 3, 0.2f, 90);
            string[] folk = { "Casual2_Male", "Casual_Bald", "Casual2_Female", "Casual_Male", "Casual3_Female" };
            MainPerson(g, folk[s.Seed % 5], (s.Seed * 3 + 1) % 6, s.Seed % 6, (s.Seed * 5 + 2) % 10, 1, V(w - 0.95f, 0.046f, 2.85f), 270, false, Gesture.Kind.Type, V(w - 1.7f, 1.08f, 2.8f)); yield return null;
            for (var b = k.BuildSteps(g, "Counter", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };

            // Down the left wall: coffee, slushies, hot dogs on rollers.
            var bar = new Pen(k, -w + 0.33f, 3.1f, -90);     // looks into the shop, +x; its own x runs along the wall
            var wood = Wood(l.Roof == GasRoof.Gable ? "#8A6240" : "#B08D66");
            bar.Box(wood, 0, 0.47f, 0, 3.8f, 0.86f, 0.6f); for (int i = 0; i < 5; i++) { bar.Box(Pt(l.Second, 0.45f), -1.5f + i * 0.75f, 0.5f, -0.305f, 0.69f, 0.7f, 0.02f); bar.Box(steel, -1.24f + i * 0.75f, 0.74f, -0.325f, 0.03f, 0.14f, 0.02f); }
            bar.Box(Surf.Get("marble", "#4B4E54"), 0, 0.925f, 0, 3.86f, 0.05f, 0.68f, true); bar.Box(Surf.Get("tile", l.Second, 0.5f), 0, 1.45f, 0.31f, 3.8f, 1.0f, 0.02f);
            for (int i = 0; i < 3; i++)
            {
                // Coffee urns with a glass front and a little tap.
                float x = -1.6f + i * 0.36f; bar.Box(steel, x, 1.22f, 0.08f, 0.3f, 0.52f, 0.36f, true); bar.Box(dark, x, 1.51f, 0.08f, 0.32f, 0.06f, 0.38f, true); bar.Box(Pt("#3A2114", 0.8f), x, 1.26f, -0.105f, 0.05f, 0.34f, 0.01f); bar.Box(Pt(new[] { "#7A4A2A", "#3A2114", "#C98A4B" }[i], 0.4f), x, 1.44f, -0.105f, 0.22f, 0.07f, 0.008f); bar.Tube(dark, V(x, 1.06f, -0.1f), V(x, 1.06f, -0.17f), 0.02f, 8); bar.Box(dark, x, 0.965f, -0.17f, 0.2f, 0.02f, 0.14f);
            }
            for (int i = 0; i < 4; i++) { for (int c = 0; c < 9; c++) bar.Cyl(Pt(i % 2 == 0 ? "#F4F1E8" : l.Band, 0.3f), -0.52f + i * 0.1f, 0.95f + c * 0.03f, 0.18f, 0.034f, 0.045f, 10, 0.042f); } for (int i = 0; i < 6; i++) bar.Box(Pt(Snacks[i], 0.3f), -0.52f + i * 0.06f, 0.98f, -0.16f, 0.045f, 0.06f, 0.1f);
            yield return null;
            string[] ice = { "#D8242E", "#2A7FE0", "#57B847" };
            for (int i = 0; i < 3; i++)
            {
                // Slushies turning in clear barrels.
                float x = 0.12f + i * 0.31f; bar.Box(dark, x, 1.05f, 0.06f, 0.29f, 0.2f, 0.48f); bar.Tube(Pt(ice[i], 0.85f), V(x, 1.32f, -0.12f), V(x, 1.32f, 0.26f), 0.125f, 18); bar.Tube(steel, V(x, 1.32f, -0.13f), V(x, 1.32f, -0.12f), 0.03f, 10); glass.Tube(Pane, bar.P(x, 1.32f, -0.14f), bar.P(x, 1.32f, 0.27f), 0.14f, 18, true); bar.Box(dark, x, 1.49f, 0.06f, 0.29f, 0.05f, 0.44f, true); bar.Tube(dark, V(x, 1.17f, -0.2f), V(x, 1.17f, -0.13f), 0.025f, 8); bar.Box(Pt(ice[i], 0.4f), x, 1.24f, -0.19f, 0.03f, 0.09f, 0.03f);
            }
            yield return null;
            for (int i = 0; i < 9; i++) bar.Tube(steel, V(1.12f, 1.02f + i * 0.012f, -0.2f + i * 0.045f), V(1.8f, 1.02f + i * 0.012f, -0.2f + i * 0.045f), 0.018f, 8);
            for (int i = 0; i < 8; i++) { float x = 1.29f + i % 2 * 0.34f, z = -0.178f + i / 2 * 0.09f, y = 1.062f + i / 2 * 0.024f; bar.Tube(Pt(i % 3 == 2 ? "#8E3B24" : "#B5512F", 0.65f), V(x - 0.11f, y, z), V(x + 0.11f, y, z), 0.022f, 10); foreach (int e in new[] { -1, 1 }) bar.Ball(Pt("#B5512F", 0.65f), x + e * 0.11f, y, z, 0.022f, 8); }
            bar.Box(steel, 1.46f, 0.98f, 0, 0.74f, 0.06f, 0.52f); glass.Box(Pane, bar.P(1.46f, 1.28f, -0.2f), V(0.72f, 0.26f, 0.008f), bar.Turn * Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f); bar.Box(steel, 1.46f, 1.42f, 0.05f, 0.74f, 0.03f, 0.42f, true); bar.Box(Shapes.Glow(Shapes.Hex("#FFD9A0")), 1.46f, 1.4f, 0.02f, 0.6f, 0.006f, 0.06f, true);
            foreach (var (x, say) in new[] { (-1.2f, "Hot coffee"), (0.43f, "Slushies"), (1.46f, "Hot dogs") }) { bar.Box(Pt("#22282A", 0.2f), x, 2.14f, 0.3f, 1.1f, 0.4f, 0.03f, true); Letters(g, bar.P(x, 2.14f, 0.28f), say, Shapes.Hex("#F6EFDC"), 1.02f, 0.26f, -90); }
            Letters(g, V(-w + 0.045f, 2.68f, 3.1f), truck ? "Drivers' corner" : "Fresh & fast", Shapes.Hex(l.Letter), 3, 0.2f, -90);
            yield return null;
            for (var b = k.BuildSteps(g, "Coffee bar", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };

            // Shelves down the middle, stocked on both sides.
            var (xs, z0, z1) = GasAisles(s); int units = truck ? 2 : 2; float len = (z1 - z0) / units;
            foreach (var x in xs)
            {
                foreach (int e in new[] { -1, 1 })
                    for (int i = 0; i < units; i++) { Shelf(new Pen(k, x + e * 0.19f, z0 + (i + 0.5f) * len, -e * 90), len - 0.02f, 1.4f, Snacks, Mathf.RoundToInt(x * 10) + e * 3 + i * 5 + 60 + s.Seed, (i + (e + 1) / 2) % 2 * 2, "#D5D8D6"); yield return null; }
                for (var b = k.BuildSteps(g, "Shelves", true, true); b.MoveNext();) yield return null;
                k = new Kit { Chart = true };
            }

            // The ends facing the door carry what's on special.
            string[] deal = { "2 for $5", "New!", "Road trip!", "3 for $4" };
            for (int i = 0; i < xs.Length; i++)
            {
                Shelf(new Pen(k, xs[i], z0 - 0.18f), 0.74f, 1.4f, Snacks, 90 + i * 4 + s.Seed, i % 2 * 2, "#D5D8D6"); k.Box(Pt(i % 2 == 0 ? "#F2C14E" : l.Band, 0.4f), V(xs[i], 1.62f, z0 - 0.2f), V(0.72f, 0.32f, 0.02f), 0, 0.5f, true, true);
                Letters(g, V(xs[i], 1.62f, z0 - 0.215f), deal[(i + s.Seed) % 4], i % 2 == 0 ? Shapes.Hex("#23262A") : Shapes.Hex(l.Letter), 0.66f, 0.2f); yield return null;
            }
            // A road map and posters on the walls.
            foreach (var (x, z, high, wide, hex, turn) in new[] { (-w + 0.03f, 5.75f, 1.0f, 0.75f, "#E8E1CB", -90f), (w - 0.03f, 5.6f, 1.05f, 0.75f, "#D8553C", 90f), (w - 0.03f, 6.45f, 0.85f, 0.65f, "#2F6F8F", 90f) })
            {
                int e = turn > 0 ? -1 : 1; k.Box(dark, V(x, 1.65f, z), V(0.02f, high + 0.08f, wide + 0.08f)); k.Box(Pt(hex, 0.2f), V(x + e * 0.012f, 1.65f, z), V(0.012f, high, wide));
                if (hex == "#E8E1CB")
                {
                    float px = x + e * 0.021f; void Way(float z0a, float y0a, float z1a, float y1a, string c) => k.Tube(Pt(c, 0.2f), V(px, 1.65f + y0a, z + z0a), V(px, 1.65f + y1a, z + z1a), 0.008f, 5, false);
                    Way(-0.35f, -0.2f, 0.35f, 0.1f, "#C8322E"); Way(-0.1f, -0.45f, 0.12f, 0.45f, "#2D5BA8"); Way(-0.3f, 0.35f, 0.35f, 0.28f, "#E0A02A"); Way(0.2f, -0.45f, 0.35f, -0.1f, "#7A8F5E"); k.Tube(Pt("#C8322E", 0.4f), V(px - 0.005f, 1.63f, z), V(px + 0.005f, 1.63f, z), 0.035f, 14);
                }
                else Letters(g, V(x + e * 0.02f, 1.65f, z), hex == "#D8553C" ? "ANY SIZE\nCOFFEE\n$3" : "WIN BIG\nSCRATCH\n$5", Color.white, wide * 0.9f, high * 0.7f, turn);
            }
            yield return null;

            for (var b = k.BuildSteps(g, "Specials", true, true); b.MoveNext();) yield return null;
            k = new Kit { Chart = true };
            // Cold cases across the back: lit, full, with a door each.
            int cases = Mathf.FloorToInt((2 * w - 1.4f) / 1.0f); float cw = (2 * w - 1.4f) / cases;
            for (int i = 0; i < cases; i++) { ColdCase(new Pen(k, -w + 1.4f + (i + 0.5f) * cw, deep - 0.4f), glass, cw, i + s.Seed); yield return null; if (i % 4 == 3) { for (var b = k.BuildSteps(g, "Cold cases", true, true); b.MoveNext();) yield return null; k = new Kit { Chart = true }; } }
            k.Box(Pt("#1F5FA8", 0.4f), V(0.7f, 2.62f, deep - 0.4f), V(2 * w - 1.4f, 0.4f, 0.74f), 0, 0.5f, true, true); Letters(g, V(0.7f, 2.62f, deep - 0.78f), truck ? "ICE COLD   ·   ICE COLD   ·   ICE COLD" : "ICE COLD DRINKS", Color.white, 2 * w - 2, 0.3f);
            // The restroom door beside them.
            Slab(k, wall, -w, -w + 1.4f, 0, GasCeil, deep - 0.8f, deep - 0.75f); var rest = new Pen(k, -w + 0.7f, deep - 0.82f); rest.Box(Pt("#7E8A92", 0.4f), 0, 1.06f, 0, 0.92f, 2.08f, 0.04f); rest.Box(Pt("#EFE8DA", 0.4f), 0, 2.14f, 0, 1.1f, 0.09f, 0.06f, true); foreach (int e in new[] { -1, 1 }) rest.Box(Pt("#EFE8DA", 0.4f), e * 0.51f, 1.05f, 0, 0.09f, 2.1f, 0.06f); rest.Box(steel, 0.36f, 1.05f, -0.05f, 0.03f, 0.14f, 0.05f); rest.Box(steel, 0, 0.18f, -0.022f, 0.8f, 0.24f, 0.005f);
            rest.Box(Pt("#2F6F8F", 0.4f), 0, 1.6f, -0.025f, 0.34f, 0.3f, 0.01f); foreach (int e in new[] { -1, 1 }) { rest.Ball(Pt("#FFFFFF"), e * 0.08f, 1.68f, -0.03f, 0.022f, 8); rest.Box(Pt("#FFFFFF"), e * 0.08f, 1.6f, -0.031f, e < 0 ? 0.05f : 0.08f, 0.12f, 0.004f); }
            yield return null;

            // By the front: a cash machine, magazines, a mat, posters.
            var atm = new Pen(k, w - 0.55f, 0.55f, 180); atm.Box(Pt("#2D4F86", 0.5f), 0, 0.75f, 0, 0.5f, 1.45f, 0.45f); atm.Box(dark, 0, 1.2f, -0.23f, 0.36f, 0.3f, 0.02f); atm.Box(Shapes.Glow(Shapes.Hex("#9FE0FF")), 0, 1.22f, -0.243f, 0.28f, 0.2f, 0.004f); atm.Box(steel, 0, 0.95f, -0.25f, 0.34f, 0.04f, 0.1f, true); atm.Box(Pt("#F2C14E", 0.4f), 0, 1.55f, 0, 0.54f, 0.16f, 0.47f, true); Letters(g, atm.P(0, 1.55f, -0.24f), "CASH", Shapes.Hex("#23262A"), 0.44f, 0.12f, 180);
            for (int r = 0; r < 3; r++) for (int i = 0; i < 6; i++) k.Box(Pt(Snacks[(i * 3 + r) % 8], 0.5f), V(-w + 0.55f + i * 0.24f, 0.3f + r * 0.2f, 0.62f - r * 0.1f), V(0.2f, 0.27f, 0.02f), Quaternion.Euler(-16, 0, 0), Vector2.one * 0.5f); if (!truck) k.Box(dark, V(-w + 1.15f, 0.42f, 0.38f), V(1.5f, 0.78f, 0.06f));
            k.Box(Surf.Get("weave", "#3A443C"), V(0, 0.053f, 1.1f), V(1.7f, 0.012f, 1.3f)); k.Box(Pt("#E3B52E", 0.45f), V(1.25f, 0.36f, 2.1f), V(0.3f, 0.6f, 0.02f), Quaternion.Euler(12, 20, 0), Vector2.one * 0.5f); k.Box(Pt("#E3B52E", 0.45f), V(1.29f, 0.36f, 2.22f), V(0.3f, 0.6f, 0.02f), Quaternion.Euler(-12, 20, 0), Vector2.one * 0.5f);
            if (truck) foreach (var x in GasBooths) { Booth(new Pen(k, x, 1.3f), l.InBack); Cup(new Pen(k, x, 1.3f, 0, 0), 0.15f, 0.76f, 0.1f); }
            yield return null;
            if (truck) MainPerson(g, "Casual_Bald", 2, 1, 6, 2, V(-4.3f, 0.046f, 1.3f), 270, true, Gesture.Kind.None, null, 0.48f);
            yield return null;
            if (s.Seed % 2 == 0) MainPerson(g, "Casual2_Female", 1, 3, 5, 2, V(-0.6f, 0.046f, deep - 1.6f), 0, false, Gesture.Kind.Text, null);
            yield return null;
            foreach (var b in new[] { k.BuildSteps(g, "Room", true, true), glass.BuildSteps(g, "Cases", false, true) }) while (b.MoveNext()) yield return null;

            // What you can do in here. Everything small happens at once.
            float yaw = s.G.eulerAngles.y; string id = "gas" + s.Seed + "-";
            var coffee = MainThing(g, id + "coffee", "Coffee and snacks", V(-w + 0.4f, 1.1f, 3.1f), V(0.75f, 1.4f, 3.8f), V(-w + 1.2f, 0, 3.1f), yaw + 270);
            coffee.Add(new Act { Name = "Hot coffee · $3", Minutes = 5, Cost = 3, Main = Need.Energy, Gain = 260, Also = new[] { (Need.Bladder, -60f) }, Prop = "mug", Line = "That's the stuff." });
            coffee.Add(new Act { Name = "Hot dog · $4", Minutes = 5, Cost = 4, Main = Need.Hunger, Gain = 340, Prop = "plate", Line = "Roller dogs. No regrets." });
            coffee.Add(new Act { Name = "Slushie · $3", Minutes = 5, Cost = 3, Main = Need.Fun, Gain = 240, Also = new[] { (Need.Energy, 60f), (Need.Bladder, -60f) }, Prop = "mug", Line = "Brain freeze!" });
            var cold = MainThing(g, id + "cold", "Cold drinks", V(0.7f, 1.1f, deep - 0.45f), V(2 * w - 1.6f, 2, 0.7f), V(0.7f, 0, deep - 1.3f), yaw);
            cold.Add(new Act { Name = "Energy drink · $4", Minutes = 5, Cost = 4, Main = Need.Energy, Gain = 380, Also = new[] { (Need.Bladder, -80f) }, Prop = "mug", Line = "Wide awake now." });
            cold.Add(new Act { Name = "Cold soda · $2", Minutes = 5, Cost = 2, Main = Need.Energy, Gain = 150, Also = new[] { (Need.Fun, 90f) }, Prop = "mug", Line = "Ice cold." });
            var shelf = MainThing(g, id + "snacks", "Snacks", V(xs[xs.Length - 1], 0.8f, (z0 + z1) / 2), V(0.8f, 1.5f, z1 - z0), V(xs[xs.Length - 1] + 0.85f, 0, (z0 + z1) / 2), yaw + 270);
            shelf.Add(new Act { Name = "Bag of chips · $3", Minutes = 5, Cost = 3, Main = Need.Hunger, Gain = 200, Also = new[] { (Need.Fun, 60f) }, Prop = "plate", Line = "Crunch." });
            var pay = MainThing(g, id + "till", "The counter", V(cx, 0.8f, 2.9f), V(0.7f, 1.5f, 3.2f), V(cx - 0.8f, 0, 2.7f), yaw + 90);
            pay.Add(new Act { Name = "Scratch ticket · $5", Minutes = 5, Cost = 5, Main = Need.Fun, Gain = 120, Anim = "pickup", Loop = false, Line = "Come on, lucky seven...", OnDone = life => life.Scratch() });
            pay.Add(new Act { Name = "Chat with the clerk", Minutes = 5, Main = Need.Social, Gain = 200, Line = "Busy night?" });
        }

        static void ColdCase(Pen p, Kit glass, float w, int i)
        {
            var dark = Pt("#2B3036", 0.5f); p.Box(dark, 0, 0.14f, 0, w, 0.2f, 0.72f); p.Box(dark, 0, 2.3f, 0, w, 0.24f, 0.72f, true); foreach (int e in new[] { -1, 1 }) p.Box(dark, e * (w / 2 - 0.02f), 1.2f, 0, 0.04f, 2.0f, 0.72f);
            p.Box(Shapes.Glow(Shapes.Hex("#DCE9F2")), 0, 1.2f, 0.33f, w - 0.06f, 2.0f, 0.02f);
            for (int r = 0; r < 5; r++)
            {
                float y = 0.26f + r * 0.385f; p.Box(Pt("#D6DBDF", 0.5f), 0, y, 0.05f, w - 0.08f, 0.02f, 0.5f, true); p.Box(Pt("#F4F1E8", 0.3f), 0, y, -0.205f, w - 0.1f, 0.035f, 0.006f);
                var c1 = Pt(Snacks[(i * 2 + r) % 8], 0.6f); var c2 = Pt("#F1F2EE", 0.5f);
                for (int n = 0; n < 8; n++)
                {
                    float x = (n - 3.5f) * (w - 0.16f) / 8;
                    switch ((i + r) % 4)
                    {
                        case 0: p.Cyl(c1, x, y + 0.01f, -0.12f, 0.034f, 0.13f, 10); p.Cyl(Nickel, x, y + 0.14f, -0.12f, 0.03f, 0.008f, 10); p.Cyl(c1, x, y + 0.155f, -0.12f, 0.034f, 0.13f, 10); break;
                        case 1: p.Cyl(Pt("#CFE6F2", 0.85f), x, y + 0.01f, -0.12f, 0.038f, 0.2f, 10); p.Cyl(c1, x, y + 0.08f, -0.12f, 0.0395f, 0.07f, 10); p.Cyl(c2, x, y + 0.21f, -0.12f, 0.018f, 0.05f, 8); break;
                        case 2: p.Cyl(c1, x, y + 0.01f, -0.12f, 0.026f, 0.24f, 10); p.Cyl(c2, x, y + 0.09f, -0.12f, 0.0272f, 0.05f, 10); break;
                        default: p.Cyl(c1, x, y + 0.01f, -0.12f, 0.04f, 0.2f, 10); p.Cyl(c2, x, y + 0.21f, -0.12f, 0.016f, 0.07f, 8); break;
                    }
                }
            }
            glass.Box(Pane, p.P(0, 1.2f, -0.35f), V(w - 0.06f, 1.96f, 0.01f), 0, 0.5f); foreach (int e in new[] { -1, 1 }) p.Box(dark, e * (w / 2 - 0.045f), 1.2f, -0.355f, 0.03f, 1.96f, 0.02f); p.Box(Nickel, w / 2 - 0.1f, 1.2f, -0.385f, 0.025f, 0.7f, 0.03f);
        }
    }
}
