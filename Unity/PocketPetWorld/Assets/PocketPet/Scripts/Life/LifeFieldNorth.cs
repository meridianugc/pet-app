using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Eastgate International, the outside: the terminal with its lit hall, the pier and its seven gates with planes being
    /// turned round, the tower, cargo, the fire station, and north of the railroad tunnel the North Field with your hangars,
    /// open stands, the fuel farm and the run-up pad. Vehicles drive the ramp and crews work on it while you're near.
    public partial class Life
    {
        /// Where a plane's nose stops: at a gate, and at a stand on the North Field.
        const float GateNose = 1612, NorthNose = 1606;
        static readonly float[] NorthStands = { 1580, 1625, 1670, 1715 };
        static Material fieldClear;

        AirYard FieldYard(Transform root)
        {
            if (fieldClear == null) fieldClear = PocketPet.Town.SeeThrough(new Color(0.72f, 0.84f, 0.90f, 0.15f));
            return new AirYard { Root = root, Solid = SolidBox, Top = Top, Clear = fieldClear, Sign = (at, yaw, text, hex, w, h) => Town.Sign(at, yaw, text, hex, w, h, root), Mast = (at, yaw) => FieldMast(root, at, yaw) };
        }

        /// Three floodlights on a tall mast. They come on after dark.
        void FieldMast(Transform root, Vector3 at, float yaw)
        {
            AirYard.Flood(root, at, yaw, Town.LampGlows);
            FieldSolid(new Rect(at.x - 0.35f, at.z - 0.35f, 0.7f, 0.7f)); Top(at.x - 0.3f, at.z - 0.3f, at.x + 0.3f, at.z + 0.3f, 0, 16);
        }

        /// The small things round the grass strip: where the pilots wait, the fuel pump, planters at the door; or, before you own it, what got left behind.
        void FieldStripBits(Kit k, Transform root, bool old)
        {
            var g = new Kit { Chart = true }; var wood = FM(old ? "#7C6A52" : "#A9794A", 0.2f); var dark = FM("#2A2F35", 0.4f); var steel = FM("#A3ABB3", 0.6f); var rust = FM("#7A4A32", 0.2f); float z0 = Town.FieldDoor.z;
            // Drums on a pallet by the hangar, some tires; rusty and tipped over on the old field.
            for (int i = 0; i < 5; i++) g.Box(wood, V3(1637.2f, 0.12f, 693.4f + i * 0.3f), V3(1.3f, 0.04f, 0.2f)); foreach (float x in new[] { -0.55f, 0, 0.55f }) g.Box(wood, V3(1637.2f + x, 0.05f, 694), V3(0.1f, 0.1f, 1.4f));
            for (int i = 0; i < 4; i++) { var at = V3(1636.9f + i % 2 * 0.62f, 0.14f, 693.7f + i / 2 * 0.62f); var m = old ? rust : FM(i % 2 == 0 ? "#2D5F8A" : "#E3B01F", 0.4f); g.Cyl(m, at, 0.29f, 0.86f, 14); foreach (float y in new[] { 0.28f, 0.56f }) g.Cyl(dark, at + V3(0, y, 0), 0.3f, 0.03f, 14, false); }
            SolidBox(1636.5f, 693.3f, 1637.9f, 694.7f);
            for (int i = 0; i < 3; i++) { var at = V3(1639.6f, i * 0.22f, 694.4f); g.Ring(FM("#1C1D1F", 0.2f), at + V3(0, 0.11f, 0), 0.34f, 0.12f, 16); } SolidBox(1639.1f, 693.9f, 1640.1f, 694.9f);
            if (old)
            {
                g.Tube(rust, V3(1643, 0.29f, 691.4f), V3(1643.8f, 0.29f, 691.0f), 0.29f, 14); for (int i = 0; i < 4; i++) g.Box(wood, V3(1645.6f, 0.05f + i * 0.09f, 693.6f), V3(2.6f - i * 0.3f, 0.07f, 0.22f), i * 9 - 12);
                SolidBox(1642.9f, 690.7f, 1643.9f, 691.7f); g.Build(root, "Left behind", true, true); return;
            }
            // The pump beside the tank: a cabinet with dials, a nozzle and its hose.
            var red = FM("#C4291F", 0.5f); var white = FM("#F4F5F7", 0.5f); var pump = V3(1672.2f, 0, 690); g.Box(FM("#8E9296", 0.2f), pump + V3(0, 0.08f, 0), V3(1.4f, 0.16f, 1.1f)); g.Box(red, pump + V3(0, 0.85f, 0), V3(0.8f, 1.4f, 0.55f)); g.Box(white, pump + V3(0, 1.62f, 0), V3(0.86f, 0.22f, 0.6f)); g.Box(dark, pump + V3(0, 1.22f, 0.28f), V3(0.6f, 0.36f, 0.03f)); g.Box(FG("#FFE9B8"), pump + V3(0, 1.26f, 0.3f), V3(0.46f, 0.14f, 0.01f));
            g.Tube(dark, pump + V3(0.4f, 0.7f, 0), pump + V3(0.66f, 0.2f, 0.2f), 0.025f, 6); g.Tube(dark, pump + V3(0.66f, 0.2f, 0.2f), pump + V3(0.62f, 0.95f, 0.05f), 0.025f, 6); g.Tube(steel, pump + V3(0.62f, 0.95f, 0.05f), pump + V3(0.46f, 1.14f, 0), 0.03f, 6); g.Tube(steel, V3(1669.6f, 0.3f, 690), V3(1671.8f, 0.3f, 690), 0.05f, 8); SolidBox(1671.5f, 689.4f, 1672.9f, 690.6f);
            g.Cyl(red, pump + V3(-1.1f, 0, 0.9f), 0.09f, 0.55f, 10); g.Cyl(dark, pump + V3(-1.1f, 0.55f, 0.9f), 0.04f, 0.09f, 8);
            // A picnic table under a striped umbrella, a bench against the office, a barrel grill.
            var t = V3(1648.5f, 0, 687); for (int i = 0; i < 4; i++) g.Box(wood, t + V3(0, 0.76f, -0.33f + i * 0.22f), V3(1.9f, 0.05f, 0.2f)); foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 2; i++) g.Box(wood, t + V3(0, 0.45f, e * (0.68f + i * 0.17f)), V3(1.9f, 0.05f, 0.15f)); foreach (int f in new[] { -1, 1 }) { g.Tube(wood, t + V3(f * 0.68f, 0.02f, e * 0.68f), t + V3(f * 0.68f, 0.72f, e * 0.2f), 0.045f, 6); g.Box(wood, t + V3(f * 0.68f, 0.41f, e * 0.5f), V3(0.07f, 0.08f, 0.72f)); } }
            g.Cyl(steel, t, 0.03f, 2.45f, 8); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6, b = (i + 1) * Mathf.PI / 6; Vector3 c = t + V3(0, 2.55f, 0), p = t + V3(Mathf.Cos(a) * 1.5f, 2.08f, Mathf.Sin(a) * 1.5f), q = t + V3(Mathf.Cos(b) * 1.5f, 2.08f, Mathf.Sin(b) * 1.5f); var m = i % 2 == 0 ? FM("#2D6CDF", 0.1f) : white; g.Tri(m, c, q, p, Vector2.zero, Vector2.up, Vector2.one); g.Tri(m, c, p, q, Vector2.zero, Vector2.up, Vector2.one); }
            foreach (var (dx, hex) in new[] { (-0.5f, "#FFFFFF"), (0.45f, "#C4291F") }) g.Cyl(FM(hex, 0.6f), t + V3(dx, 0.785f, 0.1f), 0.045f, 0.1f, 10); g.Box(FM("#E8D9A8", 0.2f), t + V3(-0.1f, 0.79f, -0.18f), V3(0.5f, 0.008f, 0.34f), 12);
            SolidBox(t.x - 0.98f, t.z - 0.95f, t.x + 0.98f, t.z + 0.95f);
            var bench = V3(1632, 0, z0 + 8.45f); for (int i = 0; i < 3; i++) g.Box(wood, bench + V3(0, 0.45f, -0.16f + i * 0.15f), V3(2.4f, 0.05f, 0.12f)); foreach (float x in new[] { -1f, 1f }) { g.Box(dark, bench + V3(x, 0.22f, 0), V3(0.07f, 0.44f, 0.42f)); } SolidBox(bench.x - 1.2f, bench.z - 0.24f, bench.x + 1.2f, bench.z + 0.24f);
            var grill = V3(1652.2f, 0, 686.4f); g.Tube(dark, grill + V3(-0.45f, 0.86f, 0), grill + V3(0.45f, 0.86f, 0), 0.3f, 16); g.Box(steel, grill + V3(0, 1.0f, 0.3f), V3(0.4f, 0.03f, 0.05f)); foreach (float x in new[] { -0.35f, 0.35f }) foreach (float z in new[] { -0.2f, 0.2f }) g.Tube(dark, grill + V3(x, 0, z), grill + V3(x, 0.66f, z * 0.6f), 0.025f, 6); g.Cyl(dark, grill + V3(0.3f, 1.12f, 0), 0.05f, 0.4f, 8); SolidBox(grill.x - 0.5f, grill.z - 0.35f, grill.x + 0.5f, grill.z + 0.35f);
            // Flower boxes either side of the front door.
            string[] flowers = { "#D8433B", "#F2C230", "#F4F5F7", "#C65AA0" }; foreach (int e in new[] { -1, 1 })
            {
                var b = V3(1640 + e * 2.1f, 0, z0 - 0.55f); g.Box(wood, b + V3(0, 0.25f, 0), V3(1.5f, 0.5f, 0.5f)); g.Box(FM("#3B2A1E"), b + V3(0, 0.505f, 0), V3(1.4f, 0.02f, 0.4f)); for (int i = 0; i < 11; i++) { var f = b + V3(-0.64f + i * 0.128f, 0.5f, (i * 7 % 5 - 2) * 0.07f); float h = 0.16f + i * 5 % 4 * 0.05f; g.Tube(FM("#3F7A3A"), f, f + V3(0.02f, h, 0), 0.02f, 5); g.Cyl(FM(flowers[(i + (e > 0 ? 2 : 0)) % 4], 0.2f), f + V3(0.02f, h, 0), 0.055f, 0.05f, 8); } SolidBox(b.x - 0.75f, b.z - 0.25f, b.x + 0.75f, b.z + 0.25f);
            }
            g.Build(root, "Pilots' corner", true, true);
            Post(V3(1666.6f, 0, 711.2f), 330, PocketPet.Gesture.Kind.Wipe); Post(V3(1635.4f, 0, 712), 90, PocketPet.Gesture.Kind.Sip);
        }

        /// What stands on the regional field's ramp: gear round the turboprop, floodlights, people at work.
        void FieldRegionalBits(Transform root)
        {
            const string blue = "#2D6CDF"; var y = FieldYard(root); var g = new Kit { Chart = true };
            RampGear.Fuel(g, V3(1635.2f, 0, 753), 0, blue); y.Solid(1633.9f, 747.7f, 1636.5f, 758.1f); RampGear.BagTrain(g, V3(1608.6f, 0, 752), 0, 1, 5); y.Solid(1607.8f, 746.6f, 1609.4f, 753.5f);
            RampGear.Power(g, V3(1617, 0, 735.6f), 90, V3(1621.4f, 0.9f, 741.4f)); y.Solid(1615.6f, 734.8f, 1619.6f, 736.4f); foreach (var c in new[] { V3(1611.6f, 0, 739), V3(1632.4f, 0, 739), V3(1622, 0, 737.2f), V3(1622, 0, 758.4f) }) RampGear.Cone(g, c);
            RampGear.FollowMe(g, V3(1641.6f, 0, 797), 90, root); y.Solid(1638.8f, 796, 1644.4f, 798); RampGear.Stairs(g, V3(1602.6f, 0, 778), 90, 1.4f, blue); y.Solid(1599.9f, 777, 1606, 779); RampGear.WorkStand(g, V3(1643, 0, 884), 0, 2.2f); y.Solid(1641.8f, 881.2f, 1644.2f, 884.9f);
            g.Build(root, "Regional ramp gear", true, true);
            y.Mast(V3(1599.4f, 0, 768), 90); y.Mast(V3(1599.4f, 0, 728), 90); y.Mast(V3(1640.4f, 0, 837.5f), 90); y.Mast(V3(1640.4f, 0, 870.5f), 90);
            Post(V3(1633.2f, 0, 751), 90, PocketPet.Gesture.Kind.Repair); Post(V3(1618.4f, 0, 738.6f), 0, PocketPet.Gesture.Kind.Clipboard); Post(V3(1666, 0, 770), 180, null); Post(V3(1610.4f, 0, 748), 270, PocketPet.Gesture.Kind.Lift); Walk(V3(1645.4f, 0, 810), V3(1645.4f, 0, 878), 1);
        }

        void FieldInternational(Kit k, Transform root)
        {
            string navy = SignSafe(Save.airline.hex), blue = SignSafe(Save.airline.trim); var kinds = Save.airline.term.gates; var y = FieldYard(root); float door = Town.FieldDoor.z;
            var gates = new float[7]; var doors = new float[7]; for (int i = 0; i < 7; i++) { gates[i] = 740 + i * 40; doors[i] = gates[i] - 11; }
            AirHouse house = new AirHouse { Name = "Terminal" }, tower = new AirHouse { Name = "Tower" }; y.CarSolid = (a, b0, c, d) => { var r = Rect.MinMaxRect(a, b0, c, d); Car.Solids.Add(r); fieldSolids.Add(r); };
            y.Terminal(1586, door, 1692, door + 40, 1640, "EASTGATE INTERNATIONAL", navy, blue, house);
            y.Pier(1584, door + 40, 1606, 1006, navy, blue, house, doors); y.Ramp(1606, door + 40, 1684, 1012, 1);
            var ours = EastgateAir; Jet.Livery[] paints = { Jet.AureliaAir, Jet.MapleAir, Jet.Nordvind, Jet.MapleAir, Jet.Skyline, Jet.AureliaAir, Jet.Nordvind }; for (int i = 0; i < 7; i++) if (kinds[i] != 1) paints[i] = kinds[i] switch { 2 => Jet.Skyline, 3 => Jet.Nordvind, 4 => Jet.MapleAir, _ => ours };
            for (int i = 0; i < 7; i++)
            {
                float z = 740 + i * 40; bool here = i != 3 && kinds[i] != 5;     // gate 4 waits for the next arrival, and nobody parks in front of the view
                y.Bridge(1606, z, GateNose, "" + (i + 1), navy, here); y.StandPaint(k, GateNose, z, 1682, "" + (i + 1)); if (i % 2 == 1) y.Mast(V3(1609.4f, 0, z + 20), 90);
                if (!here) continue; y.Plane("At gate " + (i + 1), V3(GateNose + 19.6f, 0, z), 270, AirSpec.Medium, paints[i]); y.Turnround(GateNose, z, 11 + i * 7, i % 3 == 1 ? "#C8372D" : blue, true, i % 2 == 0, i % 3 != 2);
            }
            FieldDish(y.Tower(TowerFoot, TowerHigh, TowerR, navy, "TOWER", tower));
            PlanFieldIn(root, new AirYard.Plan { X0 = 1586, Z0 = door, X1 = 1692, Z1 = door + 40, Door = 1640, PierX0 = 1584, PierX1 = 1606, PierZ1 = 1006, Gates = gates, Hex = navy, Trim = blue, Name = "EASTGATE INTERNATIONAL", Rooms = Save.airline.term.rooms, Kinds = kinds, Lanes = Save.airline.term.lanes, Halls = Save.airline.term.halls }, house, tower);
            // Cargo and its freighter, your plane by the small hangar.
            y.Ramp(1606, 1018, 1684, 1230, 2); y.Cargo(1586, 1074, 1650, 1150, navy, "#E8742A"); y.Mast(V3(1653, 0, 1070), 90); y.Mast(V3(1653, 0, 1156), 90);
            y.Plane("Freighter", V3(1650, 0, 1192), 90, AirSpec.F737, new Jet.Livery { Name = "EASTGATE CARGO", Body = "#F4F5F7", Tail = "#E8742A", Stripe = navy, Engine = "#E8742A" });
            fieldPark = V3(1664, 0, 1040); fieldParkYaw = 90; FieldHangar(k, root, 1612, 1018, 1646, 1066, false, "GA HANGAR", navy);
            y.FireStation(1590, 1230, 1622, 1258);
            // The North Field: past the tunnel along the taxiway, then hangars, stands, fuel and the run-up pad.
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(1654, 1258, 1684, 1404), 0.0125f); for (float z = 1262; z < 1400; z += 9) k.Box(FM("#F2F2EC", 0.3f), V3(1662, 0.02f, z + 1.5f), V3(0.14f, 0.012f, 3));
            y.Works(1584, 1350, 1628, 1400, navy); y.Ramp(1632, 1404, 1684, 1546, 3); y.Ramp(1590, 1546, 1684, 1772, 4); y.Ramp(1617, 1772, 1684, 1828, 5); y.Ramp(1640, 1828, 1684, 1892, 6);
            y.Hangar(1582, 1416, 1632, 1472, "HANGAR 1", navy, true); Airframe.Bare = -1; y.Plane("In the hangar", JackedAt, 270, AirSpec.Medium, EastgateAir); Airframe.Bare = 0;
            y.Hangar(1582, 1484, 1632, 1540, "HANGAR 2", blue, false); FieldTwin(root, V3(1612, 0, 1500), 90, false); y.Solid(1604, 1499, 1607.5f, 1501.4f); y.Solid(1607.5f, 1499, 1616, 1502); y.Solid(1610, 1496.5f, 1615.4f, 1503.5f); FieldSkylark(root, V3(1614, 0, 1526), 90, "#F2E6C8", "#B3261E", false); y.Solid(1609, 1525, 1617.4f, 1528); y.Solid(1609, 1523.5f, 1611.5f, 1528.5f); y.Solid(1612, 1523.5f, 1616, 1528.5f);
            for (int i = 0; i < 4; i++) { float z = NorthStands[i]; y.StandPaint(k, NorthNose, z, 1682, "N" + (i + 1)); y.Mast(V3(1594, 0, z + 22.5f), 90); }
            y.Plane("On stand 1", V3(NorthNose + 19.6f, 0, NorthStands[0]), 270, AirSpec.Medium, EastgateAir); y.Turnround(NorthNose, NorthStands[0], 4, blue, false);
            y.Plane("On stand 3", V3(NorthNose + 19.6f, 0, NorthStands[2]), 270, AirSpec.Medium, Jet.MapleAir); y.Turnround(NorthNose, NorthStands[2], 9, "#C8372D", false, false);
            {
                // Gear that waits its turn, in a row at the ramp's north end.
                var g = new Kit { Chart = true }; const float z = 1757; void Put(float x, float half, float back, float front, Action<Vector3> put) { var at = V3(x, 0, z); put(at); y.Solid(x - half, z + back, x + half, z + front); }
                Put(1600, 1.35f, -3.2f, 3.2f, at => RampGear.Pushback(g, at, 0, false)); Put(1605, 1.0f, -3.5f, 2.6f, at => RampGear.Stairs(g, at, 0, 2.6f, blue)); Put(1610, 1.0f, -4.2f, 3.9f, at => RampGear.BeltLoader(g, at, 0, 1.4f)); Put(1615, 1.0f, -4.2f, 3.9f, at => RampGear.BeltLoader(g, at, 0, 1.4f)); Put(1620, 0.85f, -6.6f, 1.8f, at => RampGear.Dollies(g, at, 0, 3, blue)); Put(1624, 0.8f, -1.4f, 2.5f, at => RampGear.Power(g, at, 0)); Put(1628, 0.8f, -1.4f, 2.5f, at => RampGear.Power(g, at, 0)); g.Build(root, "Gear in a row", true, true);
            }
            y.FuelFarm(1584, 1780, 1616, 1820); y.RunUp(1641, 1842, 1682, 1890);
            // The far side of the runway, and the lit signs that tell pilots where they are.
            k.Ground(Look.Asphalt(), Rect.MinMaxRect(1752, 664, 1774, 682), 0.0105f); FieldDish(y.RunwaySide(Town.FieldRunX, RunHalf(3), 664, 2164, 964, 1864, PocketPet.Town.FieldX1));
            var b = new Kit(); int n = 0; foreach (float z in FieldLinks) { n++; Town.AirBoard(b, root, V3(1703, 0, z - 10.4f), 270, "A" + n, "#15171A"); if (n == 1 || n == FieldLinks.Length) Town.AirBoard(b, root, V3(1703, 0, z + 10.4f), 270, "36-18", "#B3261E"); } b.Build(root, "Airfield signs", false, true);
            for (int i = 0; i < 26; i++) k.Box(FM("#F2F2EC"), V3(1600 + i * 3, 0.02f, 660), V3(0.14f, 0.012f, 5));

            // Who works here, and what drives round.
            foreach (int i in new[] { 0, 1, 2, 4, 5, 6 }) RampCrew(GateNose, 740 + i * 40, i, false); RampCrew(NorthNose, NorthStands[0], 7, true); RampCrew(NorthNose, NorthStands[2], 8, true);
            Post(V3(GateNose - 2.8f, 0, 860), 90, null); Post(V3(NorthNose - 3, 0, NorthStands[1]), 90, null);
            Post(V3(1599.2f, 0, 1438.4f), 0, PocketPet.Gesture.Kind.Repair); Post(V3(1585.2f, 0, 1458), 270, PocketPet.Gesture.Kind.Repair); Post(V3(1602, 0, 1450.5f), 180, PocketPet.Gesture.Kind.Clipboard); Post(V3(1620, 0, 1512), 200, PocketPet.Gesture.Kind.Talk); Post(V3(1619.4f, 0, 1510.4f), 20, PocketPet.Gesture.Kind.Arms);
            Post(V3(1626, 0, 1238), 90, PocketPet.Gesture.Kind.Clipboard); Post(V3(1656, 0, 1104), 90, PocketPet.Gesture.Kind.Point);
            Walk(V3(1609, 0, 1013), V3(1609, 0, 975), 1); Walk(V3(1636, 0, 1412), V3(1636, 0, 1542), 2); Walk(V3(1652.6f, 0, 1080), V3(1652.6f, 0, 1146), 0);
            Drive(716, 1006, 0, 6.5f, g => RampGear.BagTrain(g, Vector3.zero, 0, 2, 3)); Drive(716, 1006, 0.36f, 8, g => RampGear.FollowMe(g, Vector3.zero, 0, null)); Drive(716, 1006, 0.7f, 6, g => RampGear.BagTrain(g, Vector3.zero, 0, 2, 8, "#2D6CDF"));
            Drive(1264, 1822, 0.1f, 8, g => RampGear.Fuel(g, Vector3.zero, 0)); Drive(1264, 1822, 0.45f, 6.5f, g => RampGear.BagTrain(g, Vector3.zero, 0, 2, 5)); Drive(1264, 1822, 0.8f, 9, g => RampGear.FollowMe(g, Vector3.zero, 0, null));
        }

        /// Where the taxiway meets the big runway.
        static readonly float[] FieldLinks = { 690, 900, 1110, 1330, 1556, 1790, 1980, 2140 };

        // ---------- What moves ----------

        class Worker { public Vector3 At, To; public float Yaw, Rest, Wait; public PocketPet.Gesture.Kind? Does; public bool Walks, Out; public Avatar Who; public Transform WandL, WandR; public int Look; }
        class RampRig { public Transform T; public float Z0, Z1, D, Speed, Now; }
        readonly List<Worker> fieldCrew = new List<Worker>(); readonly List<RampRig> fieldRigs = new List<RampRig>(); readonly List<Transform> fieldDishes = new List<Transform>(); float fieldCrewDue; int fieldCrewUp;
        const int MostCrew = 7; const float CrewNear = 62, CrewFar = 80;

        void FieldDish(Transform dish) => fieldDishes.Add(dish);
        /// Somebody at work; no gesture means a marshaller with lit wands.
        void Post(Vector3 at, float yaw, PocketPet.Gesture.Kind? does) => fieldCrew.Add(new Worker { At = at, Yaw = yaw, Does = does, Look = fieldCrew.Count });
        void Walk(Vector3 a, Vector3 b, int look) => fieldCrew.Add(new Worker { At = a, To = b, Walks = true, Look = look });

        void RampCrew(float nose, float z, int i, bool stairs)
        {
            Post(V3(nose + 11.6f, 0, z + 8.6f), 270, PocketPet.Gesture.Kind.Lift); if (i % 2 == 0) Post(V3(nose + 14.6f, 0, z - 9.4f), 90, PocketPet.Gesture.Kind.Clipboard); else Post(V3(nose + 13.2f, 0, z + 5.6f), 180, PocketPet.Gesture.Kind.Point); if (stairs) Post(V3(nose + 1.0f, 0, z - 3.2f), 60, PocketPet.Gesture.Kind.Talk);
        }

        /// A vehicle that keeps going round between two ends of the ramp, up one lane and down the other.
        void Drive(float z0, float z1, float at, float speed, Action<Kit> draw)
        {
            var k = new Kit { Chart = true }; draw(k); var t = k.Build(fieldRoot.transform, "Ramp vehicle", true, true).transform; var r = new RampRig { T = t, Z0 = z0, Z1 = z1, Speed = speed }; r.D = Loop(r) * at; fieldRigs.Add(r); Place(r);
        }
        const float LaneW = 1656.5f, LaneE = 1665.5f, LaneR = (LaneE - LaneW) / 2;
        static float Loop(RampRig r) => (r.Z1 - r.Z0 - LaneR * 2) * 2 + Mathf.PI * LaneR * 2;
        static (Vector3 at, float yaw) OnLoop(RampRig r, float d)
        {
            float run = r.Z1 - r.Z0 - LaneR * 2, arc = Mathf.PI * LaneR; d = Mathf.Repeat(d, run * 2 + arc * 2); float mid = (LaneW + LaneE) / 2;
            if (d < run) return (V3(LaneE, 0, r.Z0 + LaneR + d), 0); d -= run;
            if (d < arc) { float a = d / LaneR; return (V3(mid + Mathf.Cos(a) * LaneR, 0, r.Z1 - LaneR + Mathf.Sin(a) * LaneR), -a * Mathf.Rad2Deg); } d -= arc;
            if (d < run) return (V3(LaneW, 0, r.Z1 - LaneR - d), 180); d -= run;
            { float a = d / LaneR; return (V3(mid - Mathf.Cos(a) * LaneR, 0, r.Z0 + LaneR - Mathf.Sin(a) * LaneR), 180 - a * Mathf.Rad2Deg); }
        }
        static void Place(RampRig r) { var (at, yaw) = OnLoop(r, r.D); r.T.localPosition = at; r.T.localRotation = Quaternion.Euler(0, yaw, 0); }

        /// The jet that was coming and going is gone, and so are its shapes.
        void DropMover()
        {
            if (fieldMover == null) return; foreach (var f in fieldMover.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Destroy(f.sharedMesh); Destroy(fieldMover); fieldMover = null;
        }

        void ClearFieldLife() { foreach (var w in fieldCrew) if (w.Who != null) Destroy(w.Who.gameObject); fieldCrew.Clear(); fieldRigs.Clear(); fieldDishes.Clear(); fieldCrewUp = 0; }

        void FieldLifeTick()
        {
            if (fieldDishes.Count + fieldCrew.Count == 0 || fieldRoot == null || Abroad.Here != null) return;
            var eye = Rig.Cam.transform.position; float dt = Mathf.Min(Time.deltaTime, 0.1f); bool near = eye.x > 1200 && eye.x < 2200 && eye.z > 250 && eye.z < 2600 && eye.y < 400;
            if (near) foreach (var d in fieldDishes) if (d != null) d.Rotate(0, 72 * dt, 0, Space.Self);
            // You, your car, a taxiing jet, or another vehicle in front: they stop and wait.
            var me = InCar && MyCar != null ? MyCar.transform.position : You.transform.position;
            if (near) foreach (var r in fieldRigs)
            {
                if (r.T == null || (r.T.localPosition - eye).sqrMagnitude > 380 * 380) continue; bool wait = false; float reach = 7 + r.Now * 0.8f;
                for (float a = 3; a < reach + 4 && !wait; a += 3) { var p = OnLoop(r, r.D + a).at; if ((new Vector2(p.x - me.x, p.z - me.z)).sqrMagnitude < (InCar ? 14 : 4)) wait = true; foreach (var o in fieldRigs) if (o != r && o.T != null && Mathf.Abs(o.T.localPosition.x - p.x) < 5 && (o.T.localPosition - p).sqrMagnitude < 90) wait = true; if (fieldMover != null && fieldMover.transform.position.y < 3) { var q = fieldMover.transform.InverseTransformPoint(p); if (Mathf.Abs(q.x) < 19 && q.z > -23 && q.z < 34) wait = true; } }
                r.Now = Mathf.MoveTowards(r.Now, wait ? 0 : r.Speed, dt * (wait ? 7 : 2)); if (r.Now > 0) { r.D += r.Now * dt; Place(r); }
            }
            if (Time.time >= fieldCrewDue)
            {
                fieldCrewDue = Time.time + 0.4f; Worker best = null; float most = CrewNear * CrewNear;
                foreach (var w in fieldCrew)
                {
                    float d = ((w.Who != null ? w.Who.transform.position : w.At) - eye).sqrMagnitude; if (w.Who != null) { if (d > CrewFar * CrewFar) { Destroy(w.Who.gameObject); w.Who = null; fieldCrewUp--; } } else if (near && d < most) { most = d; best = w; }
                }
                if (best != null && fieldCrewUp < MostCrew) { Hire(best); fieldCrewUp++; }
            }
            if (fieldCrewUp > 0) foreach (var w in fieldCrew)
            {
                if (w.Who == null) continue; if (w.WandL != null) { float s = Mathf.Sin(Time.time * 2.6f + w.Look) * 34; w.WandL.localRotation = Quaternion.Euler(0, 0, 40 + s); w.WandR.localRotation = Quaternion.Euler(0, 0, -40 - s); }
                if (!w.Walks) continue; var t = w.Who.transform; var goal = w.Out ? w.At : w.To; var go = goal - t.position; go.y = 0;
                if (w.Wait > 0) { w.Wait -= dt; if (w.Wait <= 0) w.Who.Play("walk", false, true); } else if (go.magnitude < 0.4f) { w.Out = !w.Out; w.Wait = UnityEngine.Random.Range(1.5f, 7f); w.Who.Play("idle", false, true); } else { t.position += go.normalized * 1.35f * dt; t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(go), 240 * dt); }
            }
        }

        void Hire(Worker w)
        {
            var a = w.Who = Avatar.Spawn(fieldRoot.transform, w.Look % 3 == 1 ? "Worker_Female" : "Worker_Male", 1 + w.Look % 5, w.Look % 6, 107, 1 + w.Look % 3, "Ramp crew"); a.transform.SetPositionAndRotation(w.At, Quaternion.Euler(0, w.Walks ? Quaternion.LookRotation(w.To - w.At).eulerAngles.y : w.Yaw, 0));
            if (w.Walks) { w.Out = false; w.Wait = 0; a.Play("walk", false, true); return; }
            a.Play("idle", false, true); if (w.Does is PocketPet.Gesture.Kind kind) { HandsOf(a).Set(kind); return; }
            var glow = FG("#FF7A2A"); Transform Wand(float x) { var t = new GameObject("Wand").transform; t.SetParent(a.transform, false); t.localPosition = V3(x, 1.35f, 0.18f); var k = new Kit(); k.Box(glow, V3(0, 0.3f, 0), V3(0.06f, 0.55f, 0.06f), 0, 0.5f); k.Build(t, "Wand", false); return t; } w.WandL = Wand(-0.34f); w.WandR = Wand(0.34f);
        }
    }
}
