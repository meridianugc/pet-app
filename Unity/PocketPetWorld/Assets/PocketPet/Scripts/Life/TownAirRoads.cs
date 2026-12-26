using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The roads into Maple International, laid out like Denver's: a long divided boulevard comes in
    /// from the west across open prairie, curves north and splits into Terminal West and Terminal
    /// East. Each side has two levels at the curb, Departures up on a deck and Arrivals below it, that
    /// loop round their own garage and head back out. Terminal East's way out flies over the road
    /// in. A loop on the way out takes you back to the terminal, and Final Approach runs past the
    /// cell phone lot and back in to Arrivals.
    ///
    /// Everything mirrors about x 300, the middle of the terminal.
    public partial class Town
    {
        public const float BlvdInZ = 518, BlvdOutZ = 562, BlvdX = -118;
        public const float DeckLevel = 7, DepartWestX = 240, ArriveWestX = 253, DepartEastX = 360, ArriveEastX = 347, CurbS = 655, CurbN = 735;
        public Way AirIn, AirOut, AirWest, AirDepartW, AirArriveW, AirExitW, AirDepartE, AirArriveE, AirGarageE, AirReturn, AirCell;

        /// Called with the street grid: the one spot where the boulevard meets Ridge Road (until I-35 is built).
        void AirportRoads()
        {
            Roads.Add(new Road { Name = "Airport Boulevard", Horizontal = false, At = BlvdX, From = RidgeZ, To = 492, Width = 28 });
        }

        void AirportWays()
        {
            const float H = DeckLevel;
            AirIn = AddWay(new WayPen("Airport Boulevard", 7, 3, -111, 490, 0).Turn(28, 90).Go(480).Turn(50, -90).Go(12).Done());
            AirOut = AddWay(new WayPen("Airport Boulevard West", 7, 3, 150, 562, 270).Go(226).Turn(49, -90).Go(23).Done());
            AirWest = AddWay(new WayPen("Terminal West", 5.5f, 2, 130, 521.5f, 90).Go(66.5f).Turn(50, -90).Go(8).Done());
            AirDepartW = AddWay(new WayPen("West Departures", 6, 3, 246.5f, 571, 0).Shift(-6.5f, 29).Go(133).Turn(40, -180).Go(43).Shift(6.5f, 30).Go(10)
                .High(DepartWestX, 588, 0).High(DepartWestX, 668, H).High(DepartWestX, 733, H).High(160, 725, 0).Done());
            AirArriveW = AddWay(new WayPen("West Arrivals", 4, 2, 246.5f, 571, 0).Shift(6.5f, 29).Go(133).Turn(53, -180).Go(43).Shift(-6.5f, 30).Go(10).Done());
            AirExitW = AddWay(new WayPen("West Exit", 7, 3, 153.5f, 700, 180).Go(88).Turn(50, 90).Go(10).Done());
            AirDepartE = AddWay(new WayPen("East Departures", 6, 3, 447, 572, 0).Shift(-7, 30).Go(131).Turn(40, -180).Go(127).Turn(44, 90).Go(216)
                .High(440, 604, 0).High(440, 690, H).High(236, BlvdOutZ, H).High(150, BlvdOutZ, 0).Done());
            AirArriveE = AddWay(new WayPen("East Arrivals", 4, 2, 447, 572, 0).Shift(6, 30).Go(131).Turn(53, -180).Go(127).Turn(31, 90).Go(4).Shift(-13, 58).Go(8)
                .High(ArriveEastX, 655, 0).High(316, 575, H).Done());
            AirGarageE = AddWay(new WayPen("East Garage Exit", 4, 1, 380, 644, 180).Go(38).Turn(64, 90).Go(20).Shift(20, 50).Go(8)
                .High(380, 640, 0).High(296, 542, H).Done());
            AddWay(new WayPen("West Garage", 3.5f, 1, 243.5f, 571, 0).Shift(-19.5f, 36).Go(10).Done());
            AddWay(new WayPen("East Garage", 3.5f, 1, 444, 572, 0).Shift(-20, 34).Go(10).Done());
            AirReturn = AddWay(new WayPen("Return to Terminal", 4, 1, 80, 558.5f, 270).Go(75).Turn(18.5f, -180).Go(60).Done());
            AirCell = AddWay(new WayPen("Final Approach", 4, 1, 360, 514, 90).Go(200).Turn(22.5f, -180).Go(58).Turn(45, 90).Shift(-4, 25).Done());
        }

        /// Up at the Departures curb, stopped where a valet can take the car. side: 1 east, -1 west.
        public static bool AtDepartures(Vector3 p, out int side)
        {
            side = p.x < 300 ? -1 : 1;
            float x = side < 0 ? DepartWestX : DepartEastX;
            return p.y > DeckLevel - 1.5f && Mathf.Abs(p.x - x) < 6.5f && p.z > CurbS - 4 && p.z < CurbN + 22;
        }

        /// Where the valet leaves it: against the Arrivals curb right below, facing the way traffic runs.
        public static (Vector3 at, float yaw) ValetSpot(int side) => side < 0 ? (V(ArriveWestX + 2.6f, 0, 706), 0f) : (V(ArriveEastX - 2.6f, 0, 706), 180f);

        void AirLandside(Kit k)
        {
            int firstWay = Ways.Count;
            KeepWalksClear();
            AirportWays();
            DrawWays(AirRoot, firstWay);

            // ----- Open prairie: tall golden grass, with darker mown verges along the boulevard.
            var prairie = Shapes.Mat(Shapes.Hex("#B7A667"), 0.04f);
            var straw = Shapes.Mat(Shapes.Hex("#CDBB78"), 0.04f);
            var mown = Look.Lawn(0.35f);
            k.Ground(prairie, Rect.MinMaxRect(AirW + 1, 487, AirE - 1, TermN + 2), 0.002f, 0.1f);
            k.Ground(mown, Rect.MinMaxRect(170, 584, 432, TermN), 0.005f, 0.17f);
            Map.Add((Rect.MinMaxRect(AirW, NorthZ, AirE, TermN), Shapes.Hex("#B9B07A"), 1));
            var rng = new System.Random(77);
            float Rnd() => (float)rng.NextDouble();
            var lots = new List<Rect> { WestLot, EastLot, CellLot, Rect.MinMaxRect(158, 584, 442, 800), Rect.MinMaxRect(112, 652, 150, 668), Rect.MinMaxRect(538, 560, 552, 642), Rect.MinMaxRect(94, 526, 126, 554), EconomyWalkW, EconomyWalkE };
            bool Clear(float x, float z, float pad)
            {
                foreach (var r in lots) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return false;
                return !NearWay(x, z, pad);
            }
            // Tufts of tall grass: three thin blades each.
            for (int i = 0; i < 2600; i++)
            {
                float x = Mathf.Lerp(AirW + 3, 640, Rnd()), z = Mathf.Lerp(489, TermN - 4, Rnd());
                if (!Clear(x, z, 1.6f)) continue;
                float h = 0.45f + Rnd() * 0.65f, turn = Rnd() * 360;
                for (int b = 0; b < 3; b++)
                {
                    var o = Quaternion.Euler(0, turn + b * 120, 0) * Vector3.forward; var sideways = Way.Right(o) * 0.28f;
                    var foot = V(x, 0, z); var tip = foot + o * 0.35f + Vector3.up * h;
                    k.Tri(b == 0 ? straw : prairie, foot - sideways, tip, foot + sideways, Vector2.zero, Vector2.one, Vector2.right);
                    k.Tri(b == 0 ? straw : prairie, foot + sideways, tip, foot - sideways, Vector2.zero, Vector2.one, Vector2.right);
                }
            }
            // A few cottonwoods in clumps, not rows.
            foreach (var c in new[] { V(-60, 0, 640), V(-90, 0, 740), V(250, 0, 500), V(330, 0, 499), V(640, 0, 540), V(680, 0, 660), V(620, 0, 700), V(-20, 0, 780), V(690, 0, 760), V(30, 0, 498) })
                for (int i = 0; i < 4; i++)
                {
                    var at = c + V((Rnd() - 0.5f) * 26, 0, (Rnd() - 0.5f) * 16);
                    if (at.z > 488 && Clear(at.x, at.z, 3.5f)) Tree(at, 3.4f + Rnd(), 7 + Rnd() * 2);
                }

            // ----- Signs over the road, in the order you meet them.
            const string Green = "#1F6B45", Blue = "#1F4FA3", Gold = "#8A6A12";
            WayPanel Pn(float lat, float w, string text, string color, float? arrow = null) => new WayPanel { Lat = lat, Width = w, Text = text, Color = color, Arrow = arrow };
            float InAt(float x) => AirIn.Near(x, BlvdInZ);
            WayGantry(AirRoot, AirIn, InAt(-40), Pn(0, 11, "MAPLE INTERNATIONAL AIRPORT", Blue));
            WayGantry(AirRoot, AirIn, InAt(52), Pn(-3.6f, 7, "TERMINAL WEST\nLEFT LANE", Green, -45), Pn(3.6f, 7, "TERMINAL EAST\n2 RIGHT LANES", Green, 0));
            WayGantry(AirRoot, AirIn, InAt(140), Pn(-3.6f, 7, "TERMINAL WEST", Green, -45), Pn(3.6f, 7, "TERMINAL EAST", Green, 0));
            WayGantry(AirRoot, AirIn, InAt(335), Pn(-3.6f, 7, "TERMINAL EAST", Green, -45), Pn(3.6f, 7, "CELL PHONE LOT\nECONOMY EAST", Blue, 45));
            WayGantry(AirRoot, AirWest, AirWest.Near(222, 528), Pn(-3.8f, 7, "DEPARTURES\nWEST GARAGE", Green, -45), Pn(3.8f, 7, "ARRIVALS\nPICKUP", Gold, 45));
            WayGantry(AirRoot, AirIn, AirIn.Near(433, 534), Pn(-3.8f, 7, "DEPARTURES\nEAST GARAGE", Green, -45), Pn(3.8f, 7, "ARRIVALS\nPICKUP", Gold, 45));
            WayGantry(AirRoot, AirDepartW, AirDepartW.Near(DepartWestX, 652), Pn(0, 10, "DEPARTURES WEST  ·  MAPLE AIR  ·  SKYLINE", Green, 0));
            WayGantry(AirRoot, AirDepartE, AirDepartE.Near(DepartEastX, 737), Pn(0, 10, "DEPARTURES EAST  ·  AURELIA AIR  ·  NORDVIND", Green, 0));
            WayGantry(AirRoot, AirExitW, AirExitW.Near(153.5f, 688), Pn(-3.6f, 7, "AIRPORT EXIT", Green, 0), Pn(3.6f, 7, "ECONOMY WEST", Blue, 45));
            WayGantry(AirRoot, AirOut, AirOut.Near(98, BlvdOutZ), Pn(-3.6f, 7, "RETURN TO\nTERMINAL", Gold, -45), Pn(3.6f, 7, "RIDGE ROAD\nTHE STACK  ·  I-5", Green, 0));

            // ----- Lamps.
            WayLamps(AirRoot, AirIn, 60, 520, 46, 1);
            WayLamps(AirRoot, AirOut, 20, 300, 46, 1);
            WayLamps(AirRoot, AirExitW, 6, 90, 40, -1);
            WayLamps(AirRoot, AirCell, 60, 330, 46, 1);
            WayLamps(AirRoot, AirDepartW, 40, 280, 40, -1);
            WayLamps(AirRoot, AirDepartE, 40, 660, 44, -1);

            // ----- Parking: two economy lots, the cell phone lot, and a real garage on each side.
            ParkingLot(WestLot, true); ParkingLot(EastLot, true); ParkingLot(CellLot, true);
            void Post(Vector3 at, float yaw, string text, string color, float w)
            {
                Sign(at + V(0, 3.1f, 0), yaw, text, color, w, 0.95f, AirRoot);
                k.Cyl(Pole, at, 0.09f, 2.7f, 8);
                Solids.Add(new Rect(at.x - 0.25f, at.z - 0.25f, 0.5f, 0.5f));
            }
            var tar = Look.Asphalt();
            k.Ground(tar, Rect.MinMaxRect(111, 654, 147.5f, 666), 0.013f, 0.5f);      // into Economy West
            k.Ground(tar, Rect.MinMaxRect(540, 562, 550, 641), 0.013f, 0.5f);          // into the cell lot and on to Economy East
            Post(V(132, 0, 651.5f), 0, "ECONOMY WEST  $9/DAY", "#1F4FA3", 5.4f);
            Post(V(537.5f, 0, 566), 90, "CELL PHONE LOT", "#3B4A63", 4.2f);
            Post(V(552.5f, 0, 632), 180, "ECONOMY EAST  $9/DAY", "#1F4FA3", 5.4f);
            LotCars(k, WestLot, rng); LotCars(k, EastLot, rng);
            // The courts in front of the garages: in off the slip road, out to the west or up the ramp.
            var paving = Look.Concrete(0.35f);
            k.Ground(tar, Rect.MinMaxRect(158, 610, 230, 640), 0.013f, 0.5f);
            k.Ground(tar, Rect.MinMaxRect(374, 610, 431, 640), 0.013f, 0.5f);
            AddGarage(3, "Terminal West Garage", Rect.MinMaxRect(172, 642, 228, 700), new Vector2(178, 652), 5, "#C8372D", 1);
            AddGarage(4, "Terminal East Garage", Rect.MinMaxRect(374, 642, 428, 700), new Vector2(378, 652), 5, "#0F6E66", -1);
            AirWalks(k);
            Pins.Add((new Vector2(CellLot.center.x, CellLot.center.y), Shapes.Hex("#3B4A63"), "Cell phone lot"));

            // ----- The big blue capybara, reared up in the middle of the boulevard, eyes lit red.
            BlueCapy(k, V(110, 0, 540));

            // A stone welcome wall where the boulevard starts.
            var welcome = V(-70, 0, 540);
            k.Block(Stone("#9C8F7A"), welcome, V(2.4f, 1.6f, 15), 0, 0.5f);
            k.Block(Stone("#7F7463"), welcome + V(0.5f, 0, 0), V(1.2f, 4.2f, 13.6f), 0, 0.5f);
            Sign(welcome + V(-0.35f, 2.9f, 0), 270, "MAPLE INTERNATIONAL", "#1C2A44", 12.8f, 1.7f, AirRoot);
            Solids.Add(new Rect(welcome.x - 1.4f, welcome.z - 7.6f, 2.8f, 15.2f));

            AirRoot.gameObject.AddComponent<WayTraffic>().Begin(this);
        }

        static readonly Rect WestLot = Rect.MinMaxRect(10, 600, 112, 740), EastLot = Rect.MinMaxRect(480, 640, 600, 760), CellLot = Rect.MinMaxRect(500, 574, 590, 622);

        /// Simple parked cars in rows, so the lots read as full from the air (they're solid too).
        void LotCars(Kit k, Rect lot, System.Random rng)
        {
            string[] paints = { "#2E3138", "#C7CCD3", "#7A1F24", "#1F3E6B", "#F4F5F7", "#3B5D3A", "#8A8F98" };
            var glass = Shapes.Mat(Shapes.Hex("#28323C"), 0.9f); var tire = Shapes.Mat(Shapes.Hex("#1A1A1C"), 0.2f);
            for (float z = lot.yMin + 40; z < lot.yMax - 6; z += 18)
                for (float x = lot.xMin + 5; x < lot.xMax - 4; x += 3.1f)
                {
                    if (rng.NextDouble() < 0.45) continue;
                    if (x > 538 && x < 552) continue;
                    var at = V(x, 0, z);
                    k.Block(Shapes.Mat(Shapes.Hex(paints[rng.Next(paints.Length)]), 0.65f), at + V(0, 0.3f, 0), V(1.8f, 0.62f, 4.3f), 0, 0.5f);
                    k.Block(glass, at + V(0, 0.92f, -0.2f), V(1.55f, 0.5f, 2.2f), 0, 0.5f);
                    foreach (var wx in new[] { -0.85f, 0.85f }) foreach (var wz in new[] { -1.35f, 1.35f }) k.Tube(tire, at + V(wx - 0.1f, 0.33f, wz), at + V(wx + 0.1f, 0.33f, wz), 0.33f, 8, true);
                    Solids.Add(new Rect(x - 0.95f, z - 2.2f, 1.9f, 4.4f));
                }
        }

        /// Every big airport has one odd statue everybody has a theory about. Ours is a 10 m blue
        /// capybara on its hind legs, and its eyes glow at night.
        /// The statue and the hollow in its foot (LifeUnder.cs opens it): the outer slab, the round door inside, and the eyes.
        public static readonly Vector3 CapyAt = new Vector3(110, 0, 540);
        public static Transform CapyDoor, CapyInner; public static Vector3 CapyDoorHome;
        public static readonly List<Transform> CapyEyes = new List<Transform>();

        /// A drum of stone you'd walk past every day, with a way in at the back and a round room in the middle.
        void CapyFoot(Kit k, Vector3 at)
        {
            var stone = Stone("#A2967F"); var low = Stone("#8C8172"); const float R = 3.7f, H = 3.0f, half = 0.72f; float open = Mathf.Asin(half / R) * Mathf.Rad2Deg;
            k.Disc(low, at + V(0, 0.025f, 0), 4.6f, 32); k.Ring(low, at, 4.6f, 0.025f, 32);
            k.Ring(stone, at, R, H, 40, open, 360 - open); k.Cyl(low, at + V(0, H, 0), 3.95f, 0.4f, 32); k.Ring(low, at + V(0, 0, 0), R + 0.12f, 0.35f, 40, open, 360 - open);
            for (int i = 1; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(low, at + V(Mathf.Cos(a) * (R + 0.04f), 1.65f, Mathf.Sin(a) * (R + 0.04f)), V(0.16f, 2.7f, 0.3f), -a * Mathf.Rad2Deg, 0.5f); }
            foreach (var s in new[] { -1f, 1f }) k.Box(stone, at + V(2.52f, H / 2, s * (half + 0.08f)), V(2.3f, H, 0.16f), 0, 0.5f);
            k.Box(stone, at + V(2.52f, 2.75f, 0), V(2.2f, 0.5f, half * 2), 0, 0.5f, true, true); k.Box(low, at + V(2.52f, 0.02f, 0), V(2.4f, 0.03f, half * 2), 0, 0.5f);
            Workplace.PlateWall(k, at, H, true, 90); Workplace.Plate(k, at, 270);
            foreach (var s in new[] { -1f, 1f }) k.Box(stone, at + V(1.44f, H / 2, s * 0.68f), V(0.2f, H, 0.2f), 0, 0.5f);
            // The underside of the cap: over the round room, and the shadow line all the way round.
            for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16, b = (i + 1) * Mathf.PI / 16; k.Tri(low, at + V(0, H, 0), at + V(Mathf.Cos(a) * 3.95f, H, Mathf.Sin(a) * 3.95f), at + V(Mathf.Cos(b) * 3.95f, H, Mathf.Sin(b) * 3.95f), Vector2.zero, Vector2.up, Vector2.right); }
            var d = new Kit(); d.Box(stone, V(0, 1.27f, 0), V(0.22f, 2.5f, half * 2 - 0.02f), 0, 0.5f, true, true);
            Workplace.Lizard(d, Shapes.Mat(Shapes.Hex("#5E5648"), 0.1f), V(0.115f, 1.5f, 0), Quaternion.Euler(0, 270, 0), 0.5f);
            CapyDoor = d.Build(AirRoot, "Statue slab", false).transform; CapyDoorHome = CapyDoor.localPosition = AirRoot.InverseTransformPoint(at + V(3.62f, 0, 0));
            CapyInner = Workplace.PlateDoor(AirRoot, 90).transform; CapyInner.position = at;
            var lamp = new GameObject("Statue light").AddComponent<Light>(); lamp.transform.SetParent(AirRoot, false); lamp.transform.position = at + V(0, 2.4f, 0); lamp.type = LightType.Point; lamp.range = 4; lamp.intensity = 1.7f; lamp.color = Shapes.Hex("#8FB4FF"); lamp.shadows = LightShadows.None;
        }

        void BlueCapy(Kit k, Vector3 at)
        {
            var blue = Shapes.Mat(Shapes.Hex("#2C5FD0"), 0.75f); var dark = Shapes.Mat(Shapes.Hex("#183A8C"), 0.6f);
            var g = new GameObject("Blue capybara").transform;
            g.SetParent(AirRoot, false); g.position = at; g.rotation = Quaternion.Euler(0, 270, 0);      // faces the cars coming in
            CapyFoot(k, at); CapyEyes.Clear(); g.position += V(0, 2, 0);
            void Blob(Vector3 p, Vector3 size, float tilt, Material m)
            {
                var b = Shapes.Ball(g, p, 1, m, "Statue");
                b.transform.localScale = size; b.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
            }
            Blob(V(0, 4.3f, -0.4f), V(4.0f, 6.4f, 4.0f), 14, blue);            // body, leaning back
            Blob(V(0, 7.0f, 0.5f), V(3.2f, 4.0f, 3.0f), 8, blue);              // chest
            Blob(V(0, 9.4f, 1.0f), V(2.5f, 2.5f, 2.9f), 0, blue);              // head
            Blob(V(0, 9.0f, 2.3f), V(2.1f, 1.9f, 2.6f), 0, blue);              // the long square muzzle
            Blob(V(0, 9.4f, 3.45f), V(1.3f, 0.7f, 0.6f), 0, dark);             // nose
            foreach (var s in new[] { -1f, 1f })
            {
                Blob(V(s * 0.95f, 10.65f, 0.5f), V(0.65f, 0.8f, 0.4f), -10, dark);   // ears
                Blob(V(s * 1.5f, 2.5f, 0.5f), V(1.7f, 2.6f, 3.0f), 0, blue);         // haunches
                Blob(V(s * 1.5f, 1.65f, 1.7f), V(1.0f, 0.7f, 2.0f), 0, dark);        // feet
                Blob(V(s * 1.35f, 6.9f, 2.2f), V(0.95f, 0.95f, 2.7f), -28, blue);    // front legs, pawing the air
                Blob(V(s * 1.35f, 7.5f, 3.5f), V(0.8f, 0.8f, 0.8f), 0, dark);
                var eye = Shapes.Ball(g, V(s * 1.12f, 9.85f, 1.75f), 0.42f, Shapes.Glow(Shapes.Hex("#FF2A1A")), "Eye");
                eye.transform.localScale = Vector3.one * 0.42f; CapyEyes.Add(eye.transform);
            }
            Solids.Add(new Rect(at.x - 4.2f, at.z - 4.2f, 8.4f, 8.4f));
            Pins.Add((new Vector2(at.x, at.z), Shapes.Hex("#2C5FD0"), "The Blue Capybara"));
        }
    }
}
