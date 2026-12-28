using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Summit Aircraft, on the north side of Maple International's long runway: a glass hall by North Field Road with two planes
    /// in it, and an apron where one of everything stands with its steps down. The planes themselves are LifePlanes.cs's.
    public partial class Town
    {
        /// The concrete, the way out to the runway, the hall's floor and the cars by the road.
        static readonly Rect SummitApron = Rect.MinMaxRect(1236, 1628, 1503, 1796), SummitEast = Rect.MinMaxRect(1503, 1676, 1550, 1728), SummitOut = Rect.MinMaxRect(1310, 1585, 1410, 1628), SummitHall = Rect.MinMaxRect(1503, 1628, 1550, 1676), SummitCars = Rect.MinMaxRect(1550, 1628, 1568, 1746), SummitBack = Rect.MinMaxRect(1503, 1728, 1526, 1752);
        /// West of it: Second Wind's hangar and the yard where the lost planes are put right (LostPlanes.cs).
        static readonly Rect SummitYard = Rect.MinMaxRect(1106, 1628, 1236, 1796), SummitShop = Rect.MinMaxRect(1074, 1660, 1106, 1718);
        static readonly Rect[] SummitPaving = { FleetApron, FleetOut, SummitApron, SummitEast, SummitOut, SummitHall, SummitCars, SummitBack, SummitYard, SummitShop };

        /// Fleet Row, west of Second Wind: where the planes you buy live, with its own way out to the runway.
        static readonly Rect FleetApron = Rect.MinMaxRect(768, 1628, 1068, 1796), FleetOut = Rect.MinMaxRect(884, 1585, 956, 1628);
        public const float FleetOutX = 920;
        /// Its stands: how far along, how wide the wings may be, and which side of the lane. The first is stand 1.
        public static readonly (float x, float wide, bool north)[] FleetStands =
        {
            (806, 67, true), (874, 67, true), (927, 37.6f, true), (965, 37.6f, true), (1003, 37.6f, true), (1041, 37.6f, true), (780, 19, false), (800, 19, false), (820, 19, false), (840, 19, false), (860, 19, false), (980, 19, false), (1000, 19, false), (1020, 19, false), (1040, 19, false),
        };
        public static (Vector3 at, float yaw) FleetSpot(int stand, AirSpec s) { var f = FleetStands[Mathf.Clamp(stand - 1, 0, FleetStands.Length - 1)]; return f.north ? (new Vector3(f.x, 0, 1712 + s.NoseD), 180) : (new Vector3(f.x, 0, 1660 - s.NoseD), 0); }

        void FleetRow(Transform on, AirYard y)
        {
            Material M(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine); var yellow = M("#F0C531", 0.3f); var white = M("#F2F2EC", 0.3f); var blue = Shapes.Glow(Shapes.Hex("#3D7BFF")); const float Lane = 1688;
            y.Ramp(768, 1628, 1068, 1796, 46); var k = new Kit { Chart = true }; k.Ground(Look.Asphalt(), FleetOut, 0.045f, 0.25f); k.Box(yellow, V(920, 0.022f, Lane), V(282, 0.012f, 0.3f)); k.Box(yellow, V(FleetOutX, 0.056f, (Lane + 1586) / 2), V(0.35f, 0.07f, Lane - 1586)); for (int i = 0; i < 4; i++) k.Box(yellow, V(FleetOutX, 0.056f, 1593 + i * 0.6f), V(50, 0.03f, 0.25f));
            for (int i = 0; i < FleetStands.Length; i++)
            {
                var (x, wide, north) = FleetStands[i]; float nose = north ? 1712 : 1660, d = north ? 1 : -1, deep = wide > 60 ? 76 : wide > 30 ? 50 : 17; k.Box(yellow, V(x, 0.021f, (Lane + nose + d * deep * 0.35f) / 2), V(0.25f, 0.012f, Mathf.Abs(nose + d * deep * 0.35f - Lane))); k.Box(yellow, V(x, 0.022f, nose + d * 1.2f), V(Mathf.Min(7, wide * 0.22f), 0.012f, 0.25f));
                foreach (int e in new[] { -1, 1 }) for (float z = 0; z < deep; z += 5) k.Box(white, V(x + e * wide / 2, 0.021f, nose + d * (z + 1.2f)), V(0.14f, 0.012f, 2.4f)); Post(k, V(x + d * Mathf.Min(8, wide * 0.44f), 0, nose - d * 1.5f));
                foreach (int back in new[] { 0, 180 }) Sign(V(x + d * Mathf.Min(8, wide * 0.44f), 0.95f, nose - d * 1.5f) + Quaternion.Euler(0, back, 0) * V(0, 0, 0.05f), back, (i + 1).ToString(), "#1C2A44", 0.8f, 0.6f, on);
            }
            void Post(Kit kit, Vector3 at) { kit.Box(M("#F0C531"), at + V(0, 0.32f, 0), V(0.08f, 0.64f, 0.08f)); kit.Box(M("#2A2F35"), at + V(0, 0.95f, 0), V(0.86f, 0.66f, 0.07f), 0, 0.5f, true, true); }
            for (float x = 772; x < 1066; x += 22) if (x < 880 || x > 960) k.Box(blue, V(x, 0.2f, 1627.2f), V(0.2f, 0.3f, 0.2f)); for (float z = 1634; z < 1796; z += 20) k.Box(blue, V(767.2f, 0.2f, z), V(0.2f, 0.3f, 0.2f));
            // Things that wait for a plane to turn up: tugs, power, steps, cones along the edge.
            RampGear.Pushback(k, V(1060, 0, 1640), 270); RampGear.Power(k, V(1061, 0, 1650), 0); RampGear.Stairs(k, V(1058, 0, 1662), 270, 2.6f, "#2D6CDF"); RampGear.Dollies(k, V(1052, 0, 1632.5f), 90, 3, "#2D6CDF"); RampGear.Fuel(k, V(772.6f, 0, 1782), 0); foreach (var r in new[] { new Rect(1056.8f, 1638.6f, 6.4f, 2.8f), new Rect(1059, 1647.5f, 4, 5), new Rect(1055.2f, 1661, 6.2f, 2), new Rect(771.3f, 1776.6f, 2.6f, 11.3f) }) Solids.Add(r);
            k.Build(on, "Fleet Row", false, true); foreach (var (x, z, yaw) in new[] { (840f, 1797.4f, 180f), (908f, 1797.4f, 180f), (984f, 1797.4f, 180f), (1064f, 1797.4f, 180f), (870.5f, 1629.4f, 0f), (969.5f, 1629.4f, 0f), (766.6f, 1700f, 90f) }) y.Mast(V(x, 0, z), yaw);
            Pins.Add((new Vector2(918, 1700), Shapes.Hex("#2D6CDF"), "Fleet Row"));
        }

        /// The people at Summit, for Life to bring out when you're near.
        public static Transform SummitOn; public static List<AirYard.Person> SummitFolk;

        /// Where each one stands: its model, the spot between its wheels, the way it faces.
        public static readonly (string id, Vector3 at, float yaw)[] SummitStands =
        {
            ("747", new Vector3(1273, 0, 1722 + 32.6f), 180), ("787", new Vector3(1342, 0, 1722 + 30.5f), 180), ("737", new Vector3(1396, 0, 1722 + 19.6f), 180), ("a320", new Vector3(1437, 0, 1722 + 17.7f), 180), ("g650", new Vector3(1475, 0, 1722 + 17.4f), 180), ("atr72", new Vector3(1509, 0, 1722 + 12.4f), 180),
            ("e175", new Vector3(1513 + 14.9f, 0, 1697), 270), ("kingair", new Vector3(1451, 0, 1650 - 6.0f), 0), ("caravan", new Vector3(1471, 0, 1650 - 4.35f), 0), ("baron", new Vector3(1487, 0, 1650 - 3.35f), 0),
            ("cj4", new Vector3(1509 + 8.3f, 0, 1665), 270), ("sr22", new Vector3(1510 + 2.62f, 0, 1641), 270),
        };

        /// Each stand has room for a few that are much the same size, and one of them is out at a time. The first is the one in the list above.
        public static readonly string[][] SummitSets =
        {
            new[] { "747", "777", "747f", "conc" }, new[] { "787", "a330", "767", "767f" }, new[] { "737", "max8", "757", "737f" }, new[] { "a320", "a321", "a220" }, new[] { "g650", "f8x", "cl650" }, new[] { "atr72", "dash8", "dc3" },
            new[] { "e175", "crj7" }, new[] { "kingair", "pc12", "dhc6s" }, new[] { "caravan", "kodiak" }, new[] { "baron", "kestrel" }, new[] { "cj4", "sf50", "lear45" }, new[] { "sr22", "cub", "a5" },
        };
        public static int SummitSet(string id) { for (int i = 0; i < SummitSets.Length; i++) if (System.Array.IndexOf(SummitSets[i], id) >= 0) return i; return -1; }
        /// Where any of them stands when she's the one that's out: every nose on the same line, a step further forward for the longest.
        public static (Vector3 at, float yaw) SummitSpot(string id)
        {
            int i = SummitSet(id); if (i < 0) return (new Vector3(1340, 0, 1690), 180); var (first, at, yaw) = SummitStands[i]; if (first == id) return (at, yaw); var s = AirSpec.Of(id); return (at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * (AirSpec.Of(first).NoseD - s.NoseD + Mathf.Max(0, s.Length - 71)), yaw);
        }

        /// Asphalt or concrete made for planes: the taxiways of the long runway, and Summit's apron.
        public static bool Paved(float x, float z) { foreach (var r in LongPaving) if (r.Contains(new Vector2(x, z))) return true; foreach (var r in SummitPaving) if (r.Contains(new Vector2(x, z))) return true; return false; }

        void SummitLot(Transform on)
        {
            const string navy = "#1C2A44", gold = "#C9A227"; var y = new AirYard { Root = on, Solid = (a, b, c, d) => Solids.Add(Rect.MinMaxRect(a, b, c, d)), Sign = (at, yaw, text, hex, w, h) => Sign(at, yaw, text, hex, w, h, on), Mast = (at, yaw) => { AirYard.Flood(on, at, yaw, LampGlows); Solids.Add(new Rect(at.x - 0.35f, at.z - 0.35f, 0.7f, 0.7f)); } };
            Material M(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine); Material G(string hex) => Shapes.Glow(Shapes.Hex(hex));
            var yellow = M("#F0C531", 0.3f); var white = M("#F2F2EC", 0.3f); var blue = G("#3D7BFF"); var tarmac = Look.Asphalt();
            y.Ramp(1236, 1628, 1503, 1796, 41); y.Ramp(1503, 1676, 1550, 1728, 42, 0.0132f); y.Ramp(1503, 1728, 1526, 1752, 43, 0.0132f); y.Ramp(1106, 1628, 1236, 1796, 44, 0.0134f); y.Ramp(1074, 1660, 1110, 1718, 45, 0.0136f); y.Hangar(1076, 1662, 1110, 1716, "SECOND WIND", "#6E1423", false);
            FleetRow(on, y); var k = new Kit(); k.Ground(tarmac, SummitOut, 0.045f, 0.25f); k.Ground(tarmac, SummitCars, 0.014f, 0.25f);
            // The yellow lines: down from every nose to the taxi line, along it, and out to the runway.
            const float Lane = 1688, Out = 1360; k.Box(yellow, V((1112 + 1500) / 2f, 0.022f, Lane), V(388, 0.012f, 0.3f)); foreach (var (at, yaw) in LostPlane.Yard) { float z = yaw > 90 ? 1712 : 1666; k.Box(yellow, V(at.x, 0.021f, (z + Lane) / 2), V(0.25f, 0.012f, Mathf.Abs(z - Lane))); } k.Box(yellow, V(Out, 0.056f, (Lane + 1586) / 2), V(0.35f, 0.07f, Lane - 1586));
            foreach (var (id, at, yaw) in SummitStands)
            {
                var s = AirSpec.Of(id); var f = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var nose = at + f * s.NoseD; float side = Mathf.Max(2.2f, s.Span * 0.3f); if (Mathf.Abs(f.z) > 0.5f) { k.Box(yellow, V(at.x, 0.021f, (at.z + s.Z(s.NoseGear) * f.z + Lane) / 2), V(0.25f, 0.012f, Mathf.Abs(Lane - at.z) + 1)); k.Box(yellow, V(at.x, 0.022f, nose.z + f.z * 1.2f), V(side, 0.012f, 0.25f)); }
                else k.Box(yellow, V((at.x + 1499) / 2, 0.028f, at.z), V(at.x - 1499, 0.012f, 0.25f));
                // A thin white box round the wings, so you see where hers ends and the next begins.
                float a = s.Span + 1.2f, tail = s.Z(s.Length) - 1.2f, front = s.NoseD + 1.6f; if (id == "cj4" || id == "sr22") continue; var q = Quaternion.Euler(0, yaw, 0); foreach (int e in new[] { -1, 1 }) for (float d = tail; d < front - 1; d += 5) k.Box(white, at + q * V(e * a, 0.021f, d + 1.2f), V(0.14f, 0.012f, 2.4f), yaw);
            }
            for (int i = 0; i < 4; i++) k.Box(yellow, V(Out, 0.056f, 1593 + i * 0.6f), V(60, 0.03f, 0.25f));
            for (float x = 1240; x < 1500; x += 22) if (x < 1306 || x > 1414) k.Box(blue, V(x, 0.2f, 1627.2f), V(0.2f, 0.3f, 0.2f)); foreach (float x in new[] { 1309.2f, 1410.8f }) for (float z = 1596; z < 1628; z += 10) k.Box(blue, V(x, 0.2f, z), V(0.2f, 0.3f, 0.2f)); for (float z = 1634; z < 1796; z += 20) k.Box(blue, V(1235.2f, 0.2f, z), V(0.2f, 0.3f, 0.2f));
            // Bays for the cars, nose in to the planter.
            for (float z = 1686; z <= 1742; z += 3.1f) k.Box(white, V(1554.6f, 0.024f, z), V(5.4f, 0.012f, 0.13f)); k.Box(white, V(1551.9f, 0.024f, 1714), V(0.13f, 0.012f, 56));
            k.Build(on, "Summit apron", false, true);
            foreach (var (x, z, yaw) in new[] { (1238f, 1760f, 90f), (1307.7f, 1797.4f, 180f), (1375f, 1797.4f, 180f), (1417.5f, 1797.4f, 180f), (1456.5f, 1797.4f, 180f), (1238f, 1660f, 90f), (1132f, 1629.4f, 0f), (1190f, 1629.4f, 0f), (1164f, 1797.4f, 180f), (1107.4f, 1780f, 90f), (1425f, 1629.4f, 0f), (1492.4f, 1797.4f, 180f) }) y.Mast(V(x, 0, z), yaw);

            // ---------- The hall ----------
            float x0 = 1503, x1 = 1550, z0 = 1628, z1 = 1676, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, l = z1 - z0; const float H = 8.2f, Door = 1652;
            var frame = M("#2A2F35", 0.5f); var wood = Sf("timber", "#B98A5A"); var stone = Sf("concrete", "#D9D5CB"); var pale = M("#F1F2F3", 0.25f); var steel = M("#C9CED3", 0.7f); var glow = G("#FFF6E2"); var trim = M(navy, 0.4f); var brass = M(gold, 0.75f); var dark = M("#2A2F35", 0.4f);
            k = new Kit(); k.Ground(M("#C9C4B9", 0.82f), SummitHall, 0.024f, 0.25f); k.Ground(Look.Carpet("#3B4A63"), Rect.MinMaxRect(1531, 1634, 1547, 1647), 0.03f, 0.25f);
            // A deep flat roof that reaches out over the open side, wood underneath, on slim steel columns.
            k.Box(trim, V(cx - 2.5f, H + 0.75f, cz), V(w + 9, 1.1f, l + 4), 0, 0.5f, true, true); k.Box(wood, V(cx - 2.5f, H + 0.18f, cz), V(w + 8.6f, 0.06f, l + 3.6f), 0, 0.5f, false, true); k.Box(brass, V(cx - 2.5f, H + 0.22f, cz), V(w + 9.1f, 0.10f, l + 4.1f), 0, 0.5f, false, true);
            foreach (float z in new[] { z0, cz, z1 }) { k.Cyl(steel, V(x0, 0, z), 0.24f, H + 0.2f, 16); k.Cyl(stone, V(x0, 0, z), 0.42f, 0.4f, 16); Solids.Add(new Rect(x0 - 0.4f, z - 0.4f, 0.8f, 0.8f)); }
            // Glass on three sides: posts, rails, a stone foot.
            for (float x = x0 + 4; x < x1; x += 4) foreach (float z in new[] { z0, z1 }) k.Box(frame, V(x, H / 2, z), V(0.12f, H, 0.24f)); for (float z = z0; z <= z1 + 0.1f; z += 4) if (Mathf.Abs(z - Door) > 1.5f) k.Box(frame, V(x1, H / 2, z), V(0.24f, H, 0.12f));
            foreach (float h in new[] { 2.9f, 5.6f, H - 0.06f }) { foreach (float z in new[] { z0, z1 }) k.Box(frame, V(cx, h, z), V(w, 0.12f, 0.2f), 0, 0.5f, true, true); k.Box(frame, V(x1, h, cz), V(0.2f, 0.12f, l), 0, 0.5f, true, true); }
            foreach (float z in new[] { z0, z1 }) k.Box(stone, V(cx, 0.2f, z), V(w, 0.4f, 0.36f)); foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? z0 : Door + 2, b = e < 0 ? Door - 2 : z1; k.Box(stone, V(x1, 0.2f, (a + b) / 2), V(0.36f, 0.4f, b - a)); Solids.Add(Rect.MinMaxRect(x1 - 0.2f, a, x1 + 0.2f, b)); k.Box(frame, V(x1, 1.45f, Door + e * 2), V(0.26f, 2.9f, 0.16f)); }
            Solids.Add(Rect.MinMaxRect(x0, z0 - 0.2f, x1, z0 + 0.2f)); Solids.Add(Rect.MinMaxRect(x0, z1 - 0.2f, x1, z1 + 0.2f));
            // Light: long lines in the wood, and three rings over the desk.
            for (float x = x0 + 3; x < x1 - 2; x += 6) k.Box(glow, V(x, H + 0.12f, cz), V(0.16f, 0.05f, l - 6), 0, 0.5f, false, true); for (int i = 0; i < 3; i++) { var c = V(1539, 5.4f - i * 0.5f, 1660 + i * 2.6f); for (int n = 0; n < 20; n++) { float a = n * Mathf.PI / 10, b = (n + 1) * Mathf.PI / 10; k.Tube(glow, c + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.1f, c + V(Mathf.Cos(b), 0, Mathf.Sin(b)) * 1.1f, 0.05f, 5, false); } k.Tube(steel, c + V(1.1f, 0, 0), V(c.x + 0.2f, H, c.z), 0.012f, 3, false); k.Tube(steel, c - V(1.1f, 0, 0), V(c.x - 0.2f, H, c.z), 0.012f, 3, false); }
            // The roof, for whoever flies over it: skylights over the planes, the plant that keeps the place cool, and the name to read from the air.
            const float Top = H + 1.3f; var curb = M("#DfE3E6", 0.4f); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) { var c = V(x0 + 6 + j * 11, Top, z0 + 7 + i * 11.4f); k.Box(curb, c + V(0, 0.16f, 0), V(8.4f, 0.32f, 3.0f)); k.Box(M("#8FB4C9", 0.9f), c + V(0, 0.34f, 0), V(8.0f, 0.06f, 2.6f)); for (int n = -1; n < 2; n++) k.Box(frame, c + V(n * 2, 0.38f, 0), V(0.08f, 0.05f, 2.6f)); }
            foreach (float z in new[] { 1634f, 1640f, 1646f }) { k.Box(steel, V(1545, Top + 0.75f, z), V(3.4f, 1.3f, 2.2f)); k.Box(dark, V(1545, Top + 0.06f, z), V(3.8f, 0.12f, 2.6f)); for (int n = 0; n < 5; n++) k.Box(dark, V(1543.28f, Top + 0.4f + n * 0.18f, z), V(0.03f, 0.08f, 1.8f)); foreach (float dx in new[] { -0.8f, 0.8f }) { k.Cyl(dark, V(1545 + dx, Top + 1.4f, z), 0.6f, 0.1f, 14); k.Cyl(steel, V(1545 + dx, Top + 1.5f, z), 0.14f, 0.04f, 8); } } k.Tube(steel, V(1545, Top + 0.3f, 1634), V(1545, Top + 0.3f, 1656), 0.16f, 8, false);
            k.Box(curb, V(cx - 2.5f, Top + 0.12f, z0 - 1.9f), V(w + 9, 0.24f, 0.24f)); k.Box(curb, V(cx - 2.5f, Top + 0.12f, z1 + 1.9f), V(w + 9, 0.24f, 0.24f)); foreach (float x in new[] { x0 - 6.9f, x1 + 1.9f }) k.Box(curb, V(x, Top + 0.12f, cz), V(0.24f, 0.24f, l + 4));
            k.Build(on, "Summit hall", true, true); Roofs.Add((Rect.MinMaxRect(x0 - 7, z0 - 2, x1 + 2, z1 + 2), H + 1.3f));
            var clear = SeeThrough(new Color(0.72f, 0.84f, 0.90f, 0.15f)); k = new Kit(); foreach (float z in new[] { z0, z1 }) foreach (bool turn in new[] { false, true }) { Vector3 p = V(turn ? x1 : x0, 0.4f, z), q = V(turn ? x0 : x1, 0.4f, z), up = V(0, H - 0.4f, 0); k.Quad(clear, p, p + up, q + up, q, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            foreach (var (a, b, low) in new[] { (z0, Door - 2, 0.4f), (Door - 2, Door + 2, 2.9f), (Door + 2, z1, 0.4f) }) foreach (bool turn in new[] { false, true }) { Vector3 p = V(x1, low, turn ? b : a), q = V(x1, low, turn ? a : b), up = V(0, H - low, 0); k.Quad(clear, p, p + up, q + up, q, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } k.Build(on, "Summit glass", false, true);

            // Inside: the desk, a lounge on the rug, a coffee bar, plants, and models of the big ones on stands.
            k = new Kit { Chart = true }; var leather = M("#A9764A", 0.4f); var cream = M("#EFE6D6", 0.3f); var leaf = M("#3F7D46", 0.15f); var leaf2 = M("#5A9A4E", 0.15f); void Block(float ax, float az, float bx, float bz) => Solids.Add(Rect.MinMaxRect(ax, az, bx, bz));
            k.Box(M("#B98A5A", 0.4f), V(1541, 0.54f, 1662.6f), V(1.0f, 1.08f, 6.4f)); k.Box(pale, V(1541, 1.10f, 1662.6f), V(1.24f, 0.06f, 6.7f)); k.Box(brass, V(1540.48f, 0.16f, 1662.6f), V(0.03f, 0.1f, 6.4f)); foreach (float z in new[] { 1660.6f, 1664.6f }) { k.Box(dark, V(1541.1f, 1.38f, z), V(0.05f, 0.40f, 0.66f)); k.Box(G("#5FA8E8"), V(1541.14f, 1.38f, z), V(0.02f, 0.36f, 0.62f)); k.Cyl(dark, V(1541.1f, 1.13f, z), 0.13f, 0.02f, 12); } Block(1540.4f, 1659.3f, 1541.7f, 1666);
            k.Box(M("#B98A5A", 0.3f), V(1546.6f, 2.2f, 1662.6f), V(0.3f, 4.4f, 9)); for (float z = 1658.4f; z < 1667; z += 0.5f) k.Box(M("#8E6238", 0.3f), V(1546.42f, 2.2f, z), V(0.06f, 4.3f, 0.12f)); Block(1546.4f, 1658, 1546.8f, 1667.2f);
            void Sofa(float x, float z, float yaw, float wide) { var q = Quaternion.Euler(0, yaw, 0); void P(Material m, float a, float b, float c, float sx, float sy, float sz) => k.Box(m, V(x, 0, z) + q * V(a, b, c), V(sx, sy, sz), yaw, 0.5f, true, true); P(dark, 0, 0.07f, 0, wide - 0.2f, 0.10f, 0.7f); P(leather, 0, 0.28f, 0, wide, 0.32f, 0.92f); P(leather, 0, 0.62f, -0.36f, wide, 0.56f, 0.22f); foreach (int e in new[] { -1, 1 }) P(leather, e * (wide / 2 - 0.1f), 0.50f, 0.04f, 0.2f, 0.28f, 0.86f); int n = Mathf.Max(1, Mathf.RoundToInt(wide / 0.9f)); for (int i = 0; i < n; i++) P(M("#B98455", 0.4f), (i - (n - 1) / 2f) * (wide - 0.4f) / n, 0.49f, 0.08f, (wide - 0.4f) / n - 0.03f, 0.12f, 0.70f); bool along = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float hx = along ? 0.46f : wide / 2, hz = along ? wide / 2 : 0.46f; Block(x - hx, z - hz, x + hx, z + hz); }
            Sofa(1539, 1645.6f, 180, 2.8f); Sofa(1539, 1635.6f, 0, 2.8f); Sofa(1533.2f, 1640.6f, 90, 1.1f); Sofa(1544.8f, 1640.6f, 270, 1.1f); k.Cyl(brass, V(1539, 0, 1640.6f), 0.5f, 0.34f, 20); k.Cyl(pale, V(1539, 0.34f, 1640.6f), 1.0f, 0.05f, 28); foreach (var (dx, hex) in new[] { (-0.3f, "#2D6CDF"), (0.25f, "#C8372D"), (0.05f, "#F2C230") }) k.Box(M(hex), V(1539 + dx, 0.40f + dx * 0.02f, 1640.5f + dx), V(0.22f, 0.012f, 0.30f), dx * 90); Block(1538.1f, 1639.7f, 1539.9f, 1641.5f);
            foreach (var (x, z) in new[] { (1548.6f, 1629.6f), (1548.6f, 1674.4f), (1531, 1674.6f), (1531, 1629.4f), (1548.6f, 1648.6f), (1548.6f, 1655.4f) }) { k.Cyl(cream, V(x, 0, z), 0.42f, 0.7f, 16, true, 0.5f, 0.5f); for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.1f + i % 4 * 0.1f; var p = V(x + Mathf.Sin(a) * r, 0.7f, z + Mathf.Cos(a) * r); var tip = p + V(Mathf.Sin(a) * 0.45f, 0.9f + i % 3 * 0.45f, Mathf.Cos(a) * 0.45f); var side = V(Mathf.Cos(a), 0, -Mathf.Sin(a)) * 0.14f; foreach (bool back in new[] { false, true }) k.Tri(i % 2 == 0 ? leaf : leaf2, back ? p + side : p - side, tip, back ? p - side : p + side, Vector2.zero, Vector2.up, Vector2.right); } Block(x - 0.45f, z - 0.45f, x + 0.45f, z + 0.45f); }
            k.Box(dark, V(1539, 0.5f, 1673.6f), V(5, 1.0f, 0.8f)); k.Box(pale, V(1539, 1.03f, 1673.6f), V(5.2f, 0.06f, 0.95f)); k.Box(steel, V(1537.6f, 1.32f, 1673.7f), V(0.66f, 0.5f, 0.5f)); k.Box(dark, V(1537.6f, 1.24f, 1673.43f), V(0.5f, 0.16f, 0.06f)); for (int i = 0; i < 8; i++) k.Cyl(cream, V(1539.4f + i % 4 * 0.13f, 1.06f, 1673.5f + i / 4 * 0.14f), 0.045f, 0.10f, 10, true, 0.5f, 0.055f); Block(1536.4f, 1673.1f, 1541.6f, 1674.1f);
            foreach (var (id, x, z, yaw, scale) in new[] { ("747", 1531f, 1656f, 300f, 0.05f), ("787", 1531f, 1664f, 300f, 0.05f), ("g650", 1534f, 1669.6f, 300f, 0.06f) })
            {
                k.Box(pale, V(x, 0.5f, z), V(1.0f, 1.0f, 1.0f)); k.Box(brass, V(x, 1.01f, z), V(1.04f, 0.03f, 1.04f)); k.Cyl(steel, V(x, 1.02f, z), 0.03f, 0.55f, 8); Block(x - 0.52f, z - 0.52f, x + 0.52f, z + 0.52f);
                var s = AirSpec.Of(id); var model = Airframe.Parked(on, "Model " + id, V(x, 1.55f - s.Belly * scale, z), yaw, s, new Jet.Livery { Name = "", Tail = navy, Stripe = gold, Engine = "#F0F1F3", Text = navy }); model.localScale = Vector3.one * scale;
            }
            k.Build(on, "Summit lounge", true, true);

            y.Firm = true; Vector3 Stand(string id) { foreach (var (n, at, _) in SummitStands) if (n == id) return at; return default; } y.SummitHall(x0, z0, x1, z1, Stand("sr22"), Stand("cj4"), Door, navy, gold); SummitOn = on; SummitFolk = y.People;
            // The name: over the open side, over the door, and on a stone by the road.
            Sign(V(x0 - 7.1f, H + 0.76f, cz), 270, "SUMMIT AIRCRAFT", navy, 22, 1.0f, on); Sign(V(x1 + 2.1f, H + 0.76f, cz), 90, "SUMMIT AIRCRAFT", navy, 22, 1.0f, on);
            k = new Kit(); k.Box(stone, V(1560, 0.35f, 1751.5f), V(1.6f, 0.7f, 9)); k.Box(trim, V(1560, 1.9f, 1751.5f), V(0.6f, 2.5f, 8.2f)); k.Box(brass, V(1560, 3.2f, 1751.5f), V(0.7f, 0.12f, 8.4f)); Solids.Add(Rect.MinMaxRect(1559.2f, 1747, 1560.8f, 1756)); foreach (int e in new[] { -1, 1 }) Sign(V(1560 + e * 0.42f, 1.95f, 1751.5f), e * 90, "SUMMIT AIRCRAFT", navy, 7.6f, 1.5f, on);
            for (int i = 0; i < 4; i++) { var p = V(1562, 0, 1632 + i * 5); k.Cyl(steel, p, 0.07f, 9, 10, true, 0.5f, 0.04f); string hex = i % 2 == 0 ? navy : gold; var a = p + V(0, 8.7f, 0.05f); k.Box(M(hex), a + V(0, -0.55f, 0.95f), V(0.03f, 1.1f, 1.9f), 0, 0.5f, true, true); Solids.Add(new Rect(p.x - 0.15f, p.z - 0.15f, 0.3f, 0.3f)); }
            // Clipped green between the lot and the road, with the ways in left open, and along the outside of the glass.
            foreach (var (a, b) in new[] { (1629.4f, 1649.4f), (1690f, 1740f) }) { k.Box(stone, V(1562, 0.12f, (a + b) / 2), V(2.4f, 0.24f, b - a)); k.Box(M("#5B4630", 0.1f), V(1562, 0.25f, (a + b) / 2), V(2.1f, 0.03f, b - a - 0.3f)); Solids.Add(Rect.MinMaxRect(1560.8f, a, 1563.2f, b)); }
            k.Build(on, "Summit sign", true, true);
            foreach (float z in new[] { 1634.5f, 1644.5f }) Hedge(V(1562, 0.2f, z), 0, 3.4f); for (float z = 1693; z < 1740; z += 8.8f) Hedge(V(1562, 0.2f, z), 0, 5.4f); for (float z = 1697.4f; z < 1738; z += 8.8f) Tree(V(1562, 0.2f, z), 1.0f, 1.1f);
            for (float x = 1508; x < 1548; x += 6.4f) { Hedge(V(x + 1.4f, 0, 1625.6f), 90, 5.6f); Solids.Add(Rect.MinMaxRect(x - 1.4f, 1625.2f, x + 4.2f, 1626)); }
            foreach (var r in SummitPaving) Map.Add((r, Shapes.Hex(r == SummitHall ? "#1C2A44" : "#9A9EA6"), 2)); Pins.Add((new Vector2(1540, 1652), Shapes.Hex(navy), "Summit Aircraft")); Pins.Add((new Vector2(1100, 1690), Shapes.Hex("#6E1423"), "Second Wind"));
        }
    }
}
