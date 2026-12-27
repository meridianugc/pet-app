using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 4, the Commission: the people who say they run the airport. A round chamber with a round table, the
    /// corridor that goes round it, the offices off that, and five more offices that aren't on any door.
    public partial class Workplace
    {
        public const float OfficesW = 68, OfficesD = 48;
        /// The middle of the round table.
        public static readonly Vector3 TableAt = new Vector3(34, 0, 18);
        /// The name on the last door. Set just before the level is built.
        public static string DoorName = "YOU";

        /// The five offices that aren't on the plan: what hides each, where it opens and which way you walk in.
        public class Secret { public string Id, Name; public Transform Cover; public Vector3 Home, Slide; public Vector2Int Cell; public Vector2Int? Front; public float Open; public bool Shut = true; }
        public readonly List<Secret> Secrets = new List<Secret>();
        /// Seats round the table; the last one is empty.
        public readonly List<Avatar> Members = new List<Avatar>();
        public Thing EmptyChair { get; private set; }
        public Transform[] SafeDoors { get; private set; } = new Transform[2];
        /// The pairs of eyes in the Chairman's portraits.
        readonly List<(Transform eye, Vector3 home, Vector3 facing)> eyes = new List<(Transform, Vector3, Vector3)>();
        /// The clouds hanging over the model airport, and the reels going round.
        public readonly List<Transform> Clouds = new List<Transform>(), Reels = new List<Transform>();

        /// The hidden room this spot is in, or null.
        public Secret SecretAt(Vector3 p)
        {
            float x = p.x - O.x, z = p.z - O.z;
            string id = x < 11 && z < 8 ? "chairman" : x < 14 && z >= 9 && z < 15 ? "listening" : x > 59 && z >= 24 && z < 33 ? "weather" : x > 59 && z >= 11 && z < 23 ? "lost" : x > 49 && z < 7 && x < 57 ? "yours" : null;
            return id == null ? null : Secrets.Find(s => s.Id == id);
        }

        /// t: 0 shut, 1 out of the way.
        public void SlideSecret(Secret s, float t)
        {
            s.Open = t; float k = Mathf.SmoothStep(0, 1, t); if (s.Cover != null) s.Cover.position = s.Home + s.Slide * k;
            bool shut = t < 0.6f; if (shut == s.Shut) return; Grid.Block(s.Cell, shut); if (s.Front != null) Grid.Block(s.Front.Value, shut); s.Shut = shut; if (s.Id == "lost" && lockerSign != null) lockerSign.gameObject.SetActive(shut);
        }

        Secret Hide(string id, string name, Transform cover, Vector3 slide, float cellX, float cellZ, float frontX = -1)
        {
            var s = new Secret { Id = id, Name = name, Cover = cover, Home = cover != null ? cover.position : Vector3.zero, Slide = slide, Cell = HouseGrid.ToCell(P(cellX + 0.5f, 0, cellZ + 0.5f)) };
            Grid.Block(s.Cell); if (frontX >= 0) { s.Front = HouseGrid.ToCell(P(frontX + 0.5f, 0, cellZ + 0.5f)); Grid.Block(s.Front.Value); } Secrets.Add(s); return s;
        }

        /// The portraits look at you.
        public void EyesFollow(Vector3 you)
        {
            foreach (var (e, home, f) in eyes)
            {
                if (e == null) continue; var to = you - home; var side = Vector3.Cross(Vector3.up, f); float x = Mathf.Clamp(Vector3.Dot(to, side) / Mathf.Max(0.6f, Vector3.Dot(to, f)), -1, 1), y = Mathf.Clamp(to.y / Mathf.Max(1, to.magnitude), -0.6f, 0.6f);
                e.position = Vector3.Lerp(e.position, home + side * x * 0.016f + Vector3.up * y * 0.009f, 1 - Mathf.Exp(-Time.deltaTime * 6));
            }
        }

        IEnumerator CommissionSteps()
        {
            entryAt = P(34, 0, 42); centerAt = P(34, 0, 18);
            Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this); Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            var walnut = Look.Wood("#4A2E1E", 1); var dark = Look.Wood("#2E1C13", 1); var brass = Shapes.Mat(Shapes.Hex("#C49A4A"), 0.85f); var black = Shapes.Mat(Shapes.Hex("#17181B"), 0.5f); var steel = Shapes.Mat(Shapes.Hex("#8C9299"), 0.7f);
            var marble = Surf.Get("marble", "#33463D", 1); var stone = Surf.Get("ashlar", "#8C8172", 0.9f); var carpet = Surf.Get("carpet", "#6B1F26", 1); var green = Surf.Get("carpet", "#2F4A3E", 1); var cream = Look.Paint("#CDBE9C"); var ceil = Look.Paint("#B8AB8E"); var warm = Shapes.Glow(Shapes.Hex("#FFD79A"));
            var corridor = new CutLook { Floor = carpet, Wall = Look.Paint("#7D5A41"), Dado = walnut, Trim = dark, Ceiling = ceil, DadoH = 1.25f, Panels = true };
            var grand = new CutLook { Floor = marble, Wall = Look.Paint("#4E6257"), Dado = walnut, Trim = dark, Ceiling = ceil, DadoH = 1.5f, Panels = true };
            var room = new CutLook { Floor = marble, Wall = stone, Dado = walnut, Trim = dark, Ceiling = null, DadoH = 1.7f, Panels = true };
            var office = new CutLook { Floor = green, Wall = cream, Dado = walnut, Trim = dark, Ceiling = ceil, DadoH = 1.05f, Panels = true };
            var plain = new CutLook { Floor = Look.Tile("#9BA39A", "#6E766E", 1), Wall = Look.Paint("#A9B09C"), Dado = Look.Paint("#5F7466"), Trim = Shapes.Mat(Shapes.Hex("#3E4A42"), 0.35f), Ceiling = ceil, DadoH = 1.2f };
            var raw = new CutLook { Floor = Surf.Get("slabs", "#5E6864", 1), Wall = Surf.Get("ashlar", "#5F6B66", 0.9f), Dado = null, Trim = null, Ceiling = Surf.Get("concrete", "#565B58", 1) };
            var tech = new CutLook { Floor = Surf.Get("carpet", "#3A3E48", 1), Wall = Look.Paint("#596273"), Dado = black, Trim = steel, Ceiling = Surf.Get("concrete", "#6A6E76", 1), DadoH = 0.9f };
            yield return null;

            // ----- The plan.
            const float H = 3.3f;
            Cut(29, 37, 39, 44, 3.9f, grand); Cut(19, 37, 28, 44, H, office); Cut(40, 37, 47, 44, H, raw); Cut(33, 33, 35, 36, H, corridor); Cut(48, 37, 57, 43, 2.8f, raw); CutDoor(false, 47, 40, 41, 2.1f, false);
            Cut(20, 29, 48, 32, H, corridor); Cut(20, 4, 48, 7, H, corridor); Cut(20, 7, 23, 29, H, corridor); Cut(45, 7, 48, 29, H, corridor);
            foreach (var x in new[] { 20f, 45f }) { CutGap(true, 7, x, x + 3, H); CutGap(true, 29, x, x + 3, H); }
            Cut(24, 8, 44, 28, 7, room);
            Cut(8, 25, 19, 33, H, office); Cut(8, 16, 19, 24, H, plain); Cut(15, 11, 19, 15, 2.8f, plain); Cut(3, 9, 14, 15, H, tech); Cut(12, 1, 19, 8, H, office); Cut(1, 1, 11, 8, 3.7f, grand);
            Cut(49, 25, 58, 33, H, plain); Cut(59, 24, 67, 33, 4.2f, tech); Cut(49, 15, 58, 24, H, plain); Cut(59, 11, 67, 23, 4.2f, raw); Cut(49, 8, 58, 14, H, tech); Cut(49, 1, 57, 7, H, office);
            // Doorways: the elevator hall first, then round the corridor.
            CutDoor(true, 36, 33, 35, 2.7f); CutDoor(true, 32, 33, 35, 2.7f); CutDoor(false, 28, 40, 41); CutDoor(false, 39, 40, 41);
            CutDoor(true, 28, 33, 35, 2.7f); CutDoor(false, 23, 17, 19, 2.7f); CutDoor(false, 44, 17, 19, 2.7f);
            CutDoor(false, 19, 28, 29); CutDoor(false, 19, 20, 21); CutDoor(false, 19, 12, 13); CutDoor(false, 19, 5, 6);
            CutDoor(false, 48, 28, 29); CutDoor(false, 48, 19, 20); CutDoor(false, 48, 11, 12); CutDoor(false, 48, 5, 6);
            CutDoor(false, 14, 13, 14, 2.1f, false); CutDoor(false, 11, 4, 5, 2.1f, false); CutDoor(false, 58, 29, 30, 2.1f, false); CutDoor(false, 58, 19, 20, 2.1f, false);
            // Where the elevator and the stairs go through the back wall.
            CutGap(true, 44, 32.8f, 35.2f, 2.9f); CutGap(true, 44, 42.6f, 44.4f, 2.5f);
            CutTheRest();
            var k = new Kit(); var walls = CutWalls(k); while (walls.MoveNext()) yield return null;
            LevelLift(k, 34, 44, "4", "#6B1F26");
            var shell = k.BuildSteps(root, "The Commission", true, true); while (shell.MoveNext()) yield return null;

            var parts = new[] { Chamber(walnut, dark, brass, stone, warm), Corridors(walnut, brass, warm, black), CommissionHall(walnut, brass, warm, marble, black), RobingRoom(walnut, brass, dark), Landing(stone, steel), CartRoom(stone, steel), Treasurer(walnut, brass, steel, black), Exchange(brass, black, steel), MopCloset(steel, black), BreakAndLockers(steel, black, brass), GuardRoom(black, steel, brass),
                ChairmansOffice(walnut, dark, brass, black), ListeningRoom(black, steel, brass), WeatherRoom(black, steel, brass), LostAndFound(steel, black), YourOffice(walnut, brass, black) };
            foreach (var p in parts) { while (p.MoveNext()) yield return null; yield return null; }
            HidePhoto(4, V(46.6f, 1.55f, 28.93f), 180, V(46.6f, 0, 28.0f), 0);
        }

        // ---------- The round table ----------

        static readonly string[] MemberModels = { "Casual_Male", "Casual3_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual_Bald", "Casual2_Female" };
        public const int RobeColor = 108;

        /// Where seat i of nine is, and the way it faces.
        public static (Vector3 at, float yaw) CouncilSeat(int i) { float a = i * 40f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; return (TableAt + d * 3.75f, a + 180); }

        IEnumerator Chamber(Material walnut, Material dark, Material brass, Material stone, Material warm)
        {
            float cx = TableAt.x, cz = TableAt.z; var k = new Kit(); var red = Surf.Get("weave", "#5A1720", 1.5f); var gold = Shapes.Mat(Shapes.Hex("#D9B45A"), 0.8f); var plaster = Look.Paint("#A9977A"); var deep = Look.Paint("#4E3B33"); var glow = Shapes.Glow(Shapes.Hex("#FFB95E"));
            // Twelve columns, and a ceiling that climbs in rings to an eye.
            for (int i = 0; i < 12; i++)
            {
                float a = (i * 30 + 15) * Mathf.Deg2Rad; float x = cx + Mathf.Sin(a) * 8.7f, z = cz + Mathf.Cos(a) * 8.7f;
                k.Cyl(stone, P(x, 0, z), 0.52f, 0.3f, 20); k.Cyl(stone, P(x, 0.3f, z), 0.36f, 5.9f, 20, false, 0.5f, 0.31f); k.Cyl(stone, P(x, 6.2f, z), 0.44f, 0.22f, 20); k.Block(stone, P(x, 6.42f, z), V(1.0f, 0.6f, 1.0f), -a * Mathf.Rad2Deg * -1, 0.5f);
                k.Ring(brass, P(x, 0.34f, z), 0.375f, 0.08f, 20); k.Ring(brass, P(x, 6.08f, z), 0.335f, 0.08f, 20); Grid.Block(HouseGrid.ToCell(P(x, 0, z)));
                var inw = V(-Mathf.Sin(a), 0, -Mathf.Cos(a)); k.Tube(brass, P(x, 2.45f, z) + inw * 0.34f, P(x, 2.45f, z) + inw * 0.52f, 0.025f, 8); k.Cyl(brass, P(x, 2.42f, z) + inw * 0.52f, 0.05f, 0.12f, 10, true, 0.5f, 0.09f); k.Cyl(glow, P(x, 2.54f, z) + inw * 0.52f, 0.045f, 0.2f, 10, true, 0.5f, 0.02f);
            }
            yield return null;
            const int sides = 48; float r = 8.2f, y = 7;
            // The square ceiling round the opening.
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, a2 = (i + 1) * Mathf.PI * 2 / sides; Vector3 Rim(float t) => P(cx + Mathf.Cos(t) * r, y, cz + Mathf.Sin(t) * r); Vector3 Edge(float t) { float c = Mathf.Cos(t), s = Mathf.Sin(t), m = 10.05f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(s)); return P(cx + c * m, y, cz + s * m); }
                Vector3 p0 = Rim(a), p1 = Rim(a2), e0 = Edge(a), e1 = Edge(a2); Vector2 U(Vector3 q) => new Vector2(q.x, q.z) * 0.5f; k.Quad(plaster, p0, e0, e1, p1, U(p0), U(e0), U(e1), U(p1)); k.Quad(plaster, p1, e1, e0, p0, U(p1), U(e1), U(e0), U(p0));
            }
            for (int s = 0; s < 6; s++)
            {
                float r1 = r - 1.12f; k.Ring(s % 2 == 0 ? deep : plaster, P(cx, y, cz), r, 0.42f, sides, 0, 360, true); k.Ring(glow, P(cx, y + 0.36f, cz), r - 0.02f, 0.05f, sides, 0, 360, true);
                RingBelow(k, s % 2 == 0 ? plaster : deep, P(cx, y + 0.42f, cz), r1, r, sides);
                for (int i = 0; i < 24; i++) { float a = i * 15f; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; k.Box(brass, P(cx, y + 0.4f, cz) + d * (r - 0.56f), V(0.05f, 0.05f, 1.0f), a, 0.5f, true, true); }
                r = r1; y += 0.42f;
            }
            // The eye: a lizard's, lit from behind.
            RingBelow(k, glow, P(cx, y + 0.2f, cz), 0, r, sides); k.Ring(deep, P(cx, y, cz), r, 0.2f, sides, 0, 360, true);
            for (int i = -6; i <= 6; i++) { float t = i / 6.5f; k.Box(Shapes.Mat(Shapes.Hex("#14100C"), 0.2f), P(cx, y + 0.17f, cz + t * r), V(0.42f * Mathf.Sqrt(1 - t * t), 0.03f, r / 6.4f), 0, 0.5f, true, true); }
            yield return null;
            // The floor: rings of brass in the marble, and their mark under the table's edge.
            foreach (var q in new[] { 8.0f, 7.8f, 5.6f }) for (int i = 0; i < sides; i++) { float a = i * 360f / sides; var d = Quaternion.Euler(0, a, 0) * Vector3.forward; k.Box(gold, P(cx, 0.006f, cz) + d * q, V(q * Mathf.PI * 2 / sides + 0.02f, 0.012f, q > 7.9f ? 0.1f : 0.04f), a, 0.5f); }
            foreach (var a in new[] { 0f, 90, 180, 270 }) { var d = Quaternion.Euler(0, a + 20, 0) * Vector3.forward; Lizard(k, gold, P(cx, 0.014f, cz) + d * 6.7f, Quaternion.Euler(90, a + 20, 0), 1.5f); }
            // The table: a drum with a cloth to the floor, a green top, and what they're deciding about in the middle.
            k.Cyl(red, P(cx, 0, cz), 2.86f, 0.72f, 40, false, 0.5f, 2.78f); k.Ring(gold, P(cx, 0.03f, cz), 2.87f, 0.05f, 40); k.Cyl(dark, P(cx, 0.72f, cz), 2.95f, 0.07f, 48); k.Ring(brass, P(cx, 0.73f, cz), 2.957f, 0.04f, 48); k.Disc(Surf.Get("leather", "#23402F", 1), P(cx, 0.794f, cz), 2.6f, 48); k.Ring(gold, P(cx, 0.79f, cz), 2.6f, 0.008f, 48);
            Lizard(k, gold, P(cx + 1.1f, 0.802f, cz - 1.0f), Quaternion.Euler(90, 40, 0), 1.0f);
            for (int gx = -3; gx <= 3; gx++) for (int gz = -3; gz <= 3; gz++) if (new Vector2(gx, gz).magnitude < 3.4f) Grid.Block(HouseGrid.ToCell(P(cx + gx, 0, cz + gz)));
            for (int i = 0; i < 9; i++)
            {
                // A place each: papers, a pen, a little lamp, water.
                var (at, yaw) = CouncilSeat(i); var rot = Quaternion.Euler(0, yaw, 0); var c = O + TableAt + (at - TableAt).normalized * 2.25f + Vector3.up * 0.8f;
                k.Box(Shapes.Mat(Shapes.Hex(i % 3 == 0 ? "#C9B07A" : "#EFE9DA"), 0.15f), c + rot * V(0.02f, 0.006f, 0), V(0.24f, 0.012f, 0.32f), yaw + i * 7 % 11, 0.5f); k.Box(gold, c + rot * V(0.2f, 0.008f, 0), V(0.012f, 0.012f, 0.15f), yaw + 20, 0.5f);
                k.Cyl(brass, c + rot * V(-0.32f, 0, 0.12f), 0.07f, 0.02f, 12); k.Tube(brass, c + rot * V(-0.32f, 0, 0.12f), c + rot * V(-0.32f, 0.26f, 0.12f), 0.012f, 6); k.Dome(Shapes.Glow(Shapes.Hex("#3F8F63")), c + rot * V(-0.32f, 0.24f, 0.12f), 0.11f, 0.08f, 14, 4); k.Cyl(Shapes.Mat(Shapes.Hex("#BFD6DE"), 0.9f), c + rot * V(0.34f, 0, 0.14f), 0.035f, 0.11f, 10);
                Throne(k, O + at + rot * V(0, 0, -0.16f), yaw, dark, red, brass, i == 0); if (i != 8) Grid.Block(HouseGrid.ToCell(O + at));
            }
            yield return null;
            // A model of the airport, tents and all, with the levels hanging under it.
            for (int i = 0; i < 7; i++) k.Cyl(Shapes.Mat(Shapes.Hex("#F0F2F4"), 0.3f), P(cx - 0.6f + i * 0.2f, 1.42f, cz), 0.13f, 0.16f, 8, false, 0.5f, 0.01f); k.Box(steelish, P(cx, 1.4f, cz), V(1.7f, 0.04f, 0.6f), 0, 0.5f, true, true);
            for (int i = 0; i < 8; i++) { float s = 0.75f - i * 0.05f; k.Box(i < 4 ? glow : Shapes.Mat(Shapes.Hex("#4A3A2C"), 0.4f), P(cx, 1.33f - i * 0.065f, cz), V(s * 1.6f, 0.02f, s * 0.7f), i * 9, 0.5f, true, true); } k.Tube(brass, P(cx, 0.79f, cz), P(cx, 1.42f, cz), 0.02f, 8); k.Cyl(brass, P(cx, 0.79f, cz), 0.34f, 0.03f, 24);
            var b = k.BuildSteps(root, "Chamber", true, true); while (b.MoveNext()) yield return null;

            var map = WallMap(dark, brass); while (map.MoveNext()) yield return null;
            for (int i = 0; i < 8; i++)
            {
                var (at, yaw) = CouncilSeat(i); var a = Person("member" + i, i == 0 ? "The Chair" : "Member " + (i + 1), MemberModels[i], i * 2 % 6, i * 3 % 8, RobeColor, RobeColor, at, yaw, true, 0.5f);
                Robe.On(a, true); Members.Add(a); yield return null;
            }
            var (ea, ey) = CouncilSeat(8); var seat = Group("Empty chair", ea); var sb = seat.AddComponent<BoxCollider>(); sb.center = V(0, 0.8f, 0); sb.size = V(0.9f, 1.6f, 0.9f); var back = Quaternion.Euler(0, ey, 0) * Vector3.back;
            EmptyChair = Station(seat, "chair", "The empty chair", ea + back * 1.0f, ey); EmptyChair.Seat = O + ea + Vector3.up * 0.5f; EmptyChair.SeatYaw = ey;
            foreach (var (x, z) in new[] { (cx - 5.6f, cz - 5.6f), (cx + 5.6f, cz - 5.6f), (cx - 5.6f, cz + 5.6f), (cx + 5.6f, cz + 5.6f) }) UnderLamp(x, 3.2f, z, "#FFC98A", 11, 5);
            UnderLamp(cx, 5.2f, cz, "#FFD9A0", 14, 14);
        }

        static Material steelish => Shapes.Mat(Shapes.Hex("#9AA0A8"), 0.6f);

        /// A chair somebody important sits in: a high back with a point, arms, buttoned red leather.
        void Throne(Kit k, Vector3 foot, float yaw, Material wood, Material cloth, Material brass, bool tall)
        {
            var r = Quaternion.Euler(0, yaw, 0); float h = tall ? 2.0f : 1.6f;
            foreach (var x in new[] { -0.3f, 0.3f }) { foreach (var z in new[] { -0.28f, 0.28f }) k.Box(wood, foot + r * V(x, z < 0 ? h / 2 : 0.24f, z), V(0.07f, z < 0 ? h : 0.48f, 0.07f), yaw, 0.5f, true); k.Box(wood, foot + r * V(x, 0.7f, 0.02f), V(0.08f, 0.05f, 0.56f), yaw, 0.5f, true, true); k.Box(wood, foot + r * V(x, 0.58f, 0.26f), V(0.06f, 0.24f, 0.06f), yaw, 0.5f); k.Dome(brass, foot + r * V(x, h, -0.28f), 0.045f, 0.07f, 10, 4); }
            k.Box(wood, foot + r * V(0, 0.42f, 0), V(0.66f, 0.08f, 0.62f), yaw, 0.5f, true, true); k.Box(cloth, foot + r * V(0, 0.48f, 0.01f), V(0.52f, 0.06f, 0.52f), yaw, 0.5f);
            k.Box(wood, foot + r * V(0, (h + 0.5f) / 2, -0.3f), V(0.6f, h - 0.5f, 0.04f), yaw, 0.5f, true, true); k.Box(cloth, foot + r * V(0, (h + 0.62f) / 2, -0.27f), V(0.46f, h - 0.75f, 0.04f), yaw, 0.5f, true, true);
            for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) k.Dome(brass, foot + r * V(-0.14f + j * 0.14f, 0.85f + i * (h - 1.05f) / 3.6f, -0.248f), 0.012f, 0.008f, 6, 2);
            k.Box(wood, foot + r * V(0, h + 0.02f, -0.3f), V(0.5f, 0.1f, 0.06f), yaw, 0.5f, true, true); k.Box(wood, foot + r * V(0, h + 0.1f, -0.3f), V(0.26f, 0.08f, 0.06f), yaw, 0.5f, true, true);
        }

        /// The map: every coast in brass studs, a red thread from each airport to this one.
        IEnumerator WallMap(Material dark, Material brass)
        {
            var k = new Kit(); const float w = 12.4f, h = 4.2f, y0 = 1.75f; float x0 = TableAt.x - w / 2; var sea = Surf.Get("leather", "#1F3540", 2); var red = Shapes.Glow(Shapes.Hex("#E2452F")); var lit = Shapes.Glow(Shapes.Hex("#FFD27A"));
            k.Box(dark, P(TableAt.x, y0 + h / 2, 8.1f), V(w + 0.4f, h + 0.4f, 0.12f), 0, 0.5f, true, true); k.Box(sea, P(TableAt.x, y0 + h / 2, 8.17f), V(w, h, 0.02f), 0, 0.5f, true, true);
            foreach (var y in new[] { y0 - 0.1f, y0 + h + 0.1f }) k.Tube(brass, P(x0 - 0.1f, y, 8.2f), P(x0 + w + 0.1f, y, 8.2f), 0.03f, 8);
            // Land, as a few lumps each: middle (0-1 across and up), half sizes, tilt.
            var land = new[] { (0.17f, 0.72f, 0.10f, 0.15f, 10f), (0.10f, 0.80f, 0.07f, 0.09f, 0f), (0.22f, 0.55f, 0.035f, 0.09f, -25f), (0.29f, 0.90f, 0.05f, 0.06f, 0f), (0.29f, 0.33f, 0.045f, 0.10f, 0f), (0.31f, 0.19f, 0.022f, 0.12f, -8f), (0.50f, 0.74f, 0.045f, 0.08f, 0f), (0.53f, 0.86f, 0.03f, 0.08f, -20f), (0.51f, 0.46f, 0.06f, 0.10f, 0f), (0.54f, 0.30f, 0.04f, 0.14f, 0f), (0.70f, 0.78f, 0.16f, 0.14f, 0f), (0.66f, 0.55f, 0.03f, 0.10f, 0f), (0.76f, 0.56f, 0.03f, 0.09f, 15f), (0.80f, 0.66f, 0.06f, 0.10f, 0f), (0.86f, 0.26f, 0.055f, 0.08f, 0f), (0.81f, 0.42f, 0.04f, 0.025f, -15f), (0.90f, 0.70f, 0.012f, 0.06f, 20f) };
            bool Land(float u, float v) { foreach (var (cx, cy, a, b, t) in land) { float dx = (u - cx) * w / h, dy = v - cy, s = Mathf.Sin(t * Mathf.Deg2Rad), c = Mathf.Cos(t * Mathf.Deg2Rad); float p = (dx * c + dy * s) / (a * w / h), q = (-dx * s + dy * c) / b; if (p * p + q * q < 1 + 0.25f * Mathf.Sin(u * 90 + v * 40)) return true; } return false; }
            for (int i = 0; i < 88; i++) { for (int j = 0; j < 30; j++) { float u = (i + 0.5f) / 88, v = (j + 0.5f) / 30; if (Land(1 - u, v)) k.Box(brass, P(x0 + u * w, y0 + v * h, 8.19f), V(0.085f, 0.085f, 0.025f), 45, 0.5f, true, true); } if (i % 11 == 10) yield return null; }
            // Seen from inside the room east is on the right, and x runs the other way there.
            Vector3 On(float u, float v, float off) => P(x0 + (1 - u) * w, y0 + v * h, 8.2f + off); var home = On(0.17f, 0.66f, 0.05f);
            foreach (var (u, v) in new[] { (0.08f, 0.70f), (0.25f, 0.70f), (0.30f, 0.30f), (0.49f, 0.76f), (0.53f, 0.66f), (0.54f, 0.84f), (0.55f, 0.25f), (0.66f, 0.58f), (0.80f, 0.64f), (0.90f, 0.72f), (0.87f, 0.24f) })
            {
                var to = On(u, v, 0.05f); k.Tube(lit, to - Vector3.forward * 0.03f, to + Vector3.forward * 0.02f, 0.05f, 12); var last = home;
                for (int i = 1; i <= 8; i++) { float t = i / 8f; var p = Vector3.Lerp(home, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f * Vector3.Distance(home, to) / 2 + Vector3.forward * 0.02f; k.Tube(red, last, p, 0.008f, 4, false); last = p; }
            }
            k.Tube(red, home - Vector3.forward * 0.04f, home + Vector3.forward * 0.04f, 0.11f, 20); k.Tube(lit, home, home + Vector3.forward * 0.05f, 0.06f, 16);
            foreach (var x in new[] { -4.2f, 0, 4.2f }) { k.Tube(brass, P(TableAt.x + x, y0 + h + 0.4f, 8.0f), P(TableAt.x + x, y0 + h + 0.4f, 8.7f), 0.02f, 6); k.Box(brass, P(TableAt.x + x, y0 + h + 0.36f, 8.72f), V(1.3f, 0.09f, 0.13f), 0, 0.5f); k.Box(lit, P(TableAt.x + x, y0 + h + 0.31f, 8.72f), V(1.2f, 0.02f, 0.09f), 0, 0.5f, false, true); }
            var b = k.BuildSteps(root, "Wall map", false, true); while (b.MoveNext()) yield return null;
            Sign(P(TableAt.x, y0 - 0.42f, 8.12f), 0, "EVERYTHING LANDS SOMEWHERE", "#2E1C13", 5.2f, 0.34f);
            var g = Group("Wall map", V(TableAt.x, 0, 8.2f)); var c = g.AddComponent<BoxCollider>(); c.center = V(0, 3, 0); c.size = V(12, 4.4f, 0.3f); Station(g, "map", "The wall map", V(TableAt.x, 0, 10.2f), 180);
            UnderLamp(TableAt.x - 4, 5.6f, 10.4f, "#FFE0B0", 7, 5); UnderLamp(TableAt.x + 4, 5.6f, 10.4f, "#FFE0B0", 7, 5);
        }

        // ---------- The corridor and the front rooms ----------

        /// A brass wall lamp with a cloth shade. yaw is the way it faces.
        void Sconce(Kit k, Vector3 at, float yaw, Material brass, Material warm)
        {
            var r = Quaternion.Euler(0, yaw, 0); k.Box(brass, at, V(0.1f, 0.24f, 0.03f), yaw, 0.5f, true, true); k.Tube(brass, at, at + r * V(0, 0.02f, 0.16f), 0.014f, 6); k.Cyl(warm, at + r * V(0, 0.02f, 0.16f), 0.1f, 0.17f, 14, true, 0.5f, 0.07f);
        }

        /// A painted face in a gold frame, w by h, hung facing yaw. moving: the eyes are their own pieces and follow you.
        void Portrait(Kit k, Vector3 at, float yaw, float w, float h, int seed, bool moving)
        {
            var r = Quaternion.Euler(0, yaw, 0); var c = O + at; var gold = Shapes.Mat(Shapes.Hex("#B98F3E"), 0.7f); Vector3 Q(float x, float y, float z) => c + r * V(x * h, y * h, z);
            Material C(string hex) => Shapes.Mat(Shapes.Hex(hex), 0.12f); string Pick(params string[] a) => a[seed % a.Length];
            k.Box(gold, c, V(w + 0.16f, h + 0.16f, 0.05f), yaw, 0.5f, true, true); k.Box(C("#3B2A17"), c + r * V(0, 0, 0.02f), V(w + 0.06f, h + 0.06f, 0.03f), yaw, 0.5f, true, true); k.Box(C(Pick("#2F3B33", "#3C2F2A", "#2B3340")), c + r * V(0, 0, 0.03f), V(w, h, 0.03f), yaw, 0.5f, true, true);
            void Oval(Material m, float x, float y, float rx, float ry, float z) { const int n = 20; var mid = Q(x, y, z); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; var p = Q(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry, z); var q = Q(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry, z); k.Tri(m, mid, p, q, Vector2.zero, Vector2.right, Vector2.up); k.Tri(m, mid, q, p, Vector2.zero, Vector2.right, Vector2.up); } }
            void Slab(Material m, Vector2 a, Vector2 b, Vector2 d, Vector2 e, float z) { Vector3 p = Q(a.x, a.y, z), q = Q(b.x, b.y, z), s = Q(d.x, d.y, z), t = Q(e.x, e.y, z); k.Quad(m, p, q, s, t, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, t, s, q, p, Vector2.right, Vector2.one, Vector2.up, Vector2.zero); }
            var skin = C(Pick("#C99A78", "#E0B796", "#8D5F43", "#D8A988")); var hair = C(Pick("#C9C4B8", "#2A211C", "#7A5A3A", "#8E8E90")); var suit = C(Pick("#1E2024", "#2B1518", "#1D2A24")); float sw = w / h * 0.44f;
// Every layer of paint stands 4 mm off the one under it: closer than that and they'd flicker, this far out.
            Slab(suit, new Vector2(-sw, -0.5f), new Vector2(-sw * 0.92f, -0.26f), new Vector2(sw * 0.92f, -0.26f), new Vector2(sw, -0.5f), 0.050f); Slab(suit, new Vector2(-sw * 0.92f, -0.26f), new Vector2(-0.09f, -0.15f), new Vector2(0.09f, -0.15f), new Vector2(sw * 0.92f, -0.26f), 0.050f);
            Slab(C("#EDE8DC"), new Vector2(-0.075f, -0.16f), new Vector2(0, -0.40f), new Vector2(0, -0.40f), new Vector2(0.075f, -0.16f), 0.054f); Slab(C(Pick("#7A1F26", "#2F5D50", "#B08A3A")), new Vector2(-0.02f, -0.19f), new Vector2(-0.028f, -0.38f), new Vector2(0.028f, -0.38f), new Vector2(0.02f, -0.19f), 0.062f);
            Slab(skin, new Vector2(-0.05f, -0.2f), new Vector2(-0.05f, 0), new Vector2(0.05f, 0), new Vector2(0.05f, -0.2f), 0.058f);
            Oval(hair, 0, 0.115f, 0.142f, 0.165f, 0.062f); Oval(skin, 0, 0.055f, 0.122f, 0.17f, 0.070f); foreach (var s in new[] { -1, 1 }) { Oval(skin, s * 0.122f, 0.05f, 0.02f, 0.04f, 0.066f); Oval(hair, s * 0.05f, 0.118f, 0.034f, 0.009f, 0.078f); Oval(C("#F4F1EA"), s * 0.05f, 0.082f, 0.027f, 0.015f, 0.074f); }
            Oval(C(Pick("#A8775A", "#BF9274", "#6E4833", "#B58668")), 0, 0.028f, 0.018f, 0.032f, 0.074f); Oval(C("#8A4A42"), 0, -0.045f, 0.038f, 0.009f, 0.074f); if (seed % 3 == 0) { Oval(hair, 0, -0.022f, 0.05f, 0.013f, 0.078f); }
            Sign(c + r * V(0, -h / 2 - 0.02f, 0.05f), yaw, Pick("CHAIR 1889", "CHAIR 1931", "CHAIR 1964", "CHAIR 1995", "CHAIR 2121"), "#8E6A2C", 0.34f, 0.09f);
            foreach (var s in new[] { -1, 1 })
            {
                if (!moving) { Oval(C("#1B1512"), s * 0.05f, 0.082f, 0.012f, 0.013f, 0.079f); continue; }
                var e = Shapes.Ball(root, Q(s * 0.05f, 0.082f, 0.075f), 0.024f * h, Shapes.Mat(Shapes.Hex("#120D0A"), 0.8f), "Eye").transform; e.localScale = new Vector3(0.026f, 0.028f, 0.026f) * h; e.rotation = r; eyes.Add((e, e.position, r * Vector3.forward));
            }
        }

        IEnumerator Corridors(Material walnut, Material brass, Material warm, Material black)
        {
            var k = new Kit(); var runner = Surf.Get("carpet", "#7E2A2E", 1); var gold = Shapes.Mat(Shapes.Hex("#B98F3E"), 0.5f);
            // A gold line along both edges of the carpet, lamps every few meters, faces between them.
            foreach (var (x0, z0, x1, z1) in new[] { (20.4f, 29.4f, 47.6f, 29.4f), (20.4f, 31.6f, 47.6f, 31.6f), (20.4f, 4.4f, 47.6f, 4.4f), (20.4f, 6.6f, 47.6f, 6.6f), (20.4f, 4.4f, 20.4f, 31.6f), (22.6f, 6.6f, 22.6f, 29.4f), (45.4f, 6.6f, 45.4f, 29.4f), (47.6f, 4.4f, 47.6f, 31.6f) }) k.Box(gold, P((x0 + x1) / 2, 0.006f, (z0 + z1) / 2), V(Mathf.Max(0.05f, x1 - x0), 0.01f, Mathf.Max(0.05f, z1 - z0)), 0, 0.5f);
            foreach (var x in new[] { 24.5f, 30f, 38f, 43.5f }) { Sconce(k, P(x, 1.95f, 31.94f), 180, brass, warm); Sconce(k, P(x, 1.95f, 4.06f), 0, brass, warm); }
            foreach (var z in new[] { 9.5f, 15.5f, 23.5f, 26.5f }) { Sconce(k, P(20.06f, 1.95f, z - 1.2f), 90, brass, warm); Sconce(k, P(47.94f, 1.95f, z - 0.8f), 270, brass, warm); }
            yield return null;
            int n = 0; foreach (var x in new[] { 22.3f, 27.2f, 40.8f }) Portrait(k, V(x, 2.05f, 31.95f), 180, 0.9f, 1.2f, n++, false); foreach (var x in new[] { 27.2f, 34f, 40.8f }) Portrait(k, V(x, 2.05f, 4.05f), 0, 0.9f, 1.2f, n++, false); yield return null;
            foreach (var (z, x, yaw) in new[] { (24.6f, 20.05f, 90f), (10.2f, 22.95f, 270f), (24.4f, 45.05f, 90f), (10.2f, 45.05f, 90f) }) Portrait(k, V(x, 2.05f, z), yaw, 0.9f, 1.2f, n++, false);
            // Ceiling lamps down the middle: milk glass on a brass stem.
            foreach (var (x, z) in new[] { (21.5f, 30.5f), (28f, 30.5f), (34f, 30.5f), (40f, 30.5f), (46.5f, 30.5f), (21.5f, 5.5f), (28f, 5.5f), (34f, 5.5f), (40f, 5.5f), (46.5f, 5.5f), (21.5f, 13f), (21.5f, 21.5f), (46.5f, 13f), (46.5f, 21.5f), (34f, 34.6f) }) { k.Tube(brass, P(x, 2.95f, z), P(x, 3.3f, z), 0.015f, 6); k.Cyl(brass, P(x, 2.92f, z), 0.14f, 0.04f, 16); k.Cyl(warm, P(x, 2.72f, z), 0.12f, 0.2f, 16, true, 0.5f, 0.2f); k.Disc(warm, P(x, 2.72f, z), 0.12f, 12); }
            yield return null;
            // A console table with a phone nobody answers, a bust, plants, an ashtray stand.
            k.Block(walnut, P(37.2f, 0.72f, 31.6f), V(1.5f, 0.06f, 0.45f), 0, 0.5f); foreach (var x in new[] { -0.65f, 0.65f }) foreach (var z in new[] { -0.16f, 0.16f }) k.Box(walnut, P(37.2f + x, 0.36f, 31.6f + z), V(0.06f, 0.72f, 0.06f), 0, 0.5f); Phone(k, P(37.0f, 0.78f, 31.6f), 180, "#17181B"); Block(V(37.2f, 0, 31.6f), 0, V(1.5f, 1, 0.45f));
            foreach (var (x, z) in new[] { (20.6f, 6.4f), (47.4f, 29.6f) }) { k.Block(Surf.Get("marble", "#D8D2C4", 1), P(x, 0, z), V(0.44f, 1.1f, 0.44f), 0, 0.5f); Bust(k, P(x, 1.1f, z), x < 30 ? 45 : 225, Surf.Get("marble", "#E8E2D4", 1)); }
            var b = k.BuildSteps(root, "Corridor", true, true); while (b.MoveNext()) yield return null;
            foreach (var (x, z) in new[] { (20.6f, 31.4f), (47.4f, 4.6f) }) { Put(new[] { "pottedPlant" }, V(x, 0, z), 0, V(0.6f, 1.5f, 0.6f)); yield return null; }
            // Every door says what it is. Except the ones that aren't there.
            foreach (var (x, z, yaw, s) in new[] { (20.03f, 27.4f, 90f, "TREASURER"), (20.03f, 19.4f, 90f, "EXCHANGE"), (20.03f, 11.4f, 90f, "MOPS"), (20.03f, 4.55f, 90f, "LIBRARY"), (47.97f, 27.4f, 270f, "BREAK ROOM"), (47.97f, 18.4f, 270f, "LOCKERS"), (47.97f, 10.4f, 270f, "SECURITY") }) Sign(P(x, 1.62f, z), yaw, s, "#6B1F26", 0.86f, 0.2f);
            foreach (var (x, z, yaw) in new[] { (32.2f, 29.03f, 0f), (22.97f, 16.2f, 270f), (45.03f, 16.2f, 90f) }) Sign(P(x, 1.7f, z), yaw, "COUNCIL IN SESSION", "#2F5D50", 1.2f, 0.22f);
            foreach (var (x, z) in new[] { (24.8f, 30.5f), (34f, 30.5f), (43.2f, 30.5f), (24.8f, 5.5f), (34f, 5.5f), (43.2f, 5.5f), (21.5f, 11f), (21.5f, 19f), (21.5f, 26f), (46.5f, 11f), (46.5f, 19f), (46.5f, 26f) }) UnderLamp(x, 2.4f, z, "#FFCF94", 7, 2.6f);
        }

        /// A desk phone with a handset and a dial.
        void Phone(Kit k, Vector3 at, float yaw, string hex)
        {
            var r = Quaternion.Euler(0, yaw, 0); var m = Shapes.Mat(Shapes.Hex(hex), 0.7f); var pale = Shapes.Mat(Shapes.Hex("#E8E2D2"), 0.4f);
            k.Box(m, at + r * V(0, 0.035f, 0), V(0.2f, 0.07f, 0.19f), yaw, 0.5f); k.Box(m, at + r * V(0, 0.085f, -0.03f), V(0.15f, 0.05f, 0.1f), r * Quaternion.Euler(-18, 0, 0), Vector2.one, true, true); k.Tube(pale, at + r * V(0, 0.085f, 0.045f), at + r * V(0, 0.1f, 0.055f), 0.048f, 16); k.Tube(m, at + r * V(0, 0.09f, 0.046f), at + r * V(0, 0.105f, 0.056f), 0.02f, 10);
            k.Tube(m, at + r * V(-0.1f, 0.14f, -0.04f), at + r * V(0.1f, 0.14f, -0.04f), 0.016f, 8); foreach (var s in new[] { -0.1f, 0.1f }) k.Cyl(m, at + r * V(s, 0.1f, -0.04f), 0.03f, 0.045f, 12);
        }

        void Bust(Kit k, Vector3 at, float yaw, Material m)
        {
            var r = Quaternion.Euler(0, yaw, 0); k.Cyl(m, at, 0.13f, 0.08f, 16, true, 0.5f, 0.08f); k.Cyl(m, at + Vector3.up * 0.08f, 0.15f, 0.12f, 16, true, 0.5f, 0.1f); k.Box(m, at + Vector3.up * 0.15f, V(0.36f, 0.14f, 0.18f), yaw, 0.5f, true, true); k.Cyl(m, at + Vector3.up * 0.2f, 0.055f, 0.12f, 12);
            k.Cyl(m, at + Vector3.up * 0.3f, 0.065f, 0.12f, 14, false, 0.5f, 0.1f); k.Dome(m, at + Vector3.up * 0.42f, 0.1f, 0.11f, 16, 6); k.Box(m, at + Vector3.up * 0.4f + r * V(0, 0, 0.1f), V(0.03f, 0.07f, 0.04f), yaw, 0.5f, true, true);
        }

        IEnumerator CommissionHall(Material walnut, Material brass, Material warm, Material marble, Material black)
        {
            var k = new Kit(); var gold = Shapes.Mat(Shapes.Hex("#D9B45A"), 0.8f); var white = Surf.Get("marble", "#D8D2C4", 1);
            for (int i = 0; i < 40; i++) foreach (var q in new[] { 2.3f, 2.1f }) { var d = Quaternion.Euler(0, i * 9, 0) * Vector3.forward; k.Box(q > 2.2f ? white : gold, P(34, 0.006f, 40.4f) + d * q, V(0.38f, 0.012f, q > 2.2f ? 0.16f : 0.03f), i * 9, 0.5f); } Lizard(k, gold, P(34, 0.012f, 40.4f), Quaternion.Euler(90, 180, 0), 3.2f);
            // The front desk: nobody ever sits there, but the book is always up to date.
            k.Block(walnut, P(30.6f, 0, 38.8f), V(0.8f, 1.08f, 2.2f), 0, 0.5f); k.Box(marble, P(30.6f, 1.1f, 38.8f), V(0.96f, 0.05f, 2.36f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(brass, P(31.01f, 0.55f, 38.0f + i * 0.54f), V(0.02f, 0.8f, 0.03f), 0, 0.5f, true, true); Block(V(30.6f, 0, 38.8f), 0, V(0.9f, 1, 2.3f));
            k.Box(Surf.Get("leather", "#5A1720", 1), P(30.6f, 1.14f, 38.7f), V(0.46f, 0.03f, 0.66f), 8, 0.5f); foreach (var s in new[] { -0.155f, 0.155f }) k.Box(Shapes.Mat(Shapes.Hex("#EFE6CF"), 0.15f), P(30.6f, 1.17f, 38.7f + s), V(0.4f, 0.03f, 0.3f), 8, 0.5f); Phone(k, P(30.6f, 1.125f, 39.5f), 90, "#7A1F26"); k.Cyl(brass, P(30.62f, 1.125f, 38.0f), 0.05f, 0.02f, 12); k.Dome(brass, P(30.62f, 1.145f, 38.0f), 0.045f, 0.035f, 14, 4);
            Sconce(k, P(29.06f, 2.1f, 42.4f), 90, brass, warm); Sconce(k, P(38.94f, 2.1f, 42.4f), 270, brass, warm); Sconce(k, P(31.2f, 2.1f, 37.06f), 0, brass, warm); Sconce(k, P(36.8f, 2.1f, 37.06f), 0, brass, warm); Portrait(k, V(38.95f, 2.2f, 38.5f), 270, 1.1f, 1.5f, 4, false); Portrait(k, V(29.05f, 2.2f, 38.5f), 90, 1.1f, 1.5f, 3, false);
            var b = k.BuildSteps(root, "Front hall", true, true); while (b.MoveNext()) yield return null;
            Put(new[] { "chandelier" }, V(34, 2.75f, 40.4f), 0, V(1.5f, 1.1f, 1.5f), false); Put(new[] { "bench" }, V(38.4f, 0, 38.5f), 270, V(1.8f, 0.48f, 0.5f)); yield return null; Put(new[] { "flagStand" }, V(29.6f, 0, 43.4f), 135, V(0.6f, 2.2f, 0.6f)); Put(new[] { "flagStand" }, V(38.4f, 0, 43.4f), 225, V(0.6f, 2.2f, 0.6f));
            Sign(P(34, 3.25f, 37.03f), 0, "THE COMMISSION", "#2E1C13", 3.4f, 0.42f); Sign(P(37.4f, 1.62f, 43.95f), 180, "NO VISITORS.  NO WINDOWS.", "#6B1F26", 1.7f, 0.24f);
            Station(BoxAt("Guest book", V(30.6f, 1.2f, 38.7f), V(0.9f, 0.5f, 1.2f)), "book", "The guest book", V(31.9f, 0, 38.7f), 270).Touch = P(30.9f, 1.2f, 38.7f);
            UnderLamp(34, 3.1f, 40.4f, "#FFD9A0", 9, 5);
        }

        GameObject BoxAt(string name, Vector3 at, Vector3 size) { var g = Group(name, at); g.AddComponent<BoxCollider>().size = size; return g; }

        IEnumerator RobingRoom(Material walnut, Material brass, Material dark)
        {
            var k = new Kit(); var robe = Surf.Get("weave", "#5E1D28", 1.5f); var fold = Surf.Get("weave", "#45141D", 1.5f); var cord = Shapes.Mat(Shapes.Hex("#C9A65A"), 0.4f);
            k.Box(walnut, P(23.5f, 1.95f, 43.9f), V(8.2f, 0.16f, 0.06f), 0, 0.5f, true, true); k.Box(walnut, P(23.5f, 2.3f, 43.75f), V(8.4f, 0.05f, 0.4f), 0, 0.5f, true, true);
            for (int i = 0; i < 10; i++)
            {
                float x = 19.9f + i * 0.8f; k.Tube(brass, P(x, 1.95f, 43.88f), P(x, 2.0f, 43.74f), 0.012f, 6); if (i == 4 || i == 8) continue;
                k.Cyl(robe, P(x, 0.28f, 43.72f), 0.25f, 1.35f, 14, false, 0.5f, 0.16f); for (int j = 0; j < 7; j++) { float a = (j * 24 + 108) * Mathf.Deg2Rad; k.Tube(fold, P(x + Mathf.Cos(a) * -0.24f, 0.3f, 43.72f - Mathf.Sin(a) * 0.24f), P(x + Mathf.Cos(a) * -0.15f, 1.6f, 43.72f - Mathf.Sin(a) * 0.15f), 0.022f, 5, false, 0.012f); }
                k.Dome(robe, P(x, 1.62f, 43.72f), 0.18f, 0.2f, 14, 5); k.Dome(fold, P(x, 1.78f, 43.66f), 0.13f, 0.2f, 12, 5); foreach (var s in new[] { -1, 1 }) { k.Tube(robe, P(x + s * 0.17f, 1.62f, 43.72f), P(x + s * 0.27f, 0.85f, 43.7f), 0.075f, 10, true, 0.1f); } k.Ring(cord, P(x, 1.05f, 43.72f), 0.2f, 0.04f, 14); k.Tube(cord, P(x + 0.05f, 1.06f, 43.51f), P(x + 0.07f, 0.6f, 43.49f), 0.012f, 5);
            }
            var b = k.BuildSteps(root, "Robes", true, true); while (b.MoveNext()) yield return null;
            Station(BoxAt("Robes", V(23.5f, 1.3f, 43.6f), V(8, 2, 0.8f)), "robes", "Council robes", V(23.5f, 0, 42.6f), 0); Sign(P(23.5f, 2.62f, 43.96f), 180, "HOODS UP INSIDE", "#6B1F26", 1.9f, 0.28f);
            Put(new[] { "bench" }, V(23.5f, 0, 40.4f), 0, V(2.6f, 0.48f, 0.5f)); Put(new[] { "mirrorWall" }, V(19.04f, 0.25f, 41.4f), 90, V(1.4f, 2.0f, 0.04f), false); yield return null; Put(new[] { "shoeWall" }, V(22, 0, 37.3f), 0, V(2.2f, 1.7f, 0.4f)); Put(new[] { "bookcaseClosedDoors" }, V(25.6f, 0, 37.4f), 0, V(1.4f, 2.0f, 0.6f)); yield return null; Put(new[] { "homeRug" }, V(23.5f, 0.003f, 40.6f), 0, V(4, 0.02f, 2.6f), false);
            Put(new[] { "lampSquareCeiling" }, V(23.5f, 3.1f, 40.5f), 0, V(0.6f, 0.2f, 0.6f), false); UnderLamp(23.5f, 2.6f, 40.6f, "#FFDDAE", 8, 3.6f);
        }

        /// The foot of the flooded stairwell: the last steps come out of the wall with water running down them.
        IEnumerator Landing(Material stone, Material steel)
        {
            var k = new Kit(); var tread = Surf.Get("slabs", "#59645F", 1); var wet = Shapes.Mat(Shapes.Hex("#3E5A58"), 0.95f); var moss = Shapes.Mat(Shapes.Hex("#39443A"), 0.5f); var rust = Shapes.Mat(Shapes.Hex("#7A4A2C"), 0.3f); var lamp = Shapes.Glow(Shapes.Hex("#BFE8C8"));
            for (int i = 0; i < 12; i++) { float y = (i + 1) * 0.2f, z = 44.3f + i * 0.3f; k.Box(tread, P(43.5f, y / 2, z + 0.15f), V(1.8f, y, 0.3f), 0, 0.5f); k.Box(wet, P(43.5f + (i % 3 - 1) * 0.2f, y + 0.006f, z + 0.15f), V(1.1f, 0.01f, 0.31f), 0, 0.5f); k.Box(wet, P(43.5f + (i % 3 - 1) * 0.2f, y - 0.1f, z - 0.004f), V(1.0f, 0.2f, 0.01f), 0, 0.5f); }
            foreach (var x in new[] { 42.55f, 44.45f }) k.Box(stone, P(x, 2.4f, 46.0f), V(0.1f, 4.8f, 4.0f), 0, 0.5f); k.Box(stone, P(43.5f, 3.9f, 46), V(1.9f, 0.1f, 4.6f), Quaternion.Euler(-28, 0, 0), Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#050606"), 0.1f), P(43.5f, 3.4f, 47.95f), V(1.9f, 2.2f, 0.08f), 0, 0.5f);
            // Ankle deep in the low corner, with what floated down.
            k.Box(Shapes.Mat(Shapes.Hex("#20312F"), 0.97f), P(43.5f, 0.02f, 42.1f), V(6.9f, 0.012f, 3.7f), 0, 0.5f); foreach (var (x, z, yaw) in new[] { (41.2f, 42.4f, 20f), (45.4f, 41.4f, 70f), (42.2f, 40.9f, 110f) }) k.Box(Surf.Get("planks", "#6B5B47", 1), P(x, 0.035f, z), V(1.0f, 0.03f, 0.16f), yaw, 0.5f, true, true);
            Luggage.Lay(k, Luggage.Kind.Shell, 3, P(45.9f, 0.02f, 42.9f), 35); Luggage.Lay(k, Luggage.Kind.Box, 1, P(40.8f, 0.02f, 43.3f), 80);
            foreach (var (x, s) in new[] { (40.12f, 1), (46.88f, -1) }) { k.Tube(rust, P(x + s * 0.06f, 2.7f, 37), P(x + s * 0.06f, 2.7f, 44), 0.08f, 10, false); if (s > 0) k.Box(moss, P(x - s * 0.1f, 0.13f, 41.1f), V(0.012f, 0.26f, 5.6f), 0, 0.5f, true, true); else k.Box(moss, P(x - s * 0.1f, 0.13f, 42.45f), V(0.012f, 0.26f, 2.9f), 0, 0.5f, true, true); } k.Box(steel, P(43.5f, 3.2f, 40.5f), V(0.3f, 0.08f, 1.3f), 0, 0.5f, true, true); k.Box(lamp, P(43.5f, 3.14f, 40.5f), V(0.2f, 0.05f, 1.2f), 0, 0.5f, true, true);
            var b = k.BuildSteps(root, "Landing", true, true); while (b.MoveNext()) yield return null;
            Sign(P(41.4f, 1.8f, 43.95f), 180, "PUMPS OFF SINCE 1994", "#3E5A58", 1.5f, 0.26f); Station(BoxAt("Flooded stairs", V(43.5f, 1.2f, 44.8f), V(1.7f, 2.4f, 1.2f)), "flood", "Flooded stairs", V(43.5f, 0, 43.4f), 0);
            Put(new[] { "trashcan" }, V(46.4f, 0, 38), 270, V(0.45f, 0.7f, 0.45f)); UnderLamp(43.5f, 2.6f, 40.5f, "#BFE8C8", 8, 3.2f); UnderLamp(43.5f, 3.0f, 45.4f, "#9FC8B0", 4, 1.4f);
        }

        // ---------- Offices with names on ----------

        /// A safe as tall as you, standing against a wall. The door is its own piece, hinged on the left. yaw is the way it faces.
        void BigSafe(int n, Vector3 at, float yaw, Vector3 stand, Material steel, Material brass, Material black)
        {
            var r = Quaternion.Euler(0, yaw, 0); var body = Shapes.Mat(Shapes.Hex(n == 0 ? "#3A4A42" : "#3B2A26"), 0.55f); var k = new Kit(); Vector3 Q(float x, float y, float z) => r * V(x, y, z);
            foreach (var x in new[] { -0.5f, 0.5f }) k.Box(body, Q(x, 0.85f, 0), V(0.12f, 1.5f, 0.8f), yaw, 0.5f, true, true); foreach (var y in new[] { 0.14f, 1.58f }) k.Box(body, Q(0, y, 0), V(1.12f, 0.12f, 0.8f), yaw, 0.5f, true, true); k.Box(body, Q(0, 0.85f, -0.37f), V(1.0f, 1.5f, 0.06f), yaw, 0.5f, true, true);
            foreach (var x in new[] { -0.45f, 0.45f }) k.Cyl(black, Q(x, 0, 0.25f), 0.06f, 0.09f, 10); foreach (var y in new[] { 0.62f, 1.1f }) k.Box(steel, Q(0, y, -0.02f), V(0.9f, 0.02f, 0.66f), yaw, 0.5f, true, true);
            if (n == 0) for (int i = 0; i < 12; i++) k.Box(Shapes.Mat(Shapes.Hex("#E2B544"), 0.85f), Q(-0.3f + i % 4 * 0.2f, 0.25f + i / 4 * 0.09f, 0.05f), V(0.17f, 0.08f, 0.34f), yaw, 0.5f); else for (int i = 0; i < 3; i++) k.Box(Shapes.Mat(Shapes.Hex(i == 1 ? "#8E2B2B" : "#C9A66B"), 0.2f), Q(0.02f * i, 0.65f + i * 0.035f, 0), V(0.32f, 0.03f, 0.42f), yaw + i * 6, 0.5f);
            for (int i = 0; i < 9; i++) k.Box(Shapes.Mat(Shapes.Hex(i % 3 == 0 ? "#6E9C6B" : "#8FB08A"), 0.15f), Q(-0.24f + i % 3 * 0.24f, 1.15f + i / 3 * 0.05f, 0), V(0.18f, 0.045f, 0.3f), yaw + i * 5 % 9 - 4, 0.5f);
            var g = Group("Safe", at); k.Build(g.transform, "Safe body", true).transform.localPosition = Vector3.zero; Block(at, yaw, V(1.2f, 1.6f, 0.9f));
            var door = new GameObject("Safe door").transform; door.SetParent(g.transform, false); door.localRotation = r; door.localPosition = r * V(-0.45f, 0.86f, 0.41f); k = new Kit(); k.Box(body, V(0.45f, 0, 0), V(0.9f, 1.34f, 0.12f), 0, 0.5f, true, true); k.Box(brass, V(0.45f, 0, 0.062f), V(0.78f, 1.2f, 0.01f), 0, 0.5f, true, true); k.Box(body, V(0.45f, 0, 0.066f), V(0.75f, 1.17f, 0.01f), 0, 0.5f, true, true);
            k.Tube(steel, V(0.45f, 0.18f, 0.06f), V(0.45f, 0.18f, 0.12f), 0.13f, 28); k.Tube(black, V(0.45f, 0.18f, 0.11f), V(0.45f, 0.18f, 0.15f), 0.09f, 24); k.Box(Shapes.Mat(Color.white, 0.3f), V(0.45f, 0.245f, 0.152f), V(0.008f, 0.04f, 0.004f), 0, 0.5f, true, true); for (int i = 0; i < 20; i++) { var d = Quaternion.Euler(0, 0, i * 18) * V(0, 0.115f, 0); k.Box(black, V(0.45f, 0.18f, 0.122f) + d, V(0.006f, 0.02f, 0.003f), Quaternion.Euler(0, 0, i * 18), Vector2.one, true, true); }
            k.Tube(brass, V(0.45f, -0.18f, 0.06f), V(0.45f, -0.18f, 0.14f), 0.035f, 12); for (int i = 0; i < 3; i++) { var d = Quaternion.Euler(0, 0, i * 120) * V(0, 0.16f, 0); k.Tube(brass, V(0.45f, -0.18f, 0.13f), V(0.45f, -0.18f, 0.13f) + d, 0.016f, 8); k.Dome(brass, V(0.45f, -0.18f, 0.12f) + d, 0.026f, 0.03f, 8, 3); } foreach (var y in new[] { -0.45f, 0.45f }) { k.Cyl(steel, V(-0.02f, y - 0.09f, 0.03f), 0.035f, 0.18f, 10); }
            var dg = k.Build(door, "Door", true); dg.transform.localPosition = Vector3.zero; dg.transform.localRotation = Quaternion.identity; SafeDoors[n] = door; safeHome[n] = r;
            var c = g.AddComponent<BoxCollider>(); c.center = V(0, 0.85f, 0); c.size = V(1.3f, 1.7f, 1.3f); var s = Station(g, "safe" + n, n == 0 ? "The Treasurer's safe" : "The Chairman's safe", stand, yaw + 180); s.Touch = P(at.x, 1.04f, at.z) + r * V(0, 0, 0.55f);
        }
        readonly Quaternion[] safeHome = new Quaternion[2];
        public void SwingSafe(int n, float t) { if (SafeDoors[n] != null) SafeDoors[n].localRotation = safeHome[n] * Quaternion.Euler(0, -115 * Mathf.SmoothStep(0, 1, t), 0); }

        IEnumerator Treasurer(Material walnut, Material brass, Material steel, Material black)
        {
            Put(new[] { "desk" }, V(13, 0, 28.4f), 180, V(2.2f, 0.78f, 1.0f)); Put(new[] { "chairDesk" }, V(13, 0, 29.5f), 180, V(0.65f, 1.1f, 0.65f)); yield return null;
            for (int i = 0; i < 3; i++) { Put(new[] { "filing" }, V(9 + i * 0.75f, 0, 32.6f), 180, V(0.7f, 1.35f, 0.7f)); yield return null; } Put(new[] { "bookcaseOpen" }, V(12.8f, 0, 32.7f), 180, V(1.8f, 2.2f, 0.45f)); yield return null; Put(new[] { "homeRug" }, V(13, 0.003f, 28), 0, V(4.4f, 0.02f, 3), false); Put(new[] { "pottedPlant" }, V(18.3f, 0, 32.3f), 180, V(0.6f, 1.6f, 0.6f)); yield return null;
            BigSafe(0, V(8.6f, 0, 28.5f), 90, V(10.1f, 0, 28.5f), steel, brass, black); yield return null;
            var k = new Kit(); Phone(k, P(12.2f, 0.78f, 28.5f), 0, "#17181B"); k.Box(Surf.Get("leather", "#23402F", 1), P(13, 0.79f, 28.3f), V(0.7f, 0.012f, 0.5f), 0, 0.5f); foreach (var (x, m) in new[] { (13.55f, "#C9A66B"), (13.75f, "#8E2B2B") }) k.Box(Shapes.Mat(Shapes.Hex(m), 0.2f), P(x, 0.8f, 28.4f), V(0.24f, 0.03f, 0.34f), x * 40, 0.5f);
            // A tally on the wall: what the airport cost, and what they said it cost.
            k.Box(walnut, P(15.8f, 1.9f, 32.93f), V(2.6f, 1.5f, 0.06f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#20302A"), 0.1f), P(15.8f, 1.9f, 32.89f), V(2.44f, 1.34f, 0.02f), 0, 0.5f, true, true); var chalk = Shapes.Mat(Shapes.Hex("#E5E8E0"), 0.05f); for (int i = 0; i < 9; i++) { float h = 0.12f + i * i * 0.0125f; k.Box(chalk, P(16.8f - i * 0.24f, 1.32f + h / 2, 32.875f), V(0.14f, h, 0.01f), 0, 0.5f, true, true); }
            foreach (var x in new[] { 10.4f, 17.6f }) Sconce(k, P(x, 2, 25.06f), 0, brass, Shapes.Glow(Shapes.Hex("#FFD79A"))); Portrait(k, V(13.6f, 2.05f, 25.05f), 0, 0.9f, 1.2f, 7, false); for (int i = 0; i < 4; i++) { k.Block(Surf.Get("planks", "#7A5C3A", 1), P(16.6f + i % 2 * 0.62f, i / 2 * 0.46f, 25.7f), V(0.56f, 0.44f, 0.5f), i * 3, 0.5f); k.Box(black, P(16.6f + i % 2 * 0.62f, 0.23f + i / 2 * 0.46f, 25.96f), V(0.2f, 0.06f, 0.01f), i * 3, 0.5f, true, true); } Block(V(16.9f, 0, 25.7f), 0, V(1.3f, 1, 0.6f));
            var b = k.BuildSteps(root, "Treasurer", true, true); while (b.MoveNext()) yield return null; Sign(P(15.8f, 2.42f, 32.86f), 180, "COST, IN BILLIONS (SAID / SPENT)", "#20302A", 2.3f, 0.2f);
            Station(BoxAt("Ledger", V(13.6f, 0.9f, 28.4f), V(0.8f, 0.4f, 0.8f)), "file0", "The Treasurer's papers", V(13.4f, 0, 27.2f), 0); Put(new[] { "lampSquareCeiling" }, V(13.5f, 3.1f, 28.8f), 0, V(0.6f, 0.2f, 0.6f), false); UnderLamp(13.5f, 2.6f, 28.8f, "#FFDDAE", 9, 4);
        }

        IEnumerator Exchange(Material brass, Material black, Material steel)
        {
            var k = new Kit(); var wood = Look.Wood("#5A3E2B", 1); var red = Shapes.Glow(Shapes.Hex("#E5482E")); var lit = Shapes.Glow(Shapes.Hex("#FFC36B")); string[] cords = { "#8E2B2B", "#2F5D50", "#C9A227", "#2D4F7C" };
            // The old switchboard: three positions, holes by the hundred, and cords going everywhere.
            for (int p = 0; p < 3; p++)
            {
                float x = 10.6f + p * 2.3f; k.Block(wood, P(x, 0, 23.55f), V(2.2f, 2.1f, 0.7f), 0, 0.5f); k.Box(wood, P(x, 0.76f, 22.95f), V(2.2f, 0.06f, 0.7f), 0, 0.5f, true, true); foreach (var s in new[] { -1.02f, 1.02f }) k.Box(wood, P(x + s, 0.38f, 22.9f), V(0.08f, 0.76f, 0.5f), 0, 0.5f); k.Box(black, P(x, 1.45f, 23.19f), V(2.0f, 1.1f, 0.02f), 0, 0.5f, true, true);
                for (int i = 0; i < 16; i++) for (int j = 0; j < 7; j++) k.Tube((i * 7 + j * 3 + p) % 19 == 0 ? lit : brass, P(x - 0.9f + i * 0.12f, 1.02f + j * 0.14f, 23.17f), P(x - 0.9f + i * 0.12f, 1.02f + j * 0.14f, 23.185f), 0.018f, 8);
                var rng = new System.Random(p + 5); for (int c = 0; c < 7; c++) { var m = Shapes.Mat(Shapes.Hex(cords[(c + p) % 4]), 0.3f); Vector3 a = P(x - 0.8f + c * 0.26f, 0.8f, 22.98f), e = P(x - 0.9f + rng.Next(16) * 0.12f, 1.02f + rng.Next(7) * 0.14f, 23.16f), last = a; for (int i = 1; i <= 8; i++) { float t = i / 8f; var q = Vector3.Lerp(a, e, t) + new Vector3(0, Mathf.Sin(t * Mathf.PI) * -0.05f, -Mathf.Sin(t * Mathf.PI) * 0.2f); k.Tube(m, last, q, 0.01f, 5, false); last = q; } k.Tube(brass, e, e + Vector3.back * 0.05f, 0.012f, 6); k.Cyl(black, P(x - 0.8f + c * 0.26f, 0.79f, 22.8f), 0.02f, 0.05f, 8); }
                yield return null;
            }
            Block(V(12.9f, 0, 23.4f), 0, V(5.8f, 2, 1)); Block(V(10.6f, 0, 23.4f), 0, V(2.2f, 2, 1.2f)); Block(V(15.2f, 0, 23.4f), 0, V(2.2f, 2, 1.2f));
            // A wall of clocks: every city they listen to.
            for (int i = 0; i < 5; i++) { float x = 9.6f + i * 1.75f; k.Tube(black, P(x, 2.35f, 16.02f), P(x, 2.35f, 16.08f), 0.27f, 24); k.Tube(Shapes.Mat(Shapes.Hex("#F2EEDF"), 0.3f), P(x, 2.35f, 16.06f), P(x, 2.35f, 16.09f), 0.24f, 24); foreach (var (a, l, w) in new[] { (i * 63f + 20, 0.13f, 0.02f), (i * 97f, 0.19f, 0.012f) }) { var q = Quaternion.Euler(0, 0, a); k.Box(black, P(x, 2.35f, 16.1f) + q * V(0, l / 2, 0), V(w, l, 0.006f), q, Vector2.one, true, true); } }
            Phone(k, P(9.1f, 0.78f, 18.6f), 90, "#8E2B2B"); Phone(k, P(9.1f, 0.78f, 19.4f), 90, "#17181B"); k.Box(red, P(9.1f, 0.87f, 18.98f), V(0.06f, 0.05f, 0.06f), 0, 0.5f, true, true);
            var b = k.BuildSteps(root, "Exchange", true, true); while (b.MoveNext()) yield return null; int n = 0; foreach (var s in new[] { "HERE", "ROME", "TOKYO", "THE MOON", "BELOW" }) Sign(P(9.6f + n++ * 1.75f, 1.93f, 16.04f), 0, s, "#3E4A42", 0.7f, 0.16f);
            for (int p = 0; p < 3; p++) { Put(new[] { "stoolBar", "chair" }, V(10.6f + p * 2.3f, 0, 22.1f), 0, V(0.45f, 0.62f, 0.45f)); } yield return null; Put(new[] { "desk" }, V(8.9f, 0, 19), 90, V(1.8f, 0.78f, 0.8f)); Put(new[] { "chairDesk" }, V(9.9f, 0, 19), 270, V(0.6f, 1, 0.6f)); yield return null; Put(new[] { "filing" }, V(18.4f, 0, 16.6f), 0, V(0.7f, 1.35f, 0.7f)); Put(new[] { "waterCooler" }, V(17.5f, 0, 16.5f), 0, V(0.4f, 1.2f, 0.4f));
            Station(BoxAt("Switchboard", V(12.9f, 1.2f, 23.2f), V(6.8f, 2, 1)), "calls", "The switchboard", V(12.9f, 0, 21.3f), 0).Touch = P(12.9f, 1.2f, 23.1f); Station(BoxAt("Red phone", V(9.1f, 0.95f, 18.7f), V(0.8f, 0.6f, 0.7f)), "redphone", "The red phone", V(10.4f, 0, 18.2f), 270);
            foreach (var x in new[] { 11f, 16f }) Put(new[] { "lampSquareCeiling" }, V(x, 3.1f, 20), 0, V(0.6f, 0.2f, 0.6f), false); UnderLamp(11, 2.6f, 20, "#F3F0DC", 8, 3); UnderLamp(16, 2.6f, 20, "#F3F0DC", 8, 3);
        }

        IEnumerator MopCloset(Material steel, Material black)
        {
            var k = new Kit(); var wood = Surf.Get("planks", "#8A6A48", 1); var yellow = Shapes.Mat(Shapes.Hex("#E3B93C"), 0.4f); string[] cans = { "#C8641F", "#2D6CA8", "#E8E6DF", "#4E7B4A" };
            // The shelf of bleach is the door. It rolls into the wall when you lean on the wrong mop.
            var shelf = new Kit(); foreach (var z in new[] { -0.52f, 0.52f }) shelf.Box(steel, V(0, 1.1f, z), V(0.42f, 2.2f, 0.05f), 0, 0.5f, true, true); shelf.Box(steel, V(-0.2f, 1.1f, 0), V(0.03f, 2.2f, 1.08f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) { shelf.Box(steel, V(0, 0.1f + i * 0.5f, 0), V(0.42f, 0.03f, 1.06f), 0, 0.5f, true, true); if (i < 4) for (int j = 0; j < 5; j++) { var m = Shapes.Mat(Shapes.Hex(cans[(i * 3 + j) % 4]), 0.45f); if ((i + j) % 3 == 0) shelf.Box(m, V(0.02f, 0.26f + i * 0.5f, -0.4f + j * 0.2f), V(0.2f, 0.28f, 0.14f), 0, 0.5f); else { shelf.Cyl(m, V(0.02f, 0.115f + i * 0.5f, -0.4f + j * 0.2f), 0.075f, 0.24f, 12); shelf.Cyl(black, V(0.02f, 0.355f + i * 0.5f, -0.4f + j * 0.2f), 0.03f, 0.05f, 8); } } }
            var cover = new GameObject("Bleach shelf").transform; cover.SetParent(root, false); cover.position = P(15.24f, 0, 13.5f); var sg = shelf.Build(cover, "Shelf", true); sg.transform.localPosition = Vector3.zero; Hide("listening", "The Listening Room", cover, V(0, 0, -1.2f), 14, 13, 15); yield return null;
            foreach (var (x, m) in new[] { (16.7f, "#D9D3C3"), (17.1f, "#7E99B5"), (17.5f, "#C9B08A") }) { k.Tube(wood, P(x, 0.1f, 14.7f), P(x, 1.6f, 14.93f), 0.016f, 7); k.Dome(Shapes.Mat(Shapes.Hex(m), 0.05f), P(x, 0, 14.68f), 0.14f, 0.2f, 12, 4); } k.Box(wood, P(17.1f, 1.62f, 14.96f), V(1.4f, 0.1f, 0.05f), 0, 0.5f, true, true);
            k.Block(yellow, P(18.3f, 0.08f, 14.3f), V(0.4f, 0.36f, 0.56f), 12, 0.5f); k.Box(black, P(18.3f, 0.445f, 14.3f), V(0.34f, 0.01f, 0.5f), 12, 0.5f); k.Tube(steel, P(18.3f, 0.4f, 14.5f), P(18.3f, 0.95f, 14.6f), 0.02f, 6); Grid.Block(HouseGrid.ToCell(P(18.3f, 0, 14.3f)));
            k.Tube(steel, P(16.5f, 2.6f, 11.3f), P(16.5f, 0.9f, 11.3f), 0.03f, 8); k.Tube(black, P(17, 2.7f, 13), P(17, 2.45f, 13), 0.01f, 5); k.Dome(Shapes.Glow(Shapes.Hex("#FFE7B0")), P(17, 2.38f, 13), 0.05f, 0.09f, 12, 5); foreach (var z in new[] { 11.3f }) for (int i = 0; i < 3; i++) k.Cyl(Shapes.Mat(Shapes.Hex("#EDEDEA"), 0.1f), P(17.6f + i * 0.3f, 0, z), 0.13f, 0.24f, 14);
            var b = k.BuildSteps(root, "Mops", true, true); while (b.MoveNext()) yield return null; Put(new[] { "bathroomSink", "kitchenSink" }, V(16.5f, 0, 11.4f), 0, V(0.6f, 0.85f, 0.5f)); Station(BoxAt("Mops", V(17.1f, 0.9f, 14.8f), V(1.4f, 1.8f, 0.5f)), "hide-listening", "Mops", V(17.1f, 0, 13.8f), 0); UnderLamp(17, 2.2f, 13, "#FFE7B0", 5, 1.6f);
        }

        IEnumerator BreakAndLockers(Material steel, Material black, Material brass)
        {
            // The break room. One of the vending machines has never sold anything.
            for (int i = 0; i < 4; i++) Put(new[] { i == 1 ? "kitchenSink" : "kitchenCabinet" }, V(50 + i, 0, 32.6f), 180, V(1, 0.9f, 0.7f)); Put(new[] { "kitchenFridge" }, V(54.2f, 0, 32.55f), 180, V(0.9f, 1.8f, 0.8f)); yield return null; Put(new[] { "kitchenCoffeeMachine" }, V(50, 0.9f, 32.65f), 180, V(0.35f, 0.42f, 0.35f), false); Put(new[] { "kitchenMicrowave" }, V(53, 0.9f, 32.65f), 180, V(0.55f, 0.32f, 0.4f), false); yield return null;
            foreach (var x in new[] { 51.6f, 54.6f }) { Put(new[] { "tableRound" }, V(x, 0, 27.4f), 0, V(1.1f, 0.76f, 1.1f)); foreach (var a in new[] { 0f, 120, 240 }) { var d = Quaternion.Euler(0, a, 0) * Vector3.forward; Put(new[] { "chair" }, V(x, 0, 27.4f) + d * 0.85f, a + 180, V(0.45f, 0.9f, 0.45f), false); } yield return null; }
            Put(new[] { "vending" }, V(57.5f, 0, 27.4f), 270, V(1.05f, 1.95f, 0.85f)); Put(new[] { "vending" }, V(57.5f, 0, 31.6f), 270, V(1.05f, 1.95f, 0.85f)); var v = Put(new[] { "vending" }, V(57.5f, 0, 29.5f), 270, V(1.12f, 2.12f, 0.85f), false); yield return null;
            Hide("weather", "The Weather Room", v.transform, V(0, 0, -1.06f), 58, 29, 57); Station(BoxAt("Vending machine", V(57.4f, 1.0f, 29.5f), V(1.0f, 2, 1.0f)), "hide-weather", "Vending machine", V(56.2f, 0, 29.5f), 90);
            Put(new[] { "caseBoard" }, V(52, 1.1f, 25.05f), 0, V(1.8f, 1.1f, 0.06f), false); foreach (var x in new[] { 51.5f, 55.5f }) Put(new[] { "lampSquareCeiling" }, V(x, 3.1f, 29), 0, V(0.7f, 0.2f, 0.7f), false); Sign(P(55, 1.9f, 25.04f), 0, "WHAT YOU HEAR AT LUNCH STAYS AT LUNCH", "#5F7466", 2.6f, 0.34f); UnderLamp(51.5f, 2.6f, 29, "#F3F0DC", 8, 3); UnderLamp(55.5f, 2.6f, 29, "#F3F0DC", 8, 3); yield return null;
            // The locker room. Number 13 goes a long way back.
            for (int i = 0; i < 6; i++) { Put(new[] { "locker" }, V(50 + i * 1.4f, 0, 23.65f), 180, V(1.36f, 2, 0.6f)); Put(new[] { "locker" }, V(50 + i * 1.4f, 0, 15.35f), 0, V(1.36f, 2, 0.6f)); if (i % 2 == 1) yield return null; }
            foreach (var z in new[] { 16.6f, 18.0f, 21.0f, 22.4f }) { Put(new[] { "locker" }, V(57.65f, 0, z), 270, V(1.36f, 2.12f, 0.6f)); yield return null; } var l = Put(new[] { "locker" }, V(57.65f, 0, 19.5f), 270, V(1.42f, 2.12f, 0.6f), false); Hide("lost", "Lost and Found", l.transform, V(-0.02f, -2.16f, 0), 58, 19, 57);
            Station(BoxAt("Locker 13", V(57.5f, 1.0f, 19.5f), V(0.8f, 2, 1.2f)), "hide-lost", "Locker 13", V(56.4f, 0, 19.5f), 90); Sign(P(57.33f, 1.62f, 19.5f), 270, "13", "#C9452F", 0.2f, 0.14f); lockerSign = root.GetChild(root.childCount - 1); foreach (var x in new[] { 51.8f, 54.6f }) Put(new[] { "bench" }, V(x, 0, 19.5f), 90, V(2.2f, 0.48f, 0.5f)); yield return null;
            var k = new Kit(); Luggage.Lay(k, Luggage.Kind.Duffel, 3, P(51.8f, 0.49f, 19.8f), 10); Luggage.Lay(k, Luggage.Kind.Backpack, 1, P(54.6f, 0.49f, 19), 80); foreach (var (x, z) in new[] { (51.5f, 19.5f), (55.5f, 19.5f) }) k.Box(Shapes.Glow(Shapes.Hex("#EEF6FF")), P(x, 3.25f, z), V(1.6f, 0.05f, 0.3f), 0, 0.5f, true, true); k.Build(root, "Bags on benches", true, true);
            UnderLamp(51.5f, 2.6f, 19.5f, "#EAF2F6", 8, 3); UnderLamp(55.5f, 2.6f, 19.5f, "#EAF2F6", 8, 3);
        }
        Transform lockerSign;

        IEnumerator GuardRoom(Material black, Material steel, Material brass)
        {
            Put(new[] { "cctvWall" }, V(53.5f, 1.1f, 13.93f), 180, V(3.6f, 1.6f, 0.14f), false); yield return null; Put(new[] { "desk" }, V(53.5f, 0, 13.2f), 0, V(3.2f, 0.78f, 0.8f)); Put(new[] { "computerKeyboard" }, V(53.2f, 0.78f, 13.0f), 0, V(0.45f, 0.03f, 0.16f), false); yield return null; Put(new[] { "chairDesk" }, V(52.8f, 0, 12.2f), 0, V(0.65f, 1.1f, 0.65f)); Put(new[] { "chairDesk" }, V(54.5f, 0, 12.2f), 20, V(0.65f, 1.1f, 0.65f)); yield return null;
            Put(new[] { "armorStand" }, V(57.4f, 0, 9), 270, V(0.6f, 1.8f, 0.4f)); Put(new[] { "ammoCans" }, V(57.3f, 0, 10.4f), 270, V(1.1f, 0.44f, 0.3f)); for (int i = 0; i < 3; i++) Put(new[] { "locker" }, V(50.2f + i * 1.4f, 0, 8.35f), 0, V(1.36f, 2, 0.6f)); yield return null;
            var k = new Kit(); for (int i = 0; i < 5; i++) { float x = 54.9f + i * 0.42f; k.Box(black, P(x, 1.3f, 8.12f), V(0.2f, 0.1f, 0.12f), 0, 0.5f, true, true); Radio(k, P(x, 1.36f, 8.12f), 0, black); } k.Box(steel, P(55.75f, 1.23f, 8.1f), V(2.3f, 0.04f, 0.2f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#DCE8F0")), P(53.5f, 3.25f, 11), V(1.8f, 0.05f, 0.3f), 0, 0.5f, true, true); k.Build(root, "Radios", true, true); Sign(P(55.75f, 1.85f, 8.03f), 0, "RADIO ON. HOOD CHECK.", "#24282E", 1.8f, 0.26f);
            Station(BoxAt("Screens", V(53.5f, 1.4f, 13.5f), V(3.4f, 1.8f, 1)), "screens", "Security screens", V(53.7f, 0, 11.5f), 0); UnderLamp(53.5f, 2.6f, 11, "#CFE2F2", 9, 3);
        }

        /// A walkie-talkie standing up.
        public static void Radio(Kit k, Vector3 foot, float yaw, Material black)
        {
            var r = Quaternion.Euler(0, yaw, 0); k.Box(black, foot + V(0, 0.07f, 0), V(0.065f, 0.14f, 0.035f), yaw, 0.5f, true, true); k.Tube(black, foot + r * V(0.022f, 0.14f, 0), foot + r * V(0.022f, 0.26f, 0), 0.007f, 6); k.Box(Shapes.Glow(Shapes.Hex("#6FE3A1")), foot + r * V(-0.015f, 0.115f, 0.018f), V(0.02f, 0.015f, 0.003f), yaw, 1, true, true);
        }

        // ---------- The five that aren't on the plan ----------

        IEnumerator ChairmansOffice(Material walnut, Material dark, Material brass, Material black)
        {
            // The library first: green carpet, books to the ceiling, and one case that's on a rail.
            foreach (var x in new[] { 13f, 15f, 17.4f }) { Put(new[] { "bookcaseOpen" }, V(x, 0, 7.7f), 180, V(1.9f, 2.6f, 0.45f)); yield return null; Put(new[] { "bookcaseOpen" }, V(x, 0, 1.3f), 0, V(1.9f, 2.6f, 0.45f)); yield return null; }
            foreach (var z in new[] { 2.45f, 6.55f }) { Put(new[] { "bookcaseOpen" }, V(12.28f, 0, z), 90, V(1.9f, 2.6f, 0.45f)); yield return null; } var c = Put(new[] { "bookcaseOpen" }, V(12.28f, 0, 4.5f), 90, V(1.98f, 2.6f, 0.45f), false); Grid.Block(HouseGrid.ToCell(P(12.3f, 0, 3.6f))); Grid.Block(HouseGrid.ToCell(P(12.3f, 0, 5.4f)));
            Hide("chairman", "The Chairman's office", c.transform, V(0.03f, 0, 0) + Vector3.up * -2.62f, 11, 4, 12); Station(BoxAt("Bookcase", V(12.4f, 1.2f, 4.5f), V(0.7f, 2.4f, 1.9f)), "hide-chairman", "Bookcase", V(13.6f, 0, 4.5f), 270).Touch = P(12.6f, 1.5f, 4.5f);
            Put(new[] { "loungeChair" }, V(16, 0, 5.4f), 200, V(0.9f, 0.95f, 0.85f)); Put(new[] { "loungeChair" }, V(16, 0, 3.4f), 340, V(0.9f, 0.95f, 0.85f)); Put(new[] { "sideTable" }, V(17.2f, 0, 4.4f), 0, V(0.5f, 0.55f, 0.5f)); Put(new[] { "lampRoundTable" }, V(17.2f, 0.55f, 4.4f), 0, V(0.35f, 0.5f, 0.35f), false); yield return null; Put(new[] { "homeRug" }, V(15.6f, 0.003f, 4.5f), 90, V(3.6f, 0.02f, 3), false); UnderLamp(15.6f, 2.6f, 4.5f, "#FFD9A0", 8, 3.4f); yield return null;
            // The office itself.
            Put(new[] { "homeRug" }, V(5.6f, 0.003f, 4.4f), 0, V(5.4f, 0.02f, 3.8f), false); Put(new[] { "fireplace" }, V(6, 0, 7.6f), 180, V(2.2f, 1.6f, 0.6f)); yield return null; Put(new[] { "bookcaseClosedDoors" }, V(1.4f, 0, 6.9f), 90, V(1.4f, 2.2f, 0.55f)); Put(new[] { "loungeSofa" }, V(8.8f, 0, 1.7f), 0, V(2.0f, 0.9f, 0.9f)); yield return null; BigSafe(1, V(1.6f, 0, 1.7f), 90, V(3.0f, 0, 1.7f), Shapes.Mat(Shapes.Hex("#8C9299"), 0.7f), brass, black); yield return null;
            var k = new Kit(); k.Block(dark, P(3.8f, 0, 4.4f), V(1.1f, 0.74f, 2.6f), 0, 0.5f); k.Box(walnut, P(3.8f, 0.77f, 4.4f), V(1.26f, 0.06f, 2.76f), 0, 0.5f, true, true); k.Box(Surf.Get("leather", "#5A1720", 1), P(3.75f, 0.802f, 4.4f), V(0.8f, 0.006f, 1.5f), 0, 0.5f); foreach (var z in new[] { 3.4f, 4.4f, 5.4f }) { k.Box(walnut, P(4.36f, 0.38f, z), V(0.03f, 0.56f, 0.8f), 0, 0.5f, true, true); k.Box(brass, P(4.38f, 0.38f, z), V(0.01f, 0.3f, 0.5f), 0, 0.5f, true, true); k.Box(walnut, P(4.385f, 0.38f, z), V(0.01f, 0.28f, 0.48f), 0, 0.5f, true, true); } Block(V(3.8f, 0, 4.4f), 0, V(1.2f, 1, 2.7f));
            Throne(k, P(2.6f, 0, 4.4f), 90, dark, Surf.Get("weave", "#5A1720", 1.5f), brass, true); Grid.Block(HouseGrid.ToCell(P(2.6f, 0, 4.4f))); foreach (var (z, h) in new[] { (3.5f, "#8E2B2B"), (3.75f, "#17181B"), (4.0f, "#2F5D50") }) Phone(k, P(3.6f, 0.8f, z), 270, h);
            // A globe with the wrong things marked on it.
            k.Cyl(dark, P(9.8f, 0, 6.6f), 0.3f, 0.06f, 20); k.Tube(dark, P(9.8f, 0.06f, 6.6f), P(9.8f, 0.62f, 6.6f), 0.05f, 10); k.Dome(Surf.Get("leather", "#2B4A5A", 1), P(9.8f, 1.0f, 6.6f), 0.36f, 0.36f, 24, 8); k.Cyl(Surf.Get("leather", "#2B4A5A", 1), P(9.8f, 0.66f, 6.6f), 0.12f, 0.34f, 24, false, 0.5f, 0.36f); k.Ring(brass, P(9.8f, 0.98f, 6.6f), 0.42f, 0.04f, 28); k.Ring(brass, P(9.8f, 0.98f, 6.6f), 0.42f, 0.04f, 28, 0, 360, true); for (int i = 0; i < 7; i++) { var d = Quaternion.Euler(-20 - i * 6, i * 51, 0) * Vector3.forward * 0.365f; k.Dome(Shapes.Glow(Shapes.Hex("#E2452F")), P(9.8f, 1.0f, 6.6f) + d, 0.02f, 0.02f, 8, 3); } Grid.Block(HouseGrid.ToCell(P(9.8f, 0, 6.6f)));
            var warm = Shapes.Glow(Shapes.Hex("#FFD79A")); foreach (var z in new[] { 2.4f, 6.2f }) Sconce(k, P(1.06f, 2.2f, z), 90, brass, warm); foreach (var x in new[] { 4.2f, 7.8f }) Sconce(k, P(x, 2.2f, 7.94f), 180, brass, warm);
            Portrait(k, V(1.05f, 2.35f, 4.4f), 90, 1.3f, 1.8f, 4, true); Portrait(k, V(6, 2.55f, 7.94f), 180, 1.2f, 1.5f, 0, true); Portrait(k, V(4.4f, 2.1f, 1.05f), 0, 0.95f, 1.3f, 1, true); Portrait(k, V(6.0f, 2.1f, 1.05f), 0, 0.95f, 1.3f, 2, true); Portrait(k, V(8.8f, 2.2f, 1.05f), 0, 1.1f, 1.4f, 3, true); Portrait(k, V(10.95f, 2.1f, 2.4f), 270, 0.95f, 1.3f, 5, true);
            var b = k.BuildSteps(root, "Chairman", true, true); while (b.MoveNext()) yield return null; Station(BoxAt("Chairman's desk", V(3.8f, 0.95f, 4.6f), V(1.1f, 0.5f, 1.6f)), "story-chairman", "The Chairman's desk", V(5.2f, 0, 4.4f), 270); Put(new[] { "chandelier" }, V(6, 2.6f, 4.4f), 0, V(1.1f, 0.9f, 1.1f), false); UnderLamp(6, 2.7f, 4.4f, "#FFC98A", 8, 4.2f); UnderLamp(6, 0.7f, 6.7f, "#FF9A4A", 4, 1.6f);
        }

        IEnumerator ListeningRoom(Material black, Material steel, Material brass)
        {
            var k = new Kit(); var red = Shapes.Glow(Shapes.Hex("#E5482E")); var green = Shapes.Glow(Shapes.Hex("#6FE3A1")); var tape = Shapes.Mat(Shapes.Hex("#4A3226"), 0.5f); var pale = Shapes.Mat(Shapes.Hex("#C9C6BA"), 0.4f);
            // Tape machines down both long walls, reels turning.
            for (int i = 0; i < 6; i++) foreach (var north in new[] { true, false })
            {
                float x = 4.2f + i * 1.5f; if (!north && i == 5) continue; float z = north ? 14.6f : 9.4f, face = north ? -1 : 1; float yaw = north ? 180 : 0; k.Block(pale, P(x, 0, z), V(1.3f, 2.1f, 0.7f), 0, 0.5f); k.Box(black, P(x, 1.35f, z + face * 0.355f), V(1.16f, 1.3f, 0.02f), 0, 0.5f, true, true); Block(V(x, 0, z), 0, V(1.4f, 2, 0.7f));
                foreach (var s in new[] { -0.29f, 0.29f })
                {
                    var t = new GameObject("Reel").transform; t.SetParent(root, false); t.SetPositionAndRotation(P(x + s, 1.62f, z + face * 0.39f), Quaternion.Euler(0, yaw, 0)); var q = new Kit(); q.Tube(tape, V(0, 0, -0.012f), V(0, 0, 0.01f), s < 0 ? 0.15f : 0.2f, 22); q.Tube(steel, V(0, 0, 0), V(0, 0, 0.02f), 0.07f, 16); for (int j = 0; j < 3; j++) { var d = Quaternion.Euler(0, 0, j * 120); q.Box(steel, d * V(0, 0.12f, 0.014f), V(0.05f, 0.19f, 0.008f), d, Vector2.one, true, true); }
                    var g = q.Build(t, "Reel", false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; Reels.Add(t); Works.Turn(t, Vector3.forward, 70 + i * 9 + (s < 0 ? 25 : 0));
                }
                for (int j = 0; j < 8; j++) k.Box((i + j) % 4 == 0 ? red : (j + i) % 3 == 0 ? green : brass, P(x - 0.42f + j * 0.12f, 1.05f, z + face * 0.37f), V(0.05f, 0.05f, 0.03f), 0, 0.5f, true, true); foreach (var s in new[] { -0.3f, 0.3f }) { k.Box(pale, P(x + s, 0.88f, z + face * 0.37f), V(0.4f, 0.16f, 0.02f), 0, 0.5f, true, true); k.Box(red, P(x + s + 0.06f, 0.88f, z + face * 0.384f), V(0.01f, 0.12f, 0.004f), Quaternion.Euler(0, 0, 18 + i * 7), Vector2.one, true, true); }
                if (i % 2 == 1 && !north) yield return null;
            }
            // Shelves of tape boxes, one per family, floor to ceiling; the desk in the middle where you put the headphones on.
            string[] spines = { "#8E2B2B", "#C9B98E", "#2F5D50", "#3A4A6B", "#B5762B" }; for (int s = 0; s < 6; s++) { k.Box(steel, P(3.25f, 0.1f + s * 0.52f, 12), V(0.42f, 0.03f, 4.2f), 0, 0.5f, true, true); if (s < 5) for (int i = 0; i < 52; i++) k.Box(Shapes.Mat(Shapes.Hex(spines[(i * 7 + s * 3) % 5]), 0.2f), P(3.24f, 0.29f + s * 0.52f, 9.98f + i * 0.079f), V(0.3f, 0.34f - (i * 5 + s) % 4 * 0.02f, 0.066f), 0, 0.5f); } Block(V(3.3f, 0, 12), 0, V(0.5f, 2, 4.3f));
            k.Block(steel, P(8, 0.72f, 12), V(2.4f, 0.05f, 0.9f), 0, 0.5f); foreach (var x in new[] { -1.1f, 1.1f }) k.Box(black, P(8 + x, 0.36f, 12), V(0.08f, 0.72f, 0.8f), 0, 0.5f); foreach (var x in new[] { -0.7f, 0.7f }) { k.Block(pale, P(8 + x, 0.77f, 12.1f), V(0.7f, 0.22f, 0.5f), 0, 0.5f); foreach (var s in new[] { -0.17f, 0.17f }) { k.Cyl(tape, P(8 + x + s, 0.99f, 12.1f), 0.13f, 0.02f, 18); k.Cyl(steel, P(8 + x + s, 1.01f, 12.1f), 0.04f, 0.01f, 10); } }
            for (int i = 0; i < 9; i++) { float a = i * 22.5f * Mathf.Deg2Rad, b2 = (i + 1) * 22.5f * Mathf.Deg2Rad; if (i < 8) k.Tube(black, P(8 + Mathf.Cos(a) * 0.09f, 0.79f + Mathf.Sin(a) * 0.09f, 11.7f), P(8 + Mathf.Cos(b2) * 0.09f, 0.79f + Mathf.Sin(b2) * 0.09f, 11.7f), 0.01f, 6, false); } foreach (var s in new[] { -0.09f, 0.09f }) k.Tube(black, P(8 + s - 0.02f, 0.81f, 11.7f), P(8 + s + 0.02f, 0.81f, 11.7f), 0.04f, 14); Block(V(8, 0, 12), 0, V(2.4f, 1, 0.9f));
            foreach (var x in new[] { 6f, 10.5f }) k.Box(Shapes.Glow(Shapes.Hex("#FFB070")), P(x, 3.22f, 12), V(1.2f, 0.04f, 0.2f), 0, 0.5f, true, true);
            var b = k.BuildSteps(root, "Tapes", true, true); while (b.MoveNext()) yield return null; Put(new[] { "chairDesk" }, V(8, 0, 11.0f), 0, V(0.65f, 1.1f, 0.65f)); Station(BoxAt("Headphones", V(8, 0.95f, 12), V(2.4f, 0.6f, 1)), "tapes", "The tapes", V(9.6f, 0, 11.1f), 330).Touch = P(8, 0.85f, 11.8f); Station(BoxAt("Tape shelf", V(3.4f, 1.3f, 12), V(0.6f, 2.4f, 4.2f)), "story-listening", "Shelf of tapes", V(4.9f, 0, 12), 270);
            Sign(P(12.9f, 2.5f, 9.03f), 0, "EVERY PHONE. EVERY CALL.", "#24282E", 1.7f, 0.26f); UnderLamp(6, 2.7f, 12, "#FFC08A", 7, 2.6f); UnderLamp(10.5f, 2.7f, 12, "#FFC08A", 7, 2.6f);
        }

        IEnumerator WeatherRoom(Material black, Material steel, Material brass)
        {
            var k = new Kit(); var blue = Shapes.Glow(Shapes.Hex("#5FB8FF")); var red = Shapes.Glow(Shapes.Hex("#E5482E")); var pale = Shapes.Mat(Shapes.Hex("#C9C6BA"), 0.4f); var white = Shapes.Mat(Shapes.Hex("#EDF1F5"), 0.2f); var grass = Surf.Get("grass", "#7E8C52", 1);
            // A model of the airport on a table you can walk round, with real weather over it.
            k.Block(black, P(63, 0, 28.5f), V(3.6f, 0.86f, 2.6f), 0, 0.5f); k.Box(brass, P(63, 0.87f, 28.5f), V(3.7f, 0.05f, 2.7f), 0, 0.5f, true, true); k.Box(grass, P(63, 0.9f, 28.5f), V(3.5f, 0.02f, 2.5f), 0, 0.5f); Block(V(63, 0, 28.5f), 0, V(3.6f, 1, 2.6f));
            var tar = Shapes.Mat(Shapes.Hex("#3A3D42"), 0.2f); foreach (var (x, z, yaw, l) in new[] { (62.0f, 29.3f, 90f, 1.9f), (64.0f, 27.7f, 90f, 1.9f), (61.6f, 28.0f, 0f, 1.6f), (64.5f, 28.9f, 0f, 1.5f), (63, 27.45f, 115, 1.6f) }) { k.Box(tar, P(x, 0.914f, z), V(0.13f, 0.006f, l), yaw, 0.5f); for (int i = 0; i < 8; i++) k.Box(white, P(x, 0.919f, z) + Quaternion.Euler(0, yaw, 0) * V(0, 0, (i - 3.5f) * l / 8.6f), V(0.012f, 0.004f, 0.08f), yaw, 0.5f); }
            for (int i = 0; i < 9; i++) k.Cyl(white, P(62.6f + i * 0.1f, 0.91f, 28.6f), 0.075f, 0.12f, 8, false, 0.5f, 0.008f); foreach (var z in new[] { 28.35f, 28.15f, 27.95f }) k.Box(white, P(63, 0.93f, z), V(0.9f, 0.05f, 0.07f), 0, 0.5f); yield return null;
            // The wall of dials, and the levers under it.
            string[] names = { "WIND", "FOG", "SNOW", "HAIL", "SUN" }; k.Box(pale, P(63, 1.9f, 32.92f), V(6.6f, 2.9f, 0.14f), 0, 0.5f, true, true); for (int i = 0; i < 5; i++) for (int j = 0; j < 2; j++) { float x = 60.4f + i * 1.3f, y = 1.75f + j * 0.95f; k.Tube(black, P(x, y, 32.84f), P(x, y, 32.8f), 0.36f, 28); k.Tube(white, P(x, y, 32.82f), P(x, y, 32.79f), 0.32f, 28); for (int t = 0; t < 9; t++) { var q = Quaternion.Euler(0, 0, -120 + t * 30); k.Box(t > 6 ? red : black, P(x, y, 32.785f) + q * V(0, 0.27f, 0), V(0.012f, 0.06f, 0.004f), q, Vector2.one, true, true); } var n = Quaternion.Euler(0, 0, (i * 53 + j * 97) % 200 - 100); k.Box(red, P(x, y, 32.778f) + n * V(0, 0.1f, 0), V(0.018f, 0.24f, 0.004f), n, Vector2.one, true, true); }
            k.Block(black, P(63, 0, 32.4f), V(5.4f, 0.95f, 0.7f), 0, 0.5f); Block(V(61.6f, 0, 32.4f), 0, V(2.8f, 1, 0.8f)); Block(V(64.4f, 0, 32.4f), 0, V(2.8f, 1, 0.8f)); for (int i = 0; i < 5; i++) { float x = 60.9f + i * 1.05f; k.Box(steel, P(x, 0.96f, 32.35f), V(0.2f, 0.02f, 0.4f), 0, 0.5f); var q = Quaternion.Euler(-30 + i * 14, 0, 0); k.Tube(steel, P(x, 0.95f, 32.35f), P(x, 0.95f, 32.35f) + q * V(0, 0.34f, 0), 0.016f, 8); k.Dome(i == 2 ? red : brass, P(x, 0.93f, 32.35f) + q * V(0, 0.34f, 0), 0.045f, 0.05f, 12, 4); }
            yield return null; k.Box(black, P(66.92f, 2.1f, 28.4f), V(0.1f, 2.0f, 5.2f), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) { bool late = i % 3 != 1; k.Box(late ? red : Shapes.Glow(Shapes.Hex("#6FE3A1")), P(66.86f, 2.9f - i * 0.2f, 26.4f), V(0.02f, 0.09f, 0.6f), 0, 0.5f, true, true); for (int c = 0; c < 10; c++) if ((i * 5 + c) % 7 != 0) k.Box(Shapes.Glow(Shapes.Hex("#FFC36B")), P(66.86f, 2.9f - i * 0.2f, 27.2f + c * 0.36f), V(0.02f, 0.08f, 0.22f - (i + c) % 3 * 0.05f), 0, 0.5f, true, true); }
            for (int i = 0; i < 4; i++) { float z = 24.6f; float x = 60 + i * 0.8f; k.Cyl(Shapes.Mat(Shapes.Hex("#BFD6DE"), 0.95f), P(x, 0.92f, z), 0.13f, 0.34f, 16); k.Cyl(brass, P(x, 1.26f, z), 0.14f, 0.05f, 16); k.Dome(i == 2 ? blue : white, P(x, 0.98f, z), 0.09f, 0.14f, 12, 5); } k.Block(black, P(61.2f, 0, 24.6f), V(3.2f, 0.92f, 0.6f), 0, 0.5f); Block(V(61.2f, 0, 24.6f), 0, V(3.2f, 1, 0.7f));
            foreach (var x in new[] { 61.2f, 64.8f }) k.Box(Shapes.Glow(Shapes.Hex("#CFE6FF")), P(x, 4.1f, 28.5f), V(1.6f, 0.05f, 0.3f), 0, 0.5f, true, true); var b = k.BuildSteps(root, "Weather Room", true, true); while (b.MoveNext()) yield return null;
            for (int i = 0; i < 5; i++) Sign(P(60.4f + i * 1.3f, 1.28f, 32.84f), 180, names[i], "#24282E", 0.5f, 0.14f); Sign(P(61.2f, 1.75f, 24.04f), 0, "CLOUDS, ASSORTED", "#3A4A6B", 1.5f, 0.24f); Sign(P(66.84f, 3.24f, 28.4f), 270, "DELAYS WE DECIDED ON", "#24282E", 2.6f, 0.22f);
            for (int i = 0; i < 4; i++) { var t = new GameObject("Little cloud").transform; t.SetParent(root, false); t.position = P(62 + i * 0.7f, 1.55f + i % 2 * 0.2f, 28 + i % 3 * 0.45f); var q = new Kit(); var m = Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E9EEF3" : "#8D98A6"), 0.02f); for (int j = 0; j < 6; j++) { float s = 0.11f + j * 7 % 4 * 0.025f; var o = V((j - 2.5f) * 0.1f, 0, (j % 3 - 1) * 0.06f); q.Dome(m, o, s, s, 12, 5); q.Disc(m, o + V(0, 0.002f, 0), s, 12); } var g = q.Build(t, "Cloud", true); g.transform.localPosition = Vector3.zero; Clouds.Add(t); }
            Station(BoxAt("Weather levers", V(63, 1.2f, 32.4f), V(5.4f, 0.8f, 0.9f)), "weather", "The weather levers", V(63, 0, 31.2f), 0); Station(BoxAt("Delay board", V(66.8f, 2.0f, 28.4f), V(0.4f, 2, 5)), "story-weather", "The delay board", V(65.9f, 0, 26.4f), 60); UnderLamp(61.2f, 3.4f, 28.5f, "#CFE6FF", 8, 3.6f); UnderLamp(64.8f, 3.4f, 28.5f, "#CFE6FF", 8, 3.6f);
        }

        IEnumerator LostAndFound(Material steel, Material black)
        {
            var k = new Kit(); var wood = Surf.Get("planks", "#7A5C3A", 1); var gold = Shapes.Mat(Shapes.Hex("#E2B544"), 0.85f); int n = 0;
            // Shelving to the ceiling with every case that ever "went to the wrong city".
            foreach (var (x, z, yaw, len) in new[] { (66.55f, 17f, 270f, 11.4f), (61.5f, 22.55f, 180f, 4.4f), (61.5f, 11.45f, 0f, 4.4f) })
            {
                var r = Quaternion.Euler(0, yaw, 0); int bays = Mathf.RoundToInt(len / 1.45f); float w = len / bays; for (int i = 0; i <= bays; i++) foreach (var d in new[] { -0.28f, 0.28f }) k.Box(steel, P(x, 1.6f, z) + r * V(-len / 2 + i * w, 0, d), V(0.05f, 3.2f, 0.05f), yaw, 0.5f);
                for (int s = 0; s < 4; s++) { k.Box(wood, P(x, 0.2f + s * 0.92f, z), V(len, 0.04f, 0.66f), yaw, 0.5f, true, true); for (int i = 0; i < bays * 2; i++) { if ((i * 5 + s * 3) % 11 == 0) continue; Luggage.Add(k, Luggage.Pick(n * 5 + s, false), n * 3 + i, P(x, 0.22f + s * 0.92f, z) + r * V(-len / 2 + (i + 0.5f) * w / 2, 0, 0), Quaternion.Euler(0, yaw + (i % 3 - 1) * 8, 0)); n++; if (n % 14 == 0) yield return null; } }
                for (float t = -len / 2 + 0.5f; t < len / 2; t += 1) Grid.Block(HouseGrid.ToCell(P(x, 0, z) + r * V(t, 0, 0)));
            }
            // And the bigger things. A tail with no plane, a crown, a door, somebody's anchor.
            k.Box(Shapes.Mat(Shapes.Hex("#E8ECEF"), 0.5f), P(60.2f, 1.5f, 15.2f), V(0.14f, 3.0f, 1.5f), Quaternion.Euler(18, 0, 0), Vector2.one * 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#2D6CA8"), 0.5f), P(60.2f, 2.1f, 15.0f), V(0.15f, 0.7f, 1.5f), Quaternion.Euler(18, 0, 0), Vector2.one * 0.5f, true, true); foreach (var z in new[] { 14.6f, 15.8f }) k.Block(wood, P(60.2f, 0, z), V(0.9f, 0.3f, 0.16f), 0, 0.5f); Block(V(60.2f, 0, 15.2f), 0, V(0.8f, 3, 1.8f));
            k.Cyl(Surf.Get("marble", "#D8D2C4", 1), P(63.4f, 0, 14.6f), 0.24f, 1.0f, 20); k.Dome(Surf.Get("weave", "#5A1720", 1.5f), P(63.4f, 1.0f, 14.6f), 0.2f, 0.07f, 16, 4); k.Ring(gold, P(63.4f, 1.07f, 14.6f), 0.11f, 0.06f, 18); k.Ring(gold, P(63.4f, 1.07f, 14.6f), 0.11f, 0.06f, 18, 0, 360, true); for (int i = 0; i < 7; i++) { var d = Quaternion.Euler(0, i * 51.4f, 0) * V(0, 0, 0.11f); k.Tri(gold, P(63.4f, 1.13f, 14.6f) + Quaternion.Euler(0, 20, 0) * d, P(63.4f, 1.13f, 14.6f) + Quaternion.Euler(0, -20, 0) * d, P(63.4f, 1.22f, 14.6f) + d, Vector2.zero, Vector2.right, Vector2.up); k.Tri(gold, P(63.4f, 1.13f, 14.6f) + Quaternion.Euler(0, -20, 0) * d, P(63.4f, 1.13f, 14.6f) + Quaternion.Euler(0, 20, 0) * d, P(63.4f, 1.22f, 14.6f) + d, Vector2.zero, Vector2.right, Vector2.up); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#E2452F" : "#5FB8FF")), P(63.4f, 1.215f, 14.6f) + d, 0.015f, 0.02f, 8, 3); } Grid.Block(HouseGrid.ToCell(P(63.4f, 0, 14.6f)));
            foreach (var (x, z) in new[] { (61.5f, 17f), (64.4f, 17f), (63f, 13.4f), (63f, 20.6f) }) { k.Tube(black, P(x, 4.2f, z), P(x, 3.5f, z), 0.01f, 5); k.Cyl(black, P(x, 3.36f, z), 0.2f, 0.16f, 14, true, 0.5f, 0.06f); k.Disc(Shapes.Glow(Shapes.Hex("#FFD79A")), P(x, 3.355f, z), 0.17f, 14); k.Dome(Shapes.Glow(Shapes.Hex("#FFD79A")), P(x, 3.34f, z), 0.05f, 0.05f, 10, 3); }
            var b = k.BuildSteps(root, "Lost things", true, true); while (b.MoveNext()) yield return null;
            Put(new[] { "grandPiano" }, V(63.2f, 0, 19.8f), 200, V(1.6f, 1.0f, 1.9f)); yield return null; Put(new[] { "goKart" }, V(62.2f, 0, 16.9f), 60, V(1.3f, 0.7f, 1.9f)); yield return null; Put(new[] { "arcade" }, V(60, 0, 21.4f), 90, V(0.8f, 1.8f, 0.9f)); Put(new[] { "golfBag" }, V(64.9f, 0, 21.5f), 200, V(0.4f, 1.2f, 0.4f)); yield return null; Put(new[] { "guitar" }, V(65.4f, 0, 13.4f), 250, V(0.45f, 1.1f, 0.3f)); Put(new[] { "wheelchair" }, V(65.1f, 0, 15.6f), 230, V(0.7f, 0.95f, 0.9f)); yield return null; Put(new[] { "sculpture" }, V(60.1f, 0, 12.9f), 90, V(0.7f, 1.7f, 0.7f)); Put(new[] { "trophyFish" }, V(59.06f, 2.0f, 17.4f), 90, V(1.4f, 0.6f, 0.2f), false);
            Station(BoxAt("The tag desk", V(63.4f, 1.1f, 14.6f), V(0.8f, 1.2f, 0.8f)), "story-lost", "A crown with a bag tag", V(63.4f, 0, 15.9f), 180); Station(BoxAt("Shelf of cases", V(66.4f, 1.4f, 17.5f), V(0.8f, 2.6f, 4)), "lostloot", "Everything they lost", V(65.4f, 0, 17.5f), 90);
            Sign(P(59.05f, 2.5f, 21.2f), 90, "THANK YOU FOR YOUR PATIENCE", "#C9452F", 2.4f, 0.3f); UnderLamp(61.5f, 3.2f, 15, "#FFD79A", 7, 3.4f); UnderLamp(64.4f, 3.2f, 17, "#FFD79A", 7, 3.4f); UnderLamp(62.5f, 3.2f, 20.6f, "#FFD79A", 7, 3.4f);
        }

        IEnumerator YourOffice(Material walnut, Material brass, Material black)
        {
            // The only door on this floor that's shut. Frosted glass, gold letters, and you know the name.
            var t = new GameObject("Your door").transform; t.SetParent(root, false); t.position = P(48.12f, 0, 5.0f); var k = new Kit(); var glass = Shapes.Glow(Shapes.Hex("#B9B59C")); k.Box(walnut, V(0, 0.55f, 0.5f), V(0.07f, 1.1f, 1.0f), 0, 0.5f, true, true); foreach (var z in new[] { 0.07f, 0.93f }) k.Box(walnut, V(0, 1.65f, z), V(0.07f, 1.1f, 0.14f), 0, 0.5f, true, true); k.Box(walnut, V(0, 2.21f, 0.5f), V(0.07f, 0.16f, 1.0f), 0, 0.5f, true, true); k.Box(glass, V(0, 1.62f, 0.5f), V(0.025f, 1.04f, 0.74f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) { k.Dome(brass, V(s * 0.08f, 1.0f, 0.9f), 0.035f, 0.05f, 12, 4); k.Box(walnut, V(s * 0.04f, 0.55f, 0.5f), V(0.02f, 0.7f, 0.66f), 0, 0.5f, true, true); }
            var g = k.Build(t, "Door", true); g.transform.localPosition = Vector3.zero; Hide("yours", "An office with your name on it", t, Vector3.zero, 48, 5); yourDoor = t; Town.Sign(P(48.02f, 1.7f, 5.5f), 270, DoorName.ToUpper(), "#8E7A45", 0.66f, 0.2f, t); Station(BoxAt("Your door", V(48.1f, 1.1f, 5.5f), V(0.5f, 2.2f, 1.0f)), "hide-yours", "The door with your name on it", V(47.0f, 0, 5.5f), 90); yield return null;
            Put(new[] { "desk" }, V(54.4f, 0, 4), 270, V(2.0f, 0.78f, 0.95f)); Put(new[] { "chairDesk" }, V(55.5f, 0, 4), 270, V(0.65f, 1.1f, 0.65f)); yield return null; Put(new[] { "chair" }, V(52.6f, 0, 4), 90, V(0.45f, 0.9f, 0.45f)); Put(new[] { "bookcaseOpenLow" }, V(53, 0, 1.3f), 0, V(1.8f, 0.9f, 0.4f)); yield return null; Put(new[] { "homeRug" }, V(53, 0.003f, 4), 90, V(3.4f, 0.02f, 2.4f), false); Put(new[] { "homeCoats" }, V(50, 0.9f, 1.05f), 0, V(1.2f, 0.9f, 0.2f), false); Put(new[] { "lampRoundTable" }, V(54.4f, 0.78f, 3.2f), 0, V(0.32f, 0.45f, 0.32f), false); yield return null; Put(new[] { "pottedPlant" }, V(56.4f, 0, 6.4f), 225, V(0.6f, 1.6f, 0.6f));
            k = new Kit(); k.Box(brass, P(53.95f, 0.82f, 4.0f), V(0.03f, 0.07f, 0.46f), Quaternion.Euler(0, 0, 15), Vector2.one, true, true); Phone(k, P(54.5f, 0.78f, 4.6f), 90, "#17181B"); k.Box(Shapes.Mat(Shapes.Hex("#C9A66B"), 0.2f), P(54.4f, 0.79f, 3.9f), V(0.36f, 0.02f, 0.26f), 6, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#EFE9DA"), 0.1f), P(54.4f, 0.803f, 3.92f), V(0.3f, 0.004f, 0.21f), 2, 0.5f);
            // A window, with a painted view of your own street. Tally marks for the days, a hat that would fit you.
            k.Box(walnut, P(56.95f, 1.75f, 4), V(0.06f, 1.4f, 2.0f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#8FC4E8") * 0.9f), P(56.91f, 1.95f, 4), V(0.02f, 0.86f, 1.84f), 0, 0.5f, true, true); k.Box(Shapes.Glow(Shapes.Hex("#6B9A4E") * 0.8f), P(56.905f, 1.35f, 4), V(0.02f, 0.4f, 1.84f), 0, 0.5f, true, true); foreach (var (z, c, w) in new[] { (3.45f, "#C9785A", 0.5f), (4.1f, "#E8DCC0", 0.42f), (4.65f, "#7E99B5", 0.44f) }) { k.Box(Shapes.Glow(Shapes.Hex(c) * 0.85f), P(56.895f, 1.62f, z), V(0.02f, 0.32f, w), 0, 0.5f, true, true); k.Tri(Shapes.Glow(Shapes.Hex("#5B4038")), P(56.88f, 1.78f, z - w * 0.62f), P(56.88f, 1.78f, z + w * 0.62f), P(56.88f, 2.02f, z), Vector2.zero, Vector2.right, Vector2.up); k.Tri(Shapes.Glow(Shapes.Hex("#5B4038")), P(56.88f, 1.78f, z + w * 0.62f), P(56.88f, 1.78f, z - w * 0.62f), P(56.88f, 2.02f, z), Vector2.zero, Vector2.right, Vector2.up); } k.Box(walnut, P(56.87f, 1.75f, 4), V(0.03f, 1.3f, 0.05f), 0, 0.5f, true, true); k.Box(walnut, P(56.87f, 1.75f, 4), V(0.03f, 0.05f, 1.84f), 0, 0.5f, true, true);
            for (int i = 0; i < 90; i++) { int row = i / 30, c = i % 30; var m = Shapes.Mat(Shapes.Hex("#3A2A1E"), 0.1f); if (c % 5 == 4) k.Box(m, P(50.2f + (c - 2) * 0.075f, 1.75f + row * 0.26f, 6.94f), V(0.012f, 0.3f, 0.006f), Quaternion.Euler(0, 0, 55), Vector2.one, true, true); else k.Box(m, P(50.2f + c * 0.075f, 1.75f + row * 0.26f, 6.94f), V(0.012f, 0.18f, 0.006f), 0, 0.5f, true, true); } Sconce(k, P(53.4f, 2.05f, 6.94f), 180, brass, Shapes.Glow(Shapes.Hex("#FFD79A")));
            var b = k.BuildSteps(root, "Your office", true, true); while (b.MoveNext()) yield return null; Sign(P(53.92f, 0.835f, 4), 270, DoorName.ToUpper(), "#8E6A2C", 0.44f, 0.07f); Station(BoxAt("The file on your desk", V(54.4f, 0.95f, 4), V(1.0f, 0.5f, 1.4f)), "story-yours", "A file with your name on it", V(53.2f, 0, 4.9f), 120); UnderLamp(53, 2.6f, 4, "#FFDDAE", 8, 3.8f);
        }
        Transform yourDoor;
        public void SwingYours(float t) { if (yourDoor != null) yourDoor.localRotation = Quaternion.Euler(0, 95 * Mathf.SmoothStep(0, 1, t), 0); }
    }
}
