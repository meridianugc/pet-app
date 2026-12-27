using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The airport terminal in Aurelia and Norrhamn, 72 by 48 meters under one slatted timber ceiling.
    /// The front half is open to everyone: check-in on the west side, the baggage hall behind a glass
    /// screen on the east. Security and passport control stand across the middle. Past them are the
    /// shops and the lounge, then six gates along a wall of windows over the apron. Built a piece at a
    /// time, and everything you can tap stands where Life expects it.
    public partial class Workplace
    {
        const float AbTop = 5.8f, BagX = 57.5f;

        /// The colors and materials this country's terminal is made of.
        class HallDress
        {
            public bool Snow;
            public Material Wood, Dark, Stone, Plaster, White, Steel, Black, Glow, Cool, Accent, Accent2, Seat, Rail, Glass, Screen, Ink;
        }
        HallDress ab;

        static Material Hue(string hex, float s = 0.4f) => Shapes.Mat(Shapes.Hex(hex), s);

        IEnumerator AbroadHallSteps()
        {
            if (Air == null) Air = new AirStyle(); S = O; entryAt = O + V(36, 0, 1.6f); centerAt = O + V(36, 0, 24);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            bool snow = Air.Code == "NRH";
            ab = new HallDress
            {
                Snow = snow, Wood = Look.Wood(snow ? "#D3B78C" : "#A8713F", 1), Dark = Look.Wood(snow ? "#7A5B3E" : "#5E3B22", 1), Stone = EuroTex.Stone(snow ? "#8E949A" : "#D9C8A8"), Plaster = Look.Paint(Air.Wall),
                White = Hue("#F1F0EB", 0.45f), Steel = Hue("#C7CCD3", 0.75f), Black = Hue("#22262D", 0.5f), Glow = Shapes.Glow(Shapes.Hex("#FFF3DC")), Cool = Shapes.Glow(Shapes.Hex("#E4EEF6")),
                Accent = Hue(Air.Accent), Accent2 = Hue(Air.Accent2), Seat = Hue(snow ? "#2F4C6E" : "#7E3B26", 0.25f), Rail = Hue("#D8DCE0", 0.85f), Glass = Hue("#A9CBDD", 0.95f), Screen = Shapes.Glow(Shapes.Hex("#12304A")), Ink = Shapes.Glow(Shapes.Hex("#F5F3EA")),
            };
            var k = new Kit();
            HallShell(k); yield return null;
            HallOutside(k); yield return null;
            HallCheckIn(k); yield return null;
            HallBags(k); yield return null;
            HallSecurity(k); yield return null;
            // Shops: the lounge, then two each side of the way through, and the bar at the far end.
            foreach (var (kind, a, b) in new[] { ("lounge", 0, 12), ("duty", 14, 23), ("maple", 24, 33), ("burger", 39, 47), ("coffee", 48, 56), ("bar", 59, 71) })
            {
                Shop(k, kind, a + (a == 0 ? 0.1f : 0), b, 25, 1); ShopBack(k, a, b);
                WallZ(a == 0 ? 1 : a, 25, 32); WallZ(b, 25, 32); WallX(32, a, b); yield return null;
            }
            Shop(k, "books", 2, 13, 13, 1); WallZ(2, 13, 20); WallZ(13, 13, 20); yield return null;
            HallGates(k); yield return null;
            HallPeople(); yield return null;
            k.Build(root, "Terminal parts", true, true);
            foreach (var (x, z) in new[] { (10f, 7f), (28f, 8f), (46f, 8f), (64.6f, 8f), (18f, 23f), (52f, 23f), (12f, 40f), (36f, 40f), (60f, 40f) }) Lamp(V(x, 4.7f, z), 19, 0.9f, snow ? "#F4F6FF" : "#FFF1DC");
        }

        // ---------- Floor, walls and ceiling ----------

        void HallShell(Kit k)
        {
            Shapes.Box(root, P(36, -0.3f, 24), V(73, 0.5f, 49), ab.Black, "Slab");
            Look.Ground(root, new Rect(O.x, O.z, AirHallW, AirHallD), 0, Look.Tile(Air.Floor, ab.Snow ? "#B9BFC3" : "#C2AF90", 0.5f), "Floor");
            var line = Hue(ab.Snow ? "#5F6E7E" : "#8E5B3C", 0.6f); var pale = Hue(ab.Snow ? "#F3F5F6" : "#F4EBDA", 0.6f);
            // Inlaid bands: a border round the hall, a joint every six meters, and a way in to security.
            foreach (var (x, z, w, d) in new[] { (36f, 0.6f, 71f, 0.18f), (36f, 20.2f, 71f, 0.18f), (0.6f, 10.4f, 0.18f, 19.8f), (71.4f, 10.4f, 0.18f, 19.8f), (36f, 23.4f, 71f, 0.18f) }) k.Box(line, P(x, 0.006f, z), V(w, 0.008f, d));
            for (float x = 6; x < 72; x += 6) k.Box(ab.Steel, P(x, 0.005f, 10.4f), V(0.02f, 0.006f, 19.4f));
            for (int i = 0; i < 24; i++) { float z = 2 + i * 0.75f; float s = ab.Snow ? 0 : Mathf.Sin(i * 0.7f) * 0.35f; k.Box(i % 3 == 0 ? ab.Accent2 : i % 3 == 1 ? ab.Accent : pale, P(36 + s, 0.007f, z), V(2.4f, 0.008f, 0.5f), ab.Snow ? 0 : Mathf.Cos(i * 0.7f) * 12); }

            // Side walls: a stone foot, timber fins, a lit shelf, plaster above.
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? 0 : 72, inn = -s;
                k.Box(ab.Plaster, P(x + s * 0.2f, AbTop / 2, 24), V(0.4f, AbTop, 48.8f)); k.Box(ab.Stone, P(x + inn * 0.05f, 0.45f, 24), V(0.1f, 0.9f, 48)); k.Box(ab.Steel, P(x + inn * 0.07f, 0.94f, 24), V(0.14f, 0.05f, 48));
                for (float z = 24.2f; z < 47.8f; z += 0.24f) k.Box(ab.Wood, P(x + inn * 0.05f, 2.35f, z), V(0.1f, 2.7f, 0.1f), 0, 0.5f, true, true);
                k.Box(ab.Dark, P(x + inn * 0.09f, 3.78f, 24), V(0.18f, 0.12f, 48), 0, 0.5f, true, true); k.Box(ab.Glow, P(x + inn * 0.07f, 3.86f, 24), V(0.08f, 0.03f, 47.6f));
            }
            // The front and the gate side: windows between slim posts, a stone sill, a deep timber beam over them.
            foreach (var (z, sill, face) in new[] { (0f, 0.5f, 1), (48f, 0.45f, -1) })
            {
                foreach (var (x0, x1) in z == 0 ? new[] { (0f, 33f), (39f, 61.6f), (66.4f, 72f) } : new[] { (0f, 72f) }) { k.Box(ab.Stone, P((x0 + x1) / 2, sill / 2, z), V(x1 - x0, sill, 0.4f)); k.Box(ab.Dark, P((x0 + x1) / 2, sill + 0.03f, z + face * 0.06f), V(x1 - x0, 0.06f, 0.56f)); }
                for (float x = 0; x <= 72; x += 2) if (z > 0 || (x < 33.5f || x > 38.5f) && (x < 62 || x > 66)) k.Box(x % 6 < 1 ? ab.White : ab.Steel, P(x, 2.6f, z), V(x % 6 < 1 ? 0.2f : 0.07f, 4.4f, 0.22f));
                foreach (float y in new[] { 2.95f, 4.55f }) k.Box(ab.Steel, P(36, y, z), V(72, 0.07f, 0.16f), 0, 0.5f, true, true);
                k.Box(ab.Plaster, P(36, 5.3f, z), V(72.8f, 1.1f, 0.4f), 0, 0.5f, true, true); k.Box(ab.Dark, P(36, 4.78f, z + face * 0.24f), V(72, 0.16f, 0.12f), 0, 0.5f, true, true);
            }
            // The ceiling: a dark deck, timber slats the length of the hall, long lines of light, beams on round columns.
            k.Box(Hue(ab.Snow ? "#3A4048" : "#4A372A", 0.1f), P(36, AbTop + 0.1f, 24), V(73, 0.2f, 49), 0, 0.5f, true, true);
            for (float z = 0.5f; z < 48; z += 0.42f) k.Box(ab.Wood, P(36, 5.52f, z), V(72, 0.2f, 0.09f), 0, 0.5f, false, true);
            for (float z = 4; z < 48; z += 5.6f) for (int i = 0; i < 8; i++) { k.Box(ab.White, P(4.5f + i * 9, 5.4f, z), V(7.2f, 0.1f, 0.24f), 0, 0.5f, true, false); k.Box(ab.Glow, P(4.5f + i * 9, 5.34f, z), V(7.1f, 0.03f, 0.18f), 0, 0.5f, false, true); }
            foreach (float x in new[] { 12f, 24f, 36f, 48f, 60f })
            {
                k.Box(ab.Dark, P(x, 5.28f, 24), V(0.32f, 0.5f, 48), 0, 0.5f, false, true);
                foreach (float z in x == 36 ? new[] { 46.9f } : x < 20 || x > 50 ? new[] { 33.4f, 46.9f } : new[] { 18.6f, 33.4f, 46.9f })
                {
                    k.Cyl(ab.White, P(x, 0, z), 0.24f, 5.1f, 18, false); k.Cyl(ab.Steel, P(x, 0, z), 0.28f, 0.3f, 18); k.Cyl(ab.Dark, P(x, 4.75f, z), 0.26f, 0.32f, 18, false, 0.5f, 0.42f); Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
                }
            }
        }

        // ---------- What you see through the glass ----------

        void HallOutside(Kit k)
        {
            var asphalt = Hue("#4A4C50", 0.1f); var pave = Hue("#BDB8AD", 0.1f); var paint = Hue("#EDEBE2", 0.2f); var hedge = Hue("#4F7A3E", 0.05f); var ground = Hue(ab.Snow ? "#7F9C63" : "#B4A25C", 0.05f);
            Look.Ground(root, new Rect(O.x - 40, O.z - 5, 152, 4.8f), -0.02f, pave, "Curb"); Look.Ground(root, new Rect(O.x - 40, O.z - 13, 152, 8), -0.14f, asphalt, "Pickup road"); Look.Ground(root, new Rect(O.x - 60, O.z - 90, 192, 77), -0.1f, ground, "Verge");
            k.Box(ab.Stone, P(36, -0.07f, -5), V(152, 0.14f, 0.2f)); for (int i = 0; i < 36; i++) k.Box(paint, P(-30 + i * 4, -0.13f, -9), V(1.8f, 0.01f, 0.12f));
            foreach (var (x, kit, color) in new[] { (24f, "bl-wagon", ab.Snow ? "#26364E" : "#EDEBE4"), (31.5f, "bl-sedan", ab.Snow ? "#26364E" : "#EDEBE4"), (52f, "bl-hatch", "#8E2A2E"), (63f, "bl-wagon", ab.Snow ? "#26364E" : "#EDEBE4"), (70f, "bl-sedan", "#5C6B76") }) RoadCar(kit, V(x, -0.13f, -6.6f), 90, color, 1.9f);
            // A clipped hedge and trees over the road, lamps along the curb.
            k.Box(hedge, P(36, 0.45f, -15), V(150, 1.1f, 1.2f)); for (int i = 0; i < 9; i++) { float x = -8 + i * 11; k.Tube(ab.Black, P(x, 0, -4.4f), P(x, 5.2f, -4.4f), 0.06f, 8); k.Tube(ab.Black, P(x, 5.2f, -4.4f), P(x, 5.4f, -5.6f), 0.04f, 6); k.Box(ab.Cool, P(x, 5.36f, -5.5f), V(0.24f, 0.05f, 0.5f), 0, 0.5f, true, true); }
            var rng = new System.Random(ab.Snow ? 5 : 8); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 46; i++) { float x = -34 + i * 3.1f + R(-1, 1), z = -19 - R(0, 22); FarTree(k, P(x, -0.1f, z), R(6, 11), i); }
            Ridge(k, P(-70, -2, -85), Vector3.right, 210, 22, 0); Ridge(k, P(150, -6, AirHallD + 190), Vector3.left, 230, 34, 3);

            // The gate side looks down on the apron: jets on their stands, bridges out to them, carts and stairs.
            Look.Ground(root, new Rect(O.x - 90, O.z + AirHallD + 0.4f, 252, 190), -4.6f, Hue("#B4B2AC", 0.12f), "Apron"); var yellow = Hue("#F0C531", 0.3f);
            k.Box(ab.Stone, P(36, -2.4f, AirHallD + 0.1f), V(73, 4.6f, 0.4f)); k.Box(yellow, P(36, -4.57f, AirHallD + 58), V(230, 0.02f, 0.4f)); k.Box(ground, P(36, -4.55f, AirHallD + 88), V(250, 0.04f, 26)); k.Box(asphalt, P(36, -4.56f, AirHallD + 128), V(250, 0.03f, 45));
            for (int i = 0; i < 16; i++) k.Box(paint, P(-80 + i * 15, -4.53f, AirHallD + 128), V(8, 0.02f, 0.9f));
            var liveries = new[] { Air.OutsideA, Jet.Skyline, Air.OutsideB };
            for (int g = 0; g < 6; g++)
            {
                float x = GateX(g) + 2.4f; k.Box(yellow, P(x, -4.57f, AirHallD + 30), V(0.3f, 0.02f, 56));
                if (g % 2 != 1) continue;
                Jet.Build(root, liveries[g / 2], P(x - 3.4f, -4.6f, AirHallD + 27), 180);
                k.Box(ab.White, P(x + 1.6f, 0.9f, AirHallD + 7), V(2.7f, 2.9f, 13.4f), 0, 0.5f, true, true); k.Box(ab.Glass, P(x + 1.6f, 1.2f, AirHallD + 7), V(2.76f, 1.0f, 12)); k.Box(Hue(Air.Accent), P(x + 1.6f, 2.2f, AirHallD + 7), V(2.78f, 0.16f, 13.4f)); k.Block(ab.Black, P(x + 1.6f, -4.6f, AirHallD + 11), V(0.7f, 4.2f, 0.7f));
                // Bags on their way: a tug with two carts, and the belt loader.
                float bx = x - 10; k.Block(yellow, P(bx, -4.3f, AirHallD + 16), V(1.4f, 0.8f, 2.4f)); k.Block(ab.Black, P(bx, -3.5f, AirHallD + 16.4f), V(1.2f, 0.7f, 0.9f)); foreach (float dz in new[] { -1.2f, 1.2f }) foreach (float dx in new[] { -0.7f, 0.7f }) k.Tube(ab.Black, P(bx + dx - 0.1f, -4.3f, AirHallD + 16 + dz * 0.65f), P(bx + dx + 0.1f, -4.3f, AirHallD + 16 + dz * 0.65f), 0.3f, 10);
                for (int c = 0; c < 2; c++)
                {
                    float z = AirHallD + 19.4f + c * 3.4f; k.Box(ab.Steel, P(bx, -4.05f, z), V(1.6f, 0.1f, 2.8f)); k.Box(ab.Accent, P(bx, -2.6f, z), V(1.7f, 0.08f, 2.9f), 0, 0.5f, true, true); foreach (float dz in new[] { -1.35f, 1.35f }) k.Box(ab.Steel, P(bx, -3.3f, z + dz), V(1.6f, 1.4f, 0.05f));
                    foreach (float dz in new[] { -1f, 1f }) k.Tube(ab.Black, P(bx - 0.8f, -4.38f, z + dz), P(bx + 0.8f, -4.38f, z + dz), 0.2f, 8); for (int q = 0; q < 8; q++) Luggage.Lay(k, Luggage.Pick(q + c * 3 + g, ab.Snow), q * 3 + g, P(bx - 0.4f + q % 2 * 0.8f, -4 + q / 4 * 0.3f, z - 0.9f + q % 4 / 2 * 1.2f), 90);
                }
            }
            root.gameObject.AddComponent<BridgeTraffic>().Set(this, -4.6f, AirHallD + 128, 36, ab.Snow ? 1 : 3);
        }

        /// A tree seen from inside: a spruce or birch up north, a cypress or an umbrella pine down south.
        void FarTree(Kit k, Vector3 at, float h, int n)
        {
            var bark = Hue(ab.Snow && n % 3 == 0 ? "#D9D5CA" : "#5B4636", 0.1f); var leaf = Hue(ab.Snow ? n % 3 == 0 ? "#8FAE57" : n % 2 == 0 ? "#2F5138" : "#3A5F40" : n % 3 == 0 ? "#3E5A34" : "#5C7A3E", 0.05f);
            k.Cyl(bark, at, h * 0.018f + 0.05f, h * 0.5f, 7, false);
            if (ab.Snow && n % 3 != 0) for (int i = 0; i < 6; i++) k.Cyl(leaf, at + Vector3.up * h * (0.12f + i * 0.14f), h * (0.2f - i * 0.03f), h * 0.24f, 9, true, 0.5f, h * 0.02f);
            else if (ab.Snow) for (int i = 0; i < 7; i++) { float a = i * 2.4f; k.Dome(leaf, at + V(Mathf.Cos(a) * h * 0.1f, h * (0.4f + i * 0.075f), Mathf.Sin(a) * h * 0.1f), h * 0.13f, h * 0.16f, 8, 4); }
            else if (n % 3 == 0) { k.Cyl(leaf, at + Vector3.up * h * 0.06f, h * 0.05f, h * 0.35f, 10, false, 0.5f, h * 0.085f); k.Cyl(leaf, at + Vector3.up * h * 0.41f, h * 0.085f, h * 0.59f, 10, false, 0.5f, 0.02f); }
            else { k.Cyl(bark, at + Vector3.up * h * 0.5f, h * 0.02f, h * 0.2f, 7, false); for (int i = 0; i < 7; i++) { float a = i * 0.9f, r = i == 0 ? 0 : h * 0.19f; k.Dome(leaf, at + V(Mathf.Cos(a) * r, h * (0.68f + (i % 2) * 0.03f), Mathf.Sin(a) * r), h * 0.17f, h * 0.15f, 9, 4); } }
        }

        /// Hills along the horizon in three layers, paler the farther they are.
        void Ridge(Kit k, Vector3 from, Vector3 along, float width, float high, int seed)
        {
            string[] hex = ab.Snow ? new[] { "#8FA9BC", "#5F7F78", "#3F6250" } : new[] { "#A9B4BE", "#8E9C74", "#75874E" }; var toward = Vector3.Cross(Vector3.up, along);
            for (int layer = 0; layer < 3; layer++)
            {
                var m = Hue(hex[layer], 0.02f); const int n = 60; float H(int i) => high * (1 - layer * 0.27f) * (0.62f + 0.38f * Mathf.Sin(i * 0.21f + layer * 2 + seed) * Mathf.Sin(i * 0.083f + seed) + (ab.Snow ? 0.05f * (i * 7 % 3) : 0));
                for (int i = 0; i < n; i++)
                {
                    var a = from + along * (width * i / n) + toward * layer * 7; var b = from + along * (width * (i + 1) / n) + toward * layer * 7; var up = Vector3.up;
                    k.Quad(m, a, a + up * H(i), b + up * H(i + 1), b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, b, b + up * H(i + 1), a + up * H(i), a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
            }
        }

        // ---------- Check-in ----------

        /// Where each airline's desks start: four on the left, four and two on the right, a wide way through between.
        static readonly float[] DeskX = { 20.8f, 40, 51 };

        void HallCheckIn(Kit k)
        {
            HallDoors(k, 36, 5.4f); var door = Group("Front doors", V(36, 0, 0.3f)); var fb = door.AddComponent<BoxCollider>(); fb.center = V(0, 1.4f, 0); fb.size = V(5.4f, 2.8f, 0.6f);
            Exit = AirExit = MakeThing(door, "airexit", "Doors to the curb", V(36, 0, 1.5f), 180); Sign(P(36, 3.75f, 0.42f), 0, Air.Name, Air.Accent, 9, 0.9f);

            // Self check-in: six slim machines in two rows, each with its screen, bag tag slot and lit top.
            for (int i = 0; i < 6; i++)
            {
                var at = P(9 + i * 1.6f, 0, 5.2f); k.Block(ab.Black, at, V(0.62f, 0.05f, 0.5f)); k.Block(ab.White, at + V(0, 0.05f, 0.06f), V(0.42f, 1.0f, 0.26f)); k.Box(ab.Accent, at + V(0, 0.55f, -0.075f), V(0.36f, 0.86f, 0.02f)); k.Box(ab.Black, at + V(0, 1.3f, 0), V(0.56f, 0.66f, 0.07f), Quaternion.Euler(14, 0, 0), Vector2.one, true, true); k.Box(ab.Screen, at + V(0, 1.31f, -0.045f), V(0.5f, 0.58f, 0.01f), Quaternion.Euler(14, 0, 0), Vector2.one, true, true);
                for (int r = 0; r < 3; r++) k.Box(r == 0 ? Shapes.Glow(Shapes.Hex(Air.Accent2)) : ab.Ink, at + V(-0.06f, 1.44f - r * 0.12f, -0.085f + r * 0.028f), V(0.32f - r * 0.06f, 0.05f, 0.005f), Quaternion.Euler(14, 0, 0), Vector2.one, true, true);
                k.Box(ab.Black, at + V(0, 0.92f, -0.1f), V(0.26f, 0.03f, 0.03f)); k.Box(ab.White, at + V(0.02f, 0.88f, -0.115f), V(0.06f, 0.1f, 0.004f), 0, 0.5f, true, true); k.Box(ab.Glow, at + V(0, 1.68f, 0.09f), V(0.5f, 0.04f, 0.1f), 0, 0.5f, true, true); Grid.Block(HouseGrid.ToCell(at));
            }
            var kg = Group("Kiosks", V(13, 0, 5.2f)); var kb = kg.AddComponent<BoxCollider>(); kb.center = V(0, 0.8f, 0); kb.size = V(9.6f, 1.6f, 0.8f); Kiosk = MakeThing(kg, "kiosk", "Self check-in", V(13, 0, 4.0f), 0);
            HungSign(k, 13, 5.6f, 3.4f, ab.Snow ? "SJÄLVINCHECKNING" : "CHECK-IN AUTOMATICO", Air.Accent, 6);
            // A mural of the country on the west wall.
            Mural(k, P(0.02f, 1.02f, 0.9f), Vector3.forward, 11, 2.62f, Vector3.right, 1); Sign(P(0.16f, 4.75f, 6.4f), 90, ab.Snow ? "VÄLKOMMEN TILL NORRHAMN" : "BENVENUTI AD AURELIA", Air.Accent, 9.5f, 0.8f);

            // The desks: ten in three airlines' colors, each with a scale, a belt through to the back and its own screen.
            for (int a = 0; a < 3; a++)
            {
                float x0 = DeskX[a]; int many = a == 2 ? 2 : 4; float wide = many * 2.6f, mid = x0 + wide / 2; var col = Hue(Air.AirlineColors[a], 0.45f);
                for (int d = 0; d < many; d++)
                {
                    float x = x0 + d * 2.6f + 1.3f; var at = P(x, 0, 10);
                    k.Block(ab.Wood, at + V(-0.45f, 0, 0), V(1.35f, 1.06f, 0.62f)); k.Box(col, at + V(-0.45f, 0.5f, -0.33f), V(1.2f, 0.8f, 0.03f)); k.Box(ab.Glow, at + V(-0.45f, 0.95f, -0.335f), V(1.2f, 0.025f, 0.03f)); k.Box(ab.White, at + V(-0.45f, 1.09f, -0.03f), V(1.5f, 0.06f, 0.8f), 0, 0.5f, true, true); k.Box(ab.Black, at + V(-0.45f, 0.05f, -0.32f), V(1.35f, 0.1f, 0.02f));
                    // Screen, keyboard and tag printer for the agent.
                    k.Box(ab.Black, at + V(-0.7f, 1.37f, 0.02f), V(0.5f, 0.32f, 0.03f), 16, 0.5f, true, true); k.Box(ab.Black, at + V(-0.7f, 1.17f, 0.02f), V(0.05f, 0.14f, 0.04f)); k.Box(ab.Cool, at + V(-0.695f, 1.37f, 0.04f), V(0.46f, 0.28f, 0.01f), 16); k.Box(ab.Black, at + V(-0.62f, 1.13f, 0.24f), V(0.42f, 0.02f, 0.14f)); k.Block(ab.Black, at + V(-0.05f, 1.12f, 0.1f), V(0.2f, 0.17f, 0.24f)); k.Box(ab.White, at + V(-0.05f, 1.26f, -0.04f), V(0.06f, 0.09f, 0.004f), 0, 0.5f, true, true);
                    // The scale and belt beside it, rails either side, the weight in green.
                    var bx = at + V(0.78f, 0, 0.55f); k.Box(ab.Steel, bx + V(0, 0.14f, 0), V(0.8f, 0.28f, 2.5f)); k.Box(ab.Black, bx + V(0, 0.3f, 0), V(0.66f, 0.05f, 2.5f)); for (int r = 0; r < 9; r++) k.Box(ab.Steel, bx + V(0, 0.327f, -1.1f + r * 0.28f), V(0.64f, 0.004f, 0.02f)); foreach (int e in new[] { -1, 1 }) k.Tube(ab.Rail, bx + V(e * 0.38f, 0.5f, -1.2f), bx + V(e * 0.38f, 0.5f, 1.2f), 0.025f, 8);
                    k.Box(ab.Black, bx + V(-0.36f, 0.72f, -0.85f), V(0.05f, 0.4f, 0.05f)); k.Box(ab.Black, bx + V(-0.36f, 0.95f, -0.87f), V(0.22f, 0.12f, 0.05f)); k.Box(Shapes.Glow(Shapes.Hex("#58E08A")), bx + V(-0.36f, 0.95f, -0.9f), V(0.16f, 0.06f, 0.005f));
                    if ((a * 4 + d) % 3 == 1) Luggage.Add(k, Luggage.Pick(a * 4 + d, ab.Snow), a * 5 + d, bx + V(0, 0.33f, -0.4f), Quaternion.Euler(0, 90, 0));
                    // The desk's own screen on a post: number, flight, class.
                    k.Box(ab.Steel, at + V(-0.45f, 2.75f, 1.8f), V(0.05f, 1.0f, 0.05f)); k.Box(ab.Black, at + V(-0.45f, 2.3f, 1.72f), V(1.7f, 0.62f, 0.09f), 0, 0.5f, true, true); k.Box(col, at + V(-1.04f, 2.3f, 1.67f), V(0.44f, 0.54f, 0.01f)); k.Box(ab.Screen, at + V(-0.2f, 2.3f, 1.67f), V(1.12f, 0.54f, 0.01f)); for (int r = 0; r < 3; r++) k.Box(r == 0 ? Shapes.Glow(Shapes.Hex("#F2C230")) : ab.Ink, at + V(-0.3f + r * -0.05f, 2.46f - r * 0.16f, 1.66f), V(0.84f - r * 0.12f, 0.07f, 0.005f));
                    Sign(at + V(-1.04f, 2.3f, 1.655f), 180, (a * 4 + d + 1).ToString(), Air.AirlineColors[a], 0.4f, 0.4f);
                    if (d % 2 == 0) Stander("agent" + a + d, d == 0 ? "Suit_Female" : "Suit_Male", a * 5 + d * 3 + 2, V(x - 0.55f, 0, 11.1f), 180, Gesture.Kind.Type, at + V(-0.62f, 1.15f, 0.24f));
                }
                // The wall behind, in timber with the airline's band and name in light.
                k.Box(ab.Dark, P(mid, 2.1f, 13.2f), V(wide + 0.3f, 4.2f, 0.16f)); for (float x = x0; x < x0 + wide + 0.05f; x += 0.25f) k.Box(ab.Wood, P(x, 1.65f, 13.09f), V(0.1f, 3.2f, 0.07f)); k.Box(col, P(mid, 3.72f, 13.02f), V(wide + 0.2f, 0.85f, 0.08f), 0, 0.5f, true, true); foreach (float y in new[] { 3.27f, 4.17f }) k.Box(ab.Glow, P(mid, y, 13.02f), V(wide + 0.2f, 0.03f, 0.07f), 0, 0.5f, true, true);
                Sign(P(mid, 3.72f, 12.96f), 180, Air.Airlines[a], Air.AirlineColors[a], many == 4 ? 7 : 4.6f, 0.66f);
                // The back of that wall faces security: posters of where they fly.
                for (int p = 0; p < many; p++) LitPoster(k, P(x0 + 1.3f + p * 2.6f, 0, 13.3f), 0, 2.1f, a * 4 + p);
                Queue(k, x0 + 0.5f, 6.3f, many == 4 ? 4 : 2, many == 4 ? 3 : 4, 2, col);
            }
            // The belt the bags leave on, with a few aboard, into a hatch at the end.
            foreach (var (x0, x1, hatch) in new[] { (20.6f, 31.4f, 19.7f), (39.8f, 55.6f, 56.5f) })
            {
                float mid = (x0 + x1) / 2, l = x1 - x0; k.Box(ab.Steel, P(mid, 0.2f, 12.35f), V(l, 0.4f, 0.95f)); k.Box(ab.Black, P(mid, 0.42f, 12.35f), V(l, 0.05f, 0.8f)); for (int i = 0; i < l / 2.7f; i++) Luggage.Lay(k, Luggage.Pick(i * 2 + 1, ab.Snow), i * 7 + 3, P(x0 + 0.9f + i * 2.7f, 0.45f, 12.35f), 90 + i * 31 % 24 - 12);
                float face = hatch < x0 ? x0 - 0.03f : x1 + 0.03f; k.Box(ab.Dark, P(hatch, 1.7f, 12.3f), V(1.7f, 3.4f, 1.9f)); k.Box(ab.Black, P(face, 0.85f, 12.35f), V(0.04f, 0.85f, 0.9f)); for (int i = 0; i < 6; i++) k.Box(Hue("#3A3E45", 0.2f), P(face + (hatch < x0 ? 0.04f : -0.04f), 0.86f, 12.0f + i * 0.14f), V(0.02f, 0.8f, 0.12f), i % 2 * 8 - 4);
            }
            var dg = Group("Check-in desks", V(45, 0, 10)); foreach (var (mid, l) in new[] { (26f, 10.4f), (48.1f, 16.2f) }) { var part = new GameObject("Desks"); part.transform.SetParent(dg.transform, false); part.transform.localPosition = V(mid - 45, 0.6f, 0); part.AddComponent<BoxCollider>().size = V(l, 1.2f, 1.0f); }
            var near = dg.AddComponent<BoxCollider>(); near.center = V(-4, 0.6f, 0); near.size = V(1, 1.2f, 1); CheckIn = MakeThing(dg, "checkin", "Check-in desks", V(41.4f, 0, 8.6f), 0);
            BlockRect(20, 9, 32, 14); BlockRect(19, 11, 20, 14); BlockRect(40, 9, 58, 14); BlockRect(39, 11, 40, 14);
            // Flight boards, on rods from the ceiling: departures over the way through, arrivals by the seats.
            foreach (var (x, z, title) in new[] { (35.7f, 11.6f, Air.Departures), (50.5f, 5.2f, Air.Arrivals) }) { Board(P(x, 4.0f, z), 180, title, 6.8f, 2.1f); foreach (int e in new[] { -1, 1 }) k.Tube(ab.Steel, P(x + e * 2.6f, 5.1f, z + 0.08f), P(x + e * 2.6f, 5.6f, z + 0.08f), 0.03f, 6); }
            // The information desk: a round counter with a lit ring and a tall "i".
            var info = P(46, 0, 3.6f); k.Cyl(ab.Wood, info, 1.25f, 1.02f, 28, false); k.Cyl(ab.White, info + V(0, 1.02f, 0), 1.38f, 0.07f, 28); k.Cyl(ab.Glow, info + V(0, 0.92f, 0), 1.27f, 0.04f, 28, false); k.Cyl(ab.Accent, info + V(0, 1.09f, 0), 0.26f, 2.0f, 16); Sign(info + V(0, 2.4f, -0.3f), 180, "i", Air.Accent2, 0.9f, 0.9f); Sign(info + V(0, 2.4f, 0.3f), 0, "i", Air.Accent2, 0.9f, 0.9f); for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? ab.Accent2 : ab.White, info + Quaternion.Euler(0, i * 60, 0) * V(0, 1.14f, 1.05f), V(0.2f, 0.1f, 0.12f), i * 60); BlockRect(44.8f, 2.4f, 47.2f, 4.8f);
            for (int i = 0; i < 3; i++) BeamSeats(k, P(22 + i * 4.2f, 0, 2.2f), 5, 0); BlockRect(20, 1.8f, 32.4f, 2.6f); for (int i = 0; i < 2; i++) BeamSeats(k, P(51 + i * 4, 0, 2.2f), 5, 0); BlockRect(49, 1.8f, 57, 2.6f);
            foreach (var (x, z) in new[] { (18.5f, 2.2f), (1.4f, 1.4f), (17f, 18.8f), (15.2f, 18.8f), (56.2f, 6f), (56.2f, 18.8f) }) { Planter(k, P(x, 0, z), 0.85f); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
        }

        // ---------- The baggage hall ----------

        void HallBags(Kit k)
        {
            // The screen between the two halls: a timber foot, glass above it on slim posts, a way through at the front.
            foreach (var (z0, z1) in new[] { (0f, 2f), (5f, 21f) })
            {
                float mid = (z0 + z1) / 2, l = z1 - z0; k.Box(ab.Dark, P(BagX, 0.5f, mid), V(0.16f, 1, l)); for (float z = z0 + 0.12f; z < z1; z += 0.24f) foreach (int e in new[] { -1, 1 }) k.Box(ab.Wood, P(BagX + e * 0.1f, 0.5f, z), V(0.06f, 0.94f, 0.1f));
                k.Box(ab.Steel, P(BagX, 1.04f, mid), V(0.2f, 0.06f, l)); for (float z = z0; z <= z1 + 0.01f; z += l / Mathf.Round(l / 2)) k.Box(ab.Steel, P(BagX, 2.3f, z), V(0.09f, 2.5f, 0.07f)); k.Box(ab.Steel, P(BagX, 1.62f, mid), V(0.03f, 0.03f, l));
            }
            k.Box(ab.Dark, P(BagX, 3.65f, 10.5f), V(0.24f, 0.34f, 21), 0, 0.5f, true, true); k.Box(ab.Glow, P(BagX, 3.47f, 10.5f), V(0.08f, 0.03f, 20.8f), 0, 0.5f, true, true); WallZ(58, 0, 21, 2, 3, 4);
            Sign(P(BagX - 0.16f, 3.65f, 3.5f), 270, Air.Baggage, Air.Accent, 3.4f, 0.3f); Sign(P(BagX + 0.16f, 3.65f, 3.5f), 90, "CHECK-IN", Air.Accent, 2.4f, 0.3f);

            // Two belts. Yours is the near one.
            string home = "MAPLE CITY", other = ab.Snow ? "AURELIA" : "NORRHAMN";
            for (int b = 0; b < 2; b++) Carousel(k, V(61.6f + b * 6.6f, 0, 8.6f), b, (b + 1) + "   " + (b == 0 ? home : other));
            var bg = Group("Baggage claim", V(61.6f, 0, 8.6f)); var bb = bg.AddComponent<BoxCollider>(); bb.center = V(0, 0.5f, 0); bb.size = V(4.2f, 1.0f, 8.6f); BagClaim = MakeThing(bg, "bagclaim", Air.Baggage, V(64.4f, 0, 8.6f), 270);

            // The east wall: a mural of the country in a timber frame, a lit welcome over it.
            Mural(k, P(71.98f, 1.02f, 14.6f), Vector3.back, 13, 2.62f, Vector3.left, 0); Sign(P(71.84f, 4.75f, 8.1f), 270, ab.Snow ? "VÄLKOMMEN" : "BENVENUTI", Air.Accent, 6, 0.85f);
            for (float z = 15; z < 20.8f; z += 0.24f) k.Box(ab.Wood, P(71.95f, 2.35f, z), V(0.1f, 2.7f, 0.1f), 0, 0.5f, true, true);
            LitPoster(k, P(71.8f, 0, 17.9f), 270, 2.3f, 21);
            // Trolleys pushed together by the wall, one loaded and ready to go.
            for (int i = 0; i < 7; i++) Luggage.Trolley(k, P(69.9f, 0, 14.6f + i * 0.34f), 0, 0, 0, false); foreach (int e in new[] { -1, 1 }) k.Tube(ab.Rail, P(69.9f + e * 0.42f, 0.3f, 13.9f), P(69.9f + e * 0.42f, 0.3f, 17.4f), 0.03f, 8); BlockRect(69.4f, 14, 70.4f, 17.3f);
            Luggage.Trolley(k, P(67.2f, 0, 2.7f), 200, 3, 4, false); Grid.Block(HouseGrid.ToCell(P(67.2f, 0, 2.7f)));
            // Lost bags: a counter with a shelf of cases nobody has claimed.
            var lost = P(59.6f, 0, 19.6f); k.Block(ab.Wood, lost + V(0, 0, -1.1f), V(2.6f, 1.04f, 0.6f)); k.Box(ab.White, lost + V(0, 1.07f, -1.1f), V(2.8f, 0.06f, 0.76f), 0, 0.5f, true, true); k.Box(ab.Accent2, lost + V(0, 0.55f, -1.42f), V(2.4f, 0.7f, 0.03f));
            foreach (float y in new[] { 0.1f, 0.95f, 1.8f }) { k.Box(ab.Steel, lost + V(0, y, 0.9f), V(2.9f, 0.04f, 0.6f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) Luggage.Add(k, i % 4 == 1 ? Luggage.Kind.Duffel : (Luggage.Kind)(i % 2), i * 3 + (int)(y * 4), lost + V(-1.05f + i * 0.7f, y + 0.02f, 0.9f), Quaternion.identity); }
            foreach (float x in new[] { -1.45f, 1.45f }) k.Box(ab.Steel, lost + V(x, 1.3f, 0.9f), V(0.05f, 2.6f, 0.6f)); BlockRect(58, 18, 61, 21); Sign(lost + V(0, 2.95f, 0.55f), 180, ab.Snow ? "FÖRLORAT BAGAGE" : "BAGAGLI SMARRITI", Air.Accent, 2.9f, 0.42f);

            // Customs, then the doors out: a green arch and a red one, and people waiting with name cards outside the rope.
            foreach (var (x, hex, t) in new[] { (62.6f, "#1F8A4C", ab.Snow ? "INGET ATT DEKLARERA" : "NULLA DA DICHIARARE"), (66.2f, "#B8322A", ab.Snow ? "ATT DEKLARERA" : "DA DICHIARARE") }) { HungSign(k, x, 3.1f, 3.1f, t, hex, 3.2f, true); k.Box(Hue(hex), P(x, 0.008f, 2.6f), V(2.4f, 0.01f, 1.6f)); }
            HallDoors(k, 64, 4.6f); var ad = Group("Arrivals doors", V(64, 0, 0.3f)); var ab2 = ad.AddComponent<BoxCollider>(); ab2.center = V(0, 1.4f, 0); ab2.size = V(4.6f, 2.8f, 0.6f); ArriveDoor = MakeThing(ad, "arrivedoor", Air.Exit, V(64, 0, 1.5f), 180); Sign(P(64, 3.75f, 0.42f), 0, Air.Exit, "#1F8A4C", 3, 0.6f);
            foreach (var (x, z) in new[] { (71f, 1.2f), (58.6f, 1.2f), (71f, 19.8f) }) { Planter(k, P(x, 0, z), 0.75f); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
            foreach (float z in new[] { 4.6f, 8.6f, 12.6f }) k.Box(ab.Accent2, P(64.9f, 0.007f, z), V(0.5f, 0.008f, 2.4f));
        }

        /// A baggage belt: a steel skirt with a rubber bumper round the moving plates, an island in the
        /// middle with a lit screen over it and the chute the bags come down.
        void Carousel(Kit k, Vector3 at, int n, string flight)
        {
            const float half = 2.7f, turn = 1.32f, y = 0.44f; float inner = turn - BagLoop.Wide / 2 - 0.03f, outer = turn + BagLoop.Wide / 2 + 0.03f; Vector3 Q(float x, float h, float z) => P(at.x + x, h, at.z + z);
            // Round the ends in 12 steps each; e.g. a wall of radius r from y0 to y1, or a flat ring between two radii.
            Vector3 Edge(float r, float h, int i) { int m = (i % 26 + 26) % 26; bool far = m < 13; float a = (far ? m : m - 13) * Mathf.PI / 12 + (far ? 0 : Mathf.PI); return Q(Mathf.Cos(a) * r, h, (far ? half : -half) + Mathf.Sin(a) * r); }
            void Skirt(Material m, float r0, float r1, float y0, float y1, bool outward) { for (int i = 0; i < 26; i++) { Vector3 a = Edge(r0, y0, i), b = Edge(r1, y1, i), c = Edge(r1, y1, i + 1), d = Edge(r0, y0, i + 1); float w = (d - a).magnitude * 0.5f, h = (y1 - y0) * 0.5f + Mathf.Abs(r1 - r0) * 0.5f; if (!outward) k.Quad(m, d, c, b, a, Vector2.zero, new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0)); else k.Quad(m, a, b, c, d, Vector2.zero, new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0)); } }
            Skirt(ab.Black, outer - 0.06f, outer - 0.06f, 0, 0.1f, true); Skirt(ab.Steel, outer, outer, 0.1f, y - 0.09f, true); Skirt(ab.Black, outer + 0.045f, outer + 0.045f, y - 0.1f, y + 0.01f, true); Skirt(ab.Black, outer + 0.045f, outer - 0.03f, y + 0.01f, y + 0.035f, true); Skirt(ab.Black, outer, outer + 0.045f, y - 0.11f, y - 0.1f, true);
            Skirt(ab.Glow, outer - 0.02f, outer - 0.02f, 0.085f, 0.105f, true); for (int i = 0; i < 26; i += 2) { var p = Edge(outer + 0.004f, 0.2f, i); k.Tube(ab.Rail, p, p + Vector3.up * 0.12f, 0.012f, 5, false); }
            // The island: a sloped steel collar up to a timber top with planting.
            Skirt(ab.Steel, inner, inner - 0.06f, y - 0.04f, y + 0.2f, true); Skirt(ab.Rail, inner - 0.06f, inner - 0.12f, y + 0.2f, y + 0.22f, true); Skirt(ab.Wood, inner - 0.12f, inner - 0.12f, y + 0.2f, y + 0.5f, true); Skirt(ab.Steel, inner - 0.12f, inner - 0.2f, y + 0.5f, y + 0.52f, true);
            var soil = Hue("#4B3B2E", 0.05f); for (int i = 0; i < 26; i++) k.Tri(soil, Q(0, y + 0.5f, 0), Edge(inner - 0.18f, y + 0.5f, i + 1), Edge(inner - 0.18f, y + 0.5f, i), Vector2.zero, Vector2.up, Vector2.right);
            for (int i = 0; i < 6; i++) Fronds(k, Q(i % 2 == 0 ? 0.16f : -0.16f, y + 0.49f, -half - 0.2f + i * 0.62f), 11, 0.22f, 0.42f, 0.62f + i % 3 * 0.1f, 0.036f, i * 5 + n);
            // The chute: a hooded belt coming down out of a hatch in the ceiling, side walls and rubber flaps.
            Vector3 top = Q(0, 4.6f, 3.9f), low = Q(0, y + 0.55f, 1.3f); var slope = Quaternion.LookRotation(low - top); float run = (low - top).magnitude; k.Box(ab.Black, (top + low) / 2, V(0.92f, 0.08f, run), slope, Vector2.one * 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(ab.Steel, (top + low) / 2 + slope * V(s * 0.5f, 0.16f, 0), V(0.06f, 0.42f, run), slope, Vector2.one * 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(ab.Rail, Vector3.Lerp(top, low, (i + 0.5f) / 9) + slope * V(0, 0.045f, 0), V(0.9f, 0.012f, 0.05f), slope, Vector2.one, true, true);
            k.Box(ab.Dark, Q(0, 5.1f, 4.1f), V(1.7f, 1.3f, 1.6f), 0, 0.5f, true, true); for (int i = 0; i < 7; i++) k.Box(ab.Black, Q(-0.42f + i * 0.14f, 4.75f, 3.29f), V(0.12f, 0.6f, 0.02f)); Luggage.Lay(k, Luggage.Kind.Shell, 5 + n, Vector3.Lerp(top, low, 0.62f) + slope * V(0, 0.07f, 0), 0);
            foreach (int s in new[] { -1, 1 }) k.Tube(ab.Steel, Q(s * 0.42f, y + 0.5f, 1.7f), Q(s * 0.42f, 1.5f, 1.95f), 0.035f, 8);
            // The screen: number and flight both ways, hung on two rods.
            var c0 = Q(0, 3.35f, -1.9f); k.Box(ab.Black, c0, V(3.5f, 0.86f, 0.24f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) { k.Box(ab.Screen, c0 + V(0, 0, s * 0.125f), V(3.36f, 0.74f, 0.01f)); k.Tube(ab.Steel, c0 + V(s * 1.4f, 0.4f, 0), c0 + V(s * 1.4f, 2.2f, 0), 0.025f, 6); Sign(c0 + V(0, 0.1f, s * 0.14f), s < 0 ? 180 : 0, flight, "#12304A", 3.2f, 0.44f); for (int i = 0; i < 3; i++) k.Box(i == 0 ? Shapes.Glow(Shapes.Hex("#58E08A")) : ab.Ink, c0 + V(-1.1f + i * 0.95f, -0.24f, s * 0.133f), V(0.7f, 0.06f, 0.005f)); }
            // An amber lamp that means bags are coming.
            k.Cyl(ab.Steel, Q(0, y + 0.52f, -3.0f), 0.05f, 0.5f, 10); k.Cyl(Shapes.Glow(Shapes.Hex("#FFB02E")), Q(0, y + 1.02f, -3.0f), 0.09f, 0.16f, 12);
            var loop = Group("Baggage belt " + (n + 1), at).AddComponent<BagLoop>(); loop.Set(this, P(at.x, y, at.z), half, turn, 0.42f, n == 0 ? 13 : 8, n * 11 + 4, ab.Snow);
            BlockRect(at.x - 1.9f, at.z - 4.5f, at.x + 1.9f, at.z + 4.5f);
        }

        // ---------- Security and passport control ----------

        void HallSecurity(Kit k)
        {
            float z = AirSecZ;
            // A timber and glass wall across the middle.
            foreach (var (x0, x1) in new[] { (0f, 18.4f), (21.6f, 23f), (45f, 58.6f) })
            {
                float mid = (x0 + x1) / 2, l = x1 - x0; k.Box(ab.Dark, P(mid, 1.3f, z), V(l, 2.6f, 0.12f)); for (float x = x0 + 0.12f; x < x1; x += 0.24f) foreach (int e in new[] { -1, 1 }) k.Box(ab.Wood, P(x, 1.35f, z + e * 0.09f), V(0.1f, 2.5f, 0.07f)); k.Box(ab.Stone, P(mid, 0.09f, z), V(l, 0.18f, 0.34f)); k.Box(ab.Steel, P(mid, 2.64f, z), V(l, 0.08f, 0.34f), 0, 0.5f, true, true);
            }
            WallX((int)z, 0, 72);      // the only ways past are the scanner, the passport desks and the exit
            for (int i = 0; i < 3; i++) LitPoster(k, P(49 + i * 3.2f, 0, z - 0.2f), 180, 2.2f, 30 + i); for (int i = 0; i < 3; i++) LitPoster(k, P(4 + i * 5, 0, z + 0.2f), 0, 2.2f, 40 + i);
            for (int i = 0; i < 3; i++)
            {
                float lx = 26 + i * 8, bx = lx - 2;
                // Roller beds in and out, the x-ray's hood between them with lead curtains, its screen on an arm.
                foreach (var (z0, z1) in new[] { (-3.2f, -0.95f), (0.95f, 3.2f) }) { k.Box(ab.Steel, P(bx, 0.74f, z + (z0 + z1) / 2), V(0.82f, 0.1f, z1 - z0)); for (float r = z0 + 0.08f; r < z1; r += 0.11f) k.Tube(ab.Rail, P(bx - 0.36f, 0.8f, z + r), P(bx + 0.36f, 0.8f, z + r), 0.03f, 6, false); foreach (float r in new[] { z0 + 0.15f, z1 - 0.15f }) foreach (int e in new[] { -1, 1 }) k.Box(ab.Steel, P(bx + e * 0.34f, 0.35f, z + r), V(0.06f, 0.7f, 0.06f)); }
                k.Block(ab.White, P(bx, 0, z), V(1.24f, 0.72f, 1.9f)); foreach (int e in new[] { -1, 1 }) k.Box(ab.White, P(bx + e * 0.5f, 1.05f, z), V(0.24f, 0.7f, 1.9f)); k.Box(ab.White, P(bx, 1.5f, z), V(1.24f, 0.24f, 1.9f), 0, 0.5f, true, true); k.Box(ab.Accent, P(bx + 0.63f, 1.1f, z), V(0.02f, 0.2f, 1.7f)); k.Box(ab.Accent, P(bx - 0.63f, 1.1f, z), V(0.02f, 0.2f, 1.7f));
                foreach (int e in new[] { -1, 1 }) for (int f = 0; f < 6; f++) k.Box(ab.Black, P(bx - 0.32f + f * 0.128f, 1.11f, z + e * 0.93f), V(0.115f, 0.54f, 0.015f), f % 2 * 6 - 3); k.Box(Shapes.Glow(Shapes.Hex("#FF5A3C")), P(bx, 1.68f, z - 0.8f), V(0.2f, 0.1f, 0.1f), 0, 0.5f);
                k.Tube(ab.Steel, P(bx + 0.4f, 1.6f, z + 0.5f), P(bx + 0.4f, 1.95f, z + 0.5f), 0.03f, 6); k.Box(ab.Black, P(bx + 0.4f, 2.08f, z + 0.5f), V(0.62f, 0.4f, 0.04f), 25, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#3E8FA8")), P(bx + 0.41f, 2.08f, z + 0.53f), V(0.56f, 0.34f, 0.01f), 25);
                for (int b = 0; b < 7; b++) k.Box(Hue("#6E7681", 0.3f), P(bx - 0.95f, 0.1f + b * 0.09f, z - 3.0f), V(0.56f, 0.07f, 0.42f)); k.Box(ab.Steel, P(bx - 0.95f, 0.03f, z - 3.0f), V(0.62f, 0.05f, 0.5f));
                // The body scanner: a glass drum with a lit floor and footprints.
                for (int a = 0; a < 16; a++) if (a != 4 && a != 3 && a != 5 && a != 11 && a != 12 && a != 13) { float t = a * 22.5f * Mathf.Deg2Rad; k.Box(a % 2 == 0 ? ab.White : ab.Glass, P(lx + Mathf.Cos(t) * 0.82f, 1.15f, z + Mathf.Sin(t) * 0.82f), V(0.05f, 2.2f, 0.33f), 90 - a * 22.5f + 90); }
                k.Cyl(ab.White, P(lx, 2.25f, z), 0.92f, 0.26f, 24); k.Disc(ab.Cool, P(lx, 0.02f, z), 0.72f, 24); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), P(lx, 2.38f, z - 0.93f), V(0.5f, 0.1f, 0.03f)); foreach (int e in new[] { -1, 1 }) k.Box(Hue("#F2C230"), P(lx + e * 0.16f, 0.03f, z), V(0.1f, 0.01f, 0.27f), e * 8);
                Queue(k, lx - 1.4f, z - 5.2f, 2, 2.8f, 3, ab.Accent);
                Stander("tsa" + i, i % 2 == 0 ? "Worker_Female" : "Casual2_Male", i * 7 + 3, V(lx + 1.5f, 0, z + 1.4f), 200, i == 1 ? Gesture.Kind.Clipboard : Gesture.Kind.None);
                for (int c = -2; c <= 2; c++) Grid.Block(new Vector2Int((int)(O.x + lx) + c, (int)(O.z + z)));
            }
            // Glass between the lanes: the scanners are the way through.
            foreach (var (x0, x1) in new[] { (26.95f, 31.35f), (34.95f, 39.35f), (42.95f, 44.85f) })
            {
                float l = x1 - x0; k.Box(ab.Glass, P((x0 + x1) / 2, 0.72f, z), V(l, 1.1f, 0.03f)); k.Box(ab.Steel, P((x0 + x1) / 2, 1.3f, z), V(l, 0.06f, 0.08f), 0, 0.5f, true, true); k.Box(ab.Steel, P((x0 + x1) / 2, 0.09f, z), V(l, 0.18f, 0.1f)); int n = Mathf.Max(1, Mathf.RoundToInt(l / 1.5f)); for (int i = 0; i <= n; i++) k.Box(ab.Steel, P(Mathf.Lerp(x0, x1, i / (float)n), 0.66f, z), V(0.07f, 1.32f, 0.1f), 0, 0.5f, true, true);
            }
            Motion.Trays(this);
            var sg = Group("Security", V(34, 0, z)); var sb = sg.AddComponent<BoxCollider>(); sb.center = V(0, 1.1f, 0); sb.size = V(20, 2.2f, 1.2f); Security = MakeThing(sg, "security", Air.Security, V(34, 0, z - 2.2f), 0);
            k.Box(ab.Dark, P(34, 3.35f, z), V(22.4f, 0.9f, 0.3f), 0, 0.5f, true, true); foreach (float x in new[] { 23f, 45f }) k.Box(ab.Dark, P(x, 1.9f, z), V(0.3f, 3.8f, 0.3f)); foreach (float y in new[] { 2.87f, 3.83f }) k.Box(ab.Glow, P(34, y, z - 0.12f), V(22, 0.03f, 0.1f), 0, 0.5f, true, true);
            Sign(P(34, 3.35f, z - 0.17f), 180, Air.Security + "  ·  " + Air.Gates + " A1-A6", Air.Accent, 10, 0.74f); Sign(P(34, 3.35f, z + 0.17f), 0, Air.Exit + "  ·  " + Air.Baggage, Air.Accent, 10, 0.74f);
            // The way back out to check-in.
            var back = Group("Back to check-in", V(20, 0, z + 0.1f)); var bb = back.AddComponent<BoxCollider>(); bb.center = V(0, 1.2f, 0); bb.size = V(3.2f, 2.4f, 0.6f); k.Box(ab.Black, P(20, 1.2f, z), V(3.0f, 2.4f, 0.08f)); foreach (float x in new[] { -1.55f, 0, 1.55f }) k.Box(ab.Steel, P(20 + x, 1.25f, z), V(0.09f, 2.5f, 0.2f)); k.Box(ab.Steel, P(20, 2.55f, z), V(3.2f, 0.14f, 0.24f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#B8322A")), P(20, 1.5f, z - 0.05f), V(0.5f, 0.12f, 0.01f)); Sign(P(20, 2.95f, z + 0.12f), 0, Air.Exit, "#1F8A4C", 1.8f, 0.5f);
            BackToCheckIn = MakeThing(back, "backcheckin", "Exit to check-in", V(20, 0, z + 1.6f), 180);

            // Passport control: glass booths with an officer in each, gates between them, a lit canopy.
            for (int i = 0; i < 4; i++)
            {
                float x = 60 + i * 3.2f; var at = P(x, 0, z); k.Block(ab.Wood, at, V(1.7f, 1.05f, 1.5f)); k.Box(ab.White, at + V(0, 1.08f, 0.2f), V(1.86f, 0.06f, 1.3f), 0, 0.5f, true, true); k.Box(ab.Accent, at + V(0, 0.6f, 0.76f), V(1.5f, 0.6f, 0.02f));
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(ab.Steel, at + V(a * 0.84f, 1.75f, b * 0.74f), V(0.06f, 1.35f, 0.06f)); foreach (int a in new[] { -1, 1 }) k.Box(ab.Steel, at + V(a * 0.84f, 1.5f, 0), V(0.03f, 0.03f, 1.45f)); k.Box(ab.Dark, at + V(0, 2.5f, 0), V(2.0f, 0.18f, 1.8f), 0, 0.5f, true, true); k.Box(ab.Glow, at + V(0, 2.4f, 0), V(1.6f, 0.02f, 1.3f), 0, 0.5f, false, true);
                k.Box(ab.Black, at + V(-0.4f, 1.32f, 0.1f), V(0.46f, 0.3f, 0.03f), 200, 0.5f, true, true); k.Block(ab.Black, at + V(0.45f, 1.11f, 0.45f), V(0.26f, 0.1f, 0.2f)); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), at + V(0.45f, 1.22f, 0.45f), V(0.16f, 0.01f, 0.12f));
                k.Box(ab.Black, at + V(0, 2.82f, 0.7f), V(1.0f, 0.4f, 0.08f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex(i == 3 ? "#E5484D" : "#3DDC97")), at + V(0.28f, 2.82f, 0.745f), V(0.24f, 0.24f, 0.01f)); Sign(at + V(-0.2f, 2.82f, 0.75f), 0, (i + 1).ToString(), "#15181D", 0.36f, 0.34f);
                if (i > 0) { float g = x - 1.6f; foreach (int e in new[] { -1, 1 }) { k.Block(ab.Steel, P(g + e * 0.56f, 0, z), V(0.22f, 1.0f, 1.3f)); k.Box(ab.Glass, P(g + e * 0.24f, 0.8f, z), V(0.42f, 0.8f, 0.04f)); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), P(g + e * 0.56f, 1.01f, z + 0.4f), V(0.1f, 0.01f, 0.2f)); } }
                Stander("passport" + i, i % 2 == 0 ? "Suit_Male" : "Suit_Female", i * 5 + 4, V(x, 0, z - 1.15f), 0, i % 2 == 0 ? Gesture.Kind.Write : Gesture.Kind.Type, P(x - 0.2f, 1.14f, z - 0.35f));
            }
            var pg = Group("Passport control", V(65, 0, z)); var pb = pg.AddComponent<BoxCollider>(); pb.center = V(0, 1.1f, 0.3f); pb.size = V(12, 2.2f, 1.8f); Passport = MakeThing(pg, "passport", Air.Passport, V(65, 0, z + 2.0f), 180);
            HungSign(k, 65, z + 1.0f, 3.55f, Air.Passport + "  ·  " + Air.Arrivals, Air.Accent, 9, true); k.Box(Hue("#F2C230"), P(65, 0.008f, z + 1.35f), V(12, 0.01f, 0.1f));
        }

        // ---------- The gates ----------

        void HallGates(Kit k)
        {
            var carpet = Look.Carpet(ab.Snow ? "#41566E" : "#8A4B33"); Look.Ground(root, new Rect(O.x + 0.6f, O.z + 34.4f, 70.8f, 13.2f), 0.02f, carpet, "Gate carpet"); k.Box(ab.Steel, P(36, 0.022f, 34.4f), V(70.8f, 0.01f, 0.06f));
            for (int g = 0; g < 6; g++)
            {
                float gx = GateX(g), dx = gx + 2.4f; var wall = AirHallD - 0.2f; string gate = "A" + (g + 1);
                for (int row = 0; row < 3; row++) { BeamSeats(k, P(gx - 0.5f, 0, 36.5f + row * 1.8f), 5, 180); for (int x = -3; x < 3; x++) Grid.Block(HouseGrid.ToCell(P(gx + x, 0, 36.5f + row * 1.8f))); }
                // The door to the bridge in a lit portal, a glass gate in front of it.
                k.Box(ab.Accent, P(dx + 1.6f, 1.75f, wall - 0.1f), V(3.4f, 3.5f, 0.5f), 0, 0.5f, true, true); k.Box(ab.Black, P(dx + 1.6f, 1.3f, wall - 0.36f), V(2.2f, 2.6f, 0.06f)); k.Box(ab.Steel, P(dx + 1.6f, 1.3f, wall - 0.4f), V(0.06f, 2.6f, 0.05f)); foreach (int e in new[] { -1, 1 }) { k.Box(ab.Glow, P(dx + 1.6f + e * 1.22f, 1.35f, wall - 0.37f), V(0.05f, 2.7f, 0.04f)); k.Box(ab.Glass, P(dx + 1.6f + e * 0.5f, 1.4f, wall - 0.4f), V(0.7f, 1.6f, 0.02f)); } k.Box(ab.Glow, P(dx + 1.6f, 2.72f, wall - 0.37f), V(2.5f, 0.05f, 0.04f));
                Sign(P(dx + 1.6f, 3.12f, wall - 0.38f), 180, gate, Air.Accent, 1.1f, 0.62f);
                // Podium: timber with a lit edge, two monitors, a reader for boarding passes, the flight on a screen behind.
                var at = P(dx - 0.6f, 0, 43.2f); k.Block(ab.Wood, at, V(1.9f, 1.05f, 0.7f)); k.Box(ab.Accent, at + V(0, 0.55f, -0.36f), V(1.7f, 0.7f, 0.03f)); k.Box(ab.Glow, at + V(0, 0.95f, -0.37f), V(1.7f, 0.025f, 0.03f)); k.Box(ab.White, at + V(0, 1.08f, 0), V(2.1f, 0.06f, 0.88f), 0, 0.5f, true, true);
                foreach (float mx in new[] { -0.55f, 0.35f }) { k.Box(ab.Black, at + V(mx, 1.36f, 0), V(0.5f, 0.32f, 0.03f), 0, 0.5f, true, true); k.Box(ab.Black, at + V(mx, 1.17f, 0), V(0.05f, 0.14f, 0.04f)); k.Box(ab.Cool, at + V(mx, 1.36f, 0.02f), V(0.46f, 0.28f, 0.01f)); } k.Cyl(ab.Steel, at + V(1.5f, 0, -0.1f), 0.05f, 1.0f, 8); k.Box(ab.Black, at + V(1.5f, 1.06f, -0.1f), V(0.3f, 0.12f, 0.34f), Quaternion.Euler(-18, 0, 0), Vector2.one, true, true); k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), at + V(1.5f, 1.13f, -0.12f), V(0.18f, 0.01f, 0.2f), Quaternion.Euler(-18, 0, 0), Vector2.one, true, true);
                foreach (int e in new[] { -1, 1 }) k.Box(ab.Steel, at + V(e * 1.05f, 1.45f, 1.5f), V(0.06f, 2.9f, 0.06f)); k.Box(ab.Black, at + V(0, 2.5f, 1.5f), V(2.3f, 1.1f, 0.1f), 0, 0.5f, true, true); k.Box(ab.Screen, at + V(0, 2.5f, 1.44f), V(2.16f, 0.96f, 0.01f)); Sign(at + V(-0.76f, 2.72f, 1.43f), 180, gate, Air.Accent2, 0.5f, 0.38f); for (int r = 0; r < 4; r++) k.Box(r == 0 ? Shapes.Glow(Shapes.Hex("#F2C230")) : ab.Ink, at + V(r == 0 ? 0.25f : -0.1f, 2.8f - r * 0.21f, 1.43f), V(r == 0 ? 1.2f : 1.7f - r * 0.25f, 0.08f, 0.005f));
                // Its other side greets whoever comes off the plane: the gate, and the way to the bags.
                k.Box(ab.Accent, at + V(0, 2.5f, 1.56f), V(2.16f, 0.96f, 0.01f)); Sign(at + V(0, 2.71f, 1.57f), 0, gate, Air.Accent, 0.9f, 0.42f); Sign(at + V(0, 2.27f, 1.57f), 0, Air.Baggage, Air.Accent, 2, 0.36f);
                foreach (float cx in new[] { -1.2f, -0.2f, 0.4f }) Grid.Block(HouseGrid.ToCell(at + V(cx, 0, 0)));
                var pod = Group("Gate " + (g + 1), V(dx - 0.6f, 0, 43.2f)); var pb = pod.AddComponent<BoxCollider>(); pb.center = V(0, 1.3f, 0.6f); pb.size = V(2.4f, 2.8f, 2.2f); GatePods.Add(MakeThing(pod, "gate" + g, "Gate " + gate, V(dx - 0.4f, 0, 41.7f), 0));
                if (g % 2 == 1) { Stander("gateagent" + g, g % 4 == 1 ? "Suit_Female" : "Suit_Male", g * 4 + 1, V(dx - 0.9f, 0, 44.2f), 180, Gesture.Kind.Type, at + V(-0.3f, 1.14f, 0.2f)); Queue(k, dx + 0.9f, 41.4f, 2, 1.5f, 2, ab.Accent); }
                if (g < 5) { float t = gx + 6; k.Block(ab.Black, P(t, 0, 47.1f), V(1.6f, 0.4f, 0.5f)); k.Box(ab.Wood, P(t, 0.43f, 47.1f), V(1.8f, 0.07f, 0.62f), 0, 0.5f, true, true); }
            }
            // Bins, plants and a charging table between the gates.
            foreach (float x in new[] { 12.8f, 24.8f, 48.8f, 60.8f }) { var b = P(x, 0, 35.6f); for (int i = 0; i < 3; i++) { k.Block(ab.Steel, b + V(i * 0.5f, 0, 0), V(0.46f, 0.95f, 0.46f)); k.Box(Hue(new[] { "#2B5D8A", "#3F6B4A", "#5B6069" }[i]), b + V(i * 0.5f, 0.98f, 0), V(0.46f, 0.06f, 0.46f), 0, 0.5f, true, true); k.Box(ab.Black, b + V(i * 0.5f, 0.8f, -0.235f), V(0.3f, 0.12f, 0.01f)); } BlockRect(x - 0.3f, 35.2f, x + 1.4f, 36); }
            foreach (float x in new[] { 30.4f, 42.4f }) { Planter(k, P(x, 0, 35.4f), 0.95f); Grid.Block(HouseGrid.ToCell(P(x, 0, 35.4f))); }
            Board(P(36, 4.25f, 34.6f), 0, Air.Departures, 9, 1.9f); Board(P(36, 4.25f, 24.2f), 180, Air.Departures, 9, 1.9f); foreach (float z in new[] { 34.5f, 24.3f }) foreach (float x in new[] { 32.4f, 39.6f }) k.Tube(ab.Steel, P(x, 5.1f, z), P(x, 5.6f, z), 0.03f, 6);
            foreach (var (x, a) in new[] { (13f, "A1  A2"), (57.8f, "A5  A6") }) HungSign(k, x, 24.6f, 3.9f, a, Air.Accent, 2.6f, true);
        }

        /// What the shops are called here, and their colors.
        (string name, string color, string back) AwayShop(string kind)
        {
            bool snow = ab.Snow;
            return kind switch
            {
                "lounge" => (Air.Lounge.ToUpper(), snow ? "#24405F" : "#5B2333", snow ? "#2B3A4A" : "#3A2A24"), "duty" => (Air.Duty.ToUpper(), snow ? "#1D3F8A" : "#0F6E66", "#E8E4DC"), "maple" => (snow ? "NORRBOD" : "BOTTEGA AURELIA", snow ? "#A5372C" : "#B4573A", snow ? "#D9DEE0" : "#EAD9B8"),
                "burger" => (Air.Food.ToUpper(), snow ? "#D9A441" : "#8E2F24", snow ? "#E3E7E8" : "#E9DCC2"), "coffee" => (Air.Coffee.ToUpper(), snow ? "#3F5B4C" : "#7A4E33", snow ? "#C9D3CC" : "#D9B98E"), "bar" => (Air.Bar.ToUpper(), snow ? "#1F3A4A" : "#C8573A", snow ? "#26343F" : "#4A2A22"),
                _ => (snow ? "TIDNINGAR & BÖCKER" : "EDICOLA", snow ? "#C8372D" : "#1F5B4A", snow ? "#8E7355" : "#6B4A35"),
            };
        }

        /// The back of a shop, facing the gates: timber fins and two lit posters.
        void ShopBack(Kit k, float x0, float x1)
        {
            float mid = (x0 + x1) / 2; k.Box(ab.Dark, P(mid, 1.9f, 32.06f), V(x1 - x0, 3.8f, 0.12f)); for (float x = x0 + 0.12f; x < x1; x += 0.24f) k.Box(ab.Wood, P(x, 1.9f, 32.15f), V(0.1f, 3.7f, 0.08f)); k.Box(ab.Stone, P(mid, 0.1f, 32.18f), V(x1 - x0, 0.2f, 0.16f)); k.Box(ab.Dark, P(mid, 3.86f, 28.6f), V(x1 - x0 + 0.1f, 0.1f, 7.2f), 0, 0.5f, true, true);
            foreach (float x in new[] { mid - (x1 - x0) / 4, mid + (x1 - x0) / 4 }) LitPoster(k, P(x, 0, 32.24f), 0, 2.4f, (int)(x * 3));
        }

        // ---------- People ----------

        void HallPeople()
        {
            string[] folk = { "Casual2_Female", "Suit_Male", "Casual_Male", "Casual3_Female", "Suit_Female", "Casual2_Male", "OldClassy_Female", "Casual_Bald" };
            void With(Vector3 at, float yaw, int n, bool out1 = true) { var k = new Kit(); var turn = Quaternion.Euler(0, yaw, 0); Luggage.Add(k, Luggage.Pick(n, false), n, P(at.x, 0, at.z) + turn * V(0.42f, 0, -0.1f), turn * Quaternion.Euler(0, 180, 0), out1); if (n % 3 == 0) Luggage.Add(k, Luggage.Kind.Backpack, n, P(at.x, 0, at.z) + turn * V(-0.45f, 0, 0.05f), turn); k.Build(root, "Their bags", true, true); }
            // Round the belts: watching, chatting, on the phone, one reaching for a case.
            int c = 0;
            foreach (var (x, z, yaw, act) in new[]
            {
                (59.3f, 6.2f, 90f, Gesture.Kind.None), (59.2f, 9.6f, 90f, Gesture.Kind.Text), (59.3f, 11.6f, 100f, Gesture.Kind.Arms), (64.3f, 5.4f, 270f, Gesture.Kind.Call), (64.2f, 11.4f, 262f, Gesture.Kind.None),
                (65.8f, 7.2f, 90f, Gesture.Kind.Text), (65.9f, 10.4f, 84f, Gesture.Kind.None), (70.6f, 6.6f, 270f, Gesture.Kind.Point), (70.7f, 9.2f, 276f, Gesture.Kind.Talk), (61.2f, 14.1f, 180f, Gesture.Kind.None), (68.6f, 14.0f, 184f, Gesture.Kind.Arms),
            }) { Stander("claim" + c, folk[c * 3 % 8], c * 7 + 5, V(x, 0, z), yaw, act); if (c % 3 != 1) With(V(x, 0, z), yaw, c + 1, false); c++; }
            Stander("lostclerk", "Worker_Female", 31, V(59.6f, 0, 19.3f), 180, Gesture.Kind.Type, P(59.4f, 1.12f, 18.6f)); Stander("customs", "Casual2_Male", 44, V(67.8f, 0, 4.4f), 250, Gesture.Kind.Arms); Stander("driver", "Suit_Male", 17, V(60.2f, 0, 2.6f), 60, Gesture.Kind.Clipboard);
            // In line at the desks and the scanners.
            for (int a = 0; a < 3; a++) for (int i = 0; i < 3; i++) { float x = DeskX[a] + 0.9f + i * 1.5f, z = i == 0 ? 8.7f : 7.1f; if (a > 0 && i > 1) continue; Stander("liner" + a + i, folk[(a * 3 + i) % 8], a * 9 + i * 4, V(x, 0, z), i == 0 ? 0 : 270, i == 1 ? Gesture.Kind.Text : i == 2 ? Gesture.Kind.Talk : Gesture.Kind.None); With(V(x, 0, z), i == 0 ? 0 : 270, a * 3 + i); }
            Stander("info", "Suit_Female", 23, V(46, 0, 5.2f), 180, Gesture.Kind.None); Stander("asking", "OldClassy_Male", 12, V(46.2f, 0, 1.9f), 0, Gesture.Kind.Point); Stander("kiosker", "Casual_Male", 9, V(10.6f, 0, 4.3f), 0, Gesture.Kind.Type, P(10.6f, 1.3f, 5.1f));
            // Seated at the front and the gates.
            for (int i = 0; i < 5; i++) Motion.Stay(P(new[] { 20.6f, 22.7f, 26.2f, 31.1f, 51.7f }[i], 0, 2.2f), 0, folk[(i * 3 + 1) % 8], i * 4 + 2, true, 0.45f);
            for (int g = 0; g < 6; g++) for (int s = 0; s < (g % 2 == 1 ? 4 : 2); s++) { int seat = (g * 2 + s * 3) % 5, row = s % 3; Motion.Stay(P(GateX(g) - 0.5f + (seat - 2) * 0.7f, 0, 36.5f + row * 1.8f), 180, folk[(g * 3 + s) % 8], g * 5 + s, true, 0.45f); if (s == 0) With(V(GateX(g) - 0.5f + (seat - 2) * 0.7f, 0, 35.6f + row * 1.8f), 180, g + 2, false); }
            // One flight is boarding.
            for (int i = 0; i < 4; i++) Motion.Stay(P(GateX(3) + 3.9f + Mathf.Sin(i * 1.7f) * 0.1f, 0, 45.2f - i * 1.0f), i * 17 % 20 - 10, folk[(i * 5 + 2) % 8], i * 6 + 1);
            var lanes = new[] { (V(19, 0, 3.6f), V(54, 0, 5.4f)), (V(34.4f, 0, 3), V(34.4f, 0, 17)), (V(18, 0, 16.8f), V(54, 0, 16.8f)), (V(6, 0, 23.8f), V(56, 0, 24)), (V(35.2f, 0, 26), V(35.2f, 0, 45)), (V(66, 0, 33.9f), V(5, 0, 33.9f)), (V(13, 0, 25), V(13, 0, 42)), (V(64.9f, 0, 16), V(64.9f, 0, 3.4f)) };
            for (int i = 0; i < lanes.Length; i++) Motion.Walker(O + lanes[i].Item1, O + lanes[i].Item2, folk[(i * 3 + 2) % 8], i * 5 + 2, i * 0.37f % 1, i % 4 != 3);
        }

        // ---------- Pieces ----------

        /// Sliding doors in the front wall at x: four glass leaves in a steel frame, a mat inside.
        void HallDoors(Kit k, float x, float w)
        {
            var pane = Hue("#3A4B5A", 0.95f); k.Box(ab.Dark, P(x, 3.06f, 0), V(w + 0.8f, 0.36f, 0.7f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(ab.Dark, P(x + e * (w / 2 + 0.25f), 1.45f, 0), V(0.3f, 2.9f, 0.7f)); k.Box(ab.Glow, P(x, 2.86f, 0.2f), V(w, 0.03f, 0.1f), 0, 0.5f, true, true);
            for (int i = 0; i < 4; i++) { float px = x + (i - 1.5f) * w / 4; k.Box(pane, P(px, 1.42f, 0), V(w / 4 - 0.1f, 2.7f, 0.04f)); foreach (int e in new[] { -1, 1 }) k.Box(ab.Steel, P(px + e * (w / 8 - 0.03f), 1.42f, 0), V(0.06f, 2.8f, 0.09f)); k.Box(ab.White, P(px, 1.35f, 0.025f), V(w / 4 - 0.2f, 0.05f, 0.01f)); }
            k.Box(Hue("#33373D", 0.05f), P(x, 0.01f, 1.0f), V(w, 0.015f, 1.4f)); for (int i = 0; i < 12; i++) k.Box(ab.Steel, P(x, 0.018f, 0.4f + i * 0.11f), V(w - 0.1f, 0.004f, 0.012f));
        }

        /// A sign on two rods from the ceiling. both: it reads from either side.
        void HungSign(Kit k, float x, float z, float y, string text, string hex, float w, bool both = false)
        {
            k.Box(ab.Black, P(x, y, z), V(w + 0.12f, 0.62f, 0.12f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(ab.Steel, P(x + e * (w / 2 - 0.3f), y + 0.3f, z), P(x + e * (w / 2 - 0.3f), 5.6f, z), 0.02f, 6);
            Sign(P(x, y, z - 0.075f), 180, text, hex, w, 0.5f); if (both) Sign(P(x, y, z + 0.075f), 0, text, hex, w, 0.5f); else k.Box(Hue(hex), P(x, y, z + 0.065f), V(w, 0.5f, 0.01f));
        }

        /// Airport seats on a beam: n padded shells, armrests between them. Facing 0 looks along +z.
        void BeamSeats(Kit k, Vector3 mid, int n, float yaw)
        {
            var rot = Quaternion.Euler(0, yaw, 0); const float pitch = 0.7f; var one = Vector2.one * 0.5f; Vector3 Q(float x, float y, float z) => mid + rot * V(x, y, z);
            k.Box(ab.Black, Q(0, 0.32f, 0), V(n * pitch, 0.07f, 0.09f), rot, one, true, true); foreach (int e in new[] { -1, 1 }) { float x = e * (n * pitch / 2 - 0.5f); k.Box(ab.Steel, Q(x, 0.16f, 0), V(0.07f, 0.3f, 0.07f), rot, one); k.Box(ab.Steel, Q(x, 0.025f, 0), V(0.08f, 0.05f, 0.62f), rot, one); }
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * pitch; k.Box(ab.Seat, Q(x, 0.41f, 0.02f), V(0.58f, 0.09f, 0.52f), rot * Quaternion.Euler(-4, 0, 0), one, true, true); k.Box(ab.Seat, Q(x, 0.72f, -0.29f), V(0.58f, 0.58f, 0.07f), rot * Quaternion.Euler(-12, 0, 0), one, true, true); k.Box(ab.Black, Q(x, 0.7f, -0.335f), V(0.6f, 0.6f, 0.02f), rot * Quaternion.Euler(-12, 0, 0), one, true, true);
            }
            for (int i = 0; i <= n; i++) { float x = (i - n / 2f) * pitch; k.Box(ab.Black, Q(x, 0.63f, 0), V(0.06f, 0.035f, 0.44f), rot, one, true, true); foreach (float z in new[] { -0.19f, 0.19f }) k.Box(ab.Steel, Q(x, 0.47f, z), V(0.03f, 0.3f, 0.03f), rot, one); }
        }

        /// Posts with belts strung between them: 'n' posts along x every 'gap', 'rows' deep.
        void Queue(Kit k, float x0, float z0, int n, float gap, int rows, Material strap)
        {
            for (int r = 0; r < rows; r++) for (int i = 0; i < n; i++)
            {
                var at = P(x0 + i * gap, 0, z0 + r * 1.6f); k.Cyl(ab.Black, at, 0.17f, 0.03f, 16); k.Cyl(ab.Steel, at, 0.032f, 0.96f, 10); k.Cyl(ab.Black, at + V(0, 0.9f, 0), 0.042f, 0.09f, 10);
                if (rows == 3) { if (r < rows - 1) k.Box(strap, at + V(0, 0.93f, 0.8f), V(0.012f, 0.05f, 1.6f), 0, 0.5f, true, true); }
                else if (i < n - 1) k.Box(strap, at + V(gap / 2, 0.93f, 0), V(gap, 0.05f, 0.012f), 0, 0.5f, true, true);
            }
        }

        /// A poster in a lit frame, against a wall behind it.
        void LitPoster(Kit k, Vector3 foot, float yaw, float h, int seed)
        {
            var rot = Quaternion.Euler(0, yaw, 0); float w = h * 0.62f, y = 0.55f + h / 2; var one = Vector2.one * 0.5f; var outw = rot * Vector3.forward; k.Box(ab.Black, foot + Vector3.up * y, V(w + 0.14f, h + 0.14f, 0.12f), rot, one, true, true);
            Picture(k, foot + Vector3.up * 0.55f - rot * Vector3.right * (w / 2) + outw * 0.065f, rot * Vector3.right, w, h, outw, seed, true);
        }

        void Mural(Kit k, Vector3 corner, Vector3 along, float w, float h, Vector3 facing, int seed)
        {
            var mid = corner + along * w / 2 + Vector3.up * h / 2; var rot = Quaternion.LookRotation(facing);
            foreach (int e in new[] { -1, 1 }) { k.Box(ab.Dark, mid + Vector3.up * e * (h / 2 + 0.02f) + facing * 0.07f, V(w + 0.2f, 0.1f, 0.14f), rot, Vector2.one * 0.5f, true, true); k.Box(ab.Dark, mid + along * e * (w / 2 + 0.04f) + facing * 0.07f, V(0.1f, h + 0.1f, 0.14f), rot, Vector2.one * 0.5f, true, true); }
            Picture(k, corner + facing * 0.03f, along, w, h, facing, seed, false);
        }

        /// A picture of the country made of cut paper shapes, layer over layer: fjord, islands, red cottages and
        /// spruces up north; sea, sun, a painted village and cypresses down south. lit: printed on a light box.
        void Picture(Kit k, Vector3 corner, Vector3 along, float w, float h, Vector3 facing, int seed, bool lit)
        {
            var rng = new System.Random(seed * 17 + 3); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); int layer = 0;
            Material C(string hex) => lit ? Shapes.Glow(Shapes.Hex(hex) * 0.86f) : Hue(hex, 0.15f);
            Vector3 At(Vector2 p) => corner + along * Mathf.Clamp(p.x, 0, w) + Vector3.up * Mathf.Clamp(p.y, 0, h) + facing * (0.001f * layer + 0.0015f);
            void Tri(Material m, Vector2 a, Vector2 b, Vector2 c) { Vector3 x = At(a), y = At(b), z = At(c); if (Vector3.Dot(Vector3.Cross(y - x, z - x), facing) < 0) (y, z) = (z, y); if (Vector3.Cross(y - x, z - x).sqrMagnitude > 1e-9f) k.Tri(m, x, y, z, Vector2.zero, Vector2.up, Vector2.right); }
            void Bar(Material m, float x0, float y0, float x1, float y1) { Tri(m, new Vector2(x0, y0), new Vector2(x0, y1), new Vector2(x1, y1)); Tri(m, new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, y0)); }
            void Hill(string hex, float foot, float top, float wave, float rough) { layer++; var m = C(hex); int n = Mathf.CeilToInt(w / (rough > 0 ? 0.22f : 0.3f)); float s = R(0, 9); float Y(int i) => foot + (top - foot) * (0.6f + 0.28f * Mathf.Sin(i * wave + s) + 0.12f * Mathf.Sin(i * wave * 2.7f + s * 2)) + rough * (i * 7 % 3); for (int i = 0; i < n; i++) { float a = w * i / n, b = w * (i + 1) / n; Tri(m, new Vector2(a, 0), new Vector2(a, Y(i)), new Vector2(b, Y(i + 1))); Tri(m, new Vector2(a, 0), new Vector2(b, Y(i + 1)), new Vector2(b, 0)); } }
            void Round(string hex, float x, float y, float r) { layer++; var m = C(hex); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Tri(m, new Vector2(x, y), new Vector2(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r), new Vector2(x + Mathf.Cos(b) * r, y + Mathf.Sin(b) * r)); } }
            void House(string wall, string roof, float x, float y, float s, bool flat) { layer++; Bar(C(wall), x, y, x + s, y + s * (flat ? 1.5f : 0.7f)); layer++; if (flat) Bar(C(roof), x - s * 0.06f, y + s * 1.5f, x + s * 1.06f, y + s * 1.62f); else Tri(C(roof), new Vector2(x - s * 0.1f, y + s * 0.7f), new Vector2(x + s * 0.5f, y + s * 1.2f), new Vector2(x + s * 1.1f, y + s * 0.7f)); var pane = C(flat ? "#5B6B62" : "#F7F3E6"); for (int i = 0; i < 2; i++) for (int r = 0; r < (flat ? 3 : 1); r++) Bar(pane, x + s * (0.18f + i * 0.42f), y + s * (0.25f + r * 0.42f), x + s * (0.38f + i * 0.42f), y + s * (0.5f + r * 0.42f)); }
            void Spruce(string hex, float x, float y, float t) { layer++; var m = C(hex); for (int i = 0; i < 4; i++) Tri(m, new Vector2(x - t * (0.24f - i * 0.045f), y + t * (0.08f + i * 0.21f)), new Vector2(x, y + t * (0.46f + i * 0.18f)), new Vector2(x + t * (0.24f - i * 0.045f), y + t * (0.08f + i * 0.21f))); Bar(m, x - t * 0.02f, y, x + t * 0.02f, y + t * 0.1f); }
            void Cypress(string hex, float x, float y, float t) { layer++; var m = C(hex); Tri(m, new Vector2(x, y), new Vector2(x - t * 0.1f, y + t * 0.35f), new Vector2(x + t * 0.1f, y + t * 0.35f)); Tri(m, new Vector2(x - t * 0.1f, y + t * 0.35f), new Vector2(x, y + t), new Vector2(x + t * 0.1f, y + t * 0.35f)); }
            string[] sky = ab.Snow ? seed % 2 == 0 ? new[] { "#F3C7A0", "#E9A9A0", "#B08DB0", "#6B7FB2", "#3E5C92" } : new[] { "#BFE0E6", "#9FCBDD", "#7FB4D2", "#5E98C2", "#437DAE" } : seed % 2 == 0 ? new[] { "#FBE3B0", "#F8C98E", "#F2A77C", "#DE8A86", "#A97AA0" } : new[] { "#E8F1EA", "#C6E2E6", "#9FD0E0", "#76B7D6", "#4F97C4" };
            for (int i = 0; i < 5; i++) { layer = 0; Bar(C(sky[i]), 0, h * i / 5, w, h * (i + 1) / 5); }
            float unit = Mathf.Min(h, w);
            if (ab.Snow)
            {
                if (seed % 2 == 0) for (int b = 0; b < 3; b++) { layer++; var m = C(new[] { "#7FE0B4", "#A8EBC8", "#6FC9C4" }[b]); int n = Mathf.CeilToInt(w * 3); float Y(float x) => h * (0.72f + b * 0.07f) + Mathf.Sin(x * (1.1f + b * 0.3f) + b) * h * 0.07f; for (int i = 0; i < n; i++) { float a = w * i / n, c = w * (i + 0.72f) / n; Tri(m, new Vector2(a, Y(a)), new Vector2(a, Y(a) + h * 0.09f), new Vector2(c, Y(c))); } } else Round("#FFF4CF", w * 0.7f, h * 0.78f, unit * 0.09f);
                Hill("#8FA7C2", 0, h * 0.62f, 0.5f, 0.02f); Hill("#5E7F92", 0, h * 0.48f, 0.7f, 0.02f); layer++; Bar(C("#4C7FA3"), 0, 0, w, h * 0.3f); layer++; for (int i = 0; i < w * 5; i++) { float x = R(0, w), y = R(0.02f, h * 0.28f); Bar(C("#8FB8CC"), x, y, x + R(0.1f, 0.35f), y + 0.012f); }
                for (int i = 0; i < Mathf.Max(1, w / 2.4f); i++) { float x = w * (i + 0.25f) / Mathf.Max(1, w / 2.4f), s = unit * 0.11f; layer++; Tri(C("#59664F"), new Vector2(x - s * 2, h * 0.2f), new Vector2(x + s, h * 0.29f), new Vector2(x + s * 4, h * 0.2f)); House(i % 3 == 2 ? "#D9A441" : "#A5372C", "#3A3F47", x, h * 0.235f, s, false); House("#A5372C", "#3A3F47", x + s * 1.5f, h * 0.23f, s * 0.7f, false); for (int t = 0; t < 3; t++) Spruce("#2F5A46", x - s * (0.4f + t * 0.5f), h * 0.21f, s * (1.8f - t * 0.35f)); }
                for (int i = 0; i < w * 2.2f; i++) { float x = R(0, w); if (Mathf.Abs(x / w - 0.45f) < 0.13f) continue; Spruce(i % 2 == 0 ? "#1F3F34" : "#28503F", x, R(-0.12f, 0) * h, unit * R(0.3f, 0.55f)); }
            }
            else
            {
                Round(seed % 2 == 0 ? "#FFF0C2" : "#FFF7DC", w * 0.3f, h * 0.62f, unit * 0.12f); Hill("#C29AA0", 0, h * 0.5f, 0.35f, 0); layer++; Bar(C("#3F8FA8"), 0, 0, w, h * 0.34f); for (int i = 0; i < w * 5; i++) { float x = R(0, w), y = R(h * 0.12f, h * 0.33f); Bar(C("#9FD3D6"), x, y, x + R(0.1f, 0.35f), y + 0.012f); }
                string[] walls = { "#E9B872", "#D9826B", "#F0DDB4", "#C9695A", "#EBCB8F", "#E3A08A" }; Hill("#8C8A54", 0, h * 0.24f, 0.5f, 0);
                int town = Mathf.Max(4, (int)(w * 2.2f)); for (int row = 0; row < 2; row++) for (int i = 0; i < town; i++) { float s = unit * 0.085f, x = w * 0.46f + (i - town * 0.2f) * s * 1.05f + row * s * 0.5f; if (x < w * 0.38f || x + s > w * 0.98f) continue; House(walls[(i + row * 2) % 6], "#B4573A", x, h * (0.33f - row * 0.1f) + Mathf.Sin(i * 0.9f) * h * 0.03f, s, true); }
                { float x = w * 0.66f, s = unit * 0.1f; layer++; Bar(C("#EFE3C8"), x, h * 0.4f, x + s, h * 0.72f); layer++; Tri(C("#B4573A"), new Vector2(x - s * 0.1f, h * 0.72f), new Vector2(x + s / 2, h * 0.82f), new Vector2(x + s * 1.1f, h * 0.72f)); Round("#6B4A3A", x + s / 2, h * 0.65f, s * 0.2f); }
                Hill("#A3A052", 0, h * 0.17f, 0.4f, 0); for (int i = 0; i < w * 4; i++) { layer++; float x = R(0, w); Bar(C("#6F7F3A"), x, h * 0.03f, x + 0.03f, h * 0.09f); } Hill("#6E7A3C", 0, h * 0.09f, 0.6f, 0);
                for (int i = 0; i < w * 1.2f; i++) { float x = R(0, w); if (x > w * 0.45f && x < w * 0.8f) continue; Cypress(i % 2 == 0 ? "#2F4A32" : "#3D5B39", x, R(-0.04f, 0.06f) * h, unit * R(0.35f, 0.62f)); }
            }
        }
    }
}
