using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Naples: narrow lanes under washing and shrines, the bay with its castle on a rock, the great half-round square,
    /// the harbor under the five towers of Castel Nuovo, the star fort on the hill, and Vesuvius over all of it.
    public class Naples : EuroCity
    {
        public override string Id => "naples"; public override string Name => "Naples";
        public override Vector2 Origin => new Vector2(0, -17200);
        public override Rect Ground => Rect.MinMaxRect(-800, -800, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-560, -400, 560, 448);
        protected override float SX => 320; protected override float SZ => 272;
        protected override string Look => "neapolitan"; protected override string Grand => "roman";
        protected override (int, int) Floors(float x, float z) => (4, 6);
        protected override string Paving => "#57534F"; protected override string Awning => "#D8B24A";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Oleander;
        protected override float WaterY(float x, float z) => Sea;
        const float Sea = -2.6f, Shore = -400, HillX = -690, HillZ = 110;
        Material tufa, piperno;

        protected override string[] UpNames => new[] { "Via Tasso", "Via Chiaia", "Via dei Mille", "Vico Lungo del Gelso", "Via Speranzella", "Vico Figurelle", "Via San Gregorio Armeno", "Via Toledo", "Via Duomo", "Vico dei Panettieri", "Corso Garibaldi", "Via Firenze", "Via Milano", "Via Galileo Ferraris" };
        protected override string[] AcrossNames => new[] { "Via Foria", "Via Anticaglia", "Via della Sapienza", "Via dei Tribunali", "Spaccanapoli", "Vico San Domenico", "Via Sedile di Porto", "Via Medina", "Via Santa Lucia", "Via Chiatamone", "Riviera di Chiaia", "Via Partenope" };

        protected override float Land(float x, float z)
        {
            float d = new Vector2((x - HillX) * (x < HillX ? 0.75f : 1), (z - HillZ) * 0.55f).magnitude; float h = 42 * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(26, 122, d)); if (z < -300) h *= Mathf.InverseLerp(-396, -300, z); return x > -566 ? 0 : h;
        }

        protected override void Plan()
        {
            Up(-553, 14, -470, 9, -385, 14, -300, 7, -225, 7, -150, 7, -75, 7, 0, 14, 84, 8, 168, 8, 252, 14, 388, 14, 470, 9, 553, 14);
            Across(441, 14, 344, 8, 248, 8, 151, 14, 84, 6.6f, 20, 7, -44, 7, -108, 14, -180, 9, -252, 9, -320, 9, -386, 20);
            Wet(-800, -800, 800, Shore);
            Take(-146.5f, -247.5f, -7, -115); Take(7, -376, 164, -256.5f); Take(-71.5f, -101, -7, -47.5f); Take(-146.5f, 23.5f, -78.5f, 80.7f); Take(-221.5f, 23.5f, -153.5f, 80.7f);
            District("Piazza del Plebiscito", -147, -248, -7, -115); District("Castel Nuovo", 7, -376, 164, -256); District("Galleria Umberto I", -72, -101, -7, -47); District("Spaccanapoli", -300, 20, 0, 151); District("Quartieri Spagnoli", -385, -108, 0, 20); District("Castel dell'Ovo", -330, -560, -190, Shore); District("Lungomare Caracciolo", -560, -400, 7, -370); District("Vomero", -800, -60, -566, 300); District("Molo Beverello", 7, -640, 560, -376);
            Sight("Piazza del Plebiscito", -60, -180, -90); Sight("Castel dell'Ovo", -252, -390, 180); Sight("Castel Nuovo", 20, -316, 90); Sight("Galleria Umberto I", -39, -108, 0); Sight("Piazza del Gesù", -112, 30, 0); Sight("Castel Sant'Elmo", HillX + 40, HillZ - 34, -45);
            Road("Via Posillipo", Town.WayCountry, 7, true, -556, -386, -640, -380, -700, -330, -794, -300); Road("Via Tasso", Town.WayCountry, 7, true, -556, 151, -600, 170, -640, 60, -614, -10, -690, 40, HillX + 44, HillZ - 30); Road("Via Vesuvio", Town.WayCountry, 7, true, 556, -108, 680, -108, 740, -60, 794, -60);
        }

        protected override IEnumerator Sights()
        {
            tufa = EuroTex.Stone("#D2AE6A", 1.2f); piperno = EuroTex.Stone("#6E6860", 1.1f); Bay(); yield return null; Ovo(); yield return null; Plebiscito(); yield return null; Nuovo(); yield return null; Galleria(-71.5f, -101, -7, -47.5f, 13, 22, "roman", "#D8C39A", "#E9DFCB"); yield return null; Gesu(); yield return null; Elmo(); yield return null; Vesuvius(); yield return null; Lanes(); yield return null;
        }

        /// The bay: a sea wall with black rocks at its foot, the promenade, ferries, fishing boats and the harbor piers.
        void Bay()
        {
            var wall = EuroTex.Stone("#8F877B"); var cope = EuroTex.Stone("#CFC6B4"); for (float x = -800; x < 800; x += 100) for (float z = -800; z < Shore; z += 100) K(x + 1, z + 1).Ground(water, L.R(x, z, x + 100, z + 100), Sea, 0.06f);
            var piers = new List<(float a, float b)> { (-258, -246), (150, 164), (270, 284), (400, 414) }; for (float x = -800; x < 800; x += 50) { var k = K(x + 1, Shore + 1); k.Face(wall, P(x, Sea - 1, Shore), P(x, 0, Shore), P(x + 50, 0, Shore), P(x + 50, Sea - 1, Shore), Vector2.one * 0.5f); B(k, cope, x, x + 50, -0.1f, 0.08f, Shore - 0.4f, Shore + 0.5f, false); }
            float from = -800; foreach (var (a, b) in new List<(float a, float b)>(piers) { (800, 800) }) { Town.EuroRailing(L, cope, P(from, 0, Shore + 0.4f), P(a, 0, Shore + 0.4f), 1); Solid(from, Shore + 0.2f, a, Shore + 0.64f); from = b; }
            var rock = Surf.Get("ashlar", "#5E5A55", 0.6f) ?? piperno; var r = new System.Random(12); for (int i = 0; i < 170; i++) { float x = -780 + (float)r.NextDouble() * 760, z = Shore - 1.5f - (float)r.NextDouble() * 6; if (x > -264 && x < -240) continue; float s = 1.2f + (float)r.NextDouble() * 1.6f; K(x, z).Box(rock, P(x, Sea + 0.2f + (float)r.NextDouble() * 0.7f, z), new Vector3(s * 1.3f, s, s), Quaternion.Euler(r.Next(50) - 25, r.Next(360), r.Next(50) - 25), Vector2.one * 0.4f, true, true); }
            foreach (float x in new[] { 157f, 277f, 407f })
            {
                var k = K(x, -470); L.Dry.Add(L.R(x - 7, -540, x + 7, Shore)); L.Map.Add((L.R(x - 7, -540, x + 7, Shore), Shapes.Hex("#EADFCB"), 3)); B(k, wall, x - 7, x + 7, Sea - 1, 0, -540, Shore); k.Ground(slabs, L.R(x - 7, -540, x + 7, Shore + 0.5f), 0.02f, 0.5f); foreach (int e in new[] { -1, 1 }) { B(k, cope, x + e * 6.8f - 0.3f, x + e * 6.8f + 0.3f, 0, 0.3f, -540, Shore); for (float z = -532; z < -404; z += 16) { k.Cyl(iron, P(x + e * 5.8f, 0, z), 0.22f, 0.6f, 10); k.Cyl(iron, P(x + e * 5.8f, 0.6f, z), 0.34f, 0.16f, 10); Solid(x + e * 5.8f - 0.25f, z - 0.25f, x + e * 5.8f + 0.25f, z + 0.25f); } Solid(x + e * 6.8f - 0.3f, -540, x + e * 6.8f + 0.3f, Shore); } B(k, cope, x - 7, x + 7, 0, 0.3f, -540, -539.4f); Solid(x - 7, -540, x + 7, -539.4f); Lamps(x, -530, x, -410, 4); Stroll(x + 1, -535, x + 1, -404);
            }
            Ferry(P(180, Sea, -478), "#F4F4F0", "#1F4E8C"); Ferry(P(300, Sea, -470), "#F4F4F0", "#C8322E"); Ferry(P(430, Sea, -480), "#F4F4F0", "#2F7A5A"); string[] hulls = { "#2F6B9A", "#C8322E", "#F0E6D0", "#3E7A5A" }; for (int i = 0; i < 26; i++) { float x = -520 + i * 27 + (float)r.NextDouble() * 9, z = -418 - i * 53 % 90; if (x > -340 && x < -180 || x > 130) continue; int n = i; Town.EuroThing(L, P(x, Sea + 0.25f, z), 5, n % 5 == 0 ? 12 : 2, (kk, p) => { if (n % 5 == 0) Town.EuroYacht(kk, p, n * 40, true); else Town.EuroRowboat(kk, p, n * 47, hulls[n % 4], 5.4f); }); }
            for (float x = -540; x < 0; x += 22) if (Mathf.Abs(x + 252) > 12) { if (Mathf.RoundToInt(x / 22) % 2 == 0) Trees(Town.EuroPlant.Umbrella, 9, x, -391.5f); else { Town.EuroBenchAt(L, P(x, -396.6f), 180, false); Town.EuroLamp(L, P(x + 6, -392), 1); } } Stroll(-540, -394, -262, -394); Stroll(-242, -394, 0, -394);
        }

        void Ferry(Vector3 at, string hull, string band)
        {
            var k = K(at.x - L.Origin.x, at.z - L.Origin.y); var q = Quaternion.Euler(0, 180, 0); var h = M(hull, 0.5f); var b = M(band, 0.5f); Town.EuroHull(k, at, q, h, M("#8E9AA0"), 62, 13, 5.4f, 1.6f, 0.2f, 0.62f); void Bx(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, at + q * new Vector3(x, y, z), new Vector3(sx, sy, sz), q, Vector2.one * 0.5f, true, true);
            Bx(b, 0, 4.4f, -4, 13.1f, 0.6f, 44); Bx(h, 0, 7, -4, 11.4f, 3.4f, 40); Bx(h, 0, 10.2f, -4, 10, 3, 32); Bx(h, 0, 13, 6, 9, 2.6f, 9); Bx(dark, 0, 13.3f, 10.55f, 8.4f, 1.3f, 0.1f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 16; i++) { Bx(dark, e * 5.72f, 7.2f, -22 + i * 2.4f, 0.06f, 1.2f, 1.6f); if (i < 13) Bx(dark, e * 5.02f, 10.4f, -18 + i * 2.4f, 0.06f, 1.1f, 1.6f); } Bx(b, 0, 15.2f, -10, 4, 5.4f, 5); Bx(dark, 0, 18, -10, 3.4f, 0.4f, 4.4f); k.Tube(steel, at + Vector3.up * 14, at + Vector3.up * 21, 0.12f, 6); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { Bx(M("#E8762C"), e * 5.3f, 9.4f, -16 + i * 7, 1.4f, 1.2f, 4.6f); }
        }

        /// The castle on its rock in the sea, over a causeway with a little harbor of trattorias beside it.
        void Ovo()
        {
            const float x0 = -300, x1 = -204, z0 = -552, z1 = -462; L.Dry.Add(L.R(-258, z1, -246, Shore + 1)); L.Dry.Add(L.R(x0, z0, x1, z1)); L.Map.Add((L.R(-258, z1, -246, Shore + 1), Shapes.Hex("#F3E9D6"), 3)); L.Map.Add((L.R(x0, z0, x1, z1), Shapes.Hex("#EADFCB"), 3)); L.Roads.Add(L.R(-258, z1, -246, Shore)); var k = K(-252, -430); var cope = EuroTex.Stone("#CFC6B4");
            B(k, tufa, -258, -246, Sea - 1, -0.02f, z1, Shore); k.Ground(slabs, L.R(-258, z1, -246, Shore + 0.5f), 0.02f, 0.5f); foreach (float x in new[] { -257.8f, -246.2f }) { Town.EuroRailing(L, cope, P(x, 0, z1), P(x, 0, Shore + 0.4f), 1); Solid(x - 0.22f, z1, x + 0.22f, Shore + 0.4f); } for (int i = 0; i < 4; i++) foreach (var (x, yaw) in new[] { (-258.02f, 90f), (-245.98f, -90f) }) { var s = new Site(L, P(x, Sea, z1 + 8 + i * 15), yaw); s.Box(k, dark, -4, 4, 0, 1.5f, -0.02f, 0.1f); }
            k = K(-252, -506); B(k, tufa, x0, x1, Sea - 1, -0.02f, z0, z1); k.Ground(slabs, L.R(x0, z0, x1, z1), 0.02f, 0.5f); var rock = Surf.Get("ashlar", "#8F7E5E", 0.6f) ?? tufa; var r = new System.Random(4); for (int i = 0; i < 90; i++) { float g = (float)r.NextDouble() * 4; int side = (int)g; float f = g - side, x = side == 0 ? x0 - 2 : side == 1 ? x1 + 2 : Mathf.Lerp(x0, x1, f), z = side == 2 ? z0 - 2 : side == 3 ? z1 + 2 : Mathf.Lerp(z0, z1, f); if (side == 3 && x > -262 && x < -242) continue; k.Box(rock, P(x, Sea + 0.4f, z), Vector3.one * (2.4f + (float)r.NextDouble() * 2), Quaternion.Euler(r.Next(50) - 25, r.Next(360), r.Next(50) - 25), Vector2.one * 0.3f, true, true); }
            foreach (var (a, b, c, d) in new[] { (x0, z1 - 0.5f, -258f, z1), (-246f, z1 - 0.5f, x1, z1), (x0, z0, x1, z0 + 0.5f), (x0, z0, x0 + 0.5f, z1), (x1 - 0.5f, z0, x1, z1) }) { B(k, cope, a, c, 0, 0.55f, b, d); Solid(a, b, c, d); }
            // Sheer yellow walls round two courts; you walk in under the gate and up to the guns looking at the volcano.
            Curtain(tufa, piperno, -292, -470, -212, -470, 19, 6, 6, false); Curtain(tufa, piperno, -292, -544, -212, -544, 13, 5, 0, false); Curtain(tufa, piperno, -292, -544, -292, -470, 17, 6, 0, false); Curtain(tufa, piperno, -212, -544, -212, -470, 13, 5, 0, false); B(k, tufa, -289, -266, 0, 25, -540, -500); Solid(-289, -540, -266, -500); foreach (float z in new[] { -540f, -500f }) Merlons(k, tufa, P(-289, 25, z), P(-266, 25, z), false); foreach (float x in new[] { -289f, -266f }) Merlons(k, tufa, P(x, 25, -540), P(x, 25, -500), false); B(k, tufa, -238, -215, 0, 17, -490, -473); Solid(-238, -490, -215, -473); Merlons(k, tufa, P(-238, 17, -490), P(-215, 17, -490), false);
            var e1 = new Site(L, P(-266, 0, -520), -90); for (int i = 0; i < 4; i++) { Opening(k, e1, -15 + i * 10, 2, 2.4f, 5, false, piperno, dark); Opening(k, e1, -15 + i * 10, 12, 1.8f, 4, false, piperno, dark); } for (int i = 0; i < 4; i++) { float x = -256 + i * 11, z = -537; k.Tube(iron, P(x, 0.9f, z + 1.4f), P(x, 1.15f, z - 1.6f), 0.24f, 12, true, 0.17f); foreach (int e in new[] { -1, 1 }) k.Tube(wood, P(x + e * 0.4f, 0.45f, z), P(x + e * 0.55f, 0.45f, z), 0.45f, 14); Solid(x - 0.6f, z - 1.6f, x + 0.6f, z + 1.5f); } Trees(Town.EuroPlant.Olive, 4, -256, -512, -240, -520, -228, -504); Benches(-250, -526, -224, -526, 3, 180); Lamps(-256, -500, -224, -500, 3); Stroll(-252, -404, -252, -530); Stroll(-258, -531, -220, -531); Someone(-236, 0.02f, -530, 180);
        }

        /// The half-round square: a white temple of a church between two arms of columns, facing the red royal palace.
        void Plebiscito()
        {
            Piazza(-146.5f, -247.5f, -7, -115, 13, "#6A6660", "#B9B0A0"); var k = K(-120, -181); float cx = -108, cz = -181; var s = At(-124, cz, -90); s.Box(k, pale, -19, 19, 0, 17, 0, 20); s.Solid(-17, 17, -8.6f, 0); s.Solid(-19, 19, 0, 20); s.Box(k, pale, -17, 17, 0, 1.4f, -8.6f, 0); for (int i = 0; i < 8; i++) Town.EuroColumn(k, pale, s.W(-14.7f + i * 4.2f, 1.4f, -6.6f), 0.85f, 11, false, 16); s.Box(k, pale, -17, 17, 12.4f, 14.6f, -8, 0); Town.EuroPediment(k, pale, lead, s.W(-17, 14.8f, -8), s.W(17, 14.8f, -8), 4.6f, 9); Opening(k, s, 0, 1.4f, 4, 8, false, pale, dark, 0.3f); foreach (float u in new[] { -11f, 11f }) Opening(k, s, u, 1.4f, 3, 6, false, pale, dark, 0.3f); var dome = s.W(0, 17, 10); k.Cyl(pale, dome, 14, 7, 28, false); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; k.Cyl(pale, dome + new Vector3(Mathf.Cos(a) * 14.5f, 0, Mathf.Sin(a) * 14.5f), 0.5f, 6.4f, 8, false); } k.Cyl(pale, dome + Vector3.up * 6.6f, 15.4f, 1, 28); Town.EuroDome(k, lead, pale, dome + Vector3.up * 7.4f, 13.6f, 13, 16, 2.2f);
            // The two arms: a row of columns under a flat roof, curving out from the church on each side, open to walk along.
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 11; i++)
            {
                float a = (90 + 90 - e * (26 + i * 6.4f)) * Mathf.Deg2Rad, b = (180 - e * (26 + (i + 1) * 6.4f)) * Mathf.Deg2Rad; Vector3 R(float g, float r) => P(cx + 24 + Mathf.Cos(g) * r, 0, cz + Mathf.Sin(g) * r); foreach (float r in new[] { 52f }) { var at = R(a, r); Town.EuroColumn(k, pale, at + Vector3.up * 0.1f, 0.55f, 6.8f, false, 12); L.Solid(new Rect(at.x - 0.6f, at.z - 0.6f, 1.2f, 1.2f)); }
                Vector3 i0 = R(a, 51), i1 = R(b, 51), o0 = R(a, 58), o1 = R(b, 58); foreach (float y in new[] { 6.9f, 8.3f }) { var u = Vector3.up * y; if (e < 0 == y > 7) k.Face(pale, i0 + u, i1 + u, o1 + u, o0 + u, Vector2.one * 0.5f); else k.Face(pale, o0 + u, o1 + u, i1 + u, i0 + u, Vector2.one * 0.5f); } var mi = (i0 + i1) / 2 + Vector3.up * 7.6f; k.Box(pale, mi, new Vector3(0.7f, 1.4f, (i1 - i0).magnitude + 0.1f), Quaternion.LookRotation(i1 - i0), Vector2.one * 0.5f); var mo = (o0 + o1) / 2; k.Box(EuroTex.Stucco("#D9A28C"), mo + Vector3.up * 4.15f, new Vector3(0.8f, 8.3f, (o1 - o0).magnitude + 0.1f), Quaternion.LookRotation(o1 - o0), Vector2.one * 0.5f); for (int j = 0; j < 7; j++) { var w = Vector3.Lerp(o0, o1, (j + 0.5f) / 7); L.Solid(new Rect(w.x - 0.55f, w.z - 0.55f, 1.1f, 1.1f)); }
            }
            // The Royal Palace, 100 m of red plaster over grey arches with a king in each.
            var redP = EuroTex.Stucco("#B9543F"); var kp = K(-20, -181); const float x0 = -34; B(kp, redP, x0, -8, 0, 25, -240, -122); Solid(x0, -240, -8, -122); Rows(x0, -240, -8, -122, 24.4f, redP, piperno, 3, 11, 5.6f); var f = At(x0, -181, 90); Town.EuroArches(kp, piperno, f.W(-59, 0, -0.4f), f.W(59, 0, -0.4f), 9.4f, 21, 0.62f, 4.4f, 1, 0.38f, dark, pale); foreach (float y in new[] { 9.4f, 17.2f, 24 }) Town.EuroLedge(kp, piperno, f.W(-59, y, 0), f.W(59, y, 0), 0.8f, 0.6f); for (int i = 0; i < 21; i++) foreach (float y in new[] { 11f, 18.6f }) Opening(kp, f, -56.2f + i * 5.62f, y, 1.9f, 4.6f, false, piperno, dark, 0.25f); for (int i = 0; i < 8; i++) { var at = f.W(-39.3f + i * 11.24f, 1, -1.3f); kp.Block(marble, f.W(-39.3f + i * 11.24f, 0, -1.3f), new Vector3(1.2f, 1, 1.2f)); Town.EuroStatue(kp, marble, at, 3.4f, -90, i); f.Solid(-40.2f + i * 11.24f, -38.4f + i * 11.24f, -2, 0); } Town.EuroBalusters(kp, piperno, f.W(-59, 24.8f, 0), f.W(59, 24.8f, 0), 1.2f, true);
            foreach (float z in new[] { -198f, -164f }) { var kh = K(-74, z); kh.Block(marble, P(-74, 0, z), new Vector3(5.4f, 3.8f, 3)); Horse(kh, P(-74, 3.8f, z), 90); Solid(-76.7f, z - 1.5f, -71.3f, z + 1.5f); } Lamps(-46, -238, -46, -124, 6); Cafes(-60, -120, -44, -120, 3); Stroll(-42, -240, -42, -122); Stroll(-100, -181, -40, -181); Stroll(-90, -230, -90, -132);
        }

        void Horse(Kit k, Vector3 at, float yaw)
        {
            var m = M("#4B5B4E", 0.5f); var q = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + q * new Vector3(x, y, z); foreach (var (x, z) in new[] { (-0.4f, 1.1f), (0.4f, 1.3f), (-0.4f, -1.2f), (0.4f, -1) }) k.Tube(m, A(x, 0, z), A(x * 0.8f, 1.5f, z * 0.85f), 0.13f, 7, true, 0.2f); k.Tube(m, A(0, 1.75f, -1.3f), A(0, 1.8f, 1.2f), 0.58f, 12); k.Tube(m, A(0, 1.9f, 1.2f), A(0, 3, 2), 0.42f, 9, true, 0.24f); k.Tube(m, A(0, 3, 1.85f), A(0, 2.65f, 2.7f), 0.24f, 8, true, 0.15f); k.Tube(m, A(0, 1.9f, -1.3f), A(0, 0.7f, -1.9f), 0.16f, 6, true, 0.05f); Town.EuroStatue(k, m, A(0, 1.7f, 0), 2.6f, yaw, 2);
        }

        /// Castel Nuovo: five fat round towers of dark stone, and a white triumphal arch squeezed between two of them.
        void Nuovo()
        {
            Piazza(7, -376, 164, -256.5f, 14, "#6A6660", "#A89F90"); const float x0 = 44, x1 = 132, z0 = -360, z1 = -278; Curtain(tufa, piperno, x0, z0, x0, z1, 21, 5, 7, false); Curtain(tufa, piperno, x1, z0, x1, z1, 21, 5, 0, false); Curtain(tufa, piperno, x0, z0, x1, z0, 21, 5, 0, false); Curtain(tufa, piperno, x0, z1, x1, z1, 21, 5, 0, false); foreach (var (x, z, m) in new[] { (x0, z0, piperno), (x0, z1, piperno), (x0 - 1, -308f, piperno), (x1, z0, tufa), (x1, z1, piperno) }) Tower(m, tufa, x, z, 8.6f, 32);
            var s = At(x0 - 2.6f, -319, 90); var k = K(x0, -319); foreach (int e in new[] { -1, 1 }) { s.Box(k, marble, e < 0 ? -5.6f : 3.5f, e < 0 ? -3.5f : 5.6f, 0, 27, -1.6f, 0); s.Solid(e < 0 ? -5.6f : 3.5f, e < 0 ? -3.5f : 5.6f, -1.6f, 0); foreach (float y in new[] { 0.2f, 14 }) Town.EuroColumn(k, marble, s.W(e * 4.6f, y, -2.1f), 0.42f, y < 1 ? 9 : 7, true, 10); } s.Box(k, marble, -5.6f, 5.6f, 7.5f, 13, -1.6f, 0); s.Box(k, marble, -5.6f, 5.6f, 21, 27, -1.6f, 0); foreach (float y in new[] { 9.6f, 13f, 21f, 26.6f }) s.Box(k, marble, -6.2f, 6.2f, y - 0.5f, y, -2.9f, 0); for (int i = 0; i < 9; i++) Town.EuroStatue(k, marble, s.W(-4 + i, 10, -1.8f), 2.2f, -90, i); for (int i = 0; i < 4; i++) Town.EuroStatue(k, marble, s.W(-3.3f + i * 2.2f, 21.8f, -1.8f), 3.2f, -90, i); Town.EuroPediment(k, marble, marble, s.W(-5.6f, 27, -1), s.W(5.6f, 27, -1), 2.6f, 1); s.Box(k, dark, -3.5f, 3.5f, 13, 21, -0.1f, 0);
            // The court inside.
            K(88, -319).Ground(slabs, L.R(x0 + 3, z0 + 3, x1 - 3, z1 - 3), 0.03f, 0.5f); House(98, -354, 126, -284, "noble", 4, 712, 15); Fountain(74, -319, 4, 0); Benches(60, -345, 60, -293, 3, 90); Lamps(84, -350, 84, -288, 3); Stroll(16, -319, 66, -319); Stroll(16, -372, 16, -262); Stroll(88, -348, 88, -290); Trees(Town.EuroPlant.Umbrella, 9, 14, -366, 14, -348, 14, -290, 14, -266, 60, -264, 84, -264, 108, -264, 152, -290, 152, -320, 152, -350);
        }

        /// Two little squares on Spaccanapoli: the church with a front of stone diamonds, and Santa Chiara with its bell tower.
        void Gesu()
        {
            Piazza(-146.5f, 23.5f, -78.5f, 80.7f, 10, "#5E5A55", "#A89F90"); var dia = EuroTex.Diamond(); var s = At(-112, 52, 0); var k = K(-112, 60); s.Box(k, dia, -23, 23, 0, 22, 0, 26); s.Solid(-23, 23, -0.6f, 26); s.Box(k, piperno, -23.4f, 23.4f, 0, 1, -0.6f, 0); Town.EuroLedge(k, piperno, s.W(-23, 20.8f, 0), s.W(23, 20.8f, 0), 1.2f, 0.9f); foreach (var (u, w, h) in new[] { (0f, 4.4f, 8f), (-14f, 3f, 5.6f), (14f, 3f, 5.6f) }) { s.Box(k, marble, u - w * 0.75f, u + w * 0.75f, 0, h + 1, -0.6f, 0); Opening(k, s, u, 0.4f, w, h, false, marble, PocketPet.Look.Wood("#4A3220"), 0.8f); Town.EuroPediment(k, marble, marble, s.W(u - w * 0.8f, h + 1, -0.6f), s.W(u + w * 0.8f, h + 1, -0.6f), 1.4f, 0.6f); Opening(k, s, u, 12.4f, w * 0.8f, 6, false, marble, dark, 0.4f); } k.Hip(roof, s.W(0, 22, 13), 46, 26, 4, 0); Town.EuroDome(k, lead, piperno, s.W(0, 22, 15), 8, 8, 8, 1.4f);
            { var kk = K(-112, 38); var at = P(-112, 0, 37); kk.Cyl(piperno, at, 4, 0.6f, 8); kk.Cyl(marble, at + Vector3.up * 0.6f, 2.6f, 5, 8, false, 0.5f, 1.8f); kk.Cyl(marble, at + Vector3.up * 5.6f, 2.2f, 0.5f, 8); kk.Cyl(marble, at + Vector3.up * 6.1f, 1.5f, 7, 8, false, 0.5f, 1); kk.Cyl(marble, at + Vector3.up * 13.1f, 1.5f, 0.5f, 8); kk.Cyl(marble, at + Vector3.up * 13.6f, 0.9f, 7, 8, false, 0.5f, 0.4f); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.785f; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Town.EuroStatue(kk, marble, at + d * 2 + Vector3.up * 6.1f, 2.2f, 90 - a * Mathf.Rad2Deg, i); } Town.EuroStatue(kk, gold, at + Vector3.up * 20.6f, 3, 180, 0); Solid(-115.4f, 33.6f, -108.6f, 40.4f); }
            Piazza(-221.5f, 23.5f, -153.5f, 80.7f, 10, "#5E5A55", "#A89F90"); s = At(-178, 40, 0); k = K(-178, 60); s.Box(k, tufa, -13, 13, 0, 25, 0, 3); s.Solid(-13, 13, -0.6f, 3); Town.EuroPediment(k, tufa, roof, s.W(-13, 25, 0), s.W(13, 25, 0), 7, 3); Rose(k, s, 0, 18, 4, piperno, dark); Opening(k, s, 0, 0.4f, 4, 8, true, piperno, PocketPet.Look.Wood("#4A3220"), 0.7f); Nave(k, s, tufa, piperno, 12.6f, 8, 14, 24, 3, 38, true, 5); Belfry(K(-208, 52), At(-208, 52, 0), piperno, marble, 4.6f, 34, 4, false, false); Cafes(-216, 28, -216, 40, 3); Cafes(-142, 28, -142, 44, 4); Benches(-100, 27, -84, 27, 2, 0); Lamps(-140, 27, -84, 27, 3); Stroll(-144, 48, -80, 48); Stroll(-204, 32, -160, 32);
        }

        /// The star fort on the hill, with the whole bay under its walls.
        void Elmo()
        {
            float y = Height(HillX, HillZ); var k = K(HillX, HillZ); var o = P(HillX, y, HillZ); Vector3 C(int i, float h) { float a = i * Mathf.PI / 6, r = i % 2 == 0 ? 25 : 15; return o + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r); } for (int i = 0; i < 12; i++) { Vector3 a = C(i, -6), b = C(i + 1, -6), a1 = C(i, 15), b1 = C(i + 1, 15); k.Face(tufa, a, a1, b1, b, Vector2.one * 0.4f); k.Tri(slabs, o + Vector3.up * 15, C(i + 1, 15), C(i, 15), Vector2.zero, Vector2.up, Vector2.right); Merlons(k, tufa, a1, b1, false, 2, 1.4f); for (int j = 0; j < 14; j++) { var w = Vector3.Lerp(a, b, (j + 0.5f) / 14); L.Solid(new Rect(w.x - 0.6f, w.z - 0.6f, 1.2f, 1.2f)); } } Solid(HillX - 14, HillZ - 9, HillX + 14, HillZ + 9); Solid(HillX - 9, HillZ - 14, HillX + 9, HillZ + 14); k.Box(pale, o + new Vector3(0, 18, 0), new Vector3(12, 6, 9)); k.Gable(roof, pale, o + new Vector3(0, 21, 0), 12, 9, 2.4f, 0);
            // A terrace on the town side.
            float tx = HillX + 40, tz = HillZ - 30; var at = G(tx, tz); for (int i = 0; i < 3; i++) Town.EuroBenchAt(L, G(tx + 3 + i * 3, tz + 9 - i * 5), 110, false); Trees(Town.EuroPlant.Umbrella, 9, tx - 8, tz + 14, tx + 4, tz - 14, tx - 16, tz - 10); Town.EuroLamp(L, at + new Vector3(3, 0, 6), 1); Someone(tx + 4, Height(tx + 4, tz), tz, 120);
            var r = new System.Random(19); for (int i = 0; i < 120; i++) { float x = -790 + (float)r.NextDouble() * 214, z = -260 + (float)r.NextDouble() * 660; var q = new Vector2(L.Origin.x + x, L.Origin.y + z); if ((new Vector2(x - HillX, z - HillZ)).magnitude < 34 || L.NearWay(q, 5) != null) continue; if (i % 6 == 0) { House(x - 7, z - 6, x + 7, z + 6, "riviera", 2 + i % 3, 1300 + i, 15, -1, false); continue; } Trees(i % 3 == 0 ? Town.EuroPlant.Umbrella : i % 3 == 1 ? Town.EuroPlant.Lemon : Town.EuroPlant.Olive, i % 3 == 0 ? 9 : 4, x, z); }
        }

        /// The volcano across the bay: always there, whichever street you look down.
        void Vesuvius()
        {
            var k = new Kit(); var green1 = Surf.Get("grass", "#7F8A58", 0.02f) ?? M("#6F7A50", 0.05f); var ash = M("#7A6A62", 0.05f); const int sides = 40, rings = 12; var o = P(1950, -8, -560); float Hh(float a, float f) { float n = Mathf.Sin(a * 5) * 0.03f + Mathf.Sin(a * 13 + 1) * 0.018f; float cone = f < 0.1f ? 0.86f + f * 0.9f : Mathf.Pow(1 - (f - 0.1f) / 0.9f, 1.75f) * 0.95f; float somma = 0.5f * Mathf.Exp(-Mathf.Pow((f - 0.36f) / 0.09f, 2)) * Mathf.Clamp01(Mathf.Cos(a - 1.9f) * 1.6f); return 330 * Mathf.Max(0, Mathf.Max(cone + n * f * 3, somma)); }
            Vector3 V(int i, int j) { float a = i * 2 * Mathf.PI / sides, f = j / (float)rings; f = f * f * 0.55f + f * 0.45f; float r = f * 1150; return o + new Vector3(Mathf.Cos(a) * r, Hh(a, f), Mathf.Sin(a) * r); }
            for (int i = 0; i < sides; i++) for (int j = 0; j < rings; j++) { var m = j < 5 ? ash : green1; Vector3 a = V(i, j), b = V(i, j + 1), c = V(i + 1, j + 1), d = V(i + 1, j); var u = new Vector2(0.02f, 0.02f); k.Quad(m, a, d, c, b, new Vector2(a.x, a.z) * u, new Vector2(d.x, d.z) * u, new Vector2(c.x, c.z) * u, new Vector2(b.x, b.z) * u); }
            var towns = M("#E3CDB0", 0.1f); var r = new System.Random(6); for (int i = 0; i < 140; i++) { float a = 2.3f + (float)r.NextDouble() * 2, f = 0.72f + (float)r.NextDouble() * 0.26f; var at = o + new Vector3(Mathf.Cos(a) * f * 1150, Hh(a, f), Mathf.Sin(a) * f * 1150); k.Block(towns, at - Vector3.up * 2, new Vector3(9 + i % 4 * 4, 9 + i % 5 * 2, 10), i * 33); } k.Build(L.Root, "Vesuvius", false, true);
        }

        /// Life in the old lanes: washing between the houses, shrines, stalls of fruit and red horns.
        void Lanes()
        {
            string[] cloth = { "#F2EFE6", "#C8322E", "#2F6B9A", "#E6B93A", "#F4D9D0", "#5B8F6A", "#1F2F4A" }; var r = new System.Random(31); foreach (float x in new[] { -300f, -225f, -150f, -75f }) for (float z = -100; z < 430; z += 17 + r.Next(10))
            {
                var at = P(x, 9 + r.Next(3) * 3.4f, z); if (Taken(Rect.MinMaxRect(x - 5, z - 1, x + 5, z + 1)) || Across(z)) continue; int n = r.Next(100); Town.EuroThing(L, at, 4, 2, (k, p) => { k.Tube(white, p + Vector3.left * 3.6f, p + Vector3.right * 3.6f, 0.012f, 3, false); for (int i = 0; i < 8; i++) { float u = -2.9f + i * 0.82f, h = 0.6f + (n * 7 + i * 13) % 5 * 0.16f; k.Box(M(cloth[(n + i * 3) % cloth.Length], 0.05f), p + new Vector3(u, -h / 2, 0), new Vector3(0.66f, h, 0.02f), 0, 1, true, true); } });
            }
            bool Across(float z) { foreach (float a in new[] { 344f, 248f, 151f, 84f, 20f, -44f }) if (Mathf.Abs(z - a) < 6) return true; return false; }
            string[] fruit = { "#F2C53D", "#E8762C", "#C8322E", "#5B8F3A" }; for (int s = 0; s < 14; s++) { float x = -340 + s * 27, z = s % 2 == 0 ? 81.9f : 17.6f; if (Taken(Rect.MinMaxRect(x - 2, z - 1, x + 2, z + 1)) || new[] { -300f, -225f, -150f, -75f, 0f, 84f }.AnyNear(x, 6)) continue; int n = s; Solid(x - 1.3f, z - 0.55f, x + 1.3f, z + 0.55f); Town.EuroThing(L, P(x, z), 2, 2.6f, (k, p) => { k.Block(wood, p, new Vector3(2.5f, 0.8f, 1)); for (int i = 0; i < 4; i++) { var c = M(n % 3 == 0 ? "#C8322E" : fruit[i], 0.4f); for (int j = 0; j < 9; j++) { var q = p + new Vector3(-0.95f + i * 0.62f + j % 3 * 0.17f, 0.86f, -0.25f + j / 3 * 0.24f); if (n % 3 == 0) k.Cyl(c, q, 0.05f, 0.26f, 6, false, 0.5f, 0.01f); else k.Dome(c, q, 0.085f, 0.1f, 6, 2); } } foreach (int e in new[] { -1, 1 }) k.Tube(iron, p + new Vector3(e * 1.2f, 0, 0), p + new Vector3(e * 1.2f, 2.3f, 0), 0.03f, 5); k.Box(M(n % 2 == 0 ? "#D8B24A" : "#3E7A5A", 0.05f), p + Vector3.up * 2.35f, new Vector3(2.8f, 0.05f, 1.7f), Quaternion.Euler(12, 0, 0), Vector2.one, true, true); }); }
            Stroll(-540, 86.6f, 240, 86.6f); Stroll(-540, 17.8f, 240, 17.8f); Stroll(-227, -100, -227, 430); Stroll(-73, -100, -73, 14);
        }

        /// The station of today: white branches holding up a folded roof.
        protected override Material HallWall => EuroTex.Stucco("#E6E2D8"); protected override Material HallTrim => EuroTex.Stone("#CFC9BC"); protected override string FloorHex => "#CFCBC2"; protected override float HallHigh => 14; protected override int ShedKind => 2;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            Windows(k, x0, x1, z, 14, 10, H - 0.8f, 6.4f); var w = M("#F4F4F0", 0.35f); for (int i = 0; i < 14; i++) { float a = x0 + i * 8, b = a + 8, m = a + 4; foreach (var (s, t, y0, y1) in new[] { (a, m, H + 0.6f, H + 3.4f), (m, b, H + 3.4f, H + 0.6f) }) { Vector3 p = P(s, y0, z - 9), q = P(s, y0 + 1, z + 3), c = P(t, y1 + 1, z + 3), d = P(t, y1, z - 9); k.Face(w, p, q, c, d, Vector2.one * 0.3f); k.Face(w, d, c, q, p, Vector2.one * 0.3f); } if (i % 2 == 1) continue; var foot = P(b, 0, z - 7.4f); k.Cyl(w, foot, 0.42f, 6.4f, 10, false, 0.5f, 0.28f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) k.Tube(w, foot + Vector3.up * 6.2f, foot + new Vector3(e * 4, H - 2.8f + (e > 0 ? 0 : 0), f * 1.6f), 0.16f, 6); Solid(b - 0.42f, z - 7.82f, b + 0.42f, z - 6.98f); }
            Letters(P(SX, 9.5f, z - 0.3f), 180, "NAPOLI CENTRALE", "#1F4E8C", 22, 1.1f);
        }

        protected override void Spots()
        {
            Counter("pizza", -30, 156, "L'ANTICA PIZZERIA", "#F6EBD2", "#8E3A32"); Counter("espresso", -20, -112, "GRAN CAFFÈ GAMBRINUS", "#F6EBD2", "#2E3B2F"); Counter("pizza", -240, 90, "FRIGGITORIA VOMERO", "#F6EBD2", "#C9643A"); Counter("gelato", -200, -376, "GELATERIA CHALET", "#FFFFFF", "#2F6B9A"); Counter("granita", 40, -190, "ACQUAIOLO", "#2A2622", "#F2C53D"); Counter("espresso", 180, 90, "BAR NILO", "#F6EBD2", "#1F4E8C"); Counter("spritz", -330, -376, "BAR PARTENOPE", "#FFFFFF", "#C8322E"); Counter("pizza", 246, 160, "DA PEPPINO", "#F6EBD2", "#2E5B3A");
            Doors["biz-forno"] = FrontDoor(5, 40, "FORNO SANTA LUCIA", "#F6EBD2", "#8E2A20"); Doors["home8"] = FrontDoor(-430, -376, Aurelia.HomeNames[8], "#FFFFFF", "#3B2A1E", true); Stroll(5, -250, 5, 430); Stroll(-540, 156.5f, 240, 156.5f); Stroll(-540, -113, 540, -113);
        }
    }

    static class NearAny { public static bool AnyNear(this float[] a, float x, float by) { foreach (var v in a) if (Mathf.Abs(v - x) < by) return true; return false; } }
}
