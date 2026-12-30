using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// London: brown brick and white stucco terraces, the Thames with its bridges, Parliament and the great clock, the
    /// palace at the end of its red road, the park with its lake, the squares and the lit-up circus. The east of it (the
    /// cathedral, the glass towers, the old fortress, the wheel, the Shard, the football ground) is in CityLondonEast.cs;
    /// the lift, the wheel, the black cabs and the football club are in LifeLondon.cs and LifeFootball.cs.
    public partial class London : EuroCity
    {
        public override string Id => "london"; public override string Name => "London";
        public override string Language => "English"; public override string Hello => "Hello!"; public override string Thanks => "Cheers!";
        public override Vector2 Origin => new Vector2(-10000, -12600);
        public override Rect Ground => Rect.MinMaxRect(-1000, -1400, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-640, -560, 640, 448);
        protected override float SX => 320; protected override float SZ => 272;
        protected override Vector2? AirAt => new Vector2(2200, 0); protected override string RentSign => "CAR HIRE";
        protected override string Look => "london brick"; protected override string Grand => "red mansion";
        /// White terraces in the west by the parks, brown brick everywhere else.
        protected override string LookAt(float x, float z) => x < -353 && z > -84 || z > 0 && x > -353 && x < -240 ? "london stucco" : Look;
        protected override (int, int) Floors(float x, float z) => LookAt(x, z) == Look ? x > 253 && z > -84 ? (5, 7) : (4, 5) : (4, 5);
        protected override string Paving => "#73716C"; protected override string Grass => "#7F9A4E"; protected override string Awning => "#1F3A5F";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Plane; protected override Town.EuroPlant YardTree => Town.EuroPlant.Linden;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Linden, Town.EuroPlant.Birch, Town.EuroPlant.Bush);
        protected override string TicketSign => "TICKETS"; protected override string CafeSign => "TEA ROOM";
        protected override string[] Posters => new[] { "PARIS", "EDINBURGH", "THE HIGHLANDS", "DUBLIN", "BRIGHTON", "BATH", "YORK", "CORNWALL" };
        protected override float WaterY(float x, float z) => z > 0 ? -0.6f : Thames;
        public const float Thames = -5; const float RivS = -164, RivN = -84;
        Material honey, port, slate, redB, brownB, lime, cream, tar;
        /// The big things you see from everywhere: never put away.
        Kit far;

        protected override string[] UpNames => new[] { "Chelsea Road", "Sloane Street", "Grosvenor Place", "Vauxhall Bridge Road", "Victoria Street", "Whitehall", "Regent Street", "Kingsway", "Fleet Lane", "Farringdon Road", "Gray's Inn Road", "Gracechurch Street", "Bishopsgate", "Tower Bridge Road", "Commercial Road" };
        protected override string[] AcrossNames => new[] { "Marylebone Road", "Wigmore Street", "Great Russell Street", "Oxford Street", "Piccadilly", "The Strand", "Victoria Embankment", "South Bank", "Southwark Street", "Lambeth Road", "Kennington Lane", "Albion Road", "South Circular" };

        protected override void Plan()
        {
            Up(-633, 14, -527, 14, -440, 14, -353, 14, -240, 9, -127, 14, -33, 9, 55, 14, 154, 9, 253, 14, 320, 14, 387, 14, 470, 9, 553, 14, 633, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 66, 9, -4, 14, -77, 14, -171, 14, -243, 14, -330, 9, -416, 9, -484, 9, -553, 14);
            Wet(-1000, RivS, 1000, RivN); Wet(Lake.xMin, Lake.yMin, Lake.xMax, Lake.yMax);
            Take(-346, -70, -134, -11); Take(-346, 3, -134, 61.5f); Take(-626, 3, -360, 144); Take(-626, 158, -360, 434); Take(-120, 3, 48, 144); Take(-120, 158, -37.5f, 243.5f); Take(62, 158, 149.5f, 243.5f); Take(62, 3, 149.5f, 61.5f);
            Take(158.5f, 3, 246, 61.5f); Take(394, 3, 546, 144); Take(394, -70, 546, -11); Take(-120, -236, 48, -178); Take(62, -236, 246, -178); Take(260, -236, 380, -178); Take(394, -236, 546, -178); Take(-346, -546, -134, -334.5f); Take(-520, -236, -360, -178);
            District("Westminster", -346, -70, -134, 61.5f); District("Buckingham Palace", -626, 3, -480, 144); District("St James's Park", -480, 3, -360, 144); District("Hyde Park", -626, 158, -360, 434); District("Trafalgar Square", -120, 3, 48, 144); District("Piccadilly Circus", -120, 158, -37, 244);
            District("Covent Garden", 62, 3, 150, 62); District("Bloomsbury", 48, 144, 253, 350); District("Mayfair", -353, 144, -120, 441); District("Chelsea", -640, -84, -353, 3); District("St Paul's", 158, 3, 246, 62); District("The City", 394, 3, 546, 144); District("Tower of London", 394, -70, 546, -11);
            District("South Bank", -120, -236, 48, -164); District("Bankside", 62, -236, 246, -164); District("London Bridge", 260, -236, 546, -164); District("Battersea", -520, -236, -360, -164); District("Albion Park", -346, -546, -134, -334.5f); District("Soho", -37, 144, 48, 344); District("Shoreditch", 387, 144, 640, 441); District("Brixton", -134, -560, 253, -330);
            Sight("Big Ben", -127, -98, 0); Sight("Houses of Parliament", -250, -78, 0); Sight("Westminster Abbey", -180, 32, -90); Sight("Buckingham Palace", -548, 74, -90); Sight("Hyde Park", -494, 246, 0); Sight("Trafalgar Square", -36, 8, 0); Sight("Piccadilly Circus", -78, 164, 0); Sight("British Museum", 106, 162, 0); Sight("Covent Garden", 106, 8, 0);
            Sight("St Paul's Cathedral", 162, 32, 90); Sight("The City", 470, 8, 0); Sight("Tower of London", 390, -42, 90); Sight("Tower Bridge", 553, -76, 180); Sight("London Eye", -36, -174, 180); Sight("Tate Modern", 154, -174, 180); Sight("The Globe", 200, -174, 180); Sight("The Shard", 300, -174, 170); Sight("Borough Market", 470, -174, 180);
            Sight("Battersea Power Station", -440, -174, 180); Sight("Albion Park", -240, -338, 180); Sight("Cab rank", CabX, CabZ - 5, 0);
            Road("M4", Town.WayCountry, 8, true, -636, 151, -780, 151, -860, 210, -994, 210); Road("M1", Town.WayCountry, 8, true, -353, 446, -353, 600, -420, 740, -420, 866); Road("A2", Town.WayCountry, 7, true, 636, -243, 780, -243, 860, -320, 994, -320); Road("Brighton Road", Town.WayCountry, 8, true, 55, -556, 55, -700, 50, -860, 50, -996);
            Paint("#BFD3A2", -626, 158, -360, 434); Paint("#BFD3A2", -480, 3, -360, 144); Paint("#BFD3A2", -290, -472, -190, -408); L.Map.Add((L.R(Lake.xMin, Lake.yMin, Lake.xMax, Lake.yMax), Shapes.Hex("#A9CFE4"), 3));
        }

        protected override void Prepare()
        {
            honey = EuroTex.Stone("#CDB381"); port = EuroTex.Stone("#DEDBD0"); slate = Surf.Get("shingle", "#565C64", 1) ?? M("#565C64", 0.2f); redB = EuroTex.Brick("#A44A34"); brownB = EuroTex.Brick("#8E6B4C"); lime = EuroTex.Stone("#C9C1AE"); cream = M("#F4F0E4", 0.3f); tar = M("#17191C", 0.45f);
        }
        protected override IEnumerator Sights()
        {
            far = new Kit { Chart = true };
            River(); yield return null; Parliament(); yield return null; BigBen(); yield return null; Abbey(); yield return null; Palace(); yield return null; James(); yield return null; Hyde(); yield return null; Trafalgar(); yield return null; Circus(); yield return null; Museum(); yield return null; Covent(); yield return null;
            Cathedral(); yield return null; Glass(); yield return null; Fortress(); yield return null; TowerBridge(); yield return null; EyeBank(); yield return null; Bankside(); yield return null; Shard(); yield return null; Borough(); yield return null; Battersea(); yield return null; Stadium(); yield return null; Streetlife(); yield return null;
            far.Build(L.Root, "Skyline", true, true); far = null;
        }

        // ---------- The station's street side ----------

        protected override int ShedKind => 1; protected override Material HallWall => EuroTex.Brick("#A8513A"); protected override float HallHigh => 19;
        /// Red brick and pale stone, pointed windows in pairs, steep slate gables, and the clock tower at its east end.
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var s = At(x0, z, 0); var t = EuroTex.Stone("#E3D5B4"); var wall = HallWall; float wide = x1 - x0; int n = Mathf.RoundToInt(wide / 9); float bay = wide / n; Town.EuroLedge(k, t, s.W(0, 9, 0), s.W(wide, 9, 0), 0.7f, 0.6f); Town.EuroLedge(k, t, s.W(0, H - 0.4f, 0), s.W(wide, H - 0.4f, 0), 1, 0.9f);
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) * bay; foreach (int e in new[] { -1, 1 }) Opening(k, s, u + e * 1.7f, 10.4f, 1.9f, 6, true, t, dark, 0.35f); s.Box(k, t, u - bay / 2 - 0.5f, u - bay / 2 + 0.5f, 0, H + 2, -0.6f, 0); Pyr(k, t, s.W(u - bay / 2, H + 2, -0.2f), 0.7f, 2.8f, 0.03f);
                // A gable over every second window, stepped, with a round light in it.
                if (i % 2 == 0) { for (int g = 0; g < 5; g++) s.Box(k, wall, u - 3.4f + g * 0.66f, u + 3.4f - g * 0.66f, H + 0.6f + g * 1.5f, H + 2.1f + g * 1.5f, -0.3f, 0.7f); Rose(k, s.In(0, 0, -0.3f), u, H + 3.2f, 1.1f, t, dark); s.Box(k, t, u - 0.25f, u + 0.25f, H + 8.1f, H + 9.6f, 0, 0.5f); }
                else { s.Box(k, wall, u - 1.2f, u + 1.2f, H + 0.6f, H + 6, 2, 3.4f); s.Box(k, t, u - 1.4f, u + 1.4f, H + 5.6f, H + 6.1f, 1.8f, 3.6f); for (int c = -1; c <= 1; c++) k.Cyl(M("#B5603A"), s.W(u + c * 0.8f, H + 6.1f, 2.7f), 0.24f, 0.8f, 8); }
            }
            Letters(P(SX, 9.95f, z - 0.75f), 180, "ST PANCRAS INTERNATIONAL", "#F6EBD2", 22, 0.95f);
            float cx = x1 - 6, cz = z + 5.5f, w = 4.8f; B(k, wall, cx - w, cx + w, H, 46, cz - w, cz + w); for (int f = 0; f < 4; f++)
            {
                var q = new Site(L, P(cx, 0, cz) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -w), f * 90); foreach (float y in new[] { 24f, 33.5f, 45.4f }) Town.EuroLedge(k, t, q.W(-w, y, 0), q.W(w, y, 0), 0.6f, 0.5f); foreach (int e in new[] { -1, 1 }) { q.Box(k, t, e * w - 0.6f, e * w + 0.6f, H, 47, -0.3f, 0.3f); Opening(k, q, e * 1.9f, 25.4f, 1.8f, 7, true, t, dark); } Dial(k, q, 39.6f, 3.2f, M("#F4EBCF", 0.3f), dark); Pyr(k, t, q.W(-w, 47, 0), 0.8f, 5, 0.03f);
            }
            Pyr(k, slate, P(cx, 46, cz), w + 0.5f, 16, 1.1f); B(k, t, cx - 1.3f, cx + 1.3f, 62, 64.4f, cz - 1.3f, cz + 1.3f); Pyr(k, slate, P(cx, 64.4f, cz), 1.7f, 6, 0.04f); k.Dome(gold, P(cx, 70.4f, cz), 0.4f, 0.7f, 8, 3);
        }

        /// A clock face on a wall, its middle at height y. Without hands where somebody moves them (Big Ben).
        void Dial(Kit k, Site s, float y, float r, Material face, Material ink, bool hands = true)
        {
            Vector3 F(float x, float up, float o) => s.W(x, y + up, -o); k.Tube(gold, F(0, 0, 0), F(0, 0, 0.3f), r * 1.12f, 32); k.Tube(face, F(0, 0, 0.2f), F(0, 0, 0.42f), r, 32); var q = Quaternion.Euler(0, s.Yaw, 0);
            for (int h = 0; h < 60; h++) { bool big = h % 5 == 0; float a = h * Mathf.PI / 30, d = r * (big ? 0.84f : 0.93f); k.Box(ink, F(Mathf.Sin(a) * d, Mathf.Cos(a) * d, 0.52f), new Vector3(r * (big ? 0.06f : 0.02f), r * (big ? 0.2f : 0.07f), 0.05f), q * Quaternion.Euler(0, 0, -h * 6), Vector2.one, true, true); }
            if (!hands) return; k.Box(ink, F(r * 0.2f, r * 0.14f, 0.62f), new Vector3(r * 0.09f, r * 0.56f, 0.05f), q * Quaternion.Euler(0, 0, -55), Vector2.one, true, true); k.Box(ink, F(-r * 0.24f, r * 0.3f, 0.7f), new Vector3(r * 0.06f, r * 0.86f, 0.05f), q * Quaternion.Euler(0, 0, 38), Vector2.one, true, true);
        }

        /// A Gothic wall: bays between buttresses with pinnacles, a pointed window on every row, ledges and a pierced parapet.
        void Gothic(Kit k, Site s, float u0, float u1, float high, int rows, float bay, Material m, Material t)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / bay)); bay = (u1 - u0) / n; float row = (high - 1.5f) / rows;
            for (int i = 0; i <= n; i++) { float u = u0 + i * bay; s.Box(k, m, u - 0.4f, u + 0.4f, 0, high + 1.6f, -0.7f, 0); Pyr(k, t, s.W(u, high + 1.6f, -0.35f), 0.46f, 2.6f, 0.03f); if (i == n) break; for (int r = 0; r < rows; r++) Opening(k, s, u + bay / 2, 1.5f + r * row + row * 0.12f, bay * 0.5f, row * 0.76f, true, t, dark, 0.22f); s.Box(k, t, u + 0.4f, u + bay - 0.4f, high, high + 0.5f, -0.3f, 0.1f); for (float g = u + 0.8f; g < u + bay - 0.6f; g += 0.8f) s.Box(k, t, g, g + 0.4f, high + 0.5f, high + 1.2f, -0.25f, 0.05f); }
            for (int r = 0; r <= rows; r++) s.Box(k, t, u0, u1, 1.1f + r * row - 0.2f, 1.1f + r * row + 0.2f, -0.35f, 0);
        }

        // ---------- The Thames ----------

        void River()
        {
            var b = new List<Rect>(); foreach (var (x, w, name, hex) in new[] { (-633f, 14f, "Putney Bridge", "#B9B2A2"), (-440f, 14f, "Chelsea Bridge", "#C9C4B8"), (-353f, 14f, "Lambeth Bridge", "#B5634A"), (-127f, 14f, "Westminster Bridge", "#7E9A7C"), (-33f, 9f, "Waterloo Bridge", "#D9D5CA"), (55f, 14f, "Blackfriars Bridge", "#B5524A"), (154f, 9f, "Millennium Bridge", "#AEB4BA"), (253f, 14f, "Southwark Bridge", "#5E8A6E"), (387f, 14f, "London Bridge", "#C4BFB4"), (553f, 14f, "Tower Bridge", "#C9BFA8"), (633f, 14f, "Wapping Bridge", "#A9A294") }) b.Add(Bridge(name, x, w, RivS, RivN, Thames, x == 553 ? 3 : 5, hex, x != 553));
            River(-1000, 1000, RivS, RivN, Thames, b, true);
            // Lamps with curled fish on the embankment, benches, plane trees.
            for (float x = -620; x < 624; x += 16) foreach (float z in new[] { RivS - 0.9f, RivN + 0.9f })
            {
                if (b.Exists(r => x > r.xMin - 6 && x < r.xMax + 6)) continue; int s = z < -100 ? -1 : 1, i = Mathf.Abs(Mathf.RoundToInt(x / 16) * 5 + s) % 4;
                if (i == 0) Town.EuroLamp(L, P(x, z + s * 0.2f), 0, 90); else if (i == 1) Town.EuroBenchAt(L, P(x, z + s * 0.8f), 0, false); else if (i == 2) Trees(Town.EuroPlant.Plane, 10, x, z + s * 0.7f); else Town.EuroThing(L, P(x, z), 0.8f, 3, (k, p) => { k.Block(lime, p, new Vector3(0.9f, 1.2f, 0.9f)); k.Cyl(tar, p + Vector3.up * 1.2f, 0.3f, 0.5f, 10, true, 0.5f, 0.12f); k.Cyl(tar, p + Vector3.up * 1.7f, 0.09f, 1.6f, 8); k.Dome(warm, p + Vector3.up * 3.3f, 0.26f, 0.5f, 10, 5); });
            }
            // River boats with glass cabins, a few barges, a police launch.
            foreach (var (x, z, yaw, hex) in new[] { (-300f, -112f, 90f, "#1F3A5F"), (-80f, -140f, -90f, "#F2F2EE"), (200f, -108f, 90f, "#8E2430"), (320f, -138f, -90f, "#F2F2EE"), (-520f, -128f, 90f, "#22643C") }) { float w = yaw; var body = M(hex, 0.45f); Town.EuroThing(L, P(x, Thames + 0.1f, z), 20, 5, (k, p) => { var q = Quaternion.Euler(0, w, 0); Town.EuroHull(k, p, q, body, wood, 34, 6.6f, 1.3f, 0.5f, 0.1f, 0.4f); k.Box(Town.Fit.HouseGlass, p + Vector3.up * 2.3f, new Vector3(5.6f, 2, 24), q, Vector2.one); k.Box(white, p + Vector3.up * 3.4f, new Vector3(6, 0.14f, 25), q, Vector2.one); for (int i = -5; i <= 5; i++) foreach (int e in new[] { -1, 1 }) { k.Box(white, p + q * new Vector3(e * 2.8f, 2.3f, i * 2.4f), new Vector3(0.12f, 2, 0.12f), q, Vector2.one); if (i < 5) k.Box(M("#2F5F8A"), p + q * new Vector3(e * 1.6f, 1.6f, i * 2.4f), new Vector3(1.7f, 0.5f, 0.6f), q, Vector2.one); } }); }
            Stroll(-600, RivN + 5, -360, RivN + 5); Stroll(-346, RivN + 5, -136, RivN + 5); Stroll(-118, RivN + 5, 240, RivN + 5); Stroll(-118, RivS - 5, 46, RivS - 5); Stroll(64, RivS - 5, 246, RivS - 5); Stroll(262, RivS - 5, 540, RivS - 5); Stroll(154, RivS - 4, 154, RivN + 4); Stroll(-123, RivS - 4, -123, RivN + 4);
            // The thin footbridge: steel arms and cables on both sides.
            { var k = K(154, -124); foreach (float z in new[] { -146f, -102f }) foreach (int e in new[] { -1, 1 }) { k.Tube(steel, P(154 + e * 4.4f, -4, z), P(154 + e * 8.4f, 3.4f, z), 0.5f, 10, true, 0.22f); } foreach (int e in new[] { -1, 1 }) for (int c = 0; c < 4; c++) { float o = 7 + c * 0.45f, y = 2.2f + c * 0.35f; Vector3 A(float z, float h) => P(154 + e * o, h, z); k.Tube(steel, P(154 + e * 5, 0.2f, RivS), A(-146, y), 0.06f, 5, false); k.Tube(steel, A(-146, y), A(-124, y - 1.6f), 0.06f, 5, false); k.Tube(steel, A(-124, y - 1.6f), A(-102, y), 0.06f, 5, false); k.Tube(steel, A(-102, y), P(154 + e * 5, 0.2f, RivN), 0.06f, 5, false); } }
        }

        // ---------- Westminster ----------

        void Parliament()
        {
            K(-240, -20).Ground(slabs, L.R(-346, -70, -134, -11), 0.014f, 0.5f); const float H = 20; var roofS = slate;
            // Built in five lengths, so each lies in a part of the city that comes and goes by itself.
            for (int i = 0; i < 4; i++) { float x0 = -325 + i * 41.25f, x1 = x0 + 41.25f; var k = K((x0 + x1) / 2, -45); B(k, honey, x0, x1, 0, H, -62, -28); Gothic(k, At(x0, -62, 0), 0, 41.25f, H, 3, 4.1f, honey, honey); Gothic(k, At(x1, -28, 180), 0, 41.25f, H, 3, 4.1f, honey, honey); k.Gable(roofS, honey, P((x0 + x1) / 2, H, -45), 41.25f, 31, 9, 0, 0.3f, 0.5f); for (int j = 0; j < 3; j++) { float x = x0 + 8 + j * 13; k.Cyl(honey, P(x, H + 7.6f, -45), 1.1f, 3.4f, 8); k.Cyl(slate, P(x, H + 11, -45), 1.3f, 4, 8, false, 0.5f, 0.04f); } }
            Solid(-325, -62.7f, -160, -27.3f); { var k = K(-160, -45); Gothic(k, At(-160, -28, -90), 0, 34, H, 3, 4.25f, honey, honey); }
            // The lantern over the middle, a turret at each corner of the river front.
            far.Cyl(honey, P(-243, H, -45), 8, 14, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; var q = new Site(L, P(-243, 0, -45) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7.45f, -a * Mathf.Rad2Deg - 90); Opening(far, q, 0, H + 5, 2.4f, 7, true, honey, dark); far.Cyl(honey, P(-243, H + 12, -45) + new Vector3(Mathf.Cos(a - 0.39f), 0, Mathf.Sin(a - 0.39f)) * 8, 0.5f, 6, 6, false, 0.5f, 0.04f); } far.Cyl(honey, P(-243, H + 14, -45), 6.4f, 10, 8, true, 0.5f, 3.4f); far.Cyl(honey, P(-243, H + 24, -45), 3, 5, 8); far.Cyl(slate, P(-243, H + 29, -45), 3.4f, 22, 8, false, 0.5f, 0.05f); far.Dome(gold, P(-243, H + 51, -45), 0.4f, 0.8f, 8, 3);
            // The king's tower at the west end, 80 m, with four crowned corners and the flag.
            { float x = -335, z = -45; const float w = 9.4f, h = 74; B(far, honey, x - w, x + w, 0, h, z - w, z + w); Solid(x - w - 0.8f, z - w - 0.8f, x + w + 0.8f, z + w + 0.8f); for (int f = 0; f < 4; f++) { var s = new Site(L, P(x, 0, z) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -w), f * 90); Opening(far, s, 0, 1, 7, 14, true, honey, tar, 0.5f); for (int i = -1; i <= 1; i++) { Opening(far, s, i * 5, 22, 2.8f, 12, true, honey, dark); Opening(far, s, i * 5, 38, 2.8f, 12, true, honey, dark); Opening(far, s, i * 5, 55, 2.8f, 14, true, honey, dark); } foreach (float y in new[] { 18f, 36, 53, 71.6f }) s.Box(far, honey, -w, w, y, y + 1, -0.5f, 0); var c = s.W(-w, 0, 0); far.Cyl(honey, c, 1.9f, h + 5, 8); far.Cyl(honey, c + Vector3.up * (h + 5), 2.1f, 8, 8, false, 0.5f, 0.05f); far.Dome(gold, c + Vector3.up * (h + 13), 0.3f, 0.6f, 8, 3); } far.Tube(steel, P(x, h, z), P(x, h + 18, z), 0.18f, 6); Union(far, P(x, h + 13.4f, z), 0, 7, 4); }
            // Old Palace Yard: railings, a king on his horse, the road past the doors.
            Town.EuroRailing(L, tar, P(-318, 0, -12.4f), P(-166, 0, -12.4f), 1.7f); Solid(-318, -12.6f, -166, -12.2f); { var k = K(-250, -20); k.Block(lime, P(-250, 0, -20), new Vector3(2.4f, 3.4f, 4.4f)); Rider(k, P(-250, 3.4f, -20), 0, M("#4B5A50", 0.45f)); Solid(-251.2f, -22.2f, -248.8f, -17.8f); } K(-240, -20).Ground(lawn, L.R(-300, -25, -258, -15), 0.03f, 0.1f); K(-200, -20).Ground(lawn, L.R(-242, -25, -180, -15), 0.03f, 0.1f);
        }

        /// The red, white and blue flag, `wide` by `high`, its pole side at the point, both sides seen.
        void Union(Kit k, Vector3 at, float yaw, float wide, float high)
        {
            var q = Quaternion.Euler(0, yaw, 0); var blue = M("#1B2F63", 0.1f); var w = M("#F4F4F0", 0.1f); var r = M("#C8142C", 0.1f); var c = at + q * new Vector3(wide / 2, high / 2, 0); void Bx(Material m, float x, float y, float sx, float sy, float deep, float roll = 0) => k.Box(m, c + q * new Vector3(x, y, 0), new Vector3(sx, sy, deep), q * Quaternion.Euler(0, 0, roll), Vector2.one, true, true);
            Bx(blue, 0, 0, wide, high, 0.04f); float a = Mathf.Atan2(high, wide) * Mathf.Rad2Deg, d = Mathf.Sqrt(wide * wide + high * high) * 0.9f; foreach (int e in new[] { -1, 1 }) { Bx(w, 0, 0, d, high * 0.15f, 0.22f, e * a); Bx(r, 0, 0, d, high * 0.05f, 0.4f, e * a); } Bx(w, 0, 0, wide, high * 0.32f, 0.58f); Bx(w, 0, 0, high * 0.32f, high, 0.58f); Bx(r, 0, 0, wide, high * 0.18f, 0.76f); Bx(r, 0, 0, high * 0.18f, high, 0.76f);
        }

        /// The clock tower's middle, and how high its dials are. The hands move with the time (LifeLondon.cs).
        const float BX = -147, BZ = -45; public const float DialY = 58, DialOut = 7.5f; public static Vector3 Clock => new Vector3(-10000 + BX, DialY, -12600 + BZ);
        void BigBen()
        {
            const float w = 6.2f, shaft = 50; var k = far; var gild = gold; B(k, honey, BX - w - 0.8f, BX + w + 0.8f, 0, 4, BZ - w - 0.8f, BZ + w + 0.8f); B(k, honey, BX - w, BX + w, 4, shaft, BZ - w, BZ + w); Solid(BX - w - 0.8f, BZ - w - 0.8f, BX + w + 0.8f, BZ + w + 0.8f); B(k, honey, BX - w - 0.9f, BX + w + 0.9f, shaft, 66, BZ - w - 0.9f, BZ + w + 0.9f);
            for (int f = 0; f < 4; f++)
            {
                var s = new Site(L, P(BX, 0, BZ) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -w), f * 90); for (int i = 0; i <= 6; i++) { float u = -w + 0.4f + i * (2 * w - 0.8f) / 6; s.Box(k, honey, u - 0.32f, u + 0.32f, 4, shaft, -0.45f, 0); if (i < 6) for (int r = 0; r < 5; r++) { float y = 6 + r * 9; Opening(k, s, u + 0.95f, y, 0.7f, 6.6f, true, honey, dark, 0.2f); } } for (int r = 0; r < 6; r++) s.Box(k, honey, -w - 0.3f, w + 0.3f, 4.2f + r * 9, 5 + r * 9, -0.6f, 0);
                var c = s.In(0, 0, -0.9f); c.Box(k, gild, -5.4f, 5.4f, DialY - 5.4f, DialY + 5.4f, -0.12f, 0); c.Box(k, honey, -5, 5, DialY - 5, DialY + 5, -0.2f, 0); Dial(k, c, DialY, 4.4f, Shapes.Glow(Shapes.Hex("#F7F0D8")), M("#1B2440", 0.4f), false); foreach (int e in new[] { -1, 1 }) c.Box(k, gild, e * 6.5f - 0.5f, e * 6.5f + 0.5f, shaft, 66, -0.25f, 0.1f); for (int i = 0; i < 9; i++) c.Box(k, gild, -5.6f + i * 1.35f, -5 + i * 1.35f, shaft + 0.6f, shaft + 1.6f, -0.24f, 0);
                // The belfry: open arches with the bells behind them, then two steep roofs with little gables.
                for (int i = 0; i < 7; i++) Opening(k, s, -5.1f + i * 1.7f, 66.8f, 1, 5.6f, true, honey, tar, 0.3f); s.Box(k, gild, -w - 0.5f, w + 0.5f, 72.8f, 73.6f, -0.7f, 0); Pyr(k, honey, s.W(-w - 0.4f, 66, -0.4f), 0.7f, 11, 0.04f); for (int i = -1; i <= 1; i++) { var g = s.In(i * 3.4f, 75.4f, 1.2f); g.Box(k, slate, -0.7f, 0.7f, 0, 1.6f, -0.4f, 1); k.Tri(gild, g.W(-0.9f, 1.6f, -0.45f), g.W(0, 3, -0.45f), g.W(0.9f, 1.6f, -0.45f), Vector2.zero, Vector2.up, Vector2.right); }
                for (int i = 0; i < 5; i++) Opening(k, new Site(L, P(BX, 0, BZ) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -3), f * 90), -2.2f + i * 1.1f, 82.4f, 0.6f, 3.4f, true, gild, tar, 0.2f);
            }
            B(k, honey, BX - w, BX + w, 66, 73.6f, BZ - w, BZ + w); Pyr(k, slate, P(BX, 73.6f, BZ), w + 0.4f, 8.4f, 3.3f); B(k, slate, BX - 3, BX + 3, 82, 86.4f, BZ - 3, BZ + 3); Pyr(k, slate, P(BX, 86.4f, BZ), 3.7f, 13, 0.08f); k.Dome(gold, P(BX, 99, BZ), 0.6f, 1.1f, 10, 4); k.Tube(gold, P(BX, 100, BZ), P(BX, 102.4f, BZ), 0.08f, 5);
        }

        void Abbey()
        {
            // The lawn of the square with its statesmen, then the church, west towers and all.
            K(-240, 32).Ground(slabs, L.R(-346, 3, -134, 61.5f), 0.014f, 0.5f); K(-180, 32).Ground(lawn, L.R(-206, 12, -146, 52), 0.03f, 0.1f); var bronze = M("#4B5A50", 0.45f); int n = 0; foreach (var (x, z, yaw) in new[] { (-200f, 16f, 180f), (-184f, 16f, 180f), (-168f, 16f, 180f), (-152f, 16f, 180f), (-200f, 48f, 0f), (-152f, 48f, 0f) }) { var g = K(x, z); g.Block(lime, P(x, 0, z), new Vector3(1.8f, 2.4f, 1.8f)); Town.EuroStatue(g, bronze, P(x, 2.4f, z), 3.2f, yaw, n++ + 3); Solid(x - 0.9f, z - 0.9f, x + 0.9f, z + 0.9f); }
            var k = K(-300, 32); var s = At(-330, 32, 90); foreach (int e in new[] { -1, 1 }) Belfry(K(-320, 32), s.In(e * 10.5f, 0, 5), port, port, 5, 56, 5, true, false); s.Box(k, port, -5.5f, 5.5f, 0, 30, 1, 8); s.Solid(-5.5f, 5.5f, 1, 10); Opening(k, s.In(0, 0, 1), 0, 0.4f, 4.4f, 8.6f, true, port, wood, 0.6f); Opening(k, s.In(0, 0, 1), 0, 11, 7.6f, 16, true, port, dark, 0.5f); for (int i = -3; i <= 3; i++) if (i != 0) Town.EuroStatue(k, port, s.W(i * 1.5f, 9.4f, 0.7f), 1.5f, s.Yaw + 180, i + 5);
            var was = roof; roof = lead; Nave(k, s, port, port, 15.5f, 7, 12, 30, 10, 82, true, 11); roof = was;
            // The arms of the cross with their great wheel windows, and the flying buttresses.
            foreach (int e in new[] { -1, 1 }) { s.Box(k, port, Mathf.Min(e * 7, e * 25), Mathf.Max(e * 7, e * 25), 0, 30, 50, 62); s.Solid(Mathf.Min(e * 7, e * 25), Mathf.Max(e * 7, e * 25), 50, 62); var end = s.In(e * 25, 0, 56, e < 0 ? 90 : -90); Rose(k, end, 0, 21, 4.6f, port, dark); for (int i = -1; i <= 1; i++) Opening(k, end, i * 3.6f, 0.4f, 2.6f, i == 0 ? 9 : 7, true, port, wood, 0.5f); foreach (int f in new[] { -1, 1 }) { end.Box(k, port, f * 6 - 0.9f, f * 6 + 0.9f, 0, 32, -0.9f, 0.4f); Pyr(k, port, end.W(f * 6, 32, -0.2f), 1, 7, 0.04f); } k.Gable(lead, port, s.W(e * 16, 30, 56), 18, 12, 6, s.Yaw, 0.2f); for (int i = 0; i < 6; i++) { float v = 14 + i * 6; k.Tube(port, s.W(e * 7, 27, v), s.W(e * 16, 17, v), 0.4f, 5); s.Box(k, port, e * 16 - 0.6f, e * 16 + 0.6f, 0, 18, v - 0.7f, v + 0.7f); Pyr(k, port, s.W(e * 16, 18, v), 0.8f, 4, 0.04f); } }
            K(-338, 32).Ground(lawn, L.R(-345, 6, -334, 20), 0.03f, 0.1f); Trees(Town.EuroPlant.Plane, 11, -224, 10, -224, 54, -214, 32, -138, 10, -138, 55); Benches(-196, 32, -156, 32, 3, 90); Lamps(-210, 8, -142, 8, 4); Lamps(-210, 57, -142, 57, 4); Stroll(-210, 9, -140, 9); Stroll(-214, 14, -214, 56); Stroll(-342, 6, -230, 6);
        }

        // ---------- The palace and the parks ----------

        void Palace()
        {
            K(-560, 74).Ground(slabs, L.R(-626, 3, -480, 144), 0.014f, 0.5f); var s = At(-572, 74, -90); const float U = 52, D = 26, H = 21; var m = port;
            // Three storeys, a pillared middle with a pediment and the balcony, and a pillared end each side.
            for (int part = 0; part < 4; part++) { float u0 = -U + part * U / 2, u1 = u0 + U / 2; var k = K(-572, 74 + (u0 + u1) / 2); s.Box(k, m, u0, u1, 0, H, 0, D); int n = 5; for (int i = 0; i < n; i++) { float u = u0 + (i + 0.5f) * (u1 - u0) / n; Opening(k, s, u, 1.4f, 1.9f, 3.6f, false, lime, dark, 0.2f); s.Box(k, lime, u - 1.4f, u + 1.4f, 7, 12.8f, -0.25f, 0); s.Box(k, white, u - 1, u + 1, 7.4f, 12.2f, -0.36f, 0); s.Box(k, (i + part) % 3 == 0 ? warm : Paned, u - 0.88f, u + 0.88f, 7.55f, 12.05f, -0.42f, 0); s.Box(k, white, u - 0.05f, u + 0.05f, 7.5f, 12.1f, -0.48f, 0); for (int j = 1; j < 4; j++) s.Box(k, white, u - 0.9f, u + 0.9f, 7.5f + j * 1.15f, 7.58f + j * 1.15f, -0.47f, 0); s.Box(k, lime, u - 1.7f, u + 1.7f, 12.8f, 13.3f, -0.6f, 0); s.Box(k, lime, u - 1.1f, u + 1.1f, 15.4f, 18, -0.25f, 0); s.Box(k, Paned, u - 0.8f, u + 0.8f, 15.7f, 17.7f, -0.36f, 0); s.Box(k, white, u - 0.05f, u + 0.05f, 15.7f, 17.7f, -0.44f, 0); s.Box(k, white, u - 0.8f, u + 0.8f, 16.65f, 16.75f, -0.43f, 0); } Town.EuroLedge(k, lime, s.W(u0, 6, 0), s.W(u1, 6, 0), 0.6f, 0.6f); Town.EuroLedge(k, lime, s.W(u0, H - 1.4f, 0), s.W(u1, H - 1.4f, 0), 1.2f, 1.2f); Town.EuroBalusters(k, lime, s.W(u0, H, 0.2f), s.W(u1, H, 0.2f), 1.3f); k.Hip(lead, s.W((u0 + u1) / 2, H, D / 2), U / 2, D - 3, 3, s.Yaw, 0); }
            s.Solid(-U, U, 0, D); { var k = K(-572, 74); foreach (float u in new[] { -44f, 0, 44 }) { float w = u == 0 ? 11 : 7.6f; s.Box(k, m, u - w, u + w, 0, H, -1.8f, 0); s.Solid(u - w, u + w, -2.8f, 0); int c = u == 0 ? 6 : 4; for (int i = 0; i < c; i++) Town.EuroColumn(k, m, s.W(u - w + 1 + i * (2 * w - 2) / (c - 1), 6.4f, -2.2f), 0.72f, 12.4f); s.Box(k, m, u - w, u + w, 0, 6.4f, -3, -1.8f); s.Box(k, m, u - w, u + w, 18.8f, H, -3, -1.8f); Town.EuroPediment(k, m, lead, s.W(u - w - 0.4f, H, -3), s.W(u + w + 0.4f, H, -3), u == 0 ? 4.4f : 3.2f, 6); for (int i = 0; i < c - 1; i++) { float a = u - w + 1 + (i + 0.5f) * (2 * w - 2) / (c - 1); s.Box(k, Paned, a - 0.8f, a + 0.8f, 7.4f, 12.4f, -1.9f, -1.7f); s.Box(k, Paned, a - 0.8f, a + 0.8f, 14.6f, 17.4f, -1.9f, -1.7f); s.Box(k, white, a - 0.05f, a + 0.05f, 7.4f, 12.4f, -1.98f, -1.7f); s.Box(k, white, a - 0.05f, a + 0.05f, 14.6f, 17.4f, -1.98f, -1.7f); foreach (float y in new[] { 8.6f, 9.8f, 11, 16 }) s.Box(k, white, a - 0.8f, a + 0.8f, y, y + 0.08f, -1.97f, -1.7f); Opening(k, s.In(0, 0, -3), a, 0.6f, 1.8f, 4.6f, false, lime, tar, 0.25f); } } s.Box(k, m, -9, 9, 6.2f, 6.7f, -4.6f, -2.8f); Town.EuroBalusters(k, lime, s.W(-9, 6.7f, -4.5f), s.W(9, 6.7f, -4.5f), 1.1f); k.Tube(steel, s.W(0, H + 4, 6), s.W(0, H + 16, 6), 0.12f, 6); Union(k, s.W(0, H + 12.4f, 6), 90, 5, 3); }
            // The forecourt behind its gilded railings, the guards in their boxes, and the gates between stone pillars.
            for (float z = 24; z < 124; z += 1) { if (Mathf.Abs(z - 74) < 4.2f || Mathf.Abs(Mathf.Abs(z - 74) - 34) < 3) continue; var k = K(-536, z); k.Tube(tar, P(-536, 0.4f, z), P(-536, 3.4f, z), 0.045f, 5, false); k.Tube(tar, P(-536, 0.4f, z + 0.5f), P(-536, 3.4f, z + 0.5f), 0.045f, 5, false); k.Dome(gold, P(-536, 3.4f, z), 0.09f, 0.3f, 6, 3); k.Box(tar, P(-536, 0.8f, z + 0.5f), new Vector3(0.08f, 0.08f, 1)); k.Box(tar, P(-536, 3, z + 0.5f), new Vector3(0.08f, 0.08f, 1)); }
            foreach (var (a, b) in new[] { (24f, 37f), (43f, 69.8f), (78.2f, 105f), (111f, 124f) }) { B(K(-536, a), lime, -536.4f, -535.6f, 0, 0.45f, a, b); Solid(-536.3f, a, -535.7f, b); foreach (float z in new[] { a, b }) { var k = K(-536, z); k.Block(port, P(-536, 0, z), new Vector3(1.5f, 4.6f, 1.5f)); k.Box(lime, P(-536, 4.8f, z), new Vector3(2, 0.5f, 2)); k.Dome(warm, P(-536, 5.1f, z), 0.42f, 0.8f, 10, 5); Solid(-536.8f, z - 0.8f, -535.2f, z + 0.8f); } }
            foreach (float z in new[] { 24f, 124f }) { B(K(-554, z), lime, -572, -536, 0, 0.45f, z - 0.3f, z + 0.3f); Town.EuroRailing(L, tar, P(-571, 0.4f, z), P(-537, 0.4f, z), 2.8f); Solid(-572, z - 0.3f, -536, z + 0.3f); }
            foreach (float z in new[] { 60f, 66f, 82f, 88f }) { var k = K(-568, z); k.Block(M("#22314E", 0.4f), P(-567.4f, 0, z + 1.6f), new Vector3(1.1f, 2.4f, 1.1f)); Pyr(k, M("#22314E", 0.4f), P(-567.4f, 2.4f, z + 1.6f), 0.62f, 0.7f, 0.05f); Guard(k, P(-566.6f, 0, z), 90); Solid(-568, z - 0.4f, -566.2f, z + 2.2f); } for (int i = 0; i < 12; i++) Guard(K(-552, 74), P(-556 + i / 6 * 1.8f, 0, 96 + i % 6 * 1.6f), 180); Solid(-556.6f, 95.5f, -553.6f, 104.6f);
            // The great white memorial with the golden angel on top, in the middle of its circle.
            { var k = K(-508, 74); var c = P(-508, 74); k.Cyl(asphalt, c, 23, 0.03f, 40); k.Cyl(slabs, c, 13, 0.3f, 32); k.Cyl(marble, c + Vector3.up * 0.3f, 10, 0.4f, 32); k.Ring(marble, c, 9, 1.3f, 32); k.Cyl(water, c + Vector3.up * 0.7f, 8.6f, 0.3f, 32); k.Block(marble, c, new Vector3(6.4f, 4.4f, 6.4f)); k.Block(marble, c + Vector3.up * 4.4f, new Vector3(4, 6, 4)); for (int f = 0; f < 4; f++) { var d = Quaternion.Euler(0, f * 90, 0); Town.EuroStatue(k, marble, c + d * new Vector3(0, 4.4f, 2.6f), 4.4f, f * 90, f + 2); Town.EuroStatue(k, M("#5E6E58", 0.45f), c + d * new Vector3(5.4f, 1.4f, 5.4f), 2.8f, f * 90 + 45, f + 7); } k.Cyl(marble, c + Vector3.up * 10.4f, 1.9f, 1.4f, 12, true, 0.5f, 1.2f); k.Dome(gold, c + Vector3.up * 11.8f, 1.1f, 1, 14, 5); Town.EuroStatue(k, gold, c + Vector3.up * 12.6f, 4.4f, 90, 0); foreach (int e in new[] { -1, 1 }) k.Tri(gold, c + new Vector3(0, 15.6f, e * 0.3f), c + new Vector3(-0.6f, 18, e * 2.2f), c + new Vector3(-0.4f, 14.4f, e * 1.4f), Vector2.zero, Vector2.up, Vector2.right); Solid(-517.4f, 70, -498.6f, 78); Solid(-512, 64.6f, -504, 83.4f); Solid(-514.8f, 67.2f, -501.2f, 80.8f); }
            for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; var at = new Vector2(-508 + Mathf.Cos(a) * 18, 74 + Mathf.Sin(a) * 18); if (Mathf.Abs(at.y - 74) < 7) continue; Bed(at.x, at.y, 3); }
            Lamps(-530, 20, -530, 130, 6); Trees(Town.EuroPlant.Plane, 11, -606, 12, -590, 12, -606, 136, -590, 136, -616, 40, -616, 74, -616, 108); K(-612, 74).Ground(lawn, L.R(-626, 3, -601, 144), 0.03f, 0.1f); Stroll(-530, 14, -530, 134); Stroll(-486, 12, -486, 136);
        }

        /// Red tunic, white belt, tall black bearskin. He won't talk to you.
        void Guard(Kit k, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); var red = M("#B8141E", 0.2f); var navy = M("#14182A", 0.2f); foreach (int e in new[] { -1, 1 }) { k.Tube(navy, A(e * 0.1f, 0.05f, 0), A(e * 0.1f, 0.85f, 0), 0.085f, 8, true, 0.11f); k.Box(tar, A(e * 0.1f, 0.05f, 0.05f), new Vector3(0.12f, 0.1f, 0.3f), q, Vector2.one); k.Tube(red, A(e * 0.24f, 1.42f, 0), A(e * 0.27f, 0.95f, 0.06f), 0.07f, 7); k.Dome(white, A(e * 0.27f, 0.84f, 0.06f), 0.06f, 0.12f, 6, 3); }
            k.Tube(red, A(0, 0.82f, 0), A(0, 1.48f, 0), 0.18f, 12, true, 0.21f); k.Tube(white, A(0, 0.98f, 0), A(0, 1.05f, 0), 0.2f, 12); k.Tube(M("#D9A98C", 0.2f), A(0, 1.48f, 0), A(0, 1.7f, 0), 0.085f, 10, true, 0.1f); k.Dome(M("#D9A98C", 0.2f), A(0, 1.6f, 0), 0.115f, 0.2f, 10, 4); k.Cyl(M("#0E0E10", 0.02f), A(0, 1.68f, 0), 0.145f, 0.24f, 12, false, 0.5f, 0.17f); k.Dome(M("#0E0E10", 0.02f), A(0, 1.92f, 0), 0.17f, 0.16f, 12, 4); k.Tube(tar, A(0.27f, 0.7f, 0.1f), A(0.2f, 1.75f, 0.06f), 0.025f, 5); for (int i = 0; i < 4; i++) k.Dome(gold, A(0, 1.12f + i * 0.09f, 0.2f), 0.018f, 0.02f, 5, 2);
        }
        /// A round flower bed.
        void Bed(float x, float z, float r) { var k = K(x, z); k.Ring(lime, P(x, 0, z), r, 0.3f, 20); k.Disc(M("#4A3A28", 0.05f), P(x, 0.28f, z), r, 20); string[] c = { "#C8322E", "#E8B93A", "#F2F0EA", "#C9506A" }; for (int i = 0; i < 30; i++) { float a = i * 2.4f, d = r * Mathf.Sqrt((i + 0.5f) / 30) * 0.9f; k.Dome(i % 3 == 0 ? M("#4F7A3A", 0.05f) : M(c[(int)(d / r * 4) % 4], 0.05f), P(x + Mathf.Cos(a) * d, 0.26f, z + Mathf.Sin(a) * d), 0.26f, 0.34f, 6, 3); } Solid(x - r * 0.75f, z - r * 0.75f, x + r * 0.75f, z + r * 0.75f); }

        void James()
        {
            // The Mall: red asphalt from the memorial to the arch, flags all along it. The park on both sides.
            foreach (var (z0, z1) in new[] { (3f, 63f), (85f, 144f) }) K(-420, z0 + 20).Ground(lawn, L.R(-480, z0, -360, z1), 0.02f, 0.1f); K(-420, 74).Ground(Surf.Get("asphalt", "#A8584C", 1, true) ?? M("#A8584C", 0.05f), L.R(-486, 66, -360, 82), 0.022f, 0.3f); foreach (float z in new[] { 64.5f, 83.5f }) K(-420, z).Ground(gravel, L.R(-480, z - 1.5f, -360, z + 1.5f), 0.028f, 0.3f);
            for (int i = 0; i < 6; i++) foreach (float z in new[] { 63.6f, 84.4f }) { float x = -470 + i * 20; Trees(Town.EuroPlant.Plane, 11, x, z + (z < 74 ? -3 : 3)); var k = K(x + 10, z); k.Tube(white, P(x + 10, 0, z), P(x + 10, 9, z), 0.09f, 7, true, 0.06f); k.Dome(gold, P(x + 10, 9, z), 0.16f, 0.3f, 8, 3); Union(k, P(x + 10, 6, z), z < 74 ? -90 : 90, 3.4f, 2.2f); Solid(x + 9.8f, z - 0.2f, x + 10.2f, z + 0.2f); }
            foreach (var (x, z) in new[] { (-440f, 26f), (-400f, 20f), (-420f, 116f), (-385f, 110f), (-455f, 112f) }) Bed(x, z, 3.4f); Trees(Town.EuroPlant.Linden, 9, -470, 14, -452, 44, -426, 40, -404, 48, -376, 34, -372, 12, -470, 128, -438, 134, -404, 130, -374, 128, -400, 98); Trees(Town.EuroPlant.Cherry, 6, -430, 12, -390, 40, -446, 100, -392, 120); Benches(-460, 60.6f, -372, 60.6f, 5, 0); Benches(-460, 88, -372, 88, 5, 180); Stroll(-478, 65, -364, 65); Stroll(-478, 83.6f, -364, 83.6f); Stroll(-466, 8, -366, 52); Stroll(-366, 92, -470, 138);
            // Pelicans, honest: they've lived in this park for centuries.
            foreach (var (x, z, yaw) in new[] { (-414f, 28f, 20f), (-411f, 30f, 140f), (-409f, 26f, 250f) }) { float y0 = yaw; Town.EuroThing(L, P(x, z), 0.8f, 1.6f, (k, p) => { var q = Quaternion.Euler(0, y0, 0); Vector3 A(float a, float b, float c) => p + q * new Vector3(a, b, c); foreach (int e in new[] { -1, 1 }) k.Tube(M("#D98A5A"), A(e * 0.1f, 0, 0), A(e * 0.1f, 0.4f, 0), 0.025f, 5); k.Tube(white, A(0, 0.55f, -0.4f), A(0, 0.68f, 0.24f), 0.17f, 9, true, 0.22f); k.Tube(white, A(0, 0.75f, 0.24f), A(0, 1.25f, 0.34f), 0.07f, 7); k.Dome(white, A(0, 1.2f, 0.36f), 0.1f, 0.16f, 8, 3); k.Tube(M("#E8A03A", 0.4f), A(0, 1.24f, 0.4f), A(0, 0.95f, 0.8f), 0.05f, 6, true, 0.02f); }); }
        }

        static readonly Rect Lake = Rect.MinMaxRect(-568, 264, -424, 296);
        void Hyde()
        {
            foreach (var r in Without(Rect.MinMaxRect(-626, 158, -360, 434), new List<Rect> { Lake })) K(r.center.x, r.center.y).Ground(lawn, L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.02f, 0.1f); Moat(Lake, default, -0.6f, "#A9A294");
            void Path(float x0, float z0, float x1, float z1) => K((x0 + x1) / 2, (z0 + z1) / 2).Ground(gravel, L.R(x0, z0, x1, z1), 0.03f, 0.3f); Path(-622, 250, -364, 256); Path(-622, 304, -364, 310); Path(-600, 162, -595, 430); Path(-400, 162, -395, 430); Path(-496, 162, -491, 250); Path(-496, 310, -491, 430); Path(-622, 370, -364, 374); Path(-622, 200, -364, 204);
            // The long lake: rowing boats, a boathouse with a jetty, swans.
            for (int i = 0; i < 6; i++) Town.EuroRowboat(K(-470 + i * 4, 292), P(-474 + i * 4.6f, -0.55f, 291), i % 2 * 8, new[] { "#2F6FA8", "#C8322E", "#F2F0EA" }[i % 3]); Town.EuroRowboat(K(-530, 278), P(-530, -0.55f, 278), 60, "#2F6FA8"); Town.EuroRowboat(K(-500, 284), P(-500, -0.55f, 274), 110, "#F2F0EA");
            for (int i = 0; i < 9; i++) { float x = -556 + i * 14, z = 270 + i * 7 % 17; float yaw = i * 77; Town.EuroThing(L, P(x, -0.55f, z), 0.7f, 1, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float a, float b, float c) => p + q * new Vector3(a, b, c); k.Tube(white, A(0, 0.12f, -0.4f), A(0, 0.16f, 0.3f), 0.14f, 8, true, 0.2f); k.Tube(white, A(0, 0.2f, 0.36f), A(0, 0.72f, 0.44f), 0.05f, 6); k.Tube(white, A(0, 0.72f, 0.42f), A(0, 0.68f, 0.62f), 0.055f, 6); k.Tube(M("#E8762C"), A(0, 0.68f, 0.62f), A(0, 0.63f, 0.74f), 0.03f, 5, true, 0.01f); }); }
            { var k = K(-458, 316); House(-474, 312, -444, 322, "london stucco", 1, 55, 1, 2, false); Letters(P(-459, 3.4f, 311.7f), 180, "BOATHOUSE", "#1F3A5F", 5, 0.5f); }
            // The bandstand, the marble arch at the corner, the speakers on their boxes and the gilded memorial.
            { var k = K(-560, 220); var c = P(-548, 224); k.Cyl(slabs, c, 6, 0.8f, 8); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; k.Cyl(tar, c + new Vector3(Mathf.Cos(a) * 5.4f, 0.8f, Mathf.Sin(a) * 5.4f), 0.09f, 3.4f, 8); float b = a + Mathf.PI / 4; if (i != 5) foreach (float y in new[] { 1.3f, 1.8f }) k.Tube(tar, c + new Vector3(Mathf.Cos(a) * 5.4f, y, Mathf.Sin(a) * 5.4f), c + new Vector3(Mathf.Cos(b) * 5.4f, y, Mathf.Sin(b) * 5.4f), 0.03f, 4, false); } k.Cyl(M("#3E6650", 0.4f), c + Vector3.up * 4.2f, 6.6f, 2.4f, 8, false, 0.5f, 1.2f); k.Dome(M("#3E6650", 0.4f), c + Vector3.up * 6.6f, 1.2f, 1.4f, 8, 4); Solid(-553.6f, 218.4f, -542.4f, 229.6f); for (int i = 0; i < 5; i++) Benches(-560 + i * 5, 212, -560 + i * 5, 212, 1, 180); }
            { var s = At(-374, 172, 0); var k = K(-374, 172); Town.EuroArches(k, marble, s.W(-9, 0, -2.4f), s.W(9, 0, -2.4f), 9, 3, 0.66f, 4.4f, 1, 4.8f, null, port, true); s.Box(k, marble, -9.4f, 9.4f, 9, 12.4f, -2.8f, 2.8f); Town.EuroLedge(k, port, s.W(-9.4f, 8.8f, -2.8f), s.W(9.4f, 8.8f, -2.8f), 0.6f, 0.5f); foreach (int e in new[] { -1, 1 }) { Town.EuroColumn(k, marble, s.W(e * 3, 0, -3), 0.5f, 8.8f); Town.EuroColumn(k, marble, s.W(e * 8.6f, 0, -3), 0.5f, 8.8f); foreach (float v in new[] { -2.6f, 2.6f }) { } s.Solid(e * 3 - 1.1f, e * 3 + 1.1f, -3.4f, 2.6f); s.Solid(Mathf.Min(e * 8, e * 9.4f), Mathf.Max(e * 8, e * 9.4f), -3.4f, 2.6f); } s.Box(k, marble, -9, -8.98f, 0, 9, -2.4f, 2.4f); s.Box(k, marble, 8.98f, 9, 0, 9, -2.4f, 2.4f); }
            for (int i = 0; i < 3; i++) { float x = -376 + i * 7, z = 190; K(x, z).Block(wood, P(x, 0, z), new Vector3(0.8f, 0.5f, 0.6f)); Someone(x, 0.5f, z, 180); Someone(x - 1, 0, z - 2.6f, 10); Someone(x + 0.8f, 0, z - 2.8f, -14); Solid(x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f); }
            { var c = P(-576, 180); var k = K(-576, 180); for (int i = 0; i < 4; i++) k.Block(slabs, c + Vector3.up * i * 0.3f, new Vector3(16 - i * 2, 0.3f, 16 - i * 2)); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { Town.EuroColumn(k, M("#8C4A3E", 0.5f), c + new Vector3(a * 3, 1.2f, b * 3), 0.42f, 8); Pyr(k, gold, c + new Vector3(a * 3, 11.4f, b * 3), 0.6f, 4, 0.04f); } for (int f = 0; f < 4; f++) { var s = new Site(L, c + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 9.2f, -3.4f), f * 90); Town.EuroPediment(k, port, gold, s.W(-3.4f, 0, 0), s.W(3.4f, 0, 0), 4, 3.4f); s.Box(k, gold, -3.4f, 3.4f, -0.5f, 0.2f, -0.1f, 0.4f); } Pyr(k, gold, c + Vector3.up * 13, 1.6f, 11, 0.06f); k.Block(port, c + Vector3.up * 1.2f, new Vector3(2.4f, 2, 2.4f)); Town.EuroStatue(k, gold, c + Vector3.up * 3.2f, 4, 180, 1); Solid(-584, 172, -568, 188); }
            // Trees in groves, striped deckchairs, people on the grass, a pair on horses down the row.
            var rnd = new System.Random(19); for (int i = 0; i < 64; i++) { float x = -620 + (float)rnd.NextDouble() * 254, z = 164 + (float)rnd.NextDouble() * 264; if (x > Lake.xMin - 8 && x < Lake.xMax + 8 && z > Lake.yMin - 12 && z < Lake.yMax + 30 || Mathf.Abs(x + 597.5f) < 5 || Mathf.Abs(x + 397.5f) < 5 || Mathf.Abs(x + 493.5f) < 6 || Mathf.Abs(z - 253) < 6 || Mathf.Abs(z - 307) < 6 || Mathf.Abs(z - 372) < 5 || Mathf.Abs(z - 202) < 5 || x > -390 && z < 200 || Mathf.Abs(x + 548) < 14 && Mathf.Abs(z - 220) < 16 || Mathf.Abs(x + 576) < 12 && Mathf.Abs(z - 180) < 12) continue; Trees(i % 4 == 0 ? Town.EuroPlant.Linden : i % 7 == 0 ? Town.EuroPlant.Cherry : Town.EuroPlant.Plane, i % 7 == 0 ? 6 : 10, x, z); }
            for (int i = 0; i < 12; i++) { float x = -540 + i % 6 * 3, z = 316 + i / 6 * 4; float yaw = 170 + i * 5 % 20; var cloth = M(i % 2 == 0 ? "#2F7F4E" : "#2F5F9A"); Town.EuroThing(L, P(x, z), 0.9f, 1.1f, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); foreach (int e in new[] { -1, 1 }) { k.Tube(wood, p + q * new Vector3(e * 0.32f, 0, 0.5f), p + q * new Vector3(e * 0.32f, 0.95f, -0.45f), 0.025f, 5); k.Tube(wood, p + q * new Vector3(e * 0.32f, 0, -0.5f), p + q * new Vector3(e * 0.32f, 0.5f, 0.45f), 0.025f, 5); } for (int j = 0; j < 4; j++) k.Box(j % 2 == 0 ? cloth : white, p + q * new Vector3(-0.21f + j * 0.14f, 0.5f, 0), new Vector3(0.14f, 0.02f, 1.2f), q * Quaternion.Euler(-40, 0, 0), Vector2.one, true, true); }); }
            for (int i = 0; i < 6; i++) { float x = -480 + i * 13, z = 226 + i % 2 * 9; K(x, z).Box(M(i % 2 == 0 ? "#B8322E" : "#2F5F8A"), P(x, 0.05f, z), new Vector3(2, 0.02f, 1.6f), i * 31); Someone(x + 0.3f, 0.06f, z, i * 60, true); }
            Benches(-560, 258, -440, 258, 6, 180); Benches(-560, 301.6f, -500, 301.6f, 3, 0); Lamps(-616, 257, -370, 257, 9); Lamps(-616, 311, -370, 311, 9); Stroll(-618, 253, -368, 253); Stroll(-368, 307, -618, 307); Stroll(-597, 166, -597, 428); Stroll(-397, 428, -397, 166); Stroll(-493, 166, -493, 246); Counter("tea", -446, 311, "SERPENTINE TEA ROOM", "#F6EBD2", "#1F4E3C");
        }

        // ---------- The squares ----------

        void Trafalgar()
        {
            Piazza(-120, 3, 48, 100, 14, "#8A857C", "#C9C2B2"); K(-36, 110).Ground(slabs, L.R(-120, 100, 48, 144), 0.014f, 0.5f); var bronze = M("#3E3A34", 0.5f);
            // The column, the admiral, the four lions.
            { var c = P(-36, 44); var k = far; for (int i = 0; i < 3; i++) k.Block(lime, c + Vector3.up * i * 0.6f, new Vector3(14 - i * 2.4f, 0.6f, 14 - i * 2.4f)); k.Block(lime, c + Vector3.up * 1.8f, new Vector3(6, 6, 6)); for (int f = 0; f < 4; f++) { var q = Quaternion.Euler(0, f * 90, 0); k.Box(bronze, c + q * new Vector3(0, 4.6f, -3.04f), new Vector3(4.2f, 3.4f, 0.12f), q, Vector2.one, true, true); } Town.EuroColumn(k, lime, c + Vector3.up * 7.8f, 1.75f, 34, true, 20); k.Block(lime, c + Vector3.up * 41.8f, new Vector3(4.2f, 1.4f, 4.2f)); k.Cyl(lime, c + Vector3.up * 43.2f, 1.2f, 1.4f, 12); Town.EuroStatue(k, lime, c + Vector3.up * 44.6f, 5.4f, 180, 1); Solid(-43, 37, -29, 51); }
            foreach (int ex in new[] { -1, 1 }) foreach (int ez in new[] { -1, 1 }) Lion(P(-36 + ex * 10.5f, 0, 44 + ez * 10.5f), ex * 90, bronze);
            foreach (int e in new[] { -1, 1 }) { float x = -36 + e * 34, z = 56; Fountain(x, z, 9, 1); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.78f; Town.EuroStatue(K(x, z), bronze, P(x + Mathf.Cos(a) * 6, 0.5f, z + Mathf.Sin(a) * 6), 1.8f, i * 90, i); } K(-36 + e * 62, 24).Block(lime, P(-36 + e * 62, 0, 24), new Vector3(3.4f, 4, 5)); if (e < 0) Rider(K(-98, 24), P(-98, 4, 24), 180, bronze); else Town.EuroStatue(K(26, 24), bronze, P(26, 4, 24), 4, 180, 2); Solid(-36 + e * 62 - 1.7f, 21.5f, -36 + e * 62 + 1.7f, 26.5f); }
            // The gallery across the north side: a long pale front, the portico on its steps, a dome and two pepper pots.
            var s = At(-36, 112, 0); foreach (var (u0, u1) in new[] { (-66f, -40f), (-40f, -13f), (13f, 40f), (40f, 66f) }) { var k = K(-36 + (u0 + u1) / 2, 118); s.Box(k, port, u0, u1, 0, 13, 0, 26); int n = 5; for (int i = 0; i < n; i++) { float u = u0 + (i + 0.5f) * (u1 - u0) / n; Opening(k, s, u, 5.4f, 2, 4.6f, false, lime, dark, 0.2f); s.Box(k, lime, u - 1, u + 1, 1, 3.4f, -0.12f, 0); s.Box(k, port, u + (u1 - u0) / n / 2 - 0.5f, u + (u1 - u0) / n / 2 + 0.5f, 4.4f, 11.6f, -0.35f, 0); } Town.EuroLedge(k, lime, s.W(u0, 4, 0), s.W(u1, 4, 0), 0.4f, 0.4f); Town.EuroLedge(k, lime, s.W(u0, 11.8f, 0), s.W(u1, 11.8f, 0), 1.1f, 0.9f); Town.EuroBalusters(k, lime, s.W(u0, 13, 0.2f), s.W(u1, 13, 0.2f), 1.1f); }
            { var k = K(-36, 118); for (int i = 0; i < 8; i++) s.Box(k, slabs, -13, 13, 0, 0.35f * (i + 1), -10 + i * 0.6f, 0); s.Box(k, port, -13, 13, 0, 14, 0, 26); Stair(s, 12.8f, -10.2f, -5.6f, 2.8f, 0.2f); s.Solid(-66, 66, 0, 26); for (int i = 0; i < 8; i++) { Town.EuroColumn(k, port, s.W(-12 + i * 24 / 7f, 2.8f, -4.4f), 0.8f, 10); s.Solid(-12.8f + i * 24 / 7f, -11.2f + i * 24 / 7f, -5.2f, -3.6f); if (i == 0 || i == 7) Town.EuroColumn(k, port, s.W(-12 + i * 24 / 7f, 2.8f, -1.2f), 0.8f, 10); } s.Box(k, port, -13, 13, 12.8f, 14.4f, -5.4f, 0); Letters(s.W(0, 13.6f, -5.46f), 180, "NATIONAL GALLERY", "#5A5244", 14, 0.8f); Town.EuroPediment(k, port, lead, s.W(-13.4f, 14.4f, -5.4f), s.W(13.4f, 14.4f, -5.4f), 4, 8); Opening(k, s, 0, 2.8f, 3, 6.4f, false, lime, wood, 0.4f); k.Cyl(port, s.W(0, 14, 12), 6.6f, 5, 24); k.Dome(lead, s.W(0, 19, 12), 6, 5.4f, 24, 7); k.Cyl(port, s.W(0, 24.2f, 12), 1, 1.8f, 10); k.Dome(lead, s.W(0, 26, 12), 1, 1, 10, 4); foreach (int e in new[] { -1, 1 }) { var q = K(-36 + e * 56, 118); q.Cyl(port, s.W(e * 56, 13, 6), 2.4f, 3, 14); q.Dome(lead, s.W(e * 56, 16, 6), 2.2f, 2.4f, 14, 5); } }
            { var back = At(-36, 138, 180); for (int i = 0; i < 4; i++) Rows(K(-85 + i * 33, 130), back, -66 + i * 33, -33 + i * 33, 13, port, lime, 2); foreach (int e in new[] { -1, 1 }) Rows(K(-36 + e * 60, 124), new Site(L, P(-36 + e * 66, 0, 125), -e * 90), -12.5f, 12.5f, 13, port, lime, 2); }
            var top = High(-101, 113, -37, 137, 13.05f, 1.1f); Rooftops.Block(top, P(-36, 0, 124).x, P(-36, 0, 124).z, 27, 26); Ladder(-102, 126, -90, 13.05f, top, 1.7f);
            Benches(-104, 34, -104, 78, 4, 90); Benches(32, 34, 32, 78, 4, -90); Lamps(-112, 10, 40, 10, 7); Lamps(-112, 94, 40, 94, 7); Trees(Town.EuroPlant.Plane, 11, -112, 30, -112, 54, -112, 78, 40, 30, 40, 54, 40, 78); Stroll(-108, 14, 36, 14); Stroll(-108, 97, 38, 97); Stroll(-60, 20, -60, 92); Stroll(-12, 92, -12, 20); for (int i = 0; i < 14; i++) Pigeon(-50 + i * 7 % 27, 22 + i * 5 % 11, i * 50);
        }

        void Pigeon(float x, float z, float yaw) => Town.EuroThing(L, P(x, 0.02f, z), 0.3f, 0.3f, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); var g = M("#7C8490", 0.2f); k.Tube(g, p + q * new Vector3(0, 0.14f, -0.13f), p + q * new Vector3(0, 0.17f, 0.08f), 0.05f, 7, true, 0.07f); k.Dome(M("#4E6A62", 0.4f), p + q * new Vector3(0, 0.2f, 0.12f), 0.045f, 0.08f, 6, 3); });

        void Lion(Vector3 at, float yaw, Material m)
        {
            var q = Quaternion.Euler(0, yaw, 0); var k = K(at.x - L.Origin.x, at.z - L.Origin.y); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); k.Box(lime, A(0, 1.5f, 0), new Vector3(3.2f, 3, 6.4f), q, Vector2.one * 0.5f); k.Tube(m, A(0, 3.9f, -2.2f), A(0, 4.2f, 1), 0.95f, 12, true, 1.05f); foreach (int e in new[] { -1, 1 }) { k.Tube(m, A(e * 0.7f, 3.25f, 0.6f), A(e * 0.7f, 3.2f, 2.9f), 0.3f, 8); k.Tube(m, A(e * 0.9f, 3.5f, -2), A(e * 0.9f, 3.2f, -0.6f), 0.5f, 8, true, 0.3f); }
            k.Tube(m, A(0, 4.4f, 0.7f), A(0, 5.4f, 1.7f), 1.15f, 12, true, 0.95f); k.Tube(m, A(0, 5.2f, 1.4f), A(0, 5.3f, 2.7f), 0.7f, 10, true, 0.42f); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; k.Dome(m, A(Mathf.Cos(a) * 0.9f, 4.9f + Mathf.Sin(a) * 0.8f, 1.2f), 0.36f, 0.5f, 6, 3); } k.Tube(m, A(0, 3.6f, -2.9f), A(1, 3.3f, -2), 0.12f, 6); var a0 = q * new Vector3(1, 0, 0); float sx = Mathf.Abs(a0.x) > 0.5f ? 1.6f : 3.2f, sz = Mathf.Abs(a0.x) > 0.5f ? 3.2f : 1.6f, x0 = at.x - L.Origin.x, z0 = at.z - L.Origin.y; Solid(x0 - sx, z0 - sz, x0 + sx, z0 + sz);
        }

        /// The panels on the corner building: what's on them changes (LifeLondon.cs).
        public static readonly List<(Vector3 at, float yaw, float wide, float high)> Screens = new List<(Vector3, float, float, float)>();
        void Circus()
        {
            Piazza(-120, 158, -37.5f, 243.5f, 9, "#7F7B74", "#B9B3A6"); House(-117, 204, -92, 240, "red mansion", 5, 31, 13); House(-66, 204, -40.5f, 240, "london stucco", 5, 32, 15); House(-117, 162, -100, 196, "london stucco", 5, 33, 15); Screens.Clear();
            // The curved corner, one wall of light.
            var k = K(-79, 214); B(k, port, -92, -66, 0, 24, 206, 240); Solid(-92, 205.7f, -66, 240); B(k, tar, -92, -66, 5.4f, 22, 204.6f, 206); Town.EuroLedge(k, port, P(-92, 24, 206), P(-66, 24, 206), 1.2f, 1); Letters(P(-79, 4.5f, 205.7f), 180, "CIRCUS HOUSE", "#3A3428", 8, 0.6f); for (int i = 0; i < 6; i++) { float x = -90 + i * 4.4f; Opening(k, At(-92, 206, 0), 2.2f + i * 4.32f, 0.2f, 3, 3.6f, false, port, warm, 0.3f); }
            foreach (var (u, y, w, h) in new[] { (-85.4f, 10f, 12.4f, 8.4f), (-72.6f, 10f, 12.4f, 8.4f), (-85.4f, 18.2f, 12.4f, 6.8f), (-72.6f, 18.2f, 12.4f, 6.8f) }) Screens.Add((P(u, y, 204.55f), 180, w, h));
            // The winged archer on his fountain, and steps everybody sits on.
            { var c = P(-72, 180); var bronze = M("#4B5A50", 0.45f); for (int i = 0; i < 5; i++) k.Cyl(slabs, c + Vector3.up * i * 0.22f, 7 - i * 0.7f, 0.22f, 8); k.Cyl(bronze, c + Vector3.up * 1.1f, 2.4f, 1, 16, true, 0.5f, 2.8f); k.Disc(water, c + Vector3.up * 2.12f, 2.5f, 16); k.Cyl(bronze, c + Vector3.up * 1.1f, 1, 3.6f, 12, true, 0.5f, 0.5f); k.Cyl(bronze, c + Vector3.up * 4.7f, 1.3f, 0.4f, 16); k.Cyl(bronze, c + Vector3.up * 5.1f, 0.3f, 1.2f, 10); var al = M("#D4D8DC", 0.75f); Vector3 A(float x, float y, float z) => c + new Vector3(x, 6.3f + y, z); k.Tube(al, A(0, 0, 0), A(0.1f, 0.9f, 0), 0.09f, 7, true, 0.14f); k.Tube(al, A(0.1f, 0.9f, 0), A(0.35f, 1.6f, 0), 0.17f, 8, true, 0.22f); k.Dome(al, A(0.45f, 1.7f, 0), 0.16f, 0.3f, 8, 4); k.Tube(al, A(0.1f, 0.8f, 0), A(-0.9f, 0.9f, 0.2f), 0.1f, 6, true, 0.05f); k.Tube(al, A(0.35f, 1.5f, 0), A(1.1f, 1.7f, -0.1f), 0.06f, 6); k.Tube(al, A(1.1f, 1, -0.1f), A(1.1f, 2.4f, -0.1f), 0.025f, 5); foreach (int e in new[] { -1, 1 }) k.Tri(al, A(0.2f, 1.4f, e * 0.1f), A(-0.7f, 2.5f, e * 1), A(-0.4f, 1.2f, e * 0.7f), Vector2.zero, Vector2.up, Vector2.right); foreach (int e in new[] { -1, 1 }) k.Tri(al, A(-0.4f, 1.2f, e * 0.7f), A(-0.7f, 2.5f, e * 1), A(0.2f, 1.4f, e * 0.1f), Vector2.zero, Vector2.up, Vector2.right); Solid(-78, 176.6f, -66, 183.4f); Solid(-75.4f, 174, -68.6f, 186); for (int i = 0; i < 5; i++) { float a = i * 1.25f; Someone(-72 + Mathf.Cos(a) * 6.2f, 0.44f, 180 + Mathf.Sin(a) * 6.2f, 90 - a * Mathf.Rad2Deg, true); } }
            Lamps(-96, 164, -44, 164, 4); Stroll(-96, 198, -42, 198); Stroll(-94, 162, -42, 170); Stroll(-52, 164, -52, 200); Tube(-88, 170, "PICCADILLY CIRCUS"); Phone(-58, 166, 0); Phone(-56, 166, 0); Post(-60.4f, 166);
        }

        void Museum()
        {
            Piazza(62, 158, 149.5f, 243.5f, 12, "#8C877D", "#C9C2B2"); var s = At(106, 204, 0); var k = K(106, 210); var m = port;
            // A temple front of forty-four pillars: the middle, two wings that come forward, and the glass roof behind.
            for (int i = 0; i < 6; i++) s.Box(k, slabs, -13 - i * 0.1f, 13 + i * 0.1f, 0, 0.28f * (6 - i), -10 - (i - 0) * 0.5f, 0); Stair(s, 12.8f, -12.8f, -9.9f, 1.68f, 0.2f); s.Box(k, slabs, -25, 25, 0, 1.2f, -2.8f, 0); foreach (int e in new[] { -1, 1 }) s.Solid(Mathf.Min(e * 13, e * 25), Mathf.Max(e * 13, e * 25), -2.8f, 0); s.Box(k, m, -40, 40, 0, 15, 0, 36); s.Solid(-40, 40, 0, 36); foreach (int e in new[] { -1, 1 }) { s.Box(k, m, Mathf.Min(e * 27, e * 40), Mathf.Max(e * 27, e * 40), 0, 15, -22, 0); s.Solid(Mathf.Min(e * 27, e * 40), Mathf.Max(e * 27, e * 40), -25, 0); s.Box(k, m, Mathf.Min(e * 27, e * 40), Mathf.Max(e * 27, e * 40), 13, 15, -25, -22); for (int i = 0; i < 4; i++) Town.EuroColumn(k, m, s.W(e * (28 + i * 3.7f), 1.2f, -24), 0.8f, 11.8f); s.Box(k, slabs, Mathf.Min(e * 26.4f, e * 40.4f), Mathf.Max(e * 26.4f, e * 40.4f), 0, 1.2f, -25, 0); for (int i = 0; i < 6; i++) Town.EuroColumn(k, m, s.W(e * 25.4f, 1.2f, -21 + i * 3.8f), 0.8f, 11.8f); s.Box(k, m, Mathf.Min(e * 24.4f, e * 27), Mathf.Max(e * 24.4f, e * 27), 13, 15, -25, 0); s.Box(k, slabs, Mathf.Min(e * 24.4f, e * 27), Mathf.Max(e * 24.4f, e * 27), 0, 1.2f, -25, 0); for (int i = 0; i < 3; i++) { Town.EuroColumn(k, m, s.W(e * (14.6f + i * 3.8f), 1.2f, -1.6f), 0.8f, 11.8f); } s.Box(k, m, Mathf.Min(e * 13, e * 25), Mathf.Max(e * 13, e * 25), 13, 15, -2.6f, 0); s.Solid(Mathf.Min(e * 24.4f, e * 27), Mathf.Max(e * 24.4f, e * 27), -25, 0); }
            Rows(k, At(106, 240, 180), -40, 40, 15, m, lime, 2, 5.4f); foreach (int e in new[] { -1, 1 }) Rows(k, new Site(L, P(106 + e * 40, 0, 211), -e * 90), -29, 29, 15, m, lime, 2, 5.4f);
            for (int i = 0; i < 8; i++) { Town.EuroColumn(k, m, s.W(-11.6f + i * 3.31f, 1.7f, -6.4f), 0.9f, 12.3f); s.Solid(-12.4f + i * 3.31f, -10.8f + i * 3.31f, -7.2f, -5.6f); } s.Box(k, m, -13, 13, 14, 16.4f, -7.6f, 0); Letters(s.W(0, 15.2f, -7.66f), 180, "THE BRITISH MUSEUM", "#5A5244", 15, 0.9f); Town.EuroPediment(k, m, lead, s.W(-13.4f, 16.4f, -7.6f), s.W(13.4f, 16.4f, -7.6f), 4.4f, 8); for (int i = 0; i < 9; i++) Town.EuroStatue(k, port, s.W(-8 + i * 2, 16.7f, -7.8f), 1.2f + (4 - Mathf.Abs(i - 4)) * 0.5f, 180, i); Opening(k, s, 0, 1.7f, 4, 9, false, lime, wood, 0.4f); foreach (int e in new[] { -1, 1 }) Opening(k, s, e * 7, 1.7f, 2.4f, 6, false, lime, dark, 0.3f);
            k.Hip(Town.Fit.HouseGlass, s.W(0, 15, 18), 40, 28, 5, 0, 0); for (int i = -4; i <= 4; i++) { k.Tube(white, s.W(i * 4.4f, 15.1f, 4), s.W(i * 3, 20, 18), 0.08f, 4, false); k.Tube(white, s.W(i * 4.4f, 15.1f, 32), s.W(i * 3, 20, 18), 0.08f, 4, false); } foreach (int e in new[] { -1, 1 }) { K(106 + e * 18, 172).Ground(lawn, L.R(106 + Mathf.Min(e * 6, e * 40), 163, 106 + Mathf.Max(e * 6, e * 40), 177), 0.03f, 0.1f); Benches(106 + e * 12, 179, 106 + e * 20, 179, 2, 0); } Town.EuroRailing(L, tar, P(63, 0, 159.4f), P(99, 0, 159.4f), 2.4f); Town.EuroRailing(L, tar, P(113, 0, 159.4f), P(148.6f, 0, 159.4f), 2.4f); Solid(63, 159.2f, 99, 159.6f); Solid(113, 159.2f, 148.6f, 159.6f); Lamps(100, 164, 100, 188, 3); Lamps(112, 164, 112, 188, 3); Stroll(106, 162, 106, 192); Stroll(90, 182, 122, 182);
        }

        void Covent()
        {
            Piazza(62, 3, 149.5f, 61.5f, 8, "#7E776C", "#B9AF9C"); var s = At(106, 14, 0); var k = K(106, 32); var gls = Town.Fit.HouseGlass; var iron2 = M("#2F5A46", 0.45f);
            // Three halls side by side: stone pillars, iron and glass overhead, stalls you walk between.
            for (int h = -1; h <= 1; h++) { float u = h * 13; foreach (float v in new[] { 0f, 36f }) { var f = v == 0 ? s.In(u, 0, 0) : s.In(u, 0, 36, 180); Town.EuroArches(k, EuroTex.Stone("#C9A56E"), f.W(-6, 0, 0), f.W(6, 0, 0), 7, 3, 0.7f, 3.4f, 1, 0.9f, null, lime, true); Town.EuroPediment(k, EuroTex.Stone("#C9A56E"), slate, f.W(-6.4f, 7, 0), f.W(6.4f, 7, 0), 3, 1); foreach (float p in new[] { -6f, -2, 2, 6 }) f.Solid(p - 0.7f, p + 0.7f, 0, 0.9f); }
                for (int i = 0; i <= 6; i++) { float v = 1 + i * 5.7f; k.Tube(iron2, s.W(u - 6, 7, v), s.W(u, 9.8f, v), 0.1f, 5, false); k.Tube(iron2, s.W(u + 6, 7, v), s.W(u, 9.8f, v), 0.1f, 5, false); k.Tube(iron2, s.W(u - 6, 7, v), s.W(u + 6, 7, v), 0.05f, 4, false); foreach (int e in new[] { -1, 1 }) { k.Cyl(iron2, s.W(u + e * 6.2f, 0, v), 0.14f, 7, 8, false); s.Solid(u + e * 6.2f - 0.2f, u + e * 6.2f + 0.2f, v - 0.2f, v + 0.2f); } k.Tube(tar, s.W(u, 9.6f, v), s.W(u, 6.4f, v), 0.02f, 4, false); k.Dome(warm, s.W(u, 6, v), 0.34f, 0.5f, 10, 5); }
                k.Face(gls, s.W(u - 6.2f, 7, 1), s.W(u - 6.2f, 7, 35), s.W(u, 9.8f, 35), s.W(u, 9.8f, 1), Vector2.one * 0.3f); k.Face(gls, s.W(u, 9.8f, 1), s.W(u, 9.8f, 35), s.W(u + 6.2f, 7, 35), s.W(u + 6.2f, 7, 1), Vector2.one * 0.3f); }
            string[] stripe = { "#8E2430", "#1F4E3C", "#1F3A5F", "#C9A23A", "#5A3A5E", "#2F6F78" }; for (int i = 0; i < 12; i++) { float u = -13 + i % 3 * 13, v = 6 + i / 3 * 8; int c = i; Stall(s.W(u, 0, v), 90 * (i % 2), stripe[i % 6], c); s.Solid(u - 1.3f, u + 1.3f, v - 1.3f, v + 1.3f); }
            Cafes(70, 7, 88, 7, 3, "#8E2430"); Cafes(124, 7, 142, 7, 3, "#1F4E3C"); Lamps(67, 14, 67, 52, 4); Lamps(145, 14, 145, 52, 4); Stroll(99.5f, 6, 99.5f, 58); Stroll(112.5f, 58, 112.5f, 6); Stroll(70, 10, 142, 10); Someone(106, 0, 8, 180); Someone(103, 0, 5.4f, 20); Someone(105, 0, 5, 0); Someone(108, 0, 5.2f, -20);
        }

        /// A market stall: a striped awning over crates of something.
        void Stall(Vector3 at, float yaw, string hex, int what)
        {
            var cloth = M(hex, 0.1f); string[][] goods = { new[] { "#C8322E", "#E8903A", "#7FA83E" }, new[] { "#E9DFCD", "#D9B36A", "#B9824A" }, new[] { "#C9506A", "#E8B93A", "#F2F0EA" }, new[] { "#5A3A5E", "#2F6F78", "#C9A23A" } }; var g = goods[what % 4];
            Town.EuroThing(L, at, 1.8f, 3, (k, p) => { var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => p + q * new Vector3(x, y, z); k.Box(wood, A(0, 0.45f, 0), new Vector3(2.2f, 0.9f, 1.5f), q, Vector2.one * 0.5f); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(tar, A(a * 1.1f, 0, b * 0.8f), A(a * 1.1f, 2.4f, b * 0.8f), 0.03f, 5); for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? cloth : white, A(-1 + i * 0.4f, 2.56f, 0), new Vector3(0.4f, 0.05f, 2.1f), q * Quaternion.Euler(6, 0, 0), Vector2.one, true, true); for (int i = 0; i < 24; i++) k.Dome(M(g[i / 4 % 3], 0.25f), A(-0.92f + i % 8 * 0.26f, 0.9f, -0.5f + i / 8 * 0.5f), 0.12f, 0.2f, 7, 3); });
        }
    }
}
