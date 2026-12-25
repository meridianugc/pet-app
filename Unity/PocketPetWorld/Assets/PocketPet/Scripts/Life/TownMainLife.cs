using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The street in front of the shops: gutters, drains, manholes, tar lines, trees, bins, bikes,
    /// tables, wires and lights overhead, and people who are on their way somewhere.
    public partial class Town
    {
        void MainStreetThings()
        {
            var g = new GameObject("Main Street things").transform;
            g.SetParent(root, false);
            // One batch per stretch, so what's behind you isn't drawn.
            foreach (var (x0, x1) in new[] { (-41f, -4f), (-4f, 35f), (45f, 75f), (75f, 107f) })
            {
                var flat = new Kit { Chart = true }; var k = new Kit { Chart = true };
                StreetGround(flat, x0, x1);
                StreetSide(k, g, x0, x1);
                flat.Build(g, "Main Street ground", false, true);
                k.Build(g, "Main Street furniture", true, true);
            }
            Overhead(g);
            AlleyThings(g);
            // Parked cars: one in the lot, one at the used end; stalls stay free for you.
            foreach (var (names, at, yaw) in new[] { (new[] { "sedan", "taxi" }, V(12.2f, 0.02f, -50.2f), 180f) })
            {
                var c = Catalog.Spawn(g, names, at, yaw, V(1.9f, 1.5f, 4.5f), true, "Parked car");
                Solids.Add(new Rect(at.x - 0.9f, at.z - 2.1f, 1.8f, 4.2f));
            }
        }

        const float MainCurbN = -57.5f, MainCurbS = -66.5f;

        void StreetGround(Kit k, float x0, float x1)
        {
            var gutter = Sf("concrete", "#8F8B83", 1); var pave = Look.Concrete(0.4f);
            var tar = Pt("#0E0E10", 0.45f); var iron = Surf.Get("brushed", "#3B3A38") ?? Pt("#3B3A38", 0.5f); var hole = Pt("#050506", 0.05f);
            var patch = Surf.Get("asphalt", "#26262A", 1.2f) ?? tar;
            foreach (int side in new[] { -1, 1 })
            {
                float curb = side > 0 ? MainCurbN : MainCurbS;
                // The gutter, and paving right up to the shop fronts.
                k.Ground(gutter, Rect.MinMaxRect(x0, Mathf.Min(curb, curb - side * 0.42f), x1, Mathf.Max(curb, curb - side * 0.42f)), 0.0165f);
                float a = curb + side * Sidewalk, b = side > 0 ? MainN + 0.05f : MainS - 0.05f;
                k.Ground(pave, Rect.MinMaxRect(x0, Mathf.Min(a, b), x1, Mathf.Max(a, b)), 0.029f);
                // Storm drains: a grate in the gutter and the slot in the curb behind it.
                for (float x = Mathf.Ceil((x0 + 4) / 19) * 19 - 4; x < x1; x += 19)
                {
                    float z = curb - side * 0.24f;
                    k.Ground(hole, new Rect(x - 0.42f, z - 0.2f, 0.84f, 0.4f), 0.0185f);
                    for (int i = 0; i < 9; i++) k.Box(iron, V(x - 0.4f + i * 0.1f, 0.022f, z), V(0.035f, 0.012f, 0.4f));
                    foreach (int e in new[] { -1, 1 }) k.Box(iron, V(x, 0.022f, z + e * 0.2f), V(0.9f, 0.014f, 0.04f));
                    k.Box(hole, V(x, 0.055f, curb - side * 0.075f), V(0.8f, 0.055f, 0.012f));
                }
            }
            // Manholes with their cast pattern.
            for (float x = Mathf.Ceil((x0 + 11) / 23) * 23 - 11; x < x1; x += 23)
            {
                float z = -62 + (Mathf.Abs(x) % 2 < 1 ? 1.9f : -2.1f);
                k.Disc(hole, V(x, 0.0166f, z), 0.4f, 24); k.Disc(iron, V(x, 0.0182f, z), 0.37f, 24);
                for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) if (i * i + j * j < 7) k.Box(iron, V(x + i * 0.125f, 0.021f, z + j * 0.125f), V(0.07f, 0.007f, 0.07f), 45);
            }
            // Worn road: tar run into the cracks, square patches where someone dug.
            var rng = new System.Random(Mathf.RoundToInt(x0) + 400);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 9; i++)
            {
                var p = new Vector2(R(x0 + 2, x1 - 2), R(-65.6f, -58.4f));
                var d = rng.Next(3) == 0 ? new Vector2(0.15f, 1) : new Vector2(1, R(-0.25f, 0.25f)); d.Normalize();
                int n = rng.Next(5, 12);
                for (int s = 0; s < n; s++)
                {
                    var q = p + d * R(0.3f, 0.75f); q += new Vector2(-d.y, d.x) * R(-0.14f, 0.14f);
                    if (q.y > -57.95f || q.y < -66.05f || q.x > x1 || q.x < x0) break;
                    var o = new Vector2(-(q - p).y, (q - p).x).normalized * R(0.018f, 0.035f);
                    k.Quad(tar, V(p.x - o.x, 0.0172f, p.y - o.y), V(q.x - o.x, 0.0172f, q.y - o.y), V(q.x + o.x, 0.0172f, q.y + o.y), V(p.x + o.x, 0.0172f, p.y + o.y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    k.Quad(tar, V(p.x + o.x, 0.0172f, p.y + o.y), V(q.x + o.x, 0.0172f, q.y + o.y), V(q.x - o.x, 0.0172f, q.y - o.y), V(p.x - o.x, 0.0172f, p.y - o.y), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                    p = q;
                }
            }
            for (int i = 0; i < 3; i++) k.Ground(patch, new Rect(R(x0 + 2, x1 - 4), R(-65.4f, -60f), R(1.0f, 2.6f), R(0.8f, 1.5f)), 0.0162f);
        }

        /// Is a shop door (or its mat) within reach of x on this side?
        static bool AtMainDoor(float x, bool north, float pad = 1.5f)
        {
            foreach (var s in MainShops) if (s.North == north && Mathf.Abs(s.X - x) < pad) return true;
            return false;
        }

        void StreetSide(Kit k, Transform g, float x0, float x1)
        {
            var iron = Pt("#2A2C30", 0.5f); var steel = Nickel; var wood = Sf("timber", "#7E5938");
            foreach (var s in MainShops)
            {
                if (s.X < x0 || s.X >= x1) continue;
                int side = s.North ? 1 : -1; float curb = (s.North ? MainCurbN : MainCurbS) + side * 0.42f, wall = s.Front - side * 0.32f;
                float party = s.X1;   // where this shop meets the next one
                // A street tree at every other party wall, in an iron grate.
                int i = System.Array.IndexOf(MainShops, s);
                bool clear = !Nodes.Exists(n => Mathf.Abs(n.P.x - party) < 9 && Mathf.Abs(n.P.z + 62) < 2);
                if (clear && i % 2 == (s.North ? 0 : 1) && !AtMainDoor(party, s.North))
                {
                    for (int b = 0; b < 8; b++) k.Box(iron, V(party - 0.42f + b * 0.12f, 0.036f, curb + side * 0.1f), V(0.05f, 0.014f, 0.86f));
                    foreach (int e in new[] { -1, 1 }) { k.Box(iron, V(party, 0.036f, curb + side * 0.1f + e * 0.42f), V(0.96f, 0.016f, 0.05f)); k.Box(iron, V(party + e * 0.46f, 0.036f, curb + side * 0.1f), V(0.05f, 0.016f, 0.86f)); }
                    Tree(V(party, 0, curb + side * 0.1f), 2.7f, 5.6f + (i % 3) * 0.5f);
                }
                else if (clear)
                {
                    // Trash can and, next to it, whatever the corner has: hydrant, mailbox, papers, bikes.
                    TrashCan(k, V(party, 0, curb));
                    Solids.Add(new Rect(party - 0.25f, curb - 0.25f, 0.5f, 0.5f));
                    switch (i % 4)
                    {
                        case 0: Hydrant(k, V(party + 1.1f, 0.03f, curb), side); break;
                        case 1:
                            var blue = Pt("#1F4FA0", 0.5f); var m = V(party + 1.0f, 0.03f, curb);
                            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Box(blue, m + V(e * 0.2f, 0.08f, f * 0.18f), V(0.05f, 0.16f, 0.05f));
                            k.Box(blue, m + V(0, 0.6f, 0), V(0.5f, 0.9f, 0.46f)); k.Tube(blue, m + V(-0.25f, 1.05f, 0), m + V(0.25f, 1.05f, 0), 0.23f, 18);
                            k.Box(Pt("#EDEFF2", 0.4f), m + V(0, 0.75f, side * 0.232f), V(0.34f, 0.12f, 0.006f)); k.Box(iron, m + V(0, 1.12f, side * 0.21f), V(0.36f, 0.04f, 0.04f));
                            break;
                        case 2:
                            for (int b = 0; b < 3; b++) { var c = Pt(new[] { "#C8322E", "#E0B330", "#2D5DA8" }[b], 0.45f); var at = V(party + 0.85f + b * 0.46f, 0.03f, curb); k.Box(c, at + V(0, 0.65f, 0), V(0.4f, 0.75f, 0.38f)); k.Box(iron, at + V(0, 0.14f, 0), V(0.1f, 0.28f, 0.1f)); k.Box(Pt("#EDE7D8", 0.15f), at + V(0, 0.78f, side * 0.195f), V(0.3f, 0.34f, 0.006f)); k.Box(Pt("#3A3632", 0.15f), at + V(0, 0.88f, side * 0.2f), V(0.26f, 0.05f, 0.004f)); }
                            break;
                        default:
                            for (int b = 0; b < 2; b++) { var at = V(party + 0.9f + b * 0.75f, 0.03f, curb); k.Tube(steel, at + V(-0.25f, 0, 0), at + V(-0.25f, 0.8f, 0), 0.025f, 8); k.Tube(steel, at + V(0.25f, 0, 0), at + V(0.25f, 0.8f, 0), 0.025f, 8); k.Tube(steel, at + V(-0.25f, 0.8f, 0), at + V(0.25f, 0.8f, 0), 0.025f, 8); }
                            Bike(k, V(party + 0.95f, 0.03f, curb + side * 0.13f), 90, "#2F6F6A"); Bike(k, V(party + 1.75f, 0.03f, curb - side * 0.02f), 94, "#C2452D");
                            break;
                    }
                }
                // Against the shop: a bench, or a pair of planters, clear of the door.
                float bx = s.X + (i % 2 == 0 ? 3.1f : -3.1f);
                if (s.Kind == "cafe")
                {
                    foreach (var tx in new[] { s.X - 3.2f, s.X + 3.4f })
                    {
                        RoundTable(new Pen(k, tx, wall - side * 0.05f, 0, -0.01f), "#8A5E3A", 0.27f);
                        Chair(new Pen(k, tx - 0.52f, wall - side * 0.05f, 90, -0.01f), "#8A5E3A", iron); Chair(new Pen(k, tx + 0.52f, wall - side * 0.05f, 270, -0.01f), "#8A5E3A", iron);
                        Cup(new Pen(k, tx, wall - side * 0.05f), 0.05f, 0.745f, 0.02f);
                    }
                    SandwichBoard(k, g, V(s.X + 1.75f, 0.03f, curb + side * 0.28f), "Pumpkin latte\n$6");
                }
                else if (s.Kind == "grocery")
                {
                    for (int b = 0; b < 4; b++) { var p = new Pen(k, s.X - 4.4f + b * 0.62f, wall - side * 0.02f, 0, 0.03f); Crate(p, 0.56f, 0.4f, 0.4f); for (int f = 0; f < 12; f++) k.Dome(Pt(new[] { "#D9782E", "#C8322E", "#8FB04A", "#E9C93A" }[b], 0.4f), p.P(-0.19f + (f % 4) * 0.125f, 0.36f + (f % 3) * 0.01f, -0.13f + (f / 4) * 0.13f), b == 0 ? 0.085f : 0.06f, b == 0 ? 0.09f : 0.075f, 9, 3); }
                    SandwichBoard(k, g, V(s.X + 1.7f, 0.03f, curb + side * 0.28f), "Local apples\n2 for $1");
                }
                else if (s.Kind == "flowers") { for (int b = 0; b < 6; b++) Bucket(new Pen(k, s.X - 4.2f + b * 0.42f, wall, 0, 0.03f), b); }
                else if (i % 3 != 2)
                {
                    foreach (int e in new[] { -1, 1 })
                    {
                        k.Box(iron, V(bx + e * 0.68f, 0.24f, wall), V(0.05f, 0.42f, 0.4f)); k.Box(iron, V(bx + e * 0.68f, 0.64f, wall + side * 0.17f), V(0.05f, 0.42f, 0.05f));
                    }
                    for (int b = 0; b < 4; b++) k.Box(wood, V(bx, 0.46f, wall - side * (0.17f - b * 0.105f)), V(1.55f, 0.035f, 0.085f), 0, 0.5f, true, true);
                    for (int b = 0; b < 3; b++) k.Box(wood, V(bx, 0.6f + b * 0.11f, wall + side * 0.2f), V(1.55f, 0.085f, 0.03f), 0, 0.5f, true, true);
                }
                else
                    foreach (int e in new[] { -1, 1 })
                    {
                        var at = V(s.X + e * 1.65f, 0.03f, wall);
                        k.Cyl(Sf("concrete", "#A39A8B", 2), at, 0.2f, 0.46f, 16, true, 0.5f, 0.27f); k.Disc(Pt("#3A2C20", 0.05f), at + Vector3.up * 0.465f, 0.25f, 16);
                        for (int b = 0; b < 3; b++) k.Dome(Pt(b == 1 ? "#4F7F3F" : "#3E6A34", 0.15f), at + V(0, 0.46f + b * 0.2f, 0), 0.25f - b * 0.055f, 0.32f, 12, 4);
                    }
            }
        }

        static void TrashCan(Kit k, Vector3 at)
        {
            var green = Pt("#24453A", 0.4f);
            for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9; k.Box(green, at + V(Mathf.Cos(a) * 0.245f, 0.48f, Mathf.Sin(a) * 0.245f), V(0.014f, 0.8f, 0.05f), -i * 20); }
            k.Cyl(Pt("#16181A", 0.3f), at + V(0, 0.08f, 0), 0.21f, 0.74f, 14);
            foreach (var y in new[] { 0.06f, 0.84f }) k.Ring(green, at + V(0, y, 0), 0.262f, 0.06f, 22);
            k.Ring(green, at + V(0, 0.84f, 0), 0.2f, 0.06f, 22, 0, 360, true);
            k.Cyl(green, at + V(0, 0.9f, 0), 0.265f, 0.05f, 22, false, 0.5f, 0.17f); k.Disc(Pt("#050506"), at + V(0, 0.93f, 0), 0.16f, 16);
        }

        static void Hydrant(Kit k, Vector3 at, int side)
        {
            var red = Pt("#B8261F", 0.5f); var cap = Pt("#D9D4C6", 0.5f);
            k.Cyl(red, at, 0.16f, 0.05f, 16); k.Cyl(red, at + V(0, 0.05f, 0), 0.105f, 0.46f, 16); k.Cyl(red, at + V(0, 0.5f, 0), 0.14f, 0.04f, 16);
            k.Dome(red, at + V(0, 0.54f, 0), 0.115f, 0.12f, 16, 4); k.Cyl(cap, at + V(0, 0.65f, 0), 0.028f, 0.05f, 5);
            k.Tube(red, at + V(-0.17f, 0.36f, 0), at + V(0.17f, 0.36f, 0), 0.05f, 12); k.Tube(cap, at + V(-0.2f, 0.36f, 0), at + V(-0.17f, 0.36f, 0), 0.055f, 6); k.Tube(cap, at + V(0.17f, 0.36f, 0), at + V(0.2f, 0.36f, 0), 0.055f, 6);
            k.Tube(red, at + V(0, 0.33f, 0), at + V(0, 0.33f, -side * 0.17f), 0.07f, 12); k.Tube(cap, at + V(0, 0.33f, -side * 0.17f), at + V(0, 0.33f, -side * 0.2f), 0.075f, 6);
        }

        static void Bike(Kit k, Vector3 at, float yaw, string color)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y);
            var tire = Pt("#17181A", 0.3f); var c = Pt(color, 0.65f);
            foreach (var z in new[] { -0.5f, 0.5f })
            {
                for (int i = 0; i < 20; i++)
                {
                    float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10;
                    p.Tube(tire, V(0, 0.33f + Mathf.Sin(a) * 0.31f, z + Mathf.Cos(a) * 0.31f), V(0, 0.33f + Mathf.Sin(b) * 0.31f, z + Mathf.Cos(b) * 0.31f), 0.016f, 5);
                    if (i % 2 == 0) p.Tube(Nickel, V(0, 0.33f, z), V(0, 0.33f + Mathf.Sin(a) * 0.3f, z + Mathf.Cos(a) * 0.3f), 0.002f, 3);
                }
            }
            Vector3 crank = V(0, 0.3f, -0.06f), seat = V(0, 0.74f, -0.2f), head = V(0, 0.74f, 0.36f), rear = V(0, 0.33f, -0.5f), front = V(0, 0.33f, 0.5f);
            foreach (var (a, b) in new[] { (crank, seat), (seat, head), (crank, head), (rear, crank), (rear, seat), (head, front) }) p.Tube(c, a, b, 0.016f, 8);
            p.Tube(Nickel, seat, V(0, 0.86f, -0.24f), 0.012f); p.Box(Pt("#1D1E20", 0.3f), 0, 0.88f, -0.24f, 0.12f, 0.05f, 0.24f);
            p.Tube(Nickel, head, V(0, 0.92f, 0.34f), 0.012f); p.Tube(Nickel, V(-0.27f, 0.94f, 0.3f), V(0.27f, 0.94f, 0.3f), 0.011f);
            p.Tube(Nickel, V(-0.02f, 0.3f, -0.06f), V(0.03f, 0.3f, -0.06f), 0.09f, 14); foreach (int e in new[] { -1, 1 }) p.Box(Pt("#1D1E20"), e * 0.09f, 0.3f + e * 0.15f, -0.06f, 0.08f, 0.02f, 0.06f);
        }

        void SandwichBoard(Kit k, Transform g, Vector3 at, string text)
        {
            foreach (int e in new[] { -1, 1 })
            {
                // Two boards leaning on each other, reading along the sidewalk.
                var turn = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(e * 11, 0, 0);
                var c = at + V(e * -0.09f, 0.46f, 0);
                k.Box(Sf("timber", "#7A5436"), c, V(0.52f, 0.9f, 0.025f), turn, Vector2.one * 0.5f, true, true);
                k.Box(Pt("#22282A", 0.15f), c + turn * V(0, 0.02f, e * 0.012f), V(0.44f, 0.76f, 0.012f), turn, Vector2.one * 0.5f);
                var l = Letters(g, c + turn * V(0, 0.05f, e * 0.021f), text, Shapes.Hex("#F3E6C4"), 0.42f, 0.4f);
                l.transform.parent.localRotation = turn * Quaternion.Euler(0, e > 0 ? 180 : 0, 0);
            }
        }

        // ---------- Overhead ----------

        readonly List<Renderer> mainBulbs = new List<Renderer>();

        void Overhead(Transform g)
        {
            var k = new Kit { Chart = true }; var bulbs = new Kit();
            var wire = Pt("#141517", 0.2f); var glow = Shapes.Glow(Shapes.Hex("#FFD890"));
            void Hang(Vector3 a, Vector3 b, float sag, float r, int n, bool lit)
            {
                var last = a;
                for (int i = 1; i <= n; i++)
                {
                    float t = i / (float)n;
                    var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t));
                    k.Tube(wire, last, p, r, 4, false);
                    if (lit && i < n) { k.Cyl(wire, p + Vector3.down * 0.05f, 0.018f, 0.05f, 6); bulbs.Dome(glow, p + Vector3.down * 0.1f, 0.036f, 0.055f, 7, 3); bulbs.Tube(glow, p + Vector3.down * 0.1f, p + Vector3.down * 0.125f, 0.034f, 7, true, 0.012f); }
                    last = p;
                }
            }
            // Strings of bulbs zigzag from cornice to cornice down the first block.
            float[] xs = { -39, -32, -25, -18, -11, -4, 3 };
            for (int i = 0; i + 1 < xs.Length; i++) Hang(V(xs[i], 4.7f, i % 2 == 0 ? MainN - 0.1f : MainS + 0.1f), V(xs[i + 1], 4.7f, i % 2 == 0 ? MainS + 0.1f : MainN - 0.1f), 0.45f, 0.009f, 16, true);
            NightLight(xs);
            // Power poles behind the shops with their crossarms, cans and a drop to each roof.
            var timber = Sf("timber", "#5C4632");
            float[] poles = { -41.5f, -14.5f, 13.9f, 35.2f };
            const float pz = -44.2f;
            for (int i = 0; i < poles.Length; i++)
            {
                var at = V(poles[i], 0, pz);
                k.Cyl(timber, at, 0.15f, 9.4f, 10, true, 0.5f, 0.1f);
                foreach (var y in new[] { 8.9f, 8.1f }) { k.Box(timber, at + V(0, y, 0), V(0.1f, 0.12f, 2.1f)); foreach (var dz in new[] { -0.95f, -0.35f, 0.35f, 0.95f }) k.Cyl(Pt("#5E3B2A", 0.7f), at + V(0, y + 0.06f, dz), 0.035f, 0.12f, 8); }
                if (i % 2 == 0) { k.Cyl(Pt("#8D9498", 0.4f), at + V(0.32f, 6.7f, 0), 0.2f, 0.8f, 14); k.Dome(Pt("#8D9498", 0.4f), at + V(0.32f, 7.5f, 0), 0.2f, 0.08f, 14, 2); }
                Solids.Add(new Rect(at.x - 0.18f, at.z - 0.18f, 0.36f, 0.36f));
                if (i > 0) foreach (var dz in new[] { -0.95f, -0.35f, 0.35f, 0.95f }) { Hang(V(poles[i - 1], 9.08f, pz + dz), V(poles[i], 9.08f, pz + dz), 0.5f, 0.011f, 10, false); if (dz < 0) Hang(V(poles[i - 1], 8.28f, pz + dz), V(poles[i], 8.28f, pz + dz), 0.6f, 0.016f, 10, false); }
            }
            foreach (var s in MainShops)
            {
                if (!s.North || s.X > 40) continue;
                float near = poles[0]; foreach (var x in poles) if (Mathf.Abs(x - s.X) < Mathf.Abs(near - s.X)) near = x;
                Hang(V(near, 8.1f, pz - 0.95f), V(s.X, 4.6f + (s.Floors - 1) * 3.4f, MainN + MainDeep), 0.3f, 0.01f, 7, false);
            }
            k.Build(g, "Wires", false, true);
            foreach (var r in bulbs.Build(g, "Bulbs", false).GetComponentsInChildren<Renderer>()) LampGlows.Add(r);
        }

        /// After dark: warm light under the bulb strings, and every shop window spilling onto its sidewalk.
        void NightLight(float[] strings)
        {
            for (int i = 0; i + 1 < strings.Length; i++) LightPool(V((strings[i] + strings[i + 1]) / 2, 0.135f, -62), Vector3.forward, 11, 9.5f);
            foreach (var s in MainShops)
            {
                var toRoad = s.North ? Vector3.back : Vector3.forward;
                LightPool(V(s.X, 0.14f, s.Front) + toRoad * 1.7f, toRoad, 5.2f, (s.X1 - s.X0) * 0.95f);
            }
            foreach (float x in new[] { -30f, -12f, 24f, 62f, 92f })
            {
                var l = new GameObject("Main Street light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = V(x, 4.6f, -62);
                l.type = LightType.Point; l.range = 15; l.color = Shapes.Hex("#FFD9A0"); l.shadows = LightShadows.None;
                StreetLights.Add(l);
            }
        }

        /// The gap between the bakery and the laundry: bins, a dumpster, boxes and posters on the brick.
        void AlleyThings(Transform g)
        {
            var k = new Kit { Chart = true };
            k.Ground(Look.Concrete(0.3f), Rect.MinMaxRect(13.2f, MainS - MainDeep, 15.6f, MainS + 0.05f), 0.027f);
            var bin = Pt("#2C5A44", 0.4f); var dark = Pt("#1D2A24", 0.35f);
            var at = V(14.95f, 0.03f, -75.6f); Dumpsters.Add(at);
            k.Box(bin, at + V(0, 0.66f, 0), V(1.1f, 1.1f, 1.9f)); k.Box(dark, at + V(0.05f, 1.26f, 0), V(1.14f, 0.08f, 1.96f), Quaternion.Euler(0, 0, 6), Vector2.one * 0.5f, true, true);
            for (int i = 0; i < 4; i++) k.Box(dark, at + V(-0.56f, 0.66f, -0.75f + i * 0.5f), V(0.05f, 1.0f, 0.06f));
            foreach (int e in new[] { -1, 1 }) k.Tube(dark, at + V(-0.4f, 0.06f, e * 0.8f), at + V(-0.3f, 0.06f, e * 0.8f), 0.07f, 10);
            Solids.Add(new Rect(14.4f, -76.6f, 1.2f, 2f));
            for (int i = 0; i < 4; i++) k.Box(Sf("concrete", "#B08A5C", 2), V(15.15f - (i % 2) * 0.1f, 0.03f + 0.2f + (i / 2) * 0.36f, -72.6f - (i % 2) * 0.55f), V(0.5f, 0.36f, 0.42f), i * 11);
            Solids.Add(new Rect(14.8f, -73.5f, 0.8f, 1.2f));
            string[] c = { "#D8553C", "#F0E3C0", "#2F6F8F", "#F2C14E", "#4F8A5B", "#1E2226" };
            string[] t = { "LIVE\nFRIDAY", "LOST\nCAT", "YARD\nSALE", "OPEN\nMIC", "FARM\nMARKET" };
            for (int i = 0; i < 5; i++)
            {
                var p = V(13.215f, 1.55f + (i % 2) * 0.22f, -69.6f - i * 0.62f);
                k.Box(Pt(c[i], 0.1f), p, V(0.008f, 0.66f, 0.46f)); Letters(g, p + V(0.008f, 0.08f, 0), t[i], Shapes.Hex(i == 1 || i == 3 ? "#26282C" : "#FBF3E0"), 0.42f, 0.36f, -90);
                k.Box(Pt(c[(i + 3) % 6], 0.1f), p + V(0.004f, -0.21f, 0), V(0.008f, 0.12f, 0.36f));
            }
            // Pipes, a meter bank and a lamp on the laundry wall.
            foreach (var z in new[] { -71.2f, -77.4f }) k.Tube(Pt("#6F757C", 0.6f), V(15.52f, 0.1f, z), V(15.52f, 7.4f, z), 0.055f, 8, false);
            for (int i = 0; i < 3; i++) { k.Box(Pt("#8D9298", 0.6f), V(15.53f, 1.5f, -70.2f - i * 0.32f), V(0.12f, 0.36f, 0.24f)); k.Tube(Pt("#C9D3D6", 0.9f), V(15.47f, 1.55f, -70.2f - i * 0.32f), V(15.42f, 1.55f, -70.2f - i * 0.32f), 0.08f, 12); }
            k.Build(g, "Alley", true, true);
        }

        // ---------- People with somewhere to be ----------

        readonly List<Errand> errands = new List<Errand>();
        float errandWait;

        /// Fills Main Street with people doing the rounds while you're near.
        void MainPeople(Vector3 cam)
        {
            bool near = cam.z > -130 && cam.z < 10 && cam.x > -110 && cam.x < 170;
            if (near && errands.Count < 14 && Time.unscaledTime > errandWait)
            {
                errandWait = Time.unscaledTime + 0.4f;
                int i = errands.Count;
                var a = Avatar.Spawn(root, WalkerModels[(i * 3 + 1) % WalkerModels.Length], i % 5, (i * 5) % 7, (i * 7 + 2) % 11, (i * 3) % 7, "Townsperson");
                Errand e = null;
                if (a != null)
                {
                    e = a.gameObject.AddComponent<Errand>();
                    bool north = i % 2 == 0; bool west = i % 7 < 5;
                    var doors = new List<float>();
                    foreach (var s in MainShops) if (s.North == north && !s.Open && s.X < 40 == west) doors.Add(s.X);
                    e.Set(a, doors.ToArray(), north ? -56.55f : -67.45f, north ? MainN - 0.35f : MainS + 0.35f, north, west ? -40f : 46.5f, west ? 34f : 104f, i);
                }
                errands.Add(e);
            }
            foreach (var e in errands) if (e != null && e.gameObject.activeSelf != near) e.gameObject.SetActive(near);
        }
    }

    /// Someone running errands: walks to a shop, goes in, comes out a while later, looks in a
    /// window or at their phone, and heads for the next place.
    public class Errand : MonoBehaviour
    {
        Avatar look;
        float[] doors;
        float lane, sill, x0, x1, pace, wait, goal;
        bool north;
        int door = -1;
        enum Doing { Walk, ToDoor, Inside, Out, Browse }
        Doing now;
        System.Random rng;
        Renderer[] skins;
        string clip;

        public void Set(Avatar a, float[] shopDoors, float laneZ, float sillZ, bool northSide, float from, float to, int seed)
        {
            look = a; doors = shopDoors; sill = sillZ; north = northSide; x0 = from; x1 = to;
            rng = new System.Random(seed * 97 + 5);
            lane = laneZ + (seed / 2 % 3 - 1) * 0.2f;
            pace = 1.05f + (float)rng.NextDouble() * 0.45f;
            transform.position = new Vector3(Mathf.Lerp(from, to, (float)rng.NextDouble()), 0.03f, lane);
            Next();
        }

        void Next()
        {
            // Mostly a shop; now and then just further along to look in a window.
            if (doors.Length > 0 && rng.Next(4) > 0) { int d = rng.Next(doors.Length); if (d == door) d = (d + 1) % doors.Length; door = d; goal = doors[d]; }
            else { door = -1; goal = Mathf.Lerp(x0, x1, (float)rng.NextDouble()); }
            now = Doing.Walk;
        }

        void Show(bool on)
        {
            if (skins == null) skins = GetComponentsInChildren<Renderer>(true);
            foreach (var r in skins) if (r != null) r.enabled = on;
        }

        void Clip(string c) { if (clip == c) return; clip = c; look.Play(c, false, true); }
        void OnEnable() { clip = null; }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-5f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 260 * Time.deltaTime);
        }

        /// True once there. Turns first, then walks, so nobody slides sideways.
        bool Go(Vector3 to)
        {
            var d = to - transform.position; d.y = 0;
            if (d.magnitude < 0.06f) return true;
            Face(d);
            float along = Mathf.Clamp01(Vector3.Dot(transform.forward, d.normalized));
            // Wait for you to pass rather than walk through you.
            var you = Avatar.Player;
            if (you != null) { var y = you.position - transform.position; y.y = 0; if (y.magnitude < 0.9f && Vector3.Dot(y.normalized, transform.forward) > 0.5f) { Clip("idle"); return false; } }
            Clip("walk");
            transform.position += transform.forward * Mathf.Min(pace * along * Time.deltaTime, d.magnitude);
            return false;
        }

        void Update()
        {
            using var part = FrameParts.In("Main Street people");
            if (look == null) return;
            var into = north ? Vector3.forward : Vector3.back;
            switch (now)
            {
                case Doing.Walk:
                    if (!Go(new Vector3(goal, 0, lane))) return;
                    if (door >= 0) now = Doing.ToDoor;
                    else { now = Doing.Browse; wait = 3 + (float)rng.NextDouble() * 6; }
                    break;
                case Doing.ToDoor:
                    if (!Go(new Vector3(goal, 0, sill))) return;
                    Show(false); now = Doing.Inside; wait = 6 + (float)rng.NextDouble() * 18;
                    break;
                case Doing.Inside:
                    wait -= Time.deltaTime;
                    if (wait > 0) return;
                    transform.rotation = Quaternion.LookRotation(-into); Show(true); now = Doing.Out;
                    break;
                case Doing.Out:
                    if (Go(new Vector3(goal, 0, lane))) Next();
                    break;
                case Doing.Browse:
                    Clip("idle"); Face(into);
                    wait -= Time.deltaTime;
                    if (wait <= 0) Next();
                    break;
            }
        }
    }
}
