using UnityEngine;

namespace PocketPet
{
    /// What's on every floor of Halden Tower and The Vantage. Things get ids here; Life gives
    /// them their actions (LifeTower.TowerActs).
    public partial class Workplace
    {
        static readonly string[] Bodies = { "Suit_Male", "Suit_Female", "Casual2_Female", "Casual3_Male", "Casual_Male", "Casual2_Male", "Casual3_Female", "Worker_Female", "Casual_Bald", "OldClassy_Female" };

        static readonly System.Collections.Generic.Dictionary<Material, Material> matte = new System.Collections.Generic.Dictionary<Material, Material>();
        // Tower floors are seen from high up with the sun behind, so glossy tile turns into a white blowout. Matte them.
        void FloorMat(Material m)
        {
            if (!matte.TryGetValue(m, out var flat))
            {
                flat = new Material(m) { name = m.name + " matte" };
                if (flat.HasProperty("_Smoothness")) flat.SetFloat("_Smoothness", Mathf.Min(flat.GetFloat("_Smoothness"), 0.25f));
                if (flat.HasProperty("_Glossiness")) flat.SetFloat("_Glossiness", Mathf.Min(flat.GetFloat("_Glossiness"), 0.25f));
                if (flat.HasProperty("_SpecularHighlights")) flat.SetFloat("_SpecularHighlights", 0);
                flat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                if (flat.HasProperty("_EnvironmentReflections")) flat.SetFloat("_EnvironmentReflections", 0);
                flat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                matte[m] = flat;
            }
            Look.Ground(root, new Rect(O.x, O.z, TowerW, PlateD), 0.0f, flat, "Floor");
        }

        // ================= HALDEN TOWER =================

        void HaldenFloor(int f, RealtySave r)
        {
            switch (f)
            {
                case 1: HaldenLobby(r); return;
                case 2: MailRoom(r); return;
                case 8: FoodCourt(r); return;
                case 12: Gym(); return;
                case 16: Conference(); return;
                case 18: SecurityOps(r); return;
                case 21: ServerRoom(r); return;
                case 22: TradingFloor(); return;
                case 23: BoilerRoom(r); return;
                case 24: Executive(r); return;
                case 25: Helipad(); return;
            }
            var lease = r.leases.Find(l => l.floor == f);
            if (lease == null) VacantOffice(f, (r.staged & (1 << f)) != 0);
            else if (lease.front) FrontOffice();
            else TenantOffice(f, lease.co);
        }

        void HaldenLobby(RealtySave r)
        {
            FloorMat(Surf.Get("marble", "#A0978A"));
            var brass = Shapes.Mat(Shapes.Hex("#C9A227"), 0.8f);
            // Front doors: a revolving door in the glass front.
            var doors = Group("Front doors", V(14, 0, 0.1f));
            for (int i = 0; i < 16; i++) if (i % 8 > 1) { float a = i * 22.5f * Mathf.Deg2Rad; Shapes.Box(doors.transform, V(Mathf.Cos(a) * 1.2f, 1.3f, Mathf.Sin(a) * 1.2f), V(0.02f, 2.5f, 0.47f), DoorGlass(), "Drum").transform.localRotation = Quaternion.Euler(0, -i * 22.5f, 0); }
            // A brass ring on top (open, so you can still see who's in the door from above).
            for (int i = 0; i < 12; i++)
            {
                float an = i * 30 * Mathf.Deg2Rad;
                Shapes.Box(doors.transform, V(Mathf.Cos(an) * 1.22f, 2.62f, Mathf.Sin(an) * 1.22f), V(0.16f, 0.1f, 0.66f), brass, "Ring").transform.localRotation = Quaternion.Euler(0, -i * 30, 0);
            }
            for (int i = 0; i < 2; i++) Shapes.Box(doors.transform, V(0, 1.3f, 0), V(2.3f, 2.5f, 0.04f), DoorGlass(), "Wing").transform.rotation = Quaternion.Euler(0, 45 + i * 90, 0);
            foreach (var x in new[] { -6f, -3.2f, 3.2f, 6f }) Shapes.Box(root, P(14 + x, 1.6f, 0.02f), V(0.12f, 3.2f, 0.12f), brass, "Mullion");
            Exit = MakeThing(doors, "exit", "Front doors to Summit Street", V(14, 0, 1.5f), 180);
            Rug(V(14, 0.01f, 2.2f), V(3.2f, 0.01f, 2.0f), "#3A3F4C");

            // Reception with Marcus behind it, and the turnstiles.
            for (int i = -1; i <= 1; i++) Put(new[] { "kitchenBar" }, V(14 + i * 1.05f, 0, 6.4f), 180, V(1.05f, 1.05f, 0.7f));
            Shapes.Box(root, P(14, 1.08f, 6.4f), V(3.4f, 0.05f, 0.85f), Shapes.Mat(Shapes.Hex("#2E3442"), 0.8f), "Marble top");
            Put(new[] { "computerScreen" }, V(13.4f, 1.1f, 6.5f), 0, V(0.5f, 0.35f, 0.12f), false);
            Label(V(14, 2.4f, 8.6f), 180, "HALDEN TOWER", "#1B2133", 4.4f, 0.6f);
            Shapes.Box(root, P(14, 1.0f, 8.75f), V(6, 2.0f, 0.2f), Look.Wood("#6B4A33", 1), "Feature wall");
            BlockRect(11, 8.6f, 17, 8.9f);
            var marcus = Person("guard", "Marcus", "Suit_Male", 4, 2, 0, 3, V(14.6f, 0, 7.3f), 180, false);
            marcus.gameObject.AddComponent<Gesture>().Set(Gesture.Kind.Arms, null, true);
            Folk.Add(marcus);
            MakeThing(marcus.gameObject, "guard", "Marcus · security", V(14.6f, 0, 5.4f), 0);
            foreach (var x in new[] { 9.0f, 10.4f, 17.6f, 19.0f })
            {
                Put(new[] { "turnstile" }, V(x, 0, 10.2f), 180, V(0.26f, 1.0f, 1.2f), false);
            }

            // Directory, coffee bar, lounges.
            var dir = Spot("directory", "Tenant directory", V(21.5f, 0, 13.5f), V(1.6f, 2.2f, 0.3f), V(21.5f, 0, 12.4f), 0, V(21.5f, 1.4f, 13.4f));
            Shapes.Box(dir.transform, V(0, 1.2f, 0), V(1.6f, 2.0f, 0.12f), Shapes.Mat(Shapes.Hex("#1B2133"), 0.6f), "Board");
            for (int i = 0; i < 9; i++) Shapes.Box(dir.transform, V(0, 0.55f + i * 0.17f, -0.07f), V(1.3f, 0.06f, 0.01f), Shapes.Glow(Shapes.Hex(i % 3 == 0 ? "#C9A227" : "#DDE6F2")), "Line");
            BlockRect(20.6f, 13.3f, 22.4f, 13.7f);

            Put(new[] { "kitchenBar" }, V(4.0f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenBar" }, V(5.05f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenCoffeeMachine" }, V(4.2f, 1.05f, 14.75f), 0, V(0.4f, 0.45f, 0.35f), false);
            Model(new[] { "cup-coffee" }, V(5.1f, 1.05f, 14.5f), 0, V(0.1f, 0.14f, 0.1f), false);
            Stander("barista", "Casual2_Female", 3, V(4.5f, 0, 15.6f), 180, Gesture.Kind.Pour, P(4.3f, 1.15f, 14.7f));
            Coffee = Spot("coffee", "Summit Coffee", V(4.5f, 0, 14.6f), V(2.2f, 1.2f, 0.8f), V(4.5f, 0, 13.4f), 0, V(4.5f, 1.1f, 14.4f));
            Label(V(4.5f, 2.3f, 15.2f), 180, "SUMMIT COFFEE", "#6B4A33", 2.4f, 0.4f);

            Lounge(V(4.5f, 0, 6.5f), 90, "loungeDesignSofa");
            Lounge(V(23.5f, 0, 6.5f), 270, "loungeDesignSofa");
            Sitter("visitor1", "Suit_Female", 5, V(4.3f, 0, 6.0f), 90, Gesture.Kind.Text);
            Sitter("visitor2", "Casual3_Male", 2, V(23.7f, 0, 7.0f), 270, Gesture.Kind.Clipboard);
            Stander("courier", "Worker_Female", 7, V(10.5f, 0, 4.2f), 30, Gesture.Kind.Box);
            foreach (var at in new[] { V(1.2f, 0, 1.2f), V(26.8f, 0, 1.2f), V(1.2f, 0, 16.6f), V(26.8f, 0, 16.6f) }) Plant(at, 1.6f);
        }

