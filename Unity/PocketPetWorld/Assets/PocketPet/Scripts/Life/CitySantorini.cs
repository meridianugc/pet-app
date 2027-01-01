using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Santorini: what's left standing round the hole where a mountain used to be. Fira on the edge with its square and its lanes, Oia at the north end with
    /// the blue domes, cave houses down the cliff between them, and the sea fifty meters under your balcony. The cliff and the harbors are in
    /// CitySantoriniCliff.cs, the rest of the island in CitySantoriniLand.cs, what moves in LifeSantorini.cs.
    public partial class Santorini : GreekCity
    {
        public override string Id => "santorini"; public override string Name => "Santorini";
        public override string Language => "Greek"; public override string Hello => "Γεια σας!"; public override string Thanks => "Ευχαριστώ!";
        public const float OX = -14400, OZ = -31200; public override Vector2 Origin => new Vector2(OX, OZ);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 792);
        protected override Rect City => Rect.MinMaxRect(-304, -344, 104, 368);
        public override bool Rails => false; protected override float SX => 0; protected override float SZ => 0;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "ΕΝΟΙΚΙΑΣΕΙΣ"; protected override string AirPaint => "#2B6FB4";
        protected override string Look => "santorini"; protected override string Grand => "santorini";
        protected override (int, int) Floors(float x, float z) => (1, 3);
        protected override (int a, int b) Lots => lots; static readonly (int, int) lots = (4, 7);
        protected override string Paving => "#B9B4AA"; protected override string Grass => "#B9AE78"; protected override string Awning => "#F4F1E8";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Olive; protected override Town.EuroPlant YardTree => Town.EuroPlant.Oleander;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Olive, Town.EuroPlant.Bush, Town.EuroPlant.Olive);
        protected override string TicketSign => "ΕΙΣΙΤΗΡΙΑ"; protected override string CafeSign => "ΚΑΦΕΝΕΙΟ";
        protected override string[] Posters => new[] { "ΑΘΗΝΑ", "ΜΥΚΟΝΟΣ", "ΝΑΞΟΣ", "ΠΑΡΟΣ", "ΚΡΗΤΗ", "ΑΚΡΩΤΗΡΙ", "ΘΗΡΑΣΙΑ", "ΑΝΑΦΗ" };
        protected override string[] UpNames => new[] { "Agiou Mina", "Ypapantis", "Mitropoleos", "Erythrou Stavrou", "25is Martiou" };
        protected override string[] AcrossNames => new[] { "Dekigala", "Fabrika", "Danezi", "Lignou", "M. Nomikou", "Gold Street", "Firostefani", "Kontochori", "Imerovigli" };
        protected override string Flowers => "ΑΝΘΗ"; protected override string[] StallNames => new[] { "ΦΑΒΑ", "ΤΟΜΑΤΑΚΙΑ", "ΚΑΠΑΡΗ", "ΧΤΑΠΟΔΙ", "ΑΣΥΡΤΙΚΟ", "ΣΦΟΥΓΓΑΡΙΑ" };
        public static Vector3 S3(float x, float y, float z) => new Vector3(OX + x, y, OZ + z);
        public const float Low = -48, Quay = Low + 1.6f, Beach = Low + 1.2f, Rim = -400, Pyr = 34; protected override float WaterY(float x, float z) => Low;
        const float VX = -796, VZ = -96;
        /// The volcano's island, with its corners off.
        static readonly Rect[] Isle = { Rect.MinMaxRect(-864, -216, -728, 24), Rect.MinMaxRect(-888, -200, -704, 8), Rect.MinMaxRect(-912, -168, -680, -24) };
        static readonly Rect Old = Rect.MinMaxRect(-504, -232, -440, -40), Ammo = Rect.MinMaxRect(-504, 616, -440, 728), Vol = Rect.MinMaxRect(-912, -216, -680, 24), PyrR = Rect.MinMaxRect(252, 472, 308, 528), Caldera = Rect.MinMaxRect(-1000, -888, Rim, 792), East = Rect.MinMaxRect(800, -600, 1000, 792);
        Material pumice, lava, lavaR, ashG, ashD, sulfur, flag, planks2, bronze; SlopeRail cable; readonly List<Rect> sea = new List<Rect>();

        static float Rough(float x, float z) => Mathf.Sin(x * 0.012f + z * 0.008f + 4) * 0.5f + Mathf.Sin(x * 0.026f - z * 0.019f) * 0.3f + Mathf.Sin(z * 0.041f + x * 0.013f) * 0.2f;
        /// The island in the middle that's still thinking about it.
        static float Cone(float x, float z)
        {
            float d = new Vector2(x - VX, z - VZ).magnitude, a = Mathf.Atan2(z - VZ, x - VX), wob = 1 + 0.07f * Mathf.Sin(a * 5) + 0.05f * Mathf.Sin(a * 11 + 1); d *= wob; if (d >= 106) return 0;
            return d > 32 ? 30 * Mathf.Pow((106 - d) / 74, 1.3f) : 30 - 13 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(32, 9, d));
        }
        protected override float Hills(float x, float z)
        {
            float slope = Beach * Soft(330, 640, x) * Soft(-860, -640, z), h = Hump(PyrR, Pyr, 90, 110, 100, 100, x, z); return slope + h + 1.4f * Rough(x * 3, z * 3) * Soft(120, 200, x) * Soft(660, 560, x) * Soft(-860, -700, z);
        }
        protected override float Land(float x, float z)
        {
            foreach (var r in sea) if (x > r.xMin + 0.05f && x < r.xMax - 0.05f && z > r.yMin + 0.05f && z < r.yMax - 0.05f) return Low - 2;
            if (x > Vol.xMin - 1 && x < Vol.xMax + 1 && z > Vol.yMin - 1 && z < Vol.yMax + 1) return Quay + Cone(x, z);
            if (Old.Contains(new Vector2(x, z)) || Ammo.Contains(new Vector2(x, z)) || x < -430 && z > -888) return Quay; return base.Land(x, z);
        }
        protected override Material Cover(float x, float z, float slope)
        {
            if (x < -640) { float d = new Vector2(x - VX, z - VZ).magnitude; return d < 36 ? Rough(x * 6, z * 6) > 0.2f ? sulfur : ashG : Rough(x * 5, z * 5) > 0.25f ? lavaR : lava; }
            if (x < -430) return flag; if (x > 700 && z > -640) return sand; return slope > 0.55f ? rock : Rough(x * 4, z * 4) > 0.36f ? pine : straw;
        }
        protected override Material FarGround(float x, float z) => x < -640 ? lava : straw;

        protected override void Plan()
        {
            HillsBegin(); IberBegin(); GreekBegin(); straw = grass = Surf.Get("dirt", "#C6B48C", 1) ?? grass; granite = EuroTex.Stone("#8E8478", 1.1f); lioz = pale; asph = Surf.Get("asphalt", "#66635E", 1) ?? asphalt; telha = tileR; pretaP = Surf.Get("cobble", "#6E6A66", 1) ?? cobble; rock = Surf.Get("rock", "#8E7A66", 1) ?? rock; pine = Surf.Get("grass", "#8E9660", 1, true) ?? grass;
            pumice = Surf.Get("rock", "#D9CFBE", 1) ?? pale; lava = Surf.Get("rock", "#3A3532", 1) ?? dark; lavaR = Surf.Get("rock", "#7E4434", 1) ?? clay; ashG = Surf.Get("gravel", "#8E8880", 1) ?? gravel; ashD = Surf.Get("rock", "#5A5450", 1) ?? dark; sulfur = Surf.Get("gravel", "#C9B45A", 1) ?? gravel; flag = Surf.Get("paving", "#D9D4C8", 1) ?? slabs; planks2 = Surf.Get("planks", "#9A7A56", 1) ?? teak; bronze = M("#4E6A5C", 0.5f); sand = Surf.Get("sand", "#4A4644", 1) ?? dark; wet = Surf.Get("sand", "#2E2C2C", 1) ?? dark; water = EuroTex.Water("#1A5E8E"); built.Clear();
            sea.Clear(); sea.AddRange(Without(Caldera, new List<Rect> { Old, Ammo, Isle[0], Isle[1], Isle[2] })); sea.Add(East); foreach (var r in sea) Wet(r.xMin, r.yMin, r.xMax, r.yMax);
            Up(-297, 14, -200, 8, -110, 8, -20, 8, 97, 14); Across(-337, 14, -250, 8, -160, 8, -70, 8, 20, 8, 110, 8, 200, 8, 280, 8, 361, 14);
            Take(-290, 24, -204, 106); Take(-290, -66, -204, 16); Take(-106, 24, -24, 106);
            Level(PyrR.xMin, PyrR.yMin, PyrR.xMax, PyrR.yMax, Pyr); Level(656, -420, 800, 60, Beach); Level(230, -552, 286, -464, 0);
            OuterRoads(); cable = SlopeCut(-470, -212, -393, -212, Quay, 0, 5);
            District("Fira", -400, -344, 104, 240); District("Imerovigli", -400, 240, 104, 376); District("Oia", -480, 376, -200, 792); District("The old port", Old.xMin, Old.yMin, Old.xMax, Old.yMax); District("Ammoudi", Ammo.xMin, Ammo.yMin, Ammo.xMax, Ammo.yMax); District("Nea Kameni", Vol.xMin, Vol.yMin, Vol.xMax, Vol.yMax); District("The caldera", -1000, -888, Rim, 792); District("Pyrgos", 170, 390, 390, 620); District("Kamari", 620, -460, 830, 100); District("Akrotiri", -400, -900, -100, -600); District("The wine road", 150, -600, 420, -380);
            Sight("The cathedral of Fira", -247, 40, 0); Sight("The old market", -247, -62, 0); Sight("The Three Bells", -389, 204, 90); Sight("Imerovigli", -392, 300, -90); Sight("The blue domes of Oia", -392, 520, -90); Sight("The castle of Oia", -378, 738, 0); Sight("The donkey steps", -392, -56, -90);
            OuterSights();
            Paint("#EDEAE2", -400, -232, -304, 376, 1); Paint("#EDEAE2", -400, 376, -300, 740, 1); Paint("#EDEAE2", Old.xMin, Old.yMin, Old.xMax, Old.yMax, 1); Paint("#EDEAE2", Ammo.xMin, Ammo.yMin, Ammo.xMax, Ammo.yMax, 1); Paint("#4A4440", Vol.xMin, Vol.yMin, Vol.xMax, Vol.yMax, 1); Paint("#4A4644", 760, -420, 800, 60, 1); Paint("#EDEAE2", 220, 440, 340, 560, 1); Paint("#EDEAE2", -287, 27, -207, 103, 2);
        }

        protected override IEnumerator Sights()
        {
            yield return Cliffs(); yield return Promenade(); Cathedral(); yield return null; Market(); yield return null; Courtyard(); yield return null; yield return Terraces(-24, 176, 3, 11, 24, 88, 136); yield return Terraces(440, 600, 4, 40, 460, 528, 484, 560); yield return OldPort(); yield return Ammoudi(); yield return Village(-383, -224, -308, 366, 500); yield return Village(-383, 392, -304, 730, 900); yield return Outer();
        }

        // ---------- Fira ----------

        /// The path along the edge that everyone walks at six in the evening: marble slabs with their joints painted white, and a low wall you sit on.
        IEnumerator Promenade()
        {
            for (float z = -232; z < 791; z += 32) { float e = Mathf.Min(792, z + 32); K(-392, z + 9).Ground(flag, L.R(-400, z, -384.6f, e), 0.016f, 0.4f); }
            for (float z = -232; z < 732; z += 48) { float e = Mathf.Min(732, z + 48); K(-344, z + 9).Ground(cobble, L.R(-384.6f, z, z < 368 ? -304 : -302, e), 0.012f, 0.4f); } yield return null;
            for (int i = 0; i < 40; i++) { float z = -224 + i * 25; if (Gap(z, 3) || z > 730) continue; Town.EuroLamp(L, G(-399, z), 1, 0); } Benches(-398.4f, -10, -398.4f, 170, 8, -90); Benches(-398.4f, 236, -398.4f, 424, 7, -90); Benches(-398.4f, 610, -398.4f, 612, 1, -90); Cafes(-387.6f, -20, -387.6f, 60, 5, "#F4F1E8"); Cafes(-387.6f, 450, -387.6f, 500, 4, "#2B6FB4"); yield return null;
            Stroll(-394, -200, -394, 190); Stroll(-392.6f, 180, -392.6f, -30); Stroll(-394, 215, -394, 430); Stroll(-394, 436, -394, 726); Stroll(-392.6f, 700, -392.6f, 520);
            for (int i = 0; i < 14; i++) Cat(-399.6f, 0.92f, -28 + i * 57.3f, i * 77, i); foreach (var (z, y) in new[] { (32f, 270f), (34, 250), (100, 280), (268, 270), (520, 265), (522.4f, 275), (590, 270), (650, 270), (-100, 270) }) Someone(-398.2f, 0.03f, z, y);
            foreach (float z in new[] { -28f, 182, 434 }) Bougainvillea(K(-384.8f, z), P(-384.7f, 0, z), 3.4f, (int)z);
        }

        /// White, arched and far too big for the island, which is the point of a cathedral.
        void Cathedral()
        {
            const float X = -247, Z = 66; for (float x = -290; x < -205; x += 43) for (float z = 24; z < 105; z += 41) K(x + 20, z + 20).Ground(flag, L.R(x, z, x + 43, z + 41), 0.014f, 0.4f); Chapel(X, 0, Z, 0, 10, 30, 10, true, 3); var s = At(X, Z, 0); var k = K(X, Z - 3);
            // An arcade down both sides and across the front, white on white.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { float v = -3.6f + i * 4.6f, u = e * 13.2f; var c = s.W(u, 0, v) - P(0, 0, 0); var q = K(c.x, c.z); s.Box(q, whiteA, u - 0.45f, u + 0.45f, 0, 4, v - 0.45f, v + 0.45f); s.Solid(u - 0.45f, u + 0.45f, v - 0.45f, v + 0.45f); if (i < 7) { var side = s.In(u, 0, v, 90); ArchCut(q, side, -2.3f, 3, 1.85f, 5, -0.45f, 0.45f, whiteA, 1); } }
            foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? -13.65f : 10; s.Box(K(X + e * 12, Z + 12), whiteA, a, a + 3.65f, 5, 5.3f, -4, 28.6f); s.Box(K(X + e * 12, Z + 12), whiteA, e * 13.5f - 0.15f, e * 13.5f + 0.15f, 5.3f, 6.1f, -4, 28.6f); }
            for (int i = 0; i < 5; i++) { float u = -10.8f + i * 5.4f; s.Box(k, whiteA, u - 0.45f, u + 0.45f, 0, 4, -4, -3.1f); s.Solid(u - 0.45f, u + 0.45f, -4, -3.1f); if (i < 4) ArchCut(k, s, u + 2.7f, 3, 2.25f, 5.4f, -4, -3.1f, whiteA, 1); } s.Box(k, whiteA, -13.6f, 13.6f, 5.3f, 5.6f, -4.1f, 0); s.Box(k, whiteA, -13.6f, 13.6f, 5.6f, 6.3f, -4.1f, -3.8f);
            // The bell tower on its own feet, four floors of arches getting smaller.
            { var t = At(-216, 92, 0); var q = K(-216, 92); float y = 0; for (int f = 0; f < 4; f++) { float w = 3 - f * 0.45f, h = f == 0 ? 6 : 3.6f; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) t.Box(q, whiteA, a * w - 0.5f, a * w + 0.5f, y, y + h, b * w - 0.5f, b * w + 0.5f); if (f == 0) { t.Box(q, whiteA, -w, w, 0, h, -w, w); t.Solid(-3.5f, 3.5f, -3.5f, 3.5f); } else { q.Cyl(gilt, t.W(0, y + 1.2f, 0), 0.7f, 1.1f, 12, true, 0.5f, 0.35f); q.Tube(oak, t.W(-w, y + 2.5f, 0), t.W(w, y + 2.5f, 0), 0.08f, 5); } t.Box(q, whiteA, -w - 0.7f, w + 0.7f, y + h, y + h + 0.4f, -w - 0.7f, w + 0.7f); y += h + 0.4f; } q.Dome(blueA, P(-216, y, 92), 1.9f, 1.9f, 16, 7); var d = High(-219.7f, 88.3f, -212.3f, 95.7f, 6.4f, 0.5f); Rooftops.Block(d, OX - 216, OZ + 92, 5, 5); Ladder(-216, 88.28f, 180, 6.4f, d, 0.8f); }
            var roofD = High(X - 13.6f, Z - 4.1f, X + 13.6f, Z, 5.6f, 0.7f); Ladder(X + 13.62f, Z - 2, 90, 5.6f, roofD, 1);
            Trees(Town.EuroPlant.Cypress, 11, -284, 98, -276, 98, -268, 98); Trees(Town.EuroPlant.Olive, 6, -282, 34, -282, 46, -212, 34, -212, 46); Benches(-270, 32, -224, 32, 5, 0); Lamps(-272, 48, -222, 48, 4); Greek(k, P(-236, 13, Z - 3), 0, 2.4f); k.Cyl(steel, P(-236, 6, Z - 3), 0.05f, 7.2f, 6); Stand(-262, 40, 20, "#2B6FB4", 5); Stand(-230, 40, -20, "#F2C230", 6); Stroll(-284, 28, -210, 28); foreach (var (x, z, y) in new[] { (-250f, 50f, 0f), (-247.6f, 51, 200), (-240, 38, 90) }) Someone(x, 0.03f, z, y);
        }
        /// Tomatoes the size of a marble, yellow peas they call fava, sponges on strings: a square of stalls under white sails.
        void Market()
        {
            for (float x = -290; x < -205; x += 43) for (float z = -66; z < 15; z += 41) K(x + 20, z + 20).Ground(flag, L.R(x, z, x + 43, z + 41), 0.014f, 0.4f); string[] cloth = { "#F4F1E8", "#2B6FB4", "#F2C230", "#D98E7A" };
            for (int i = 0; i < 12; i++) Stand(-278 + i % 6 * 12, i < 6 ? -48 : -34, i < 6 ? 0 : 180, cloth[i % 4], 60 + i);
            // The sails, tied to white posts.
            for (int i = 0; i < 4; i++) { float x = -274 + i * 18; var k = K(x, -41); foreach (int e in new[] { -1, 1 }) { k.Cyl(whiteA, P(x + e * 7, 0, -41), 0.16f, 5, 8); SolidPoly(x + e * 7, -41, 0.2f, 6, 0); } Vector3 a = P(x - 7, 4.9f, -41), b = P(x, 3.9f, -31), c = P(x + 7, 4.9f, -41), d = P(x, 3.9f, -51); foreach (bool under in new[] { false, true }) { if (under) { k.Tri(cream, a, c, b, Vector2.zero, Vector2.up, Vector2.one); k.Tri(cream, a, d, c, Vector2.zero, Vector2.up, Vector2.one); } else { k.Tri(cream, a, b, c, Vector2.zero, Vector2.up, Vector2.one); k.Tri(cream, a, c, d, Vector2.zero, Vector2.up, Vector2.one); } } }
            { var d = Mass(-282, -12, -212, 8, 0, 5, whiteA, blueA, 1, 15, 4.6f, true, true); Ladder(-211.98f, -2, 90, 5, d); var s = At(-247, -12, 0); On(s, 0, 4.4f, -0.12f, "ΑΓΟΡΑ", "#2B6FB4", 7, 0.9f); var k = K(-247, -14); s.Box(k, whiteA, -34, 34, 3.5f, 3.75f, -3.4f, 0); for (int i = 0; i < 13; i++) { float u = -33 + i * 5.5f; s.Box(k, whiteA, u - 0.3f, u + 0.3f, 0, 3.5f, -3.4f, -2.8f); s.Solid(u - 0.3f, u + 0.3f, -3.4f, -2.8f); } }
            foreach (var (x, z, y) in new[] { (-266f, -41f, 0f), (-254, -42, 180), (-242, -40, 0), (-230, -41.6f, 200), (-218, -41, 0) }) Someone(x, 0.03f, z, y); Stroll(-284, -58, -210, -58); Stroll(-210, -22, -284, -22); Trees(Town.EuroPlant.Olive, 6, -286, -60, -286, -24, -208.6f, -60, -208.6f, -24); Periptero(-214, -20, 0, 3);
        }
        /// The club in a courtyard that used to be somebody's cistern.
        void Courtyard()
        {
            K(-86, 65).Ground(flag, L.R(-106, 24, -65, 106), 0.014f, 0.4f); K(-44, 65).Ground(flag, L.R(-65, 24, -24, 106), 0.014f, 0.4f); foreach (var (x0, z0, x1, z1, side) in new[] { (-102f, 28f, -92f, 102f, 8), (-38, 28, -28, 102, 4), (-92, 92, -38, 102, 1) }) { var d = Mass(x0, z0, x1, z1, 0, 4.4f, whiteA, blueA, 1, 15, 4.4f, true, true); if (x0 < -100) Ladder(-102.02f, 60, -90, 4.4f, d); else if (x0 > -40) Ladder(-27.98f, 60, 90, 4.4f, d); else Ladder(-65, 102.02f, 0, 4.4f, d); }
            var k = K(-65, 30); foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? -92 : -62; B(k, whiteA, a, a + 24, 0, 4.4f, 28, 29); Solid(a, 28, a + 24, 29); } var s = At(-65, 28, 0); ArchCut(k, s, 0, 2.6f, 1.6f, 4.4f, 0, 1, whiteA, 1); foreach (int e in new[] { -1, 1 }) { s.Box(k, whiteA, e < 0 ? -3 : 1.6f, e < 0 ? -1.6f : 3, 0, 4.4f, 0, 1); s.Solid(e < 0 ? -3 : 1.6f, e < 0 ? -1.6f : 3, 0, 1); } s.Box(k, whiteA, -3.4f, 3.4f, 4.4f, 5, -0.2f, 1.2f); On(s, 0, 5.5f, 0, "ΚΟΟ", "#4AE0F0", 3.6f, 1.3f);
            // Palms, a long bar cut out of the wall, a pool nobody swims in on purpose.
            var q = K(-65, 66); K(-65, 66).Ground(M("#3AB8D0", 0.85f), L.R(-72, 56, -58, 64), 0.2f, 0.2f); foreach (var (x0, z0, x1, z1) in new[] { (-72.5f, 55.5f, -57.5f, 56f), (-72.5f, 64, -57.5f, 64.5f), (-72.5f, 56, -72, 64), (-58, 56, -57.5f, 64) }) { B(q, whiteA, x0, x1, 0, 0.45f, z0, z1); Solid(x0, z0, x1, z1); } Trees(Town.EuroPlant.Date, 8, -84, 44, -46, 44, -84, 76, -46, 76); B(q, oak, -76, -54, 0, 1.1f, 88, 89, true); B(q, whiteA, -76.2f, -53.8f, 1.1f, 1.18f, 87.8f, 89.2f, true); Solid(-76, 88, -54, 89); for (int i = 0; i < 9; i++) { k.Cyl(new[] { rose, green, M("#4A8AC8", 0.8f) }[i % 3], P(-74 + i * 2.4f, 1.18f, 88.7f), 0.05f, 0.32f, 6); q.Cyl(oak, P(-74.6f + i * 2.4f, 0, 86.8f), 0.18f, 0.7f, 8); SolidPoly(-74.6f + i * 2.4f, 86.8f, 0.2f, 6, 0); } for (int i = 0; i < 3; i++) Someone(-72 + i * 6, 0.03f, 90.4f, 180); Garlands(-90, 40, -40, 40, 4.2f, 1); Garlands(-90, 72, -40, 72, 4.2f, 4); Lamps(-88, 34, -42, 34, 2);
        }

        /// White cubes with lanes between them, wherever nothing else has been built. No two doors face the same way, and nobody planned it.
        IEnumerator Village(float x0, float z0, float x1, float z1, int seed)
        {
            int n = seed, made = 0; for (float x = x0 + 7; x < x1 - 4; x += 15.4f) for (float z = z0 + 7; z < z1 - 6; z += 16.6f)
            {
                n++; float cx = x + (n * 7 % 5 - 2) * 0.5f, cz = z + (n * 11 % 5 - 2) * 0.6f, w = 4 + n % 4 * 0.45f, d = 4 + n * 3 % 5 * 0.4f; if (n % 13 == 0) { if (!Built(cx, cz) && !NearWay(cx, cz, 6)) { Trees(n % 2 == 0 ? Town.EuroPlant.Olive : Town.EuroPlant.Cypress, 6, cx, cz); } continue; }
                bool Clash(float a, float b) => Built(a, b) || NearWay(a, b, 6.4f) || a > -309 && b > z0 && b < 372 && b > -344; if (Clash(cx - w, cz - d) || Clash(cx + w, cz - d) || Clash(cx - w, cz + d) || Clash(cx + w, cz + d) || Clash(cx, cz)) continue;
                Cube(cx, cz, w, d, n % 6 == 0 ? 6.2f : 3.2f + n % 3 * 0.35f, n * 5 % 4, n, n % 9 == 0 ? cream : n % 17 == 0 ? rose : n % 23 == 0 ? ocher : null); if (++made % 4 == 0) yield return null;
            }
        }
    }
}
