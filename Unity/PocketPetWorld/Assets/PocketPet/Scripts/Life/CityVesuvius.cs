using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Pompeii and the mountain that buried it, half an hour from Naples on the little gray train: the town with its basilica, the dug-up
    /// city (CityPompeii.cs), and Vesuvius itself. A road winds up it one and a quarter times to the lot, and from there you walk: round
    /// the cone to the rim, all the way round the rim, and down into the crater if nobody is looking. What smokes, shakes and glows is in LifeVesuvius.cs.
    public partial class Vesuvius : EastCity
    {
        public override string Id => "vesuvius"; public override string Name => "Pompeii";
        public const float OX = -26400, OZ = -51600; public override Vector2 Origin => new Vector2(OX, OZ);
        public override Rect Ground => Rect.MinMaxRect(-1600, -800, 600, 872);
        protected override Rect City => Rect.MinMaxRect(-240, -40, 240, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "neapolitan"; protected override string Grand => "roman";
        protected override (int, int) Floors(float x, float z) => (3, 4);
        protected override string Paving => "#6A655F"; protected override string Grass => "#8E9A55"; protected override string Awning => "#8E3A32";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Umbrella; protected override Town.EuroPlant YardTree => Town.EuroPlant.Lemon;
        protected override string[] UpNames => new[] { "Via Lepanto", "Via Sacra", "Via Roma", "Via Piave", "Viale Mazzini" };
        protected override string[] AcrossNames => new[] { "Via Plinio", "Via Colle San Bartolomeo", "Piazza Bartolo Longo", "Via Carlo Alberto", "Via Aldo Moro", "Via Nolana" };
        protected override string[] Posters => new[] { "NAPOLI", "POMPEI SCAVI", "VESUVIO", "SORRENTO", "ERCOLANO", "ROMA", "CAPRI", "SALERNO" };

        /// The mountain: its middle, where it starts, the rim, and how high the rim stands.
        public const float CX = -900, CZ = 232, R0 = 600, Rim = 96, Top = 300, Lot = 205, Bottom = 236;
        public static Vector3 V3(float x, float y, float z) => new Vector3(OX + x, y, OZ + z);
        /// Where it breathes: steam rises out of the crater floor and its walls.
        public static readonly List<(Vector3 at, float size)> Vents = new List<(Vector3, float)>();
        static float Cone(float r) => r >= R0 ? 0 : Top * Mathf.Pow(1 - (r - Rim) / (R0 - Rim), 1.55f);
        static float Out(float h) => Rim + (1 - Mathf.Pow(h / Top, 1 / 1.55f)) * (R0 - Rim);
        static float Far2(float x, float z) => new Vector2(x - CX, z - CZ).magnitude;
        static float Noise(float x, float z) => Mathf.Sin(x * 0.013f + z * 0.006f) * 0.5f + Mathf.Sin(x * 0.027f - z * 0.019f + 1) * 0.3f + Mathf.Sin(z * 0.041f + x * 0.007f) * 0.2f;
        static readonly Rect Scavi = Rect.MinMaxRect(-700, -776, 190, -396);
        static readonly Rect LotR = Rect.MinMaxRect(-952, 6, -876, 44), Cellar = Rect.MinMaxRect(-330, -140, -250, -84), Watch = Rect.MinMaxRect(-742, -262, -690, -214), HomeR = Rect.MinMaxRect(300, 30, 372, 92);

        protected override float Hills(float x, float z)
        {
            float r = Far2(x, z); if (r < R0 + 60)
            {
                float a = Mathf.Atan2(z - CZ, x - CX), rough = Mathf.Sin(a * 7 + 1) * 0.5f + Mathf.Sin(a * 17) * 0.3f + Mathf.Sin(a * 31 + 2) * 0.2f;
                if (r < Rim - 10) { float t = Soft(Rim - 12, 36, r + rough * 5); return Mathf.Lerp(Top, Bottom + Noise(x * 5, z * 5) * 1.6f, t); }
                if (r < Rim + 10) return Top; float h = Cone(r); return Mathf.Max(0, h + rough * 9 * Soft(Rim + 10, 220, r) * Soft(R0, 380, r) + 3 * Noise(x, z) * Soft(R0, R0 - 90, r));
            }
            float calm = Mathf.Min(Soft(6, 90, Off(City, x, z)), Soft(6, 70, Off(Scavi, x, z))) * Soft(R0 + 60, R0 + 160, r); return (5 + 5 * Noise(x * 0.8f, z * 0.8f)) * calm;
        }
        protected override Material Cover(float x, float z, float slope)
        {
            float r = Far2(x, z); if (r < 40) return sulfur; if (r < Rim - 12) return slope > 0.75f ? scoria : cinder; if (r < 230) return slope > 1.1f ? scoria : cinder; if (r < 330) return slope > 1.05f ? scoria : Noise(x * 4, z * 4) > 0.1f ? cinder : scrub; if (slope > 1.1f) return rock; return r < R0 ? scrub : grass;
        }
        protected override Material FarGround(float x, float z) => Far2(x, z) < 330 ? cinder : grass;

        Material cinder, scoria, sulfur, scrub, lava, tuff, tuffD, redF, yellowW, blackF, plasterF, mosaicB, mosaicW, opus; Abroad.Way climb, trail, rimWay;

        protected override void Plan()
        {
            HillsBegin(); IberBegin(); Vents.Clear(); built.Clear(); cinder = Surf.Get("gravel", "#6E5F58", 1, true) ?? M("#6E5F58", 0.03f); scoria = Surf.Get("rock", "#7A4E42") ?? M("#7A4E42", 0.03f); sulfur = Surf.Get("gravel", "#A89A78", 1, true) ?? M("#A89A78", 0.03f); scrub = Surf.Get("grass", "#7E8248", 1, true) ?? grass; rock = Surf.Get("rock", "#6B5F58") ?? rock;
            lava = Surf.Get("cobble", "#5C5956", 1) ?? cobble; tuff = EuroTex.Stone("#C4AC82", 0.8f); tuffD = EuroTex.Stone("#8E7E68", 0.9f); opus = EuroTex.Brick("#B0704E"); redF = Surf.Get("stucco", "#9C2A20", 1) ?? M("#9C2A20", 0.1f); yellowW = Surf.Get("stucco", "#D8A23C", 1) ?? M("#D8A23C", 0.1f); blackF = Surf.Get("stucco", "#2A2220", 1) ?? dark; plasterF = Surf.Get("stucco", "#E2D3B6", 1) ?? pale; mosaicW = Surf.Get("marble", "#E9E2D2", 1) ?? marble; mosaicB = M("#2C2A2A", 0.25f);
            lime = EuroTex.Stone("#E0D4BC", 1.1f); limeD = EuroTex.Stone("#B8A98C", 1.1f); lioz = lime; granite = limeD; asph = asphalt; telha = tileR; pretaP = lava;
            Up(-233, 14, -130, 9, -24, 14, 92, 14, 233, 14); Across(-33, 14, 58, 9, 151, 14, 248, 9, 344, 9, 441, 14); Take(-226, 158, -31, 243.5f); Take(-226, 62.5f, -134.5f, 144);
            Level(LotR.xMin, LotR.yMin, LotR.xMax, LotR.yMax, Lot); Level(Cellar.xMin, Cellar.yMin, Cellar.xMax, Cellar.yMax, 3); Level(Watch.xMin, Watch.yMin, Watch.xMax, Watch.yMax, 52); Level(HomeR.xMin, HomeR.yMin, HomeR.xMax, HomeR.yMax, 6); Level(48, -298, 118, -242, 0);
            // The road up: always the same climb, so it turns tighter the higher it gets.
            var p = new List<float> { -236, 151, -270, 146, -298, 134 }; float a = -10 * Mathf.Deg2Rad, h = 0, r = R0; const float Step = 6; int n = 0;
            List<float> Wind(float grade, float to, int every) { var q = new List<float>(); n = 0; while (h < to) { if (n++ % every == 0) { q.Add(CX + Mathf.Cos(a) * r); q.Add(CZ + Mathf.Sin(a) * r); } h += grade * Step; float r1 = Out(Mathf.Min(h, Top)), d = r - r1; a -= Mathf.Sqrt(Mathf.Max(0, Step * Step - d * d)) / r; r = r1; } q.Add(CX + Mathf.Cos(a) * r); q.Add(CZ + Mathf.Sin(a) * r); return q; }
            p.AddRange(Wind(0.08f, Lot, 5)); climb = Road("Strada del Vesuvio", Town.WayCountry, 8, true, p.ToArray()); Graded(climb, s => { var q = climb.At(s, out _) - Origin; return Mathf.Min(Lot, Cone(Far2(q.x, q.y))); });
            h = Lot; trail = Road("Gran Cono", Town.WayGravel, 3.4f, false, Wind(0.2f, Top - 0.5f, 4).ToArray()); Graded(trail, s => { var q = trail.At(s, out _) - Origin; return Mathf.Min(Top, Cone(Far2(q.x, q.y))); });
            var ring = new List<float>(); for (int i = 0; i <= 36; i++) { float b = a - i * Mathf.PI / 18; ring.Add(CX + Mathf.Cos(b) * (Rim + 1)); ring.Add(CZ + Mathf.Sin(b) * (Rim + 1)); } rimWay = Road("Il Cratere", Town.WayGravel, 3.4f, false, ring.ToArray()); Graded(rimWay, s => Top);
            Graded(Road("Via Plinio", Town.WayCountry, 8, true, -24, -44, -24, -250, -24, -388, -120, -392, -400, -392, -640, -392, -712, -420, -712, -560, -712, -700), 0, 0);
            Graded(Road("Via Masseria", Town.WayCountry, 6, false, 236, 58, 290, 52, 336, 20, 430, 10, 500, -80, 470, -230, 330, -320, 120, -340, -20, -330), s => 3 * Soft(0, 60, s) * Soft(0, 200, 1200 - s));
            Graded(Road("Via della Cantina", Town.WayCountry, 6, false, -24, -112, -120, -112, -246, -112), s => 3 * Soft(60, 190, s));
            District("The dug-up city", Scavi.xMin, Scavi.yMin, Scavi.xMax, Scavi.yMax); District("The Forum", -540, -610, -440, -470); District("The Amphitheatre", 20, -740, 150, -600); District("Vesuvius", CX - R0, CZ - R0, CX + R0, CZ + R0); District("The crater", CX - Rim, CZ - Rim, CX + Rim, CZ + Rim); District("Piazza Bartolo Longo", -226, 62, -31, 243);
            Sight("The rim of Vesuvius", CX, CZ - Rim - 1, 0); Sight("The end of the road", -912, 12, 0); Sight("The observatory", -716, -266, 0); Sight("The gate to the dug-up city", -24, -384, 180); Sight("The Forum", -490, -606, 0); Sight("The Amphitheatre", 20, -676, 90); Sight("The Great Theatre", -300, -716, 0); Sight("The House of the Faun", -386, -484, 180); Sight("The Villa of the Mysteries", -650, -400, 180); Sight("The Street of Plenty", -60, -590, 270); Sight("The basilica", -128, 152, 0); Sight("The wine cellar", -290, -144, 0);
            Paint("#8E6E60", CX - 330, CZ - 330, CX + 330, CZ + 330, 1); Paint("#6E4A40", CX - 84, CZ - 84, CX + 84, CZ + 84, 2); Paint("#E4D3B0", Scavi.xMin + 30, Scavi.yMin + 20, Scavi.xMax, -408, 1); Paint("#A9C48A", 260, -320, 590, 400, 0);
        }

        protected override IEnumerator Sights()
        {
            Basilica(); yield return null; yield return Crater(); CarPark(); yield return null; Observatory(); yield return null; CellarDoor(); yield return null; Country(); yield return null; yield return Scavi1(); LavaBed();
            yield return GuardRails(climb, 1.1f, steel, 30, true, 3); yield return null;
            Beyond("Bay and hills", 1500, 125, (x, z) => { float sea = Mathf.Max(Soft(-700, -1000, z) * Soft(500, 100, x), Soft(-1700, -2000, x)); float land = 30 + 40 * Noise(x * 0.4f, z * 0.4f) + 240 * Soft(300, 1300, x) * Soft(200, -900, z) * (0.8f + 0.3f * Noise(x, z)); return Mathf.Lerp(land, -6, sea); }, (x, z, y, slope) => y < -2.6f ? sea2 : slope > 0.5f ? rock : y > 130 ? scrub : grass);
        }
        Material sea2 => sea ??= EuroTex.Water("#2F7390"); Material sea;

        // ---------- The mountain ----------

        /// A rope round the hole, signs that say no, and down there stones the size of cars and ground that hisses.
        IEnumerator Crater()
        {
            const int N = 120; Vector3 R(float a, float r) { float x = CX + Mathf.Cos(a) * r, z = CZ + Mathf.Sin(a) * r; return G(x, z); } float gate = trail.P.Count > 0 ? Mathf.Atan2(trail.P[trail.P.Count - 1].y - OZ - CZ, trail.P[trail.P.Count - 1].x - OX - CX) : 0;
            foreach (float r in new[] { Rim - 3.4f, Rim + 5.4f }) for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N, b = a + Mathf.PI * 2 / N; bool inside = r < Rim; if (!inside && Mathf.Abs(Mathf.DeltaAngle((a + b) / 2 * Mathf.Rad2Deg, gate * Mathf.Rad2Deg)) < 9) continue; var p = R(a, r); var q = R(b, r); var k = K(p.x - OX, p.z - OZ);
                k.Tube(wood, p - Vector3.up * 0.3f, p + Vector3.up * 1.15f, 0.07f, 6); foreach (float y in new[] { 0.55f, 1 }) k.Tube(M("#C9B58A", 0.05f), p + Vector3.up * y, q + Vector3.up * y, 0.03f, 4, false); for (int j = 0; j < 9; j++) { var c = Vector3.Lerp(p, q, (j + 0.5f) / 9); L.Solid(new Rect(c.x - 0.3f, c.z - 0.3f, 0.6f, 0.6f)); }
                if (inside && i % 20 == 5) { var f = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); k.Box(M("#F2C230", 0.3f), p + Vector3.up * 1.5f, new Vector3(1.2f, 0.7f, 0.05f), f, Vector2.one, true, true); Letters(p + Vector3.up * 1.5f + f * Vector3.forward * 0.05f, f.eulerAngles.y, i % 40 == 5 ? "PERICOLO" : "NON SCENDERE", "#1C1A18", 1.05f, 0.26f); }
            }
            yield return null; var d = new System.Random(1944); float Dd(float a, float b) => a + (float)d.NextDouble() * (b - a);
            for (int i = 0; i < 46; i++) { float a = Dd(0, 6.28f), r = Dd(4, 30), x = CX + Mathf.Cos(a) * r, z = CZ + Mathf.Sin(a) * r, s = Dd(0.5f, 1.7f); K(x, z).Dome(i % 3 == 0 ? scoria : rock, G(x, z) - Vector3.up * s * 0.3f, s, s * Dd(0.9f, 1.4f), 7, 3); SolidPoly(x, z, s * 0.86f, 7, 0); }
            // Yellow crusts where the gas comes out, and steam over them (Life makes that).
            for (int i = 0; i < 16; i++) { float a = i * 2.39f, r = 6 + i * 1.7f, x = CX + Mathf.Cos(a) * r, z = CZ + Mathf.Sin(a) * r, s = Dd(0.8f, 1.8f); var k = K(x, z); var g = G(x, z); k.Cyl(M("#D9C24A", 0.1f), g - Vector3.up * 0.1f, s, 0.16f, 9, true, 0.5f, s * 0.5f); k.Cyl(dark, g + Vector3.up * 0.05f, s * 0.3f, 0.03f, 8); Vents.Add((g + Vector3.up * 0.1f, 1.2f + s)); }
            for (int i = 0; i < 6; i++) { float a = i * 1.05f + 0.3f; var g = R(a, Rim - 16); Vents.Add((g, 1.6f)); K(g.x - OX, g.z - OZ).Cyl(M("#D9C24A", 0.1f), g - Vector3.up * 0.2f, 1.2f, 0.3f, 8, true, 0.5f, 0.6f); } yield return null;
            // Blocks thrown out long ago lie on the slopes round the trail; broom grows where it can.
            for (int i = 0; i < 260; i++) { float a = Dd(0, 6.28f), r = Dd(Rim + 14, 420), x = CX + Mathf.Cos(a) * r, z = CZ + Mathf.Sin(a) * r, s = Dd(0.25f, 0.8f); if (NearWay(x, z, 3) || OnPad(x, z, 4)) continue; if (r > 250 && i % 3 != 0) { Town.EuroTree(L, G(x, z), Town.EuroPlant.Bush, 1.6f + i % 3 * 0.4f); continue; } K(x, z).Dome(i % 2 == 0 ? scoria : rock, G(x, z) - Vector3.up * s * 0.35f, s, s * 1.1f, 6, 2); } yield return null;
            Woods(CX, CZ, 300, R0 - 20, 420, 705, null, Town.EuroPlant.Pine, Town.EuroPlant.Umbrella, Town.EuroPlant.Pine, Town.EuroPlant.Olive); yield return null;
            // Posts along the trail, a hut at the top that sells stones and wine.
            for (float s = 10; s < trail.Len - 6; s += 7) { var c = trail.At(s, out var f); var o = new Vector2(f.y, -f.x) * -2.3f; var g = G(c.x + o.x - OX, c.y + o.y - OZ); var k = K(g.x - OX, g.z - OZ); k.Tube(wood, g, g + Vector3.up * 1, 0.06f, 5); var c2 = trail.At(Mathf.Min(trail.Len, s + 7), out var f2); var o2 = new Vector2(f2.y, -f2.x) * -2.3f; var g2 = G(c2.x + o2.x - OX, c2.y + o2.y - OZ); k.Tube(M("#C9B58A", 0.05f), g + Vector3.up * 0.9f, g2 + Vector3.up * 0.9f, 0.03f, 4, false); }
        }

        void CarPark()
        {
            float y = Lot; K(-914, 25).Ground(asphalt, L.R(LotR.xMin + 1, LotR.yMin + 9, LotR.xMax - 1, LotR.yMax - 1), y + 0.02f, 0.2f); K(-914, 11).Ground(slabs, L.R(LotR.xMin + 1, LotR.yMin + 1, LotR.xMax - 1, LotR.yMin + 9), y + 0.02f, 0.4f); Raise = y;
            for (int i = 0; i < 9; i++) { float x = -946 + i * 3.2f; K(x, 40).Ground(white, L.R(x - 0.06f, 36.5f, x + 0.06f, 42), y + 0.03f, 1); } Raise = 0; for (int i = 0; i < 7; i++) if (i % 3 != 2) Town.EuroCar(L, G(-944.4f + i * 3.2f, 39.4f), i % 2 * 180, i * 3 + 2);
            // A rail where the lot ends and the bay begins, with telescopes that take a coin.
            { var s = At(LotR.xMax - 2, LotR.yMin + 1.2f, 180); float w = LotR.width - 4; for (float u = 0; u < w - 0.1f; u += 6) { var c = s.W(u + 3, 0, 0) - P(0, 0, 0); var k = K(c.x, c.z); s.Box(k, stone, u, Mathf.Min(w, u + 6), 0, 0.55f, -0.25f, 0.25f); s.Box(k, steel, u, Mathf.Min(w, u + 6), 1, 1.07f, -0.04f, 0.04f); s.Box(k, steel, u - 0.03f, u + 0.03f, 0.5f, 1.05f, -0.03f, 0.03f); } s.Solid(0, w, -0.28f, 0.28f); }
            for (int i = 0; i < 3; i++) { float x = -936 + i * 14; var g = G(x, LotR.yMin + 2.4f); var k = K(x, LotR.yMin); k.Cyl(steel, g, 0.07f, 1.3f, 8); k.Tube(M("#2F6B9A", 0.5f), g + new Vector3(0, 1.4f, 0.35f), g + new Vector3(0, 1.45f, -0.35f), 0.13f, 10); SolidPoly(x, LotR.yMin + 2.4f, 0.25f, 6, 0); }
            // The hut: tickets, stones from the mountain, and the last espresso before the top.
            { var s = At(-892, 30, 0); var k = K(-892, 32); s.Box(k, wood, -5, 5, 0, 3, 0, 5); s.Box(k, oak, -5.4f, 5.4f, 3, 3.16f, -1.6f, 5.3f); Opening(k, s, -2.6f, 1, 2.6f, 1.3f, false, white, warm, 0.1f); Opening(k, s, 2.6f, 1, 2.6f, 1.3f, false, white, warm, 0.1f); s.Box(k, oak, -4.4f, 4.4f, 0.9f, 1, -0.45f, 0); s.Solid(-5, 5, -0.1f, 5); On(s, 0, 2.7f, -0.06f, "GRAN CONO · BIGLIETTI · CAFFÈ", "#F6EBD2", 8, 0.42f); }
            foreach (var (x, sd) in new[] { (-906f, 1400), (-901f, 1403) }) Stand(x, 16.5f, 180, sd % 2 == 0 ? "#8E2A22" : "#2E6E4A", sd); Benches(-944, 15.6f, -920, 15.6f, 4, 180); foreach (float x in new[] { -948f, -930, -914 }) Town.EuroLamp(L, G(x, 17), 1); Someone(-934, Lot, 11, 180); Someone(-921, Lot, 11.2f, 170); Someone(-893, Lot, 27, 0); Stroll(-946, 20, -890, 20);
        }

        /// The first house in the world built to watch one mountain: red, round on top, and every needle inside it trembling a little.
        void Observatory()
        {
            var s = At(-716, -248, 0); var k = K(-716, -240); var wall = redF; s.Box(k, wall, -14, 14, 0, 9, 0, 12); Rows(k, s, -14, 14, 9, wall, lime, 2, 4); Rows(k, s.In(14, 0, 12, 180), 0, 28, 9, wall, lime, 2, 4); s.Box(k, lime, -14.4f, 14.4f, 9, 9.5f, -0.4f, 12.4f); k.Cyl(wall, s.W(0, 9.5f, 6), 3.6f, 3, 16); k.Dome(copper2, s.W(0, 12.5f, 6), 3.8f, 3.4f, 18, 7); s.Solid(-14, 14, 0, 12); var deck = High(-730, -248, -702, -236, 61.5f, 0.9f); Rooftops.Block(deck, OX - 716, OZ - 242, 7.4f, 7.4f); Town.EuroBalusters(k, lime, s.W(-14, 9.5f, 0.2f), s.W(14, 9.5f, 0.2f), 0.9f); Ladder(-701.98f, -240, 90, 9.5f, deck, 1.6f, 52);
            On(s, 0, 8.1f, -0.42f, "OSSERVATORIO VESUVIANO · 1841", "#F6EBD2", 15, 0.7f); for (int i = 0; i < 4; i++) s.Box(k, lime, -3 + i * 0.3f, 3 - i * 0.3f, 0, 0.5f - i * 0.12f, -1.4f + i * 0.0f - i * 0.02f, 0); Trees(Town.EuroPlant.Umbrella, 9, -736, -254, -696, -256, -694, -222); Benches(-728, -255, -704, -255, 3, 180);
        }
        Material copper2 => copperD ??= M("#7FAE98", 0.35f); Material copperD;

        /// Lacryma Christi: a yard, a press, barrels as tall as a man, and the vines that drink ash.
        void CellarDoor()
        {
            House(-322, -128, -290, -116, "tuscan", 2, 15501, 15, -1, false, 2); built.Add(Rect.MinMaxRect(-322, -128, -290, -116)); House(-284, -136, -270, -116, "tuscan", 2, 15502, 15, -1, false, 1); built.Add(Rect.MinMaxRect(-284, -136, -270, -116)); K(-290, -104).Ground(gravel, L.R(-326, -115, -254, -88), 3.02f, 0.3f); float y = 3;
            for (int i = 0; i < 7; i++) { float x = -318 + i * 4.4f; var k = K(x, -92); var g = P(x, y, -92); k.Tube(oak, g + new Vector3(0, 1.1f, -1.4f), g + new Vector3(0, 1.1f, 1.4f), 1, 16); foreach (float z in new[] { -1f, 0, 1 }) k.Tube(iron, g + new Vector3(0, 1.1f, z - 0.05f), g + new Vector3(0, 1.1f, z + 0.05f), 1.03f, 16, false); B(k, wood, x - 0.9f, x + 0.9f, y, y + 0.3f, -93, -91); Solid(x - 1, -93.4f, x + 1, -90.6f); }
            // A table under a pergola of vines: the tasting.
            { var k = K(-264, -102); foreach (float x in new[] { -270f, -258 }) foreach (float z in new[] { -108f, -96 }) { k.Cyl(wood, P(x, y, z), 0.1f, 2.7f, 6); SolidPoly(x, z, 0.14f, 6, 0); } for (int i = 0; i <= 8; i++) { k.Tube(wood, P(-270.5f, y + 2.75f, -108 + i * 1.5f), P(-257.5f, y + 2.75f, -108 + i * 1.5f), 0.05f, 5); for (int j = 0; j < 6; j++) { k.Dome(i % 2 == 0 ? pine2 : green, P(-269 + j * 2.1f, y + 2.7f, -108 + i * 1.5f), 0.75f, 0.3f, 7, 2); if ((i + j) % 2 == 0) k.Dome(M("#4A2A4E", 0.3f), P(-269 + j * 2.1f, y + 2.35f, -107.6f + i * 1.5f), 0.1f, 0.24f, 6, 3); } } } BeerTable(-264, -102, 0); Someone(-262.5f, y, -99.6f, 180);
            Vines(-460, -240, -330, -150, 4); Vines(-250, -230, -40, -130, 4); Vines(-240, -96, -60, -52, 4);
        }
        Material pine2 => M("#4E7236", 0.05f);

        /// Lemon groves, greenhouses, farmhouses with tomatoes drying on the roof, and your house among them.
        void Country()
        {
            House(318, 46, 350, 62, "riviera", 2, 15503, 15, -1, false, 3); built.Add(Rect.MinMaxRect(318, 46, 350, 62)); K(334, 76).Ground(slabs, L.R(304, 64, 368, 88), 6.02f, 0.4f); { var k = K(334, 78); float y = 6; foreach (var (a, b, c, d) in new[] { (324f, 70f, 346f, 70.6f), (324, 79.4f, 346, 80), (324, 70.6f, 324.6f, 79.4f), (345.4f, 70.6f, 346, 79.4f) }) B(k, lime, a, c, y, y + 0.42f, b, d); k.Ground(EuroTex.Water("#3FB4C4"), L.R(324.6f, 70.6f, 345.4f, 79.4f), y + 0.3f, 0.3f); Solid(324, 70, 346, 80); for (int i = 0; i < 4; i++) { float x = 326 + i * 5; B(k, white, x, x + 0.8f, y, y + 0.34f, 83, 85); B(k, i % 2 == 0 ? blueW : white, x, x + 0.8f, y + 0.34f, y + 0.42f, 83, 85); Solid(x, 83, x + 0.8f, 85); } } Trees(Town.EuroPlant.Lemon, 4, 306, 66, 306, 74, 306, 82, 366, 66, 366, 74, 366, 82); Trees(Town.EuroPlant.Umbrella, 11, 356, 50, 308, 44);
            for (int i = 0; i < 9; i++) for (int j = 0; j < 7; j++) { float x = 392 + i * 11, z = 70 + j * 12; Trees(i % 4 == 3 ? Town.EuroPlant.Olive : Town.EuroPlant.Lemon, 4.4f, x, z); } Vines(280, -300, 440, -250, 4); Vines(260, 110, 370, 190, 4);
            // Greenhouses: carnations for half of Europe.
            for (int i = 0; i < 4; i++) { float x = 60 + i * 15, z0 = -290, z1 = -250; var k = K(x, -270); var film = M("#DCE8E4", 0.6f); for (int j = 0; j < 9; j++) { float a = j * Mathf.PI / 9, b = (j + 1) * Mathf.PI / 9; k.Face(film, P(x - Mathf.Cos(a) * 6, Mathf.Sin(a) * 4, z0), P(x - Mathf.Cos(a) * 6, Mathf.Sin(a) * 4, z1), P(x - Mathf.Cos(b) * 6, Mathf.Sin(b) * 4, z1), P(x - Mathf.Cos(b) * 6, Mathf.Sin(b) * 4, z0), Vector2.one); foreach (float z in new[] { z0, z1 }) { k.Tri(film, P(x, 0, z), P(x - Mathf.Cos(a) * 6, Mathf.Sin(a) * 4, z), P(x - Mathf.Cos(b) * 6, Mathf.Sin(b) * 4, z), Vector2.zero, Vector2.up, Vector2.one); k.Tri(film, P(x, 0, z), P(x - Mathf.Cos(b) * 6, Mathf.Sin(b) * 4, z), P(x - Mathf.Cos(a) * 6, Mathf.Sin(a) * 4, z), Vector2.zero, Vector2.up, Vector2.one); } } 
                for (float z = z0; z < z1 + 0.1f; z += 5) for (int j = 0; j < 9; j++) { float a = j * Mathf.PI / 9, b = (j + 1) * Mathf.PI / 9; k.Tube(iron, P(x - Mathf.Cos(a) * 6.03f, Mathf.Sin(a) * 4.03f, z), P(x - Mathf.Cos(b) * 6.03f, Mathf.Sin(b) * 4.03f, z), 0.035f, 4, false); }
                foreach (var (z, e) in new[] { (z0, -1), (z1, 1) }) { k.Box(wood, P(x, 1.1f, z + e * 0.04f), new Vector3(2.5f, 2.2f, 0.06f), Quaternion.identity, Vector2.one * 0.5f, true, true); foreach (int t in new[] { -1, 1 }) k.Box(M("#DCE8E4", 0.6f), P(x + t * 0.6f, 1.15f, z + e * 0.08f), new Vector3(1.02f, 1.8f, 0.03f), Quaternion.identity, Vector2.one * 0.5f, true, true); }
                Solid(x - 5.8f, z0, x + 5.8f, z1); }
            foreach (var (x, z, sd) in new[] { (150f, -300f, 15504), (440f, -40f, 15505), (540f, -180f, 15506), (430f, 240f, 15507), (520f, 330f, 15508), (-100f, -300f, 15509), (-190f, -270f, 15510), (-430f, -330f, 15511) }) { if (NearWay(x, z, 13)) continue; House(x - 8, z - 6, x + 8, z + 6, sd % 2 == 0 ? "tuscan" : "riviera", 2, sd, 15, -1, false, 1); built.Add(Rect.MinMaxRect(x - 8, z - 6, x + 8, z + 6)); Trees(Town.EuroPlant.Umbrella, 10, x + 12, z + 8); Trees(Town.EuroPlant.Olive, 5, x - 12, z - 8, x - 13, z + 2); }
            Woods(420, 40, 40, 520, 240, 706, (x, z) => x > 245 && !Cellar.Contains(new Vector2(x, z)) && !HomeR.Contains(new Vector2(x, z)) && Off(HomeR, x, z) > 6, Town.EuroPlant.Olive, Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress, Town.EuroPlant.Olive); Woods(-60, -210, 20, 260, 90, 707, (x, z) => z < -40 && z > -380 && x < 200, Town.EuroPlant.Olive, Town.EuroPlant.Umbrella, Town.EuroPlant.Cypress);
        }
        Material blueW => M("#2F6B9A", 0.1f);

        // ---------- The town ----------

        /// The basilica of the Rosary, and the bell tower beside it that you can see from every vineyard.
        void Basilica()
        {
            Town.EuroBegin(L, Rect.MinMaxRect(-226, 62, -31, 243), 0.06f); Town.EuroWalk(L, Rect.MinMaxRect(-226, 158, -31, 243.5f), 3, 0, false, 960); K(-128, 200).Ground(slabs, L.R(-223, 161, -34, 240.5f), 0.014f, 0.4f); Church(At(-118, 178, 0), 15, 56, 20, lime, marble, plasterF, 8.4f, true, 15512);
            Facade(At(-118, 178, 0)); Apse(-118, 234, 7, 15, lime, marble, copper2); foreach (int e in new[] { -1, 1 }) Opening(K(-118, 236), At(-118, 234, 180), e * 11, 6.4f, 2.6f, 8, true, marble, Leaded, 0.3f);
            // The square beside it: bands of lava stone, beds of oleander under the trees, a flower market, tables in the shade.
            for (int i = 0; i < 4; i++) { K(-68, 200).Ground(pale, L.R(-98 + i * 17, 176, -97.4f + i * 17, 240), 0.018f, 0.4f); K(-194, 200).Ground(pale, L.R(-218 + i * 15, 176, -217.4f + i * 15, 240), 0.018f, 0.4f); } for (int i = 0; i < 4; i++) { K(-68, 200).Ground(pale, L.R(-100, 178 + i * 18, -36, 178.6f + i * 18), 0.019f, 0.4f); K(-194, 200).Ground(pale, L.R(-221, 178 + i * 18, -168, 178.6f + i * 18), 0.019f, 0.4f); }
            foreach (var (x, z) in new[] { (-88f, 190f), (-72, 190), (-88, 224), (-72, 224), (-204, 190), (-188, 190), (-204, 224), (-188, 224) })
            {
                var k = K(x, z); foreach (int e in new[] { -1, 1 }) { B(k, lime, x - 4, x + 4, 0, 0.5f, z + e * 2.3f - 0.2f, z + e * 2.3f + 0.2f); B(k, lime, x + e * 3.8f - 0.2f, x + e * 3.8f + 0.2f, 0, 0.5f, z - 2.1f, z + 2.1f); } B(k, M("#4A3626", 0.05f), x - 3.6f, x + 3.6f, 0, 0.36f, z - 2.1f, z + 2.1f); Solid(x - 4, z - 2.5f, x + 4, z + 2.5f); Town.EuroTree(L, P(x, 0.3f, z), Town.EuroPlant.Olive, 5.5f); for (int i = 0; i < 6; i++) Town.EuroTree(L, P(x - 3 + i % 3 * 3, 0.3f, z - 1.4f + i / 3 * 2.8f), Town.EuroPlant.Flowers, 0.8f);
            }
            string[] cl = { "#C9547A", "#2F6B9A", "#C9A227", "#4E6E52", "#8E2A22", "#6B5A8E" }; for (int i = 0; i < 6; i++) Stand(-92 + i % 3 * 9, 203 + i / 3 * 9, i < 3 ? 0 : 180, cl[i], 1510 + i); Cafes(-212, 204, -184, 204, 4); Cafes(-212, 211, -184, 211, 4, "#F2F0EA"); Benches(-58, 186, -46, 186, 2, 180); Benches(-58, 228, -46, 228, 2, 0); Stroll(-96, 198, -40, 198); Stroll(-176, 178, -176, 238); for (int i = 0; i < 6; i++) Someone(-92 + i % 3 * 9 + 1.2f, 0, i < 3 ? 201.4f : 213.8f, i < 3 ? 10 : 170);
            { var s = At(-156, 184, 0); var k = K(-156, 189); float b = 5.5f; for (int i = 0; i < 5; i++) { float y = i * 11, w = b - i * 0.35f; s.Box(k, lime, -w, w, y, y + 11, b - w, b + w); s.Box(k, marble, -w - 0.4f, w + 0.4f, y + 10.4f, y + 11, b - w - 0.4f, b + w + 0.4f); for (int f = 0; f < 4; f++) { var q = s.In(0, 0, b, f * 90).In(0, 0, -w); Opening(k, q, 0, y + 3, 2.4f, 5.6f, true, marble, i > 2 ? dark : Leaded, 0.25f); foreach (int e in new[] { -1, 1 }) q.Box(k, marble, e * (w - 0.8f) - 0.4f, e * (w - 0.8f) + 0.4f, y, y + 10.4f, -0.25f, 0); } } s.Solid(-b, b, 0, b * 2); k.Cyl(marble, s.W(0, 55, b), 3.6f, 6, 8); k.Dome(copper2, s.W(0, 61, b), 3.8f, 4.4f, 16, 7); s.Box(k, gold, -0.1f, 0.1f, 65, 68, b - 0.1f, b + 0.1f); s.Box(k, gold, -0.8f, 0.8f, 66.6f, 66.8f, b - 0.1f, b + 0.1f); var deck = High(-160.4f, 185.1f, -151.6f, 193.9f, 55, 1); Rooftops.Block(deck, OX - 156, OZ + 189.5f, 7.4f, 7.4f); Ladder(-150.48f, 188, 90, 55, deck, 1.3f); }
            foreach (var (x, z) in new[] { (-214f, 172f), (-214, 190), (-214, 208), (-214, 226), (-44, 172), (-44, 190), (-44, 208), (-44, 226) }) Trees(Town.EuroPlant.Umbrella, 9, x, z); Benches(-206, 168, -170, 168, 4, 180); Benches(-90, 168, -52, 168, 4, 180); Lamps(-205, 164, -50, 164, 9); Stroll(-216, 166, -40, 166); Stroll(-60, 170, -60, 236);
            // The garden across the street: a fountain, palms, candle sellers.
            Town.EuroWalk(L, Rect.MinMaxRect(-226, 62.5f, -134.5f, 144), 3, 0, false, 961); K(-180, 103).Ground(lawn, L.R(-223, 65.5f, -137.5f, 141), 0.012f, 0.1f); K(-180, 103).Ground(gravel, L.R(-223, 99, -137.5f, 107), 0.02f, 0.3f); K(-180, 103).Ground(gravel, L.R(-184, 65.5f, -176, 141), 0.021f, 0.3f); K(-180, 103).Cyl(gravel, P(-180, 0, 103), 11, 0.03f, 28); Fountain(-180, 103, 5, 2); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Trees(Town.EuroPlant.Date, 9, -180 + a * 16, 103 + b * 12, -180 + a * 34, 103 + b * 12); Trees(Town.EuroPlant.Umbrella, 9, -180 + a * 24, 103 + b * 28); for (int i = 0; i < 5; i++) Town.EuroTree(L, G(-180 + a * (9 + i * 6), 103 + b * 5.4f), Town.EuroPlant.Flowers, 0.7f); } Benches(-214, 97.6f, -192, 97.6f, 3, 0); Benches(-168, 108.4f, -146, 108.4f, 3, 180); foreach (var (x, c, sd) in new[] { (-204f, "#8E2A22", 1455), (-196f, "#2F6B9A", 1456), (-164f, "#8E6A2E", 1457), (-156f, "#4E6E52", 1458) }) Stand(x, 138, 180, c, sd); Stroll(-220, 103, -190, 103); Stroll(-180, 70, -180, 92); Cafes(-216, 72, -190, 72, 3);
        }

        /// The front of the basilica: a porch of three arches, a balcony the bishop waves from, two clocks, and the Madonna on top of it all.
        void Facade(Site s)
        {
            var k = K(-118, 176); const float W = 15, H = 20, F = -4.2f; var gold2 = gilt;
            // Downstairs: eight round columns on high feet, three open arches you walk through to the door.
            s.Box(k, marble, -W - 0.5f, W + 0.5f, 0, 0.02f, F - 1.6f, 0); foreach (int e in new[] { -1, 1 }) foreach (float u in new[] { 3.1f, 4.9f, 10.4f, 12.9f })
            { s.Box(k, marble, e * u - 0.75f, e * u + 0.75f, 0, 1.5f, F - 0.75f, F + 0.75f); s.Box(k, lime, e * u - 0.62f, e * u + 0.62f, 1.5f, 9.3f, F + 0.15f, F + 0.75f); Town.EuroColumn(k, marble, s.W(e * u, 1.5f, F - 0.1f), 0.5f, 7.8f, false, 14); s.Solid(e * u - 0.75f, e * u + 0.75f, F - 0.75f, F + 0.75f); }
            foreach (int e in new[] { -1, 1 })
            {
                s.Box(k, lime, e * 4 - 0.5f, e * 4 + 0.5f, 0, 9.3f, F + 0.2f, F + 0.8f); s.Solid(e * 4 - 0.5f, e * 4 + 0.5f, F + 0.2f, F + 0.8f); s.Box(k, lime, e * 12.8f - 2.2f, e * 12.8f + 2.2f, 0, 9.3f, F + 0.2f, F + 0.8f); s.Solid(e * 12.8f - 2.2f, e * 12.8f + 2.2f, F + 0.2f, F + 0.8f); ArchCut(k, s, e * 7.75f, 6, 2.35f, 9.3f, F + 0.2f, F + 0.8f, lime, 1);
                s.Box(k, lime, e * (W - 0.3f) - 0.3f, e * (W - 0.3f) + 0.3f, 0, 9.3f, F + 0.8f, 0); s.Solid(e * (W - 0.3f) - 0.3f, e * (W - 0.3f) + 0.3f, F + 0.8f, 0); Opening(k, s, e * 7.75f, 0.1f, 2.4f, 5.6f, true, marble, oak, 0.25f); s.Box(k, gold2, e * 7.75f - 0.03f, e * 7.75f + 0.03f, 0.2f, 5.2f, -0.1f, 0); s.Box(k, M("#7E9BB0"), e * 11.6f - 0.9f, e * 11.6f + 0.9f, 2.2f, 5, -0.06f, 0); s.Box(k, gold2, e * 11.6f - 1, e * 11.6f + 1, 5, 5.12f, -0.12f, 0); s.Box(k, gold2, e * 11.6f - 1, e * 11.6f + 1, 2.1f, 2.2f, -0.12f, 0); Town.EuroStatue(k, marble, s.W(e * 11.6f, 2.3f, -0.4f), 2, s.Yaw + 180, e + 3);
            }
            ArchCut(k, s, 0, 6, 2.5f, 9.3f, F + 0.2f, F + 0.8f, lime, 1); s.Box(k, marble, -2.3f, -1.8f, 0, 5.4f, -0.2f, 0); s.Box(k, marble, 1.8f, 2.3f, 0, 5.4f, -0.2f, 0); s.Box(k, marble, -2.5f, 2.5f, 5.4f, 6, -0.35f, 0); for (int i = 0; i < 6; i++) { float u = -12.5f + i * 5; s.Box(k, plasterF, u - 2.3f, u + 2.3f, 9.24f, 9.3f, F + 1, -0.2f); k.Cyl(gold2, s.W(u, 9.1f, F / 2), 0.7f, 0.14f, 16); } foreach (int e in new[] { -1, 1 }) { k.Tube(iron, s.W(e * 4, 9.2f, F / 2), s.W(e * 4, 7.1f, F / 2), 0.025f, 4, false); k.Cyl(iron, s.W(e * 4, 6.5f, F / 2), 0.26f, 0.06f, 8); k.Cyl(warm, s.W(e * 4, 6.56f, F / 2), 0.2f, 0.5f, 8); k.Cyl(iron, s.W(e * 4, 7.06f, F / 2), 0.28f, 0.1f, 8, true, 0.5f, 0.05f); }
            // The beam with its letters, and the balcony over it.
            s.Box(k, lime, -W, W, 9.3f, 10.7f, F - 0.2f, 0); s.Box(k, marble, -W - 0.3f, W + 0.3f, 10.7f, 11.2f, F - 0.9f, 0); for (int i = 0; i < 40; i++) s.Box(k, marble, -14.8f + i * 0.759f - 0.14f, -14.8f + i * 0.759f + 0.14f, 10.45f, 10.7f, F - 0.7f, F - 0.2f); On(s, 0, 9.95f, F - 0.24f, "VIRGINI SS. ROSARII DICATUM", "#8A6A2A", 17, 0.9f); Town.EuroBalusters(k, marble, s.W(-W, 11.2f, F - 0.6f), s.W(W, 11.2f, F - 0.6f), 1);
            // Upstairs: the loggia, slimmer columns, tall windows with colored glass, the word for peace.
            foreach (int e in new[] { -1, 1 }) foreach (float u in new[] { 3.1f, 4.9f, 10.4f, 12.9f }) { s.Box(k, marble, e * u - 0.55f, e * u + 0.55f, 11.2f, 12.3f, -1.5f, -0.1f); Town.EuroColumn(k, marble, s.W(e * u, 12.3f, -0.9f), 0.38f, 6.2f, true, 12); }
            ArchCut(k, s, 0, 15.6f, 2.3f, 18.5f, -1.5f, 0, lime, 1); Opening(k, s, 0, 11.3f, 3, 5.4f, true, gold2, Leaded, 0.3f); foreach (int e in new[] { -1, 1 }) { Opening(k, s, e * 7.65f, 12, 2.4f, 4.8f, true, marble, Leaded, 0.35f); Town.EuroPediment(k, marble, marble, s.W(e * 7.65f - 1.8f, 17.2f, -0.5f), s.W(e * 7.65f + 1.8f, 17.2f, -0.5f), 0.8f, 0.6f); Town.EuroStatue(k, marble, s.W(e * 11.65f, 12.3f, -0.7f), 2.6f, s.Yaw + 180, e + 5); s.Box(k, marble, e * 11.65f - 0.6f, e * 11.65f + 0.6f, 11.2f, 12.3f, -1.3f, 0); s.Box(k, lime, e * (W - 0.7f) - 0.7f, e * (W - 0.7f) + 0.7f, 11.2f, 18.5f, -0.5f, 0); }
            s.Box(k, lime, -W, W, 18.5f, 19.7f, -1.5f, 0); s.Box(k, marble, -W - 0.3f, W + 0.3f, 19.7f, 20.2f, -2, 0.4f); On(s, 0, 19.1f, -1.54f, "PAX", "#8A6A2A", 3.4f, 1);
            // The crown: a stepped wall with a clock each side and the Madonna five meters tall.
            s.Box(k, lime, -5, 5, 20.2f, 23.4f, -1, 0.6f); s.Box(k, marble, -5.3f, 5.3f, 23.4f, 23.8f, -1.3f, 0.8f); s.Box(k, lime, -2.2f, 2.2f, 23.8f, 25.4f, -1, 0.6f); s.Box(k, marble, -2.5f, 2.5f, 25.4f, 25.7f, -1.3f, 0.8f); Town.EuroStatue(k, marble, s.W(0, 25.7f, -0.2f), 5.2f, s.Yaw + 180, 2); k.Ring(gold2, s.W(0, 31.1f, -0.2f), 0.55f, 0.1f, 18);
            Rose(k, s.In(0, 0, -1), 0, 21.8f, 1.1f, gold2, Leaded); foreach (int e in new[] { -1, 1 })
            {
                s.Box(k, lime, e * 9.6f - 1.7f, e * 9.6f + 1.7f, 20.2f, 23.2f, -0.9f, 0.4f); Town.EuroPediment(k, marble, marble, s.W(e * 9.6f - 1.9f, 23.2f, -1), s.W(e * 9.6f + 1.9f, 23.2f, -1), 0.8f, 1.5f); k.Tube(white, s.W(e * 9.6f, 21.7f, -0.9f), s.W(e * 9.6f, 21.7f, -1), 1.15f, 24); k.Tube(gold2, s.W(e * 9.6f, 21.7f, -0.88f), s.W(e * 9.6f, 21.7f, -0.96f), 1.3f, 24); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(dark, s.W(e * 9.6f + Mathf.Sin(a) * 0.9f, 21.7f + Mathf.Cos(a) * 0.9f, -1.02f), s.W(e * 9.6f + Mathf.Sin(a) * 1.06f, 21.7f + Mathf.Cos(a) * 1.06f, -1.02f), 0.035f, 4, false); } k.Tube(dark, s.W(e * 9.6f, 21.7f, -1.03f), s.W(e * 9.6f, 22.5f, -1.03f), 0.05f, 4); k.Tube(dark, s.W(e * 9.6f, 21.7f, -1.03f), s.W(e * 9.6f + 0.5f, 21.4f, -1.03f), 0.06f, 4);
                s.Box(k, marble, e * 14.2f - 0.5f, e * 14.2f + 0.5f, 20.2f, 21.3f, -1, 0); k.Cyl(marble, s.W(e * 14.2f, 21.3f, -0.5f), 0.45f, 1, 10, true, 0.5f, 0.2f); k.Dome(marble, s.W(e * 14.2f, 22.2f, -0.5f), 0.32f, 0.6f, 9, 4);
            }
            // In front of it: two rows of box hedge in stone tubs, and a pattern of lava stone in the pale floor.
            for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) { float u = e * (7 + i * 5.5f); var q = s.W(u, 0, F - 4.5f); k.Box(stone, q + Vector3.up * 0.35f, new Vector3(1.5f, 0.7f, 1.5f), 0, 0.5f); k.Box(marble, q + Vector3.up * 0.74f, new Vector3(1.66f, 0.1f, 1.66f), 0, 0.5f); k.Dome(green, q + Vector3.up * 0.75f, 0.66f, 1.5f, 10, 6); s.Solid(u - 0.75f, u + 0.75f, F - 5.25f, F - 3.75f); }
        }

        protected override void Spots()
        {
            Doors["home9"] = FrontDoor(334, 42, Aurelia.HomeNames[9], "#FFFFFF", "#3B2A1E", true); Doors["biz-lacryma"] = FrontDoor(-306, -132, "CANTINA DEL VESUVIO", "#F1E3C3", "#6B2737");
            Counter("espresso", -24, 100, "BAR PLINIO", "#F2F0EA", "#2B2723"); Counter("pizza", 92, 20, "PIZZERIA CARLO ALBERTO", "#F2F0EA", "#A8452F"); Counter("gelato", -40, 200, "GELATERIA VESUVIO", "#FFF4F7", "#C9547A"); Counter("granita", 92, 200, "LIMONATA DI SORRENTO", "#F6E05E", "#2E5E3A");
            Stroll(-16, -30, -16, 140); Stroll(100, -30, 100, 240); Stroll(-220, -33, 220, -33);
        }
    }
}
