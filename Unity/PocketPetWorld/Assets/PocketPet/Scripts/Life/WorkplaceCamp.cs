using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Camp Ironwood, the Army base: 56 by 34 meters of fenced ground with a parade ground
    /// and flagpole up front, the command post, the mess hall and the training center along
    /// the middle, the barracks at the back right, an obstacle course at the back left and a
    /// four-lane rifle range down the right side. A guard tower watches over the back fence,
    /// a troop truck waits by the main gate, and pine woods and hills ring the whole camp.
    public partial class Workplace
    {
        public const float CampW = 56, CampD = 34;

        /// Where everyone stands for formation: 3 rows of 4 facing the reviewing stand.
        /// Slot 2 (front row, third from the left) is yours.
        public readonly List<Vector3> FormSlots = new List<Vector3>();
        public const int MySlot = 2;
        public readonly List<Avatar> Recruits = new List<Avatar>();
        public Avatar Sergeant, Barber;
        public Vector3 StandSpot, FlagTop, BarberSeat, MyBunk, BusStop;
        public Transform Flag;
        public readonly List<Vector3> CoursePath = new List<Vector3>();
        public readonly List<(Vector3 at, string kind)> CourseStops = new List<(Vector3, string)>();
        public readonly List<Transform> RangeTargets = new List<Transform>();
        public Vector3 RangeBench, MessSeat;
        public readonly List<Vector3> Bleachers = new List<Vector3>();
        readonly List<Light> campLights = new List<Light>();
        readonly List<Renderer> campBulbs = new List<Renderer>();

        static readonly string[] RecruitModels = { "Casual_Male", "Casual2_Female", "Casual3_Male", "Casual_Bald", "Casual3_Female", "Casual2_Male", "Worker_Female", "Casual_Male", "Casual2_Female", "Casual3_Male", "Casual_Bald" };

        void Camp()
        {
            var olive = Shapes.Mat(Shapes.Hex("#56663F"), 0.25f);
            var oliveDark = Shapes.Mat(Shapes.Hex("#3E4A2E"), 0.25f);
            var tan = Shapes.Mat(Shapes.Hex("#C8B48A"), 0.15f);
            var sand = Shapes.Mat(Shapes.Hex("#B9A27A"), 0.1f);
            var steel = Shapes.Mat(Shapes.Hex("#8C939C"), 0.8f);
            var darkSteel = Shapes.Mat(Shapes.Hex("#3A3F46"), 0.6f);
            var white = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.4f);
            var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f);
            var wood = Look.Wood("#8A6A45", 1);
            var cream = Look.Paint("#E6DFCC");

            // ---------- Ground: lawn everywhere, out past the fence to the tree line ----------
            Look.Ground(root, new Rect(O.x - 70, O.z - 50, W + 140, D + 110), -0.02f, Look.Lawn(0.5f), "Field");
            Look.Ground(root, new Rect(O.x + 4, O.z + 4, 20, 12), 0.01f, Look.Asphalt(), "Parade ground");
            // White lines: the box and the formation marks.
            foreach (var z in new[] { 4.15f, 15.85f }) Shapes.Box(root, P(14, 0.02f, z), V(19.7f, 0.01f, 0.1f), white, "Line");
            foreach (var x in new[] { 4.15f, 23.85f }) Shapes.Box(root, P(x, 0.02f, 10), V(0.1f, 0.01f, 11.7f), white, "Line");
            Look.Ground(root, new Rect(O.x + 2.5f, O.z + 18.5f, 22.5f, 14), 0.008f, Look.Dirt(0.6f), "Course dirt");
            Look.Ground(root, new Rect(O.x + 44.5f, O.z + 2.5f, 11, 30), 0.008f, Look.Dirt(0.5f), "Range dirt");
            // Gravel walks joining it all up.
            Look.Ground(root, new Rect(O.x + 0.5f, O.z + 0.6f, 44, 2.6f), 0.006f, Look.Concrete(0.3f), "Front walk");
            Look.Ground(root, new Rect(O.x + 24.6f, O.z + 3, 1.8f, 30), 0.006f, Look.Concrete(0.3f), "Middle walk");
            Look.Ground(root, new Rect(O.x + 26, O.z + 17.2f, 18, 1.6f), 0.006f, Look.Concrete(0.3f), "Barracks walk");

            // ---------- The fence: posts, wire strands and a barbed coil on top ----------
            var fence = new Kit { Chart = true };
            void FenceRun(Vector3 a, Vector3 b)
            {
                var d = b - a; float len = d.magnitude; var dir = d / len; int bays = Mathf.RoundToInt(len / 3); float bay = len / bays; const float top = 1.97f;
                for (int n = 0; n <= bays; n++)
                {
                    var p = O + a + dir * (n * bay);
                    fence.Tube(darkSteel, p, p + Vector3.up * 2.4f, 0.035f, 8);
                    if (n == bays) break;
                    Vector3 At(float along, float up) => p + dir * along + Vector3.up * up;
                    foreach (var h in new[] { 0.08f, 2.05f }) fence.Tube(steel, At(0, h), At(bay, h), 0.018f, 6);
                    // Chain link: two sets of slanting wires.
                    for (float s = -1.95f; s < bay; s += 0.15f)
                    {
                        float from = Mathf.Max(0, -s), to = Mathf.Min(top, bay - s); if (to - from < 0.05f) continue;
                        fence.Tube(steel, At(s + from, 0.08f + from), At(s + to, 0.08f + to), 0.004f, 3);
                        fence.Tube(steel, At(bay - s - from, 0.08f + from), At(bay - s - to, 0.08f + to), 0.004f, 3);
                    }
                    // The barbed coil on top.
                    var side = Vector3.Cross(Vector3.up, dir);
                    Vector3 Coil(float t) => At(t * bay, 2.52f + 0.17f * Mathf.Sin(t * Mathf.PI * 16)) + side * (0.17f * Mathf.Cos(t * Mathf.PI * 16));
                    for (int i = 0; i < 80; i++) fence.Tube(steel, Coil(i / 80f), Coil((i + 1) / 80f), 0.006f, 3);
                }
            }
            FenceRun(V(0, 0, 4.2f), V(0, 0, D));          // left side, gate gap at the front
            FenceRun(V(0, 0, D), V(W, 0, D));             // back
            FenceRun(V(W, 0, D), V(W, 0, 0));             // right side
            FenceRun(V(W, 0, 0), V(0, 0, 0));             // front, along the road
            fence.Build(root, "Fence", true, true);
            BlockRect(-1, 33.4f, W + 1, D + 1);

            // ---------- Main gate and guard shack (the way out) ----------
            var gate = Group("Main gate", V(0.6f, 0, 2.2f));
            Shapes.Box(gate.transform, V(-0.6f, 1.4f, -1.9f), V(0.3f, 2.8f, 0.3f), olive, "Gate post");
            Shapes.Box(gate.transform, V(-0.6f, 1.4f, 2.0f), V(0.3f, 2.8f, 0.3f), olive, "Gate post");
            var arm = Shapes.Box(gate.transform, V(-0.6f, 1.05f, 0.6f), V(0.12f, 0.12f, 3.2f), Shapes.Mat(Shapes.Hex("#D9473B"), 0.4f), "Boom");
            arm.transform.localPosition = V(-0.6f, 1.05f, 0.05f); arm.transform.localScale = V(0.12f, 0.12f, 3.7f);      // down: nobody just walks out
            Exit = MakeThing(gate, "exit", "Main gate", V(1.4f, 0, 2.2f), 270);
            Shapes.Box(root, P(-3.4f, 1.3f, 5.6f), V(2.4f, 2.6f, 2.4f), cream, "Guard shack");
            Shapes.Box(root, P(-3.4f, 2.7f, 5.6f), V(2.8f, 0.2f, 2.8f), oliveDark, "Shack roof");
            Shapes.Box(root, P(-2.18f, 1.6f, 5.6f), V(0.04f, 0.9f, 1.6f), Shapes.Mat(Shapes.Hex("#2E4A5C"), 0.9f), "Shack window");
            Town.Sign(P(-3.4f, 3.4f, 4.3f), 180, "CAMP IRONWOOD", "#3E4A2E", 4.4f, 0.8f, root);
            BusStop = P(2.2f, 0, 2.2f);

            // ---------- Parade ground: reviewing stand, flagpole, formation ----------
            var stand = Group("Reviewing stand", V(14, 0, 14.2f));
            Shapes.Box(stand.transform, V(0, 0.25f, 0), V(3.2f, 0.5f, 1.8f), wood, "Platform");
            Shapes.Box(stand.transform, V(0, 0.1f, -1.1f), V(1.2f, 0.2f, 0.45f), wood, "Step");
            Shapes.Box(stand.transform, V(0, 0.8f, 0.85f), V(3.2f, 0.6f, 0.08f), olive, "Rail");
            Block(V(14, 0, 14.2f), 0, V(3.2f, 1, 1.8f));
            StandSpot = P(14, 0.5f, 14.0f);
            // The flag: Camp Ironwood's own colors, an olive field with a gold star and stripe.
            Shapes.Cylinder(root, P(14, 5.5f, 16.6f), V(0.14f, 5.5f, 0.14f), Shapes.Mat(Shapes.Hex("#D9DCE1"), 0.9f), "Flagpole");
            Shapes.Ball(root, P(14, 11.08f, 16.6f), 0.28f, gold, "Pole ball");
            Shapes.Cylinder(root, P(14, 0.12f, 16.6f), V(1.4f, 0.12f, 1.4f), Look.Concrete(0.3f), "Pole base");
            Block(V(14, 0, 16.6f), 0, V(1.4f, 1, 1.4f));
            FlagTop = P(14, 10.5f, 16.6f);
            var flag = new GameObject("Flag").transform;
            flag.SetParent(root, false);
            flag.position = FlagTop;
            Shapes.Box(flag, V(0.95f, 0, 0), V(1.8f, 1.1f, 0.03f), Shapes.Mat(Shapes.Hex("#3E4A2E"), 0.2f), "Field");
            Shapes.Box(flag, V(0.95f, -0.35f, 0), V(1.8f, 0.14f, 0.035f), gold, "Stripe");
            var star = Shapes.Box(flag, V(0.55f, 0.18f, 0), V(0.32f, 0.32f, 0.04f), gold, "Star");
            star.transform.localRotation = Quaternion.Euler(0, 0, 45);
            Shapes.Box(flag, V(0.55f, 0.18f, 0), V(0.32f, 0.32f, 0.04f), gold, "Star");
            Flag = flag;
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                    FormSlots.Add(P(10.4f + col * 1.6f, 0, 10.6f - row * 1.7f));
            for (int i = 0; i < FormSlots.Count; i++)
            {
                if (i == MySlot) continue;
                int k = Recruits.Count;
                var a = Avatar.Spawn(root, RecruitModels[k % RecruitModels.Length], k % 6, (k * 3) % 8, 100, 100, "Recruit " + (k + 1), 0, 1, 0);
                a.transform.position = FormSlots[i];
                a.transform.rotation = Quaternion.Euler(0, 0, 0);
                a.Play("idle", false, true);
                a.gameObject.AddComponent<Gesture>();
                a.gameObject.AddComponent<Drill>();
                ArmyKit.Hat(a, ArmyKit.Cap);
                People["recruit" + k] = a;
                Recruits.Add(a);
            }
            // The drill sergeant up on the stand.
            Sergeant = Person("reyes", "Sgt. Reyes", "Casual_Male", 3, 0, 104, 104, V(14, 0.5f, 14.0f), 180, false);
            Sergeant.gameObject.AddComponent<Gesture>();
            Sergeant.gameObject.AddComponent<Drill>();
            ArmyKit.Hat(Sergeant, ArmyKit.Campaign);
            var form = Group("Formation", V(14, 0, 9.5f));
            var formBox = form.AddComponent<BoxCollider>(); formBox.center = V(0, 0.05f, 0); formBox.size = V(19, 0.1f, 10);
            Station(form, "formation", "Formation", FormSlots[MySlot] - O, 0);
            // Bleachers for graduation day, along the left of the parade ground.
            var bleach = Group("Bleachers", V(2.2f, 0, 10));
            for (int step = 0; step < 3; step++)
                Shapes.Box(bleach.transform, V(-step * 0.6f, 0.25f + step * 0.45f, 0), V(0.6f, 0.12f, 7f), Shapes.Mat(Shapes.Hex("#B5B9C2"), 0.7f), "Bench");
            Shapes.Box(bleach.transform, V(-0.6f, 0.6f, 0), V(1.8f, 1.2f, 7f), darkSteel, "Frame");
            BlockRect(0.6f, 6.4f, 3.2f, 13.6f);
            for (int i = 0; i < 5; i++) Bleachers.Add(P(2.2f - (i % 3) * 0.6f, 0.31f + (i % 3) * 0.45f, 7.6f + i * 1.25f));
            // A PT mat with tires up front.
            Look.Ground(root, new Rect(O.x + 5, O.z + 4.6f, 3.6f, 2.6f), 0.025f, Look.Carpet("#2F3542"), "PT mat");
            var pt = Group("PT pad", V(6.8f, 0, 5.9f));
            var ptBox = pt.AddComponent<BoxCollider>(); ptBox.center = V(0, 0.1f, 0); ptBox.size = V(3.6f, 0.2f, 2.6f);
            Station(pt, "pt", "PT pad", V(6.8f, 0, 5.9f), 0);

            // ---------- Command post (the briefing room) ----------
            Building(V(26.5f, 0, 3.4f), 7.2f, 6.4f, cream, oliveDark, "COMMAND POST", out var cmdIn);
            var board = Group("Briefing board", V(30.1f, 0, 9.3f));
            Shapes.Box(board.transform, V(0, 1.5f, 0), V(3.0f, 1.6f, 0.08f), Shapes.Mat(Shapes.Hex("#2E3D2A"), 0.3f), "Board");
            Shapes.Box(board.transform, V(0, 1.5f, -0.05f), V(2.8f, 1.4f, 0.02f), Shapes.Mat(Shapes.Hex("#D9C9A0"), 0.1f), "Map");
            for (int i = 0; i < 5; i++) Shapes.Ball(board.transform, V(-1 + i * 0.5f, 1.3f + (i % 2) * 0.35f, -0.08f), 0.08f, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#D9473B" : "#2D6CDF"), 0.4f), "Pin");
            Shapes.Box(board.transform, V(-0.3f, 1.55f, -0.07f), V(1.6f, 0.03f, 0.01f), Shapes.Mat(Shapes.Hex("#D9473B"), 0.3f), "Route");
            for (int i = 0; i < 6; i++) Put(new[] { "chair" }, V(28.4f + (i % 3) * 1.3f, 0, 6.2f + (i / 3) * 1.2f), 0, V(0.5f, 0.9f, 0.5f));
            Station(board, "brief", "Briefing board", V(30.1f, 0, 8.3f), 0);
            Put(new[] { "desk" }, V(32.0f, 0, 4.8f), 270, V(1.4f, 0.78f, 0.8f));
            Boss = MakeThing(Person("boss", "Capt. Brooks", "Suit_Female", 2, 0, 103, 103, V(31.6f, 0, 7.6f), 220, false).gameObject, "boss", "Captain Dana Brooks", V(30.8f, 0, 6.9f), 50);
            ArmyKit.Hat(People["boss"], ArmyKit.Beret);

            // ---------- Mess hall ----------
            Building(V(35.4f, 0, 3.4f), 8.2f, 8.8f, cream, oliveDark, "MESS HALL", out var messIn);
            var line = Group("Chow line", V(39.5f, 0, 11.4f));
            foreach (var x in new[] { -2.4f, -1.4f, -0.4f, 0.6f, 1.6f }) Put(new[] { "kitchenBar", "kitchenCabinet" }, V(39.5f + x, 0, 11.4f), 180, V(1.0f, 0.95f, 0.7f));
            for (int i = 0; i < 5; i++) Shapes.Box(root, P(37.1f + i, 0.97f, 11.4f), V(0.8f, 0.06f, 0.5f), Shapes.Mat(Shapes.Hex("#C9CED8"), 0.9f), "Tray well");
            Snacks = MakeThing(line, "snacks", "Chow line", V(39.0f, 0, 10.3f), 0);
            var urn = Shapes.Cylinder(root, P(42.3f, 1.25f, 11.4f), V(0.4f, 0.3f, 0.4f), steel, "Coffee urn");
            Put(new[] { "kitchenCabinet" }, V(42.3f, 0, 11.4f), 180, V(1.0f, 0.95f, 0.7f));
            Coffee = MakeThing(urn, "coffee", "Coffee urn", V(42.3f, 0, 10.3f), 0);
            for (int t = 0; t < 2; t++)
            {
                float z = 5.6f + t * 2.6f;
                for (int i = 0; i < 2; i++) Put(new[] { "messTable" }, V(38.1f + i * 2.72f, 0, z), 0, V(2.66f, 0.77f, 1.72f), false);
                BlockRect(36.6f, z - 0.9f, 42.4f, z + 0.9f);
                for (int i = 0; i < 4; i++) Shapes.Box(root, P(37.6f + i * 1.3f, 0.79f, z + 0.25f), V(0.42f, 0.03f, 0.3f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.8f), "Tray");
            }
            MessSeat = P(37.6f, 0.44f, 4.9f);
            // A latrine in the corner.
            var lat = Group("Latrine", V(43.38f, 0, 10.5f));
            Shapes.Box(lat.transform, V(0, 1.2f, 0), V(1.2f, 2.4f, 1.2f), Shapes.Mat(Shapes.Hex("#6B7A4F"), 0.2f), "Latrine");
            Shapes.Box(lat.transform, V(-0.61f, 1.0f, 0), V(0.04f, 2.0f, 0.8f), wood, "Latrine door");
            Restroom = MakeThing(lat, "restroom", "Latrine", V(42.3f, 0, 10.5f), 90);
            Block(V(43.38f, 0, 10.5f), 0, V(1.2f, 1, 1.0f));

            // ---------- Training center: simulators for every route ----------
            Building(V(26.5f, 0, 11.4f), 7.2f, 5.0f, Shapes.Mat(Shapes.Hex("#D9D3BF"), 0.15f), oliveDark, "TRAINING CENTER", out var simIn);
            var sim = Group("Simulators", V(28.2f, 0, 14.8f));
            for (int i = 0; i < 3; i++)
            {
                Town.Fit.Make(sim.transform, "simPod", V(-0.6f + i * 2.0f, 0, 0), 0, V(1.6f, 1.95f, 1.5f), i);
            }
            BlockRect(26.9f, 14.1f, 33.4f, 15.5f);
            Station(sim, "train", "Simulators", V(28.4f, 0, 13.4f), 0);

            // ---------- Barracks ----------
            Building(V(26.5f, 0, 19.6f), 16.6f, 12.6f, cream, oliveDark, "BARRACKS · 2ND PLATOON", out var bar);
            for (int i = 0; i < 6; i++)
            {
                float x = 28.6f + i * 2.45f;
                foreach (var (z, yaw) in new[] { (23.0f, 0f), (29.6f, 180f) })
                {
                    Put(new[] { "armyBunk" }, V(x, 0, z), z < 26 ? 0 : 180, V(1.05f, 1.8f, 2.1f));
                    Put(new[] { "footlocker" }, V(x, 0, z + (z < 26 ? 1.42f : -1.42f)), yaw, V(0.8f, 0.48f, 0.45f), false);
                }
            }
            MyBunk = P(28.6f + 2 * 2.45f, 0, 23.0f);
            var bunkT = Group("Your bunk", MyBunk - O);
            var bb = bunkT.AddComponent<BoxCollider>(); bb.center = V(0, 0.6f, 0); bb.size = V(1.1f, 1.2f, 2.1f);
            Station(bunkT, "bunk", "Your bunk", MyBunk - O + V(0, 0, 1.9f), 180);
            // The barber chair just inside the door, where heads get shaved on day one.
            var chairAt = V(41.4f, 0, 21.0f);
            Put(new[] { "barberChair" }, chairAt, 180, V(0.7f, 1.4f, 0.8f), false);
            Shapes.Box(root, P(chairAt.x, 1.6f, chairAt.z + 1.3f), V(1.2f, 0.9f, 0.04f), Shapes.Mat(Shapes.Hex("#CFE6F2"), 0.95f), "Mirror");
            Block(chairAt, 0, V(0.8f, 1, 0.8f));
            BarberSeat = P(chairAt.x, 0.62f, chairAt.z);
            Barber = Person("barber", "Barber", "Casual_Bald", 4, 0, 0, 1, chairAt + V(0.8f, 0, 0.1f), 270, false);
            Barber.gameObject.SetActive(false);

            // ---------- Obstacle course ----------
            var course = Group("Obstacle course", V(4, 0, 20));
            // 1 A log wall to get over.
            Shapes.Box(root, P(6.5f, 0.75f, 21.5f), V(2.4f, 1.5f, 0.3f), wood, "Low wall");
            // 2 Tire run.
            for (int r = 0; r < 4; r++) for (int c = 0; c < 2; c++)
                Model(new[] { "debris-tire" }, V(10.2f + r * 0.9f, 0, 21.0f + c * 0.95f), 0, V(0.8f, 0.25f, 0.8f), false);
            // 3 Low crawl under the net.
            for (int i = 0; i < 4; i++) Shapes.Box(root, P(15.5f + i * 1.6f, 0.35f, 21.5f), V(0.08f, 0.7f, 2.0f), darkSteel, "Net post");
            for (int i = 0; i < 10; i++) Shapes.Box(root, P(15.5f + i * 0.53f, 0.68f, 21.5f), V(0.02f, 0.02f, 2.0f), Shapes.Mat(Shapes.Hex("#2B2A22"), 0.1f), "Net strand");
            for (int i = 0; i < 5; i++) Shapes.Box(root, P(17.9f, 0.68f, 20.7f + i * 0.4f), V(4.8f, 0.02f, 0.02f), Shapes.Mat(Shapes.Hex("#2B2A22"), 0.1f), "Net strand");
            // 4 Balance beam.
            Shapes.Box(root, P(22.6f, 0.55f, 26.0f), V(0.2f, 0.1f, 5.0f), wood, "Beam");
            foreach (var z in new[] { 23.8f, 28.2f }) Shapes.Box(root, P(22.6f, 0.25f, z), V(0.5f, 0.5f, 0.2f), wood, "Beam post");
            // 5 The big climbing wall.
            Shapes.Box(root, P(15.0f, 1.6f, 30.4f), V(3.2f, 3.2f, 0.35f), wood, "Climbing wall");
            for (int i = 0; i < 3; i++) Shapes.Box(root, P(15.0f - 1.6f, 1.6f, 30.2f - i * 0.8f), V(0.12f, 0.12f, 0.12f), wood, "Brace");
            Shapes.Box(root, P(15.0f, 3.25f, 30.4f), V(3.2f, 0.06f, 0.4f), Shapes.Mat(Shapes.Hex("#D9473B"), 0.4f), "Wall top");
            var rope = Shapes.Cylinder(root, P(14.2f, 1.6f, 30.1f), V(0.05f, 1.6f, 0.05f), Shapes.Mat(Shapes.Hex("#C8B48A"), 0.1f), "Rope");
            // 6 Monkey bars back to the start.
            foreach (var x in new[] { 6.2f, 10.2f }) foreach (var z in new[] { 29.3f, 30.5f })
                Shapes.Box(root, P(x, 1.25f, z), V(0.1f, 2.5f, 0.1f), darkSteel, "Bar post");
            foreach (var z in new[] { 29.3f, 30.5f }) Shapes.Box(root, P(8.2f, 2.45f, z), V(4.0f, 0.08f, 0.08f), darkSteel, "Bar rail");
            for (int i = 0; i < 9; i++) Shapes.Box(root, P(6.4f + i * 0.45f, 2.47f, 29.9f), V(0.05f, 0.05f, 1.2f), steel, "Rung");
            Town.Sign(P(4.2f, 2.0f, 19.6f), 180, "OBSTACLE COURSE", "#3E4A2E", 3.4f, 0.55f, root);
            Shapes.Box(root, P(4.2f, 0.9f, 19.62f), V(0.1f, 1.8f, 0.1f), darkSteel, "Sign post");
            foreach (var p in new[] { V(4.2f, 0, 21.2f), V(6.5f, 0, 20.6f), V(6.5f, 0, 22.4f), V(9.6f, 0, 21.5f), V(13.6f, 0, 21.5f), V(14.8f, 0, 21.5f), V(21.0f, 0, 21.5f), V(22.6f, 0, 23.4f), V(22.6f, 0, 28.6f), V(21.4f, 0, 30.4f), V(16.8f, 0, 29.4f), V(15.0f, 0, 29.8f), V(11.0f, 0, 29.9f), V(5.6f, 0, 29.9f), V(4.2f, 0, 27.0f) })
                CoursePath.Add(O + p);
            CourseStops.Add((P(6.5f, 0, 20.6f), "wall"));
            CourseStops.Add((P(9.6f, 0, 21.5f), "tires"));
            CourseStops.Add((P(14.8f, 0, 21.5f), "crawl"));
            CourseStops.Add((P(22.6f, 0, 23.4f), "beam"));
            CourseStops.Add((P(15.0f, 0, 29.8f), "climb"));
            CourseStops.Add((P(11.0f, 0, 29.9f), "bars"));
            var cBox = course.AddComponent<BoxCollider>(); cBox.center = V(9, 0.3f, 5); cBox.size = V(20, 0.6f, 12);
            Station(course, "course", "Obstacle course", V(4.2f, 0, 21.2f), 0);

            // ---------- Rifle range ----------
            float[] lanes = { 46.6f, 49.2f, 51.8f, 54.4f };
            foreach (var x in lanes)
            {
                Shapes.Box(root, P(x, 0.45f, 5.6f), V(1.6f, 0.9f, 0.7f), wood, "Bench");
                Shapes.Box(root, P(x - 0.85f, 0.6f, 5.0f), V(0.08f, 1.2f, 2.0f), olive, "Lane divider");
                foreach (var z in new[] { 12f, 18f, 24f }) Shapes.Box(root, P(x, 0.25f, z), V(0.06f, 0.5f, 0.06f), white, "Yard post");
                var tgt = new GameObject("Target").transform;
                tgt.SetParent(root, false);
                tgt.position = P(x, 0, 28.6f);
                Shapes.Box(tgt, V(0, 0.6f, 0), V(0.08f, 1.2f, 0.08f), wood, "Stake");
                Shapes.Cylinder(tgt, V(0, 1.35f, 0), V(0.9f, 0.02f, 0.9f), white, "Ring").transform.localRotation = Quaternion.Euler(90, 0, 0);
                Shapes.Cylinder(tgt, V(0, 1.35f, -0.012f), V(0.62f, 0.02f, 0.62f), Shapes.Mat(Shapes.Hex("#2B2A30"), 0.2f), "Ring").transform.localRotation = Quaternion.Euler(90, 0, 0);
                Shapes.Cylinder(tgt, V(0, 1.35f, -0.024f), V(0.34f, 0.02f, 0.34f), white, "Ring").transform.localRotation = Quaternion.Euler(90, 0, 0);
                Shapes.Cylinder(tgt, V(0, 1.35f, -0.036f), V(0.14f, 0.02f, 0.14f), Shapes.Mat(Shapes.Hex("#D9473B"), 0.3f), "Bull").transform.localRotation = Quaternion.Euler(90, 0, 0);
                RangeTargets.Add(tgt);
            }
            Look.Ground(root, new Rect(O.x + 44.6f, O.z + 3.8f, 11, 2.6f), 0.012f, Look.Concrete(0.3f), "Firing line");
            BlockRect(45.2f, 5.2f, 55.6f, 6.0f);
            // The berm behind the targets, and a red range flag.
            var berm = Shapes.Ball(root, P(50.4f, -0.2f, 31.6f), 1, sand, "Berm");
            berm.transform.localScale = V(12, 3.2f, 3.4f);
            Shapes.Cylinder(root, P(55.2f, 2, 4.0f), V(0.06f, 2, 0.06f), darkSteel, "Flag pole");
            Shapes.Box(root, P(55.6f, 3.6f, 4.0f), V(0.8f, 0.5f, 0.02f), Shapes.Mat(Shapes.Hex("#D9473B"), 0.3f), "Range flag");
            Town.Sign(P(50.4f, 2.3f, 3.2f), 180, "RANGE 2 · LIVE FIRE", "#8C2F27", 4.2f, 0.6f, root);
            foreach (var x in new[] { 48.4f, 52.4f }) Shapes.Box(root, P(x, 1.0f, 3.22f), V(0.1f, 2.0f, 0.1f), darkSteel, "Sign post");
            RangeBench = P(lanes[1], 0, 4.7f);
            var rangeT = Group("Firing line", V(lanes[1], 0, 5.6f));
            var rBox = rangeT.AddComponent<BoxCollider>(); rBox.center = V(0, 0.6f, 0); rBox.size = V(1.8f, 1.2f, 1.2f);
            Station(rangeT, "range", "Lane 2", V(lanes[1], 0, 4.7f), 0);

            // ---------- Guard tower over the back fence ----------
            var tower = Group("Guard tower", V(25.5f, 0, 31.6f));
            foreach (var (x, z) in new[] { (-0.9f, -0.9f), (0.9f, -0.9f), (-0.9f, 0.9f), (0.9f, 0.9f) })
                Shapes.Box(tower.transform, V(x, 2.4f, z), V(0.2f, 4.8f, 0.2f), wood, "Leg");
            Shapes.Box(tower.transform, V(0, 4.8f, 0), V(2.6f, 0.2f, 2.6f), wood, "Deck");
            Shapes.Box(tower.transform, V(0, 5.3f, -1.25f), V(2.6f, 0.8f, 0.1f), wood, "Wall");
            Shapes.Box(tower.transform, V(0, 6.8f, 0), V(3.0f, 0.15f, 3.0f), oliveDark, "Roof");
            foreach (var (x, z) in new[] { (-1.2f, -1.2f), (1.2f, -1.2f), (-1.2f, 1.2f), (1.2f, 1.2f) })
                Shapes.Box(tower.transform, V(x, 6.0f, z), V(0.08f, 1.5f, 0.08f), wood, "Roof post");
            var lamp = Shapes.Cylinder(tower.transform, V(0.8f, 5.9f, -1.3f), V(0.3f, 0.2f, 0.3f), darkSteel, "Searchlight");
            lamp.transform.localRotation = Quaternion.Euler(70, 0, 0);
            for (int i = 0; i < 15; i++) Shapes.Box(tower.transform, V(1.0f, 0.35f + i * 0.32f, -1.36f), V(0.5f, 0.05f, 0.05f), wood, "Ladder rung");
            foreach (float s in new[] { -0.25f, 0.25f }) Shapes.Box(tower.transform, V(1.0f + s, 2.5f, -1.36f), V(0.06f, 5.0f, 0.06f), wood, "Ladder rail");
            var lookout = Rooftops.Add(new Rect(P(25.5f, 0, 31.6f).x - 1.05f, P(25.5f, 0, 31.6f).z - 1.0f, 2.1f, 2.0f), 4.9f, 0.8f); Rooftops.Block(lookout, P(25.5f, 0, 31.6f).x, P(25.5f, 0, 31.6f).z, 0.4f, 0.4f);
            Rooftops.Add(new Rooftops.Climb { A = P(26.5f, 0, 29.92f), B = P(26.5f, 4.8f, 29.92f), Foot = P(26.5f, 0, 29.6f), Land = P(26.45f, 4.9f, 30.75f), Yaw = 0, High = lookout, Owner = tower });
            Block(V(25.5f, 0, 31.6f), 0, V(2.4f, 1, 2.4f));
            Station(tower, "guard", "Guard tower", V(25.5f, 0, 29.9f), 0);
            Person("sentry", "Sentry", "Casual3_Male", 2, 1, 100, 100, V(25.5f, 4.9f, 31.6f), 180, false);
            ArmyKit.Hat(People["sentry"], ArmyKit.Helmet);

            // ---------- Motor pool: the troop truck by the gate ----------
            var truck = Model(new[] { "truck", "truck-flat" }, V(2.4f, 0, 16.6f), 0, V(2.4f, 2.6f, 6.2f));
            ArmyKit.Tint(truck, "#56663F", 0.85f);
            Shapes.Box(root, P(2.4f, 2.3f, 15.6f), V(2.3f, 0.12f, 3.6f), Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.1f), "Canvas top");
            foreach (var (x, z) in new[] { (47.4f, 1.4f), (53.6f, 1.4f) }) Shapes.Box(root, P(x, 0.45f, z), V(2.2f, 0.9f, 0.7f), sand, "Sandbags");
            foreach (var x in new[] { 26.0f, 43.8f }) Shapes.Box(root, P(x, 0.4f, 1.2f), V(0.9f, 0.8f, 0.9f), sand, "Sandbags");
            for (int i = 0; i < 4; i++) Shapes.Cylinder(root, P(44.2f, 0.45f, 14.0f + i * 0.75f), V(0.55f, 0.45f, 0.55f), Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.3f), "Drum");
            BlockRect(43.8f, 13.6f, 44.7f, 16.8f);

            // ---------- Woods and hills all around ----------
            var rng = new System.Random(1776);
            string[] trees = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "CommonTree_3" };
            for (int i = 0; i < 70; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2;
                float x = W / 2 + Mathf.Cos(a) * (W / 2 + 10 + (float)rng.NextDouble() * 22);
                float z = D / 2 + Mathf.Sin(a) * (D / 2 + 9 + (float)rng.NextDouble() * 18);
                if (z < -6) z = D + 10 + (float)rng.NextDouble() * 12;   // keep the front open for the camera
                float h = 7 + (float)rng.NextDouble() * 5;
                Catalog.Spawn(root, new[] { trees[i % trees.Length], "tree-large" }, P(x, 0, z), (float)rng.NextDouble() * 360, V(h * 0.45f, h, h * 0.45f), true, "Tree");
            }
            for (int i = 0; i < 6; i++)
            {
                var hill = Shapes.Ball(root, P(-30 + i * 24, -6, D + 48 + (i % 2) * 10), 1, Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#5E7F48" : "#6A8A52"), 0.05f), "Hill");
                hill.transform.localScale = V(46, 22, 30);
            }

            // ---------- Flood lights for the night ----------
            foreach (var p in new[] { V(4.4f, 0, 16.4f), V(24.0f, 0, 4.0f), V(24.0f, 0, 18.4f), V(44.2f, 0, 18.4f), V(44.2f, 0, 3.2f) })
            {
                Shapes.Cylinder(root, O + p + Vector3.up * 3.2f, V(0.12f, 3.2f, 0.12f), darkSteel, "Light pole");
                var bulb = Shapes.Box(root, O + p + V(0, 6.4f, 0.2f), V(0.6f, 0.25f, 0.3f), Shapes.Glow(Shapes.Hex("#FFF1C9")), "Flood");
                campBulbs.Add(bulb.GetComponent<Renderer>());
                var l = new GameObject("Flood light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p + Vector3.up * 6f;
                l.type = LightType.Point; l.range = 16; l.intensity = 1.6f; l.color = Shapes.Hex("#FFE7B8"); l.shadows = LightShadows.None;
                l.enabled = false;
                campLights.Add(l);
            }
            // Inside lights for the buildings, so night scenes in the barracks aren't pitch black.
            foreach (var p in new[] { V(30, 2.8f, 6.6f), V(39.5f, 2.8f, 7.6f), V(30, 2.8f, 13.9f), V(31, 2.8f, 26.0f), V(38, 2.8f, 26.0f) })
            {
                var l = new GameObject("Room light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.position = O + p;
                l.type = LightType.Point; l.range = 9; l.intensity = 0.9f; l.color = Shapes.Hex("#FFE9C8"); l.shadows = LightShadows.None;
                l.enabled = false;
                campLights.Add(l);
            }
            centerAt = P(26, 0, 15);
            entryAt = P(2.2f, 0, 2.2f);
        }

        /// A camp building: painted walls with windows, a door in the front, roof trusses and lamps.
        /// The roof and the nearest walls step aside when you look from above or outside.
        static readonly Town.Decor CampDecor = new Town.Decor { Wood = "#8A6A45", Front = "#4E5B3A", Accent = "#C9A227", Top = "#C9CBC4", Seat = "#4E5B3A", Leg = "#33383C", Steel = true };

        void Building(Vector3 corner, float w, float d, Material wall, Material trim, string sign, out Rect inside)
        {
            // On whole meters, so you stop where the wall stands, inside and out.
            float right = Mathf.Round(corner.x + w), back = Mathf.Round(corner.z + d); corner.x = Mathf.Floor(corner.x); corner.z = Mathf.Ceil(corner.z - 0.41f); w = right - corner.x; d = back - corner.z;
            Look.Ground(root, new Rect(O.x + corner.x, O.z + corner.z, w, d), 0.03f, Look.Tile("#C9C3B0", "#B5AE98", 0.9f), sign + " floor");
            var c = O + corner;
            float door = Mathf.Floor(w / 2);
            Town.Fit.Look = CampDecor;
            var look = new Town.RoomLook
            {
                Floor = sign == "MESS HALL" ? "tile" : sign.StartsWith("BARRACKS") ? "planks" : "terrazzo", FloorHex = sign == "MESS HALL" ? "#B9B7A4" : sign.StartsWith("BARRACKS") ? "#8E7250" : "#A9AB9C",
                Wall = "plaster", WallHex = "#E6DFCC", Dado = "paint", DadoHex = "#5C6B47", DadoH = 1.15f, Trim = "#3E4A2E", Frame = "#3E4A2E", Ceil = "truss", CeilHex = "#C9CBBE", H = 3.2f, Lamp = "panel", Glow = "#FFF6E2", Power = 0, View = null, Decor = CampDecor,
            };
            var gaps = new List<Town.Gap> { new Town.Gap { Side = 1, At = door, W = 1.6f, Y1 = 2.4f } };
            void Window(int side, float at) => gaps.Add(new Town.Gap { Side = side, At = at, W = 1.3f, Y0 = 1.25f, Y1 = 2.45f, Window = true });
            foreach (var x in new[] { w * 0.2f, w * 0.8f }) Window(1, x);
            for (float z = 1.5f; z < d - 1; z += 2.4f) { Window(2, z); Window(3, z); }
            var skin = Town.Fit.Room(root, c, w, d, look, gaps, Shapes.Glow(Shapes.Hex("#CFE6F2")), Mathf.RoundToInt(corner.x + corner.z));
            Town.Sign(c + V(w / 2, 2.75f, d - 0.05f), 180, sign, "#3E4A2E", Mathf.Min(w - 1, 5.6f), 0.5f, root);
            skin.Outer = Town.Fit.Barrack(skin.transform, w, d, look, gaps, sign, door);
            // Walls on the walking grid, with the door gap in the front.
            int x0 = Mathf.RoundToInt(corner.x), x1 = Mathf.RoundToInt(corner.x + w), z0 = Mathf.RoundToInt(corner.z), z1 = Mathf.RoundToInt(corner.z + d);
            int gap = Mathf.RoundToInt(corner.x + door);
            WallX(z0, x0, x1, gap - 1, gap);
            WallX(z1, x0, x1);
            WallZ(x0, z0, z1);
            WallZ(x1, z0, z1);
            inside = new Rect(c.x, c.z, w, d);
        }

        void CampDaylight(float dark)
        {
            bool on = dark > 0.35f;
            foreach (var l in campLights) if (l != null) l.enabled = on;
            foreach (var r in campBulbs) if (r != null) r.enabled = true;
        }
    }

    /// Army gear built in code: hats (patrol cap, helmet, the drill sergeant's campaign hat,
    /// a beret), a service rifle you hold at the range, and an olive paint job for vehicles.
    public static class ArmyKit
    {
        public const int Cap = 0, Helmet = 1, Campaign = 2, Beret = 3, Police = 4, Swat = 5, Scarf = 6;

        static Transform FindBone(Transform root, string name)
        {
            foreach (var b in root.GetComponentsInChildren<Transform>()) if (b.name == name) return b;
            return null;
        }

        /// Puts a hat on someone. It rides on the head bone, so it moves with every nod.
        public static GameObject Hat(Avatar a, int kind, string cloth = null)
        {
            if (a == null) return null;
            Clear(a);
            // Search the current body only: right after a Rebuild the old body is still a child
            // until the end of the frame, and a hat parented to its head would vanish with it.
            var body = a.Body != null ? a.Body : a.transform;
            var head = FindBone(body, "Head");
            var b = Catalog.LocalBounds(body, a.transform);
            float top = b.max.y;
            var up = a.transform.up; var fwd = a.transform.forward;
            var hat = new GameObject("Army hat").transform;
            hat.SetParent(a.transform, false);
            var centre = head != null ? head.position : a.transform.position + up * (top - 0.3f);
            centre.y = a.transform.position.y + top;
            hat.position = centre - up * 0.06f + fwd * 0.01f;
            hat.rotation = a.transform.rotation;
            // The ones modeled to fit (Tools/blender/guns/headgear.py) start at the head bone. The simple ones shrink to a real head.
            bool fits = head != null && a.Real;
            if (fits && (kind == Helmet || kind == Police || kind == Swat || kind == Scarf))
            {
                var prefab = Resources.Load<GameObject>("Packs/Guns/" + (kind == Police ? "policecap" : kind == Scarf ? "scarf" : "helmet"));
                if (prefab != null)
                {
                    hat.position = head.position; var gear = Object.Instantiate(prefab, hat, false); gear.name = "Gear";
                    foreach (var r in gear.GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) if (mats[i] != null) mats[i] = Arms.Skin(kind == Scarf ? cloth ?? "ScarfSand" : kind == Helmet && mats[i].name.StartsWith("Shell") ? "ShellGreen" : mats[i].name);
                        r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    }
                    hat.SetParent(head, true); return hat.gameObject;
                }
            }
            if (fits) { hat.position = head.position + up * 0.155f + fwd * 0.005f; hat.localScale = Vector3.one * 0.68f; }
            if (kind == Police) kind = Cap; else if (kind == Swat) kind = Helmet;
            var olive = Shapes.Mat(Shapes.Hex("#56663F"), 0.2f);
            switch (kind)
            {
                case Cap:
                    Shapes.Cylinder(hat, new Vector3(0, -0.03f, 0), new Vector3(0.36f, 0.08f, 0.38f), olive, "Cap crown");
                    Shapes.Box(hat, new Vector3(0, -0.09f, 0.19f), new Vector3(0.28f, 0.025f, 0.12f), olive, "Cap brim");
                    break;
                case Helmet:
                    var dome = Shapes.Ball(hat, new Vector3(0, -0.06f, 0), 1, Shapes.Mat(Shapes.Hex("#4E5B3A"), 0.25f), "Helmet");
                    dome.transform.localScale = new Vector3(0.44f, 0.3f, 0.48f);
                    Shapes.Box(hat, new Vector3(0, -0.15f, 0.21f), new Vector3(0.34f, 0.03f, 0.08f), Shapes.Mat(Shapes.Hex("#3E4A2E"), 0.2f), "Helmet rim");
                    break;
                case Campaign:
                    Shapes.Cylinder(hat, new Vector3(0, -0.1f, 0), new Vector3(0.7f, 0.015f, 0.7f), Shapes.Mat(Shapes.Hex("#6E5E3A"), 0.25f), "Brim");
                    Shapes.Cylinder(hat, new Vector3(0, -0.02f, 0), new Vector3(0.34f, 0.08f, 0.34f), Shapes.Mat(Shapes.Hex("#6E5E3A"), 0.25f), "Crown");
                    Shapes.Cylinder(hat, new Vector3(0, -0.085f, 0), new Vector3(0.35f, 0.02f, 0.35f), Shapes.Mat(Shapes.Hex("#2B2A22"), 0.3f), "Band");
                    for (int i = 0; i < 4; i++)
                    {
                        var dent = Shapes.Box(hat, new Vector3(0, 0.06f, 0), new Vector3(0.1f, 0.04f, 0.3f), Shapes.Mat(Shapes.Hex("#5E5032"), 0.25f), "Pinch");
                        dent.transform.localRotation = Quaternion.Euler(0, i * 90, 0);
                        dent.transform.localPosition = Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0.05f, 0.08f);
                    }
                    break;
                case Beret:
                    var beret = Shapes.Ball(hat, new Vector3(-0.04f, -0.04f, 0), 1, Shapes.Mat(Shapes.Hex("#2B2A30"), 0.1f), "Beret");
                    beret.transform.localScale = new Vector3(0.4f, 0.12f, 0.38f);
                    beret.transform.localRotation = Quaternion.Euler(0, 0, -10);
                    Shapes.Box(hat, new Vector3(0.08f, -0.03f, 0.17f), new Vector3(0.05f, 0.06f, 0.01f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f), "Flash");
                    break;
            }
            foreach (var r in hat.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            if (head != null) hat.SetParent(head, true);
            return hat.gameObject;
        }

        public static void Clear(Avatar a)
        {
            if (a == null) return;
            foreach (var t in a.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name == "Army hat" || t.name == "Service rifle")) Object.Destroy(t.gameObject);
        }

        /// A service rifle held at the shoulder (pairs with the Aim gesture).
        public static GameObject Rifle(Avatar a)
        {
            var r = new GameObject("Service rifle").transform;
            r.SetParent(a.transform, false);
            r.localPosition = new Vector3(0.1f, 1.3f, 0.34f);
            var black = Shapes.Mat(Shapes.Hex("#26282C"), 0.5f);
            var olive = Shapes.Mat(Shapes.Hex("#56663F"), 0.3f);
            Shapes.Box(r, new Vector3(0, 0, 0), new Vector3(0.06f, 0.09f, 0.42f), black, "Receiver");
            Shapes.Box(r, new Vector3(0, -0.01f, 0.36f), new Vector3(0.07f, 0.08f, 0.3f), olive, "Handguard");
            Shapes.Cylinder(r, new Vector3(0, 0.0f, 0.66f), new Vector3(0.025f, 0.16f, 0.025f), black, "Barrel").transform.localRotation = Quaternion.Euler(90, 0, 0);
            Shapes.Box(r, new Vector3(0, -0.02f, -0.3f), new Vector3(0.06f, 0.11f, 0.24f), olive, "Stock");
            Shapes.Box(r, new Vector3(0, -0.11f, 0.06f), new Vector3(0.05f, 0.16f, 0.07f), black, "Magazine").transform.localRotation = Quaternion.Euler(12, 0, 0);
            Shapes.Box(r, new Vector3(0, 0.07f, 0.02f), new Vector3(0.04f, 0.05f, 0.12f), black, "Sight");
            return r.gameObject;
        }

        /// Shades a vehicle model toward a color (olive drab for the troop truck).
        public static void Tint(GameObject go, string hex, float amount)
        {
            if (go == null) return;
            var c = Shapes.Hex(hex);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var col = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : mats[i].color;
                    float lum = col.r * 0.3f + col.g * 0.59f + col.b * 0.11f;
                    if (lum < 0.12f) continue;   // keep tires and glass dark
                    Shapes.SetColor(mats[i], Color.Lerp(col, c * (0.6f + lum * 0.6f), amount));
                }
                r.materials = mats;
            }
        }
    }

    /// Drill moves for soldiers that aren't you: push-ups, jumping jacks, turning on command
    /// and marching in step. The hands come from the Gesture on the same person.
    public class Drill : MonoBehaviour
    {
        public enum Move { None, Attention, Salute, Rest, Pushups, Jacks, March }
        public Move Now { get; private set; }
        Avatar look; Gesture hands;
        float t, seed;
        Vector3 home; float homeYaw;
        Vector3 marchTo; float marchLeft;

        void Awake() { look = GetComponent<Avatar>(); hands = GetComponent<Gesture>(); seed = Random.value * 0.4f; }

        public void Set(Move m, Vector3? to = null)
        {
            if (look == null) Awake();
            Now = m; t = 0;
            if (look != null && look.Body != null) { look.Body.localRotation = Quaternion.identity; look.Body.localPosition = Vector3.zero; }
            if (m == Move.March) { home = transform.position; homeYaw = transform.eulerAngles.y; marchTo = to ?? transform.position; marchLeft = to.HasValue ? 99 : 1.4f; if (look != null) look.Play("walk", false, true); }
            else if (look != null) look.Play("idle", false, true);
            if (hands != null)
                hands.Set(m == Move.Attention || m == Move.March ? Gesture.Kind.Attention : m == Move.Salute ? Gesture.Kind.Salute : m == Move.Rest ? Gesture.Kind.Rest : m == Move.Pushups ? Gesture.Kind.Pushup : m == Move.Jacks ? Gesture.Kind.Jacks : Gesture.Kind.None);
        }

        public void Turn(float degrees) => transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + degrees, 0);

        void Update()
        {
            if (look == null || look.Body == null) return;
            t += Time.deltaTime;
            switch (Now)
            {
                case Move.Pushups:
                {
                    // Lean forward from the feet into a plank and pump up and down.
                    float k = Mathf.Clamp01(t * 3);
                    float bob = 0.5f + 0.5f * Mathf.Sin((t + seed) * 5.2f);
                    look.Body.localRotation = Quaternion.Euler(Mathf.Lerp(0, 66 + bob * 12, k), 0, 0);
                    break;
                }
                case Move.Jacks:
                {
                    float hop = Mathf.Abs(Mathf.Sin((t + seed) * 3.5f));
                    look.Body.localPosition = new Vector3(0, hop * 0.12f, 0);
                    break;
                }
                case Move.March:
                {
                    // Marching in place unless sent somewhere.
                    marchLeft -= Time.deltaTime;
                    var to = marchTo - transform.position; to.y = 0;
                    if (to.magnitude < 0.1f) { if (marchLeft <= 0) Set(Move.Attention); break; }
                    transform.position += to.normalized * Mathf.Min(to.magnitude, Time.deltaTime * 1.4f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), Time.deltaTime * 6);
                    break;
                }
            }
        }
    }
}
