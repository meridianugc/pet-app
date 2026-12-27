using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Iron Horse Cycles: a brick motorcycle shop on Pinecrest Pass, across the road from Legends. The roll-up door
    /// is always up, so you walk or ride straight in: four bikes down one wall, the lift and the benches down the
    /// other, and the back wall hung with real parts (LifeMotoShop puts those and the bikes out as you come near).
    public partial class Town
    {
        public static readonly Rect IronArea = Rect.MinMaxRect(-189, 350, -157, 394);
        public static readonly Rect IronHall = Rect.MinMaxRect(-186, 352, -160, 374);
        public const float IronDoorX = -173, IronTop = 5.4f, IronDoorHalf = 2.7f, IronDoorTop = 3.5f;
        public static readonly Vector3 IronOut = new Vector3(-173, 0, 381), IronLift = new Vector3(-165.6f, 0.42f, 366.4f), IronCounter = new Vector3(-173, 0, 356.2f);
        public const float IronLiftYaw = 215;

        /// Where display bike i stands, down the west wall, nose to the aisle.
        public static Vector3 IronSpot(int i) => new Vector3(-182.6f, 0.17f, 370.6f - i * 3.9f);
        public const float IronSpotYaw = 62;

        public Transform IronRoot, IronInside, IronRoof;
        public readonly List<Light> IronLights = new List<Light>();

        void IronRoads() => Roads.Add(new Road { Name = "Iron Horse Lane", Horizontal = false, At = IronDoorX, From = 382, To = 400, Width = 8 });

        void IronHorse()
        {
            Transform Group(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p, false); return t; }
            IronRoot = Group("Iron Horse Cycles", root); IronInside = Group("Iron Horse inside", IronRoot); IronRoof = Group("Iron Horse roof", IronRoot);
            var H = IronHall; float top = IronTop, dx = IronDoorX, F = H.yMax;
            Material S(string set, string hex, float shine = 0.2f) => Surf.Get(set, hex) ?? Shapes.Mat(Shapes.Hex(hex), shine);
            var brick = EuroTex.Brick("#8A4A36"); var dark = EuroTex.Brick("#5C3428"); var stone = S("ashlar", "#B9AE9C"); var concrete = S("concrete", "#8C8A85"); var wood = S("timber", "#5A3B24"); var planks = S("planks", "#6B4A30");
            var iron = Pt("#1B1D20", 0.55f); var steel = Surf.Get("brushed", "#9AA0A8") ?? Pt("#9AA0A8", 0.8f); var slats = S("corrugated", "#7E858C", 0.6f); var white = S("plaster", "#D9D2C4"); var rust = Pt("#7A3B22", 0.25f);
            var k = new Kit(); var lit = Shapes.Glow(Shapes.Hex("#FFE2B0"));
            void Flush(string name, Transform to, bool shadows = true) => k.Build(to, name, shadows);

            Map.Add((IronArea, Shapes.Hex("#8FA67C"), 1)); Map.Add((H, MapBlock, 3)); Pins.Add((new Vector2(dx, 364), Shapes.Hex("#C8502A"), "Iron Horse Cycles"));

            // ----- The lot: asphalt, bike bays each side of the drive, a kerb and two planters.
            var lot = Rect.MinMaxRect(-187.5f, F, -158.5f, 393);
            Look.Ground(IronRoot, lot, 0.02f, Look.Asphalt(), "Iron Horse lot"); Map.Add((lot, MapLot, 2)); Parking.Add(lot);
            var paint = Pt("#EDE8DC", 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i <= 6; i++) k.Box(paint, V(dx + s * (5.2f + i * 1.45f), 0.03f, 385.6f), V(0.09f, 0.01f, 2.6f));
                k.Block(concrete, V(dx + s * 9.9f, 0, 392.8f), V(9.0f, 0.16f, 0.3f));
                float px = dx + s * 4.1f; k.Block(rust, V(px, 0, F + 1.0f), V(1.5f, 0.62f, 0.62f)); k.Block(S("dirt", "#4A3828"), V(px, 0.6f, F + 1.0f), V(1.4f, 0.03f, 0.52f)); Solids.Add(new Rect(px - 0.75f, F + 0.69f, 1.5f, 0.62f));
            }
            // A bench, a gas can and a lamp post with the shop's flag.
            foreach (float bz in new[] { F + 0.55f, F + 0.98f }) foreach (float bx in new[] { -182.6f, -180.6f }) k.Block(iron, V(bx, 0, bz), V(0.07f, 0.46f, 0.07f));
            for (int i = 0; i < 4; i++) k.Box(wood, V(-181.6f, 0.48f, F + 0.53f + i * 0.13f), V(2.3f, 0.04f, 0.11f), 0, 0.5f, true, true); for (int i = 0; i < 3; i++) k.Box(wood, V(-181.6f, 0.66f + i * 0.13f, F + 0.47f), V(2.3f, 0.11f, 0.04f), 0, 0.5f, true, true);
            Solids.Add(new Rect(-182.8f, F + 0.4f, 2.4f, 0.7f));
            k.Cyl(iron, V(-159.6f, 0, 391.4f), 0.16f, 0.3f, 14); k.Cyl(iron, V(-159.6f, 0.3f, 391.4f), 0.06f, 5.9f, 12); Solids.Add(new Rect(-159.8f, 391.2f, 0.4f, 0.4f));
            k.Box(Pt("#C8502A", 0.2f), V(-160.5f, 5.3f, 391.4f), V(1.6f, 1.5f, 0.02f), 0, 0.5f, true, true); k.Tube(iron, V(-159.6f, 6.08f, 391.4f), V(-161.35f, 6.08f, 391.4f), 0.02f, 8);
            Flush("Iron Horse yard", IronRoot);
            foreach (int e in new[] { 0, 1 }) Jet.Letters(IronRoot, V(-160.5f, 5.3f, 391.4f + (e == 0 ? 0.02f : -0.02f)), e == 0 ? 0 : 180, "IRON\nHORSE", "#FFF1D6", 1.5f, 0.52f);
            foreach (int s in new[] { -1, 1 }) Shapes.Ball(IronRoot, V(dx + s * 4.1f, 0.86f, F + 1.0f), 0.72f, Shapes.Mat(Shapes.Hex("#55713C"), 0.08f), "Iron Horse shrub");

            // ----- Brick shell. Openings are left out of the walls, not painted on.
            const float T = 0.36f;
            void WallX(Material m, float x0, float x1, float y0, float y1, float z, float t = T) { if (x1 - x0 > 0.01f && y1 - y0 > 0.01f) k.Box(m, V((x0 + x1) / 2, (y0 + y1) / 2, z), V(x1 - x0, y1 - y0, t), 0, 0.5f, true, true); }
            float fz = F - T / 2, par = top + 1.35f;
            var win = new[] { (-184.6f, -181.2f), (-180.2f, -176.8f), (-169.2f, -165.8f), (-164.8f, -161.4f) }; const float sill = 0.95f, head = 3.55f;
            float at = H.xMin;
            foreach (var (a, b) in new[] { win[0], win[1], (dx - IronDoorHalf, dx + IronDoorHalf), win[2], win[3] })
            {
                bool door = Mathf.Abs((a + b) / 2 - dx) < 0.1f;
                WallX(brick, at, a, 0, head, fz); if (!door) WallX(brick, a, b, 0, sill, fz); at = b;
                // Soldier course over it, a stone sill under it.
                for (float x = a + 0.05f; x < b; x += 0.115f) k.Box(dark, V(x + 0.03f, head + 0.12f, F + 0.015f), V(0.095f, 0.24f, 0.05f), 0, 0.5f, true, true);
                if (door) continue;
                k.Box(stone, V((a + b) / 2, sill, F + 0.03f), V(b - a + 0.24f, 0.12f, 0.3f), 0, 0.5f, true, true);
                // Steel sash: a frame, four by three panes, one leaf tilted open.
                float w = b - a, h = head - sill; foreach (float x in new[] { a + 0.03f, b - 0.03f }) k.Box(iron, V(x, (sill + head) / 2, fz), V(0.06f, h, 0.1f)); foreach (float y in new[] { sill + 0.09f, head - 0.03f }) k.Box(iron, V((a + b) / 2, y, fz), V(w, 0.06f, 0.1f), 0, 0.5f, true, true);
                for (int i = 1; i < 5; i++) k.Box(iron, V(a + w * i / 5, (sill + head) / 2, fz), V(0.032f, h, 0.05f)); for (int i = 1; i < 4; i++) k.Box(iron, V((a + b) / 2, sill + h * i / 4, fz), V(w, 0.032f, 0.05f), 0, 0.5f, true, true);
            }
            WallX(brick, at, H.xMax, 0, head, fz); WallX(brick, H.xMin, H.xMax, head, par, fz);
            WallX(brick, H.xMin, H.xMax, 0, par - 0.4f, H.yMin + T / 2);
            foreach (float x in new[] { H.xMin + T / 2, H.xMax - T / 2 }) k.Box(brick, V(x, (par - 0.4f) / 2, H.center.y), V(T, par - 0.4f, H.height - 2 * T), 0, 0.5f, true, true);
            // Stone base, pilasters, a stepped cornice and the coping.
            foreach (var (a, b) in new[] { (H.xMin, dx - IronDoorHalf), (dx + IronDoorHalf, H.xMax) }) k.Box(stone, V((a + b) / 2, 0.25f, F + 0.02f), V(b - a, 0.5f, 0.1f), 0, 0.5f, true, true);
            foreach (float x in new[] { H.xMin + 0.35f, -180.7f, dx - IronDoorHalf - 0.36f, dx + IronDoorHalf + 0.36f, -165.3f, H.xMax - 0.35f })
            {
                k.Box(brick, V(x, par / 2 + 0.05f, F + 0.06f), V(0.62f, par + 0.1f, 0.14f), 0, 0.5f, true, true); k.Box(stone, V(x, par + 0.18f, F + 0.02f), V(0.74f, 0.2f, 0.5f), 0, 0.5f, true, true); k.Box(stone, V(x, 0.3f, F + 0.08f), V(0.72f, 0.6f, 0.2f), 0, 0.5f, true, true);
            }
            for (int i = 0; i < 3; i++) k.Box(dark, V(H.center.x, top + 0.42f + i * 0.09f, F + 0.03f + i * 0.035f), V(H.width, 0.09f, 0.1f + i * 0.07f), 0, 0.5f, true, true);
            for (float x = H.xMin + 0.3f; x < H.xMax; x += 0.46f) k.Box(dark, V(x, top + 0.3f, F + 0.05f), V(0.16f, 0.2f, 0.12f), 0, 0.5f, true, true);
            k.Box(stone, V(H.center.x, par + 0.05f, F - 0.12f), V(H.width + 0.16f, 0.12f, 0.6f), 0, 0.5f, true, true);
            // Side windows high up, bricked frames and a drainpipe.
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? H.xMin : H.xMax;
                for (int i = 0; i < 3; i++) { float z = H.yMin + 4 + i * 7; k.Box(iron, V(x + e * 0.02f, 4.1f, z), V(0.08f, 1.0f, 2.6f), 0, 0.5f, true, true); k.Box(FarPane, V(x + e * 0.065f, 4.1f, z), V(0.02f, 0.88f, 2.48f)); for (int j = 1; j < 4; j++) k.Box(iron, V(x + e * 0.08f, 4.1f, z - 1.24f + j * 0.62f), V(0.03f, 0.9f, 0.04f)); k.Box(stone, V(x + e * 0.06f, 3.54f, z), V(0.2f, 0.1f, 2.8f), 0, 0.5f, true, true); }
                k.Tube(iron, V(x + e * 0.1f, 0.1f, H.yMin + 0.5f), V(x + e * 0.1f, par - 0.6f, H.yMin + 0.5f), 0.055f, 10);
            }
            Solids.Add(Rect.MinMaxRect(H.xMin, F - T - 0.05f, dx - IronDoorHalf, F + 0.12f)); Solids.Add(Rect.MinMaxRect(dx + IronDoorHalf, F - T - 0.05f, H.xMax, F + 0.12f));
            Solids.Add(Rect.MinMaxRect(H.xMin, H.yMin - 0.05f, H.xMax, H.yMin + T + 0.05f)); Solids.Add(Rect.MinMaxRect(H.xMin - 0.05f, H.yMin, H.xMin + T + 0.05f, F)); Solids.Add(Rect.MinMaxRect(H.xMax - T - 0.05f, H.yMin, H.xMax + 0.05f, F));
            Flush("Iron Horse walls", IronRoot);
            foreach (var (a, b) in win)
            {
                var pane = Shapes.Box(IronRoot, V((a + b) / 2, (sill + head) / 2, fz), V(b - a - 0.08f, head - sill, 0.012f), Pane, "Iron Horse window"); pane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // ----- The sign: a steel board on brackets with neon letters, gooseneck lamps over it.
            k.Box(iron, V(dx, top - 0.62f, F + 0.2f), V(10.4f, 1.25f, 0.16f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(rust, V(dx, top - 0.62f + e * 0.6f, F + 0.29f), V(10.5f, 0.07f, 0.05f), 0, 0.5f, true, true);
            for (int i = 0; i < 5; i++) { float x = dx + (i - 2) * 2.3f; k.Tube(iron, V(x, top + 0.1f, F), V(x, top + 0.42f, F + 0.5f), 0.022f, 8); k.Tube(iron, V(x, top + 0.42f, F + 0.5f), V(x, top + 0.3f, F + 0.85f), 0.022f, 8); k.Tube(iron, V(x, top + 0.32f, F + 0.83f), V(x, top + 0.16f, F + 0.88f), 0.05f, 12, true, 0.15f); k.Tube(lit, V(x, top + 0.165f, F + 0.878f), V(x, top + 0.155f, F + 0.88f), 0.12f, 12); }
            Flush("Iron Horse sign board", IronRoot, false);
            Letters(IronRoot, V(dx, top - 0.5f, F + 0.3f), 0, "IRON HORSE", 0.86f, "#FF8A3C", 10); Letters(IronRoot, V(dx, top - 1.05f, F + 0.3f), 0, "C Y C L E S   ·   P A R T S   ·   S E R V I C E", 0.24f, "#FFE7C2", 10);
            // The roll-up door, wound up over the opening.
            k.Tube(slats, V(dx - IronDoorHalf, IronDoorTop + 0.16f, F - T - 0.3f), V(dx + IronDoorHalf, IronDoorTop + 0.16f, F - T - 0.3f), 0.26f, 18); foreach (int e in new[] { -1, 1 }) { k.Box(iron, V(dx + e * (IronDoorHalf - 0.05f), IronDoorTop / 2, fz), V(0.1f, IronDoorTop, 0.2f)); k.Box(iron, V(dx + e * IronDoorHalf, IronDoorTop + 0.16f, F - T - 0.3f), V(0.06f, 0.62f, 0.62f), 0, 0.5f, true, true); }
            for (int i = 0; i < 3; i++) k.Box(slats, V(dx, IronDoorTop - 0.03f - i * 0.09f + 0.1f, fz - 0.05f), V(IronDoorHalf * 2 - 0.1f, 0.08f, 0.03f), 0, 0.5f, true, true);
            k.Box(steel, V(dx, 0.036f, fz), V(IronDoorHalf * 2, 0.012f, T + 0.1f));
            Flush("Iron Horse door", IronRoot);

            // ----- The roof, with a skylight ridge and an air conditioner. Out of the way when you look down from above.
            k.Box(S("gravel", "#6E6C68"), V(H.center.x, top + 0.18f, H.center.y), V(H.width - 0.6f, 0.2f, H.height - 0.6f)); k.Box(planks, V(H.center.x, top + 0.04f, H.center.y), V(H.width - 0.6f, 0.06f, H.height - 0.6f), 0, 0.5f, false, true);
            for (int i = 0; i < 5; i++)
            {
                float z = H.yMin + 2.6f + i * 4.2f; float y0 = top - 0.55f, y1 = top - 0.06f;
                foreach (float y in new[] { y0, y1 }) k.Box(wood, V(H.center.x, y, z), V(H.width - 0.7f, 0.17f, 0.15f), 0, 0.5f, true, true);
                for (int j = 0; j < 12; j++) { float a = H.xMin + 0.5f + j * 2.1f; bool up = j % 2 == 0; k.Tube(wood, V(a, up ? y0 : y1, z), V(a + 2.1f, up ? y1 : y0, z), 0.055f, 6); k.Box(iron, V(a, up ? y0 : y1, z), V(0.24f, 0.2f, 0.17f), 0, 0.5f, true, true); }
            }
            k.Tube(steel, V(-168.6f, top - 0.95f, H.yMin + 0.6f), V(-168.6f, top - 0.95f, F - 1.2f), 0.24f, 18); for (int i = 0; i < 6; i++) { k.Tube(steel, V(-168.6f, top - 0.95f, H.yMin + 2 + i * 3.4f), V(-168.6f, top - 0.95f, H.yMin + 2.08f + i * 3.4f), 0.262f, 18); k.Tube(iron, V(-168.6f, top - 0.72f, H.yMin + 2.04f + i * 3.4f), V(-168.6f, top, H.yMin + 2.04f + i * 3.4f), 0.01f, 5, false); }
            // Pendant lamps: over the bikes, the bench and the counter.
            var lamps = new List<Vector3>(); for (int i = 0; i < 4; i++) { var p = IronSpot(i); lamps.Add(V(p.x + 0.5f, 3.35f, p.z)); lamps.Add(V(-164.2f, 3.35f, p.z)); }
            for (int i = -1; i <= 1; i++) lamps.Add(V(dx + i * 1.9f, 3.0f, IronCounter.z)); foreach (float z in new[] { 362f, 368f }) lamps.Add(V(dx, 3.7f, z));
            foreach (var p in lamps) { k.Tube(iron, p + V(0, 0.2f, 0), V(p.x, top, p.z), 0.008f, 5, false); k.Tube(iron, p + V(0, 0.24f, 0), p + V(0, 0.14f, 0), 0.05f, 14, true, 0.07f); k.Tube(Pt("#2E4A3C", 0.6f), p + V(0, 0.15f, 0), p, 0.07f, 18, false, 0.25f); k.Tube(lit, p + V(0, 0.02f, 0), p + V(0, 0.01f, 0), 0.2f, 16); }
            Flush("Iron Horse ceiling", IronRoof, false);
            Fit.Make(IronRoof, "acUnit", V(-180, top + 0.28f, 358), 0, V(1.6f, 1.1f, 1.1f), 1);

            // ----- Inside: sealed concrete with a checkered aisle, plaster over brick, a rail along the walls.
            k.Ground(S("concrete", "#7C7B78", 0.5f), Rect.MinMaxRect(H.xMin + T, H.yMin + T, H.xMax - T, F), 0.03f, 0.5f);
            var ca = Pt("#17181A", 0.6f); var cb = Pt("#D8D3C6", 0.6f); const float sq = 0.45f;
            for (int i = 0; i < 8; i++) for (int j = 0; j < 38; j++) k.Quad((i + j) % 2 == 0 ? ca : cb, V(dx + (i - 4) * sq, 0.036f, F - T - (j + 1) * sq), V(dx + (i - 4) * sq, 0.036f, F - T - j * sq), V(dx + (i - 3) * sq, 0.036f, F - T - j * sq), V(dx + (i - 3) * sq, 0.036f, F - T - (j + 1) * sq), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            foreach (int e in new[] { -1, 1 })
            {
                float x = e < 0 ? H.xMin + T + 0.02f : H.xMax - T - 0.02f; k.Box(wood, V(x, 0.62f, H.center.y), V(0.05f, 1.18f, H.height - 2 * T), 0, 0.5f, true, true); k.Box(iron, V(x - e * 0.03f, 1.23f, H.center.y), V(0.05f, 0.07f, H.height - 2 * T), 0, 0.5f, true, true);
                k.Box(white, V(x + e * 0.01f, 1.25f + (top - 1.25f) / 2, H.center.y), V(0.02f, top - 1.25f, H.height - 2 * T));
            }
            // The parts wall: black slatwall in a steel frame, lit from the top.
            float bz0 = H.yMin + T; k.Box(iron, V(dx, 2.45f, bz0 + 0.03f), V(13.4f, 3.3f, 0.06f), 0, 0.5f, true, true); for (int i = 0; i < 16; i++) k.Box(Pt("#2A2D31", 0.4f), V(dx, 0.93f + i * 0.2f, bz0 + 0.075f), V(13.2f, 0.17f, 0.03f), 0, 0.5f, true, true);
            k.Box(Shapes.Glow(Shapes.Hex("#FFDCA8")), V(dx, 4.14f, bz0 + 0.14f), V(13.2f, 0.035f, 0.05f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Box(rust, V(dx + e * 6.72f, 2.45f, bz0 + 0.05f), V(0.1f, 3.4f, 0.14f), 0, 0.5f, true, true);
            foreach (float x in new[] { (H.xMin + T + dx - 6.8f) / 2, (H.xMax - T + dx + 6.8f) / 2 }) k.Box(wood, V(x, 1.25f, bz0 + 0.02f), V(5.6f, 2.45f, 0.05f), 0, 0.5f, true, true);
            // Plinths for the four bikes: checker plate with a lit edge.
            for (int i = 0; i < 4; i++)
            {
                var p = IronSpot(i); var turn = Quaternion.Euler(0, IronSpotYaw, 0); k.Box(iron, V(p.x, 0.085f, p.z), V(1.35f, 0.13f, 2.9f), turn, Vector2.one * 0.5f); k.Box(Pt("#4A4E54", 0.85f), V(p.x, 0.158f, p.z), V(1.27f, 0.02f, 2.82f), turn, Vector2.one * 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#FF8A3C")), V(p.x, 0.055f, p.z), V(1.38f, 0.025f, 2.93f), turn, Vector2.one * 0.5f); for (int a = 0; a < 7; a++) for (int b = 0; b < 15; b++) k.Box(steel, V(p.x, 0.17f, p.z) + turn * V((a - 3) * 0.18f, 0, (b - 7) * 0.19f), V(0.07f, 0.006f, 0.02f), turn * Quaternion.Euler(0, (a + b) % 2 * 90 - 45, 0), Vector2.one * 0.5f);
            }
            // The lift: a table on scissor legs with a ramp, a wheel chock and tie-down rails.
            {
                var q = Quaternion.Euler(0, IronLiftYaw, 0); var c = V(IronLift.x, 0, IronLift.z); var blue = Pt("#B3322A", 0.55f); Vector3 L(float x, float y, float z) => c + q * V(x, y, z);
                k.Box(iron, L(0, 0.05f, 0), V(0.72f, 0.05f, 1.7f), q, Vector2.one * 0.5f); k.Box(blue, L(0, IronLift.y - 0.045f, 0), V(0.86f, 0.09f, 2.5f), q, Vector2.one * 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(blue, L(e * 0.3f, 0.08f, -0.8f), L(e * 0.3f, IronLift.y - 0.1f, 0.8f), 0.035f, 8); k.Tube(blue, L(e * 0.25f, 0.08f, 0.8f), L(e * 0.25f, IronLift.y - 0.1f, -0.8f), 0.035f, 8); k.Tube(steel, L(e * 0.46f, IronLift.y + 0.04f, -1.2f), L(e * 0.46f, IronLift.y + 0.04f, 1.2f), 0.014f, 8); foreach (float z in new[] { -1.2f, 0, 1.2f }) k.Tube(steel, L(e * 0.46f, IronLift.y - 0.04f, z), L(e * 0.46f, IronLift.y + 0.04f, z), 0.012f, 6); }
                k.Tube(steel, L(0, 0.1f, -0.2f), L(0, IronLift.y - 0.1f, 0.35f), 0.05f, 12); k.Box(iron, L(0, IronLift.y / 2, -1.62f), V(0.7f, 0.03f, 0.95f), q * Quaternion.Euler(-24, 0, 0), Vector2.one * 0.5f, true, true);
                var r = new Rect(c.x - 0.95f, c.z - 1.15f, 1.9f, 2.3f); Solids.Add(r); Car.Solids.Add(r);
            }
            Flush("Iron Horse floor", IronInside, false);
            var was = Fit.Look; Fit.Look = new Decor { Wood = "#5A3B24", Front = "#A8322B", Accent = "#C8502A", Top = "#2A2522", Seat = "#3A2418", Leg = "#1B1D20", Steel = true };
            void Put(string n, float x, float y, float z, float yaw, Vector3 size, int seed = 1, bool solid = true)
            {
                if (Fit.Make(IronInside, n, V(x, y, z), yaw, size, seed) == null || !solid) return;
                bool turned = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float w = turned ? size.z : size.x, d = turned ? size.x : size.z; Solids.Add(new Rect(x - w / 2, z - d / 2, w, d));
            }
            float ex = H.xMax - T;                                             // the working wall, on the east side
            Put("workbench", ex - 0.42f, 0.03f, 365.6f, 90, V(3.2f, 0.95f, 0.75f)); Put("pegTools", ex - 0.03f, 1.35f, 365.6f, 90, V(3.2f, 1.3f, 0.05f), 1, false); Put("toolChest", ex - 0.35f, 0.03f, 368.3f, 90, V(1.25f, 1.45f, 0.6f)); Put("compressor", ex - 0.45f, 0.03f, 362.6f, 90, V(1.3f, 0.95f, 0.6f));
            Put("oilDrum", ex - 0.4f, 0.03f, 361.2f, 0, V(0.58f, 0.88f, 0.58f)); Put("oilDrum", ex - 0.42f, 0.03f, 360.5f, 0, V(0.58f, 0.88f, 0.58f), 2); Put("floorJack", -167.7f, 0.03f, 363.6f, 30, V(0.4f, 0.4f, 0.9f), 1, false); Put("drainPan", -166.9f, 0.03f, 367.9f, 0, V(0.45f, 0.14f, 0.45f), 1, false);
            for (int s = 0; s < 3; s++) for (int i = 0; i < 4 - s; i++) Put("debris-tire", ex - 0.42f, 0.03f + i * 0.17f, 359.4f - s * 0.72f, 0, V(0.66f, 0.17f, 0.66f), s, i == 0);
            Put("glassCounter", dx, 0.03f, IronCounter.z, 180, V(4.4f, 1.05f, 0.7f)); Put("computerScreen", dx + 1.5f, 1.08f, IronCounter.z - 0.05f, 0, V(0.5f, 0.42f, 0.2f), 1, false);
            Put("helmetRack", H.xMin + T + 0.02f, 1.3f, 355.8f, 270, V(2.6f, 1.2f, 0.3f), 1, false); Put("mannequin", -184.6f, 0.03f, 353.4f, 200, V(0.55f, 1.75f, 0.45f)); Put("mannequin", -183.2f, 0.03f, 353.4f, 170, V(0.55f, 1.75f, 0.45f), 2);
            Put("loungeSofa", -163.4f, 0.03f, 372.6f, 0, V(2.1f, 0.8f, 0.9f)); Put("tableCoffee", -163.4f, 0.03f, 371.2f, 0, V(1.1f, 0.4f, 0.55f)); Put("jukebox", -161.0f, 0.03f, 354.0f, 180, V(0.95f, 1.6f, 0.65f)); Put("vending", -163.0f, 0.03f, 353.0f, 180, V(1.0f, 1.9f, 0.8f), 1);
            Fit.Look = was;
            // Neon inside: the name over the parts, and a bike in one line of light on the east wall.
            Letters(IronInside, V(dx, 4.62f, bz0 + 0.12f), 0, "BUILT  TO  BE  RIDDEN", 0.52f, "#FF6A2C", 9);
            {
                var orange = Shapes.Glow(Shapes.Hex("#FF8A3C")); var blue = Shapes.Glow(Shapes.Hex("#6FD3FF")); float x = H.xMin + T + 0.12f; Vector3 W(float a, float b) => V(x, 3.2f + b, 364.8f - a);
                void Line(Material m, params (float a, float b)[] p) { for (int i = 0; i + 1 < p.Length; i++) k.Tube(m, W(p[i].a, p[i].b), W(p[i + 1].a, p[i + 1].b), 0.02f, 6); }
                foreach (float cx in new[] { -1.05f, 1.1f }) for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13, b = (i + 1) * Mathf.PI / 13; k.Tube(blue, W(cx + Mathf.Cos(a) * 0.45f, -0.35f + Mathf.Sin(a) * 0.45f), W(cx + Mathf.Cos(b) * 0.45f, -0.35f + Mathf.Sin(b) * 0.45f), 0.02f, 6); }
                Line(orange, (1.1f, -0.35f), (0.5f, 0.55f), (0.2f, 0.85f)); Line(orange, (0.5f, 0.5f), (0.1f, 0.6f), (-0.3f, 0.25f), (-0.9f, 0.28f), (-1.25f, 0.5f)); Line(orange, (0.42f, 0.4f), (0.25f, -0.4f), (-0.45f, -0.4f), (-1.05f, -0.35f), (-0.35f, 0.2f)); Line(orange, (-0.1f, -0.2f), (-0.6f, -0.55f), (-1.5f, -0.5f));
                k.Box(iron, V(x - 0.09f, 3.2f, 364.8f), V(0.04f, 2.3f, 3.9f), 0, 0.5f, true, true); Flush("Iron Horse neon", IronInside, false);
            }
            foreach (var (p, hex, r) in new[] { (V(-181.5f, 3.6f, 366), "#FFE6C4", 10f), (V(-164.8f, 3.6f, 365.5f), "#FFF1DC", 10f), (V(dx, 3.6f, 356.5f), "#FFE0B8", 9f) })
            {
                var l = new GameObject("Iron Horse light").AddComponent<Light>(); l.transform.SetParent(IronInside, false); l.transform.position = p; l.type = LightType.Point; l.range = r; l.intensity = 5.5f; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; l.enabled = false; IronLights.Add(l);
            }
        }
    }
}
