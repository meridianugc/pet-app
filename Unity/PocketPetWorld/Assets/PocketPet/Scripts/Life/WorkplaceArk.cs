using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 6, the Ark: a shelter for the richest people alive. You come in by a Deep Line station, past a round blast
    /// door that rolls aside like a coin, into a walled garden under a painted sky where it's always four in the afternoon.
    /// The farm, the theater, the pool and your own suite open off it and are furnished while you walk up to them.
    public partial class Workplace
    {
        public const float ArkW = 114, ArkD = 80;
        const float HallX0 = 10, HallX1 = 72, HallZ1 = 19, HallSpring = 5.6f, ArkGateX = 54, GateY = 1.9f, GateR = 2.75f, GateBig = 3.15f, GateZ = 18.25f, GateRoll = 7.6f;
        const float LawnX0 = 26, LawnX1 = 82, LawnZ0 = 25, LawnZ1 = 54, LawnH = 5, SkyTop = 13.5f;

        IEnumerator ArkSteps()
        {
            entryAt = P(20, 0, 17.4f); centerAt = P(54, 0, 40); Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this); Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            ArkPlan(); yield return null;
            var parts = new[] { DeepHall(HallX0, HallX1, HallZ1, HallSpring, 8.6f, 1, 46, DeepTo("ark"), 17.6f), PutTrain(P(46, 0, DeepZ), P(46 + TrainAway, 0, DeepZ), 90), ArkArrivals(), BlastDoor(), ArkHall(), SkyVault(), Garden(), GardenLife(), WingFronts() };
            foreach (var p in parts) { while (p.MoveNext()) yield return null; yield return null; }
            Station(BoxAt("Train", V(46, 1.2f, 6.4f), V(4, 2.4f, 1.6f)), "train", "The Deep Line", V(46.5f, 0, 8.5f), 180);
            HidePhoto(6, V(HallX0 + 0.09f, 1.6f, 15.4f), 90, V(11.2f, 0, 15.4f), 270);
        }

        // ---------- The plan ----------

        CutLook arkHall, arkLawn;

        void ArkPlan()
        {
            var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var stone = Surf.Get("ashlar", "#CFC3A6", 1); var walnut = Look.Wood("#5A3823", 1); var cream = Look.Paint("#E3DAC4"); var white = Look.Paint("#EFEAE0"); var steel = Surf.Get("brushed", "#A9B0B6", 1); var dark = Shapes.Mat(Shapes.Hex("#2B2F35"), 0.5f);
            // The hall of the station is a room only as far as the grid is concerned; DeepHall draws it.
            CutCells(HallX0, 7, HallX1, HallZ1); cutZones.Add((Rect.MinMaxRect(HallX0, 2, HallX1, HallZ1), 6)); CutCells(52, 19, 56, 25); cutZones.Add((Rect.MinMaxRect(52, 18.1f, 56, 25.9f), 4.4f));
            arkLawn = new CutLook { Floor = Surf.Get("grass", "#7FA25A", 1), Wall = stone, Trim = Surf.Get("ashlar", "#B9AB8A", 1), Ceiling = null };
            arkHall = new CutLook { Floor = Surf.Get("carpet", "#3E3A5C", 1), Wall = cream, Dado = walnut, Trim = bronze, Ceiling = white, DadoH = 1.15f, Panels = true };
            Cut(LawnX0, LawnZ0, LawnX1, LawnZ1, LawnH, arkLawn); Cut(22, LawnZ0, 25, LawnZ1, 3.1f, arkHall); CutGap(true, LawnZ0, 50, 58, LawnH); CutDoor(false, 25, 39, 41, 2.7f);
            Wing("farm", "The farm", Rect.MinMaxRect(83, 25, 111, 54), V(82.5f, 0, 39.5f), false, () => { Cut(83, 25, 111, 54, 5.2f, new CutLook { Floor = Surf.Get("concrete", "#B8BDB9", 1), Wall = white, Dado = Shapes.Mat(Shapes.Hex("#4F7F5B"), 0.4f), Trim = steel, Ceiling = Look.Paint("#D9DEDB"), DadoH = 0.9f }); CutDoor(false, 82, 38, 41, 2.8f); });
            Wing("stage", "The theater", Rect.MinMaxRect(54, 55, 82, 77), V(67.5f, 0, 54.5f), true, () => { Cut(54, 55, 82, 77, 8.6f, new CutLook { Floor = Surf.Get("carpet", "#5B1D2B", 1), Wall = Look.Paint("#7A2B35"), Dado = Look.Wood("#3A2217", 1), Trim = Shapes.Mat(Shapes.Hex("#CDA24B"), 0.8f), Ceiling = Look.Paint("#4A1F2A"), DadoH = 1.4f, Panels = true }); CutDoor(true, 54, 66, 69, 2.8f); });
            Wing("pool", "The baths", Rect.MinMaxRect(26, 55, 52, 77), V(38.5f, 0, 54.5f), true, () => { Cut(26, 55, 52, 77, 6.2f, new CutLook { Floor = null, Wall = Look.Tile("#EAF0EC", "#B9C9C6", 2.5f), Dado = Look.Tile("#2E7F86", "#1D5A60", 2.5f), Trim = bronze, Ceiling = Look.Paint("#DDE9E8"), DadoH = 1.2f }); CutDoor(true, 54, 37, 40, 2.8f); });
            Wing("suite", "Your suite", Rect.MinMaxRect(2, 27, 21, 45), V(21.5f, 0, 34), false, () => { SuitePlan(); CutDoor(false, 21, 33, 35, 2.5f); });
            CutTheRest(); foreach (var h in Houses) WingCells(h, true);
        }

        /// A part of the Ark that's furnished as you walk up. door is the middle of its doorway; alongX says which way the wall runs.
        void Wing(string id, string name, Rect area, Vector3 door, bool alongX, System.Action rooms)
        {
            var h = new BlockHouse { Id = id, Name = name, Area = area, AlongX = alongX, Door = O + door, F = new BlockSide { S = 1 }, Rooms0 = cutRooms.Count, Doors0 = cutDoors.Count }; rooms(); h.Rooms1 = cutRooms.Count; h.Doors1 = cutDoors.Count; Houses.Add(h);
        }

        float WingWide(BlockHouse h) { var (_, _, a, b, _, _) = cutDoors[h.Doors1 - 1]; return b - a; }

        void WingCells(BlockHouse h, bool shut)
        {
            var (alongX, cell, a, b, _, _) = cutDoors[h.Doors1 - 1]; for (float u = a + 0.5f; u < b; u++) Grid.Block(HouseGrid.ToCell(alongX ? P(u, 0, cell + 0.5f) : P(cell + 0.5f, 0, u)), shut); h.Shut = shut;
        }

        /// Furnishes the wing you're walking up to, and slides its doors apart when it's ready for you.
        public void ArkTick(Vector3 me, float dt, double room, System.Action<BlockHouse> wire)
        {
            BlockHouse next = null; float best = 24;
            foreach (var h in Houses)
            {
                float gap = HouseGap(h, me); if (!h.Ready && gap < best) { best = gap; next = h; } if (h.Ready && !h.Wired) { h.Wired = true; wire(h); }
                if (h.Ready && h.Inside != null) { bool show = gap < (h.Inside.gameObject.activeSelf ? 32 : 29); if (h.Inside.gameObject.activeSelf != show && (show || h.Open <= 0)) h.Inside.gameObject.SetActive(show); }
                bool want = h.Ready && h.Inside.gameObject.activeSelf && new Vector2(me.x - h.Door.x, me.z - h.Door.z).sqrMagnitude < 4.6f * 4.6f; if (want == h.Open >= 1 && (want || h.Open <= 0)) continue;
                SlideWing(h, Mathf.MoveTowards(h.Open, want ? 1 : 0, dt * 1.6f));
            }
            if (next == null) return; var clock = System.Diagnostics.Stopwatch.StartNew(); do HouseSome(next); while (!next.Ready && clock.Elapsed.TotalMilliseconds < room);
        }

        public void SlideWing(BlockHouse h, float open)
        {
            h.Open = open; float w = WingWide(h) / 2, d = w / 2 + (w - 0.06f) * Mathf.SmoothStep(0, 1, open); var way = h.AlongX ? Vector3.right : Vector3.forward; h.Left.position = h.Door - way * d; h.Right.position = h.Door + way * d; bool shut = open < 0.4f; if (shut != h.Shut) WingCells(h, shut);
        }

        // ---------- Walls with a round hole in them ----------

        /// A wall along x at z, from x0 to x1 and up to h, with the gate's round hole in it. face -1 is seen from smaller z.
        void RoundWall(Kit k, Material m, float z, float x0, float x1, float h, int face)
        {
            const int n = 28; float half = Mathf.Sqrt(GateR * GateR - GateY * GateY);
            void Piece(float a, float b, float ya0, float ya1, float yb0, float yb1) { Vector3 p = P(a, ya0, z), q = P(a, ya1, z), r = P(b, yb1, z), s = P(b, yb0, z); Vector2 U(Vector3 v) => new Vector2(v.x, v.y) * 0.5f; if (face < 0) k.Quad(m, p, q, r, s, U(p), U(q), U(r), U(s)); else k.Quad(m, s, r, q, p, U(s), U(r), U(q), U(p)); }
            Piece(x0, ArkGateX - GateR, 0, h, 0, h); Piece(ArkGateX + GateR, x1, 0, h, 0, h);
            for (int i = 0; i < n; i++)
            {
                float a = -Mathf.Cos(i * Mathf.PI / n) * GateR, b = -Mathf.Cos((i + 1) * Mathf.PI / n) * GateR, ra = Mathf.Sqrt(Mathf.Max(0, GateR * GateR - a * a)), rb = Mathf.Sqrt(Mathf.Max(0, GateR * GateR - b * b)); Piece(ArkGateX + a, ArkGateX + b, GateY + ra, h, GateY + rb, h);
                if ((a + b) / 2 < -half || (a + b) / 2 > half) Piece(ArkGateX + a, ArkGateX + b, 0, Mathf.Max(0, GateY - ra), 0, Mathf.Max(0, GateY - rb));
            }
        }

        // ---------- The way in ----------

        IEnumerator ArkArrivals()
        {
            var end = DeepTo("ark"); var tile = Look.Tile("#E4DFD0", "#B4AC98", 2.5f); var band = Look.Tile(end.Hex, "#1D2A2A", 2.5f); var stone = Surf.Get("marble", "#C9C0AC", 1); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var dark = Surf.Get("concrete", "#4B4F54", 1); var steel = Surf.Get("brushed", "#8C949B", 1); var k = new Kit();
            // The wall behind the platform, with gaps for the stairs, the elevator and the gate.
            foreach (var (a, b) in new[] { (HallX0, 12.6f), (14.4f, 18.8f), (21.2f, 50f), (58f, HallX1) }) { k.Box(tile, P((a + b) / 2, HallSpring / 2, HallZ1 + 0.05f), V(b - a, HallSpring, 0.1f), 0, 0.5f); k.Box(band, P((a + b) / 2, 0.55f, HallZ1 - 0.012f), V(b - a, 0.5f, 0.03f), 0, 0.5f); if (a < 50) k.Box(bronze, P((a + b) / 2, 0.84f, HallZ1 - 0.03f), V(b - a, 0.05f, 0.05f), 0, 0.5f, true, true); }
            k.Box(tile, P(13.5f, (2.5f + HallSpring) / 2, HallZ1 + 0.05f), V(1.8f, HallSpring - 2.5f, 0.1f), 0, 0.5f, true, true); k.Box(tile, P(20, (2.9f + HallSpring) / 2, HallZ1 + 0.05f), V(2.4f, HallSpring - 2.9f, 0.1f), 0, 0.5f, true, true); RoundWall(k, tile, HallZ1, 50, 58, HallSpring, -1);
            LevelLift(k, 20, HallZ1, "6", end.Hex); yield return null;
            // Old subway stairs, down from the Buried Block.
            var tread = Surf.Get("slabs", "#8E857A", 1); for (int i = 0; i < 12; i++) { float y = (i + 1) * 0.2f, z = HallZ1 + 0.3f + i * 0.3f; k.Box(tread, P(13.5f, y / 2, z + 0.15f), V(1.8f, y, 0.3f), 0, 0.5f); k.Box(bronze, P(13.5f, y + 0.004f, z + 0.03f), V(1.7f, 0.012f, 0.05f), 0, 0.5f); }
            foreach (var x in new[] { 12.55f, 14.45f }) { k.Box(tile, P(x, 2.4f, 21), V(0.1f, 4.8f, 4), 0, 0.5f); k.Tube(bronze, P(x < 13 ? 12.7f : 14.3f, 1.05f, 19.4f), P(x < 13 ? 12.7f : 14.3f, 3.2f, 22.6f), 0.025f, 8); k.Box(bronze, P(x + (x < 13 ? -0.02f : 0.02f), 1.3f, 18.95f), V(0.16f, 2.6f, 0.12f), 0, 0.5f, true, true); } k.Box(bronze, P(13.5f, 2.6f, 18.95f), V(2.1f, 0.18f, 0.12f), 0, 0.5f, true, true); k.Box(tile, P(13.5f, 3.9f, 21), V(1.9f, 0.1f, 4.6f), Quaternion.Euler(-28, 0, 0), Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#050606"), 0.1f), P(13.5f, 3.4f, 22.95f), V(1.9f, 2.2f, 0.08f), 0, 0.5f); yield return null;
            // The floor by the wall, round the slot the door rolls in.
            Look.Ground(root, new Rect(O.x + HallX0, O.z + 17.6f, 40, 1.4f), 0, stone, "Platform"); Look.Ground(root, new Rect(O.x + 65.6f, O.z + 17.6f, HallX1 - 65.6f, 1.4f), 0, stone, "Platform"); Look.Ground(root, new Rect(O.x + 50, O.z + 18.85f, 15.6f, 0.15f), 0, stone, "Platform");
            k.Box(dark, P(57.8f, -1.42f, GateZ), V(15.6f, 0.1f, 1.3f), 0, 0.5f); foreach (var (z, s) in new[] { (17.6f, -1), (18.85f, 1) }) k.Box(dark, P(57.8f, -0.7f, z + s * 0.05f), V(15.6f, 1.4f, 0.1f), 0, 0.5f); foreach (var (x, s) in new[] { (50f, -1), (65.6f, 1) }) k.Box(dark, P(x + s * 0.05f, -0.7f, GateZ), V(0.1f, 1.4f, 1.3f), 0, 0.5f);
            for (int i = 0; i < 40; i++) k.Box(steel, P(50.2f + i * 0.39f, -1.33f, GateZ), V(0.18f, 0.12f, 0.7f), 0, 0.5f); foreach (var (z, s) in new[] { (17.6f, -1), (18.85f, 1) }) k.Box(bronze, P(57.8f, 0.004f, z + s * 0.03f), V(15.6f, 0.014f, 0.08f), 0, 0.5f);
            // Hazard paint where a person with any sense wouldn't stand.
            var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.35f); var black = Shapes.Mat(Shapes.Hex("#1D1E20"), 0.35f); for (int i = 0; i < 26; i++) k.Box(i % 2 == 0 ? yellow : black, P(50.3f + i * 0.6f, 0.005f, 17.36f), V(0.6f, 0.01f, 0.3f), 0, 0.5f);
            for (int x = 50; x < 66; x++) for (int z = 17; z < 19; z++) if (x < 52 || x > 55) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            // A rail keeps you out of the slot.
            foreach (var (a, b) in new[] { (50f, 51.6f), (56.4f, 65.6f) }) { k.Tube(bronze, P(a, 1.0f, 17.45f), P(b, 1.0f, 17.45f), 0.025f, 8); k.Tube(bronze, P(a, 0.55f, 17.45f), P(b, 0.55f, 17.45f), 0.016f, 8); for (float x = a; x <= b + 0.01f; x += (b - a) / Mathf.Max(1, Mathf.Round((b - a) / 1.6f))) k.Cyl(bronze, P(x, 0, 17.45f), 0.028f, 1.0f, 8); }
            // A runner of violet stone down the platform, and posters for places you can only get to from here.
            foreach (var z in new[] { 9.9f, 12.9f }) k.Box(bronze, P(41, 0.006f, z), V(61.6f, 0.012f, 0.05f), 0, 0.5f); for (int i = 0; i < 20; i++) { float x = 12 + i * 3.05f; k.Box(Shapes.Mat(Shapes.Hex("#5B4A86"), 0.55f), P(x, 0.007f, 11.4f), V(0.62f, 0.014f, 0.62f), 45, 0.5f); foreach (var z in new[] { 10.5f, 12.3f }) k.Box(Shapes.Mat(Shapes.Hex("#8A7A5C"), 0.5f), P(x + 1.5f, 0.007f, z), V(0.24f, 0.014f, 0.24f), 45, 0.5f); }
            for (int i = 1; i < 4; i++) { var to = DeepEnds[i]; foreach (var (x, z, yaw) in new[] { (12 + i * 4.6f, 2.05f, 0f), (57.6f + i * 3.6f, 18.95f, 180f) }) LinePoster(k, V(x, 2.35f, z), yaw, to); } yield return null;
            var bs = Built(k, "Arrivals"); while (bs.MoveNext()) yield return null;
            Sign(P(13.5f, 2.95f, 18.9f), 180, "UP TO LOST AVENUE", "#20262B", 2.0f, 0.24f); Station(BoxAt("Subway stairs", V(13.5f, 1.2f, 19.8f), V(1.7f, 2.4f, 1.2f)), "metro", "Stairs to Lost Avenue", V(13.5f, 0, 18.4f), 0); UnderLamp(13.5f, 3.0f, 20.4f, "#FFE0B0", 5, 2.5f); Grid.Block(HouseGrid.ToCell(P(11.5f, 0, 18.5f)));
            Sign(P(37, 3.55f, 18.93f), 180, "THE ARK", "#20262B", 7.4f, 1.1f); Sign(P(37, 2.72f, 18.93f), 180, "FOR THOSE WHO SAW IT COMING", end.Hex, 5.2f, 0.34f); Sign(P(37, 1.62f, 18.93f), 180, "RESIDENTS: 1,200   ·   ROOM FOR YOU: IF YOU ASK NICELY", "#8A6A30", 6.4f, 0.3f);
            foreach (var x in new[] { 28.5f, 45.5f }) { Put(new[] { "palmPot" }, V(x, 0, 18.3f), 0, V(1.3f, 2.8f, 1.3f), false); Grid.Block(HouseGrid.ToCell(P(x, 0, 18.3f))); yield return null; } foreach (var x in new[] { 31.5f, 42.5f }) { Put(new[] { "bench" }, V(x, 0, 18.4f), 180, V(1.8f, 0.85f, 0.55f)); yield return null; }
            Person("porter", "Porter", "Suit_Male", 2, 1, 106, 0, V(48.4f, 0, 16.6f), 200, false); yield return null; Person("captain6", "The captain", "Suit_Female", 3, 5, 106, 0, V(56.6f, 0, 14.6f), 200, false); Spot("captain6", "A pilot, a mile down", V(56.6f, 1.0f, 14.6f), V(0.7f, 2, 0.7f), V(56.5f, 0, 13.1f), 0); yield return null; Person("rider1", "Resident", "OldClassy_Female", 1, 4, 104, 1, V(31.5f, 0, 18.3f), 180, true, 0.46f); yield return null; Motion.Stay(P(62, 0, 11), 250, "Suit_Female", 5); yield return null; Motion.Walker(P(16, 0, 14.5f), P(68, 0, 14.5f), "Suit_Male", 7, 0.3f, true); yield return null;
        }

        /// A travel poster in a lit bronze frame: where the line goes, in five colors.
        void LinePoster(Kit k, Vector3 at, float yaw, DeepEnd to)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => O + at + q * V(x, y, z); Material C(string h, float s = 0.3f) => Shapes.Mat(Shapes.Hex(h), s); void B(string h, float x, float y, float w, float hh, float z) => k.Box(C(h), A(x, y, z), V(w, hh, 0.012f), yaw, 0.5f, true, true); void Peak(string h, float x, float y, float w, float hh, float z) => k.Tri(C(h), A(x + w / 2, y, z), A(x, y + hh, z), A(x - w / 2, y, z), Vector2.zero, Vector2.up, Vector2.one); void Sun(string h, float x, float y, float r, float z) => k.Tube(C(h), A(x, y, z), A(x, y, z + 0.008f), r, 28);
            k.Box(Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f), A(0, 0, 0.02f), V(1.72f, 2.42f, 0.07f), yaw, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#FFEBC8")), A(0, 1.27f, 0.12f), V(1.2f, 0.04f, 0.05f), yaw, 0.5f, true, true); foreach (var s in new[] { -0.5f, 0.5f }) k.Tube(Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f), A(s, 1.2f, 0.03f), A(s, 1.29f, 0.12f), 0.012f, 6);
            if (to.Key == "pine") { B("#BFD3DC", 0, 0, 1.56f, 2.26f, 0.06f); Sun("#F5E4B0", 0.35f, 0.62f, 0.26f, 0.066f); Peak("#8FA7B4", -0.32f, -0.5f, 0.9f, 1.05f, 0.072f); Peak("#5B7685", 0.16f, -0.5f, 1.2f, 1.35f, 0.076f); Peak("#F4F6F5", 0.16f, 0.4f, 0.4f, 0.45f, 0.079f); for (int i = 0; i < 8; i++) for (int j = 0; j < 3; j++) Peak(i % 2 == 0 ? "#234B3D" : "#2F6B55", -0.63f + i * 0.18f, -0.62f + j * 0.13f, 0.26f - j * 0.06f, 0.24f, 0.083f + j * 0.002f + i % 2 * 0.007f); B("#1F3E34", 0, -0.85f, 1.56f, 0.56f, 0.1f); }
            else if (to.Key == "bay") { B("#F0CFA0", 0, 0.3f, 1.56f, 1.66f, 0.06f); Sun("#E9764A", -0.2f, 0.12f, 0.46f, 0.066f); for (int i = 0; i < 7; i++) B(i % 2 == 0 ? "#3E6076" : "#55788C", -0.68f + i * 0.226f, -0.42f + (0.3f + i * 37 % 5 * 0.16f) / 2, 0.21f, 0.3f + i * 37 % 5 * 0.16f, 0.076f); B("#2A6A94", 0, -0.7f, 1.56f, 0.56f, 0.08f); for (int i = 0; i < 6; i++) B("#E9A877", -0.2f + (i % 2 - 0.5f) * 0.1f, -0.48f - i * 0.075f, 0.6f - i * 0.07f, 0.02f, 0.09f); B("#173E58", 0, -0.98f, 1.56f, 0.3f, 0.1f); }
            else { B("#17191D", 0, 0, 1.56f, 2.26f, 0.06f); Sun("#C9A24A", 0, 0.2f, 0.58f, 0.066f); Sun("#17191D", 0, 0.2f, 0.5f, 0.072f); Sun("#C9A24A", 0, 0.2f, 0.16f, 0.078f); for (int i = 0; i < 6; i++) k.Box(C("#C9A24A", 0.8f), A(0, 0.2f, 0.08f), V(0.05f, 0.84f, 0.012f), q * Quaternion.Euler(0, 0, i * 30), Vector2.one, true, true); }
            Sign(A(0, -0.92f, 0.112f), yaw, to.Name, to.Hex, 1.3f, 0.26f);
        }

        // ---------- The blast door ----------

        Transform gate, gateBridge, gateWheel; readonly List<Transform> beacons = new List<Transform>(); Transform[] gateBolts; readonly List<Light> beaconLights = new List<Light>();
        /// 0 shut, 1 rolled aside with the bridge across.
        public float GateOpen { get; private set; } = -1;
        bool gateShut;

        /// First the bolts draw in and the wheel spins, then thirty tons of steel roll off along the rack, then the bridge slides over.
        public void BlastOpen(float t)
        {
            if (GateOpen == t || gate == null) return; GateOpen = t; float b = Mathf.Clamp01(t / 0.16f), r = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.16f, 0.86f, t)), d = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.84f, 1, t)), dist = r * GateRoll;
            gate.position = P(ArkGateX + dist, GateY, GateZ); gate.rotation = Quaternion.Euler(0, 0, -dist / GateBig * Mathf.Rad2Deg); gateWheel.localRotation = Quaternion.Euler(0, 0, -b * 540);
            for (int i = 0; i < gateBolts.Length; i++) { float a = i * Mathf.PI * 2 / gateBolts.Length; gateBolts[i].localPosition = V(Mathf.Cos(a), Mathf.Sin(a), 0) * (GateBig - 0.18f - 0.3f * b) + V(0, 0, 0.12f); }
            gateBridge.position = P(ArkGateX, Mathf.Lerp(-0.32f, 0, d), GateZ); gateBridge.gameObject.SetActive(d > 0.01f);
            bool shut = t < 0.97f; if (shut == gateShut) return; gateShut = shut; for (int x = 52; x < 56; x++) for (int z = 17; z < 19; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)), shut);
        }

        /// The amber lights turn while the door moves (or red ones while the Ark is locked down).
        public void Beacons(bool on, float time) { for (int i = 0; i < beacons.Count; i++) { if (beacons[i].gameObject.activeSelf != on) beacons[i].gameObject.SetActive(on); if (on) beacons[i].localRotation = Quaternion.Euler(0, time * 320 + i * 90, 0); if (i < beaconLights.Count) { beaconLights[i].enabled = on; if (on) beaconLights[i].intensity = 4 + 3 * Mathf.Sin(time * 11 + i * 1.6f); } } }

        IEnumerator BlastDoor()
        {
            var steel = Surf.Get("brushed", "#9AA1A8", 1); var mid = Surf.Get("brushed", "#6F777F", 1); var dark = Shapes.Mat(Shapes.Hex("#2A2F35"), 0.6f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var chrome = Shapes.Mat(Shapes.Hex("#D3D7DB"), 0.9f); var yellow = Shapes.Mat(Shapes.Hex("#E3B32E"), 0.4f); var black = Shapes.Mat(Shapes.Hex("#1D1E20"), 0.4f); var glow = Shapes.Glow(Shapes.Hex("#58E0B4")); var k = new Kit();
            // The door, around its own middle: a gear of steel plates, three steps deep.
            gate = new GameObject("Blast door").transform; gate.SetParent(root, false);
            k.Tube(mid, V(0, 0, -0.42f), V(0, 0, 0.42f), GateBig - 0.08f, 64); k.Tube(steel, V(0, 0, -0.5f), V(0, 0, -0.42f), 2.78f, 64); k.Tube(dark, V(0, 0, -0.53f), V(0, 0, -0.5f), 2.36f, 56); k.Tube(steel, V(0, 0, -0.58f), V(0, 0, -0.53f), 2.2f, 56); k.Tube(dark, V(0, 0, -0.6f), V(0, 0, -0.58f), 1.34f, 40); k.Tube(bronze, V(0, 0, -0.66f), V(0, 0, -0.6f), 1.24f, 40); k.Tube(dark, V(0, 0, -0.68f), V(0, 0, -0.66f), 1.08f, 40);
            for (int i = 0; i < 52; i++) { float a = i * Mathf.PI * 2 / 52; k.Box(i % 13 == 0 ? yellow : steel, V(Mathf.Cos(a), Mathf.Sin(a), 0) * (GateBig - 0.05f), V(0.17f, 0.2f, 0.72f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); } yield return null;
            // Studs, eight ribs, a ring of hazard paint, plates riveted between.
            for (int i = 0; i < 36; i++) { float a = (i + 0.5f) * Mathf.PI / 18; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); k.Tube(chrome, d * 2.57f + V(0, 0, -0.54f), d * 2.57f + V(0, 0, -0.49f), 0.06f, 8); }
            for (int i = 0; i < 48; i++) { float a = (i + 0.5f) * Mathf.PI / 24; k.Box(i % 2 == 0 ? yellow : black, V(Mathf.Cos(a), Mathf.Sin(a), 0) * 2.05f + V(0, 0, -0.585f), V(0.16f, 0.275f, 0.02f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector2.one, true, true); }
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); k.Box(mid, d * 1.62f + V(0, 0, -0.63f), V(0.72f, 0.3f, 0.12f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); foreach (var r in new[] { 1.4f, 1.84f }) k.Tube(chrome, d * r + V(0, 0, -0.71f), d * r + V(0, 0, -0.68f), 0.045f, 8); }
            Lizard(k, bronze, V(0, 0, -0.695f), Quaternion.Euler(0, 180, 0), 1.7f); foreach (var s in new[] { -1, 1 }) k.Tube(glow, V(s * 0.96f, 0, -0.7f), V(s * 0.96f, 0, -0.68f), 0.05f, 10);
            // The back of it, which you only see from inside.
            k.Tube(steel, V(0, 0, 0.42f), V(0, 0, 0.5f), 2.78f, 64); k.Tube(dark, V(0, 0, 0.5f), V(0, 0, 0.53f), 2.1f, 48); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(mid, V(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.5f + V(0, 0, 0.56f), V(1.3f, 0.2f, 0.1f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector2.one * 0.5f, true, true); } k.Tube(bronze, V(0, 0, 0.5f), V(0, 0, 0.64f), 0.7f, 32);
            var bs = k.BuildSteps(gate, "Door", true, true); while (bs.MoveNext()) yield return null;
            // The wheel on the back, and twelve bolts as thick as your arm.
            gateWheel = new GameObject("Wheel").transform; gateWheel.SetParent(gate, false); k = new Kit(); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, b = (i + 1) * Mathf.PI / 14; k.Tube(chrome, V(Mathf.Cos(a) * 0.55f, Mathf.Sin(a) * 0.55f, 0.86f), V(Mathf.Cos(b) * 0.55f, Mathf.Sin(b) * 0.55f, 0.86f), 0.035f, 8, false); if (i % 7 == 0) k.Tube(chrome, V(0, 0, 0.8f), V(Mathf.Cos(a) * 0.55f, Mathf.Sin(a) * 0.55f, 0.86f), 0.028f, 8); } k.Tube(bronze, V(0, 0, 0.6f), V(0, 0, 0.9f), 0.1f, 14); k.Build(gateWheel, "Rim", false).transform.localPosition = Vector3.zero;
            gateBolts = new Transform[12]; for (int i = 0; i < 12; i++) { var t = new GameObject("Bolt").transform; t.SetParent(gate, false); t.localRotation = Quaternion.Euler(0, 0, i * 30); k = new Kit(); k.Tube(chrome, V(-0.35f, 0, 0), V(0.35f, 0, 0), 0.09f, 12); k.Build(t, "Bar", false).transform.localPosition = Vector3.zero; gateBolts[i] = t; } yield return null;
            gateBridge = new GameObject("Bridge").transform; gateBridge.SetParent(root, false); k = new Kit(); k.Box(steel, V(0, -0.045f, 0), V(3.96f, 0.1f, 1.24f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) k.Box(yellow, V(s * 1.9f, 0.007f, 0), V(0.1f, 0.008f, 1.2f), 0, 0.5f); k.Build(gateBridge, "Plate", false).transform.localPosition = Vector3.zero;
            // The throat: a steel ring in the wall, and six meters of lined bore.
            k = new Kit(); const int n = 40; Vector3 R(float a, float r, float z) => P(ArkGateX + Mathf.Cos(a) * r, GateY + Mathf.Sin(a) * r, z); float cutA = Mathf.Asin(GateY / GateR);
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.Lerp(-cutA, Mathf.PI + cutA, i / (float)n), a1 = Mathf.Lerp(-cutA, Mathf.PI + cutA, (i + 1f) / n), am = (a0 + a1) / 2, len = GateR * (a1 - a0) * 1.05f; var turn = Quaternion.Euler(0, 0, am * Mathf.Rad2Deg);
                for (int q = 0; q < 4; q++) { float z0 = 19 + q * 1.5f, z1 = z0 + 1.5f; var m = i % 10 == 4 && q % 2 == 1 ? mid : steel; k.Quad(m, R(a0, GateR, z0), R(a0, GateR, z1), R(a1, GateR, z1), R(a1, GateR, z0), new Vector2(0, i * 0.2f), new Vector2(0.75f, i * 0.2f), new Vector2(0.75f, i * 0.2f + 0.2f), new Vector2(0, i * 0.2f + 0.2f)); }
                foreach (var (z, wide, deep, m) in new[] { (18.93f, 0.5f, 0.14f, mid), (20.5f, 0.12f, 0.2f, dark), (22f, 0.12f, 0.2f, dark), (23.5f, 0.12f, 0.2f, dark), (25.07f, 0.55f, 0.14f, mid) }) k.Box(m, R(am, GateR + (z < 19 || z > 25 ? wide / 2 - 0.03f : -0.03f), z), V(wide, len * (z < 19 || z > 25 ? 1.18f : 1), deep), turn, Vector2.one * 0.5f, true, true);
                foreach (var z in new[] { 21.25f, 22.75f }) k.Box(Shapes.Glow(Shapes.Hex(z < 22 ? "#CFE9FF" : "#FFF0CF")), R(am, GateR - 0.02f, z), V(0.03f, len, 0.08f), turn, Vector2.one, true, true); if (i % 2 == 0) foreach (var z in new[] { 18.85f, 25.15f }) k.Tube(chrome, R(am, GateR + 0.24f, z), R(am, GateR + 0.24f, z + (z < 19 ? 0.04f : -0.04f)), 0.045f, 8);
            }
            Look.Ground(root, new Rect(O.x + ArkGateX - 2, O.z + 19, 4, 6), 0.003f, Surf.Get("slabs", "#9BA1A6", 1), "Bore"); k.Box(dark, P(ArkGateX, 0.008f, 22), V(1.3f, 0.012f, 6), 0, 0.5f); foreach (var s in new[] { -1, 1 }) k.Box(glow, P(ArkGateX + s * 1.75f, 0.014f, 22), V(0.05f, 0.02f, 5.9f), 0, 0.5f);
            // What works it from out here: a post with a glass plate to put your hand on.
            k.Box(mid, P(50.6f, 0.55f, 16.7f), V(0.34f, 1.1f, 0.26f), 0, 0.5f); k.Box(dark, P(50.6f, 1.14f, 16.66f), V(0.44f, 0.08f, 0.42f), Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); k.Box(glow, P(50.6f, 1.19f, 16.64f), V(0.26f, 0.02f, 0.26f), Quaternion.Euler(-24, 0, 0), Vector2.one, true, true); Grid.Block(HouseGrid.ToCell(P(50.6f, 0, 16.7f)));
            // And from in there: a lever, behind glass, that you hope you never need.
            k.Box(mid, P(57.6f, 1.3f, 25.13f), V(0.62f, 0.9f, 0.16f), 0, 0.5f, true, true); for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? yellow : black, P(57.35f + i * 0.1f, 1.7f, 25.22f), V(0.1f, 0.1f, 0.02f), 0, 0.5f, true, true); k.Box(dark, P(57.6f, 1.25f, 25.22f), V(0.1f, 0.5f, 0.02f), 0, 0.5f, true, true);
            var fs = Built(k, "Gate"); while (fs.MoveNext()) yield return null;
            LockLever = new GameObject("Lockdown lever").transform; LockLever.SetParent(root, false); LockLever.position = P(57.6f, 1.08f, 25.2f); k = new Kit(); k.Tube(chrome, V(0, 0, 0), V(0, 0.4f, 0.1f), 0.022f, 10); k.Tube(Shapes.Mat(Shapes.Hex("#C5302A"), 0.6f), V(0, 0.38f, 0.095f), V(0, 0.54f, 0.135f), 0.04f, 12); k.Build(LockLever, "Arm", false).transform.localPosition = Vector3.zero;
            foreach (var (x, z) in new[] { (50.8f, 18.75f), (57.2f, 18.75f), (50.8f, 25.25f), (57.2f, 25.25f) })
            {
                k = new Kit(); k.Cyl(dark, V(0, 0, 0), 0.13f, 0.06f, 14); k.Box(chrome, V(-0.03f, 0.16f, 0), V(0.02f, 0.18f, 0.16f), 0, 0.5f, true, true); k.Dome(Shapes.Glow(Shapes.Hex(z < 20 ? "#FFA62E" : "#FF4A2E")), V(0, 0.06f, 0), 0.11f, 0.2f, 14, 5); var t = new GameObject("Beacon").transform; t.SetParent(root, false); t.position = P(x, 4.55f, z); k.Build(t, "Lamp", false).transform.localPosition = Vector3.zero; beacons.Add(t); var l = UnderLamp(x, 4.3f, z + (z < 20 ? -0.6f : 0.6f), z < 20 ? "#FFA62E" : "#FF3A20", 9, 5); beaconLights.Add(l);
            }
            Beacons(false, 0); gateShut = false; GateOpen = -1; BlastOpen(0); UnderLamp(ArkGateX, 3.6f, 22, "#E6F1FF", 7, 4);
            Sign(P(50.6f, 1.62f, 16.8f), 180, "RESIDENTS AND GUESTS", "#20262B", 0.9f, 0.16f); Sign(P(57.6f, 2.02f, 25.14f), 0, "LOCKDOWN  ·  RESIDENTS ONLY", "#8E2A2A", 1.5f, 0.2f);
            var g = Station(BoxAt("Blast door", V(ArkGateX, 2, 18), V(5.4f, 4.2f, 1.6f)), "gate", "The blast door", V(51.5f, 0, 15.7f), 0); g.Touch = P(50.7f, 1.2f, 16.6f); var lever = Station(BoxAt("Lockdown", V(57.6f, 1.3f, 25.3f), V(0.9f, 1.3f, 0.6f)), "lockdown", "Lockdown lever", V(57.5f, 0, 26.5f), 180); lever.Touch = P(57.6f, 1.55f, 25.35f);
        }
        public Transform LockLever { get; private set; }

        // ---------- The corridor of suites ----------

        public static readonly (string name, string who)[] ArkNeighbors = { ("SUITE 1", "THE CROWN"), ("SUITE 2", "OIL"), ("SUITE 3", "A SENATOR, RETIRED"), ("SUITE 5", "DO NOT ASK"), ("SUITE 6", "SATELLITES"), ("SUITE 7", "THE OTHER CROWN") };

        IEnumerator ArkHall()
        {
            var k = new Kit(); var walls = CutWalls(k, 1, 2, 0, 1); while (walls.MoveNext()) yield return null; var walnut = Look.Wood("#6B452C", 1); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var dark = Look.Wood("#33201A", 1); int i = 0;
            foreach (var (x, z, yaw) in new[] { (22f, 28.5f, 90f), (22f, 43.5f, 90f), (22f, 50.5f, 90f), (25f, 28.5f, 270f), (25f, 34f, 270f), (25f, 46.5f, 270f) })
            {
                ShutDoor5(k, V(x, 0, z), yaw, null, walnut, dark); float s = yaw < 180 ? 1 : -1; Sign(P(x + s * 0.09f, 1.86f, z), yaw, ArkNeighbors[i].name, "#8A6A30", 0.5f, 0.13f); Sign(P(x + s * 0.09f, 1.66f, z), yaw, ArkNeighbors[i].who, "#33284F", 0.62f, 0.12f); i++;
                foreach (var d in new[] { -0.95f, 0.95f }) { k.Box(bronze, P(x + s * 0.06f, 1.95f, z + d), V(0.08f, 0.36f, 0.12f), 0, 0.5f, true, true); k.Cyl(Shapes.Glow(Shapes.Hex("#FFE2AE")), P(x + s * 0.13f, 1.84f, z + d), 0.055f, 0.22f, 12, true, 0.5f, 0.075f); }
            }
            for (int j = 0; j < 8; j++) { float z = 27 + j * 3.6f; RingBelow(k, bronze, P(23.5f, 3.09f, z), 0.34f, 0.42f, 24); k.Tube(Shapes.Glow(Shapes.Hex("#FFEBC8")), P(23.5f, 3.1f, z), P(23.5f, 3.06f, z), 0.34f, 24); } k.Box(bronze, P(22.35f, 0.006f, 39.5f), V(0.05f, 0.012f, 29), 0, 0.5f); k.Box(bronze, P(24.65f, 0.006f, 39.5f), V(0.05f, 0.012f, 29), 0, 0.5f);
            foreach (var (z, yaw) in new[] { (25.03f, 0f), (53.97f, 180f) }) Landscape5(k, V(23.5f, 1.75f, z), yaw, 1.7f, 1.1f, yaw > 0 ? 1 : 2);
            var b = Built(k, "Suites"); while (b.MoveNext()) yield return null; foreach (var z in new[] { 29f, 36.5f, 44f, 51f }) UnderLamp(23.5f, 2.7f, z, "#FFE3B4", 8, 4.5f);
            Sign(P(21.94f + 0.09f, 2.84f, 34), 90, "SUITE 4", "#8A6A30", 1.1f, 0.2f);
            foreach (var (x, z) in new[] { (22.6f, 31.6f), (22.6f, 36.4f), (24.5f, 53.4f) }) { Put(new[] { "pottedPlant" }, V(x, 0, z), 0, V(0.7f, 1.3f, 0.7f), false); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); yield return null; }
            Motion.Walker(P(23.5f, 0, 27), P(23.5f, 0, 52), "OldClassy_Female", 4, 0.4f, false); yield return null;
        }

        // ---------- The wings, from outside ----------

        IEnumerator WingFronts()
        {
            var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var stone = Surf.Get("ashlar", "#B9AB8A", 1); var frost = Shapes.Mat(Shapes.Hex("#B9D3CE"), 0.75f); var walnut = Look.Wood("#5A3823", 1);
            foreach (var h in Houses)
            {
                float w = WingWide(h) / 2; var (_, _, _, _, high, _) = cutDoors[h.Doors1 - 1]; float yaw = h.AlongX ? 0 : 90;
                for (int s = 0; s < 2; s++)
                {
                    var k = new Kit(); if (h.Id == "suite") { k.Box(walnut, V(0, high / 2, 0), V(w, high, 0.07f), 0, 0.5f, true, true); foreach (var z in new[] { -0.04f, 0.04f }) { foreach (var (y, hh) in new[] { (0.55f, 0.75f), (1.68f, 1.2f) }) { k.Box(bronze, V(0, y, z), V(w - 0.24f, hh, 0.014f), 0, 0.5f, true, true); k.Box(walnut, V(0, y, z * 1.15f), V(w - 0.3f, hh - 0.06f, 0.014f), 0, 0.5f, true, true); } k.Tube(bronze, V((s == 0 ? 1 : -1) * (w / 2 - 0.08f), 0.85f, z * 2.2f), V((s == 0 ? 1 : -1) * (w / 2 - 0.08f), 1.45f, z * 2.2f), 0.02f, 8); } }
                    else { k.Box(frost, V(0, high / 2, 0), V(w - 0.1f, high - 0.1f, 0.03f), 0, 0.5f, true, true); foreach (var x in new[] { -w / 2 + 0.04f, w / 2 - 0.04f }) k.Box(bronze, V(x, high / 2, 0), V(0.08f, high, 0.07f), 0, 0.5f, true, true); foreach (var y in new[] { 0.06f, 1.05f, high - 0.05f }) k.Box(bronze, V(0, y, 0), V(w, 0.09f, 0.07f), 0, 0.5f, true, true); foreach (var z in new[] { -0.05f, 0.05f }) k.Tube(bronze, V((s == 0 ? 1 : -1) * (w / 2 - 0.14f), 0.8f, z), V((s == 0 ? 1 : -1) * (w / 2 - 0.14f), 1.5f, z), 0.018f, 8); }
                    var t = new GameObject("Wing door").transform; t.SetParent(root, false); t.rotation = Quaternion.Euler(0, yaw == 0 ? 0 : -90, 0); var leaf = k.Build(t, "Leaf", false).transform; leaf.localPosition = Vector3.zero; leaf.localRotation = Quaternion.identity; if (s == 0) h.Left = t; else h.Right = t;
                }
                SlideWing(h, 0); yield return null; if (h.Id == "suite") continue;
                // A stone porch round the door on the garden side, with the name cut in it.
                var p = new Kit(); Vector3 A(float x, float y, float z) => h.Door + (h.AlongX ? V(x, y, -0.5f - z) : V(-0.5f - z, y, x)); Vector3 S(float x, float y, float z) => h.AlongX ? V(x, y, z) : V(z, y, x);
                foreach (var s in new[] { -1, 1 }) { p.Box(stone, A(s * (w + 0.62f), 0.2f, 0.3f), S(0.78f, 0.4f, 0.7f), 0, 0.5f, true, true); p.Cyl(stone, A(s * (w + 0.62f), 0.4f, 0.3f), 0.26f, high - 0.35f, 20, false, 0.5f, 0.22f); p.Box(stone, A(s * (w + 0.62f), high + 0.13f, 0.3f), S(0.66f, 0.22f, 0.62f), 0, 0.5f, true, true); var c = A(s * (w + 0.62f), 0, 0.3f); Grid.Block(HouseGrid.ToCell(c)); }
                p.Box(stone, A(0, high + 0.52f, 0.3f), S(w * 2 + 2.2f, 0.56f, 0.66f), 0, 0.5f, true, true); p.Box(stone, A(0, high + 0.85f, 0.33f), S(w * 2 + 2.5f, 0.12f, 0.84f), 0, 0.5f, true, true); var b = Built(p, "Porch"); while (b.MoveNext()) yield return null;
                Sign(A(0, high + 0.52f, 0.65f), h.AlongX ? 180 : 270, h.Name.ToUpper(), "#6E5A34", 3.4f, 0.4f); UnderLampAt(A(0, high - 0.4f, 1.6f), "#FFE6B8", 6, 3);
            }
        }
        void UnderLampAt(Vector3 p, string hex, float range, float power) => UnderLamp(p.x - O.x, p.y - O.y, p.z - O.z, hex, range, power);
    }
}
