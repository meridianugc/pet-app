using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 1 under the airport, Bag Works: 72 by 48 meters of belts, tugs and people in vests, where every
    /// suitcase upstairs really goes. A road for the tugs runs round five sorting loops fed from belts
    /// overhead. Lockers, the break room, the elevator, the stairs and the supervisor's office are along the north wall.
    public partial class Workplace
    {
        public static readonly float[] LoopX = { 16, 26, 36, 46, 56 };
        public const float LoopHalf = 5.5f, LoopTurn = 1.5f;
        const float LoopZ = 18, BeltDownX = 2, BeltUpX = 70;
        /// The tug road, by its middle: a loop with round corners.
        public static readonly Rect TugRoad = Rect.MinMaxRect(6, 4.6f, 66, 31.6f);

        public UnderMoves Works { get; private set; }
        /// The tug you can take: where it's parked (room spot) and which way it points.
        public static readonly Vector3 TugBay = new Vector3(34, 0, 29.4f);
        /// The three docks bags leave from, and where you stop with them.
        public static readonly (string name, Vector3 at)[] Docks = { ("Gates A", new Vector3(66, 0, 18)), ("Gates B", new Vector3(36, 0, 4.6f)), ("Gates C", new Vector3(6, 0, 20)) };

        Rect BagsRoom(float x, float z)
        {
            Rect R(float x0, float z0, float x1, float z1) => Rect.MinMaxRect(O.x + x0, O.z + z0, O.x + x1, O.z + z1);
            if (z < 36) return R(0, 0, BagsW, 36);
            if (x < 17) return R(2, 36, 16, 46);
            if (x < 36) return R(18, 36, 34, 46);
            if (x < 50) return z > 40 ? R(41.3f, 39.9f, 43.7f, 42.2f) : R(38, 34, 46, 40);
            return R(60, 36, 70, 46);
        }

        IEnumerator BagWorksSteps()
        {
            entryAt = P(42, 0, 37.5f); centerAt = P(36, 0, 20);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this);
            Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            var floor = Surf.Get("concrete", "#A09F99", 0.6f); var block = Surf.Get("brick", "#C9C7BB", 0.7f); var band = Shapes.Mat(Shapes.Hex("#2F5D50"), 0.35f); var steel = Surf.Get("brushed", "#8C9299", 1); var dark = Shapes.Mat(Shapes.Hex("#24282E"), 0.5f);
            var yellow = Shapes.Mat(Shapes.Hex("#E9BC2F"), 0.35f); var white = Shapes.Mat(Shapes.Hex("#E8E6DF"), 0.3f); var tube = Shapes.Glow(Shapes.Hex("#EEF6FF")); var deck = Surf.Get("corrugated", "#8B929A", 1); var rust = Shapes.Mat(Shapes.Hex("#8A4B2A"), 0.3f); var blue = Shapes.Mat(Shapes.Hex("#2D6CA8"), 0.45f);
            yield return null;
            Look.Ground(root, new Rect(O.x, O.z, BagsW, 40), 0, floor, "Floor");
            yield return null;

            // ----- The shell: painted block walls with a green band, a ribbed deck overhead on steel beams.
            var k = new Kit();
            void Wall(float x0, float z0, float x1, float z1, float h, Material m, bool stripe = true)
            {
                float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
                var s = alongX ? V(len, h, 0.2f) : V(0.2f, h, len);
                k.Box(m, P(cx, h / 2, cz), s, 0, 0.5f);
                if (stripe) k.Box(band, P(cx, 0.6f, cz), s + (alongX ? V(-0.02f, 1.2f - h, 0.03f) : V(0.03f, 1.2f - h, -0.02f)), 0, 0.5f);
            }
            // South, with the two belt mouths; west and east with a dock each.
            Wall(0, -0.1f, 1.2f, -0.1f, BagsH, block); Wall(2.8f, -0.1f, 33, -0.1f, BagsH, block); Wall(39, -0.1f, 69.2f, -0.1f, BagsH, block); Wall(70.8f, -0.1f, 72, -0.1f, BagsH, block);
            k.Box(block, P(2, 5, -0.1f), V(1.6f, 3.2f, 0.2f), 0, 0.5f); k.Box(block, P(70, 5, -0.1f), V(1.6f, 3.2f, 0.2f), 0, 0.5f); k.Box(block, P(2, 0.7f, -0.1f), V(1.6f, 1.4f, 0.2f), 0, 0.5f); k.Box(block, P(70, 0.7f, -0.1f), V(1.6f, 1.4f, 0.2f), 0, 0.5f); k.Box(block, P(36, 5.6f, -0.1f), V(6, 2, 0.2f), 0, 0.5f);
            Wall(-0.1f, 0, -0.1f, 17, BagsH, block); Wall(-0.1f, 23, -0.1f, 36, BagsH, block); k.Box(block, P(-0.1f, 5.6f, 20), V(0.2f, 2, 6), 0, 0.5f);
            Wall(72.1f, 0, 72.1f, 15, BagsH, block); Wall(72.1f, 21, 72.1f, 36, BagsH, block); k.Box(block, P(72.1f, 5.6f, 18), V(0.2f, 2, 6), 0, 0.5f);
            // North: doorways to the rooms, and the open lobby in front of the elevator.
            float at = 0;
            foreach (var (a, b, h) in new[] { (8f, 10f, 2.3f), (26f, 28f, 2.3f), (38f, 46f, 3.1f), (64f, 66f, 2.3f) })
            {
                Wall(at, 36.1f, a, 36.1f, BagsH, block); k.Box(block, P((a + b) / 2, (BagsH + h) / 2, 36.1f), V(b - a, BagsH - h, 0.2f), 0, 0.5f, true, true);
                foreach (var e in new[] { a, b }) k.Box(yellow, P(e, h / 2, 36.1f), V(0.1f, h, 0.26f), 0, 0.5f); k.Box(yellow, P((a + b) / 2, h, 36.1f), V(b - a + 0.1f, 0.1f, 0.26f), 0, 0.5f, true, true);
                at = b;
            }
            Wall(at, 36.1f, 72, 36.1f, BagsH, block);
            WallX(36, 0, 72, 8, 9, 26, 27, 38, 39, 40, 41, 42, 43, 44, 45, 64, 65);
            yield return null;
            k.Box(deck, P(36, BagsH + 0.1f, 18), V(72.4f, 0.12f, 36.4f), 0, 0.5f, true, true);
            for (float x = 6; x < 72; x += 10) k.Box(dark, P(x, BagsH - 0.22f, 18), V(0.24f, 0.44f, 36), 0, 0.5f, true, true);
            for (float z = 6; z < 36; z += 12) k.Box(dark, P(36, BagsH - 0.5f, z), V(72, 0.2f, 0.18f), 0, 0.5f, true, true);
            // Columns stand in line with the loops' gaps, padded at the foot where the tugs pass.
            foreach (var x in new[] { 11f, 21, 31, 41, 51, 61 }) foreach (var z in new[] { 9.5f, 26.5f })
            {
                k.Block(Surf.Get("concrete", "#9A9A95", 1), P(x, 0, z), V(0.6f, BagsH, 0.6f), 0, 0.5f); Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
                for (int i = 0; i < 4; i++) k.Block(i % 2 == 0 ? yellow : dark, P(x, i * 0.3f, z), V(0.68f, 0.3f, 0.68f), 0, 0.5f);
            }
            yield return null;
            // Lamps in long rows, pipes and cable trays between them.
            foreach (var z in new[] { 5f, 13, 23, 31 }) for (float x = 6; x < 72; x += 6) { k.Box(dark, P(x, BagsH - 0.72f, z), V(2.7f, 0.08f, 0.26f), 0, 0.5f); k.Box(tube, P(x, BagsH - 0.78f, z), V(2.5f, 0.05f, 0.16f), 0, 0.5f, false, true); }
            foreach (var (z, m, r) in new[] { (1.0f, rust, 0.14f), (1.45f, steel, 0.1f), (35.0f, blue, 0.16f), (34.5f, steel, 0.09f), (34.2f, yellow, 0.06f) }) k.Tube(m, P(0, 5.7f, z), P(72, 5.7f, z), r, 10, false);
            foreach (var x in new[] { 0.6f, 71.4f }) { k.Tube(blue, P(x, 5.4f, 0), P(x, 5.4f, 36), 0.14f, 10, false); k.Tube(steel, P(x, 5.05f, 0), P(x, 5.05f, 36), 0.08f, 8, false); }
            yield return null;

            // ----- The road: painted lanes, arrows, and a crossing in front of the elevator.
            var rd = TugRoad; const float half = 2.1f;
            foreach (var e in new[] { -half, half }) RoadLine(k, yellow, rd, e);
            for (int i = 0; i < 9; i++) k.Box(white, P(38.6f + i * 0.85f, 0.012f, 31.6f), V(0.45f, 0.012f, 3.6f), 0, 0.5f);
            foreach (var (x, z, yaw) in new[] { (22f, 31.6f, 90f), (56f, 31.6f, 90f), (66f, 25f, 180f), (52f, 4.6f, 270f), (20f, 4.6f, 270f), (6f, 11f, 0f) }) Arrow(k, white, P(x, 0.014f, z), yaw);
            foreach (var x in new[] { 32.6f, 35.4f }) k.Box(yellow, P(x - 0.5f, 0.012f, 29.4f), V(0.1f, 0.01f, 1.7f), 0, 0.5f);
            yield return null;
            foreach (var (name, d) in Docks) Dock(k, name, d, steel, dark, yellow, deck);
            yield return null;
            var shell = k.BuildSteps(root, "Bag Works", true, true); while (shell.MoveNext()) yield return null;

            // ----- Five sorting loops, each with its number, a rail, a control post and carts being loaded.
            k = new Kit();
            var belt = new Mesh[UnderLoop.Phases]; for (int i = 0; i < belt.Length; i++) { belt[i] = UnderLoop.Plates(LoopHalf, LoopTurn, i); spareMeshes.Add(belt[i]); if (i % 4 == 3) yield return null; }
            for (int i = 0; i < 5; i++)
            {
                float x = LoopX[i];
                LoopFrame(k, x, steel, dark, yellow);
                Sign(P(x, 3.0f, LoopZ), 180, (i + 1).ToString(), "#2F5D50", 0.9f, 0.9f); Sign(P(x, 3.0f, LoopZ + 0.12f), 0, (i + 1).ToString(), "#2F5D50", 0.9f, 0.9f);
                k.Box(dark, P(x, 4.6f, LoopZ + 0.06f), V(0.05f, 2.4f, 0.05f), 0, 0.5f);
                for (float gx = x - 2.5f; gx < x + 2.5f; gx += 1) for (float gz = LoopZ - 7.4f; gz < LoopZ + 7.5f; gz += 1) if (Mathf.Abs(gx + 0.5f - x) < 2.4f) Grid.Block(HouseGrid.ToCell(P(gx + 0.5f, 0, gz + 0.5f)));
                yield return null;
                var loop = new GameObject("Loop " + (i + 1)); loop.transform.SetParent(root, false);
                loop.AddComponent<UnderLoop>().Set(this, belt, P(x, 0.92f, LoopZ), 0.7f + i % 2 * 0.15f, 13, 11 + i * 17);
                yield return null;
            }
            // Belts overhead, dropping a chute to each end of every loop.
            foreach (var (z, end, sd) in new[] { (7.9f, LoopZ - LoopHalf - LoopTurn, 1), (28.0f, LoopZ + LoopHalf + LoopTurn, -1) })
            {
                Overhead(k, z, steel, dark, yellow);
                foreach (var x in LoopX) Chute(k, V(x, 4.1f, z + sd * 0.55f), V(x, 1.12f, end + sd * 0.2f), steel, dark);
                yield return null;
                Works.Line(new[] { P(sd > 0 ? 0.4f : 71.6f, 4.22f, z), P(sd > 0 ? 71.6f : 0.4f, 4.22f, z) }, 1.1f, 20, 5 + sd);
                yield return null;
            }
            for (int i = 0; i < 5; i++) { int j = i; Works.Line(new[] { P(LoopX[j], 4.12f, 8.5f), P(LoopX[j], 1.2f, LoopZ - LoopHalf - LoopTurn + 0.1f) }, 1.6f, 1, 31 + j * 7); }
            yield return null;

            // ----- The two belts through the south wall: down from the terminal, and back up to it.
            WallBelt(k, BeltDownX, steel, dark, yellow); WallBelt(k, BeltUpX, steel, dark, yellow);
            Works.Line(new[] { P(BeltUpX, 0.72f, 8.6f), P(BeltUpX, 2.16f, 0), P(BeltUpX, 2.4f, -1.4f) }, 0.8f, 3, 77);
            Sign(P(BeltUpX, 4.0f, 0.12f), 0, "TO CLAIM 4", "#2D6CDF", 2.0f, 0.5f); Sign(P(BeltDownX, 4.0f, 0.12f), 0, "FROM CLAIM 4", "#5A6068", 2.0f, 0.5f);
            for (int z = 0; z < 9; z++) foreach (var x in new[] { BeltDownX, BeltUpX }) { Grid.Block(HouseGrid.ToCell(P(x - 0.5f, 0, z + 0.5f))); Grid.Block(HouseGrid.ToCell(P(x + 0.4f, 0, z + 0.5f))); }
            var up = Group("Belt up", V(BeltUpX, 0, 8.6f)); var ub = up.AddComponent<BoxCollider>(); ub.center = V(0, 0.7f, -0.6f); ub.size = V(1.5f, 1.4f, 1.6f);
            Station(up, "beltup", "Belt to baggage claim", V(BeltUpX, 0, 9.8f), 180);
            yield return null;
            // The first scanner arch, carts waiting between the loops, stacked bins, a tool bench.
            foreach (var x in new[] { 21f, 31, 41, 51 })
            {
                UnderTug.Cart(k, P(x - 0.2f, 0, 14.6f), 0, Mathf.RoundToInt(x)); UnderTug.Cart(k, P(x - 0.2f, 0, 20.8f), 0, Mathf.RoundToInt(x) + 5);
                Block(V(x - 0.2f, 0, 14.6f), 0, V(1.3f, 1, 2.4f)); Block(V(x - 0.2f, 0, 20.8f), 0, V(1.3f, 1, 2.4f));
                yield return null;
            }
            foreach (var (x, z) in new[] { (20f, 0.9f), (24f, 0.9f), (50f, 0.9f), (54.5f, 0.9f) }) { Luggage.Trolley(k, P(x, 0, z), 90, 5, (int)x, false); Block(V(x, 0, z), 90, V(0.8f, 1, 1.8f)); }
            var loops = k.BuildSteps(root, "Belts", true, true); while (loops.MoveNext()) yield return null;
            Put(new[] { "workbench" }, V(13.5f, 0, 34.9f), 180, V(2.4f, 1.6f, 0.8f)); yield return null;
            Put(new[] { "toolChest" }, V(15.6f, 0, 35.1f), 180, V(0.9f, 1.1f, 0.6f)); Put(new[] { "oilDrum" }, V(17.2f, 0, 35.1f), 0, V(0.6f, 0.9f, 0.6f)); yield return null;
            Put(new[] { "cardboardBoxClosed" }, V(57.2f, 0, 35.0f), 12, V(0.8f, 0.7f, 0.7f)); Put(new[] { "cardboardBoxClosed" }, V(58.1f, 0, 35.1f), 80, V(0.7f, 0.6f, 0.7f)); yield return null;
            Put(new[] { "vending" }, V(36.6f, 0, 35.2f), 180, V(1.0f, 1.9f, 0.8f)); yield return null;

            // ----- Drive a tug: yours in its bay, and another crew's going round.
            var bay = Group("Tug", TugBay); PlayerTug = bay.AddComponent<UnderTug>(); PlayerTug.Set(this, P(TugBay.x, 0, TugBay.z), 90, "#E9BC2F", 3);
            var bb = bay.AddComponent<BoxCollider>(); bb.center = V(0, 0.8f, 0); bb.size = V(1.5f, 1.6f, 2.7f);
            var tugAt = Station(bay, "tug", "Bag tug", V(TugBay.x, 0, TugBay.z - 1.5f), 0); tugAt.Dynamic = false;
            yield return null;
            var crew = new GameObject("Crew tug"); crew.transform.SetParent(root, false); var other = crew.AddComponent<UnderTug>(); other.Set(this, P(14, 0, TugRoad.yMax), 90, "#D8DCE0", 3); yield return null;
            Works.Round(other, TugRoad, Avatar.Spawn(root, "Worker_Female", 2, 1, 107, 2, "Driver"));
            yield return null;
            var dispatch = Group("Dispatch", V(49, 0, 35.8f)); var db = dispatch.AddComponent<BoxCollider>(); db.center = V(0, 1.6f, 0); db.size = V(3, 1.6f, 0.3f);
            Station(dispatch, "dispatch", "Bag run board", V(49, 0, 34.7f), 0); DispatchBoard(V(49, 1.7f, 35.94f));
            var swap = Group("Loop three", V(LoopX[2], 0, LoopZ)); var sb = swap.AddComponent<BoxCollider>(); sb.center = V(0, 0.9f, 0); sb.size = V(4.4f, 1.4f, 14);
            Station(swap, "swap", "Bags on loop 3", V(LoopX[2] - 3.4f, 0, LoopZ), 90);
            yield return null;

            // ----- The rooms along the north wall.
            LevelLift(Hold(out var lift), 42, 40, "1", "#2F5D50"); yield return null;
            var hallWall = Look.Paint("#D9D6CB"); var lobbyTile = Look.Tile("#B9B4A6", "#8E897C", 1);
            foreach (var x in new[] { 37.95f, 46.05f }) lift.Box(hallWall, P(x, 1.55f, 38), V(0.1f, 3.1f, 4), 0, 0.5f);
            foreach (var x in new[] { 38.95f, 45.05f }) lift.Box(hallWall, P(x, 1.55f, 40.05f), V(2.1f, 3.1f, 0.1f), 0, 0.5f);
            lift.Box(hallWall, P(42, 3.0f, 40.05f), V(8, 0.24f, 0.1f), 0, 0.5f, true, true); lift.Box(hallWall, P(42, 3.15f, 38), V(8.2f, 0.1f, 4.2f), 0, 0.5f, true, true); lift.Box(tube, P(42, 3.08f, 38), V(2.4f, 0.04f, 0.3f), 0, 0.5f, false, true);
            lift.Box(lobbyTile, P(42, 0.01f, 38), V(8, 0.02f, 4), 0, 0.5f);
            WallZ(38, 36, 41); WallZ(46, 36, 41); WallX(40, 38, 40); WallX(40, 44, 46);
            // The stair door from the great hall.
            lift.Box(dark, P(53, 1.12f, 35.96f), V(1.3f, 2.24f, 0.08f), 0, 0.5f); lift.Box(Surf.Get("brushed", "#5D6B62", 1), P(53, 1.05f, 35.9f), V(1.05f, 2.08f, 0.06f), 0, 0.5f); lift.Box(Shapes.Glow(Shapes.Hex("#CFE9FF")), P(53, 1.6f, 35.86f), V(0.4f, 0.4f, 0.02f), 0, 0.5f); lift.Tube(steel, P(53.38f, 0.95f, 35.84f), P(53.38f, 1.2f, 35.84f), 0.018f, 8);
            Sign(P(53, 2.6f, 35.9f), 180, "STAIRS", "#2F5D50", 1.6f, 0.4f);
            var st = Group("Stairs", V(53, 0, 35.9f)); var stb = st.AddComponent<BoxCollider>(); stb.center = V(0, 1.1f, 0); stb.size = V(1.3f, 2.2f, 0.4f);
            Station(st, "stairs", "Stairs to the terminal", V(53, 0, 34.9f), 0);
            yield return null;
            var rooms = Lockers(lift, hallWall, tube); while (rooms.MoveNext()) yield return null;
            rooms = BreakRoom(lift, hallWall, tube); while (rooms.MoveNext()) yield return null;
            rooms = BagOffice(lift, hallWall, tube); while (rooms.MoveNext()) yield return null;

            // ----- The marks somebody keeps painting, and somebody else keeps not quite scrubbing off.
            var paint = Shapes.Mat(Shapes.Hex("#49B36B"), 0.2f); var faded = Shapes.Mat(Shapes.Hex("#8FA893"), 0.15f);
            foreach (var (p, yaw, size, m) in new[] { (V(9, 2.6f, 0.03f), 180f, 2.2f, paint), (V(61, 2.2f, 0.03f), 180f, 1.4f, faded), (V(0.03f, 2.4f, 29.5f), 270f, 1.9f, paint), (V(71.97f, 2.8f, 8), 90f, 2.4f, faded), (V(31.4f, 2.4f, 35.97f), 0f, 1.7f, paint), (V(60.5f, 1.9f, 35.97f), 0f, 1.0f, paint) })
                Lizard(lift, m, P(p.x, p.y, p.z), Quaternion.Euler(0, yaw, m == paint ? 14 : -8), size);
            var parts = lift.BuildSteps(root, "Rooms", true, true); while (parts.MoveNext()) yield return null;

            // ----- The shift: people loading, checking tags, walking bags about.
            int n = 0;
            foreach (var (x, z, yaw) in new[] { (19.4f, 15.2f, 270f), (29.3f, 20.6f, 270f), (33.0f, 13.2f, 90f), (43.0f, 21.4f, 90f), (49.4f, 14.8f, 270f), (59.3f, 18.4f, 270f), (12.9f, 21.0f, 90f) })
            {
                var who = Motion.Stay(P(x, 0, z), yaw, n % 2 == 0 ? "Worker_Male" : "Worker_Female", n * 3 + 2); Crowd.Add(who); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); n++;
                yield return null;
            }
            foreach (var (a, b) in new[] { (V(22.6f, 0, 11), V(22.6f, 0, 25)), (V(51, 0, 28.6f), V(31.6f, 0, 28.6f)), (V(12, 0, 33.9f), V(30, 0, 33.9f)) }) { Motion.Walker(P(a.x, 0, a.z), P(b.x, 0, b.z), n % 2 == 0 ? "Worker_Female" : "Worker_Male", n * 2 + 1, 0.4f, false); n++; yield return null; }
            foreach (var (x, z, p) in new[] { (12f, 8f, 1.5f), (36f, 8f, 1.5f), (60f, 8f, 1.5f), (12f, 27f, 1.5f), (36f, 27f, 1.5f), (60f, 27f, 1.5f) }) UnderLamp(x, 5.2f, z, "#EAF3FF", 17, p);
            UnderLamp(42, 2.6f, 37.8f, "#FFE9C9", 6, 1.1f);
        }

        /// The people on shift, who'll call you out if you aren't dressed for it.
        public readonly List<Avatar> Crowd = new List<Avatar>();
        public UnderTug PlayerTug { get; private set; }
        static Kit Hold(out Kit k) => k = new Kit();

        void RoadLine(Kit k, Material m, Rect rd, float off)
        {
            const float r = 5; float x0 = rd.xMin - off, x1 = rd.xMax + off, z0 = rd.yMin - off, z1 = rd.yMax + off, rr = r + off;
            k.Box(m, P((x0 + x1) / 2, 0.01f, z0), V(x1 - x0 - rr * 2, 0.01f, 0.1f), 0, 0.5f); k.Box(m, P((x0 + x1) / 2, 0.01f, z1), V(x1 - x0 - rr * 2, 0.01f, 0.1f), 0, 0.5f);
            k.Box(m, P(x0, 0.01f, (z0 + z1) / 2), V(0.1f, 0.01f, z1 - z0 - rr * 2), 0, 0.5f); k.Box(m, P(x1, 0.01f, (z0 + z1) / 2), V(0.1f, 0.01f, z1 - z0 - rr * 2), 0, 0.5f);
            foreach (var (cx, cz, a) in new[] { (x1 - rr, z1 - rr, 0f), (x0 + rr, z1 - rr, 90f), (x0 + rr, z0 + rr, 180f), (x1 - rr, z0 + rr, 270f) })
                for (int i = 0; i < 10; i++)
                {
                    float b = (a + 4.5f + i * 9) * Mathf.Deg2Rad; k.Box(m, P(cx + Mathf.Cos(b) * rr, 0.01f, cz + Mathf.Sin(b) * rr), V(0.1f, 0.01f, rr * 0.16f), -b * Mathf.Rad2Deg, 0.5f);
                }
        }

        static void Arrow(Kit k, Material m, Vector3 at, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0); k.Box(m, at + r * V(0, 0, -0.5f), V(0.22f, 0.01f, 1.3f), yaw, 0.5f);
            k.Tri(m, at + r * V(-0.45f, 0.005f, 0.1f), at + r * V(0, 0.005f, 0.9f), at + r * V(0.45f, 0.005f, 0.1f), Vector2.zero, Vector2.up, Vector2.right);
        }

        /// A dock in the outer wall: a striped frame, a ribbed door half up on a dark tunnel, and the square you stop in.
        void Dock(Kit k, string name, Vector3 d, Material steel, Material dark, Material yellow, Material rib)
        {
            float yaw = d.x > 60 ? 90 : d.x < 10 ? 270 : 180; var r = Quaternion.Euler(0, yaw, 0); var wall = V(d.x > 60 ? 72 : d.x < 10 ? 0 : d.x, 0, d.z < 10 ? 0 : d.z);
            Vector3 Q(float s, float y, float o) => O + wall + r * V(s, y, o);
            k.Box(Shapes.Mat(Shapes.Hex("#0D0F12"), 0.1f), Q(0, 2.3f, 2.4f), V(6.4f, 4.6f, 0.1f), yaw, 0.5f);
            foreach (var s in new[] { -3f, 3f }) { for (int i = 0; i < 9; i++) k.Box(i % 2 == 0 ? yellow : dark, Q(s, 0.26f + i * 0.51f, 0.02f), V(0.3f, 0.51f, 0.4f), yaw, 0.5f); k.Box(rib, Q(s * 1.03f, 2.3f, 1.3f), V(0.1f, 4.6f, 2.4f), yaw, 0.5f); }
            for (int i = 0; i < 13; i++) k.Box(i % 2 == 0 ? yellow : dark, Q(-2.88f + i * 0.48f, 4.6f, 0.02f), V(0.48f, 0.3f, 0.4f), yaw, 0.5f, true, true);
            for (int i = 0; i < 6; i++) k.Box(rib, Q(0, 4.3f - i * 0.28f, 0.12f), V(5.7f, 0.25f, 0.06f), yaw, 0.5f, true, true);
            k.Box(steel, Q(0, 2.72f, 0.12f), V(5.7f, 0.1f, 0.1f), yaw, 0.5f, true, true);
            for (int i = 0; i < 12; i++) k.Box(Shapes.Mat(Shapes.Hex("#30343A"), 0.6f), Q(-2.75f + i * 0.5f, 1.32f, 0.3f), V(0.47f, 2.6f, 0.02f), yaw, 0.5f);
            Sign(Q(0, 5.35f, -0.12f), yaw + 180, name.ToUpper(), "#2D6CDF", 3.6f, 0.7f);
            foreach (var (x, z, w, l) in new[] { (0f, 1.6f, 4f, 0.12f), (0f, -1.6f, 4f, 0.12f), (2f, 0f, 0.12f, 3.3f), (-2f, 0f, 0.12f, 3.3f) }) k.Box(yellow, O + d + r * V(z, 0.013f, x), V(l, 0.01f, w), yaw, 0.5f);
        }

        /// The casing of a sorting loop: a steel skirt, a rubber lip, the island in the middle and a control post.
        void LoopFrame(Kit k, float x, Material steel, Material dark, Material yellow)
        {
            const float h = 0.86f; float r1 = LoopTurn + 0.62f;
            foreach (var (z, a) in new[] { (LoopZ + LoopHalf, 0f), (LoopZ - LoopHalf, 180f) }) { k.Ring(steel, P(x, 0, z), r1, h, 14, a, a + 180); k.Ring(yellow, P(x, h - 0.12f, z), r1 + 0.012f, 0.1f, 14, a, a + 180); k.Ring(dark, P(x, h, z), r1, 0.1f, 14, a, a + 180); }
            foreach (var s in new[] { -1, 1 }) { k.Box(steel, P(x + s * (r1 - 0.03f), h / 2, LoopZ), V(0.06f, h, LoopHalf * 2), 0, 0.5f); k.Box(yellow, P(x + s * (r1 - 0.01f), h - 0.07f, LoopZ), V(0.06f, 0.1f, LoopHalf * 2), 0, 0.5f); k.Box(dark, P(x + s * (r1 - 0.03f), h + 0.05f, LoopZ), V(0.08f, 0.1f, LoopHalf * 2), 0, 0.5f); }
            k.Block(steel, P(x, 0, LoopZ), V(1.6f, h + 0.12f, LoopHalf * 2 + 0.4f), 0, 0.5f); k.Box(dark, P(x, h + 0.14f, LoopZ), V(1.7f, 0.06f, LoopHalf * 2 + 0.5f), 0, 0.5f);
            // On the island: motors, a spinning beacon's housing, a stack of tags.
            foreach (var dz in new[] { -3.6f, 0, 3.6f }) { k.Block(Shapes.Mat(Shapes.Hex("#3B6E8F"), 0.4f), P(x, h + 0.16f, LoopZ + dz), V(0.7f, 0.4f, 1.0f), 0, 0.5f); for (int i = 0; i < 5; i++) k.Box(dark, P(x, h + 0.36f, LoopZ + dz - 0.4f + i * 0.2f), V(0.74f, 0.26f, 0.05f), 0, 0.5f); }
            k.Cyl(dark, P(x, h + 0.16f, LoopZ + 5), 0.09f, 0.5f, 10); k.Cyl(Shapes.Glow(Shapes.Hex("#FF9A2E")), P(x, h + 0.66f, LoopZ + 5), 0.1f, 0.16f, 12);
            k.Block(steel, P(x + r1 + 0.22f, 0, LoopZ - 4.6f), V(0.24f, 1.15f, 0.34f), 0, 0.5f); k.Box(dark, P(x + r1 + 0.22f, 1.22f, LoopZ - 4.6f), V(0.28f, 0.22f, 0.4f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#6FE3A1")), P(x + r1 + 0.365f, 1.24f, LoopZ - 4.68f), V(0.01f, 0.08f, 0.08f), 0, 0.5f); k.Box(Shapes.Glow(Shapes.Hex("#E5482E")), P(x + r1 + 0.365f, 1.24f, LoopZ - 4.52f), V(0.01f, 0.08f, 0.08f), 0, 0.5f);
        }

        /// A belt hung from the ceiling, wall to wall, with a walkway rail along it.
        void Overhead(Kit k, float z, Material steel, Material dark, Material yellow)
        {
            k.Box(dark, P(36, 4.15f, z), V(72, 0.08f, 0.95f), 0, 0.5f, true, true);
            foreach (var s in new[] { -0.55f, 0.55f }) k.Box(steel, P(36, 4.2f, z + s), V(72, 0.34f, 0.08f), 0, 0.5f, true, true);
            for (float x = 3; x < 72; x += 6) { foreach (var s in new[] { -0.62f, 0.62f }) k.Box(steel, P(x, 5.4f, z + s), V(0.07f, 2.6f, 0.07f), 0, 0.5f); k.Box(steel, P(x, 4.0f, z), V(0.1f, 0.1f, 1.34f), 0, 0.5f, true, true); }
            foreach (var x in new[] { 11f, 31, 51 })
            {
                // A scanner the bags run through.
                k.Box(Shapes.Mat(Shapes.Hex("#DADDE1"), 0.45f), P(x, 5.05f, z), V(1.5f, 0.16f, 1.3f), 0, 0.5f, true, true); foreach (var s in new[] { -0.6f, 0.6f }) k.Box(Shapes.Mat(Shapes.Hex("#DADDE1"), 0.45f), P(x, 4.55f, z + s), V(1.5f, 1.0f, 0.1f), 0, 0.5f);
                foreach (var s in new[] { -0.76f, 0.76f }) k.Box(Shapes.Glow(Shapes.Hex("#46E08B")), P(x + s, 5.05f, z), V(0.02f, 0.06f, 0.7f), 0, 0.5f);
            }
            k.Box(yellow, P(36, 4.4f, z - 0.6f), V(72, 0.05f, 0.03f), 0, 0.5f); k.Box(yellow, P(36, 4.4f, z + 0.6f), V(72, 0.05f, 0.03f), 0, 0.5f);
        }

        /// A slide from one height to another, with sides.
        void Chute(Kit k, Vector3 a, Vector3 b, Material steel, Material dark)
        {
            var d = b - a; var rot = Quaternion.LookRotation(d.normalized, Vector3.up); var mid = O + (a + b) / 2;
            k.Box(steel, mid, V(0.95f, 0.05f, d.magnitude), rot, Vector2.one * 0.5f, true, true);
            foreach (var s in new[] { -0.5f, 0.5f }) k.Box(dark, mid + rot * V(s, 0.14f, 0), V(0.06f, 0.34f, d.magnitude), rot, Vector2.one * 0.5f, true, true);
            for (int i = 1; i < 6; i++) k.Tube(steel, O + Vector3.Lerp(a, b, i / 6f) + rot * V(-0.46f, 0.06f, 0), O + Vector3.Lerp(a, b, i / 6f) + rot * V(0.46f, 0.06f, 0), 0.035f, 8, false);
        }

        /// A belt that runs through the south wall behind a curtain of rubber strips.
        void WallBelt(Kit k, float x, Material steel, Material dark, Material yellow)
        {
            var a = V(x, 0.62f, 8.6f); var b = V(x, 2.02f, 0); var d = b - a; var rot = Quaternion.LookRotation(d.normalized, Vector3.up); var mid = O + (a + b) / 2; var rubber = Surf.Get("weave", "#1E2023", 1.4f);
            k.Box(rubber, mid, V(1.05f, 0.07f, d.magnitude), rot, Vector2.one * 0.5f, true, true);
            foreach (var s in new[] { -0.6f, 0.6f }) { k.Box(steel, mid + rot * V(s, 0.02f, 0), V(0.12f, 0.3f, d.magnitude), rot, Vector2.one * 0.5f, true, true); k.Box(yellow, mid + rot * V(s, 0.18f, 0), V(0.13f, 0.03f, d.magnitude), rot, Vector2.one * 0.5f, true, true); }
            k.Tube(dark, P(x - 0.56f, 0.6f, 8.66f), P(x + 0.56f, 0.6f, 8.66f), 0.1f, 12);
            for (float z = 1; z < 8.6f; z += 1.8f) { float y = Mathf.Lerp(b.y, a.y, z / 8.6f); foreach (var s in new[] { -0.6f, 0.6f }) k.Box(steel, P(x + s, y / 2, z), V(0.1f, y, 0.1f), 0, 0.5f); }
            // Behind the wall it goes on into a lit tunnel for a couple of meters.
            k.Box(rubber, P(x, 2.12f, -1.2f), V(1.05f, 0.07f, 2.6f), 0, 0.5f); foreach (var s in new[] { -0.85f, 0.85f }) k.Box(Surf.Get("corrugated", "#707780", 1), P(x + s, 2.5f, -1.3f), V(0.08f, 2.2f, 2.4f), 0, 0.5f);
            k.Box(dark, P(x, 3.5f, -1.3f), V(1.8f, 0.08f, 2.4f), 0, 0.5f, true, true); k.Box(dark, P(x, 2.4f, -2.5f), V(1.8f, 2.4f, 0.08f), 0, 0.5f);
            foreach (var s in new[] { -0.8f, 0.8f }) k.Box(yellow, P(x + s, 2.4f, 0.02f), V(0.14f, 2.1f, 0.34f), 0, 0.5f); k.Box(yellow, P(x, 3.42f, 0.02f), V(1.74f, 0.14f, 0.34f), 0, 0.5f, true, true);
            for (int i = 0; i < 6; i++) k.Box(Shapes.Mat(Shapes.Hex("#30343A"), 0.6f), P(x - 0.62f + i * 0.25f, 2.75f, 0.06f), V(0.23f, 1.2f, 0.015f), i * 3 - 7, 0.5f, true, true);
        }

        /// Where a rider is on the wall belt: 0 at the curtain, 1 at the end of the belt on the floor.
        public Vector3 WallBeltAt(bool down, float t) => P(down ? BeltDownX : BeltUpX, Mathf.Lerp(2.06f, 0.66f, t), Mathf.Lerp(-0.6f, 8.4f, t));

        void RoomBox(Kit k, float x0, float x1, Material wall, Material tube, string floor, string grout)
        {
            float w = x1 - x0, mx = (x0 + x1) / 2;
            Look.Ground(root, new Rect(O.x + x0, O.z + 36, w, 10), 0.004f, Look.Tile(floor, grout, 1), "Room floor");
            k.Box(wall, P(mx, 1.55f, 46.05f), V(w, 3.1f, 0.1f), 0, 0.5f); foreach (var x in new[] { x0 - 0.05f, x1 + 0.05f }) k.Box(wall, P(x, 1.55f, 41), V(0.1f, 3.1f, 10), 0, 0.5f);
            k.Box(wall, P(mx, 3.15f, 41), V(w + 0.2f, 0.1f, 10.2f), 0, 0.5f, true, true);
            // The inside face of the hall's wall, either side of the doorway.
            var trim = Shapes.Mat(Shapes.Hex("#2F5D50"), 0.35f); k.Box(trim, P(mx, 0.08f, 45.98f), V(w, 0.16f, 0.04f), 0, 0.5f); foreach (var x in new[] { x0 + 0.02f, x1 - 0.02f }) k.Box(trim, P(x, 0.08f, 41), V(0.04f, 0.16f, 10), 0, 0.5f);
            foreach (var z in new[] { 38.6f, 43.4f }) for (float x = x0 + 3; x < x1; x += 4.5f) k.Box(tube, P(x, 3.08f, z), V(1.8f, 0.04f, 0.4f), 0, 0.5f, false, true);
            WallZ((int)x0, 36, 46); WallZ((int)x1, 36, 46); WallX(46, (int)x0, (int)x1);
            UnderLamp(mx, 2.7f, 41, "#FFF1DC", 9, 1.3f);
        }

        IEnumerator Lockers(Kit k, Material wall, Material tube)
        {
            RoomBox(k, 2, 16, wall, tube, "#A9B7B2", "#7E8C87"); yield return null;
            for (int i = 0; i < 9; i++) { Put(new[] { "locker" }, V(3.2f + i * 1.42f, 0, 45.6f), 180, V(1.36f, 2.0f, 0.55f)); if (i % 3 == 2) yield return null; }
            for (int i = 0; i < 4; i++) Put(new[] { "locker" }, V(15.6f, 0, 38.2f + i * 1.42f), 270, V(1.36f, 2.0f, 0.55f)); yield return null;
            foreach (var x in new[] { 6f, 11f }) Put(new[] { "bench" }, V(x, 0, 42.6f), 0, V(2.4f, 0.48f, 0.5f)); yield return null;
            // Vests on hooks by the door: help yourself.
            var rail = Shapes.Mat(Shapes.Hex("#8C9299"), 0.6f); var vest = Shapes.Mat(Shapes.Hex("#D8E23A"), 0.25f); var orange = Shapes.Mat(Shapes.Hex("#E8772E"), 0.25f); var band = Shapes.Glow(Shapes.Hex("#D9DEE2"));
            k.Box(Look.Wood("#8A6A48", 1), P(2.05f, 1.75f, 41), V(0.05f, 0.16f, 4.4f), 0, 0.5f);
            for (int i = 0; i < 7; i++)
            {
                float z = 39.2f + i * 0.6f; var m = i % 3 == 1 ? orange : vest; k.Tube(rail, P(2.07f, 1.75f, z), P(2.2f, 1.78f, z), 0.012f, 6);
                foreach (var s in new[] { -0.12f, 0.12f }) { k.Box(m, P(2.17f, 1.36f, z + s), V(0.09f, 0.66f, 0.2f), 0, 0.5f, true, true); k.Box(m, P(2.17f, 1.72f, z + s * 0.8f), V(0.07f, 0.1f, 0.09f), 0, 0.5f); foreach (var y in new[] { 1.2f, 1.4f }) k.Box(band, P(2.17f, y, z + s), V(0.12f, 0.05f, 0.22f), 0, 0.5f); }
                k.Dome(i % 2 == 0 ? vest : orange, P(2.2f, 1.98f, z), 0.13f, 0.11f, 12, 4);
            }
            var g = Group("Vests", V(2.2f, 0, 41)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.4f, 0); b.size = V(0.5f, 1.4f, 4.4f);
            Station(g, "vests", "Crew vests", V(3.3f, 0, 41), 270); Sign(P(2.12f, 2.55f, 41), 90, "CREW ONLY", "#2F5D50", 1.8f, 0.36f);
            Poster(k, V(5.4f, 1.7f, 36.225f), 0, "BELTS DON'T BLINK", "#C9452F"); Poster(k, V(12.6f, 1.7f, 36.225f), 0, "VEST ON. EYES UP.", "#D08A1E");
            // Somebody's shoes, a bag on the bench, a hard hat on the lockers.
            Luggage.Lay(k, Luggage.Kind.Backpack, 4, P(6.5f, 0.49f, 42.6f), 30); Luggage.Lay(k, Luggage.Kind.Duffel, 2, P(10.6f, 0.49f, 42.6f), 96); foreach (var (x, m) in new[] { (4.8f, vest), (9.1f, orange), (13.2f, vest) }) { k.Cyl(m, P(x, 2.0f, 45.6f), 0.17f, 0.02f, 16); k.Dome(m, P(x, 2.02f, 45.6f), 0.13f, 0.11f, 14, 4); }
            yield return null;
        }

        /// A framed notice: words over a plain picture of a belt. yaw is the way it faces.
        void Poster(Kit k, Vector3 at, float yaw, string words, string color)
        {
            var r = Quaternion.Euler(0, yaw, 0); var frame = Shapes.Mat(Shapes.Hex("#24282E"), 0.5f); var paper = Shapes.Mat(Shapes.Hex("#EFE9DA"), 0.2f); var ink = Shapes.Mat(Shapes.Hex(color), 0.3f); var c = O + at;
            k.Box(frame, c, V(0.86f, 1.16f, 0.03f), yaw, 0.5f, true, true); k.Box(paper, c + r * V(0, 0, 0.018f), V(0.8f, 1.1f, 0.01f), yaw, 0.5f, true, true);
            k.Box(ink, c + r * V(0, -0.2f, 0.026f), V(0.56f, 0.06f, 0.004f), yaw, 0.5f, true, true); foreach (var x in new[] { -0.18f, 0.02f, 0.2f }) k.Box(ink, c + r * V(x, -0.09f + x * 0.12f, 0.026f), V(0.13f, 0.12f + x * 0.2f, 0.004f), yaw, 0.5f, true, true); foreach (var x in new[] { -0.24f, 0, 0.24f }) k.Tube(ink, c + r * V(x, -0.27f, 0.02f), c + r * V(x, -0.27f, 0.028f), 0.035f, 12);
            Sign(c + r * V(0, 0.3f, 0.03f), yaw, words, color, 0.7f, 0.22f);
        }

        IEnumerator BreakRoom(Kit k, Material wall, Material tube)
        {
            RoomBox(k, 18, 34, wall, tube, "#C7BBA4", "#9C907A"); yield return null;
            Put(new[] { "kitchenFridge" }, V(18.7f, 0, 45.4f), 180, V(0.9f, 1.8f, 0.8f)); yield return null;
            for (int i = 0; i < 3; i++) Put(new[] { "kitchenCabinet" }, V(20 + i, 0, 45.5f), 180, V(1, 0.9f, 0.7f)); yield return null;
            Put(new[] { "kitchenMicrowave" }, V(20, 0.9f, 45.55f), 180, V(0.55f, 0.32f, 0.4f), false); Put(new[] { "kitchenCoffeeMachine" }, V(21.2f, 0.9f, 45.55f), 180, V(0.35f, 0.42f, 0.35f), false); yield return null;
            var cg = Group("Coffee", V(21, 0, 45.4f)); var cb = cg.AddComponent<BoxCollider>(); cb.center = V(0, 0.8f, 0); cb.size = V(3, 1.6f, 0.9f); Station(cg, "coffee", "Break room coffee", V(21.2f, 0, 44.4f), 0);
            Put(new[] { "vending" }, V(24.6f, 0, 45.4f), 180, V(1.0f, 1.9f, 0.8f)); Put(new[] { "waterCooler" }, V(26, 0, 45.6f), 180, V(0.4f, 1.2f, 0.4f)); yield return null;
            int n = 0;
            foreach (var x in new[] { 22f, 29f })
            {
                Put(new[] { "table" }, V(x, 0, 40.6f), 0, V(1.8f, 0.76f, 1.0f)); yield return null;
                foreach (var (dx, yaw) in new[] { (-1.25f, 90f), (1.25f, 270f) }) Put(new[] { "chair" }, V(x + dx, 0, 40.6f), yaw, V(0.5f, 0.9f, 0.5f), false); yield return null;
                Crowd.Add(Person("break" + n, "Handler", n == 0 ? "Worker_Female" : "Worker_Male", 1 + n * 2, 2 + n, 107, 2, V(x + (n == 0 ? -1.2f : 1.2f), 0, 40.6f), n == 0 ? 90 : 270, true, 0.45f)); n++; yield return null;
            }
            Put(new[] { "loungeSofa" }, V(32.9f, 0, 43), 270, V(2.2f, 0.85f, 0.95f)); yield return null;
            Put(new[] { "whiteboard" }, V(30, 1.2f, 45.98f), 180, V(1.8f, 1.0f, 0.04f), false); Put(new[] { "trashcan" }, V(27.4f, 0, 45.5f), 0, V(0.4f, 0.7f, 0.4f)); yield return null;
            // Cards and mugs on the tables, a clock, and the board everybody writes on.
            var mug = Shapes.Mat(Shapes.Hex("#E8E4DC"), 0.5f); var red = Shapes.Mat(Shapes.Hex("#B3302A"), 0.4f); var card = Shapes.Mat(Shapes.Hex("#F3F1EA"), 0.3f);
            foreach (var x in new[] { 22f, 29f }) { k.Cyl(mug, P(x - 0.6f, 0.77f, 40.5f), 0.045f, 0.1f, 12); k.Cyl(red, P(x + 0.55f, 0.77f, 40.8f), 0.045f, 0.1f, 12); for (int i = 0; i < 9; i++) k.Box(i % 4 == 1 ? red : card, P(x - 0.25f + i % 5 * 0.12f, 0.772f + i * 0.001f, 40.45f + i / 5 * 0.24f), V(0.065f, 0.002f, 0.095f), i * 37 % 40 - 20, 0.5f, true, true); }
            k.Tube(Shapes.Mat(Shapes.Hex("#24282E"), 0.5f), P(26, 2.45f, 36.19f), P(26, 2.45f, 36.24f), 0.2f, 24); k.Tube(card, P(26, 2.45f, 36.24f), P(26, 2.45f, 36.25f), 0.18f, 24); k.Box(red, P(26.04f, 2.51f, 36.255f), V(0.015f, 0.15f, 0.005f), Quaternion.Euler(0, 0, -35), Vector2.one * 0.5f, true, true); k.Box(red, P(25.95f, 2.45f, 36.255f), V(0.1f, 0.02f, 0.005f), 0, 0.5f, true, true);
            Poster(k, V(20.5f, 1.7f, 36.225f), 0, "LEVEL 2 IS CLOSED", "#7A4B31"); Poster(k, V(31.5f, 1.7f, 36.225f), 0, "BOWLING FRIDAY", "#2D6CA8"); Poster(k, V(33.975f, 1.7f, 39), 270, "NO LIZARDS ON SHIFT", "#2F7D4F");
            // Tucked beside the notice nobody believes.
            HidePhoto(1, V(22.0f, 1.55f, 36.225f), 0, V(22.0f, 0, 37.2f), 180);
            yield return null;
        }

        IEnumerator BagOffice(Kit k, Material wall, Material tube)
        {
            RoomBox(k, 60, 70, wall, tube, "#8E8A80", "#6C685F"); yield return null;
            Put(new[] { "cctvWall" }, V(65, 1.0f, 45.95f), 180, V(3.4f, 1.6f, 0.1f), false); yield return null;
            Put(new[] { "desk" }, V(65, 0, 43.2f), 180, V(1.8f, 0.76f, 0.9f)); Put(new[] { "chairDesk" }, V(65, 0, 44.3f), 180, V(0.6f, 1.0f, 0.6f), false); yield return null;
            Put(new[] { "computerScreen" }, V(64.6f, 0.76f, 43.3f), 0, V(0.5f, 0.4f, 0.2f), false); Put(new[] { "filing" }, V(60.6f, 0, 44.8f), 90, V(0.9f, 1.3f, 0.6f)); Put(new[] { "filing" }, V(60.6f, 0, 43.8f), 90, V(0.9f, 1.3f, 0.6f)); yield return null;
            Boss = MakeThing(Person("boss", "Marge", "Worker_Female", 3, 5, 107, 3, V(66.9f, 0, 42.4f), 215, false).gameObject, "boss", "Marge, shift supervisor", V(66.0f, 0, 41.2f), 35); yield return null;
            // The key hook: everything's labelled except the one with the green tag.
            k.Box(Look.Wood("#6E4F34", 1), P(69.94f, 1.55f, 39), V(0.06f, 0.6f, 1.5f), 0, 0.5f); var key = Shapes.Mat(Shapes.Hex("#C9A54A"), 0.8f);
            for (int i = 0; i < 8; i++) { float z = 38.45f + i % 4 * 0.36f, y = 1.72f - i / 4 * 0.28f; k.Tube(key, P(69.88f, y, z), P(69.88f, y - 0.12f, z), 0.008f, 6); k.Ring(key, P(69.88f, y, z), 0.03f, 0.01f, 10); k.Box(Shapes.Mat(Shapes.Hex(i == 6 ? "#3FBF6A" : "#E8E2D0"), 0.3f), P(69.87f, y - 0.16f, z), V(0.012f, 0.07f, 0.05f), 0, 0.5f, true, true); }
            var g = Group("Keys", V(69.8f, 0, 39)); var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.5f, 0); b.size = V(0.4f, 0.8f, 1.6f); Station(g, "keys", "Key hooks", V(68.7f, 0, 39), 90);
            yield return null;
        }

        void DispatchBoard(Vector3 at)
        {
            var k = new Kit(); var c = P(at.x, at.y, at.z);
            k.Box(Shapes.Mat(Shapes.Hex("#1A1E24"), 0.5f), c, V(3.2f, 1.7f, 0.08f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#0F2A22")), c + V(0, 0, -0.045f), V(3.0f, 1.5f, 0.01f), 0, 0.5f);
            // The floor in lights: the road, the loops, and the three docks.
            var line = Shapes.Glow(Shapes.Hex("#2FA37A")); var dot = Shapes.Glow(Shapes.Hex("#FFC24A"));
            foreach (var (x, y, w, h) in new[] { (0f, 0.55f, 2.6f, 0.03f), (0f, -0.55f, 2.6f, 0.03f), (1.3f, 0f, 0.03f, 1.1f), (-1.3f, 0f, 0.03f, 1.1f) }) k.Box(line, c + V(x, y, -0.055f), V(w, h, 0.01f), 0, 0.5f, true, true);
            for (int i = 0; i < 5; i++) k.Box(line, c + V(-0.86f + i * 0.43f, 0, -0.055f), V(0.16f, 0.6f, 0.01f), 0, 0.5f, true, true);
            foreach (var (x, y) in new[] { (1.3f, 0f), (0f, -0.55f), (-1.3f, 0.08f) }) k.Box(dot, c + V(x, y, -0.062f), V(0.13f, 0.13f, 0.01f), 0, 0.5f, true, true);
            k.Build(root, "Dispatch board", false);
            Sign(c + V(0, 1.1f, -0.02f), 180, "BAG RUNS", "#2F5D50", 2, 0.4f);
        }
    }
}
