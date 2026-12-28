using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Highlands: Inverness on its river, and west of it Loch Ness between heather hills. A castle of your own on an
    /// island, the ruin on the shore, standing stones, the curved viaduct with the steam train, a whisky distillery, shaggy
    /// cows. What moves here, the train and whatever lives in the loch, is in LifeHighlands.cs.
    public class Inverness : EuroCity
    {
        public override string Id => "inverness"; public override string Name => "Inverness";
        public override string Language => "English"; public override string Hello => "Fàilte!"; public override string Thanks => "Tapadh leat!";
        public override Vector2 Origin => new Vector2(OX, OZ); const float OX = -10000, OZ = -18400;
        public override Rect Ground => Rect.MinMaxRect(-2000, -1000, 1000, 872);
        protected override Rect City => Rect.MinMaxRect(-320, -240, 320, 448);
        protected override float SX => 160; protected override float SZ => 272;
        protected override string Look => "highland"; protected override string Grand => "georgian stone";
        protected override (int, int) Floors(float x, float z) => z > 60 ? (3, 4) : (2, 3);
        protected override string Paving => "#77746E"; protected override string Grass => "#76864A"; protected override string Awning => "#24513A";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Birch; protected override Town.EuroPlant YardTree => Town.EuroPlant.Pine;
        protected override (Town.EuroPlant a, Town.EuroPlant b, Town.EuroPlant c) Bank => (Town.EuroPlant.Pine, Town.EuroPlant.Birch, Town.EuroPlant.Bush);
        protected override string TicketSign => "TICKETS"; protected override string CafeSign => "TEA & SCONES";
        protected override string[] Posters => new[] { "EDINBURGH", "LONDON", "SKYE", "LOCH NESS", "GLENFINNAN", "BEN NEVIS", "ORKNEY", "ABERDEEN" };
        protected override float WaterY(float x, float z) => Ness; public const float Ness = -2.4f;
        const float RivS = -56, RivN = -16, LochS = -200, LochN = 40, LochW = -1840, LochE = -560, IsleW = -1400, IsleE = -1320, IsleS = -120, IsleN = -40;
        /// The loch in the world, for whoever swims in it.
        public static Rect Loch => Rect.MinMaxRect(OX + LochW, OZ + LochS, OX + LochE, OZ + LochN);
        Material redS, rag, slate, rock, heather, harl;

        protected override string[] UpNames => new[] { "Tomnahurich Street", "Ardross Street", "Church Street", "Castle Street", "Academy Street", "Eastgate", "Millburn Road" };
        protected override string[] AcrossNames => new[] { "Culduthel Road", "Haugh Road", "Ness Bank", "Bank Street", "High Street", "Queensgate", "Strothers Lane", "Rose Street", "Longman Road" };

        // ---------- The glen ----------

        static float Soft(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        protected override float Land(float x, float z)
        {
            if (x > -110 && x < 0 && z > -150 && z < -70) { float dx = Mathf.Max(0, Mathf.Max(-78 - x, x + 32)), dz = Mathf.Max(0, Mathf.Max(-124 - z, z + 96)); return 8 * (1 - Soft(0, 18, Mathf.Sqrt(dx * dx + dz * dz))); }
            float n = 0.9f + 0.1f * Mathf.Sin(x * 0.011f + z * 0.004f) + 0.08f * Mathf.Sin(x * 0.027f - z * 0.013f + 1);
            if (z < -290) { float peak = Mathf.Exp(-((x + 1500) * (x + 1500) + (z + 860) * (z + 860)) / 52000f) * 130; return Soft(-290, -820, z) * (n * 205 + peak); }
            if (z < 130) return 0; float west = 1 - Soft(-470, -340, x), east = Soft(360, 480, x); return n * (west * 185 * Soft(130, 620, z) + east * 70 * Soft(200, 700, z));
        }
        protected override Material CityCover(float x, float z, float slope) => x < 0 && z < -70 ? grass : null;
        protected override Material Cover(float x, float z, float slope) => slope > 0.8f ? rock : Height(x, z) > 24 && Mathf.Sin(x * 0.031f + z * 0.012f) + Mathf.Cos(z * 0.037f - x * 0.01f) > 0.2f - Height(x, z) * 0.004f ? heather : grass;

        protected override void Plan()
        {
            redS = EuroTex.Stone("#A9685A"); rag = EuroTex.Stone("#8E8778", 0.9f); slate = Surf.Get("shingle", "#4A5058", 1) ?? M("#4A5058", 0.2f); rock = Surf.Get("rock", "#77736A") ?? EuroTex.Stone("#77736A", 2); heather = Surf.Get("grass", "#8E6E88", 1, true); harl = EuroTex.Stucco("#F0EDE4"); roof = slate; water = EuroTex.Water("#2E4A52");
            Up(-313, 14, -210, 9, -106, 14, -7, 9, 92, 14, 228, 14, 313, 14); Across(-233, 14, -150, 9, -67, 14, -5, 14, 66, 14, 151, 14, 248, 9, 344, 9, 441, 14);
            Wet(LochE, RivS, 1000, RivN); Wet(LochW, LochS, IsleW, LochN); Wet(IsleW, LochS, IsleE, IsleS); Wet(IsleW, IsleN, IsleE, LochN); Wet(IsleE, LochS, LochE, LochN);
            Take(-99, -145.5f, -11.5f, -74); Take(-205.5f, -145.5f, -113, -74);
            District("Loch Ness", LochW, LochS, LochE, LochN); District("Dunmore Castle", IsleW, IsleS, IsleE, IsleN); District("Drumnadrochit", -1100, LochN, -700, 180); District("Glenfinnan", -1300, -560, -800, LochS); District("Glen Morven", 360, -240, 640, -60); District("The Black Isle", 330, 80, 1000, 872); District("The Great Glen", -2000, -1000, -330, 872);
            Sight("Inverness Castle", -55, -69, 180); Sight("Cathedral", -160, -69, 180); Sight("River Ness", -262, -9, 180); Sight("High Street", -100, 66, 90); Sight("Dunmore Castle", -1360, 52, 180); Sight("Urquhart ruin", -900, 104, 180); Sight("Loch Ness", -700, 46, 220); Sight("Glenfinnan viaduct", -1130, -214, 160); Sight("Standing stones", -620, 98, -20); Sight("Glen Morven distillery", 460, -92, 180);
            Road("A82", Town.WayCountry, 7, true, -316, 66, -460, 62, -600, 70, -760, 98, -900, 120, -1040, 100, -1200, 64, -1360, 58, -1700, 66, -1994, 90); Road("B862", Town.WayCountry, 6, true, -316, -150, -440, -196, -560, -222, -840, -226, -1100, -224, -1500, -226, -1994, -230); Road("A9", Town.WayCountry, 8, true, 316, 66, 480, 72, 700, 60, 994, 66); Road("Distillery Road", Town.WayCountry, 6, true, 316, -67, 380, -76, 520, -78, 700, -90, 994, -110); Road("Castle Bridge", Town.WayStreet, 5, false, -1360, 58, -1360, 34);
            L.Map.Add((L.R(LochW, LochS, LochE, LochN), Shapes.Hex("#7FA9BC"), 3)); L.Map.Add((L.R(IsleW, IsleS, IsleE, IsleN), Shapes.Hex("#BFD3A2"), 4)); Paint("#D6CDB8", 400, -190, 560, -100); Paint("#C4B6C4", -2000, -1000, 1000, -420, 0); Paint("#C4CDA8", -2000, 200, -400, 872, 0);
        }

        protected override IEnumerator Sights()
        {
            const string hex = "#9A8F7E"; River(LochE, 1000, RivS, RivN, Ness, new List<Rect> { Bridge(null, -313, 14, RivS, RivN, Ness, 3, hex), Bridge("Greig Street Bridge", -210, 9, RivS, RivN, Ness, 2, "#C9C4B8"), Bridge("Ness Bridge", -106, 14, RivS, RivN, Ness, 3, hex), Bridge(null, -7, 9, RivS, RivN, Ness, 3, hex), Bridge(null, 92, 14, RivS, RivN, Ness, 3, hex), Bridge(null, 228, 14, RivS, RivN, Ness, 3, hex), Bridge(null, 313, 14, RivS, RivN, Ness, 3, hex) }, true); yield return null;
            Suspension(); yield return null; yield return Shores(); Red(); yield return null; Twin(); yield return null; Mine(); yield return null; Ruin(); yield return null; Stones(); yield return null; Viaduct(); yield return null; Distillery(); yield return null; yield return Wild();
        }

        protected override Material HallWall => EuroTex.Stone("#B8A58A"); protected override float HallHigh => 13;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            var s = At(x0, z, 0); float wide = x1 - x0; int n = 11; float bay = wide / n; for (int i = 0; i < n; i++) { float u = (i + 0.5f) * bay; Opening(k, s, u, 7.4f, 3, 4, false, pale, dark); s.Box(k, pale, u - bay / 2 - 0.4f, u - bay / 2 + 0.4f, 0, H, -0.4f, 0); } Town.EuroLedge(k, pale, s.W(0, 6.4f, 0), s.W(wide, 6.4f, 0), 0.6f, 0.5f); Town.EuroLedge(k, pale, s.W(0, H, 0), s.W(wide, H, 0), 0.9f, 0.7f); Letters(P(SX, 6.8f, z - 0.75f), 180, "INVERNESS · INBHIR NIS", "#23262B", 20, 0.9f); foreach (float u in new[] { 14f, wide - 14 }) Town.EuroPediment(k, pale, slate, s.W(u - 8, H + 0.8f, -0.4f), s.W(u + 8, H + 0.8f, -0.4f), 4, 3);
        }

        // ---------- The town ----------

        /// The white iron towers and cables of the footbridge on the second street.
        void Suspension()
        {
            var w = M("#E6E9EA", 0.5f); var k = K(-210, -36); foreach (float z in new[] { RivS + 1, RivN - 1 }) { foreach (int e in new[] { -1, 1 }) { B(k, w, -210 + e * 4.9f - 0.35f, -210 + e * 4.9f + 0.35f, -2, 8, z - 0.35f, z + 0.35f); Pyr(k, w, P(-210 + e * 4.9f, 8, z), 0.6f, 1.4f, 0.05f); } B(k, w, -215, -205, 6.6f, 7.2f, z - 0.2f, z + 0.2f); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 16; i++) { float a = i / 16f, b = (i + 1) / 16f; Vector3 C(float t) => P(-210 + e * 4.9f, 1.6f + 6 * (2 * t - 1) * (2 * t - 1), Mathf.Lerp(RivS + 1, RivN - 1, t)); k.Tube(w, C(a), C(b), 0.09f, 6, false); var h = C(b); k.Tube(w, h, new Vector3(h.x, 0.1f, h.z), 0.025f, 4, false); }
        }

        /// The pink castle on its mound, two towers and a statue looking down the glen.
        void Red()
        {
            float y = 8; var k = K(-55, -110); void Bx(float x0, float x1, float h, float z0, float z1) { B(k, redS, x0, x1, y - 1, y + h, z0, z1); Solid(x0, z0, x1, z1); foreach (var (at, yaw, len) in new[] { (P(x0, y, z0), 0f, x1 - x0), (P(x1, y, z0), -90f, z1 - z0), (P(x1, y, z1), 180f, x1 - x0), (P(x0, y, z1), 90f, z1 - z0) }) { var s = new Site(L, at, yaw); int n = Mathf.Max(1, Mathf.RoundToInt(len / 4.4f)); for (int i = 0; i < n; i++) for (float w = 1.2f; w < h - 3; w += 4) Opening(k, s, (i + 0.5f) * len / n, w, 1.3f, 2.6f, false, pale, dark, 0.2f); s.Box(k, pale, 0, len, h - 1.2f, h - 0.8f, -0.4f, 0); Merlons(k, redS, s.W(0, h, 0.3f), s.W(len, h, 0.3f), false, 1, 1.2f); } }
            Bx(-70, -42, 11, -120, -106); foreach (var (x, z, r, h) in new[] { (-71f, -106f, 4f, 17f), (-41f, -106f, 4.6f, 21f), (-71f, -120f, 3.4f, 14f), (-41f, -120f, 3.4f, 14f) }) { k.Cyl(redS, P(x, y - 1, z), r, h + 1, 24, false); k.Cyl(pale, P(x, y + h - 1, z), r + 0.5f, 1, 24); k.Cyl(redS, P(x, y + h, z), r + 0.4f, 0.8f, 24, true); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; k.Box(redS, P(x + Mathf.Cos(a) * r, y + h + 1.3f, z + Mathf.Sin(a) * r), new Vector3(0.7f, 1.4f, 1.3f), -a * Mathf.Rad2Deg); k.Box(dark, P(x + Mathf.Cos(a) * (r + 0.02f), y + 3 + i % 3 * 4.4f, z + Mathf.Sin(a) * (r + 0.02f)), new Vector3(0.1f, 2, 0.8f), -a * Mathf.Rad2Deg); } Solid(x - r * 0.8f, z - r * 0.8f, x + r * 0.8f, z + r * 0.8f); }
            { var s = At(-55, -106, 180); Opening(k, s, 0, 0, 2.4f, 4, true, pale, wood, 0.6f); } var top = High(-69, -119, -43, -107, y + 11.05f, 1.2f); Ladder(-55, -120.1f, 180, 11.05f, top, 2, y); { var f = P(-55, 8, -100); k.Block(pale, f, new Vector3(1.8f, 2.4f, 1.8f)); Town.EuroStatue(k, M("#4E6A5E", 0.5f), f + Vector3.up * 2.4f, 2.6f, 0, 1); Solid(-56, -101, -54, -99); } Benches(-68, -98, -42, -98, 3, 0); foreach (var (x, z) in new[] { (-92f, -80f), (-92f, -140f), (-18f, -80f), (-18f, -140f), (-92f, -110f), (-18f, -110f) }) Trees(Town.EuroPlant.Birch, 8, x, z); Stroll(-66, -101, -44, -101);
        }

        /// The cathedral by the water: two square towers without the spires they were promised.
        void Twin()
        {
            K(-160, -110).Ground(lawn, L.R(-205.5f, -145.5f, -113, -74), 0.012f, 0.1f); K(-160, -84).Ground(slabs, L.R(-172, -92, -148, -74), 0.02f, 0.5f); var k = K(-160, -110); var s = At(-160, -92, 180); s.Box(k, redS, -6, 6, 0, 16, 0, 1); for (int g = 0; g < 7; g++) s.Box(k, redS, -6 + g * 0.85f, 6 - g * 0.85f, 16 + g * 0.8f, 16.9f + g * 0.8f, -0.1f, 1); Nave(k, s, redS, pale, 10, 6, 8, 15, 1, 48, true, 8); foreach (int e in new[] { -1, 1 }) Belfry(k, s.In(e * 9.6f, 0, 2.6f), redS, pale, 3.6f, 26, 5, true, false); Opening(k, s, 0, 0.1f, 3, 5.4f, true, pale, wood, 0.8f); Rose(k, s, 0, 11, 2.4f, pale, glass); Trees(Town.EuroPlant.Linden, 9, -198, -80, -198, -100, -198, -124, -120, -80, -120, -100, -120, -124); Benches(-184, -80, -176, -80, 2, 180); Lamps(-172, -77, -148, -77, 2); Stroll(-174, -78, -146, -78);
        }

        // ---------- The loch ----------

        IEnumerator Shores()
        {
            foreach (var r in new[] { Rect.MinMaxRect(LochW, LochS, IsleW, LochN), Rect.MinMaxRect(IsleW, LochS, IsleE, IsleS), Rect.MinMaxRect(IsleW, IsleN, IsleE, LochN), Rect.MinMaxRect(IsleE, LochS, LochE, LochN) }) Sea(r, Ness); yield return null; var d = new System.Random(33); int n = 0;
            void Edge(float x0, float z0, float x1, float z1) { float len = Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0); bool along = Mathf.Abs(x1 - x0) > 1; for (float s = 0; s < len; s += 40) { float a = s / len, b = Mathf.Min(1, (s + 40) / len); float xa = Mathf.Lerp(x0, x1, a), xb = Mathf.Lerp(x0, x1, b), za = Mathf.Lerp(z0, z1, a), zb = Mathf.Lerp(z0, z1, b); var k = K((xa + xb) / 2, (za + zb) / 2); if (along) B(k, rock, Mathf.Min(xa, xb), Mathf.Max(xa, xb), Ness - 1, 0.03f, za - 0.7f, za + 0.7f); else B(k, rock, xa - 0.7f, xa + 0.7f, Ness - 1, 0.03f, Mathf.Min(za, zb), Mathf.Max(za, zb)); }
                for (float s = 2; s < len; s += 3.4f) { float t = s / len, x = Mathf.Lerp(x0, x1, t) + (along ? 0 : (float)d.NextDouble() * 5 - 2.5f), z = Mathf.Lerp(z0, z1, t) + (along ? (float)d.NextDouble() * 5 - 2.5f : 0), r = 0.6f + (float)d.NextDouble() * 1.6f; if (Mathf.Abs(x + 1360) < 7 && z > -44) continue; bool dry = !IsWet(Rect.MinMaxRect(x - 0.1f, z - 0.1f, x + 0.1f, z + 0.1f)); K(x, z).Dome(rock, P(x, (dry ? 0 : Ness) - r * 0.3f, z), r, r * (0.7f + (float)d.NextDouble() * 0.5f), 7, 3); if (dry && r > 1.2f) Solid(x - r * 0.6f, z - r * 0.6f, x + r * 0.6f, z + r * 0.6f); } }
            foreach (var (x0, z0, x1, z1) in new[] { (LochW, LochN, LochE, LochN), (LochW, LochS, LochE, LochS), (LochW, LochS, LochW, LochN), (LochE, LochS, LochE, RivS), (LochE, RivN, LochE, LochN), (IsleW, IsleS, IsleE, IsleS), (IsleW, IsleN, IsleE, IsleN), (IsleW, IsleS, IsleW, IsleN), (IsleE, IsleS, IsleE, IsleN) }) { Edge(x0, z0, x1, z1); if (++n % 2 == 0) yield return null; }
            // Reeds, jetties, rowing boats, a sightseeing boat, the monster hunter's van with his camera on a tripod.
            for (int i = 0; i < 60; i++) { float x = -1800 + (float)d.NextDouble() * 1200, z = i % 2 == 0 ? LochN - 3 : LochS + 3; if (Mathf.Abs(x + 1360) < 60) continue; int q = i; Town.EuroThing(L, P(x, Ness, z), 2, 2.2f, (k, p) => { for (int j = 0; j < 16; j++) { float a = j * 2.4f, r = 0.2f + j * 0.1f; k.Tube(M(j % 3 == 0 ? "#8C9A50" : "#6F7F3E"), p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), p + new Vector3(Mathf.Cos(a) * r * 1.2f + 0.1f, 1.3f + (q + j) % 4 * 0.2f, Mathf.Sin(a) * r * 1.2f), 0.02f, 4, false, 0.005f); } }); }
            foreach (float x in new[] { -680f, -1180f }) { Pier("Jetty", P(x, 0.1f, LochN + 1), P(x, 0.1f, LochN - 22), 1.5f); var k = K(x, LochN - 10); for (float z = LochN - 22; z < LochN + 1; z += 0.5f) k.Box(wood, P(x, 0.04f, z), new Vector3(3, 0.1f, 0.42f), 0, 1, true, true); for (float z = LochN - 21; z < LochN; z += 5) foreach (int e in new[] { -1, 1 }) k.Cyl(wood, P(x + e * 1.5f, Ness - 1, z), 0.13f, 4.4f, 8); foreach (int e in new[] { -1, 1 }) { string hex = e > 0 ? "#B8342B" : "#1F4E8C"; Town.EuroThing(L, P(x + e * 4, Ness + 0.1f, LochN - 14), 3, 2, (kk, p) => Town.EuroRowboat(kk, p, e * 8, hex)); } }
            Ship(P(-780, Ness, LochN - 30), 90, "#1B2F4A", "#E9E4D8", 24); { float x = -720, z = 54; var k = K(x, z); var van = M("#2F8F7A", 0.5f); B(k, van, x - 1, x + 1, 0.4f, 2.2f, z - 2.4f, z + 1.6f); B(k, van, x - 0.95f, x + 0.95f, 0.4f, 1.3f, z + 1.6f, z + 2.5f); B(k, Town.Fit.HouseGlass, x - 0.9f, x + 0.9f, 1.3f, 2, z + 1.58f, z + 1.7f); foreach (int e in new[] { -1, 1 }) foreach (float w in new[] { -1.5f, 1.6f }) k.Tube(dark, P(x + e * 0.85f, 0.4f, z + w), P(x + e * 1.05f, 0.4f, z + w), 0.4f, 14); Solid(x - 1.1f, z - 2.5f, x + 1.1f, z + 2.6f); Letters(P(x + 1.05f, 1.7f, z - 0.4f), 90, "NESSIE HUNTER", "#F6EBD2", 3.4f, 0.4f); for (int i = 0; i < 3; i++) { float a = i * 2.1f; k.Tube(iron, P(x + 3, 1.4f, z - 6), P(x + 3 + Mathf.Cos(a) * 0.6f, 0, z - 6 + Mathf.Sin(a) * 0.6f), 0.025f, 5); } k.Tube(dark, P(x + 3, 1.5f, z - 6.5f), P(x + 3, 1.5f, z - 5.8f), 0.12f, 10); Someone(x + 3, 0, z - 5, 180); Solid(x + 2.5f, z - 6.6f, x + 3.5f, z - 5.4f); } yield return null;
        }

        /// The castle you can buy: a tower house with round corner turrets on an island, a wall round it, a bridge to the shore.
        void Mine()
        {
            const float x0 = -1376, x1 = -1344, z0 = -98, z1 = -78; K(-1360, -80).Ground(lawn, L.R(IsleW + 1, IsleS + 1, IsleE - 1, IsleN - 1), 0.02f, 0.1f); K(-1360, -60).Ground(cobble, L.R(-1366, z1, -1354, IsleN), 0.032f, 0.5f); Bridge(null, -1360, 7, IsleN, LochN, Ness, 4, "#8E8778"); House(x0, z0, x1, z1, "old edinburgh", 5, 9101, 15, 0, false);
            var k = K(-1360, -88); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { var c = P(-1360 + a * 16, 0, -88 + b * 10); bool big = a > 0 && b > 0; float r = big ? 5 : 3, h = big ? 27 : 20; k.Cyl(rag, c, r, h, 22, false); k.Cyl(rag, c + Vector3.up * (h - 1), r + 0.5f, 1.2f, 22); for (int i = 0; i < 12; i++) { float t = i * Mathf.PI / 6; k.Box(rag, c + new Vector3(Mathf.Cos(t) * (r + 0.1f), h + 0.9f, Mathf.Sin(t) * (r + 0.1f)), new Vector3(0.6f, 1.4f, r * 0.3f), -t * Mathf.Rad2Deg); if (i % 3 == 0) for (float y = 4; y < h - 4; y += 6) k.Box(dark, c + new Vector3(Mathf.Cos(t) * (r + 0.02f), y, Mathf.Sin(t) * (r + 0.02f)), new Vector3(0.1f, 1.8f, 0.5f), -t * Mathf.Rad2Deg); } k.Cyl(slate, c + Vector3.up * (h + 0.1f), r * 0.78f, r * 2, 22, false, 0.5f, 0.05f); k.Tube(gold, c + Vector3.up * (h + r * 2), c + Vector3.up * (h + r * 2 + 1.4f), 0.05f, 6); float lx = c.x - OX, lz = c.z - OZ; Solid(lx - r * 0.85f, lz - r * 0.85f, lx + r * 0.85f, lz + r * 0.85f); }
            Curtain(rag, slate, IsleW + 4, IsleN - 5, IsleE - 4, IsleN - 5, 5.4f, 1.8f, 6, false); Curtain(rag, slate, IsleW + 4, IsleS + 4, IsleE - 4, IsleS + 4, 5.4f, 1.8f, 0, false); Curtain(rag, slate, IsleW + 4, IsleS + 4, IsleW + 4, IsleN - 5, 5.4f, 1.8f, 0, false); Curtain(rag, slate, IsleE - 4, IsleS + 4, IsleE - 4, IsleN - 5, 5.4f, 1.8f, 0, false); foreach (float x in new[] { IsleW + 5, IsleE - 5 }) foreach (float z in new[] { IsleS + 5, IsleN - 6 }) Tower(rag, slate, x, z, 3, 10, 16);
            Fountain(-1386, -60, 2.6f, 0); Trees(Town.EuroPlant.Pine, 11, -1390, -106, -1330, -106); Trees(Town.EuroPlant.Birch, 7, -1332, -58); Benches(-1336, -66, -1336, -58, 2, -90); Lamps(-1366, -70, -1366, -50, 2); Lamps(-1354, -70, -1354, -50, 2);
            { var c = K(-1349, -54); c.Tube(dark, P(-1349, 0.8f, -53), P(-1349, 1.1f, -50.6f), 0.2f, 12, true, 0.14f); foreach (int e in new[] { -1, 1 }) c.Tube(wood, P(-1349 + e * 0.4f, 0.5f, -52.6f), P(-1349 + e * 0.52f, 0.5f, -52.6f), 0.5f, 14); Solid(-1349.7f, -53.4f, -1348.3f, -50.6f); }
        }

        /// The ruin on the shore: one broken tower and walls worn down to teeth, with a catapult in front.
        void Ruin()
        {
            var k = K(-900, 74); void Wall(float x0, float z0, float x1, float z1, float high, int seed) { bool along = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = along ? x1 - x0 : z1 - z0; int n = Mathf.Max(2, Mathf.RoundToInt(len / 2.4f)); for (int i = 0; i < n; i++) { float a = i * len / n, b = (i + 1) * len / n, h = high * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(seed + i * 1.7f))); if (h < high * 0.5f && i % 4 == 2) h = 0.8f; if (along) B(k, rag, x0 + a, x0 + b, -0.4f, h, z0 - 0.8f, z0 + 0.8f); else B(k, rag, x0 - 0.8f, x0 + 0.8f, -0.4f, h, z0 + a, z0 + b); } if (along) Solid(x0, z0 - 0.8f, x1, z0 + 0.8f); else Solid(x0 - 0.8f, z0, x0 + 0.8f, z1); }
            Wall(-932, 50, -880, 50, 5, 1); Wall(-932, 50, -932, 92, 6, 2); Wall(-932, 92, -912, 92, 7, 3); Wall(-900, 92, -872, 92, 5, 4); Wall(-872, 68, -872, 92, 4, 5); Wall(-912, 70, -890, 70, 3, 6); // the tower: three sides stand, the fourth fell into the loch
            B(k, rag, -882, -868, -0.4f, 17, 48, 49.6f); B(k, rag, -883.6f, -882, -0.4f, 19, 48, 62); B(k, rag, -882, -874, -0.4f, 14, 60.4f, 62); B(k, rag, -869.6f, -868, -0.4f, 9, 49.6f, 55); Solid(-884, 48, -868, 49.6f); Solid(-884, 48, -882, 62); Solid(-882, 60.4f, -874, 62); Solid(-869.6f, 49.6f, -868, 55); for (int f = 0; f < 3; f++) B(k, wood, -882, -876, 4.6f + f * 4.4f, 4.8f + f * 4.4f, 57 - f, 60.4f); { var s = At(-883.6f, 55, 90); foreach (float y in new[] { 3f, 7.6f, 12 }) Opening(k, s, 0, y, 1, 2, true, rag, dark, 0.2f); } var deck = High(-881.8f, 56, -876.2f, 60.2f, 9.25f, 0.6f); Ladder(-878, 62.1f, 0, 9.25f, deck, 3);
            foreach (int e in new[] { -1, 1 }) { k.Cyl(rag, P(-906 + e * 6, 0, 92), 3, e > 0 ? 8 : 6, 16); Solid(-906 + e * 6 - 2.4f, 89.6f, -906 + e * 6 + 2.4f, 94.4f); } var dd = new System.Random(5); for (int i = 0; i < 40; i++) { float x = -934 + (float)dd.NextDouble() * 70, z = 48 + (float)dd.NextDouble() * 50, r = 0.3f + (float)dd.NextDouble() * 0.7f; k.Box(rag, P(x, r * 0.2f, z), new Vector3(r * 1.5f, r, r), Quaternion.Euler(dd.Next(30), dd.Next(360), 0), Vector2.one, true, true); }
            { float x = -944, z = 78; foreach (int e in new[] { -1, 1 }) { k.Tube(wood, P(x + e * 1.4f, 0.4f, z - 4), P(x + e * 1.4f, 0.4f, z + 4), 0.22f, 7); k.Tube(wood, P(x + e * 1.4f, 0.4f, z - 2.6f), P(x + e * 1.2f, 5.6f, z), 0.2f, 7); k.Tube(wood, P(x + e * 1.4f, 0.4f, z + 2.6f), P(x + e * 1.2f, 5.6f, z), 0.2f, 7); foreach (float w in new[] { -3f, 3 }) k.Tube(wood, P(x + e * 1.6f, 0.7f, z + w), P(x + e * 1.8f, 0.7f, z + w), 0.7f, 14); } k.Tube(iron, P(x - 1.5f, 5.6f, z), P(x + 1.5f, 5.6f, z), 0.12f, 7); k.Tube(wood, P(x, 3.4f, z + 2.4f), P(x, 11, z - 5.6f), 0.2f, 8, true, 0.12f); k.Box(EuroTex.Stone("#77736A"), P(x, 2.6f, z + 2.6f), new Vector3(1.6f, 1.8f, 1.4f), 0, 0.5f, true, true); Solid(x - 2, z - 4.2f, x + 2, z + 4.2f); }
            Stroll(-926, 78, -878, 78); Benches(-926, 108, -880, 108, 3, 180); Someone(-896, 0, 80, 200); Someone(-890, 0, 84, 180);
        }

        /// A ring of standing stones and a cairn with a way in. Go at midnight.
        void Stones()
        {
            const float cx = -620, cz = 116; var k = K(cx, cz); for (int i = 0; i < 13; i++) { float a = i * 2 * Mathf.PI / 13, x = cx + Mathf.Cos(a) * 15, z = cz + Mathf.Sin(a) * 15, h = 2.2f + i * 7 % 5 * 0.5f; k.Box(rock, P(x, h * 0.45f, z), new Vector3(0.7f, h * 1.1f, 1.3f), Quaternion.Euler(i * 5 % 9 - 4, -a * Mathf.Rad2Deg, i * 7 % 9 - 4), Vector2.one * 0.5f, true, true); k.Box(rock, P(x, h * 0.98f, z), new Vector3(0.5f, 0.5f, 0.8f), Quaternion.Euler(20, -a * Mathf.Rad2Deg, 14), Vector2.one * 0.5f, true, true); Solid(x - 0.6f, z - 0.6f, x + 0.6f, z + 0.6f); }
            var d = new System.Random(9); for (int i = 0; i < 200; i++) { float a = (float)d.NextDouble() * 6.283f, r = 3.4f + (float)d.NextDouble() * 3.4f, h = 1.7f * (1 - Mathf.Abs(r - 5) / 2.2f); if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, -90)) < 13) continue; k.Dome(rock, P(cx + Mathf.Cos(a) * r, Mathf.Max(0, h) * (float)d.NextDouble(), cz + Mathf.Sin(a) * r), 0.5f, 0.5f, 6, 2); } for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; if (i == 9) continue; float x = cx + Mathf.Cos(a) * 5, z = cz + Mathf.Sin(a) * 5; Solid(x - 1.3f, z - 1.3f, x + 1.3f, z + 1.3f); } foreach (int e in new[] { -1, 1 }) Trees(Town.EuroPlant.Pine, 13, cx + e * 24, cz + 8, cx + e * 27, cz - 8);
        }

        // ---------- The line to the isles ----------

        public const float ViaY = 18, ViaX = -1050, ViaHalf = 262;
        /// Where the steam train's line runs: a bow over the end of the loch, out of one hillside and into the other. World.
        public static Vector3 Via(float x) { float t = (x - ViaX) / 220; return new Vector3(OX + x, ViaY + 0.5f, OZ - 252 - 172 * t * t); }
        void Viaduct()
        {
            var con = EuroTex.Stone("#B4AFA4", 0.8f); const int n = 21; const float from = ViaX - 190, step = 380f / n; for (int i = 0; i <= n; i++)
            {
                float x = from + i * step; var p = Via(x); float lz = p.z - OZ, g = Height(x, lz); var ahead = Via(x + 1) - p; float yaw = -Mathf.Atan2(ahead.z, ahead.x) * Mathf.Rad2Deg; var k = K(x, lz); if (g < ViaY - 2) { k.Box(con, P(x, (g - 1 + ViaY - 1) / 2, lz), new Vector3(2.2f, ViaY - g, 5), yaw, 0.4f); Solid(x - 1.6f, lz - 2.6f, x + 1.6f, lz + 2.6f); } if (i == n) break;
                var q = Via(x + step); Vector3 side = Vector3.Cross(Vector3.up, (q - p).normalized) * 2.9f, dn = Vector3.up * -0.5f; float len = (new Vector3(q.x, 0, q.z) - new Vector3(p.x, 0, p.z)).magnitude; Town.EuroArches(k, con, new Vector3(p.x, ViaY - 9.6f, p.z) + side, new Vector3(q.x, ViaY - 9.6f, q.z) + side, 9.6f, 1, 0.9f, 1, 1, 5.8f, null, con, true); k.Box(con, (p + q) / 2 + dn, new Vector3(5.9f, 0.5f, len + 0.3f), Quaternion.LookRotation(q - p), Vector2.one * 0.4f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(con, (p + q) / 2 + side * e + Vector3.up * 0.35f, new Vector3(0.3f, 1.3f, len + 0.3f), Quaternion.LookRotation(q - p), Vector2.one * 0.4f, true, true); k.Box(steel, (p + q) / 2 + side * e * 0.25f + Vector3.up * 0.05f, new Vector3(0.09f, 0.16f, len), Quaternion.LookRotation(q - p), Vector2.one, true, true); } for (int j = 0; j < 14; j++) k.Box(wood, Vector3.Lerp(p, q, j / 14f) - Vector3.up * 0.1f, new Vector3(2.4f, 0.12f, 0.3f), Quaternion.LookRotation(q - p), Vector2.one, true, true);
            }
            // The ends: the line goes on into a cutting and a stone portal in the hillside.
            foreach (int e in new[] { -1, 1 }) for (float d = 190; d < ViaHalf - 8; d += 6) { Vector3 p = Via(ViaX + e * d), q = Via(ViaX + e * (d + 6)); float g = Height(p.x - OX, p.z - OZ); var k = K(p.x - OX, p.z - OZ); var r = Quaternion.LookRotation(q - p); float len = (q - p).magnitude + 0.2f; k.Box(con, (p + q) / 2 + Vector3.down * 1.4f, new Vector3(6, 2.4f, len), r, Vector2.one * 0.4f, true, true); if (g > ViaY + 7) { k.Box(con, p + Vector3.up * 6.2f, new Vector3(9, 3, 1.6f), r, Vector2.one * 0.4f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(con, p + r * new Vector3(s * 3.6f, 2, 0), new Vector3(1.8f, 6, 1.6f), r, Vector2.one * 0.4f, true, true); k.Box(dark, p + Vector3.up * 2, new Vector3(5.6f, 5.6f, 0.3f), r, Vector2.one, true, true); break; } }
        }

        /// The steam engine, its tender and a maroon coach, each standing on the middle of its own length.
        public static Transform SteamCar(Transform parent, int kind)
        {
            var go = new GameObject(kind == 0 ? "Engine" : kind == 1 ? "Tender" : "Coach"); go.transform.SetParent(parent, false); var k = new Kit(); var black = M("#1B1D20", 0.6f); var rust = M("#5A3A2C", 0.3f); var redB = M("#A3262C", 0.5f); var maroon = M("#5E1F26", 0.6f); var cream = M("#E9DFC4", 0.4f); void Bx(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.identity, Vector2.one, true, true); void Wheels(float r, params float[] zs) { foreach (float z in zs) foreach (int e in new[] { -1, 1 }) { k.Tube(redB, new Vector3(e * 0.66f, r, z), new Vector3(e * 0.8f, r, z), r, 20); k.Tube(black, new Vector3(e * 0.8f, r, z), new Vector3(e * 0.84f, r, z), r * 0.3f, 10); } }
            if (kind == 0)
            {
                k.Tube(black, new Vector3(0, 2.35f, -1.4f), new Vector3(0, 2.35f, 4.7f), 0.82f, 22); k.Tube(rust, new Vector3(0, 2.35f, 4.7f), new Vector3(0, 2.35f, 4.86f), 0.78f, 22); k.Dome(black, new Vector3(0, 3.1f, 1.2f), 0.36f, 0.42f, 14, 4); k.Cyl(black, new Vector3(0, 3.1f, 4), 0.3f, 0.86f, 16, true, 0.5f, 0.36f); k.Cyl(M("#C9762E", 0.7f), new Vector3(0, 3.9f, 4), 0.4f, 0.1f, 16); Bx(black, 0, 1.4f, 1, 2.5f, 0.16f, 9.4f); Bx(redB, 0, 1.05f, 5.75f, 2.5f, 0.5f, 0.16f); foreach (int e in new[] { -1, 1 }) { k.Tube(black, new Vector3(e * 0.8f, 1.1f, 5.8f), new Vector3(e * 0.8f, 1.1f, 6.2f), 0.2f, 12); k.Tube(steel2, new Vector3(e * 0.9f, 0.7f, -2.2f), new Vector3(e * 0.9f, 0.9f, 3.6f), 0.06f, 7); k.Tube(black, new Vector3(e * 1, 0.9f, 3.4f), new Vector3(e * 1, 0.9f, 4.6f), 0.32f, 14); Bx(black, e * 1.2f, 2.4f, -2.8f, 0.08f, 1.9f, 2.2f); Bx(cream, e * 1.25f, 2.1f, -2.8f, 0.02f, 0.5f, 1.4f); } Bx(black, 0, 3.6f, -2.8f, 2.7f, 0.16f, 2.9f); Bx(black, 0, 2.4f, -1.7f, 2.4f, 1.9f, 0.1f); foreach (int e in new[] { -1, 1 }) Bx(Shapes.Glow(Shapes.Hex("#FFE9C4")), e * 0.7f, 1.6f, 5.86f, 0.24f, 0.24f, 0.1f); Wheels(0.78f, -2.2f, -0.2f, 1.8f); Wheels(0.42f, 3.4f, 4.6f);
            }
            else if (kind == 1) { Bx(black, 0, 1.2f, 0, 2.4f, 0.2f, 6); Bx(black, 0, 2.2f, 0, 2.4f, 1.8f, 5.8f); Bx(cream, 1.22f, 2.2f, 0, 0.02f, 0.5f, 2.6f); Bx(cream, -1.22f, 2.2f, 0, 0.02f, 0.5f, 2.6f); for (int i = 0; i < 26; i++) k.Dome(M("#121315", 0.5f), new Vector3((i % 5 - 2) * 0.42f, 3.05f, (i / 5 - 2.4f) * 0.9f), 0.4f, 0.36f, 6, 2); Wheels(0.55f, -2, 0, 2); }
            else { Bx(black, 0, 0.95f, 0, 2.6f, 0.3f, 17.4f); Bx(maroon, 0, 1.75f, 0, 2.8f, 1.4f, 17.6f); Bx(cream, 0, 2.52f, 0, 2.82f, 0.12f, 17.6f); Bx(Town.Fit.HouseGlass, 0, 3, 0, 2.7f, 0.86f, 17.3f); for (int i = 0; i <= 9; i++) foreach (int e in new[] { -1, 1 }) Bx(maroon, e * 1.38f, 3, -8.6f + i * 1.911f, 0.08f, 0.9f, 0.4f); foreach (int e in new[] { -1, 1 }) Bx(maroon, 0, 2.6f, e * 8.76f, 2.8f, 2.6f, 0.1f); Bx(maroon, 0, 3.52f, 0, 2.84f, 0.2f, 17.6f); k.Box(M("#4A4D52", 0.4f), new Vector3(0, 3.76f, 0), new Vector3(2.4f, 0.3f, 17.6f), Quaternion.identity, Vector2.one, true, true); Bx(M("#4A4D52", 0.4f), 0, 3.94f, 0, 1.5f, 0.12f, 17.5f); Wheels(0.46f, -6.8f, -4.8f, 4.8f, 6.8f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) Bx(warm2, e * 0.5f, 3.4f, -7.4f + i * 2.1f, 0.3f, 0.05f, 0.6f); }
            k.Build(go.transform, "Train", true, true); return go.transform;
        }
        static Material steel2 => M("#C7CCD3", 0.7f); static Material warm2 => Shapes.Glow(Shapes.Hex("#FFE9C4"));

        /// Three humps, a long neck, a small head. The water line is y = 0.
        public static Transform Monster(Transform parent)
        {
            var go = new GameObject("Nessie"); go.transform.SetParent(parent, false); var k = new Kit(); var skin = M("#3A4A40", 0.75f); var belly = M("#6E7A62", 0.6f); foreach (var (z, r, h) in new[] { (0f, 1.7f, 1.5f), (-3.6f, 1.4f, 1.1f), (-6.6f, 1f, 0.7f) }) for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 A(float t) => new Vector3(0, Mathf.Sin(t) * h - 0.3f, z - Mathf.Cos(t) * r); k.Tube(skin, A(a), A(b), 0.62f * h, 12, true, 0.62f * h); }
            Vector3 N(float t) => new Vector3(0, -0.4f + 4.2f * Mathf.Sin(t * 1.75f), 1.4f + t * 2.2f - 0.8f * Mathf.Sin(t * 3.1f)); for (int i = 0; i < 12; i++) { float a = i / 12f, b = (i + 1) / 12f; k.Tube(skin, N(a), N(b), Mathf.Lerp(0.62f, 0.27f, a), 12, true, Mathf.Lerp(0.62f, 0.27f, b)); } var hd = N(1); k.Tube(skin, hd + new Vector3(0, 0.05f, -0.2f), hd + new Vector3(0, 0.02f, 0.75f), 0.34f, 12, true, 0.2f); k.Tube(belly, hd + new Vector3(0, -0.1f, 0.1f), hd + new Vector3(0, -0.1f, 0.78f), 0.24f, 10, true, 0.16f); foreach (int e in new[] { -1, 1 }) { k.Dome(M("#F2C230", 0.8f), hd + new Vector3(e * 0.24f, 0.16f, 0.3f), 0.08f, 0.09f, 8, 3); k.Tube(skin, hd + new Vector3(e * 0.14f, 0.28f, 0), hd + new Vector3(e * 0.18f, 0.6f, -0.08f), 0.05f, 6, true, 0.08f); } k.Tube(skin, new Vector3(0, -0.2f, -8.4f), new Vector3(0, 0.9f, -9.4f), 0.24f, 8, true, 0.05f);
            foreach (float z in new[] { 1.8f, -0.2f, -3.6f, -6.6f }) k.Ring(M("#B9CDD0", 0.5f), new Vector3(0, 0.04f, z), 1.6f, 0.03f, 22); k.Build(go.transform, "Nessie", true, true); return go.transform;
        }

        // ---------- East of the town ----------

        /// Whitewashed warehouses, the kiln with its pagoda roof, copper stills behind glass, barrels in a pyramid.
        void Distillery()
        {
            K(480, -145).Ground(gravel, L.R(404, -196, 560, -84), 0.012f, 0.3f); House(420, -140, 452, -122, "highland", 2, 9201, 15, 0, false); var k = K(490, -140); foreach (var (x0, z0, x1, z1) in new[] { (410f, -190f, 442f, -168f), (446f, -190f, 478f, -168f), (482f, -190f, 514f, -168f) }) { B(k, harl, x0, x1, 0, 6, z0, z1); Solid(x0, z0, x1, z1); k.Gable(slate, harl, P((x0 + x1) / 2, 6, (z0 + z1) / 2), z1 - z0, x1 - x0, 6, 90, 0.4f, 0.5f); var s = At((x0 + x1) / 2, z1, 180); Opening(k, s, 0, 0.1f, 4, 4, false, M("#1F2A38"), wood, 0.2f); Letters(s.W(0, 6.6f, -0.1f), 0, "GLEN MORVEN", "#1C1D22", 14, 1.7f); }
            { var s = At(486, -122, 180); s.Box(k, harl, -8, 8, 0, 9, 0, 16); s.Solid(-8, 8, 0, 16); Pyr(k, slate, s.W(0, 9, 8), 8.4f, 8, 2.4f); B(k, harl, 483.8f, 488.2f, 17, 19.4f, -132.2f, -127.8f); Pyr(k, slate, s.W(0, 19.2f, 8), 3.4f, 3, 0.7f); k.Cyl(slate, s.W(0, 22.2f, 8), 0.7f, 2, 4, false, 0.5f, 0.05f); foreach (float u in new[] { -4f, 0, 4 }) Opening(k, s, u, 1, 1.6f, 3, false, M("#1F2A38"), dark, 0.2f); }
            // The still house: a wall of glass with two pairs of copper stills inside.
            { float x0 = 504, x1 = 536, z0 = -144, z1 = -124; var cop = M("#C67A3E", 0.85f); B(k, harl, x0, x1, 0, 10, z0, z0 + 1); B(k, harl, x0, x0 + 1, 0, 10, z0, z1); B(k, harl, x1 - 1, x1, 0, 10, z0, z1); B(k, slate, x0 - 0.6f, x1 + 0.6f, 10, 10.8f, z0 - 0.6f, z1 + 0.6f); B(k, slabs, x0, x1, -0.1f, 0.06f, z0, z1); k.Box(Town.Fit.HouseGlass, P((x0 + x1) / 2, 5, z1 - 0.2f), new Vector3(x1 - x0 - 2, 10, 0.1f)); for (int i = 0; i <= 8; i++) B(k, iron, x0 + i * 4 - 0.08f, x0 + i * 4 + 0.08f, 0, 10, z1 - 0.3f, z1); Solid(x0, z0, x1, z1); for (int i = 0; i < 4; i++) { var p = P(x0 + 5 + i * 7.4f, 0.1f, -134); k.Cyl(EuroTex.Brick(), p, 2.2f, 1.2f, 18); k.Cyl(cop, p + Vector3.up * 1.2f, 2.1f, 1.5f, 22, false, 0.5f, 2.4f); k.Dome(cop, p + Vector3.up * 2.7f, 2.4f, 2, 22, 6); k.Cyl(cop, p + Vector3.up * 4.4f, 0.9f, 3.4f, 18, false, 0.5f, 0.42f); k.Tube(cop, p + Vector3.up * 7.7f, p + new Vector3(0, 8.4f, -2), 0.4f, 12, true, 0.3f); k.Tube(cop, p + new Vector3(0, 8.4f, -2), p + new Vector3(0, 6.6f, -6), 0.3f, 12, true, 0.16f); k.Ring(gold, p + Vector3.up * 2.7f, 2.45f, 0.12f, 22); } for (int i = 0; i < 4; i++) k.Box(warm, P(x0 + 5 + i * 7.4f, 9.7f, -130), new Vector3(1.6f, 0.1f, 0.4f), 0, 1, true, true); }
            // Barrels.
            foreach (var (bx, bz) in new[] { (416f, -104f), (440f, -104f), (530f, -104f) }) { int seed = (int)bx; Town.EuroThing(L, P(bx, bz), 5, 4, (kk, p) => { for (int r = 0; r < 4; r++) for (int i = 0; i < 5 - r; i++) { var c = p + new Vector3((i - (4 - r) / 2f) * 1.05f, 0.5f + r * 0.86f, 0); var oak = M((seed + i + r) % 3 == 0 ? "#6E4A2C" : "#8A6238", 0.2f); kk.Tube(oak, c + Vector3.back * 0.65f, c, 0.4f, 14, true, 0.5f); kk.Tube(oak, c, c + Vector3.forward * 0.65f, 0.5f, 14, true, 0.4f); foreach (float z in new[] { -0.45f, -0.2f, 0.2f, 0.45f }) kk.Ring(iron, c + Vector3.forward * z, 0.02f, 0.02f, 5); foreach (float z in new[] { -0.42f, 0.38f }) kk.Tube(iron, c + Vector3.forward * z, c + Vector3.forward * (z + 0.05f), 0.475f, 14); } }); Solid(bx - 2.7f, bz - 0.8f, bx + 2.7f, bz + 0.8f); } Trees(Town.EuroPlant.Birch, 8, 412, -90, 470, -88, 550, -92, 554, -160); Lamps(420, -114, 530, -114, 4); Stroll(420, -112, 540, -112); Someone(500, 0, -118, 10);
        }

        /// Heather, pines, boulders, cows with hair in their eyes, sheep, stags on the hill.
        IEnumerator Wild()
        {
            var d = new System.Random(84); int made = 0; for (int i = 0; i < 1500; i++) { float x = -1985 + (float)d.NextDouble() * 2960, z = -985 + (float)d.NextDouble() * 1840; if (City.Contains(new Vector2(x, z)) || Mathf.Abs(x - SX) < 100 && z > 400 || IsWet(Rect.MinMaxRect(x - 4, z - 4, x + 4, z + 4)) || NearWay(x, z, 7) || x > 398 && x < 566 && z > -200 && z < -80 || Mathf.Abs(x + 900) < 60 && z > 30 && z < 112 || Mathf.Abs(x + 620) < 30 && z > 80 && z < 150 || Mathf.Abs(x - ViaX) < 290 && z < -200 && z > -520 && Mathf.Abs(z - (Via(x).z - OZ)) < 14 || L.Hit(new Vector2(OX + x, OZ + z))) continue; float h = Height(x, z); if (h > 130 && i % 3 != 0) continue; var g = G(x, z); int pick = d.Next(10); if (pick < 4) { Town.EuroTree(L, g, Town.EuroPlant.Pine, 9 + pick * 1.6f); Solid(x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f); } else if (pick < 6) { Town.EuroTree(L, g, Town.EuroPlant.Birch, 7 + pick * 0.4f); Solid(x - 0.35f, z - 0.35f, x + 0.35f, z + 0.35f); } else if (pick < 8) { float s = 0.7f + (float)d.NextDouble() * 1.8f; K(x, z).Dome(rock, g + Vector3.down * s * 0.3f, s, s, 7, 3); if (s > 1) Solid(x - s * 0.6f, z - s * 0.6f, x + s * 0.6f, z + s * 0.6f); } else { int q = i; Town.EuroThing(L, g, 2, 0.8f, (k, p) => { for (int j = 0; j < 9; j++) { float a = j * 2.4f + q, r = 0.3f + j * 0.17f; k.Dome(M(j % 3 == 0 ? "#7E5A7A" : j % 3 == 1 ? "#9A6E94" : "#6F7F4A"), p + new Vector3(Mathf.Cos(a) * r, -0.06f, Mathf.Sin(a) * r), 0.34f, 0.4f, 7, 2); } }); } if (++made % 70 == 0) yield return null; }
            for (int i = 0; i < 14; i++) { float x = 380 + i * 41 % 260, z = 100 + i * 29 % 110; if (NearWay(x, z, 7)) continue; Town.EuroShaggy(L, G(x, z), i * 53, i); } for (int i = 0; i < 8; i++) { float x = -500 - i * 17, z = 90 + i * 31 % 40; if (!NearWay(x, z, 6)) Town.EuroShaggy(L, G(x, z), i * 97, i + 5); } yield return null; for (int i = 0; i < 34; i++) { float x = -1900 + i * 211 % 1500, z = i % 2 == 0 ? -300 - i * 13 % 160 : 150 + i * 17 % 160; if (NearWay(x, z, 7)) continue; Town.EuroSheep(L, G(x, z), i * 67, i); } yield return null;
            foreach (var (x, z) in new[] { (680f, -180f), (760f, -210f), (-470f, 100f), (-1500f, 96f) }) { float deep = 11; House(x, z, x + 15, z + deep, "highland", 1 + Mathf.Abs((int)x) % 2, 9300 + (int)x, 15, 0, false); for (int i = 0; i < 9; i++) { float wx = x - 6 + i * 3.4f; K(wx, z - 6).Box(rag, P(wx, 0.45f, z - 6), new Vector3(3.3f, 0.95f, 0.5f), 0, 0.5f); } Solid(x - 8, z - 6.3f, x + 23, z - 5.7f); }
        }

        protected override void Spots()
        {
            Doors["lochcastle"] = FrontDoor(-1360, -72, "DUNMORE CASTLE", "#E9D9A8", "#23262B", true); Doors["lochcroft"] = FrontDoor(-1492, 95, "TAIGH NA MARA", "#1F2A38", "#F2F0EA", true); Doors["biz-distillery"] = FrontDoor(436, -120, "GLEN MORVEN DISTILLERY", "#F2E3B0", "#1C1D22");
            Counter("pub", -80, 66, "THE CASTLE TAVERN", "#E8D9A8", "#1F3A2A"); Counter("haggis", 130, 151, "THE STAG'S HEAD", "#F6EBD2", "#5A1F2C"); Counter("tea", 40, 66, "RIVER HOUSE TEA ROOM", "#5A2E3A", "#F6E8E4"); Counter("chips", 210, -5, "NESSIE'S FISH BAR", "#F6EBD2", "#1F6A5A"); Counter("whisky", -140, 66, "THE MALT ROOM", "#F2E3B0", "#3A2214");
        }
    }
}
