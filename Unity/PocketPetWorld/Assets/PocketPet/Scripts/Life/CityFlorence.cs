using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Florence: the station at Santa Maria Novella, the cathedral under its great red dome, Piazza della Signoria,
    /// the shops on Ponte Vecchio, the palace and garden across the Arno, and the terrace on the hill with all of it below.
    public class Florence : EuroCity
    {
        public override string Id => "florence"; public override string Name => "Florence";
        public override Vector2 Origin => new Vector2(0, -12600);
        public override Rect Ground => Rect.MinMaxRect(-800, -800, 800, 872);
        protected override Rect City => Rect.MinMaxRect(-560, -560, 560, 448);
        protected override float SX => -320; protected override float SZ => 272;
        protected override string Look => "florentine"; protected override string Grand => "tuscan palace";
        protected override (int, int) Floors(float x, float z) => (3, 5);
        protected override string Paving => "#8A8378";
        protected override Town.EuroPlant StreetTree => Town.EuroPlant.Linden;
        protected override float WaterY(float x, float z) => River0;
        const float River0 = -4.2f, ArnoS = -272, ArnoN = -192, HillX = 300, HillZ = -684;

        protected override string[] UpNames => new[] { "Viale Rosselli", "Via della Scala", "Via dei Fossi", "Via de' Tornabuoni", "Via Roma", "Via de' Calzaiuoli", "Via del Proconsolo", "Via dei Benci", "Via Verdi", "Via Ghibellina", "Viale Amendola", "Viale Mazzini" };
        protected override string[] AcrossNames => new[] { "Viale Lavagnini", "Via Guelfa", "Via Nazionale", "Via de' Cerretani", "Via del Corso", "Via degli Strozzi", "Via Porta Rossa", "Borgo dei Greci", "Lungarno Acciaiuoli", "Lungarno Guicciardini", "Borgo San Jacopo", "Via Romana", "Viale Petrarca" };

        protected override float Land(float x, float z)
        {
            float d = new Vector2(x - HillX, (z - HillZ) * (z > HillZ ? 1 : 0.7f)).magnitude; float h = 34 * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(34, 122, d));
            if (z < -566) h = Mathf.Max(h, 9 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-566, -700, z)) * (0.6f + 0.4f * Mathf.Sin(x * 0.012f))); return h;
        }

        protected override void Plan()
        {
            Up(-553, 14, -470, 9, -388, 14, -252, 14, -160, 9, -68, 14, 60, 10, 188, 14, 280, 9, 374, 14, 470, 9, 553, 14);
            Across(441, 14, 344, 9, 248, 9, 151, 14, 78, 9, 12, 14, -60, 9, -130, 9, -184, 13, -280, 13, -356, 9, -440, 14, -553, 14);
            Wet(-800, ArnoS, 800, ArnoN);
            Take(-61, 19, 181, 144); Take(-61, -125.5f, 181, -64.5f); Take(-381, 19, -259, 144); Take(381, -125.5f, 465.5f, -64.5f); Take(-381, -546, -259, -360.5f);
            District("Piazza del Duomo", -61, 19, 181, 144); District("Piazza della Signoria", -61, -126, 181, -64); District("Santa Maria Novella", -381, 19, -259, 144); District("Santa Croce", 280, -190, 560, 12); District("Giardino di Boboli", -381, -546, -259, -360); District("Oltrarno", -560, -560, 560, ArnoS); District("Piazzale Michelangelo", 190, -800, 420, -566); District("Lungarno", -800, ArnoS, 800, ArnoN);
            Sight("Duomo", -44, 58, 60); Sight("Piazza della Signoria", 10, -100, 90); Sight("Ponte Vecchio", -68, -180, 180); Sight("Palazzo Pitti", -320, -372, 180); Sight("Piazzale Michelangelo", HillX, HillZ + 22, 0);
            Road("Viale Michelangelo", Town.WayCountry, 7, true, 374, -556, 374, -590, 420, -640, 400, -716, 330, -726, HillX + 10, HillZ - 14);
            Road("Via Senese", Town.WayCountry, 7, true, -470, -556, -470, -680, -520, -794); Road("Via Bolognese", Town.WayCountry, 7, true, 188, 446, 188, 600, 260, 760, 260, 866);
            Paint("#BFD3A2", -376, -546, -264, -440);
        }

        protected override IEnumerator Sights()
        {
            Arno(); yield return null; Duomo(); yield return null; Signoria(); yield return null; Novella(); yield return null; Croce(); yield return null; Pitti(); yield return null; Michelangelo(); yield return null;
        }

        Material greenM, pinkM;

        /// White marble with frames of green and pink: the skin of Florence's churches.
        void Panels(Kit k, Site s, float u0, float u1, float y0, float y1, float cell)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / cell)), m = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / (cell * 1.5f))); float w = (u1 - u0) / n, h = (y1 - y0) / m;
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++)
            {
                float a = u0 + i * w, b = y0 + j * h; float g = 0.12f * w, t = 0.09f * w; var c = (i + j) % 3 == 1 ? pinkM : greenM;
                s.Box(k, c, a + g, a + w - g, b + g, b + g + t, -0.05f, 0); s.Box(k, c, a + g, a + w - g, b + h - g - t, b + h - g, -0.05f, 0); s.Box(k, c, a + g, a + g + t, b + g, b + h - g, -0.05f, 0); s.Box(k, c, a + w - g - t, a + w - g, b + g, b + h - g, -0.05f, 0);
            }
            for (int j = 0; j <= m; j++) s.Box(k, j % 2 == 0 ? greenM : pinkM, u0, u1, y0 + j * h - 0.1f, y0 + j * h + 0.1f, -0.07f, 0);
        }

        void Duomo()
        {
            greenM = M("#4F6E5E", 0.35f); pinkM = M("#C99084", 0.35f); Piazza(-61, 19, 181, 144, 15); var s = At(-2, 84, 90); var k = K(40, 84); var tile = M("#A64B31", 0.12f); var white1 = marble;
            // The front: three doors under gables, niches, the wheel window, and the pointed top.
            s.Box(k, white1, -21, 21, 0, 27, 0, 4); s.Box(k, white1, -11.5f, 11.5f, 27, 43, 0, 4); s.Solid(-22, 22, -1, 4); Panels(k, s, -20.5f, 20.5f, 13, 26, 3.4f); Panels(k, s, -11, 11, 35, 42, 2.8f); Town.EuroPediment(k, white1, tile, s.W(-11.5f, 43, 0), s.W(11.5f, 43, 0), 6, 4);
            foreach (float u in new[] { -21f, -11.5f, 11.5f, 21f }) { s.Box(k, white1, u - 1.3f, u + 1.3f, 0, Mathf.Abs(u) > 12 ? 29 : 45, -1.2f, 1); for (int j = 0; j < 7; j++) s.Box(k, j % 2 == 0 ? greenM : pinkM, u - 1, u + 1, 2 + j * 3.7f, 2.4f + j * 3.7f, -1.28f, -1.18f); Town.EuroStatue(k, white1, s.W(u, Mathf.Abs(u) > 12 ? 29 : 45, 0), 2.6f, -90, (int)(u + 30)); }
            foreach (float u in new[] { -16f, 0f, 16f }) { float w = u == 0 ? 5 : 3.6f, h = u == 0 ? 10 : 8; Opening(k, s, u, 0.4f, w, h, true, white1, PocketPet.Look.Wood("#4A3220"), 0.9f); Town.EuroPediment(k, white1, tile, s.W(u - w * 0.8f, h + 0.6f, -0.9f), s.W(u + w * 0.8f, h + 0.6f, -0.9f), w * 0.8f, 0.9f); k.Tube(gold, s.W(u, h + 1.6f, -0.95f), s.W(u, h + 1.6f, -1.05f), w * 0.2f, 14); }
            for (int i = 0; i < 9; i++) { float u = -8.4f + i * 2.1f; Opening(k, s, u, 28, 1.2f, 4.2f, true, white1, dark, 0.3f); Town.EuroStatue(k, white1, s.W(u, 28, -0.3f), 2, -90, i); } Rose(k, s, 0, 21, 4, white1, dark); Rose(k, s, 0, 38.6f, 3, white1, dark); foreach (int e in new[] { -1, 1 }) Rose(k, s, e * 16, 20.5f, 2.4f, white1, dark); s.Box(k, white1, -22.4f, 22.4f, 0, 0.4f, -2.4f, 0); s.Box(k, white1, -23, 23, 0, 0.2f, -3.2f, 0);
            Nave(k, s, white1, white1, 20.5f, 10.5f, 24, 38, 4, 92, true, 4); foreach (int e in new[] { -1, 1 }) { var side = s.In(e * 20.5f, 0, e < 0 ? 92 : 4, e < 0 ? 90 : -90); for (int i = 0; i < 4; i++) { Panels(k, side, 22 * i + 1.4f, 22 * i + 7.2f, 2, 22, 2.9f); Panels(k, side, 22 * i + 14.8f, 22 * i + 20.6f, 2, 22, 2.9f); } }
            // The crossing: an eight-sided drum with round windows, three great apses under half domes, and the dome itself.
            var c = s.W(0, 0, 118); var kd = K(116, 84); Vector3 Oct(float r, float y, int i) { float a = (i + 0.5f) * Mathf.PI / 4; return c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            void Ring8(Material m, float r, float y0, float y1, float r1 = -1) { if (r1 < 0) r1 = r; for (int i = 0; i < 8; i++) kd.Face(m, Oct(r, y0, i), Oct(r1, y1, i), Oct(r1, y1, i + 1), Oct(r, y0, i + 1), Vector2.one * 0.4f); }
            void Lid(Material m, float r, float y, float inner) { for (int i = 0; i < 8; i++) kd.Face(m, Oct(r, y, i), Oct(inner, y, i), Oct(inner, y, i + 1), Oct(r, y, i + 1), Vector2.one * 0.4f); }
            Ring8(white1, 28, 0, 40); Ring8(white1, 28.8f, 39.4f, 40.6f); Lid(white1, 28.8f, 40.6f, 26); Ring8(white1, 27, 40, 53); Ring8(white1, 28.4f, 53, 54.6f); Lid(white1, 28.4f, 54.6f, 20);
            for (int i = 0; i < 8; i++) { float a = (i + 1) * 45; var face = new Site(L, c + Quaternion.Euler(0, 90 - a, 0) * Vector3.forward * (27 * Mathf.Cos(Mathf.PI / 8)), 90 - a + 180); Rose(kd, face, 0, 47, 3.4f, white1, dark); Panels(kd, face, -9.4f, -4.6f, 41, 52.6f, 2.4f); Panels(kd, face, 4.6f, 9.4f, 41, 52.6f, 2.4f); }
            // Red tiles between eight white ribs, rising in a point: 45 m across.
            const int rings = 10; Vector3 D(float i, int j) { float f = j / (float)rings, r = 26.6f * Mathf.Cos(Mathf.Asin(f * 0.985f)), y = 54.6f + 34 * f; r = Mathf.Lerp(r, 26.6f * (1 - f), 0.12f); float a = (i + 0.5f) * Mathf.PI / 4; return c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            for (int i = 0; i < 8; i++) for (int j = 0; j < rings; j++) { kd.Quad(roof, D(i, j), D(i, j + 1), D(i + 1, j + 1), D(i + 1, j), new Vector2(0, j * 1.7f), new Vector2(0, j * 1.7f + 1.7f), new Vector2(10, j * 1.7f + 1.7f), new Vector2(10, j * 1.7f)); kd.Tube(white1, D(i, j), D(i, j + 1), 0.8f, 6, false); if (j == 2 || j == 5) { var m = (D(i, j) + D(i + 1, j)) / 2; kd.Box(dark, m, new Vector3(1, 1, 1), Quaternion.LookRotation(m - c), Vector2.one, true, true); } }
            var t = c + Vector3.up * 88; kd.Cyl(white1, t, 5.4f, 1.6f, 8); kd.Cyl(dark, t + Vector3.up * 1.6f, 2.5f, 8.5f, 8, false); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); kd.Box(white1, t + d * 3.4f + Vector3.up * 5, new Vector3(2.4f, 7.4f, 0.7f), -a * Mathf.Rad2Deg); } kd.Cyl(white1, t + Vector3.up * 10, 3.6f, 1, 8); kd.Cyl(white1, t + Vector3.up * 11, 3, 7, 8, false, 0.5f, 0.4f); kd.Dome(gold, t + Vector3.up * 19, 1.2f, 1.2f, 14, 5); kd.Dome(gold, t + Vector3.up * 19, 1.2f, -1.2f, 14, 5); kd.Box(gold, t + Vector3.up * 21.6f, new Vector3(0.16f, 3, 0.16f)); kd.Box(gold, t + Vector3.up * 22, new Vector3(0.16f, 0.16f, 1.5f));
            foreach (var (u, v) in new[] { (-30f, 118f), (30f, 118f), (0f, 148f) }) { var a = s.W(u, 0, v); kd.Cyl(white1, a, 17, 25, 8, false); kd.Cyl(white1, a + Vector3.up * 25, 17.8f, 1.2f, 8); kd.Dome(roof, a + Vector3.up * 26.2f, 16.4f, 11, 8, 4); for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4 + Mathf.PI / 8; var n = new Site(L, a + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * 15.75f, -g * Mathf.Rad2Deg - 90); Opening(kd, n, 0, 8, 2.2f, 12, true, white1, dark); Panels(kd, n, -5.6f, -2, 2, 23, 1.8f); Panels(kd, n, 2, 5.6f, 2, 23, 1.8f); } Solid(a.x - L.Origin.x - 15.7f, a.z - L.Origin.y - 6.5f, a.x - L.Origin.x + 15.7f, a.z - L.Origin.y + 6.5f); Solid(a.x - L.Origin.x - 11, a.z - L.Origin.y - 11, a.x - L.Origin.x + 11, a.z - L.Origin.y + 11); Solid(a.x - L.Origin.x - 6.5f, a.z - L.Origin.y - 15.7f, a.x - L.Origin.x + 6.5f, a.z - L.Origin.y + 15.7f); }
            Solid(90, 73, 142, 95); Solid(98, 66, 134, 102);
            // Giotto's bell tower and the baptistery with its golden doors.
            Belfry(K(2, 52), At(6, 50, 90), white1, white1, 7.2f, 82, 5, true, false); for (int f = 0; f < 4; f++) { var side = new Site(L, P(6, 0, 50) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -7.2f), f * 90); Panels(K(2, 52), side, -6.4f, 6.4f, 1.4f, 15, 2.6f); for (int i = 1; i < 5; i++) { Panels(K(2, 52), side, -6.4f, -4.9f, i * 16.4f + 1, i * 16.4f + 15, 1.5f); Panels(K(2, 52), side, 4.9f, 6.4f, i * 16.4f + 1, i * 16.4f + 15, 1.5f); } }
            var bk = K(-38, 84); var b = P(-38, 0, 84); bk.Cyl(white1, b, 14, 0.4f, 8); bk.Cyl(white1, b, 13, 18, 8, false); bk.Cyl(white1, b + Vector3.up * 18, 13.8f, 1, 8); bk.Cyl(white1, b + Vector3.up * 19, 13.2f, 8, 8, false, 0.5f, 2); bk.Cyl(white1, b + Vector3.up * 27, 1.6f, 3, 8); bk.Dome(gold, b + Vector3.up * 30, 0.6f, 1, 10, 4);
            for (int i = 0; i < 8; i++) { float g = i * Mathf.PI / 4 + Mathf.PI / 8; var n = new Site(L, b + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * 12.05f, -g * Mathf.Rad2Deg - 90); for (int j = -1; j <= 1; j++) Opening(bk, n, j * 3.1f, 9, 1.8f, 5, false, greenM, white1, 0.2f); Panels(bk, n, -4.7f, 4.7f, 14.6f, 17.6f, 2.4f); } foreach (var (dx, yaw) in new[] { (12.98f, -90f), (-12.98f, 90f) }) { var n = new Site(L, b + new Vector3(dx, 0, 0), yaw); }
            var gate = new Site(L, b + new Vector3(12.3f, 0, 0), -90); gate.Box(bk, white1, -2.6f, 2.6f, 0, 7.4f, -0.8f, 0.4f); gate.Box(bk, gold, -1.9f, 1.9f, 0.4f, 6.4f, -0.95f, -0.8f); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) { gate.Box(bk, M("#8A6A1C", 0.6f), e * 0.95f - 0.78f, e * 0.95f + 0.78f, 0.7f + i * 1.14f, 1.66f + i * 1.14f, -0.98f, -0.94f); bk.Dome(gold, gate.W(e * 0.95f, 1 + i * 1.14f, -0.98f), 0.26f, 0.4f, 6, 2); }
            Solid(-50, 79, -26, 89); Solid(-47, 75, -29, 93); Solid(-43, 72, -33, 96);
            Lamps(-54, 28, 170, 28, 9); Lamps(-54, 138, 170, 138, 9); Benches(20, 32, 90, 32, 4, 0); Cafes(20, 24, 80, 24, 8); Stroll(-52, 34, 172, 34); Stroll(-20, 24, -20, 140); Stroll(170, 24, 170, 140); Someone(-22, 0.02f, 66, 30); Someone(-21, 0.02f, 68, 200);
        }

        void Signoria()
        {
            Piazza(-61, -125.5f, 181, -64.5f, 10, "#8A8378", "#CFC6B4"); House(-61, -125, -30, -96, Look, 5, 311, 15); House(-61, -94, -30, -65, Grand, 4, 317, 15); House(150, -125, 181, -65, Look, 4, 331, 15);
            // Palazzo Vecchio: a stone cube under battlements with the tall tower standing out over its front.
            var stoneP = EuroTex.Stone("#B99C6E", 1.4f); var trim = EuroTex.Stone("#CDB48A"); var k = K(110, -96); const float x0 = 90, x1 = 142, z0 = -122, z1 = -74; B(k, stoneP, x0, x1, 0, 34, z0, z1); Solid(x0, z0, x1, z1); B(k, stoneP, x0 - 2, x1 + 2, 36.5f, 43, z0 - 2, z1 + 2);
            foreach (var (a, b) in new[] { (P(x0 - 2, 34, z1), P(x0 - 2, 34, z0)), (P(x0, 34, z0 - 2), P(x1, 34, z0 - 2)), (P(x1, 34, z1 + 2), P(x0, 34, z1 + 2)), (P(x1 + 2, 34, z0), P(x1 + 2, 34, z1)) }) { Town.EuroArches(k, stoneP, a, b, 2.6f, 14, 0.72f, 0.7f, 1, 2, null, trim); Merlons(k, stoneP, a + Vector3.up * 9, b + Vector3.up * 9, false, 1.7f, 2.2f); }
            var s = At(x0, -98, 90); foreach (float y in new[] { 13f, 24f }) { s.Box(k, trim, -24, 24, y - 0.9f, y - 0.4f, -0.4f, 0); for (int i = 0; i < 7; i++) Opening(k, s, -19.8f + i * 6.6f, y, 2.8f, 5.6f, false, trim, dark); } for (int i = 0; i < 6; i++) if (i != 3) s.Box(k, dark, -18.8f + i * 6.6f, -17.6f + i * 6.6f, 6.5f, 8.3f, -0.1f, 0.1f); Opening(k, s, 2, 0.6f, 4, 7, false, trim, PocketPet.Look.Wood("#4A3220"), 0.6f); s.Box(k, trim, -26, 26, 0, 0.6f, -3.4f, 0);
            var south = At((x0 + x1) / 2, z0, 0); for (int i = 0; i < 7; i++) foreach (float y in new[] { 13f, 24f }) Opening(k, south, -21 + i * 7, y, 2.8f, 5.6f, false, trim, dark);
            var tower = s.In(3, 0, 1.6f); tower.Box(k, stoneP, -3.6f, 3.6f, 43, 72, -3.6f, 3.6f); for (int f = 0; f < 4; f++) { var g = new Site(L, tower.W(0, 0, 0) + Quaternion.Euler(0, f * 90, 0) * new Vector3(0, 0, -4.8f), f * 90); Town.EuroArches(k, stoneP, g.W(-4.8f, 72, 0), g.W(4.8f, 72, 0), 1.8f, 4, 0.7f, 0.6f, 1, 1.2f, null, trim); Merlons(k, stoneP, g.W(-4.8f, 77.6f, 0.3f), g.W(4.8f, 77.6f, 0.3f), true, 1.2f, 1.8f); } tower.Box(k, stoneP, -4.8f, 4.8f, 73.8f, 77.6f, -4.8f, 4.8f);
            foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Cyl(stoneP, tower.W(a * 2.6f, 77.6f, b * 2.6f), 0.95f, 7.5f, 10, false); tower.Box(k, stoneP, -3.8f, 3.8f, 85, 86.4f, -3.8f, 3.8f); k.Cyl(lead, tower.W(0, 86.4f, 0), 4.8f, 6, 4, false, 0.5f, 0.1f); k.Dome(gold, tower.W(0, 92.3f, 0), 0.6f, 0.9f, 10, 4); k.Tube(white, tower.W(0, 58, -3.6f), tower.W(0, 58, -3.75f), 2.4f, 28); k.Tube(dark, tower.W(0, 58, -3.8f), tower.W(0, 59.8f, -3.8f), 0.08f, 5); k.Tube(dark, tower.W(0, 58, -3.8f), tower.W(1.1f, 58.5f, -3.8f), 0.08f, 5);
            // The Loggia: three great arches full of statues.
            const float lx0 = 34, lx1 = 76, lz = -109; Town.EuroArches(k, pale, P(lx1, 0, lz), P(lx0, 0, lz), 15, 3, 0.84f, 6.6f, 1, 1.2f, null, trim, true); B(k, pale, lx0, lx1, 14.6f, 15.4f, -125, lz); B(k, pale, lx0, lx1, 0, 15, -125.4f, -124.6f); B(k, pale, lx1 - 0.6f, lx1 + 0.6f, 0, 15, -125, lz - 0.2f); Town.EuroArches(k, pale, P(lx0, 0, lz - 0.1f), P(lx0, 0, -125), 15, 1, 0.8f, 6.6f, 1, 1.2f, null, trim, true); Town.EuroLedge(k, trim, P(lx0, 15.4f, lz), P(lx0, 15.4f, -125.4f), 1, 0.8f); Town.EuroLedge(k, trim, P(lx1, 15.4f, lz), P(lx0, 15.4f, lz), 1, 0.8f); k.Ground(slabs, L.R(lx0, -125, lx1, lz), 0.03f, 0.5f);
            Solid(lx0 - 0.6f, -125.5f, lx1 + 0.6f, -124.4f); Solid(lx1 - 0.6f, -125, lx1 + 0.6f, lz); Solid(lx0, -125, lx0 + 1.2f, -123.4f); for (int i = 0; i <= 3; i++) { float x = lx0 + i * 14; Solid(Mathf.Max(lx0, x - 1.1f), lz - 1.2f, Mathf.Min(lx1, x + 1.1f), lz); } for (int i = 0; i < 6; i++) { float x = lx0 + 6 + i * 6; k.Block(marble, P(x, 0, -120), new Vector3(1.8f, 1.8f, 1.8f)); Town.EuroStatue(k, i == 2 ? M("#3F5A4C", 0.5f) : marble, P(x, 1.8f, -120), 3.4f, 0, i); Solid(x - 0.9f, -120.9f, x + 0.9f, -119.1f); }
            // David at the door, Neptune in his fountain, the duke on his horse.
            foreach (float z in new[] { -89f, -104f }) { k.Block(marble, P(84.5f, 0, z), new Vector3(2.2f, 2.2f, 2.2f)); Town.EuroStatue(k, marble, P(84.5f, 2.2f, z), 5.4f, -90, z > -90 ? 1 : 2); Solid(83.4f, z - 1.1f, 85.6f, z + 1.1f); }
            Fountain(76, -80, 6, 0); Horse(K(20, -92), P(24, 0, -90), -90); Lamps(-20, -70, 80, -70, 5); Cafes(-22, -112, -22, -78, 5); Stroll(-24, -96, 82, -96); Stroll(10, -120, 10, -68);
        }

        /// A bronze rider on a tall stone foot.
        void Horse(Kit k, Vector3 at, float yaw)
        {
            var bronze = M("#4B5B4E", 0.5f); var q = Quaternion.Euler(0, yaw, 0); k.Block(pale, at, new Vector3(3.4f, 0.5f, 6.4f), yaw); k.Block(marble, at + Vector3.up * 0.5f, new Vector3(2.4f, 3.4f, 5.2f), yaw); var f = at + Vector3.up * 3.9f; Vector3 A(float x, float y, float z) => f + q * new Vector3(x, y, z);
            foreach (var (x, z) in new[] { (-0.4f, 1.1f), (0.4f, 1.3f), (-0.4f, -1.2f), (0.4f, -1) }) k.Tube(bronze, A(x, 0, z), A(x * 0.8f, 1.5f, z * 0.85f), 0.13f, 7, true, 0.2f); k.Tube(bronze, A(0, 1.75f, -1.3f), A(0, 1.8f, 1.2f), 0.58f, 12); k.Dome(bronze, A(0, 1.5f, 1.2f), 0.55f, 0.8f, 10, 4); k.Tube(bronze, A(0, 1.9f, 1.2f), A(0, 3, 2), 0.42f, 9, true, 0.24f); k.Tube(bronze, A(0, 3, 1.85f), A(0, 2.65f, 2.7f), 0.24f, 8, true, 0.15f); k.Tube(bronze, A(0, 1.9f, -1.3f), A(0, 0.7f, -1.9f), 0.16f, 6, true, 0.05f); Town.EuroStatue(k, bronze, A(0, 1.7f, 0), 2.6f, yaw, 1); foreach (int e in new[] { -1, 1 }) k.Tube(bronze, A(e * 0.4f, 2.3f, 0), A(e * 0.7f, 1.2f, 0.4f), 0.15f, 7);
            L.Solid(new Rect(at.x - 3.2f, at.z - 1.7f, 6.4f, 3.4f));
        }

        void Novella()
        {
            Piazza(-381, 19, -259, 144, 14); var k = K(-320, 110); var s = At(-320, 86, 0); var w = marble; s.Box(k, w, -19, 19, 0, 19, 0, 3); s.Box(k, w, -10, 10, 19, 30, 0, 3); s.Solid(-19.5f, 19.5f, -0.6f, 3); Panels(k, s, -18.5f, 18.5f, 11.5f, 18, 3); Panels(k, s, -9.6f, 9.6f, 20.5f, 29, 2.8f); Town.EuroPediment(k, w, roof, s.W(-10, 30, 0), s.W(10, 30, 0), 5, 3); Rose(k, s, 0, 24, 3.4f, w, dark);
            for (int i = 0; i < 7; i++) { float u = -16.2f + i * 5.4f; bool door = i == 3 || i == 1 || i == 5; Opening(k, s, u, 0.3f, i == 3 ? 4.2f : 3, i == 3 ? 9.4f : 8, false, greenM, door ? PocketPet.Look.Wood("#4A3220") : w, 0.5f); } foreach (int e in new[] { -1, 1 }) { k.Tube(w, s.W(e * 13.6f, 21, 0), s.W(e * 13.6f, 21, 1.2f), 3.4f, 20); Rose(k, s, e * 13.6f, 21, 2.6f, greenM, w); s.Box(k, w, e > 0 ? 10 : -18, e > 0 ? 18 : -10, 18.6f, 20, 0, 1.2f); } s.Box(k, greenM, -19, 19, 10.4f, 11, -0.4f, 0); s.Box(k, greenM, -19, 19, 18.6f, 19.2f, -0.5f, 0);
            Nave(k, s, EuroTex.Stone("#C8A878"), pale, 17, 9, 15, 24, 3, 50, true, 5); Belfry(K(-345, 128), At(-346, 126, 0), EuroTex.Stone("#B99866"), pale, 4, 44, 5, false, true);
            foreach (int e in new[] { -1, 1 }) { var kk = K(-320 + e * 34, 54); var at = P(-320 + e * 34, 0, 54); kk.Block(marble, at, new Vector3(2.2f, 1.2f, 2.2f)); kk.Cyl(marble, at + Vector3.up * 1.2f, 0.8f, 9, 4, false, 0.5f, 0.1f); Solid(-321.1f + e * 34, 52.9f, -318.9f + e * 34, 55.1f); } K(-320, 40).Ground(lawn, L.R(-345, 34, -295, 62), 0.025f, 0.1f); Trees(Town.EuroPlant.Cypress, 9, -374, 90, -374, 104, -374, 118, -266, 90, -266, 104, -266, 118); Benches(-345, 31, -295, 31, 4, 0); Cafes(-372, 26, -372, 70, 5); Lamps(-364, 24, -276, 24, 5); Stroll(-370, 76, -270, 76); Stroll(-290, 24, -290, 78);
        }

        void Croce()
        {
            Piazza(381, -125.5f, 465.5f, -64.5f, 12); var k = K(440, -95); var s = At(428, -95, 90); var w = marble; s.Box(k, w, -15, 15, 0, 17, 0, 2); s.Box(k, w, -7, 7, 17, 25, 0, 2); s.Solid(-15, 15, -0.6f, 2); Panels(k, s, -14.6f, 14.6f, 9, 16.4f, 2.8f); foreach (float u in new[] { -10.4f, 0f, 10.4f }) { Opening(k, s, u, 0.6f, 3, 6.4f, true, w, PocketPet.Look.Wood("#4A3220"), 0.6f); Town.EuroPediment(k, w, w, s.W(u - 4.4f, 17 + (u == 0 ? 8 : 0), 0), s.W(u + 4.4f, 17 + (u == 0 ? 8 : 0), 0), 5, 2); } Rose(k, s, 0, 20.4f, 2.8f, w, dark); s.Box(k, w, -17, 17, 0, 0.5f, -2.4f, 0);
            Nave(k, s, EuroTex.Stone("#C8A878"), pale, 13, 7, 13, 20, 2, 36, true, 4); Belfry(K(462, -115), At(459, -118, 0), EuroTex.Stone("#D8CDB6"), pale, 3.2f, 40, 5, true, true); Benches(392, -72, 392, -118, 4, 90); Lamps(400, -120, 400, -70, 3); Cafes(386, -120, 386, -70, 5); Stroll(410, -122, 410, -68);
        }

        /// The river: stone quays, five bridges, and the one with houses on it.
        void Arno()
        {
            var b = new List<Rect>(); b.Add(Bridge("Ponte alla Carraia", -388, 14, ArnoS, ArnoN, River0, 5, "#CDB48A")); b.Add(Bridge("Ponte Santa Trinita", -252, 14, ArnoS, ArnoN, River0, 3, "#D8C49A")); b.Add(Bridge("Ponte Vecchio", -68, 22, ArnoS, ArnoN, River0, 3, "#BFA06C", false)); b.Add(Bridge("Ponte alle Grazie", 188, 14, ArnoS, ArnoN, River0, 4, "#D8CDB6")); b.Add(Bridge("Ponte San Niccolò", 374, 14, ArnoS, ArnoN, River0, 3, "#CDBB98"));
            River(-800, 800, ArnoS, ArnoN, River0, b, true);
            // Ponte Vecchio: goldsmiths' shops down both sides, hung out over the water on wooden brackets, open in the middle.
            const float x0 = -79, x1 = -57; var k = K(-68, -232); string[] walls = { "#D9A052", "#C9764A", "#E3BC74", "#B9593F", "#E8D2A0", "#D08A4E" }, shutters = { "#4A5E45", "#6A4A30", "#7A3A2A" }; var beam = PocketPet.Look.Wood("#5A3A22"); int n = 0;
            foreach (int e in new[] { -1, 1 })
            {
                float inn = -68 + e * 5.6f, outer = -68 + e * 14.4f, a = Mathf.Min(inn, outer), c = Mathf.Max(inn, outer);
                for (float z = ArnoS; z < ArnoN - 1; z += 5)
                {
                    float zm = z + 2.5f; if (Mathf.Abs(zm + 232) < 6) continue; float h = 6 + n * 37 % 5 * 0.55f; var wall = EuroTex.Stucco(walls[n % walls.Length]); B(k, wall, a, c, 0, h, z, z + 5); foreach (float q in new[] { z + 0.8f, z + 4.2f }) k.Tube(beam, P(-68 + e * 11, -3.2f, q), P(-68 + e * 14.2f, -0.1f, q), 0.14f, 6); k.Gable(roof, wall, P((a + c) / 2, h, zm), 5, 8.8f, 1.6f, 90, 0.35f, 0.5f);
                    // The window over the river, the shop front on the street.
                    var o = new Site(L, P(outer, 0, zm), e < 0 ? 90 : -90); o.Box(k, white, -1.1f, 1.1f, 2.2f, 4.5f, -0.1f, 0); o.Box(k, dark, -0.95f, 0.95f, 2.35f, 4.35f, -0.13f, 0); foreach (int g in new[] { -1, 1 }) o.Box(k, M(shutters[n % 3]), g * 1.55f - 0.42f, g * 1.55f + 0.42f, 2.2f, 4.5f, -0.12f, 0);
                    var s = new Site(L, P(inn, 0, zm), e < 0 ? -90 : 90); s.Box(k, beam, -2.3f, 2.3f, 0, 3.3f, -0.12f, 0); s.Box(k, warm, -2, 0.7f, 0.9f, 2.8f, -0.15f, -0.1f); s.Box(k, Town.Fit.HouseGlass, -2, 0.7f, 0.9f, 2.8f, -0.24f, -0.2f); for (int g = 0; g < 9; g++) k.Dome(gold, s.W(-1.8f + g % 5 * 0.55f, 1.1f + g / 5 * 0.7f, -0.17f), 0.1f, 0.12f, 6, 2); s.Box(k, green, 1, 2, 0.1f, 2.6f, -0.17f, -0.1f); s.Box(k, M(shutters[(n + 1) % 3]), -2.4f, 2.4f, 2.95f, 3.3f, -0.9f, -0.05f); s.Box(k, white, -0.7f, 0.7f, 4, 5.4f, -0.1f, 0); s.Box(k, dark, -0.58f, 0.58f, 4.1f, 5.3f, -0.12f, 0);
                    Solid(a, z, c, z + 5); n++;
                }
                // The open middle, with three arches and a parapet to lean on.
                float edge = -68 + e * 10.8f; Town.EuroRailing(L, pale, P(edge, 0, -238), P(edge, 0, -226), 1.05f); Solid(edge - 0.25f, -238, edge + 0.25f, -226);
            }
            // The corridor that runs over the shops on the upstream side.
            var cor = EuroTex.Stucco("#DDBE84"); for (float z = ArnoS; z < ArnoN - 1; z += 20) { B(k, cor, -61.8f, -56.4f, 8.6f, 12, z, z + 20); for (int i = 0; i < 4; i++) foreach (float x in new[] { -61.8f, -56.4f }) B(k, dark, x - 0.05f, x + 0.05f, 9.8f, 11, z + 2 + i * 5, z + 3 + i * 5); } k.Gable(roof, cor, P(-59.1f, 12, -232), 80, 5.4f, 1, 90, 0.3f, 0.5f); foreach (float z in new[] { -238f, -232f, -226f }) B(k, cor, -58.4f, -57.6f, 0, 8.6f, z - 0.35f, z + 0.35f);
            var gondolier = new System.Random(3); for (int i = 0; i < 9; i++) { float x = -500 + i * 118; int g = i; Town.EuroThing(L, P(x, River0 + 0.25f, i % 2 == 0 ? -198 : -266), 6, 2, (kk, p) => Town.EuroRowboat(kk, p, 90, g % 2 == 0 ? "#7A3A2A" : "#2F5F7A", 6)); }
            Stroll(-540, -186, 540, -186); Stroll(-540, -278, 540, -278); Stroll(-69.5f, -280, -69.5f, -184); Stroll(-66.5f, -184, -66.5f, -280);
        }

        /// Palazzo Pitti: a cliff of rough stone, and the Boboli garden up behind it.
        void Pitti()
        {
            var rough = EuroTex.Stone("#B8925A", 1.6f); var trim = EuroTex.Stone("#C9A872"); var k = K(-320, -440); Piazza(-381, -400, -259, -360.5f, 14, "#A8977A"); const float z1 = -402; B(k, rough, -378, -262, 0, 13, -436, z1); B(k, rough, -378, -262, 13, 24.5f, -435, z1 - 0.8f); B(k, rough, -352, -288, 24.5f, 35.5f, -434, z1 - 1.6f); Solid(-378, -436, -262, z1);
            foreach (var (y, a, b, d) in new[] { (13f, -378f, -262f, 0.4f), (24.5f, -378f, -262f, -0.4f), (35.5f, -352f, -288f, -1.2f) }) { Town.EuroLedge(k, trim, P(b, y - 0.8f, z1 + d - 0.4f), P(a, y - 0.8f, z1 + d - 0.4f), 0.9f, 0.6f); Town.EuroBalusters(k, trim, P(a, y + 0.1f, z1 + d - 0.3f), P(b, y + 0.1f, z1 + d - 0.3f), 1.1f, true); }
            for (int f = 0; f < 3; f++) { var s = new Site(L, P(-320, f * 11.7f, z1 - f * 0.8f), 180); int n = f == 2 ? 7 : 13; for (int i = 0; i < n; i++) { float u = (i - (n - 1) / 2f) * 8.8f; if (f == 0 && i == 6) continue; Opening(k, s, u, f == 0 ? 2.4f : 2.2f, 3.4f, 7.6f, false, trim, dark, 0.6f); } } Opening(k, new Site(L, P(-320, 0, z1), 180), 0, 0.2f, 5, 9.4f, false, trim, PocketPet.Look.Wood("#4A3220"), 0.8f); foreach (int e in new[] { -1, 1 }) B(k, roof, -320 + e * 45 - 13, -320 + e * 45 + 13, 24.5f, 25, -434, -404);
            // The garden: gravel walks, clipped hedges, a pool with an island, cypresses.
            var kg = K(-320, -490); kg.Ground(lawn, L.R(-381, -546, -259, -438), 0.015f, 0.1f); kg.Ground(gravel, L.R(-325, -546, -315, -438), 0.024f, 0.3f); kg.Ground(gravel, L.R(-381, -497, -259, -487), 0.026f, 0.3f); kg.Ground(gravel, L.R(-381, -446, -259, -438), 0.027f, 0.3f); foreach (float x in new[] { -379f, -261f }) kg.Ground(gravel, L.R(x - 2, -546, x + 2, -438), 0.025f, 0.3f); var hedge = Surf.Get("leaves", "#4E6B38") ?? M("#4E6B38", 0.05f);
            foreach (int ex in new[] { -1, 1 }) foreach (var (za, zb) in new[] { (-483f, -450f), (-540f, -501f) }) { float a = -320 + ex * 9, c = -320 + ex * 54, l0 = Mathf.Min(a, c), l1 = Mathf.Max(a, c); foreach (float z in new[] { za, zb }) { B(kg, hedge, l0, l1, 0, 1.2f, z - 0.5f, z + 0.5f); Solid(l0, z - 0.5f, l1, z + 0.5f); } foreach (float x in new[] { l0, l1 }) { B(kg, hedge, x - 0.5f, x + 0.5f, 0, 1.2f, za, zb); Solid(x - 0.5f, za, x + 0.5f, zb); } Trees(Town.EuroPlant.Lemon, 3.4f, l0 + 8, za + 8, l1 - 8, za + 8, l0 + 8, zb - 8, l1 - 8, zb - 8); Trees(Town.EuroPlant.Olive, 5, (l0 + l1) / 2, (za + zb) / 2); }
            Fountain(-320, -492, 6.5f, 0); for (float z = -540; z < -448; z += 9) if (Mathf.Abs(z + 492) > 8) Trees(Town.EuroPlant.Cypress, 11, -327.5f, z, -312.5f, z); foreach (float z in new[] { -470f, -516f }) foreach (int e in new[] { -1, 1 }) { float x = -320 + e * 5.4f; kg.Block(marble, P(x, 0, z), new Vector3(1, 1.2f, 1)); Town.EuroStatue(kg, marble, P(x, 1.2f, z), 2.4f, -e * 90, (int)z); Solid(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f); }
            Stroll(-322, -542, -322, -442); Stroll(-376, -492, -330, -492); Stroll(-372, -380, -268, -380); Lamps(-372, -364, -268, -364, 5);
        }

        /// The terrace on the hill, the whole city in front of it.
        void Michelangelo()
        {
            float y = Height(HillX, HillZ); var k = K(HillX, HillZ); var at = P(HillX, y, HillZ); k.Cyl(slabs, at - Vector3.up * 0.2f, 27, 0.24f, 40); k.Ring(pale, at - Vector3.up * 3, 27, 3, 40); var bronze = M("#4B6B58", 0.5f);
            for (int i = 0; i < 12; i++) { float a = (18 + i * 12) * Mathf.Deg2Rad, b = (30 + i * 12) * Mathf.Deg2Rad; Vector3 p = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 26.2f, q = at + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 26.2f; Town.EuroRailing(L, pale, p, q, 1.05f); for (int j = 0; j < 8; j++) { var m = Vector3.Lerp(p, q, (j + 0.5f) / 8); L.Solid(new Rect(m.x - 0.4f, m.z - 0.4f, 0.8f, 0.8f)); } }
            k.Block(pale, at, new Vector3(6, 0.5f, 6)); k.Block(marble, at + Vector3.up * 0.5f, new Vector3(3, 4, 3)); Town.EuroStatue(k, bronze, at + Vector3.up * 4.5f, 6, 0, 1); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 + 0.785f; var c = at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 3.2f; k.Block(marble, c, new Vector3(1.6f, 1.6f, 1.6f)); Town.EuroStatue(k, bronze, c + Vector3.up * 1.6f, 2, -a * Mathf.Rad2Deg + 90, i); } Solid(HillX - 3.2f, HillZ - 3.2f, HillX + 3.2f, HillZ + 3.2f);
            for (int i = 0; i < 5; i++) { float a = (40 + i * 25) * Mathf.Deg2Rad; Town.EuroBenchAt(L, at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 22, 90 - (40 + i * 25), false); Town.EuroLamp(L, at + new Vector3(Mathf.Cos(a + 0.2f), 0, Mathf.Sin(a + 0.2f)) * 24, 1); } for (int i = 0; i < 4; i++) Town.EuroCafe(L, at + new Vector3(-16 + i * 5, 0, -15), i * 30, "#D8B24A", false);
            var r = new System.Random(8); for (int i = 0; i < 60; i++) { float g = (float)r.NextDouble() * 6.28f, d = 36 + (float)r.NextDouble() * 74, x = HillX + Mathf.Cos(g) * d, z = HillZ + Mathf.Sin(g) * d; if (!Ground.Contains(new Vector2(x, z)) || z > -572 || z < -786 || L.OnRoad(new Vector2(L.Origin.x + x, L.Origin.y + z)) || L.NearWay(new Vector2(L.Origin.x + x, L.Origin.y + z), 4) != null) continue; Trees(i % 3 == 0 ? Town.EuroPlant.Cypress : Town.EuroPlant.Olive, i % 3 == 0 ? 10 : 4.5f, x, z); }
            Someone(HillX - 6, y, HillZ + 21, 10); Someone(HillX + 5, y, HillZ + 22, -15);
        }

        /// The station here is a long low modern front of brown stone with a waterfall of glass.
        protected override Material HallWall => EuroTex.Stone("#B89A6C"); protected override float HallHigh => 14;
        protected override void Front(Kit k, float x0, float x1, float z, float H)
        {
            for (int i = 0; i < 9; i++) B(k, HallWall, x0, x1, 9.1f + i * 0.62f, 9.55f + i * 0.62f, z - 0.16f, z); B(k, HallTrim, x0 - 1, x1 + 1, H, H + 1.1f, z - 1.6f, z + 1.4f); for (int i = 0; i < 7; i++) { float x = SX - 13.5f + i * 4.5f; B(k, glass, x - 1.9f, x + 1.9f, 9.2f, H, z - 0.5f, z - 0.4f); B(k, steel, x - 2.25f, x - 1.95f, 9, H + 1.4f, z - 0.8f, z - 0.3f); } B(k, steel, SX + 15.45f, SX + 15.75f, 9, H + 1.4f, z - 0.8f, z - 0.3f);
            Letters(P(SX - 36, 11.4f, z - 0.24f), 180, "FIRENZE S.M.N.", "#3B3128", 24, 1.5f); Letters(P(SX + 36, 11.4f, z - 0.24f), 180, "STAZIONE", "#3B3128", 18, 1.5f);
        }

        protected override void Spots()
        {
            Counter("espresso", -250, -130, "CAFFÈ RIVOIRE", "#F6EBD2", "#5A2A22"); Counter("gelato", -72, -170, "GELATERIA SANTA TRINITA", "#FFFFFF", "#B8455A"); Counter("pizza", -166, 90, "TRATTORIA MARIO", "#F6EBD2", "#2E5B3A"); Counter("espresso", 180, 160, "CAFFÈ DEL DUOMO", "#F6EBD2", "#3B2A1E"); Counter("gelato", -262, -290, "GELATERIA SAN JACOPO", "#FFFFFF", "#2F6B7A"); Counter("pizza", 372, -56, "PIZZERIA SANTA CROCE", "#F6EBD2", "#8E3A32");
            Doors["home6"] = FrontDoor(-155, -176, Aurelia.HomeNames[6], "#FFFFFF", "#3B2A1E", true); Stroll(-540, 146, 540, 146); Stroll(-63, 150, -63, 430); Stroll(-247, -184, -247, 140); Stroll(183, -180, 183, 430);
        }
    }
}
