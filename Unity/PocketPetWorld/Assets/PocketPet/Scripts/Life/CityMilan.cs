using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Milan: the giant station, the cathedral with its forest of spires, the glass arcade beside it and the opera
    /// behind that, the red castle, the canals of the Navigli, and the new glass towers with trees on their balconies.
    public class Milan : EuroCity
    {
        public override string Id => "milan"; public override string Name => "Milan";
        public override Vector2 Origin => new Vector2(0, -14800);
        public override Rect Ground => Rect.MinMaxRect(-800, -800, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-560, -560, 560, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "milanese"; protected override string Grand => "noble";
        protected override (int, int) Floors(float x, float z) => z < -400 ? (3, 5) : (5, 7);
        protected override string Paving => "#77726C"; protected override string Awning => "#2F4A3A";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Plane;
        protected override float WaterY(float x, float z) => Canal;
        const float Canal = -1.6f, CanS = -467, CanN = -453;
        Material duomo, red, redTrim;

        protected override string[] UpNames => new[] { "Viale Elvezia", "Via Legnano", "Foro Buonaparte", "Via Broletto", "Via Dante", "Via Torino", "Via Manzoni", "Via Montenapoleone", "Via Vittor Pisani", "Via Turati", "Corso Venezia", "Corso Buenos Aires", "Viale Abruzzi" };
        protected override string[] AcrossNames => new[] { "Viale Sturzo", "Viale Monte Grappa", "Via Solferino", "Via Brera", "Via della Spiga", "Via Orefici", "Via Mazzini", "Via Larga", "Corso di Porta Ticinese", "Via De Amicis", "Alzaia Naviglio Grande", "Ripa di Porta Ticinese", "Viale Liguria" };

        protected override void Plan()
        {
            Up(-553, 14, -461, 9, -369, 14, -277, 9, -185, 14, -93, 9, 0, 14, 92, 14, 228, 14, 320, 9, 412, 14, 486, 9, 553, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 66, 9, -20, 14, -106, 9, -192, 14, -278, 9, -364, 14, -446, 12, -474, 12, -553, 14);
            Wet(-800, CanS, 800, CanN);
            Take(-178, -185, 85, -27); Take(-88.5f, -13, -7, 61.5f); Take(-88.5f, 70.5f, -7, 144); Take(-546, 252.5f, -376, 434); Take(235, 252.5f, 405, 434);
            District("Piazza del Duomo", -178, -185, 85, -27); District("Galleria Vittorio Emanuele II", -89, -13, -7, 62); District("Teatro alla Scala", -89, 62, -7, 144); District("Castello Sforzesco", -546, 252, -376, 434); District("Porta Nuova", 228, 248, 412, 441); District("Navigli", -800, -560, 800, -434); District("Quadrilatero della Moda", 0, -20, 228, 151); District("Brera", -369, 151, 0, 441);
            Sight("Duomo di Milano", -120, -106, 90); Sight("Galleria Vittorio Emanuele II", -48, -20, 0); Sight("Teatro alla Scala", -48, 80, 0); Sight("Castello Sforzesco", -461, 246, 0); Sight("Bosco Verticale", 320, 262, 0); Sight("Navigli", -185, -446, 90);
            Road("Via Emilia", Town.WayCountry, 7, true, 553, -556, 553, -640, 640, -720, 794, -720); Road("Viale Fulvio Testi", Town.WayCountry, 7, true, 412, 446, 412, 600, 470, 740, 470, 866); Road("Via Vigevano", Town.WayCountry, 7, true, -556, -553, -680, -553, -720, -640, -794, -640);
            Paint("#BFD3A2", -546, 380, -376, 434); Paint("#BFD3A2", 240, 340, 400, 430);
        }

        protected override IEnumerator Sights()
        {
            duomo = EuroTex.Stone("#E9DDD2", 0.8f); red = EuroTex.Brick("#9E523A"); redTrim = EuroTex.Stone("#C9A98C");
            Navigli(); yield return null; yield return Duomo(); Galleria(-88.5f, -13, -7, 61.5f, 13, 22, "noble", "#DCCDB0", "#E9DFCB"); yield return null; Scala(); yield return null; Castello(); yield return null; PortaNuova(); yield return null;
        }

        /// The third-largest church there is: five aisles of pink-white marble, 135 spires, the golden Madonna on top.
        IEnumerator Duomo()
        {
            Piazza(-178, -185, 85, -27, 12, "#8E8780", "#D9D0C0"); var s = At(-40, -106, 90); var k = K(-30, -106); var m = duomo; const float half = 30;
            // The front: a stepped gable, six great buttresses with spires, five doors.
            float Top(float u) => 44 - Mathf.Abs(u) * 0.78f; for (int i = -5; i <= 5; i++) { float a = i * 5.5f - 2.75f, b = a + 5.5f; s.Box(k, m, a, b, 0, Top(i * 5.5f), 0, 3); for (int j = 0; j < 3; j++) k.Cyl(m, s.W(a + 0.9f + j * 1.85f, Top(i * 5.5f), 0.6f), 0.3f, 2.6f, 5, false, 0.5f, 0.03f); } s.Solid(-half - 2, half + 2, -2, 3);
            foreach (float u in new[] { -30f, -19.5f, -8f, 8f, 19.5f, 30f }) { float h = Top(u) + 3; s.Box(k, m, u - 1.5f, u + 1.5f, 0, h, -2, 1.5f); for (int j = 0; j < 5; j++) { float y = 6 + j * (h - 8) / 5; s.Box(k, m, u - 1.75f, u + 1.75f, y - 0.4f, y, -2.3f, 1); if (j < 4) Town.EuroStatue(k, m, s.W(u, y, -2.3f), 2.3f, -90, j + (int)u + 40); } Spire(k, m, s.W(u, h, -0.3f), 1.1f, 4, 15, true); }
            foreach (var (u, w, h) in new[] { (0f, 5.4f, 12f), (-13.7f, 3.8f, 9f), (13.7f, 3.8f, 9f), (-24.7f, 3.4f, 8f), (24.7f, 3.4f, 8f) }) { Opening(k, s, u, 0.7f, w, h, false, m, M("#5A4A34", 0.5f), 1.1f); Town.EuroPediment(k, m, m, s.W(u - w * 0.75f, h + 1.4f, -0.6f), s.W(u + w * 0.75f, h + 1.4f, -0.6f), 2.2f, 0.8f); Opening(k, s, u, h + 4.6f, w * 0.8f, Mathf.Min(13, Top(u) - h - 8), true, m, dark, 0.7f); }
            for (int i = 0; i < 6; i++) s.Box(k, slabs, -36 + i * 0.5f, 36 - i * 0.5f, 0, 0.14f * (i + 1), -8 + i * 0.6f, 0); yield return null;
            // The body: aisles stepping up to the nave, a buttress, a window and a spire at every bay, and arches flying between them.
            const int bays = 12; const float from = 3, to = 105; float bay = (to - from) / bays; s.Box(k, m, -half, half, 0, 25, from, to); s.Box(k, m, -19.5f, 19.5f, 25, 32, from, to); s.Box(k, m, -9, 9, 32, 45, from, to); s.Solid(-half - 1.5f, half + 1.5f, from, to); var kk = K(30, -106);
            foreach (int e in new[] { -1, 1 })
            {
                var side = s.In(e * half, 0, e < 0 ? to : from, e < 0 ? 90 : -90); var up = s.In(e * 9, 0, e < 0 ? to : from, e < 0 ? 90 : -90);
                for (int i = 0; i <= bays; i++)
                {
                    float v = from + i * bay; var q = i < 6 ? k : kk; s.Box(q, m, Mathf.Min(e * half, e * (half + 1.8f)), Mathf.Max(e * half, e * (half + 1.8f)), 0, 27, v - 0.8f, v + 0.8f); Spire(q, m, s.W(e * (half + 0.6f), 27, v), 0.95f, 4, 15, true); Spire(q, m, s.W(e * 19.5f, 32, v), 0.75f, 3, 11, true); Spire(q, m, s.W(e * 9, 45, v), 0.7f, 3, 10, i % 2 == 0);
                    for (int t = 0; t < 2; t++) { Vector3 a = s.W(e * (t == 0 ? half : 19.5f), t == 0 ? 28 : 35, v), b = s.W(e * (t == 0 ? 19.5f : 9), t == 0 ? 32 : 43, v); for (int j = 0; j < 4; j++) { Vector3 F(float f) => Vector3.Lerp(a, b, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 1.4f; q.Tube(m, F(j / 4f), F((j + 1) / 4f), 0.38f, 5, false); } }
                    Town.EuroStatue(q, m, s.W(e * (half + 2), 14, v), 2.4f, e * 90 + 90, i); s.Box(q, m, Mathf.Min(e * (half + 1.4f), e * (half + 2.6f)), Mathf.Max(e * (half + 1.4f), e * (half + 2.6f)), 13.4f, 14, v - 0.6f, v + 0.6f); if (i == bays) break; float u = (i + 0.5f) * bay; Opening(q, side, u, 4, 4, 18, true, m, dark, 0.5f); side.Box(q, m, u - 0.12f, u + 0.12f, 4, 19, -0.3f, 0); Opening(q, up, u, 35.5f, 2.6f, 7, true, m, dark, 0.4f);
                    for (int j = 0; j < 4; j++) { q.Cyl(m, s.W(e * (half - 0.2f), 25, v + (j + 0.5f) * bay / 4), 0.28f, 2.6f, 5, false, 0.5f, 0.03f); q.Cyl(m, s.W(e * 8.8f, 45, v + (j + 0.5f) * bay / 4), 0.24f, 2.2f, 5, false, 0.5f, 0.03f); }
                }
                yield return null;
            }
            // The crossing: the arms, the great lantern and the spire with the golden Madonna, then the apse.
            foreach (int e in new[] { -1, 1 }) { s.Box(kk, m, Mathf.Min(e * half, e * 42), Mathf.Max(e * half, e * 42), 0, 34, 68, 88); s.Solid(Mathf.Min(e * half, e * 42), Mathf.Max(e * half, e * 42), 68, 88); var end = s.In(e * 42, 0, e < 0 ? 88 : 68, e < 0 ? 90 : -90); foreach (float u in new[] { 4f, 10f, 16f }) Opening(kk, end, u, 6, 3.6f, 22, true, m, dark, 0.6f); foreach (float v in new[] { 68f, 78f, 88f }) Spire(kk, m, s.W(e * 41, 34, v), 1, 4, 14, true); }
            var c = s.W(0, 0, 78); kk.Cyl(m, c + Vector3.up * 45, 10, 14, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + Mathf.PI / 8; Spire(kk, m, c + new Vector3(Mathf.Cos(a) * 9.6f, 57, Mathf.Sin(a) * 9.6f), 0.8f, 4, 14, true); var n = new Site(L, c + new Vector3(Mathf.Cos(a + 0.3927f), 0, Mathf.Sin(a + 0.3927f)) * 9.25f, -(a + 0.3927f) * Mathf.Rad2Deg - 90); Opening(kk, n, 0, 47, 3, 9.6f, true, m, dark, 0.4f); }
            kk.Cyl(m, c + Vector3.up * 59, 5.6f, 14, 8, false, 0.5f, 3); kk.Cyl(m, c + Vector3.up * 73, 3.4f, 1, 8); kk.Cyl(m, c + Vector3.up * 74, 2.2f, 26, 8, false, 0.5f, 0.6f); for (int i = 0; i < 6; i++) kk.Cyl(m, c + Vector3.up * (76 + i * 4), 2.4f - i * 0.28f, 0.4f, 8); Town.EuroStatue(kk, gold, c + Vector3.up * 100, 4.4f, -90, 0);
            kk.Cyl(m, s.W(0, 0, to), 19, 34, 10); s.Solid(-17, 17, to, to + 12); s.Solid(-10, 10, to, to + 18); for (int i = 1; i < 6; i++) { float a = i * Mathf.PI / 6 - Mathf.PI / 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Spire(kk, m, s.W(0, 34, to) + d * 18.2f, 0.95f, 4, 14, true); if (i < 5) { float b = a + Mathf.PI / 12; var n = new Site(L, s.W(0, 0, to) + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 18.2f, -b * Mathf.Rad2Deg - 90); Opening(kk, n, 0, 6, 5, 23, true, m, dark, 0.5f); } } yield return null;
            // The square: the king on his horse, palms, trams' old lamps, pigeons' favorite steps.
            var bronze = M("#4B5B4E", 0.5f); var kp = K(-150, -106); kp.Block(pale, P(-150, 0, -106), new Vector3(9, 0.8f, 9)); kp.Block(marble, P(-150, 0.8f, -106), new Vector3(4, 6, 7)); Rider(kp, P(-150, 6.8f, -106), 90, bronze); Solid(-154.5f, -110.5f, -145.5f, -101.5f);
            foreach (float z in new[] { -172f, -40f }) { Lamps(-168, z, -56, z, 6); Benches(-160, z + (z < -100 ? 4 : -4), -70, z + (z < -100 ? 4 : -4), 5, 0); } Cafes(-120, -34, -60, -34, 8); Trees(Town.EuroPlant.Umbrella, 7, -172, -150, -172, -138, -172, -74, -172, -62); Stroll(-170, -60, 70, -60); Stroll(-170, -150, 70, -150); Stroll(-66, -178, -66, -34); Stroll(-100, -34, -100, -178); Someone(-58, 0.02f, -92, 90); Someone(-58.6f, 0.02f, -90, 120);
        }

        void Rider(Kit k, Vector3 at, float yaw, Material m)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z) * 1.35f; foreach (var (x, z) in new[] { (-0.4f, 1.1f), (0.4f, 1.3f), (-0.4f, -1.2f), (0.4f, -1) }) k.Tube(m, A(x, 0, z), A(x * 0.8f, 1.5f, z * 0.85f), 0.18f, 7, true, 0.27f);
            k.Tube(m, A(0, 1.75f, -1.3f), A(0, 1.8f, 1.2f), 0.78f, 12); k.Tube(m, A(0, 1.9f, 1.2f), A(0, 3, 2), 0.56f, 9, true, 0.32f); k.Tube(m, A(0, 3, 1.85f), A(0, 2.65f, 2.7f), 0.32f, 8, true, 0.2f); k.Tube(m, A(0, 1.9f, -1.3f), A(0, 0.7f, -1.9f), 0.2f, 6, true, 0.07f); Town.EuroStatue(k, m, A(0, 1.7f, 0), 3.5f, yaw, 0);
        }

        void Scala()
        {
            Piazza(-88.5f, 70.5f, -7, 144, 11, "#857F77"); var s = At(-48, 104, 0); var k = K(-48, 120); var wall = EuroTex.Stucco("#E8D9B4"); var trim = EuroTex.Stone("#EDE4D0"); s.Box(k, wall, -34, 34, 0, 17, 0, 36); s.Box(k, wall, -20, 20, 17, 23, 4, 34); s.Solid(-34, 34, 0, 36); s.Box(k, trim, -13, 13, 0, 7, -5, 0); s.Solid(-13, -11.6f, -5, 0); s.Solid(11.6f, 13, -5, 0); s.Solid(-13, 13, -1.2f, 0); s.Solid(-5.6f, -3.6f, -5, -3.6f); s.Solid(3.6f, 5.6f, -5, -3.6f);
            Town.EuroArches(k, trim, s.W(-13, 0, -5.02f), s.W(13, 0, -5.02f), 7, 3, 0.62f, 3.2f, 1, 0.9f, dark, trim); Town.EuroLedge(k, trim, s.W(-13, 7, -5), s.W(13, 7, -5), 0.6f, 0.5f); Town.EuroBalusters(k, trim, s.W(-13, 7.6f, -4.8f), s.W(13, 7.6f, -4.8f), 1);
            for (int i = 0; i < 11; i++) { float u = -30 + i * 6; Opening(k, s, u, 8.8f, 2.4f, 5, false, trim, dark, 0.3f); if (Mathf.Abs(u) > 13) Opening(k, s, u, 1, 2.4f, 4.6f, false, trim, dark, 0.3f); if (Mathf.Abs(u) < 14) foreach (int e in new[] { -1, 1 }) s.Box(k, trim, u + e * 2.3f - 0.35f, u + e * 2.3f + 0.35f, 7.6f, 15.4f, -0.5f, 0); }
            Town.EuroLedge(k, trim, s.W(-34, 16.2f, 0), s.W(34, 16.2f, 0), 1.2f, 0.9f); Town.EuroPediment(k, trim, roof, s.W(-12, 17.4f, 0), s.W(12, 17.4f, 0), 3.6f, 4); k.Hip(roof, s.W(0, 23, 19), 40, 30, 5, 0); foreach (float u in new[] { -11f, 11f }) k.Dome(gold, s.W(u, 8.9f, -4.8f), 0.4f, 0.5f, 8, 3); Letters(s.W(0, 15.2f, -0.35f), 180, "TEATRO ALLA SCALA", "#8A6A3A", 14, 0.9f);
            k.Cyl(marble, P(-48, 0, 86), 3.4f, 0.6f, 24); k.Block(marble, P(-48, 0.6f, 86), new Vector3(2.6f, 3.4f, 2.6f)); Town.EuroStatue(k, marble, P(-48, 4, 86), 3.6f, 180, 2); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.785f; Town.EuroStatue(k, marble, P(-48 + Mathf.Cos(a) * 2.6f, 0.6f, 86 + Mathf.Sin(a) * 2.6f), 1.9f, i * 90, i); } Solid(-51.4f, 82.6f, -44.6f, 89.4f);
            Trees(Town.EuroPlant.Plane, 8, -80, 78, -80, 92, -16, 78, -16, 92); Benches(-66, 76, -66, 94, 2, 90); Benches(-30, 76, -30, 94, 2, 90); Lamps(-84, 74, -12, 74, 4); Stroll(-84, 98.5f, -12, 98.5f);
        }

        void Castello()
        {
            Piazza(-546, 252.5f, -376, 282, 12, "#8F7E6A"); const float x0 = -528, x1 = -394, z0 = 290, z1 = 392; K(-461, 340).Ground(gravel, L.R(x0, z0, x1, z1), 0.02f, 0.3f); K(-461, 414).Ground(lawn, L.R(-546, z1, -376, 434), 0.018f, 0.1f); foreach (var (a, b) in new[] { (-546f, x0), (x1, -376f) }) K((a + b) / 2, 340).Ground(lawn, L.R(a, 282, b, z1), 0.018f, 0.1f);
            Curtain(red, redTrim, x0, z0, x1, z0, 15, 5, 7, true); Curtain(red, redTrim, x0, z1, x1, z1, 15, 5, 7, true); Curtain(red, redTrim, x0, z0, x0, z1, 15, 5, 0, true); Curtain(red, redTrim, x1, z0, x1, z1, 15, 5, 0, true); Tower(redTrim, red, x0, z0, 9, 27); Tower(redTrim, red, x1, z0, 9, 27);
            foreach (float x in new[] { x0, x1 }) { var t = At(x, z1, 0); var k = K(x, z1); t.Box(k, red, -8, 8, 0, 26, -8, 8); t.Solid(-8, 8, -8, 8); t.Box(k, redTrim, -9, 9, 23, 24, -9, 9); t.Box(k, red, -9, 9, 24, 28, -9, 9); foreach (var (a, b) in new[] { ((-9f, -9f), (9f, -9f)), ((9f, -9f), (9f, 9f)), ((9f, 9f), (-9f, 9f)), ((-9f, 9f), (-9f, -9f)) }) Merlons(k, red, t.W(a.Item1, 28, a.Item2), t.W(b.Item1, 28, b.Item2), true); k.Hip(roof, t.W(0, 29.8f, 0), 14, 14, 6, 0); }
            // The Filarete tower over the gate, stage on stage.
            var f = At(-461, z0, 0); var kf = K(-461, z0); foreach (int e in new[] { -1, 1 }) { f.Box(kf, red, e < 0 ? -9 : 3.5f, e < 0 ? -3.5f : 9, 0, 15, -5, 5); f.Solid(e < 0 ? -9 : 3.5f, e < 0 ? -3.5f : 9, -5, 5); } f.Box(kf, red, -9, 9, 7.5f, 32, -5, 5); f.Box(kf, redTrim, -9.8f, 9.8f, 31, 32, -5.8f, 5.8f); f.Box(kf, red, -9.6f, 9.6f, 32, 35, -5.6f, 5.6f); foreach (int e in new[] { -1, 1 }) Merlons(kf, red, f.W(-9.6f, 35, e * 5.4f), f.W(9.6f, 35, e * 5.4f), true); f.Box(kf, red, -5.5f, 5.5f, 35, 47, -4, 4); f.Box(kf, redTrim, -6.2f, 6.2f, 47, 48, -4.7f, 4.7f); foreach (int e in new[] { -1, 1 }) Merlons(kf, red, f.W(-6.2f, 48, e * 4.4f), f.W(6.2f, 48, e * 4.4f), true); f.Box(kf, red, -3, 3, 48, 56, -3, 3); kf.Dome(lead, f.W(0, 56, 0), 3.6f, 3.4f, 12, 5); kf.Cyl(redTrim, f.W(0, 59, 0), 1, 2.6f, 8); kf.Cyl(lead, f.W(0, 61.6f, 0), 1.2f, 3, 8, false, 0.5f, 0.05f);
            kf.Tube(white, f.W(0, 40, -4), f.W(0, 40, -4.2f), 2.6f, 28); kf.Tube(gold, f.W(0, 40, -4.22f), f.W(0, 40, -4.26f), 0.5f, 14); kf.Tube(dark, f.W(0, 40, -4.3f), f.W(0, 42, -4.3f), 0.09f, 5); kf.Tube(dark, f.W(0, 40, -4.3f), f.W(1.2f, 40.6f, -4.3f), 0.09f, 5); foreach (float y in new[] { 17f, 24f }) foreach (float u in new[] { -5f, 0f, 5f }) Opening(kf, new Site(L, f.W(0, 0, -5), 0), u, y, 1.8f, 4, true, redTrim, dark, 0.3f);
            Fountain(-461, 266, 8, 0); foreach (var (x, z) in new[] { (-500f, 318f), (-422f, 318f), (-500f, 366f), (-422f, 366f) }) { Trees(Town.EuroPlant.Linden, 9, x, z); Town.EuroBenchAt(L, P(x + 2.6f, z), 90, false); } K(-500, 342).Ground(lawn, L.R(-514, 306, -472, 378), 0.03f, 0.1f); K(-422, 342).Ground(lawn, L.R(-450, 306, -408, 378), 0.03f, 0.1f);
            Trees(Town.EuroPlant.Plane, 11, -538, 404, -520, 424, -500, 408, -482, 426, -440, 426, -424, 406, -404, 424, -386, 406, -540, 300, -540, 330, -540, 360, -382, 300, -382, 330, -382, 360); Lamps(-520, 262, -400, 262, 6); Lamps(-461, 300, -461, 384, 4); Stroll(-463, 254, -463, 432); Stroll(-520, 300, -400, 300); Stroll(-538, 270, -384, 270);
        }

        /// The Bosco Verticale (two towers planted like a wood), the curved glass one with its needle, and the round piazza.
        void PortaNuova()
        {
            Piazza(235, 252.5f, 405, 434, 17, "#9A9894", "#C9C6BE"); K(320, 392).Ground(lawn, L.R(246, 352, 330, 428), 0.026f, 0.1f); var concrete = M("#4B4E52", 0.3f); var slab = M("#E6E5E1", 0.3f); var leaf = Surf.Get("leaves", "#567A3E") ?? M("#567A3E", 0.05f); var leaf2 = Surf.Get("leaves", "#7A8F42") ?? M("#7A8F42", 0.05f); var r = new System.Random(27);
            foreach (var (x, z, w, d, floors) in new[] { (262f, 330f, 24f, 20f, 26), (300f, 326f, 22f, 20f, 19) })
            {
                var k = K(x, z); float h = floors * 3.5f + 5; B(k, concrete, x - w / 2, x + w / 2, 0, h, z - d / 2, z + d / 2); Solid(x - w / 2, z - d / 2, x + w / 2, z + d / 2);
                for (int i = 0; i < floors; i++)
                {
                    float y = 5 + i * 3.5f; B(k, glass, x - w / 2 - 0.05f, x + w / 2 + 0.05f, y + 0.5f, y + 2.8f, z - d / 2 - 0.05f, z + d / 2 + 0.05f);
                    for (int e = 0; e < 4; e++)
                    {
                        bool alongX = e < 2; int sgn = e % 2 == 0 ? -1 : 1; float len = alongX ? w : d, a = (float)r.NextDouble() * len * 0.45f - len / 2, b = a + len * (0.4f + (float)r.NextDouble() * 0.25f), outw = 2.6f; float bx0, bx1, bz0, bz1; if (alongX) { bx0 = x + a; bx1 = x + b; bz0 = sgn < 0 ? z - d / 2 - outw : z + d / 2; bz1 = bz0 + outw; } else { bz0 = z + a; bz1 = z + b; bx0 = sgn < 0 ? x - w / 2 - outw : x + w / 2; bx1 = bx0 + outw; }
                        B(k, slab, bx0, bx1, y - 0.25f, y, bz0, bz1); if (alongX) B(k, slab, bx0, bx1, y, y + 0.9f, sgn < 0 ? bz0 : bz1 - 0.15f, sgn < 0 ? bz0 + 0.15f : bz1); else B(k, slab, sgn < 0 ? bx0 : bx1 - 0.15f, sgn < 0 ? bx0 + 0.15f : bx1, y, y + 0.9f, bz0, bz1);
                        int n = 2 + r.Next(2); for (int t = 0; t < n; t++) { float f = (t + 0.5f) / n; float px = alongX ? Mathf.Lerp(bx0, bx1, f) : sgn < 0 ? bx0 + 0.7f : bx1 - 0.7f, pz = alongX ? (sgn < 0 ? bz0 + 0.7f : bz1 - 0.7f) : Mathf.Lerp(bz0, bz1, f); float rr = 0.9f + (float)r.NextDouble() * 0.9f; var m = r.Next(3) == 0 ? leaf2 : leaf; k.Cyl(M("#6A5240", 0.1f), P(px, y, pz), 0.07f, 1.6f, 5, false); k.Dome(m, P(px, y + 1.6f, pz), rr, rr * 1.3f, 7, 3); k.Dome(m, P(px, y + 1.6f, pz), rr, -rr * 0.6f, 7, 2); }
                    }
                }
                B(k, slab, x - w / 2 - 0.6f, x + w / 2 + 0.6f, h, h + 0.8f, z - d / 2 - 0.6f, z + d / 2 + 0.6f); B(k, slab, x - w / 2 - 0.4f, x + w / 2 + 0.4f, 0, 0.5f, z - d / 2 - 0.4f, z + d / 2 + 0.4f);
            }
            // The tall one: a glass crescent, stepped back as it climbs, with a white needle to 210 m.
            { var k = K(370, 390); var at = P(370, 0, 390); const int n = 18; for (int i = 0; i < 38; i++) { float y = i * 4, rad = 21 - Mathf.Max(0, i - 24) * 0.45f; k.Cyl(glass, at + Vector3.up * (y + 0.5f), rad, 3.5f, n, false, 0.3f); k.Cyl(slab, at + Vector3.up * y, rad + 0.35f, 0.5f, n); } k.Cyl(steel, at + Vector3.up * 152, 15, 0.6f, n); k.Cyl(slab, at + Vector3.up * 152, 3.4f, 20, 10, false, 0.5f, 1.8f); k.Cyl(white, at + Vector3.up * 172, 1.8f, 40, 8, false, 0.5f, 0.12f); for (int i = 0; i < 16; i++) { float a = i * 0.42f, y = 152 + i * 2.4f; k.Tube(steel, at + new Vector3(Mathf.Cos(a) * (9 - i * 0.5f), y, Mathf.Sin(a) * (9 - i * 0.5f)), at + new Vector3(Mathf.Cos(a + 0.42f) * (8.5f - i * 0.5f), y + 2.4f, Mathf.Sin(a + 0.42f) * (8.5f - i * 0.5f)), 0.2f, 5, false); } Solid(355, 375, 385, 405); Solid(349, 382, 391, 398); Solid(362, 369, 378, 411); }
            { var k = K(364, 300); k.Cyl(slabs, P(364, 0, 300), 26, 0.12f, 40); k.Disc(water, P(364, 0.14f, 300), 14, 32, 0.2f); k.Ring(steel, P(364, 0, 300), 14.2f, 0.4f, 32); var foam = M("#E6F1F4", 0.8f); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Cyl(foam, P(364 + Mathf.Cos(a) * 11, 0.14f, 300 + Mathf.Sin(a) * 11), 0.05f, 1.6f + i % 3 * 0.5f, 5, false, 0.5f, 0.02f); } Solid(354, 290, 374, 310); Solid(350, 295, 378, 305); Solid(359, 286, 369, 314); }
            for (int i = 0; i < 5; i++) { float a = i * 1.256f + 0.4f; Town.EuroBenchAt(L, P(364 + Mathf.Cos(a) * 20, 300 + Mathf.Sin(a) * 20), -a * Mathf.Rad2Deg + 90, false); } Trees(Town.EuroPlant.Birch, 9, 252, 362, 262, 380, 276, 366, 290, 384, 304, 364, 318, 382, 256, 402, 272, 414, 290, 404, 308, 418, 324, 404); House(242, 262, 330, 290, "milanese", 6, 901, 15); Lamps(342, 260, 342, 344, 5); Lamps(246, 300, 330, 300, 4); Cafes(334, 262, 334, 286, 3, "#E6E5E1"); Stroll(338, 254, 338, 430); Stroll(240, 298, 336, 298); Stroll(240, 346, 340, 346);
        }

        /// The canals: brick quays, iron bridges, boats that are bars, tables along the water.
        void Navigli()
        {
            var b = new List<Rect>(); foreach (var (x, w) in new[] { (-553f, 14f), (-461f, 9f), (-369f, 14f), (-277f, 9f), (-185f, 14f), (-93f, 9f), (0f, 14f), (92f, 14f), (228f, 14f), (320f, 9f), (412f, 14f), (553f, 14f) }) b.Add(Bridge(null, x, w, CanS, CanN, Canal, 1, "#A8674C")); River(-800, 800, CanS, CanN, Canal, b, false);
            string[] hulls = { "#2F5F7A", "#7A3A2A", "#3E5E45", "#C9A24A" }; for (int i = 0; i < 8; i++) { float x = -415 + i * 92 + (i > 4 ? 46 : 0), z = i % 2 == 0 ? -464.6f : -455.4f; int n = i; Town.EuroThing(L, P(x, Canal + 0.2f, z), 9, 4, (kk, p) => { var q = Quaternion.Euler(0, 90, 0); Town.EuroHull(kk, p, q, M(hulls[n % 4]), wood, 15, 3.4f, 1, 0.3f, 0.2f, 0.5f); kk.Block(M("#EFE6D2"), p + Vector3.up * 0.9f, new Vector3(9, 1.9f, 2.4f)); kk.Block(M(hulls[(n + 1) % 4]), p + Vector3.up * 2.8f, new Vector3(9.8f, 0.14f, 3)); for (int w = 0; w < 5; w++) foreach (int e in new[] { -1, 1 }) kk.Box(warm, p + new Vector3(-3.4f + w * 1.7f, 1.95f, e * 1.21f), new Vector3(1.1f, 0.8f, 0.04f)); }); }
            for (float x = -540; x < 540; x += 23) { bool near = b.Exists(r => x > r.xMin - 4 && x < r.xMax + 4); if (near) continue; int i = Mathf.RoundToInt(x / 23) & 3; if (i == 0) Cafes(x, -450.2f, x + 4, -450.2f, 2); else if (i == 2) Cafes(x, -469.8f, x + 4, -469.8f, 2, "#B8455A"); else Town.EuroLamp(L, P(x, -451.8f), 0, 90); }
            Stroll(-540, -441.6f, 540, -441.6f); Stroll(-540, -478.4f, 540, -478.4f); Stroll(-448, -447, 80, -447);
        }

        /// The station: a mountain of stone with winged horses, and the great steel vault behind it.
        protected override Material HallWall => EuroTex.Stone("#CFC8BA"); protected override Material HallTrim => EuroTex.Stone("#E2DCCE"); protected override float HallHigh => 24; protected override int ShedKind => 1;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var t = HallTrim; Town.EuroLedge(k, t, P(x0, 9, z), P(x1, 9, z), 1, 0.9f); Windows(k, x0, x1, z, 14, 11.6f, H - 3.4f, 4); for (int i = 0; i <= 14; i++) { float x = x0 + i * 8; B(k, t, x - 0.9f, x + 0.9f, 10, H - 1.4f, z - 0.8f, z); B(k, t, x - 1.1f, x + 1.1f, 0, 1.4f, z - 0.5f, z); } Town.EuroLedge(k, t, P(x0, H - 1.4f, z), P(x1, H - 1.4f, z), 1.8f, 1.8f);
            foreach (var (a, b, y) in new[] { (x0, x0 + 26, H + 7), (x1 - 26, x1, H + 7), (SX - 19, SX + 19, H + 11) }) { B(k, HallWall, a, b, H + 0.4f, y, z, z + 12); Town.EuroLedge(k, t, P(a, y - 1, z), P(b, y - 1, z), 1.4f, 1); Rider(k, P(a + 4, y + 0.4f, z + 5), 180, t); Rider(k, P(b - 4, y + 0.4f, z + 5), 180, t); for (int i = 0; i < 3; i++) k.Tube(t, P(Mathf.Lerp(a, b, (i + 1) / 4f), H + 4, z), P(Mathf.Lerp(a, b, (i + 1) / 4f), H + 4, z - 0.5f), 1.6f, 20); }
            for (int i = 0; i < 6; i++) { float x = SX - 40 + i * 16; Town.EuroStatue(k, t, P(x, H + (Mathf.Abs(x - SX) < 19 ? 11 : Mathf.Abs(x - SX) > 30 ? 7 : 0.4f), z + 1.6f), 3.6f, 180, i); } Letters(P(SX, H + 7.6f, z - 0.56f), 180, "STAZIONE CENTRALE", "#5A5248", 30, 1.8f); k.Tube(white, P(SX, H + 3.6f, z - 0.2f), P(SX, H + 3.6f, z - 0.6f), 1.9f, 28); k.Tube(dark, P(SX, H + 3.6f, z - 0.66f), P(SX, H + 5.1f, z - 0.66f), 0.08f, 5); k.Tube(dark, P(SX, H + 3.6f, z - 0.66f), P(SX + 0.9f, H + 3.1f, z - 0.66f), 0.08f, 5);
        }

        protected override void Spots()
        {
            Counter("espresso", -100, -20, "CAFFÈ CAMPARINO", "#F6EBD2", "#8E2A2A"); Counter("pizza", -190, -170, "PANZEROTTI LUINI", "#F6EBD2", "#2E5B3A"); Counter("spritz", -150, -440, "BAR NAVIGLIO", "#FFFFFF", "#C9643A"); Counter("gelato", -230, -480, "GELATERIA DELLA DARSENA", "#FFFFFF", "#B8455A"); Counter("espresso", 60, 60, "PASTICCERIA COVA", "#F6EBD2", "#1F4E3C"); Counter("spritz", -310, 160, "BAR BRERA", "#FFFFFF", "#2F4A3A"); Counter("pizza", 236, 160, "PIZZERIA CENTRALE", "#F6EBD2", "#8E3A32");
            Doors["home7"] = FrontDoor(44, 146, Aurelia.HomeNames[7], "#FFFFFF", "#3B2A1E", true); Stroll(-540, -14, 540, -14); Stroll(-540, 156.5f, 540, 156.5f); Stroll(5, -540, 5, 430); Stroll(97, -540, 97, 150); Stroll(-180, -430, -180, -196); Stroll(-180, -14, -180, 430);
        }
    }
}
