using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Zermatt in winter: a village with no cars, only little electric boxes and horses; barns on stone mushrooms, the climbers'
    /// churchyard, the bridge everybody takes the picture from, the Matterhorn at the end of the valley, a rack railway you
    /// ride up to an observatory hotel at the edge of the glacier, and two ski runs down. The railway and the skiing are in
    /// LifeZermatt.cs.
    public class Zermatt : HillCity
    {
        public override string Id => "zermatt"; public override string Name => "Zermatt";
        public override string Language => "German"; public override string Hello => "Grüezi mitenand!"; public override string Thanks => "Merci vilmal!";
        public const float OX = -10400, OZ = -21000; public override Vector2 Origin => new Vector2(OX, OZ);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1200, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-304, -240, 280, 448);
        protected override float SX => 200; protected override float SZ => 272; protected override float HillReach => 140;
        protected override string Look => "walliser chalet"; protected override string Grand => "zermatt hotel";
        protected override string LookAt(float x, float z) => x > -97 && x < 0 || z > 151 && x < 0 ? "zermatt hotel" : Look;
        protected override (int, int) Floors(float x, float z) => LookAt(x, z) == Look ? (3, 4) : (4, 5);
        protected override string Paving => "#85868A"; protected override string Awning => "#8E2F2A";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.SnowSpruce; protected override Town.EuroPlant YardTree => Town.EuroPlant.SnowSpruce;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.SnowSpruce, Town.EuroPlant.SnowSpruce, Town.EuroPlant.BareBirch);
        protected override string TicketSign => "BILLETTE"; protected override string CafeSign => "HEISSI SCHOGGI"; protected override string RentSign => "E-MOBILE";
        protected override string[] Posters => new[] { "ZÜRICH", "ST. MORITZ", "GORNERGRAT", "MAILAND", "CHAMONIX", "GENÈVE", "ANDERMATT", "CHUR" };
        protected override string[] UpNames => new[] { "Schluhmattstrasse", "Oberdorfstrasse", "Bahnhofstrasse", "Matterstrasse", "Vispastrasse", "Hinterdorfstrasse", "Spissstrasse" };
        protected override string[] AcrossNames => new[] { "Steinmattstrasse", "Kirchstrasse", "Kirchbrücke", "Hofmattstrasse", "Getwingstrasse", "Bahnhofplatz", "Brantschenhaus", "Wiestistrasse", "Untere Wiesti" };
        public override bool CarFree => true;

        const float Low = -2.4f, RivW = 8, RivE = 32; protected override float WaterY(float x, float z) => Low;
        /// The top station's ground; the little lake halfway; the igloos; the hamlet up the valley; the chalet over the village.
        public const float Top = 240; const float Lake = 214, Ice = 126, Zmutt = 58, Perch = 40;
        Material snow, packed, ice, larch, sunburnt, plaster, slate, red, ironed, crust, deep, tent;

        // ---------- The rack railway's line ----------

        static readonly List<Vector2> track = new List<Vector2>(); static readonly List<float> along = new List<float>();
        public static float RackLen => along.Count == 0 ? 1 : along[along.Count - 1];
        static float Rise(float s) { float t = Mathf.InverseLerp(140, RackLen - 56, s); return Top * Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), 0.6f); }
        static Vector2 Rack(float s, out Vector2 d)
        {
            int a = 0, b = along.Count - 1; while (b - a > 1) { int m = (a + b) / 2; if (along[m] <= s) a = m; else b = m; } var p = track[a]; var q = track[b]; d = (q - p).normalized; return Vector2.LerpUnclamped(p, q, (s - along[a]) / Mathf.Max(0.01f, along[b] - along[a]));
        }
        /// Where the car's middle is so many meters up the line, and which way it looks.
        public static Vector3 CarAt(float s) { var p = Rack(s, out _); return new Vector3(OX + p.x, Rise(s) + 0.3f, OZ + p.y); }
        public static Quaternion CarTurn(float s) { var a = CarAt(Mathf.Max(0, s - 4)); var b = CarAt(Mathf.Min(RackLen, s + 4)); return Quaternion.LookRotation(b - a); }
        public static float CarLow => 8; public static float CarHigh => RackLen - 12;
        /// The door you use: on the platform's side, at the bottom and at the top.
        public static Vector3 CarGate(bool up) { float s = up ? CarHigh : CarLow; var p = CarAt(s); var o = CarTurn(s) * Vector3.left * 3.2f; return new Vector3(p.x + o.x, up ? Top : 0, p.z + o.z); }
        public static Mtn.Run[] Runs; public static Vector3[] Gates;

        // ---------- The mountains ----------

        const float MX = -700, MZ = -1880;
        static readonly Rect Village = Rect.MinMaxRect(-304, -240, 280, 1000), Stream = Rect.MinMaxRect(RivW, -320, RivE, 872);
        static bool Gorner(float x, float z) => z < -1010 - 26 * Mathf.Sin(x * 0.011f) && x > -240;
        protected override float Hills(float x, float z)
        {
            float n = Mathf.Sin(x * 0.013f + z * 0.006f) * 0.5f + Mathf.Sin(x * 0.027f - z * 0.019f + 1) * 0.3f + Mathf.Sin(z * 0.041f + x * 0.007f) * 0.2f, off = Off(Village, x, z), h;
            float t = Mathf.InverseLerp(0, 1410, -240 - z), mid = Mathf.Lerp(0, MX, t), open = Soft(330, 90, Mathf.Abs(x - mid));      // the view up the valley stays open
            if (x > mid) h = 240 * Soft(50, Mathf.Lerp(640, 480, Soft(230, 420, x)), off); else h = 190 * Soft(50, 640, off); h *= 1 - 0.68f * open; h += n * 11 * Mathf.Min(1, h / 60) * Soft(236, 170, h);
            h -= 40 * Soft(300, 420, x) * Soft(620, 500, x) * Soft(34, 6, Mathf.Abs(z + 214 + 10 * Mathf.Sin(x * 0.03f)));      // the Findelbach's ravine
            if (x > -260) h = Mathf.Lerp(h, 120 + 8 * n, Soft(-965, -1060, z) * Soft(-260, -120, x)); return Mathf.Max(0, h) * Soft(6, 50, Off(Stream, x, z));
        }
        protected override Material Cover(float x, float z, float slope) => Gorner(x, z) ? ice : slope > 1.02f ? rock : snow;
        protected override Material FarGround(float x, float z) => Gorner(x, z) ? ice : snow;

        protected override void Plan()
        {
            HillsBegin(); snow = Surf.Get("snow", "#EEF2F7", 1, true); packed = Surf.Get("snow", "#B4BCC6", 0.6f, true); crust = Surf.Get("snow", "#C6CDD6", 0.6f, true); rock = Surf.Get("rock", "#6E6B66") ?? EuroTex.Stone("#6B6862", 2); ice = Shapes.Mat(Shapes.Hex("#A9D3E4"), 0.8f); deep = M("#6FB2D2", 0.85f); larch = PocketPet.Look.Wood("#6E4527"); sunburnt = PocketPet.Look.Wood("#3A2417"); plaster = EuroTex.Stucco("#EFE9DC"); slate = Surf.Get("shingle", "#6A6C6E", 1) ?? M("#6A6C6E", 0.2f); red = M("#B5242B", 0.5f); ironed = Surf.Get("snow", "#DCE6F2", 0.5f, true); tent = M("#B5242B", 0.2f);
            grass = snow; lawn = snow; asphalt = packed; water = EuroTex.Water("#7DB6AE");
            Up(-297, 14, -190, 9, -90, 14, 1, 14, 39, 14, 132, 14, 273, 14); Across(441, 14, 344, 9, 248, 9, 151, 14, 72, 9, -10, 14, -90, 9, -170, 9, -233, 14);
            Canal(RivW, -320, RivE, 872); Take(-83, -165.5f, -6, -94.5f); Take(46, -85.5f, 125, -17); Take(139, -3, 266, 144); Take(-185.5f, -165.5f, -97, -94.5f);
            // The line up the mountain: level at both stations, steepest in the middle, over the ravine on a bridge.
            track.Clear(); along.Clear(); var way = Smooth(3, 160, 60, 300, 60, 380, 44, 424, -40, 432, -150, 470, -280, 462, -400, 484, -520, 560, -620, 632, -700, 640, -800, 634, -850, 634, -912); for (int i = 0; i < way.Length; i += 2) { var p = new Vector2(way[i], way[i + 1]); along.Add(track.Count == 0 ? 0 : along[along.Count - 1] + (p - track[track.Count - 1]).magnitude); track.Add(p); }
            Cut(track, along, 5, Rise, s => { var p = Rack(s, out _); return p.y < -168 && p.y > -258 && s < RackLen * 0.6f; });
            Level(520, -964, 684, -836, Top); Level(330, -704, 412, -628, Lake); Level(262, -604, 334, -536, Ice); Level(-330, -712, -226, -624, Zmutt); Level(-520, -264, -424, -186, Perch); Level(-60, -320, 200, -240, 0); Level(-250, 470, -110, 700, 0);
            Graded(Road("Täschstrasse", Town.WayCountry, 9, true, -90, 444, -90, 560, -76, 700, -64, 800, -60, 866), 0, 0); Graded(Road("Matterhorn Terminal", Town.WayCountry, 8, false, -90, 540, -150, 540), 0, 0); Graded(Road("Pistenweg", Town.WaySnow, 7, false, 39, -236, 40, -262, 100, -268), 0, 0);
            Graded(Road("Chalet-Weg", Town.WaySnow, 6, true, Smooth(2, -300, -10, -350, -12, -400, -50, -470, -110, -540, -170, -566, -226, -514, -226)), 0, Perch); Graded(Road("Zmuttweg", Town.WaySnow, 5, true, Smooth(2, -90, -236, -96, -290, -150, -380, -220, -450, -200, -540, -250, -632)), 0, Zmutt);
            (float x, float z)[] W(params float[] xz) { var p = new (float, float)[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = (OX + xz[i * 2], OZ + xz[i * 2 + 1]); return p; } float Ground2(float x, float z) => Height(x - OX, z - OZ);
            Runs = new[] { Mtn.RunOver(Ground2, "Riffelberg", "Blue", "#2D6CDF", 11, 24, 14, W(516, -862, 450, -836, 384, -790, 300, -756, 214, -700, 176, -620, 214, -540, 226, -460, 176, -392, 136, -332, 134, -288)), Mtn.RunOver(Ground2, "Gornerwand", "Black", "#1C1D22", 9, 28, 12, W(516, -884, 430, -900, 330, -890, 230, -858, 130, -800, 74, -720, 92, -630, 52, -540, 78, -452, 78, -372, 82, -296)) };
            Gates = new[] { P(528, Top, -862), P(528, Top, -884) };
            District("Hinterdorf", 46, -165, 125, -10); District("Bahnhofstrasse", -97, -90, 0, 448); District("Oberdorf", -304, -240, -97, 151); District("Winkelmatten", 0, -330, 280, -165); District("Gornergrat", 480, -980, 700, -760); District("Riffelberg", 120, -760, 480, -480); District("Zmutt", -400, -760, -140, -420); District("Gornergletscher", -200, -1200, 1000, -980); District("Findeln", 330, -420, 1000, 60); District("Täsch", -400, 460, 0, 872);
            Sight("Kirchbrücke", 20, -88, 200); Sight("St. Mauritius", -8, -108, -90); Sight("Hinterdorf", 86, -14, 180); Sight("Gornergratbahn", 200, 66, 180); Sight("Grand Hotel", -100, -130, -90); Sight("Findelbach bridge", 402, -170, 60); Sight("Riffelsee", 352, -640, 160); Sight("Igloo village", 298, -548, 180); Sight("Gornergrat", 566, -900, 200); Sight("Zmutt", -262, -638, 200); Sight("Matterhorn Terminal", -112, 520, -90);
            Paint("#F4F7FA", -1000, -1200, 1000, -240, 0); Paint("#F4F7FA", -1000, 448, 1000, 872, 0); Paint("#CFE6F0", -240, -1200, 1000, -1020, 1); L.Map.Add((L.R(330, -704, 412, -628), Shapes.Hex("#7DB6D4"), 3)); for (int i = 0; i + 8 < track.Count; i += 8) { var a = track[i]; var b = track[i + 8]; L.Map.Add((L.R(Mathf.Min(a.x, b.x) - 3, Mathf.Min(a.y, b.y) - 3, Mathf.Max(a.x, b.x) + 3, Mathf.Max(a.y, b.y) + 3), Shapes.Hex("#B5242B"), 4)); }
        }

        protected override IEnumerator Sights()
        {
            foreach (var (z, name) in new[] { (-233f, "Winkelmattenbrücke"), (-170, null), (-90, "Kirchbrücke"), (-10, null), (72, "Getwingbrücke"), (151, "Bahnhofbrücke"), (248, null), (344, null), (441, null) }) { float half = z == -233 || z == -10 || z == 151 || z == 441 ? 6.5f : 4.2f; Span(name, RivW, z - half, RivE, z + half, true, Low, 0, rock); }
            CanalWalls(Low, rock, rock); { var r = new System.Random(4); for (int i = 0; i < 190; i++) { float x = RivW + 1.5f + (float)r.NextDouble() * (RivE - RivW - 3), z = -312 + (float)r.NextDouble() * 1170, s = 0.5f + (float)r.NextDouble() * 1.4f; var k = K(x, z); k.Box(rock, P(x, Low, z), new Vector3(s * 1.4f, s, s), Quaternion.Euler(r.Next(30), r.Next(360), r.Next(30)), Vector2.one, true, true); if (i % 3 > 0) k.Dome(snow, P(x, Low + s * 0.4f, z), s * 0.6f, s * 0.3f, 8, 2); } } yield return null;
            Horn(); yield return null; yield return Peaks(); Gorge(); yield return null; Church(); yield return null; Barns(); yield return null; Hotel(); yield return null; Bottom(); yield return null; yield return Line(); Kulm(); yield return null; yield return Pistes(); Igloos(); yield return null; Riffel(); yield return null; Hamlet(); yield return null; Terminal(); yield return null; Finish(); yield return null; Perches(); yield return null; yield return Woods();
            foreach (var w in L.Ways) if (w.Name == "Chalet-Weg" || w.Name == "Zmuttweg") yield return GuardRails(w, 0.8f, larch, 9, false);
        }

        /// The Matterhorn: four sharp ridges, one of them pointing down the valley at you, so one face is in the light and the next
        /// in the shade; ledges of snow across the rock, a shoulder near the top, and a head that hooks over to the north.
        void Horn()
        {
            var k = new Kit { Chart = true }; const int N = 120, M2 = 64; const float R = 690, H = 830, Foot = 30; float turn = Mathf.Atan2(-MZ, -MX);
            float Bump(float a, float b) => Mathf.Sin(a * 9 + b * 5) * 0.5f + Mathf.Sin(a * 23 - b * 13 + 1) * 0.3f + Mathf.Sin(a * 41 + b * 29) * 0.2f;
            Vector3 At(int i, int j)
            {
                float a = i % N * Mathf.PI * 2 / N, t = j / (float)M2, f = a - turn, c = Mathf.Abs(Mathf.Cos(f)), d = Mathf.Abs(Mathf.Sin(f)), side = 1 / (c + d) * (1 - 0.1f * Mathf.Min(1, 4 * c * d) * (1 - t)), r = R * (0.56f * (1 - t) + 0.44f * Mathf.Pow(1 - t, 3.2f));
                r *= 1 + 0.2f * Mathf.Exp(-(t - 0.86f) * (t - 0.86f) / 0.0032f) - 0.12f * Mathf.Exp(-(t - 0.72f) * (t - 0.72f) / 0.005f); r *= side * (1 + 0.05f * Bump(a, t * 4)); float lean = 78 * t * t * t * t;
                return P(MX - lean * 0.94f + Mathf.Cos(a) * r, Foot + H * t + 7 * Bump(a * 2, t * 9) * (1 - t), MZ + lean * 0.35f + Mathf.Sin(a) * r);
            }
            var dark2 = M("#3E3C3A", 0.05f); var mid2 = M("#55514C", 0.05f); var pale2 = M("#6A655E", 0.05f);
            for (int j = 0; j < M2; j++) for (int i = 0; i < N; i++)
            {
                Vector3 a = At(i, j), b = At(i, j + 1), c = At(i + 1, j + 1), e = At(i + 1, j); float t = (j + 0.5f) / M2, g = (i + 0.5f) * Mathf.PI * 2 / N, f = Mathf.Repeat(g - turn, Mathf.PI / 2) / (Mathf.PI / 2);
                // Snow lies on the ledges, which run across and dip a little, in the gullies, and thick at the foot; the north side holds more.
                bool north = Mathf.Repeat(g - turn, Mathf.PI * 2) < Mathf.PI; float ledge = Mathf.Sin(t * 74 + f * 5 + Mathf.Sin(g * 7) * 1.4f), patch = Mathf.Sin(g * 5 + t * 6) * 0.5f + Mathf.Sin(g * 13 - t * 17 + 2) * 0.35f + Mathf.Sin(g * 29 + t * 11) * 0.15f, gully = Mathf.Sin(f * 21 + Mathf.Sin(t * 9) * 0.8f);
                bool white2 = t < 0.2f + 0.07f * patch || ledge > 0.55f - 0.5f * patch + (t > 0.35f ? 0.18f : -0.25f) - (north ? 0.2f : 0) || gully > 0.86f && patch > -0.2f && t < 0.8f || t > 0.95f && north;
                k.Quad(white2 ? snow : patch < -0.25f ? dark2 : patch < 0.2f ? mid2 : pale2, a, b, c, e, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            k.Build(L.Root, "Matterhorn", false, true);
        }

        /// Four-thousanders all the way round, white to the top; a gap in the north where the railway comes in.
        IEnumerator Peaks()
        {
            float Ridge(float x, float z) { float a = 1 - Mathf.Abs(Mathf.Sin(x * 0.0029f + z * 0.0013f + 0.4f)), b = 1 - Mathf.Abs(Mathf.Sin(x * 0.0077f - z * 0.0041f + 2)), c = Mathf.Sin(x * 0.019f + z * 0.015f); return a * 0.6f + b * 0.32f + c * 0.08f; }
            Beyond("The Pennine Alps", 2500, 56, (x, z) => { float h = 250 + 380 * Ridge(x, z) + 190 * Soft(-1400, -2300, z) * Soft(-300, 500, x); float d = new Vector2(x - MX, z - MZ).magnitude; h = Mathf.Lerp(70 + 30 * Ridge(x * 2, z * 2), h, Soft(560, 1250, d)); return Mathf.Lerp(h, 2, Soft(420, 60, Mathf.Abs(x + 60)) * Soft(700, 900, z)); }, (x, z, y, slope) => slope + 0.3f * Mathf.Sin(x * 0.011f + z * 0.017f) + 0.22f * Mathf.Sin(x * 0.031f - z * 0.023f + 1) > 1.16f ? rock : snow); yield return null;
        }

        /// One crag: rough all round, ledges in it, snow on its head.
        void Crag(Kit k, float x, float z, float rx, float rz, float foot, float top, int seed, bool solid = false)
        {
            const int N = 18; int J = Mathf.Max(4, Mathf.RoundToInt((top - foot) / 2.2f)); var d = new System.Random(seed); var n = new float[N, J + 1]; for (int j = 0; j <= J; j++) for (int i = 0; i < N; i++) n[i, j] = (float)d.NextDouble();
            Vector3 V(int i, int j) { i = (i + N) % N; float a = i * Mathf.PI * 2 / N, t = j / (float)J, r = 1 - 0.26f * t * t - 0.05f * (j % 3) + 0.16f * (n[i, j] - 0.5f) + 0.12f * (n[i, 0] - 0.5f); float sq = 1 / Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 3) + Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 3), 1 / 3f); return P(x + Mathf.Cos(a) * rx * r * sq, Mathf.Lerp(foot, top, t) + (j == J ? (n[i, 1] - 0.5f) * 2.4f : (n[i, j] - 0.5f) * 0.9f), z + Mathf.Sin(a) * rz * r * sq); }
            if (solid) { int at = Mathf.Clamp(Mathf.RoundToInt((0.9f - foot) / (top - foot) * J), 0, J); var o = P(0, 0, 0); var ring = new List<Vector2>(); for (int i = 0; i < N; i++) { var p = V(i, at) - o; ring.Add(new Vector2(p.x, p.z)); } SolidShape(ring, 0.5f); }
            var head = P(x, top + 1.8f, z); for (int j = 0; j < J; j++) for (int i = 0; i < N; i++) { Vector3 a = V(i, j), b = V(i, j + 1), c = V(i + 1, j + 1), e = V(i + 1, j); float u = i * 0.55f, w = j * 0.6f; k.Quad(rock, a, b, c, e, new Vector2(u, w), new Vector2(u, w + 0.6f), new Vector2(u + 0.55f, w + 0.6f), new Vector2(u + 0.55f, w)); }
            for (int i = 0; i < N; i++) k.Tri(snow, V(i, J), head, V(i + 1, J), Vector2.zero, Vector2.up, Vector2.right);
        }

        /// Where the river comes out of the rock: two cliffs hung with ice, and a fall between them.
        void Gorge()
        {
            var k = K(20, -326); foreach (int e in new[] { -1, 1 }) { Crag(k, 20 + e * 14, -336, 8.6f, 14, -3, 16, 5 + e, true); Crag(k, 20 + e * 21.5f, -331, 6, 10, -1, 9.5f, 9 + e, true); Crag(k, 20 + e * 19, -346, 8, 8, -1, 19, 15 + e, true); for (int j = 0; j < 9; j++) { float ix = 20 + e * (9.4f + j * 1.05f), len = 1.6f + j * 7 % 5 * 0.8f, y = 11.6f - j % 4 * 1.7f; k.Cyl(M("#CFE9F2", 0.85f), P(ix, y - len, -323.6f - j % 3 * 0.4f), 0.02f, len, 6, true, 0.5f, 0.24f); } }
            B(k, rock, 10, 30, -3, 13.4f, -350, -330); B(k, water, 13, 27, 13.4f, 13.6f, -350, -329.4f); for (int i = 0; i < 7; i++) B(k, i % 2 == 0 ? M("#E6F3F5", 0.6f) : M("#BFDDE0", 0.7f), 13 + i * 2, 15.2f + i * 2, Low - 0.4f, 13.5f - i % 3 * 0.2f, -329.7f + i % 2 * 0.16f, -329.2f + i % 2 * 0.2f); for (int i = 0; i < 14; i++) k.Dome(M("#EFF7F8", 0.3f), P(12 + i * 1.2f, Low - 0.2f, -327.4f + i % 3 * 1.4f), 1.3f, 0.7f, 8, 3); Solid(10, -350, 30, -329.4f);
        }

        // ---------- The village ----------

        void Drift(float x0, float z0, float x1, float z1, float r = 0.8f) { float len = new Vector2(x1 - x0, z1 - z0).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / (r * 1.3f))); for (int i = 0; i <= n; i++) { float t = i / (float)n, x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t); K(x, z).Dome(snow, G(x, z) + Vector3.down * 0.05f, r * (0.8f + i * 7 % 5 * 0.1f), r * (0.4f + i * 3 % 4 * 0.1f), 9, 3); } }

        /// St. Mauritius: white, a clock, a sharp gray hat; and the churchyard with the ropes and axes of those who didn't come down.
        void Church()
        {
            Piazza(-83, -165.5f, -6, -94.5f, 9, "#8B8D92", "#C9CCD1"); var s = At(-20, -138, -90); var k = K(-24, -138); var kn = K(-44, -138); var trim = EuroTex.Stone("#A8A498", 1.2f);
            { var was = roof; roof = crust; Nave(kn, s, plaster, trim, 9.5f, 9, 9.6f, 11.6f, 8, 46, true, 4); roof = was; } Belfry(k, s.In(0, 0, 4.4f), plaster, trim, 4.4f, 31, 4, true, false); Opening(k, s, 0, 0.1f, 2.6f, 4.8f, true, trim, wood, 0.5f); for (int f = 0; f < 4; f++) { var q = s.In(0, 0, 4.4f, f * 90).In(0, 0, -4.4f); k.Tube(dark, q.W(0, 21, 0), q.W(0, 21, -0.3f), 1.6f, 24); k.Tube(gold, q.W(0, 21, -0.32f), q.W(0, 22.2f, -0.34f), 0.1f, 4); k.Tube(gold, q.W(0, 21, -0.32f), q.W(0.8f, 20.6f, -0.34f), 0.12f, 4); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(gold, q.W(Mathf.Sin(a) * 1.34f, 21 + Mathf.Cos(a) * 1.34f, -0.34f), Vector3.one * 0.17f, q.Yaw, 1, true, true); } }
            { var o = s.W(0, 32.6f, 4.4f); k.Cyl(slate, o, 5.6f, 3, 8, false, 0.5f, 3.4f); k.Cyl(slate, o + Vector3.up * 3, 3.4f, 15, 8, false, 0.5f, 0.06f); k.Cyl(snow, o + Vector3.up * 3.1f, 3.3f, 5, 8, false, 0.5f, 2.2f); k.Tube(gold, o + Vector3.up * 17.6f, o + Vector3.up * 20.4f, 0.07f, 5); k.Box(gold, o + Vector3.up * 19.4f, new Vector3(0.1f, 0.12f, 1), 0, 1, true, true); }
            // The climbers' graves.
            for (int i = 0; i < 24; i++) { float x = -76 + i % 12 * 4.6f, z = i < 12 ? -160.4f : -154.4f; var q = K(x, z); q.Box(rock, P(x, 0.6f, z), new Vector3(0.9f, 1.3f + i % 3 * 0.3f, 0.3f), Quaternion.Euler(0, i * 13 % 12 - 6, i % 5 - 2), Vector2.one, true, true); q.Dome(snow, P(x, 1.2f + i % 3 * 0.15f, z), 0.46f, 0.2f, 8, 2); if (i % 3 == 0) { q.Tube(wood, P(x - 0.1f, 0.5f, z + 0.2f), P(x + 0.24f, 1.4f, z + 0.2f), 0.025f, 5); q.Tube(steel, P(x + 0.02f, 1.42f, z + 0.2f), P(x + 0.46f, 1.32f, z + 0.2f), 0.022f, 5); } else if (i % 3 == 1) q.Ring(M("#C98A2E", 0.2f), P(x, 0.9f, z + 0.18f), 0.2f, 0.08f, 10); Solid(x - 0.5f, z - 0.2f, x + 0.5f, z + 0.3f); }
            Letters(P(-50, 2.4f, -165.2f), 180, "I CHOSE TO CLIMB", "#3A3428", 7, 0.5f); { var q = K(-50, -165); B(q, larch, -54.4f, -45.6f, 2, 2.8f, -165.1f, -164.9f); foreach (float x in new[] { -54.2f, -45.8f }) { B(q, larch, x - 0.12f, x + 0.12f, 0, 2.9f, -165.12f, -164.88f); Solid(x - 0.15f, -165.2f, x + 0.15f, -164.8f); } }
            // Marmots round a trough, and a tree with lights.
            Fountain(-30, -106, 3, 0); { var q = K(-30, -106); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; var at = P(-30 + Mathf.Cos(a) * 2.8f, 0.86f, -106 + Mathf.Sin(a) * 2.8f); var fur = M("#7A5A3A", 0.1f); q.Dome(fur, at, 0.2f, 0.62f, 8, 4); q.Dome(fur, at + Vector3.up * 0.52f, 0.15f, 0.26f, 8, 3); foreach (int e in new[] { -1, 1 }) q.Dome(dark, at + new Vector3(Mathf.Cos(a + e * 0.4f) * 0.14f, 0.64f, Mathf.Sin(a + e * 0.4f) * 0.14f), 0.025f, 0.05f, 5, 2); } }
            { float x = -70, z = -106; Town.EuroTree(L, P(x, z), Town.EuroPlant.SnowSpruce, 15); Solid(x - 1.4f, z - 1.4f, x + 1.4f, z + 1.4f); var q = K(x, z); string[] c = { "#FFD48A", "#FFE9C4", "#FFC86A" }; for (int i = 0; i < 50; i++) { float t = i / 50f, a = i * 0.72f, r = 3.6f * (1 - t); q.Dome(Shapes.Glow(Shapes.Hex(c[i % 3])), P(x + Mathf.Cos(a) * r, 2 + t * 12, z + Mathf.Sin(a) * r), 0.12f, 0.22f, 6, 3); } }
            Lamps(-80, -118, -40, -118, 4); Benches(-60, -112, -44, -112, 2, 180); Stroll(-80, -100, -10, -100); Stroll(-12, -100, -12, -122); foreach (var (x, z, y) in new[] { (-52f, -104f, 200f), (-50, -105.4f, 20), (-36, -152, 200) }) Someone(x, 0.03f, z, y);
        }

        /// A barn three hundred years old: larch burnt black by the sun, on legs with flat stones on top so the mice stay out.
        void Barn(float x, float z, float yaw, float W, float D, float H = 3.4f)
        {
            var s = At(x, z, yaw); var k = K(x, z); const float F = 1.35f; for (int i = 0; i < 2; i++) for (int j = 0; j < 3; j++) { float u = (i * 2 - 1) * (W - 0.7f), v = 0.7f + j * (D - 1.4f) / 2; k.Cyl(rock, s.W(u, -0.3f, v), 0.2f, 1.3f, 8, false, 0.5f, 0.15f); k.Cyl(rock, s.W(u, 0.98f, v), 0.56f, 0.13f, 12); s.Box(k, sunburnt, u - 0.2f, u + 0.2f, 1.1f, F, v - 0.2f, v + 0.2f); }
            s.Box(k, sunburnt, -W, W, F, F + H, 0, D); for (float y = F + 0.12f; y < F + H; y += 0.34f) { foreach (int e in new[] { -1, 1 }) { s.Box(k, larch, e * W - 0.04f, e * W + 0.04f, y, y + 0.05f, -0.24f, D + 0.24f); foreach (float v in new[] { 0f, D }) s.Box(k, sunburnt, e * (W + 0.15f) - 0.12f, e * (W + 0.15f) + 0.12f, y, y + 0.24f, v - 0.12f, v + 0.12f); } s.Box(k, larch, -W - 0.2f, W + 0.2f, y, y + 0.05f, -0.04f, D + 0.04f); }
            k.Gable(slate, sunburnt, s.W(0, F + H, D / 2), D, W * 2, W * 0.5f, yaw + 90, 0.8f); k.Gable(snow, sunburnt, s.W(0, F + H + 0.22f, D / 2), D - 0.3f, W * 2 - 0.1f, W * 0.5f, yaw + 90, 0.76f);
            s.Box(k, larch, -0.7f, 0.7f, F + 0.2f, F + 2, -0.1f, 0); s.Box(k, ironMat, 0.4f, 0.5f, F + 0.9f, F + 1.2f, -0.16f, -0.1f); foreach (int e in new[] { -1, 1 }) k.Tube(larch, s.W(e * 0.3f, 0, -1), s.W(e * 0.3f, F + 0.2f, -0.05f), 0.05f, 5); for (int i = 0; i < 4; i++) k.Tube(larch, s.W(-0.3f, 0.3f + i * 0.33f, -0.85f + i * 0.22f), s.W(0.3f, 0.3f + i * 0.33f, -0.85f + i * 0.22f), 0.035f, 5);
            var foot = new List<Vector2>(); foreach (var (u, v) in new[] { (-W, 0f), (W, 0f), (W, D), (-W, D) }) { var p = s.W(u, 0, v) - P(0, 0, 0); foot.Add(new Vector2(p.x, p.z)); } SolidShape(foot, 0.8f);
        }
        Material ironMat => iron;

        /// Hinterdorf: black barns shoulder to shoulder, lanes you can touch both sides of.
        void Barns()
        {
            K(85, -51).Ground(EuroTex.Cobble("#7C7A76"), L.R(46, -85.5f, 125, -17), 0.012f, 0.4f); var d = new System.Random(21); for (int r = 0; r < 4; r++) for (int i = 0; i < 6; i++) { float x = 54 + i * 12.8f, z = -80 + r * 16.4f; if (r == 1 && i == 2 || r == 2 && i == 3) continue; bool turn = (i + r) % 3 == 0; float W = 3.4f + d.Next(3) * 0.35f, D = 7 + d.Next(3); if (turn) Barn(x, z + D, 180, W, D, 3 + d.Next(3) * 0.5f); else Barn(x, z, 0, W, D, 3 + d.Next(3) * 0.5f); }
            { float x = 79.6f, z = -58; var k = K(x, z); k.Cyl(rock, P(x, 0, z), 1.5f, 0.9f, 10); k.Cyl(water, P(x, 0.8f, z), 1.25f, 0.12f, 10); k.Block(rock, P(x, 0, z + 1.2f), new Vector3(0.4f, 1.8f, 0.4f)); k.Tube(iron, P(x, 1.5f, z + 1), P(x, 1.4f, z + 0.3f), 0.05f, 6); k.Dome(snow, P(x, 1.8f, z + 1.2f), 0.4f, 0.24f, 8, 2); SolidPoly(x, z, 1.5f, 10, 0); }
            { float x = 92.4f, z = -42; Town.EuroLogs(L, P(x, z), 20, 2, false); } Lamps(48.4f, -66.6f, 122.6f, -66.6f, 4); Lamps(48.4f, -34, 122.6f, -34, 4); Letters(P(85, 2.6f, -16.9f), 0, "HINTERDORF · 16. JAHRHUNDERT", "#F2E3C8", 9, 0.42f); { var k = K(85, -17.2f); B(k, sunburnt, 79.6f, 90.4f, 2.2f, 3, -17.2f, -17); foreach (float x in new[] { 79.8f, 90.2f }) { B(k, sunburnt, x - 0.12f, x + 0.12f, 0, 3.1f, -17.22f, -16.98f); Solid(x - 0.15f, -17.3f, x + 0.15f, -16.9f); } } Stroll(48, -68, 123, -68); Stroll(123, -35.4f, 48, -35.4f); Someone(76, 0.03f, -56, 100); Someone(87, 0.03f, -36, 170); Someone(88.2f, 0.03f, -36.6f, 260); Drift(48, -20, 72, -20, 0.6f); Drift(98, -20, 122, -20, 0.6f);
        }

        /// The grand hotel with its porch, a horse sleigh waiting, and a glass dome over what they found under the village.
        void Hotel()
        {
            Piazza(-185.5f, -165.5f, -97, -94.5f, 10, "#8A8D92", "#CFD2D6"); House(-180, -160, -128, -138, "zermatt hotel", 6, 9951, 15, 4, true, 2); House(-180, -138, -160, -100, "zermatt hotel", 5, 9954, 15, 4, true, 2); Letters(P(-154, 21.4f, -137.6f), 0, "GRAND HOTEL MONT CERVIN", "#C9A050", 24, 1.7f);
            { var k = K(-154, -134); B(k, tent, -158, -146, 3.6f, 3.9f, -138, -131.4f); foreach (float x in new[] { -157.6f, -146.4f }) { k.Cyl(gold, P(x, 0, -131.8f), 0.09f, 3.6f, 8, false); Solid(x - 0.15f, -132, x + 0.15f, -131.6f); } B(k, tent, -155.4f, -148.6f, 0.012f, 0.03f, -138, -120); for (int i = 0; i < 5; i++) { float x = -146 + i * 4.6f; k.Cyl(steel, P(x, 0, -102), 0.06f, 9, 6); B(k, M(new[] { "#D52B1E", "#F2F2EE", "#1F4E8C", "#D52B1E", "#F2C230" }[i], 0.2f), x + 0.06f, x + 2.4f, 7.2f, 8.8f, -102.03f, -101.97f); Solid(x - 0.12f, -102.12f, x + 0.12f, -101.88f); } }
            { float x = -112, z = -146; var k = K(x, z); Material g = Town.Fit.HouseGlass; for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; for (int j = 0; j < 5; j++) { float b = j * Mathf.PI / 10, c = (j + 1) * Mathf.PI / 10; k.Tube(steel, P(x + Mathf.Cos(a) * 9 * Mathf.Cos(b), 0.9f + 7.6f * Mathf.Sin(b), z + Mathf.Sin(a) * 9 * Mathf.Cos(b)), P(x + Mathf.Cos(a) * 9 * Mathf.Cos(c), 0.9f + 7.6f * Mathf.Sin(c), z + Mathf.Sin(a) * 9 * Mathf.Cos(c)), 0.12f, 5, false); } } k.Dome(g, P(x, 0.9f, z), 8.9f, 7.5f, 20, 7); k.Cyl(rock, P(x, 0, z), 9.3f, 0.9f, 20, false); k.Cyl(packed, P(x, 0, z), 9.2f, 0.86f, 20); foreach (var (a, b, y) in new[] { (-3f, -2f, 20f), (3, 1, 100), (-1, 4, 200) }) { k.Box(sunburnt, P(x + a, 2.2f, z + b), new Vector3(2.6f, 2.4f, 3), y, 1, true, true); k.Gable(slate, sunburnt, P(x + a, 3.4f, z + b), 3, 2.8f, 1, y + 90, 0.3f); } SolidPoly(x, z, 9.3f, 20, 0); Letters(P(x, 1.9f, -136.3f), 0, "MATTERHORN MUSEUM", "#F2F2EE", 7, 0.7f); B(k, dark, x - 4, x + 4, 1.4f, 2.4f, -136.6f, -136.4f); foreach (int e in new[] { -1, 1 }) B(k, steel, x + e * 3.6f - 0.06f, x + e * 3.6f + 0.06f, 0, 1.5f, -136.56f, -136.44f); Solid(x - 4, -136.7f, x + 4, -136.3f); }
            Carriage(-140, -112, 90, "#5A1F2C", "#4A2E1C"); Cafes(-154, -106, -126, -106, 4, "#8E2F2A"); Trees(Town.EuroPlant.SnowSpruce, 9, -101, -100, -101, -162, -124, -162); Lamps(-146, -124, -104, -124, 4); Benches(-124, -128, -108, -128, 2, 180); Drift(-126, -164, -104, -164); Stroll(-150, -117, -100, -117); Stroll(-100, -127, -122, -127); Someone(-150, 0.03f, -130, 0); Someone(-137, 0.03f, -109, 200);
        }

        // ---------- The railway ----------

        /// The valley station across from the main one: a hall, a long platform under a roof, a buffer stop.
        void Bottom()
        {
            Piazza(139, -3, 266, 144, 11, "#84878C", "#C9CCD1"); House(152, 96, 226, 126, "zermatt hotel", 3, 9961, 15, 6, true); Letters(P(189, 12.4f, 126.4f), 0, "GORNERGRAT BAHN", "#B5242B", 20, 1.7f); Letters(P(189, 12.4f, 95.6f), 180, "GORNERGRAT BAHN", "#B5242B", 20, 1.7f); House(240, 100, 262, 126, "zermatt hotel", 4, 9964, 15, 2, true);
            var k = K(200, 66); for (float x = 152; x < 250; x += 49) B(K(x + 24, 66), slabs, x, x + 49, -0.2f, 0.024f, 62.1f, 70); B(k, M("#F2C230", 0.2f), 152, 250, 0.024f, 0.034f, 62.3f, 62.5f); for (float x = 156; x <= 246; x += 15) { var q = K(x, 68); q.Block(steel, P(x, 0, 69), new Vector3(0.34f, 5, 0.34f)); Solid(x - 0.2f, 68.8f, x + 0.2f, 69.2f); q.Box(steel, P(x, 5, 65), new Vector3(0.3f, 0.36f, 12), 0, 1, true, true); if (x < 240) { B(q, larch, x, x + 15.02f, 5.2f, 5.36f, 58.8f, 71.2f); B(q, snow, x, x + 15.02f, 5.36f, 5.66f, 58.9f, 71.1f); B(q, warm, x + 6, x + 9, 5.1f, 5.18f, 66.6f, 66.9f); } } foreach (float x in new[] { 178f, 222f }) { Letters(P(x, 4.4f, 65.8f), 180, "GORNERGRAT 3089 m  ·  NÄCHSTE ABFAHRT: JETZT", "#FFC23A", 9, 0.4f); B(k, dark, x - 5, x + 5, 4.05f, 4.75f, 65.84f, 66.1f); Letters(P(x, 4.4f, 66.14f), 0, "GORNERGRAT 3089 m  ·  NÄCHSTE ABFAHRT: JETZT", "#FFC23A", 9, 0.4f); }
            foreach (int e in new[] { -1, 1 }) B(k, red, 153.6f, 154.2f, 0, 1.3f, 60 + e * 0.8f - 0.3f, 60 + e * 0.8f + 0.3f); B(k, red, 153.4f, 154.4f, 0.8f, 1.3f, 58.4f, 61.6f); Solid(153.4f, 58.4f, 154.4f, 61.6f); for (float x = 172; x < 244; x += 18) Town.EuroBenchAt(L, P(x, 67.4f), 180, false);
            { var q = K(150, 20); for (int i = 0; i < 22; i++) { float x = 160 + i * 1.1f; string[] c = { "#E2463F", "#2D6CDF", "#F2C230", "#1C1D22", "#3E9E5C" }; foreach (int e in new[] { -1, 1 }) q.Box(M(c[i % 5], 0.6f), P(x + e * 0.07f, 0.95f, 88), new Vector3(0.09f, 1.75f, 0.04f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); } B(q, larch, 159, 185, 0.8f, 0.9f, 88.1f, 88.2f); Solid(159, 87.6f, 185, 88.4f); }
            House(152, 6, 190, 28, Look, 4, 9967, 15, 2, true); House(212, 6, 258, 28, Look, 3, 9970, 15, 5, true); Cafes(156, 36, 190, 36, 5); Cafes(216, 36, 250, 36, 4, "#2F5A3E"); Trees(Town.EuroPlant.SnowSpruce, 10, 144, 134, 144, 8, 201, 14, 262, 40, 262, 90); Lamps(146, 78, 256, 78, 6); Lamps(148, 46, 256, 46, 6); Stroll(146, 82, 260, 82); Stroll(146, 42, 260, 42); Stroll(232, 82, 232, 140); Stroll(201, 42, 201, 2); foreach (var (x, z, y) in new[] { (184f, 65f, 180f), (186, 65.4f, 170), (210, 64.6f, 190), (236, 65, 180), (188, 84, 0) }) Someone(x, 0.03f, z, y);
        }

        /// Two rails and the toothed one between them, all the way up; masts and a wire; a stone bridge over the ravine.
        IEnumerator Line()
        {
            Vector3 Q(float s, float u, float y) { var p = Rack(s, out var d); return P(p.x + d.y * u, Rise(s) + y, p.y - d.x * u); } var rail = M("#8E8A86", 0.7f); float len = RackLen; int made = 0;
            for (float s = 0; s < len - 0.5f; s += 4)
            {
                float e = Mathf.Min(len, s + 4.05f); var a = Rack(s + 2, out _); var k = K(a.x, a.y); bool street = a.x > 264 && a.x < 282, deck = On(s); if (!street) k.Hill(crust, Q(s, -2.3f, 0.07f), Q(e, -2.3f, 0.07f), Q(e, 2.3f, 0.07f), Q(s, 2.3f, 0.07f), new Vector2(0, s) * 0.3f, new Vector2(0, e) * 0.3f, new Vector2(4.6f, e) * 0.3f, new Vector2(4.6f, s) * 0.3f);
                Vector3 m = (Q(s, 0, 0) + Q(e, 0, 0)) / 2; var rot = Quaternion.LookRotation(Q(e, 0, 0) - Q(s, 0, 0)); float l = (Q(e, 0, 0) - Q(s, 0, 0)).magnitude + 0.04f; foreach (float u in new[] { -0.6f, 0.6f }) k.Box(rail, m + rot * new Vector3(u, 0.14f, 0), new Vector3(0.08f, 0.14f, l), rot, Vector2.one, true); k.Box(ironMat, m + rot * new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.12f, l), rot, Vector2.one, true); if (!street) for (int i = 0; i < 4; i++) k.Box(sunburnt, Vector3.Lerp(Q(s, 0, 0.08f), Q(e, 0, 0.08f), (i + 0.5f) / 4), new Vector3(1.9f, 0.08f, 0.24f), rot, Vector2.one, true); for (int i = 0; i < 8; i++) k.Box(rail, Vector3.Lerp(Q(s, 0, 0.23f), Q(e, 0, 0.23f), (i + 0.5f) / 8), new Vector3(0.12f, 0.05f, 0.2f), rot, Vector2.one, true);
                if (deck) { k.Box(rock, m + rot * new Vector3(0, -0.6f, 0), new Vector3(5.2f, 1.2f, l), rot, Vector2.one * 0.5f, true, true); foreach (int u in new[] { -1, 1 }) { k.Box(rock, m + rot * new Vector3(u * 2.45f, 0.4f, 0), new Vector3(0.36f, 0.9f, l), rot, Vector2.one * 0.5f, true, true); k.Box(snow, m + rot * new Vector3(u * 2.45f, 0.9f, 0), new Vector3(0.4f, 0.12f, l), rot, Vector2.one, true); } }
                if (Mathf.RoundToInt(s / 4) % 8 == 4 && !(s < 104) && s < len - 60) { var p = Q(s, 2.9f, 0); var g = p - P(0, 0, 0); if (!street) { k.Cyl(steel, p, 0.12f, 5.6f, 7); k.Tube(steel, p + Vector3.up * 5.3f, Q(s, 0, 5.3f), 0.05f, 5); if (!deck) Solid(g.x - 0.2f, g.z - 0.2f, g.x + 0.2f, g.z + 0.2f); } } if (s > 0) k.Tube(iron, Q(s, 0, 5.1f), Q(e, 0, 5.1f), 0.025f, 3, false); if (++made % 60 == 0) yield return null;
            }
            // The bridge's piers and arches.
            { float s0 = -1, s1 = -1; for (float s = 0; s < len; s += 1) if (On(s)) { if (s0 < 0) s0 = s; s1 = s; } int n = Mathf.Max(2, Mathf.RoundToInt((s1 - s0) / 13)); for (int i = 0; i <= n; i++) { float s = Mathf.Lerp(s0, s1, i / (float)n); var p = Rack(s, out var d); float g = Height(p.x, p.y), y = Rise(s) - 1.1f; if (y - g > 2.6f) { foreach (int e in new[] { -1, 1 }) foreach (int h in new[] { -1, 1 }) g = Mathf.Min(g, Height(p.x + e * 3, p.y + h * 2.6f)); K(p.x, p.y).Block(rock, P(p.x, g - 1, p.y), new Vector3(5.2f, y - g + 1.1f, 3.2f), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0.4f); { var u = new Vector2(d.y, -d.x).normalized * 1.7f; var v = d.normalized * 0.8f; SolidShape(new[] { p - u - v, p + u - v, p + u + v, p - u + v }, 0.4f); } } if (i == n) break; float e2 = Mathf.Lerp(s0, s1, (i + 1f) / n); for (int j = 0; j < 8; j++) { float t = (j + 0.5f) / 8, a = Mathf.Lerp(s, e2, t), drop = 5.2f * (1 - Mathf.Sqrt(Mathf.Max(0, 1 - (2 * t - 1) * (2 * t - 1)))); var c = Q(a, 0, -1.1f - drop / 2); if (Height(c.x - OX, c.z - OZ) > c.y - drop / 2) continue; K(p.x, p.y).Box(rock, c, new Vector3(4.6f, drop + 0.1f, (e2 - s) / 8 + 0.06f), Quaternion.LookRotation(Q(a + 1, 0, 0) - Q(a - 1, 0, 0)), Vector2.one * 0.5f, true, true); } } }
        }
        static bool On(float s) { var p = Rack(s, out _); return p.y < -168 && p.y > -258 && s < RackLen * 0.6f; }

        /// The car: red below, cream above, big windows, standing room by the doors.
        public static void Car(Transform at)
        {
            var k = new Kit(); var paint = M("#B5242B", 0.6f); var cream = M("#F2E8D0", 0.5f); var steel = M("#8E949A", 0.7f); var glassy = Town.Fit.HouseGlass; var seat = PocketPet.Look.Wood("#A8744A"); void Box(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => k.Box(m, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one, true, true); const float L2 = 7, W = 1.4f, D = 1.05f;
            Box(M("#4A4E54"), -W, W, -0.12f, 0, -L2, L2); Box(cream, -W - 0.05f, W + 0.05f, 2.72f, 2.9f, -L2, L2); Box(steel, -W + 0.3f, W - 0.3f, 2.9f, 3.08f, -4, 4); foreach (float x in new[] { -0.6f, 0.6f }) Box(Shapes.Glow(Shapes.Hex("#FFF1D6")), x - 0.06f, x + 0.06f, 2.68f, 2.72f, -L2 + 0.4f, L2 - 0.4f);
            foreach (int e in new[] { -1, 1 })
            {
                foreach (int g in new[] { -1, 1 }) { float a = g < 0 ? -L2 : D, b = g < 0 ? -D : L2; float x0 = e < 0 ? -W - 0.04f : W - 0.04f, x1 = x0 + 0.08f; Box(paint, x0, x1, -0.25f, 0.92f, a, b); Box(cream, x0, x1, 0.92f, 1.02f, a, b); Box(glassy, e * W - 0.012f, e * W + 0.012f, 1.02f, 2.3f, a, b); Box(cream, x0, x1, 2.3f, 2.72f, a, b); for (int i = 0; i <= 3; i++) { float z = Mathf.Lerp(a, b, i / 3f); Box(cream, x0, x1, 1.02f, 2.3f, z - 0.05f, z + 0.05f); } for (int i = 0; i < 3; i++) { float z = g * (2.1f + i * 1.75f); Box(seat, e < 0 ? -W + 0.08f : W - 0.6f, e < 0 ? -W + 0.6f : W - 0.08f, 0.38f, 0.45f, z - 0.24f, z + 0.24f); Box(seat, e < 0 ? -W + 0.08f : W - 0.6f, e < 0 ? -W + 0.6f : W - 0.08f, 0.45f, 1, z + g * 0.24f - 0.03f, z + g * 0.24f + 0.03f); } }
                Box(paint, -W, W, -0.25f, 1, e * L2 - 0.05f, e * L2 + 0.05f); Box(glassy, -W, W, 1, 2.3f, e * L2 - 0.012f, e * L2 + 0.012f); Box(cream, -W, W, 2.3f, 2.72f, e * L2 - 0.05f, e * L2 + 0.05f); foreach (float x in new[] { -W, 0, W }) Box(cream, x - 0.06f, x + 0.06f, 1, 2.3f, e * L2 - 0.06f, e * L2 + 0.06f); foreach (float x in new[] { -0.9f, 0.9f }) k.Tube(Shapes.Glow(Shapes.Hex("#FFF6DE")), new Vector3(x, 0.55f, e * (L2 + 0.04f)), new Vector3(x, 0.55f, e * (L2 + 0.09f)), 0.14f, 12); foreach (float x in new[] { -0.6f, 0.6f }) foreach (float z in new[] { 3.6f, 5.2f }) k.Tube(steel, new Vector3(x - 0.05f, 0.06f, e * z), new Vector3(x + 0.05f, 0.06f, e * z), 0.3f, 14);
                foreach (int g in new[] { -1, 1 }) k.Cyl(M("#C9A050", 0.8f), new Vector3(e * 0.95f, 0, g * 1.15f), 0.022f, 2.7f, 6, false);
            }
            k.Tube(steel, new Vector3(0, 3.08f, 0.8f), new Vector3(0, 4.1f, -0.4f), 0.04f, 5); k.Tube(steel, new Vector3(0, 4.1f, -0.4f), new Vector3(0, 4.76f, 0.5f), 0.04f, 5); k.Tube(steel, new Vector3(-0.7f, 4.78f, 0.5f), new Vector3(0.7f, 4.78f, 0.5f), 0.035f, 5); k.Build(at, "Rack railway", true, true);
            foreach (int e in new[] { -1, 1 }) Jet.Letters(at, new Vector3(e * (W + 0.06f), 0.55f, 4), e * 90, "GORNERGRAT", "#F2E8D0", 3.4f, 0.36f);
        }

        // ---------- The top ----------

        /// Gornergrat: the last station, the hotel with two silver domes on its corners, and the whole ring of peaks.
        void Kulm()
        {
            const float Y = Top; for (float x = 522; x < 682; x += 40) for (float z = -962; z < -838; z += 41.3f) K(x + 20, z + 20).Ground(crust, L.R(x, z, x + 40, z + 41.3f), Y + 0.02f, 0.3f); House(566, -950, 614, -926, "zermatt hotel", 4, 9981, 15, 4, true, 1); var kh = K(590, -938); Letters(P(590, Y + 15.4f, -925.6f), 0, "KULMHOTEL GORNERGRAT", "#F2E3C8", 24, 1.7f);
            foreach (int e in new[] { -1, 1 }) { var o = P(590 + e * 19, Y, -938); kh.Cyl(EuroTex.Stone("#A39A8A", 1.2f), o, 6, 20, 16, false); kh.Cyl(stone, o + Vector3.up * 20, 6.5f, 0.8f, 16); kh.Dome(M("#D5DADF", 0.85f), o + Vector3.up * 20.8f, 5.8f, 5.8f, 22, 9); kh.Box(dark, o + new Vector3(0, 24.4f, 4), new Vector3(1.5f, 4, 3.6f), Quaternion.Euler(-32, 0, 0), Vector2.one, true, true); } SolidPoly(571, -938, 6, 16, 0); SolidPoly(609, -938, 6, 16, 0);
            // The platform beside the track.
            { var k = K(626, -898); B(k, slabs, 626, 631.4f, Y - 0.2f, Y + 0.04f, -924, -872); B(k, M("#F2C230", 0.2f), 631, 631.2f, Y + 0.04f, Y + 0.05f, -924, -872); foreach (float z in new[] { -920f, -906, -890, -876 }) { k.Block(larch, P(627, Y, z), new Vector3(0.3f, 4.6f, 0.3f)); Solid(626.8f, z - 0.2f, 627.2f, z + 0.2f); } B(k, larch, 625, 636.5f, Y + 4.7f, Y + 4.9f, -923, -873); B(k, snow, 625.1f, 636.4f, Y + 4.9f, Y + 5.2f, -922.9f, -873.1f); Letters(P(626.7f, Y + 4, -898), 90, "GORNERGRAT  3089 m", "#F2F2EE", 9, 0.8f); B(k, M("#1F4E8C", 0.3f), 626.75f, 626.95f, Y + 3.5f, Y + 4.5f, -903, -893); B(k, red, 632.4f, 635.6f, Y, Y + 1.2f, -918.6f, -917.8f); Solid(632.4f, -918.6f, 635.6f, -917.8f); }
            void Rail(float ax, float az, float bx, float bz) { Town.EuroRailing(L, steel, P(ax, Y, az), P(bx, Y, bz), 1.1f); Solid(Mathf.Min(ax, bx) - 0.1f, Mathf.Min(az, bz) - 0.1f, Mathf.Max(ax, bx) + 0.1f, Mathf.Max(az, bz) + 0.1f); } Rail(522, -962, 682, -962); Rail(682, -962, 682, -838); Rail(522, -962, 522, -900); Rail(522, -846, 522, -838); Rail(522, -838, 622, -838); Rail(646, -838, 682, -838);
            foreach (float z in new[] { -954f, -940, -924, -908 }) { var k = K(524, z); k.Cyl(steel, P(524, Y, z), 0.06f, 1.2f, 6); k.Tube(steel, P(524.4f, Y + 1.3f, z), P(523.6f, Y + 1.45f, z), 0.12f, 10, true, 0.16f); Solid(523.7f, z - 0.2f, 524.3f, z + 0.2f); } for (int i = 0; i < 6; i++) Town.EuroCafe(L, G(536 + i % 3 * 8, -948 + i / 3 * 10), i * 30, "#8E2F2A", false); foreach (float x in new[] { 540f, 552, 564 }) Town.EuroBenchAt(L, G(x, -918), 180, false); Lamps(530, -916, 616, -916, 6); Lamps(640, -950, 676, -950, 3);
            // A chapel no bigger than a garage.
            { var s = At(660, -868, 180); var k = K(660, -872); s.Box(k, rock, -3, 3, 0, 3.6f, 0, 7); s.Solid(-3, 3, 0, 7); k.Gable(slate, rock, s.W(0, 3.6f, 3.5f), 7, 6, 3.6f, 90, 0.4f); k.Gable(snow, rock, s.W(0, 3.8f, 3.5f), 6.8f, 5.9f, 3.6f, 90, 0.36f); Opening(k, s, 0, 0, 1.4f, 2.4f, true, plaster, wood, 0.3f); k.Block(rock, s.W(0, 6.6f, 0.6f), new Vector3(0.9f, 1.7f, 0.8f)); k.Dome(gold, s.W(0, 7.1f, 0.1f), 0.24f, 0.4f, 8, 3); }
            for (int i = 0; i < 2; i++) { var g = Gates[i]; var k = K(g.x - OX, g.z - OZ); var tint = M(i == 0 ? "#2D6CDF" : "#1C1D22", 0.4f); foreach (int e in new[] { -1, 1 }) k.Block(tint, g + new Vector3(0, 0, e * 1.6f), new Vector3(0.3f, 3, 0.3f)); k.Box(tint, g + Vector3.up * 3.3f, new Vector3(0.4f, 0.9f, 3.6f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) { Letters(g + new Vector3(e * 0.22f, 3.3f, 0), e * 90, i == 0 ? "RIFFELBERG" : "GORNERWAND", "#FFFFFF", 3, 0.5f); Solid(g.x - OX - 0.18f, g.z - OZ + e * 1.6f - 0.18f, g.x - OX + 0.18f, g.z - OZ + e * 1.6f + 0.18f); } }
            Stroll(618, -910, 532, -912); Stroll(530, -950, 530, -906); Stroll(618, -860, 546, -872); foreach (var (x, z, y) in new[] { (525.4f, -946f, -90f), (525.6f, -944.6f, -80), (526, -916, -100), (556, -905, 220), (628.6f, -880, 60), (540, -866, -90) }) Someone(x, Y + 0.03f, z, y);
        }

        /// The groomed runs, with poles in their color and a banner at the bottom.
        IEnumerator Pistes()
        {
            for (int n = 0; n < Runs.Length; n++)
            {
                var run = Runs[n]; var tint = M(run.Color, 0.4f); Vector3 Q(float s, float lat) { var c = Mtn.PointAt(run, s, out var d); c += new Vector2(d.y, -d.x) * lat; return new Vector3(c.x, Height(c.x - OX, c.y - OZ) + 0.14f, c.y); }
                for (float s = 0; s < run.Total - 4; s += 4) for (int j = 0; j < 4; j++) { float a = run.Half * (j / 2f - 1), b = run.Half * ((j + 1) / 2f - 1); Vector3 p = Q(s, a), q = Q(s + 4.1f, a), r = Q(s + 4.1f, b), t = Q(s, b); K(p.x - OX, p.z - OZ).Hill(ironed, p, q, r, t, new Vector2(a, s) * 0.3f, new Vector2(a, s + 4) * 0.3f, new Vector2(b, s + 4) * 0.3f, new Vector2(b, s) * 0.3f); }
                for (float s = 12; s < run.Total - 8; s += 26) foreach (int e in new[] { -1, 1 }) { var p = Q(s, e * (run.Half + 1)); var k = K(p.x - OX, p.z - OZ); k.Cyl(tint, p, 0.05f, 2, 6, false); k.Cyl(M("#F28C28", 0.4f), p + Vector3.up * 1.7f, 0.055f, 0.3f, 6); }
                { var a = Q(run.Total - 6, -run.Half + 1); var b = Q(run.Total - 6, run.Half - 1); var k = K(a.x - OX, a.z - OZ); foreach (var p in new[] { a, b }) { k.Cyl(steel, p, 0.12f, 5, 8, false); Solid(p.x - OX - 0.15f, p.z - OZ - 0.15f, p.x - OX + 0.15f, p.z - OZ + 0.15f); } k.Box(tint, (a + b) / 2 + Vector3.up * 5, new Vector3(0.1f, 1.2f, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one, true, true); foreach (int e in new[] { 0, 180 }) { float yaw = Quaternion.LookRotation(b - a).eulerAngles.y + 90 + e; Letters((a + b) / 2 + Vector3.up * 5 + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.1f, yaw, "ZIEL", "#FFFFFF", 5, 0.9f); } }
                var pts = run.P; for (int i = 0; i + 12 < pts.Length; i += 12) { Vector2 a = pts[i], b = pts[i + 12]; L.Map.Add((Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 6, Mathf.Min(a.y, b.y) - 6, Mathf.Max(a.x, b.x) + 6, Mathf.Max(a.y, b.y) + 6), Shapes.Hex(n == 0 ? "#9CC1F2" : "#8A93A0"), 2)); } yield return null;
            }
        }

        // ---------- On the mountain ----------

        /// An igloo: blocks of snow in rings, a tunnel to crawl in, a light inside.
        void Igloo(float x, float z, float yaw, float r)
        {
            var s = At(x, z, yaw); var k = K(x, z); for (int j = 0; j < 6; j++) { float b = j * Mathf.PI / 12, c = (j + 1) * Mathf.PI / 12, q = r * Mathf.Cos(b); int n = Mathf.Max(5, Mathf.RoundToInt(q * 4.4f)); for (int i = 0; i < n; i++) { float a = (i + j % 2 * 0.5f) * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Cos(a) * q, r * 0.94f * (Mathf.Sin(b) + Mathf.Sin(c)) / 2, Mathf.Sin(a) * q); k.Box(i % 3 == 0 ? crust : snow, G(x, z) + o, new Vector3(0.5f, r * 0.25f, q * 6.1f / n), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, (b + c) / 2 * Mathf.Rad2Deg * 0.8f), Vector2.one, true, true); } } k.Dome(snow, G(x, z), r * 0.98f, r * 0.95f, 16, 6);
            for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 6; k.Box(i % 2 == 0 ? snow : crust, s.W(-Mathf.Cos(a) * 1, Mathf.Sin(a) * 1.5f, -r - 0.6f), new Vector3(0.46f, 0.62f, 1.7f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, 90 - a * Mathf.Rad2Deg), Vector2.one, true, true); } s.Box(k, warm, -0.7f, 0.7f, 0, 1.3f, -r + 0.02f, -r + 0.1f); SolidPoly(x, z, r + 0.2f, 14, 0); s.Solid(-1.2f, 1.2f, -r - 1.5f, -r);
        }

        void Igloos()
        {
            foreach (var (x, z, y, r) in new[] { (274f, -594f, 0f, 3.4f), (288, -598, 10, 4.2f), (304, -597, -10, 3.6f), (322, -592, -40, 4), (270, -574, -90, 3.2f), (326, -570, 90, 3.6f) }) Igloo(x, z, y + 180, r); var k = K(298, -570); { float Y = Ice; var o = G(298, -566); for (int i = 0; i < 9; i++) { float a = Mathf.PI * (0.1f + i * 0.1f); k.Box(i % 2 == 0 ? ice : deep, o + new Vector3(Mathf.Cos(a) * 4.6f, 0.55f, -Mathf.Sin(a) * 4.6f), new Vector3(0.8f, 1.1f, 1.5f), Quaternion.Euler(0, a * Mathf.Rad2Deg, 0), Vector2.one, true, true); Solid(298 + Mathf.Cos(a) * 4.6f - 0.6f, -566 - Mathf.Sin(a) * 4.6f - 0.6f, 298 + Mathf.Cos(a) * 4.6f + 0.6f, -566 - Mathf.Sin(a) * 4.6f + 0.6f); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#7FD0FF" : "#FF8AD0")), o + new Vector3(Mathf.Cos(a) * 4.6f, 1.1f, -Mathf.Sin(a) * 4.6f), 0.12f, 0.2f, 6, 3); } B(k, ice, 294, 302, Y, Y + 0.9f, -585, -583.6f); Solid(294, -585, 302, -583.6f); foreach (float x in new[] { 295f, 301f }) { B(k, dark, x - 0.7f, x + 0.7f, Y, Y + 2.2f, -587, -585.8f); Solid(x - 0.7f, -587, x + 0.7f, -585.8f); } Letters(P(298, Y + 0.5f, -583.5f), 0, "IGLU BAR", "#1F4E8C", 5, 0.6f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; var p = o + new Vector3(Mathf.Cos(a) * 1.4f, 0, Mathf.Sin(a) * 1.4f); k.Tube(larch, p, o + Vector3.up * 1.1f, 0.09f, 5); } k.Cyl(Shapes.Glow(Shapes.Hex("#FF9A3A")), o, 0.7f, 1.7f, 7, false, 0.5f, 0.05f); Solid(297, -567, 299, -565); }
            foreach (var (x, z, y) in new[] { (296f, -574f, 180f), (300, -573.4f, 200), (303.4f, -561, 230), (292.6f, -560.6f, 140) }) Someone(x, Ice + 0.03f, z, y);
        }

        /// Riffelsee: a dark lake that isn't frozen yet, with the mountain upside down in it if you stand right.
        void Riffel()
        {
            const float Y = Lake; var k = K(371, -666); var shape = new List<Vector2>(); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, r = 26 + 4 * Mathf.Sin(a * 3) + 3 * Mathf.Sin(a * 2 + 1); shape.Add(new Vector2(371 + Mathf.Cos(a) * r * 1.2f, -666 + Mathf.Sin(a) * r)); } var still = M("#2E5468", 0.97f); var c = P(371, Y + 0.06f, -666); for (int i = 0; i < 28; i++) { var a = shape[i]; var b = shape[(i + 1) % 28]; k.Tri(still, c, P(b.x, Y + 0.06f, b.y), P(a.x, Y + 0.06f, a.y), Vector2.zero, Vector2.up, Vector2.right); float s = 0.5f + i * 7 % 5 * 0.2f; k.Dome(i % 3 == 0 ? snow : rock, P(a.x, Y - 0.1f, a.y), s, s * 0.8f, 7, 3); k.Dome(snow, P((a.x + b.x) / 2, Y - 0.1f, (a.y + b.y) / 2), 2.2f, 0.75f, 10, 3); k.Dome(ice, P(Mathf.Lerp(a.x, 371, 0.06f), Y + 0.03f, Mathf.Lerp(a.y, -666, 0.06f)), 2, 0.07f, 9, 2); } for (int i = 0; i < 28; i++) shape[i] = Vector2.Lerp(shape[i], new Vector2(371, -666), -0.015f); SolidShape(shape, 0.4f);
            Town.EuroBenchAt(L, G(346, -636), 20, false); Town.EuroBenchAt(L, G(398, -634), -20, false); Someone(350, Y + 0.03f, -637, 200); Someone(351.4f, Y + 0.03f, -637.4f, 190);
        }

        /// Zmutt: eight barns, a chapel, a warm room and the mountain so close it fills the sky.
        void Hamlet()
        {
            K(-278, -668).Ground(crust, L.R(-328, -710, -228, -626), Zmutt + 0.02f, 0.3f); foreach (var (x, z, y) in new[] { (-318f, -650f, 90f), (-318, -664, 90), (-318, -678, 90), (-300, -704, 0), (-286, -704, 0), (-272, -704, 0), (-240, -690, -90), (-240, -676, -90) }) Barn(x + (y == 90 ? -4 : y == -90 ? 4 : 0), z, y, 3.6f, 7.6f, 3); House(-298, -676, -274, -660, Look, 3, 9991, 15, 2, true); Cafes(-298, -654, -274, -654, 4, "#8E2F2A"); Lamps(-306, -646, -250, -646, 4);
            { var s = At(-256, -650, 90); var k = K(-252, -650); s.Box(k, plaster, -3, 3, 0, 4, 0, 8); s.Solid(-3, 3, 0, 8); k.Gable(slate, plaster, s.W(0, 4, 4), 8, 6, 3.4f, 180, 0.4f); k.Gable(snow, plaster, s.W(0, 4.2f, 4), 7.8f, 5.9f, 3.4f, 180, 0.36f); Opening(k, s, 0, 0, 1.4f, 2.4f, true, stone, wood, 0.3f); k.Block(plaster, s.W(0, 6.6f, 1), new Vector3(1.2f, 2.4f, 1.2f)); k.Cyl(slate, s.W(0, 9, 1), 1, 2.4f, 4, false, 0.5f, 0.05f); }
            Stroll(-304, -642, -262, -642); Stroll(-264, -646, -264, -698); Someone(-280, Zmutt + 0.03f, -644, 210); Someone(-278.6f, Zmutt + 0.03f, -643.4f, 200); Town.EuroLogs(L, G(-300, -656), 0, 2, false);
        }

        // ---------- Coming and going ----------

        /// Where the cars stop: a garage dug into the slope, a barrier across the road, the electric taxis lined up beyond it.
        void Terminal()
        {
            Piazza(-246, 492, -152, 600, 12, "#7E8186", "#B9BCC1"); var s = At(-196, 556, 180); var con = PocketPet.Look.Concrete(1); var k = K(-196, 548); var ki = K(-196, 532); Shell(k, ki, At(-152, 546, -90), 38, 60, 5.6f, 4, 4.4f, con, con, Surf.Get("concrete", "#8E9296", 1) ?? slabs, false, con);
            Letters(P(-151.6f, 5, 572), 90, "MATTERHORN TERMINAL", "#F2F2EE", 18, 1.2f); Letters(P(-151.6f, 5, 520), 90, "P  2100", "#F2C230", 7, 1.2f); for (int i = 0; i < 18; i++) { float x = -204 + i % 6 * 7, z = i < 6 ? 516 : i < 12 ? 562 : 576; if (i % 5 == 3) continue; Town.EuroCar(L, P(x, z), 0, i % 7 == 2 ? 1 : 0); Solid(x - 0.9f, z - 2.1f, x + 0.9f, z + 2.1f); }
            // No further with an engine.
            { var q = K(-90, 470); foreach (int e in new[] { -1, 1 }) { q.Block(con, P(-90 + e * 6.4f, 0, 470), new Vector3(0.8f, 1.2f, 0.8f)); Solid(-90 + e * 6.4f - 0.4f, 469.6f, -90 + e * 6.4f + 0.4f, 470.4f); q.Tube(steel, P(-90 + e * 6.4f, 1, 470), P(-90 + e * 6.4f, 5, 470), 0.12f, 7); } q.Tube(steel, P(-96.4f, 5, 470), P(-83.6f, 5, 470), 0.12f, 7); B(q, M("#F2F2EE", 0.3f), -94, -86, 4, 6, 469.9f, 470.1f); Letters(P(-90, 5.4f, 470.2f), 0, "AUTOFREIES DORF", "#B5242B", 7, 0.7f); Letters(P(-90, 4.6f, 470.2f), 0, "NUR E-MOBILE UND PFERDE", "#1C1D20", 7, 0.45f); }
            for (int i = 0; i < 4; i++) ETaxi(-104, 482 + i * 5.4f, 0, i); foreach (float z in new[] { 500f, 508 }) Someone(-101, 0.03f, z, 90); for (int i = 0; i < 5; i++) Trees(Town.EuroPlant.SnowSpruce, 10, -78, 500 + i * 34);
        }

        /// One of the village's electric boxes, parked.
        void ETaxi(float x, float z, float yaw, int n) { LondonRides.EBox(K(x, z), G(x, z), Quaternion.Euler(0, yaw, 0), n % 3 == 1 ? "#2F5A3E" : n % 3 == 2 ? "#B5242B" : "#F2F0EA"); bool side = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f; float a = side ? 1.9f : 0.75f, b = side ? 0.75f : 1.9f; Solid(x - a, z - b, x + a, z + b); }

        /// The bottom of the runs: a barn with a bar on its terrace, skis in racks, music from three o'clock.
        void Finish()
        {
            for (float x = 46; x < 186; x += 47) K(x + 23, -266).Ground(crust, L.R(x, -286, Mathf.Min(186, x + 47), -242), 0.015f, 0.3f); House(162, -284, 184, -262, Look, 3, 10001, 15, 4, true); var k = K(150, -262); B(k, larch, 142, 161, 0, 0.12f, -284, -262); foreach (var (x, z) in new[] { (145f, -278f), (151, -279), (157, -278), (146, -268), (152, -267.4f), (158, -268) }) { k.Cyl(larch, P(x, 0.12f, z), 0.07f, 1, 6); k.Cyl(larch, P(x, 1.12f, z), 0.5f, 0.07f, 12); Solid(x - 0.45f, z - 0.45f, x + 0.45f, z + 0.45f); k.Cyl(M("#C8322E", 0.3f), P(x - 0.2f, 1.19f, z), 0.05f, 0.14f, 7); } B(k, sunburnt, 160, 161.4f, 0.12f, 1.2f, -279, -267); Solid(160, -279, 161.6f, -267); Letters(P(161.9f, 4, -273), -90, "KUHSTALL · APRÈS-SKI", "#FFE9C4", 10, 0.8f); for (int i = 0; i < 20; i++) k.Dome(warm, P(142 + i, 3.4f - Mathf.Sin(i / 19f * Mathf.PI) * 0.6f, -273), 0.08f, 0.16f, 6, 2); k.Cyl(larch, P(142, 0, -273), 0.08f, 3.6f, 6); Solid(141.8f, -273.2f, 142.2f, -272.8f);
            for (int i = 0; i < 18; i++) { float x = 50 + i * 0.8f; string[] c = { "#E2463F", "#2D6CDF", "#F2C230", "#1C1D22", "#3E9E5C" }; foreach (int e in new[] { -1, 1 }) K(56, -250).Box(M(c[i % 5], 0.6f), P(x + e * 0.07f, 0.95f, -250), new Vector3(0.09f, 1.75f, 0.04f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); } B(K(56, -250), larch, 49.4f, 64.4f, 0.8f, 0.9f, -249.9f, -249.8f); Solid(49.4f, -250.4f, 64.4f, -249.6f); Lamps(70, -248, 180, -248, 5); Trees(Town.EuroPlant.SnowSpruce, 12, 182, -254, 190, -290, 34 + 14, -290); foreach (var (x, z, y) in new[] { (112f, -262f, 160f), (113.4f, -262.4f, 200), (96, -272, 180) }) Someone(x, 0.03f, z, y);
        }

        /// The chalet over the roofs, with the whole mountain in its windows; and the workshop where the electric boxes are made.
        void Perches()
        {
            K(-470, -225).Ground(crust, L.R(-518, -262, -426, -188), Perch + 0.02f, 0.3f); House(-486, -238, -458, -218, Look, 4, 10011, 15, 6, false); { float Y = Perch; var k = K(-450, -228); B(k, larch, -458, -444, Y, Y + 0.12f, -240, -216); foreach (var (ax, az, bx, bz) in new[] { (-444f, -240f, -444f, -216f), (-458, -240, -444, -240) }) { Town.EuroRailing(L, larch, P(ax, Y + 0.12f, az), P(bx, Y + 0.12f, bz), 1); Solid(Mathf.Min(ax, bx) - 0.1f, Mathf.Min(az, bz) - 0.1f, Mathf.Max(ax, bx) + 0.1f, Mathf.Max(az, bz) + 0.1f); } k.Cyl(larch, P(-449, Y + 0.12f, -235), 1.7f, 1, 16); k.Cyl(water, P(-449, Y + 1, -235), 1.5f, 0.14f, 16); SolidPoly(-449, -235, 1.7f, 16, 0); for (int i = 0; i < 9; i++) k.Dome(M("#F2F6F8", 0.05f), P(-449 + i % 3 * 0.5f - 0.5f, Y + 1.3f + i % 4 * 0.5f, -235 + i / 3 * 0.4f - 0.4f), 0.24f, 0.4f, 7, 3); Trees(Town.EuroPlant.SnowSpruce, 13, -500, -246, -506, -200, -492, -252, -436, -196, -474, -254); Town.EuroLogs(L, G(-492, -226), 90, 3, false); Lamps(-506, -212, -470, -212, 3); }
            House(-292, -262, -262, -246, Look, 2, 10014, 15, 1, true); for (int i = 0; i < 4; i++) ETaxi(-256 + i * 4, -254, 0, i + 1); Letters(P(-277, 5, -245.7f), 0, "TAUGWALDER E-MOBILE", "#F2E3C8", 12, 0.9f); K(-260, -252).Ground(crust, L.R(-298, -266, -236, -240), 0.02f, 0.3f); for (int i = 0; i < 6; i++) { float x = -90 + (i % 2 == 0 ? 1.8f : -1.8f), z = -60 + i * 78; if (i == 3) continue; ETaxi(x, z, i % 2 == 0 ? 0 : 180, i); }
        }

        /// Chalets on the slopes above the roofs, larches and firs over them up to where nothing grows.
        IEnumerator Woods()
        {
            var d = new System.Random(63); int made = 0; for (int i = 0; i < 60; i++)
            {
                bool east = i % 2 == 0; float x = east ? 300 + (float)d.NextDouble() * 130 : -330 - (float)d.NextDouble() * 150, z = -180 + (float)d.NextDouble() * 780; float w = 11 + d.Next(3) * 2, deepz = 10 + d.Next(3); bool ok = !(east && z > 440) && !OnPad(x, z, 14); for (int a = 0; a < 5 && ok; a++) for (int b = 0; b < 5 && ok; b++) { float px = x + (w + 6) * (a / 4f - 0.5f), pz = z + (deepz + 6) * (b / 4f - 0.5f); ok = !NearWay(px, pz, 4) && !NearRack(px, pz, 7) && !L.Hit(new Vector2(OX + px, OZ + pz)) && Mathf.Abs(Height(px, pz) - Height(x, z)) < 4.5f; } if (!ok) continue;
                House(x - w / 2, z - deepz / 2, x + w / 2, z + deepz / 2, Look, 2 + d.Next(2), 10100 + i * 3, 15, -1, false); if (++made % 5 == 0) yield return null;
            }
            bool Free(float x, float z) { foreach (var run in Runs) { Mtn.Project(run, OX + x, OZ + z, out float q, out _); if (q < run.Half + 5) return false; } return !NearWay(x, z, 6) && !NearRack(x, z, 6) && !Gorner(x, z) && !OnPad(x, z, 3) && !L.Hit(new Vector2(OX + x, OZ + z)) && !IsWet(Rect.MinMaxRect(x - 5, z - 5, x + 5, z + 5)); }
            var dice2 = new System.Random(18); int n = 0; for (int i = 0; i < 3600 && n < 1100; i++) { float x = -980 + (float)dice2.NextDouble() * 1960, z = -900 + (float)dice2.NextDouble() * 1750; if (x > -330 && x < 310 && z > -300 && z < 470 || Mathf.Abs(x - SX) < 100 && z > 400) continue; float h = Height(x, z); if (h > 150 + 30 * Mathf.Sin(x * 0.02f) || h < 0.5f && dice2.Next(3) > 0 || !Free(x, z)) continue; Town.EuroTree(L, G(x, z), i % 7 == 0 ? Town.EuroPlant.BareBirch : Town.EuroPlant.SnowSpruce, 8 + i % 8); Solid(x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f); if (++n % 80 == 0) yield return null; }
            for (int i = 0; i < 130; i++) { float x = 200 + (float)dice2.NextDouble() * 760, z = -960 + (float)dice2.NextDouble() * 560; if (!Free(x, z) || Height(x, z) < 130) continue; float s = 0.8f + (float)dice2.NextDouble() * 2.2f; var k = K(x, z); k.Dome(rock, G(x, z) + Vector3.down * s * 0.2f, s, s * 0.9f, 7, 3); k.Dome(snow, G(x, z) + Vector3.up * s * 0.45f, s * 0.72f, s * 0.36f, 8, 2); SolidPoly(x, z, s * 0.92f, 7, 0); }
            for (int i = 0; i < 150; i++) { float x = -160 + (float)dice2.NextDouble() * 1140, z = -1190 + (float)dice2.NextDouble() * 160; if (!Gorner(x, z)) continue; float s = 1.6f + (float)dice2.NextDouble() * 3.4f; var tip = Quaternion.Euler(dice2.Next(30) - 15, dice2.Next(180), dice2.Next(30) - 15); K(x, z).Box(i % 3 == 0 ? ice : deep, G(x, z) + Vector3.up * s * 0.2f, new Vector3(s * 1.5f, s * 1.3f, s), tip, Vector2.one, true, true); var foot = new Vector2[4]; for (int c = 0; c < 4; c++) { var o = Quaternion.Euler(0, tip.eulerAngles.y, 0) * new Vector3((c == 0 || c == 3 ? -0.72f : 0.72f) * s, 0, (c < 2 ? -0.47f : 0.47f) * s); foot[c] = new Vector2(x + o.x, z + o.z); } SolidShape(foot, 0.8f); }
        }
        static bool NearRack(float x, float z, float pad) { var q = new Vector2(x, z); for (int i = 0; i + 1 < track.Count; i++) { var d = track[i + 1] - track[i]; float t = Mathf.Clamp01(Vector2.Dot(q - track[i], d) / Mathf.Max(0.01f, d.sqrMagnitude)); if ((track[i] + d * t - q).sqrMagnitude < pad * pad) return true; } return false; }

        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            B(k, larch, x0 - 0.8f, x1 + 0.8f, 9, 9.6f, z - 0.9f, z); Rows(k, new Site(L, P(SX, 0, z), 0), x0 - SX, x1 - SX, 1, plaster, plaster, 1); for (float x = x0 + 3; x < x1; x += 7) { B(k, larch, x - 0.2f, x + 0.2f, 9.6f, H, z - 0.3f, z); B(k, red, x + 1, x + 1.6f, 10.4f, 13, z - 0.12f, z); B(k, red, x + 5.2f, x + 5.8f, 10.4f, 13, z - 0.12f, z); B(k, glow, x + 1.8f, x + 5, 10.4f, 13, z - 0.06f, z); foreach (float u in new[] { 1.7f, 3.35f, 5 }) B(k, white, x + u, x + u + 0.1f, 10.4f, 13, z - 0.14f, z); }
            k.Gable(snow, larch, P(SX, H + 0.9f, z + 17), x1 - x0, 35, 7, 0, 1.4f, 0.4f); Letters(P(SX, H + 1.7f, z - 1.5f), 180, "ZERMATT  1605 m", "#B5242B", 26, 1.5f);
        }
        protected override Material HallWall => plaster ?? pale; protected override Material HallTrim => larch ?? marble;

        protected override void Spots()
        {
            Counter("fondue", -90, 40, "WALLISERSTUBE", "#F2E3C8", "#3A2417"); Counter("swisscafe", -90, 110, "BÄCKEREI FUCHS & HASE", "#5B2A1E", "#F2E3C8"); Counter("bratwurst", -190, 60, "GRILL ZUM STEINBOCK", "#F2C230", "#1C1D20"); Counter("fondue", 39, -130, "WHYMPER STUBE", "#F2E3C8", "#7A1F24"); Counter("swisscafe", 132, 110, "CAFÉ BAHNHOF", "#F2E3C8", "#2F5A3E"); Counter("swisscafe", 590, -922, "KULM CAFÉ", "#F2E3C8", "#7A1F24"); Counter("fondue", -286, -656, "CHEZ ZMUTT", "#F2E3C8", "#3A2417"); Counter("bratwurst", 173, -258, "KUHSTALL", "#F2C230", "#3A2417"); Counter("fondue", -90, 200, "RACLETTE KELLER", "#F2E3C8", "#1F4E3C");
            Doors["hornchalet"] = FrontDoor(-472, -214, "CHALET HÖRNLI", "#F2E3C8", "#3A2417", true); Doors["zermattloft"] = FrontDoor(39, 110, "HAUS ZUR MATTE", "#F2E3C8", "#3A2417", true); Doors["biz-etaxi"] = FrontDoor(-277, -243, "TAUGWALDER WERKSTATT", "#F2E3C8", "#1C1D20"); Doors["biz-kulm"] = FrontDoor(602, -922, "KULMHOTEL", "#C9A050", "#1C1D20");
            Parties.Add(new PartyPlace { Name = "Iglu Bar", Mid = P(298, Ice + 0.06f, -575), Stage = P(298, Ice + 0.06f, -585.4f), W = 6, D = 2, Walls = new Rect(OX + 280, OZ - 590, 36, 36), People = 10, Tempo = 118, Smooth = true, High = 9, Colors = new[] { "#7FD0FF", "#FF8AD0", "#B0F0FF" }, Open = (day, h) => h >= 17 || h < 2 });
            Parties.Add(new PartyPlace { Name = "Kuhstall", Mid = P(150, 0.14f, -273), Stage = P(159, 0.14f, -273), W = 5, D = 2, Walls = new Rect(OX + 136, OZ - 288, 27, 30), People = 12, Tempo = 128, Smooth = false, High = 6, Colors = new[] { "#FFC23A", "#F04A6A", "#FFE2B0" }, Open = (day, h) => h >= 15 && h < 21 });
            foreach (float x in new[] { -190f, -90, 1, 39 }) { Stroll(x + 1.4f, -80, x + 1.4f, 60); Stroll(x - 1.4f, 84, x - 1.4f, 236); Stroll(x + 1.4f, 256, x + 1.4f, 430); } Stroll(-280, -9, -200, -9); Stroll(-280, 152, -200, 152); Stroll(-280, 249, -100, 249); Stroll(48, -89, 124, -89); Stroll(48, 73, 124, 73); Stroll(50, -168, 260, -168); Stroll(50, -262, 128, -262); Stroll(-180, 73, -100, 73);
        }
    }
}
