using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Halcyon & Sons, the jeweler on Old Town Row in midtown Silver Bay: a limestone front with bronze windows, thirteen
    /// glass cases and one necklace in the middle of the floor, an office with the safe and the camera screens behind it, and
    /// an alley with a steel door. You walk straight in, and every pane in it can be broken. LifeScoreShop.cs puts the
    /// people, the jewels and the glass in when you come near.
    public partial class Town
    {
        public const float JewelX = 1240, JewelZ = -41.5f, JewelW = 22, JewelD = 16.5f, JewelTop = 4.5f, JewelShop = 11.6f;
        public static readonly Rect JewelHall = new Rect(JewelX, JewelZ, JewelW, JewelD);
        public static readonly Rect JewelYard = Rect.MinMaxRect(1238, -43, 1307, -6);
        public const float JewelDoorX = 11, JewelDoorHalf = 1.05f, JewelBackX = 19, JewelBackHalf = 0.6f, JewelOfficeX = 14.6f, JewelOfficeHalf = 0.55f;
        public Transform JewelRoot, JewelInside, JewelRoof, JewelShutter, JewelBackDoor;
        public readonly List<Light> JewelLights = new List<Light>();

        /// The shop's own coordinates: x along the front from the west corner, z in from the street.
        public static Vector3 Jewel(float x, float y, float z) => new Vector3(JewelX + x, y, JewelZ + z);

        /// Every case: where its foot stands, which way its long side runs, and what's in it (0 rings, 1 watches, 2 necklaces, 3 bracelets).
        public static readonly (float x, float z, float yaw, int kind)[] JewelCases =
        {
            (2.2f, 2.9f, 90, 0), (2.2f, 5.3f, 90, 1), (2.2f, 7.7f, 90, 3),
            (19.8f, 2.9f, 270, 2), (19.8f, 5.3f, 270, 0), (19.8f, 7.7f, 270, 1),
            (7.0f, 3.6f, 90, 1), (7.0f, 6.2f, 90, 2), (15.0f, 3.6f, 270, 3), (15.0f, 6.2f, 270, 0),
            (6.6f, 9.0f, 0, 1), (9.0f, 9.0f, 0, 2), (11.4f, 9.0f, 0, 0),
        };
        /// The Halcyon, on its own column under the chandelier.
        public static readonly Vector3 JewelStar = Jewel(11, 0, 5.0f);
        public static readonly Vector3 JewelGuard = Jewel(13.1f, 0, 1.5f), JewelClerk = Jewel(9.0f, 0, 10.1f), JewelBoss = Jewel(17.0f, 0, 10.2f), JewelSafe = Jewel(21.0f, 0, 13.0f), JewelScreens = Jewel(12.2f, 0, 15.6f), JewelPanel = Jewel(14.0f, 0, 12.0f);
        public static readonly Vector3 JewelFront = Jewel(JewelDoorX, 0, -1.4f), JewelAlley = Jewel(JewelBackX, 0, JewelD + 1.3f), JewelWait = Jewel(27.5f, 0, JewelD + 4.2f);
        /// The four cameras: where they hang and where they look.
        public static readonly (Vector3 at, Vector3 look)[] JewelEyes =
        {
            (Jewel(0.6f, 3.9f, 0.6f), Jewel(8, 0.5f, 6)), (Jewel(21.4f, 3.9f, 0.6f), Jewel(14, 0.5f, 6)), (Jewel(12.6f, 3.9f, 11.2f), Jewel(11, 0.5f, 3)), (Jewel(JewelBackX - 1.8f, 3.6f, JewelD + 0.15f), Jewel(JewelBackX + 1, 0, JewelD + 4)),
        };

        /// The whole midtown block: two towers on its north side, the jeweler on the corner, the car park and the alley.
        void JewelBlock(Rect inner, int k)
        {
            TowersOn(inner, k + 47, 5, 1.1f);
            var lot = OpenBay(inner); BayParking(lot, Rect.MinMaxRect(JewelX + JewelW + 9, inner.yMin + 2, inner.xMax - 2, inner.center.y - 2), k); CloseFronts(lot, new Kit { Chart = true }, "Bay lot " + k);
            Jewelers();
        }

        void Jewelers()
        {
            Transform Group(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
            JewelRoot = Group("Halcyon and Sons", root); JewelInside = Group("Halcyon inside", JewelRoot); JewelRoof = Group("Halcyon roof", JewelRoot);
            const float W = JewelW, D = JewelD, T = 0.36f, top = JewelTop, par = JewelTop + 1.5f, S = JewelShop;
            Vector3 J(float x, float y, float z) => Jewel(x, y, z);
            var lime = Sf("ashlar", "#DDD3BF"); var smooth = Sf("plaster", "#E9E1D0"); var granite = Pt("#1C1E22", 0.85f); var bronze = Pt("#7A5A32", 0.75f); var brass = Pt("#C9A65A", 0.85f); var brick = EuroTex.Brick("#8C5F4C");
            var walnut = Look.Wood("#5B3A24", 1); var dark = Look.Wood("#3A2417", 1); var cream = Sf("plaster", "#EFE7D6"); var steel = Pt("#8A9098", 0.8f); var iron = Pt("#25282D", 0.5f); var lit = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            var k = new Kit(); void Flush(string name, Transform to, bool shadows = true) { k.Build(to, name, shadows); k = new Kit(); }
            void B(Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true) { if (x1 - x0 > 0.005f && y1 - y0 > 0.005f && z1 - z0 > 0.005f) k.Box(m, J((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), V(x1 - x0, y1 - y0, z1 - z0), 0, 0.5f, true, under); }
            void Wall(float x0, float x1, float z0, float z1) => Solids.Add(Rect.MinMaxRect(JewelX + x0, JewelZ + z0, JewelX + x1, JewelZ + z1));

            Map.Add((JewelHall, MapBlock, 3)); Pins.Add((new Vector2(JewelX + 11, JewelZ + 5), Shapes.Hex("#C9A65A"), "Halcyon & Sons"));

            // ----- The front: four tall windows either side of a deep bronze door.
            const float dl = JewelDoorX - JewelDoorHalf, dr = JewelDoorX + JewelDoorHalf, sill = 0.8f, head = 3.3f, doorTop = 2.75f;
            var win = new[] { (1.3f, 4.5f), (5.5f, 8.7f), (13.3f, 16.5f), (17.5f, 20.7f) };
            float at = 0;
            foreach (var (a, b) in new[] { win[0], win[1], (dl, dr), win[2], win[3] })
            {
                B(lime, at, a, 0, head, 0, T); at = b; bool door = a == dl;
                if (door) { B(bronze, a, b, doorTop, doorTop + 0.09f, 0.05f, T - 0.05f); continue; }
                B(granite, a, b, 0, sill, 0.02f, T); B(granite, a - 0.12f, b + 0.12f, sill - 0.08f, sill + 0.03f, -0.12f, T + 0.55f);
                foreach (float x in new[] { a + 0.04f, b - 0.04f }) B(bronze, x - 0.04f, x + 0.04f, sill, head, 0.1f, 0.24f); foreach (float y in new[] { sill + 0.05f, head - 0.05f, 2.75f }) B(bronze, a, b, y - 0.035f, y + 0.035f, 0.1f, 0.24f);
                // A window bed in velvet, a lit rail above it.
                B(walnut, a, b, 0.0f, sill, T, T + 0.55f); B(Sf("carpet", "#1F2C44"), a + 0.05f, b - 0.05f, sill + 0.03f, sill + 0.05f, T, T + 0.5f); B(lit, a + 0.2f, b - 0.2f, head - 0.14f, head - 0.12f, T, T + 0.05f, true);
                // The awning: a dark green roll with a bronze edge.
                for (int i = 0; i < 6; i++) { float t = i / 6f; k.Box(Sf("weave", i % 2 == 0 ? "#22463A" : "#1D3D33"), J((a + b) / 2, head + 0.52f - t * 0.5f, -0.1f - t * 0.95f), V(b - a + 0.5f, 0.03f, 0.19f), Quaternion.Euler(-28, 0, 0), Vector2.one * 0.5f, true, true); }
                B(brass, a - 0.25f, b + 0.25f, head - 0.04f, head, -1.02f, -0.99f); Letters(JewelRoot, J((a + b) / 2, head + 0.02f, -1.04f), 180, "H & S", 0.2f, "#E8D9A8", 2);
            }
            B(lime, at, W, 0, head, 0, T); B(lime, 0, W, head, par, 0, T);
            Wall(0, dl, -0.1f, T + 0.55f); Wall(dr, W, -0.1f, T + 0.55f);
            // Side and back walls in old brick, stone at the corners.
            B(brick, 0, T, 0, par - 0.4f, T, D); B(brick, W - T, W, 0, par - 0.4f, T, D); Wall(-0.05f, T, 0, D); Wall(W - T, W + 0.05f, 0, D);
            const float bl = JewelBackX - JewelBackHalf, br = JewelBackX + JewelBackHalf, bh = 2.2f;
            B(brick, 0, bl, 0, par - 0.4f, D - T, D); B(brick, br, W, 0, par - 0.4f, D - T, D); B(brick, bl, br, bh, par - 0.4f, D - T, D); Wall(0, bl, D - T, D + 0.05f); Wall(br, W, D - T, D + 0.05f);
            foreach (float x in new[] { 0.4f, 4.95f, dl - 0.3f, dr + 0.3f, 17f, W - 0.4f }) { float w = x == dl - 0.3f || x == dr + 0.3f ? 0.5f : 0.7f; B(smooth, x - w / 2, x + w / 2, 0.6f, par + 0.05f, -0.12f, 0.02f); B(granite, x - w / 2 - 0.05f, x + w / 2 + 0.05f, 0, 0.6f, -0.16f, 0.02f); B(smooth, x - w / 2 - 0.08f, x + w / 2 + 0.08f, head + 0.72f, head + 0.86f, -0.2f, 0.02f); }
            for (int i = 0; i < 4; i++) B(smooth, -0.05f, W + 0.05f, par - 0.34f + i * 0.09f, par - 0.25f + i * 0.09f, -0.14f - i * 0.07f, 0.02f); for (float x = 0.2f; x < W; x += 0.36f) B(smooth, x, x + 0.17f, par - 0.46f, par - 0.34f, -0.24f, 0.02f);
            B(smooth, -0.12f, W + 0.12f, par + 0.02f, par + 0.14f, -0.4f, T + 0.1f); foreach (float x in new[] { T / 2, W - T / 2 }) B(smooth, x - T / 2 - 0.05f, x + T / 2 + 0.05f, par - 0.4f, par - 0.3f, 0, D); B(smooth, 0, W, par - 0.4f, par - 0.3f, D - T - 0.05f, D + 0.05f);
            // The name in brass over the door, a clock standing out from the corner.
            B(granite, 5.2f, 16.8f, head + 0.94f, head + 1.62f, -0.06f, 0.01f); foreach (int e in new[] { 0, 1 }) B(brass, 5.1f, 16.9f, head + 0.92f + e * 0.7f, head + 0.96f + e * 0.7f, -0.09f, 0.01f);
            var c0 = J(0.4f, 4.1f, -1.05f); k.Tube(iron, J(0.4f, 4.1f, 0), c0 + V(0, 0, 0.36f), 0.05f, 8); foreach (int e in new[] { -1, 1 }) { k.Tube(brass, c0 + V(e * 0.02f, 0, 0), c0 + V(e * 0.14f, 0, 0), 0.4f, 32); k.Tube(lit, c0 + V(e * 0.14f, 0, 0), c0 + V(e * 0.145f, 0, 0), 0.35f, 32); k.Box(iron, c0 + V(e * 0.15f, 0.1f, 0), V(0.01f, 0.22f, 0.03f)); k.Box(iron, c0 + V(e * 0.15f, 0.02f, 0.08f), V(0.01f, 0.03f, 0.18f)); }
            // The doors: two bronze leaves with a long pull, folded in against the reveal, and a mat with the name.
            foreach (int e in new[] { -1, 1 }) { float x = JewelDoorX + e * (JewelDoorHalf - 0.03f); B(bronze, x - 0.03f, x + 0.03f, 0.03f, doorTop, T, T + 0.1f); B(bronze, x - 0.03f, x + 0.03f, 0.03f, doorTop, T + 0.86f, T + 0.96f); B(bronze, x - 0.03f, x + 0.03f, 0.03f, 0.3f, T, T + 0.96f); B(bronze, x - 0.03f, x + 0.03f, doorTop - 0.12f, doorTop, T, T + 0.96f); k.Tube(brass, J(x - e * 0.07f, 0.8f, T + 0.86f), J(x - e * 0.07f, 1.9f, T + 0.86f), 0.02f, 10); }
            B(Sf("carpet", "#2B2A2C"), dl + 0.15f, dr - 0.15f, 0.035f, 0.045f, T + 0.1f, T + 1.4f); B(granite, dl, dr, 0.0f, 0.04f, -0.6f, T);
            // Two clipped box trees by the door.
            foreach (int e in new[] { -1, 1 }) { float x = JewelDoorX + e * 1.75f; k.Block(granite, J(x, 0, -0.55f), V(0.55f, 0.55f, 0.55f)); k.Cyl(Pt("#4A3526"), J(x, 0.55f, -0.55f), 0.04f, 0.5f, 8); Solids.Add(new Rect(JewelX + x - 0.3f, JewelZ - 0.85f, 0.6f, 0.6f)); }
            Flush("Halcyon front", JewelRoot);
            foreach (int e in new[] { -1, 1 }) Shapes.Ball(JewelRoot, J(JewelDoorX + e * 1.75f, 1.35f, -0.55f), 0.72f, Shapes.Mat(Shapes.Hex("#2F5233"), 0.08f), "Halcyon box tree");
            Letters(JewelRoot, J(11, head + 1.3f, -0.08f), 180, "HALCYON & SONS", 0.5f, "#F2DDA0", 11); Letters(JewelRoot, J(11, head + 1.04f, -0.08f), 180, "J E W E L E R S   ·   S I N C E   1 9 2 1", 0.15f, "#D9C48E", 8);
            foreach (int e in new[] { -1, 1 }) { var pane = Shapes.Box(JewelRoot, J(JewelDoorX + e * (JewelDoorHalf - 0.03f), 1.45f, T + 0.48f), V(0.012f, 2.3f, 0.76f), Pane, "Halcyon door glass"); pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

            // ----- The alley: asphalt, a dumpster, crates, pipes, the steel door and its lamp.
            var g = new Kit(); g.Ground(Look.Asphalt(), Rect.MinMaxRect(JewelX, JewelZ + D, JewelX + W + 8.6f, JewelZ + D + 8), 0.03f); g.Ground(Look.Asphalt(), Rect.MinMaxRect(JewelX + W, JewelZ - 1.4f, JewelX + W + 8.6f, JewelZ + D), 0.03f); g.Build(JewelRoot, "Halcyon alley", false);
            var yard = Rect.MinMaxRect(JewelX + W + 1, JewelZ - 1.4f, JewelX + W + 8.6f, JewelZ + D + 8); Parking.Add(yard); Map.Add((yard, MapLot, 2));
            Catalog.Spawn(JewelRoot, new[] { "dumpster" }, J(5.2f, 0.03f, D + 1.0f), 180, V(1.9f, 1.4f, 1.1f), true, "Dumpster"); Solids.Add(new Rect(JewelX + 4.2f, JewelZ + D + 0.4f, 2.0f, 1.2f)); Dumpsters.Add(J(5.2f, 0, D + 1.0f));
            foreach (float x in new[] { 1.2f, 12.6f }) { k.Tube(iron, J(x, 0.1f, D + 0.1f), J(x, par - 0.5f, D + 0.1f), 0.06f, 10); for (float y = 0.8f; y < par - 0.6f; y += 1.3f) k.Tube(iron, J(x, y, D + 0.1f), J(x, y + 0.07f, D + 0.1f), 0.075f, 10); }
            B(steel, 14.2f, 15.4f, 2.6f, 3.4f, D, D + 0.4f); for (int i = 0; i < 6; i++) B(iron, 14.3f, 15.3f, 2.7f + i * 0.11f, 2.74f + i * 0.11f, D + 0.4f, D + 0.42f);
            B(iron, bl - 0.08f, bl, 0, bh + 0.08f, D - T - 0.03f, D + 0.04f); B(iron, br, br + 0.08f, 0, bh + 0.08f, D - T - 0.03f, D + 0.04f); B(iron, bl, br, bh, bh + 0.08f, D - T - 0.03f, D + 0.04f); B(steel, br + 0.25f, br + 0.5f, 1.2f, 1.6f, D, D + 0.08f); B(lit, br + 0.31f, br + 0.44f, 1.42f, 1.52f, D + 0.08f, D + 0.085f);
            k.Tube(iron, J(JewelBackX, 2.75f, D), J(JewelBackX, 2.95f, D + 0.45f), 0.025f, 8); k.Tube(iron, J(JewelBackX, 2.95f, D + 0.45f), J(JewelBackX, 2.8f, D + 0.45f), 0.05f, 14, true, 0.2f); k.Tube(lit, J(JewelBackX, 2.8f, D + 0.45f), J(JewelBackX, 2.79f, D + 0.45f), 0.17f, 14);
            Flush("Halcyon alley parts", JewelRoot);
            JewelBackDoor = Group("Halcyon back door", JewelRoot); JewelBackDoor.localPosition = J(bl, 0, D - T / 2);
            { var d = new Kit(); d.Box(Pt("#3C4A46", 0.45f), V(JewelBackHalf, bh / 2, 0), V(JewelBackHalf * 2 - 0.02f, bh - 0.02f, 0.06f)); for (int i = 0; i < 3; i++) d.Box(iron, V(JewelBackHalf, 0.3f + i * 0.8f, 0.035f), V(JewelBackHalf * 2 - 0.16f, 0.05f, 0.02f)); d.Tube(steel, V(JewelBackHalf * 2 - 0.14f, 1.0f, -0.07f), V(JewelBackHalf * 2 - 0.14f, 1.0f, 0.08f), 0.03f, 10); foreach (int e in new[] { -1, 1 }) d.Box(steel, V(JewelBackHalf * 2 - 0.2f, 1.0f, e * 0.07f), V(0.16f, 0.025f, 0.025f)); d.Build(JewelBackDoor, "Leaf"); }
            Sign(J(JewelBackX - 1.5f, 1.8f, D + 0.03f), 180, "DELIVERIES", "#2C3A36", 0.9f, 0.22f, JewelRoot);

            // ----- The shutter that comes down over the front when somebody hits the button: parked in its box.
            JewelShutter = Group("Halcyon shutter", JewelRoot); JewelShutter.localPosition = V(0, doorTop, 0);
            { var d = new Kit(); for (float y = 0; y < doorTop - 0.02f; y += 0.1f) d.Box(steel, J(JewelDoorX, y + 0.05f, T + 0.06f), V(JewelDoorHalf * 2, 0.085f, 0.03f)); d.Box(iron, J(JewelDoorX, 0.03f, T + 0.06f), V(JewelDoorHalf * 2, 0.06f, 0.06f)); d.Build(JewelShutter, "Slats"); }
            JewelShutter.gameObject.SetActive(false);

            // ----- The roof and ceiling: coffers with brass edges, a chandelier in the middle.
            B(Sf("gravel", "#6E6C68"), T, W - T, top + 0.2f, top + 0.4f, T, D - T); B(cream, T, W - T, top, top + 0.2f, T, D - T);
            for (int i = 0; i <= 6; i++) { float x = T + 0.1f + i * (W - 2 * T - 0.2f) / 6; B(cream, x - 0.12f, x + 0.12f, top - 0.24f, top, T, S); } for (int i = 0; i <= 3; i++) { float z = T + 0.62f + i * (S - T - 0.74f) / 3; B(cream, T, W - T, top - 0.24f, top, z - 0.12f, z + 0.12f); }
            for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) { float x = T + 0.1f + (i + 0.5f) * (W - 2 * T - 0.2f) / 6, z = T + 0.62f + (j + 0.5f) * (S - T - 0.74f) / 3; if (Mathf.Abs(x - 11) < 0.2f) continue; k.Tube(brass, J(x, top - 0.005f, z), J(x, top - 0.05f, z), 0.16f, 20); k.Tube(lit, J(x, top - 0.05f, z), J(x, top - 0.055f, z), 0.12f, 20); }
            var h0 = J(11, top - 1.35f, 5.0f); k.Tube(brass, h0 + V(0, 0.2f, 0), J(11, top, 5.0f), 0.018f, 8); k.Tube(brass, J(11, top - 0.02f, 5.0f), J(11, top - 0.1f, 5.0f), 0.2f, 20, true, 0.05f); k.Dome(brass, h0, 0.12f, 0.22f, 14, 5);
            for (int ring = 0; ring < 2; ring++) { int n = ring == 0 ? 10 : 6; float r = ring == 0 ? 0.78f : 0.42f, y = ring == 0 ? 0 : 0.3f; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var tip = h0 + o * r + V(0, y + 0.08f, 0); k.Tube(brass, h0 + V(0, y + 0.08f, 0), h0 + o * r * 0.6f + V(0, y - 0.05f, 0), 0.012f, 6); k.Tube(brass, h0 + o * r * 0.6f + V(0, y - 0.05f, 0), tip, 0.012f, 6); k.Tube(Pt("#F4EFE2", 0.4f), tip, tip + V(0, 0.09f, 0), 0.016f, 8); k.Dome(lit, tip + V(0, 0.09f, 0), 0.02f, 0.05f, 8, 3); for (int q = 0; q < 3; q++) k.Dome(Pt("#E8F1F7", 0.97f), tip + V(0, -0.09f - q * 0.05f, 0), 0.016f, 0.03f, 6, 2); } }
            Flush("Halcyon ceiling", JewelRoof, false); Fit.Make(JewelRoof, "acUnit", J(5, top + 0.4f, 12), 0, V(1.6f, 1.1f, 1.1f), 2);

            // ----- Inside. Marble with a dark border, walnut panels to shoulder height, silk above.
            var f = Rect.MinMaxRect(JewelX + T, JewelZ + T, JewelX + W - T, JewelZ + S); k.Ground(Sf("marble", "#E6DFD0"), f, 0.03f, 0.5f); k.Ground(Sf("planks", "#5B4634"), Rect.MinMaxRect(JewelX + T, JewelZ + S, JewelX + W - T, JewelZ + D - T), 0.03f, 0.5f);
            foreach (float z in new[] { 1.35f, S - 0.9f }) B(granite, 1.0f, W - 1.0f, 0.031f, 0.036f, z, z + 0.12f, false); foreach (float x in new[] { 1.0f, W - 1.12f }) B(granite, x, x + 0.12f, 0.031f, 0.036f, 1.35f, S - 0.78f, false);
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24, b = (i + 1) * Mathf.PI / 24; Vector3 P(float t, float r) => J(11 + Mathf.Cos(t) * r, 0.037f, 5.0f + Mathf.Sin(t) * r); k.Quad(i % 2 == 0 ? granite : brass, P(a, 1.5f), P(b, 1.5f), P(b, 1.62f), P(a, 1.62f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            var silk = Sf("weave", "#A9B7A6"); void Panel(bool alongX, float a, float b, float w, int face)      // a panelled wall between a and b, its face at w looking toward face
            {
                void Q(Material m, float p, float q, float y0, float y1, float t0, float t1) { float lo = face > 0 ? w + t0 : w - t1, hi = face > 0 ? w + t1 : w - t0; if (alongX) B(m, p, q, y0, y1, lo, hi); else B(m, lo, hi, y0, y1, p, q); }
                Q(silk, a, b, 1.25f, top, 0, 0.015f); Q(walnut, a, b, 0, 1.2f, 0, 0.03f); Q(dark, a, b, 0, 0.16f, 0.03f, 0.055f); Q(dark, a, b, 1.18f, 1.27f, 0, 0.07f); Q(cream, a, b, top - 0.42f, top - 0.24f, 0.015f, 0.08f);
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.1f)); float s = (b - a) / n; for (int i = 0; i < n; i++) { float p = a + i * s + 0.12f, q = a + (i + 1) * s - 0.12f; foreach (float y in new[] { 0.28f, 1.04f }) Q(dark, p, q, y, y + 0.035f, 0.03f, 0.05f); foreach (float x in new[] { p, q - 0.035f }) Q(dark, x, x + 0.035f, 0.28f, 1.075f, 0.03f, 0.05f); }
            }
            Panel(false, T, S, T, 1); Panel(false, T, S, W - T, -1);
            // The wall to the office, with its door.
            const float ol = JewelOfficeX - JewelOfficeHalf, or = JewelOfficeX + JewelOfficeHalf;
            B(cream, T, ol, 0, top, S, S + 0.14f); B(cream, or, W - T, 0, top, S, S + 0.14f); B(cream, ol, or, 2.2f, top, S, S + 0.14f); Panel(true, T, ol - 0.1f, S, -1); Panel(true, or + 0.1f, W - T, S, -1); foreach (float x in new[] { ol - 0.1f, or }) B(dark, x, x + 0.1f, 0, 2.3f, S - 0.07f, S + 0.18f); B(dark, ol, or, 2.2f, 2.3f, S - 0.07f, S + 0.18f);
            Wall(T, ol, S, S + 0.14f); Wall(or, W - T, S, S + 0.14f);
            // Back wall of the shop: a mirror in a brass frame, two lit niches with busts.
            B(brass, 7.3f, 10.7f, 1.45f, 3.35f, S - 0.09f, S - 0.02f); B(Pt("#B9C4C8", 0.98f), 7.4f, 10.6f, 1.55f, 3.25f, S - 0.1f, S - 0.09f); foreach (float x in new[] { 4.9f, 12.6f }) { B(dark, x - 0.55f, x + 0.55f, 1.4f, 3.1f, S - 0.09f, S - 0.02f); B(lit, x - 0.45f, x + 0.45f, 2.98f, 3.0f, S - 0.1f, S - 0.09f); B(walnut, x - 0.5f, x + 0.5f, 1.75f, 1.79f, S - 0.34f, S - 0.09f); }
            foreach (float x in new[] { 4.9f, 12.6f }) Bust(k, J(x, 1.79f, S - 0.22f), 180, 0.8f); foreach (var (a, b) in win) for (int i = 0; i < 3; i++) Bust(k, J(a + (b - a) * (i + 0.5f) / 3, sill + 0.05f, T + 0.27f), 180, i == 1 ? 1.05f : 0.75f);
            // The chairs customers sit in, a small table with a scale, umbrellas by the door.
            foreach (float x in new[] { 1.5f, 20.5f }) { Fit.Make(JewelInside, "chairModernCushion", J(x, 0.03f, 1.6f), x < 5 ? 45 : -45, V(0.7f, 0.85f, 0.7f), 2); Solids.Add(new Rect(JewelX + x - 0.32f, JewelZ + 1.28f, 0.64f, 0.64f)); }
            // The feet of the cases: walnut with brass kick plates. Their glass and what's in it come later.
            foreach (var (x, z, yaw, _) in JewelCases) { var q = Quaternion.Euler(0, yaw, 0); var c = J(x, 0, z); k.Box(walnut, c + V(0, 0.45f, 0), V(1.9f, 0.84f, 0.62f), yaw); k.Box(brass, c + V(0, 0.07f, 0), V(1.92f, 0.08f, 0.64f), yaw); k.Box(dark, c + V(0, 0.885f, 0), V(1.96f, 0.05f, 0.68f), yaw); for (int i = -1; i <= 1; i++) { k.Box(dark, c + q * V(i * 0.6f, 0.46f, 0.315f), V(0.5f, 0.6f, 0.012f), yaw); k.Dome(brass, c + q * V(i * 0.6f, 0.6f, 0.325f), 0.014f, 0.014f, 8, 3); } bool side = Mathf.Abs(yaw) > 1; Solids.Add(new Rect(c.x - (side ? 0.34f : 0.98f), c.z - (side ? 0.98f : 0.34f), side ? 0.68f : 1.96f, side ? 1.96f : 0.68f)); }
            B(walnut, 12.5f, 13.0f, 0, 0.92f, 8.7f, 9.35f); B(dark, 12.45f, 13.05f, 0.9f, 0.95f, 8.65f, 9.4f); Wall(12.4f, 13.05f, 8.6f, 9.4f); k.Box(iron, J(12.75f, 1.06f, 9.05f), V(0.36f, 0.22f, 0.3f)); k.Box(lit, J(12.75f, 1.2f, 8.98f), V(0.28f, 0.02f, 0.18f));      // the register
            // The Halcyon's column: fluted marble, a brass collar.
            var star = JewelStar; k.Cyl(granite, star, 0.42f, 0.1f, 32); k.Cyl(Sf("marble", "#F1ECE0"), star + V(0, 0.1f, 0), 0.3f, 0.86f, 28); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Tube(smooth, star + V(Mathf.Cos(a) * 0.3f, 0.14f, Mathf.Sin(a) * 0.3f), star + V(Mathf.Cos(a) * 0.3f, 0.92f, Mathf.Sin(a) * 0.3f), 0.022f, 6); } k.Cyl(brass, star + V(0, 0.95f, 0), 0.36f, 0.05f, 32); k.Cyl(Sf("carpet", "#1F2C44"), star + V(0, 1.0f, 0), 0.31f, 0.01f, 28); Solids.Add(new Rect(star.x - 0.42f, star.z - 0.42f, 0.84f, 0.84f));
            // Rope posts round it.
            for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; var p = star + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.25f; k.Cyl(brass, p, 0.13f, 0.03f, 18); k.Cyl(brass, p, 0.022f, 0.92f, 10); k.Dome(brass, p + V(0, 0.92f, 0), 0.04f, 0.06f, 12, 4); float b = a + Mathf.PI / 2; if (i == 3) continue; var e = star + V(Mathf.Cos(b), 0, Mathf.Sin(b)) * 1.25f; for (int s = 0; s < 8; s++) { Vector3 R(float t) => Vector3.Lerp(p, e, t) + V(0, 0.86f - Mathf.Sin(t * Mathf.PI) * 0.2f, 0); k.Tube(Sf("weave", "#7A1F2B"), R(s / 8f), R((s + 1) / 8f), 0.018f, 6, false); } }
            Flush("Halcyon shop", JewelInside, false);

            // ----- The office: a desk with four camera screens, the safe, a bench where they set stones, the alarm panel, lockers.
            B(cream, T, T + 0.02f, 0, top, S + 0.14f, D - T); B(cream, W - T - 0.02f, W - T, 0, top, S + 0.14f, D - T); B(cream, T, bl - 0.08f, 0, top, D - T - 0.02f, D - T); B(cream, br + 0.08f, W - T, 0, top, D - T - 0.02f, D - T); B(cream, bl - 0.08f, br + 0.08f, bh + 0.08f, top, D - T - 0.02f, D - T);
            B(steel, JewelPanel.x - JewelX - 0.28f, JewelPanel.x - JewelX + 0.28f, 1.15f, 1.85f, S + 0.14f, S + 0.24f); for (int i = 0; i < 4; i++) B(Shapes.Glow(Shapes.Hex(i == 0 ? "#E5484D" : "#3DDC97")), JewelPanel.x - JewelX - 0.2f + i * 0.12f, JewelPanel.x - JewelX - 0.14f + i * 0.12f, 1.7f, 1.76f, S + 0.24f, S + 0.245f); foreach (int e in new[] { -1, 1 }) k.Tube(iron, J(JewelPanel.x - JewelX + e * 0.15f, 1.85f, S + 0.19f), J(JewelPanel.x - JewelX + e * 0.15f, top, S + 0.19f), 0.02f, 8);
            Flush("Halcyon office", JewelInside, false);
            Fit.Make(JewelInside, "desk", J(12.2f, 0.03f, 15.5f), 0, V(2.6f, 0.78f, 0.8f)); for (int i = 0; i < 4; i++) Fit.Make(JewelInside, "computerScreen", J(11.45f + i % 2 * 0.9f + (i > 1 ? 0.25f : 0), i < 2 ? 0.81f : 1.33f, 15.75f), 180, V(0.8f, 0.5f, 0.18f), i); Fit.Make(JewelInside, "chairDesk", J(12.2f, 0.03f, 14.6f), 0, V(0.6f, 1.0f, 0.6f)); Solids.Add(new Rect(JewelX + 10.9f, JewelZ + 15.0f, 2.6f, 1.0f));
            Fit.Make(JewelInside, "workbench", J(6.0f, 0.03f, 15.5f), 0, V(3.0f, 0.92f, 0.8f)); Fit.Make(JewelInside, "pegTools", J(6.0f, 1.45f, D - T - 0.05f), 0, V(2.6f, 1.0f, 0.06f)); Solids.Add(new Rect(JewelX + 4.5f, JewelZ + 15.0f, 3.0f, 1.1f)); Fit.Make(JewelInside, "locker", J(1.0f, 0.03f, 13.8f), 90, V(1.8f, 1.9f, 0.5f)); Solids.Add(new Rect(JewelX + 0.4f, JewelZ + 12.8f, 0.8f, 2.0f));
            // What a family shop keeps in the back: paperwork, boxes to be wrapped, a coffee corner, the good chair nobody sits in.
            Fit.Make(JewelInside, "filing", J(9.3f, 0.03f, 15.75f), 0, V(1.1f, 1.35f, 0.55f)); Solids.Add(new Rect(JewelX + 8.7f, JewelZ + 15.4f, 1.2f, 0.7f)); Fit.Make(JewelInside, "homeRug", J(9.0f, 0.04f, 13.5f), 0, V(4.2f, 0.02f, 2.0f)); Fit.Make(JewelInside, "waterCooler", J(1.0f, 0.03f, 15.5f), 90, V(0.4f, 1.25f, 0.4f)); Solids.Add(new Rect(JewelX + 0.7f, JewelZ + 15.2f, 0.6f, 0.6f)); Fit.Make(JewelInside, "stoolBar", J(6.0f, 0.03f, 14.7f), 0, V(0.42f, 0.7f, 0.42f)); Fit.Make(JewelInside, "lampSquareTable", J(5.0f, 0.95f, 15.6f), 0, V(0.28f, 0.46f, 0.28f)); Fit.Make(JewelInside, "moodBoard", J(12.2f, 1.95f, D - T - 0.06f), 0, V(2.0f, 1.0f, 0.06f)); Fit.Make(JewelInside, "trashcan", J(10.6f, 0.03f, 14.9f), 0, V(0.3f, 0.4f, 0.3f));
            foreach (var p in new[] { J(6, top - 0.03f, 13.8f), J(12, top - 0.03f, 13.8f), J(18.5f, top - 0.03f, 13.8f) }) { k.Box(steel, p, V(1.5f, 0.05f, 0.3f)); k.Box(lit, p - V(0, 0.03f, 0), V(1.4f, 0.01f, 0.22f), 0, 0.5f, true, true); } Flush("Halcyon office lamps", JewelRoof, false);

            void Lamp(Vector3 p, float range, float strong, string hex) { var l = new GameObject("Halcyon light").AddComponent<Light>(); l.transform.SetParent(JewelInside, false); l.transform.localPosition = p; l.type = LightType.Point; l.range = range; l.intensity = strong; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; l.enabled = false; JewelLights.Add(l); }
            Lamp(J(5, 3.3f, 5.5f), 9, 1.5f, "#FFE3B8"); Lamp(J(17, 3.3f, 5.5f), 9, 1.5f, "#FFE3B8"); Lamp(J(13, 3.4f, 13.8f), 9, 1.3f, "#EAF1F5"); Lamp(J(JewelBackX, 2.7f, D + 0.7f), 7, 1.4f, "#FFC98A");
        }

        /// A velvet neck with a string of stones, for windows and niches.
        static void Bust(Kit k, Vector3 foot, float yaw, float size)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => foot + q * new Vector3(x, y, z) * size; var velvet = Shapes.Mat(Shapes.Hex("#23262E"), 0.06f); var gold = Shapes.Mat(Shapes.Hex("#E2BE68"), 0.92f); var ice = Shapes.Mat(Shapes.Hex("#EAF5FF"), 0.98f);
            k.Tube(velvet, P(0, 0, 0), P(0, 0.05f, 0), 0.1f * size, 18); k.Tube(velvet, P(0, 0.05f, 0), P(0, 0.17f, 0), 0.12f * size, 18, true, 0.13f * size); k.Tube(velvet, P(0, 0.17f, 0), P(0, 0.25f, 0), 0.13f * size, 18, true, 0.06f * size); k.Tube(velvet, P(0, 0.25f, 0), P(0, 0.4f, 0), 0.058f * size, 16, true, 0.052f * size);
            for (int i = 0; i < 15; i++) { float t = (i - 7) / 7f, x = t * 0.075f, y = 0.27f - (1 - t * t) * 0.13f, z = 0.055f + (1 - t * t) * 0.075f; k.Dome(i == 7 ? ice : i % 2 == 0 ? gold : ice, P(x, y, z), (i == 7 ? 0.017f : 0.009f) * size, (i == 7 ? 0.03f : 0.014f) * size, 8, 3); }
        }

        // ---------- What's in the cases (LifeScoreShop.cs puts these out as you come near) ----------

        /// The glass on a case: four sides and a top in thin brass, standing on the foot, long side along x.
        public static GameObject JewelGlass(Transform parent)
        {
            var k = new Kit(); var brass = Pt("#C9A65A", 0.85f); const float w = 0.94f, d = 0.3f, y0 = 0.915f, y1 = 1.2f;
            k.Box(Pane, V(0, y1, 0), V(w * 2, 0.008f, d * 2)); foreach (int e in new[] { -1, 1 }) { k.Box(Pane, V(0, (y0 + y1) / 2, e * d), V(w * 2, y1 - y0, 0.008f)); k.Box(Pane, V(e * w, (y0 + y1) / 2, 0), V(0.008f, y1 - y0, d * 2)); }
            foreach (int e in new[] { -1, 1 }) { k.Tube(brass, V(-w, y1, e * d), V(w, y1, e * d), 0.007f, 6); k.Tube(brass, V(e * w, y1, -d), V(e * w, y1, d), 0.007f, 6); foreach (int f in new[] { -1, 1 }) k.Tube(brass, V(e * w, y0, f * d), V(e * w, y1, f * d), 0.007f, 6); }
            return k.Build(parent, "Case glass", false);
        }

        /// The dome over the Halcyon.
        public static GameObject JewelBell(Transform parent)
        {
            var k = new Kit(); k.Tube(Pane, V(0, 1.0f, 0), V(0, 1.55f, 0), 0.29f, 28, false); k.Tube(Pane, V(0, 1.55f, 0), V(0, 1.556f, 0), 0.29f, 28); k.Tube(Pt("#C9A65A", 0.85f), V(0, 1.0f, 0), V(0, 1.03f, 0), 0.3f, 28); return k.Build(parent, "Bell glass", false);
        }

        /// A tray of what the case sells: 0 rings, 1 watches, 2 necklaces, 3 bracelets, 4 the Halcyon itself.
        public static GameObject JewelGoods(Transform parent, int kind)
        {
            var k = new Kit { Chart = true }; var gold = Pt("#E2BE68", 0.6f); var white = Pt("#DDE3E8", 0.6f); var velvet = Pt(kind == 1 ? "#E7DFCF" : kind == 3 ? "#3B1420" : "#1F2C44", 0.05f); string[] gems = { "#F2FAFF", "#D62B3E", "#2F6FE0", "#1FA35B", "#F2FAFF", "#E8A6C8" };
            if (kind == 4)
            {
                Bust(k, V(0, 1.01f, 0), 180, 1.15f); var blue = Pt("#2E6BE6", 0.65f); for (int i = 0; i < 4; i++) k.Dome(i == 0 ? blue : Pt("#F2FAFF", 0.65f), V((i - 1.5f) * 0.012f * (i == 0 ? 0 : 1), 1.01f + (0.135f - i * 0.022f) * 1.15f, -0.17f), i == 0 ? 0.034f : 0.012f, i == 0 ? 0.045f : 0.02f, 10, 4); return k.Build(parent, "The Halcyon", false);
            }
            k.Box(velvet, V(0, 0.93f, 0), V(1.8f, 0.03f, 0.52f)); const float y = 0.945f;
            switch (kind)
            {
                case 0:
                    for (int r = 0; r < 4; r++) for (int i = 0; i < 15; i++) { var p = V(-0.82f + i * 0.117f, y, -0.2f + r * 0.133f); k.Box(Pt("#2B3A58", 0.05f), p + V(0, 0.008f, 0), V(0.085f, 0.02f, 0.05f)); k.Tube((i + r) % 3 == 0 ? white : gold, p + V(0, 0.027f, -0.004f), p + V(0, 0.027f, 0.004f), 0.014f, 12); k.Dome(Pt(gems[(i * 5 + r * 3) % 6], 0.65f), p + V(0, 0.04f, 0), 0.008f, 0.012f, 6, 2); }
                    break;
                case 1:
                    for (int r = 0; r < 2; r++) for (int i = 0; i < 9; i++) { var p = V(-0.78f + i * 0.195f, y, -0.12f + r * 0.24f); var strap = Pt(new[] { "#3A2417", "#15171A", "#B9C0C6", "#6E1F24" }[(i + r) % 4], 0.35f); k.Tube(Pt("#CFC3AC", 0.05f), p + V(-0.045f, 0.035f, 0), p + V(0.045f, 0.035f, 0), 0.034f, 12); k.Tube(strap, p + V(-0.011f, 0.035f, 0), p + V(0.011f, 0.035f, 0), 0.038f, 14); k.Tube((i + r) % 2 == 0 ? gold : white, p + V(0, 0.072f, 0), p + V(0, 0.081f, 0), 0.022f, 18); k.Tube(Pt(i % 3 == 0 ? "#12284A" : i % 3 == 1 ? "#F4F1E8" : "#0E0F12", 0.6f), p + V(0, 0.081f, 0), p + V(0, 0.082f, 0), 0.018f, 18); k.Box(gold, p + V(0, 0.083f, 0.005f), V(0.002f, 0.001f, 0.012f)); }
                    break;
                case 2:
                    for (int i = 0; i < 6; i++) Bust(k, V(-0.75f + i * 0.3f, y, 0.02f), 180, i % 2 == 0 ? 0.6f : 0.5f);
                    break;
                default:
                    for (int r = 0; r < 2; r++) { float z = -0.12f + r * 0.24f; k.Tube(velvet, V(-0.85f, y + 0.045f, z), V(0.85f, y + 0.045f, z), 0.03f, 12); for (int i = 0; i < 17; i++) { float x = -0.8f + i * 0.1f; for (int s = 0; s < 14; s++) { float a = s * Mathf.PI / 7; k.Dome(s % 2 == 0 ? (i % 3 == 0 ? white : gold) : Pt(gems[(i + r) % 6], 0.65f), V(x, y + 0.045f + Mathf.Sin(a) * 0.034f, z + Mathf.Cos(a) * 0.034f), 0.0065f, 0.007f, 5, 2); } } }
                    break;
            }
            return k.Build(parent, "Jewels", false);
        }

        /// What's left of the glass: teeth in the frame, crumbs in the tray and on the floor.
        public static GameObject JewelMess(Transform parent)
        {
            var k = new Kit(); var m = Pane; var bit = Pt("#CFE3E8", 0.9f); uint s = 77; float Rnd() { s = s * 1664525 + 1013904223; return (s >> 8) / 16777216f; }
            for (int i = 0; i < 26; i++) { bool front = i % 2 == 0; float x = -0.9f + Rnd() * 1.8f, h = 0.03f + Rnd() * 0.1f, w = 0.02f + Rnd() * 0.05f, z = front ? -0.3f : 0.3f; k.Tri(m, V(x - w, 0.915f, z), V(x + w, 0.915f, z), V(x + (Rnd() - 0.5f) * 0.05f, 0.915f + h, z), Vector2.zero, Vector2.right, Vector2.up); k.Tri(m, V(x + w, 0.915f, z), V(x - w, 0.915f, z), V(x, 0.915f + h, z), Vector2.right, Vector2.zero, Vector2.up); }
            for (int i = 0; i < 90; i++) { bool floor = i > 40; float x = -1.0f + Rnd() * 2, z = floor ? (Rnd() < 0.7f ? -0.45f - Rnd() * 0.5f : 0.45f + Rnd() * 0.3f) : -0.24f + Rnd() * 0.48f, r = 0.006f + Rnd() * 0.016f; k.Box(bit, V(x, floor ? 0.042f : 0.952f, z), V(r * 2, 0.005f, r), Rnd() * 180); }
            return k.Build(parent, "Broken glass", false);
        }

        /// A black knit mask with holes for the eyes and mouth, round the middle of a head, facing +Z.
        public static Transform KnitMask(Transform parent)
        {
            return Piece(parent, "Knit mask", Vector3.zero, p =>
            {
                var wool = Pt("#15161A", 0.06f); var rib = Pt("#24262C", 0.06f); const int round = 28, up = 18;
                Vector3 S(int i, int j) { float a = i * Mathf.PI * 2 / round, b = Mathf.Lerp(-1.05f, Mathf.PI / 2, j / (float)up); return V(Mathf.Sin(a) * Mathf.Cos(b) * 0.092f, Mathf.Sin(b) * 0.128f + 0.012f, Mathf.Cos(a) * Mathf.Cos(b) * 0.115f + 0.004f); }
                for (int i = 0; i < round; i++) for (int j = 0; j < up; j++)
                {
                    float a = (i + 0.5f) * 360f / round; a = a > 180 ? 360 - a : a; float h = Mathf.Lerp(-60, 90, (j + 0.5f) / up);
                    if (a > 8 && a < 36 && h > -2 && h < 16 || a < 18 && h > -40 && h < -30) continue; BikeQuad(p, i % 2 == 0 ? wool : rib, S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1));
                }
            });
        }
    }
}
