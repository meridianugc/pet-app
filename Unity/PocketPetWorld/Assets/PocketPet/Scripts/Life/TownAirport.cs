using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Maple International Airport, north of the Stack off Ridge Road. The roads in, the parking and
    /// the prairie are in TownAirRoads. The terminal is a long glass hall between two curbs under an
    /// arched roof. Behind
    /// the terminal, past the fence: Concourses A, B and C (TownConcourses), the taxiways between
    /// them, an 820 m runway with
    /// its markings and approach lights, the control tower, hangars and the fire station.
    public partial class Town
    {
        public const float NorthZ = 500, AirW = -140, AirE = 740, AirN = 1260;
        public const float TermW = 262, TermE = 338, TermS = 620, TermN = 800;
        public const float TaxiZ = 1192, RunwayZ = 1233, RunwayW0 = -110, RunwayW1 = 710, RunwayWidth = 42;
        public static readonly Rect AirportArea = Rect.MinMaxRect(AirW, NorthZ, AirE, AirN);
        public static readonly Vector3 TerminalDoor = new Vector3(300, 0, TermS - 0.2f);
        public static readonly Vector3 TerminalStand = new Vector3(300, 0, TermS - 1.4f);
        public static readonly Vector3 TaxiStand = new Vector3(TermW - 4.2f, 0, 676);
        /// Every door along the two Arrivals curbs, 400 to 408 on the west side and 401 to 409 on the
        /// east: where you stand, the way you face going in and the number over it. The two in the middle
        /// come first (404 west, 405 east).
        public static readonly (Vector3 door, Vector3 stand, float face, int number)[] CurbDoors = CurbDoorList();
        const int CurbDoorCount = 5;
        static float CurbDoorZ(int i) => TermS + 46 + 20 * i;

        static (Vector3, Vector3, float, int)[] CurbDoorList()
        {
            var list = new List<(Vector3, Vector3, float, int)>();
            foreach (int i in new[] { 2, 0, 1, 3, 4 })
                foreach (int s in new[] { -1, 1 })
                {
                    float wall = s < 0 ? TermW : TermE, z = CurbDoorZ(i);
                    list.Add((new Vector3(wall + s * 0.3f, 0, z), new Vector3(wall + s * 1.6f, 0, z), s < 0 ? 90 : 270, (s < 0 ? 400 : 401) + 2 * i));
                }
            return list.ToArray();
        }
        /// Gate stands: where each parked jet's root sits, its yaw, and its gate name.
        public static readonly List<(Vector3 at, float yaw, string gate)> Gates = new List<(Vector3, float, string)>();
        public readonly List<Transform> ParkedJets = new List<Transform>();
        /// Stands nobody's at, which the tower sends planes to.
        public static readonly List<(Vector3 at, float yaw, string gate)> FreeStands = new List<(Vector3, float, string)>();
        public Transform AirRoot { get; private set; }
        public AirTraffic Jets { get; private set; }

        static readonly Material AirGlass = Shapes.Mat(Shapes.Hex("#7FA6C0"), 0.95f);
        static readonly Material Steel = Shapes.Mat(Shapes.Hex("#C7CCD3"), 0.75f);
        static readonly Material DarkSteel = Shapes.Mat(Shapes.Hex("#4A515C"), 0.6f);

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
            Wall(V(AirW, 0, NorthZ), V(AirW, 0, RunwayZ - 34));      // open to the north of that: the taxiway to the long runway goes out there
            new GameObject("Taxiway gate").AddComponent<TaxiGate>().Begin(root, V(AirW, 0, RunwayZ), RunwayZ - 34, AirN);
            Wall(V(AirE, 0, NorthZ), V(AirE, 0, AirN));
            Wall(V(AirW, 0, AirN), V(AirE, 0, AirN));
            Map.Add((AirportArea, Shapes.Hex("#8FB27F"), 0));

            AirLandside(k);
            Pins.Add((new Vector2(300, 612), Shapes.Hex("#2D6CDF"), "Airport"));

            Terminal(k);

            // ----- Airside: apron, pier, taxiway, runway.
            // (with a hole where the cargo ramp comes up)
            foreach (var r in CargoTunnel.Around(Rect.MinMaxRect(AirW + 1, TermN, AirE - 1, TaxiZ - 12))) k.Ground(grass, r, 0.008f, 0.12f);
            foreach (var r in CargoTunnel.Around(Rect.MinMaxRect(-38, TermN, 638, TaxiZ - 12))) k.Ground(apron, r, 0.05f, 0.05f);
            // Taxiways round and between the concourses, and the lane under the footbridge.
            void Taxi(float xa, float za, float xb, float zb)
            {
                bool east = Mathf.Abs(xb - xa) > Mathf.Abs(zb - za); const float w = 10;
                var r = Rect.MinMaxRect(Mathf.Min(xa, xb) - w, Mathf.Min(za, zb) - w, Mathf.Max(xa, xb) + w, Mathf.Max(za, zb) + w); k.Ground(tarmac, r, east ? 0.08f : 0.1f, 0.25f);
                k.Box(yellow, V((xa + xb) / 2, 0.13f, (za + zb) / 2), east ? V(xb - xa, 0.01f, 0.35f) : V(0.35f, 0.01f, zb - za), 0, 0.5f);
                for (float d = 0; d <= (east ? xb - xa : zb - za); d += 25) foreach (int s in new[] { -1, 1 }) k.Box(Shapes.Glow(Shapes.Hex("#3D7BFF")), east ? V(xa + d, 0.2f, za + s * (w + 0.6f)) : V(xa + s * (w + 0.6f), 0.2f, za + d), V(0.2f, 0.3f, 0.2f), 0, 0.5f);
                Map.Add((r, Shapes.Hex("#7E828A"), 2));
            }
            Taxi(-48, 826, 648, 826); Taxi(-48, 937, 648, 937); Taxi(-48, 1083, 648, 1083); Taxi(-48, 826, -48, 1180); Taxi(648, 826, 648, 1180);
            k.Ground(tarmac, Rect.MinMaxRect(AirW + 1, TaxiZ - 12, AirE - 1, TaxiZ + 12), 0.085f, 0.25f);
            k.Ground(grass, Rect.MinMaxRect(AirW + 1, TaxiZ + 12, AirE - 1, AirN - 1), 0.008f, 0.12f);
            k.Ground(tarmac, Rect.MinMaxRect(RunwayW0, RunwayZ - RunwayWidth / 2, RunwayW1, RunwayZ + RunwayWidth / 2), 0.08f, 0.25f);
            Map.Add((Rect.MinMaxRect(AirW + 1, TermN, AirE - 1, TaxiZ + 12), Shapes.Hex("#B7B4AE"), 1));
            Map.Add((Rect.MinMaxRect(RunwayW0, RunwayZ - RunwayWidth / 2, RunwayW1, RunwayZ + RunwayWidth / 2), Shapes.Hex("#555A63"), 2));
            // Connectors from the taxiway onto the runway at both ends and the middle.
            foreach (var x in new[] { RunwayW0 + 20, 300f, RunwayW1 - 20 })
            {
                k.Ground(tarmac, Rect.MinMaxRect(x - 12, TaxiZ + 12, x + 12, RunwayZ - RunwayWidth / 2), 0.1f, 0.25f);
                k.Box(yellow, V(x, 0.13f, (TaxiZ + RunwayZ) / 2), V(0.35f, 0.01f, RunwayZ - TaxiZ - RunwayWidth / 2 - 12), 0, 0.5f);
                // Hold-short bars.
                for (int i = 0; i < 4; i++) k.Box(yellow, V(x, 0.13f, RunwayZ - RunwayWidth / 2 - 6 - i * 0.6f), V(20, 0.01f, 0.25f), 0, 0.5f);
            }
            k.Box(yellow, V(300, 0.13f, TaxiZ), V(RunwayW1 - RunwayW0 + 60, 0.01f, 0.35f), 0, 0.5f);   // taxiway centerline
            // Runway markings: threshold piano keys, numbers, centerline dashes, edge lines, aiming points.
            k.Box(paint, V(300, 0.13f, RunwayZ - RunwayWidth / 2 + 1.2f), V(RunwayW1 - RunwayW0 - 4, 0.01f, 0.9f), 0, 0.5f);
            k.Box(paint, V(300, 0.13f, RunwayZ + RunwayWidth / 2 - 1.2f), V(RunwayW1 - RunwayW0 - 4, 0.01f, 0.9f), 0, 0.5f);
            for (float x = RunwayW0 + 70; x < RunwayW1 - 70; x += 50) k.Box(paint, V(x, 0.13f, RunwayZ), V(30, 0.01f, 0.9f), 0, 0.5f);
            foreach (var (x0, dir) in new[] { (RunwayW0, 1f), (RunwayW1, -1f) })
            {
                for (int i = 0; i < 12; i++)
                {
                    float z = RunwayZ - RunwayWidth / 2 + 3.5f + i * 3.5f;
                    if (i == 5 || i == 6) continue;
                    k.Box(paint, V(x0 + dir * 16, 0.13f, z), V(28, 0.01f, 1.8f), 0, 0.5f);
                }
                k.Box(paint, V(x0 + dir * 150, 0.13f, RunwayZ - 9), V(45, 0.01f, 5), 0, 0.5f);   // aiming point blocks
                k.Box(paint, V(x0 + dir * 150, 0.13f, RunwayZ + 9), V(45, 0.01f, 5), 0, 0.5f);
                // Approach lights out past the end, on little posts.
                for (int i = 1; i < 9; i++)
                {
                    var p = V(x0 - dir * i * 7, 0, RunwayZ);
                    if (p.x < AirW + 3 || p.x > AirE - 3) continue;
                    k.Box(DarkSteel, p + V(0, 0.5f, 0), V(0.2f, 1.0f, 0.2f), 0, 0.5f);
                    k.Box(Shapes.Glow(Shapes.Hex("#FFF5D6")), p + V(0, 1.05f, 0), V(0.3f, 0.12f, 6f), 0, 0.5f);
                }
            }
            RunwayNumbers(RunwayW0 + 46, 90, "08");
            RunwayNumbers(RunwayW1 - 46, 270, "26");
            // Edge lights every 30 m.
            for (float x = RunwayW0; x <= RunwayW1; x += 30)
                foreach (var s in new[] { -1f, 1f })
                    k.Box(Shapes.Glow(Shapes.Hex("#FFF1C9")), V(x, 0.25f, RunwayZ + s * (RunwayWidth / 2 + 1.2f)), V(0.25f, 0.35f, 0.25f), 0, 0.5f);
            for (float x = AirW + 10; x <= AirE - 10; x += 25)
                foreach (var s in new[] { 1f })
                    k.Box(Shapes.Glow(Shapes.Hex("#3D7BFF")), V(x, 0.2f, TaxiZ + s * 12.6f), V(0.2f, 0.3f, 0.2f), 0, 0.5f);

            // Airside fence along the back of the landside, either side of the terminal.
            AirFence(k, AirW + 1, TermW - 2, TermN + 3);
            AirFence(k, TermE + 2, AirE - 1, TermN + 3);
            Solids.Add(Rect.MinMaxRect(AirW, TermN + 2.7f, TermW - 2, TermN + 3.3f));
            Solids.Add(Rect.MinMaxRect(TermE + 2, TermN + 2.7f, AirE, TermN + 3.3f));

            DrawConcourses(k);
            Airfield(k);
            AirsideWalls();
            Solids.Add(Rect.MinMaxRect(TermW - 2, TermN - 0.5f, TermE + 2, TermN + 3.4f));      // no dead end between the terminal and the ramp

            Cargo();

            k.Build(AirRoot, "Airport parts", true, true);
            var moving = new GameObject("Air traffic"); moving.transform.SetParent(AirRoot, false); Jets = moving.AddComponent<AirTraffic>(); Jets.Begin();
        }

        /// Behind the fence you can walk about wherever a jet bridge's steps or your own plane let you down, so only what stands
        /// there stops you: the concourses, the hangars, the tower, the footbridge's legs. (It used to be one block from fence to fence.)
        void AirsideWalls()
        {
            void At(float x, float z, float hx, float hz) => Solids.Add(Rect.MinMaxRect(x - hx, z - hz, x + hx, z + hz));
            foreach (var (z, x0, x1, _) in Concourses) Solids.Add(Rect.MinMaxRect(x0, z - ConHalf + 1.5f, x1, z + ConHalf - 1.5f));
            foreach (var (x, z) in new[] { (606f, 1010f), (606f, 1138f), (-5f, 881f), (-5f, 1010f) }) At(x, z, 23, 35);
            At(0, 1138, 15, 8); At(16, 1126, 1.5f, 4.8f);      // the fire station and its truck
            SolidRound(new Vector2(TowerAt.x, TowerAt.z), 4.2f, 4.2f); At(TowerAt.x + 10, TowerAt.z, 8, 6); At(540, 1140, 0.8f, 0.8f);
            float z1 = Concourses[0].z - ConHalf + 2; At(BridgeX, z1 + 4, 8, 5.5f); foreach (float z in new[] { TermN + 7, z1 - 5 }) SolidRound(new Vector2(BridgeX, z), 0.9f, 0.9f);
            Solids.Add(Rect.MinMaxRect(AirW - 0.3f, RunwayZ - 34, AirW + 0.3f, AirN));      // the taxiway gate opens for planes only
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

        /// A long glass hall running north, with a curb down each side: Arrivals on the ground,
        /// Departures one floor up on a walkway level with the deck. White fabric peaks cover it all.
        void Terminal(Kit k)
        {
            float x0 = TermW, x1 = TermE, z0 = TermS, z1 = TermN, h = 17, mid = (x0 + x1) / 2, cz = (z0 + z1) / 2, L = z1 - z0;
            const float F2 = DeckLevel;
            var slabs = EuroTex.Slabs("#CFCBC2");
            var panel = Shapes.Mat(Shapes.Hex("#DADDE2"), 0.35f);
            var dark = Shapes.Mat(Shapes.Hex("#2A3542"), 0.95f);
            var warm = Shapes.Glow(Shapes.Hex("#FFE9C4"));
            // The plaza at the south end, and the sidewalks along both curbs.
            k.Ground(slabs, Rect.MinMaxRect(x0 - 5, 583, x1 - 22, z0), 0.03f, 0.5f);
            k.Ground(slabs, Rect.MinMaxRect(x1 - 22, 600, x1, z0), 0.03f, 0.5f);
            foreach (int s in new[] { -1, 1 })
            {
                float wall = s < 0 ? x0 : x1, face = s < 0 ? 270 : 90, deck = 300 + s * 54, lane = 300 + s * 43;
                Rect Band(float a, float b, float za, float zb) => Rect.MinMaxRect(Mathf.Min(wall + s * a, wall + s * b), za, Mathf.Max(wall + s * a, wall + s * b), zb);
                k.Ground(slabs, Band(0, 5, z0, z1 - 4), 0.035f, 0.5f);
                // Glass from floor to roof, mullions every 4 m, a deep band at the Departures floor.
                k.Box(AirGlass, V(wall, h / 2, cz), V(0.3f, h, L), 0, 0.05f);
                for (float z = z0; z <= z1 + 0.1f; z += 4) k.Box(Steel, V(wall + s * 0.2f, h / 2, z), V(0.34f, h, 0.18f), 0, 0.5f);
                foreach (var y in new[] { 3.4f, 10.4f, 13.8f }) k.Box(Steel, V(wall + s * 0.2f, y, cz), V(0.3f, 0.2f, L), 0, 0.5f);
                k.Box(panel, V(wall + s * 0.15f, F2 - 0.45f, cz), V(0.5f, 1.3f, L), 0, 0.5f);
                // The Departures walkway, from the glass out to the deck: it covers the Arrivals lanes.
                float a0 = CurbS, a1 = CurbN + 8, w = Mathf.Abs(deck - wall), c = (deck + wall) / 2;
                k.Box(slabs, V(c, F2 + 0.02f, (a0 + a1) / 2), V(w, 0.12f, a1 - a0), 0, 0.5f);
                k.Box(DeckSide, V(c, F2 - 0.4f, (a0 + a1) / 2), V(w, 0.72f, a1 - a0), 0, 0.5f, false, true);
                for (float z = a0 + 5; z < a1; z += 14)
                {
                    float px = 300 + s * 52.5f;      // between the Arrivals lanes and the deck
                    k.Cyl(DeckSide, V(px, 0, z), 0.5f, F2 - 0.7f, 14, false);
                    pierRects.Add(new Rect(px - 0.6f, z - 0.6f, 1.2f, 1.2f));
                    Solids.Add(new Rect(px - 0.5f, z - 0.5f, 1, 1));
                    k.Box(warm, V(lane, F2 - 0.79f, z + 7), V(0.35f, 0.06f, 5), 0, 0.5f, false, true);
                    k.Box(warm, V(wall + s * 2.5f, F2 - 0.79f, z + 7), V(0.35f, 0.06f, 5), 0, 0.5f, false, true);
                }
                // Railings at the ends of the walkway, bollards along the deck, benches and planters up there.
                foreach (var z in new[] { a0, a1 }) { k.Box(AirGlass, V(c, F2 + 0.6f, z), V(w, 1.1f, 0.06f), 0, 0.5f); k.Box(Steel, V(c, F2 + 1.17f, z), V(w, 0.06f, 0.1f), 0, 0.5f); }
                for (float z = a0 + 1.5f; z < a1; z += 3) k.Cyl(DarkSteel, V(deck - s * 0.5f, F2 + 0.08f, z), 0.13f, 0.95f, 8);
                for (float z = a0 + 10; z < a1 - 6; z += 16)
                {
                    k.Box(DarkSteel, V(wall + s * 4, F2 + 0.5f, z), V(0.6f, 0.08f, 2.4f), 0, 0.5f, true, true);
                    k.Box(DarkSteel, V(wall + s * 4, F2 + 0.28f, z), V(0.5f, 0.4f, 0.1f), 0, 0.5f);
                    k.Block(Stone("#9C8F7A"), V(wall + s * 4, F2 + 0.08f, z + 5), V(1.1f, 0.7f, 2.2f), 0, 0.5f);
                    k.Dome(Shapes.Mat(Shapes.Hex("#5C8A4A"), 0.08f), V(wall + s * 4, F2 + 0.7f, z + 5), 0.95f, 0.8f, 10, 4);
                }
                // Curbside at Arrivals: bollards by the lane, benches against the glass.
                for (float z = z0 + 32; z < z1 - 12; z += 4) k.Cyl(DarkSteel, V(wall + s * 4.7f, 0, z), 0.13f, 0.9f, 8);
                for (float z = z0 + 38; z < z1 - 20; z += 20) { k.Box(DarkSteel, V(wall + s * 1.1f, 0.45f, z), V(0.6f, 0.08f, 2.4f), 0, 0.5f, true, true); k.Box(DarkSteel, V(wall + s * 1.1f, 0.22f, z), V(0.5f, 0.44f, 0.1f), 0, 0.5f); }
                // Doors on both floors, every 20 m, with a lit number over each (odd east, even west).
                int num = s < 0 ? 600 : 601;
                for (int i = 0; i < CurbDoorCount; i++)
                {
                    float z = CurbDoorZ(i);
                    foreach (var y in new[] { 0.03f, F2 + 0.08f })
                    {
                        k.Box(dark, V(wall + s * 0.32f, y + 1.4f, z), V(0.1f, 2.8f, 3.6f), 0, 0.5f);
                        k.Box(Steel, V(wall + s * 0.36f, y + 2.95f, z), V(0.2f, 0.3f, 4), 0, 0.5f);
                        k.Box(Steel, V(wall + s * 0.38f, y + 1.4f, z), V(0.12f, 2.8f, 0.08f), 0, 0.5f);
                    }
                    Sign(V(wall + s * 0.75f, F2 + 3.75f, z), face, "DOOR " + num, "#1C2A44", 2.6f, 0.8f, AirRoot);
                    Sign(V(wall + s * 0.75f, 3.75f, z), face, "DOOR " + (num - 200), "#8A6A12", 2.6f, 0.8f, AirRoot);
                    num += 2;
                }
                Sign(V(wall + s * 0.75f, F2 + 5.2f, 700), face, s < 0 ? "TERMINAL WEST  ·  DEPARTURES" : "TERMINAL EAST  ·  DEPARTURES", "#1F6B45", 12, 1.1f, AirRoot);
                Sign(V(wall + s * 0.75f, 5.1f, 690), face, s < 0 ? "ARRIVALS WEST  ·  PICKUP" : "ARRIVALS EAST  ·  PICKUP", "#8A6A12", 9, 0.9f, AirRoot);
            }
            Sign(TaxiStand + V(0, 2.7f, 0), 270, "TAXI", "#F2C230", 1.8f, 0.6f, AirRoot);
            k.Cyl(DarkSteel, TaxiStand, 0.08f, 2.5f, 8);

            // The south front, facing the plaza: a wall of glass with your doors in the middle.
            k.Box(AirGlass, V(mid, h / 2, z0), V(x1 - x0, h, 0.3f), 0, 0.05f);
            for (float x = x0; x <= x1 + 0.1f; x += 4) k.Box(Steel, V(x, h / 2, z0 - 0.2f), V(0.18f, h, 0.34f), 0, 0.5f);
            foreach (var y in new[] { 4.6f, 10.4f, 13.8f }) k.Box(Steel, V(mid, y, z0 - 0.2f), V(x1 - x0, 0.22f, 0.3f), 0, 0.5f);
            foreach (var dx in new[] { -9f, 0f, 9f })
            {
                k.Box(dark, V(mid + dx, 1.4f, z0 - 0.35f), V(3.6f, 2.8f, 0.1f), 0, 0.5f);
                k.Box(Steel, V(mid + dx, 2.95f, z0 - 0.4f), V(4, 0.3f, 0.2f), 0, 0.5f);
                k.Box(Steel, V(mid + dx, 1.4f, z0 - 0.42f), V(0.08f, 2.8f, 0.12f), 0, 0.5f);
            }
            Sign(V(mid, 4.3f, z0 - 0.6f), 180, "CHECK-IN  ·  ALL GATES", "#1C2A44", 9, 0.9f, AirRoot);
            k.Box(panel, V(mid, 2.2f, z1), V(x1 - x0, 4.4f, 0.5f), 0, 0.5f); k.Box(AirGlass, V(mid, (h + 4.4f) / 2, z1), V(x1 - x0, h - 4.4f, 0.4f), 0, 0.05f);
            for (float x = x0; x <= x1 + 0.1f; x += 4) k.Box(Steel, V(x, h / 2 + 2, z1 + 0.25f), V(0.18f, h - 4, 0.34f), 0, 0.5f);
            foreach (var y in new[] { 4.6f, 9f, 13.4f }) k.Box(Steel, V(mid, y, z1 + 0.25f), V(x1 - x0, 0.24f, 0.3f), 0, 0.5f);
            for (float x = x0 + 8; x < x1; x += 12) if (Mathf.Abs(x - BridgeX) > 9) { k.Box(dark, V(x, 1.8f, z1 + 0.3f), V(6, 3.6f, 0.1f), 0, 0.5f); for (int q = 0; q < 5; q++) k.Box(Steel, V(x, 0.5f + q * 0.7f, z1 + 0.36f), V(6, 0.05f, 0.05f), 0, 0.5f); }     // baggage doors

            // The roof: white fabric on two rows of nine masts, and a smaller tent over each Departures curb.
            var over = Rect.MinMaxRect(x0 - 2.5f, z0 - 5, x1 + 2.5f, z1 + 3);
            var masts = TentRoof.Rows(Rect.MinMaxRect(x0, z0, x1, z1), new[] { mid - 20f, mid + 20f }, 9, 36, 31);
            const float low = 18.2f;
            TentRoof.Cloth(AirRoot, "Tent roof", over, masts, low, 17, 1.9f, true, false);
            TentRoof.Cloth(AirRoot, "Tent roof inside", over, masts, low - 0.12f, 17, 2.6f, false, true);
            TentRoof.Tips(k, Steel, masts);
            // At night the same cloth glows from the lights inside.
            var glow = TentRoof.Cloth(AirRoot, "Tent roof lit", over, masts, low + 0.1f, 17, 1.9f, true, true);
            LampGlows.Add(glow.GetComponent<Renderer>());
            foreach (var x in new[] { over.xMin, over.xMax }) k.Tube(Steel, V(x, low, over.yMin), V(x, low, over.yMax), 0.16f, 8);
            foreach (var z in new[] { over.yMin, over.yMax }) k.Tube(Steel, V(over.xMin, low, z), V(over.xMax, low, z), 0.16f, 8);
            foreach (int s in new[] { -1, 1 })
            {
                float inner = 300 + s * 39f, outer = 300 + s * 55f;
                var strip = Rect.MinMaxRect(Mathf.Min(inner, outer), CurbS - 3, Mathf.Max(inner, outer), CurbN + 11);
                var small = TentRoof.Rows(strip, new[] { 300 + s * 47f }, 7, 18.2f, 17.4f);
                TentRoof.Cloth(AirRoot, "Curb tent", strip, small, 13.2f, 8.5f, 1.3f, true, false);
                TentRoof.Cloth(AirRoot, "Curb tent inside", strip, small, 13.1f, 8.5f, 1.6f, false, true);
                TentRoof.Tips(k, Steel, small, 1.6f);
                foreach (var m in small)
                {
                    // Each peak hangs from a mast at the edge of the walkway, tied back to the wall.
                    k.Tube(Steel, V(300 + s * 51.5f, F2, m.z), V(300 + s * 51.5f, 14.2f, m.z), 0.17f, 8);
                    k.Tube(Steel, V(300 + s * 51.5f, 12.8f, m.z), V(m.x, m.y - 0.8f, m.z), 0.1f, 6);
                    k.Tube(Steel, V(300 + s * 38.3f, 13.4f, m.z), V(m.x, m.y - 0.8f, m.z), 0.08f, 6);
                }
                foreach (var x in new[] { inner, outer }) k.Tube(Steel, V(x, 13.2f, strip.yMin), V(x, 13.2f, strip.yMax), 0.1f, 6);
            }
            // Glass from the top of the walls up to the cloth, front, back and sides.
            const int n = 38;
            for (int i = 0; i < n; i++)
            {
                float xa = Mathf.Lerp(x0, x1, i / (float)n), xb = Mathf.Lerp(x0, x1, (i + 1) / (float)n);
                float ya = TentRoof.Height(xa, z0, masts, low, 17), yb = TentRoof.Height(xb, z0, masts, low, 17);
                k.Face(AirGlass, V(xa, h - 0.2f, z0), V(xa, ya, z0), V(xb, yb, z0), V(xb, h - 0.2f, z0), Vector2.one * 0.05f);
                ya = TentRoof.Height(xa, z1, masts, low, 17); yb = TentRoof.Height(xb, z1, masts, low, 17);
                k.Face(AirGlass, V(xb, h - 0.2f, z1), V(xb, yb, z1), V(xa, ya, z1), V(xa, h - 0.2f, z1), Vector2.one * 0.05f);
            }
            k.Box(AirGlass, V(x0, h + 0.6f, cz), V(0.2f, 1.4f, L), 0, 0.05f);
            k.Box(AirGlass, V(x1, h + 0.6f, cz), V(0.2f, 1.4f, L), 0, 0.05f);
            AirHotel(k);
            AirStation(k);
            Roofs.Add((Rect.MinMaxRect(x0, z0, x1, z1), 37));
            Solids.Add(Rect.MinMaxRect(x0 - 0.2f, z0 - 0.1f, x1 + 0.2f, z1 + 0.5f));
            Map.Add((Rect.MinMaxRect(x0, z0, x1, z1), Shapes.Hex("#E2E6EC"), 3));
        }

        void RunwayNumbers(float x, float yaw, string text, float z = RunwayZ)
        {
            var g = new GameObject("Runway " + text, typeof(RectTransform));
            g.transform.SetParent(AirRoot, false);
            var canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)g.transform;
            rt.sizeDelta = new Vector2(2600, 1800); rt.localScale = Vector3.one * 0.01f;
            rt.position = V(x, 0.14f, z);
            rt.rotation = Quaternion.Euler(90, yaw, 0);
            var label = Ui.Label("N", rt, text, 1500, Color.white, true);
            Ui.Stretch(label.rectTransform);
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

        /// An arched hangar with its doors facing yaw.
        void Hangar(Kit k, Vector3 at, string name, float yaw)
        {
            var wall = Shapes.Mat(Shapes.Hex("#C7CBD1"), 0.35f);
            var roof = Shapes.Mat(Shapes.Hex("#8C939D"), 0.45f);
            const float w = 70, d = 46, h = 16;
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, -z);
            k.Block(wall, at, V(w, h, d), yaw, 0.25f, false);
            for (int i = 0; i < 10; i++)
            {
                float a0 = Mathf.PI * i / 10, a1 = Mathf.PI * (i + 1) / 10;
                float za = -Mathf.Cos(a0) * d / 2, zb = -Mathf.Cos(a1) * d / 2, ya = h + Mathf.Sin(a0) * 6, yb = h + Mathf.Sin(a1) * 6;
                k.Face(roof, P(w / 2 + 0.5f, ya, za), P(w / 2 + 0.5f, yb, zb), P(-w / 2 - 0.5f, yb, zb), P(-w / 2 - 0.5f, ya, za), Vector2.one * 0.2f);
                k.Face(roof, P(-w / 2 - 0.5f, ya, za), P(-w / 2 - 0.5f, yb, zb), P(w / 2 + 0.5f, yb, zb), P(w / 2 + 0.5f, ya, za), Vector2.one * 0.2f);
                foreach (var x in new[] { -w / 2, w / 2 }) { k.Tri(wall, P(x, h, 0), P(x, ya, za), P(x, yb, zb), Vector2.zero, Vector2.up, Vector2.one); k.Tri(wall, P(x, h, 0), P(x, yb, zb), P(x, ya, za), Vector2.zero, Vector2.up, Vector2.one); }
            }
            // Big sliding doors, open a crack, and a lettered fascia.
            k.Box(Shapes.Mat(Shapes.Hex("#5B6573"), 0.4f), P(0, h / 2 - 1, -d / 2 - 0.05f), V(w - 6, h - 2, 0.2f), yaw, 0.25f);
            for (float x = -w / 2 + 3; x < w / 2 - 2; x += 8) k.Box(DarkSteel, P(x, h / 2 - 1, -d / 2 - 0.15f), V(0.2f, h - 2, 0.1f), yaw, 0.5f);
            Jet.Letters(AirRoot, P(0, h - 1.2f, -d / 2 - 0.3f), yaw, name, "#1C2A44", w - 10, 1.8f);
            // The other three sides: a color band, high windows, ribs, truck doors and air units.
            string hue = name.StartsWith("MAPLE") ? "#C8372D" : name.StartsWith("SUMMIT") ? "#C49A4A" : "#5E3FA8"; var band = Shapes.Mat(Shapes.Hex(hue), 0.4f);
            k.Box(band, at + V(0, h - 3.2f, 0), V(w + 0.2f, 1.2f, d + 0.12f), yaw, 0.5f); k.Box(AirGlass, at + V(0, h - 5.4f, 0), V(w + 0.16f, 1.6f, d + 0.1f), yaw, 0.1f);
            for (float x = -w / 2; x <= w / 2 + 0.1f; x += 5) k.Box(Steel, P(x, h / 2, d / 2 + 0.12f), V(0.3f, h, 0.24f), yaw, 0.5f);
            foreach (int e in new[] { -1, 1 }) for (float z = -d / 2; z <= d / 2 + 0.1f; z += 5.75f) k.Box(Steel, P(e * (w / 2 + 0.12f), h / 2, z), V(0.24f, h, 0.3f), yaw, 0.5f);
            for (float x = -w / 2 + 12.5f; x < w / 2 - 5; x += 15)
            {
                k.Box(DarkSteel, P(x, 2.4f, d / 2 + 0.2f), V(4.2f, 4.8f, 0.12f), yaw, 0.5f); for (int j = 1; j < 6; j++) k.Box(Steel, P(x, j * 0.8f, d / 2 + 0.28f), V(4.2f, 0.06f, 0.05f), yaw, 0.5f);
                k.Box(band, P(x, 5.3f, d / 2 + 0.8f), V(5, 0.15f, 1.4f), yaw, 0.5f, true, true); k.Block(Steel, P(x + 5, 0, d / 2 + 1.4f), V(2, 1.6f, 1.6f), yaw, 0.5f); k.Tube(Steel, P(x + 5, 1.6f, d / 2 + 0.9f), P(x + 5, 9.5f, d / 2 + 0.5f), 0.22f, 8, false);
            }
            bool side = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; var foot = side ? new Rect(at.x - d / 2, at.z - w / 2, d, w) : new Rect(at.x - w / 2, at.z - d / 2, w, d);
            Roofs.Add((foot, h + 6)); Map.Add((foot, Shapes.Hex("#C7CBD1"), 3));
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

        /// A tug and three loaded carts, drawn round the origin, nose to +z (for the ones that drive about).
        internal static void Train(Kit k, int seed) => BagCart(k, Vector3.zero, 0, new System.Random(seed));

        static void Cone(Kit k, Vector3 at)
        {
            k.Cyl(Shapes.Mat(Shapes.Hex("#FF6A1F"), 0.4f), at, 0.22f, 0.7f, 8, true, 0.5f, 0.03f);
            k.Cyl(Shapes.Mat(Shapes.Hex("#F4F4F0"), 0.4f), at + V(0, 0.35f, 0), 0.14f, 0.12f, 8, false, 0.5f, 0.12f);
        }

        static void FuelTruck(Kit k, Vector3 at, float yaw)
        {
            var r = Quaternion.Euler(0, yaw, 0);
            ParkedCars.Put("bl-tractor", at + r * V(0, 0, -0.2f), yaw, "#E9E8E4");
            k.Tube(Shapes.Mat(Shapes.Hex("#C9CED8"), 0.85f), at + r * V(0, 2.12f, -0.75f), at + r * V(0, 2.12f, -5.6f), 1.05f, 20, true); foreach (var z in new[] { -1.3f, -3.1f, -4.9f }) k.Tube(DarkSteel, at + r * V(0, 2.12f, z - 0.05f), at + r * V(0, 2.12f, z + 0.05f), 1.075f, 20, true);
            k.Box(DarkSteel, at + r * V(0, 1.0f, -3.2f), V(1.6f, 0.24f, 4.9f), yaw, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f), at + r * V(0, 0.95f, -5.7f), V(2.3f, 0.3f, 0.12f), yaw, 0.5f, true, true);
        }
    }
}
