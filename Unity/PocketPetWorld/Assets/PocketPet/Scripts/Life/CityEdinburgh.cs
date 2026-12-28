using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Edinburgh: the castle on its black rock, the Royal Mile down to the palace, soot-dark tenements in the old town and
    /// golden Georgian terraces in the new one, with the gardens, the Gothic rocket of the Scott Monument and the clock over
    /// the station between them. Calton Hill has its unfinished temple, Arthur's Seat stands over it all with its crags, and
    /// the red railway bridge goes over the firth in the north.
    public class Edinburgh : EuroCity
    {
        public override string Id => "edinburgh"; public override string Name => "Edinburgh";
        public override string Language => "English"; public override string Hello => "Hiya, welcome!"; public override string Thanks => "Cheers, pal!";
        public override Vector2 Origin => new Vector2(-10000, -15800);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-480, -448, 480, 448);
        protected override float SX => 120; protected override float SZ => 272;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "CAR HIRE"; protected override string AirPaint => "#1F4E8C";
        protected override string Look => "old edinburgh"; protected override string Grand => "georgian stone";
        protected override string LookAt(float x, float z) => z > 33 ? "georgian stone" : Look;
        protected override (int, int) Floors(float x, float z) => z > 33 ? (3, 4) : z < -300 ? (4, 5) : (5, 7);
        protected override string Paving => "#6B6863"; protected override string Grass => "#7C9250"; protected override string Awning => "#1F3F6E";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden; protected override Town.EuroPlant YardTree => Town.EuroPlant.Birch;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Pine, Town.EuroPlant.Birch, Town.EuroPlant.Bush);
        protected override string TicketSign => "TICKETS"; protected override string CafeSign => "SHORTBREAD & TEA";
        protected override string[] Posters => new[] { "LONDON", "INVERNESS", "LOCH NESS", "DUBLIN", "GLENCOE", "SKYE", "YORK", "THE FRINGE" };
        protected override float WaterY(float x, float z) => Firth;
        const float Firth = -3;
        Material rag, soot, sand, slate, rock, red, tar, heather;
        Kit far;

        protected override string[] UpNames => new[] { "Lothian Road", "Castle Street", "The Mound", "North Bridge", "Leith Street", "South Bridge", "The Pleasance", "St Mary's Street", "Abbeyhill", "Holyrood Road" };
        protected override string[] AcrossNames => new[] { "Melville Drive", "Lauriston Place", "Grassmarket", "The Royal Mile", "Market Street", "Princes Street", "George Street", "Queen Street", "Heriot Row", "Great King Street", "Royal Terrace" };

        // ---------- The rock, the hills ----------

        /// The top of the castle rock: cliffs on three sides, the long slope of the esplanade to the east.
        public const float RockTop = 26; const float CX0 = -448, CX1 = -336, CZ0 = -206, CZ1 = -82, MileZ = -145;
        const float CalX = 378, CalZ = 248, CalTop = 22, SeatX = 760, SeatZ = -330;
        static float Soft(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Away(float x, float z, float x0, float z0, float x1, float z1) { float dx = Mathf.Max(0, Mathf.Max(x0 - x, x - x1)), dz = Mathf.Max(0, Mathf.Max(z0 - z, z - z1)); return Mathf.Sqrt(dx * dx + dz * dz); }
        protected override float Land(float x, float z)
        {
            if (x < -220 && z < -50 && z > -224)
            {
                float cliff = RockTop * (1 - Soft(0, 14, Away(x, z, CX0, CZ0, CX1, CZ1))), way = x > CX1 ? RockTop * (1 - Mathf.Clamp01((x - CX1) / 94)) * (1 - Soft(17, 34, Mathf.Abs(z - MileZ))) : 0; return Mathf.Max(cliff, way);
            }
            float c = Mathf.Sqrt((x - CalX) * (x - CalX) + (z - CalZ) * (z - CalZ)); if (c < 84) return CalTop * (1 - Soft(32, 82, c));
            float dx = x - SeatX, dz = z - SeatZ, d = Mathf.Sqrt(dx * dx + dz * dz); if (d < 262)
            {
                float crag = 38 * (1 - Soft(200, 216, d)) * Soft(110, 190, d) * Mathf.Clamp01(-dx / Mathf.Max(1, d) * 2.2f - 0.2f); return Mathf.Max(crag, 124 * Mathf.Pow(1 - Soft(0, 254, d), 1.25f) + 5 * Mathf.Sin(x * 0.07f) * Mathf.Cos(z * 0.06f) * (1 - Soft(120, 240, d)) * Soft(8, 40, d));
            }
            return 0;
        }
        protected override Material CityCover(float x, float z, float slope) => x < -220 && z < 0 ? slope > 0.42f ? rock : Mathf.Abs(z - MileZ) < 20 || x < CX1 + 4 ? null : grass : x > 280 && z > 150 ? grass : null;
        protected override Material Cover(float x, float z, float slope) => slope > 0.75f ? rock : Height(x, z) > 40 && Mathf.Sin(x * 0.05f) + Mathf.Cos(z * 0.06f) > 0.5f ? heather : grass;

        protected override void Plan()
        {
            Skin(); Up(-473, 14, -353, 9, -229, 14, -106, 9, -18, 14, 52, 14, 188, 14, 285, 9, 380, 9, 473, 14);
            Across(-441, 14, -310, 9, -225, 9, MileZ, 14, -47, 14, 33, 14, 96, 9, 151, 14, 248, 9, 344, 9, 441, 14);
            Wet(-1000, 640, -104, 872);
            Take(-466, -220.5f, -236, -54); Take(-466, -40, -236, 26); Take(-222, -40, -110.5f, 26); Take(-101.5f, -40, -25, 26); Take(-11, -40, 45, 26); Take(59, -40, 181, 26); Take(-101.5f, -220.5f, -25, -152); Take(384.5f, -220.5f, 466, -54); Take(-222, -305.5f, -110.5f, -229.5f); Take(59, -305.5f, 181, -229.5f); Take(289.5f, 158, 466, 339.5f);
            District("Edinburgh Castle", -466, -220, -236, -54); District("Princes Street Gardens", -466, -40, -25, 26); District("The Royal Mile", -236, -220, 384, -54); District("Holyrood", 384, -220, 480, -54); District("Grassmarket", -466, -305, -236, -220); District("New Town", -480, 33, 52, 448); District("Calton Hill", 289, 158, 466, 340); District("Southside", -480, -448, 480, -305); District("Arthur's Seat", 500, -590, 1000, -70); District("Queensferry", -1000, 480, -104, 872); District("Greyfriars", -222, -305, -110, -229);
            Sight("Edinburgh Castle", -270, MileZ, -90); Sight("Castle courtyard", -350, MileZ, -90); Sight("Royal Mile", -180, MileZ, 90); Sight("St Giles' Cathedral", -103, -186, 90); Sight("Scott Monument", -63, 28, 180); Sight("National Gallery", -166, 28, 180); Sight("Princes Street Gardens", -250, 0, -90); Sight("The Balmoral", 120, 34, 180);
            Sight("Greyfriars Kirk", -166, -227, 180); Sight("Old College", 120, -227, 180); Sight("Palace of Holyrood", 386, -137, 90); Sight("Calton Hill", 372, 206, 20); Sight("Arthur's Seat", 752, -344, -60); Sight("Salisbury Crags", 520, -330, 90); Sight("Forth Bridge", -470, 626, -40);
            Road("A8", Town.WayCountry, 8, true, -18, -444, -18, -700, 30, -860, 50, -996); Road("Queensferry Road", Town.WayCountry, 8, true, -473, 446, -473, 540, -540, 610, -700, 622, -994, 618); Road("London Road", Town.WayCountry, 8, true, 476, 33, 640, 40, 800, 80, 994, 84); Road("Queen's Drive", Town.WayCountry, 6, true, 476, -310, 494, -380, 520, -520, 620, -610, 780, -622, 994, -600);
            foreach (var g in new[] { (-466f, -40f, -25f, 26f), (289.5f, 158f, 466f, 339.5f), (-222f, -305.5f, -110.5f, -229.5f) }) Paint("#BFD3A2", g.Item1, g.Item2, g.Item3, g.Item4); Paint("#B9B2A6", -466, -220, -330, -54); Paint("#C9C9A0", 560, -520, 960, -140, 1); L.Map.Add((L.R(-1000, 640, -104, 872), Shapes.Hex("#A9CFE4"), 3));
        }

        void Skin()
        {
            rag = EuroTex.Stone("#8C8272", 0.8f); soot = EuroTex.Stone("#6E665A"); sand = EuroTex.Stone("#CDBD98"); slate = Surf.Get("shingle", "#4E545C", 1) ?? M("#4E545C", 0.2f); rock = Surf.Get("rock", "#6E6A62") ?? EuroTex.Stone("#6E6A62", 2); red = M("#A3362A", 0.35f); tar = M("#17191C", 0.45f); heather = Surf.Get("grass", "#8E7486", 1, true); roof = slate; water = EuroTex.Water("#4B7284");
        }

        protected override IEnumerator Sights()
        {
            far = new Kit { Chart = true }; Castle(); yield return null; Keep(); yield return null; Gardens(); yield return null; Monument(); yield return null; Gallery(); yield return null; Balmoral(); yield return null; Giles(); yield return null; Holyrood(); yield return null; Greyfriars(); yield return null; College(); yield return null; Calton(); yield return null; yield return Seat(); yield return ForthBridge(); Mile(); yield return null;
            far.Build(L.Root, "Skyline", true, true); far = null;
        }

        // ---------- The station's street side ----------

        protected override Material HallWall => EuroTex.Stone("#B9A986"); protected override float HallHigh => 16;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var s = At(x0, z, 0); float wide = x1 - x0; int n = 13; float bay = wide / n; foreach (float y in new[] { 8f, H - 0.2f }) Town.EuroLedge(k, sand, s.W(0, y, 0), s.W(wide, y, 0), 0.8f, 0.7f); for (int i = 0; i < n; i++) { float u = (i + 0.5f) * bay; Opening(k, s, u, 9.2f, 3, 5.2f, false, sand, dark); s.Box(k, sand, u - bay / 2 - 0.4f, u - bay / 2 + 0.4f, 0, H + 1.4f, -0.5f, 0); if (i % 3 == 0) { for (int g = 0; g < 5; g++) s.Box(k, HallWall, u - 4 + g * 0.8f, u + 4 - g * 0.8f, H + 0.6f + g * 1.1f, H + 1.7f + g * 1.1f, -0.2f, 1); Opening(k, s, u, H + 1.6f, 1.2f, 2.2f, false, sand, dark, 0.5f); } }
            foreach (float u in new[] { 5f, wide - 5 }) { k.Cyl(HallWall, s.W(u, 0, 4), 4.4f, H + 6, 16, false); k.Cyl(sand, s.W(u, H + 5, 4), 4.8f, 1, 16); k.Cyl(slate, s.W(u, H + 6, 4), 5.1f, 8, 16, false, 0.5f, 0.05f); k.Dome(gold, s.W(u, H + 14, 4), 0.35f, 0.6f, 8, 3); } Letters(P(SX, 8.5f, z - 0.85f), 180, "EDINBURGH WAVERLEY", "#23262B", 20, 0.95f);
        }

        // ---------- The castle ----------

        /// The half-moon battery, the gatehouse, the walls round the edge of the rock, cannon looking over the new town.
        void Castle()
        {
            const float Y = RockTop; Curtain(rag, soot, CX0 + 3, CZ0 + 3, CX1 - 3, CZ0 + 3, 5, 2.2f, 0, false); Curtain(rag, soot, CX0 + 3, CZ1 - 3, CX1 - 3, CZ1 - 3, 3.2f, 2.2f, 0, false); Curtain(rag, soot, CX0 + 3, CZ0 + 3, CX0 + 3, CZ1 - 3, 5, 2.2f, 0, false); Curtain(rag, soot, CX1 - 4, CZ0 + 3, CX1 - 4, CZ1 - 3 + 0.01f, 9, 2.6f, 5.6f, false);
            foreach (float z in new[] { MileZ - 7, MileZ + 7 }) Tower(rag, soot, CX1 - 2, z, 3.8f, 14, 18); Tower(rag, soot, CX0 + 5, CZ0 + 5, 4, 12, 16); Tower(rag, soot, CX0 + 5, CZ1 - 5, 4, 12, 16);
            // The great curved battery left of the gate, bigger than any tower.
            { float x = CX1 - 9, z = MileZ - 31; far.Cyl(rag, P(x, 6, z), 16.5f, 32, 36, true, 0.5f, 15.4f); far.Cyl(soot, P(x, 36.6f, z), 16, 1, 36); for (int i = 0; i < 22; i++) { float a = i * Mathf.PI / 11; far.Box(rag, P(x + Mathf.Cos(a) * 15, 39, z + Mathf.Sin(a) * 15), new Vector3(1.4f, 2.2f, 2.6f), -a * Mathf.Rad2Deg); } Solid(x - 14, z - 14, x + 14, z + 14); L.Solid(L.R(x - 16, z - 7, x + 16, z + 7)); }
            var k = K(CX1, MileZ); var s = At(CX1 - 1, MileZ, -90); k.Box(gold, P(CX1 - 2.2f, Y + 8.6f, MileZ), new Vector3(0.2f, 1.6f, 1.6f), 0, 1, true, true); Letters(P(CX1 - 2, Y + 7.8f, MileZ), 90, "EDINBURGH CASTLE", "#E9DFC4", 6, 0.6f);
            // The esplanade: tattoo stands on both sides, flags, sentries in kilts.
            var blue = M("#1F4E8C", 0.3f); foreach (int e in new[] { -1, 1 }) for (int r = 0; r < 3; r++) { for (int seg = 0; seg < 3; seg++) { float x0 = CX1 + 16 + seg * 13, z = MileZ + e * (12.5f + r * 1.2f), y = Height(x0 + 6, z); K(x0, z).Box(blue, P(x0 + 6, y + 0.4f + r * 0.4f, z), new Vector3(11.6f, 0.8f + r * 0.8f, 1.1f), 0, 1, true, true); } } foreach (int e in new[] { -1, 1 }) L.Solid(L.R(CX1 + 16, MileZ + Mathf.Min(e * 12, e * 16), CX1 + 55, MileZ + Mathf.Max(e * 12, e * 16)));
            for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { float x = CX1 + 12 + i * 13, z = MileZ + e * 10; Flag(x, z, i % 2 == 0); } Piper(CX1 + 5, MileZ - 3.6f, 90, false); Piper(CX1 + 5, MileZ + 3.6f, 90, false); Stroll(CX1 + 80, MileZ, CX1 + 6, MileZ); Stroll(CX1 - 10, MileZ + 4, CX0 + 40, MileZ + 4);
            // Cannon along the north wall; the one o'clock gun is the last.
            for (int i = 0; i < 6; i++) Cannon(CX0 + 24 + i * 15, CZ1 - 7.4f, i == 5);
        }

        /// Where the one o'clock gun stands (world), and the muzzle's direction is north.
        public static readonly Vector3 Gun = new Vector3(-10000 + CX0 + 24 + 75, RockTop, -15800 + CZ1 - 7.4f);
        void Cannon(float x, float z, bool modern) { var bz = modern ? M("#4A5648", 0.4f) : tar; Town.EuroThing(L, G(x, z), 2, 2, (k, p) => { k.Tube(bz, p + new Vector3(0, 0.95f, -1.1f), p + new Vector3(0, 1.35f, modern ? 2.8f : 1.5f), 0.24f, 12, true, 0.14f); foreach (int e in new[] { -1, 1 }) { k.Tube(modern ? tar : wood, p + new Vector3(e * 0.55f, 0.55f, 0), p + new Vector3(e * 0.7f, 0.55f, 0), 0.55f, 16); k.Box(modern ? bz : wood, p + new Vector3(e * 0.3f, 0.6f, -0.9f), new Vector3(0.14f, 0.5f, 2.2f), Quaternion.Euler(8, 0, 0), Vector2.one, true, true); } }); Solid(x - 0.8f, z - 1.4f, x + 0.8f, z + 1.4f); }

        void Flag(float x, float z, bool saltire)
        {
            float y = Height(x, z); Town.EuroThing(L, P(x, y, z), 2, 9, (k, p) => { k.Tube(white, p, p + Vector3.up * 8.6f, 0.06f, 7, true, 0.04f); var c = p + new Vector3(0.95f, 7.7f, 0); k.Box(saltire ? M("#1F4E9C") : M("#F0B92E"), c, new Vector3(1.8f, 1.15f, 0.03f), 0, 1, true, true); if (saltire) foreach (int e in new[] { -1, 1 }) k.Box(white, c, new Vector3(2.05f, 0.2f, 0.05f), Quaternion.Euler(0, 0, e * 32), Vector2.one, true, true); else { k.Box(M("#B8141E"), c, new Vector3(0.7f, 0.5f, 0.05f), 0, 1, true, true); k.Box(M("#B8141E"), c + new Vector3(0.25f, 0.3f, 0), new Vector3(0.25f, 0.3f, 0.05f), 0, 1, true, true); } }); Solid(x - 0.15f, z - 0.15f, x + 0.15f, z + 0.15f);
        }

        /// Someone in a kilt, with the pipes or standing guard.
        void Piper(float x, float z, float yaw, bool pipes)
        {
            Town.EuroThing(L, G(x, z), 0.8f, 2.2f, (k, p) =>
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => p + q * new Vector3(a, b, c); var coat = M(pipes ? "#22252B" : "#1F3A2E", 0.2f); var kilt = M("#24513A", 0.1f); var line = M("#1B2F5A", 0.1f); var skin = M("#E0B69C", 0.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(skin, A(e * 0.1f, 0.42f, 0), A(e * 0.1f, 0.62f, 0), 0.055f, 8); k.Tube(white, A(e * 0.1f, 0.06f, 0), A(e * 0.1f, 0.44f, 0), 0.06f, 8); k.Box(tar, A(e * 0.1f, 0.05f, 0.04f), new Vector3(0.1f, 0.1f, 0.27f), q, Vector2.one, true, true); }
                k.Tube(kilt, A(0, 0.58f, 0), A(0, 1.02f, 0), 0.25f, 14, true, 0.17f); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Tube(line, A(Mathf.Cos(a) * 0.252f, 0.585f, Mathf.Sin(a) * 0.252f), A(Mathf.Cos(a) * 0.175f, 1.01f, Mathf.Sin(a) * 0.175f), 0.012f, 4, false); } k.Dome(white, A(0, 0.76f, 0.22f), 0.07f, 0.12f, 8, 3); k.Tube(coat, A(0, 0.98f, 0), A(0, 1.48f, 0), 0.18f, 12, true, 0.21f); k.Tube(skin, A(0, 1.46f, 0), A(0, 1.66f, 0), 0.07f, 8, true, 0.1f); k.Dome(skin, A(0, 1.64f, 0), 0.105f, 0.14f, 10, 4); k.Cyl(tar, A(0, 1.74f, 0), 0.115f, 0.24f, 12, true, 0.5f, 0.1f); k.Cyl(M("#B8141E"), A(-0.11f, 1.86f, 0), 0.03f, 0.14f, 6);
                if (pipes) { k.Dome(M("#24513A"), A(-0.2f, 1.15f, 0.16f), 0.19f, 0.26f, 12, 5); for (int i = 0; i < 3; i++) { k.Tube(tar, A(-0.2f + i * 0.04f, 1.35f, 0.08f), A(-0.34f + i * 0.1f, 2.05f - i * 0.13f, -0.22f), 0.022f, 6); k.Dome(white, A(-0.34f + i * 0.1f, 2.05f - i * 0.13f, -0.22f), 0.035f, 0.04f, 6, 2); } k.Tube(tar, A(-0.08f, 1.3f, 0.26f), A(0.02f, 1.6f, 0.13f), 0.014f, 5); k.Tube(wood, A(-0.1f, 1.18f, 0.32f), A(0.04f, 0.86f, 0.42f), 0.018f, 5); foreach (int e in new[] { -1, 1 }) k.Tube(coat, A(e * 0.22f, 1.42f, 0), A(e * 0.05f, 1.06f, 0.34f), 0.055f, 7); }
                else { foreach (int e in new[] { -1, 1 }) k.Tube(coat, A(e * 0.23f, 1.43f, 0), A(e * 0.27f, 0.92f, 0.04f), 0.06f, 7); k.Tube(wood, A(0.3f, 0.02f, 0.1f), A(0.3f, 1.05f, 0.1f), 0.03f, 6); k.Tube(tar, A(0.3f, 1.05f, 0.1f), A(0.3f, 1.5f, 0.1f), 0.015f, 5); }
            }); Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f);
        }

        /// What stands on the rock: the great hall, the palace with its clock tower, the tiny chapel, barracks.
        void Keep()
        {
            const float Y = RockTop; void Hall(float x0, float z0, float x1, float z1, float high, float yaw, int seed)
            {
                float w = x1 - x0, d = z1 - z0; var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, rag, x0, x1, Y - 0.5f, Y + high, z0, z1); Solid(x0, z0, x1, z1); k.Gable(slate, rag, P((x0 + x1) / 2, Y + high, (z0 + z1) / 2), yaw == 0 ? w : d, yaw == 0 ? d : w, (yaw == 0 ? d : w) * 0.42f, yaw, 0.3f, 0.5f);
                foreach (var (at, turn, len) in new[] { (P(x0, Y, z0), 0f, w), (P(x1, Y, z1), 180f, w), (P(x0, Y, z1), 90f, d), (P(x1, Y, z0), -90f, d) }) { var s = new Site(L, at, turn); int n = Mathf.Max(1, Mathf.RoundToInt(len / 5)); for (int i = 0; i < n; i++) for (float y = 1.4f; y < high - 2.6f; y += 4) { float u = (i + 0.5f) * len / n; if (y < 2 && i == n / 2) Opening(k, s, u, 0.1f, 1.8f, 3, true, sand, wood, 0.3f); else Opening(k, s, u, y, 1.2f, 2.3f, false, sand, dark, 0.22f); } s.Box(k, soot, 0, len, high - 0.4f, high + 0.1f, -0.3f, 0); }
                // Crow-stepped gables, a chimney on each.
                for (int e = -1; e <= 1; e += 2) { float half = (yaw == 0 ? d : w) / 2, rise = half * 0.84f; for (int i = 0; i < 6; i++) { float o = half * (1 - i / 6f), y = Y + high + rise * (i / 6f); foreach (int f in new[] { -1, 1 }) { var c = yaw == 0 ? P((x0 + x1) / 2 + e * (w / 2 - 0.3f), y + 0.5f, (z0 + z1) / 2 + f * (o - half / 12)) : P((x0 + x1) / 2 + f * (o - half / 12), y + 0.5f, (z0 + z1) / 2 + e * (d / 2 - 0.3f)); k.Box(sand, c, yaw == 0 ? new Vector3(0.8f, 1.6f, half / 6 + 0.1f) : new Vector3(half / 6 + 0.1f, 1.6f, 0.8f), 0, 0.5f, true, true); } } var top = yaw == 0 ? P((x0 + x1) / 2 + e * (w / 2 - 0.9f), Y + high + rise, (z0 + z1) / 2) : P((x0 + x1) / 2, Y + high + rise, (z0 + z1) / 2 + e * (d / 2 - 0.9f)); k.Box(rag, top + Vector3.up * 0.8f, new Vector3(1.4f, 3, 1.4f), 0, 0.5f); for (int c = 0; c < 2; c++) k.Cyl(M("#B5603A"), top + new Vector3(-0.3f + c * 0.6f, 2.3f, 0), 0.18f, 0.7f, 8); }
            }
            Hall(-385, -200, -363, -187, 11, 0, 1); Hall(-400, -196, -387, -164, 13, 90, 2); Hall(-442, -190, -428, -132, 12, 90, 3); Hall(-424, -122, -388, -108, 9, 0, 4);
            // The clock tower and the crown on it, the chapel, a square with the crown's stone under glass.
            { var k = K(-393, -160); var s = At(-393, -158, 180); s.Box(k, rag, -4, 4, 0, 24, -4, 4); s.Solid(-4, 4, -4, 4); for (int f = 0; f < 4; f++) { var q = new Site(L, P(-393, Y, -158) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -4), f * 90); foreach (float y in new[] { 5f, 11 }) Opening(k, q, 0, y, 1.4f, 3, true, sand, dark); k.Tube(white, q.W(0, 19, 0), q.W(0, 19, -0.2f), 1.7f, 24); k.Tube(gold, q.W(0, 19, 0), q.W(0, 19, -0.14f), 1.9f, 24); k.Box(tar, q.W(0.3f, 19.4f, -0.26f), new Vector3(0.12f, 1.3f, 0.05f), Quaternion.Euler(0, q.Yaw, -40), Vector2.one, true, true); k.Box(tar, q.W(-0.4f, 19, -0.26f), new Vector3(0.12f, 0.9f, 0.05f), Quaternion.Euler(0, q.Yaw, 90), Vector2.one, true, true); Merlons(k, rag, q.W(-4, 24, 0.3f), q.W(4, 24, 0.3f), false, 1, 1.2f); } Flagpole(-393, Y + 24, -158); var deck = High(-396.4f, -161.4f, -389.6f, -154.6f, Y + 24.05f, 1.3f); Ladder(-393, -153.9f, 0, 24.05f, deck, 1.8f, Y); }
            { var k = K(-368, -120); B(k, rag, -374, -362, Y, Y + 4.6f, -122, -115); Solid(-374, -122, -362, -115); k.Gable(slate, rag, P(-368, Y + 4.6f, -118.5f), 12, 7, 2.6f, 0, 0.2f, 0.5f); var s = At(-370, -122, 0); Opening(k, s, 5, 0, 1.2f, 2.3f, false, sand, wood, 0.4f); for (int i = 0; i < 2; i++) Opening(k, s, -1 + i * 3, 1.5f, 0.5f, 1.6f, false, sand, glass, 0.3f); }
            { var k = K(-410, -150); k.Ground(slabs, L.R(-426, -162, -402, -126), Y + 0.03f, 0.5f); k.Block(sand, P(-414, Y, -146), new Vector3(3.4f, 0.8f, 2.4f)); k.Box(sand, P(-414, Y + 1.05f, -146), new Vector3(1.2f, 0.5f, 0.8f), 0, 0.5f, true, true); k.Box(Town.Fit.HouseGlass, P(-414, Y + 1.4f, -146), new Vector3(2.4f, 1.3f, 1.7f)); Solid(-415.8f, -147.3f, -412.2f, -144.7f); } Benches(-404, -132, -404, -124, 2, -90); Lamps(-344, -139, -404, -139, 4); Someone(-412, Y, -142.6f, 180); Someone(-360, Y, -130, 40); Someone(-380, Y, -92, 0);
        }
        void Flagpole(float x, float y, float z) { var k = K(x, z); k.Tube(white, P(x, y, z), P(x, y + 9, z), 0.08f, 7, true, 0.05f); k.Box(M("#1F4E9C"), P(x + 1.6f, y + 8, z), new Vector3(3, 1.8f, 0.04f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) k.Box(white, P(x + 1.6f, y + 8, z), new Vector3(3.4f, 0.3f, 0.06f), Quaternion.Euler(0, 0, e * 31), Vector2.one, true, true); }

        // ---------- The gardens under the rock ----------

        void Gardens()
        {
            K(-350, -8).Ground(lawn, L.R(-466, -40, -236, 26), 0.012f, 0.1f); K(-350, -8).Ground(gravel, L.R(-466, -4, -236, 0), 0.02f, 0.3f); K(-350, -8).Ground(gravel, L.R(-352, -40, -348, 26), 0.021f, 0.3f);
            // The golden and blue fountain, right under the castle.
            { float x = -400, z = -20; var teal = M("#2E8C9A", 0.5f); var k = K(x, z); k.Cyl(sand, P(x, 0, z), 9, 0.7f, 36); k.Disc(water, P(x, 0.72f, z), 8.4f, 36); k.Cyl(teal, P(x, 0.4f, z), 3, 2.4f, 16, true, 0.5f, 2); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.78f; Town.EuroStatue(k, gold, P(x + Mathf.Cos(a) * 2.7f, 1.6f, z + Mathf.Sin(a) * 2.7f), 2.4f, 90 - a * Mathf.Rad2Deg, i); k.Dome(teal, P(x + Mathf.Cos(a + 0.78f) * 4.4f, 0.7f, z + Mathf.Sin(a + 0.78f) * 4.4f), 1, 0.7f, 10, 3); } k.Cyl(gold, P(x, 2.8f, z), 3.6f, 0.4f, 24, true, 0.5f, 3.9f); k.Cyl(teal, P(x, 3.2f, z), 0.9f, 2.4f, 12, true, 0.5f, 0.7f); k.Cyl(gold, P(x, 5.6f, z), 2, 0.3f, 20, true, 0.5f, 2.2f); Town.EuroStatue(k, gold, P(x, 5.9f, z), 3, 0, 0); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Tube(M("#DDEFF4", 0.8f), P(x + Mathf.Cos(a) * 3.8f, 3.1f, z + Mathf.Sin(a) * 3.8f), P(x + Mathf.Cos(a) * 4.8f, 0.8f, z + Mathf.Sin(a) * 4.8f), 0.04f, 4, false); } Solid(x - 8.4f, z - 8.4f, x + 8.4f, z + 8.4f); }
            // The flower clock.
            { var c = P(-250, 0.1f, 14); var k = K(-250, 14); k.Disc(M("#4C6B32"), c + Vector3.up * 0.1f, 5, 32); string[] f = { "#D93A4A", "#F2C53D", "#8E5AC8", "#F4F1E8" }; for (int i = 0; i < 60; i++) { float a = i * Mathf.PI / 30; k.Dome(M(f[i / 5 % 4]), c + new Vector3(Mathf.Cos(a) * (i % 5 == 0 ? 3.6f : 4.4f), 0.1f, Mathf.Sin(a) * (i % 5 == 0 ? 3.6f : 4.4f)), i % 5 == 0 ? 0.42f : 0.26f, 0.3f, 7, 2); } k.Box(tar, c + new Vector3(0.9f, 0.45f, 0.9f), new Vector3(0.2f, 0.08f, 3), 45, 1, true, true); k.Box(tar, c + new Vector3(-0.7f, 0.45f, 0.4f), new Vector3(0.24f, 0.08f, 1.9f), -60, 1, true, true); Solid(-255, 9, -245, 19); }
            // A bandstand, trees, benches with names on them, rows of tulips, a squirrel or two.
            { float x = -300, z = -22; var k = K(x, z); k.Cyl(sand, P(x, 0, z), 6, 0.8f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; k.Cyl(green, P(x + Mathf.Cos(a) * 5.3f, 0.8f, z + Mathf.Sin(a) * 5.3f), 0.11f, 3.4f, 8); } k.Cyl(M("#3E5E54", 0.4f), P(x, 4.2f, z), 6.4f, 2.6f, 8, false, 0.5f, 0.4f); k.Dome(gold, P(x, 6.8f, z), 0.4f, 0.7f, 8, 3); Solid(x - 5.6f, z - 5.6f, x + 5.6f, z + 5.6f); }
            for (float x = -458; x < -240; x += 17) { Trees(Town.EuroPlant.Linden, 10, x, 21); if (Mathf.Abs(x + 400) > 14 && Mathf.Abs(x + 300) > 10) Trees(x % 2 == 0 ? Town.EuroPlant.Cherry : Town.EuroPlant.Birch, 8, x + 5, -34); } Benches(-452, 3, -250, 3, 12, 180); Lamps(-460, -6, -240, -6, 9); string[] bloom = { "#D93A4A", "#F2C53D", "#E8762C", "#C77BC0" }; for (int i = 0; i < 40; i++) { float x = -460 + i * 5.5f; int n = i; Town.EuroThing(L, P(x, 8), 2.4f, 0.6f, (k, p) => { for (int j = 0; j < 14; j++) { var q = p + new Vector3((j % 7 - 3) * 0.6f, 0, j / 7 * 0.6f); k.Cyl(M("#4C7A34"), q, 0.02f, 0.32f, 4, false); k.Dome(M(bloom[(n + j) % 4]), q + Vector3.up * 0.3f, 0.09f, 0.16f, 6, 2); } }); }
            Stroll(-460, -2, -240, -2); Stroll(-350, -38, -350, 24); K(17, -8).Ground(lawn, L.R(-11, -40, 45, 26), 0.012f, 0.1f); K(17, -8).Ground(slabs, L.R(12, -40, 22, 26), 0.02f, 0.5f); Trees(Town.EuroPlant.Linden, 9, -4, -30, -4, -10, -4, 12, 38, -30, 38, -10, 38, 12); Benches(8, -30, 8, 14, 4, 90); Piper(17, 20, 0, true); Rider(K(17, -20), P(17, 3, -20), 180, M("#4E6A5E", 0.5f)); K(17, -20).Block(sand, P(17, 0, -20), new Vector3(3.4f, 3, 5.4f)); Solid(15.2f, -22.8f, 18.8f, -17.2f); Lamps(12, -36, 12, 22, 4);
        }

        /// The black Gothic rocket for a writer: open at the bottom with him sitting in it, buttress on buttress, 61 m. You
        /// can climb it by the ladder at its back.
        void Monument()
        {
            const float x = -63, z = -8; K(x, z).Ground(slabs, L.R(-101.5f, -40, -25, 26), 0.014f, 0.5f); var k = far; k.Block(soot, P(x, 0, z), new Vector3(20, 1.2f, 20)); k.Block(soot, P(x, 1.2f, z), new Vector3(17.6f, 0.6f, 17.6f)); Solid(x - 10, z - 10, x + 10, z + 10);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 })
            {
                B(k, soot, x + a * 5 - 1.4f, x + a * 5 + 1.4f, 1.8f, 17, z + b * 5 - 1.4f, z + b * 5 + 1.4f); B(k, soot, x + a * 8 - 1, x + a * 8 + 1, 1.8f, 13, z + b * 8 - 1, z + b * 8 + 1); Pyr(k, soot, P(x + a * 8, 13, z + b * 8), 1.1f, 8, 0.04f, 0); k.Tube(soot, P(x + a * 7.8f, 12, z + b * 7.8f), P(x + a * 4.6f, 18, z + b * 4.6f), 0.55f, 6); B(k, soot, x + a * 4.6f - 0.7f, x + a * 4.6f + 0.7f, 20, 30, z + b * 4.6f - 0.7f, z + b * 4.6f + 0.7f); Pyr(k, soot, P(x + a * 4.6f, 30, z + b * 4.6f), 0.8f, 6.5f, 0.04f); k.Tube(soot, P(x + a * 4.4f, 27, z + b * 4.4f), P(x + a * 2, 33, z + b * 2), 0.35f, 6); foreach (float y in new[] { 5f, 9 }) Town.EuroStatue(k, soot, P(x + a * 8, y, z + b * 9.1f), 1.7f, b > 0 ? 0 : 180, a + 2);
            }
            for (int f = 0; f < 4; f++) { var s = new Site(L, P(x, 0, z) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -6.4f), f * 90); Town.EuroArches(k, soot, s.W(-3.7f, 1.8f, 0.6f), s.W(3.7f, 1.8f, 0.6f), 15, 1, 0.5f, 8.6f, 2, 1.2f, null, soot, true); for (int g = 0; g < 7; g++) s.Box(k, soot, -3 + g * 0.43f, 3 - g * 0.43f, 17 + g * 0.8f, 17.8f + g * 0.8f, 0, 0.7f); Opening(k, s.In(0, 0, 2), 0, 21.6f, 2.2f, 7.4f, true, soot, dark); Opening(k, s.In(0, 0, 3.4f), 0, 34, 1.4f, 6, true, soot, dark, 0.3f); }
            B(k, soot, x - 6.4f, x + 6.4f, 16.4f, 18, z - 6.4f, z + 6.4f); B(k, soot, x - 4.4f, x + 4.4f, 18, 31, z - 4.4f, z + 4.4f); B(k, soot, x - 5, x + 5, 31, 32, z - 5, z + 5); B(k, soot, x - 3, x + 3, 32, 42, z - 3, z + 3); B(k, soot, x - 3.5f, x + 3.5f, 42, 42.8f, z - 3.5f, z + 3.5f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Pyr(k, soot, P(x + a * 3, 42.8f, z + b * 3), 0.5f, 4, 0.03f); Pyr(k, soot, P(x, 42.8f, z), 2.2f, 16, 0.25f); for (int i = 0; i < 9; i++) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { float t = i / 9f, w = 2.2f * (1 - t) + 0.2f; k.Box(soot, P(x + a * w, 43.4f + t * 14.6f, z + b * w), new Vector3(0.4f, 0.4f, 0.4f), 45, 1, true, true); } k.Cyl(soot, P(x, 58.6f, z), 0.5f, 0.5f, 8); k.Cyl(soot, P(x, 59, z), 0.16f, 2.4f, 6, false, 0.5f, 0.02f);
            { var m = K(x, z); m.Block(sand, P(x, 1.8f, z), new Vector3(3, 1.4f, 3)); m.Block(marble, P(x, 3.2f, z), new Vector3(1.6f, 0.9f, 1.5f)); m.Tube(marble, P(x, 4, z), P(x, 5.4f, z - 0.1f), 0.5f, 10, true, 0.4f); m.Dome(marble, P(x, 5.7f, z), 0.28f, 0.4f, 10, 4); foreach (int e in new[] { -1, 1 }) m.Tube(marble, P(x + e * 0.3f, 4.2f, z), P(x + e * 0.32f, 3.9f, z + 1), 0.22f, 8); m.Tube(marble, P(x + 1.1f, 3.4f, z + 0.6f), P(x + 1.1f, 3.6f, z - 0.5f), 0.26f, 8); m.Dome(marble, P(x + 1.1f, 3.8f, z + 0.8f), 0.2f, 0.28f, 8, 3); }
            var deck = High(x - 6.2f, z - 6.2f, x + 6.2f, z + 6.2f, 18.05f, 1.2f); deck.Blocks.Add(L.R(x - 4.5f, z - 4.5f, x + 4.5f, z + 4.5f)); Ladder(x + 1.5f, z - 10, 180, 18.05f, deck, 4.6f); Benches(-96, 18, -30, 18, 4, 0); Trees(Town.EuroPlant.Linden, 10, -96, -34, -80, -34, -46, -34, -30, -34); Lamps(-96, 23, -30, 23, 4); Stroll(-98, 22, -28, 22); Someone(x + 14, 0, z + 4, -90);
        }

        /// A Greek temple for paintings, columns all round.
        void Gallery()
        {
            K(-166, -8).Ground(slabs, L.R(-222, -40, -110.5f, 26), 0.014f, 0.5f); const float x0 = -186, x1 = -146, z0 = -32, z1 = 8; var k = K(-166, -10); B(k, sand, x0, x1, 0, 1.4f, z0, z1); B(k, sand, x0 + 3, x1 - 3, 1.4f, 11, z0 + 3, z1 - 5); Solid(x0, z0, x1, z1); for (int i = 0; i < 8; i++) foreach (float z in new[] { z0 + 1.2f, z1 - 1.4f }) Town.EuroColumn(k, sand, P(x0 + 1.6f + i * 5.26f, 1.4f, z), 0.62f, 9.4f, false, 14); for (int i = 1; i < 7; i++) foreach (float x in new[] { x0 + 1.6f, x1 - 1.6f }) Town.EuroColumn(k, sand, P(x, 1.4f, z0 + 1.2f + i * 5.3f), 0.62f, 9.4f, false, 14);
            B(k, sand, x0, x1, 10.8f, 13, z0, z1); Town.EuroLedge(k, sand, P(x0, 13, z0), P(x1, 13, z0), 0.6f, 0.5f); Town.EuroPediment(k, sand, slate, P(x0, 13.4f, z0), P(x1, 13.4f, z0), 5, 20); Town.EuroPediment(k, sand, slate, P(x1, 13.4f, z1), P(x0, 13.4f, z1), 5, 20); { var s = At(-166, z1 - 5, 180); Opening(k, s, 0, 1.4f, 2.6f, 5, false, white, wood, 0.4f); } for (int i = 0; i < 5; i++) B(k, sand, -172, -160, 0, 1.4f - i * 0.28f, z1 + i * 0.4f, z1 + 0.4f + i * 0.4f); Letters(P(-166, 11.9f, z1 + 0.1f), 0, "NATIONAL GALLERY", "#4A4234", 18, 1);
            Benches(-214, 14, -190, 14, 2, 0); Trees(Town.EuroPlant.Cherry, 7, -214, -30, -214, -12, -118, -30, -118, -12); Lamps(-216, 21, -116, 21, 6); Stroll(-218, 18, -114, 18); Piper(-136, 16, 0, true);
        }

        /// The great hotel by the station with its clock three minutes fast.
        void Balmoral()
        {
            const float x0 = 74, x1 = 168, z0 = -30, z1 = 14, H = 24; K(120, -8).Ground(slabs, L.R(59, -40, 181, 26), 0.014f, 0.5f); foreach (var (a, b) in new[] { (x0, 105f), (105f, 137f), (137f, x1) }) B(K((a + b) / 2, -8), sand, a, b, 0, H, z0, z1); Solid(x0, z0, x1, z1);
            foreach (var (at, yaw, len) in new[] { (P(x0, z0), 0f, x1 - x0), (P(x1, z0), -90f, z1 - z0), (P(x1, z1), 180f, x1 - x0), (P(x0, z1), 90f, z1 - z0) }) { var s = new Site(L, at, yaw); int n = Mathf.RoundToInt(len / 4.6f); float bay = len / n; for (int i = 0; i < n; i++) { float u = (i + 0.5f) * bay; var c = s.W(u, 0, -1); var k = K(c.x - L.Origin.x, c.z - L.Origin.y); for (int f = 0; f < 5; f++) Opening(k, s, u, f == 0 ? 0.6f : 6 + (f - 1) * 4.4f, f == 0 ? 2.4f : 1.5f, f == 0 ? 4 : 2.8f, false, pale, f == 0 ? warm : dark, 0.25f); if (i % 4 == 1) { for (int g = 0; g < 5; g++) s.Box(k, sand, u - 3 + g * 0.6f, u + 3 - g * 0.6f, H + g * 1.3f, H + 1.3f + g * 1.3f, -0.2f, 0.8f); Opening(k, s, u, H + 1, 1.3f, 2.6f, false, pale, dark, 0.4f); } s.Box(k, pale, u - bay / 2, u + bay / 2, 5.2f, 5.7f, -0.7f, 0); s.Box(k, pale, u - bay / 2, u + bay / 2, H - 0.6f, H, -0.9f, 0); } }
            { var k = K(120, -8); for (float x = x0; x < x1 - 1; x += 31.4f) K(x + 15, -8).Hip(slate, P(x + 15.67f, H, -8), 31.4f, z1 - z0, 9, 0); foreach (float x in new[] { x0 + 1, x1 - 1 }) foreach (float z in new[] { z0 + 1, z1 - 1 }) { k.Cyl(sand, P(x, 0, z), 3.4f, H + 3, 16, false); k.Dome(M("#5E8E7E", 0.4f), P(x, H + 3, z), 3.7f, 4.6f, 16, 6); k.Cyl(gold, P(x, H + 7.4f, z), 0.1f, 2, 6); } }
            { float x = 120, z = 11; var k = far; B(k, sand, x - 5, x + 5, 0, 44, z - 5, z + 5); Solid(x - 5, z - 5, x + 5, z + 5); for (int f = 0; f < 4; f++) { var q = new Site(L, P(x, 0, z) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -5), f * 90); foreach (int e in new[] { -1, 1 }) { q.Box(k, pale, e * 5 - 0.6f, e * 5 + 0.6f, 0, 44, -0.4f, 0.2f); Opening(k, q, e * 1.9f, 27, 1.6f, 5.4f, true, pale, dark); for (int g = 0; g < 4; g++) Opening(k, q, e * 1.9f, 6.4f + g * 4.6f, 1.6f, 3, false, pale, dark, 0.25f); } Opening(k, q, 0, 0.2f, 3, 4.6f, false, pale, f == 2 ? warm : wood, 0.5f); foreach (float y in new[] { 5.4f, 24.6f, 33.4f }) q.Box(k, pale, -5.2f, 5.2f, y, y + 0.5f, -0.5f, 0); k.Tube(pale, q.W(0, 38.4f, 0), q.W(0, 38.4f, -0.3f), 3.3f, 32); k.Tube(warm, q.W(0, 38.4f, -0.28f), q.W(0, 38.4f, -0.42f), 2.9f, 32); for (int h = 0; h < 12; h++) { float a = h * Mathf.PI / 6; k.Box(tar, q.W(Mathf.Sin(a) * 2.4f, 38.4f + Mathf.Cos(a) * 2.4f, -0.5f), new Vector3(0.18f, 0.6f, 0.05f), Quaternion.Euler(0, q.Yaw, 0) * Quaternion.Euler(0, 0, -h * 30), Vector2.one, true, true); } k.Box(tar, q.W(0.5f, 39, -0.56f), new Vector3(0.2f, 2.1f, 0.05f), Quaternion.Euler(0, q.Yaw, 0) * Quaternion.Euler(0, 0, -40), Vector2.one, true, true); k.Box(tar, q.W(-0.6f, 38.2f, -0.6f), new Vector3(0.24f, 1.5f, 0.05f), Quaternion.Euler(0, q.Yaw, 0) * Quaternion.Euler(0, 0, 105), Vector2.one, true, true); q.Box(k, pale, -5.8f, 5.8f, 43.2f, 44, -0.8f, 0); } foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Pyr(k, slate, P(x + a * 4.4f, 44, z + b * 4.4f), 1.2f, 5, 0.05f); k.Cyl(sand, P(x, 44, z), 4, 5, 8, false); k.Dome(slate, P(x, 49, z), 4.3f, 5.4f, 8, 5); k.Cyl(sand, P(x, 54, z), 1.2f, 2.4f, 8); k.Cyl(slate, P(x, 56.4f, z), 1.5f, 4, 8, false, 0.5f, 0.05f); }
            Letters(P(97, 5, z1 + 0.85f), 0, "BALMORAL HOTEL", "#E9D9A8", 16, 1); Someone(112, 0, 18, 0); Someone(128, 0, 18, 0); Lamps(64, 22, 176, 22, 7); Trees(Town.EuroPlant.Linden, 8, 64, -36, 176, -36); for (int i = 0; i < 3; i++) { Town.EuroCar(L, P(142 + i * 7, 20), 90, i == 0 ? 1 : 0); Solid(140 + i * 7, 19, 144 + i * 7, 21); } Stroll(62, 23, 178, 23);
        }

        // ---------- The Royal Mile ----------

        /// The high kirk with a stone crown for a spire.
        void Giles()
        {
            K(-63, -186).Ground(cobble, L.R(-101.5f, -220.5f, -25, -152), 0.012f, 0.5f); var k = K(-63, -186); var s = At(-96, -186, 90); s.Box(k, soot, -14, 14, 0, 11, 0, 1); s.Box(k, soot, -8, 8, 11, 18, 0, 1); Nave(k, s, soot, rag, 14, 8, 10, 18, 1, 64, true, 9); Opening(k, s, 0, 0.2f, 3.4f, 6, true, sand, wood, 0.9f); Opening(k, s, 0, 8, 4, 8, true, sand, glass, 0.5f); foreach (float u in new[] { -10f, 10f }) { Opening(k, s, u, 3, 2, 5, true, sand, glass, 0.5f); s.Box(k, soot, u * 1.4f - 0.8f, u * 1.4f + 0.8f, 0, 13, -0.8f, 0.8f); Pyr(k, soot, s.W(u * 1.4f, 13, 0), 0.9f, 4, 0.04f, 90); } for (int g = 0; g < 8; g++) s.Box(k, soot, -8 + g, 8 - g, 18 + g * 0.55f, 18.6f + g * 0.55f, -0.1f, 1);
            // The tower over the middle and its crown: eight flying ribs up to one pinnacle.
            var c = P(-63, 0, -186); B(far, soot, -69, -57, 14, 33, -192, -180); for (int f = 0; f < 4; f++) { var q = new Site(L, c + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -6), f * 90); foreach (int e in new[] { -1, 1 }) Opening(far, q, e * 2.4f, 23, 1.7f, 7, true, sand, dark); q.Box(far, rag, -6.5f, 6.5f, 32.2f, 33.2f, -0.6f, 0.2f); Merlons(far, soot, q.W(-6, 33.2f, 0), q.W(6, 33.2f, 0), false, 0.8f, 1.1f); } for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; float r = i % 2 == 0 ? 5.6f : 7.6f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 R2(float t) => c + d * r * Mathf.Cos(t * Mathf.PI / 2) + Vector3.up * (33.4f + 9.6f * Mathf.Sin(t * Mathf.PI / 2)); for (int j = 0; j < 6; j++) far.Tube(soot, R2(j / 6f), R2((j + 1) / 6f), 0.5f, 6); far.Cyl(soot, c + d * r + Vector3.up * 33.2f, 0.6f, 4, 6); far.Cyl(soot, c + d * r + Vector3.up * 37.2f, 0.7f, 3.4f, 6, false, 0.5f, 0.03f); } far.Cyl(soot, c + Vector3.up * 42.4f, 1.3f, 3, 8); far.Cyl(soot, c + Vector3.up * 45.4f, 1.6f, 6, 8, false, 0.5f, 0.05f); far.Dome(gold, c + Vector3.up * 51.2f, 0.35f, 0.6f, 8, 3);
            // The heart set in the cobbles, the mercat cross, a philosopher with a traffic cone on his head.
            { var kk = K(-99, -160); for (int i = 0; i < 40; i++) { float t = i * Mathf.PI / 20, hx = 0.09f * 16 * Mathf.Pow(Mathf.Sin(t), 3), hz = 0.09f * (13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t)); kk.Box(M("#B8A184"), P(-92 + hx, 0.04f, -158 + hz), new Vector3(0.24f, 0.04f, 0.24f), i * 9, 1, true, true); } } { float x = -40, z = -160; var kk = K(x, z); kk.Cyl(sand, P(x, 0, z), 3, 4, 8); kk.Cyl(sand, P(x, 4, z), 3.3f, 0.5f, 8); kk.Cyl(sand, P(x, 4.5f, z), 0.35f, 6, 8, false, 0.5f, 0.28f); Pyr(kk, sand, P(x, 10.5f, z), 0.7f, 0.8f, 0.4f); kk.Dome(white, P(x, 11.3f, z), 0.45f, 0.9f, 8, 3); Solid(x - 2.8f, z - 2.8f, x + 2.8f, z + 2.8f); }
            { float x = -70, z = -158; var kk = K(x, z); kk.Block(sand, P(x, 0, z), new Vector3(2.6f, 2.2f, 2.6f)); Town.EuroStatue(kk, M("#4E6A5E", 0.5f), P(x, 2.2f, z), 3.2f, 0, 1); kk.Cyl(M("#F2641E", 0.4f), P(x, 5.2f, z + 0.03f), 0.34f, 0.06f, 12); kk.Cyl(M("#F2641E", 0.4f), P(x, 5.26f, z + 0.03f), 0.22f, 0.66f, 12, true, 0.5f, 0.04f); kk.Cyl(white, P(x, 5.46f, z + 0.03f), 0.18f, 0.16f, 12, false, 0.5f, 0.13f); Solid(x - 1.3f, z - 1.3f, x + 1.3f, z + 1.3f); } Cafes(-60, -156, -50, -156, 2); Lamps(-98, -154, -28, -154, 5); Stroll(-98, -156, -28, -154);
        }

        /// Banners, buskers and carts down the street itself; phone boxes; closes between the houses.
        void Mile()
        {
            for (int i = 0; i < 9; i++) { float x = -200 + i * 62; if (x > 370) break; foreach (int e in new[] { -1, 1 }) Flag(x, MileZ + e * 6.2f, (i + e) % 2 == 0); } Piper(-128, MileZ + 5.4f, 180, true); Piper(210, MileZ + 5.4f, 180, true); foreach (float x in new[] { -214f, 68f, 300f }) { float z = MileZ + 5.6f; var r2 = M("#B3202A", 0.5f); Town.EuroThing(L, P(x, z), 0.7f, 2.7f, (k, p) => { k.Block(r2, p, new Vector3(0.95f, 0.3f, 0.95f)); k.Box(Town.Fit.HouseGlass, p + Vector3.up * 1.3f, new Vector3(0.8f, 1.9f, 0.8f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Box(r2, p + new Vector3(a * 0.41f, 1.25f, b * 0.41f), new Vector3(0.12f, 2.3f, 0.12f)); for (int i = 0; i < 6; i++) foreach (int a in new[] { -1, 1 }) { k.Box(r2, p + new Vector3(0, 0.5f + i * 0.32f, a * 0.42f), new Vector3(0.8f, 0.04f, 0.04f)); k.Box(r2, p + new Vector3(a * 0.42f, 0.5f + i * 0.32f, 0), new Vector3(0.04f, 0.04f, 0.8f)); } k.Block(r2, p + Vector3.up * 2.25f, new Vector3(1, 0.3f, 1)); k.Dome(r2, p + Vector3.up * 2.55f, 0.45f, 0.18f, 12, 3); }); Solid(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f); }
            foreach (float x in new[] { -180f, 90f, 250f }) { float z = MileZ - 5.4f; var tartan = M("#8E1F2A"); Town.EuroThing(L, P(x, z), 2, 2.8f, (k, p) => { k.Block(wood, p, new Vector3(2.6f, 0.95f, 1.1f)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl(steel, p + new Vector3(a * 1.25f, 0.9f, b * 0.6f), 0.025f, 1.7f, 5, false); k.Box(tartan, p + Vector3.up * 2.6f, new Vector3(3, 0.1f, 1.8f), 0, 1, true, true); for (int i = 0; i < 5; i++) k.Box(M(i % 2 == 0 ? "#1F4E3A" : "#E8B93A"), p + new Vector3(-1.2f + i * 0.6f, 2.66f, 0), new Vector3(0.1f, 0.02f, 1.8f), 0, 1, true, true); for (int i = 0; i < 9; i++) k.Box(M(new[] { "#8E1F2A", "#1F4E3A", "#1B2F63" }[i % 3]), p + new Vector3(-1.1f + i * 0.27f, 1.06f, 0.1f), new Vector3(0.22f, 0.18f, 0.6f), 0, 1, true, true); }); Solid(x - 1.4f, z - 0.7f, x + 1.4f, z + 0.7f); Someone(x, 0, z - 1.2f, 0); }
            Stroll(-220, MileZ + 9, 40, MileZ + 9); Stroll(66, MileZ - 9, 370, MileZ - 9); Stroll(-466, -231, -240, -231);
        }

        /// The palace at the end of the mile: two pairs of round towers with candle-snuffer roofs, the roofless abbey behind.
        void Holyrood()
        {
            K(425, -137).Ground(gravel, L.R(384.5f, -220.5f, 466, -54), 0.012f, 0.3f); K(425, -137).Ground(lawn, L.R(430, -90, 466, -56), 0.024f, 0.1f); var s = At(406, -137, 90); var k = K(425, -137); const float H = 14; s.Box(k, sand, -38, 38, 0, H, 0, 36); s.Solid(-38, 38, 0, 36); k.Hip(slate, s.W(0, H, 18), 76, 36, 6, 90);
            foreach (var (side, half, turn) in new[] { (s, 38f, 0f), (s.In(38, 0, 18, -90), 18f, 0f), (s.In(-38, 0, 18, 90), 18f, 0f) }) { int n = Mathf.RoundToInt(half * 2 / 4.4f); for (int i = 0; i < n; i++) { float u = -half + (i + 0.5f) * half * 2 / n; if (side.Yaw == 90 && (Mathf.Abs(u) < 3 || Mathf.Abs(u) > 24)) continue; for (int f = 0; f < 3; f++) Opening(k, side, u, 1 + f * 4.4f, 1.3f, 2.8f, false, pale, dark, 0.2f); } side.Box(k, pale, -half, half, H - 0.4f, H + 0.3f, -0.5f, 0); }
            foreach (int e in new[] { -1, 1 }) { s.Box(k, sand, Mathf.Min(e * 24, e * 38), Mathf.Max(e * 24, e * 38), 0, 20, -4, 10); s.Solid(Mathf.Min(e * 24, e * 38), Mathf.Max(e * 24, e * 38), -4, 0); k.Hip(slate, s.W(e * 31, 20, 3), 14, 14, 5, 90); foreach (float u in new[] { 24f, 38f }) { var c = s.W(e * u, 0, -4); k.Cyl(sand, c, 3.4f, 21, 20, false); k.Cyl(pale, c + Vector3.up * 20.6f, 3.8f, 0.8f, 20); k.Cyl(slate, c + Vector3.up * 21.4f, 3.8f, 8, 20, false, 0.5f, 0.05f); k.Dome(gold, c + Vector3.up * 29.3f, 0.3f, 0.6f, 8, 3); s.Solid(e * u - 3, e * u + 3, -7, -1); } for (int f = 0; f < 4; f++) Opening(k, s.In(e * 31, 0, -4), 0, 1.4f + f * 4.6f, 1.6f, 3, false, pale, dark, 0.2f); }
            Opening(k, s, 0, 0.1f, 3, 5, false, pale, wood, 0.7f); foreach (int e in new[] { -1, 1 }) foreach (float u in new[] { 2.6f, 4 }) Town.EuroColumn(k, pale, s.W(e * u, 0, -1.4f), 0.42f, 6.6f, true, 12); Town.EuroPediment(k, pale, slate, s.W(-5, 6.6f, -2), s.W(5, 6.6f, -2), 2.4f, 2); s.Box(k, pale, -2.6f, 2.6f, H, H + 5, 0, 5); k.Dome(lead, s.W(0, H + 5, 2.5f), 2.6f, 2.6f, 12, 5); k.Cyl(gold, s.W(0, H + 7.4f, 2.5f), 0.1f, 2.4f, 6);
            { var g = At(430, -184, 90); for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) { g.Box(k, rag, e * 7 - 0.7f, e * 7 + 0.7f, 0, 9 - i % 3, i * 5.6f, i * 5.6f + 1.4f); g.Solid(e * 7 - 0.7f, e * 7 + 0.7f, i * 5.6f, i * 5.6f + 1.4f); if (i < 5) Town.EuroArches(k, rag, g.W(e * 7, 0, i * 5.6f + 1.4f), g.W(e * 7, 0, i * 5.6f + 5.6f), 6.4f, 1, 0.4f, 4, 1, 1, null, rag, true); } g.Box(k, rag, -7, -3, 0, 12, -1, 0.4f); g.Box(k, rag, 3, 7, 0, 10, -1, 0.4f); g.Solid(-7, -3, -1, 0.4f); g.Solid(3, 7, -1, 0.4f); }
            Fountain(394, -137, 3.4f, 0); foreach (int e in new[] { -1, 1 }) { Piper(400, -137 + e * 4.4f, -90, false); Trees(Town.EuroPlant.Linden, 9, 390, -137 + e * 62, 390, -137 + e * 74); } Lamps(388, -190, 388, -70, 6); Stroll(388, -200, 388, -70);
        }

        /// The old churchyard, and the small dog who sat by a grave for fourteen years.
        void Greyfriars()
        {
            K(-166, -267).Ground(lawn, L.R(-222, -305.5f, -110.5f, -229.5f), 0.012f, 0.1f); K(-166, -267).Ground(gravel, L.R(-170, -262, -162, -229.5f), 0.02f, 0.3f); var k = K(-166, -276); var s = At(-190, -276, 90); s.Box(k, soot, -9, 9, 0, 9, 0, 1); for (int g = 0; g < 9; g++) s.Box(k, soot, -9 + g, 9 - g, 9 + g * 0.7f, 9.8f + g * 0.7f, -0.1f, 1); Nave(k, s, soot, rag, 9, 6, 7, 9.5f, 1, 48, true, 7); Opening(k, s, 0, 0.1f, 2.4f, 4.4f, true, sand, wood, 0.5f); Opening(k, s, 0, 6, 3, 5, true, sand, glass, 0.4f);
            var d = new System.Random(14); for (int i = 0; i < 70; i++) { float x = -218 + (float)d.NextDouble() * 104, z = i % 2 == 0 ? -262 + (float)d.NextDouble() * 28 : -303 + (float)d.NextDouble() * 12; if (Mathf.Abs(x + 166) < 6 && z > -264) continue; int n = i; float yaw = d.Next(16) - 8, tilt = d.Next(12) - 6; Town.EuroThing(L, P(x, z), 0.8f, 2, (kk, p) => { var q = Quaternion.Euler(tilt, yaw, tilt / 2); var m = n % 3 == 0 ? rag : soot; float h = 0.8f + n % 5 * 0.16f; kk.Box(m, p + Vector3.up * h / 2, new Vector3(0.7f, h, 0.16f), q, Vector2.one, true, true); if (n % 4 == 0) { kk.Box(m, p + Vector3.up * (h + 0.45f), new Vector3(0.14f, 0.9f, 0.14f), q, Vector2.one, true, true); kk.Box(m, p + Vector3.up * (h + 0.55f), new Vector3(0.6f, 0.14f, 0.14f), q, Vector2.one, true, true); } else kk.Tube(m, p + Vector3.up * h - Vector3.forward * 0.08f, p + Vector3.up * h + Vector3.forward * 0.08f, 0.35f, 14); }); Solid(x - 0.35f, z - 0.12f, x + 0.35f, z + 0.12f); }
            { float x = -158, z = -234; var kk = K(x, z); var bz = M("#4A3A28", 0.6f); kk.Cyl(M("#7E4A44", 0.6f), P(x, 0, z), 0.8f, 0.5f, 8); kk.Cyl(M("#7E4A44", 0.6f), P(x, 0.5f, z), 0.4f, 1.1f, 8, true, 0.5f, 0.34f); var p = P(x, 1.6f, z); kk.Tube(bz, p + new Vector3(0, 0.1f, -0.16f), p + new Vector3(0, 0.36f, 0.12f), 0.14f, 9, true, 0.11f); kk.Dome(bz, p + new Vector3(0, 0.4f, 0.16f), 0.11f, 0.15f, 9, 4); kk.Tube(gold, p + new Vector3(0, 0.46f, 0.22f), p + new Vector3(0, 0.44f, 0.36f), 0.05f, 7, true, 0.035f); foreach (int e in new[] { -1, 1 }) { kk.Tube(bz, p + new Vector3(e * 0.07f, 0, 0.14f), p + new Vector3(e * 0.06f, 0.26f, 0.12f), 0.035f, 6); kk.Tube(bz, p + new Vector3(e * 0.06f, 0.5f, 0.14f), p + new Vector3(e * 0.1f, 0.6f, 0.12f), 0.03f, 5, true, 0.01f); } Solid(x - 0.7f, z - 0.7f, x + 0.7f, z + 0.7f); Letters(P(x, 1.1f, z + 0.42f), 0, "BOBBY", "#E9D9A8", 0.6f, 0.2f); Someone(x + 1.6f, 0, z + 1.4f, 220); }
            foreach (int e in new[] { -1, 1 }) { B(K(-166, -230), rag, -166 + e * 5 - 1, -166 + e * 5 + 1, 0, 4.6f, -231.6f, -229.8f); k.Dome(sand, P(-166 + e * 5, 4.6f, -230.7f), 0.7f, 1, 10, 4); Solid(-167 + e * 5, -231.6f, -165 + e * 5, -229.8f); } Trees(Town.EuroPlant.Birch, 9, -214, -240, -118, -240, -214, -298, -118, -298, -140, -298); Benches(-176, -240, -176, -252, 2, 90); Stroll(-166, -232, -166, -262);
        }

        /// The university's old quadrangle and its black dome with the golden boy on top.
        void College()
        {
            const float x0 = 72, x1 = 168, z0 = -297, z1 = -238, H = 15; K(120, -267).Ground(slabs, L.R(59, -305.5f, 181, -229.5f), 0.012f, 0.5f); K(120, -267).Ground(lawn, L.R(92, -284, 148, -254), 0.024f, 0.1f); foreach (var (a, b, c, d) in new[] { (x0, z1 - 12, 112f, z1), (128f, z1 - 12, x1, z1), (x0, z0, x1, z0 + 12), (x0, z0 + 12, x0 + 12, z1 - 12), (x1 - 12, z0 + 12, x1, z1 - 12) }) { var k = K((a + c) / 2, (b + d) / 2); B(k, sand, a, c, 0, H, b, d); Solid(a, b, c, d); k.Hip(slate, P((a + c) / 2, H, (b + d) / 2), c - a, d - b, 3, 0); }
            var kk = K(120, -240); B(kk, sand, 112, 128, 9, 18, z1 - 12, z1); foreach (var (at, yaw, len, skip) in new[] { (P(x1, z1), 180f, x1 - x0, true), (P(x0, z0), 0f, x1 - x0, false), (P(x0, z1), 90f, z1 - z0, false), (P(x1, z0), -90f, z1 - z0, false) }) { var s = new Site(L, at, yaw); int n = Mathf.RoundToInt(len / 4.8f); for (int i = 0; i < n; i++) { float u = (i + 0.5f) * len / n; if (skip && Mathf.Abs(u - len / 2) < 9) continue; foreach (float y in new[] { 1.2f, 8.2f }) Opening(kk, s, u, y, 1.6f, 4.2f, false, pale, dark, 0.22f); } s.Box(kk, pale, 0, len, H - 0.6f, H + 0.2f, -0.6f, 0); }
            // The quadrangle's own four fronts.
            Rows(x0 + 12, z0, x1 - 12, z0 + 12, H, sand, pale, 2, 2, 5); Rows(x0 + 12, z1 - 12, 112, z1, H, sand, pale, 2, 1, 5); Rows(128, z1 - 12, x1 - 12, z1, H, sand, pale, 2, 1, 5); Rows(x0, z0 + 12, x0 + 12, z1 - 12, H, sand, pale, 2, 8, 5); Rows(x1 - 12, z0 + 12, x1, z1 - 12, H, sand, pale, 2, 4, 5);
            for (int i = 0; i < 6; i++) Town.EuroColumn(kk, pale, P(110 + i * 4, 0, z1 + 1.4f), 0.55f, 9, true, 14); B(kk, pale, 108.6f, 131.4f, 9, 10.4f, z1, z1 + 2.2f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Solid(120 + e * (2 + i * 4) - 0.6f, z1 + 0.8f, 120 + e * (2 + i * 4) + 0.6f, z1 + 2); far.Cyl(sand, P(120, 18, z1 - 6), 7.4f, 3, 24); far.Cyl(sand, P(120, 21, z1 - 6), 5.4f, 8, 20, false); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Town.EuroColumn(far, pale, P(120 + Mathf.Cos(a) * 6.4f, 21, z1 - 6 + Mathf.Sin(a) * 6.4f), 0.36f, 7.4f, true, 10); } far.Cyl(pale, P(120, 28.4f, z1 - 6), 7, 0.9f, 24); far.Dome(lead, P(120, 29.3f, z1 - 6), 6, 6.6f, 24, 7); far.Cyl(pale, P(120, 35.6f, z1 - 6), 1.2f, 1.8f, 10); Town.EuroStatue(far, gold, P(120, 37.4f, z1 - 6), 3, 0, 0);
            Letters(P(120, 9.7f, z1 + 2.3f), 0, "OLD COLLEGE", "#4A4234", 11, 0.8f); Lamps(66, -233, 176, -233, 6); Stroll(62, -233, 178, -233);
        }

        // ---------- The two hills ----------

        /// The temple they ran out of money for, a telescope-shaped tower you can climb, a round monument to look past.
        void Calton()
        {
            const float Y = CalTop; { var s = At(388, 262, 0); var k = K(388, 262); for (int i = 0; i < 3; i++) s.Box(k, sand, -19 + i * 0.6f, 19 - i * 0.6f, i * 0.8f, (i + 1) * 0.8f, -4 + i * 0.6f, 12); s.Solid(-19, 19, -4, 12); for (int i = 0; i < 8; i++) Town.EuroColumn(k, sand, s.W(-16 + i * 4.57f, 2.4f, -1), 0.95f, 10.4f, false, 18); foreach (int e in new[] { -1, 1 }) for (int i = 1; i < 3; i++) Town.EuroColumn(k, sand, s.W(e * 16, 2.4f, -1 + i * 4.57f), 0.95f, 10.4f, false, 18); s.Box(k, sand, -17.4f, 17.4f, 12.8f, 15.6f, -2.2f, 0.4f); foreach (int e in new[] { -1, 1 }) s.Box(k, sand, e * 16 - 1.3f, e * 16 + 1.3f, 12.8f, 15.6f, 0.4f, 9.6f); }
            { float x = 352, z = 236; float y = Height(x, z); var k = K(x, z); k.Cyl(rag, P(x, y - 1, z), 7, 6, 5); k.Cyl(rag, P(x, y + 5, z), 3.6f, 13, 20, false); k.Cyl(sand, P(x, y + 18, z), 4.2f, 0.7f, 20); k.Cyl(rag, P(x, y + 18.7f, z), 3, 7, 20, false); k.Cyl(sand, P(x, y + 25.7f, z), 3.6f, 0.6f, 20); Merlons(k, rag, P(x - 2.4f, y + 26.3f, z - 2.4f), P(x + 2.4f, y + 26.3f, z - 2.4f), false, 0.7f, 1); Merlons(k, rag, P(x - 2.4f, y + 26.3f, z + 2.4f), P(x + 2.4f, y + 26.3f, z + 2.4f), false, 0.7f, 1); k.Cyl(rag, P(x, y + 26.3f, z), 1, 2.6f, 12); k.Tube(white, P(x, y + 28.9f, z), P(x, y + 35, z), 0.08f, 6); k.Dome(tar, P(x, y + 32, z), 0.8f, 1.2f, 12, 5); Solid(x - 6, z - 6, x + 6, z + 6); for (int i = 0; i < 6; i++) { float a = i * 1.05f; k.Box(dark, P(x + Mathf.Cos(a) * 3.58f, y + 9 + i % 3 * 3.4f, z + Mathf.Sin(a) * 3.58f), new Vector3(0.2f, 1.6f, 0.8f), -a * Mathf.Rad2Deg); } var deck = High(x - 2.9f, z - 2.9f, x + 2.9f, z + 2.9f, y + 26.35f, 1.2f); deck.Blocks.Add(L.R(x - 1, z - 1, x + 1, z + 1)); Ladder(x + 0.4f, z - 7.2f, 180, 26.35f, deck, 5.2f, y); }
            { float x = 348, z = 268; float y = Height(x, z); var k = K(x, z); k.Cyl(sand, P(x, y - 1, z), 4, 2.6f, 24); for (int i = 0; i < 9; i++) { float a = i * 2 * Mathf.PI / 9; Town.EuroColumn(k, sand, P(x + Mathf.Cos(a) * 2.9f, y + 1.6f, z + Mathf.Sin(a) * 2.9f), 0.36f, 6.4f, true, 12); } k.Cyl(sand, P(x, y + 8, z), 3.4f, 1, 24); k.Dome(sand, P(x, y + 9, z), 3.1f, 1, 24, 3); k.Cyl(sand, P(x, y + 9.8f, z), 0.5f, 1.6f, 10, true, 0.5f, 0.7f); k.Cyl(sand, P(x, y + 1.6f, z), 1, 1.4f, 12); k.Cyl(sand, P(x, y + 3, z), 0.4f, 0.4f, 10, true, 0.5f, 0.9f); k.Dome(sand, P(x, y + 3.4f, z), 0.9f, 1, 12, 4); Solid(x - 3.6f, z - 3.6f, x + 3.6f, z + 3.6f); }
            { var k = K(372, 290); var o = At(396, 290, 0); o.Box(k, sand, -6, 6, 0, 6, 0, 12); o.Solid(-6, 6, 0, 12); k.Dome(lead, o.W(0, 6, 6), 5, 4.6f, 24, 6); for (int f = 0; f < 4; f++) { var q = new Site(L, o.W(0, 0, 6) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -6), f * 90); for (int i = 0; i < 4; i++) Town.EuroColumn(k, pale, q.W(-3 + i * 2, 0.6f, -1), 0.3f, 4.6f, false, 10); Town.EuroPediment(k, pale, lead, q.W(-4, 5.2f, -1.4f), q.W(4, 5.2f, -1.4f), 1.6f, 2); } } Cannon(366, 226, false); foreach (var (x, z) in new[] { (300f, 170f), (318f, 172f), (300f, 330f), (330f, 332f), (456f, 170f), (452f, 326f), (300f, 200f), (458f, 200f) }) Trees(Town.EuroPlant.Birch, 8, x, z); Benches(372, 216, 390, 216, 3, 0); Someone(366, Height(366, 214), 214, 200); Someone(384, Height(384, 212), 212, 200); Stroll(358, 214, 402, 214);
        }

        /// The old volcano: crags to the west, whins and sheep on its sides, a white stone on the top with the whole city under it.
        IEnumerator Seat()
        {
            { float y = Height(SeatX, SeatZ); var k = K(SeatX, SeatZ); k.Cyl(EuroTex.Stone("#D9D5C8"), P(SeatX, y - 0.3f, SeatZ), 0.7f, 1.7f, 12, true, 0.5f, 0.55f); k.Cyl(M("#C9A25E", 0.6f), P(SeatX, y + 1.4f, SeatZ), 0.4f, 0.05f, 16); Solid(SeatX - 0.6f, SeatZ - 0.6f, SeatX + 0.6f, SeatZ + 0.6f); Someone(SeatX + 2, Height(SeatX + 2, SeatZ + 2), SeatZ + 2, -60); }
            var d = new System.Random(71); for (int i = 0; i < 260; i++) { float a = (float)d.NextDouble() * 6.283f, r = 12 + (float)d.NextDouble() * 240, x = SeatX + Mathf.Cos(a) * r, z = SeatZ + Mathf.Sin(a) * r, s = 0.6f + (float)d.NextDouble() * 2.2f; if (x < 492 || x > 990 || NearWay(x, z, 6)) continue; var k = K(x, z); if (i % 3 == 0) Town.EuroTree(L, G(x, z), Town.EuroPlant.Bush, 1.6f); else { k.Box(rock, G(x, z) + Vector3.up * s * 0.2f, new Vector3(s * 1.4f, s, s), Quaternion.Euler(d.Next(40), d.Next(360), d.Next(40)), Vector2.one * 0.5f, true, true); if (s > 1.2f) Solid(x - s * 0.5f, z - s * 0.4f, x + s * 0.5f, z + s * 0.4f); } if (i % 60 == 59) yield return null; }
            for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = 90 + i * 6, x = SeatX + Mathf.Cos(a) * r, z = SeatZ + Mathf.Sin(a) * r; if (x < 496 || x > 984 || NearWay(x, z, 7)) continue; Town.EuroSheep(L, G(x, z), i * 71, i); } yield return null;
            // The crags themselves: columns of dark rock along the edge.
            for (int i = 0; i < 40; i++) { float a = Mathf.PI - 0.95f + i * 0.0475f, x = SeatX + Mathf.Cos(a) * 208, z = SeatZ + Mathf.Sin(a) * 208, top = Height(x + 10 * -Mathf.Cos(a), z - 10 * Mathf.Sin(a)); if (top < 3) continue; K(x, z).Box(rock, P(x, top * 0.4f, z), new Vector3(9, top * (0.94f + i * 7 % 5 * 0.05f), 11), Quaternion.Euler(0, -a * Mathf.Rad2Deg + i * 13 % 20 - 10, 4), Vector2.one * 0.3f, true, true); }
            // Woods round the edges and fields toward the airport.
            Grove(-740, 40, 60, 420, 150, 5, Town.EuroPlant.Birch, Town.EuroPlant.Pine, Town.EuroPlant.Linden); yield return null; Grove(740, 420, 40, 380, 130, 6, Town.EuroPlant.Linden, Town.EuroPlant.Pine, Town.EuroPlant.Birch); yield return null; Grove(-500, -720, 60, 330, 90, 7, Town.EuroPlant.Linden, Town.EuroPlant.Birch); yield return null; for (int i = 0; i < 12; i++) { float x = -760 + i * 37 % 200, z = -520 + i * 53 % 160; Town.EuroSheep(L, G(x, z), i * 47, i + 40); }
        }

        // ---------- The Forth Bridge ----------

        /// The red one: two great diamonds of steel tube on stone piers, the railway through the middle, out into the haze.
        IEnumerator ForthBridge()
        {
            Sea(Rect.MinMaxRect(-1000, 640, -104, 872), Firth); { var wall = EuroTex.Stone("#7E796E"); for (float x = -1000; x < -104.1f; x += 56) B(K(x + 28, 640), wall, x, Mathf.Min(-104, x + 56), Firth - 1, 0.5f, 639.2f, 640.4f); Solid(-1000, 639.3f, -104, 640.3f); for (float z = 640; z < 872; z += 58) B(K(-104, z + 29), wall, -104.4f, -103.2f, Firth - 1, 0.5f, z, z + 58); Solid(-104.4f, 640, -103.2f, 872); } yield return null;
            const float X = -560, Deck = 30; var m = red; var k = far; void T(float x0, float y0, float z0, float x1, float y1, float z1, float r) => k.Tube(m, P(x0, y0, z0), P(x1, y1, z1), r, 7, false);
            foreach (float zc in new[] { 700f, 818f })
            {
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Cyl(EuroTex.Stone("#A69C86"), P(X + a * 9, Firth - 1, zc + b * 8), 4.4f, 8, 14, true, 0.5f, 3.6f); T(X + a * 9, 6, zc + b * 8, X + a * 4, 74, zc + b * 8, 1.5f); }
                foreach (int a in new[] { -1, 1 }) { T(X + a * 4, 74, zc - 8, X + a * 4, 74, zc + 8, 0.9f); T(X + a * 9, 7, zc - 8, X + a * 4, 74, zc + 8, 0.7f); T(X + a * 9, 7, zc + 8, X + a * 4, 74, zc - 8, 0.7f); foreach (int b in new[] { -1, 1 }) { const float Out = 51; Vector3 Top(float t) => P(X + a * Mathf.Lerp(4, 3.4f, t), Mathf.Lerp(74, 38, t), zc + b * (8 + t * (Out - 8))); Vector3 Low(float t) => P(X + a * Mathf.Lerp(9, 4, t), Mathf.Lerp(7, 26, Mathf.Sqrt(t)), zc + b * (8 + t * (Out - 8))); for (int i = 0; i < 5; i++) { float t = i / 5f, u = (i + 1) / 5f; k.Tube(m, Top(t), Top(u), 0.8f, 6, false); k.Tube(m, Low(t), Low(u), 1.3f, 8, false); k.Tube(m, Low(t), Top(u), 0.45f, 5, false); k.Tube(m, Top(t), Low(u), 0.45f, 5, false); } } } T(X - 4, 74, zc - 8, X + 4, 74, zc - 8, 0.7f); T(X - 4, 74, zc + 8, X + 4, 74, zc + 8, 0.7f); T(X - 9, 7, zc - 8, X + 4, 74, zc - 8, 0.5f); T(X + 9, 7, zc - 8, X - 4, 74, zc - 8, 0.5f); yield return null;
            }
            k.Box(m, P(X, Deck, 745), new Vector3(8, 1.4f, 254), 0, 0.3f, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(m, P(X + e * 4, Deck + 1.6f, 745), new Vector3(0.2f, 0.2f, 254), 0, 1, true, true); for (float z = 620; z < 872; z += 6) k.Box(m, P(X + e * 4, Deck + 1.1f, z), new Vector3(0.14f, 1, 0.14f)); } foreach (float z in new[] { 622f, 646f }) k.Block(EuroTex.Stone("#A69C86"), P(X, z > 640 ? Firth - 1 : 0, z), new Vector3(7, Deck - 0.5f + (z > 640 ? -Firth + 1 : 0), 4)); Solid(X - 3.6f, 619.8f, X + 3.6f, 624.2f); Solid(X - 3.6f, 640.5f, X + 3.6f, 648);
            // The harbor under it: whitewashed inn, boats, benches.
            House(-520, 584, -496, 598, "georgian stone", 3, 8101, 15); House(-440, 584, -420, 598, "georgian stone", 2, 8102, 15); House(-410, 590, -390, 604, "old edinburgh", 3, 8103, 15); foreach (var (x, z, h) in new[] { (-450f, 660f, "#1F4E8C"), (-420f, 668f, "#B8342B"), (-400f, 656f, "#2F7A5A"), (-300f, 690f, "#E8B93A"), (-690f, 664f, "#B8342B") }) { string hex = h; Town.EuroThing(L, P(x, Firth + 0.1f, z), 4, 2, (kk, p) => Town.EuroRowboat(kk, p, x * 3, hex, 6)); } Smack(-340, Firth, 672, 80, "#22384E", "#E9E4D8"); Benches(-470, 632, -400, 632, 4, 180); Lamps(-500, 636, -380, 636, 6); Stroll(-500, 633, -380, 633);
        }

        // ---------- Doors, counters, homes ----------

        protected override void Spots()
        {
            Doors["edinburghtown"] = FrontDoor(-290, 151, "HERIOT HOUSE", "#F2F0EA", "#1F2A38", true); Doors["edinburghclose"] = FrontDoor(150, MileZ, "MARY'S CLOSE", "#E8D9A8", "#23262B", true); Doors["biz-ghosts"] = FrontDoor(250, MileZ, "AULD REEKIE GHOST TOURS", "#F2E3B0", "#1C1226");
            Counter("pub", -300, -230, "THE LAST DROP", "#E8D9A8", "#1F3A2A"); Counter("haggis", 20, MileZ, "THE HAGGIS & NEEP", "#F6EBD2", "#5A1F2C"); Counter("tea", -290, 96, "CLARINDA'S TEA ROOM", "#5A2E3A", "#F6E8E4"); Counter("whisky", -180, MileZ, "THE ANGEL'S SHARE", "#F2E3B0", "#3A2214"); Counter("chips", 220, 151, "BROUGHTON CHIPPY", "#F6EBD2", "#1F4E7A"); Counter("pie", 60, -310, "SOUTHSIDE BAKERS", "#F6EBD2", "#7A4A22"); Counter("chips", -508, 599, "THE HAWES INN", "#F6EBD2", "#1F3A5F");
        }
    }
}
