using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Inside the Summit Hotel by the airport, three floors side by side with an elevator in each: the
    /// lobby and its bar (x 0-18), room 914 over the runways (20-30) and the rooftop pool (32-52).
    public partial class Workplace
    {
        public const float HotelW = 52, HotelD = 18;
        readonly Transform[,] liftDoors = new Transform[3, 2];
        static readonly float[] LiftX = { 14.5f, 21.8f, 34.2f };

        public int SummitZone(Vector3 p) { float x = p.x - O.x; return x < 19 ? 0 : x < 31 ? 1 : 2; }

        /// open: 0 shut, 1 open.
        public void LiftDoors(int zone, float open)
        {
            for (int s = 0; s < 2; s++) liftDoors[zone, s].position = O + V(LiftX[zone] + (s == 0 ? -1 : 1) * (0.5f + open * 0.92f), 1.2f, 15.0f);
        }

        IEnumerator HotelInsideSteps()
        {
            S = O;
            entryAt = O + V(9, 0, 1.8f); centerAt = O + V(9, 0, 8);
            var k = new Kit();
            var walnut = Look.Wood("#7A5238", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var stone = EuroTex.Stone("#C9BCA4");
            yield return null;
            var plaster = Look.Paint("#E9E1D3"); var navy = Look.Paint("#26394F"); var dark = Shapes.Mat(Shapes.Hex("#22262D"), 0.5f); var linen = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.15f);
            yield return null;
            var glass = Shapes.Mat(Shapes.Hex("#8FB9D2"), 0.95f); var warm = Shapes.Glow(Shapes.Hex("#FFE3B0")); var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
            windows = new Material(Shapes.Glow(Shapes.Hex("#BFE3F5")));
            void Block(float x0, float x1, float z0, float z1) { for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x1); x++) for (int z = Mathf.FloorToInt(z0); z < Mathf.CeilToInt(z1); z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z)); }
            Block(18, 20, 0, 18); Block(30, 32, 0, 18);

            yield return null;
            // The elevators: brass doors in a walnut wall, a lit cab behind.
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                float x = LiftX[i];
                k.Box(walnut, P(x - 1.6f, 1.45f, 15.1f), V(1.2f, 2.9f, 0.3f), 0, 0.5f); k.Box(walnut, P(x + 1.6f, 1.45f, 15.1f), V(1.2f, 2.9f, 0.3f), 0, 0.5f); k.Box(walnut, P(x, 2.65f, 15.1f), V(2.0f, 0.5f, 0.3f), 0, 0.5f);
                k.Box(dark, P(x, 0.01f, 16.2f), V(2.2f, 0.02f, 2.0f), 0, 0.5f); k.Box(steel, P(x, 1.3f, 17.2f), V(2.4f, 2.6f, 0.1f), 0, 0.5f);
                foreach (var s in new[] { -1.15f, 1.15f }) k.Box(steel, P(x + s, 1.3f, 16.2f), V(0.1f, 2.6f, 2.0f), 0, 0.5f);
                k.Box(warm, P(x, 2.62f, 16.2f), V(2.0f, 0.05f, 1.8f), 0, 0.5f, false, true);
                k.Box(brass, P(x, 2.45f, 14.93f), V(2.3f, 0.1f, 0.08f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#FFB347")), P(x, 2.62f, 14.93f), V(0.5f, 0.18f, 0.04f), 0, 0.5f);
                CabPlate(k, x, 15);
                for (int s = 0; s < 2; s++) liftDoors[i, s] = Shapes.Box(root, Vector3.zero, V(1.0f, 2.4f, 0.08f), brass, "Lift door").transform;
                LiftDoors(i, 0);
                var g = Group("Elevator", V(x, 0, 15)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.3f, 0); b.size = V(2.4f, 2.6f, 0.4f);
                Station(g, "lift" + i, "Elevator", V(x, 0, 14.1f), 0);
                Block(x - 2.2f, x + 2.2f, 15, 18);
            }

            yield return null;
            Lobby2(k, walnut, brass, stone, plaster, navy, dark, linen, warm, Block);
            yield return null;
            Room914(k, walnut, brass, plaster, navy, dark, linen, warm, steel, Block);
            yield return null;
            Pool(k, stone, glass, linen, steel, Block);
            yield return null;
            k.Build(root, "Hotel parts", true, true);
            foreach (var (p, r) in new[] { (V(5, 4.2f, 5), 13f), (V(13, 4.2f, 10), 13f), (V(25, 2.6f, 5), 9f), (V(24, 2.6f, 11), 8f), (V(42, 6, 8), 18f) })
            {
                yield return null;
                var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Point; l.range = r; l.intensity = 0.95f; l.color = Shapes.Hex("#FFE6C2"); l.shadows = LightShadows.None;
            }
        }

        void Lobby2(Kit k, Material walnut, Material brass, Material stone, Material plaster, Material navy, Material dark, Material linen, Material warm, System.Action<float, float, float, float> block)
        {
            Shapes.Box(root, P(9, -0.26f, 9), V(18.6f, 0.5f, 18.6f), dark, "Slab");
            Look.Ground(root, new Rect(O.x, O.z, 18, 18), 0, Look.Tile("#D9D0C0", "#B7AC99", 0.5f), "Lobby floor");
            Look.Ground(root, new Rect(O.x + 1.2f, O.z + 5, 7.6f, 6), 0.006f, Look.Carpet("#2F4660"), "Lobby rug");
            k.Box(plaster, P(-0.15f, 2.5f, 9), V(0.3f, 5, 18), 0, 0.5f); k.Box(plaster, P(18.15f, 2.5f, 9), V(0.3f, 5, 18), 0, 0.5f); k.Box(walnut, P(6.1f, 2.5f, 15.2f), V(12.6f, 5, 0.3f), 0, 0.5f); k.Box(walnut, P(9, 3.95f, 15.2f), V(18, 2.1f, 0.3f), 0, 0.5f); k.Box(walnut, P(17.4f, 1.5f, 15.2f), V(1.4f, 3, 0.3f), 0, 0.5f);
            k.Box(plaster, P(9, 5, 7.5f), V(18, 0.1f, 15.4f), 0, 0.5f, false, true);
            for (int i = 0; i < 4; i++) k.Box(warm, P(9, 4.93f, 2.5f + i * 3.6f), V(15, 0.05f, 0.16f), 0, 0.5f, false, true);
            // The front: tall windows and the door out.
            k.Box(windows, P(9, 2.6f, -0.1f), V(18, 4.6f, 0.1f), 0, 0.5f);
            for (float x = 0; x <= 18; x += 2.25f) k.Box(brass, P(x, 2.5f, 0.02f), V(0.1f, 5, 0.16f), 0, 0.5f);
            k.Box(dark, P(9, 1.4f, 0.06f), V(3, 2.8f, 0.1f), 0, 0.5f); k.Box(brass, P(9, 1.4f, 0.14f), V(0.1f, 2.8f, 0.08f), 0, 0.5f); k.Box(brass, P(9, 2.86f, 0.14f), V(3.3f, 0.14f, 0.12f), 0, 0.5f);
            var door = Group("Hotel doors", V(9, 0, 0.1f)); var db = door.AddComponent<BoxCollider>(); db.center = V(0, 1.4f, 0); db.size = V(3.2f, 2.8f, 0.5f);
            Exit = MakeThing(door, "exit", "Doors to the plaza", V(9, 0, 1.2f), 180);
            // Front desk with a stone front, keys on the wall behind.
            k.Block(stone, P(5, 0, 13), V(6, 1.1f, 0.8f), 0, 0.5f); k.Box(walnut, P(5, 1.14f, 12.95f), V(6.3f, 0.08f, 1.1f), 0, 0.5f);
            for (int r = 0; r < 4; r++) for (int c = 0; c < 9; c++) { k.Box(dark, P(3 + c * 0.5f, 1.7f + r * 0.42f, 15.02f), V(0.4f, 0.34f, 0.06f), 0, 0.5f); if ((r * 5 + c * 3) % 4 != 0) k.Box(brass, P(3 + c * 0.5f, 1.68f + r * 0.42f, 14.98f), V(0.07f, 0.2f, 0.03f), 0, 0.5f); }
            Sign(P(5, 3.9f, 15.0f), 180, "THE SUMMIT", "#26394F", 5, 0.8f);
            block(2, 8, 12, 14); block(0, 18, 15, 18);      // behind the desk wall there's no room, only the back of it
            var desk = Group("Front desk", V(5, 0, 13)); var fb = desk.AddComponent<BoxCollider>(); fb.center = V(0, 0.9f, 0); fb.size = V(6, 1.8f, 1.0f);
            Station(desk, "desk", "Front desk", V(5, 0, 11.6f), 0);
            Person("clerk", "Front desk", "Suit_Female", 3, 1, 1, 1, V(5.4f, 0, 14.1f), 180, false);
            // The bar down the east side.
            k.Block(walnut, P(16.2f, 0, 7), V(0.8f, 1.08f, 7), 0, 0.5f); k.Box(stone, P(16.1f, 1.12f, 7), V(1.1f, 0.08f, 7.3f), 0, 0.5f);
            for (int i = 0; i < 26; i++) k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#8A3B2A", "#C49A4A", "#3E6B4F", "#E9E1D3", "#4F6F94" }[i % 5]), 0.8f), P(17.75f, 1.5f + i / 13 * 0.6f, 4.2f + (i % 13) * 0.45f), 0.06f, 0.32f, 8);
            foreach (var y in new[] { 1.46f, 2.06f }) k.Box(brass, P(17.75f, y, 7), V(0.35f, 0.05f, 6.2f), 0, 0.5f);
            for (int i = 0; i < 5; i++) { var p = P(14.9f, 0, 4.4f + i * 1.3f); k.Cyl(brass, p, 0.05f, 0.7f, 8); k.Cyl(navy, p + V(0, 0.7f, 0), 0.24f, 0.1f, 14); }
            block(15, 18, 3, 11);
            var bar = Group("Lobby bar", V(16.1f, 0, 7)); var bb = bar.AddComponent<BoxCollider>(); bb.center = V(0, 0.9f, 0); bb.size = V(1.1f, 1.8f, 7);
            Station(bar, "bar", "Lobby bar", V(14.5f, 0, 7), 90);
            Person("barkeep", "Bartender", "Suit_Male", 2, 2, 1, 1, V(17.1f, 0, 7.4f), 270, false);
            // Two sofas and a low table on the rug, and a chandelier of brass rings.
            foreach (var (z, yaw) in new[] { (5.8f, 0f), (10.0f, 180f) }) Sofa(k, P(5, 0, z), yaw, navy, walnut);
            k.Block(walnut, P(5, 0.3f, 7.9f), V(1.8f, 0.08f, 0.9f), 0, 0.5f); foreach (var dx in new[] { -0.7f, 0.7f }) k.Box(brass, P(5 + dx, 0.15f, 7.9f), V(0.06f, 0.3f, 0.7f), 0, 0.5f);
            block(3, 7, 5, 7); block(3, 7, 9, 11); block(4, 6, 7, 9);
            for (int r = 0; r < 3; r++) for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad, b = (i + 1) * 15 * Mathf.Deg2Rad, rr = 1.1f - r * 0.28f; var c = P(5, 3.6f + r * 0.35f, 7.9f); k.Tube(r == 1 ? warm : brass, c + V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr), c + V(Mathf.Cos(b) * rr, 0, Mathf.Sin(b) * rr), 0.035f, 6, false); }
            Planter(k, P(1, 0, 1.4f), 0.8f); Planter(k, P(17, 0, 1.4f), 0.8f); block(0.5f, 1.5f, 1, 2); block(16.5f, 17.5f, 1, 2);
        }

        static void Sofa(Kit k, Vector3 at, float yaw, Material cloth, Material wood)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 R(float x, float y, float z) => at + q * V(x, y, z);
            k.Box(wood, R(0, 0.12f, 0), V(2.6f, 0.1f, 0.9f), yaw, 0.5f);
            for (int i = 0; i < 3; i++) { k.Box(cloth, R(-0.8f + i * 0.8f, 0.34f, 0.04f), V(0.78f, 0.26f, 0.8f), yaw, 0.5f); k.Box(cloth, R(-0.8f + i * 0.8f, 0.68f, -0.34f), V(0.76f, 0.5f, 0.2f), yaw, 0.5f); }
            foreach (var s in new[] { -1.3f, 1.3f }) k.Box(cloth, R(s, 0.42f, 0), V(0.18f, 0.5f, 0.92f), yaw, 0.5f);
        }

        void Room914(Kit k, Material walnut, Material brass, Material plaster, Material navy, Material dark, Material linen, Material warm, Material steel, System.Action<float, float, float, float> block)
        {
            Shapes.Box(root, P(25, -0.26f, 9), V(10.6f, 0.5f, 18.6f), dark, "Slab");
            Look.Ground(root, new Rect(O.x + 20, O.z, 10, 18), 0, Look.Carpet("#8C8478"), "Room carpet");
            k.Box(plaster, P(19.85f, 1.6f, 9), V(0.3f, 3.2f, 18), 0, 0.5f); k.Box(navy, P(30.15f, 1.6f, 9), V(0.3f, 3.2f, 18), 0, 0.5f); k.Box(plaster, P(26.8f, 1.6f, 15.2f), V(6.8f, 3.2f, 0.3f), 0, 0.5f); k.Box(plaster, P(21.8f, 2.95f, 15.2f), V(3.6f, 0.5f, 0.3f), 0, 0.5f);
            k.Box(plaster, P(25, 3.2f, 7.5f), V(10, 0.1f, 15.4f), 0, 0.5f, false, true);
            // A wall of glass at the south end, open to the runways: low sill, slim frames, the field below.
            k.Box(walnut, P(25, 0.2f, 0.0f), V(10, 0.4f, 0.3f), 0, 0.5f); k.Box(plaster, P(25, 3.05f, 0), V(10, 0.3f, 0.3f), 0, 0.5f);
            for (float x = 20; x <= 30; x += 2.5f) k.Box(dark, P(x, 1.7f, 0), V(0.08f, 2.7f, 0.12f), 0, 0.5f);
            foreach (var x in new[] { 20.5f, 29.5f }) for (int i = 0; i < 4; i++) k.Box(linen, P(x + (x < 25 ? 1 : -1) * i * 0.16f, 1.6f, 0.35f + (i % 2) * 0.08f), V(0.14f, 2.9f, 0.1f), 0, 0.5f);
            Look.Ground(root, new Rect(O.x - 90, O.z - 330, 230, 325), -24, Shapes.Mat(Shapes.Hex("#93A874"), 0.05f), "Airfield");
            Look.Ground(root, new Rect(O.x - 90, O.z - 60, 230, 40), -23.9f, Shapes.Mat(Shapes.Hex("#B9B6AE"), 0.15f), "Apron");
            Look.Ground(root, new Rect(O.x - 90, O.z - 150, 230, 34), -23.9f, Look.Asphalt(), "Runway");
            for (float x = -80; x < 135; x += 22) k.Box(linen, P(x, -23.8f, -133), V(12, 0.02f, 0.8f), 0, 0.5f);
            Jet.Build(root, Jet.MapleAir, P(4, -23.9f, -40), 180); Jet.Build(root, Jet.Nordvind, P(48, -23.9f, -42), 200);
            var plane = Jet.Build(root, Jet.AureliaAir, P(-60, -23.9f, -133), 90);
            root.gameObject.AddComponent<WindowJet>().Set(this, plane, P(-85, -23.9f, -133));
            // The bed: walnut frame, white linen, a navy throw, lamps either side.
            var bedAt = P(28.2f, 0, 7);
            k.Block(walnut, bedAt, V(2.7f, 0.3f, 2.4f), 0, 0.5f); k.Block(linen, bedAt + V(0, 0.3f, 0), V(2.6f, 0.3f, 2.3f), 0, 0.5f); k.Box(navy, bedAt + V(-0.75f, 0.62f, 0), V(0.9f, 0.06f, 2.36f), 0, 0.5f); k.Box(walnut, P(29.75f, 0.8f, 7), V(0.2f, 1.6f, 3.6f), 0, 0.5f);
            foreach (var dz in new[] { -0.6f, 0.6f }) k.Box(linen, bedAt + V(0.95f, 0.7f, dz), V(0.5f, 0.2f, 0.9f), 0, 0.5f);
            foreach (var dz in new[] { -1.7f, 1.7f }) { k.Block(walnut, P(29.4f, 0, 7 + dz), V(0.6f, 0.55f, 0.55f), 0, 0.5f); k.Cyl(brass, P(29.4f, 0.55f, 7 + dz), 0.05f, 0.35f, 8); k.Cyl(warm, P(29.4f, 0.88f, 7 + dz), 0.2f, 0.28f, 12, true, 0.5f, 0.13f); }
            block(26.5f, 30, 5, 9);
            var bed = Group("Bed", V(28.2f, 0, 7)); var bb = bed.AddComponent<BoxCollider>(); bb.center = V(0, 0.5f, 0); bb.size = V(2.7f, 1.0f, 2.4f);
            var bt = Station(bed, "bed", "Bed", V(25.5f, 0, 7), 90); bt.Seat = P(28.1f, 0.6f, 7); bt.SeatYaw = 270;
            // Desk, screen and an armchair by the glass.
            k.Box(walnut, P(20.5f, 0.75f, 7), V(0.8f, 0.07f, 3), 0, 0.5f); foreach (var dz in new[] { -1.4f, 1.4f }) k.Box(brass, P(20.5f, 0.37f, 7 + dz), V(0.7f, 0.74f, 0.05f), 0, 0.5f);
            k.Box(dark, P(20.08f, 1.65f, 7), V(0.06f, 1.0f, 1.8f), 0, 0.5f); block(20, 21, 5, 9);
            Sofa(k, P(23, 0, 2.6f), 180, navy, walnut); block(21.5f, 24.5f, 2, 3);
            var win = Group("Window", V(27, 0, 0.1f)); var wb = win.AddComponent<BoxCollider>(); wb.center = V(0, 1.7f, 0); wb.size = V(5, 2.7f, 0.3f);
            Station(win, "window", "Runway view", V(27, 0, 1.3f), 180);
            // A rug, two chairs at a round table, art over the bed, a minibar and a wardrobe of slatted walnut.
            Look.Ground(root, new Rect(O.x + 22, O.z + 4.6f, 5.4f, 4.8f), 0.006f, Look.Carpet("#C9BBA3"), "Rug");
            k.Cyl(brass, P(23, 0, 10.6f), 0.06f, 0.7f, 8); k.Cyl(walnut, P(23, 0.7f, 10.6f), 0.55f, 0.05f, 20); k.Cyl(brass, P(23.1f, 0.75f, 10.5f), 0.09f, 0.26f, 10, true, 0.5f, 0.05f);
            foreach (var dz in new[] { -1.0f, 1.0f }) { k.Box(navy, P(23, 0.42f, 10.6f + dz), V(0.6f, 0.14f, 0.6f), 0, 0.5f); k.Box(navy, P(23, 0.78f, 10.6f + dz * 1.28f), V(0.6f, 0.6f, 0.12f), 0, 0.5f); foreach (var dx in new[] { -0.24f, 0.24f }) foreach (var ez in new[] { -0.24f, 0.24f }) k.Box(brass, P(23 + dx, 0.18f, 10.6f + dz + ez), V(0.04f, 0.36f, 0.04f), 0, 0.5f); }
            block(22.4f, 23.6f, 9, 12);
            foreach (var (z, hex, hex2) in new[] { (5.9f, "#D8C6A4", "#C46A45"), (8.1f, "#D8C6A4", "#4F7F8F") })
            {
                k.Box(brass, P(29.96f, 2.35f, z), V(0.05f, 1.0f, 1.5f), 0, 0.5f); k.Box(Look.Paint(hex), P(29.92f, 2.35f, z), V(0.04f, 0.9f, 1.4f), 0, 0.5f);
                for (int i = 0; i < 3; i++) k.Tri(Look.Paint(i == 1 ? hex2 : "#26394F"), P(29.89f - i * 0.004f, 1.92f, z + 0.05f + i * 0.35f), P(29.89f - i * 0.004f, 2.35f + (i % 2) * 0.22f, z - 0.3f + i * 0.35f), P(29.89f - i * 0.004f, 1.92f, z - 0.62f + i * 0.35f), Vector2.zero, Vector2.up, Vector2.right);
            }
            k.Block(walnut, P(20.5f, 0, 12.4f), V(0.9f, 2.6f, 3.2f), 0, 0.5f); for (int i = 0; i < 16; i++) k.Box(dark, P(20.97f, 1.3f, 10.95f + i * 0.194f), V(0.03f, 2.4f, 0.03f), 0, 0.5f);
            k.Block(walnut, P(20.5f, 0, 4.2f), V(0.8f, 0.9f, 1.4f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#DDEBFF")), P(20.92f, 0.45f, 4.2f), V(0.03f, 0.6f, 1.1f), 0, 0.5f); for (int i = 0; i < 5; i++) k.Cyl(Shapes.Mat(Shapes.Hex(new[] { "#8A3B2A", "#C49A4A", "#3E6B4F", "#E9E1D3", "#4F6F94" }[i]), 0.8f), P(20.4f, 0.9f, 3.75f + i * 0.22f), 0.05f, 0.28f, 8);
            for (float x = 21; x < 30; x += 2.2f) foreach (var z in new[] { 3f, 8f, 13f }) k.Cyl(warm, P(x, 3.13f, z), 0.09f, 0.04f, 10);
            block(20, 21, 3, 5); block(20, 21, 10, 14);
            // The bathroom corner: a glass shower and a stone sink.
            var tile = Look.Tile("#E4E7E6", "#C2C8C8", 2);
            k.Box(tile, P(29.95f, 1.5f, 12.8f), V(0.1f, 3, 3.6f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#BFD8E0"), 0.95f), P(28.2f, 1.1f, 11.2f), V(3.4f, 2.2f, 0.05f), 0, 0.5f);
            k.Tube(brass, P(29.8f, 2.3f, 12.4f), P(29.2f, 2.35f, 12.4f), 0.03f, 6); k.Cyl(brass, P(29.2f, 2.28f, 12.4f), 0.14f, 0.05f, 12); k.Block(linen, P(27.6f, 0, 14.6f), V(1.6f, 0.85f, 0.6f), 0, 0.5f); k.Box(steel, P(27.6f, 1.7f, 15.0f), V(1.4f, 1.1f, 0.05f), 0, 0.5f);
            block(26.5f, 30, 11, 12); block(26.8f, 28.4f, 14, 15);
            var sh = Group("Shower", V(29.2f, 0, 12.6f)); var sb = sh.AddComponent<BoxCollider>(); sb.center = V(0, 1.2f, 0); sb.size = V(1.4f, 2.4f, 1.6f);
            Station(sh, "shower", "Shower", V(28.4f, 0, 12.8f), 90);
        }

        void Pool(Kit k, Material stone, Material glass, Material linen, Material steel, System.Action<float, float, float, float> block)
        {
            var teak = Look.Wood("#A9774B", 1); var water = Shapes.Mat(Shapes.Hex("#35B3CC"), 0.96f); var deepW = Shapes.Glow(Shapes.Hex("#49C9DD"));
            Shapes.Box(root, P(42, -0.26f, 9), V(20.6f, 0.5f, 18.6f), stone, "Slab");
            Look.Ground(root, new Rect(O.x + 32, O.z, 20, 18), 0, teak, "Pool deck");
            // Raised pool with a wide stone lip; the far edge runs over the side of the building.
            k.Box(stone, P(44.5f, 0.27f, 1.6f), V(13, 0.54f, 0.4f), 0, 0.5f); k.Box(stone, P(44.5f, 0.27f, 7.8f), V(13, 0.54f, 0.9f), 0, 0.5f); foreach (var x in new[] { 38.2f, 50.8f }) k.Box(stone, P(x, 0.27f, 4.6f), V(0.5f, 0.54f, 6.6f), 0, 0.5f);
            k.Box(water, P(44.5f, 0.46f, 4.6f), V(12.4f, 0.04f, 6.0f), 0, 0.5f);
            for (int i = 0; i < 6; i++) k.Box(deepW, P(39.6f + i * 2, 0.485f, 4.6f + (i % 2) * 1.3f - 0.6f), V(1.2f, 0.005f, 0.06f), 20 - i * 7, 0.5f);
            block(38, 51, 1, 8);
            var pool = Group("Rooftop pool", V(44.5f, 0, 4.6f)); var pb = pool.AddComponent<BoxCollider>(); pb.center = V(0, 0.3f, 0); pb.size = V(13, 0.7f, 6.8f);
            var pt = Station(pool, "pool", "Rooftop pool", V(43, 0, 8.7f), 180); pt.Seat = P(43, 0, 6.7f); pt.SeatYaw = 180; pt.SeatHeight = 0.05f;
            for (int i = 0; i < 4; i++)
            {
                float x = 40 + i * 3; bool a = i == 1;
                k.Box(teak, P(x, 0.28f, 11.4f), V(0.75f, 0.08f, 2.0f), 0, 0.5f); k.Box(linen, P(x, 0.36f, 11.3f), V(0.68f, 0.1f, 1.9f), 0, 0.5f); k.Box(linen, P(x, 0.52f, 12.2f), V(0.6f, 0.16f, 0.35f), 0, 0.5f);
                foreach (var dz in new[] { -0.8f, 0.8f }) k.Box(steel, P(x, 0.13f, 11.4f + dz), V(0.6f, 0.26f, 0.06f), 0, 0.5f);
                block(x - 0.5f, x + 0.5f, 10.4f, 12.4f);
                if (i % 2 == 0) { k.Cyl(steel, P(x + 1.5f, 0, 11.8f), 0.05f, 2.5f, 8); k.Cyl(Shapes.Mat(Shapes.Hex("#E8B04A"), 0.15f), P(x + 1.5f, 2.2f, 11.8f), 1.5f, 0.5f, 12, false, 0.5f, 0.08f); }
                if (a)
                {
                    var g = Group("Lounger", V(x, 0, 11.4f)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 0.4f, 0); b.size = V(0.8f, 0.7f, 2.1f);
                    var t = Station(g, "lounger", "Lounger", V(x + 1.0f, 0, 10.9f), 270); t.Seat = P(x, 0.42f, 11.3f); t.SeatYaw = 180;
                }
            }
            Person("sun", "Guest", "Casual3_Female", 2, 4, 3, 2, V(47, 0, 9.4f), 200, false);
            // Glass rails all round, planters, string lights, and the terminal's white peaks beyond.
            foreach (var (c, s) in new[] { (V(42, 0.6f, 0.1f), V(20, 1.2f, 0.06f)), (V(51.9f, 0.6f, 9), V(0.06f, 1.2f, 18)) }) { k.Box(glass, O + c, s, 0, 0.5f); k.Box(steel, O + V(c.x, 1.22f, c.z), V(Mathf.Max(s.x, 0.1f), 0.06f, Mathf.Max(s.z, 0.1f)), 0, 0.5f); }
            k.Box(stone, P(43.6f, 1.5f, 15.2f), V(16.8f, 3, 0.3f), 0, 0.5f);
            // The west side is a stone wall with climbing plants on cedar slats.
            k.Box(stone, P(31.9f, 1.75f, 7.5f), V(0.3f, 3.5f, 15), 0, 0.5f);
            for (int i = 0; i < 9; i++) k.Box(teak, P(32.12f, 0.5f + i * 0.34f, 7), V(0.08f, 0.12f, 12), 0, 0.5f);
            var rv = new System.Random(9); Material[] vine = { Shapes.Mat(Shapes.Hex("#4B7F46"), 0.1f), Shapes.Mat(Shapes.Hex("#6B9C55"), 0.1f), Shapes.Mat(Shapes.Hex("#C65D7B"), 0.2f) };
            for (int i = 0; i < 150; i++) { float z = 1.4f + (float)rv.NextDouble() * 11.4f, y = 0.3f + (float)rv.NextDouble() * (1.6f + 1.4f * Mathf.Abs(Mathf.Sin(z * 0.9f))); k.Box(vine[i % 11 == 0 ? 2 : i % 2], P(32.2f, y, z), V(0.12f, 0.2f, 0.24f), Quaternion.Euler(rv.Next(90), rv.Next(40) - 20, 0), Vector2.one, true, true); }
            for (int i = 0; i < 5; i++) { Planter(k, P(37.8f + i * 3.2f, 0, 14.4f), 0.8f); block(37.3f + i * 3.2f, 38.3f + i * 3.2f, 14, 15); }
            for (int i = 0; i < 22; i++) { float t = i / 21f; k.Dome(Shapes.Glow(Shapes.Hex("#FFE0A0")), P(33 + t * 18, 3.3f - Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3)) * 0.5f, 13.2f), 0.07f, 0.1f, 6, 2); }
            var field = new Rect(O.x + 38, O.z - 150, 76, 100);
            var masts = TentRoof.Rows(field, new[] { O.x + 56, O.x + 96 }, 5, 4, 0);
            TentRoof.Cloth(root, "Peaks", field, masts, -14, 17, 2.4f, true, false);
        }
    }

    /// The jet you can see from the hotel room: rolls, lifts off, and a minute later there's another.
    public class WindowJet : MonoBehaviour
    {
        Workplace w; Jet jet; Vector3 from; float t = 6;
        public void Set(Workplace place, Jet j, Vector3 start) { w = place; jet = j; from = start; }
        void Update()
        {
            if (Hall.In != w || jet == null) return;
            t = Mathf.Repeat(t + Time.deltaTime, 34);
            float s = t < 9 ? 1.3f * t * t : 105 + 23.4f * (t - 9), lift = Mathf.Max(0, s - 95);
            jet.transform.SetPositionAndRotation(from + new Vector3(s, lift * 0.24f, 0), Quaternion.Euler(-Mathf.Min(lift * 0.15f, 11), 90, 0));
            jet.GearDown(lift < 60);
        }
    }
}