        void MailRoom(RealtySave r)
        {
            FloorMat(Look.Concrete(0.5f));
            var yellow = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.4f);
            // Shelving with parcels.
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 3; i++)
                {
                    var at = V(18.5f + i * 2.6f, 0, 3.0f + row * 3.2f);
                    Put(new[] { "bookcaseOpen", "bookcaseClosedWide" }, at, 180, V(2.2f, 2.0f, 0.6f));
                    for (int b = 0; b < 4; b++)
                        Model(new[] { b % 2 == 0 ? "cardboardBoxClosed" : "cardboardBoxOpen" }, at + V(-0.7f + b * 0.45f, 0.75f + (b % 2) * 0.6f, 0), b * 20, V(0.4f, 0.3f, 0.4f), false);
                }
            // The sorting table.
            Put(new[] { "table" }, V(9, 0, 6), 0, V(3.2f, 0.85f, 1.2f));
            for (int b = 0; b < 6; b++) Model(new[] { "cardboardBoxClosed", "box" }, V(7.8f + b * 0.45f, 0.85f, 6 + (b % 2) * 0.3f), b * 33, V(0.34f, 0.26f, 0.34f), false);
            Stander("sorter", "Worker_Female", 4, V(9.6f, 0, 7.2f), 180, Gesture.Kind.Box, P(9.6f, 1.0f, 6.2f));
            Spot("packages", "Sorting table", V(9, 0, 6), V(3.2f, 1.2f, 1.2f), V(8.2f, 0, 4.8f), 0, V(8.4f, 0.95f, 5.9f));
            // Freight lift with a yellow cage and a rolling cart.
            var cage = Group("Freight lift", V(2.6f, 0, 14.6f));
            Shapes.Box(cage.transform, V(0, 0.03f, 0), V(3.4f, 0.06f, 3.2f), Shapes.Mat(Shapes.Hex("#4A4F5C"), 0.6f), "Platform");
            foreach (var (x, z) in new[] { (-1.6f, -1.5f), (1.6f, -1.5f), (-1.6f, 1.5f), (1.6f, 1.5f) }) Shapes.Box(cage.transform, V(x, 1.4f, z), V(0.12f, 2.8f, 0.12f), yellow, "Post");
            Shapes.Box(cage.transform, V(0, 2.8f, 0), V(3.4f, 0.12f, 3.2f), yellow, "Top");
            Shapes.Box(cage.transform, V(0, 0.08f, -1.6f), V(3.2f, 0.04f, 0.15f), yellow, "Edge stripe");
            Model(new[] { "cardboardBoxClosed" }, V(2.2f, 0.06f, 15.0f), 10, V(0.6f, 0.5f, 0.6f), false);
            Model(new[] { "cardboardBoxClosed" }, V(2.9f, 0.06f, 15.2f), 40, V(0.5f, 0.4f, 0.5f), false);
            BlockRect(0.9f, 13, 4.3f, 16.2f);
            Spot("freight", "Freight lift", V(2.6f, 0, 14.6f), V(3.4f, 2.8f, 3.2f), V(2.6f, 0, 12.4f), 0, V(2.6f, 1.2f, 13.0f));
            Label(V(2.6f, 3.2f, 16.3f), 180, "FREIGHT", "#3A3F4C", 1.8f, 0.4f);
            // Mail lockers on the left wall.
            for (int i = 0; i < 9; i++) Put(new[] { "locker" }, V(0.35f, 0, 2.8f + i * 0.5f), 90, V(0.49f, 2.0f, 0.5f), false);
            BlockRect(0, 2.6f, 0.6f, 7.8f);
            Stander("mailguy", "Casual_Male", 6, V(5.2f, 0, 3.2f), 300, Gesture.Kind.Clipboard);
        }

        public static readonly (string name, string color)[] Stalls = { ("Noodle Bar", "#D9443A"), ("Taco Spot", "#E0A32E"), ("Green Bowl", "#5BAA6E") };

        void FoodCourt(RealtySave r)
        {
            FloorMat(Surf.Get("terrazzo", "#A69D8E"));
            for (int i = 0; i < Stalls.Length; i++)
            {
                float x = 3 + i * 4.2f;
                var col = Shapes.Mat(Shapes.Hex(Stalls[i].color), 0.4f);
                Put(new[] { "kitchenBar" }, V(x - 0.55f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
                Put(new[] { "kitchenBar" }, V(x + 0.55f, 0, 14.6f), 180, V(1.05f, 1.05f, 0.7f));
                Shapes.Box(root, P(x, 2.6f, 15.3f), V(3.4f, 0.6f, 0.15f), col, "Stall header");
                Label(V(x, 2.6f, 15.2f), 180, Stalls[i].name, Stalls[i].color, 3.0f, 0.5f);
                Put(new[] { "kitchenStove" }, V(x, 0, 16.9f), 180, V(1.0f, 0.95f, 0.8f));
                Stander("cook" + i, i == 1 ? "Chef_Female" : Bodies[(i * 3) % Bodies.Length], 2 + i, V(x, 0, 15.8f), 180, Gesture.Kind.Pour, P(x, 1.15f, 14.6f));
                Model(new[] { i == 0 ? "bowl-cereal" : i == 1 ? "sandwich" : "bowl-cereal" }, V(x, 1.05f, 14.5f), 0, V(0.25f, 0.1f, 0.25f), false);
                Spot("stall" + i, Stalls[i].name, V(x, 0, 14.6f), V(2.2f, 1.2f, 0.8f), V(x, 0, 13.3f), 0, V(x, 1.1f, 14.3f));
            }
            // Tables with people eating and chatting.
            int n = 0;
            foreach (var (x, z) in new[] { (4f, 4f), (9f, 4f), (19f, 4f), (24f, 4f), (19f, 9.5f), (24f, 9.5f), (4f, 9.5f) })
            {
                Put(new[] { "tableRound", "table" }, V(x, 0, z), 0, V(1.1f, 0.75f, 1.1f));
                Put(new[] { "chair" }, V(x - 0.85f, 0, z), 90, V(0.5f, 0.9f, 0.5f), false);
                Put(new[] { "chair" }, V(x + 0.85f, 0, z), 270, V(0.5f, 0.9f, 0.5f), false);
                Model(new[] { n % 3 == 0 ? "pizza-box" : n % 3 == 1 ? "sandwich" : "cup-coffee" }, V(x, 0.75f, z), n * 40, V(0.25f, 0.12f, 0.25f), false);
                if (n % 4 != 3) Sitter("eater" + n, Bodies[(n * 7) % Bodies.Length], n, V(x - 0.85f, 0, z), 90, n % 2 == 0 ? Gesture.Kind.Sip : Gesture.Kind.Talk);
                if (n % 2 == 0) Sitter("eater" + n + "b", Bodies[(n * 5 + 3) % Bodies.Length], n + 4, V(x + 0.85f, 0, z), 270, Gesture.Kind.Talk);
                n++;
            }
            var office = Spot("courtoffice", "Food court office", V(25.6f, 0, 15.2f), V(2.4f, 2.4f, 0.3f), V(25.0f, 0, 13.6f), 0, V(25.6f, 1.2f, 15.0f));
            Shapes.Box(office.transform, V(0, 1.1f, 0), V(1.1f, 2.2f, 0.1f), Look.Wood("#8C6646", 1), "Door");
            Label(V(25.6f, 2.5f, 15.1f), 180, "MANAGEMENT", "#3A3F4C", 2.0f, 0.35f);
            foreach (var at in new[] { V(14, 0, 1.2f), V(1.2f, 0, 1.2f), V(26.8f, 0, 1.2f) }) Plant(at);
        }

        void Gym()
        {
            FloorMat(Look.Carpet("#2E3340"));
            // Treadmills facing the window.
            for (int i = 0; i < 4; i++)
            {
                float x = 3 + i * 2.2f;
                var t = Group("Treadmill", V(x, 0, 15.6f));
                Town.Fit.Make(t.transform, "treadmill", V(0, i == 0 ? -0.17f : 0, 0), 0, V(0.9f, 1.5f, 1.9f), i);
                if (i != 0) BlockRect(x - 0.45f, 14.7f, x + 0.45f, 16.6f);
                if (i == 1 || i == 3)
                {
                    var runner = Person("runner" + i, "Runner", Bodies[i + 2], i, i + 1, i + 3, i, V(x, 0.18f, 15.4f), 0, false);
                    runner.Play("run", false, true);
                    Folk.Add(runner);
                }
                if (i == 0) Spot("treadmill", "Treadmill", V(x, 0, 15.6f), V(0.9f, 1.4f, 1.9f), V(x, 0, 15.3f), 0);
            }
            // Free weights: a rack, a bench and mirrors on the left wall.
            Put(new[] { "mirrorWall" }, V(0.03f, 0.35f, 6), 90, V(7, 2.2f, 0.03f), false);
            var rack = Group("Dumbbell rack", V(1.4f, 0, 6));
            for (int i = 0; i < 2; i++) Put(new[] { "dumbbells" }, V(1.4f, 0, 5 + i * 2), 90, V(1.95f, 1.0f, 0.65f), false);
            BlockRect(1, 3.9f, 1.8f, 8.1f);
            var weights = Spot("weights", "Free weights", V(1.4f, 0, 6), V(0.8f, 1.2f, 4), V(3.0f, 0, 6), 270);
            Put(new[] { "benchPress" }, V(6, 0, 4), 0, V(1.9f, 1.3f, 1.6f), false);
            Put(new[] { "benchPress" }, V(8.6f, 0, 4), 0, V(1.9f, 1.3f, 1.6f), false);
            for (int i = 0; i < 6; i++) Put(new[] { "yogaMat" }, V(17.2f + i % 3 * 2.6f, 0.02f, 4.4f + i / 3 * 2.6f), 0, V(0.7f, 0, 1.8f), false);
            Put(new[] { "punchBag" }, V(11.4f, 0, 4.4f), 180, V(0.42f, 3.6f, 0.42f), false);
            Put(new[] { "waterCooler" }, V(11.0f, 0, 16.9f), 180, V(0.34f, 1.25f, 0.34f));
            Stander("lifter", "Casual3_Male", 3, V(3.0f, 0, 8.6f), 270, Gesture.Kind.Lift);
            Look.Ground(root, new Rect(O.x + 15.4f, O.z + 2.8f, 9.2f, 6.4f), 0.012f, Surf.Get("planks", "#A98058"), "Class floor");
            Stander("trainer", "Casual2_Female", 5, V(19.0f, 0, 6.4f), 200, Gesture.Kind.Talk);
            Stander("client", "Casual2_Male", 8, V(19.4f, 0, 5.2f), 20, Gesture.Kind.Arms);
            Spot("trainer", "Trainer", V(19.0f, 0, 6.4f), V(0.8f, 1.8f, 0.8f), V(18.0f, 0, 6.0f), 80);
            Label(V(22, 2.6f, 17.3f), 180, "HALDEN FITNESS", "#2E3340", 3.4f, 0.5f);
        }

        void Conference()
        {
            FloorMat(Look.Carpet("#3B3F55"));
            // The long boardroom table with people around it.
            for (int i = 0; i < 4; i++) Put(new[] { "tableGlass", "table" }, V(9.4f + i * 1.8f, 0, 6.5f), 0, V(1.8f, 0.76f, 1.4f));
            int n = 0;
            for (int i = 0; i < 4; i++)
                foreach (var side in new[] { -1, 1 })
                {
                    float x = 9.4f + i * 1.8f, z = 6.5f + side * 1.05f;
                    Put(new[] { "chairModernCushion", "chairDesk" }, V(x, 0, z), side < 0 ? 0 : 180, V(0.55f, 0.95f, 0.55f), false);
                    Model(new[] { "laptop" }, V(x, 0.76f, 6.5f + side * 0.35f), side < 0 ? 0 : 180, V(0.34f, 0.24f, 0.26f), false);
                    if (n++ % 3 != 2) Sitter("exec" + n, Bodies[n % 2 == 0 ? 0 : 1], n, V(x, 0, z), side < 0 ? 0 : 180, n % 4 == 0 ? Gesture.Kind.Write : Gesture.Kind.Type, P(x, 0.82f, 6.5f + side * 0.35f));
                }
            Spot("boardtable", "Boardroom table", V(12, 0, 6.5f), V(7.2f, 0.9f, 1.4f), V(15.4f, 0, 4.2f), 0);
            // A stage with a podium and a big glowing screen.
            Shapes.Box(root, P(22.5f, 0.12f, 9), V(7, 0.24f, 8), Look.Wood("#4A3326", 2), "Stage");
            Put(new[] { "videoWall" }, V(27.7f, 0.85f, 9), 270, V(5.4f, 2.4f, 0.08f), false);
            var podium = Group("Podium", V(23.6f, 0.24f, 9));
            Shapes.Box(podium.transform, V(0, 0.55f, 0), V(0.6f, 1.1f, 0.5f), Look.Wood("#6B4A33", 1), "Podium");
            Shapes.Cylinder(podium.transform, V(-0.1f, 1.25f, 0), V(0.02f, 0.15f, 0.02f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.8f), "Mic");
            BlockRect(19, 5, 26, 13);
            var pt = MakeThing(podium, "podium", "Podium", V(18.4f, 0, 9), 270);
            pt.Touch = P(23.5f, 1.3f, 9);
            // Rows of audience chairs.
            for (int i = 0; i < 6; i++) Put(new[] { "chairRounded", "chair" }, V(3 + i * 1.0f, 0, 14.5f), 180, V(0.5f, 0.85f, 0.5f), false);
            Sitter("guest1", "OldClassy_Female", 2, V(4, 0, 14.5f), 180, Gesture.Kind.Clipboard);
            Sitter("guest2", "Suit_Male", 7, V(6, 0, 14.5f), 180, Gesture.Kind.Text);
            Label(V(5.5f, 2.5f, 17.3f), 180, "SUMMIT CONFERENCE CENTER", "#3B3F55", 4.8f, 0.45f);
            foreach (var at in new[] { V(1.2f, 0, 1.2f), V(26.8f, 0, 1.2f) }) Plant(at, 1.6f);
        }

        void SecurityOps(RealtySave r)
        {
            FloorMat(Look.Carpet("#22262F"));
            // The monitor wall.
            Shapes.Box(root, P(7.6f, 1.6f, 17.7f), V(8.6f, 3.2f, 0.2f), Shapes.Mat(Shapes.Hex("#15181F"), 0.5f), "Monitor wall");
            Put(new[] { "cctvWall" }, V(7.6f, 0.5f, 17.6f), 180, V(8.2f, 2.5f, 0.06f), false);
            BlockRect(3.2f, 17.3f, 12, 18);
            for (int i = 0; i < 3; i++) Desk(V(4.6f + i * 3.0f, 0, 14.4f), 0, 30 + i, i != 1, "computerScreen", true);
            Spot("monitors", "Camera wall", V(7.6f, 0, 17.4f), V(8.6f, 2.8f, 0.4f), V(9.0f, 0, 15.9f), 0, V(9, 1.2f, 17.2f));
            // Ops desk with a radio and keys.
            Put(new[] { "desk" }, V(22, 0, 8), 90, V(1.6f, 0.76f, 0.8f));
            Put(new[] { "chairDesk" }, V(22.9f, 0, 8), 270, V(0.6f, 1.0f, 0.6f), false);
            Model(new[] { "radio" }, V(21.9f, 0.76f, 7.5f), 270, V(0.3f, 0.2f, 0.15f), false);
            Put(new[] { "computerScreen" }, V(21.7f, 0.76f, 8.3f), 90, V(0.6f, 0.4f, 0.16f), false);
            var ops = Spot("ops", "Building ops desk", V(22, 0, 8), V(1.6f, 1.0f, 0.8f), V(23.0f, 0, 8), 270, V(22.2f, 0.85f, 8));
            ops.Seat = P(22.9f, 0, 8); ops.SeatYaw = 270; ops.SeatHeight = 0.48f;
            // Key cabinet and a locked armory cage.
            Shapes.Box(root, P(27.7f, 1.3f, 4), V(0.3f, 1.4f, 1.2f), Shapes.Mat(Shapes.Hex("#4A4F5C"), 0.7f), "Key cabinet");
            for (int i = 0; i < 12; i++) Shapes.Box(root, P(27.53f, 0.9f + (i / 4) * 0.3f, 3.6f + (i % 4) * 0.27f), V(0.02f, 0.08f, 0.05f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f), "Key");
            Stander("supervisor", "Suit_Female", 9, V(12.2f, 0, 12.2f), 20, Gesture.Kind.Clipboard);
            Label(V(22, 2.6f, 17.3f), 180, "SECURITY OPERATIONS", "#22262F", 3.8f, 0.45f);
        }

        void ServerRoom(RealtySave r)
        {
            FloorMat(Look.Tile("#C9CED8", "#9AA3B2", 1.2f));
            var rackMat = Shapes.Mat(Shapes.Hex("#15181F"), 0.6f);
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 7; i++)
                {
                    float x = 3 + i * 1.0f + (i > 3 ? 8 : 0), z = 3.5f + row * 3.6f;
                    var rk = Group("Rack", V(x, 0, z));
                    Shapes.Box(rk.transform, V(0, 1.1f, 0), V(0.9f, 2.2f, 1.1f), rackMat, "Rack");
                    Town.Fit.Make(rk.transform, "serverRack", V(0, 0, 0), 0, V(0.92f, 2.22f, 1.12f), i + row);
                }
            BlockRect(2.4f, 2.8f, 6.6f, 4.2f); BlockRect(2.4f, 6.4f, 6.6f, 7.8f); BlockRect(2.4f, 10.0f, 6.6f, 11.4f);
            BlockRect(14.4f, 2.8f, 17.6f, 4.2f); BlockRect(14.4f, 6.4f, 17.6f, 7.8f); BlockRect(14.4f, 10.0f, 17.6f, 11.4f);
            Spot("racks", "Server racks", V(16, 0, 7.1f), V(3.2f, 2.2f, 1.1f), V(16, 0, 5.4f), 0, V(16, 1.2f, 6.5f));
            // Mining rigs glowing on the right, if you've set them up.
            if (r.mining)
                for (int i = 0; i < 6; i++)
                {
                    var rig = Group("Mining rig", V(22 + (i % 3) * 1.6f, 0, 4 + (i / 3) * 3));
                    Shapes.Box(rig.transform, V(0, 0.5f, 0), V(1.2f, 1.0f, 0.6f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.6f), "Frame");
                    for (int g = 0; g < 4; g++) Shapes.Box(rig.transform, V(-0.42f + g * 0.28f, 0.75f, 0), V(0.18f, 0.4f, 0.5f), Shapes.Glow(Shapes.Hex(g % 2 == 0 ? "#8E6CDE" : "#2EC5FF")), "GPU");
                    BlockRect(21.4f + (i % 3) * 1.6f, 3.7f + (i / 3) * 3, 22.6f + (i % 3) * 1.6f, 4.3f + (i / 3) * 3);
                }
            // The network closet where the tenants' lines come in.
            var closet = Spot("tap", "Network patch panel", V(1.0f, 0, 15.6f), V(1.2f, 2.2f, 0.6f), V(2.4f, 0, 15.6f), 270, V(1.2f, 1.3f, 15.6f));
            Shapes.Box(closet.transform, V(0, 1.1f, 0), V(0.5f, 2.2f, 1.2f), rackMat, "Panel");
            for (int l = 0; l < 24; l++) Shapes.Box(closet.transform, V(0.26f, 0.8f + (l / 6) * 0.25f, -0.45f + (l % 6) * 0.18f), V(0.01f, 0.05f, 0.05f), Shapes.Glow(Shapes.Hex(l % 5 == 0 ? "#FFB25A" : "#3DDC97")), "Port");
            BlockRect(0.5f, 14.9f, 1.5f, 16.3f);
            Stander("sysadmin", "Casual_Bald", 3, V(10.6f, 0, 9.0f), 90, Gesture.Kind.Type, P(11.4f, 1.1f, 9.0f));
            Label(V(22, 2.6f, 17.3f), 180, "DATA CENTER · AUTHORIZED ONLY", "#15181F", 4.6f, 0.45f);
        }

        void TradingFloor()
        {
            FloorMat(Look.Carpet("#1F2733"));
            // The ticker board on the back wall.
            Shapes.Box(root, P(6, 2.4f, 17.5f), V(11, 1.4f, 0.12f), Shapes.Mat(Shapes.Hex("#0B0E14"), 0.4f), "Ticker board");
            for (int i = 0; i < 14; i++)
                Shapes.Box(root, P(1.2f + i * 0.72f, 2.4f + ((i % 3) - 1) * 0.35f, 17.42f), V(0.55f, 0.18f, 0.02f), Shapes.Glow(Shapes.Hex(i % 3 == 1 ? "#FF5A5A" : "#3DDC97")), "Quote");
            BlockRect(0.5f, 17.3f, 11.5f, 18);
            int n = 0;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 5; i++)
                {
                    if (row == 0 && i == 4) continue;
                    var at = V(3 + i * 2.3f + (i > 1 ? 9 : 0), 0, 4 + row * 3.4f);
                    if (at.x > 26) continue;
                    Desk(at, 0, 50 + n, n % 3 != 1, "computerScreen", true);
                    n++;
                }
            // Your terminal: front row, by the window.
            var mine = V(21.3f, 0, 4);
            // Your own desk: a wide black desk with a wall of glowing quote screens and a gold edge, so you can find it.
            Shapes.Box(root, O + mine + V(0, 0.73f, 0), V(1.9f, 0.06f, 0.85f), Shapes.Mat(Shapes.Hex("#15181F"), 0.7f), "Your desk top");
            Shapes.Box(root, O + mine + V(0, 0.36f, 0.3f), V(1.8f, 0.7f, 0.08f), Shapes.Mat(Shapes.Hex("#15181F"), 0.5f), "Your desk front");
            foreach (var dx in new[] { -0.88f, 0.88f }) Shapes.Box(root, O + mine + V(dx, 0.36f, 0), V(0.06f, 0.72f, 0.8f), Shapes.Mat(Shapes.Hex("#15181F"), 0.5f), "Your desk leg");
            Shapes.Box(root, O + mine + V(0, 0.765f, -0.42f), V(1.9f, 0.03f, 0.03f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.85f), "Gold edge");
            for (int i = 0; i < 3; i++)
            {
                var sc = Group("Screen", mine + V(-0.62f + i * 0.62f, 0.76f, 0.22f));
                sc.transform.localRotation = Quaternion.Euler(0, (i - 1) * 14, 0);
                Shapes.Box(sc.transform, V(0, 0.38f, 0), V(0.6f, 0.38f, 0.04f), Shapes.Mat(Shapes.Hex("#0B0E14"), 0.6f), "Bezel");
                Shapes.Box(sc.transform, V(0, 0.38f, -0.025f), V(0.54f, 0.32f, 0.01f), Shapes.Glow(Shapes.Hex(i == 1 ? "#1E3A2E" : "#16243A")), "Glow");
                for (int k = 0; k < 4; k++) Shapes.Box(sc.transform, V(-0.18f + k * 0.12f, 0.3f + ((k + i) % 3) * 0.05f, -0.032f), V(0.08f, 0.03f + ((k * 7 + i) % 4) * 0.03f, 0.005f), Shapes.Glow(Shapes.Hex((k + i) % 3 == 0 ? "#FF5A5A" : "#3DDC97")), "Bar");
                Shapes.Box(sc.transform, V(0, 0.09f, 0.02f), V(0.05f, 0.18f, 0.05f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.6f), "Stand");
            }
            Put(new[] { "computerKeyboard" }, mine + V(0, 0.77f, -0.15f), 180, V(0.45f, 0.03f, 0.15f), false);
            Put(new[] { "chairDesk", "chair" }, mine + V(0, 0, -0.75f), 0, V(0.6f, 1.0f, 0.6f), false);
            Label(V(21.3f, 1.95f, 4.5f), 180, "YOUR DESK · TRADE HERE", "#C9A227", 2.2f, 0.32f);
            BlockRect(20.3f, 3.6f, 22.3f, 4.45f);
            var term = Spot("terminal", "Your trading terminal", mine, V(1.4f, 1.0f, 0.8f), mine + V(0, 0, -0.75f), 0, mine + V(0, 0.82f, -0.12f));
            term.Seat = P(mine.x, 0, mine.z - 0.75f); term.SeatYaw = 0; term.SeatHeight = 0.48f;
            Label(V(20, 2.6f, 17.3f), 180, "SUMMIT TRADING", "#1F2733", 3.2f, 0.5f);
            Stander("floorboss", "Suit_Male", 11, V(9.2f, 0, 12.6f), 160, Gesture.Kind.Call);
        }

        void BoilerRoom(RealtySave r)
        {
            FloorMat(Look.Carpet("#4A4038"));
            var board = Spot("callboard", "Sales board", V(4, 0, 17.4f), V(5, 2.2f, 0.2f), V(4, 0, 15.8f), 0, V(4, 1.4f, 17.2f));
            Town.Fit.Make(board.transform, "whiteboard", V(0, 0.5f, 0), 0, V(5, 1.8f, 0.08f));
            for (int i = 0; i < 6; i++) Shapes.Box(board.transform, V(-1.8f + i * 0.7f, 0.8f + (i % 3) * 0.25f + i * 0.12f, -0.05f), V(0.45f, 0.08f + i * 0.1f, 0.01f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#D9443A" : "#2D6CDF"), 0.3f), "Bar");
            BlockRect(1.4f, 17.2f, 6.6f, 18);
            // Cubicle rows of callers; you hire them one at a time.
            int filled = Mathf.Clamp(r.callers, 0, 6);
            for (int i = 0; i < 8; i++)
            {
                var at = V(3 + (i % 4) * 3.0f + (i % 4 > 1 ? 9 : 0), 0, 4 + (i / 4) * 5.0f);
                Wall(at.x - 1.4f, at.z + 0.6f, at.x + 1.4f, at.z + 0.7f, Shapes.Mat(Shapes.Hex("#8A7E70"), 0.2f), 1.3f);
                var a = Desk(at, 0, 70 + i, false);
                if (i < filled)
                {
                    var caller = Person("caller" + i, "Caller", Bodies[(i * 3 + 1) % Bodies.Length], i, i + 2, i + 4, i, at + V(0, 0, -0.75f), 0, true);
                    caller.gameObject.AddComponent<Gesture>().Set(i % 2 == 0 ? Gesture.Kind.Call : Gesture.Kind.Text, null, true);
                    Folk.Add(caller);
                }
            }
            var mine = V(22.0f, 0, 14.0f);
            Desk(mine, 0, 99, false);
            var phones = Spot("phones", "Your phone desk", mine, V(1.4f, 1.0f, 0.8f), mine + V(0, 0, -0.75f), 0, mine + V(0, 0.82f, -0.12f));
            phones.Seat = P(mine.x, 0, mine.z - 0.75f); phones.SeatYaw = 0; phones.SeatHeight = 0.48f;
            Label(V(22, 2.6f, 17.3f), 180, "APEX CAPITAL PARTNERS", "#4A4038", 4.0f, 0.45f);
        }

        void Executive(RealtySave r)
        {
            FloorMat(Look.Wood("#7A5A3E", 2));
            // Your corner office (right half), Dana's desk outside it.
            Glass(V(17.0f, 1.3f, 9), V(0.05f, 2.6f, 9));
            BlockRect(16.9f, 4.5f, 17.1f, 13.5f);
            var desk = V(23.5f, 0, 9);
            Put(new[] { "deskCorner", "desk" }, desk, 90, V(2.2f, 0.78f, 1.1f));
            Put(new[] { "chairDesk" }, desk + V(1.0f, 0, 0), 270, V(0.7f, 1.15f, 0.7f), false);
            Put(new[] { "laptop" }, desk + V(-0.1f, 0.78f, 0.2f), 90, V(0.36f, 0.25f, 0.28f), false);
            Model(new[] { "cup-coffee" }, desk + V(-0.2f, 0.78f, -0.6f), 0, V(0.1f, 0.14f, 0.1f), false);
            var ed = Spot("execdesk", "Your desk", desk, V(2.2f, 1.0f, 1.1f), desk + V(1.0f, 0, 0), 270, desk + V(0.1f, 0.85f, 0.15f));
            ed.Seat = P(desk.x + 1.0f, 0, desk.z); ed.SeatYaw = 270; ed.SeatHeight = 0.48f;
            // Wall safe behind a painting.
            var safe = Spot("safe", "Wall safe", V(27.7f, 1.2f, 14.5f), V(0.3f, 0.9f, 0.9f), V(26.8f, 0, 14.5f), 90, V(27.55f, 1.3f, 14.5f));
            Shapes.Box(safe.transform, V(0, 0.45f, 0), V(0.12f, 0.8f, 0.8f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.85f), "Safe door");
            Shapes.Cylinder(safe.transform, V(-0.07f, 0.45f, 0), V(0.18f, 0.02f, 0.18f), Shapes.Mat(Shapes.Hex("#C9A227"), 0.9f), "Dial").transform.rotation = Quaternion.Euler(0, 0, 90);
            Lounge(V(21, 0, 3.6f), 0, "loungeSofaLong");
            var bar = Spot("barcart", "Bar cart", V(26.8f, 0, 3.0f), V(0.9f, 0.9f, 0.5f), V(26.0f, 0, 3.0f), 90, V(26.8f, 0.95f, 3.0f));
            Shapes.Box(bar.transform, V(0, 0.45f, 0), V(0.5f, 0.9f, 0.9f), Look.Wood("#4A3326", 1), "Cart");
            for (int i = 0; i < 4; i++) Model(new[] { "soda-bottle" }, V(26.8f, 0.9f, 2.7f + i * 0.2f), 0, V(0.08f, 0.3f, 0.08f), false);
            BlockRect(26.4f, 2.4f, 27.2f, 3.6f);
            Rug(V(22.5f, 0.01f, 9), V(6, 0.01f, 7), "#2E3442");
            // Dana, your assistant.
            Put(new[] { "desk" }, V(12, 0, 6), 90, V(1.4f, 0.76f, 0.75f));
            Put(new[] { "computerScreen" }, V(11.8f, 0.76f, 6), 90, V(0.6f, 0.4f, 0.16f), false);
            var dana = Person("dana", "Dana", "Suit_Female", 2, 5, 6, 2, V(12.75f, 0, 6), 270, true);
            dana.gameObject.AddComponent<Gesture>().Set(Gesture.Kind.Type, P(12.1f, 0.82f, 6), true);
            Folk.Add(dana);
            MakeThing(dana.gameObject, "dana", "Dana · your assistant", V(13.9f, 0, 6), 270);
            Lounge(V(4, 0, 8), 90, "loungeDesignSofa");
            Label(V(6, 2.6f, 17.3f), 180, "EXECUTIVE SUITE", "#2E3442", 3.4f, 0.5f);
            foreach (var at in new[] { V(16.3f, 0, 1.2f), V(1.2f, 0, 1.2f), V(26.8f, 0, 16.8f) }) Plant(at, 1.7f);
        }

        void Helipad()
        {
            FloorMat(Shapes.Mat(Shapes.Hex("#4A4F5C"), 0.25f));
            // The pad: a circle with an H.
            Shapes.Cylinder(root, P(9, 0.02f, 8.5f), V(12, 0.02f, 12), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.3f), "Pad");
            Shapes.Cylinder(root, P(9, 0.03f, 8.5f), V(11.2f, 0.01f, 11.2f), Shapes.Glow(Shapes.Hex("#F2C14E")), "Pad ring");
            Shapes.Cylinder(root, P(9, 0.035f, 8.5f), V(10.8f, 0.012f, 10.8f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.3f), "Pad inner");
            Shapes.Box(root, P(9, 0.05f, 8.5f), V(3.2f, 0.01f, 0.6f), Shapes.Mat(Color.white, 0.3f), "H bar");
            Shapes.Box(root, P(7.6f, 0.05f, 8.5f), V(0.6f, 0.01f, 3.6f), Shapes.Mat(Color.white, 0.3f), "H left");
            Shapes.Box(root, P(10.4f, 0.05f, 8.5f), V(0.6f, 0.01f, 3.6f), Shapes.Mat(Color.white, 0.3f), "H right");
            // A helicopter on the pad.
            var heli = Group("Helicopter", V(9, 0, 8.5f));
            heli.transform.rotation = Quaternion.Euler(0, 60, 0);
            var paint = Shapes.Mat(Shapes.Hex("#1B2133"), 0.75f);
            var cabin = Shapes.Ball(heli.transform, V(0, 1.4f, 0.4f), 1, paint, "Cabin");
            cabin.transform.localScale = V(1.7f, 1.6f, 3.0f);
            var canopy = Shapes.Ball(heli.transform, V(0, 1.55f, 1.25f), 1, TowerGlass(), "Canopy");
            canopy.transform.localScale = V(1.5f, 1.2f, 1.6f);
            Shapes.Box(heli.transform, V(0, 1.6f, -2.6f), V(0.35f, 0.35f, 3.6f), paint, "Tail boom");
            Shapes.Box(heli.transform, V(0, 2.1f, -4.3f), V(0.12f, 1.1f, 0.7f), paint, "Fin");
            foreach (var x in new[] { -0.8f, 0.8f }) Shapes.Box(heli.transform, V(x, 0.15f, 0.3f), V(0.1f, 0.1f, 3.0f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.8f), "Skid");
            Shapes.Cylinder(heli.transform, V(0, 2.35f, 0.3f), V(0.25f, 0.18f, 0.25f), paint, "Mast");
            for (int i = 0; i < 4; i++) Shapes.Box(heli.transform, V(0, 2.55f, 0.3f), V(0.25f, 0.04f, 9.0f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.6f), "Blade").transform.localRotation = Quaternion.Euler(0, 45 * i, 0);
            BlockRect(7.2f, 5.6f, 11.2f, 11.6f);
            var ht = MakeThing(heli, "heli", "Helicopter", V(12.2f, 0, 6.2f), 300);
            ht.Touch = P(10, 1.4f, 7.6f);
            // Rooftop plant and a viewing spot at the front edge.
            for (int i = 0; i < 3; i++) Put(new[] { "acUnit" }, V(20 + i * 2.6f, 0, 14.6f), 180, V(2.2f, 1.6f, 2.0f), false);
            BlockRect(18.8f, 13.4f, 27, 15.8f);
            Spot("view", "Roof edge", V(21, 0, 0.4f), V(6, 1.2f, 0.5f), V(21, 0, 1.3f), 180);
            Stander("pilot", "Suit_Male", 13, V(12.6f, 0, 9.6f), 240, Gesture.Kind.Clipboard);
        }

        // ---------- Tenant floors ----------

        /// Palette and layout by kind of company.
        static readonly (string floor, string wall, string accent, int layout)[] Styles =
        {
            ("#5A4636", "#EFE7DC", "#6B3E26", 1),   // law: private offices + bullpen
            ("#C9CED8", "#F4F6F8", "#4F7CC7", 0),   // tech: open plan + beanbags
            ("#2E3442", "#E9ECF2", "#1F4E79", 1),   // finance
            ("#E6D9C8", "#FFFFFF", "#E0A32E", 0),   // agency
            ("#DCE7EA", "#FFFFFF", "#3FA8A0", 2),   // medical billing: cubicles
            ("#1A1D24", "#2A2F3A", "#8E6CDE", 0),   // crypto
            ("#D8D2C4", "#F7F5F0", "#5B6478", 0),   // architects
            ("#9AA3B2", "#E9ECF2", "#C8732B", 2),   // logistics
            ("#B8BEC9", "#F4F6F8", "#355C7D", 2),   // cubicles
        };

        void TenantOffice(int f, int co)
        {
            var c = Life.Companies[Mathf.Clamp(co, 0, Life.Companies.Length - 1)];
            var st = Styles[c.style];
            FloorMat(Look.Carpet(st.floor));
            var accent = Shapes.Mat(Shapes.Hex(c.color), 0.4f);
            int seed = co * 31 + f * 7;
            // Reception by the elevator: a desk, the logo on the back wall.
            Shapes.Box(root, P(7, 1.9f, PlateD - 0.25f), V(6.4f, 1.3f, 0.1f), Look.Paint(st.wall), "Logo wall");
            Shapes.Box(root, P(7, 1.9f, PlateD - 0.31f), V(5.8f, 0.9f, 0.02f), accent, "Logo band");
            Label(V(7, 1.9f, PlateD - 0.34f), 180, c.name, c.color, 5.2f, 0.7f);
            Put(new[] { "kitchenBar" }, V(18.0f, 0, 15.0f), 270, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenBar" }, V(18.0f, 0, 16.05f), 270, V(1.05f, 1.05f, 0.7f));
            Stander("receptionist", Bodies[(seed + 1) % Bodies.Length], seed, V(19.0f, 0, 15.5f), 270, Gesture.Kind.Type, P(18.1f, 1.1f, 15.5f));
            Spot("tenant", c.name + " reception", V(18.0f, 0, 15.5f), V(0.8f, 1.2f, 2.0f), V(16.9f, 0, 15.5f), 90, V(17.8f, 1.1f, 15.5f));
            Plant(V(10.6f, 0, 16.6f));
            // The manager's office in the front-left corner.
            Wall(0.2f, 6.0f, 6.2f, 6.12f, TowerGlass(), 2.6f);
            Wall(6.2f, 0.2f, 6.32f, 4.6f, TowerGlass(), 2.6f);
            Desk(V(3.0f, 0, 2.6f), 180, seed + 3, false, "laptop");
            var boss = Sitter("manager", st.layout == 1 ? "Suit_Male" : Bodies[(seed + 5) % Bodies.Length], seed + 5, V(3.0f, 0, 3.35f), 180, Gesture.Kind.Call);
            MakeThing(boss.gameObject, "manager", "The manager at " + c.name, V(3.0f, 0, 5.2f), 180);
            Put(new[] { "bookcaseClosedWide", "bookcaseOpen" }, V(0.5f, 0, 2.6f), 90, V(1.8f, 1.8f, 0.5f));

            switch (st.layout)
            {
                case 0:   // open plan: long benches of desks
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 5; i++)
                            Desk(V(9.5f + i * 3.4f, 0, 3.2f + row * 4.0f), row == 0 ? 0 : 180, seed + row * 10 + i, (seed + i + row) % 4 != 0);
                    Lounge(V(24.5f, 0, 13.8f), 270, "loungeDesignSofa");
                    Sitter("chill", Bodies[(seed + 7) % Bodies.Length], seed + 7, V(24.7f, 0, 13.4f), 270, Gesture.Kind.Text);
                    Put(new[] { "tableRound" }, V(5, 0, 12), 0, V(1.2f, 0.75f, 1.2f));
                    Stander("standup1", Bodies[(seed + 2) % Bodies.Length], seed + 2, V(4.2f, 0, 12.6f), 120, Gesture.Kind.Talk);
                    Stander("standup2", Bodies[(seed + 4) % Bodies.Length], seed + 4, V(5.8f, 0, 12.6f), 240, Gesture.Kind.Sip);
                    break;
                case 1:   // private offices along the right, a bullpen in the middle
                    for (int i = 0; i < 3; i++)
                    {
                        float z = 0.5f + i * 3.5f;
                        Wall(22.2f, z, 22.32f, z + 0.9f, TowerGlass(), 2.6f); Wall(22.2f, z + 2.0f, 22.32f, z + 3.5f, TowerGlass(), 2.6f);
                        Wall(22.2f, z + 3.5f, 27.8f, z + 3.5f, Look.Paint(st.wall), 2.6f);
                        Desk(V(25.2f, 0, z + 1.6f), 270, seed + 20 + i, i != 1, "laptop");
                    }
                    for (int i = 0; i < 4; i++) Desk(V(9.5f + i * 3.0f, 0, 3.5f), 0, seed + 30 + i, i != 2);
                    for (int i = 0; i < 4; i++) Desk(V(9.5f + i * 3.0f, 0, 7.5f), 180, seed + 40 + i, i % 2 == 0);
                    Put(new[] { "tableGlass" }, V(5, 0, 11.5f), 0, V(2.4f, 0.76f, 1.2f));
                    Sitter("meet1", "Suit_Female", seed + 8, V(4.0f, 0, 10.7f), 0, Gesture.Kind.Write, P(4.0f, 0.82f, 11.3f));
                    Sitter("meet2", "Suit_Male", seed + 9, V(6.0f, 0, 12.3f), 180, Gesture.Kind.Talk);
                    break;
                default:   // cubicles
                    var cube = Shapes.Mat(Shapes.Hex("#8A93A3"), 0.2f);
                    for (int row = 0; row < 2; row++)
                        for (int i = 0; i < 6; i++)
                        {
                            var at = V(8.5f + i * 2.9f, 0, 2.8f + row * 4.6f);
                            Wall(at.x - 1.35f, at.z + 0.55f, at.x + 1.35f, at.z + 0.65f, cube, 1.3f);
                            Wall(at.x + 1.35f, at.z - 1.2f, at.x + 1.45f, at.z + 0.6f, cube, 1.3f);
                            Desk(at, 0, seed + row * 6 + i, (seed + i * 3 + row) % 5 != 0);
                        }
                    Put(new[] { "kitchenFridge" }, V(4.4f, 0, 16.9f), 180, V(0.8f, 1.8f, 0.7f));
                    Stander("watercooler", Bodies[(seed + 3) % Bodies.Length], seed + 3, V(5.4f, 0, 15.4f), 160, Gesture.Kind.Sip);
                    break;
            }
            if (c.style == 5) for (int i = 0; i < 3; i++) Shapes.Box(root, P(1 + i * 2.4f, 2.6f, 17.6f), V(2.0f, 0.9f, 0.05f), Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#3DDC97" : "#8E6CDE")), "Chart screen");
            foreach (var at in new[] { V(27, 0, 1.2f), V(8.2f, 0, 16.8f) }) Plant(at);
        }

        void VacantOffice(int f, bool staged)
        {
            FloorMat(Look.Concrete(0.6f));
            var tape = Shapes.Mat(Shapes.Hex("#F2C14E"), 0.3f);
            if (staged)
            {
                FloorMat(Look.Carpet("#9AA3B2"));
                for (int i = 0; i < 3; i++) Desk(V(8 + i * 5, 0, 5), 0, f + i, false, "laptop");
                Lounge(V(22, 0, 12), 270, "loungeDesignSofa");
                foreach (var at in new[] { V(3, 0, 3), V(25, 0, 3), V(3, 0, 15) }) Plant(at, 1.5f);
                Label(V(7, 2.0f, PlateD - 0.34f), 180, "AVAILABLE · FLOOR " + f, "#3A3F4C", 4.2f, 0.6f);
            }
            else
            {
                Put(new[] { "construction-cone", "cone" }, V(6, 0, 4), 0, V(0.4f, 0.6f, 0.4f), false);
                Put(new[] { "construction-cone", "cone" }, V(22, 0, 11), 0, V(0.4f, 0.6f, 0.4f), false);
                Put(new[] { "construction-barrier" }, V(9, 0, 12), 30, V(1.6f, 0.9f, 0.4f));
                for (int i = 0; i < 5; i++) Model(new[] { "cardboardBoxClosed" }, V(24 + (i % 2) * 0.6f, (i / 2) * 0.5f, 5 + (i % 3) * 0.5f), i * 17, V(0.6f, 0.5f, 0.6f), false);
                Shapes.Box(root, P(14, 0.02f, 6), V(10, 0.01f, 0.1f), tape, "Tape");
                Label(V(7, 2.0f, PlateD - 0.34f), 180, "FOR LEASE · FLOOR " + f, "#C8732B", 4.2f, 0.6f);
            }
            Spot("vacant", "Floor " + f + " (vacant)", V(14, 0, 9), V(6, 0.4f, 4), V(14, 0, 11.4f), 180);
        }

        void FrontOffice()
        {
            FloorMat(Look.Carpet("#3B3F48"));
            Label(V(7, 1.9f, PlateD - 0.34f), 180, "PINNACLE HOLDINGS", "#2E3442", 4.6f, 0.6f);
            // One bored employee, empty desks and a cash-counting machine in the back.
            for (int i = 0; i < 4; i++) Desk(V(8 + i * 3.4f, 0, 4.2f), 0, 140 + i, i == 1);
            var counter = Spot("counter", "Back office", V(24, 0, 9), V(1.6f, 1.0f, 0.8f), V(24, 0, 7.8f), 0, V(24, 0.95f, 8.9f));
            Put(new[] { "desk" }, V(24, 0, 9), 180, V(1.6f, 0.76f, 0.8f));
            Shapes.Box(root, P(24, 0.9f, 9.1f), V(0.45f, 0.28f, 0.35f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.6f), "Money counter");
            for (int i = 0; i < 5; i++) Shapes.Box(root, P(23.4f + (i % 2) * 0.2f, 0.8f + (i / 2) * 0.06f, 8.8f), V(0.16f, 0.05f, 0.07f), Shapes.Mat(Shapes.Hex("#6FAF6A"), 0.3f), "Cash stack");
            Plant(V(3, 0, 3));
        }

        // ================= THE VANTAGE =================

        void VantageFloor(int f, RealtySave r)
        {
            switch (f)
            {
                case 1: VantageLobby(); return;
                case 2: PoolSpa(); return;
                case 3: Laundry(r); return;
                case 23: SkyLounge(r); return;
                case 24: Penthouse(); return;
                case 25: RoofPool(); return;
            }
            UnitFloor(f, r);
        }

        void VantageLobby()
        {
            FloorMat(Surf.Get("marble", "#AC9E88"));
            var gold = Shapes.Mat(Shapes.Hex("#C9A227"), 0.85f);
            var doors = Group("Front doors", V(14, 0, 0.1f));
            foreach (var x in new[] { -0.7f, 0.7f }) Shapes.Box(doors.transform, V(x, 1.35f, 0), V(1.3f, 2.7f, 0.06f), TowerGlass(), "Door");
            Shapes.Box(doors.transform, V(0, 2.8f, 0), V(3.2f, 0.2f, 0.2f), gold, "Header");
            Exit = MakeThing(doors, "exit", "Front doors to Summit Street", V(14, 0, 1.5f), 180);
            Rug(V(14, 0.01f, 4.5f), V(4, 0.01f, 6), "#7A5C2E");
            // Concierge desk with Celeste.
            Shapes.Box(root, P(21, 0.52f, 9), V(0.9f, 1.04f, 3.4f), Look.Wood("#5A3E2B", 1), "Concierge desk");
            Shapes.Box(root, P(21, 1.08f, 9), V(1.1f, 0.06f, 3.6f), Shapes.Mat(Shapes.Hex("#F3EFE8"), 0.55f), "Marble top");
            Shapes.Box(root, P(20.54f, 0.55f, 9), V(0.02f, 0.5f, 3.0f), gold, "Brass band");
            Shapes.Box(root, P(21.15f, 1.3f, 9.6f), V(0.05f, 0.36f, 0.55f), Shapes.Mat(Shapes.Hex("#1B1F27"), 0.6f), "Desk screen");
            BlockRect(20.5f, 7.2f, 21.5f, 10.8f);
            var celeste = Person("concierge", "Celeste", "Suit_Female", 1, 4, 6, 2, V(22.0f, 0, 9), 270, false);
            celeste.gameObject.AddComponent<Gesture>().Set(Gesture.Kind.Type, P(21.1f, 1.1f, 9), true);
            Folk.Add(celeste);
            MakeThing(celeste.gameObject, "concierge", "Celeste · concierge", V(19.6f, 0, 9), 90);
            Label(V(21, 2.4f, 10.4f), 180, "CONCIERGE", "#7A5C2E", 2.2f, 0.4f);
            // The mailroom wall.
            var mail = Spot("mailboxes", "Mailboxes", V(3.5f, 0, 17.4f), V(5, 2.2f, 0.4f), V(3.5f, 0, 16.0f), 0, V(3.5f, 1.3f, 17.2f));
            Town.Fit.Make(mail.transform, "mailWall", V(0, 0, 0.45f), 0, V(5, 2.1f, 0.4f));
            BlockRect(1, 17.2f, 6, 18);
            Lounge(V(5, 0, 7), 90, "loungeDesignSofa");
            Sitter("resident1", "OldClassy_Female", 3, V(4.8f, 0, 6.6f), 90, Gesture.Kind.Text);
            Stander("resident2", "Casual2_Male", 6, V(9.4f, 0, 12.2f), 200, Gesture.Kind.Carry);
            // A round marble centerpiece with a big arrangement of flowers.
            Shapes.Cylinder(root, P(14, 0.4f, 9.4f), V(1.8f, 0.4f, 1.8f), Shapes.Mat(Shapes.Hex("#F3EFE8"), 0.5f), "Centerpiece table");
            Put(new[] { "bouquet" }, V(14, 0.8f, 9.4f), 180, V(1.2f, 1.25f, 1.2f), false);
            BlockRect(13.1f, 8.5f, 14.9f, 10.3f);
            foreach (var at in new[] { V(1.2f, 0, 1.2f), V(26.8f, 0, 1.2f), V(26.8f, 0, 16.6f) }) Plant(at, 1.6f);
        }

        void PoolSpa()
        {
            FloorMat(Look.Tile("#E9F1F2", "#CBDDE0", 0.5f));
            var rim = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f);
            // Lap pool.
            Shapes.Box(root, P(9, 0.25f, 6), V(14, 0.5f, 7), rim, "Pool rim");
            Shapes.Box(root, P(9, 0.47f, 6), V(13.2f, 0.06f, 6.2f), TowerWater(), "Pool water");
            for (int i = 1; i < 4; i++) Shapes.Box(root, P(9, 0.505f, 2.9f + i * 1.55f), V(13, 0.02f, 0.06f), Shapes.Mat(Shapes.Hex("#E0533F"), 0.4f), "Lane rope");
            BlockRect(2, 2.5f, 16, 9.5f);
            var pool = Spot("pool", "Lap pool", V(9, 0, 6), V(14, 0.6f, 7), V(9, 0, 10.2f), 180);
            pool.Seat = P(9, 0, 6.8f); pool.SeatYaw = 90; pool.SeatHeight = 0.42f;
            var swimmer = Person("swimmer", "Swimmer", "Casual3_Female", 2, 3, 4, 2, V(6, 0.36f, 4.4f), 90, false);
            swimmer.Play("idle"); swimmer.transform.rotation = Quaternion.Euler(-80, 90, 0);
            Folk.Add(swimmer);
            // Hot tub.
            Shapes.Cylinder(root, P(22, 0.35f, 5), V(3.2f, 0.35f, 3.2f), rim, "Hot tub");
            Shapes.Cylinder(root, P(22, 0.66f, 5), V(2.8f, 0.03f, 2.8f), TowerWater(), "Tub water");
            BlockRect(20.4f, 3.4f, 23.6f, 6.6f);
            var tub = Spot("hottub", "Hot tub", V(22, 0, 5), V(3.2f, 0.7f, 3.2f), V(22, 0, 7.3f), 180);
            tub.Seat = P(22, 0, 5.8f); tub.SeatYaw = 180; tub.SeatHeight = 0.25f;
            Sitter("soaker", "Casual2_Male", 4, V(21.2f, 0, 4.4f), 45, Gesture.Kind.None, null, 0.25f);
            // Loungers along the window, a small gym corner.
            for (int i = 0; i < 4; i++) Put(new[] { "loungeChairRelax", "loungeChair" }, V(3 + i * 2.6f, 0, 12.5f), 180, V(0.8f, 0.8f, 1.8f));
            Sitter("sunbather", "OldClassy_Female", 8, V(5.6f, 0, 12.6f), 180, Gesture.Kind.Text);
            var rack = Group("Weights", V(25.5f, 0, 12));
            Town.Fit.Make(rack.transform, "dumbbells", V(0, 0, 0), 90, V(3, 1.0f, 0.65f));
            BlockRect(25.1f, 10.4f, 25.9f, 13.6f);
            Spot("weights", "Free weights", V(25.5f, 0, 12), V(0.8f, 1.2f, 3), V(24.0f, 0, 12), 90);
            Label(V(9, 2.6f, 17.3f), 180, "THE VANTAGE SPA", "#3FA8A0", 3.4f, 0.5f);
        }

        void Laundry(RealtySave r)
        {
            FloorMat(Look.Tile("#E6E8EC", "#C9CED8", 0.6f));
            for (int i = 0; i < 6; i++)
            {
                Put(new[] { i % 2 == 0 ? "washer" : "dryer", "washer" }, V(2 + i * 1.0f, 0, 17.3f), 180, V(0.85f, 1.0f, 0.75f));
            }
            BlockRect(1.4f, 16.8f, 7.6f, 18);
            Spot("laundry", "Laundry room", V(4.5f, 0, 17.3f), V(6, 1.2f, 0.8f), V(4.5f, 0, 15.9f), 0, V(4.5f, 0.9f, 17.0f));
            Stander("folder", "Casual3_Female", 5, V(6.4f, 0, 14.4f), 200, Gesture.Kind.Box);
            Put(new[] { "table" }, V(6.0f, 0, 13.4f), 0, V(2, 0.8f, 0.9f));
            // Storage cages: chain-link boxes with stuff in them.
            var mesh = Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.7f);
            for (int i = 0; i < 5; i++)
            {
                float x = 9 + i * 3.1f;
                foreach (var dx in new[] { 0f, 2.8f }) Shapes.Box(root, P(x + dx, 1.2f, 3.5f), V(0.06f, 2.4f, 5), mesh, "Cage side");
                Shapes.Box(root, P(x + 1.4f, 1.2f, 6.0f), V(2.8f, 2.4f, 0.04f), mesh, "Cage front");
                for (int b = 0; b < 3; b++) Model(new[] { "cardboardBoxClosed" }, V(x + 0.6f + b * 0.7f, 0, 2 + (b % 2) * 0.8f), b * 30, V(0.6f, 0.5f, 0.6f), false);
                BlockRect(x, 1, x + 2.85f, 6.1f);
            }
            Spot("cages", "Storage cages", V(18, 0, 6.1f), V(18, 2.4f, 0.3f), V(18, 0, 7.4f), 180, V(18, 1.2f, 6.2f));
            Label(V(4.5f, 2.4f, 17.6f), 180, "LAUNDRY", "#3A3F4C", 2.2f, 0.4f);
        }

        /// Four apartments around a hallway: A and B at the back, C and D at the front.
        void UnitFloor(int f, RealtySave r)
        {
            FloorMat(Look.Carpet("#7A6E62"));
            var wall = Look.Paint("#EDE6DA");
            // Hallway runner.
            Rug(V(14, 0.01f, 9), V(26, 0.01f, 2.4f), "#5A4A3C");
            Rug(V(14, 0.01f, 13.5f), V(3.4f, 0.01f, 5), "#5A4A3C");
            // Walls with door gaps (low, so you can see in).
            const float h = 1.15f;
            Wall(0.1f, 7.45f, 6.6f, 7.55f, wall, h); Wall(7.6f, 7.45f, 20.6f, 7.55f, wall, h); Wall(21.6f, 7.45f, 27.9f, 7.55f, wall, h);
            Wall(0.1f, 11.45f, 5.6f, 11.55f, wall, h); Wall(6.6f, 11.45f, 11.6f, 11.55f, wall, h);
            Wall(20, 11.45f, 21.6f, 11.55f, wall, h); Wall(22.6f, 11.45f, 27.9f, 11.55f, wall, h);
            Wall(11.45f, 11.5f, 11.55f, 17.6f, wall, h); Wall(19.95f, 11.5f, 20.05f, 17.6f, wall, h);   // the elevators and the fire stairs share the landing
            Wall(14.45f, 0.1f, 14.55f, 7.5f, wall, h);
            // Inside they go up to the ceiling, with a header and casing round each door.
            var trim = Look.Paint("#F6F1E6"); float H = Skin.H;
            void Up(float x0, float z0, float x1, float z1) => UpperWall(P((x0 + x1) / 2, (h + H) / 2, (z0 + z1) / 2), V(Mathf.Max(0.12f, x1 - x0), H - h, Mathf.Max(0.12f, z1 - z0)), wall);
            Up(0.1f, 7.5f, 6.6f, 7.5f); Up(7.6f, 7.5f, 20.6f, 7.5f); Up(21.6f, 7.5f, 27.9f, 7.5f); Up(0.1f, 11.5f, 5.6f, 11.5f); Up(6.6f, 11.5f, 11.6f, 11.5f); Up(20, 11.5f, 21.6f, 11.5f); Up(22.6f, 11.5f, 27.9f, 11.5f); Up(11.5f, 11.5f, 11.5f, 17.9f); Up(20, 11.5f, 20, 17.9f); Up(14.5f, 0.1f, 14.5f, 7.5f);
            foreach (var (x, z) in new[] { (6.1f, 11.5f), (22.1f, 11.5f), (7.1f, 7.5f), (21.1f, 7.5f) })
            {
                UpperWall(P(x, (2.15f + H) / 2, z), V(1.0f, H - 2.15f, 0.12f), wall); UpperWall(P(x, 2.17f, z), V(1.2f, 0.12f, 0.18f), trim); foreach (int e in new[] { -1, 1 }) UpperWall(P(x + e * 0.5f, 1.08f, z), V(0.1f, 2.15f, 0.18f), trim);
            }
            foreach (var r0 in new[] { new Rect(0, 0, 14.5f, 7.5f), new Rect(14.5f, 0, 13.5f, 7.5f), new Rect(0, 7.5f, 28, 4), new Rect(0, 11.5f, 11.5f, 6.5f), new Rect(11.5f, 11.5f, 8.5f, 6.5f), new Rect(20, 11.5f, 8, 6.5f) }) rooms.Add(new Rect(O.x + r0.x, O.z + r0.y, r0.width, r0.height));
            // Door frames.
            foreach (var (x, z) in new[] { (6.1f, 11.5f), (22.1f, 11.5f), (7.1f, 7.5f), (21.1f, 7.5f) })
                Shapes.Box(root, P(x, 0.012f, z), V(1.0f, 0.02f, 0.2f), Look.Wood("#6B4A33", 1), "Threshold");
            for (int s = 0; s < 4; s++)
            {
                var u = r.units.Find(x => x.floor == f && x.slot == s);
                int kind = u?.kind ?? 0;
                Rect area = s == 0 ? Rect.MinMaxRect(0.4f, 11.8f, 11.2f, 17.6f) : s == 1 ? Rect.MinMaxRect(20.3f, 11.8f, 27.6f, 17.6f) : s == 2 ? Rect.MinMaxRect(0.4f, 0.4f, 14.2f, 7.2f) : Rect.MinMaxRect(14.8f, 0.4f, 27.6f, 7.2f);
                bool north = s < 2;
                float doorX = s == 0 ? 6.1f : s == 1 ? 22.1f : s == 2 ? 7.1f : 21.1f;
                float doorZ = north ? 11.5f : 7.5f;
                Apartment(f, s, kind, area, north, u, wall);
                string code = f + "ABCD"[s].ToString();
                var t = Spot("unit" + s, "Unit " + code, V(doorX, 0, doorZ), V(1.0f, 2.2f, 0.4f), V(doorX, 0, north ? 10.4f : 8.6f), north ? 0 : 180, V(doorX, 1.2f, doorZ));
                Units.Add(t);
                Label(V(doorX + 0.85f, 1.55f, doorZ + (north ? -0.08f : 0.08f)), north ? 180 : 0, code, "#7A5C2E", 0.5f, 0.28f);
            }
            Plant(V(1.2f, 0, 9));
            Plant(V(26.8f, 0, 9));
        }

        void Apartment(int f, int s, int kind, Rect a, bool north, AptUnit u, Material wall)
        {
            var c = new Vector3(a.center.x, 0, a.center.y);
            float back = north ? a.yMax - 0.6f : a.yMin + 0.6f;
            float faceIn = north ? 180 : 0;   // furniture against the outer wall faces the hallway side
            int seed = f * 4 + s;
            switch (kind)
            {
                case 0:   // vacant
                    Model(new[] { "cardboardBoxOpen" }, c + V(-1, 0, 0), 20, V(0.6f, 0.5f, 0.6f), false);
                    Shapes.Box(root, O + c + V(1.2f, 1.0f, 0), V(0.05f, 0.6f, 0.9f), Shapes.Mat(Shapes.Hex("#C8732B"), 0.3f), "For lease sign");
                    break;
                case 1:   // someone lives here
                    Put(new[] { "bedDouble" }, V(a.xMin + 1.4f, 0, back + (north ? -0.6f : 0.6f)), faceIn, V(1.7f, 0.9f, 2.1f));
                    Put(new[] { "loungeSofa" }, V(c.x + 1.5f, 0, back), faceIn, V(2.0f, 0.85f, 0.9f));
                    Put(new[] { "cabinetTelevision", "sideTable" }, V(c.x + 1.5f, 0, back + (north ? -2.4f : 2.4f)), faceIn + 180, V(1.4f, 0.5f, 0.45f));
                    Put(new[] { "televisionModern" }, V(c.x + 1.5f, 0.5f, back + (north ? -2.4f : 2.4f)), faceIn + 180, V(1.1f, 0.65f, 0.15f), false);
                    Put(new[] { "kitchenCabinet" }, V(a.xMax - 0.5f, 0, back), faceIn, V(0.9f, 0.9f, 0.7f));
                    Put(new[] { "kitchenFridge" }, V(a.xMax - 1.5f, 0, back), faceIn, V(0.8f, 1.7f, 0.7f));
                    var tenant = Sitter("tenant" + s, Bodies[(seed * 3 + 2) % Bodies.Length], seed, V(c.x + 1.2f, 0, back + (north ? -0.2f : 0.2f)), faceIn, seed % 3 == 0 ? Gesture.Kind.Text : seed % 3 == 1 ? Gesture.Kind.Sip : Gesture.Kind.None);
                    if (u != null && u.fix >= 0) Shapes.Box(root, O + V(a.xMax - 0.5f, 0.02f, back + (north ? -0.9f : 0.9f)), V(0.9f, 0.01f, 0.7f), TowerWater(), "Leak puddle");
                    break;
                case 2:   // grow room
                    var foil = Shapes.Mat(Shapes.Hex("#D8DDE6"), 0.9f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = a.xMin + 1.4f + i * (a.width - 2) / 4;
                        Shapes.Box(root, O + V(x, 0.2f, c.z), V(0.9f, 0.4f, a.height - 2.6f), Shapes.Mat(Shapes.Hex("#3A2E24"), 0.2f), "Bed");
                        for (int k = 0; k < 4; k++) Model(new[] { "Plant_1", "plantSmall2" }, V(x, 0.4f, a.yMin + 1.7f + k * (a.height - 3.4f) / 3), k * 70, V(0.7f, 0.9f, 0.7f), false);
                        Shapes.Box(root, O + V(x, 2.1f, c.z), V(0.7f, 0.06f, a.height - 1.8f), Shapes.Glow(Shapes.Hex("#C77DFF")), "Grow light");
                        BlockRect(x - 0.45f, a.yMin + 1.3f, x + 0.45f, a.yMax - 1.3f);
                    }
                    var gl = new GameObject("Grow glow").AddComponent<Light>();
                    gl.transform.SetParent(root, false); gl.transform.position = O + c + V(0, 2.2f, 0);
                    gl.type = LightType.Point; gl.range = 7; gl.intensity = 1.4f; gl.color = Shapes.Hex("#C77DFF"); gl.shadows = LightShadows.None;
                    break;
                case 3:   // stash unit
                    for (int i = 0; i < 10; i++) Model(new[] { "cardboardBoxClosed" }, V(a.xMin + 1 + (i % 5) * 0.75f, (i / 5) * 0.5f, back), i * 13, V(0.65f, 0.5f, 0.65f), false);
                    Shapes.Box(root, O + V(a.xMax - 1, 0.5f, back), V(0.8f, 1.0f, 0.7f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.85f), "Safe");
                    BlockRect(a.xMin + 0.6f, back - 0.4f, a.xMin + 4.6f, back + 0.4f);
                    break;
                case 4:   // short-stay: a tidy rental with luggage
                    Put(new[] { "bedDouble" }, V(c.x, 0, back + (north ? -0.6f : 0.6f)), faceIn, V(1.7f, 0.9f, 2.1f));
                    Put(new[] { "sideTable" }, V(c.x - 1.3f, 0, back), faceIn, V(0.45f, 0.5f, 0.45f));
                    Put(new[] { "sideTable" }, V(c.x + 1.3f, 0, back), faceIn, V(0.45f, 0.5f, 0.45f));
                    Model(new[] { "bag" }, V(c.x + 2.0f, 0, c.z), 30, V(0.5f, 0.6f, 0.3f), false);
                    Rug(V(c.x, 0.01f, c.z), V(3, 0.01f, 2), "#C9A227");
                    break;
                case 5:   // card room
                    Put(new[] { "tableRound" }, V(c.x, 0, c.z), 0, V(1.6f, 0.75f, 1.6f));
                    Shapes.Cylinder(root, O + V(c.x, 0.77f, c.z), V(1.45f, 0.01f, 1.45f), Shapes.Mat(Shapes.Hex("#1F6B45"), 0.2f), "Felt");
                    for (int i = 0; i < 4; i++)
                    {
                        float ang = i * 90 + 45;
                        var off = Quaternion.Euler(0, ang, 0) * V(0, 0, 1.1f);
                        Put(new[] { "chair" }, V(c.x, 0, c.z) + off, ang + 180, V(0.5f, 0.9f, 0.5f), false);
                        if (i != 3) Sitter("player" + s + i, Bodies[(seed + i * 3) % Bodies.Length], seed + i, V(c.x, 0, c.z) + off, ang + 180, i == 0 ? Gesture.Kind.Count : Gesture.Kind.Arms);
                    }
                    var lamp = Shapes.Box(root, O + V(c.x, 2.3f, c.z), V(1.0f, 0.1f, 0.4f), Shapes.Glow(Shapes.Hex("#FFD27A")), "Card lamp");
                    for (int i = 0; i < 6; i++) Shapes.Cylinder(root, O + V(c.x - 0.3f + i * 0.12f, 0.8f + (i % 3) * 0.02f, c.z + 0.2f), V(0.06f, 0.02f, 0.06f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#D9443A" : "#F4F4F0"), 0.4f), "Chip");
                    break;
                case 6:   // safe house
                    Put(new[] { "bedSingle" }, V(a.xMin + 1.2f, 0, back), faceIn, V(1.0f, 0.5f, 2.0f));
                    Put(new[] { "desk" }, V(a.xMax - 1.5f, 0, back), faceIn, V(1.4f, 0.76f, 0.7f));
                    for (int i = 0; i < 3; i++) Shapes.Box(root, O + V(a.xMax - 2.0f + i * 0.5f, 1.05f, back + (north ? 0.1f : -0.1f)), V(0.45f, 0.3f, 0.03f), Shapes.Glow(Shapes.Hex("#4E6E5C")), "Camera screen");
                    Model(new[] { "bag" }, V(c.x, 0, c.z), 0, V(0.6f, 0.5f, 0.35f), false);
                    Shapes.Box(root, O + V(c.x, 0.01f, c.z), V(a.width - 1, 0.01f, a.height - 1), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.2f), "Blackout");
                    break;
            }
        }

        void SkyLounge(RealtySave r)
        {
            FloorMat(Look.Wood("#3E2C22", 2));
            // The bar along the left.
            for (int i = 0; i < 5; i++) Put(new[] { "kitchenBar" }, V(2.2f, 0, 4 + i * 1.05f), 90, V(1.05f, 1.05f, 0.7f));
            BlockRect(1.7f, 3.4f, 2.7f, 9.0f);
            Put(new[] { "backBar" }, V(0.45f, 0, 6.1f), 90, V(5.4f, 2.9f, 0.6f), false);
            Stander("bartender", "Casual3_Male", 4, V(1.2f, 0, 6.2f), 90, Gesture.Kind.Pour, P(2.2f, 1.15f, 6.2f));
            Spot("skybar", "Sky bar", V(2.2f, 0, 6.2f), V(0.8f, 1.2f, 5.2f), V(3.4f, 0, 6.2f), 270, V(2.3f, 1.1f, 6.2f));
            for (int i = 0; i < 4; i++) Put(new[] { "stoolBar" }, V(3.1f, 0, 4.2f + i * 1.2f), 270, V(0.45f, 0.8f, 0.45f), false);
            // DJ booth and a small dance floor.
            Put(new[] { "djDesk" }, V(14, 0, 2.2f), 0, V(3.0f, 1.05f, 0.9f), false);
            BlockRect(12.4f, 1.6f, 15.6f, 2.8f);
            Spot("djbooth", "DJ booth", V(14, 0, 2.2f), V(3, 1.1f, 1), V(14, 0, 1.1f), 0, V(14, 1.1f, 2.2f));
            Put(new[] { "danceTiles" }, V(14, 0, 5.6f), 0, V(6, 0.03f, 4), false);
            // Lounges, with a crowd on party nights.
            Lounge(V(22, 0, 4), 270, "loungeDesignSofa");
            Lounge(V(22, 0, 11), 270, "loungeDesignSofa");
            Lounge(V(7, 0, 13), 180, "loungeSofaLong");
            bool party = r.partyDay >= 0 && r.partyDay == r.paidDay;
            int crowd = party ? 8 : 3;
            for (int i = 0; i < crowd; i++)
            {
                var at = V(12 + (i % 4) * 1.2f, 0, 4.6f + (i / 4) * 1.3f);
                Stander("guest" + i, Bodies[(i * 3 + 2) % Bodies.Length], 20 + i, at, (i * 70) % 360, Gesture.Kind.None, null, i % 3 == 0 ? Groove.Mode.Sip : Groove.Mode.Dance);
            }
            Sitter("lounger1", "Suit_Female", 21, V(22.2f, 0, 4.4f), 270, Gesture.Kind.Sip);
            Sitter("lounger2", "Suit_Male", 22, V(22.2f, 0, 3.4f), 270, Gesture.Kind.Talk);
            Label(V(22, 2.6f, 17.3f), 180, "SKY LOUNGE", "#7A5C2E", 3.0f, 0.5f);
        }

        void Penthouse()
        {
            FloorMat(Look.Wood("#C8A27A", 2));
            var wall = Look.Paint("#F4F1EA");
            // Bedroom at the back right behind a glass wall.
            Wall(17.5f, 11.0f, 27.9f, 11.12f, TowerGlass(), 2.6f);
            var bed = Put(new[] { "bedDouble" }, V(23.5f, 0, 15.6f), 180, V(2.0f, 1.0f, 2.3f));
            var bt = MakeThing(bed, "pbed", "Your bed", V(21.9f, 0, 15.2f), 90);
            bt.Seat = P(23.5f, 0, 15.6f); bt.SeatYaw = 180; bt.SeatHeight = 0.55f;
            Put(new[] { "sideTable" }, V(25.1f, 0, 16.9f), 180, V(0.45f, 0.5f, 0.45f));
            Put(new[] { "lampRoundTable" }, V(25.1f, 0.5f, 16.9f), 0, V(0.3f, 0.5f, 0.3f), false);
            // Living room: a long sofa facing a huge TV.
            Put(new[] { "loungeSofaLong", "loungeSofa" }, V(7, 0, 5), 180, V(3.2f, 0.85f, 1.0f));
            Put(new[] { "cabinetTelevision" }, V(7, 0, 1.0f), 0, V(2.0f, 0.5f, 0.45f));
            Put(new[] { "televisionModern" }, V(7, 0.5f, 1.0f), 0, V(1.8f, 1.05f, 0.15f), false);
            var tv = Spot("ptv", "Living room", V(7, 0, 5), V(3.2f, 0.9f, 1.0f), V(9.2f, 0, 5.8f), 180);
            tv.Seat = P(7, 0, 5.1f); tv.SeatYaw = 180; tv.SeatHeight = 0.45f;
            Rug(V(7, 0.01f, 3.4f), V(4.4f, 0.01f, 3), "#E6DED0");
            // Kitchen island.
            for (int i = 0; i < 3; i++) Put(new[] { "kitchenBar" }, V(3 + i * 1.05f, 0, 13.6f), 0, V(1.05f, 1.05f, 0.7f));
            Put(new[] { "kitchenFridgeLarge", "kitchenFridge" }, V(1.0f, 0, 17.2f), 180, V(1.1f, 2.0f, 0.8f));
            Put(new[] { "kitchenStove" }, V(3.0f, 0, 17.3f), 180, V(1.0f, 0.95f, 0.8f));
            Spot("pkitchen", "Kitchen", V(4, 0, 13.6f), V(3.2f, 1.2f, 0.8f), V(4, 0, 12.3f), 0, V(4, 1.1f, 13.5f));
            // Desk with a laptop, a safe in the closet.
            var desk = V(23.5f, 0, 5);
            Put(new[] { "desk" }, desk, 90, V(1.6f, 0.76f, 0.8f));
            Put(new[] { "chairDesk" }, desk + V(0.85f, 0, 0), 270, V(0.6f, 1.0f, 0.6f), false);
            Put(new[] { "laptop" }, desk + V(-0.1f, 0.76f, 0), 90, V(0.36f, 0.25f, 0.28f), false);
            var pd = Spot("pdesk", "Your desk", desk, V(1.6f, 1.0f, 0.8f), desk + V(0.85f, 0, 0), 270, desk + V(0.1f, 0.85f, 0));
            pd.Seat = P(desk.x + 0.85f, 0, desk.z); pd.SeatYaw = 270; pd.SeatHeight = 0.48f;
            var safe = Spot("psafe", "Closet safe", V(27.5f, 0, 9), V(0.6f, 1.0f, 0.8f), V(26.6f, 0, 9), 90, V(27.3f, 0.7f, 9));
            Shapes.Box(safe.transform, V(0, 0.5f, 0), V(0.6f, 1.0f, 0.8f), Shapes.Mat(Shapes.Hex("#2A2F3A"), 0.85f), "Safe");
            BlockRect(27.1f, 8.5f, 27.9f, 9.5f);
            foreach (var at in new[] { V(1.2f, 0, 1.2f), V(13.5f, 0, 1.2f), V(16.5f, 0, 16.8f) }) Plant(at, 1.7f);
            Label(V(7, 2.6f, 17.3f), 180, "PENTHOUSE", "#7A5C2E", 2.6f, 0.45f);
            // An armchair by the sofa, a sound system beside the TV, and a mat with the morning sun on it.
            Put(new[] { "loungeDesignChair", "loungeChair" }, V(3.4f, 0, 3.6f), 90, V(0.9f, 0.9f, 0.9f));
            var arm = Spot("armchair", "Armchair", V(3.4f, 0, 3.6f), V(0.9f, 0.9f, 0.9f), V(4.5f, 0, 3.6f), 270); arm.Seat = P(3.4f, 0, 3.6f); arm.SeatYaw = 90; arm.SeatHeight = 0.42f;
            Put(new[] { "speaker" }, V(9.0f, 0, 0.8f), 0, V(0.45f, 1.1f, 0.4f)); Spot("radio", "Sound system", V(9.0f, 0, 0.8f), V(0.6f, 1.2f, 0.6f), V(9.0f, 0, 1.9f), 180);
            Put(new[] { "yogaMat" }, V(3.6f, 0, 8.6f), 90, V(0.8f, 0, 1.8f), false); Spot("mat", "Workout mat", V(3.6f, 0, 8.6f), V(1.8f, 0.2f, 0.8f), V(3.6f, 0, 8.6f), 270);
            // The bath, along the windows: a tub with the whole city under it, a glass shower, a sink and a toilet.
            Look.Ground(root, new Rect(O.x + 15.05f, O.z + 0.1f, 5.8f, 3.45f), 0.012f, Look.Tile("#E9ECEA", "#AEB9BA", 2.2f), "Bath tile");
            Wall(15.0f, 0.1f, 15.0f, 3.6f, wall); Wall(20.9f, 0.1f, 20.9f, 3.6f, wall); Wall(15.0f, 3.6f, 17.0f, 3.6f, wall); Wall(18.6f, 3.6f, 20.9f, 3.6f, wall);
            Life.ShowerKit().Build(root, "Shower", true, true).transform.position = P(15.75f, 0, 0.85f); BlockRect(15.2f, 0.3f, 16.3f, 1.4f);
            Spot("shower", "Glass shower", V(15.75f, 0, 0.85f), V(1.1f, 2.1f, 1.1f), V(15.9f, 0, 2.4f), 180);
            Put(new[] { "bathtub" }, V(17.9f, 0, 0.95f), 0, V(1.8f, 0.6f, 0.85f)); var tub = Spot("tub", "Bathtub", V(17.9f, 0, 0.95f), V(1.8f, 0.7f, 0.85f), V(17.9f, 0, 2.4f), 180); tub.Seat = P(17.9f, 0, 1.0f); tub.SeatYaw = 0; tub.SeatHeight = 0.2f;
            tub.Add(new Act { Name = "Take a bubble bath", Minutes = 40, Main = Need.Hygiene, Gain = 200, Also = new[] { (Need.Fun, 14f), (Need.Energy, 6f) }, Pose = Pose.Sit, Line = "The whole city, and bubbles.", Done = "Fresh and relaxed." });
            Put(new[] { "toiletSquare", "toilet" }, V(20.2f, 0, 0.75f), 0, V(0.5f, 0.85f, 0.7f)); var loo = Spot("toilet", "Toilet", V(20.2f, 0, 0.75f), V(0.6f, 0.9f, 0.8f), V(19.5f, 0, 1.6f), 140); loo.Seat = P(20.2f, 0, 0.8f); loo.SeatYaw = 0; loo.SeatHeight = 0.42f;
            Put(new[] { "bathroomSinkSquare", "bathroomSink" }, V(20.55f, 0, 2.6f), 270, V(0.7f, 0.95f, 0.5f)); Put(new[] { "bathroomMirror" }, V(20.8f, 1.3f, 2.6f), 270, V(0.6f, 0.75f, 0.06f), false); Spot("bsink", "Sink and mirror", V(20.55f, 0, 2.6f), V(0.7f, 1.2f, 0.7f), V(19.5f, 0, 2.6f), 90);
        }

        void RoofPool()
        {
            FloorMat(Look.Wood("#B98A5E", 3));
            var rim = Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.4f);
            Shapes.Box(root, P(9, 0.25f, 9), V(12, 0.5f, 7), rim, "Pool rim");
            Shapes.Box(root, P(9, 0.47f, 9), V(11.2f, 0.06f, 6.2f), TowerWater(), "Pool water");
            BlockRect(3, 5.5f, 15, 12.5f);
            var pool = Spot("rpool", "Infinity pool", V(9, 0, 9), V(12, 0.6f, 7), V(9, 0, 4.8f), 0);
            pool.Seat = P(9, 0, 9); pool.SeatYaw = 90; pool.SeatHeight = 0.42f;
            for (int i = 0; i < 2; i++)
            {
                var cab = Group("Cabana", V(20 + i * 4.5f, 0, 14.5f));
                foreach (var (x, z) in new[] { (-1.4f, -1.2f), (1.4f, -1.2f), (-1.4f, 1.2f), (1.4f, 1.2f) }) Shapes.Box(cab.transform, V(x, 1.3f, z), V(0.12f, 2.6f, 0.12f), Look.Wood("#6B4A33", 1), "Post");
                Shapes.Box(cab.transform, V(0, 2.65f, 0), V(3.2f, 0.12f, 2.8f), Shapes.Mat(Shapes.Hex("#F4F1EA"), 0.3f), "Canopy");
                Put(new[] { "loungeSofa" }, V(20 + i * 4.5f, 0, 15.2f), 180, V(2.2f, 0.8f, 0.9f));
            }
            var cabana = Spot("cabana", "Cabana", V(20, 0, 15.2f), V(2.2f, 0.9f, 0.9f), V(20, 0, 13.5f), 180);
            cabana.Seat = P(20, 0, 15.3f); cabana.SeatYaw = 180; cabana.SeatHeight = 0.45f;
            // Fire pit.
            Shapes.Cylinder(root, P(22, 0.25f, 6), V(1.8f, 0.25f, 1.8f), Shapes.Mat(Shapes.Hex("#3A3F4C"), 0.4f), "Fire pit");
            Shapes.Cylinder(root, P(22, 0.52f, 6), V(1.3f, 0.04f, 1.3f), Shapes.Glow(Shapes.Hex("#FF8A3D")), "Flames");
            var fl = new GameObject("Fire light").AddComponent<Light>();
            fl.transform.SetParent(root, false); fl.transform.position = P(22, 1.0f, 6);
            fl.type = LightType.Point; fl.range = 6; fl.intensity = 1.3f; fl.color = Shapes.Hex("#FF8A3D"); fl.shadows = LightShadows.None;
            BlockRect(21, 5, 23, 7);
            for (int i = 0; i < 3; i++) Put(new[] { "loungeChair" }, V(22 + Mathf.Cos(i * 2.1f) * 2.0f, 0, 6 + Mathf.Sin(i * 2.1f) * 2.0f), -i * 120 + 90, V(0.8f, 0.8f, 0.8f), false);
            Spot("firepit", "Fire pit", V(22, 0, 6), V(1.8f, 0.6f, 1.8f), V(20.6f, 0, 7.4f), 135);
            Spot("view", "Roof edge", V(21, 0, 0.4f), V(6, 1.2f, 0.5f), V(21, 0, 1.3f), 180);
            Sitter("sunset1", "Casual2_Female", 31, V(24.5f, 0, 15.2f), 180, Gesture.Kind.Sip);
            Sitter("sunset2", "Casual3_Male", 32, V(25.5f, 0, 15.2f), 180, Gesture.Kind.Talk);
        }
    }
}
