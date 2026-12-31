using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Ibiza: a white town folded into walls that were built to keep pirates out, and an island that now sells them tickets. The walled town on
    /// its hill (Dalt Vila) and the streets below are here; the beach, the harbor, the clubs, the salt pans and the big rock in the sea are in
    /// CityIbizaOuter.cs; what moves is in LifeIbiza.cs. No trains: you fly in, or you come on somebody's boat.
    public partial class Ibiza : IberCity
    {
        public override string Id => "ibiza"; public override string Name => "Ibiza";
        public override string Language => "Spanish"; public override string Hello => "¡Uep! Come va això?"; public override string Thanks => "¡Moltes gràcies, guapo!";
        public const float OX = -10400, OZ = -27800; public override Vector2 Origin => new Vector2(OX, OZ);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 792);
        protected override Rect City => Rect.MinMaxRect(-304, -456, 304, 368);
        public override bool Rails => false; protected override float SX => 0; protected override float SZ => 0;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "LLOGUER DE JEEPS"; protected override string AirPaint => "#E0508A";
        protected override string Look => "ibiza"; protected override string Grand => "ibiza";
        protected override string LookAt(float x, float z) => z > 145 || x > 100 ? "ibiza" : "ibiza moderna";
        protected override (int, int) Floors(float x, float z) => x < -200 ? (4, 5) : z > 145 ? (2, 4) : (3, 4);
        protected override (int a, int b) Lots => (3, 6);
        protected override string Paving => "#C2B8A4"; protected override string Grass => "#B49E68"; protected override string Awning => "#E0508A";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Date; protected override Town.EuroPlant YardTree => Town.EuroPlant.Oleander;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Date, Town.EuroPlant.Oleander, Town.EuroPlant.Umbrella);
        protected override string TicketSign => "TIQUETS"; protected override string CafeSign => "CAFÈ CALETA";
        protected override string[] UpNames => new[] { "Passeig de Ponent", "Carrer de Aragó", "Avinguda d'Espanya", "Carrer d'Extremadura", "Avinguda d'Ignasi Wallis", "Carrer de la Verge", "Ronda de la Muralla" };
        protected override string[] AcrossNames => new[] { "Avinguda de ses Salines", "Carrer de Navarra", "Avinguda de Sant Jordi", "Carrer de Galícia", "Carrer de Castella", "Via Púnica", "Passeig de Vara de Rey", "Carrer de sa Creu", "Moll del Port" };
        protected override string Flowers => "FLORS"; protected override string[] StallNames => new[] { "FRUITA", "SOBRASSADA", "PEIX DE LA MAR", "FLAÓ I ORELLETES", "SUCS FREDS", "OUS I HERBES" };
        protected override Material Flat => roof; protected override Material Lead => iron;
        public static Vector3 I3(float x, float y, float z) => new Vector3(OX + x, y, OZ + z);
        const float Low = -1.4f; protected override float WaterY(float x, float z) => Low;
        Material cal, chalk, straw, fort, fortDark, redEarth, asph, club, brine, brinePink, brineBlue, salt, boards, turq, cloth, cane, juniper;

        // ---------- The hill ----------

        /// The walled town in local meters: the inside of the walls, and the walk along their top (8 m) round it.
        const float HX0 = 392, HX1 = 632, HZ0 = -120, HZ1 = 184, Walk = 8, Foot = 56; public const float TownLow = 30, TownHigh = 46;
        /// Up along the two side streets: level by the gates, then a steady climb to the cathedral.
        static float Climb(float z) => z >= 128 ? TownLow : z <= 0 ? TownHigh : Mathf.Lerp(TownHigh, TownLow, z / 128);
        /// The four terraces in the middle, with a bank of stone between one and the next.
        static float Terrace(float z)
        {
            float S(float a, float b, float lo, float hi) => Mathf.Lerp(hi, lo, Mathf.InverseLerp(a, b, z)); return z >= 120 ? 30 : z > 112 ? S(112, 120, 30, 35) : z >= 64 ? 35 : z > 56 ? S(56, 64, 35, 40) : z >= 8 ? 40 : z > 0 ? S(0, 8, 40, 46) : 46;
        }
        static float Within(float x, float z)
        {
            float side = Mathf.Min(x - HX0, HX1 - x); if (side <= 24) return Climb(z); if (side >= 32) return Terrace(z); return Mathf.Lerp(Climb(z), Terrace(z), (side - 24) / 8);
        }
        static float Hill0(float x, float z)
        {
            float cx = Mathf.Clamp(x, HX0, HX1), cz = Mathf.Clamp(z, HZ0, HZ1); if (cx == x && cz == z) return Within(x, z); float under = Climb(cz) - 16, d = Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz)); if (d <= Walk) return Mathf.Lerp(Within(cx, cz), under, d / Walk);
            d = Off(Rect.MinMaxRect(HX0 - Walk, HZ0 - Walk, HX1 + Walk, HZ1 + Walk), x, z); return d >= Foot ? 0 : under * (1 - Ease(d / Foot));
        }
        static float Rough(float x, float z) => Mathf.Sin(x * 0.012f + z * 0.008f + 2) * 0.5f + Mathf.Sin(x * 0.027f - z * 0.019f) * 0.3f + Mathf.Sin(z * 0.041f + x * 0.013f) * 0.2f;
        /// The slope is dug away beside the ramp up to the gate, or the grass would lie over its lower end.
        static float ByRamp(float x, float z)
        {
            if (x < 290 || x > 376 || z < -44 || z > 170) return 1e6f; float best = 1e6f; for (int i = 0; i + 1 < RampLine.Length; i++) { Vector3 a = RampLine[i], b = RampLine[i + 1]; float dx = b.x - a.x, dz = b.z - a.z, t = Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / (dx * dx + dz * dz)), ex = x - a.x - dx * t, ez = z - a.z - dz * t, off = Mathf.Sqrt(ex * ex + ez * ez); best = Mathf.Min(best, Mathf.Max(0, Mathf.Lerp(a.y, b.y, t) - 0.5f) + Mathf.Max(0, off - 11) * 0.9f); }
            return best;
        }
        static readonly Vector3[] RampLine = { new Vector3(300, 0, -24), new Vector3(336, 0, -14), new Vector3(341, 5.4f, 20), new Vector3(347, 13.4f, 68), new Vector3(351, 21.2f, 112) };
        protected override float Hills(float x, float z)
        {
            float h = Hill0(x, z); if (h > 0) return Mathf.Min(h, ByRamp(x, z)); float far = Mathf.Max(Soft(770, 920, x), Soft(-560, -700, z) * Soft(330, 460, x)) * Soft(-890, -800, z); return far <= 0 ? 0 : far * (26 + 20 * Rough(x, z));
        }
        protected override Material Cover(float x, float z, float slope)
        {
            if (x > HX0 && x < HX1 && z > HZ0 && z < HZ1) return slope > 0.3f ? fortDark : cobble; if (x > HX0 - 66 && x < HX1 + 66 && z > HZ0 - 66 && z < HZ1 + 66) return slope > 0.55f ? rock : slope > 0.25f ? dry : straw; return slope > 0.9f ? rock : Rough(x, z) > 0.1f ? pine : dry;
        }
        protected override Material FarGround(float x, float z) => straw;

        protected override void Plan()
        {
            HillsBegin(); IberBegin(); straw = grass; cal = Surf.Get("stucco", "#FAF8F3", 1) ?? white; chalk = Surf.Get("stucco", "#EDE8DC", 1) ?? cream; fort = EuroTex.Stone("#C9AD7E", 1.3f); fortDark = EuroTex.Stone("#A68F68", 1.2f); redEarth = Surf.Get("dirt", "#A65A38", 1) ?? clay; asph = Surf.Get("asphalt", "#565453", 1) ?? asphalt; club = M("#17181E", 0.25f); salt = M("#F6F6F4", 0.35f); brine = M("#C9DDE2", 0.85f); brinePink = M("#E8A8B4", 0.8f); brineBlue = M("#7FB6C6", 0.85f); boards = Surf.Get("boards", "#B08E66", 1) ?? teak; turq = M("#2E9AA0", 0.3f); cloth = M("#F4EFE2", 0.05f); cane = Surf.Get("weave", "#C9A86E", 1) ?? straw2; juniper = Look2("#6E5238"); water = EuroTex.Water("#1F93A8"); rock = Surf.Get("rock", "#A08C70") ?? rock;
            Up(-297, 14, -200, 10, -107, 14, -10, 10, 93, 14, 200, 10, 297, 14); Across(-449, 14, -350, 10, -250, 14, -150, 10, -50, 14, 50, 10, 150, 14, 260, 10, 361, 14);
            Canal(-1000, -888, -400, 792); Canal(-400, 384, 440, 640);
            Take(-290, -243, -205, -155); Take(-100, -442, -15, -355); Take(-5, 157, 86, 255); Take(100, 157, 195, 255); Take(-195, 55, -114, 143); Take(205, -243, 290, -155);
            OuterRoads();
            District("Dalt Vila", HX0, HZ0, HX1, HZ1); District("La Marina", -5, 157, 304, 384); District("Vara de Rey", -5, 143, 100, 260); District("Eixample", -205, -243, 297, 143); District("Platja de Ponent", -400, -456, -297, 384); District("Platja de ses Salines", -400, -888, -330, -456); District("Ses Salines", -330, -888, 60, -480); District("El Port", -400, 384, 440, 640); District("Marina Botafoc", -400, 640, 500, 792); District("Sant Jordi", -297, -456, 304, -243); District("Sa Dàlia", 520, 400, 720, 580); District("Santa Agnès", 620, -540, 820, -390); District("The Mediterranean", -1000, -888, -400, 792);
            Sight("Dalt Vila", 330, 150, -90); Sight("Portal de ses Taules", 372, 144, 90); Sight("Cathedral of Santa Maria", 512, -50, 180); Sight("The castle", 590, -44, 180); Sight("Baluard de Santa Llúcia", 512, 180, 0); Sight("Vara de Rey", 40, 176, 0); Sight("Mercat Vell", 147, 162, 0); Sight("Church of Sant Elm", -154, 58, 0); Sight("Hotel Maralta", -296, -199, 90); Sight("Club Somni", -57, -352, 180);
            OuterSights();
            Paint("#EFE6D4", HX0 - 8, HZ0 - 8, HX1 + 8, HZ1 + 8, 1); Paint("#D9C8A4", 480, -112, 544, -60, 2); Paint("#EBD9B0", -400, -860, -322, 372, 1); Paint("#D9CDB8", -2, 160, 83, 252, 2); Paint("#3E3E48", -96, -430, -20, -364, 2); Paint("#7FD0DA", -266, -224, -236, -174, 2);
        }
        static Material Look2(string hex) => PocketPet.Look.Wood(hex);

        protected override IEnumerator Sights()
        {
            yield return Walls(); yield return Gates(); yield return Streets(); yield return Santa(); yield return Castle(); VaraDeRey(); yield return null; Mercat(); yield return null; { WhiteChurch(At(-154.5f, 72, 0), 9, 34, "SANT ELM", 610); K(-154, 99).Ground(slabG, L.R(-192, 58, -117, 140), 0.014f, 0.4f); Town.EuroWalk(L, Rect.MinMaxRect(-195, 55, -114, 143), 3, 0, false, 451); Trees(Town.EuroPlant.Olive, 6, -180, 80, -180, 100, -180, 120, -129, 80, -129, 100, -129, 120); Benches(-176, 66, -166, 66, 2, 0); Benches(-142, 66, -132, 66, 2, 0); } yield return null; yield return Outer();
        }

        // ---------- The walls ----------

        /// One length of the great wall, a to b with the outside on the left: the leaning face, the round cordon, the parapet with its gaps.
        void Rampart(Vector2 a, Vector2 b, float ha, float hb, bool guns = false)
        {
            var d = b - a; float len = d.magnitude; d /= len; var n = new Vector2(-d.y, d.x); int steps = Mathf.Max(1, Mathf.CeilToInt(len / 8)); float most = 0;
            for (int i = 0; i < steps; i++)
            {
                float t0 = i / (float)steps, t1 = (i + 1f) / steps; var p = a + d * len * t0; var q = a + d * len * t1; float y0 = Mathf.Lerp(ha, hb, t0), y1 = Mathf.Lerp(ha, hb, t1); float g0 = WallFoot(p, n), g1 = WallFoot(q, n), o0 = (y0 - g0) * 0.09f, o1 = (y1 - g1) * 0.09f; most = Mathf.Max(most, Mathf.Max(o0, o1)); Vector3 V(Vector2 o, float y, float off) => P(o.x + n.x * off, y, o.y + n.y * off); var k = K((p.x + q.x) / 2 + n.x, (p.y + q.y) / 2 + n.y);
                k.Face(fort, V(q, g1, o1), V(q, y1 - 0.5f, 0), V(p, y0 - 0.5f, 0), V(p, g0, o0), Vector2.one * 0.25f); k.Tube(fortDark, V(p, y0 - 0.55f, 0.02f), V(q, y1 - 0.55f, 0.02f), 0.24f, 7, false); void Block(float s0, float s1, float up) { var m = p + (q - p) * (s0 + s1) / 2; float y = Mathf.Lerp(y0, y1, (s0 + s1) / 2), l = (q - p).magnitude * (s1 - s0); var dir = new Vector3(q.x - p.x, y1 - y0, q.y - p.y); k.Box(fort, P(m.x - n.x * 0.45f, y + (up - 0.5f) / 2, m.y - n.y * 0.45f), new Vector3(0.9f, up + 0.5f, l / Mathf.Max(0.5f, new Vector2(dir.x, dir.z).magnitude) * dir.magnitude + 0.02f), Quaternion.LookRotation(dir), Vector2.one * 0.3f, true, true); }
                if (guns && steps > 1 && i % 2 == 0) { Block(0, 0.42f, 1.2f); Block(0.42f, 0.58f, 0.62f); Block(0.58f, 1, 1.2f); } else Block(0, 1, 1.2f);
            }
            var c = (a + b) / 2; float yaw = Mathf.Atan2(-n.x, -n.y) * Mathf.Rad2Deg; if (Mathf.Abs(n.x) > 0.9999f) { float x0 = a.x + n.x * most, x1 = a.x - n.x * 0.95f; Solid(Mathf.Min(x0, x1), Mathf.Min(a.y, b.y), Mathf.Max(x0, x1), Mathf.Max(a.y, b.y)); } else if (Mathf.Abs(n.y) > 0.9999f) { float z0 = a.y + n.y * most, z1 = a.y - n.y * 0.95f; Solid(Mathf.Min(a.x, b.x), Mathf.Min(z0, z1), Mathf.Max(a.x, b.x), Mathf.Max(z0, z1)); } 
        }

        static Vector2 Turned(Vector2 dir, float u, float v) => new Vector2(dir.y, -dir.x) * u + dir * v;
        float WallFoot(Vector2 o, Vector2 n) => Mathf.Min(Height(o.x + n.x * 5, o.y + n.y * 5), Mathf.Min(Height(o.x + n.x * 3, o.y + n.y * 3), Height(o.x + n.x, o.y + n.y))) - 1.4f;
        /// An arrowhead that sticks out of the wall, so that nobody can stand at its foot without somebody else looking at them. base points lie on the wall.
        void Bastion(string name, Vector2 mid, Vector2 dir, float y, float half, float reach, int guns)
        {
            var p = new[] { mid + Turned(dir, -half, 0), mid + Turned(dir, -half - 1.6f, reach * 0.52f), mid + Turned(dir, 0, reach), mid + Turned(dir, half + 1.6f, reach * 0.52f), mid + Turned(dir, half, 0) }; for (int i = 0; i < 4; i++) Rampart(p[i], p[i + 1], y, y, true); for (int i = 1; i < 4; i++)
            {
                // The walls lean, so at a corner their feet stand apart: the stone between them.
                Vector2 N(int j) { var d = (p[j + 1] - p[j]).normalized; return new Vector2(-d.y, d.x); } Vector2 n1 = N(i - 1), n2 = N(i), o = p[i]; float f1 = WallFoot(o, n1), f2 = WallFoot(o, n2), l1 = (y - f1) * 0.09f, l2 = (y - f2) * 0.09f; K(o.x + n1.x, o.y + n1.y).Tri(fort, P(o.x + n2.x * l2, f2, o.y + n2.y * l2), P(o.x, y - 0.5f, o.y), P(o.x + n1.x * l1, f1, o.y + n1.y * l1), new Vector2(0, f2) * 0.25f, new Vector2(0.5f, y) * 0.25f, new Vector2(1, f1) * 0.25f);
            }
            // What stops you: the leaning face at the height of a chest, corners and all, and the parapet behind it.
            { Vector2 N(int j) { var d = (p[j + 1] - p[j]).normalized; return new Vector2(-d.y, d.x); } var band = new List<Vector2>(); for (int i = 0; i < 5; i++) foreach (int j in new[] { i - 1, i }) if (j >= 0 && j < 4) { var n = N(j); band.Add(p[i] + n * Mathf.Max(0, (y - WallFoot(p[i], n) - 2.6f) * 0.09f)); } for (int i = 4; i >= 0; i--) { var n1 = N(Mathf.Max(0, i - 1)); var n2 = N(Mathf.Min(3, i)); band.Add(p[i] - (n1 + n2) / (1 + Vector2.Dot(n1, n2)) * 0.95f); } SolidShape(band, 0.2f); }
            // Its floor, the lawn in the middle, the cannons looking at a sea with no pirates in it, and a stone sentry box on the point.
            var c = mid + dir * reach * 0.4f; var k = K(c.x, c.y); var pts = new List<Vector2>(p); pts.Insert(0, mid + Turned(dir, -half, -5)); pts.Add(mid + Turned(dir, half, -5)); for (int i = 1; i + 1 < pts.Count; i++) k.Tri(slabG, P(pts[0].x, y + 0.03f, pts[0].y), P(pts[i].x, y + 0.03f, pts[i].y), P(pts[i + 1].x, y + 0.03f, pts[i + 1].y), pts[0] * 0.3f, pts[i] * 0.3f, pts[i + 1] * 0.3f);
            var deck = new Abroad.Deck { Fill = true, Shape = pts.ConvertAll(o => new Vector2(OX + o.x, OZ + o.y)), Name = name, Half = half + 2 }; var d0 = mid - dir * 6; var d1 = mid + dir * reach; deck.P.Add(P(d0.x, y + 0.03f, d0.y)); deck.P.Add(P(d1.x, y + 0.03f, d1.y)); L.Decks.Add(deck.Close()); L.Map.Add((L.R(c.x - half, c.y - half, c.x + half, c.y + half), Shapes.Hex("#E3D3B0"), 2));
            var tip = mid + dir * (reach - 3.2f); k.Cyl(fort, P(tip.x, y, tip.y), 1.3f, 2.9f, 8, false); k.Cyl(fortDark, P(tip.x, y + 2.9f, tip.y), 1.5f, 0.2f, 8); k.Dome(fort, P(tip.x, y + 3.1f, tip.y), 1.3f, 1.2f, 8, 4); k.Dome(fortDark, P(tip.x, y + 4.25f, tip.y), 0.24f, 0.4f, 6, 3); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.4f; k.Box(dark, P(tip.x + Mathf.Cos(a) * 1.24f, y + 1.9f, tip.y + Mathf.Sin(a) * 1.24f), new Vector3(0.1f, 0.8f, 0.24f), -a * Mathf.Rad2Deg, 1, true, true); } SolidPoly(tip.x, tip.y, 1.4f, 8, 0);
            for (int i = 0; i < guns; i++) { float e = i % 2 == 0 ? -1 : 1; var g = mid + Turned(dir, e * half * 0.72f, reach * 0.42f); Cannon(g.x, y + 0.03f, g.y, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg - e * 58); } var b = mid + dir * reach * 0.3f; float yb = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg; Town.EuroBenchAt(L, P(b.x, y + 0.03f, b.y), yb + 180, false); Someone(b.x + dir.y * 3, y + 0.03f, b.y - dir.x * 3, yb);
        }
        void Cannon(float x, float y, float z, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); var k = K(x, z); var at = P(x, y, z); Vector3 A(float a, float b, float c) => at + q * new Vector3(a, b, c); foreach (int e in new[] { -1, 1 }) { k.Box(oak, A(e * 0.36f, 0.5f, -0.3f), new Vector3(0.14f, 0.5f, 1.8f), q, Vector2.one, true, true); foreach (float w in new[] { -0.9f, 0.4f }) k.Tube(iron, A(e * 0.46f, 0.26f, w), A(e * 0.58f, 0.26f, w), 0.26f, 10); } k.Tube(iron, A(0, 0.86f, -1.1f), A(0, 1.06f, 1.5f), 0.24f, 10, true, 0.16f); k.Tube(iron, A(0, 1.03f, 1.36f), A(0, 1.06f, 1.56f), 0.21f, 10); k.Dome(iron, A(0, 0.78f, -1.2f), 0.13f, 0.2f, 6, 3); for (int i = 0; i < 3; i++) k.Dome(iron, A(0.95f + i % 2 * 0.24f, i == 2 ? 0.18f : 0, -0.5f - i / 2 * 0.1f), 0.12f, 0.22f, 7, 3); SolidPoly(x, z, 0.85f, 6, 0);
        }

        IEnumerator Walls()
        {
            const float X0 = HX0 - Walk, X1 = HX1 + Walk, Z0 = HZ0 - Walk, Z1 = HZ1 + Walk, C = 21.2f, H = 15; Vector2 V(float x, float z) => new Vector2(x, z); void Up(float x, float a, float b, bool west) { foreach (var (p, q) in new[] { (a, Mathf.Clamp(0, a, b)), (Mathf.Clamp(0, a, b), Mathf.Clamp(128, a, b)), (Mathf.Clamp(128, a, b), b) }) if (q - p > 0.1f) { if (west) Rampart(V(x, p), V(x, q), Climb(p), Climb(q), true); else Rampart(V(x, q), V(x, p), Climb(q), Climb(p), true); } }
            Up(X0, Z0 + C, -50 - H, true); Up(X0, -50 + H, 139.6f, true); Up(X0, 148.4f, Z1 - C, true); yield return null; Up(X1, Z0 + C, -50 - H, false); Up(X1, -50 + H, 137.6f, false); Up(X1, 150.4f, Z1 - C, false); yield return null;
            Rampart(V(X0 + C, Z1), V(512 - H, Z1), 30, 30, true); Rampart(V(512 + H, Z1), V(X1 - C, Z1), 30, 30, true); Rampart(V(X1 - C, Z0), V(512 + H, Z0), 46, 46, true); Rampart(V(512 - H, Z0), V(X0 + C, Z0), 46, 46, true); yield return null;
            // The walk along the top, all the way round.
            void Strip(string name, float ax, float az, float bx, float bz) { bool ns = ax == bx; int n = Mathf.CeilToInt((ns ? Mathf.Abs(bz - az) : Mathf.Abs(bx - ax)) / 8); for (int i = 0; i < n; i++) { float x0 = ns ? ax - 4 : Mathf.Lerp(ax, bx, i / (float)n), x1 = ns ? ax + 4.4f : Mathf.Lerp(ax, bx, (i + 1f) / n), z0 = ns ? Mathf.Lerp(az, bz, i / (float)n) : az - 4, z1 = ns ? Mathf.Lerp(az, bz, (i + 1f) / n) : az + 4.4f; if (ns && ax > 512) { x0 -= 0.4f; x1 -= 0.4f; } if (!ns && az > 0) { z0 -= 0.4f; z1 -= 0.4f; } float y0 = Climb(z0) + 0.016f, y1 = Climb(z1) + 0.016f; K((x0 + x1) / 2, (z0 + z1) / 2).Hill(slabG, P(x0, y0, z0), P(x0, y1, z1), P(x1, y1, z1), P(x1, y0, z0), new Vector2(x0, z0) * 0.4f, new Vector2(x0, z1) * 0.4f, new Vector2(x1, z1) * 0.4f, new Vector2(x1, z0) * 0.4f); } var d = new Abroad.Deck { Fill = true, Name = name, Half = 4.6f }; if (ns) { foreach (float z in new[] { az, 0, 128, bz }) d.P.Add(P(ax, Climb(z) + 0.016f, z)); } else { d.P.Add(P(ax, Climb(az) + 0.016f, az)); d.P.Add(P(bx, Climb(bz) + 0.016f, bz)); } L.Decks.Add(d.Close()); }
            Strip("The west wall", X0 + 4, Z0, X0 + 4, Z1); Strip("The east wall", X1 - 4, Z0, X1 - 4, Z1); Strip("The north wall", X0, Z1 - 4, X1, Z1 - 4); Strip("The south wall", X0, Z0 + 4, X1, Z0 + 4); yield return null;
            const float R = 0.7071f; float o = H; Bastion("Baluard de Santa Llúcia", V(512, Z1), V(0, 1), 30.02f, H, 30, 4); Bastion("Baluard de Sant Bernat", V(512, Z0), V(0, -1), 46.02f, H, 28, 2); Bastion("Baluard de Sant Pere", V(X0, -50), V(-1, 0), 46.02f, H, 26, 2); Bastion("Baluard de Santa Tecla", V(X1, -50), V(1, 0), 46.02f, H, 26, 2); yield return null;
            Bastion("Baluard de Sant Joan", V(X0 + o * R, Z1 - o * R), V(-R, R), 30.02f, H, 40, 3); Bastion("Baluard del Portal Nou", V(X1 - o * R, Z1 - o * R), V(R, R), 30.02f, H, 40, 2); Bastion("Baluard de Sant Jaume", V(X0 + o * R, Z0 + o * R), V(-R, -R), 46.02f, H, 40, 3); Bastion("Baluard de Sant Jordi", V(X1 - o * R, Z0 + o * R), V(R, -R), 46.02f, H, 40, 2); yield return null;
            // Prickly pears and agaves in the rocks below.
            var r = new System.Random(77); var spike = M("#7E9A72", 0.1f); var pad = M("#6E8E4A", 0.1f); int put = 0; for (int i = 0; i < 700 && put < 130; i++) { float x = Mathf.Lerp(336, 700, (float)r.NextDouble()), z = Mathf.Lerp(-176, 240, (float)r.NextDouble()), off = Off(Rect.MinMaxRect(X0, Z0, X1, Z1), x, z); if (off < 4 || off > 46 || NearWay(x, z, 6) || x < 372 && z > -40 && z < 160 || Off(Rect.MinMaxRect(X0 - 30, 128, X0, 162), x, z) < 2) continue; bool near = false; foreach (var d in L.Decks) if (d.Over(OX + x, OZ + z, out _, out _, out _, 3)) near = true; if (near) continue; put++; var at = G(x, z); var k = K(x, z); if (put % 2 == 0) for (int j = 0; j < 11; j++) { float a = j * 2.4f, t = 0.3f + j % 3 * 0.3f; k.Tube(spike, at, at + new Vector3(Mathf.Cos(a) * t, 1.3f - t * 0.6f, Mathf.Sin(a) * t) * 1.2f, 0.1f, 4, false, 0.01f); } else for (int j = 0; j < 7; j++) { float a = j * 1.9f, h = 0.2f + j * 0.22f; var c = at + new Vector3(Mathf.Cos(a) * 0.35f, h + 0.25f, Mathf.Sin(a) * 0.35f); k.Tube(pad, c, c + new Vector3(0.05f * Mathf.Cos(a), 0, 0.07f), 0.34f, 8); if (j > 3) k.Dome(M("#C8322E", 0.2f), c + Vector3.up * 0.3f, 0.06f, 0.12f, 5, 3); } if (put % 40 == 0) yield return null; }
        }

        // ---------- The gates ----------

        public static Vector3 GateAt => I3(398, TownLow, 144);
        /// A stone ramp up the side of the hill, a drawbridge, and a gate with two Romans who have lost their heads over the place.
        IEnumerator Gates()
        {
            var way = new[] { new Vector3(336, 0, -14), new Vector3(341, 5.4f, 20), new Vector3(347, 13.4f, 68), new Vector3(351, 21.2f, 112), new Vector3(354.5f, 25.6f, 134), new Vector3(363, 28.2f, 143), new Vector3(375, 29.9f, 144), new Vector3(393, 30.016f, 144) }; const float W = 3.6f; var deck = new Abroad.Deck { Fill = true, Name = "Portal de ses Taules", Half = W }; foreach (var p in way) deck.P.Add(P(p.x, p.y + 0.02f, p.z)); L.Decks.Add(deck.Close()); Vector2 F(Vector3 p) => new Vector2(p.x, p.z);
            // Its two edges, mitred at the corners.
            Vector2 Edge(int i, int e, float w) { var a = i > 0 ? (F(way[i]) - F(way[i - 1])).normalized : (F(way[1]) - F(way[0])).normalized; var b = i + 1 < way.Length ? (F(way[i + 1]) - F(way[i])).normalized : a; var m = (a + b).normalized; var n = new Vector2(m.y, -m.x); return F(way[i]) + n * e * w / Mathf.Max(0.5f, Vector2.Dot(m, a)); }
            for (int i = 0; i + 1 < way.Length - 1; i++)
            {
                float len = (F(way[i + 1]) - F(way[i])).magnitude; int n = Mathf.CeilToInt(len / 7); for (int j = 0; j < n; j++)
                {
                    float t0 = j / (float)n, t1 = (j + 1f) / n, y0 = Mathf.Lerp(way[i].y, way[i + 1].y, t0) + 0.02f, y1 = Mathf.Lerp(way[i].y, way[i + 1].y, t1) + 0.02f; Vector2 E(int e, float t, float w) => Vector2.Lerp(Edge(i, e, w), Edge(i + 1, e, w), t); Vector3 V(Vector2 o, float y) => P(o.x, y, o.y); var l0 = E(-1, t0, W); var l1 = E(-1, t1, W); var r0 = E(1, t0, W); var r1 = E(1, t1, W); var c = (l0 + r1) / 2; var k = K(c.x, c.y);
                    k.Quad(cobble, V(l0, y0), V(l1, y1), V(r1, y1), V(r0, y0), l0 * 0.5f, l1 * 0.5f, r1 * 0.5f, r0 * 0.5f); foreach (int e in new[] { -1, 1 })
                    {
                        var p0 = E(e, t0, W); var p1 = E(e, t1, W); var o0 = E(e, t0, W + 0.6f); var o1 = E(e, t1, W + 0.6f); float g0 = Mathf.Min(y0, Height(o0.x, o0.y)) - 0.8f, g1 = Mathf.Min(y1, Height(o1.x, o1.y)) - 0.8f; const float U = 1.05f;
                        if (e < 0) { k.Face(fort, V(o1, g1), V(o1, y1 + U), V(o0, y0 + U), V(o0, g0), Vector2.one * 0.25f); k.Face(fort, V(p0, y0 - 0.2f), V(p0, y0 + U), V(p1, y1 + U), V(p1, y1 - 0.2f), Vector2.one * 0.25f); k.Quad(fortDark, V(p0, y0 + U), V(o0, y0 + U), V(o1, y1 + U), V(p1, y1 + U), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } else { k.Face(fort, V(o0, g0), V(o0, y0 + U), V(o1, y1 + U), V(o1, g1), Vector2.one * 0.25f); k.Face(fort, V(p1, y1 - 0.2f), V(p1, y1 + U), V(p0, y0 + U), V(p0, y0 - 0.2f), Vector2.one * 0.25f); k.Quad(fortDark, V(o0, y0 + U), V(p0, y0 + U), V(p1, y1 + U), V(o1, y1 + U), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                    }
                }
                foreach (int e in new[] { -1, 1 }) SolidShape(e < 0 ? new[] { Edge(i, -1, W + 0.6f), Edge(i, -1, W), Edge(i + 1, -1, W), Edge(i + 1, -1, W + 0.6f) } : new[] { Edge(i, 1, W), Edge(i, 1, W + 0.6f), Edge(i + 1, 1, W + 0.6f), Edge(i + 1, 1, W) }, 0.5f);
            }
            yield return null;
            // The drawbridge: planks, chains, and a drop under them.
            { var k = K(380, 144); for (int i = 0; i < 14; i++) B(k, i % 3 == 0 ? oak : juniper, 375 + i * 0.64f, 375.6f + i * 0.64f, 29.84f, 30.02f, 140.4f, 147.6f, true); foreach (int e in new[] { -1, 1 }) { float z = 144 + e * 3.75f; B(k, oak, 375, 384, 29.7f, 30.1f, z - 0.15f, z + 0.15f, true); k.Tube(iron, P(376, 30.1f, z), P(384, 36, z), 0.05f, 5); for (int i = 0; i < 7; i++) k.Tube(oak, P(375.4f + i * 1.3f, 30, z), P(375.4f + i * 1.3f, 31.05f, z), 0.05f, 5); k.Tube(oak, P(375.2f, 31.05f, z), P(383.8f, 31.05f, z), 0.06f, 5); L.Solid(L.R(374.6f, z - 0.15f, 384, z + 0.15f), 28.4f, 32); } }
            // The gate: a house on the wall with a hole through it, the king's arms, and the statues in their niches.
            { var s = new Site(L, P(383.6f, TownLow, 144), 90); var k = K(387, 144); const float D = 8.4f, H = 10; foreach (int e in new[] { -1, 1 }) { s.Box(k, fort, e < 0 ? -8 : 2.6f, e < 0 ? -2.6f : 8, 0, H, 0, D); s.Solid(e < 0 ? -8 : 2.6f, e < 0 ? -2.6f : 8, 0, D); } s.Box(k, fort, -2.6f, 2.6f, 6.6f, H, 0, D); ArchCut(k, s, 0, 4, 2.6f, 6.62f, 0, D, fort, 1); s.Box(k, fortDark, -8.4f, 8.4f, H, H + 0.5f, -0.4f, D + 0.4f); Merlons(k, fort, s.W(-8, H + 0.5f, 0.4f), s.W(8, H + 0.5f, 0.4f), false); Merlons(k, fort, s.W(8, H + 0.5f, D - 0.4f), s.W(-8, H + 0.5f, D - 0.4f), false);
              foreach (var (q, first) in new[] { (s, true), (s.In(0, 0, D, 180), false) }) { foreach (int e in new[] { -1, 1 }) { q.Box(k, mont, e * 3.1f - 0.3f, e * 3.1f + 0.3f, 0, 6.8f, -0.3f, 0); q.Box(k, mont, e * 7.6f - 0.3f, e * 7.6f + 0.3f, 0, H, -0.2f, 0); q.Solid(e * 3.1f - 0.3f, e * 3.1f + 0.3f, -0.3f, 0); if (first) { Opening(k, q, e * 5.3f, 1.2f, 1.5f, 3.4f, true, mont, fortDark, 0.2f); q.Box(k, mont, e * 5.3f - 0.9f, e * 5.3f + 0.9f, 0.9f, 1.2f, -0.7f, 0); var o = q.W(e * 5.3f, 1.2f, -0.35f); k.Cyl(marble, o, 0.32f, 1.1f, 9, true, 0.5f, 0.24f); k.Cyl(marble, o + Vector3.up * 1.1f, 0.25f, 0.8f, 9, true, 0.5f, 0.34f); k.Tube(marble, o + Vector3.up * 1.7f - q.W(0, 0, 0) + q.W(0.3f, 0, 0), o + new Vector3(0, 1.1f, 0) + q.W(0.1f, 0, -0.24f) - q.W(0, 0, 0), 0.08f, 6); k.Cyl(marble, o + Vector3.up * 1.9f, 0.11f, 0.12f, 7); } } if (first) { q.Box(k, marble, -1.5f, 1.5f, 7, 9.4f, -0.2f, 0); q.Box(k, fortDark, -0.9f, 0.9f, 7.4f, 9, -0.3f, -0.2f); foreach (int e in new[] { -1, 1 }) Lion(k, q.W(e * 1.2f, 7, -0.3f), q.Yaw + 180, 0.35f, marble); q.Box(k, gilt, -0.5f, 0.5f, 9.1f, 9.5f, -0.34f, -0.2f); } } foreach (int e in new[] { -1, 1 }) { var g = s.In(e * 2.6f, 0, 2.4f, e < 0 ? -90 : 90); g.Box(k, oak, -1.9f, 1.9f, 0, 5, -0.14f, 0); for (int i = 0; i < 12; i++) k.Dome(iron, g.W(-1.5f + i % 4, 0.8f + i / 4 * 1.6f, -0.14f), 0.08f, 0.1f, 5, 3); } }
            // The other gate, wide enough for a car, on the side where the road comes up.
            { var k = K(636, 144); foreach (int e in new[] { -1, 1 }) { float z = 144 + e * 5.6f; B(k, fort, 631.6f, 640.4f, 29.8f, 36, z - 1.2f, z + 1.2f); B(k, fortDark, 631.3f, 640.7f, 36, 36.5f, z - 1.5f, z + 1.5f); Pyr(k, fort, P(636, 36.5f, z), 1, 1.8f, 0.05f); Solid(631.6f, z - 1.2f, 640.4f, z + 1.2f); } Letters(P(640.5f, 34.8f, 149.6f), 90, "PORTAL NOU", "#F2E8D0", 2.2f, 0.4f); } yield return null;
        }

        // ---------- The streets inside ----------

        IEnumerator Streets()
        {
            int n = 0; void Hs(float a, float b, float c, float d, int f, int open, bool shops) { House(a, b, c, d, "ibiza blanca", f, 560 + n, open, -1, shops); n++; }
            // By the gates: the square where everybody eats, two rows of houses.
            foreach (var (a, c) in new[] { (426f, 440f), (440, 456), (456, 470), (470, 486), (486, 502), (522, 538), (538, 552), (552, 568), (568, 584), (584, 598) }) { Hs(a, 122, c, 134, 2 + (int)a % 3 / 2, 3, true); if (n % 4 == 0) yield return null; } foreach (var (a, c) in new[] { (548f, 562f), (562, 578), (578, 594) }) Hs(a, 156, c, 170, 2, 3, true); yield return null;
            // The two streets above it, houses on both sides, a stair street through the middle of all of them.
            foreach (var (z0, z1, z2, z3) in new[] { (66f, 78f, 95f, 108f), (10, 22, 39, 52) }) { foreach (var (a, c) in new[] { (426f, 442f), (442, 456), (456, 472), (472, 488), (488, 503), (521, 536), (536, 552), (552, 566), (566, 582), (582, 598) }) { int f = 2 + ((int)a * 7 + (int)z0) % 5 / 3; Hs(a, z0, c, z1, f, 3, (int)a % 3 == 0); Hs(a, z2, c, z3, f == 2 ? 3 : 2, 3, false); if (n % 4 < 2) yield return null; } }
            // Up top the canons' houses, against the wall walk's inner edge.
            foreach (var (a, c) in new[] { (426f, 442f), (442, 458), (458, 472) }) { Hs(a, -20, c, -6, 2, 3, false); Hs(a, -114, c, -100, 2, 2, false); } yield return null;
            // The banks between the terraces: a parapet over each, and steps that go straight up the middle.
            foreach (var (z, top, low) in new[] { (112f, 35f, 30f), (56, 40, 35), (0, 46, 40) })
            {
                foreach (var (x0, x1) in new[] { (424f, 508f), (516, 600) }) { for (float x = x0; x < x1; x += 21) { float e = Mathf.Min(x1, x + 21); var k = K((x + e) / 2, z - 0.4f); B(k, cal, x, e, top - 0.5f, top + 0.95f, z - 0.7f, z - 0.2f); B(k, fortDark, x, e, top + 0.95f, top + 1.05f, z - 0.78f, z - 0.12f); for (float g = x + 2; g < e; g += 5.2f) { k.Cyl(M("#B0603C"), P(g, top + 1.05f, z - 0.45f), 0.15f, 0.26f, 8, true, 0.5f, 0.2f); k.Dome(green, P(g, top + 1.28f, z - 0.45f), 0.24f, 0.3f, 6, 3); for (int j = 0; j < 4; j++) k.Dome(M((int)(g + z) % 2 == 0 ? "#D83A6E" : "#C8322E", 0.1f), P(g + Mathf.Cos(j * 1.6f) * 0.15f, top + 1.42f, z - 0.45f + Mathf.Sin(j * 1.6f) * 0.15f), 0.07f, 0.12f, 5, 3); } } Solid(x0, z - 0.75f, x1, z - 0.15f); }
                { var k = K(512, z + 4); int steps = Mathf.RoundToInt((top - low) / 0.2f); for (int i = 0; i < steps; i++) { float t = i / (float)steps, y = Mathf.Lerp(low, top, t) + 0.2f, zz = z + 8 - t * 8; B(k, i % 2 == 0 ? stone : slabG, 508.2f, 515.8f, y - 0.3f, y, zz - 8f / steps - 0.02f, zz); } foreach (int e in new[] { -1, 1 }) { float x = 512 + e * 4; k.Quad(cal, P(x - 0.25f, top + 0.9f, z), P(x - 0.25f, low + 0.9f, z + 8), P(x + 0.25f, low + 0.9f, z + 8), P(x + 0.25f, top + 0.9f, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(cal, P(x + 0.25f, top + 0.9f, z), P(x + 0.25f, low + 0.9f, z + 8), P(x - 0.25f, low + 0.9f, z + 8), P(x - 0.25f, top + 0.9f, z), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (float s in new[] { -0.25f, 0.25f }) { k.Face(cal, P(x + s, low - 0.4f, z + 8), P(x + s, low + 0.9f, z + 8), P(x + s, top + 0.9f, z), P(x + s, top - 0.4f, z), Vector2.one * 0.4f); k.Face(cal, P(x + s, top - 0.4f, z), P(x + s, top + 0.9f, z), P(x + s, low + 0.9f, z + 8), P(x + s, low - 0.4f, z + 8), Vector2.one * 0.4f); } Solid(x - 0.27f, z - 0.2f, x + 0.27f, z + 8); } }
            } yield return null;
            // Tables under white sails in the square, a palm, a well, cats.
            foreach (var (x, z) in new[] { (424f, 158f), (440, 158), (456, 158), (472, 158), (488, 158) }) { var k = K(x, z); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl(juniper, P(x + a * 5, 30, z + b * 4), 0.1f, 3 + (a + b) * 0.3f, 6); Solid(x + a * 5 - 0.12f, z + b * 4 - 0.12f, x + a * 5 + 0.12f, z + b * 4 + 0.12f); } Vector3 C(int a, int b) => P(x + a * 5, 33 + (a + b) * 0.3f, z + b * 4); k.Face(cloth, C(-1, -1), C(-1, 1), C(1, 1), C(1, -1), Vector2.one * 0.2f); k.Face(cloth, C(1, -1), C(1, 1), C(-1, 1), C(-1, -1), Vector2.one * 0.2f); foreach (int e in new[] { -1, 1 }) { Town.EuroCafe(L, P(x + e * 2.4f, 30, z), e * 40, null, false); Solid(x + e * 2.4f - 0.6f, z - 0.6f, x + e * 2.4f + 0.6f, z + 0.6f); } }
            { var k = K(516, 162); k.Cyl(cal, P(516, 30, 162), 1.3f, 0.95f, 14, false); k.Cyl(fortDark, P(516, 30.95f, 162), 1.45f, 0.14f, 14); k.Cyl(dark, P(516, 31.09f, 162), 1.05f, 0.01f, 14); foreach (int e in new[] { -1, 1 }) k.Cyl(juniper, P(516 + e * 1.2f, 31, 162), 0.08f, 1.7f, 6); k.Tube(juniper, P(514.6f, 32.6f, 162), P(517.4f, 32.6f, 162), 0.09f, 6); k.Tube(cream, P(516, 32.6f, 162), P(516, 31.5f, 162), 0.02f, 4); k.Cyl(oak, P(516, 31.2f, 162), 0.16f, 0.3f, 8, true, 0.5f, 0.2f); SolidPoly(516, 162, 1.45f, 10, 0); }
            Trees(Town.EuroPlant.Date, 9, 408, 168, 506, 172, 530, 172, 612, 168, 420, 174, 606, 122, 418, 122); Trees(Town.EuroPlant.Oleander, 4, 420, 86, 603, 86, 420, 30, 603, 30, 500, 176, 540, 176); foreach (float z in new[] { 144f, 86.5f, 30.5f }) for (float x = 430; x < 600; x += 28) if (Mathf.Abs(x - 512) > 6) Town.EuroLamp(L, G(x, z + (z > 140 ? 4 : 7)), 0, 0); foreach (float z in new[] { 110f, 60, 10, -40 }) { Town.EuroLamp(L, G(394.6f, z), 0, 90); Town.EuroLamp(L, G(629.4f, z), 0, -90); }
            // Bougainvillea over the corners, blue doors' worth of cats underneath.
            var bush = new[] { M("#D02E7E", 0.1f), M("#E0508A", 0.1f), M("#B8286A", 0.1f) }; var d0 = new System.Random(5); foreach (var (x, y, z) in new[] { (425.6f, 30f, 134.2f), (502.4f, 30, 134.2f), (521.6f, 30, 121.8f), (598.4f, 30, 134.2f), (425.6f, 35, 94.8f), (503.4f, 35, 78.2f), (520.6f, 35, 94.8f), (598.4f, 35, 78.2f), (425.6f, 40, 22.2f), (503.4f, 40, 38.8f), (520.6f, 40, 22.2f), (598.4f, 40, 38.8f), (472.4f, 46, -20.2f) }) { var k = K(x, z); k.Tube(oak, P(x, y, z), P(x, y + 3, z), 0.07f, 5); for (int i = 0; i < 26; i++) { float a = (float)d0.NextDouble() * 6.28f, h = (float)d0.NextDouble(); k.Dome(bush[i % 3], P(x + Mathf.Cos(a) * (0.2f + h * 0.5f), y + 1.6f + h * 3, z + Mathf.Sin(a) * (0.2f + h * 0.5f)), 0.24f + (float)d0.NextDouble() * 0.16f, 0.4f, 6, 3); } }
            foreach (var (x, z, yaw) in new[] { (434f, 142f, 90f), (480, 146, 200), (530, 150, 300), (560, 144, 90), (446, 86, 270), (540, 88, 90), (590, 84, 180), (470, 32, 90), (556, 30, 270), (404, 100, 0), (620, 60, 180), (404, 20, 180) }) Someone(x, Height(x, z) + 0.02f, z, yaw); foreach (float z in new[] { 144f, 87, 31 }) { Stroll(428, z, 505, z); Stroll(596, z + 1.5f, 520, z + 1.5f); } Stroll(404, 150, 404, 6); Stroll(620, 6, 620, 130); Stroll(420, 188, 600, 188); yield return null;
        }

        // ---------- The cathedral and the castle ----------

        public static Rooftops.Deck CastleTop;
        /// Santa Maria of the Snows, on an island where it last snowed when somebody's grandmother was a girl. Whitewash inside, a fortress outside.
        IEnumerator Santa()
        {
            K(512, -60).Ground(slabG, L.R(478, -118, 548, -4), TownHigh + 0.016f, 0.4f); var s = new Site(L, P(512, TownHigh, -52), 180); const float W = 11, D = 48, H = 17; Church(s, W, D, H, fort, mont, cal, 7.4f, true, 900); var k = K(512, -50); Opening(k, s, 0, 7.4f, 2.4f, 5.4f, true, mont, glass, 0.4f); s.Box(k, fortDark, -W - 0.3f, W + 0.3f, H, H + 0.6f, -0.3f, 1); On(s, 0, 6.6f, -0.1f, "SANTA MARIA DE LES NEUS", "#6E5636", 6, 0.6f);
            // The belfry: square to the roof, then eight sides, then a cap like a bishop's.
            { const float X = 527, Z = -62; var kt = K(X, Z); float y = TownHigh; B(kt, fort, X - 4, X + 4, y, y + 22, Z - 4, Z + 4); Solid(X - 4, Z - 4, X + 4, Z + 4); foreach (float h in new[] { 8f, 15, 21.5f }) B(kt, mont, X - 4.25f, X + 4.25f, y + h, y + h + 0.5f, Z - 4.25f, Z + 4.25f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) B(kt, mont, X + a * 4 - 0.5f, X + a * 4 + 0.5f, y, y + 22, Z + b * 4 - 0.5f, Z + b * 4 + 0.5f); for (int f = 0; f < 4; f++) { var q = new Site(L, P(X, y, Z), f * 90).In(0, 0, -4); foreach (float h in new[] { 3f, 10 }) Opening(kt, q, 0, h, 1.2f, 3, true, mont, dark, 0.3f); } Clock(kt, new Site(L, P(X, 0, Z + 4), 180), y + 18, 1.5f, white); kt.Cyl(fort, P(X, y + 22, Z), 3.5f, 10, 8, false); kt.Cyl(mont, P(X, y + 32, Z), 3.9f, 0.6f, 8); for (int i = 0; i < 8; i++) { float a = (i * 45 + 22.5f); var q = new Site(L, P(X, y + 22, Z), a).In(0, 0, -3.24f); Opening(kt, q, 0, 2, 1.3f, 5.6f, true, mont, dark, 0.26f); if (i % 2 == 0) { kt.Cyl(M("#8E6E3A", 0.8f), q.W(0, 3.2f, -0.1f), 0.42f, 0.8f, 10, true, 0.5f, 0.24f); } Spire(kt, mont, P(X + Mathf.Cos(i * Mathf.PI / 4) * 3.6f, y + 32.6f, Z + Mathf.Sin(i * Mathf.PI / 4) * 3.6f), 0.4f, 0.8f, 2.4f, false); } kt.Cyl(mont, P(X, y + 32.6f, Z), 3.1f, 7, 8, false, 0.5f, 0.3f); kt.Tube(iron, P(X, y + 39.4f, Z), P(X, y + 42.4f, Z), 0.08f, 5); kt.Tube(iron, P(X - 0.8f, y + 41.2f, Z), P(X + 0.8f, y + 41.2f, Z), 0.07f, 5); }
            var deck = High(501, -100, 523, -52, TownHigh + H, 1); Ladder(500.98f, -80.6f, -90, H, deck, 2.6f, TownHigh); yield return null;
            // The viewpoint square: two cannons, a rail, all of the harbor.
            Lamps(484, -40, 484, -8, 3); Lamps(540, -40, 540, -8, 3); foreach (var (x, z) in new[] { (488f, -30f), (536, -30), (488, -14), (536, -14) }) Trees(Town.EuroPlant.Umbrella, 8, x, z); foreach (var (x, yaw) in new[] { (496f, 180f), (528, 180) }) Town.EuroBenchAt(L, P(x, TownHigh + 0.02f, -10), yaw, false); foreach (var (x, z, y) in new[] { (505f, -20f, 0f), (518, -34, 200), (524, -8, 0), (484, -60, 90) }) Someone(x, TownHigh + 0.02f, z, y); Stroll(490, -40, 534, -40); Stroll(534, -20, 490, -20); yield return null;
        }

        /// The castle on the last corner of the hill, half barracks, half ruin, wholly in love with the view.
        IEnumerator Castle()
        {
            float y = TownHigh; var k = K(585, -70); K(585, -70).Ground(cobble, L.R(556, -116, 612, -28), y + 0.016f, 0.5f);
            { float x0 = 566, x1 = 606, z0 = -112, z1 = -84, H = y + 13; B(k, fort, x0, x1, y - 0.5f, H, z0, z1); Solid(x0, z0, x1, z1); foreach (var (x, z, yaw, len) in new[] { (x0, z0, 0f, x1 - x0), (x1, z1, 180f, x1 - x0), (x0, z1, 90f, z1 - z0), (x1, z0, -90f, z1 - z0) }) { var s = new Site(L, P(x, y, z), yaw); int n = Mathf.RoundToInt(len / 4.6f); for (int i = 0; i < n; i++) { float u = (i + 0.5f) * len / n; bool door = yaw == 180 && i == n / 2; Opening(k, s, u, door ? 0.05f : 2, door ? 2.4f : 1.2f, door ? 3.8f : 2, door, mont, door ? oak : dark, 0.3f); Opening(k, s, u, 7.4f, 1.3f, 2.4f, false, mont, i % 3 == 0 ? shade : dark, 0.24f); } s.Box(k, mont, 0, len, 5.6f, 6, -0.2f, 0); Merlons(k, fort, s.W(0, 13, 0.4f), s.W(len, 13, 0.4f), false); } CastleTop = High(x0, z0, x1, z1, H, 1); Ladder(565.98f, -98, -90, 13, CastleTop, 2.6f, y); var ks = K(586, -98); foreach (var (x, z) in new[] { (575f, -98f), (597, -98) }) { B(ks, fort, x - 2, x + 2, H, H + 2.8f, z - 2, z + 2); ks.Hip(tileR, P(x, H + 2.8f, z), 4.6f, 4.6f, 1.4f, 0, 0.3f); Rooftops.Block(CastleTop, OX + x, OZ + z, 4.2f, 4.2f); } }
            foreach (var (x, z, r, h) in new[] { (564f, -80f, 4.4f, 19f), (608, -80, 4.4f, 15) }) { var kt = K(x, z); kt.Cyl(fort, P(x, y - 0.5f, z), r, h + 0.5f, 14, false); kt.Cyl(mont, P(x, y + h, z), r + 0.5f, 0.6f, 14); Eave(kt, mont, P(x, y + h, z), r, r + 0.5f, 14); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI * 2 / 9; kt.Box(fort, P(x + Mathf.Cos(a) * (r + 0.1f), y + h + 1.2f, z + Mathf.Sin(a) * (r + 0.1f)), new Vector3(0.6f, 1.3f, 1.5f), -a * Mathf.Rad2Deg); } for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.6f; kt.Box(dark, P(x + Mathf.Cos(a) * (r - 0.1f), y + 4 + i * 2.6f, z + Mathf.Sin(a) * (r - 0.1f)), new Vector3(0.3f, 1.4f, 0.4f), -a * Mathf.Rad2Deg, 1, true, true); } SolidPoly(x, z, r, 12, 0); } { var kf = K(564, -80); kf.Tube(white, P(564, y + 19.6f, -80), P(564, y + 28, -80), 0.09f, 6); for (int i = 0; i < 4; i++) B(kf, M(i % 2 == 0 ? "#F2C230" : "#C8322E", 0.1f), 564.1f, 568.4f, y + 25.6f + i * 0.5f, y + 26.1f + i * 0.5f, -80.03f, -79.97f, true); } yield return null;
            // The part the pirates did get: broken walls with capers growing out, and an open-air stage among them.
            foreach (var (a, b, c, d, h) in new[] { (562f, -62f, 578f, -61f, 5.4f), (562, -61, 563, -48, 3.2f), (594, -62, 608, -61, 4.2f), (607, -61, 608, -44, 6), (562, -36, 563, -30, 1.4f), (600, -31, 608, -30, 2.2f) }) { var kw = K((a + c) / 2, (b + d) / 2); bool ax = c - a > d - b; int n = Mathf.CeilToInt((ax ? c - a : d - b) / 2); for (int i = 0; i < n; i++) { float t0 = i / (float)n, t1 = (i + 1f) / n, hh = h * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(i * 1.9f + a))); B(kw, i % 3 == 0 ? fortDark : fort, ax ? Mathf.Lerp(a, c, t0) : a, ax ? Mathf.Lerp(a, c, t1) : c, y, y + hh, ax ? b : Mathf.Lerp(b, d, t0), ax ? d : Mathf.Lerp(b, d, t1)); if (i % 3 == 1) kw.Dome(green, P(ax ? Mathf.Lerp(a, c, t0) : a + 0.5f, y + hh - 0.1f, ax ? b + 0.5f : Mathf.Lerp(b, d, t0)), 0.5f, 0.5f, 7, 3); } Solid(a, b, c, d); }
            Trees(Town.EuroPlant.Cypress, 11, 556, -56, 556, -44, 556, -32); Benches(574, -52, 596, -52, 4, 180); foreach (var (x, z, yy) in new[] { (580f, -46f, 20f), (592, -40, 200), (570, -70, 90) }) Someone(x, y + 0.02f, z, yy); Cannon(600, y + 0.02f, -70, 90); yield return null;
        }

        // ---------- Below the walls ----------

        /// The promenade with the general on it: a bronze group on white stone, trees, and a terrace for every tree.
        void VaraDeRey()
        {
            Town.EuroWalk(L, Rect.MinMaxRect(-5, 157, 86, 255), 3, 0, false, 452); K(40, 206).Ground(slabG, L.R(-2, 160, 83, 252), 0.014f, 0.4f); var k = K(40, 206); K(40, 206).Ground(paveD, L.R(28, 194, 52, 218), 0.026f, 0.4f); for (int i = 0; i < 4; i++) B(k, marble, 34 + i, 46 - i, i * 0.4f, (i + 1) * 0.4f, 200 + i, 212 - i); B(k, chalk, 38, 42, 1.6f, 6, 204, 208); B(k, marble, 37.6f, 42.4f, 6, 6.5f, 203.6f, 208.4f); Town.EuroStatue(k, M("#4A5A4E", 0.55f), P(40, 6.5f, 206), 3.4f, 180, 2); foreach (var (x, z, y) in new[] { (36.4f, 206f, 90f), (43.6f, 206, 270), (40, 202.4f, 180), (40, 209.6f, 0) }) Town.EuroStatue(k, M("#4A5A4E", 0.55f), P(x, 1.6f, z), 2.4f, y, (int)(x + z) % 4); k.Tube(M("#4A5A4E", 0.55f), P(40.6f, 9, 206), P(41.4f, 12, 205.6f), 0.05f, 5); Solid(34, 200, 46, 212); foreach (int f in new[] { 0, 1 }) Letters(P(40, 4, f == 0 ? 203.94f : 208.06f), f == 0 ? 180 : 0, "VARA DE REY", "#8E6E3A", 3, 0.5f);
            for (int i = 0; i < 7; i++) { float z = 166 + i * 13; Trees(Town.EuroPlant.Linden, 9, 6, z, 76, z); if (i != 3) Trees(Town.EuroPlant.Linden, 8, 24, z, 57, z); } Lamps(14, 166, 14, 246, 6); Lamps(68, 166, 68, 246, 6); Cafes(10, 172, 10, 240, 5, "#F4EFE2"); Cafes(72, 172, 72, 240, 5, "#E0508A"); Benches(30, 184, 50, 184, 3, 180); Benches(30, 230, 50, 230, 3, 0); FlowerKiosk(40, 172, 4); FlowerKiosk(40, 243, 7); foreach (var (x, z, y) in new[] { (32f, 190f, 40f), (50, 222, 200), (20, 206, 90), (60, 200, 300) }) Someone(x, 0.03f, z, y); Stroll(18, 164, 18, 250); Stroll(63, 250, 63, 164);
        }

        /// The old market: a white temple with no walls, where the gods are tomatoes.
        void Mercat()
        {
            Town.EuroWalk(L, Rect.MinMaxRect(100, 157, 195, 255), 3, 0, false, 453); K(147, 206).Ground(slabG, L.R(103, 160, 192, 252), 0.014f, 0.4f); const float X0 = 128, X1 = 166, Z0 = 184, Z1 = 226, H = 6.6f; var k = K(147, 205); B(k, stone, X0 - 1, X1 + 1, 0, 0.05f, Z0 - 1, Z1 + 1); for (int i = 0; i <= 7; i++) foreach (float x in new[] { X0 + 0.6f, X1 - 0.6f }) { float z = Mathf.Lerp(Z0 + 0.6f, Z1 - 0.6f, i / 7f); Town.EuroColumn(k, cal, P(x, 0.05f, z), 0.42f, H - 0.8f, false, 12); SolidPoly(x, z, 0.5f, 8, 0); } for (int i = 1; i < 6; i++) foreach (float z in new[] { Z0 + 0.6f, Z1 - 0.6f }) { float x = Mathf.Lerp(X0 + 0.6f, X1 - 0.6f, i / 6f); Town.EuroColumn(k, cal, P(x, 0.05f, z), 0.42f, H - 0.8f, false, 12); SolidPoly(x, z, 0.5f, 8, 0); } B(k, cal, X0 - 0.4f, X1 + 0.4f, H - 0.75f, H + 0.3f, Z0 - 0.4f, Z1 + 0.4f, true); k.Gable(tileR, cal, P(147, H + 0.3f, 205), Z1 - Z0 + 1, X1 - X0 + 1, 4, 0, 0.5f); foreach (int e in new[] { 0, 1 }) Letters(P(147, H - 0.2f, e == 0 ? Z0 - 0.46f : Z1 + 0.46f), e == 0 ? 180 : 0, "MERCAT VELL", "#2E6E7A", 9, 0.8f); for (int i = 0; i < 6; i++) k.Tube(iron, P(147, H - 0.75f, 188 + i * 7), P(147, H - 2, 188 + i * 7), 0.02f, 4); for (int i = 0; i < 6; i++) k.Dome(glow, P(147, H - 2.2f, 188 + i * 7), 0.16f, 0.24f, 7, 3);
            for (int i = 0; i < 6; i++) Stall(At(i % 2 == 0 ? 138 : 156, 191 + i / 2 * 14, 0), i * 3 + 1); foreach (var (x, z, y) in new[] { (110f, 176f, 90f), (110, 196, 90), (110, 216, 90), (184, 176, 270), (184, 196, 270), (184, 216, 270) }) Stand(x, z, y, (int)z % 40 == 16 ? "#E0508A" : "#F4EFE2", (int)(x + z)); Trees(Town.EuroPlant.Umbrella, 9, 112, 238, 182, 238, 112, 166, 182, 166); Benches(130, 238, 164, 238, 4, 0); Cafes(124, 172, 170, 172, 4, "#2E9AA0"); foreach (var (x, z, y) in new[] { (147f, 198f, 0f), (147, 212, 180), (122, 200, 90), (172, 208, 270) }) Someone(x, 0.06f, z, y); Stroll(120, 164, 120, 246); Stroll(174, 246, 174, 164);
        }

        /// The island's own kind of church: white, blind, thick as a fort, three arches for shade and one bell.
        void WhiteChurch(Site s, float W, float D, string name, int seed)
        {
            var c = s.W(0, 0, 2) - P(0, 0, 0); var k = K(c.x, c.z); var m = s.W(0, 0, D * 0.6f) - P(0, 0, 0); var ki = K(m.x, m.z); const float H = 10; Shell(k, ki, s, W, D, H, 1.5f, 3.6f, cal, cal, terra, false, juniper); foreach (var (h, w) in new[] { (H, W), (H + 1.4f, W * 0.62f), (H + 2.6f, W * 0.34f) }) s.Box(k, cal, -w, w, h, h + 1.42f, 0, 0.9f); s.Box(k, cal, -2.4f, -0.9f, H + 4, H + 7, 0, 0.9f); s.Box(k, cal, 0.9f, 2.4f, H + 4, H + 7, 0, 0.9f); ArchCut(k, s, 0, H + 5.6f, 0.9f, H + 7.02f, 0, 0.9f, cal, 1); s.Box(k, cal, -2.6f, 2.6f, H + 7, H + 7.4f, -0.1f, 1); Pyr(k, cal, s.W(0, H + 7.4f, 0.45f), 0.8f, 1, 0.05f, s.Yaw); k.Tube(iron, s.W(0, H + 8.3f, 0.45f), s.W(0, H + 9.8f, 0.45f), 0.05f, 5); k.Tube(iron, s.W(-0.4f, H + 9.3f, 0.45f), s.W(0.4f, H + 9.3f, 0.45f), 0.05f, 5); k.Cyl(M("#8E6E3A", 0.8f), s.W(0, H + 4.7f, 0.45f), 0.55f, 0.9f, 10, true, 0.5f, 0.28f); Opening(k, s, 0, 6.4f, 1.3f, 2.2f, false, stone, glass, 0.3f); On(s, 0, 5.3f, -0.1f, name, "#8E6E3A", 4.4f, 0.6f);
            // The porch.
            s.Box(k, cal, -W, W, 4.4f, 5, -6, 0); s.Box(k, tileR, -W - 0.3f, W + 0.3f, 5, 5.2f, -6.3f, 0); for (int i = 0; i < 4; i++) { float u = -W + 0.6f + i * (W * 2 - 1.2f) / 3; s.Box(k, cal, u - 0.6f, u + 0.6f, 0, 4.4f, -6, -4.9f); s.Solid(u - 0.6f, u + 0.6f, -6, -4.9f); if (i < 3) { float b = (W * 2 - 1.2f) / 3; ArchCut(k, s, u + b / 2, 2.2f, b / 2 - 0.6f, 4.42f, -6, -4.9f, cal, 0.8f); } } foreach (int e in new[] { -1, 1 }) { s.Box(k, cal, e < 0 ? -W : W - 0.5f, e < 0 ? -W + 0.5f : W, 0, 4.4f, -4.9f, 0); s.Solid(e < 0 ? -W : W - 0.5f, e < 0 ? -W + 0.5f : W, -4.9f, 0); s.Box(k, oak, e * (W * 0.55f) - 1.6f, e * (W * 0.55f) + 1.6f, 0.4f, 0.5f, -0.7f, -0.1f); s.Box(k, oak, e * (W * 0.55f) - 1.5f, e * (W * 0.55f) + 1.5f, 0, 0.4f, -0.5f, -0.2f); }
            foreach (int e in new[] { -1, 1 }) { var q = s.In(e * W, 0, e < 0 ? D : 0, e < 0 ? 90 : -90); for (int i = 0; i < 4; i++) { float u = 4 + i * (D - 8) / 3; Opening(k, q, u, 5.4f, 0.9f, 1.8f, false, stone, glass, 0.3f); q.Box(k, cal, u + 2, u + 3.2f, 0, H - 2, -1.4f, 0); q.Solid(u + 2, u + 3.2f, -1.4f, 0); Stained(ki, s.In(e * (W - 0.74f), 0, 4 + i * (D - 8) / 3, e < 0 ? -90 : 90), 0, 5.4f, 0.9f, 1.7f, seed + i); } }
            // Inside: beams of juniper, a gold altarpiece that cost more than the village.
            var o = s.W(0, 0, 0); s.Box(ki, marble, -2, 2, 0.05f, 1.05f, D - 5, D - 4); s.Solid(-2, 2, D - 5, D - 4); for (int i = 0; i < 5; i++) { float u = -4 + i * 2, h = 5.4f + (2 - Mathf.Abs(i - 2)) * 1.1f; s.Box(ki, gilt, u - 0.8f, u + 0.8f, 0.05f, h, D - 1.3f, D - 0.8f); s.Box(ki, i % 2 == 0 ? mosB : mosR, u - 0.55f, u + 0.55f, 1.4f, h - 0.9f, D - 1.36f, D - 1.3f); } s.Solid(-5, 5, D - 1.4f, D - 0.7f); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) { float v = 6 + i * 3.4f; s.Box(ki, oak, e * W * 0.48f - W * 0.3f, e * W * 0.48f + W * 0.3f, 0.42f, 0.5f, v, v + 0.45f); s.Box(ki, oak, e * W * 0.48f - W * 0.3f, e * W * 0.48f + W * 0.3f, 0.05f, 1, v + 0.45f, v + 0.54f); s.Solid(e * W * 0.48f - W * 0.3f, e * W * 0.48f + W * 0.3f, v, v + 0.54f); } for (int i = 0; i < 12; i++) { ki.Cyl(white, s.W(-1.6f + i * 0.29f, 1.05f, D - 4.4f), 0.03f, 0.24f, 5); ki.Dome(warm, s.W(-1.6f + i * 0.29f, 1.3f, D - 4.4f), 0.03f, 0.08f, 5, 3); } var g = s.W(0, 0, D * 0.4f) - P(0, 0, 0); Someone(g.x, o.y + 0.06f, g.z, s.Yaw);
            var r0 = s.W(-W, 0, 0) - P(0, 0, 0); var r1 = s.W(W, 0, D) - P(0, 0, 0); float x0 = Mathf.Min(r0.x, r1.x), x1 = Mathf.Max(r0.x, r1.x), z0 = Mathf.Min(r0.z, r1.z), z1 = Mathf.Max(r0.z, r1.z); var deck = High(x0, z0, x1, z1, o.y + H, 0.6f); foreach (var (a, b, d, f) in new[] { (x0, z0, x1, z0 + 0.4f), (x0, z1 - 0.4f, x1, z1), (x0, z0, x0 + 0.4f, z1), (x1 - 0.4f, z0, x1, z1) }) B(K((a + d) / 2, (b + f) / 2), cal, a, d, o.y + H, o.y + H + 0.7f, b, f); var lad = s.W(W + 0.02f, 0, 10.6f) - P(0, 0, 0); Ladder(lad.x, lad.z, s.Yaw + 90, H, deck, 2.4f, o.y);
        }
    }
}
