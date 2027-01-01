using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Modena, half an hour up the line from Florence's trains: the white cathedral and its tower, the duke's palace, the covered market, and south of
    /// the Via Emilia what the town really lives for: the red gate of Officine Valente, where supercars are put together by hand, and the
    /// test track behind it. Vines, a cheese dairy and vinegar attics on the flat land round it. What moves in the factory, the cars you
    /// can buy there and the laps against the clock are in LifeModena.cs, the factory itself is in CityModenaWorks.cs.
    public partial class Modena : EastCity
    {
        public override string Id => "modena"; public override string Name => "Modena";
        public const float OX = -22400, OZ = -51600; public override Vector2 Origin => new Vector2(OX, OZ);
        public static Vector3 V3(float x, float y, float z) => new Vector3(OX + x, y, OZ + z);
        public override Rect Ground => Rect.MinMaxRect(-1200, -1000, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-240, -40, 240, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "modenese"; protected override string Grand => "roman";
        protected override (int, int) Floors(float x, float z) => (3, 4);
        protected override string Paving => "#77706A"; protected override string Grass => "#86A04E"; protected override string Awning => "#8E2A22";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Linden;
        protected override string[] UpNames => new[] { "Viale Monte Kosica", "Via Ganaceto", "Via Farini", "Corso Canalgrande", "Viale Caduti in Guerra" };
        protected override string[] AcrossNames => new[] { "Via Emilia", "Via Albinelli", "Piazza Grande", "Corso Duomo", "Via Tre Febbraio", "Viale Crispi" };
        protected override string[] Posters => new[] { "MODENA", "BOLOGNA", "MARANELLO", "PARMA", "MILANO", "ACETO BALSAMICO", "FIRENZE", "MILLE MIGLIA" };

        public const float LineX = -60, LineZ = -420;       // start and finish: you leave it going west
        public static Abroad.Way Ring { get; private set; }
        static readonly Rect HomeR = Rect.MinMaxRect(300, 30, 372, 92), Dairy = Rect.MinMaxRect(-560, 40, -470, 110), Works = Rect.MinMaxRect(-420, -340, 320, -106), PitR = Rect.MinMaxRect(-330, -470, 210, -344);
        static float Noise(float x, float z) => Mathf.Sin(x * 0.011f + z * 0.005f) * 0.5f + Mathf.Sin(x * 0.023f - z * 0.017f + 1) * 0.3f + Mathf.Sin(z * 0.037f + x * 0.007f) * 0.2f;
        protected override float Hills(float x, float z)
        {
            float calm = Soft(6, 90, Off(City, x, z)); foreach (var r in new[] { HomeR, Dairy, Works, PitR }) calm = Mathf.Min(calm, Soft(4, 60, Off(r, x, z))); return Mathf.Max(0, 2.2f + 3.4f * Noise(x, z) + 16 * Soft(-820, -1000, z)) * calm;
        }
        protected override Material Cover(float x, float z, float slope) => slope > 1.1f ? rock : grass;

        Material brickM, whiteS, roseS, redV, yellowV, epoxy, concreteM, asphT, green2, corr; static readonly string Scarlet = "#C4161C";

        protected override void Plan()
        {
            HillsBegin(); IberBegin(); built.Clear(); brickM = EuroTex.Brick("#A85A40"); whiteS = EuroTex.Stone("#E4DDD0", 0.9f); roseS = EuroTex.Stone("#D2A892", 0.9f); redV = M(Scarlet, 0.5f); yellowV = M("#F2C41E", 0.45f); epoxy = Surf.Get("concrete", "#C2C8CC", 1) ?? M("#C9CDD0", 0.6f); concreteM = Surf.Get("concrete", "#B9B8B2", 1) ?? M("#B9B8B2", 0.1f); asphT = Surf.Get("asphalt", "#5A5C5E", 1) ?? asphalt; green2 = M("#2E6E4A", 0.3f); corr = M("#DADDE0", 0.45f);
            Up(-233, 14, -130, 9, -24, 14, 92, 14, 233, 14); Across(-33, 14, 58, 9, 151, 14, 248, 9, 344, 9, 441, 14); Take(-226, 158, -31, 243.5f); Take(-226, 62.5f, -134.5f, 144); Take(99, 158, 226, 243.5f);
            Level(HomeR.xMin, HomeR.yMin, HomeR.xMax, HomeR.yMax, 0); Level(Dairy.xMin, Dairy.yMin, Dairy.xMax, Dairy.yMax, 0); Level(Works.xMin, Works.yMin, Works.xMax, Works.yMax, 0); Level(PitR.xMin, PitR.yMin, PitR.xMax, PitR.yMax, 0);
            Graded(Road("Viale dell'Officina", Town.WayCountry, 9, true, -24, -44, -24, -96), 0, 0); Graded(Road("Via Valente", Town.WayCountry, 9, true, -760, -60, -640, -90, -440, -100, -24, -100, 340, -100, 480, -60, 520, 60, 470, 200, 360, 230, 236, 248), 0, 0);
            Graded(Road("Via dei Box", Town.WayCountry, 8, false, 340, -100, 372, -180, 372, -330, 330, -368, 200, -372), 0, 0); Graded(Road("Via del Caseificio", Town.WayCountry, 6, false, -236, 58, -330, 62, -460, 74), 0, 0);
            Ring = Road("Pista di Valente", Town.WayCountry, 12, true, Smooth(3, LineX, LineZ, -200, -420, -360, -420, -560, -426, -760, -446, -900, -520, -940, -640, -860, -730, -720, -720, -640, -630, -540, -566, -420, -570, -350, -650, -370, -780, -280, -876, -120, -880, 0, -800, 40, -690, 140, -612, 270, -616, 350, -700, 440, -830, 590, -846, 690, -740, 680, -580, 600, -460, 440, -422, 200, -420, 60, -420, LineX, LineZ));
            Ring.Track = true; float len = Ring.Len; Graded(Ring, s => { float t = s / len * Mathf.PI * 2; return Soft(500, 900, s) * Soft(500, 900, len - s) * (4 + 3 * Mathf.Sin(t * 5 + 0.6f)); });
            District("Piazza Grande", -226, 158, -31, 243); District("The covered market", -226, 62, -134, 144); District("The duke's palace", 99, 158, 226, 243); District("Officine Valente", Works.xMin, Works.yMin, 170, Works.yMax); District("Casa dei Motori", 170, Works.yMin, Works.xMax, Works.yMax); District("The test track", -1000, -920, 760, -344);
            Sight("Piazza Grande", -128, 156, 0); Sight("The covered market", -180, 56, 0); Sight("The duke's palace", 162, 160, 0); Sight("The red gate", -140, -104, 180); Sight("The assembly line", -212, -210, 90); Sight("The wind tunnel", -300, -182, 180); Sight("Fresh from the line", 84, -142, 180); Sight("Casa dei Motori", 245, -138, 180); Sight("The start line", -40, -408, 230); Sight("The pits", 40, -404, 0); Sight("The vinegar house", 334, 88, 180); Sight("The cheese dairy", -476, 74, 270);
            Paint("#C9C4BA", Works.xMin, Works.yMin, Works.xMax, Works.yMax, 1); Paint("#A9C48A", -1000, -920, 760, -470, 0);
        }

        protected override IEnumerator Sights()
        {
            Duomo2(); yield return null; Market(); yield return null; Palace2(); yield return null; yield return Factory(); CasaMotori(); yield return null; yield return Track(); Pits(); yield return null; Country(); yield return null; yield return GuardRails(Ring, 9, steel, 22, false, 3.4f);
            Beyond("The Apennines", 1500, 125, (x, z) => 6 + 6 * Noise(x * 0.5f, z * 0.5f) + 260 * Soft(-1100, -2400, z) * (0.7f + 0.35f * Noise(x * 0.5f, z * 0.3f)), (x, z, y, slope) => slope > 0.6f ? rock : grass);
        }

        // ---------- The town ----------

        /// The cathedral: white stone they took from the Romans, a rose window, lions under the porch, and next to it the tower everybody here comes home to.
        void Duomo2()
        {
            Town.EuroBegin(L, Rect.MinMaxRect(-226, 62, -31, 243), 0.06f); Town.EuroWalk(L, Rect.MinMaxRect(-226, 158, -31, 243.5f), 3, 0, false, 962); K(-128, 200).Ground(slabs, L.R(-223, 161, -34, 240.5f), 0.014f, 0.35f); for (int i = 0; i < 9; i++) K(-128, 170).Ground(pale, L.R(-215 + i * 21, 161, -214 + i * 21, 176), 0.018f, 0.4f); K(-128, 168).Ground(pale, L.R(-223, 168, -34, 169), 0.019f, 0.4f);
            Church(At(-112, 180, 0), 14, 54, 19, whiteS, roseS, brickM, 8.2f, false, 15513); Apse(-112, 234, 4.6f, 15, whiteS, roseS, lead); Apse(-121.6f, 234, 3, 11.5f, whiteS, roseS, lead); Apse(-102.4f, 234, 3, 11.5f, whiteS, roseS, lead);
            { var s = At(-112, 180, 0); var k = K(-112, 178); k.Tube(roseS, s.W(0, 15.2f, -0.05f), s.W(0, 15.2f, -0.45f), 3.1f, 28); k.Tube(Leaded, s.W(0, 15.2f, -0.44f), s.W(0, 15.2f, -0.5f), 2.5f, 28); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Tube(whiteS, s.W(0, 15.2f, -0.56f), s.W(Mathf.Cos(a) * 2.5f, 15.2f + Mathf.Sin(a) * 2.5f, -0.56f), 0.09f, 5, false); } for (int i = 0; i < 13; i++) if (Mathf.Abs(i - 6) > 1) { float u = -12 + i * 2; Opening(k, s, u, 7.4f, 1.2f, 2.8f, true, whiteS, dark, 0.3f); }
              // The tall middle and its two lower shoulders: a gable over the nave, sloping roofs beside it, strips of stone down the front, a row of blind arches all along.
              s.Box(k, whiteS, -7, 7, 19, 22.4f, 0, 1.2f); { var kr = K(-112, 207); s.Box(kr, whiteS, -7, 7, 19, 22.4f, 1.2f, 54); kr.Gable(roof, whiteS, s.W(0, 22.4f, 27), 54, 14, 4, 90, 0.4f); foreach (int e in new[] { -1, 1 }) { kr.Face(roof, s.W(e * 14.3f, 19, e < 0 ? 54 : 0), s.W(e * 7, 21.8f, e < 0 ? 54 : 0), s.W(e * 7, 21.8f, e < 0 ? 0 : 54), s.W(e * 14.3f, 19, e < 0 ? 0 : 54), Vector2.one * 0.4f); k.Tri(whiteS, s.W(e < 0 ? -14 : 7, 19, 0), s.W(e < 0 ? -7 : 7, 21.8f, 0), s.W(e < 0 ? -7 : 14, 19, 0), Vector2.zero, new Vector2(0, 1), new Vector2(1, 0)); k.Tube(roseS, s.W(e * 14.2f, 19.1f, -0.15f), s.W(e * 7, 21.9f, -0.15f), 0.3f, 6); k.Tube(roseS, s.W(e * 7.2f, 22.4f, -0.15f), s.W(0, 26.6f, -0.15f), 0.3f, 6); for (int i = 0; i < 7; i++) Opening(K(-112 + e * 7, 185 + i * 7), s.In(e * 7, 0, 5 + i * 7.3f, e < 0 ? 90 : -90), 0, 20, 1, 1.9f, true, roseS, Leaded, 0.2f); } }
              foreach (int e in new[] { -1, 1 }) { s.Box(k, whiteS, e * 7 - 0.7f, e * 7 + 0.7f, 0, 22.4f, -0.5f, 0); s.Solid(e * 7 - 0.7f, e * 7 + 0.7f, -0.5f, 0); s.Box(k, whiteS, e * 13.4f - 0.6f, e * 13.4f + 0.6f, 0, 19, -0.5f, 0); s.Solid(e * 13.4f - 0.6f, e * 13.4f + 0.6f, -0.5f, 0); Opening(k, s, e * 10.2f, 0.1f, 1.9f, 4, true, roseS, oak, 0.4f); for (int i = 0; i < 2; i++) { float u = e * (i == 0 ? 4.9f : 10.2f); s.Box(k, whiteS, u - 1.3f, u + 1.3f, 5.3f, 6.4f, -0.22f, 0); for (int j = 0; j < 4; j++) { float c = u - 0.95f + j * 0.63f; k.Cyl(whiteS, s.W(c, 5.45f, -0.26f), 0.1f, 0.62f, 6); k.Dome(whiteS, s.W(c, 6.07f, -0.26f), 0.13f, 0.17f, 7, 4); } } }
              for (int i = 0; i < 27; i++) { float u = -13 + i; if (Mathf.Abs(u) < 3.9f) continue; k.Cyl(whiteS, s.W(u, 7.4f, -0.3f), 0.08f, 2.2f, 6); } s.Box(k, roseS, -14.1f, 14.1f, 7.1f, 7.4f, -0.4f, 0); s.Box(k, whiteS, -14.1f, 14.1f, 10.6f, 10.95f, -0.45f, 0); Town.EuroStatue(k, whiteS, s.W(0, 26.3f, 0.3f), 2.4f, s.Yaw + 180, 2);
              foreach (int e in new[] { -1, 1 }) { k.Cyl(roseS, s.W(e * 2.9f, 1.1f, -3.2f), 0.24f, 4.4f, 12); Lion(k, s.W(e * 2.9f, 0, -3.2f), s.Yaw + 180); var c = s.W(e * 2.9f, 0, -3.2f) - P(0, 0, 0); SolidPoly(c.x, c.z, 0.8f, 8, 0); s.Box(k, whiteS, e * 2.9f - 0.4f, e * 2.9f + 0.4f, 5.5f, 5.9f, -3.6f, -0.1f); } s.Box(k, whiteS, -3.3f, 3.3f, 5.9f, 6.3f, -3.7f, 0); Town.EuroPediment(k, whiteS, roseS, s.W(-3.5f, 6.3f, -3.6f), s.W(3.5f, 6.3f, -3.6f), 1.8f, 3.4f); }
            // The Ghirlandina: eighty-six meters, and you may go up as far as the bells.
            { var s = At(-150, 186, 0); var k = K(-150, 191); const float b = 5.4f; for (int i = 0; i < 6; i++) { float y = i * 8.4f; s.Box(k, whiteS, -b, b, y, y + 8.4f, 0, b * 2); s.Box(k, roseS, -b - 0.3f, b + 0.3f, y + 7.9f, y + 8.4f, -0.3f, b * 2 + 0.3f); for (int f = 0; f < 4; f++) { var q = s.In(0, 0, b, f * 90).In(0, 0, -b); int n = i < 2 ? 1 : i < 4 ? 2 : 3; for (int j = 0; j < n; j++) Opening(k, q, (j - (n - 1) / 2f) * 2.6f, y + 2.2f, 1.5f, 4.4f, true, roseS, i > 3 ? dark : Leaded, 0.25f); foreach (int e in new[] { -1, 1 }) q.Box(k, roseS, e * (b - 0.5f) - 0.5f, e * (b - 0.5f) + 0.5f, y, y + 7.9f, -0.18f, 0); } } s.Solid(-b, b, 0, b * 2);
              k.Cyl(whiteS, s.W(0, 50.4f, b), 3.7f, 11, 8); k.Cyl(roseS, s.W(0, 61.4f, b), 4.1f, 0.6f, 8); k.Cyl(whiteS, s.W(0, 62, b), 3.5f, 20, 8, true, 0.4f, 0.25f); k.Cyl(roseS, s.W(0, 70, b), 2.5f, 0.5f, 8); k.Cyl(gilt, s.W(0, 82, b), 0.1f, 2.4f, 6); k.Dome(gilt, s.W(0, 84, b), 0.4f, 0.8f, 10, 5); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var n = new Site(L, s.W(0, 0, b) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 3.5f, -a * Mathf.Rad2Deg - 90); Opening(k, n, 0, 53, 1.3f, 5.6f, true, roseS, dark, 0.25f); } var deck = High(-155.4f, 186, -144.6f, 196.8f, 50.4f, 1); Rooftops.Block(deck, OX - 150, OZ + 191.4f, 7.6f, 7.6f); Ladder(-144.58f, 188, 90, 50.4f, deck, 1.3f); Town.EuroBalusters(k, whiteS, s.W(-b, 50.4f, 0.2f), s.W(b, 50.4f, 0.2f), 1); Town.EuroBalusters(k, whiteS, s.W(-b, 50.4f, b * 2 - 0.2f), s.W(b, 50.4f, b * 2 - 0.2f), 1); }
            // The stone where debtors had to sit, the town hall with its clock, and Saturday's flea market.
            { var k = K(-176, 168); k.Box(roseS, P(-178, 0.35f, 168), new Vector3(3.2f, 0.7f, 1.4f), 8, 0.5f, true); SolidPoly(-178, 168, 1.2f, 8, 0); } House(-222, 200, -190, 232, "modenese", 3, 15514, 15, 2, true); built.Add(Rect.MinMaxRect(-222, 200, -190, 232)); House(-76, 206, -38, 234, "roman", 3, 15515, 15, 3, true); built.Add(Rect.MinMaxRect(-76, 206, -38, 234));
            { var s = At(-206, 200, 0); var k = K(-206, 200); s.Box(k, whiteS, -2.4f, 2.4f, 13.4f, 20, 0.2f, 5); k.Hip(roof, s.W(0, 20, 2.6f), 5.6f, 5.6f, 2.2f, s.Yaw, 0.3f); k.Tube(white, s.W(0, 17, 0.22f), s.W(0, 17, 0.08f), 1.5f, 24); k.Tube(dark, s.W(0, 17, 0.06f), s.W(0, 18.1f, 0.06f), 0.06f, 4); k.Tube(dark, s.W(0, 17, 0.06f), s.W(0.7f, 16.6f, 0.06f), 0.07f, 4); }
            foreach (var (x, z) in new[] { (-86f, 192f), (-86, 222), (-176, 190), (-176, 218) })
            {
                var k = K(x, z); foreach (int e in new[] { -1, 1 }) { B(k, whiteS, x - 2.3f, x + 2.3f, 0, 0.5f, z + e * 4 - 0.2f, z + e * 4 + 0.2f); B(k, whiteS, x + e * 2.1f - 0.2f, x + e * 2.1f + 0.2f, 0, 0.5f, z - 3.8f, z + 3.8f); } B(k, M("#4A3626", 0.05f), x - 1.9f, x + 1.9f, 0, 0.36f, z - 3.8f, z + 3.8f); Solid(x - 2.3f, z - 4.2f, x + 2.3f, z + 4.2f); Town.EuroTree(L, P(x, 0.3f, z), Town.EuroPlant.Linden, 7); for (int i = 0; i < 6; i++) Town.EuroTree(L, P(x - 1.2f + i % 2 * 2.4f, 0.3f, z - 3 + i / 2 * 3), Town.EuroPlant.Flowers, 0.7f);
            }
            string[] c2 = { "#8E2A22", "#2F4A3A", "#C9A227", "#2F6B9A", "#8E2A22", "#6B5A3E" }; for (int i = 0; i < 6; i++) Stand(-60 + i % 3 * 8, 172 + i / 3 * 9, 0, c2[i], 1464 + i); Cafes(-216, 192, -194, 192, 3); Benches(-170, 165, -130, 165, 4, 180); Lamps(-216, 163.4f, -42, 163.4f, 8); Stroll(-218, 166, -40, 166); Stroll(-172, 174, -172, 236); Stroll(-90, 176, -84, 236); foreach (var (x, z) in new[] { (-166f, 228f), (-160, 214), (-134, 222) }) Trees(Town.EuroPlant.Linden, 8, x, z);
        }
        void Lion(Kit k, Vector3 at, float yaw) { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); k.Box(roseS, A(0, 0.15f, 0), new Vector3(1, 0.3f, 2), yaw, 0.5f, true); k.Tube(roseS, A(0, 0.72f, -0.8f), A(0, 0.78f, 0.6f), 0.36f, 10, true, 0.4f); k.Dome(roseS, A(0, 0.62f, 0.85f), 0.42f, 0.84f, 10, 5); k.Tube(roseS, A(0, 0.9f, 0.95f), A(0, 0.84f, 1.34f), 0.2f, 8, true, 0.15f); foreach (int e in new[] { -1, 1 }) { k.Tube(roseS, A(e * 0.24f, 0.4f, 0.5f), A(e * 0.26f, 0.36f, 1.2f), 0.13f, 7); k.Tube(roseS, A(e * 0.3f, 0.5f, -0.6f), A(e * 0.36f, 0.36f, -0.05f), 0.15f, 7); } k.Cyl(roseS, A(0, 1.06f, 0), 0.34f, 0.1f, 10); }

        /// The covered market: iron, glass, a fountain with a girl carrying fruit, and thirty stalls that have been in the same families since 1931.
        void Market()
        {
            Town.EuroWalk(L, Rect.MinMaxRect(-226, 62.5f, -134.5f, 144), 3, 0, false, 963); const float x0 = -214, x1 = -146, z0 = 74, z1 = 132; Hall(x0, z0, x1, z1, 7.5f, brickM, (1, -186, -174, 4.6f), (2, -186, -174, 4.6f), (4, 98, 108, 4.6f), (8, 98, 108, 4.6f)); K(-200, 103).Ground(slabG, L.R(x0, z0, -180, z1), 0.03f, 0.4f); K(-160, 103).Ground(slabG, L.R(-180, z0, x1, z1), 0.03f, 0.4f);
            foreach (float x in new[] { -198.3f, -188.2f, -171.8f, -161.7f }) foreach (float z in new[] { 86.4f, 97, 109, 119.6f }) { var k = K(x, z); k.Cyl(iron, P(x, 0, z), 0.13f, 7, 8); k.Cyl(iron, P(x, 0, z), 0.22f, 0.7f, 8); foreach (int e in new[] { -1, 1 }) k.Tube(iron, P(x, 5.6f, z), P(x + e * 1.5f, 7, z), 0.06f, 6); SolidPoly(x, z, 0.2f, 6, 0); }
            On(At(-180, z0, 0), 0, 5.3f, -0.1f, "MERCATO ALBINELLI", "#F6EBD2", 13, 1.3f); On(At(-180, z1, 180), 0, 5.3f, -0.1f, "MERCATO ALBINELLI", "#F6EBD2", 13, 1.3f); Fountain(-180, 103, 2.6f, 0); int n = 0; string[] cl = { "#8E2A22", "#2F4A3A", "#C9A227", "#2F6B9A", "#8E5A2E", "#4E6E52" };
            foreach (float z in new[] { 78.5f, 83.5f, 91, 95.5f, 111, 115.5f, 123, 127.5f }) foreach (float x in new[] { -209f, -203.5f, -193, -167, -156.5f, -151 }) { Stand(x, z, n / 6 % 2 == 0 ? 0 : 180, cl[(n + n / 6) % 6], 1470 + n % 36); n++; } Stroll(-180, 78, -180, 97); Stroll(-180, 110, -180, 130); Stroll(-211, 103, -186, 103); Stroll(-174, 103, -149, 103); Stroll(-210, 87.4f, -188, 87.4f); Stroll(-172, 119.4f, -150, 119.4f); foreach (var (x, z) in new[] { (-203.5f, 87.6f), (-156.5f, 87.2f), (-167, 119), (-209, 119.2f) }) Someone(x, 0.03f, z, z > 103 ? 180 : 0);
        }

        /// Where the dukes lived and the cadets march now: three storeys, a taller middle, a yard you can't see into.
        void Palace2()
        {
            Town.EuroWalk(L, Rect.MinMaxRect(99, 158, 226, 243.5f), 3, 0, false, 964); K(162, 180).Ground(slabs, L.R(102, 161, 223, 214), 0.014f, 0.35f); K(162, 222).Ground(lawn, L.R(102, 214, 223, 240.5f), 0.013f, 0.1f); var wall = Surf.Get("stucco", "#E0B878", 1) ?? pale;
            Palazzo(106, 217, 146, 233, 17, wall, 3); Palazzo(178, 217, 218, 233, 17, wall, 3); Palazzo(146, 215, 178, 235, 23, whiteS, 4); { var s = At(162, 215, 0); var k = K(162, 214); foreach (int e in new[] { -1, 1 }) { Town.EuroColumn(k, whiteS, s.W(e * 2.6f, 0, -1), 0.45f, 5.6f, true, 14); var c = s.W(e * 2.6f, 0, -1) - P(0, 0, 0); SolidPoly(c.x, c.z, 0.55f, 8, 0); } s.Box(k, whiteS, -3.6f, 3.6f, 5.6f, 6.2f, -1.7f, 0); Town.EuroBalusters(k, whiteS, s.W(-3.5f, 6.2f, -1.5f), s.W(3.5f, 6.2f, -1.5f), 0.9f); Opening(k, s.In(0, 0, -0.5f, 0), 0, 0, 3, 4.8f, true, whiteS, oak, 0.3f); for (int i = 0; i < 5; i++) Town.EuroStatue(k, whiteS, s.W(-12 + i * 6, 23.9f, 0.5f), 2.4f, 180, i + 9); }
            { var k = K(162, 180); k.Cyl(whiteS, P(162, 0, 180), 2.2f, 0.5f, 16); k.Box(whiteS, P(162, 1.7f, 180), new Vector3(1.8f, 2.4f, 1.8f), 0, 0.5f, true); Town.EuroStatue(k, M("#4E7A66", 0.5f), P(162, 2.9f, 180), 3, 180, 6); SolidPoly(162, 180, 2.2f, 12, 0); } foreach (float x in new[] { 112f, 126, 140, 184, 198, 212 }) { Trees(Town.EuroPlant.Linden, 8, x, 206); Trees(Town.EuroPlant.Linden, 6, x, 238); } Benches(110, 168, 144, 168, 4, 180); Benches(180, 168, 214, 168, 4, 180); Lamps(108, 164, 216, 164, 7); Stroll(106, 173, 218, 173); Stroll(106, 199, 218, 199); foreach (int e in new[] { -1, 1 }) Someone(162 + e * 4.4f, 0.02f, 212, 180);
        }
        void Palazzo(float x0, float z0, float x1, float z1, float H, Material wall, int floors) { var deck = Edifice(x0, z0, x1, z1, H, wall, whiteS, floors, x0 < 120 ? 7 : x0 > 170 ? 11 : 3); if (x0 < 120) Ladder(x0 + 8, z1 + 0.02f, 0, H, deck); else if (x0 > 170) Ladder(x1 - 8, z1 + 0.02f, 0, H, deck); else Ladder(162, z1 + 0.02f, 0, H, deck); }

        // ---------- The land round it ----------

        /// Vines on wires, poplars in rows, brick farms with two doors high enough for a hay cart, and barrels that are older than the car.
        void Country()
        {
            // Your house: under its roof the vinegar has been moving from barrel to smaller barrel for a hundred years.
            House(316, 46, 352, 64, "modenese", 3, 15516, 15, 1, false, 3); built.Add(Rect.MinMaxRect(316, 46, 352, 64)); K(334, 76).Ground(gravel, L.R(304, 64.1f, 368, 90), 0.03f, 0.3f); K(334, 38).Ground(gravel, L.R(304, 32, 368, 45.9f), 0.03f, 0.3f); { var k = K(322, 74); for (int i = 0; i < 6; i++) { float r = 0.62f - i * 0.07f, x = 312 + i * 2.1f; k.Tube(oak, P(x, 0.35f + r, 73), P(x, 0.35f + r, 75 - i * 0.12f), r, 14); foreach (float z in new[] { 73.3f, 74.3f }) k.Tube(iron, P(x, 0.35f + r, z), P(x, 0.35f + r, z + 0.08f), r + 0.02f, 14, false); k.Box(white, P(x, 0.37f + r * 2, 74), new Vector3(0.4f, 0.03f, 0.4f), 0, 1, true); } B(k, wood, 311, 324, 0, 0.35f, 73.2f, 74.6f); Solid(311.2f, 72.9f, 323.6f, 75.1f); } Trees(Town.EuroPlant.Cypress, 9, 308, 40, 360, 40, 308, 84, 360, 84); Benches(340, 88, 352, 88, 2, 180); Town.EuroLamp(L, P(330, 0, 68), 1); Town.EuroLamp(L, P(344, 0, 68), 1); BeerTable(352, 78, 0);
            // The dairy: eight hundred wheels on shelves to the ceiling, and a copper kettle as big as a car.
            { Hall(-552, 50, -500, 100, 7, brickM, (8, 68, 80, 4.4f), (4, 70, 78, 4)); K(-526, 75).Ground(slabG, L.R(-552, 50, -500, 100), 0.03f, 0.4f); On(At(-500, 74, -90), 0, 5.2f, -0.1f, "CASEIFICIO · PARMIGIANO REGGIANO", "#F6EBD2", 15, 0.9f); var rind = M("#D9A64A", 0.2f); for (int r = 0; r < 4; r++) { float z = r < 2 ? 54 + r * 6 : 86 + (r - 2) * 6; for (float x = -549; x < -508; x += 8) { var k = K(x + 4, z); foreach (float a in new[] { x, x + 7.9f }) B(k, wood, a - 0.05f, a + 0.05f, 0, 5.6f, z - 0.35f, z + 0.35f); for (int y = 0; y < 7; y++) { B(k, wood, x, x + 7.9f, 0.3f + y * 0.76f, 0.35f + y * 0.76f, z - 0.35f, z + 0.35f); for (int i = 0; i < 12; i++) k.Cyl(rind, P(x + 0.5f + i * 0.63f, 0.35f + y * 0.76f, z), 0.27f, 0.24f, 10); } Solid(x - 0.05f, z - 0.35f, x + 7.95f, z + 0.35f); } } { var k = K(-530, 72); for (int i = 0; i < 4; i++) { float x = -544 + i * 7; k.Cyl(copper2, P(x, 0, 74), 0.7f, 1.3f, 16, true, 0.5f, 1.5f); k.Cyl(M("#F6F0DE", 0.3f), P(x, 1.24f, 74), 1.42f, 0.03f, 16); SolidPoly(x, 74, 1.4f, 10, 0); } } Someone(-541, 0.04f, 76.6f, 200); Someone(-512, 0.04f, 70, 90); Stroll(-546, 66, -506, 66); }
            Vines(-700, 120, -300, 250, 4); Vines(380, -20, 470, 30, 4); Vines(290, 110, 440, 190, 4); Vines(-900, -260, -560, -140, 4); Vines(480, -300, 740, -150, 4);
            foreach (var (x, z, sd) in new[] { (-420f, 10f, 15517), (-640f, 30f, 15518), (-860f, 60f, 15519), (-760f, 330f, 15520), (-420f, 330f, 15521), (600f, 120f, 15522), (640f, 330f, 15523), (420f, 340f, 15524), (580f, -380f, 15525) }) { if (NearWay(x, z, 15)) continue; House(x - 9, z - 6, x + 9, z + 6, "modenese", 2, sd, 15, sd % 7, false, 1); built.Add(Rect.MinMaxRect(x - 9, z - 6, x + 9, z + 6)); Trees(Town.EuroPlant.Linden, 9, x + 13, z + 8); Trees(Town.EuroPlant.Birch, 14, x - 14, z - 8, x - 14, z, x - 14, z + 8); Haybales(x + 18, z - 4); }
            for (int i = 0; i < 24; i++) { Trees(Town.EuroPlant.Birch, 15, -740 + i * 12, 275); if (i < 16) Trees(Town.EuroPlant.Birch, 15, 500 + i * 14, 230); }
            Woods(-200, -700, 0, 330, 260, 711, (x, z) => !NearWay(x, z, 22) && z < -500, Town.EuroPlant.Linden, Town.EuroPlant.Birch); Woods(-700, -600, 0, 200, 190, 712, (x, z) => !NearWay(x, z, 22) && z < -480, Town.EuroPlant.Linden, Town.EuroPlant.Birch); Woods(500, -700, 0, 170, 150, 713, (x, z) => !NearWay(x, z, 22), Town.EuroPlant.Linden, Town.EuroPlant.Birch); Woods(-900, 500, 0, 320, 110, 714, null, Town.EuroPlant.Linden, Town.EuroPlant.Birch);
        }
        Material copper2 => M("#B8693E", 0.7f);
        void Haybales(float x, float z) { var k = K(x, z); for (int i = 0; i < 4; i++) { float a = x + i * 1.9f, b = z + i % 2 * 2.6f; var g = G(a, b); k.Tube(M("#D9BE6E", 0.03f), g + new Vector3(-0.7f, 0.75f, 0), g + new Vector3(0.7f, 0.75f, 0), 0.75f, 14); SolidPoly(a, b, 0.72f, 8, 0); } }

        protected override void Spots()
        {
            Doors["home10"] = FrontDoor(334, 64.02f, Aurelia.HomeNames[10], "#FFFFFF", "#3B2A1E", true); Doors["biz-valente"] = FrontDoor(-175, -127.98f, "OFFICINE VALENTE", "#FFFFFF", Scarlet);
        }
    }
}
