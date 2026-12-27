using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Highway extras: the Loop 1 service road, big LED message signs over the lanes (travel
    /// times, warnings, and police alerts while you're wanted), billboards, speed and hill
    /// signs, and the edge of the map closed off with sound walls, grass and far hills.
    public partial class Town
    {
        public const float ServiceZ = -366;

        /// Set by the game: a police alert for the message signs (or null when all is calm).
        public static System.Func<string> AlertText;

        class LedBoard { public Text Text; public Image Back; public int Seed; }
        readonly List<LedBoard> boards = new List<LedBoard>();
        float boardClock;
        string lastAlert;

        static readonly string[] BoardLines =
        {
            "SKYLINE DOWNTOWN\n4 MIN", "LOOP 1 TRAFFIC\nMOVING WELL", "HILLS AHEAD\nHOLD ON TIGHT", "BUCKLE UP\nPHONES DOWN",
            "ARENA EVENT TONIGHT\nEXPECT DELAYS", "MAPLE CITY\n6 MIN", "DON'T DRINK\nAND DRIVE", "BRIDGES MAY ICE\nBEFORE ROAD",
            "ROUTE 9\n3 MIN", "THE DUNES\nNEXT EXIT", "SLOW DOWN\nWORK ZONE AHEAD", "SEE SOMETHING\nSAY SOMETHING",
        };

        static readonly (string text, string color)[] Ads =
        {
            ("ROW MOTORS\nDRIVE IT HOME TODAY", "#C2362F"), ("COPPER KETTLE\nPIE LIKE GRANDMA'S", "#9A5B2E"), ("CLUB NOVA\nFRI + SAT ALL NIGHT", "#5B2A86"),
            ("SKYLINE ARENA\nGAME NIGHT THURSDAY", "#2D6CDF"), ("PUMP & GO\nGAS · SNACKS · 24/7", "#E07A1F"), ("NEON NOODLE\nOPEN LATE", "#C2366B"),
            ("NORTHLINE BANK\nYOUR MONEY, SAFER", "#1E3A5F"), ("GRAND HOTEL\nSTAY DOWNTOWN", "#6B4E2E"), ("BRIGHTSIDE CO.\nNOW HIRING", "#2F8F5B"),
            ("THE DUNES\nRENT A BUGGY", "#C99A3E"), ("METRO MART\nFRESH EVERY DAY", "#3E9E5C"), ("SKYLINE FITNESS\nFIRST MONTH FREE", "#E5484D"),
        };

        /// The service road along Loop 1 south. Called with the other roads, before the crossings.
        void ServiceRoads()
        {
            // In two pieces either side of I-35, which comes down to the ground here on its way to Loop 1
            // (the service road ran into its side at x 296).
            Roads.Add(new Road { Name = "Loop 1 Service Road", Horizontal = true, At = ServiceZ, From = LoopW, To = 284, Width = 7 });
            Roads.Add(new Road { Name = "Loop 1 Service Road", Horizontal = true, At = ServiceZ, From = 316, To = LoopE, Width = 7 });
        }

        void HighwayExtras()
        {
            // LED message boards over the lanes: (road, distance along it, travel direction).
            Road H(float at) => Roads.Find(o => o.Horizontal && o.Highway && Mathf.Abs(o.At - at) < 0.1f);
            Road Vt(float at) => Roads.Find(o => !o.Horizontal && o.Highway && Mathf.Abs(o.At - at) < 0.1f);
            MessageBoard(H(LoopS), -140, 1); MessageBoard(H(LoopS), 330, -1);
            MessageBoard(H(LoopN), -152, 1); MessageBoard(H(LoopN), -20, -1);
            MessageBoard(Vt(LoopW), -180, 1);
            MessageBoard(H(RingS), 295, 1);
            MessageBoard(Vt(LoopE), 52, -1);
            MessageBoard(H(RingN), 600, -1);
            MessageBoard(Vt(RingE), 300, -1);
            MessageBoard(Roads.Find(o => o.Name == "I-20"), 0, 1);
            MessageBoard(Roads.Find(o => o.Name == "US 45"), 150, 1);

            // Billboards just outside the loop and the I-5.
            int k = 0;
            for (float x = -120; x < 720; x += 130) Billboard(V(x, 0, LoopS - 8 - 5), 0, k++);
            for (float z = -340; z < 40; z += 120) Billboard(V(LoopE + 8 + 5, 0, z), 270, k++);
            for (float x = 320; x < 660; x += 140) Billboard(V(x, 0, RingN + RingWidth / 2 + 4.5f), 180, k++, 9);   // up high, beside the raised I-5
            Billboard(V(SR75X - 30, 0, 180), 90, k++, 4); Billboard(V(US45X + 30, 0, 400), 270, k++, 12);
            for (float z = -360; z < 40; z += 130) if (Mathf.Abs(z - Dunes.RoadZ) > 16) Billboard(V(LoopW - 8 - 5, 0, z), 90, k++);

            // Speed limits and hill warnings.
            foreach (var r in Roads)
            {
                if (!r.Highway) continue;
                foreach (int dir in new[] { -1, 1 })
                {
                    float s = dir > 0 ? r.From + 40 : r.To - 40;
                    if (!Elevated(r, s)) RoadSign(r, s, dir, "SPEED LIMIT\n" + (r.Wide ? "75" : "65"), "#2B2F38");
                }
            }
            foreach (var sp in Spans)
            {
                if (!sp.Hill || sp.H < 3.5f) continue;
                RoadSign(sp.R, sp.Lo - 8, 1, "HILL\nAHEAD", "#D9A21B");
                RoadSign(sp.R, sp.Hi + 8, -1, "HILL\nAHEAD", "#D9A21B");
            }

            Launch.Did("boards and billboards");
            Launch.Run(StackDressing, WorldEdge);
        }

        // ---------- LED message boards ----------

        void MessageBoard(Road r, float s, int dir)
        {
            if (r == null) return;
            if (Cut(r, s)) return;
            if (Nodes.Exists(n => (r.Horizontal ? n.H : n.V) == r && Mathf.Abs((r.Horizontal ? n.P.x : n.P.z) - s) < (r.Horizontal ? n.V : n.H).Width / 2 + 4)) return;
            var travel = r.Horizontal ? V(dir, 0, 0) : V(0, 0, dir);
            var across = V(travel.z, 0, -travel.x);     // to the drivers' right
            float lift = DeckOn(r, s);                 // up on a deck the posts stand on the parapets
            var at = P(r, s, 0, lift);
            float half = lift > 0.05f ? r.Width / 2 - 0.15f : r.Width / 2 + 0.8f;
            var g = new GameObject("Message board").transform;
            g.SetParent(root, false);
            foreach (int side in new[] { -1, 1 })
            {
                var post = at + across * side * half;
                Shapes.Box(g, post + V(0, 4f, 0), V(0.45f, 8f, 0.45f), Pole, "Post");
                if (lift <= 0.05f) Solids.Add(new Rect(post.x - 0.3f, post.z - 0.3f, 0.6f, 0.6f));
            }
            // A truss over the whole road.
            Shapes.Box(g, at + V(0, 7.7f, 0), r.Horizontal ? V(0.5f, 0.5f, half * 2 + 0.4f) : V(half * 2 + 0.4f, 0.5f, 0.5f), Pole, "Truss");
            Shapes.Box(g, at + V(0, 6.9f, 0), r.Horizontal ? V(0.3f, 0.3f, half * 2) : V(half * 2, 0.3f, 0.3f), Pole, "Truss");
            // The LED panel over the drivers' own lanes.
            float laneMid = r.Width / 4, w = r.Wide ? 11 : 7.6f, h = r.Wide ? 3.0f : 2.5f;
            var c = at + across * laneMid + V(0, 6.0f, 0) - travel * 0.4f;
            var box = new GameObject("LED sign").transform;
            box.SetParent(g, false);
            box.position = c;
            box.rotation = Quaternion.LookRotation(-travel);      // faces the oncoming drivers
            Shapes.Box(box, V(0, 0, -0.35f), V(w + 0.4f, h + 0.4f, 0.6f), Shapes.Mat(Shapes.Hex("#2A2D33"), 0.5f), "Housing");
            var cgo = new GameObject("Screen", typeof(RectTransform));
            cgo.transform.SetParent(box, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)cgo.transform;
            rt.sizeDelta = new Vector2(w * 100, h * 100);
            rt.localScale = Vector3.one * 0.01f;
            rt.localPosition = V(0, 0, 0.04f);
            rt.localRotation = Quaternion.Euler(0, 180, 0);
            var bgo = new GameObject("Back", typeof(RectTransform));
            bgo.transform.SetParent(rt, false);
            var back = bgo.AddComponent<Image>();
            back.color = Shapes.Hex("#08090B");
            Ui.Stretch(back.rectTransform, 0, 0, 0, 0);
            var label = Ui.Label("Message", rt, "", Mathf.RoundToInt(h * 34), Shapes.Hex("#FFB12E"), true);
            Ui.Stretch(label.rectTransform, 12, 12, 6, 6);
            label.font = Ui.BoardFont;
            label.lineSpacing = 0.95f;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = Mathf.RoundToInt(h * 34);
            var b = new LedBoard { Text = label, Back = back, Seed = boards.Count * 5 };
            boards.Add(b);
            label.text = BoardLines[b.Seed % BoardLines.Length];
        }

        /// Called from Update: messages change every few seconds; police alerts flash while wanted.
        void TickBoards()
        {
            if (boards.Count == 0) return;
            string alert = AlertText != null ? AlertText() : null;
            boardClock += Time.deltaTime;
            bool flip = boardClock > 6f;
            if (flip) boardClock = 0;
            if (alert != null)
            {
                bool on = Mathf.Repeat(Time.time, 1.2f) < 0.85f;
                foreach (var b in boards)
                {
                    b.Text.text = alert;
                    b.Text.color = on ? Shapes.Hex("#FF4B3A") : Shapes.Hex("#5A1A14");
                }
                lastAlert = alert;
                return;
            }
            if (lastAlert != null) { lastAlert = null; flip = true; }
            if (!flip) return;
            foreach (var b in boards)
            {
                b.Seed++;
                b.Text.text = BoardLines[b.Seed % BoardLines.Length];
                b.Text.color = Shapes.Hex("#FFB12E");
            }
        }

        // ---------- Billboards and road signs ----------

        void Billboard(Vector3 at, float yaw, int k, float rise = 0)
        {
            if (!World.Contains(new Vector2(at.x, at.z))) return;
            var q = new Vector2(at.x, at.z);
            foreach (var r in Roads) if (Rect.MinMaxRect(r.Area.xMin - 3, r.Area.yMin - 3, r.Area.xMax + 3, r.Area.yMax + 3).Contains(q)) return;
            var (text, color) = Ads[k % Ads.Length];
            var g = new GameObject("Billboard").transform;
            g.SetParent(root, false);
            g.position = at;
            g.rotation = Quaternion.Euler(0, yaw, 0);
            var steel = Shapes.Mat(Shapes.Hex("#4A505C"), 0.5f);
            foreach (int side in new[] { -1, 1 })
            {
                Shapes.Box(g, V(side * 4.2f, (9f + rise) / 2, 0.3f), V(0.5f, 9f + rise, 0.5f), steel, "Leg");
                var p = g.TransformPoint(V(side * 4.2f, 0, 0.3f));
                Solids.Add(new Rect(p.x - 0.35f, p.z - 0.35f, 0.7f, 0.7f));
            }
            Shapes.Box(g, V(0, 8.7f + rise, 1.4f), V(13.2f, 0.12f, 1.2f), steel, "Catwalk");
            Shapes.Box(g, V(0, 11.6f + rise, 0.6f), V(13.4f, 5.4f, 0.25f), Shapes.Mat(Shapes.Hex("#EDEDED"), 0.3f), "Frame");
            Sign(g.TransformPoint(V(0, 11.6f + rise, 0.9f)), yaw, text, color, 12.6f, 4.8f, g);
            // Lamps along the catwalk that light it up at night.
            for (float x = -4.5f; x <= 4.6f; x += 3f)
            {
                Shapes.Box(g, V(x, 9.0f + rise, 1.8f), V(0.08f, 0.5f, 0.08f), steel, "Lamp arm");
                var lamp = Shapes.Box(g, V(x, 9.25f + rise, 1.9f), V(0.5f, 0.18f, 0.3f), Shapes.Glow(Shapes.Hex("#FFF1CF")), "Lamp");
                LampGlows.Add(lamp.GetComponent<Renderer>());
            }
        }

        /// Would a sign post here stand in a street?
        bool PostOnRoad(float x, float z)
        {
            foreach (var r in Roads) { if (r.Sky || r.Mountain) continue; var a = r.Area; if (x > a.xMin - 0.5f && x < a.xMax + 0.5f && z > a.yMin - 0.5f && z < a.yMax + 0.5f) return true; }
            return false;
        }

        void RoadSign(Road r, float s, int dir, string text, string color)
        {
            if (s < r.From + 6 || s > r.To - 6) return;
            if (Nodes.Exists(n => (r.Horizontal ? n.H : n.V) == r && Mathf.Abs((r.Horizontal ? n.P.x : n.P.z) - s) < (r.Horizontal ? n.V : n.H).Width / 2 + 6)) return;
            var travel = r.Horizontal ? V(dir, 0, 0) : V(0, 0, dir);
            var across = V(travel.z, 0, -travel.x);
            var at = P(r, s, 0, 0) + across * (r.Width / 2 + 2.2f);
            var q = new Vector2(at.x, at.z);
            if (!World.Contains(q)) return;
            foreach (var o in Roads) if (o != r && o.Area.Contains(q)) return;
            Shapes.Cylinder(root, at + V(0, 1.6f, 0), V(0.09f, 1.6f, 0.09f), Pole, "Sign post");
            Sign(at + V(0, 3.4f, 0), Quaternion.LookRotation(-travel).eulerAngles.y, text, color, 1.9f, 1.6f);
            Solids.Add(new Rect(at.x - 0.2f, at.z - 0.2f, 0.4f, 0.4f));
        }

        // ---------- The edge of the map ----------

        /// A tall sound wall all the way round, grass beyond it and a ring of far hills, so the
        /// world never just stops at blue sky.
        void WorldEdge()
        {
            var wall = Shapes.Mat(Shapes.Hex("#B9B2A6"), 0.15f);
            var cap = Shapes.Mat(Shapes.Hex("#8C857A"), 0.2f);
            const float Hgt = 6f, T = 0.6f;
            float x0 = World.xMin + 0.6f, x1 = World.xMax - 0.6f, z0 = World.yMin + 0.6f, z1 = World.yMax - 0.6f;
            void Side(Vector3 a, Vector3 b)
            {
                var c = (a + b) / 2; var d = b - a; float len = d.magnitude;
                bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
                Shapes.Box(root, c + V(0, Hgt / 2, 0), alongX ? V(len + T, Hgt, T) : V(T, Hgt, len + T), wall, "Sound wall");
                Shapes.Box(root, c + V(0, Hgt + 0.15f, 0), alongX ? V(len + T + 0.3f, 0.3f, T + 0.3f) : V(T + 0.3f, 0.3f, len + T + 0.3f), cap, "Wall cap");
                for (float t = 0; t <= len; t += 24)
                {
                    var p = a + d.normalized * t;
                    Shapes.Box(root, p + V(0, Hgt / 2, 0), V(1.0f, Hgt + 0.1f, 1.0f), cap, "Pilaster");
                }
                Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - T, Mathf.Min(a.z, b.z) - T, Mathf.Max(a.x, b.x) + T, Mathf.Max(a.z, b.z) + T));
            }
            // The south side is the ocean: no wall there.
            z0 = SandEdge;
            // West of the city the mountains are the edge: no wall, just a line you can't cross.
            // The north edge stays at z 500, except where it opens into the airport grounds.
            z1 = NorthZ - 0.6f;
            // ...and at Redline Dragway, whose own fence takes over.
            Side(V(Mtn.East, 0, z1), V(StripArea.xMin, 0, z1));
            Side(V(StripArea.xMax, 0, z1), V(AirW, 0, z1));
            // ...and at the circuit's gate on Exchange Avenue.
            Side(V(AirE, 0, z1), V(GolfAve - 10.5f, 0, z1));
            // ...and where Eastgate Boulevard runs on north to Eastgate Field.
            Side(V(GolfAve + 10.5f, 0, z1), V(EastgateX - 7, 0, z1));
            Side(V(EastgateX + 7, 0, z1), V(x1, 0, z1));
            Side(V(x1, 0, z0), V(x1, 0, z1));
            Solids.Add(Rect.MinMaxRect(World.xMin - 2, z0, World.xMin + 0.6f, NorthZ + 2));
            Solids.Add(Rect.MinMaxRect(World.xMin - 2, NorthZ - 0.6f, StripArea.xMin, World.yMax + 2));
            Solids.Add(Rect.MinMaxRect(StripArea.xMax, NorthZ - 0.6f, AirW, World.yMax + 2));
            Solids.Add(Rect.MinMaxRect(StripArea.xMin, StripArea.yMax, StripArea.xMax, World.yMax + 2));
            Solids.Add(Rect.MinMaxRect(AirE, NorthZ - 0.6f, 1086, World.yMax + 2));
            FieldSolids(NorthZ - 0.6f, World.xMax + 2, World.yMax + 2);
            Solids.Add(Rect.MinMaxRect(1086, Circuit.PaddockN, 1398, World.yMax + 2));
            Solids.Add(Rect.MinMaxRect(AirW, AirN, AirE, World.yMax + 2));   // the strip north of the airport fence

            // Grass beyond the wall (kept short on the east, where the inside places are built).
            var lawn = Look.Lawn(0.35f);
            
            Look.Ground(root, Rect.MinMaxRect(Mtn.East, NorthZ, AirW, World.yMax + 140), -0.02f, lawn, "Far lawn");
            foreach (var r in CargoTunnel.Around(Rect.MinMaxRect(AirE, NorthZ, World.xMax + 30, World.yMax + 140))) Look.Ground(root, r, -0.02f, lawn, "Far lawn");
            Look.Ground(root, Rect.MinMaxRect(AirW, World.yMax, AirE, World.yMax + 140), -0.02f, lawn, "Far lawn");
            Look.Ground(root, Rect.MinMaxRect(World.xMax, SandEdge, World.xMax + 30, NorthZ), -0.02f, lawn, "Far lawn");

            // Rolling hills and trees out past the wall.
            var rng = new System.Random(19);
            void Hump(float x, float z)
            {
                float rx = 22 + (float)rng.NextDouble() * 26, ry = 9 + (float)rng.NextDouble() * 14, rz = 18 + (float)rng.NextDouble() * 22;
                if (NearStrip(x, z, 52) || NearCircuit(x, z, 52) || NearBelt(x, z, rx * 1.25f + 6) || NearBeltRoad(x, z, rx * 1.25f + 4) || NearField(x, z, rx * 1.25f + 8) || NearCargoCut(x, z, rx * 1.25f + 4)) return;
                Hill(x, z, rx * 1.25f, ry * 0.75f, rz * 1.25f, rng.Next(1000));
            }
            for (float x = Mtn.East + 20; x < World.xMax + 20; x += 38)
            {
                bool gap = x > AirW - 40 && x < AirE + 40;
                Hump(x, (gap ? World.yMax : NorthZ) + 48 + (float)rng.NextDouble() * 30);
            }
            for (float z = NorthZ + 30; z < World.yMax; z += 38)
            {
                Hump(AirW - 50 - (float)rng.NextDouble() * 30, z);
                Hump(AirE + 50 + (float)rng.NextDouble() * 30, z);
            }

            // Trees in a band just outside the wall.
            for (float x = Mtn.East + 10; x < World.xMax - 10; x += 17)
            {
                bool gap = x > AirW - 4 && x < AirE + 4;
                var at = V(x + (float)rng.NextDouble() * 6, 0, (gap ? World.yMax : NorthZ) + 9 + (float)rng.NextDouble() * 8);
                if (!NearStrip(at.x, at.z, 3) && !NearCircuit(at.x, at.z, 4) && !NearBelt(at.x, at.z, 2) && !NearBeltRoad(at.x, at.z, 3) && !NearField(at.x, at.z, 3)) Tree(at, 3.2f, 7f);
            }
            for (float z = NorthZ + 10; z < World.yMax - 10; z += 17)
            {
                var t0 = V(AirW - 10 - (float)rng.NextDouble() * 6, 0, z); if (!NearBelt(t0.x, t0.z, 2) && !NearBeltRoad(t0.x, t0.z, 3)) Tree(t0, 3.2f, 7f);
                var t1 = V(AirE + 10 + (float)rng.NextDouble() * 6, 0, z); if (!NearBelt(t1.x, t1.z, 2) && !NearBeltRoad(t1.x, t1.z, 3) && !NearCargoCut(t1.x, t1.z, 4)) Tree(t1, 3.2f, 7f);
            }
            for (float z = SandEdge + 10; z < NorthZ - 10; z += 17)
            {
                Tree(V(World.xMax + 8 + (float)rng.NextDouble() * 6, 0, z + (float)rng.NextDouble() * 6), 3.2f, 7f);
            }
        }
    }
}
