using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Chamonix in winter: chalets and old hotels in a deep valley, a cold green river through the middle, the white
    /// mountain over it all, a cable car up to a platform on a needle of rock with a glass floor over the drop, and two
    /// ski runs from up there back to the village. The cable car and the skiing are in LifeAlps.cs.
    public class Chamonix : EuroCity
    {
        public override string Id => "chamonix"; public override string Name => "Chamonix";
        public override string Language => "French"; public override string Hello => "Salut !"; public override string Thanks => "Merci !";
        public override Vector2 Origin => new Vector2(OX, OZ);
        const float OX = -6000, OZ = -17800;
        public override Rect Ground => Rect.MinMaxRect(-1000, -1000, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-304, -240, 280, 448);
        protected override float SX => 200; protected override float SZ => 272;
        protected override string Look => "chalet"; protected override string Grand => "alpine hotel";
        protected override string LookAt(float x, float z) => z > 60 ? "alpine hotel" : Look;
        protected override (int, int) Floors(float x, float z) => z > 60 ? (4, 5) : (3, 4);
        protected override string Paving => "#8C8E92"; protected override string Awning => "#B3262C";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.SnowSpruce; protected override Town.EuroPlant YardTree => Town.EuroPlant.SnowSpruce;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.SnowSpruce, Town.EuroPlant.SnowSpruce, Town.EuroPlant.BareBirch);
        protected override string TicketSign => "BILLETS"; protected override string CafeSign => "CHOCOLAT CHAUD";
        protected override string[] Posters => new[] { "PARIS", "GENÈVE", "MONT-BLANC", "NICE", "ZERMATT", "MILANO", "ANNECY", "LYON" };
        protected override float WaterY(float x, float z) => Arve;
        const float Arve = -2.4f, RivS = 48, RivN = 64;
        Material snow, packed, rock, ice, timber;

        protected override string[] UpNames => new[] { "Avenue de la Plage", "Rue Whymper", "Avenue Ravanel le Rouge", "Rue du Docteur Paccard", "Avenue Michel Croz", "Avenue du Bouchet" };
        protected override string[] AcrossNames => new[] { "Chemin du Biollay", "Rue des Allobroges", "Rue Vallot", "Avenue de la Gare", "Quai d'Arve Nord", "Quai d'Arve Sud", "Rue des Moulins", "Rue de l'Église", "Rue du Lyret", "Avenue de l'Aiguille du Midi" };

        // ---------- The mountain ----------

        /// The platform up there, and the two ends of the cable (local).
        public const float TopY = 372; const float CableX = -60, CableS = -862, CableN = -270;
        static readonly Rect TopDeck = Rect.MinMaxRect(-82, -896, -38, -864.6f);
        public static Rooftops.Deck Platform;
        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Mountain(float x, float z)
        {
            float s = Mathf.InverseLerp(-300, -890, z); if (s <= 0) return 0; float peak = Mathf.Exp(-(x + 60) * (x + 60) / 62000f), other = Mathf.Exp(-(x - 620) * (x - 620) / 40000f) * 0.7f + Mathf.Exp(-(x + 680) * (x + 680) / 50000f) * 0.8f;
            float h = Mathf.Pow(s, 1.22f) * (170 + 172 * Mathf.Max(peak, other)); h += s * (14 * Mathf.Sin(x * 0.021f + z * 0.004f) + 9 * Mathf.Sin(x * 0.047f - z * 0.013f + 2)); return Mathf.Max(0, h * Ease(-300, -350, z) + 0);
        }
        protected override float Land(float x, float z)
        {
            if (z < -300) return Mountain(x, z); if (z < 456) return 0; float band = Ease(-10, 80, x) * (1 - Ease(320, 410, x)); return 150 * Ease(460, 900, z) * (1 - band) * (0.8f + 0.2f * Mathf.Sin(x * 0.012f));
        }
        static bool Glacier(float x, float z) => Mathf.Abs(x + 470 - 40 * Mathf.Sin(z * 0.012f)) < 46 && z < -330;
        protected override Material Cover(float x, float z, float slope) => Glacier(x, z) ? ice : slope > 0.95f ? rock : snow;
        protected override Material FarGround(float x, float z) => Glacier(x, z) ? ice : snow;

        /// Where the cabin is when it's y meters up; and where you get in and out.
        public static Vector3 CabinAt(float y) { float t = y / TopY; return new Vector3(OX + CableX, y, OZ + Mathf.Lerp(CableN, CableS, t)) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0; }
        public static Vector3 CabinDoor(bool up) => up ? new Vector3(OX + CableX, TopY, OZ + CableS - 5) : new Vector3(OX + CableX, 0, OZ + CableN + 4.6f);
        public static Mtn.Run[] Runs; public static Vector3[] Gates;

        protected override void Plan()
        {
            snow = Surf.Get("snow", "#EEF2F7", 1, true); packed = Surf.Get("snow", "#AEB7C2", 0.6f, true); rock = EuroTex.Stone("#6F7278", 2); ice = Shapes.Mat(Shapes.Hex("#A9D3E4"), 0.8f); timber = PocketPet.Look.Wood("#7A4E2E"); grass = snow; lawn = snow;
            Up(-297, 14, -200, 9, -104, 14, 0, 14, 132, 14, 273, 14); Across(441, 14, 344, 9, 248, 9, 151, 14, 72, 14, 40, 14, -40, 9, -120, 9, -180, 9, -233, 14);
            Wet(-1000, RivS, 1000, RivN); Take(-97, -115.5f, -7, -44.5f); Take(7, -35.5f, 125, 33);
            District("Place de l'Église", -97, -116, -7, -44); District("Place Balmat", 7, -36, 125, 33); District("Aiguille du Midi", -160, -1000, 60, -290); District("Vallée Blanche", -1000, -1000, -160, -300); District("Les Praz", 290, -240, 1000, 40); District("Les Bossons", -1000, -240, -310, 40); District("Le Brévent", -1000, 460, 1000, 872); District("Mer de Glace", -530, -1000, -410, -330);
            Sight("Place de l'Église", -52, -112, 0); Sight("Place Balmat", 66, 26, 180); Sight("Téléphérique", -44, -246, 200); Sight("Pont de Cour", -14, 78, 180); Sight("Chalets des Praz", 470, -150, -70);
            Road("Route Blanche", Town.WayCountry, 9, true, -994, -200, -700, -214, -420, -262, -200, -262, 60, -262, 300, -256, 520, -208, 760, -190, 994, -200); Road("Route des Praz", Town.WayCountry, 6, true, 276, -40, 380, -52, 470, -110, 600, -130, 740, -120, 760, -190); Road("Route des Bossons", Town.WayCountry, 6, true, -300, -40, -420, -56, -540, -110, -690, -120, -700, -214); Road("Avenue Ravanel", Town.WayStreet, 9, true, -104, -236, -104, -262); Road("Avenue Croz", Town.WayStreet, 9, true, 132, -236, 132, -262);
            Paint("#F4F7FA", -1000, -1000, 1000, -240, 0); Paint("#F4F7FA", -1000, 456, 1000, 872, 0); Paint("#CFE6F0", -530, -1000, -410, -340, 1);
            (float x, float z)[] W(params float[] xz) { var p = new (float, float)[xz.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = (OX + xz[i * 2], OZ + xz[i * 2 + 1]); return p; }
            float Ground2(float x, float z) => Height(x - OX, z - OZ);
            Runs = new[] { Mtn.RunOver(Ground2, "Piste des Pèlerins", "Blue", "#2D6CDF", 11, 24, 14, W(20, -880, 86, -838, 128, -770, 88, -706, 26, -660, 40, -596, 118, -556, 170, -500, 128, -444, 60, -410, 76, -362, 120, -318)), Mtn.RunOver(Ground2, "Piste du Glacier", "Black", "#1C1D22", 9, 28, 12, W(-140, -880, -206, -830, -230, -762, -188, -704, -212, -640, -268, -590, -240, -524, -186, -478, -214, -416, -196, -362, -168, -318)) };
            Gates = new[] { P(-42.5f, TopY, -869), P(-77.5f, TopY, -869) };
        }

        protected override IEnumerator Sights()
        {
            River(-1000, 1000, RivS, RivN, Arve, new List<Rect> { Bridge(null, -297, 14, RivS, RivN, Arve, 1, "#8E8A84"), Bridge(null, -200, 9, RivS, RivN, Arve, 1, "#8E8A84"), Bridge(null, -104, 14, RivS, RivN, Arve, 1, "#8E8A84"), Bridge("Pont de Cour", 0, 14, RivS, RivN, Arve, 2, "#8E8A84"), Bridge(null, 132, 14, RivS, RivN, Arve, 1, "#8E8A84"), Bridge(null, 273, 14, RivS, RivN, Arve, 1, "#8E8A84") }, true); { var r = new System.Random(4); for (int i = 0; i < 160; i++) { float x = -980 + (float)r.NextDouble() * 1960, z = RivS + 1 + (float)r.NextDouble() * 14, s = 0.6f + (float)r.NextDouble() * 1.5f; var k = K(x, z); k.Box(rock, P(x, Arve, z), new Vector3(s * 1.4f, s, s), Quaternion.Euler(r.Next(30), r.Next(360), r.Next(30)), Vector2.one, true, true); k.Dome(snow, P(x, Arve + s * 0.4f, z), s * 0.6f, s * 0.3f, 8, 2); } } yield return null;
            Church(); yield return null; Balmat(); yield return null; Valley(); yield return null; Summit(); yield return null; Glace(); yield return null; Pistes(); yield return null; yield return Chalets();
            bool Free(float x, float z) { foreach (var run in Runs) { Mtn.Project(run, OX + x, OZ + z, out float d, out _); if (d < run.Half + 5) return false; } return !NearWay(x, z, 6) && !Glacier(x, z) && Mathf.Abs(x - CableX) > 12; }
            var dice2 = new System.Random(18); int n = 0; for (int i = 0; i < 1500; i++) { float x = -980 + (float)dice2.NextDouble() * 1960, z = i % 3 == 0 ? 470 + (float)dice2.NextDouble() * 390 : -306 - (float)(dice2.NextDouble() * dice2.NextDouble()) * 420; if (!Free(x, z) || Mathf.Abs(x - SX) < 100 && z > 400) continue; Town.EuroTree(L, G(x, z), i % 9 == 0 ? Town.EuroPlant.BareBirch : Town.EuroPlant.SnowSpruce, 8 + i % 7); Solid(x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f); if (++n % 80 == 0) yield return null; }
            for (int i = 0; i < 160; i++) { float x = -980 + (float)dice2.NextDouble() * 1960, z = -230 + (float)dice2.NextDouble() * 660; if (x > -330 && x < 310 || z > 30 && z < 82 || NearWay(x, z, 7) || L.Hit(new Vector2(OX + x, OZ + z))) continue; Town.EuroTree(L, P(x, z), Town.EuroPlant.SnowSpruce, 7 + i % 6); Solid(x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f); }
        }

        /// Snow piled along something, from a to b.
        void Drift(float x0, float z0, float x1, float z1, float r = 0.8f) { float len = new Vector2(x1 - x0, z1 - z0).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / (r * 1.3f))); for (int i = 0; i <= n; i++) { float t = i / (float)n, x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t); K(x, z).Dome(snow, G(x, z) + Vector3.down * 0.05f, r * (0.8f + i * 7 % 5 * 0.1f), r * (0.4f + i * 3 % 4 * 0.1f), 9, 3); } }

        /// The village church: pale front, an onion-topped tower, the guides' house beside it, a tall lit fir on the square.
        void Church()
        {
            Piazza(-97, -115.5f, -7, -44.5f, 9, "#84878C", "#C9CCD1"); var plaster = EuroTex.Stucco("#EFE3CC"); var slate = EuroTex.Slabs("#5C6068"); var k = K(-60, -60); var s = At(-64, -78, 0); s.Box(k, plaster, -9, 9, 0, 12, 0, 28); s.Solid(-9, 9, -0.4f, 28); k.Gable(snow, plaster, s.W(0, 12, 14), 28.4f, 18, 8, 90, 0.9f, 0.4f); foreach (float u in new[] { -8.6f, 8.6f }) s.Box(k, pale, u - 0.6f, u + 0.6f, 0, 12, -0.4f, 0); Opening(k, s, 0, 0.2f, 3, 5, false, pale, wood, 0.7f); Opening(k, s, 0, 7.6f, 1.8f, 3, true, pale, glass); foreach (float u in new[] { -5.6f, 5.6f }) { Opening(k, s, u, 2, 1.4f, 4, true, pale, dark, 0.4f); s.Box(k, pale, u - 1, u + 1, 1.6f, 1.9f, -0.5f, 0); }
            s.Box(k, plaster, -16, -9, 0, 22, 4, 11); s.Solid(-16, -9, 4, 11); foreach (float y in new[] { 8f, 15f, 21.6f }) s.Box(k, pale, -16.3f, -8.7f, y, y + 0.5f, 3.7f, 11.3f); { var t = s.W(-12.5f, 22, 7.5f); for (int q = 0; q < 4; q++) { var f = new Site(L, t + Quaternion.Euler(0, q * 90, 0) * new Vector3(0, -22, -3.5f), q * 90); Opening(k, f, 0, 16.2f, 1.8f, 4, true, pale, dark, 0.2f); k.Tube(white, f.W(0, 11.6f, -0.06f), f.W(0, 11.6f, 0.1f), 1.3f, 20); } k.Cyl(lead, t, 3.4f, 2.4f, 8, false, 0.5f, 3.9f); k.Cyl(lead, t + Vector3.up * 2.4f, 3.9f, 3.4f, 8, false, 0.5f, 1.4f); k.Cyl(lead, t + Vector3.up * 5.8f, 1.4f, 3, 8, false, 0.5f, 1.2f); k.Cyl(snow, t + Vector3.up * 8.8f, 1.7f, 5.5f, 8, false, 0.5f, 0.06f); k.Tube(gold, t + Vector3.up * 14, t + Vector3.up * 16.4f, 0.07f, 6); k.Box(gold, t + Vector3.up * 15.6f, new Vector3(1, 0.12f, 0.12f), 0, 1, true, true); }
            House(-36, -66, -12, -50, "alpine hotel", 4, 5101, 15, 1, false); Letters(P(-24, 4.6f, -66.3f), 180, "MAISON DE LA MONTAGNE", "#7A1F24", 13, 0.8f); Solid(-36, -66, -12, -50);
            { float x = -28, z = -90; Town.EuroTree(L, P(x, z), Town.EuroPlant.SnowSpruce, 17); Solid(x - 1.6f, z - 1.6f, x + 1.6f, z + 1.6f); var kk = K(x, z); kk.Cyl(timber, P(x, 0, z), 1.8f, 0.8f, 14); string[] c = { "#FFD48A", "#FF8A7A", "#9AD8FF", "#FFE9C4" }; for (int i = 0; i < 60; i++) { float t = i / 60f, a = i * 0.72f, r = 4.1f * (1 - t); kk.Dome(Shapes.Glow(Shapes.Hex(c[i % 4])), P(x + Mathf.Cos(a) * r, 2.2f + t * 14, z + Mathf.Sin(a) * r), 0.13f, 0.24f, 6, 3); } }
            // The Christmas market: little huts with snow on the roof.
            string[] sign = { "VIN CHAUD", "MARRONS", "FROMAGES", "GAUFRES", "BOUGIES", "RACLETTE" }; for (int i = 0; i < 6; i++) { float x = -90 + i % 3 * 7, z = i < 3 ? -110 : -98; int n = i; Hut(x, z, i < 3 ? 0 : 180, sign[n]); } Lamps(-94, -88, -12, -88, 4); Benches(-20, -110, -20, -98, 2, 90); Stroll(-94, -104, -12, -104); Stroll(-12, -92, -90, -84); Drift(-92, -48, -78, -48); Drift(-10, -114, -10, -96, 0.6f);
        }

        /// A market hut that opens toward yaw.
        void Hut(float x, float z, float yaw, string sign)
        {
            var q = Quaternion.Euler(0, yaw + 180, 0); Town.EuroThing(L, P(x, z), 3.4f, 4, (k, p) => { void Bx(Material m, float a, float b, float c, float sx, float sy, float sz) => k.Box(m, p + q * new Vector3(a, b, c), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true); Bx(timber, 0, 0.5f, -0.9f, 4, 1, 0.12f); Bx(timber, 0, 1.4f, 1, 4, 2.8f, 0.12f); foreach (int e in new[] { -1, 1 }) Bx(timber, e * 1.95f, 1.4f, 0, 0.12f, 2.8f, 2); Bx(wood, 0, 1.04f, -1.05f, 4.2f, 0.08f, 0.6f); k.Gable(snow, timber, p + Vector3.up * 2.8f, 4, 2.2f, 1.2f, yaw, 0.5f, 0.5f); for (int i = 0; i < 9; i++) k.Dome(warm, p + q * new Vector3(-2 + i * 0.5f, 2.62f, -1.45f), 0.06f, 0.12f, 6, 2); for (int i = 0; i < 8; i++) k.Cyl(i % 2 == 0 ? gold : wood, p + q * new Vector3(-1.6f + i * 0.45f, 1.08f, -1), 0.13f, 0.18f + i % 3 * 0.08f, 8); });
            Letters(P(x, 2.42f, z) + q * new Vector3(0, 0, -1.12f), yaw + 180 + 180, sign, "#FFE9C4", 3, 0.34f); Solid(x - 2.1f, z - 1.3f, x + 2.1f, z + 1.2f); var b = q * new Vector3(0, 0, 0.3f); Someone(x + b.x, 0, z + b.z, yaw + 180 + 180);
        }

        /// The square by the river: the guide and the scientist in bronze, one pointing up at the summit.
        void Balmat()
        {
            Piazza(7, -35.5f, 125, 33, 10, "#8A8D92", "#CFD2D6"); var k = K(66, 0); var br = M("#4B5B50", 0.45f); var foot = P(66, 0, 0); k.Box(rock, foot + Vector3.up * 1.3f, new Vector3(5.4f, 2.8f, 4), 12, 0.4f, true, true); k.Box(rock, foot + new Vector3(0.3f, 3, 0), new Vector3(3.8f, 1.6f, 3), -9, 0.4f, true, true); k.Dome(snow, foot + Vector3.up * 0.1f, 4.4f, 0.6f, 16, 3); Town.EuroStatue(k, br, foot + new Vector3(-0.8f, 3.7f, 0), 3.4f, 180, 1); Town.EuroStatue(k, br, foot + new Vector3(0.9f, 3.7f, 0.2f), 3.2f, 180, 0); Solid(62, -3.5f, 70, 3.5f);
            for (int i = 0; i < 6; i++) Trees(Town.EuroPlant.SnowSpruce, 8, 14 + i * 21, 28); Cafes(16, -26, 58, -26, 4); Cafes(76, -26, 118, -26, 4); Lamps(14, -12, 118, -12, 6); Benches(24, 20, 108, 20, 5, 180); Stroll(10, -18, 122, -18); Stroll(122, 12, 10, 12); Drift(12, 31, 60, 31); Drift(74, 31, 120, 31); Someone(60, 0, -8, 0); Someone(61.4f, 0, -8.4f, 10);
            // A skating rink in the east corner.
            { var kk = K(106, 6); kk.Ground(ice, L.R(92, -4, 121, 14), 0.05f, 0.2f); foreach (var (a, b) in new[] { (P(92, 0, -4), P(121, 0, -4)), (P(121, 0, 14), P(92, 0, 14)), (P(92, 0, 14), P(92, 0, -4)) }) kk.Box(timber, (a + b) / 2 + Vector3.up * 0.5f, new Vector3(0.16f, 1, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true); Solid(92, -4.2f, 121, -3.8f); Solid(92, 13.8f, 121, 14.2f); Solid(91.8f, -4, 92.2f, 14); Someone(100, 0.05f, 4, 40); Someone(110, 0.05f, 8, 200); Someone(114, 0.05f, 0, 120); }
        }

        // ---------- The cable car ----------

        /// The station in the valley: concrete and timber, a big hall open to the north, wheels and cable, a car park.
        void Valley()
        {
            var con = PocketPet.Look.Concrete(1); float x = CableX; var k = K(x, -272); K(x, -262).Ground(packed, L.R(x - 40, -276, x + 60, -240), 0.015f, 0.4f); foreach (int e in new[] { -1, 1 }) { B(k, con, x + e * 7 - 1, x + e * 7 + 1, 0, 11, -286, -262); Solid(x + e * 7 - 1, -286, x + e * 7 + 1, -262); } B(k, con, x - 8, x + 8, 9, 11, -276, -262); B(k, timber, x - 9, x + 9, 11, 13, -287, -261); k.Gable(snow, timber, P(x, 13, -274), 18, 27, 4, 0, 1.2f, 0.4f); B(k, con, x - 6, x + 6, 0, 0.02f, -286, -262); k.Ground(EuroTex.Slabs("#8D9096"), L.R(x - 6, -286, x + 6, -260), 0.03f, 0.5f);
            foreach (int e in new[] { -1, 1 }) { B(k, M("#C8322E", 0.4f), x + e * 1.75f - 0.05f, x + e * 1.75f + 0.05f, 0, 1.05f, -275, -266.4f); Solid(x + e * 1.75f - 0.1f, -275, x + e * 1.75f + 0.1f, -266.4f); k.Tube(steel, P(x + e * 4.4f - 0.2f, 7.2f, -282), P(x + e * 4.4f + 0.2f, 7.2f, -282), 1.6f, 24); } Letters(P(x, 10, -261.9f), 0, "TÉLÉPHÉRIQUE DE L'AIGUILLE DU MIDI", "#1F4E8C", 14, 1); Letters(P(x, 8.3f, -261.9f), 0, "3842 m", "#C8322E", 4, 0.9f);
            // The hall with skis and boots, and a rack outside.
            House(x + 9, -284, x + 34, -266, "chalet", 3, 5202, 15, 2, true); for (int i = 0; i < 14; i++) { float sx = x - 20 + i * 0.7f; k = K(sx, -264); string[] c = { "#E2463F", "#2D6CDF", "#F2C230", "#1C1D22", "#3E9E5C" }; foreach (int e in new[] { -1, 1 }) k.Box(M(c[i % 5], 0.6f), P(sx + e * 0.07f, 0.95f, -264), new Vector3(0.09f, 1.75f, 0.04f), Quaternion.Euler(-8, 0, 0), Vector2.one, true, true); } B(K(x - 15, -264), timber, x - 20.5f, x - 10.2f, 0.8f, 0.9f, -263.9f, -263.8f); Solid(x - 20.5f, -264.4f, x - 10.2f, -263.6f); Someone(x - 14, 0, -262, 20); Someone(x - 3.4f, 0, -260, 180); Someone(x + 4, 0, -258.6f, 190); Drift(x - 30, -276, x - 12, -278, 1.2f);
            // Two cables all the way up over a tower on the ridge halfway.
            foreach (int e in new[] { -1, 1 }) { Vector3 a = P(x + e * 0.9f, 8.6f, CableN - 4), b = P(x + e * 0.9f, TopY + 5.2f, CableS); Vector3 At3(float t) => Vector3.Lerp(a, b, t); for (int i = 0; i < 24; i++) { var p = At3(i / 24f); K(p.x - OX, p.z - OZ).Tube(iron, p, At3((i + 1) / 24f), 0.05f, 5, false); } }
        }

        /// The top: a needle of rock with the platform round it, a hut, a glass box over nothing, a mast.
        void Summit()
        {
            var r = TopDeck; Platform = High(r.xMin, r.yMin, r.xMax, r.yMax, TopY, 1.1f); var con = PocketPet.Look.Concrete(2); var red = M("#C8322E", 0.4f); void Bx(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => B(K((x0 + x1) / 2, (z0 + z1) / 2), m, x0, x1, TopY + y0, TopY + y1, z0, z1);
            // The rock it stands on, ragged down to the snow.
            var d = new System.Random(38); for (int i = 0; i < 26; i++) { float a = i * 0.8f, rr = 9 + i % 4 * 3, x = -60 + Mathf.Cos(a) * rr * 1.2f, z = -880 + Mathf.Sin(a) * rr * 0.8f, low = Height(x, z) - 4, h = TopY - 1.2f - low - (float)d.NextDouble() * 7; K(x, z).Cyl(rock, P(x, low, z), 7, h, 6, true, 0.3f, 3.6f); }
            Bx(con, r.xMin, -78, -0.5f, -0.02f, -884, r.yMax); Bx(con, -78, r.xMax, -0.5f, -0.02f, r.yMin, r.yMax); Bx(con, r.xMin, -78, -0.5f, -0.02f, r.yMin, -892); K(-60, -880).Ground(EuroTex.Slabs("#9A9DA2"), L.R(-78, r.yMin, r.xMax, r.yMax), TopY + 0.01f, 0.5f); K(-80, -870).Ground(EuroTex.Slabs("#9A9DA2"), L.R(r.xMin, -884, -78, r.yMax), TopY + 0.01f, 0.5f);
            // Step into the void: glass underfoot, glass round you, eight hundred meters of air in the postcard, a good deal here too.
            Bx(Town.Fit.HouseGlass, r.xMin, -78, -0.06f, 0, -892, -884); foreach (float z in new[] { -892f, -884f }) Bx(Town.Fit.HouseGlass, r.xMin, -78, 0, 2.6f, z - 0.03f, z + 0.03f); Bx(Town.Fit.HouseGlass, r.xMin - 0.03f, r.xMin + 0.03f, 0, 2.6f, -892, -884); Bx(Town.Fit.HouseGlass, r.xMin, -78, 2.6f, 2.66f, -892, -884); foreach (float z in new[] { -892f, -884f }) foreach (float x in new[] { r.xMin, -78 }) Bx(steel, x - 0.06f, x + 0.06f, -0.5f, 2.7f, z - 0.06f, z + 0.06f); Letters(P(-77.4f, TopY + 2.9f, -888), 90, "LE PAS DANS LE VIDE", "#1F4E8C", 5, 0.5f); Platform.Blocks.Add(L.R(r.xMin, -892.15f, -78, -891.85f)); Platform.Blocks.Add(L.R(r.xMin, -884.15f, -78, -883.85f));
            // The hut with the café, and the mast.
            Bx(timber, -66, -52, 0, 3.6f, -894, -884); foreach (var (a, b) in new[] { (-65f, -62f), (-56f, -53f) }) Bx(Shapes.Glow(Shapes.Hex("#FFDFA8")), a, b, 1, 2.6f, -884.02f, -883.96f); Bx(wood, -60.4f, -57.6f, 0, 2.5f, -884.04f, -883.95f); K(-59, -889).Gable(snow, timber, P(-59, TopY + 3.6f, -889), 14, 10, 2.6f, 0, 0.9f, 0.4f); Letters(P(-59, TopY + 3.1f, -883.9f), 0, "REFUGE 3842", "#F6EBD2", 5, 0.6f); Platform.Blocks.Add(L.R(-66, -894, -52, -884)); K(-59, -889).Cyl(red, P(-59, TopY + 5.6f, -889), 0.5f, 9, 10, false, 0.5f, 0.3f); K(-59, -889).Cyl(white, P(-59, TopY + 14.6f, -889), 0.3f, 9, 10, false, 0.5f, 0.08f);
            // The frame the cabin docks in, the rails, telescopes, the two gates for skiers.
            foreach (int e in new[] { -1, 1 }) { Bx(con, CableX + e * 3.4f - 0.4f, CableX + e * 3.4f + 0.4f, -14, 6, -864.4f, -863.6f); Bx(steel, CableX + e * 1.9f - 0.05f, CableX + e * 1.9f + 0.05f, 0, 1.1f, -866, -864.6f); } Bx(con, CableX - 3.8f, CableX + 3.8f, 5.4f, 6.4f, -864.6f, -863.4f);
            void Rail(float ax, float az, float bx, float bz) { Town.EuroRailing(L, steel, P(ax, TopY, az), P(bx, TopY, bz), 1.1f); } Rail(r.xMin, r.yMax, -78.6f, r.yMax); Rail(-75.4f, r.yMax, CableX - 2, r.yMax); Rail(CableX + 2, r.yMax, r.xMax, r.yMax); Rail(r.xMax, r.yMax, r.xMax, r.yMin); Rail(r.xMax, r.yMin, r.xMin, r.yMin); Rail(r.xMin, -884, r.xMin, r.yMax); Rail(r.xMin, r.yMin, r.xMin, -892);
            for (int i = 0; i < 2; i++) { var g = Gates[i]; var k = K(g.x - OX, g.z - OZ); var tint = M(i == 0 ? "#2D6CDF" : "#1C1D22", 0.4f); foreach (int e in new[] { -1, 1 }) k.Block(tint, g + new Vector3(0, 0, e * 1.6f), new Vector3(0.3f, 3, 0.3f)); k.Box(tint, g + Vector3.up * 3.3f, new Vector3(0.4f, 0.9f, 3.6f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) Letters(g + new Vector3(e * 0.22f, 3.3f, 0), e * 90, i == 0 ? "PISTE BLEUE" : "PISTE NOIRE", "#FFFFFF", 3, 0.5f); }
            foreach (float z in new[] { -878f, -890f }) { var k = K(-39.4f, z); k.Cyl(steel, P(-39.4f, TopY, z), 0.06f, 1.2f, 6); k.Tube(steel, P(-39.8f, TopY + 1.3f, z), P(-39, TopY + 1.45f, z), 0.12f, 10, true, 0.16f); } Someone(-48, TopY, -893.6f, 180); Someone(-49.2f, TopY, -893.4f, 190); Someone(-70, TopY, -876, -90);
        }

        /// The cabin: room for you and a view on every side. Open at both ends, so you walk in below and out at the top.
        public static void Cabin(Transform at)
        {
            var k = new Kit(); var red = M("#C8322E", 0.5f); void Box(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.identity, Vector2.one, true, true); Box(M("#5A5E64"), 0, -0.06f, 0, 2.9f, 0.12f, 4.4f); Box(red, 0, 2.75f, 0, 3, 0.3f, 4.5f); Box(Shapes.Glow(Shapes.Hex("#FFF4DF")), 0, 2.58f, 0, 1.2f, 0.04f, 2.6f); foreach (int e in new[] { -1, 1 }) { Box(red, e * 1.42f, 0.5f, 0, 0.08f, 1, 4.4f); Box(Town.Fit.HouseGlass, e * 1.42f, 1.8f, 0, 0.05f, 1.6f, 4.4f); foreach (int f in new[] { -1, 1 }) { Box(red, e * 1.42f, 1.3f, f * 2.16f, 0.12f, 2.6f, 0.12f); Box(red, e * 1.05f, 0.5f, f * 2.16f, 0.7f, 1, 0.08f); } k.Tube(M("#C7CCD3", 0.7f), new Vector3(e * 0.5f, 2.9f, 0), new Vector3(0, 5.4f, 0), 0.08f, 6); } Box(M("#3A3E44"), 0, 5.5f, 0, 2.2f, 0.4f, 1.6f); k.Build(at, "Cable car", true, true);
        }

        // ---------- The rest of the valley ----------

        /// The glacier's tongue: walls of blue ice leaning out of the snow.
        void Glace() { var blue = M("#7FBBD6", 0.85f); var pale2 = M("#D5EBF3", 0.7f); var d = new System.Random(8); for (int i = 0; i < 190; i++) { float z = -336 - (float)d.NextDouble() * 540, x = -470 + 40 * Mathf.Sin(z * 0.012f) + ((float)d.NextDouble() - 0.5f) * 84, s = 2 + (float)d.NextDouble() * 4; float y = Height(x, z); var tip = Quaternion.Euler(d.Next(40) - 20, d.Next(180), d.Next(40) - 20); K(x, z).Box(i % 3 == 0 ? pale2 : blue, P(x, y + s * 0.2f, z), new Vector3(s * 1.5f, s * 1.3f, s), tip, Vector2.one, true, true); var foot = new Vector2[4]; for (int c = 0; c < 4; c++) { var o = Quaternion.Euler(0, tip.eulerAngles.y, 0) * new Vector3((c == 0 || c == 3 ? -0.72f : 0.72f) * s, 0, (c < 2 ? -0.47f : 0.47f) * s); foot[c] = new Vector2(x + o.x, z + o.z); } SolidShape(foot, 0.8f); } }

        /// The groomed runs: corduroy snow, poles in their color down both sides, a banner at the bottom.
        void Pistes()
        {
            var groomed = Surf.Get("snow", "#DCE6F2", 0.5f, true); for (int n = 0; n < Runs.Length; n++)
            {
                var run = Runs[n]; var tint = M(run.Color, 0.4f); Vector3 Q(float s, float lat) { var c = Mtn.PointAt(run, s, out var d); c += new Vector2(d.y, -d.x) * lat; return new Vector3(c.x, Height(c.x - OX, c.y - OZ) + 0.14f, c.y); }
                for (float s = 0; s < run.Total - 4; s += 4) for (int j = 0; j < 4; j++) { float a = run.Half * (j / 2f - 1), b = run.Half * ((j + 1) / 2f - 1); Vector3 p = Q(s, a), q = Q(s + 4.1f, a), r = Q(s + 4.1f, b), t = Q(s, b); K(p.x - OX, p.z - OZ).Hill(groomed, p, q, r, t, new Vector2(a, s) * 0.3f, new Vector2(a, s + 4) * 0.3f, new Vector2(b, s + 4) * 0.3f, new Vector2(b, s) * 0.3f); }
                for (float s = 12; s < run.Total - 8; s += 26) foreach (int e in new[] { -1, 1 }) { var p = Q(s, e * (run.Half + 1)); var k = K(p.x - OX, p.z - OZ); k.Cyl(tint, p, 0.05f, 2, 6, false); k.Cyl(M("#F28C28", 0.4f), p + Vector3.up * 1.7f, 0.055f, 0.3f, 6); }
                { var m = Q(run.Total - 6, 0); var k = K(m.x - OX, m.z - OZ); foreach (int e in new[] { -1, 1 }) { var p = Q(run.Total - 6, e * (run.Half - 1)); k.Cyl(steel, p, 0.12f, 5, 8, false); } var a = Q(run.Total - 6, -run.Half + 1); var b = Q(run.Total - 6, run.Half - 1); k.Box(tint, (a + b) / 2 + Vector3.up * 5, new Vector3(0.1f, 1.2f, (b - a).magnitude), Quaternion.LookRotation(b - a), Vector2.one, true, true); foreach (int e in new[] { 0, 180 }) { float yaw = Quaternion.LookRotation(b - a).eulerAngles.y + 90 + e; Letters((a + b) / 2 + Vector3.up * 5 + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.1f, yaw, "ARRIVÉE", "#FFFFFF", 7, 0.9f); } }
                var pts = run.P; for (int i = 0; i + 12 < pts.Length; i += 12) { Vector2 a = pts[i], b = pts[i + 12]; L.Map.Add((Rect.MinMaxRect(Mathf.Min(a.x, b.x) - 6, Mathf.Min(a.y, b.y) - 6, Mathf.Max(a.x, b.x) + 6, Mathf.Max(a.y, b.y) + 6), Shapes.Hex(n == 0 ? "#9CC1F2" : "#8A93A0"), 2)); }
            }
        }

        /// Chalets along both ends of the valley, wood stacked by the door, smoke-black chimneys, a car dug out of the snow.
        IEnumerator Chalets()
        {
            var d = new System.Random(61); int made = 0; for (int side = 0; side < 2; side++) for (int i = 0; i < 26; i++)
            {
                float x = (side == 0 ? 316 : -340) + (side == 0 ? 1 : -1) * (i % 9 * 48 + (float)d.NextDouble() * 12), z = new[] { -20f, -170f, 100f }[i / 9] + (float)d.NextDouble() * 24 - 12; float w = 12 + d.Next(3) * 2, deep = 10 + d.Next(3); if (x < -940 || x > 940) continue; bool ok = true; for (int a = 0; a < 5 && ok; a++) for (int b = 0; b < 5 && ok; b++) ok = !NearWay(x + (w + 6) * (a / 4f - 0.5f), z + (deep + 6) * (b / 4f - 0.5f), 4); if (!ok) continue; if (x > 60 && x < 340 && z > 130) continue;
                House(x - w / 2, z - deep / 2, x + w / 2, z + deep / 2, "chalet", 2 + d.Next(2), 5300 + i + side * 40, 15, -1, false); { float lx = x + w / 2 + 1, lz = z; Town.EuroThing(L, P(lx, lz), 2, 1.6f, (k, p) => { for (int a = 0; a < 5; a++) for (int b = 0; b < 8 - a % 2; b++) k.Tube(timber, p + new Vector3(-0.35f, 0.14f + a * 0.25f, -1 + b * 0.27f + a % 2 * 0.13f), p + new Vector3(0.35f, 0.14f + a * 0.25f, -1 + b * 0.27f + a % 2 * 0.13f), 0.13f, 7); k.Box(snow, p + Vector3.up * 1.42f, new Vector3(1, 0.16f, 2.3f), 0, 1, true, true); }); Solid(lx - 0.5f, lz - 1.1f, lx + 0.5f, lz + 1.1f); } Drift(x - w / 2 - 0.4f, z - deep / 2, x - w / 2 - 0.4f, z + deep / 2, 0.7f); if (i % 3 == 0) Town.EuroCar(L, P(x - 2, z - deep / 2 - 3.4f), 90, 0); if (++made % 6 == 0) yield return null;
            }
        }

        protected override void Spots()
        {
            Counter("fondue", -7, -140, "LA CALÈCHE", "#F6EBD2", "#7A1F24"); Counter("cafe", 60, -36, "CAFÉ BALMAT", "#F6EBD2", "#4A2E1C"); Counter("bakery", -104, -80, "AUX PETITS GOURMANDS", "#F6EBD2", "#7A4A22"); Counter("crepe", 0, -160, "CRÊPERIE BRETONNE", "#FFFFFF", "#1F4E8C"); Counter("wine", -200, -60, "CAVE DU MONT-BLANC", "#F6EBD2", "#5A1F2C"); Counter("bistro", 100, 151, "BRASSERIE DE LA GARE", "#F6EBD2", "#1B2F4A"); Counter("cafe", CableX + 20, -264, "LE CHOUCAS", "#F6EBD2", "#C8322E");
            Doors["biz-guides"] = FrontDoor(3, -110, "COMPAGNIE DES AIGUILLES", "#F6EBD2", "#7A1F24"); Doors["alpschalet"] = FrontDoor(500, -140, "CHALET BLANC", "#F6EBD2", "#4A2E1C", true); Stroll(-101, -230, -101, 30); Stroll(3, -230, 3, 34); Stroll(-290, -36, -110, -36); Stroll(128, 156, 6, 156); Stroll(-90, -250, 60, -250);
        }
    }
}
