using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple International Airport, north of the Stack off Ridge Road. Airport Parkway runs up
    /// to the terminal: a long glass hall under a sweeping roof that reaches out over the
    /// Departures curb, a parking lot and garage, a taxi stand and the cell phone lot. Behind
    /// the terminal, past the fence: the A concourse pier with six gates and jet bridges,
    /// airliners parked at them, baggage carts and tugs, the taxiway, an 820 m runway with
    /// its markings and approach lights, the control tower, hangars and the fire station.
    public partial class Town
    {
        public const float NorthZ = 500, AirW = -140, AirE = 740, AirN = 1260;
        public const float ParkwayX = 140, CurbZ = 690, LoopZ = 598, AirLoopE = 460;
        public const float TermW = 120, TermE = 480, TermS = 712, TermN = 800;
        public const float PierX0 = 272, PierX1 = 328, PierN = 975;
        public const float TaxiZ = 1040, RunwayZ = 1150, RunwayW0 = -110, RunwayW1 = 710, RunwayWidth = 45;
        public static readonly Rect AirportArea = Rect.MinMaxRect(AirW, NorthZ, AirE, AirN);
        public static readonly Vector3 TerminalDoor = new Vector3(300, 0, TermS - 0.2f);
        public static readonly Vector3 TerminalStand = new Vector3(300, 0, TermS - 1.4f);
        public static readonly Rect AirLot = Rect.MinMaxRect(166, 608, 328, 678);
        public static readonly Vector3 TaxiStand = new Vector3(400, 0, TermS - 4.5f);
        /// Gate stands: where each parked jet's root sits, its yaw, and its gate name.
        public static readonly List<(Vector3 at, float yaw, string gate)> Gates = new List<(Vector3, float, string)>();
        public readonly List<Jet> ParkedJets = new List<Jet>();
        public Transform AirRoot { get; private set; }

        static readonly Material AirGlass = Shapes.Mat(Shapes.Hex("#7FA6C0"), 0.95f);
        static readonly Material Steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
        static readonly Material DarkSteel = Shapes.Mat(Shapes.Hex("#4A515C"), 0.6f);

        void AirportRoads()
        {
            Roads.Add(new Road { Name = "Airport Parkway", Horizontal = false, At = ParkwayX, From = RidgeZ, To = CurbZ, Width = 12 });
            Roads.Add(new Road { Name = "Departures Drive", Horizontal = true, At = CurbZ, From = 100, To = AirLoopE, Width = 11 });
            Roads.Add(new Road { Name = "Terminal Loop", Horizontal = true, At = LoopZ, From = ParkwayX, To = AirLoopE, Width = 9 });
            Roads.Add(new Road { Name = "Cargo Road", Horizontal = false, At = AirLoopE, From = LoopZ, To = CurbZ, Width = 9 });
        }

        void Airport()
        {
            AirRoot = new GameObject("Maple International").transform;
            AirRoot.SetParent(root, false);
            var k = new Kit();
            var concrete = Look.Concrete(0.25f);
            var apron = Shapes.Mat(Shapes.Hex("#B9B6AE"), 0.15f);
            var tarmac = Look.Asphalt();
            var paint = Shapes.Mat(Shapes.Hex("#F2F2EC"), 0.3f);
            var yellow = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f);
            var grass = Look.Lawn(0.35f);

            // ----- Fences round the airport grounds (the old north wall opens here).
            Wall(V(AirW, 0, NorthZ), V(AirW, 0, AirN));
            Wall(V(AirE, 0, NorthZ), V(AirE, 0, AirN));
            Wall(V(AirW, 0, AirN), V(AirE, 0, AirN));
            Map.Add((AirportArea, Shapes.Hex("#8FB27F"), 0));

            // ----- Landside: the parking lot, the garage, the cell phone lot.
            ParkingLot(AirLot, true);
            Sign(V(170, 2.6f, 604), 180, "P  PARKING  $20/DAY", "#2D6CDF", 4.6f, 0.9f, AirRoot);
            Shapes.Cylinder(AirRoot, V(170, 1.1f, 604.2f), V(0.16f, 1.1f, 0.16f), Pole, "Sign post");
            Solids.Add(new Rect(169.7f, 603.9f, 0.6f, 0.6f));
            Garage(k, Rect.MinMaxRect(338, 606, 446, 682));
            ParkingLot(Rect.MinMaxRect(478, 640, 560, 684), true);
            Sign(V(519, 2.6f, 636), 180, "CELL PHONE LOT", "#3B4A63", 3.8f, 0.7f, AirRoot);
            // Grass and trees on the landside verges.
            foreach (var r in new[] { Rect.MinMaxRect(AirW + 1, NorthZ, ParkwayX - 7, CurbZ - 6), Rect.MinMaxRect(ParkwayX + 7, NorthZ, AirE - 1, LoopZ - 5), Rect.MinMaxRect(AirLoopE + 5, LoopZ - 5, AirE - 1, 636) })
            {
                for (float x = r.xMin + 12; x < r.xMax - 6; x += 26)
                    for (float z = r.yMin + 14; z < r.yMax - 6; z += 30)
                    {
                        var at = V(x + Mathf.Sin(x * 0.7f + z) * 5, 0, z + Mathf.Cos(x + z * 0.3f) * 5);
                        if ((at - V(ParkwayX, 0, at.z)).magnitude < 12) continue;
                        Tree(at, 3.0f, 6.5f);
                    }
            }
            // A big welcome sign at the foot of the Parkway.
            var welcome = V(ParkwayX + 12, 0, 520);
            k.Block(Stone("#9C8F7A"), welcome + V(0, 0, 0), V(14, 1.4f, 2.2f), 0, 0.5f);
            Sign(welcome + V(0, 2.4f, -1.2f), 180, "MAPLE INTERNATIONAL AIRPORT", "#1C2A44", 12.5f, 1.4f, AirRoot);
            Solids.Add(new Rect(welcome.x - 7.2f, welcome.z - 1.3f, 14.4f, 2.6f));
            Sign(V(ParkwayX - 8.5f, 4.6f, 640), 180, "DEPARTURES  ·  ARRIVALS  ·  PARKING", "#1F6B45", 6.4f, 0.9f, AirRoot);
            Shapes.Cylinder(AirRoot, V(ParkwayX - 8.5f, 2.3f, 640.2f), V(0.18f, 2.3f, 0.18f), Pole, "Sign post");
            Solids.Add(new Rect(ParkwayX - 8.8f, 639.9f, 0.6f, 0.6f));
            Pins.Add((new Vector2(300, 760), Shapes.Hex("#2D6CDF"), "Airport"));

            Terminal(k);

            // ----- Airside: apron, pier, taxiway, runway.
            k.Ground(apron, Rect.MinMaxRect(AirW + 1, TermN, AirE - 1, TaxiZ - 12), 0.012f, 0.05f);
            k.Ground(tarmac, Rect.MinMaxRect(AirW + 1, TaxiZ - 12, AirE - 1, TaxiZ + 12), 0.014f, 0.25f);
            k.Ground(grass, Rect.MinMaxRect(AirW + 1, TaxiZ + 12, AirE - 1, AirN - 1), 0.008f, 0.12f);
            k.Ground(tarmac, Rect.MinMaxRect(RunwayW0, RunwayZ - RunwayWidth / 2, RunwayW1, RunwayZ + RunwayWidth / 2), 0.016f, 0.25f);
            Map.Add((Rect.MinMaxRect(AirW + 1, TermN, AirE - 1, TaxiZ + 12), Shapes.Hex("#B7B4AE"), 1));
            Map.Add((Rect.MinMaxRect(RunwayW0, RunwayZ - RunwayWidth / 2, RunwayW1, RunwayZ + RunwayWidth / 2), Shapes.Hex("#555A63"), 2));
            // Connectors from the taxiway onto the runway at both ends and the middle.
            foreach (var x in new[] { RunwayW0 + 20, 300f, RunwayW1 - 20 })
            {
                k.Ground(tarmac, Rect.MinMaxRect(x - 12, TaxiZ + 12, x + 12, RunwayZ - RunwayWidth / 2), 0.015f, 0.25f);
                k.Box(yellow, V(x, 0.03f, (TaxiZ + RunwayZ) / 2), V(0.35f, 0.01f, RunwayZ - TaxiZ - RunwayWidth / 2 - 12), 0, 0.5f);
                // Hold-short bars.
                for (int i = 0; i < 4; i++) k.Box(yellow, V(x, 0.03f, RunwayZ - RunwayWidth / 2 - 6 - i * 0.6f), V(20, 0.01f, 0.25f), 0, 0.5f);
            }
            k.Box(yellow, V(300, 0.03f, TaxiZ), V(RunwayW1 - RunwayW0 + 60, 0.01f, 0.35f), 0, 0.5f);   // taxiway centerline
            // Runway markings: threshold piano keys, numbers, centerline dashes, edge lines, aiming points.
            k.Box(paint, V(300, 0.03f, RunwayZ - RunwayWidth / 2 + 1.2f), V(RunwayW1 - RunwayW0 - 4, 0.01f, 0.9f), 0, 0.5f);
            k.Box(paint, V(300, 0.03f, RunwayZ + RunwayWidth / 2 - 1.2f), V(RunwayW1 - RunwayW0 - 4, 0.01f, 0.9f), 0, 0.5f);
            for (float x = RunwayW0 + 70; x < RunwayW1 - 70; x += 50) k.Box(paint, V(x, 0.03f, RunwayZ), V(30, 0.01f, 0.9f), 0, 0.5f);
            foreach (var (x0, dir) in new[] { (RunwayW0, 1f), (RunwayW1, -1f) })
            {
                for (int i = 0; i < 12; i++)
                {
                    float z = RunwayZ - RunwayWidth / 2 + 3.5f + i * 3.5f;
                    if (i == 5 || i == 6) continue;
                    k.Box(paint, V(x0 + dir * 16, 0.03f, z), V(28, 0.01f, 1.8f), 0, 0.5f);
                }
                k.Box(paint, V(x0 + dir * 150, 0.03f, RunwayZ - 9), V(45, 0.01f, 5), 0, 0.5f);   // aiming point blocks
                k.Box(paint, V(x0 + dir * 150, 0.03f, RunwayZ + 9), V(45, 0.01f, 5), 0, 0.5f);
                // Approach lights out past the end, on little posts.
                for (int i = 1; i < 9; i++)
                {
                    var p = V(x0 - dir * i * 7, 0, RunwayZ);
                    if (p.x < AirW + 3 || p.x > AirE - 3) continue;
                    k.Box(DarkSteel, p + V(0, 0.5f, 0), V(0.2f, 1.0f, 0.2f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#FFF5D6")), p + V(0, 1.05f, 0), V(0.3f, 0.12f, 6f), 0, 0.5f);
                }
            }
            RunwayNumbers(RunwayW0 + 46, 90, "09");
            RunwayNumbers(RunwayW1 - 46, 270, "27");
            // Edge lights every 30 m.
            for (float x = RunwayW0; x <= RunwayW1; x += 30)
                foreach (var s in new[] { -1f, 1f })
                    k.Box(Shapes.Glow(Shapes.Hex("#FFF1C9")), V(x, 0.25f, RunwayZ + s * (RunwayWidth / 2 + 1.2f)), V(0.25f, 0.35f, 0.25f), 0, 0.5f);
            for (float x = AirW + 10; x <= AirE - 10; x += 25)
                foreach (var s in new[] { -1f, 1f })
                    k.Box(Shapes.Glow(Shapes.Hex("#3D7BFF")), V(x, 0.2f, TaxiZ + s * 12.6f), V(0.2f, 0.3f, 0.2f), 0, 0.5f);

            // Airside fence along the back of the landside, either side of the terminal.
            AirFence(k, AirW + 1, TermW - 2, TermN + 3);
            AirFence(k, TermE + 2, AirE - 1, TermN + 3);
            Solids.Add(Rect.MinMaxRect(AirW, TermN + 2.7f, TermW - 2, TermN + 3.3f));
            Solids.Add(Rect.MinMaxRect(TermE + 2, TermN + 2.7f, AirE, TermN + 3.3f));

            Pier(k);
            Tower(k, V(590, 0, 880));
            Hangar(k, V(600, 0, 975), "MAPLE AIR  ·  MAINTENANCE");
            Hangar(k, V(-30, 0, 975), "SKY CARGO");
            FireStation(k, V(80, 0, 1005));
            // Ground crew props on the apron: tugs, baggage carts, a fuel truck, cones.
            var rng = new System.Random(31);
            foreach (var (at, yaw, _) in Gates)
            {
                var side = Quaternion.Euler(0, yaw, 0);
                var tug = at + side * V(4.5f, 0, 12f);
                BagCart(k, tug, yaw + 90, rng);
                Cone(k, at + side * V(-2.5f, 0, 20.5f));
                Cone(k, at + side * V(2.5f, 0, 20.5f));
                Cone(k, at + side * V(0, 0, -19.5f));
            }
            FuelTruck(k, V(380, 0, 1010), 90);
            FuelTruck(k, V(220, 0, 1012), 270);
            // Airside is off limits on foot and by car (you get to your plane through the terminal).
            Solids.Add(Rect.MinMaxRect(AirW, TermN + 3.3f, AirE, AirN));

            k.Build(AirRoot, "Airport parts");

            // Parked jets at the gates.
            var liveries = new[] { Jet.MapleAir, Jet.AureliaAir, Jet.MapleAir, Jet.Nordvind, Jet.Skyline, Jet.MapleAir };
            for (int i = 0; i < Gates.Count; i++)
                ParkedJets.Add(Jet.Build(AirRoot, liveries[i % liveries.Length], Gates[i].at, Gates[i].yaw));
        }

        static Material Stone(string hex) => EuroTex.Stone(hex);

        void Wall(Vector3 a, Vector3 b)
        {
            var c = (a + b) / 2; var d = b - a; float len = d.magnitude;
            bool alongX = Mathf.Abs(d.x) > Mathf.Abs(d.z);
            Shapes.Box(root, c + V(0, 1.6f, 0), alongX ? V(len, 3.2f, 0.5f) : V(0.5f, 3.2f, len), Shapes.Mat(Shapes.Hex("#B9B2A6"), 0.15f), "Airport wall");
            Solids.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 0.5f, Mathf.Min(a.z, b.z) - 0.5f, Mathf.Max(a.x, b.x) + 0.5f, Mathf.Max(a.z, b.z) + 0.5f));
        }

        void AirFence(Kit k, float x0, float x1, float z)
        {
            var wire = Shapes.Mat(Shapes.Hex("#8E949C"), 0.4f);
            k.Box(wire, V((x0 + x1) / 2, 1.3f, z), V(x1 - x0, 2.4f, 0.05f), 0, 0.5f);
            for (float x = x0; x <= x1; x += 4) k.Box(DarkSteel, V(x, 1.45f, z), V(0.1f, 2.9f, 0.1f), 0, 0.5f);
            k.Box(DarkSteel, V((x0 + x1) / 2, 2.75f, z), V(x1 - x0, 0.06f, 0.06f), 0, 0.5f);
        }

        // ---------- The terminal ----------

        void Terminal(Kit k)
        {
            float x0 = TermW, x1 = TermE, z0 = TermS, z1 = TermN, h = 18;
            var floorStone = EuroTex.Slabs("#CFCBC2");
            var base_ = EuroTex.Stone("#B8B2A6");
            // Curbside sidewalk and the canopy over it.
            k.Ground(floorStone, Rect.MinMaxRect(x0 - 10, CurbZ + 5.5f, x1 + 10, z0), 0.035f, 0.5f);
            Look.Ground(AirRoot, Rect.MinMaxRect(x0 - 10, CurbZ + 5.5f, x1 + 10, z0), 0.034f, Look.Concrete(0.5f), "Curb walk");
            // Stone plinth, then the glass curtain wall with mullions every 3 m and spandrels.
            k.Block(base_, V((x0 + x1) / 2, 0, z0 + 0.4f), V(x1 - x0, 0.6f, 0.8f), 0, 0.5f);
            k.Box(AirGlass, V((x0 + x1) / 2, h / 2, z0 + 0.25f), V(x1 - x0, h, 0.12f), 0, 0.05f);
            for (float x = x0; x <= x1 + 0.1f; x += 3) k.Box(Steel, V(x, h / 2, z0 + 0.1f), V(0.16f, h, 0.3f), 0, 0.5f);
            for (float y = 4.5f; y < h; y += 4.5f) k.Box(Steel, V((x0 + x1) / 2, y, z0 + 0.1f), V(x1 - x0, 0.22f, 0.3f), 0, 0.5f);
            // Sides and back: solid panels with high clerestory glass.
            var panel = Shapes.Mat(Shapes.Hex("#DADDE2"), 0.35f);
            k.Box(panel, V(x0, h / 2, (z0 + z1) / 2), V(0.4f, h, z1 - z0), 0, 0.5f);
            k.Box(panel, V(x1, h / 2, (z0 + z1) / 2), V(0.4f, h, z1 - z0), 0, 0.5f);
            k.Box(panel, V((x0 + x1) / 2, h / 2, z1), V(x1 - x0, h, 0.4f), 0, 0.5f);
            k.Box(AirGlass, V((x0 + x1) / 2, h - 3, z1 + 0.22f), V(x1 - x0 - 4, 3.5f, 0.06f), 0, 0.05f);
            // The sweeping roof: slats rising toward the back in a gentle arc, overhanging the curb.
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float za = Mathf.Lerp(CurbZ + 2.5f, z1 + 4, i / (float)n), zb = Mathf.Lerp(CurbZ + 2.5f, z1 + 4, (i + 1) / (float)n);
                float ya = h + 0.6f + Mathf.Sin(i / (float)n * Mathf.PI) * 5.5f, yb = h + 0.6f + Mathf.Sin((i + 1) / (float)n * Mathf.PI) * 5.5f;
                var a0 = V(x0 - 14, ya, za); var a1 = V(x1 + 14, ya, za); var b0 = V(x0 - 14, yb, zb); var b1 = V(x1 + 14, yb, zb);
                k.Face(Steel, a0, b0, b1, a1, Vector2.one * 0.1f);
                k.Face(Shapes.Mat(Shapes.Hex("#E7E1D6"), 0.2f), a1, b1, b0, a0, Vector2.one * 0.1f);   // warm wood-look underside
                k.Box(DarkSteel, V((x0 + x1) / 2, ya - 0.5f, za), V(x1 - x0 + 28, 1.0f, 0.3f), 0, 0.5f);  // roof edge beam
            }
            // Tree columns holding up the canopy over the curb.
            for (float x = x0 + 6; x <= x1 - 6; x += 24)
            {
                var foot = V(x, 0, CurbZ + 8.5f);
                k.Cyl(Steel, foot, 0.45f, 9, 12);
                foreach (var dx in new[] { -1f, 1f })
                    foreach (var dz in new[] { -1f, 1f })
                        k.Tube(Steel, foot + V(0, 9, 0), foot + V(dx * 4, h - 0.5f, dz * 3 + 2), 0.18f, 8, true);
                Solids.Add(new Rect(x - 0.6f, CurbZ + 7.9f, 1.2f, 1.2f));
            }
            Roofs.Add((Rect.MinMaxRect(x0, z0, x1, z1), h + 4));
            Solids.Add(Rect.MinMaxRect(x0 - 0.3f, z0 - 0.1f, x1 + 0.3f, z1 + 0.5f));
            Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), Shapes.Hex("#E2E6EC"), 3));
            // Doors: sliding glass pairs along the front (the middle ones are yours).
            for (float x = x0 + 18; x < x1 - 10; x += 30)
            {
                k.Box(Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f), V(x, 1.4f, z0 - 0.05f), V(3.4f, 2.8f, 0.08f), 0, 0.5f);
                k.Box(Steel, V(x, 2.95f, z0 - 0.08f), V(3.8f, 0.3f, 0.14f), 0, 0.5f);
                k.Box(Steel, V(x, 1.4f, z0 - 0.08f), V(0.08f, 2.8f, 0.12f), 0, 0.5f);
            }
            // Big letters on the roof edge and lit signs over the doors.
            Jet.Letters(AirRoot, V(300, h + 2.2f, CurbZ + 2.2f), 180, "MAPLE INTERNATIONAL", "#1C2A44", 60, 3.2f);
            Sign(V(300, 4.4f, z0 - 0.4f), 180, "DEPARTURES  ·  CHECK-IN  ·  ALL GATES", "#1C2A44", 9, 0.9f, AirRoot);
            Sign(V(180, 4.4f, z0 - 0.4f), 180, "MAPLE AIR", "#C8372D", 4.4f, 0.9f, AirRoot);
            Sign(V(420, 4.4f, z0 - 0.4f), 180, "INTERNATIONAL  ✈", "#0F6E66", 5.6f, 0.9f, AirRoot);
            // Curb details: benches, bollards, luggage carts, the taxi stand.
            for (float x = x0 + 4; x < x1 - 4; x += 12)
            {
                if (Mathf.Abs(x - 300) < 6) continue;
                k.Box(DarkSteel, V(x, 0.45f, z0 - 3.4f), V(2.2f, 0.08f, 0.6f), 0, 0.5f);
                k.Box(DarkSteel, V(x, 0.75f, z0 - 3.1f), V(2.2f, 0.5f, 0.06f), 0, 0.5f);
                k.Box(DarkSteel, V(x - 1, 0.22f, z0 - 3.4f), V(0.08f, 0.44f, 0.5f), 0, 0.5f);
                k.Box(DarkSteel, V(x + 1, 0.22f, z0 - 3.4f), V(0.08f, 0.44f, 0.5f), 0, 0.5f);
            }
            for (float x = x0 - 8; x < x1 + 8; x += 3.5f) k.Cyl(DarkSteel, V(x, 0, CurbZ + 6.1f), 0.14f, 0.9f, 8);
            Sign(TaxiStand + V(0, 2.6f, 0.6f), 180, "TAXI", "#F2C230", 1.8f, 0.6f, AirRoot);
            k.Cyl(DarkSteel, TaxiStand + V(0, 0, 0.6f), 0.08f, 2.3f, 8);
            // A row of yellow taxis waiting.
            var cab = Shapes.Mat(Shapes.Hex("#F2C230"), 0.6f);
            for (int i = 0; i < 3; i++)
            {
                var at = V(TaxiStand.x + 8 + i * 6, 0, CurbZ + 2.6f);
                k.Block(cab, at + V(0, 0.35f, 0), V(4.4f, 0.75f, 1.8f), 0, 0.5f);
                k.Block(Shapes.Mat(Shapes.Hex("#2A3542"), 0.9f), at + V(-0.2f, 1.1f, 0), V(2.4f, 0.6f, 1.6f), 0, 0.5f);
                k.Box(Shapes.Glow(Shapes.Hex("#FFF2B0")), at + V(-0.2f, 1.8f, 0), V(0.6f, 0.16f, 0.25f), 0, 0.5f);
                foreach (var wx in new[] { -1.4f, 1.4f }) foreach (var wz in new[] { -0.85f, 0.85f }) k.Tube(Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f), at + V(wx, 0.36f, wz - 0.12f), at + V(wx, 0.36f, wz + 0.12f), 0.36f, 10, true);
                Solids.Add(new Rect(at.x - 2.2f, at.z - 0.9f, 4.4f, 1.8f));
            }
        }

        void Garage(Kit k, Rect r)
        {
            var slab = Shapes.Mat(Shapes.Hex("#C9C5BD"), 0.15f);
            var rail = Shapes.Mat(Shapes.Hex("#8B9098"), 0.4f);
            float levels = 4, lh = 3.2f;
            for (int i = 0; i <= levels; i++)
            {
                float y = i * lh;
                k.Box(slab, V(r.center.x, y + 0.9f, r.center.y), V(r.width, 0.35f, r.height), 0, 0.2f);
                // Parapet with a stripe of color on each deck edge.
                k.Box(slab, V(r.center.x, y + 1.6f, r.yMin), V(r.width, 1.1f, 0.3f), 0, 0.2f);
                k.Box(slab, V(r.center.x, y + 1.6f, r.yMax), V(r.width, 1.1f, 0.3f), 0, 0.2f);
                k.Box(slab, V(r.xMin, y + 1.6f, r.center.y), V(0.3f, 1.1f, r.height), 0, 0.2f);
                k.Box(slab, V(r.xMax, y + 1.6f, r.center.y), V(0.3f, 1.1f, r.height), 0, 0.2f);
                k.Box(Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#2D6CDF" : "#3DDC97"), 0.4f), V(r.center.x, y + 2.05f, r.yMin - 0.16f), V(r.width, 0.16f, 0.04f), 0, 0.5f);
                // A few parked cars visible on each deck.
                for (float x = r.xMin + 4; x < r.xMax - 3; x += 6.2f)
                {
                    if ((int)(x * 3 + i * 7) % 3 == 0) continue;
                    string[] paints = { "#2E3138", "#C7CCD3", "#7A1F24", "#1F3E6B", "#F4F5F7", "#3B5D3A" };
                    var c = Shapes.Mat(Shapes.Hex(paints[(int)(x + i) % paints.Length]), 0.65f);
                    k.Block(c, V(x, y + 1.08f, r.yMin + 3.2f), V(1.8f, 0.7f, 4.2f), 0, 0.5f);
                    k.Block(Shapes.Mat(Shapes.Hex("#28323C"), 0.9f), V(x, y + 1.78f, r.yMin + 3.0f), V(1.6f, 0.5f, 2.2f), 0, 0.5f);
                }
            }
            for (float x = r.xMin; x <= r.xMax; x += 9) foreach (var z in new[] { r.yMin, r.yMax }) k.Box(slab, V(x, levels * lh / 2 + 0.9f, z), V(0.6f, levels * lh, 0.6f), 0, 0.2f);
            // Stair tower with a big P.
            k.Block(Shapes.Mat(Shapes.Hex("#2D6CDF"), 0.4f), V(r.xMin + 3, 0, r.yMin - 2), V(5, levels * lh + 3, 4), 0, 0.5f);
            Jet.Letters(AirRoot, V(r.xMin + 3, levels * lh, r.yMin - 4.05f), 180, "P", "#FFFFFF", 3, 3);
            Solids.Add(Rect.MinMaxRect(r.xMin - 0.5f, r.yMin - 4.2f, r.xMax + 0.5f, r.yMax + 0.5f));
            Roofs.Add((r, levels * lh + 2));
            Map.Add((r, Shapes.Hex("#8892A6"), 3));
        }

        void RunwayNumbers(float x, float yaw, string text)
        {
            var g = new GameObject("Runway " + text, typeof(RectTransform));
            g.transform.SetParent(AirRoot, false);
            var canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)g.transform;
            rt.sizeDelta = new Vector2(2600, 1800); rt.localScale = Vector3.one * 0.01f;
            rt.position = V(x, 0.04f, RunwayZ);
            rt.rotation = Quaternion.Euler(90, yaw, 0);
            var label = Ui.Label("N", rt, text, 1500, Color.white, true);
            Ui.Stretch(label.rectTransform);
        }

        // ---------- The pier and gates ----------

        void Pier(Kit k)
        {
            float h = 9, floorY = 4.2f;
            var panel = Shapes.Mat(Shapes.Hex("#DADDE2"), 0.35f);
            // The long concourse building out over the apron, raised on its ground floor.
            k.Block(panel, V((PierX0 + PierX1) / 2, 0, (TermN + PierN) / 2), V(PierX1 - PierX0, floorY, PierN - TermN), 0, 0.5f);
            k.Box(AirGlass, V((PierX0 + PierX1) / 2, floorY + (h - floorY) / 2, (TermN + PierN) / 2), V(PierX1 - PierX0 + 0.1f, h - floorY - 0.4f, PierN - TermN + 0.1f), 0, 0.05f);
            for (float z = TermN; z <= PierN; z += 3)
                foreach (var x in new[] { PierX0, PierX1 }) k.Box(Steel, V(x, floorY + (h - floorY) / 2, z), V(0.3f, h - floorY, 0.18f), 0, 0.5f);
            k.Box(Steel, V((PierX0 + PierX1) / 2, h + 0.3f, (TermN + PierN) / 2), V(PierX1 - PierX0 + 2, 0.6f, PierN - TermN + 2), 0, 0.5f);
            k.Hip(Shapes.Mat(Shapes.Hex("#9AA2AE"), 0.5f), V((PierX0 + PierX1) / 2, h + 0.6f, (TermN + PierN) / 2), PierN - TermN, PierX1 - PierX0, 2.2f, 90, 0.6f);
            Roofs.Add((Rect.MinMaxRect(PierX0, TermN, PierX1, PierN), h + 3));
            Map.Add((Rect.MinMaxRect(PierX0, TermN, PierX1, PierN), Shapes.Hex("#E2E6EC"), 3));
            // Six gates: A1, A3, A5 on the west side, A2, A4, A6 on the east.
            Gates.Clear();
            float[] zs = { 838, 888, 938 };
            for (int i = 0; i < 3; i++)
                foreach (var s in new[] { -1f, 1f })
                {
                    int num = i * 2 + (s < 0 ? 1 : 2);
                    float edge = s < 0 ? PierX0 : PierX1;
                    float noseX = edge + s * 14f;
                    var root0 = V(noseX + s * 17.5f, 0, zs[i]);    // jet root: 17.5 m behind its nose
                    float yaw = s < 0 ? 90 : 270;                  // nose toward the pier
                    Gates.Add((root0, yaw, "A" + num));
                    // Jet bridge: a corridor from the pier out to the plane's front door, on legs.
                    var door = root0 + Quaternion.Euler(0, yaw, 0) * V(-2.2f, 0, 12.6f);
                    var from = V(edge, 0, zs[i] - 7);
                    var to = V(door.x - s * 0.2f, 0, door.z);
                    var mid = (from + to) / 2; var d = to - from; float len = new Vector2(d.x, d.z).magnitude;
                    float byaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    k.Box(panel, mid + V(0, floorY + 1.3f, 0), V(2.8f, 2.7f, len), byaw, 0.5f);
                    k.Box(AirGlass, mid + V(0, floorY + 1.6f, 0), V(2.86f, 0.8f, len - 1), byaw, 0.05f);
                    k.Box(DarkSteel, to + V(-s * 0.5f, floorY + 1.3f, 0), V(1.4f, 3.0f, 3.2f), 0, 0.5f);   // the cab at the door
                    var leg = Vector3.Lerp(from, to, 0.7f);
                    k.Box(DarkSteel, leg + V(0, (floorY - 0.2f) / 2, 0), V(0.4f, floorY - 0.2f, 0.4f), 0, 0.5f);
                    k.Box(DarkSteel, leg + V(0, 0.45f, 0), V(2.4f, 0.6f, 1.2f), 0, 0.5f);
                    foreach (var wx in new[] { -0.9f, 0.9f }) k.Tube(Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f), leg + V(wx, 0.4f, -0.3f), leg + V(wx, 0.4f, 0.3f), 0.4f, 10, true);
                    // Gate number painted on the pier and the stand's lead-in line.
                    Sign(V(edge + s * 0.3f, h - 1.6f, zs[i] - 7), s < 0 ? 270 : 90, "A" + num, "#1C2A44", 2.4f, 1.2f, AirRoot);
                    var yl = Shapes.Mat(Shapes.Hex("#F0C531"), 0.3f);
                    k.Box(yl, V((noseX + edge) / 2 + s * 30, 0.03f, zs[i]), V(Mathf.Abs(noseX - edge) + 60, 0.01f, 0.3f), 0, 0.5f);
                }
        }

        void Tower(Kit k, Vector3 at)
        {
            var conc = Shapes.Mat(Shapes.Hex("#D6D3CC"), 0.2f);
            k.Cyl(conc, at, 4.2f, 46, 16, true, 0.5f, 3.4f);
            k.Cyl(conc, at + V(0, 46, 0), 3.4f, 2, 16, true, 0.5f, 7.5f);
            k.Ring(AirGlass, at + V(0, 48, 0), 7.5f, 4.2f, 16);
            for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Box(DarkSteel, at + V(Mathf.Cos(a) * 7.45f, 50.1f, Mathf.Sin(a) * 7.45f), V(0.2f, 4.2f, 0.2f), -a * Mathf.Rad2Deg, 0.5f); }
            k.Cyl(DarkSteel, at + V(0, 52.2f, 0), 8.0f, 0.7f, 16, true);
            k.Cyl(Steel, at + V(0, 52.9f, 0), 1.2f, 2.2f, 10, true);
            k.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), at + V(0, 57.2f, 0), V(0.5f, 0.5f, 0.5f), 0, 0.5f);
            k.Box(DarkSteel, at + V(0, 55.6f, 0), V(0.12f, 3.4f, 0.12f), 0, 0.5f);
            k.Block(conc, at + V(10, 0, 0), V(16, 5, 12), 0, 0.5f);
        }

        void Hangar(Kit k, Vector3 at, string name)
        {
            var wall = Shapes.Mat(Shapes.Hex("#C7CBD1"), 0.35f);
            var roof = Shapes.Mat(Shapes.Hex("#8C939D"), 0.45f);
            float w = 70, d = 48, h = 16;
            k.Block(wall, at, V(w, h, d), 0, 0.25f, false);
            // Arched roof in segments.
            for (int i = 0; i < 10; i++)
            {
                float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10;
                float za = -Mathf.Cos(a0) * d / 2, zb = -Mathf.Cos(a1) * d / 2, ya = h + Mathf.Sin(a0) * 6, yb = h + Mathf.Sin(a1) * 6;
                k.Face(roof, at + V(-w / 2 - 0.5f, ya, za), at + V(-w / 2 - 0.5f, yb, zb), at + V(w / 2 + 0.5f, yb, zb), at + V(w / 2 + 0.5f, ya, za), Vector2.one * 0.2f);
            }
            // Big sliding doors (south side, open a crack), a lettered fascia.
            k.Box(Shapes.Mat(Shapes.Hex("#5B6573"), 0.4f), at + V(0, h / 2 - 1, -d / 2 - 0.05f), V(w - 6, h - 2, 0.2f), 0, 0.25f);
            for (float x = -w / 2 + 3; x < w / 2 - 2; x += 8) k.Box(DarkSteel, at + V(x, h / 2 - 1, -d / 2 - 0.15f), V(0.2f, h - 2, 0.1f), 0, 0.5f);
            Jet.Letters(AirRoot, at + V(0, h - 1.2f, -d / 2 - 0.3f), 180, name, "#1C2A44", w - 10, 1.8f);
            Solids.Add(Rect.MinMaxRect(at.x - w / 2, at.z - d / 2, at.x + w / 2, at.z + d / 2));
            Roofs.Add((Rect.MinMaxRect(at.x - w / 2, at.z - d / 2, at.x + w / 2, at.z + d / 2), h + 6));
        }

        void FireStation(Kit k, Vector3 at)
        {
            var red = Shapes.Mat(Shapes.Hex("#C8372D"), 0.5f);
            k.Block(Shapes.Mat(Shapes.Hex("#E2DED6"), 0.2f), at, V(30, 7, 16), 0, 0.5f);
            for (int i = 0; i < 3; i++) k.Box(Shapes.Mat(Shapes.Hex("#B8BEC6"), 0.5f), at + V(-9 + i * 9, 2.8f, -8.05f), V(7, 5.4f, 0.1f), 0, 0.5f);
            Jet.Letters(AirRoot, at + V(0, 6.2f, -8.2f), 180, "AIRPORT RESCUE  ·  FIRE", "#C8372D", 24, 1.0f);
            var truck = at + V(16, 0, -12);
            k.Block(red, truck, V(3.0f, 2.8f, 9.5f), 0, 0.5f);
            k.Block(Shapes.Mat(Shapes.Hex("#2A3542"), 0.9f), truck + V(0, 1.6f, 4.0f), V(2.8f, 1.0f, 1.2f), 0, 0.5f);
            foreach (var z in new[] { -3.2f, 0f, 3.2f }) foreach (var x in new[] { -1.5f, 1.5f }) k.Tube(Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f), truck + V(x - 0.2f, 0.6f, z), truck + V(x + 0.2f, 0.6f, z), 0.6f, 12, true);
        }

        static void BagCart(Kit k, Vector3 at, float yaw, System.Random rng)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            var tug = Shapes.Mat(Shapes.Hex("#F0C531"), 0.4f);
            k.Block(tug, at, V(1.6f, 1.0f, 2.4f), yaw, 0.5f);
            k.Block(Shapes.Mat(Shapes.Hex("#2A3542"), 0.6f), at + r * V(0, 1.0f, -0.5f), V(1.4f, 0.7f, 0.8f), yaw, 0.5f);
            string[] bags = { "#2B2B33", "#7A1F24", "#1F3E6B", "#5E4B8B", "#3B5D3A", "#C98F5E" };
            for (int c = 1; c <= 3; c++)
            {
                var p = at + r * V(0, 0, -c * 3.0f);
                k.Block(DarkSteel, p, V(1.5f, 0.5f, 2.4f), yaw, 0.5f);
                for (int b = 0; b < 5; b++)
                    k.Block(Shapes.Mat(Shapes.Hex(bags[rng.Next(bags.Length)]), 0.4f), p + r * V(-0.45f + (b % 2) * 0.9f, 0.5f + (b / 2) * 0.45f, -0.7f + (b % 3) * 0.7f), V(0.7f, 0.42f, 0.5f), yaw + rng.Next(-10, 10), 0.5f);
            }
        }

        static void Cone(Kit k, Vector3 at)
        {
            k.Cyl(Shapes.Mat(Shapes.Hex("#FF6A1F"), 0.4f), at, 0.22f, 0.7f, 8, true, 0.5f, 0.03f);
            k.Cyl(Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.4f), at + V(0, 0.35f, 0), 0.14f, 0.12f, 8, false, 0.5f, 0.12f);
        }

        static void FuelTruck(Kit k, Vector3 at, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            k.Block(Shapes.Mat(Shapes.Hex("#F4F5F7"), 0.6f), at + r * V(0, 0, 2.6f), V(2.5f, 2.4f, 2.2f), yaw, 0.5f);
            k.Tube(Shapes.Mat(Shapes.Hex("#C9CED8"), 0.85f), at + r * V(0, 2.0f, 1.3f), at + r * V(0, 2.0f, -4.6f), 1.15f, 14, true);
            k.Block(DarkSteel, at + r * V(0, 0, -1.2f), V(2.3f, 0.9f, 7.8f), yaw, 0.5f);
            foreach (var z in new[] { 2.6f, -2.0f, -3.6f }) foreach (var x in new[] { -1.2f, 1.2f }) k.Tube(Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f), at + r * V(x - 0.18f, 0.5f, z), at + r * V(x + 0.18f, 0.5f, z), 0.5f, 10, true);
        }
    }
}
