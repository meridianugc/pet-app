using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Maple International's great hall, 76 by 93 meters under the tent. You come in low, beneath a
    /// footbridge, and then the roof opens up. On the main floor: a sunlit garden with a turning
    /// flock of paper planes over it, a coffee stand, check-in machines, baggage claim down both sides, and
    /// security at the far end. Escalators ride up to the Departures level: airline desks along both
    /// balconies, looking down on it all, with doors out to the upper curb.
    public partial class Workplace
    {
        public const float HallW = 76, HallD = 93, UpY = 6.5f, BalW = 20;
        const float EscZ0 = 14, EscZ1 = 27, BalZ0 = 2, BalZ1 = 58, BridgeZ = 9, TentLow = 13;

        /// Upstairs has its own floor plan, in the same place.
        public HouseGrid Upper { get; private set; }
        public class Escalator { public Vector3 From, To, Off; public bool Up; public Rect Step; }
        public readonly List<Escalator> Escalators = new List<Escalator>();
        public readonly List<Thing> Desks = new List<Thing>(), ValetDoors = new List<Thing>(), CurbExits = new List<Thing>(), BagBelts = new List<Thing>();
        public Thing HallCafe, HallGarden, BigBoard;
        public HallMoves Motion { get; private set; }

        /// The roof over your head at (x, z) if you stand at y: the balcony, or the tent.
        public float CeilingAt(Vector3 p, float feet)
        {
            float x = p.x - O.x, z = p.z - O.z;
            if (IsUnder) return UnderCeiling(p, feet);
            if (InStone(p, feet)) return feet + 2.9f;
            if (feet < -0.3f) return 3;            // on the escalator down to the train
            if (IsConcourse) return z < 7.4f && x > 20 && x < 34 || z < 7.4f && x > 52 && x < 80 || z < 7.4f && x > 98 && x < 112 || z > 22.6f && (x > 20 && x < 34 || x > 52 && x < 80 || x > 98 && x < 112) ? 3.3f : VaultY(z) - 0.6f;
            if (Id == "airport") return 5.05f;
            if (Id == "airbridge") return 4.6f;
            if (Id == "citytrain") return z > 7.1f ? 2.65f : 4.7f;
            if (Id == "towercab") return CabY + 3.7f;
            if (Id == "airtrain") return z > 6.8f ? 2.5f : 4.4f + Mathf.Max(0, feet);
            if (Id == "airhotel") return x < 19 ? 4.7f : x < 31 ? 2.9f : 99;
            bool under = z > BalZ0 && z < BalZ1 && (x < BalW || x > HallW - BalW || z < BridgeZ);
            return feet < 3 && under ? UpY - 0.75f : TentLow - 0.5f;
        }

        /// The room (x, z) is in: the camera stays inside it.
        public Rect RoomAt(Vector3 p)
        {
            if (IsUnder) return UnderRoom(p);
            if (InStone(p, Hall.FootY)) return SpiralRoom(p, Hall.FootY);
            if (Stairs != null && Hall.FootY < -0.3f) { var h = WellHole(Stairs.Top - Stairs.Dir * 3, Stairs.Dir); var e = Stairs.Dir * 3; return Rect.MinMaxRect(h.xMin + Mathf.Min(0, e.x), h.yMin + Mathf.Min(0, e.z), h.xMax + Mathf.Max(0, e.x), h.yMax + Mathf.Max(0, e.z)); }
            if (Id == "citytrain") return p.z - O.z > 7.3f ? new Rect(O.x + 4, O.z + 7.2f, 32, 3.7f) : new Rect(O.x, O.z, W, 7);
            if (Id == "airtrain") return p.z - O.z > 6.9f ? new Rect(O.x + 3, O.z + 6.8f, 28, 3.6f) : new Rect(O.x, O.z, p.x - O.x > 33 ? W : 34, 6.6f);
            if (Id == "airport") return p.z - O.z < AirSecZ ? new Rect(O.x, O.z, W, AirSecZ) : new Rect(O.x, O.z + AirSecZ, W, D - AirSecZ);
            if (Id != "airhotel") return new Rect(O.x, O.z, W, D);
            float x = p.x - O.x;
            return x < 19 ? new Rect(O.x, O.z, 18, D) : x < 31 ? new Rect(O.x + 20, O.z, 10, D) : new Rect(O.x + 32, O.z, W - 32, D);
        }

        void Upstairs(System.Action build)
        {
            var o = O; var g = Grid;
            O = o + V(0, UpY, 0); Grid = Upper;
            build();
            O = o; Grid = g;
        }

        System.Collections.IEnumerator steps;
        /// Still being put together (it's built a piece at a time as you drive up).
        public bool Unfinished => steps != null;
        Town.Decor decor; string[] shop;
        /// The longest single piece so far, in milliseconds: how long a room can hold up a frame.
        public double LongestPiece { get; private set; }
        /// Which piece that was, counted from the first, and what it put in the room.
        public string LongestAt { get; private set; } = ""; int pieceNo;

        public void BuildSome()
        {
            if (steps == null) return;
            // Colors and the shop's name are set for one room at a time; other things may be built between our pieces.
            var keep = Town.Fit.Look; string[] keepShop = { NextBizId, NextBizRoom, NextBizName, NextBizColor };
            if (decor != null) Town.Fit.Look = decor;
            if (shop == null) shop = keepShop;
            (NextBizId, NextBizRoom, NextBizName, NextBizColor) = (shop[0], shop[1], shop[2], shop[3]);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            try { if (!steps.MoveNext()) { steps = null; FitSpots(); } }
            catch { steps = null; throw; }
            finally
            {
                pieceNo++; double took = clock.Elapsed.TotalMilliseconds; if (took > LongestPiece) { LongestPiece = took; LongestAt = "piece " + pieceNo + ", " + (root != null && root.childCount > 0 ? root.GetChild(root.childCount - 1).name : "nothing yet"); }
                decor = Town.Fit.Look; Town.Fit.Look = keep;
                (NextBizId, NextBizRoom, NextBizName, NextBizColor) = (keepShop[0], keepShop[1], keepShop[2], keepShop[3]);
            }
        }
        public void FinishBuilding() { while (steps != null) BuildSome(); }

        void GreatHall() => steps = GreatHallSteps();

        System.Collections.IEnumerator GreatHallSteps()
        {
            Air = new AirStyle { Name = "MAPLE INTERNATIONAL", Code = "MPL" };
            entryAt = O + V(38, 0, 2.2f); centerAt = O + V(38, 0, 30);
            Motion = root.gameObject.AddComponent<HallMoves>();
            Motion.Set(this);
            Upper = new HouseGrid((int)O.x, (int)O.z, (int)W, (int)D);
            var steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
            var white = Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.45f);
            var dark = Shapes.Mat(Shapes.Hex("#2B313A"), 0.5f);
            var glass = Shapes.Mat(Shapes.Hex("#A9CBDD"), 0.95f);
            var sky = Shapes.Mat(Shapes.Hex("#BFDCEB"), 0.95f);
            var wood = Look.Wood("#B98A5E", 1);
            var stone = EuroTex.Stone("#CDBFA6");
            var light = Shapes.Glow(Shapes.Hex("#FFF3DC"));
            var k = new Kit();
            float mid = W / 2;

            // ----- Floor: pale terrazzo, a dark border, and a mountain range inlaid down the middle.
            var floorTile = Look.Tile("#DDD8CD", "#C9C3B6", 0.35f);
            // Two holes in it: the escalators to the train, and one nobody knows about under the old stone.
            FloorWithHole(new Rect(O.x, O.z, W, 66), StoneHole, floorTile, dark);
            FloorWithHole(new Rect(O.x, O.z + 66, W, D - 66), WellHole(P(38, 0, 74), Vector3.forward), floorTile, dark);
            var inlay = Shapes.Mat(Shapes.Hex("#4C6A85"), 0.6f); var inlay2 = Shapes.Mat(Shapes.Hex("#8FA9BA"), 0.6f); var snow = Shapes.Mat(Shapes.Hex("#F6F6F2"), 0.6f);
            void Peak(Material m, float x, float z, float w, float h, float y) => k.Tri(m, P(x - w / 2, y, z), P(x, y, z + h), P(x + w / 2, y, z), Vector2.zero, Vector2.up, Vector2.right);
            for (int i = 0; i < 7; i++) { Peak(inlay2, 24.5f + i * 4.5f, 11.2f, 8, 4.5f, 0.012f); }
            for (int i = 0; i < 5; i++) { float px = 27 + i * 5.5f, ph = 5 + (i * 7 % 3) * 0.9f; Peak(inlay, px, 11.2f, 7, ph, 0.016f); Peak(snow, px, 11.2f + ph * 0.68f, 7 * 0.32f, ph * 0.32f, 0.02f); }
            foreach (var x in new[] { 25.4f, 50.6f }) k.Box(inlay, P(x, 0.012f, 36), V(0.35f, 0.01f, 44), 0, 0.5f);

            // ----- Outside walls: stone at the foot, tall glass with slim white ribs.
            foreach (int s in new[] { -1, 1 })
            {
                float x = s < 0 ? -0.15f : W + 0.15f, face = s < 0 ? 0.2f : -0.2f;
                k.Box(sky, P(x, 9.5f, D / 2), V(0.3f, 19, D), 0, 0.05f);      // on up past the cloth, so no gap shows
                k.Box(stone, P(x - face * 0.4f, 0.45f, D / 2), V(0.4f, 0.9f, D), 0, 0.5f);
                for (float z = 0; z <= D; z += 3) k.Box(white, P(x + face, 9.5f, z), V(0.22f, 19, 0.14f), 0, 0.5f);
                foreach (var y in new[] { 3.4f, 9.8f, 12.9f }) k.Box(white, P(x + face, y, D / 2), V(0.18f, 0.14f, D), 0, 0.5f);
            }
            k.Box(sky, P(mid, 9.5f, -0.15f), V(W, 19, 0.3f), 0, 0.05f);
            for (float x = 0; x <= W; x += 3.8f) k.Box(white, P(x, 9.5f, 0.05f), V(0.14f, 19, 0.22f), 0, 0.5f);
            foreach (var y in new[] { 3.4f, 9.8f }) k.Box(white, P(mid, y, 0.05f), V(W, 0.14f, 0.18f), 0, 0.5f);
            // Above the gate windows at the far end, glass on up to the cloth.
            k.Box(sky, P(mid, 12.1f, D + 0.2f), V(W, 14, 0.2f), 0, 0.05f);
            for (float x = 0; x <= W; x += 3.8f) k.Box(white, P(x, 12.1f, D + 0.05f), V(0.16f, 14, 0.2f), 0, 0.5f);
            foreach (var x in new[] { 1f, W - 1f }) { k.Box(white, P(x, 2.6f, D), V(2, 5.2f, 0.3f), 0, 0.5f); k.Box(white, P(x, 1.2f, 66), V(2, 2.4f, 0.2f), 0, 0.5f); }
            WallX(66, 0, 2); WallX(66, 74, 76);

            // ----- The tent, and the masts that hold it: white steel, forked near the top.
            var field = new Rect(O.x - 0.5f, O.z - 0.5f, W + 1, D + 1);
            var masts = TentRoof.Rows(new Rect(O.x, O.z, W, D), new[] { O.x + 18, O.x + 58 }, 5, 27, 24);
            float reach = 17;
            TentRoof.Cloth(root, "Tent", field, masts, TentLow, reach, 1.5f, false, true);
            foreach (var m in masts)
            {
                float lx = m.x - O.x, lz = m.z - O.z;
                k.Cyl(white, P(lx, 0, lz), 0.62f, 0.5f, 16); k.Cyl(white, P(lx, 0.5f, lz), 0.42f, m.y - 7.5f, 16, false, 0.5f, 0.3f);
                for (int a = 0; a < 4; a++)
                {
                    var d = Quaternion.Euler(0, 45 + a * 90, 0) * Vector3.forward;
                    var tip = P(lx, 0, lz) + d * 3.6f; tip.y = TentRoof.Height(tip.x, tip.z, masts, TentLow, reach) - 0.1f;
                    k.Tube(white, P(lx, m.y - 8.5f, lz), tip, 0.14f, 8);
                }
                k.Tube(steel, P(lx, m.y - 7.2f, lz), P(lx, m.y - 0.6f, lz), 0.16f, 8);
                foreach (var g in new[] { Grid, Upper }) g.Block(HouseGrid.ToCell(P(lx, 0, lz)));
            }

            yield return null;
            Balconies(k, white, wood, glass, steel, light);
            foreach (int s in new[] { -1, 1 }) Escalate(k, s, steel, dark, glass);
            yield return null;
            MainFloor(k, steel, dark, white, stone, wood, light);
            yield return null;
            Upstairs(() => Departures(k, steel, dark, white, light));

            yield return null;
            // ----- Security and the gates, at the far end.
            var o = O;
            O = o + V(2, 0, 45);
            AirBack(k);
            var back = S;
            O = o; S = back;
            Motion.Trays(this);
            yield return null;
            HallStone(k, floorTile); yield return null;
            BagMouth(k, steel, dark); yield return null;
            Gargoyle(V(63.6f, 0, 46.4f), 205); yield return null;
            // People crossing the hall, upstairs and down, most of them with a bag rolling behind.
            string[] folk = { "Casual2_Female", "Suit_Male", "Casual_Male", "Casual3_Female", "Suit_Female", "Casual2_Male", "OldClassy_Female", "Casual_Bald" };
            var lanes = new[] { (V(26.4f, 0, 5), V(26.4f, 0, 42)), (V(49.6f, 0, 42), V(49.6f, 0, 6)), (V(38, 0, 32), V(38, 0, 60)), (V(36.6f, 0, 58), V(36.6f, 0, 33)), (V(16, 0, 8), V(16, 0, 55)), (V(60, 0, 54), V(60, 0, 8)), (V(12, UpY, 12), V(12, UpY, 56)), (V(64, UpY, 55), V(64, UpY, 12)), (V(22, UpY, 5.5f), V(54, UpY, 5.5f)), (V(30, 0, 52), V(47, 0, 55)) };
            for (int i = 0; i < lanes.Length; i++) Motion.Walker(O + lanes[i].Item1, O + lanes[i].Item2, folk[i % folk.Length], i * 5 + 2, (i * 0.37f) % 1, i % 4 != 3);

            yield return null;
            // The security line: in at the front doors, down the hall, through the scanner, and off to the train.
            var well = Stairs.Top + Stairs.Side * 0.81f;
            Motion.Line(new[] { P(38, 0, -1.2f), P(38, 0, 5), P(27.6f, 0, 8), P(27.6f, 0, 50), P(36, 0, 54), P(36, 0, 64.2f), P(36, 0, 68.5f), well - Stairs.Dir * 1.2f, well, well + Stairs.Dir * WellRun + Vector3.down * WellDrop, well + Stairs.Dir * (WellRun + 1.4f) + Vector3.down * WellDrop }, 5, 12, folk);
            yield return null;
            // Families saying goodbye, someone on the phone, people waiting by the garden and at the windows.
            foreach (var (x, y, z, yaw, n) in new[] { (44.5f, 0f, 9.5f, 200f, 1), (45.6f, 0f, 8.6f, 290f, 4), (46.0f, 0f, 9.9f, 240f, 6), (30.5f, 0f, 47f, 150f, 3), (31.4f, 0f, 46.1f, 330f, 5), (22.6f, UpY, 8f, 0f, 2), (21.9f, UpY, 8.9f, 120f, 7), (12.6f, 0f, 88f, 0f, 8), (26f, 0f, 87.5f, 20f, 9), (63.5f, 0f, 78f, 200f, 10) }) Motion.Stay(P(x, y, z), yaw, folk[n % folk.Length], n);

            yield return null;
            k.Build(root, "Great hall", true, true);
            foreach (var p in new[] { V(38, 10, 14), V(38, 10, 36), V(38, 9, 58), V(38, 8, 80), V(10, 4.8f, 16), V(10, 4.8f, 42), V(66, 4.8f, 16), V(66, 4.8f, 42), V(10, 11, 28), V(66, 11, 28), V(14, 6, 80), V(62, 6, 80) })
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false); l.transform.position = O + p;
                l.type = LightType.Point; l.range = 24; l.intensity = 1.0f; l.color = Shapes.Hex("#FFF6E6"); l.shadows = LightShadows.None;
            }
        }

        // ---------- The upper level ----------

        void Balconies(Kit k, Material white, Material wood, Material glass, Material steel, Material light)
        {
            var tile = Look.Tile("#CFC8BA", "#BDB6A8", 0.35f);
            void Deck(float x0, float x1, float z0, float z1)
            {
                k.Ground(tile, new Rect(O.x + x0, O.z + z0, x1 - x0, z1 - z0), UpY, 0.5f);
                k.Box(white, P((x0 + x1) / 2, UpY - 0.36f, (z0 + z1) / 2), V(x1 - x0, 0.7f, z1 - z0), Quaternion.identity, Vector2.one * 0.5f, false, false);
                // Underneath: timber slats with strips of light between them.
                k.Box(wood, P((x0 + x1) / 2, UpY - 0.7f, (z0 + z1) / 2), V(x1 - x0 - 0.1f, 0.04f, z1 - z0 - 0.1f), 0, 0.5f, false, true);
                for (float z = z0 + 2.5f; z < z1 - 1; z += 5) k.Box(light, P((x0 + x1) / 2, UpY - 0.74f, z), V(x1 - x0 - 3, 0.05f, 0.22f), 0, 0.5f, false, true);
                for (int x = Mathf.RoundToInt(x0); x < Mathf.RoundToInt(x1); x++) for (int z = Mathf.RoundToInt(z0); z < Mathf.RoundToInt(z1); z++) Upper.SetFloor(new Vector2Int((int)O.x + x, (int)O.z + z), true);
            }
            void Rail(float x0, float z0, float x1, float z1)
            {
                var a = P(x0, UpY, z0); var b = P(x1, UpY, z1); var c = (a + b) / 2; float len = (b - a).magnitude; bool alongZ = Mathf.Abs(z1 - z0) > Mathf.Abs(x1 - x0);
                k.Box(glass, c + V(0, 0.55f, 0), alongZ ? V(0.05f, 1.0f, len) : V(len, 1.0f, 0.05f), 0, 0.5f);
                k.Box(steel, c + V(0, 1.1f, 0), alongZ ? V(0.12f, 0.07f, len + 0.1f) : V(len + 0.1f, 0.07f, 0.12f), 0, 0.5f);
            }
            Deck(0, BalW, BalZ0, BalZ1); Deck(W - BalW, W, BalZ0, BalZ1); Deck(BalW, W - BalW, BalZ0, BridgeZ);
            Deck(BalW, 24, EscZ1, 31); Deck(52, W - BalW, EscZ1, 31);
            foreach (int s in new[] { -1, 1 })
            {
                float X(float x) => s < 0 ? x : W - x;
                Rail(X(BalW), BridgeZ, X(BalW), EscZ1); Rail(X(BalW), 31, X(BalW), BalZ1);
                Rail(X(BalW), 31, X(24), 31); Rail(X(24), EscZ1, X(24), 31);
                Rail(X(0), BalZ1, X(BalW), BalZ1);
            }
            Rail(BalW, BridgeZ, W - BalW, BridgeZ); Rail(0, BalZ0, W, BalZ0);
            Sign(P(38, UpY - 0.2f, BridgeZ + 0.08f), 0, "WELCOME TO MAPLE CITY", Air.Accent, 14, 0.7f);
            Sign(P(38, UpY - 0.2f, BalZ0 - 0.1f), 180, "BAGGAGE CLAIM  ·  SECURITY  ·  ALL GATES", Air.Accent, 14, 0.7f);
        }

        /// A pair of escalators beside a balcony: the inner one goes up, the outer one down.
        void Escalate(Kit k, int s, Material steel, Material dark, Material glass)
        {
            float X(float x) => s < 0 ? x : W - x;
            float run = EscZ1 - EscZ0, tilt = -Mathf.Atan2(UpY, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(run * run + UpY * UpY);
            var rot = Quaternion.Euler(tilt, 0, 0);
            float cz = (EscZ0 + EscZ1) / 2;
            for (int lane = 0; lane < 2; lane++)
            {
                bool up = lane == 0;
                float x = X(21.2f + lane * 1.6f);
                k.Box(steel, P(x, UpY / 2 - 0.62f, cz), V(1.5f, 0.8f, len), rot, Vector2.one * 0.5f, true, true);
                foreach (var dx in new[] { -0.62f, 0.62f })
                {
                    k.Box(glass, P(x + dx, UpY / 2 + 0.42f, cz), V(0.05f, 0.85f, len), rot, Vector2.one * 0.5f, true, true);
                    k.Box(dark, P(x + dx, UpY / 2 + 0.88f, cz), V(0.13f, 0.08f, len + 0.5f), rot, Vector2.one * 0.5f, true, true);
                    foreach (var (z, y) in new[] { (EscZ0 - 0.4f, 0f), (EscZ1 + 0.4f, UpY) }) { k.Box(steel, P(x + dx, y + 0.45f, z), V(0.14f, 0.9f, 0.9f), 0, 0.5f); k.Box(dark, P(x + dx, y + 0.92f, z), V(0.15f, 0.08f, 1.0f), 0, 0.5f); }
                }
                foreach (var (z, y) in new[] { (EscZ0 - 0.5f, 0.02f), (EscZ1 + 0.5f, UpY + 0.02f) }) k.Box(steel, P(x, y, z), V(1.1f, 0.03f, 1.0f), 0, 0.5f);
                var low = P(x, 0, EscZ0); var high = P(x, 0, EscZ1);
                Escalators.Add(new Escalator
                {
                    Up = up, From = up ? low : high, To = up ? high : low, Off = up ? P(x, 0, EscZ1 + 1.9f) : P(x, 0, EscZ0 - 2.2f),
                    Step = up ? new Rect(O.x + x - 0.75f, O.z + EscZ0 - 1.1f, 1.5f, 1.3f) : new Rect(O.x + x - 0.75f, O.z + EscZ1 - 0.2f, 1.5f, 1.3f),
                });
                Motion.Steps(P(x, 0, EscZ0), run, UpY, up);
                var g = Group(up ? "Escalator up" : "Escalator down", V(x, up ? 0 : UpY, up ? EscZ0 + 1.5f : EscZ1 - 1.5f));
                var bc = g.AddComponent<BoxCollider>(); bc.center = V(0, up ? 1.0f : 0.2f, 0); bc.size = V(1.4f, 2.0f, 3.4f);
                var t = MakeThing(g, "escalator", up ? "Escalator up" : "Escalator down", V(x, up ? 0 : UpY, up ? EscZ0 - 0.4f : EscZ1 + 0.4f), up ? 0 : 180);
                t.Add(new Act { Name = up ? "Ride up to Departures" : "Ride down to the main hall", Minutes = 0 });
            }
            int c0 = Mathf.FloorToInt(Mathf.Min(X(BalW), X(24))), c1 = Mathf.CeilToInt(Mathf.Max(X(BalW), X(24)));
            float clear = EscZ0 + (2.1f + 1.05f) / UpY * run;      // from here on there's headroom under it
            for (int x = c0; x < c1; x++) for (int z = (int)EscZ0; z < clear; z++) Grid.Block(new Vector2Int((int)O.x + x, (int)O.z + z));
            Sign(P(X(22), 4.6f, EscZ0 - 0.2f), 180, "DEPARTURES  ·  CHECK-IN", "#1F6B45", 4.2f, 0.6f);
        }

        void Departures(Kit k, Material steel, Material dark, Material white, Material light)
        {
            // Four airlines, two a side, desks along the outer wall facing the hall.
            string[] names = { "MAPLE AIR", "SKYLINE", "AURELIA", "NORDVIND" }, cols = { "#C8372D", "#2B5D8A", "#0F6E66", "#1D3F8A" };
            var belt = Shapes.Mat(Shapes.Hex("#24272D"), 0.3f);
            var top = Shapes.Mat(Shapes.Hex("#F2EFE8"), 0.5f);
            for (int a = 0; a < 4; a++)
            {
                int s = a < 2 ? -1 : 1;
                float X(float x) => s < 0 ? x : W - x;
                float z0 = a % 2 == 0 ? 14 : 35, face = s < 0 ? 90 : 270;
                var col = Shapes.Mat(Shapes.Hex(cols[a]), 0.45f);
                // A tall painted panel behind the desks, with the name on it.
                k.Box(col, P(X(2.0f), 2.2f, z0 + 8.5f), V(0.25f, 4.4f, 18), 0, 0.5f);
                Sign(P(X(2.25f), 3.5f, z0 + 8.5f), face, names[a], cols[a], 9, 1.2f);
                k.Box(belt, P(X(3.0f), 0.35f, z0 + 8.5f), V(1.0f, 0.7f, 18), 0, 0.5f);
                for (int d = 0; d < 6; d++)
                {
                    float z = z0 + 1.4f + d * 2.9f;
                    k.Block(top, P(X(5.2f), 0, z), V(0.8f, 1.05f, 2.2f), 0, 0.5f);
                    k.Box(col, P(X(5.63f), 0.6f, z), V(0.04f, 0.8f, 2.2f), 0, 0.5f);
                    k.Box(steel, P(X(5.4f), 0.12f, z + 1.45f), V(1.2f, 0.24f, 0.65f), 0, 0.5f);       // the bag scale
                    k.Box(dark, P(X(4.9f), 1.8f, z), V(0.08f, 1.5f, 0.08f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#DDEBFF")), P(X(4.95f), 2.45f, z), V(0.06f, 0.5f, 1.5f), 0, 0.5f);
                    if (d % 2 == 0) Person("up" + a + d, "Agent", d == 2 ? "Suit_Male" : "Suit_Female", 1 + (a + d) % 4, (a * 3 + d) % 6, 1, 1, V(X(4.2f), 0, z), face, false);
                }
                for (int z = (int)z0; z < (int)z0 + 18; z++) for (int x = 1; x < 6; x++) Grid.Block(HouseGrid.ToCell(P(X(x + 0.5f), 0, z + 0.5f)));
                // The ropes for the line, and a few people waiting in it.
                for (int q = 0; q < 6; q++) k.Cyl(steel, P(X(8.6f), 0, z0 + 2 + q * 2.6f), 0.05f, 1.0f, 8);
                k.Box(col, P(X(8.6f), 0.95f, z0 + 8.5f), V(0.03f, 0.06f, 13), 0, 0.5f);
                for (int q = 0; q < 2; q++) Person("line" + a + q, "Traveler", new[] { "Casual_Male", "Casual3_Female", "Casual2_Male", "Casual2_Female" }[(a + q) % 4], 1 + (a + q) % 4, (a * 2 + q) % 6, (a * 3 + q) % 8, a % 5, V(X(7.3f), 0, z0 + 5 + q * 6), s < 0 ? 270 : 90, false);
                var g = Group("Desks " + names[a], V(X(5.2f), 0, z0 + 8.5f));
                var bc = g.AddComponent<BoxCollider>(); bc.center = V(0, 1.2f, 0); bc.size = V(1.4f, 2.4f, 18);
                Desks.Add(MakeThing(g, "checkin", names[a] + " check-in", V(X(6.9f), 0, z0 + 7.6f), s < 0 ? 270 : 90));
            }
            CheckIn = Desks[0];
            foreach (int s in new[] { -1, 1 })
            {
                float X(float x) => s < 0 ? x : W - x;
                // Doors to the upper curb, where the valet waits.
                k.Box(Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), P(X(0.12f), 1.4f, 9), V(0.1f, 2.8f, 4), 0, 0.5f);
                k.Box(steel, P(X(0.2f), 1.4f, 9), V(0.12f, 2.8f, 0.1f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#3DDC97")), P(X(0.25f), 3.05f, 9), V(0.08f, 0.3f, 1.4f), 0, 0.5f);
                var g = Group("Upper doors", V(X(0.4f), 0, 9));
                var bc = g.AddComponent<BoxCollider>(); bc.center = V(0, 1.4f, 0); bc.size = V(0.9f, 2.8f, 4.2f);
                ValetDoors.Add(MakeThing(g, "valet", s < 0 ? "Departures curb, west" : "Departures curb, east", V(X(1.7f), 0, 9), s < 0 ? 270 : 90));
                // Benches and planters along the rail, for looking down at the hall.
                for (int i = 0; i < 4; i++)
                {
                    float z = 34.5f + i * 6;
                    k.Block(dark, P(X(17.6f), 0, z), V(0.7f, 0.45f, 2.4f), 0, 0.5f);
                    Planter(k, P(X(18.4f), 0, z + 3), 0.7f);
                    Grid.Block(HouseGrid.ToCell(P(X(17.6f), 0, z))); Grid.Block(HouseGrid.ToCell(P(X(18.4f), 0, z + 3)));
                }
            }
        }

        // ---------- The main floor ----------

        void MainFloor(Kit k, Material steel, Material dark, Material white, Material stone, Material wood, Material light)
        {
            Doors(k, steel, V(38, 0, 0.1f), true, 6);
            var fd = Group("Front doors", V(38, 0, 0.3f));
            var fb = fd.AddComponent<BoxCollider>(); fb.center = V(0, 1.4f, 0); fb.size = V(6, 2.8f, 0.6f);
            AirExit = MakeThing(fd, "airexit", "Doors to the plaza", V(38, 0, 1.5f), 180);
            Exit = AirExit;
            foreach (int s in new[] { -1, 1 })
            {
                float X(float x) => s < 0 ? x : W - x;
                Doors(k, steel, V(X(0.12f), 0, 28), false, 4.4f);
                var g = Group("Curb doors", V(X(0.4f), 0, 28));
                var b = g.AddComponent<BoxCollider>(); b.center = V(0, 1.4f, 0); b.size = V(0.9f, 2.8f, 4.4f);
                var t = MakeThing(g, "arrivedoor", s < 0 ? "Pickup curb, west" : "Pickup curb, east", V(X(1.7f), 0, 28), s < 0 ? 270 : 90);
                CurbExits.Add(t);
                if (s > 0) ArriveDoor = t;
                Sign(P(X(0.5f), 3.5f, 28), s < 0 ? 90 : 270, "PICKUP  ·  TAXI  ·  PARKING", "#8A6A12", 5.6f, 0.6f);
                // Two carousels a side under the balcony.
                for (int c = 0; c < 2; c++)
                {
                    float z = 17 + c * 22; int num = s < 0 ? 1 + c : 3 + c;
                    var at = V(X(9), 0, z);
                    k.Block(steel, P(at.x, 0, z), V(4.0f, 0.5f, 8.4f), 0, 0.5f);
                    k.Box(dark, P(at.x, 0.56f, z), V(5.2f, 0.1f, 9.6f), 0, 0.5f);
                    k.Block(white, P(at.x, 0.6f, z), V(2.4f, 0.7f, 6.8f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#0B1A2E")), P(at.x, 3.1f, z), V(0.18f, 0.9f, 3.4f), 0, 0.5f);
                    foreach (var dz in new[] { -1.4f, 1.4f }) k.Box(steel, P(at.x, 4.5f, z + dz), V(0.06f, 2.0f, 0.06f), 0, 0.5f);
                    Sign(P(at.x + (s < 0 ? 0.2f : -0.2f), 3.1f, z), s < 0 ? 90 : 270, Air.Baggage + "  " + num, Air.Accent2, 3.2f, 0.8f);
                    Motion.Carousel(P(at.x, 0.62f, z), 1.9f, 4.1f, 12, num);
                    for (int x = -3; x < 3; x++) for (int q = -5; q < 5; q++) Grid.Block(HouseGrid.ToCell(P(at.x + x + 0.5f, 0, z + q + 0.5f)));
                    var bg = Group("Carousel " + num, at);
                    var bb = bg.AddComponent<BoxCollider>(); bb.center = V(0, 0.6f, 0); bb.size = V(5.2f, 1.2f, 9.6f);
                    var bt = MakeThing(bg, "bagclaim", "Baggage claim " + num, V(X(12.8f), 0, z), s < 0 ? 270 : 90);
                    BagBelts.Add(bt);
                    if (s > 0 && c == 1) BagClaim = bt;
                    for (int q = 0; q < 2; q++) Person("bag" + num + q, "Traveler", new[] { "Casual2_Female", "Casual_Male", "Suit_Male", "Casual3_Female" }[(num + q) % 4], 1 + (num + q) % 4, (num + q * 2) % 6, (num * 2 + q) % 8, num % 5, V(X(12.5f), 0, z - 3 + q * 5.4f), s < 0 ? 270 : 90, false);
                }
            }

            // ----- The garden: four round beds of trees, ringed with benches, under a flock of paper planes.
            foreach (var (x, z) in new[] { (31f, 20f), (45f, 20f), (31f, 34f), (45f, 34f) }) TreeBed(k, P(x, 0, z), stone, wood);
            k.Cyl(stone, P(38, 0, 27), 2.3f, 0.45f, 28); k.Disc(Shapes.Mat(Shapes.Hex("#3E93A8"), 0.95f), P(38, 0.47f, 27), 1.95f, 28);
            k.Cyl(steel, P(38, 0.4f, 27), 0.12f, 1.3f, 10); k.Dome(steel, P(38, 1.6f, 27), 0.5f, 0.35f, 14, 4);
            for (int x = 35; x < 41; x++) for (int z = 24; z < 30; z++) if ((V(x + 0.5f, 0, z + 0.5f) - V(38, 0, 27)).magnitude < 2.6f) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            var gg = Group("Garden", V(38, 0, 27));
            var gb = gg.AddComponent<BoxCollider>(); gb.center = V(0, 0.9f, 0); gb.size = V(4.6f, 1.8f, 4.6f);
            HallGarden = MakeThing(gg, "hallgarden", "Fountain", V(38, 0, 23.6f), 0);
            Motion.Flock(P(38, 0, 27));

            // ----- Check-in machines and a coffee stand either side of the way to security.
            for (int i = 0; i < 6; i++)
            {
                var kp = P(43.5f + i * 1.6f, 0, 46);
                k.Block(dark, kp, V(0.8f, 1.15f, 0.45f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#7FD1FF")), kp + V(0, 1.3f, -0.12f), V(0.62f, 0.55f, 0.05f), 0, 0.5f);
                Grid.Block(HouseGrid.ToCell(kp));
            }
            var kg = Group("Kiosks", V(47.5f, 0, 46));
            var kb = kg.AddComponent<BoxCollider>(); kb.center = V(0, 0.9f, 0); kb.size = V(9.6f, 1.8f, 0.8f);
            Kiosk = MakeThing(kg, "kiosk", "Check-in machines", V(47.5f, 0, 44.8f), 0);
            Sign(P(47.5f, 2.6f, 46.3f), 180, "SELF CHECK-IN", Air.Accent2, 4.2f, 0.6f);

            k.Block(wood, P(29, 0, 45), V(6, 1.05f, 0.7f), 0, 0.5f); k.Box(stone, P(29, 1.08f, 45), V(6.2f, 0.07f, 0.9f), 0, 0.5f);
            k.Block(wood, P(29, 0, 48), V(6, 2.4f, 0.4f), 0, 0.5f);
            foreach (var x in new[] { 26.1f, 31.9f }) k.Box(dark, P(x, 1.45f, 46.6f), V(0.1f, 2.9f, 0.1f), 0, 0.5f);
            k.Box(Shapes.Mat(Shapes.Hex("#7A4E33"), 0.3f), P(29, 2.95f, 46.4f), V(6.6f, 0.14f, 4), 0, 0.5f, true, true);
            for (int i = 0; i < 9; i++) k.Cyl(i % 3 == 0 ? white : i % 3 == 1 ? Shapes.Mat(Shapes.Hex("#C8372D"), 0.4f) : Shapes.Mat(Shapes.Hex("#3F6B57"), 0.4f), P(26.8f + i * 0.55f, 1.55f, 47.7f), 0.11f, 0.24f, 10);
            k.Block(steel, P(27.6f, 1.1f, 45.1f), V(1.0f, 0.55f, 0.5f), 0, 0.5f);
            Sign(P(29, 2.55f, 44.5f), 180, "DAILY GRIND", "#7A4E33", 4, 0.55f);
            for (int x = 26; x < 32; x++) for (int z = 45; z < 49; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
            var cg = Group("Coffee stand", V(29, 0, 45));
            var cb = cg.AddComponent<BoxCollider>(); cb.center = V(0, 1.2f, 0.8f); cb.size = V(6, 2.4f, 2.4f);
            HallCafe = MakeThing(cg, "hallcafe", "Daily Grind", V(29, 0, 43.7f), 0);
            Person("barista", "Barista", "Worker_Female", 2, 3, 6, 2, V(29.6f, 0, 46.3f), 180, false);

            // ----- The big board, hung on cables where everyone can see it.
            Motion.Flaps(P(38, 8.6f, 52), 17, 5.4f);
            var bgo = Group("Flight board", V(38, 8.6f, 52));
            var bbx = bgo.AddComponent<BoxCollider>(); bbx.center = Vector3.zero; bbx.size = V(17, 5.4f, 0.5f);
            BigBoard = MakeThing(bgo, "flightboard", "Flight board", V(38, 0, 42), 0);
            foreach (var x in new[] { 31f, 45f }) k.Tube(steel, P(x, 11.4f, 52.2f), P(x, 14.5f, 52.2f), 0.05f, 6);

            Planter(k, P(22, 0, 3), 0.9f); Planter(k, P(54, 0, 3), 0.9f);
            foreach (var x in new[] { 22f, 54f }) Grid.Block(HouseGrid.ToCell(P(x, 0, 3)));
        }

        void Doors(Kit k, Material steel, Vector3 at, bool alongX, float w)
        {
            var pane = Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f);
            Vector3 Size(float along, float h, float thick) => alongX ? V(along, h, thick) : V(thick, h, along);
            k.Box(pane, O + at + V(0, 1.4f, 0), Size(w, 2.8f, 0.12f), 0, 0.5f);
            for (int i = 0; i <= 4; i++) { float t = (i / 4f - 0.5f) * w; k.Box(steel, O + at + V(alongX ? t : 0, 1.4f, alongX ? 0 : t), Size(0.1f, 2.8f, 0.22f), 0, 0.5f); }
            k.Box(steel, O + at + V(0, 2.9f, 0), Size(w + 0.3f, 0.24f, 0.4f), 0, 0.5f);
        }

        static void Planter(Kit k, Vector3 at, float r)
        {
            var pot = Shapes.Mat(Shapes.Hex("#8D8375"), 0.3f);
            k.Cyl(pot, at, r * 0.7f, 0.7f, 20, true, 0.5f, r * 0.85f); k.Cyl(Shapes.Mat(Shapes.Hex("#3A2C20"), 0.05f), at + V(0, 0.6f, 0), r * 0.78f, 0.06f, 20);
            Fronds(k, at + V(0, 0.62f, 0), 30, r * 0.35f, r * 1.05f, 1.25f, 0.075f, Mathf.RoundToInt(at.x * 7 + at.z * 3));
        }

        /// Long leaves arching out of the soil, folded down the middle: n of them out of a patch `spread` wide,
        /// reaching `reach` to the side and about `high` up.
        static void Fronds(Kit k, Vector3 at, int n, float spread, float reach, float high, float wide, int seed)
        {
            var greens = new[] { Shapes.Mat(Shapes.Hex("#3F6E3C"), 0.3f), Shapes.Mat(Shapes.Hex("#538648"), 0.3f), Shapes.Mat(Shapes.Hex("#6D9E58"), 0.3f) }; const int Parts = 5;
            for (int i = 0; i < n; i++)
            {
                float turn = i * 2.39996f + seed, q = (i + 0.5f) / n, out1 = reach * (0.35f + q * 0.65f), up = high * (1.08f - q * 0.55f) * (0.9f + (i * 7 + seed) % 5 * 0.05f);
                var o = V(Mathf.Cos(turn), 0, Mathf.Sin(turn)); var side = V(-o.z, 0, o.x); var foot = at + o * spread * Mathf.Sqrt(q); var m = greens[(i * 5 + (seed & 3)) % 3];
                Vector3 Spine(float t) => foot + o * out1 * t * t * 0.9f + V(0, up * (1.55f * t - 0.75f * t * t * t), 0) + side * Mathf.Sin(t * 2 + i) * 0.03f;
                float Half(float t) => wide * Mathf.Sin(Mathf.PI * Mathf.Pow(t * 0.94f + 0.06f, 0.7f));
                for (int p = 0; p < Parts; p++)
                {
                    float t0 = p / (float)Parts, t1 = (p + 1) / (float)Parts; Vector3 a = Spine(t0), b = Spine(t1);
                    foreach (int e in new[] { -1, 1 })
                    {
                        Vector3 a1 = a + side * e * Half(t0) + V(0, Half(t0) * 0.45f, 0), b1 = b + side * e * Half(t1) + V(0, Half(t1) * 0.45f, 0);
                        k.Quad(m, a, b, b1, a1, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, a1, b1, b, a, Vector2.right, Vector2.one, Vector2.up, Vector2.zero);
                    }
                }
            }
        }

        void TreeBed(Kit k, Vector3 at, Material stone, Material wood)
        {
            var bark = Shapes.Mat(Shapes.Hex("#CFC8BA"), 0.2f); var knot = Shapes.Mat(Shapes.Hex("#4A443C"), 0.2f); var soil = Shapes.Mat(Shapes.Hex("#4B3B2E"), 0.05f);
            Material[] leaves = { Shapes.Mat(Shapes.Hex("#6FA356"), 0.12f), Shapes.Mat(Shapes.Hex("#86B563"), 0.12f), Shapes.Mat(Shapes.Hex("#5A8E4C"), 0.12f) };
            k.Cyl(stone, at, 2.2f, 0.5f, 24); k.Disc(soil, at + V(0, 0.52f, 0), 1.75f, 24);
            for (int i = 0; i < 12; i++) k.Box(wood, at + Quaternion.Euler(0, i * 30, 0) * V(0, 0.54f, 2.0f), V(0.98f, 0.07f, 0.5f), i * 30, 0.5f);
            var rng = new System.Random((int)(at.x * 3 + at.z));
            float R() => (float)rng.NextDouble() - 0.5f;
            // Aspens: three slim pale trunks with dark knots, and loose clouds of leaves.
            for (int i = 0; i < 3; i++)
            {
                var foot = at + Quaternion.Euler(0, i * 120 + 20, 0) * V(0, 0.5f, 0.8f); float h = 4.6f + i * 0.7f; var top = foot + V(R() * 0.7f, h, R() * 0.7f);
                k.Tube(bark, foot, top, 0.11f, 9, false, 0.05f);
                for (int b = 0; b < 5; b++) { var q = Vector3.Lerp(foot, top, 0.12f + b * 0.14f); k.Cyl(knot, q - V(0, 0.03f, 0), 0.112f - b * 0.007f, 0.05f, 9, false); }
                for (int b = 0; b < 20; b++)
                {
                    // A tall egg of small round clumps: widest a third of the way up, closing to a point.
                    float up = (float)rng.NextDouble(), wide = 1.35f * Mathf.Sin(Mathf.PI * Mathf.Pow(0.12f + up * 0.84f, 0.75f)), a = (float)rng.NextDouble() * Mathf.PI * 2;
                    var c = Vector3.Lerp(foot, top, 0.42f + up * 0.68f) + V(Mathf.Cos(a) * wide, 0, Mathf.Sin(a) * wide) * (0.5f + (float)rng.NextDouble() * 0.5f); float r = 0.3f + (float)rng.NextDouble() * 0.24f;
                    var leaf = leaves[rng.Next(3)]; k.Dome(leaf, c, r, r * 0.95f, 8, 3); k.Cyl(leaf, c - V(0, r * 0.7f, 0), r * 0.35f, r * 0.7f, 8, false, 0.5f, r);
                }
            }
            for (int i = 0; i < 10; i++) { var p = at + Quaternion.Euler(0, i * 36, 0) * V(0, 0.52f, 1.35f); k.Dome(leaves[i % 3], p, 0.34f, 0.35f, 8, 3); }
            for (int x = -3; x < 3; x++) for (int z = -3; z < 3; z++) { var c = HouseGrid.ToWorld(HouseGrid.ToCell(at + V(x + 0.5f, 0, z + 0.5f))); if ((c - at).magnitude < 2.5f) Grid.Block(HouseGrid.ToCell(c)); }
        }
    }
}
