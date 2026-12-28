using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Paris: cream stone and zinc roofs along wide avenues, the Seine with its island and its bridges, the iron tower you
    /// climb (CityParisTower.cs), the arch at the top of the avenue, the museum round its glass pyramid with a gallery you
    /// walk through (CityParisMuseum.cs), the opera, two domes, the white church on its hill and the bones under it all.
    public partial class Paris : EuroCity
    {
        public override string Id => "paris"; public override string Name => "Paris";
        public override string Language => "French"; public override string Hello => "Bonjour !"; public override string Thanks => "Merci !";
        public override Vector2 Origin => new Vector2(-6000, -12600);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-640, -560, 640, 448);
        protected override float SX => 320; protected override float SZ => 272;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "LOCATION";
        protected override string Look => "parisian"; protected override string Grand => "haussmann";
        protected override string LookAt(float x, float z) => z > -206 && z < -132 && x > 124 && x < 436 || z < -250 && z > -334 && x > 48 || z > 158 && x < -353 ? "old paris" : Look;
        protected override (int, int) Floors(float x, float z) => LookAt(x, z) == Look ? (5, 6) : (4, 5);
        protected override string Paving => "#77736C"; protected override string Grass => "#93A45A"; protected override string Awning => "#8E1F24";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Plane; protected override Town.EuroPlant YardTree => Town.EuroPlant.Linden;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Linden, Town.EuroPlant.Plane, Town.EuroPlant.Bush);
        protected override string TicketSign => "BILLETS"; protected override string CafeSign => "CAFÉ";
        protected override string[] Posters => new[] { "NICE", "CHAMONIX", "MILAN", "LONDRES", "BRUXELLES", "BARCELONE", "ZURICH", "BERLIN" };
        protected override float WaterY(float x, float z) => Seine;
        const float Seine = -4, RivS = -132, RivN = -84, ArmS = -236, ArmN = -206, IsleW = 124, IsleE = 436, BankW = 100, BankE = 460;
        Material zinc, sand, ash, bronze;

        protected override string[] UpNames => new[] { "Boulevard Exelmans", "Avenue Kléber", "Avenue de la Grande Armée", "Avenue Montaigne", "Avenue Matignon", "Boulevard Malesherbes", "Rue Royale", "Avenue de l'Opéra", "Rue Richelieu", "Boulevard de Sébastopol", "Rue de Lyon", "Boulevard Diderot", "Rue Oberkampf", "Boulevard Voltaire", "Avenue de la Nation" };
        protected override string[] AcrossNames => new[] { "Boulevard de Clichy", "Rue Lepic", "Rue La Fayette", "Boulevard Haussmann", "Rue Saint-Honoré", "Avenue des Champs-Élysées", "Quai de la Mégisserie", "Quai d'Orsay", "Quai de la Tournelle", "Boulevard Saint-Germain", "Rue des Écoles", "Rue de Vaugirard", "Rue Daguerre", "Boulevard Périphérique" };

        // The hill of Montmartre: flat on top, a long slope of stairs to the south.
        const float HillTop = 24, HX0 = -306, HX1 = -174, HZ0 = 292, HZ1 = 392, HFoot = 180;
        // The two stairs down to the bones (on the city's 8 m squares).
        static readonly Rect DownA = Rect.MinMaxRect(96, -408, 104, -376), DownB = Rect.MinMaxRect(8, -408, 16, -376);
        public const float Bones = -9;
        protected override float Land(float x, float z)
        {
            foreach (var d in new[] { DownA, DownB }) if (x > d.xMin && x < d.xMax && z > d.yMin && z < d.yMax) return Mathf.Lerp(Bones, 0, (z - d.yMin) / d.height);
            float dx = Mathf.Max(0, Mathf.Max(HX0 - x, x - HX1)) / 34, dz = z < HZ0 ? (HZ0 - z) / (HZ0 - HFoot) : Mathf.Max(0, z - HZ1) / 36; return HillTop * (1 - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dz * dz)));
        }

        protected override void Plan()
        {
            L.Under = true;
            Up(-633, 14, -527, 14, -440, 14, -353, 14, -240, 9, -127, 14, -33, 9, 55, 14, 154, 9, 253, 14, 320, 14, 387, 14, 470, 9, 553, 14, 633, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 66, 9, -4, 24, -77, 14, -139, 14, -199, 14, -243, 14, -330, 9, -416, 9, -484, 9, -553, 14);
            Wet(-1000, RivS, 1000, RivN); Wet(BankW, ArmS, BankE, ArmN); Wet(BankW, ArmN, IsleW, RivS); Wet(IsleE, ArmN, BankE, RivS);
            Dig(DownA.xMin, DownA.yMin, DownA.xMax, DownA.yMax); Dig(DownB.xMin, DownB.yMin, DownB.xMax, DownB.yMax);
            Take(-520, -546, -360, -146); Take(-520, -70, -360, 61.5f); Take(-120, -70, 48, 61.5f); Take(62, -70, 246, 61.5f); Take(62, 158, 149.5f, 243.5f); Take(-346, 158, -134, 434); Take(158.5f, -192, 246, -146); Take(260, -192, 380, -146);
            Take(158.5f, -325.5f, 246, -250); Take(-235.5f, -411.5f, -134, -250); Take(-28.5f, -411.5f, 48, -334.5f); Take(62, -411.5f, 149.5f, -334.5f);
            District("Champ de Mars", -520, -546, -360, -146); District("Place de l'Étoile", -520, -70, -360, 61.5f); District("Place de la Concorde", -120, -70, -38, 61.5f); District("Jardin des Tuileries", -38, -70, 48, 61.5f); District("Le Louvre", 62, -70, 246, 61.5f); District("Opéra", 48, 144, 158, 248); District("Montmartre", -346, 158, -134, 434); District("Île de la Cité", IsleW, ArmN, IsleE, RivS);
            District("Quartier latin", 48, -330, 470, -236); District("Les Invalides", -235.5f, -411.5f, -134, -250); District("Jardin du Luxembourg", -28.5f, -411.5f, 48, -334.5f); District("Place Denfert-Rochereau", 62, -411.5f, 149.5f, -334.5f); District("Champs-Élysées", -353, -70, -120, 61.5f); District("Le Marais", 246, -70, 640, 144); District("Montparnasse", -134, -560, 253, -416);
            Sight("Tour Eiffel", TX, -385, 0); Sight("Arc de Triomphe", -372, -4, -90); Sight("Champs-Élysées", -300, -4, -90); Sight("Place de la Concorde", -112, -32, 65); Sight("Le Louvre", 74, -4, 90); Sight("Opéra Garnier", 106, 156, 0); Sight("Sacré-Cœur", -240, 176, 0); Sight("Place du Tertre", -276, 306, 0); Sight("Notre-Dame", 176, -169, 90);
            Sight("Panthéon", 202, -246, 180); Sight("Les Invalides", -185, -246, 180); Sight("Jardin du Luxembourg", 40, -372, -90); Sight("Catacombes", 100, -362, 180); Sight("Quais de Seine", -60, -140, 90);
            Road("Autoroute du Sud", Town.WayCountry, 8, true, 55, -556, 55, -700, 50, -860, 50, -996); Road("Autoroute du Nord", Town.WayCountry, 8, true, -353, 446, -353, 600, -420, 740, -420, 866); Road("Route de Versailles", Town.WayCountry, 7, true, -636, -243, -780, -243, -860, -320, -994, -320); Road("Route de Champagne", Town.WayCountry, 7, true, 636, 151, 780, 151, 860, 210, 994, 210);
            foreach (var g in new[] { (-520f, -546f, -360f, -146f), (-38f, -70f, 48f, 61.5f), (-28.5f, -411.5f, 48f, -334.5f), (-346f, 158f, -134f, 434f), (-235.5f, -411.5f, -134f, -250f) }) Paint("#BFD3A2", g.Item1, g.Item2, g.Item3, g.Item4);
        }

        protected override IEnumerator Sights()
        {
            zinc = Surf.Get("brushed", "#87929A", 0.5f) ?? M("#87929A", 0.35f); roof = zinc; sand = EuroTex.Stone("#E6DCC4"); ash = EuroTex.Stone("#CFC4AC"); bronze = M("#4B6B5C", 0.45f);
            River(); yield return null; yield return Tower(); yield return null; Mars(); yield return null; Arc(); yield return null; Concorde(); yield return null; Tuileries(); yield return null; yield return Louvre(); yield return null; Opera(); yield return null; yield return NotreDame(); yield return null;
            Montmartre(); yield return null; Basilica(); yield return null; Pantheon(); yield return null; Invalides(); yield return null; Luxembourg(); yield return null; Catacombs(); yield return null; Woods(); yield return null;
        }

        // ---------- The station's street side ----------

        protected override int ShedKind => 1; protected override Material HallWall => EuroTex.Stone("#E3D8C0"); protected override float HallHigh => 17;
        /// Big arched windows between pairs of columns, a mansard roof, and the clock tower at the west end.
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            Town.EuroLedge(k, HallTrim, P(x0, 9, z), P(x1, 9, z), 0.8f, 0.8f); Town.EuroLedge(k, HallTrim, P(x0, H - 0.2f, z), P(x1, H - 0.2f, z), 1.1f, 1.1f); int n = Mathf.RoundToInt((x1 - x0) / 9); float bay = (x1 - x0) / n; var s = At(x0, z, 0);
            for (int i = 0; i < n; i++) { float u = (i + 0.5f) * bay; Opening(k, s, u, 9.8f, 5, 5.6f, false, ash, dark, 0.3f); B(k, glass, x0 + u - 2.3f, x0 + u + 2.3f, 10, 14.6f, z - 0.36f, z - 0.32f); for (int m = -1; m <= 1; m++) B(k, white, x0 + u + m * 1.2f - 0.06f, x0 + u + m * 1.2f + 0.06f, 9.9f, 15, z - 0.42f, z - 0.36f); foreach (int e in new[] { -1, 1 }) Town.EuroColumn(k, ash, P(x0 + u + e * (bay / 2 - 0.7f), 9.2f, z - 0.3f), 0.32f, H - 9.6f, true); if (i % 2 == 0) Town.EuroStatue(k, ash, P(x0 + u - bay / 2 + 0.4f, H + 1, z - 0.2f), 2.6f, 180, i); }
            Letters(P(SX, H + 1.9f, z - 0.4f), 180, "GARE DE LYON", "#3B3128", 24, 1.7f);
            // The tower: 60 m, a clock on every side, a zinc dome over an open lantern.
            float cx = x0 + 6, cz = z + 5.5f, w = 4.6f; var t = K(cx, cz); B(t, HallWall, cx - w, cx + w, H, 44, cz - w, cz + w); foreach (float y in new[] { 20f, 26, 32, 42.6f }) foreach (int f in new[] { 0, 90, 180, 270 }) { var q = Quaternion.Euler(0, f, 0); Town.EuroLedge(t, ash, P(cx, y, cz) + q * new Vector3(-w, 0, -w), P(cx, y, cz) + q * new Vector3(w, 0, -w), y > 40 ? 1.4f : 0.5f, y > 40 ? 1.3f : 0.4f); }
            foreach (int f in new[] { 0, 90, 180, 270 })
            {
                var q = Quaternion.Euler(0, f, 0); Vector3 F(float x, float y, float o) => P(cx, y, cz) + q * new Vector3(x, 0, -w - o); t.Tube(ash, F(0, 37.4f, 0), F(0, 37.4f, 0.3f), 3.9f, 28); t.Tube(Shapes.Glow(Shapes.Hex("#F4EBCF")), F(0, 37.4f, 0.2f), F(0, 37.4f, 0.36f), 3.4f, 28);
                for (int h = 0; h < 12; h++) { float a = h * Mathf.PI / 6; t.Box(dark, F(Mathf.Sin(a) * 2.9f, 37.4f + Mathf.Cos(a) * 2.9f, 0.4f), new Vector3(0.26f, h % 3 == 0 ? 0.8f : 0.5f, 0.05f), q * Quaternion.Euler(0, 0, -h * 30), Vector2.one, true, true); } t.Box(dark, F(0.5f, 38, 0.42f), new Vector3(0.28f, 1.9f, 0.05f), q * Quaternion.Euler(0, 0, -40), Vector2.one, true, true); t.Box(dark, F(-0.9f, 38, 0.44f), new Vector3(0.2f, 2.7f, 0.05f), q * Quaternion.Euler(0, 0, 58), Vector2.one, true, true);
                foreach (float x in new[] { -2.2f, 0, 2.2f }) for (int r = 0; r < 2; r++) t.Box(dark, F(x, 23 + r * 6, 0.02f), new Vector3(1, 3.4f, 0.08f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) Town.EuroColumn(t, ash, P(cx, 44, cz) + q * new Vector3(e * 2.6f, 0, -3.6f), 0.36f, 5);
            }
            B(t, ash, cx - 4.4f, cx + 4.4f, 49, 50, cz - 4.4f, cz + 4.4f); t.Dome(zinc, P(cx, 50, cz), 4.1f, 7, 20, 7); t.Cyl(zinc, P(cx, 56.6f, cz), 0.9f, 2.2f, 10); t.Dome(gold, P(cx, 58.8f, cz), 0.8f, 1.6f, 10, 4);
        }

        // ---------- The Seine ----------

        void River()
        {
            var b = new List<Rect>(); foreach (var (x, w, name) in new[] { (-633f, 14f, "Pont Mirabeau"), (TX, 18f, "Pont d'Iéna"), (-127f, 14f, "Pont de la Concorde"), (55f, 14f, "Pont Royal"), (154f, 9f, "Pont des Arts"), (253f, 14f, "Pont Neuf"), (387f, 14f, "Pont Marie"), (553f, 14f, "Pont d'Austerlitz"), (633f, 14f, "Pont de Bercy") }) b.Add(Bridge(name, x, w, RivS, RivN, Seine, 3, "#D9CDB2"));
            River(-1000, 1000, RivS, RivN, Seine, b, true, (RivS, BankW, IsleW), (RivS, IsleE, BankE));
            var c = new List<Rect>(); foreach (float x in new[] { 253f, 387f }) c.Add(Bridge(null, x, 14, ArmS, ArmN, Seine, 2, "#D9CDB2")); River(BankW, BankE, ArmS, ArmN, Seine, c, true, (ArmN, BankW, IsleW), (ArmN, IsleE, BankE));
            Sea(Rect.MinMaxRect(BankW, ArmN, IsleW, RivS), Seine); Sea(Rect.MinMaxRect(IsleE, ArmN, BankE, RivS), Seine); Quay(BankW, ArmS, RivS, 1, Seine, true); Quay(BankE, ArmS, RivS, -1, Seine, true); Quay(IsleW, ArmN, RivS, -1, Seine, true); Quay(IsleE, ArmN, RivS, 1, Seine, true);
            // Golden horses at the ends of one bridge, statues at another.
            foreach (var (bx, m) in new[] { (-127f, gold), (TX, bronze) }) foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { RivS - 1.6f, RivN + 1.6f }) { float x = bx + e * (bx == TX ? 11 : 9); var k = K(x, z); k.Block(sand, P(x, 0, z), new Vector3(2.6f, 4.6f, 2.6f)); Town.EuroLedge(k, sand, P(x - 1.3f, 4.2f, z - 1.3f), P(x + 1.3f, 4.2f, z - 1.3f), 0.4f, 0.3f); if (m == gold) Rider(k, P(x, 4.6f, z), e > 0 ? 90 : -90, m); else Town.EuroStatue(k, m, P(x, 4.6f, z), 3.4f, z < -100 ? 180 : 0, e + 3); Solid(x - 1.3f, z - 1.3f, x + 1.3f, z + 1.3f); }
            // The booksellers' green boxes on the wall, plane trees and lamps along the quays.
            string[] spines = { "#8E2A2A", "#2F5F8A", "#C9A24A", "#3E6650", "#E9DFCD", "#5A3A5E" };
            for (float x = -610; x < 620; x += 17) foreach (float z in new[] { RivS - 0.9f, RivN + 0.9f })
            {
                bool clear = !(z < -100 && x > BankW - 6 && x < BankE + 6) && !b.Exists(r => x > r.xMin - 9 && x < r.xMax + 9); if (!clear) continue; int i = Mathf.Abs(Mathf.RoundToInt(x / 17) * 7 + (z < -100 ? 3 : 0)) % 5; int s = z < -100 ? -1 : 1;
                if (i < 2) { float gx = x; Town.EuroThing(L, P(x, 0, z), 3, 3, (k, p) => { for (int n = 0; n < 2; n++) { var o = p + new Vector3(n * 2.3f - 1.15f, 0, 0); k.Box(green, o + new Vector3(0, 1.22f, 0), new Vector3(2.1f, 0.42f, 0.8f), 0, 0.5f, true, true); k.Box(green, o + new Vector3(0, 1.85f, -s * 0.34f), new Vector3(2.1f, 0.05f, 0.95f), Quaternion.Euler(s * -24, 0, 0), Vector2.one, true, true); for (int j = 0; j < 14; j++) k.Box(M(spines[(j * 5 + n + (int)Mathf.Abs(gx)) % 6]), o + new Vector3(-0.94f + j * 0.145f, 1.53f, 0.05f), new Vector3(0.11f, 0.2f + j % 3 * 0.03f, 0.3f)); foreach (int e in new[] { -1, 1 }) k.Box(iron, o + new Vector3(e * 0.9f, 0.5f, 0), new Vector3(0.05f, 1.02f, 0.05f)); } }); Solid(x - 2.2f, z - 0.4f, x + 2.2f, z + 0.4f); }
                else if (i == 2) Town.EuroBenchAt(L, P(x, z + s * 0.8f), 0, false); else if (i == 3) Trees(Town.EuroPlant.Plane, 11, x, z + s * 0.6f); else Town.EuroLamp(L, P(x, z + s * 0.2f), 0, 90);
            }
            // Barges people live on, and the glass boats that carry everybody past them.
            string[] hulls = { "#1F3A4E", "#5A1F24", "#1E3B2E", "#2A2C30", "#7A5A2E" }; int h = 0; foreach (float x in new[] { -590f, -550f, -330f, -296f, -262f, -210f, -92f, -50f, 480f, 512f, 590f }) { Barge(P(x, Seine, h % 2 == 0 ? RivN - 3.4f : RivS + 3.4f), hulls[h % 5], h); h++; }
            Barge(P(-176, Seine, RivN - 3.4f), "#1B2F63", 20); Pier("Péniche", P(-176, 0.02f, RivN + 0.3f), P(-176, 0.02f, RivN - 1.9f), 0.75f);
            { var k = K(-176, RivN + 1); B(k, wood, -176.75f, -175.25f, -0.1f, 0.03f, RivN - 1.9f, RivN + 0.3f); foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(-176 + e * 0.75f, 1, RivN + 0.3f), P(-176 + e * 0.75f, 1, RivN - 1.9f), 0.03f, 6); k.Cyl(steel, P(-176 + e * 0.75f, 0, RivN - 1.8f), 0.03f, 1, 6); } B(k, M("#1B2F63"), -177.6f, -174.4f, 2.5f, 3, RivN + 0.62f, RivN + 0.7f); foreach (int e in new[] { -1, 1 }) k.Cyl(iron, P(-176 + e * 1.5f, 0, RivN + 0.6f), 0.05f, 3, 8); Letters(P(-176, 2.75f, RivN + 0.72f), 0, "PÉNICHE JOSÉPHINE", "#F6EBD2", 3, 0.26f); }
            foreach (var (x, z, yaw) in new[] { (-380f, -112f, 90f), (20f, -104f, -90f), (330f, -108f, 90f) }) { var at = P(x, Seine + 0.1f, z); float w = yaw; Town.EuroThing(L, at, 22, 5, (k, p) => { var q = Quaternion.Euler(0, w, 0); Town.EuroHull(k, p, q, white, wood, 40, 7.5f, 1.2f, 0.3f, 0.1f, 0.4f); k.Box(Town.Fit.HouseGlass, p + Vector3.up * 2.4f, new Vector3(6.4f, 2.2f, 30), q, Vector2.one); k.Box(white, p + Vector3.up * 3.55f, new Vector3(6.8f, 0.12f, 31), q, Vector2.one); for (int i = -6; i <= 6; i++) foreach (int e in new[] { -1, 1 }) k.Box(white, p + q * new Vector3(e * 3.2f, 2.4f, i * 2.5f), new Vector3(0.1f, 2.2f, 0.1f), q, Vector2.one); for (int i = -5; i <= 5; i++) foreach (int e in new[] { -1, 1 }) k.Box(M("#C8322E"), p + q * new Vector3(e * 1.8f, 1.6f, i * 2.5f), new Vector3(2, 0.5f, 0.6f), q, Vector2.one); }); }
            Stroll(-600, RivN + 5.2f, -150, RivN + 5.2f); Stroll(-100, RivN + 5.2f, 600, RivN + 5.2f); Stroll(-600, RivS - 5.2f, 90, RivS - 5.2f); Stroll(140, ArmN + 4, 430, ArmN + 4); Stroll(140, RivS - 4, 430, RivS - 4);
            // The points of the island, and the banks beside it: grass, willows, benches.
            foreach (var (x0, z0, x1, z1) in new[] { (127f, -190f, 147f, -148f), (396f, -190f, 433f, -148f), (64f, -190f, 97f, -148f), (64f, -234f, 97f, -208f), (463f, -190f, 465f, -148f) }) { K((x0 + x1) / 2, (z0 + z1) / 2).Ground(lawn, L.R(x0, z0, x1, z1), 0.02f, 0.1f); for (int i = 0; i < 5; i++) if (x1 - x0 > 8) Trees(i % 2 == 0 ? Town.EuroPlant.Linden : Town.EuroPlant.Cherry, 8, Mathf.Lerp(x0 + 3, x1 - 3, i % 2 == 0 ? 0.1f : 0.9f), Mathf.Lerp(z0 + 3, z1 - 3, i / 4f)); if (x1 - x0 > 8) Benches((x0 + x1) / 2, z0 + 6, (x0 + x1) / 2, z1 - 6, 3, 90); }
        }

        void Barge(Vector3 at, string hull, int seed)
        {
            Town.EuroThing(L, at, 16, 6, (k, p) =>
            {
                var q = Quaternion.Euler(0, seed % 2 == 0 ? 90 : -90, 0); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z); var body = M(hull, 0.45f); var cabin = M(seed % 3 == 0 ? "#F1EADC" : seed % 3 == 1 ? "#C9B79A" : "#DDE3E0"); var trim = M(seed % 2 == 0 ? "#C8322E" : "#E8B93A", 0.4f);
                Town.EuroHull(k, p, q, body, wood, 28, 4.6f, 1.7f, 0.5f, 0.3f, 0.45f); k.Box(cabin, A(0, 2.5f, 2), new Vector3(3.6f, 1.7f, 15), q, Vector2.one * 0.5f); k.Box(M("#3A4046"), A(0, 3.4f, 2), new Vector3(3.9f, 0.14f, 15.4f), q, Vector2.one); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { k.Box(white, A(e * 1.81f, 2.6f, -4 + i * 2.4f), new Vector3(0.05f, 0.95f, 1.3f), q, Vector2.one); k.Box(warm, A(e * 1.84f, 2.6f, -4 + i * 2.4f), new Vector3(0.03f, 0.75f, 1.1f), q, Vector2.one); }
                k.Box(M("#7A4A2A", 0.4f), A(0, 2.9f, -8.4f), new Vector3(2.8f, 2.4f, 2.8f), q, Vector2.one * 0.5f); k.Box(Town.Fit.HouseGlass, A(0, 3.3f, -8.4f), new Vector3(2.9f, 1, 2.4f), q, Vector2.one); k.Box(trim, A(0, 4.2f, -8.4f), new Vector3(3.2f, 0.12f, 3.2f), q, Vector2.one); for (int i = 0; i < 5; i++) { k.Cyl(M("#B5603A"), A(-1 + i * 0.5f, 3.47f, 7), 0.16f, 0.26f, 8, true, 0.5f, 0.2f); k.Dome(M(i % 2 == 0 ? "#4F7A3A" : "#C9506A", 0.05f), A(-1 + i * 0.5f, 3.7f, 7), 0.22f, 0.34f, 7, 3); }
                k.Box(M("#E9DFCD"), A(0, 2.1f, 11), new Vector3(1.1f, 0.1f, 1.1f), q, Vector2.one); foreach (int e in new[] { -1, 1 }) k.Box(trim, A(e * 1, 1.9f, 11), new Vector3(0.5f, 0.5f, 0.5f), q, Vector2.one); k.Tube(steel, A(0, 1.8f, 12.8f), A(0, 4.4f, 12.8f), 0.03f, 6); k.Box(M("#0055A4"), A(0, 4.1f, 13.05f), new Vector3(0.02f, 0.5f, 0.28f), q, Vector2.one); k.Box(white, A(0, 4.1f, 13.33f), new Vector3(0.02f, 0.5f, 0.28f), q, Vector2.one); k.Box(M("#EF4135"), A(0, 4.1f, 13.61f), new Vector3(0.02f, 0.5f, 0.28f), q, Vector2.one);
            });
        }

        // ---------- The arch and the avenue ----------

        void Arc()
        {
            Piazza(-520, -70, -360, 61.5f, 16, "#7E7972", "#D9CFBC"); var c = P(-440, -4); var k = K(-440, -4); k.Cyl(slabs, c, 44, 0.05f, 48); k.Ring(EuroTex.Slabs("#8C5A44"), c, 44, 0.07f, 48); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; k.Box(EuroTex.Slabs("#B9AD98"), c + new Vector3(Mathf.Cos(a) * 32, 0.056f, Mathf.Sin(a) * 32), new Vector3(24, 0.01f, 1.2f), -a * Mathf.Rad2Deg); }
            var s = At(-440, -4, 90); const float U = 20, V = 10, H = 44; s.Solid(-U, -6.75f, -V, V); s.Solid(6.75f, U, -V, V);
            Town.EuroArches(k, sand, s.W(-U, 0, -V), s.W(U, 0, -V), 30, 1, 0.3375f, 19, 1, V * 2, null, ash, true);
            foreach (int e in new[] { -1, 1 })
            {
                var side = s.In(e * U, 0, e < 0 ? V : -V, e < 0 ? 90 : -90); Town.EuroArches(k, sand, side.W(0, 0, 0), side.W(2 * V, 0, 0), 30, 1, 0.36f, 12, 1, 2.6f, ash, ash); Opening(k, side, V, 20, 3.4f, 6, false, ash, ash, 0.3f);
                foreach (int f in new[] { -1, 1 })
                {
                    // The four great groups of figures, a relief over each, and the wreaths.
                    float v = f * V; for (int i = 0; i < 6; i++) Town.EuroStatue(k, ash, s.W(e * (10.2f + i % 3 * 2.6f), 3.4f + i / 3 * 3.2f, v + f * (1.3f - i / 3 * 0.5f)), 3.8f, s.Yaw + (f < 0 ? 180 : 0), i + e + f + 4); s.Box(k, sand, Mathf.Min(e * 8.6f, e * 18), Mathf.Max(e * 8.6f, e * 18), 0, 3.4f, Mathf.Min(v, v + f * 2.2f), Mathf.Max(v, v + f * 2.2f)); s.Solid(Mathf.Min(e * 8.6f, e * 18), Mathf.Max(e * 8.6f, e * 18), Mathf.Min(v, v + f * 2.2f), Mathf.Max(v, v + f * 2.2f));
                    s.Box(k, ash, Mathf.Min(e * 9.4f, e * 17.4f), Mathf.Max(e * 9.4f, e * 17.4f), 19.4f, 25.4f, Mathf.Min(v, v + f * 0.4f), Mathf.Max(v, v + f * 0.4f)); for (int i = 0; i < 6; i++) Town.EuroStatue(k, sand, s.W(e * (10.2f + i * 1.3f), 19.8f, v + f * 0.6f), 4.4f, s.Yaw + (f < 0 ? 180 : 0), i * 3 + 1);
                }
            }
            for (int f = 0; f < 4; f++) { bool longSide = f % 2 == 0; float half = longSide ? U : V, d = longSide ? V : U; var q = s.In(0, 0, 0, f * 90); Vector3 W(float u, float y, float v) => q.W(u, y, v); Town.EuroLedge(k, ash, W(-half, 17.6f, -d), W(half, 17.6f, -d), 0.7f, 0.6f); Town.EuroLedge(k, ash, W(-half, 30, -d), W(half, 30, -d), 1, 1.1f); int n = longSide ? 26 : 13; for (int i = 0; i < n; i++) Town.EuroStatue(k, ash, W(Mathf.Lerp(-half + 0.8f, half - 0.8f, i / (n - 1f)), 31.2f, -d - 0.1f), 2.5f, s.Yaw + f * 90 + 180, i * 5 + f); Town.EuroLedge(k, ash, W(-half, 34.4f, -d), W(half, 34.4f, -d), 1.1f, 1.4f); for (int i = 0; i < (longSide ? 8 : 4); i++) { float u = Mathf.Lerp(-half + 2.4f, half - 2.4f, i / (longSide ? 7f : 3f)); q.Box(k, ash, u - 1.5f, u + 1.5f, 36.6f, 40.6f, -d - 0.3f, -d); k.Tube(sand, W(u, 38.6f, -d - 0.3f), W(u, 38.6f, -d - 0.5f), 1.2f, 16); } Town.EuroLedge(k, ash, W(-half, 42.4f, -d), W(half, 42.4f, -d), 1, 0.9f); }
            s.Box(k, sand, -U, U, 30, 43.2f, -V, V); foreach (var (u0, u1, v0, v1) in new[] { (-U, U, -V, -V + 0.6f), (-U, U, V - 0.6f, V), (-U, -U + 0.6f, -V, V), (U - 0.6f, U, -V, V) }) s.Box(k, sand, u0, u1, 43.2f, H + 0.4f, v0, v1);
            // Up on the roof: the ladder is on the river side, out of everybody's way.
            var top = High(-440 - V + 0.9f, -4 - U + 0.9f, -440 + V - 0.9f, -4 + U - 0.9f, 43.2f, 1.2f); s.Box(k, sand, -2.4f, 2.4f, 43.2f, 45.8f, -2, 2); Rooftops.Block(top, c.x, c.z, 4, 4.8f); Ladder(-446, -4 - U, 180, 43.2f, top, 2);
            // The flame, the flag, chains round it, and flower beds.
            k.Cyl(bronze, P(-440, 0.05f, -4), 1.4f, 0.16f, 24); k.Cyl(warm, P(-440, 0.2f, -4), 0.24f, 0.8f, 8, false, 0.5f, 0.02f); Solid(-441.2f, -5.2f, -438.8f, -2.8f); k.Tube(steel, P(-440, 30, -4), P(-440, 27.6f, -4), 0.05f, 6); foreach (var (hex, i) in new[] { ("#0055A4", -1), ("#F6F6F2", 0), ("#EF4135", 1) }) k.Box(M(hex, 0.1f), P(-440, 21.6f, -4 + i * 2.6f), new Vector3(0.05f, 11, 2.6f));
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12; Vector3 A(float t, float y) => c + new Vector3(Mathf.Cos(t) * 40, y, Mathf.Sin(t) * 40); if (i % 6 == 5 || i % 6 == 0) continue; k.Cyl(iron, A(a, 0), 0.16f, 0.9f, 8); k.Dome(iron, A(a, 0.9f), 0.2f, 0.24f, 8, 3); if (i % 6 != 4) { var mid = A((a + b) / 2, 0.4f); k.Tube(iron, A(a, 0.75f), mid, 0.03f, 4, false); k.Tube(iron, mid, A(b, 0.75f), 0.03f, 4, false); } }
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) { Trees(Town.EuroPlant.Plane, 11, -440 + ex * 66, -4 + ez * 52, -440 + ex * 72, -4 + ez * 36, -440 + ex * 48, -4 + ez * 57); Lamps(-440 + ex * 58, -4 + ez * 24, -440 + ex * 30, -4 + ez * 52, 3); Benches(-440 + ex * 60, -4 + ez * 44, -440 + ex * 60, -4 + ez * 44, 1, 45 * ex * ez); }
            Stroll(-366, -12, -500, -12); Stroll(-440, -66, -440, 58); Stroll(-372, 40, -372, -60);
            // The avenue: a second row of trees, terraces, and flags on the lamps.
            for (float x = -336; x < -136; x += 14) foreach (int e in new[] { -1, 1 }) { if (Mathf.Abs(x + 240) < 9) continue; Trees(Town.EuroPlant.Plane, 9.5f, x, -4 + e * 10.9f); }
            Cafes(-330, 10.4f, -262, 10.4f, 6); Cafes(-222, -18.4f, -150, -18.4f, 6, "#1F4E3C"); Stroll(-346, 5.6f, -134, 5.6f); Stroll(-346, -13.6f, -134, -13.6f);
        }

        void Concorde()
        {
            Piazza(-120, -70, -38, 61.5f, 13, "#8A847B", "#E3D8C4"); var k = K(-79, -4); var c = P(-79, -4); var pink = EuroTex.Stone("#C98F78", 0.8f); k.Block(slabs, c, new Vector3(13, 0.5f, 13)); k.Block(sand, c + Vector3.up * 0.5f, new Vector3(5, 1.4f, 5)); k.Block(sand, c + Vector3.up * 1.9f, new Vector3(3.6f, 5.4f, 3.6f)); k.Cyl(pink, c + Vector3.up * 7.3f, 1.75f, 20.6f, 4, false, 0.3f, 1.15f); k.Cyl(gold, c + Vector3.up * 27.9f, 1.15f, 2.4f, 4, false, 0.5f, 0.02f);
            for (int f = 0; f < 4; f++) for (int i = 0; i < 9; i++) for (int j = 0; j < 2; j++) { float a = f * Mathf.PI / 2; float r = Mathf.Lerp(1.24f, 0.86f, i / 9f); var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Vector3(-n.z, 0, n.x); k.Box(gold, c + Vector3.up * (9 + i * 1.9f) + n * r + t * (j - 0.5f) * 0.7f, new Vector3(0.28f + (i + j) % 2 * 0.2f, 0.5f + (i + f) % 3 * 0.24f, 0.05f), 90 - a * Mathf.Rad2Deg, 1, true, true); } Solid(-85.5f, -10.5f, -72.5f, 2.5f);
            foreach (float z in new[] { -42f, 34f }) { Fountain(-79, z, 8, 1); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; Town.EuroStatue(K(-79, z), bronze, P(-79 + Mathf.Cos(a) * 5.4f, 0.5f, z + Mathf.Sin(a) * 5.4f), 2, 90 - a * Mathf.Rad2Deg, i); } }
            foreach (var (x, z) in new[] { (-112f, -62f), (-112f, 54f), (-48f, -62f), (-48f, 54f), (-112f, -20f), (-112f, 12f) }) { K(x, z).Block(sand, P(x, 0, z), new Vector3(3, 3.6f, 3)); Town.EuroStatue(K(x, z), sand, P(x, 3.6f, z), 3.4f, -90, (int)-x); Solid(x - 1.5f, z - 1.5f, x + 1.5f, z + 1.5f); }
            Lamps(-104, -54, -54, -54, 5); Lamps(-104, 46, -54, 46, 5); Lamps(-98, -26, -98, 18, 3); Lamps(-60, -26, -60, 18, 3); Stroll(-118, -16, -42, -16); Stroll(-96, -66, -96, 58); Stroll(-60, 56, -60, -66); Wheel(-79, 57, 15, "#F2F0EA", "#F2F0EA", "#C8322E", "#1F4E8C");
        }

        void Tuileries()
        {
            K(5, -4).Ground(gravel, L.R(-38, -70, 48, 61.5f), 0.02f, 0.3f); foreach (int e in new[] { -1, 1 }) { float z0 = e < 0 ? -62 : 6, z1 = e < 0 ? -14 : 54; K(5, (z0 + z1) / 2).Ground(lawn, L.R(-8, z0 + 8, 40, z1 - 8), 0.03f, 0.1f); for (int i = 0; i < 6; i++) { Trees(Town.EuroPlant.Linden, 8.5f, -30 + i * 14, z0, -30 + i * 14, z1); } Statues(-4, e < 0 ? -11 : 3, 40, 4); Benches(-2, z0 + 5.4f, 34, z0 + 5.4f, 4, 0); Town.EuroStatue(K(16, (z0 + z1) / 2), marble, P(16, 0.03f, (z0 + z1) / 2), 3.4f, 90, e + 2); }
            void Statues(float a, float z, float b, int n) { for (int i = 0; i < n; i++) { float x = Mathf.Lerp(a, b, i / (n - 1f)); K(x, z).Block(sand, P(x, 0, z), new Vector3(1.2f, 1.5f, 1.2f)); Town.EuroStatue(K(x, z), marble, P(x, 1.5f, z), 2.3f, z < -4 ? 0 : 180, i + (int)z); Solid(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f); } }
            var k = K(-22, -4); k.Cyl(slabs, P(-22, 0, -4), 12, 0.36f, 32, false); k.Ring(slabs, P(-22, 0, -4), 12, 0.42f, 32, 0, 360, true); k.Disc(water, P(-22, 0.3f, -4), 11.4f, 32, 0.2f); var foam = M("#E6F1F4", 0.8f); k.Cyl(foam, P(-22, 0.3f, -4), 0.09f, 6, 6, false, 0.5f, 0.03f); Solid(-32, -8, -12, 0); Solid(-26, -15.6f, -18, 7.6f); Solid(-30.4f, -12.4f, -13.6f, 4.4f); for (int i = 0; i < 9; i++) { float a = i * 0.7f; Chair(P(-22 + Mathf.Cos(a) * 14, -4 + Mathf.Sin(a) * 14), 90 - a * Mathf.Rad2Deg + 180); }
            foreach (int e in new[] { -1, 1 }) { B(K(-38, -4), sand, -39, -37, 0, 5, -4 + e * 6 - 1, -4 + e * 6 + 1); Rider(K(-38, -4), P(-38, 5, -4 + e * 6), -90, marble); Solid(-39, -4 + e * 6 - 1, -37, -4 + e * 6 + 1); Town.EuroRailing(L, iron, P(-38, 0, -4 + e * 7), P(-38, 0, e < 0 ? -70 : 61), 1.6f); Solid(-38.2f, e < 0 ? -70 : 3, -37.8f, e < 0 ? -11 : 61.5f); }
            Stroll(-34, -18, 46, -10); Stroll(-6, -4, 46, -4); Stroll(44, -64, 44, 56);
        }

        /// The green iron chairs you pull up to a pond.
        void Chair(Vector3 at, float yaw) => Town.EuroThing(L, at, 0.8f, 1, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z); k.Box(green, A(0, 0.44f, 0), new Vector3(0.46f, 0.03f, 0.46f), q, Vector2.one, true, true); k.Box(green, A(0, 0.74f, 0.25f), new Vector3(0.46f, 0.36f, 0.03f), q * Quaternion.Euler(10, 0, 0), Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) { k.Tube(green, A(e * 0.2f, 0, -0.2f), A(e * 0.2f, 0.44f, -0.2f), 0.014f, 5); k.Tube(green, A(e * 0.2f, 0, 0.2f), A(e * 0.2f, 0.92f, 0.27f), 0.014f, 5); k.Tube(green, A(e * 0.24f, 0.62f, -0.2f), A(e * 0.24f, 0.62f, 0.24f), 0.014f, 5); } });

        // ---------- The opera ----------

        void Opera()
        {
            Piazza(62, 158, 149.5f, 176, 9, "#857F77", "#D9CFBC"); K(106, 210).Ground(slabs, L.R(62, 176, 149.5f, 243.5f), 0.016f, 0.5f); var s = At(106, 179, 0); var k = K(106, 190); var rose = EuroTex.Stone("#C98F78", 0.8f); const float U = 26; float D = 56;
            for (int i = 0; i < 6; i++) s.Box(k, slabs, -U + 1 - (5 - i) * 0.4f, U - 1 + (5 - i) * 0.4f, 0, 0.15f * (i + 1), -4.4f + i * 0.55f, 0.4f);
            s.Box(k, sand, -U, U, 0, 22, 0.8f, 20); s.Box(k, sand, -U + 4, U - 4, 0, 24, 20, 44); s.Box(k, sand, -15, 15, 0, 34, 38, D); s.Solid(-U, U, 0, 20); s.Solid(-U + 4, U - 4, 20, D);
            Town.EuroArches(k, sand, s.W(-U + 3, 0.9f, 0), s.W(U - 3, 0.9f, 0), 8, 7, 0.6f, 4.2f, 1, 0.8f, M("#5A4632", 0.5f), ash); foreach (int e in new[] { -1, 1 }) s.Box(k, sand, e < 0 ? -U : U - 3, e < 0 ? -U + 3 : U, 0, 22, -0.8f, 1); Town.EuroLedge(k, ash, s.W(-U, 8.9f, 0), s.W(U, 8.9f, 0), 0.8f, 1);
            for (int i = 0; i <= 7; i++) { float u = -U + 3 + i * (2 * U - 6) / 7; foreach (int e in new[] { -1, 1 }) Town.EuroColumn(k, marble, s.W(u + e * 0.75f, 9.7f, -0.35f), 0.45f, 8.2f); if (i == 7) break; float m = u + (U - 3) / 7; Opening(k, s.In(0, 0, 0.8f), m, 10.2f, 3, 6.4f, false, rose, dark, 0.4f); foreach (int e in new[] { -1, 1 }) Town.EuroColumn(k, rose, s.W(m + e * 1.9f, 9.7f, 0.3f), 0.26f, 6, false, 10); k.Tube(gold, s.W(m, 17.2f, 0.7f), s.W(m, 17.2f, 0.4f), 0.75f, 16); Town.EuroStatue(k, gold, s.W(m, 16.6f, 0.36f), 1.2f, 180, i); if (i < 7) Town.EuroStatue(k, marble, s.W(u + (U - 3) / 7 * 0 + 0.0f, 0.9f, -1), 3, 180, i + 3); }
            Town.EuroLedge(k, ash, s.W(-U, 18, -0.4f), s.W(U, 18, -0.4f), 0.9f, 1.2f); s.Box(k, sand, -U, U, 18.9f, 22, -0.4f, 1); for (int i = 0; i < 15; i++) { float u = -U + 2 + i * (2 * U - 4) / 14; k.Tube(gold, s.W(u, 20.4f, -0.4f), s.W(u, 20.4f, -0.6f), 0.55f, 14); } Letters(s.W(0, 19.3f, -0.56f), 180, "ACADÉMIE NATIONALE DE MUSIQUE", "#8A6A3A", 24, 0.7f);
            Town.EuroLedge(k, gold, s.W(-U, 22, -0.4f), s.W(U, 22, -0.4f), 0.4f, 0.5f); foreach (int e in new[] { -1, 1 }) { s.Box(k, sand, e * (U - 3.4f) - 3, e * (U - 3.4f) + 3, 22, 23.6f, 0, 5); for (int i = 0; i < 3; i++) Town.EuroStatue(k, gold, s.W(e * (U - 3.4f) + (i - 1) * 1.5f, 23.6f, 2), i == 1 ? 5.4f : 3.4f, 180, i + e + 2); }
            // The green dome over the audience, the big gable of the stage with Apollo and his lyre on it.
            var copper = Surf.Get("brushed", "#6FA38F", 0.5f) ?? M("#6FA38F"); k.Cyl(sand, s.W(0, 24, 29), 12.4f, 5, 28); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Cyl(ash, s.W(Mathf.Cos(a) * 12.5f, 24, 29 + Mathf.Sin(a) * 12.5f), 0.5f, 5, 8); } k.Cyl(ash, s.W(0, 29, 29), 13, 0.8f, 28); k.Dome(copper, s.W(0, 29.8f, 29), 12.3f, 7, 28, 7); k.Cyl(gold, s.W(0, 36.6f, 29), 2.6f, 2.2f, 12); k.Dome(copper, s.W(0, 38.8f, 29), 2.5f, 2, 12, 4); k.Cyl(gold, s.W(0, 40.6f, 29), 0.2f, 1.6f, 6, false, 0.5f, 0.02f);
            k.Gable(copper, sand, s.W(0, 34, (38 + D) / 2), D - 38, 30, 6, 90, 0.8f); for (int i = 0; i < 3; i++) Town.EuroStatue(k, gold, s.W((i - 1) * 2, 40, 38.4f), i == 1 ? 4.6f : 3, 180, i + 7); foreach (int e in new[] { -1, 1 }) Town.EuroStatue(k, bronze, s.W(e * 15, 34, 39), 3.6f, 180, e + 5);
            for (int f = 0; f < 2; f++) { int e = f * 2 - 1; var side = s.In(e * U, 0, e < 0 ? 20 : 0, e < 0 ? 90 : -90); for (int i = 0; i < 3; i++) { Opening(k, side, 4 + i * 6, 1.6f, 2.6f, 5.4f, false, ash, dark, 0.3f); Opening(k, side, 4 + i * 6, 10.4f, 2.6f, 6, false, rose, dark, 0.3f); } var back = s.In(e * (U - 4), 0, e < 0 ? D : 20, e < 0 ? 90 : -90); for (int i = 0; i < 5; i++) { Opening(k, back, 4 + i * 7, 1.6f, 2.4f, 5, false, ash, dark, 0.3f); Opening(k, back, 4 + i * 7, 11, 2.4f, 5.6f, false, ash, dark, 0.3f); } }
            Lamps(68, 172, 144, 172, 6); foreach (int e in new[] { -1, 1 }) { Trees(Town.EuroPlant.Plane, 9, 106 + e * 38, 186, 106 + e * 38, 202, 106 + e * 38, 218, 106 + e * 38, 234); Benches(106 + e * 34, 190, 106 + e * 34, 228, 3, 90); } Stroll(66, 168, 146, 168); Stroll(72, 180, 72, 240);
        }

        // ---------- Notre-Dame ----------

        IEnumerator NotreDame()
        {
            Piazza(158.5f, -192, 246, -146, 11, "#8E877D", "#E3D8C4"); K(320, -169).Ground(slabs, L.R(260, -192, 380, -146), 0.014f, 0.5f); var s = At(266, -169, 90); var k = K(272, -169); var m = EuroTex.Stone("#E2D8C2", 0.9f); const float half = 20;
            // The two towers and what's between them: three deep doors, a row of kings, the rose, a gallery of thin columns.
            foreach (int e in new[] { -1, 1 })
            {
                s.Box(k, m, Mathf.Min(e * 6.4f, e * half), Mathf.Max(e * 6.4f, e * half), 0, 34, 0, 13); foreach (float u in new[] { 6.4f, half }) { s.Box(k, m, e * u - 1.1f, e * u + 1.1f, 0, 49, -1.6f, 0.4f); s.Box(k, m, e * u - 1.1f, e * u + 1.1f, 0, 49, 12, 14); }
                Vector3 c = s.W(e * 13.2f, 34, 6.5f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) s.Box(k, m, e * 13.2f + a * 5 - 1.6f, e * 13.2f + a * 5 + 1.6f, 34, 50, 6.5f + b * 5 - 1.6f, 6.5f + b * 5 + 1.6f); s.Box(k, dark, e * 13.2f - 4.6f, e * 13.2f + 4.6f, 34, 48, 2.6f, 10.4f); for (int f = 0; f < 4; f++) { var q = new Site(L, c + Quaternion.Euler(0, 90 + f * 90, 0) * new Vector3(0, 0, -6.2f), 90 + f * 90); foreach (int j in new[] { -1, 1 }) Opening(k, q, j * 1.8f, 1.4f, 2.4f, 13, true, m, dark, 0.7f); }
                s.Box(k, m, Mathf.Min(e * 5.6f, e * (half + 0.8f)), Mathf.Max(e * 5.6f, e * (half + 0.8f)), 49, 50.6f, -1.2f, 14.2f); Town.EuroBalusters(k, m, s.W(e * 13.2f - 7.2f, 50.6f, -1), s.W(e * 13.2f + 7.2f, 50.6f, -1), 1.2f); Town.EuroBalusters(k, m, s.W(e * 13.2f - 7.2f, 50.6f, 14), s.W(e * 13.2f + 7.2f, 50.6f, 14), 1.2f); for (int i = 0; i < 4; i++) Spire(k, m, s.W(e * 13.2f + (i % 2 * 2 - 1) * 6.8f, 50.6f, i / 2 * 14.6f - 0.8f), 0.6f, 1.2f, 4, false);
            }
            s.Box(k, m, -6.4f, 6.4f, 0, 34, 0.6f, 13); s.Solid(-half - 1.1f, half + 1.1f, -1.6f, 14);
            foreach (var (u, w, h) in new[] { (-13.2f, 5f, 9f), (0f, 5.6f, 10f), (13.2f, 5f, 9f) }) { for (int i = 4; i >= 0; i--) Opening(k, s, u, 0.3f, w - i * 0.55f, h - i * 0.6f, true, i % 2 == 0 ? m : ash, i == 4 ? M("#6E2A22", 0.4f) : dark, 1.5f - i * 0.28f); Town.EuroStatue(k, m, s.W(u, 0.4f, -0.7f), 3, -90, (int)u + 20); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) Town.EuroStatue(k, m, s.W(u + e * (w / 2 + 0.6f), 1.6f, -1.2f + i * 0.3f), 2.2f, -90, i + e + 3); }
            Town.EuroLedge(k, m, s.W(-half, 12, -0.6f), s.W(half, 12, -0.6f), 0.5f, 0.6f); for (int i = 0; i < 28; i++) Town.EuroStatue(k, m, s.W(Mathf.Lerp(-half + 1, half - 1, i / 27f), 12.6f, -0.6f), 2.6f, -90, i); Town.EuroLedge(k, m, s.W(-half, 15.6f, -0.6f), s.W(half, 15.6f, -0.6f), 0.6f, 1);
            Rose(k, s.In(0, 0, 0.5f), 0, 22, 5.2f, m, M("#2C3E6E", 0.8f)); foreach (int e in new[] { -1, 1 }) { foreach (int j in new[] { -1, 1 }) Opening(k, s, e * 13.2f + j * 1.9f, 17, 2.6f, 8.4f, true, m, dark, 0.5f); k.Tube(m, s.W(e * 13.2f, 27, 0), s.W(e * 13.2f, 27, -0.3f), 1.3f, 18); } Town.EuroLedge(k, m, s.W(-half, 28.4f, -0.4f), s.W(half, 28.4f, -0.4f), 0.5f, 0.8f); for (int i = 0; i < 30; i++) k.Cyl(m, s.W(Mathf.Lerp(-half + 0.8f, half - 0.8f, i / 29f), 28.9f, -0.5f), 0.17f, 5, 6, false); Town.EuroLedge(k, m, s.W(-half, 34, -0.6f), s.W(half, 34, -0.6f), 0.8f, 1); Town.EuroBalusters(k, m, s.W(-6, 34.8f, -0.6f), s.W(6, 34.8f, -0.6f), 1.2f); yield return null;
            // The long body, its arms, the tall thin spire, and the arches that hold it all up from outside.
            var kk = K(330, -169); Nave(kk, s, m, ash, 17, 7.5f, 11, 29, 14, 84, true, 9);
            foreach (int e in new[] { -1, 1 }) { var arm = s.In(e * 19, 0, e < 0 ? 62 : 46, e < 0 ? 90 : -90); s.Box(kk, m, Mathf.Min(0, e * 19), Mathf.Max(0, e * 19), 0, 29, 46, 62); kk.Gable(zinc, m, s.W(e * 10, 29, 54), 19, 16, 9, s.Yaw, 0.3f); s.Solid(Mathf.Min(0, e * 19), Mathf.Max(0, e * 19), 46, 62); Opening(kk, arm, 8, 0.3f, 4.4f, 8, true, ash, M("#6E2A22", 0.4f), 1.2f); Rose(kk, arm, 8, 19, 5.4f, m, M("#5A2C5E", 0.8f)); for (int i = 0; i < 6; i++) Opening(kk, arm, 3 + i * 2, 10, 1.2f, 3.4f, true, m, dark, 0.3f); foreach (float u in new[] { 0.4f, 15.6f }) Spire(kk, m, arm.W(u, 29, 0.4f), 0.8f, 3, 12, false); }
            for (int i = 0; i <= 9; i++) { float v = 14 + i * 70f / 9; if (v > 45 && v < 63) continue; foreach (int e in new[] { -1, 1 }) { s.Box(kk, m, Mathf.Min(e * 18, e * 20.6f), Mathf.Max(e * 18, e * 20.6f), 0, 19, v - 0.7f, v + 0.7f); Spire(kk, m, s.W(e * 19.3f, 19, v), 0.6f, 1.6f, 6, false); Vector3 a = s.W(e * 18.4f, 17, v), b = s.W(e * 7.8f, 25, v); for (int j = 0; j < 6; j++) { Vector3 F(float t) => Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.9f; kk.Tube(m, F(j / 6f), F((j + 1) / 6f), 0.42f, 5, false); } } } yield return null;
            var end = s.W(0, 0, 84); kk.Cyl(m, end, 14.6f, 11, 18); kk.Cyl(m, end, 7.5f, 29, 14); kk.Cyl(zinc, end + Vector3.up * 11, 15, 3, 18, false, 0.5f, 7.6f); kk.Cyl(zinc, end + Vector3.up * 29, 8, 7, 14, false, 0.5f, 0.1f); s.Solid(-13, 13, 84, 92); s.Solid(-8, 8, 84, 98.6f);
            for (int i = 1; i < 8; i++) { float a = i * Mathf.PI / 8; Vector3 d = s.W(Mathf.Cos(a), 0, Mathf.Sin(a)) - s.W(0, 0, 0); kk.Tube(m, end + d * 17.4f, end + d * 17.4f + Vector3.up * 15, 0.8f, 6); Spire(kk, m, end + d * 17.4f + Vector3.up * 15, 0.55f, 1.4f, 5, false); Vector3 p = end + d * 17 + Vector3.up * 14, q = end + d * 7.6f + Vector3.up * 25; for (int j = 0; j < 6; j++) { Vector3 F(float t) => Vector3.Lerp(p, q, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2; kk.Tube(m, F(j / 6f), F((j + 1) / 6f), 0.36f, 5, false); } }
            var x0 = s.W(0, 33, 54); kk.Cyl(zinc, x0, 1.9f, 8, 8, false, 0.5f, 1.5f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Spire(kk, zinc, x0 + new Vector3(Mathf.Cos(a) * 1.8f, 6, Mathf.Sin(a) * 1.8f), 0.24f, 1, 4, false); } kk.Cyl(zinc, x0 + Vector3.up * 8, 1.5f, 27, 8, false, 0.5f, 0.05f); kk.Dome(gold, x0 + Vector3.up * 35, 0.4f, 0.7f, 8, 4); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) Town.EuroStatue(kk, bronze, s.W(e * (2.6f + i * 1.1f), 34 - i * 1.6f, 54 + (i % 2 == 0 ? 2.4f : -2.4f)), 2.6f, 90 + e * 90, i);
            // The square in front of it.
            Rider(K(232, -184), P(232, 2.6f, -183), -90, bronze); K(232, -184).Block(sand, P(232, 0, -183), new Vector3(4.6f, 2.6f, 2.6f)); Solid(229.7f, -184.3f, 234.3f, -181.7f); Lamps(168, -188, 240, -188, 5); Lamps(168, -150, 240, -150, 5); foreach (float x in new[] { 170f, 184f, 198f, 212f }) Trees(Town.EuroPlant.Linden, 7, x, -186, x, -152); Benches(177, -184, 219, -184, 4, 0); Benches(177, -154, 219, -154, 4, 180); Stroll(162, -169, 240, -169); Stroll(162, -176, 240, -164); Stroll(262, -190, 376, -190);
        }

        // ---------- Montmartre ----------

        void Montmartre()
        {
            // The grand stair, in flights between lawns and hedges, all the way up.
            var step = EuroTex.Slabs("#DDD4C2"); for (int i = 0; i < 74; i++) { float z = HFoot + i * 1.5f, y = Land(-240, z + 0.75f); bool rest = i % 15 > 12; B(K(-240, z), step, -248, -232, y - 1.2f, y + 0.02f + (rest ? 0.02f : 0), z, z + 1.5f, false); }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 9; i++) { float z = HFoot + 4 + i * 12, x = -240 + e * 8.5f; var a = G(x, z - 4); var b = G(x, z + 8); var k = K(x, z); k.Tube(iron, a + Vector3.up, b + Vector3.up, 0.035f, 6); foreach (var p in new[] { a, Vector3.Lerp(a, b, 0.5f) }) k.Cyl(iron, p, 0.04f, 1, 6); if (i % 2 == 0) Town.EuroLamp(L, G(-240 + e * 9.6f, z), 0, 90); else Trees(i % 4 == 1 ? Town.EuroPlant.Cypress : Town.EuroPlant.Linden, 7, -240 + e * 15, z, -240 + e * 30, z + 4); Town.EuroBenchAt(L, G(-240 + e * 11.4f, z + 5), e * -90, false); } Grove2(-240 + e * 62, 236, 16, 40, 9); }
            void Grove2(float x, float z, float hx, float hz, int n) { var r = new System.Random((int)-x); for (int i = 0; i < n; i++) Trees(i % 3 == 0 ? Town.EuroPlant.Birch : Town.EuroPlant.Linden, 7.5f, x + ((float)r.NextDouble() - 0.5f) * 2 * hx, z + ((float)r.NextDouble() - 0.5f) * 2 * hz); }
            // The foot of it: a carousel, and the red windmill on the boulevard.
            Piazza(-290, 158, -190, 179, 9, "#857F77", "#D9CFBC"); Carousel(-205, 168.5f, "#2F6FA8", "#F6EBD2"); Cafes(-280, 164, -262, 164, 3); RedMill(-318, 169);
            // On top: the painters' square between its old houses.
            var t = EuroTex.Cobble("#7E776C"); K(-240, 340).Ground(t, L.R(HX0, HZ0, HX1, HZ1), HillTop + 0.015f, 0.5f); House(-306, 292, -292, 318, "old paris", 3, 611, 8, 0); House(-306, 322, -292, 356, "old paris", 4, 612, 8, 2); House(-306, 360, -264, 374, "old paris", 3, 613, 10 | 1, 4); House(-306, 378, -190, 392, "old paris", 4, 614, 1, 6); House(-190, 330, -174, 374, "old paris", 3, 615, 4, 1);
            string[] skies = { "#8EC3D6", "#F2B66D", "#C9B7D6", "#F4D58A" }; for (int i = 0; i < 9; i++) { float x = -286 + i % 3 * 6, z = 324 + i / 3 * 8; int n = i; Town.EuroThing(L, G(x, z), 1.4f, 2.4f, (k, p) => { foreach (float e in new[] { -0.4f, 0.4f }) k.Tube(wood, p + new Vector3(e, 0, -0.2f), p + new Vector3(e * 0.3f, 1.9f, 0), 0.02f, 5); k.Tube(wood, p + new Vector3(0, 0, 0.5f), p + new Vector3(0, 1.8f, 0), 0.02f, 5); k.Box(white, p + new Vector3(0, 1.3f, -0.12f), new Vector3(0.9f, 0.68f, 0.03f), 0, 1, true, true); k.Box(M(skies[n % 4]), p + new Vector3(0, 1.42f, -0.14f), new Vector3(0.82f, 0.36f, 0.02f)); k.Box(M("#6C7F8C"), p + new Vector3(-0.1f, 1.18f, -0.14f), new Vector3(0.6f, 0.2f, 0.022f)); k.Box(M("#F6F4EE"), p + new Vector3(0.16f, 1.3f, -0.145f), new Vector3(0.14f, 0.22f, 0.02f)); k.Box(wood, p + new Vector3(0, 0.94f, -0.18f), new Vector3(0.9f, 0.05f, 0.12f)); k.Cyl(wood, p + new Vector3(0.1f, 0, -1), 0.17f, 0.45f, 8); }); if (i % 2 == 0) Someone(x + 0.1f, HillTop + 0.02f, z - 1.3f, 0); }
            foreach (float x in new[] { -288f, -270f }) Trees(Town.EuroPlant.Linden, 7, x, 320, x, 348); for (int i = 0; i < 5; i++) Town.EuroCafe(L, G(-284 + i * 7, 355), i * 30, i % 2 == 0 ? "#8E1F24" : "#1F4E3C", false); foreach (float z in new[] { 316f, 336f, 352f }) Town.EuroLamp(L, G(-262, z), 0, 0); Benches(-250, 288, -200, 288, 4, 180); Stroll(-290, 319, -262, 352); Stroll(-262, 300, -262, 370); Stroll(-240, 182, -240, 290); Stroll(-236, 290, -236, 182); Stroll(-300, 289, -180, 289);
            { var k = K(-240, 290); for (float x = HX0; x < HX1; x += 2) if (Mathf.Abs(x + 239) > 9) { k.Cyl(sand, G(x, 290.4f), 0.12f, 0.9f, 6); } foreach (var (a, b) in new[] { (HX0, -249f), (-231f, HX1) }) B(k, sand, a, b, HillTop + 0.6f, HillTop + 0.8f, 290.1f, 290.7f); }
        }

        void RedMill(float x, float z)
        {
            var red = M("#B8262A", 0.35f); var k = K(x, z); B(k, EuroTex.Stucco("#C23A36"), x - 24, x + 22, 0, 9, z - 8, z + 9); B(k, red, x - 24.4f, x + 22.4f, 8.6f, 9.4f, z - 8.6f, z + 9.4f); Solid(x - 24, z - 8, x + 22, z + 9); for (int i = 0; i < 7; i++) { float u = x - 20 + i * 6; B(k, dark, u - 2, u + 2, 0.2f, 3.4f, z - 8.12f, z - 8); B(k, warm, u - 1.8f, u + 1.8f, 0.4f, 3.2f, z - 8.16f, z - 8.1f); B(k, white, u - 1.4f, u + 1.4f, 5, 7.6f, z - 8.12f, z - 8); B(k, warm, u - 1.2f, u + 1.2f, 5.2f, 7.4f, z - 8.18f, z - 8.1f); } B(k, red, x - 23, x + 21, 3.7f, 4, z - 11, z - 8); for (int i = 0; i < 60; i++) k.Dome(glow, P(x - 22.6f + i * 0.73f, 3.6f, z - 10.9f), 0.09f, -0.14f, 6, 2);
            Letters(P(x + 8, 6.3f, z - 8.4f), 180, "LE MOULIN DE NUIT", "#FFE9B0", 15, 1.3f); var c = P(x - 12, 9.4f, z - 2); k.Cyl(red, c, 4.4f, 9, 12, false, 0.5f, 3.2f); k.Cyl(M("#7E1A1E", 0.4f), c + Vector3.up * 9, 3.6f, 3.4f, 12, false, 0.5f, 0.2f); for (int i = 0; i < 4; i++) k.Box(warm, c + new Vector3(0, 2 + i * 1.8f, -4.1f + i * 0.2f), new Vector3(0.9f, 1, 0.3f)); var hub = c + new Vector3(0, 8.6f, -4.2f); k.Tube(gold, hub + Vector3.forward * 1.4f, hub + Vector3.back * 0.4f, 0.4f, 10);
            var sails = new GameObject("Sails").transform; sails.SetParent(L.Tile(hub), false); sails.position = hub; var sk = new Kit(); for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0, 0, i * 90 + 20); Vector3 A(float u, float v) => q * new Vector3(u, v, -0.2f); sk.Tube(red, A(0, 0), A(0, 9), 0.13f, 6); for (int j = 0; j < 9; j++) sk.Tube(red, A(0, 1.6f + j * 0.9f), A(1.9f, 1.6f + j * 0.9f), 0.05f, 4); sk.Tube(red, A(1.9f, 1.6f), A(1.9f, 8.8f), 0.05f, 4); for (int j = 0; j < 12; j++) sk.Dome(glow, A(0, 1.4f + j * 0.66f) + Vector3.back * 0.1f, 0.09f, 0.14f, 6, 2); } sk.Build(sails, "Sails", true, true); sails.gameObject.AddComponent<Sails>();
        }

        /// The white church: seen from all over the city, so it isn't put away with the streets round it.
        void Basilica()
        {
            var k = new Kit { Chart = true }; var s = At(-240, 334, 0); var m = EuroTex.Stone("#F3EFE6", 0.9f); var o = s.W(0, 0, 0);
            for (int i = 0; i < 8; i++) s.Box(k, slabs, -16 + i * 0.4f, 16 - i * 0.4f, 0, 0.2f * (i + 1), -13 + i * 0.7f, 0); s.Box(k, m, -11, 11, 0, 17, 0, 34); s.Box(k, m, -16, 16, 0, 13, 8, 28); s.Solid(-16, 16, 0, 34); s.Solid(-11, 11, -7, 0);
            Town.EuroArches(k, m, s.W(-9.6f, 1.6f, -6), s.W(9.6f, 1.6f, -6), 9, 3, 0.62f, 4.8f, 1, 5, M("#3A332C"), m); s.Box(k, m, -9.6f, 9.6f, 10, 11.6f, -6, 0); foreach (int e in new[] { -1, 1 }) { s.Box(k, m, Mathf.Min(e * 9.6f, e * 11), Mathf.Max(e * 9.6f, e * 11), 0, 11.6f, -6, 0); s.Box(k, m, e * 7.4f - 1.4f, e * 7.4f + 1.4f, 11.6f, 13.6f, -5.6f, -2.4f); Rider(k, s.W(e * 7.4f, 13.6f, -4), 180, bronze); } Town.EuroLedge(k, m, s.W(-9.8f, 10.6f, -6), s.W(9.8f, 10.6f, -6), 0.6f, 0.5f);
            Town.EuroPediment(k, m, m, s.W(-7, 17, 0), s.W(7, 17, 0), 7, 5); Opening(k, s, 0, 13.4f, 3.4f, 8, false, m, dark, 0.5f); Town.EuroStatue(k, m, s.W(0, 14.4f, -0.7f), 4.4f, 180, 0); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { var side = s.In(e * 16, 0, e < 0 ? 28 : 8, e < 0 ? 90 : -90); Opening(k, side, 4 + i * 6, 3, 2.6f, 7, false, m, dark, 0.4f); }
            // Four small domes round a tall one, like eggs in stone scales.
            void Egg(Vector3 at, float r, float drum, float high) { k.Cyl(m, at, r * 1.05f, drum, 20, false); int n = r > 5 ? 16 : 10; for (int i = 0; i < n; i++) { float a = i * 2 * Mathf.PI / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); k.Cyl(m, at + d * r * 1.1f, r * 0.06f, drum, 6, false); var q = new Site(L, at + new Vector3(Mathf.Cos(a + Mathf.PI / n), 0, Mathf.Sin(a + Mathf.PI / n)) * r * 1.05f, -(a + Mathf.PI / n) * Mathf.Rad2Deg - 90); Opening(k, q, 0, drum * 0.18f, r * 0.24f, drum * 0.64f, false, m, dark, r * 0.05f); } k.Cyl(m, at + Vector3.up * drum, r * 1.2f, r * 0.12f, 20); var foot = at + Vector3.up * (drum + r * 0.12f); const int cut = 9; float R(float t) => r * Mathf.Pow(Mathf.Cos(t * Mathf.PI / 2), 0.62f); for (int i = 0; i < cut; i++) { float a = i / (float)cut, b = (i + 1) / (float)cut; k.Cyl(m, foot + Vector3.up * high * a, R(a), high * (b - a), 20, false, 0.5f, Mathf.Max(0.16f * r, R(b))); if (i > 0 && i < 8) k.Cyl(m, foot + Vector3.up * high * a, R(a) + 0.05f * r, 0.05f * r, 20); } var tip = foot + Vector3.up * high * 0.97f; k.Cyl(m, tip, r * 0.2f, r * 0.7f, 10); k.Dome(m, tip + Vector3.up * r * 0.7f, r * 0.22f, r * 0.4f, 10, 4); k.Tube(gold, tip + Vector3.up * r * 1.05f, tip + Vector3.up * r * 1.5f, 0.05f * r, 5); }
            k.Cyl(m, s.W(0, 13, 18), 10, 6, 24); Egg(s.W(0, 19, 18), 7.6f, 11, 15); foreach (int e in new[] { -1, 1 }) foreach (float v in new[] { 11f, 26f }) { s.Box(k, m, e * 12 - 3.4f, e * 12 + 3.4f, 13, 16, v - 3.4f, v + 3.4f); Egg(s.W(e * 12, 16, v), 2.9f, 5, 6.4f); }
            s.Box(k, m, -4, 4, 0, 40, 36, 44); s.Solid(-4, 4, 34, 44); for (int f = 0; f < 4; f++) { var q = new Site(L, s.W(0, 0, 40) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -4), f * 90); foreach (int j in new[] { -1, 1 }) { Opening(k, q, j * 1.6f, 28, 1.8f, 9, false, m, dark, 0.4f); Opening(k, q, j * 1.6f, 16, 1.4f, 6, false, m, dark, 0.3f); } } s.Box(k, m, -4.7f, 4.7f, 39.4f, 40.6f, 35.3f, 44.7f); k.Cyl(m, s.W(0, 40.6f, 40), 3.4f, 4, 12, false); k.Dome(m, s.W(0, 44.6f, 40), 3.4f, 5, 14, 6); k.Tube(gold, s.W(0, 49, 40), s.W(0, 52, 40), 0.14f, 5);
            k.Build(L.Root, "Sacré-Cœur", true, true);
        }

        // ---------- The left bank ----------

        void Pantheon()
        {
            Piazza(158.5f, -325.5f, 246, -250, 11, "#857F77", "#D9CFBC"); var s = At(202, -262, 180); var k = K(202, -290); var m = sand; for (int i = 0; i < 7; i++) s.Box(k, slabs, -15 + i * 0.2f, 15 - i * 0.2f, 0, 0.17f * (i + 1), -4 + i * 0.5f, 8); s.Box(k, m, -13, 13, 1.2f, 15, 7, 12); s.Solid(-14, 14, -1.4f, 12);
            for (int i = 0; i < 6; i++) { float u = -11.5f + i * 4.6f; Town.EuroColumn(k, m, s.W(u, 1.2f, 0.6f), 0.95f, 13.2f); if (i % 5 == 0 || i == 1 || i == 4) Town.EuroColumn(k, m, s.W(u, 1.2f, 4.6f), 0.95f, 13.2f); } s.Box(k, m, -13, 13, 14.4f, 17, -0.6f, 12); Letters(s.W(0, 15.7f, -0.66f), s.Yaw + 180, "AUX GRANDS HOMMES", "#6A5E48", 16, 0.9f); Town.EuroPediment(k, m, zinc, s.W(-13.4f, 17, -0.7f), s.W(13.4f, 17, -0.7f), 5, 12); for (int i = 0; i < 9; i++) Town.EuroStatue(k, ash, s.W(-8 + i * 2, 17.3f, -0.9f), 1.6f + (4 - Mathf.Abs(i - 4)) * 0.55f, s.Yaw + 180, i);
            s.Box(k, m, -13, 13, 0, 17, 12, 56); s.Box(k, m, -30, 30, 0, 17, 22, 46); s.Solid(-13, 13, 12, 56); s.Solid(-30, 30, 22, 46); foreach (var (a, b, v) in new[] { (-30f, 30f, 22f), (-13f, 13f, 12f) }) { Town.EuroLedge(k, m, s.W(a, 15, v), s.W(b, 15, v), 1, 0.9f); Town.EuroBalusters(k, m, s.W(a, 17, v + 0.4f), s.W(b, 17, v + 0.4f), 1.1f); } foreach (int e in new[] { -1, 1 }) { var side = s.In(e * 30, 0, e < 0 ? 46 : 22, e < 0 ? 90 : -90); Town.EuroLedge(k, m, side.W(0, 15, 0), side.W(24, 15, 0), 1, 0.9f); for (int i = 0; i < 4; i++) side.Box(k, ash, 2 + i * 5.6f, 5.4f + i * 5.6f, 3, 12, -0.16f, 0); s.Box(k, ash, Mathf.Min(e * 16, e * 27), Mathf.Max(e * 16, e * 27), 3, 12, 21.8f, 22); }
            Opening(k, s.In(0, 1.2f, 7), 0, 0, 4, 9, false, ash, M("#4A5A4E", 0.5f), 0.4f); Rotunda(k, s.W(0, 17, 34), 9.6f, 14, zinc, m, 24, false); foreach (float x in new[] { 166f, 239f }) { Trees(Town.EuroPlant.Linden, 8, x, -256, x, -270); Benches(x, -262, x, -262, 1, 90); } Lamps(168, -254, 236, -254, 4); Stroll(162, -254, 242, -254); Stroll(163, -256, 163, -322);
        }

        /// A great dome on a ring of columns, ribbed (gold leaf between the ribs, or plain), with a lantern on it.
        void Rotunda(Kit k, Vector3 at, float r, float drum, Material skin, Material m, int columns, bool gilt)
        {
            k.Cyl(m, at, r * 1.32f, 3, 32); at += Vector3.up * 3; k.Cyl(m, at, r * 0.96f, drum + 3, 28, false); for (int i = 0; i < columns; i++) { float a = i * 2 * Mathf.PI / columns; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Town.EuroColumn(k, m, at + d * r * 1.2f, r * 0.055f, drum * 0.8f, true, 10); if (i % 2 == 0) { var q = new Site(L, at + d * r * 0.96f, -a * Mathf.Rad2Deg - 90); Opening(k, q, 0, drum * 0.1f, r * 0.22f, drum * 0.56f, false, m, dark, 0.2f); } }
            k.Cyl(m, at + Vector3.up * drum * 0.8f, r * 1.3f, drum * 0.1f, 32); at += Vector3.up * drum; for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var q = new Site(L, at + d * r * 0.96f, -a * Mathf.Rad2Deg - 90); Opening(k, q, 0, 0.3f, r * 0.14f, 2.2f, false, m, dark, 0.14f); } k.Cyl(m, at + Vector3.up * 2.8f, r * 1.04f, 0.6f, 32); at += Vector3.up * 3.4f; k.Dome(skin, at, r, r * 1.12f, 32, 9);
            for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); for (int j = 0; j < 7; j++) { Vector3 F(float t) => at + d * Mathf.Cos(t) * r * 1.015f + Vector3.up * Mathf.Sin(t) * r * 1.135f; k.Tube(gilt ? gold : zinc, F(j * 0.21f), F((j + 1) * 0.21f), r * 0.035f, 5, false); } if (gilt) for (int j = 0; j < 3; j++) { float t = 0.25f + j * 0.36f, b = a + Mathf.PI / 12; var e = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)); k.Dome(gold, at + e * Mathf.Cos(t) * r * 0.99f + Vector3.up * Mathf.Sin(t) * r * 1.11f, r * 0.12f, r * 0.14f, 8, 3); } }
            at += Vector3.up * r * 1.1f; k.Cyl(m, at, r * 0.26f, r * 0.12f, 14); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(gilt ? gold : m, at + new Vector3(Mathf.Cos(a) * r * 0.2f, r * 0.12f, Mathf.Sin(a) * r * 0.2f), r * 0.03f, r * 0.42f, 6); } k.Cyl(gilt ? gold : m, at + Vector3.up * r * 0.54f, r * 0.27f, r * 0.08f, 14); k.Dome(skin, at + Vector3.up * r * 0.62f, r * 0.23f, r * 0.24f, 12, 5); k.Cyl(gilt ? gold : zinc, at + Vector3.up * r * 0.84f, r * 0.07f, gilt ? r * 0.9f : r * 0.35f, 8, false, 0.5f, 0.02f);
        }

        void Invalides()
        {
            K(-185, -330).Ground(gravel, L.R(-235.5f, -411.5f, -134, -250), 0.018f, 0.3f); foreach (int e in new[] { -1, 1 }) { K(-185 + e * 26, -272).Ground(lawn, L.R(-185 + Mathf.Min(e * 6, e * 46), -292, -185 + Mathf.Max(e * 6, e * 46), -254), 0.026f, 0.1f); for (int i = 0; i < 5; i++) { Trees(Town.EuroPlant.Linden, 7, -185 + e * 47.6f, -256 - i * 9); Cannon(-185 + e * (12 + i * 7), -297, 0); } }
            void Cannon(float x, float z, float yaw) { Town.EuroThing(L, P(x, 0, z), 2, 2, (k, p) => { var g = M("#5E7A6A", 0.5f); k.Tube(g, p + new Vector3(0, 0.95f, -0.9f), p + new Vector3(0, 1.25f, 1.7f), 0.26f, 12, true, 0.17f); foreach (int e in new[] { -1, 1 }) { k.Tube(iron, p + new Vector3(e * 0.55f, 0.6f, 0), p + new Vector3(e * 0.67f, 0.6f, 0), 0.6f, 16); k.Box(wood, p + new Vector3(e * 0.36f, 0.6f, -0.5f), new Vector3(0.14f, 0.4f, 2.2f)); } }); Solid(x - 0.8f, z - 1.4f, x + 0.8f, z + 1.6f); }
            var s = At(-185, -306, 180); var k = K(-185, -330); var m = sand; s.Box(k, m, -44, 44, 0, 14, 0, 14); s.Solid(-44, 44, 0, 14); for (int i = 0; i < 21; i++) { float u = -42 + i * 4.2f; if (Mathf.Abs(u) < 7) continue; Opening(k, s, u, 1.2f, 1.9f, 4.4f, false, ash, dark, 0.2f); Opening(k, s, u, 7.4f, 1.8f, 3.6f, false, ash, dark, 0.2f); s.Box(k, zinc, u - 0.9f, u + 0.9f, 14, 16.6f, -0.1f, 1.6f); s.Box(k, dark, u - 0.5f, u + 0.5f, 14.4f, 16, -0.14f, 0); } Town.EuroLedge(k, ash, s.W(-44, 13.2f, 0), s.W(44, 13.2f, 0), 0.9f, 0.8f); k.Hip(zinc, s.W(0, 14, 7), 88, 14, 6, 180, 0.4f);
            s.Box(k, m, -7, 7, 0, 18, -1.4f, 14); Town.EuroArches(k, m, s.W(-7, 0, -1.44f), s.W(7, 0, -1.44f), 18, 1, 0.62f, 10, 1, 1.2f, dark, ash); k.Dome(zinc, s.W(0, 18, 6), 7.4f, 5, 20, 5); Rider(k, s.W(0, 13, -2), 180, m);
            s.Box(k, m, -22, 22, 0, 22, 30, 74); s.Solid(-22, 22, 30, 74); s.Box(k, m, -10, 10, 0, 22, 14, 30); s.Solid(-10, 10, 14, 30); for (int f = 0; f < 4; f++) { var q = new Site(L, s.W(0, 0, 52) + Quaternion.Euler(0, 180 + f * 90, 0) * new Vector3(0, 0, -22), 180 + f * 90); for (int i = 0; i < 8; i++) { float u = -19 + i * 5.4f; if (Mathf.Abs(u) > 4) Town.EuroColumn(k, m, q.W(u, 0.6f, -0.7f), 0.7f, 9.4f); } Town.EuroLedge(k, ash, q.W(-22, 10, 0), q.W(22, 10, 0), 1, 1.4f); for (int i = 0; i < 5; i++) { Opening(k, q, -16 + i * 8, 12, 2.4f, 6.4f, false, ash, dark, 0.3f); if (i != 2) Opening(k, q, -16 + i * 8, 1, 2.2f, 6, false, ash, dark, 0.3f); } Town.EuroLedge(k, ash, q.W(-22, 21, 0), q.W(22, 21, 0), 1, 1); Town.EuroPediment(k, m, zinc, q.W(-8, 22, -0.4f), q.W(8, 22, -0.4f), 4, 4); }
            Rotunda(k, s.W(0, 22, 52), 10.4f, 12, gold, m, 20, true); Lamps(-224, -300, -146, -300, 6); Stroll(-185, -254, -185, -302); Stroll(-228, -299, -142, -299); Stroll(-231, -256, -231, -406);
        }

        void Luxembourg()
        {
            foreach (var r in Without(Rect.MinMaxRect(-28.5f, -411.5f, 48, -334.5f), Holes())) K(r.center.x, r.center.y).Ground(gravel, L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.018f, 0.3f); foreach (var (x0, z0, x1, z1) in new[] { (-24f, -354f, -4f, -338f), (22f, -354f, 44f, -338f), (-24f, -408f, 2f, -390f), (24f, -408f, 44f, -390f) }) { K((x0 + x1) / 2, z0).Ground(lawn, L.R(x0, z0, x1, z1), 0.03f, 0.1f); for (int i = 0; i < 3; i++) Trees(i % 2 == 0 ? Town.EuroPlant.Linden : Town.EuroPlant.Cherry, 7, Mathf.Lerp(x0 + 2, x1 - 2, i / 2f), z0 + 3); Town.EuroStatue(K(x0, z0), marble, P((x0 + x1) / 2, 0.03f, (z0 + z1) / 2 + 3), 3, 180, (int)x0 + 40); }
            var k = K(-6, -372); k.Cyl(slabs, P(-10, 0, -372), 11, 0.4f, 8, false); k.Ring(slabs, P(-10, 0, -372), 11, 0.46f, 8, 0, 360, true); k.Disc(water, P(-10, 0.32f, -372), 10.4f, 8, 0.2f); k.Cyl(M("#E6F1F4", 0.8f), P(-10, 0.3f, -372), 0.08f, 4, 6, false, 0.5f, 0.03f); Solid(-20.4f, -376.4f, 0.4f, -367.6f); Solid(-14.4f, -382.4f, -5.6f, -361.6f); Solid(-17.8f, -379.8f, -2.2f, -364.2f); string[] sails = { "#C8322E", "#F2F0EA", "#1F5C99", "#E8B93A" }; for (int i = 0; i < 6; i++) { var p = P(-10 + Mathf.Cos(i * 1.1f) * (4 + i % 3 * 2), 0.34f, -372 + Mathf.Sin(i * 1.1f) * (4 + i % 3 * 2)); k.Box(wood, p + Vector3.up * 0.06f, new Vector3(0.7f, 0.14f, 0.2f), i * 50); k.Tube(wood, p, p + Vector3.up * 0.9f, 0.012f, 4); k.Tri(M(sails[i % 4]), p + Vector3.up * 0.18f, p + Vector3.up * 0.88f, p + new Vector3(0.34f, 0.18f, 0.1f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(M(sails[i % 4]), p + new Vector3(0.34f, 0.18f, 0.1f), p + Vector3.up * 0.88f, p + Vector3.up * 0.18f, Vector2.right, Vector2.up, Vector2.zero); }
            for (int i = 0; i < 12; i++) { float a = i * 0.52f; Chair(P(-10 + Mathf.Cos(a) * 13.4f, -372 + Mathf.Sin(a) * 13.4f), 90 - a * Mathf.Rad2Deg + 180); } StairDown(DownB); Lamps(-24, -358, 44, -358, 5); Stroll(-24, -386.5f, 5, -386.5f); Stroll(-26, -336, 44, -336); Stroll(40, -340, 40, -406);
        }
        List<Rect> Holes() => new List<Rect> { DownA, DownB };
    }

    /// Windmill sails that turn slowly.
    public class Sails : MonoBehaviour { public float Speed = 14; void Update() => transform.Rotate(0, 0, -Speed * Time.deltaTime, Space.Self); }
}
