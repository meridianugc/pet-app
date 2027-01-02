using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Gothenburg: the wide avenue up to Poseidon, the moat with the fish market that looks like a church, the wooden
    /// quarter of Haga under its crowned fort, the opera and the tall ship at the harbor, and Liseberg's wheel and coaster.
    public class Gothenburg : EuroCity
    {
        public override string Id => "gothenburg"; public override string Name => "Gothenburg";
        public override string Language => "Swedish"; public override string Hello => "Hej!"; public override string Thanks => "Tack!";
        public override Vector2 Origin => new Vector2(-3000, -12600);
        public override Rect Ground => Rect.MinMaxRect(-800, -800, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-440, -560, 560, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "gothenburg"; protected override string Grand => "palace";
        protected override string LookAt(float x, float z) => x < -170 && z < -205 && z > -440 ? "haga" : Look;
        protected override (int, int) Floors(float x, float z) => x < -170 && z < -205 && z > -440 ? (3, 3) : (4, 6);
        protected override string Paving => "#77736D"; protected override string Grass => "#7F9F55"; protected override string Awning => "#1F5C99";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Birch;
        protected override float WaterY(float x, float z) => Sea0;
        const float Sea0 = -2.4f, Shore = -440, CanS = -115, CanN = -101, HillX = -210, HillZ = -688;
        Material granite, copper, red;

        protected override string[] UpNames => new[] { "Skeppsbron", "Magasinsgatan", "Västra Hamngatan", "Korsgatan", "Östra Hamngatan", "Kungsportsavenyn", "Södra Vägen", "Skånegatan", "Burgårdsgatan", "Sankt Sigfridsgatan", "Örgrytevägen", "Danska Vägen" };
        protected override string[] AcrossNames => new[] { "Nils Ericsonsgatan", "Postgatan", "Kronhusgatan", "Köpmansgatan", "Kungsgatan", "Drottninggatan", "Södra Hamngatan", "Rosenlundsgatan", "Vasagatan", "Haga Nygata", "Engelbrektsgatan", "Linnégatan", "Eklandagatan" };

        protected override float Land(float x, float z)
        {
            float h = 36 * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(26, 114, new Vector2(x - HillX, z - HillZ).magnitude)); return z > -568 || x < Shore + 8 ? 0 : h;
        }

        protected override void Plan()
        {
            Up(-433, 14, -350, 9, -264, 14, -176, 9, -92, 14, 0, 20, 92, 14, 228, 14, 320, 9, 412, 14, 486, 9, 553, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 66, 9, -20, 14, -94, 12, -122, 12, -200, 14, -280, 9, -360, 9, -440, 14, -553, 14);
            Wet(-800, -800, Shore, 872); Wet(Shore, CanS, 800, CanN);
            Take(-85, -546, 85, -447); Take(-171.5f, -193, -99, -128); Take(-171.5f, -88, -99, -27); Take(419, -433, 546, -207); Take(-426, 158, -354.5f, 243.5f); Take(-426, 252.5f, -354.5f, 434);
            District("Götaplatsen", -85, -546, 85, -447); District("Rosenlund", -172, -193, -99, -128); District("Gustaf Adolfs Torg", -172, -88, -99, -27); District("Liseberg", 419, -433, 546, -207); District("Lilla Bommen", -440, 158, -350, 434); District("Haga", -433, -440, -176, -200); District("Skansen Kronan", -340, -800, -90, -566); District("Göta älv", -800, -800, Shore, 872);
            Sight("Götaplatsen", 0, -456, 180); Sight("Feskekôrka", -110, -134, -120); Sight("Gustaf Adolfs Torg", -135, -34, 180); Sight("Liseberg", 482, -200, 180); Sight("Operan and Lilla Bommen", -390, 247, 0); Sight("Haga", -264, -278, -90); Sight("Skansen Kronan", HillX + 16, HillZ + 18, 0);
            Road("Skanstorget", Town.WayCountry, 6, false, -264, -556, -264, -590, -300, -640, -290, -716, -228, -744, -170, -720, HillX + 24, HillZ + 6); Road("Riksväg 40", Town.WayCountry, 8, true, 556, -200, 680, -200, 740, -260, 794, -260); Road("Säröleden", Town.WayCountry, 7, true, 92, -556, 92, -660, 160, -740, 160, -794); Road("Lundbyleden", Town.WayCountry, 7, true, 412, 446, 412, 620, 480, 760, 480, 866);
            Paint("#BFD3A2", -80, -546, 80, -500); Paint("#F3D9B0", 419, -433, 546, -207);
        }

        protected override IEnumerator Sights()
        {
            granite = EuroTex.Stone("#8E8A86", 1.1f); copper = Surf.Get("brushed", "#6E9C8A", 0.5f) ?? M("#6E9C8A", 0.35f); red = M("#C8322E", 0.45f);
            Harbor(); yield return null; Canal(); yield return null; Gotaplatsen(); yield return null; Fish(); yield return null; Torg(); yield return null; Bommen(); yield return null; Opera(); yield return null; Liseberg(); yield return null; Kronan(); yield return null;
        }

        void Harbor()
        {
            Sea(Rect.MinMaxRect(-800, -800, Shore, 872), Sea0); Quay(Shore, -800, 872, -1, Sea0, true, (CanS, CanN)); TallShip(-462, Sea0, 200, 0, "#F2EFE6", "#C9A24A", 62, 4);
            Letters(P(-452.6f, Sea0 + 2.4f, 196), 90, "VIKING", "#1E3A5F", 9, 0.9f);
            // Across the river: the yard crane, the ferries and the skerries.
            var k = K(-690, 60); var yellow = M("#D9782E", 0.45f); B(k, granite, -760, -640, Sea0 - 1, 0.6f, 20, 100); foreach (float x in new[] { -742f, -662f }) foreach (float z in new[] { 40f, 80f }) { k.Tube(yellow, P(x, 0.6f, z), P(x + (x < -700 ? 5 : -5), 84, z), 2.2f, 8, true, 1.5f); for (int i = 0; i < 5; i++) k.Tube(yellow, P(x, 10 + i * 15, 40), P(x, 24 + i * 15, 80), 0.5f, 5); } B(k, yellow, -775, -629, 82, 91, 52, 68); for (int i = 0; i < 14; i++) k.Tube(red, P(-774 + i * 10.4f, 82, 51.8f), P(-764 + i * 10.4f, 91, 51.8f), 0.4f, 4); foreach (float z in new[] { 43f, 77f }) B(k, yellow, -745, -659, 80, 84, z - 3, z + 3); B(k, white, -716, -704, 76, 82, 54, 66); foreach (float z in new[] { 57f, 63f }) k.Tube(iron, P(-710, 76, z), P(-710, 40, z), 0.18f, 5); B(k, red, -713, -707, 37, 40, 55, 65);
            Letters(P(-702, 86.5f, 68.3f), 0, "ERIKSBERG", "#F6F7F9", 60, 6); for (int i = 0; i < 8; i++) { float x = -770 + i * 15; B(k, i % 2 == 0 ? brick : M("#D9B46A"), x, x + 13, 0.6f, 14 + i * 7 % 3 * 3, 96, 100); }
            Ship(P(-450, Sea0, 600), 180, "#F4F4F0", "#2F7A5A", 74); Ship(P(-560, Sea0, -260), 8, "#F4F4F0", "#1F4E8C", 62); Ship(P(-600, Sea0, 420), 172, "#F4F4F0", "#C8322E", 80);
            var rock = Surf.Get("ashlar", "#8F8A82", 0.6f) ?? granite; var r = new System.Random(31); for (int i = 0; i < 46; i++) { float x = -780 + (float)r.NextDouble() * 280, z = -780 + (float)r.NextDouble() * 360, s = 5 + (float)r.NextDouble() * 12; K(x, z).Dome(rock, P(x, Sea0 - 0.4f, z), s, s * 0.32f, 9, 3); if (i % 9 == 0) { var q = At(x, z, 40 * i); var kk = K(x, z); q.Box(kk, M("#8E2A20", 0.1f), -2.4f, 2.4f, 0, 2.6f, -1.8f, 1.8f); kk.Gable(roof, M("#8E2A20", 0.1f), q.W(0, 2.6f, 0), 4.8f, 3.6f, 1.3f, q.Yaw, 0.3f); } }
            // The promenade.
            for (float z = -540; z < 430; z += 24) if (z < CanS - 8 || z > CanN + 8) { Town.EuroLamp(L, P(-437.2f, z), 2, 0); }
            Stroll(-435.6f, -540, -435.6f, CanS - 4); Stroll(-435.6f, CanN + 4, -435.6f, 430);
        }

        void Canal()
        {
            var b = new List<Rect>(); foreach (var (x, w) in new[] { (-433f, 13f), (-350f, 9f), (-264f, 14f), (-176f, 9f), (-92f, 14f), (0f, 20f), (92f, 14f), (228f, 14f), (320f, 9f), (412f, 14f), (486f, 9f), (553f, 14f) }) b.Add(Bridge(null, x, w, CanS, CanN, Sea0, 1, "#8E8A86")); River(Shore, 800, CanS, CanN, Sea0, b, false);
            // Flat sightseeing boats that slip under the low bridges.
            for (int i = 0; i < 5; i++) { float x = -310 + i * 165, z = i % 2 == 0 ? -105 : -111; int n = i; Town.EuroThing(L, P(x, Sea0 + 0.2f, z), 9, 3, (k, p) => { var q = Quaternion.Euler(0, 90, 0); Town.EuroHull(k, p, q, M("#F4F4F0", 0.5f), wood, 17, 3.6f, 0.9f, 0.3f, 0.2f); for (int j = 0; j < 9; j++) foreach (int e in new[] { -1, 1 }) k.Box(M(n % 2 == 0 ? "#1F5C99" : "#C8322E"), p + new Vector3(-6 + j * 1.4f, 1.05f, e * 0.9f), new Vector3(0.5f, 0.5f, 1.4f)); }); }
            for (float x = -420; x < 540; x += 26) { bool near = b.Exists(r => x > r.xMin - 5 && x < r.xMax + 5); if (near) continue; Town.EuroLamp(L, P(x, CanN + 1.4f), 2, 90); Town.EuroLamp(L, P(x + 9, CanS - 1.4f), 2, 90); }
            Stroll(-420, -90, 540, -90); Stroll(-420, -126.5f, 540, -126.5f);
        }

        /// The top of the avenue: Poseidon with his fish and bowl, the museum's seven arches, the theater and the concert hall.
        void Gotaplatsen()
        {
            Piazza(-85, -546, 85, -447, 12, "#8E8A82", "#C9C4BA"); var buff = EuroTex.Brick("#D0B078"); var k = K(0, -530); var s = At(0, -520, 180); for (int i = 0; i < 6; i++) s.Box(k, granite, -40, 40, i * 0.5f, i * 0.5f + 0.5f, -9 + i * 1.5f, 0); s.Solid(-40, 40, -9.2f, 0); s.Box(k, buff, -38, 38, 0, 29, 1.6f, 24); s.Solid(-38, 38, 0, 24);
            Town.EuroArches(k, buff, s.W(-38, 3, 0), s.W(38, 3, 0), 21, 7, 0.68f, 13, 1, 1.5f, dark, pale); s.Box(k, buff, -38, 38, 24, 29, 0, 1.6f); s.Box(k, pale, -38.6f, 38.6f, 28.6f, 29.6f, -0.6f, 24); for (int i = 0; i < 7; i++) s.Box(k, warm, -32.6f + i * 10.86f - 1.4f, -32.6f + i * 10.86f + 1.4f, 4, 12, 1.5f, 1.58f);
            foreach (int e in new[] { -1, 1 }) { var side = e < 0 ? "KONSERTHUSET" : "STADSTEATERN"; float x0 = e < 0 ? -84 : 58, x1 = e < 0 ? -58 : 84; var kk = K((x0 + x1) / 2, -490); B(kk, buff, x0, x1, 0, 18, -516, -466); Solid(x0, -516, x1, -466); var f = At(e < 0 ? x1 : x0, -491, e < 0 ? -90 : 90); for (int i = 0; i < 8; i++) f.Box(kk, pale, -21 + i * 6 - 0.6f, -21 + i * 6 + 0.6f, 0, 14, -1.6f, -0.4f); f.Box(kk, pale, -24, 24, 14, 15.4f, -2, 0); for (int i = 0; i < 7; i++) f.Box(kk, Town.Fit.HouseGlass, -18 + i * 6 - 2, -18 + i * 6 + 2, 0.6f, 12, -0.12f, 0); f.Solid(-22, 22, -1.7f, 0); Letters(f.W(0, 16.4f, -0.2f), f.Yaw + 180, side, "#3B3128", 24, 1.4f); }
            var bronze = M("#4F6B5C", 0.5f); var kp = K(0, -484); var c = P(0, 0, -484); kp.Cyl(granite, c, 12, 0.5f, 32); kp.Ring(granite, c, 11, 1.2f, 32); kp.Ring(granite, c, 10.5f, 1.2f, 32, 0, 360, true); kp.Disc(water, c + Vector3.up * 0.95f, 10.6f, 28, 0.2f); kp.Cyl(granite, c + Vector3.up * 0.5f, 2.2f, 2.2f, 12); Town.EuroStatue(kp, bronze, c + Vector3.up * 2.7f, 7, 0, 2); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Town.EuroStatue(kp, bronze, c + o * 9 + Vector3.up * 0.9f, 1.5f, -a * Mathf.Rad2Deg + 90, i); for (int j = 0; j < 5; j++) kp.Tube(M("#E6F1F4", 0.8f), c + o * (3 + j) + Vector3.up * (1 + Mathf.Sin((j + 0.5f) / 5 * Mathf.PI) * 1.6f), c + o * (4 + j) + Vector3.up * (1 + Mathf.Sin((j + 1.2f) / 5 * Mathf.PI) * 1.6f), 0.06f, 4, false); }
            foreach (var (a, d) in new[] { (12f, 4.6f), (4.6f, 12f), (9f, 9f) }) Solid(-a, -484 - d, a, -484 + d); foreach (int e in new[] { -1, 1 }) { Trees(Town.EuroPlant.Linden, 9, e * 52, -452, e * 40, -452, e * 28, -452); Benches(e * 24, -500, e * 24, -466, 3, 90); Lamps(e * 46, -510, e * 46, -460, 4); } Stroll(-44, -506, 44, -506); Stroll(-18, -500, -18, -450); Stroll(18, -500, 18, -450);
            for (float z = -430; z < -210; z += 26) foreach (int e in new[] { -1, 1 }) if (Mathf.Abs(z + 280) > 10 && Mathf.Abs(z + 360) > 10) Cafes(e * 11.4f, z, e * 11.4f, z + 5, 2);
        }

        /// The fish market: a yellow church for herring, all roof and pointed windows.
        void Fish()
        {
            Piazza(-171.5f, -193, -99, -128, 9, "#85807A", "#C9C4BA"); var s = At(-162, -154, 90); var k = K(-135, -154); var wall = EuroTex.Brick("#D9BE88"); s.Box(k, wall, -9, 9, 0, 5, 0, 48); s.Solid(-9, 9, 0, 48); s.Box(k, granite, -9.2f, 9.2f, 0, 0.8f, -0.2f, 48.2f); k.Gable(roof, wall, s.W(0, 5, 24), 48, 18, 13, s.Yaw + 90, 0.8f, 0.4f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float v = 7 + i * 11.4f; var d = s.In(e * 9, 0, v, e < 0 ? 90 : -90); d.Box(k, wall, -2.4f, 2.4f, 4, 9, -0.2f, 5); k.Gable(roof, wall, d.W(0, 9, 2.4f), 5.2f, 5, 4.4f, d.Yaw + 90, 0.4f, 0.4f); Opening(k, d, 0, 3.6f, 2.6f, 6.4f, true, pale, Town.Fit.HouseGlass, 0.3f); foreach (float u in new[] { -5.2f, 5.2f }) if (v + u < 46 && v + u > 2) Opening(k, d, u, 1.2f, 1.6f, 2.8f, true, pale, dark, 0.2f); }
            foreach (var f in new[] { s, s.In(0, 0, 48, 180) }) { Opening(k, f, 0, 0.3f, 3.4f, 5, true, pale, wood, 0.5f); Opening(k, f, 0, 7, 4.4f, 7, true, pale, Town.Fit.HouseGlass, 0.3f); foreach (int e in new[] { -1, 1 }) Opening(k, f, e * 5.8f, 1.2f, 1.6f, 3, true, pale, dark, 0.2f); Letters(f.W(0, 6.1f, -0.24f), f.Yaw + 180, "FESKEKÔRKA", "#1E3A5F", 7, 0.8f); }
            for (int i = 0; i < 4; i++) { float x = -160 + i * 14; var b = At(x, -183, 180); b.Box(k, wood, -2.4f, 2.4f, 0, 0.9f, 0, 1.4f); b.Box(k, M("#DCEBF0", 0.6f), -2.3f, 2.3f, 0.9f, 1, 0.05f, 1.35f); for (int j = 0; j < 9; j++) k.Tube(M(j % 3 == 0 ? "#E8926A" : "#A9B4BC", 0.6f), b.W(-2 + j * 0.5f, 1.05f, 0.3f), b.W(-1.8f + j * 0.5f, 1.05f, 1.1f), 0.1f, 6, true, 0.03f); foreach (int e in new[] { -1, 1 }) k.Tube(white, b.W(e * 2.3f, 0, 0.7f), b.W(e * 2.3f, 2.8f, 0.7f), 0.05f, 5); b.Box(k, i % 2 == 0 ? M("#1F5C99") : white, -2.8f, 2.8f, 2.8f, 2.9f, -0.6f, 2); b.Solid(-2.4f, 2.4f, 0, 1.4f); Someone(x, 0.02f, -186, 0); }
            Lamps(-166, -170, -104, -170, 4); Trees(Town.EuroPlant.Birch, 9, -104, -186, -104, -142); Stroll(-166, -176, -104, -176); Cafes(-160, -133, -120, -133, 5);
        }

        void Torg()
        {
            Piazza(-171.5f, -88, -99, -27, 10, "#85807A", "#C9C4BA"); House(-171.5f, -87, -154, -28, "palace", 3, 811, 15, 2); House(-116, -87, -99, -28, "palace", 3, 813, 15, 5); var k = K(-135, -58); var bronze = M("#4B5B4E", 0.5f); k.Block(granite, P(-135, 0, -60), new Vector3(5, 0.6f, 5)); k.Block(granite, P(-135, 0.6f, -60), new Vector3(2.6f, 4, 2.6f)); Town.EuroStatue(k, bronze, P(-135, 4.6f, -60), 4.4f, 180, 1); Solid(-137.5f, -62.5f, -132.5f, -57.5f);
            Lamps(-150, -80, -150, -36, 3); Lamps(-120, -80, -120, -36, 3); Benches(-147, -74, -147, -42, 3, 90); Cafes(-124, -78, -124, -40, 4); Stroll(-142, -84, -142, -30); Someone(-133, 0.02f, -52, 180); Someone(-131.8f, 0.02f, -52.4f, 260);
        }

        /// The red and white tower everyone calls the lipstick.
        void Bommen()
        {
            Piazza(-426, 158, -354.5f, 243.5f, 11, "#8A8680", "#C9C4BA"); var k = K(-384, 200); float x = -384, z = 206; for (int i = 0; i < 22; i++) { float y = i * 4, w = 13 + Mathf.Max(0, 4 - i) * 0.6f, d = 10; if (i > 17) { w -= (i - 17) * 1.8f; d -= (i - 17) * 1.2f; } var m = i % 7 < 2 ? red : white; B(k, m, x - w, x + w, y, y + 1.6f, z - d, z + d); B(k, glass, x - w + 0.2f, x + w - 0.2f, y + 1.6f, y + 4, z - d + 0.2f, z + d - 0.2f); for (float u = -w; u <= w + 0.1f; u += w / 5) foreach (int e in new[] { -1, 1 }) B(k, m, x + u - 0.15f, x + u + 0.15f, y + 1.6f, y + 4, z + e * d - 0.15f, z + e * d + 0.15f); }
            B(k, red, x - 5, x + 5, 88, 93, z - 5, z + 5); k.Tube(steel, P(x, 93, z), P(x, 106, z), 0.3f, 6, true, 0.08f); Solid(x - 15.5f, z - 10, x + 15.5f, z + 10); Town.EuroArches(k, white, P(x - 8, 0, z - 10.1f), P(x + 8, 0, z - 10.1f), 5.4f, 3, 0.7f, 3, 1, 0.3f, dark, red); Lamps(-420, 164, -420, 236, 4); Benches(-416, 170, -416, 230, 4, 90); Trees(Town.EuroPlant.Birch, 9, -404, 166, -392, 166, -376, 166, -364, 166); Stroll(-412, 162, -412, 240); Stroll(-420, 180, -360, 180);
        }

        /// The opera: a white ship of a building with sails of glass.
        void Opera()
        {
            Piazza(-426, 252.5f, -354.5f, 434, 14, "#8A8680", "#C9C4BA"); var k = K(-390, 330); var kn = K(-390, 410); var shell = M("#E9E6DF", 0.4f); var orange = M("#B5623A", 0.35f); { var s = At(-389, 286, 0); Hollow(k, shell, s, -25, 25, 0, 114, 13, 21, 36, 12.4f); Playhouse(k, s, 21, 36, 12.4f, 1.6f, shell, "#B5502E", "#EFE9DC", 3, "I KVÄLL: HOLLÄNDAREN", "GARDEROB"); Solid(-414, 400, -364, 412); } B(kn, shell, -404, -374, 13, 34, 340, 396); B(k, orange, -412, -366, 13, 16, 290, 338); B(kn, glass, -414, -364, 0.4f, 11, 400, 412); for (int i = 0; i <= 10; i++) B(kn, steel, -414 + i * 5 - 0.12f, -414 + i * 5 + 0.12f, 0, 11.6f, 411.8f, 412.2f);
            for (int i = 0; i < 6; i++) { float x = -412 + i * 8; k.Tri(glass, P(x, 13, 292), P(x + 3, 27 - i * 1.6f, 300), P(x + 6, 13, 336), Vector2.zero, Vector2.up, Vector2.right); k.Tri(glass, P(x + 6, 13, 336), P(x + 3, 27 - i * 1.6f, 300), P(x, 13, 292), Vector2.right, Vector2.up, Vector2.zero); k.Tube(steel, P(x, 13, 292), P(x + 3, 27 - i * 1.6f, 300), 0.18f, 6); k.Tube(steel, P(x + 3, 27 - i * 1.6f, 300), P(x + 6, 13, 336), 0.18f, 6); }
            Windows(k, -414, -391.8f, 286, 4, 1, 10, 4); Windows(k, -386.2f, -364, 286, 4, 1, 10, 4); Letters(P(-389, 12, 285.6f), 180, "GÖTEBORGSOPERAN", "#5A3A2A", 26, 1.3f); Lamps(-420, 262, -360, 262, 5); Benches(-420, 300, -420, 400, 6, 90); Trees(Town.EuroPlant.Linden, 9, -358.5f, 300, -358.5f, 330, -358.5f, 360, -358.5f, 390, -358.5f, 418); Fountain(-389, 270, 5, 0); Stroll(-418, 258, -418, 428); Stroll(-420, 278, -360, 278);
        }

        /// Liseberg: green and pink gates, the wheel, a wooden coaster, the carousel and booths of chocolate wheels.
        void Liseberg()
        {
            Piazza(419, -433, 546, -207, 10, "#B7A79C", "#E9DFCB"); K(482, -300).Ground(lawn, L.R(424, -428, 541, -262), 0.024f, 0.1f); var path = EuroTex.Slabs("#C98A72"); K(482, -340).Ground(path, L.R(478, -428, 487, -207), 0.03f, 0.5f); K(482, -300).Ground(path, L.R(424, -290, 541, -282), 0.032f, 0.5f);
            var k = K(482, -212); var pink = M("#E58BA0", 0.35f); var g = M("#2F7A55", 0.35f); foreach (int e in new[] { -1, 1 }) { float x = 482.5f + e * 9; B(k, pink, x - 2, x + 2, 0, 9, -216, -212); foreach (float y in new[] { 3f, 6f, 9f }) B(k, white, x - 2.3f, x + 2.3f, y - 0.2f, y + 0.2f, -216.3f, -211.7f); CopperTop(k, g, P(x, 9.2f, -214), 2.2f, 8); Solid(x - 2, -216, x + 2, -212); float a = e < 0 ? 419 : 493.5f, b = e < 0 ? 471.5f : 546; B(k, g, a, b, 0, 2.6f, -214.4f, -213.6f); for (float q = a + 2; q < b; q += 4) B(k, white, q - 0.2f, q + 0.2f, 0, 3, -214.6f, -213.4f); Solid(a, -214.4f, b, -213.6f); }
            for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 14, b = a + Mathf.PI / 14; Vector3 C(float t, float r) => P(482.5f - Mathf.Cos(t) * r, 6 + Mathf.Sin(t) * r * 0.45f, -214); k.Tube(g, C(a, 7), C(b, 7), 0.25f, 6, false); k.Tube(g, C(a, 9), C(b, 9), 0.25f, 6, false); k.Tube(white, C(a, 7), C(b, 9), 0.1f, 4, false); k.Box(glow, C(a, 9.3f), Vector3.one * 0.25f); } Letters(P(482.5f, 11.6f, -213.5f), 0, "LISEBERG", "#E58BA0", 13, 2);
            Wheel(452, -246, 22, "#F1ECE0", "#C8322E", "#2F7A55", "#E8B93A", "#E58BA0"); Coaster(482, -380, 52, 40, 21, "#C8322E", "#2F7A55"); Carousel(516, -246, "#E58BA0", "#F4EEDF");
            { var kt = K(482, -380); var at = P(502, 0, -380); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) kt.Tube(white, at + new Vector3(e * 2, 0, f * 2), at + new Vector3(e * 2, 96, f * 2), 0.26f, 6); for (int i = 0; i < 24; i++) for (int q = 0; q < 4; q++) { var t = Quaternion.Euler(0, q * 90, 0); kt.Tube(i % 4 < 2 ? red : white, at + t * new Vector3(-2, i * 4, 2), at + t * new Vector3(2, i * 4 + 4, 2), 0.1f, 4, false); } kt.Cyl(red, at + Vector3.up * 96, 3.6f, 1.4f, 14); kt.Cyl(g, at + Vector3.up * 97.4f, 3, 5, 10, true, 0.5f, 0.1f); kt.Cyl(dark, at + Vector3.up * 34, 3.6f, 1.6f, 16); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; kt.Box(M(i % 2 == 0 ? "#E8B93A" : "#C8322E", 0.4f), at + new Vector3(Mathf.Cos(a) * 4, 35, Mathf.Sin(a) * 4), new Vector3(0.6f, 1.6f, 0.9f), -a * Mathf.Rad2Deg, 0.5f, true, true); } Solid(499.6f, -382.4f, 504.4f, -377.6f); }
            for (int i = 0; i < 5; i++) { Booth(432 + i * 9, -274, 0, i % 2 == 0 ? "#C8322E" : "#2F7A55"); Booth(498 + i * 9, -274, 0, i % 2 == 0 ? "#E8B93A" : "#E58BA0"); } for (float x = 428; x < 540; x += 12) if (Mathf.Abs(x - 482) > 7) { Trees(Town.EuroPlant.Cherry, 6, x, -296); Town.EuroTree(L, P(x + 6, -294), Town.EuroPlant.Flowers, 1); } Lamps(475, -424, 475, -222, 9); Lamps(490, -424, 490, -222, 9); Benches(472, -330, 472, -300, 2, 90); Stroll(482, -426, 482, -208); Stroll(480, -426, 480, -208); Stroll(426, -286, 540, -286); Stroll(430, -224, 540, -224);
        }

        /// The fort on the hill: eight thick sides of granite under a copper roof with a golden crown.
        void Kronan()
        {
            float y = Height(HillX, HillZ); var k = K(HillX, HillZ); var at = P(HillX, y, HillZ); k.Cyl(granite, at - Vector3.up, 13.5f, 6, 8, false, 0.5f, 12.4f); k.Cyl(granite, at + Vector3.up * 5, 12.4f, 9, 8, false); k.Cyl(pale, at + Vector3.up * 13.4f, 13.2f, 1, 8); k.Cyl(copper, at + Vector3.up * 14.4f, 13, 5.5f, 8, false, 0.5f, 5); k.Cyl(pale, at + Vector3.up * 19.9f, 4.6f, 3, 8, false); k.Cyl(copper, at + Vector3.up * 22.9f, 5.2f, 2.4f, 8, false, 0.5f, 2.2f); var crown = at + Vector3.up * 25.3f; k.Ring(gold, crown, 2.2f, 1, 20); k.Ring(gold, crown, 2.1f, 1, 20, 0, 360, true); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Tube(gold, crown + o * 2.2f + Vector3.up, crown + o * 1.5f + Vector3.up * 2.6f, 0.18f, 5); k.Tube(gold, crown + o * 1.5f + Vector3.up * 2.6f, crown + Vector3.up * 3, 0.16f, 5); } k.Dome(gold, crown + Vector3.up * 3, 0.6f, 0.9f, 10, 4);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + Mathf.PI / 8; var n = new Site(L, at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 11.5f, -a * Mathf.Rad2Deg - 90); n.Box(k, dark, -0.9f, 0.9f, 7, 8.6f, -0.1f, 0.2f); n.Box(k, pale, -1.3f, 1.3f, 8.6f, 9.1f, -0.2f, 0.2f); if (i % 2 == 0) { n.Box(k, dark, -0.7f, 0.7f, 11, 12.2f, -0.1f, 0.2f); } } var door = new Site(L, at + new Vector3(12.4f, 0, 0) * 0.98f, -90); Opening(k, door, 0, 0.1f, 3, 4.6f, false, pale, wood, 0.8f);
            SolidPoly(HillX, HillZ, 13.2f, 8, 0); for (int i = 0; i < 6; i++) { float a = (30 + i * 24) * Mathf.Deg2Rad, x = HillX + Mathf.Cos(a) * 22, z = HillZ + Mathf.Sin(a) * 22; if (i % 2 == 0) Town.EuroBenchAt(L, G(x, z), 90 - (30 + i * 24), true); else { var c = G(x, z); k.Tube(iron, c + Vector3.up * 0.9f, c + new Vector3(Mathf.Cos(a) * 2.4f, 1.1f, Mathf.Sin(a) * 2.4f), 0.24f, 10, true, 0.17f); L.Solid(new Rect(c.x - 0.6f, c.z - 0.6f, 1.2f, 1.2f)); } }
            Grove(HillX, HillZ, 34, 105, 70, 5, Town.EuroPlant.Linden, Town.EuroPlant.Birch);
        }

        /// The station: brown brick and pointed gables, with timber inside.
        protected override Material HallWall => EuroTex.Brick("#A8794E"); protected override Material HallTrim => EuroTex.Stone("#DCCDB0"); protected override float HallHigh => 14;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            Town.EuroLedge(k, HallTrim, P(x0, 9, z), P(x1, 9, z), 0.6f, 0.5f); Windows(k, x0, x1, z, 16, 10, H - 1, 2.4f); foreach (float x in new[] { x0 + 9, SX, x1 - 9 }) { float w = x == SX ? 17 : 9; B(k, HallWall, x - w, x + w, H, H + 3, z - 0.3f, z + 8); k.Gable(copper0, HallWall, P(x, H + 3, z + 3.85f), 8.3f, w * 2, w * 0.8f, 90, 0.4f); var s = At(x, z - 0.3f, 0); Rose(k, s, 0, H + 3 + w * 0.26f, w * 0.2f, HallTrim, dark); foreach (int e in new[] { -1, 1 }) { B(k, HallWall, x + e * w - 1, x + e * w + 1, 9.6f, H + 5, z - 0.8f, z + 1); k.Cyl(copper0, P(x + e * w, H + 5, z), 1.4f, 3, 4, false, 0.5f, 0.05f); } }
            Letters(P(SX, H + 1.4f, z - 0.42f), 180, "GÖTEBORG CENTRALSTATION", "#F3EBDA", 28, 1.3f);
        }
        Material copper0 => Surf.Get("brushed", "#6E9C8A", 0.5f) ?? M("#6E9C8A", 0.35f);

        protected override void Spots()
        {
            Counter("fika", -264, -284, "CAFÉ HUSAREN", "#F6EBD2", "#5B3A2A"); Counter("fika", 14, -290, "DA MATTEO", "#F6EBD2", "#2E3B47"); Counter("meatballs", 16, -370, "RESTAURANG GÅRDA", "#FFFFFF", "#8E2A20"); Counter("fika", -100, 60, "BRÖDERNAS KAFFE", "#F6EBD2", "#1F5C99"); Counter("meatballs", -350, -30, "MAGASINET", "#FFFFFF", "#2F5D46"); Counter("fika", 236, 60, "KANELBULLEN", "#FFFFFF", "#C9643A");
            Doors["biz-rokeri"] = FrontDoor(-87, 100, "MAJORNA RÖKERI", "#F2F0EA", "#1F4E7A"); Doors["home6"] = FrontDoor(-90, -200, Norrhamn.HomeNames[6], "#F2F0EA", "#2B2F36", true); Stroll(12, -430, 12, -140); Stroll(-12, -430, -12, -140); Stroll(-420, -275, -180, -275); Stroll(-87, -80, -87, 430); Stroll(-420, -14, 540, -14); Stroll(97, -80, 97, 430);
        }
    }
}
