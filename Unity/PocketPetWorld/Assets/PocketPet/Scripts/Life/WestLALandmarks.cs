using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The places everyone knows in Los Angeles. The big shape of each one is a piece of its own that you see from across the city;
    /// what lies round it at eye level goes up when you come near.
    public partial class Town
    {
        void PlanLaKeep(West.Cell c)
        {
            var r = c.R; float T = West.TownY; void Big(float up, System.Func<Town, IEnumerator> make) => Put(c.Name, r.xMin, r.yMin, r.xMax, r.yMax, up, T, make); void Close(System.Func<Town, IEnumerator> make) => Put(c.Name + " close", r.xMin, r.yMin, r.xMax, r.yMax, 240, T, make);
            switch (c.Name)
            {
                case "Beverly Hills golf course": Close(t => t.LaGolfSteps(r)); break;
                case "Westwood campus": Big(1500, t => t.LaCampusSteps(r)); break;
                case "Museum row": Big(700, t => t.LaMuseumSteps(r)); break;
                case "Movie studio": Big(1200, t => t.LaStudioSteps(r)); break;
                case "MacArthur Park": Close(t => t.LaLakeParkSteps(r)); break;
                case "Exposition Park": Big(1200, t => t.LaStadiumSteps(r)); break;
                case "Pershing Square": Big(700, t => t.LaPershingSteps(r)); break;
                case "City Hall": Big(3000, t => t.LaCityHallSteps(r)); break;
                case "Concert hall": Big(1400, t => t.LaConcertSteps(r)); break;
                case "Union Station": Big(1400, t => t.LaStationSteps(r)); break;
                case "Arena": Big(1200, t => t.LaArenaSteps(r)); break;
                case "Chinese Theatre": Big(900, t => t.LaPagodaSteps(r)); break;
                case "Record tower": Big(2000, t => t.LaRecordSteps(r)); break;
                case "Dome cinema": Big(900, t => t.LaDomeSteps(r)); break;
                case "Library Tower": Big(4200, t => t.LaLibrarySteps(r)); break;
                default: PlanLaMore(c); break;
            }
        }

        /// The sign on its hill, the observatory, the stars in the sidewalk of Hollywood Boulevard.
        void PlanLaSights()
        {
            Put("Hollywood sign", -1680, 2280, -1600, 2430, 4600, 0, t => t.LaSignSteps()).Hi = 1e5f; Put("Observatory", -1630, 2800, -1540, 2900, 4600, 0, t => t.LaObservatorySteps()).Hi = 1e5f;
            for (float z = 2094; z < 2900; z += 40) foreach (int e in new[] { -1, 1 }) { float a = z; int side = e; Put("Walk of Fame", -1180 + (e < 0 ? -13 : 8), z, -1180 + (e < 0 ? -8 : 13), z + 40, 110, West.TownY, t => t.LaStarSteps(a, side)); }
        }

        static void Wide(Kit k, Material m, float x, float y, float z, float w, float h, float d) => k.Box(m, V(x, y + h / 2, z), V(w, h, d), 0, 0.5f, true, true);
        IEnumerator Done(Kit k, Kit lit, CityFronts fronts, string name) { var close = CloseFrontsSteps(fronts, k, lit, name); while (close.MoveNext()) yield return null; }
        /// The same for a room: its lamps, neon and lit shelves burn by day too.
        IEnumerator DoneInside(Kit k, Kit lit, CityFronts fronts, string name) { lit.Build(root, name + " lamps", false, true); return Done(k, new Kit(), fronts, name); }
        void RoomLight(Vector3 at, float range, float power, string hex) { var l = new GameObject("Room light").AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.localPosition = at; l.type = LightType.Point; l.range = range; l.intensity = power; l.color = Shapes.Hex(hex); l.shadows = LightShadows.None; }
        /// A sheet of metal, stone or cloth you can see from both sides.
        static void Sheet(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { float w = (b - a).magnitude / 2, h = (d - a).magnitude / 2; k.Quad(m, a, b, c, d, Vector2.zero, new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h)); k.Quad(m, d, c, b, a, new Vector2(0, h), new Vector2(w, h), new Vector2(w, 0), Vector2.zero); }

        // ---------- Hollywood ----------

        IEnumerator LaStarSteps(float z0, int side)
        {
            var k = new Kit { Chart = true }; var dark = Sf("slabs", "#3A3B40"); var pink = Pt("#D98A8E", 0.5f); var brass = Pt("#D9B24A", 0.8f); float x0 = side < 0 ? -1192.4f : -1171.2f; k.Ground(dark, Rect.MinMaxRect(x0, z0, x0 + 3.6f, z0 + 40), 0.142f);
            int n = 0; for (float z = z0 + 1.2f; z < z0 + 39; z += 2.1f, n++)
            {
                var c = V(x0 + (n % 2 == 0 ? 1 : 2.6f), 0.15f, z); float turn = side < 0 ? Mathf.PI : 0;
                foreach (var (m, big, y) in new[] { (brass, 0.72f, 0f), (pink, 0.66f, 0.004f) })
                    for (int i = 0; i < 10; i++) { float a = turn + i * Mathf.PI / 5, b = a + Mathf.PI / 5, ra = i % 2 == 0 ? big : big * 0.42f, rb = i % 2 == 0 ? big * 0.42f : big; Vector3 p = c + V(Mathf.Cos(a) * ra, y, Mathf.Sin(a) * ra), q = c + V(Mathf.Cos(b) * rb, y, Mathf.Sin(b) * rb), o = c + Vector3.up * y; k.Quad(m, o, q, p, o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                k.Disc(brass, c + Vector3.up * 0.008f, 0.12f, 10);
            }
            var steps = k.BuildSteps(root, "Stars", false, true); while (steps.MoveNext()) yield return null;
        }

        /// Nine white letters fourteen metres high on the hill, each on its own frame of poles.
        IEnumerator LaSignSteps()
        {
            var k = new Kit { Chart = true }; var white = Pt("#F7F5EF", 0.25f); var steel = Pt("#8E9498", 0.4f); const float H = 14, W = 9.4f, S = 2.1f; float z = 2282; int n = 0;
            foreach (char ch in "HOLLYWOOD")
            {
                float w = ch == 'W' ? 13 : ch == 'L' ? 8 : W, lean = new[] { 0, 1.2f, -0.6f, 0.4f, 1.6f, -0.4f, 0.8f, 0, 1 }[n++]; float x = -1642 + lean, y = West.Ground(x, z + w / 2) + 2.2f;
                void Bar(float z0, float y0, float z1, float y1) { var a = V(x, y + y0, z + z0); var b = V(x, y + y1, z + z1); var d = b - a; k.Box(white, (a + b) / 2, V(0.5f, d.magnitude, S), Quaternion.LookRotation(Vector3.Cross(V(1, 0, 0), d.normalized), d.normalized), Vector2.one * 0.5f, true, true); }
                switch (ch)
                {
                    case 'H': Bar(1, 0, 1, H); Bar(w - 1, 0, w - 1, H); Bar(1, H / 2, w - 1, H / 2); break;
                    case 'O': Bar(1, 2, 1, H - 2); Bar(w - 1, 2, w - 1, H - 2); Bar(2.4f, 1, w - 2.4f, 1); Bar(2.4f, H - 1, w - 2.4f, H - 1); Bar(1, 2.4f, 2.8f, 0.8f); Bar(w - 1, 2.4f, w - 2.8f, 0.8f); Bar(1, H - 2.4f, 2.8f, H - 0.8f); Bar(w - 1, H - 2.4f, w - 2.8f, H - 0.8f); break;
                    case 'L': Bar(1, 0, 1, H); Bar(1, 1, w, 1); break;
                    case 'Y': Bar(w / 2, 0, w / 2, H * 0.46f); Bar(w / 2, H * 0.44f, 1, H); Bar(w / 2, H * 0.44f, w - 1, H); break;
                    case 'W': Bar(1, H, w * 0.28f, 0); Bar(w * 0.28f, 0, w / 2, H * 0.7f); Bar(w / 2, H * 0.7f, w * 0.72f, 0); Bar(w * 0.72f, 0, w - 1, H); break;
                    case 'D': Bar(1, 0, 1, H); Bar(1, 1, w - 3, 1); Bar(1, H - 1, w - 3, H - 1); Bar(w - 1, 3, w - 1, H - 3); Bar(w - 3.4f, 1, w - 1, 3.4f); Bar(w - 3.4f, H - 1, w - 1, H - 3.4f); break;
                }
                foreach (float o in new[] { 1.2f, w - 1.2f }) { float g = West.Ground(x - 5, z + o); k.Tube(steel, V(x - 0.4f, y + H * 0.7f, z + o), V(x - 5, g - 0.3f, z + o), 0.16f, 6); k.Tube(steel, V(x - 0.4f, y - 4, z + o), V(x - 0.4f, y + H, z + o), 0.14f, 6); }
                z += w + 4.2f; yield return null;
            }
            var steps = k.BuildSteps(root, "Sign", false, true); while (steps.MoveNext()) yield return null;
        }

        /// The white observatory with its three copper domes, on its terrace over the city.
        IEnumerator LaObservatorySteps()
        {
            var k = new Kit { Chart = true }; float cx = -1590, cz = 2850, y = 0; for (float x = cx - 26; x <= cx + 26; x += 13) for (float z = cz - 40; z <= cz + 40; z += 10) y = Mathf.Max(y, West.Ground(x, z)); y += 0.6f; var white = Sf("stucco", "#F1ECDF"); var stone = Sf("ashlar", "#E2DACA"); var copper = Pt("#4E6A60", 0.55f); var glass = Pt("#2E3A40", 0.7f);
            void Drum(float x, float z, float r, float h, float dome) { k.Cyl(white, V(x, y, z), r, h, 28); k.Ring(stone, V(x, y + h - 0.7f, z), r + 0.35f, 0.7f, 28); k.Cyl(white, V(x, y + h, z), r * 0.9f, 1.4f, 28); k.Dome(copper, V(x, y + h + 1.4f, z), r * 0.88f, dome, 28, 8); for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 7; k.Box(glass, V(x + Mathf.Cos(a) * r, y + h * 0.5f, z + Mathf.Sin(a) * r), V(0.12f, h * 0.55f, 0.9f), -a * Mathf.Rad2Deg, 0.5f, true, true); } }
            // The terrace stands on its own walls down the hill.
            k.Block(stone, V(cx, y - 34, cz), V(50, 34, 84)); Drum(cx, cz, 10.5f, 9.5f, 9); Wide(k, white, cx - 3, y, cz - 21, 12, 7, 24); Wide(k, white, cx - 3, y, cz + 21, 12, 7, 24); yield return null; Drum(cx, cz - 34, 5.6f, 7.6f, 5); Drum(cx, cz + 34, 5.6f, 7.6f, 5);
            foreach (int e in new[] { -1, 1 }) { Wide(k, stone, cx - 3, y + 6.4f, cz + e * 21, 12.6f, 0.8f, 24); for (int i = 0; i < 6; i++) k.Box(glass, V(cx + 3.05f, y + 3.4f, cz + e * (12 + i * 3.8f)), V(0.1f, 4, 1.5f), 0, 0.5f, true, true); }
            for (int i = 0; i < 28; i++) { float z = cz - 41 + i * 3.04f; k.Block(white, V(cx + 24.6f, y, z), V(0.5f, 1.1f, 0.5f)); } Wide(k, stone, cx + 24.6f, y + 1.05f, cz, 0.6f, 0.2f, 84); k.Cyl(white, V(cx + 14, y, cz), 1.7f, 1.4f, 6); k.Cyl(white, V(cx + 14, y + 1.4f, cz), 0.9f, 11, 6, true, 0.5f, 0.25f);
            var steps = k.BuildSteps(root, "Observatory", true, true); while (steps.MoveNext()) yield return null;
        }

        /// The Chinese Theatre: a forecourt of signed slabs between curved walls, red columns and a bronze-green roof ninety feet up.
        IEnumerator LaPagodaSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); float cz = r.center.y, front = r.xMax, back = front - 30; var fronts = OpenFronts(Rect.MinMaxRect(r.xMin + 15, cz - 21, front, cz + 21)); fronts.Pick = HollywoodPick; var wall = Sf("ashlar", "#C9B08A"); var red = Pt("#A8281E", 0.45f); var gold = Pt("#D9B24A", 0.75f); var tile = Sf("rooftile", "#4F7A62", 1); var dark = Pt("#2A1512", 0.4f);
            k.Ground(Sf("slabs", "#BDB6A8"), Rect.MinMaxRect(back, cz - 20.5f, front, cz + 20.5f), 0.03f); Wide(k, wall, back - 19, 0, cz, 38, 15, 40); Solids.Add(Rect.MinMaxRect(back - 38, cz - 20, back, cz + 20));
            // The entrance pavilion, its two great columns and the roof that sweeps up at the corners.
            Wide(k, wall, back + 2, 0, cz, 4, 19, 24); foreach (int e in new[] { -1, 1 }) { k.Cyl(red, V(back + 5.4f, 0, cz + e * 5.2f), 1.05f, 15.4f, 20); k.Cyl(gold, V(back + 5.4f, 15.2f, cz + e * 5.2f), 1.3f, 0.7f, 20); k.Cyl(Sf("concrete", "#8E8272"), V(back + 5.4f, 0, cz + e * 5.2f), 1.4f, 0.8f, 20); Solids.Add(new Rect(back + 4, cz + e * 5.2f - 1.4f, 2.8f, 2.8f)); } Solids.Add(Rect.MinMaxRect(back, cz - 12, back + 4, cz + 12));
            Vector3 Eave(float u, float v) { float e = Mathf.Abs(u); return V(back + 3 + v * 7.5f, 17.2f + (1 - v) * 9.4f * Mathf.Pow(1 - v, 0.5f) + e * e * e * 2.6f * v, cz + u * (4 + v * 9.6f)); }
            const int N = 12; for (int i = 0; i < N; i++) for (int j = 0; j < 5; j++) { float u0 = -1 + i * 2f / N, u1 = u0 + 2f / N, v0 = j / 5f, v1 = v0 + 0.2f; Sheet(k, tile, Eave(u0, v0), Eave(u1, v0), Eave(u1, v1), Eave(u0, v1)); } for (int i = 0; i < N; i++) k.Tube(gold, Eave(-1 + i * 2f / N, 1), Eave(-1 + (i + 1) * 2f / N, 1), 0.16f, 6, false); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 5; j++) k.Tube(gold, Eave(e, j / 5f), Eave(e, (j + 1) / 5f), 0.2f, 6, false); k.Cyl(gold, V(back + 3, 26.4f, cz), 0.3f, 3.4f, 8, true, 0.5f, 0.05f);
            // Under the roof: a red ceiling from the wall out to the eave, painted rafters with gold ends, brackets on the columns.
            Vector3 Seat(float u) => V(back + 4, 17.9f, cz + u * 12); for (int i = 0; i < N; i++) { float u0 = -1 + i * 2f / N, u1 = u0 + 2f / N; var down = Vector3.down * 0.16f; Sheet(k, red, Seat(u0), Seat(u1), Eave(u1, 1) + down, Eave(u0, 1) + down); } for (int i = 0; i <= 24; i++) { float u = -1 + i / 12f; var tip = Eave(u, 1) + Vector3.down * 0.34f; k.Tube(i % 2 == 0 ? tile : gold, Seat(u) + Vector3.down * 0.2f, tip, 0.13f, 6); k.Tube(gold, tip, tip + (tip - Seat(u)).normalized * 0.12f, 0.17f, 8); }
            k.Box(tile, V(back + 5.2f, 16.9f, cz), V(1.5f, 0.8f, 22), 0, 0.5f, true, true); k.Box(gold, V(back + 5.97f, 16.9f, cz), V(0.05f, 0.3f, 21), 0, 0.5f, true, true); for (int i = 0; i < 9; i++) k.Box(red, V(back + 6.1f, 17.35f, cz - 10 + i * 2.5f), V(1.7f, 0.5f, 0.5f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) k.Tube(red, V(back + 5.4f, 15.6f, cz + e * 5.2f), V(back + 9.6f, 17.1f, cz + e * 5.2f), 0.2f, 8);
            yield return null;
            // The dragon in stone between the columns, the doors under it.
            k.Box(Sf("ashlar", "#A89878"), V(back + 4.06f, 10.6f, cz), V(0.2f, 7, 7), 0, 0.5f, true, true); { Vector3 was = V(back + 4.35f, 7.8f, cz); for (int i = 1; i <= 22; i++) { float t = i / 22f; var q = V(back + 4.35f, 7.8f + t * 5.6f, cz + Mathf.Sin(t * 13) * 2.4f * (1 - t * 0.35f)); k.Tube(wall, was, q, 0.34f * (1.1f - t * 0.5f), 8); was = q; } k.Dome(wall, was, 0.5f, 0.6f, 10, 3); }
            for (int i = 0; i < 4; i++) k.Box(dark, V(back + 4.08f, 1.7f, cz - 3.9f + i * 2.6f), V(0.16f, 3.2f, 2.2f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) foreach (int e in new[] { -1, 1 }) k.Box(gold, V(back + 4.2f, 1.6f, cz - 3.9f + i * 2.6f + e * 0.16f), V(0.06f, 0.7f, 0.06f));
            k.Box(red, V(back + 4.1f, 5.2f, cz), V(0.5f, 1.3f, 10), 0, 0.5f, true, true); Sign(V(back + 4.4f, 5.2f, cz), 90, "CHINESE THEATRE", "#A8281E", 9, 1.1f, root);
            // The forecourt's walls, stepping down to the street, each with a little roofed tower.
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = 0; i < 3; i++) { float x0 = back + 4 + i * 8.4f, h = 11 - i * 2.4f; k.Block(wall, V(x0 + 4.2f, 0, cz + e * (18.6f - (2 - i) * 1.2f)), V(8.4f, h, 1)); k.Block(tile, V(x0 + 4.2f, h, cz + e * (18.6f - (2 - i) * 1.2f)), V(8.6f, 0.45f, 1.9f)); Solids.Add(Rect.MinMaxRect(x0, cz + e * (18.6f - (2 - i) * 1.2f) - 0.5f, x0 + 8.4f, cz + e * (18.6f - (2 - i) * 1.2f) + 0.5f)); }
                k.Block(wall, V(front - 1.8f, 0, cz + e * 18.4f), V(2.6f, 8, 2.6f)); k.Cyl(tile, V(front - 1.8f, 8, cz + e * 18.4f), 2.6f, 2.2f, 4, true, 0.5f, 0.1f); Solids.Add(new Rect(front - 3.1f, cz + e * 18.4f - 1.3f, 2.6f, 2.6f));
                // The stone dogs that guard the doors.
                var d = V(back + 9, 0, cz + e * 8.6f); k.Block(wall, d, V(1.5f, 1.2f, 1.5f)); k.Dome(stoneDog, d + V(0, 1.2f, 0), 0.62f, 1.5f, 12, 5); k.Dome(stoneDog, d + V(0.35f, 2.3f, 0), 0.46f, 0.75f, 12, 5); Solids.Add(new Rect(d.x - 0.75f, d.z - 0.75f, 1.5f, 1.5f));
            }
            fronts.Details.Add(g =>
            {
                // Hands, shoes and names pressed into the slabs.
                string[] tint = { "#A8B0A0", "#C9A890", "#B8A8B4", "#D0C2A0", "#9FB0B8" }; for (int i = 0; i < 9; i++) for (int j = 0; j < 7; j++) { if (i > 5 && j == 3) continue; var c = V(back + 12.4f + j * 2.2f, 0.036f, cz - 13 + i * 3.25f); g.Box(Sf("concrete", tint[(i * 3 + j) % 5]), c, V(1.8f, 0.012f, 2.6f)); foreach (int e in new[] { -1, 1 }) { g.Disc(dark, c + V(0.3f, 0.009f, e * 0.42f), 0.1f, 8); for (int f = 0; f < 4; f++) g.Box(dark, c + V(0.12f, 0.008f, e * 0.42f - 0.09f + f * 0.06f), V(0.13f, 0.004f, 0.025f)); g.Box(dark, c + V(-0.45f, 0.008f, e * 0.25f), V(0.3f, 0.004f, 0.11f)); } g.Box(dark, c + V(0.62f, 0.008f, 0), V(0.05f, 0.004f, 1.5f)); }
            });
            for (int i = 0; i < 3; i++) foreach (int e in new[] { -1, 1 }) GlobeLamp(k, V(back + 11 + i * 7, 0, cz + e * 14.6f), 3.6f); var done = Done(k, lit, fronts, "Chinese Theatre"); while (done.MoveNext()) yield return null;
        }
        static readonly Material stoneDog = Surf.Get("concrete", "#8E9A86"); // the lion dogs of the Chinese Theatre

        /// Thirteen round floors like a stack of records, a needle on the roof.
        IEnumerator LaRecordSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var c = V(r.xMin + 26, 0, r.center.y + 8); var fronts = OpenFronts(new Rect(c.x - 20, c.z - 20, 40, 40)); fronts.Pick = HollywoodPick; var white = Pt("#F1EEE4", 0.4f); var glass = Pt("#38444C", 0.8f); var fin = Pt("#D8D2C4", 0.4f); var frame = Pt("#8E959A", 0.5f);
            k.Disc(Sf("slabs", "#C9C2B4"), c + Vector3.up * 0.03f, 19, 36); k.Cyl(glass, c, 8.6f, 4.4f, 32); k.Cyl(white, c + Vector3.up * 4.4f, 12, 0.6f, 40); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; k.Cyl(white, c + V(Mathf.Cos(a) * 11, 0, Mathf.Sin(a) * 11), 0.14f, 4.4f, 8); }
            for (int f = 0; f < 12; f++) { float y = 5 + f * 3.4f; k.Cyl(white, c + Vector3.up * y, 9.8f, 1.1f, 36, false); k.Cyl(glass, c + Vector3.up * (y + 1.1f), 9.6f, 2, 36, false); k.Cyl(white, c + Vector3.up * (y + 3.05f), 11.3f, 0.35f, 36); if (f % 4 == 3) yield return null; } for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Box(fin, c + V(Mathf.Cos(a) * 9.7f, 25.5f, Mathf.Sin(a) * 9.7f), V(0.34f, 41, 0.12f), -a * Mathf.Rad2Deg); }
            float top = 45.8f; k.Cyl(white, c + Vector3.up * top, 9.8f, 1.2f, 36); k.Cyl(fin, c + Vector3.up * (top + 1.2f), 5, 3, 24); k.Cyl(white, c + Vector3.up * (top + 4.2f), 1.4f, 24, 10, true, 0.5f, 0.12f); lit.Dome(Shapes.Glow(Shapes.Hex("#FF4A3C")), c + Vector3.up * (top + 28), 0.35f, 0.6f, 8, 3); foreach (var (w, d) in new[] { (8.6f, 3.6f), (6.1f, 6.1f), (3.6f, 8.6f) }) Solids.Add(new Rect(c.x - w, c.z - d, w * 2, d * 2));
            Sign(V(c.x + 12.1f, 5, c.z), 90, "VINE RECORDS", "#1D2026", 7, 0.8f, root); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.3f; if (i % 2 == 0) Palm(c + V(Mathf.Cos(a) * 16, 0, Mathf.Sin(a) * 16), 9 + i % 3); else GlobeLamp(k, c + V(Mathf.Cos(a) * 15, 0, Mathf.Sin(a) * 15), 4); }
            // Gold records either side of the doors, benches round the foot.
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; d.Tube(Pt("#D9B24A", 0.85f), c + V(Mathf.Cos(a) * 8.62f, 2.3f, Mathf.Sin(a) * 8.62f), c + V(Mathf.Cos(a) * 8.72f, 2.3f, Mathf.Sin(a) * 8.72f), 0.8f, 28); d.Tube(Pt("#1B1B1D", 0.6f), c + V(Mathf.Cos(a) * 8.73f, 2.3f, Mathf.Sin(a) * 8.73f), c + V(Mathf.Cos(a) * 8.76f, 2.3f, Mathf.Sin(a) * 8.76f), 0.26f, 20); Bench(p, c.x + Mathf.Cos(a + 0.5f) * 13.4f, c.z + Mathf.Sin(a + 0.5f) * 13.4f, 90 - (a + 0.5f) * Mathf.Rad2Deg); } });
            var done = Done(k, lit, fronts, "Record tower"); while (done.MoveNext()) yield return null;
        }

        /// The white cinema dome on Sunset, made of six-sided panels, with its sign on stilts.
        IEnumerator LaDomeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var c = V(r.xMax - 32, 0, r.center.y - 14); var fronts = OpenFronts(Rect.MinMaxRect(r.xMax - 60, r.yMin, r.xMax, r.yMax)); fronts.Pick = HollywoodPick; var white = Sf("concrete", "#EDE8DC"); var seam = Pt("#B9B3A6", 0.3f); var red = Pt("#C8202F", 0.45f); const float R = 20;
            k.Cyl(white, c, R, 3.4f, 40); k.Dome(white, c + Vector3.up * 3.4f, R, 15, 40, 12); for (int i = 0; i < 20; i++) for (int j = 0; j < 6; j++) { Vector3 D(float a, float h) => c + V(Mathf.Cos(a) * Mathf.Cos(h) * (R + 0.06f), 3.4f + Mathf.Sin(h) * 15.05f, Mathf.Sin(a) * Mathf.Cos(h) * (R + 0.06f)); float a0 = (i + (j % 2) * 0.5f) * Mathf.PI / 10, h0 = j * 0.23f, h1 = h0 + 0.23f; k.Tube(seam, D(a0, h0), D(a0 + Mathf.PI / 20, h1), 0.06f, 4, false); k.Tube(seam, D(a0, h0), D(a0 - Mathf.PI / 20, h1), 0.06f, 4, false); }
            SolidRound(new Vector2(c.x, c.z), R, R); yield return null;
            Wide(k, Pt("#2E3A40", 0.8f), r.xMax - 9, 0, c.z, 7, 4, 20); Wide(k, white, r.xMax - 7.5f, 4, c.z, 13, 0.7f, 26); Solids.Add(Rect.MinMaxRect(r.xMax - 12.5f, c.z - 10, r.xMax - 5.5f, c.z + 10)); foreach (float z in new[] { -12, 12f }) k.Cyl(white, V(r.xMax - 2, 0, c.z + z), 0.25f, 4, 10);
            { var p = V(r.xMax - 5, 0, c.z + 27); foreach (float z in new[] { -2.6f, 2.6f }) k.Cyl(white, p + V(0, 0, z), 0.3f, 15, 10); k.Box(red, p + V(0, 11.5f, 0), V(1, 6.4f, 9), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { Sign(p + V(e * 0.53f, 12.9f, 0), e * 90, "THE DOME", "#C8202F", 8, 2, root); Sign(p + V(e * 0.53f, 10, 0), e * 90, "UNTOUCHABLE  7:30", "#F7F3E6", 8, 1.2f, root); } Solids.Add(Rect.MinMaxRect(p.x - 0.4f, p.z - 3, p.x + 0.4f, p.z - 2.2f)); }
            k.Ground(Sf("slabs", "#C9C2B4"), Rect.MinMaxRect(r.xMax - 5.4f, r.yMin, r.xMax, r.yMax), 0.03f); for (float z = r.yMin + 5; z < r.yMax; z += 13) if (Mathf.Abs(z - c.z) > 14) Palm(V(r.xMax - 2.6f, 0, z), 12 + (int)z % 3); CoastLot(k, lit, fronts, Rect.MinMaxRect(r.xMax - 40, c.z + 34, r.xMax - 7, r.yMax - 2));
            var done = Done(k, lit, fronts, "Dome cinema"); while (done.MoveNext()) yield return null;
        }

        /// The movie lot: a double arch for a gate, sound stages with big numbers, the water tower, a street that is only fronts.
        IEnumerator LaStudioSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = HollywoodPick; var stucco = Sf("stucco", "#E9D6B4"); var tile = Sf("rooftile", "#B8633F"); var iron = Pt("#26282B", 0.5f); var shed = Sf("stucco", "#D8C49C"); k.Ground(Sf("asphalt", "#66676A"), r, 0.02f);
            // The gate on Melrose, a wall along the street.
            float gz = r.center.y, gx = r.xMax - 1.2f; foreach (float z in new[] { -9f, -3, 3, 9 }) { Wide(k, stucco, gx, 0, gz + z, 2.2f, 7, 1.6f); Solids.Add(new Rect(gx - 1.1f, gz + z - 0.8f, 2.2f, 1.6f)); } for (int g = -1; g <= 1; g++) { Wide(k, stucco, gx, 5.6f, gz + g * 6, 2.2f, 2.2f + (g == 0 ? 1.6f : 0), 4.6f); for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 5, b = Mathf.Min(Mathf.PI, a + Mathf.PI / 5); if (i < 5) k.Tube(stucco, V(gx, 4.4f + Mathf.Sin(a) * 1.3f, gz + g * 6 - Mathf.Cos(a) * 2.2f), V(gx, 4.4f + Mathf.Sin(b) * 1.3f, gz + g * 6 - Mathf.Cos(b) * 2.2f), 0.24f, 8, false); } }
            Wide(k, tile, gx, 9.4f, gz, 2.8f, 0.4f, 7); Wide(k, tile, gx, 7.8f, gz - 7.5f, 2.8f, 0.35f, 8); Wide(k, tile, gx, 7.8f, gz + 7.5f, 2.8f, 0.35f, 8); Sign(V(gx + 1.15f, 8.2f, gz), 90, "SUMMIT PICTURES", "#26282B", 6.2f, 0.9f, root); foreach (int e in new[] { -1, 1 }) { float a = gz + e * 9.8f, b = e < 0 ? r.yMin : r.yMax, m = (a + b) / 2, l = Mathf.Abs(b - a); Wide(k, stucco, gx, 0, m, 0.5f, 4, l); Wide(k, tile, gx, 4, m, 0.9f, 0.25f, l); Solids.Add(Rect.MinMaxRect(gx - 0.25f, Mathf.Min(a, b), gx + 0.25f, Mathf.Max(a, b))); for (float z = Mathf.Min(a, b) + 6; z < Mathf.Max(a, b) - 2; z += 9) Palm(V(gx - 3, 0, z), 11 + (int)z % 4); }
            yield return null;
            // Six stages, wide lanes between them.
            for (int i = 0; i < 6; i++)
            {
                float x = r.xMax - 22 - i / 2 * 24, z = i % 2 == 0 ? r.yMin + 26 : r.yMax - 26; if (x < r.xMin + 26) continue; const float W = 18, D = 38, H = 12; Wide(k, shed, x, 0, z, W, H, D); Solids.Add(new Rect(x - W / 2, z - D / 2, W, D)); Map.Add((new Rect(x - W / 2, z - D / 2, W, D), MapBlock, 3)); for (int j = 0; j < 8; j++) { float a = -W / 2 + j * W / 8, b = a + W / 8; float Y(float q) => H + 3.2f * (1 - q * q * 4 / (W * W)); Sheet(k, Sf("corrugated", "#A7A08E", 2), V(x + a, Y(a), z - D / 2), V(x + b, Y(b), z - D / 2), V(x + b, Y(b), z + D / 2), V(x + a, Y(a), z + D / 2)); foreach (int e in new[] { -1, 1 }) Sheet(k, shed, V(x + a, H, z + e * D / 2), V(x + b, H, z + e * D / 2), V(x + b, Y(b), z + e * D / 2), V(x + a, Y(a), z + e * D / 2)); }
                int inside = i % 2 == 0 ? 1 : -1; k.Box(Pt("#5E4A38", 0.35f), V(x, 3.4f, z + inside * (D / 2 + 0.06f)), V(7, 6.8f, 0.12f), 0, 0.5f, true, true); Sign(V(x, 9.4f, z + inside * (D / 2 + 0.1f)), inside > 0 ? 0 : 180, "STAGE " + (i + 1) * 3, "#7A4E2D", 6, 1.6f, root); lit.Dome(Shapes.Glow(Shapes.Hex("#FF4A3C")), V(x + 4.4f, 3.2f, z + inside * (D / 2 + 0.2f)), 0.16f, 0.24f, 8, 3); yield return null;
            }
            { var c = V(r.xMin + 24, 0, r.yMax - 15); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) k.Tube(iron, c + V(a * 3.4f, 0, b * 3.4f), c + V(a * 2, 20, b * 2), 0.22f, 8); foreach (float y in new[] { 6f, 13 }) for (int i = 0; i < 4; i++) { float s = Mathf.Lerp(3.4f, 2, y / 20); var p = Quaternion.Euler(0, i * 90, 0) * V(s, y, s); var q = Quaternion.Euler(0, i * 90 + 90, 0) * V(s, y, s); k.Tube(iron, c + p, c + q, 0.1f, 6, false); } k.Cyl(Pt("#F1EEE4", 0.4f), c + Vector3.up * 20, 4.2f, 6.4f, 24); k.Cyl(Pt("#2F6F86", 0.4f), c + Vector3.up * 26.4f, 4.5f, 2.6f, 24, true, 0.5f, 0.2f); foreach (int e in new[] { 90, 270 }) Sign(c + Quaternion.Euler(0, e, 0) * V(0, 23.2f, 4.3f), e, "SUMMIT", "#F1EEE4", 5, 1.6f, root); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) Solids.Add(new Rect(c.x + a * 3.3f - 0.3f, c.z + b * 3.3f - 0.3f, 0.6f, 0.6f)); }
            fronts.Details.Add(d =>
            {
                // What stands about on a lot: light stands, trunks, canvas chairs, a crane.
                for (int i = 0; i < 6; i++) { var c = V(r.center.x - 30 + i * 11, 0.02f, gz + (i % 2 == 0 ? -2.6f : 2.8f)); d.Cyl(iron, c, 0.05f, 2.8f, 7); for (int j = 0; j < 3; j++) { float a = j * 2.1f; d.Tube(iron, c + V(0, 0.9f, 0), c + V(Mathf.Cos(a) * 0.7f, 0, Mathf.Sin(a) * 0.7f), 0.03f, 5); } d.Box(iron, c + V(0, 2.9f, 0), V(0.5f, 0.5f, 0.4f), i * 40, 0.5f, true, true); d.Box(Pt("#EFE0B0", 0.9f), c + V(0, 2.9f, 0) + Quaternion.Euler(0, i * 40, 0) * V(0, 0, 0.21f), V(0.42f, 0.42f, 0.02f), i * 40, 0.5f, true, true); d.Block(iron, c + V(1.4f, 0, 0.5f), V(1.1f, 0.7f, 0.7f), i * 25); foreach (int e in new[] { -1, 1 }) { var q = c + V(-1.5f, 0, e * 0.8f); d.Block(Pt("#2B2B2D", 0.3f), q + Vector3.up * 0.66f, V(0.5f, 0.05f, 0.5f), 20 * e); d.Block(Pt("#2B2B2D", 0.3f), q + V(-0.24f, 0.95f, 0), V(0.04f, 0.4f, 0.52f), 20 * e); foreach (int a in new[] { -1, 1 }) d.Tube(Sf("timber", "#A8794C"), q + V(a * 0.25f, 0, -0.25f), q + V(-a * 0.25f, 0.68f, 0.25f), 0.02f, 5); } }
            });
            var done = Done(k, lit, fronts, "Studio"); while (done.MoveNext()) yield return null;
        }

        // ---------- Westwood, Beverly Hills, the Miracle Mile ----------

        /// The university: a brick hall with two towers facing its library across a wide lawn.
        IEnumerator LaCampusSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = VillagePick; var brick = Sf("brick", "#B9805C", 1.6f); var trim = Sf("ashlar", "#E9DFC8"); var tile = Sf("rooftile", "#A85838"); var glass = Pt("#2E3A40", 0.75f); float cx = r.center.x, cz = r.center.y; var path = Sf("brick", "#B98668", 1);
            k.Ground(path, Rect.MinMaxRect(r.xMin, cz - 2.4f, r.xMax, cz + 2.4f), 0.03f); for (float x = r.xMin + 34; x < r.xMax; x += 72) k.Ground(path, Rect.MinMaxRect(x - 2, r.yMin + 24, x + 2, r.yMax - 24), 0.034f);
            void Arch(float x, float y, float z, float w, float h, int face) { k.Box(glass, V(x, y + h / 2, z), V(w, h, 0.12f), 0, 0.5f, true, true); k.Tube(glass, V(x, y + h, z - 0.06f), V(x, y + h, z + 0.06f), w / 2, 20); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8; k.Tube(trim, V(x + Mathf.Cos(a) * w * 0.56f, y + h + Mathf.Sin(a) * w * 0.56f, z + face * 0.1f), V(x + Mathf.Cos(b) * w * 0.56f, y + h + Mathf.Sin(b) * w * 0.56f, z + face * 0.1f), 0.16f, 6, false); } foreach (int e in new[] { -1, 1 }) k.Cyl(trim, V(x + e * w * 0.56f, y, z + face * 0.1f), 0.16f, h, 8); }
            // The hall with the towers.
            float z0 = r.yMin + 5; Wide(k, brick, cx, 0, z0 + 11, 34, 15, 20); Solids.Add(new Rect(cx - 17, z0 + 1, 34, 20)); Wide(k, tile, cx, 15, z0 + 11, 35, 0.6f, 21); for (int i = 0; i < 5; i++) { Arch(cx - 10 + i * 5, 0.4f, z0 + 21.1f, 2.8f, 3.8f, 1); Arch(cx - 10 + i * 5, 8, z0 + 21.1f, 2.4f, 3, 1); } k.Box(trim, V(cx, 7.1f, z0 + 21.1f), V(34.2f, 0.5f, 0.4f), 0, 0.5f, true, true);
            foreach (int e in new[] { -1, 1 }) { float tx = cx + e * 21; Wide(k, brick, tx, 0, z0 + 12, 8.4f, 25, 8.4f); Solids.Add(new Rect(tx - 4.2f, z0 + 7.8f, 8.4f, 8.4f)); foreach (float y in new[] { 7f, 17.6f, 24.6f }) k.Box(trim, V(tx, y, z0 + 12), V(8.9f, 0.45f, 8.9f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) { Arch(tx - 1.7f, 18.6f, z0 + 12 + f * 4.25f, 1.7f, 3.4f, f); Arch(tx + 1.7f, 18.6f, z0 + 12 + f * 4.25f, 1.7f, 3.4f, f); Arch(tx, 9, z0 + 12 + f * 4.25f, 2, 4, f); foreach (float q in new[] { -1.7f, 1.7f }) k.Box(glass, V(tx + f * 4.25f, 20.8f, z0 + 12 + q), V(0.1f, 5, 1.6f), 0, 0.5f, true, true); } k.Cyl(tile, V(tx, 25, z0 + 12), 6.3f, 2.4f, 4, true, 0.5f, 0.2f); }
            yield return null;
            // The library across from it, eight-sided tower over the doors.
            float z1 = r.yMax - 5; Wide(k, brick, cx, 0, z1 - 11, 56, 12, 20); Solids.Add(new Rect(cx - 28, z1 - 21, 56, 20)); Wide(k, tile, cx, 12, z1 - 11, 57, 0.6f, 21); k.Cyl(brick, V(cx, 12, z1 - 11), 8.4f, 9, 8); k.Cyl(trim, V(cx, 21, z1 - 11), 8.9f, 0.6f, 8); k.Cyl(tile, V(cx, 21.6f, z1 - 11), 8.8f, 3.6f, 8, true, 0.5f, 0.3f); for (int i = 0; i < 9; i++) Arch(cx - 24 + i * 6, i == 4 ? 0.3f : 2.4f, z1 - 21.1f, i == 4 ? 3.8f : 2.6f, i == 4 ? 5 : 4.6f, -1); k.Box(trim, V(cx, 10.2f, z1 - 21.1f), V(56.2f, 0.5f, 0.4f), 0, 0.5f, true, true);
            Sign(V(r.xMax - 6, 1.2f, cz + 8), 90, "WESTWOOD UNIVERSITY", "#2F5A8C", 7, 0.8f, root); k.Block(brick, V(r.xMax - 6.3f, 0, cz + 8), V(0.5f, 1.9f, 8)); Solids.Add(new Rect(r.xMax - 6.55f, cz + 4, 0.5f, 8)); WestFountain(k, V(cx - 72, 0, cz)); WestFountain(k, V(cx + 72, 0, cz)); yield return null;
            for (float x = r.xMin + 10; x < r.xMax - 4; x += 15) { int i = (int)(x * 0.3f); foreach (int e in new[] { -1, 1 }) { if (Mathf.Abs(x - cx) < 32) continue; StreetTree(V(x, 0, cz + e * (11 + Mathf.Abs(i) % 3 * 2)), i + e); if (i % 2 == 0) GlobeLamp(k, V(x + 6, 0, cz + e * 3.6f), 4); } if (((int)x & 1) == 0) yield return null; }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (float x = r.xMin + 16; x < r.xMax - 6; x += 24) { foreach (int e in new[] { -1, 1 }) Bench(p, x, cz + e * 3.3f, e > 0 ? 180 : 0); Bin(d, V(x + 1.8f, 0, cz + 3.4f)); Bike(d, V(x + 5, 0.03f, cz - 3.4f), 90, x > cx ? "#2F5A8C" : "#D9B24A"); } });
            LawnLife(k, fronts, Rect.MinMaxRect(r.xMin + 4, r.yMin + 26, r.xMax - 10, r.yMax - 26), 0.03f, (x, z, q) => { if (Mathf.Abs(x - cx) < 31 && Mathf.Abs(z - cz) < 18 + q || Mathf.Abs(z - cz) < 6.4f + q || Mathf.Abs(Mathf.Repeat(x - r.xMin - 34 + 36, 72) - 36) < 2.6f + q) return false; foreach (var s in Solids) if (x > s.xMin - q && x < s.xMax + q && z > s.yMin - q && z < s.yMax + q) return false; foreach (var s in West.PlotSeen(West.Cells.Find(o => o.Name == "Westwood campus")).Shells) if (x > s.Foot.xMin - q && x < s.Foot.xMax + q && z > s.Foot.yMin - q && z < s.Foot.yMax + q) return false; return true; }, 83); yield return null;
            var done = Done(k, lit, fronts, "Campus"); while (done.MoveNext()) yield return null;
        }

        /// Where hole h starts and where its flag stands.
        static (Vector3 tee, Vector3 flag) GolfHole(Rect r, int h) { var a = V(r.xMin + 60 + h * 76, 0, h % 2 == 0 ? r.yMin + 34 : r.yMax - 34); return (a, V(a.x - 8 + h * 29 % 48, 0, h % 2 == 0 ? r.yMax - 40 : r.yMin + 40)); }

        IEnumerator LaGolfSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var rng = new System.Random(77); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); var fair = Sf("grass", "#8DB85A"); var green = Sf("grass", "#9CCB66"); var sand = Sf("sand", "#EFE2BE"); var white = Pt("#F7F5EF", 0.4f); bool Free(float x, float z, float pad) => x > r.xMin + pad && x < r.xMax - pad && z > r.yMin + pad && z < r.yMax - pad && !LaOnSlant(new Vector2(x, z), 6 + pad);
            for (int h = 0; h < 7; h++)
            {
                // A tee, a fairway of overlapping rounds, a green with its flag and a bunker or two.
                var (a, b) = GolfHole(r, h); for (int i = 0; i <= 16; i++) { var c = Vector3.Lerp(a, b, i / 16f) + V(Mathf.Sin(i * 0.4f) * 7, 0, 0); if (Free(c.x, c.z, 15)) k.Disc(fair, c + Vector3.up * (0.014f + i * 0.0006f), 13, 26); }
                if (!Free(b.x, b.z, 14)) continue; k.Disc(green, b + Vector3.up * 0.032f, 9.5f, 30); k.Cyl(white, b, 0.03f, 2.3f, 6); Sheet(k, Pt("#C8202F", 0.3f), b + V(0, 1.75f, 0), b + V(0, 1.75f, 0.75f), b + V(0, 2.1f, 0.6f), b + V(0, 2.28f, 0)); foreach (int e in new[] { -1, 1 }) { var s = b + V(e * 13, 0.03f, R(-6, 6)); if (Free(s.x, s.z, 6)) { k.Disc(sand, s, 4.4f, 20); k.Disc(sand, s + V(1, 0.004f, 3.4f), 3, 18); } } yield return null;
            }
            for (int i = 0; i < 90; i++) { float x = R(r.xMin + 4, r.xMax - 4), z = R(r.yMin + 4, r.yMax - 4); if (!Free(x, z, 3.5f) || x < r.xMin + 45 && Mathf.Abs(z - r.center.y) < 32 || z > r.yMax - 14) continue; bool lane = false; for (int h = 0; h < 7; h++) if (Mathf.Abs(x - (r.xMin + 76 + h * 76)) < 24) lane = true; if (lane && z > r.yMin + 14 && z < r.yMax - 14) continue; if (i % 4 == 0) Palm(V(x, 0, z), 11 + i % 5); else StreetTree(V(x, 0, z), i); if (i % 8 == 7) yield return null; }
            var steps = k.BuildSteps(root, "Golf", true, true); while (steps.MoveNext()) yield return null;
        }

        /// Two hundred old street lamps in rows, the red-striped museum, and the tar pond with its mammoths.
        IEnumerator LaMuseumSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = LaPick; var iron = Pt("#9FA39F", 0.4f); var globe = Shapes.Glow(Shapes.Hex("#FFF1CF")); var pave = Sf("slabs", "#D8D1C2"); k.Ground(pave, r, 0.02f); float lx = r.xMax - 26, lz = r.center.y - 14;
            for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) { var c = V(lx - 13 + i * 3.6f, 0, lz - 14.4f + j * 3.6f); float h = 4.6f + (j == 4 ? 1.2f : (j % 2) * 0.5f); k.Cyl(iron, c, 0.24f, 0.7f, 8, true, 0.5f, 0.12f); k.Cyl(iron, c + Vector3.up * 0.7f, 0.075f, h - 0.7f, 6, false); lit.Dome(globe, c + Vector3.up * h, 0.24f, 0.46f, 9, 4); if (j % 3 == 1) foreach (int e in new[] { -1, 1 }) lit.Dome(globe, c + V(0, h - 0.7f, e * 0.42f), 0.17f, 0.32f, 8, 3); if (i % 3 == 2 && j == 8) yield return null; }
            // The museum: a white hall with a saw-tooth roof behind red steel.
            float bx = r.xMin + 24; Wide(k, Sf("ashlar", "#E9E2D2"), bx, 0, r.center.y - 10, 40, 12, 60); Solids.Add(new Rect(bx - 20, r.center.y - 40, 40, 60)); for (int i = 0; i < 9; i++) { float z = r.center.y - 40 + i * 60f / 9; Sheet(k, Pt("#F4F2EC", 0.4f), V(bx - 20, 12, z), V(bx + 20, 12, z), V(bx + 20, 14.6f, z + 6.6f), V(bx - 20, 14.6f, z + 6.6f)); Sheet(k, Pt("#A9CDE4", 0.8f), V(bx - 20, 14.6f, z + 6.6f), V(bx + 20, 14.6f, z + 6.6f), V(bx + 20, 12, z + 6.6f), V(bx - 20, 12, z + 6.6f)); }
            var red = Pt("#C8202F", 0.45f); for (int i = 0; i < 13; i++) k.Box(red, V(bx + 21.2f, 7, r.center.y - 39 + i * 4.8f), V(0.4f, 14, 0.4f), 0, 0.5f, true, true); for (int i = 0; i < 4; i++) k.Box(red, V(bx + 21.2f, 3.4f + i * 3.5f, r.center.y - 10), V(0.3f, 0.3f, 58), 0, 0.5f, true, true); k.Box(Pt("#2E3A40", 0.8f), V(bx + 20.06f, 2, r.center.y - 10), V(0.12f, 3.8f, 16), 0, 0.5f, true, true); Sign(V(bx + 21.5f, 10.4f, r.center.y - 10), 90, "WILSHIRE MUSEUM OF ART", "#C8202F", 16, 1.5f, root); yield return null;
            // The tar pond: black water, a low rail round it, one mammoth sinking and two on the bank.
            var pond = V(r.xMax - 34, 0, r.yMax - 25); var tar = Surf.Water("#15130F", 0.35f); var fur = Sf("weave", "#5A4030"); var tusk = Pt("#EDE4CC", 0.5f); k.Disc(Sf("grass", "#6F9A45"), pond + Vector3.up * 0.03f, 20, 36); k.Disc(tar, pond + Vector3.up * 0.05f, 14, 36);
            void Mammoth(Vector3 at, float yaw, float sink, float s) { var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * (V(x, y - sink, z) * s); k.Dome(fur, P(0, 1.5f, -0.5f), 1.25f * s, 2 * s, 16, 6); k.Tube(fur, P(0, 2, -1.5f), P(0, 2.5f, 1), 1.15f * s, 14, true, 0.95f * s); k.Dome(fur, P(0, 2.5f, 1.5f), 0.8f * s, 1.5f * s, 14, 5); foreach (int a in new[] { -1, 1 }) { foreach (float z in new[] { -1.5f, 0.8f }) k.Cyl(fur, P(a * 0.65f, 0, z), 0.34f * s, 2 * s, 10); Vector3 was = P(a * 0.35f, 2.5f, 2.1f); for (int i = 1; i <= 7; i++) { float t = i / 7f; var n = P(a * (0.35f + Mathf.Sin(t * 2.6f) * 0.6f), 2.5f - Mathf.Sin(t * 2.4f) * 1.1f + t * t * 0.9f, 2.1f + t * 1.7f); k.Tube(tusk, was, n, (0.13f - t * 0.09f) * s, 8, i == 7); was = n; } } Vector3 w = P(0, 2.6f, 2.2f); for (int i = 1; i <= 6; i++) { var n = P(0, 2.6f - i * 0.38f, 2.3f + Mathf.Sin(i * 0.6f) * 0.3f); k.Tube(fur, w, n, (0.26f - i * 0.03f) * s, 8); w = n; } }
            Mammoth(pond + V(-4, 0, 2), 200, 1.5f, 1.15f); Mammoth(pond + V(15.5f, 0, -2), 250, 0, 1.05f); Mammoth(pond + V(14.5f, 0, 4.6f), 245, 0, 0.6f); Solids.Add(new Rect(pond.x + 13.3f, pond.z - 4.2f, 4.5f, 4.6f)); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20, b = a + Mathf.PI / 20; Vector3 p = pond + V(Mathf.Cos(a) * 14.6f, 0, Mathf.Sin(a) * 14.6f), n = pond + V(Mathf.Cos(b) * 14.6f, 0, Mathf.Sin(b) * 14.6f); k.Cyl(iron, p, 0.04f, 1.1f, 6); foreach (float y in new[] { 0.55f, 1.08f }) k.Tube(iron, p + Vector3.up * y, n + Vector3.up * y, 0.03f, 5, false); for (int q = 0; q < 6; q++) { Vector3 f0 = Vector3.Lerp(p, n, q / 6f), f1 = Vector3.Lerp(p, n, (q + 1) / 6f); Solids.Add(Rect.MinMaxRect(Mathf.Min(f0.x, f1.x) - 0.06f, Mathf.Min(f0.z, f1.z) - 0.06f, Mathf.Max(f0.x, f1.x) + 0.06f, Mathf.Max(f0.z, f1.z) + 0.06f)); } }
            for (int i = 0; i < 14; i++) { float x = r.xMin + 50 + i % 7 * 9, z = i < 7 ? r.yMin + 5 : r.yMax - 5; if (i % 2 == 0) StreetTree(V(x, 0, z), i * 3); else Palm(V(x, 0, z), 10 + i % 4); } fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) { Bench(p, lx - 20, lz - 14 + i * 6, 90); if (i % 2 == 0) Bin(d, V(lx - 20, 0, lz - 11 + i * 6)); } });
            var done = Done(k, lit, fronts, "Museum row"); while (done.MoveNext()) yield return null;
        }

        /// The lake park at the end of Koreatown: water with a tall jet, palms, a band shell.
        IEnumerator LaLakeParkSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = KoreaPick; var c = V(r.center.x + 6, 0, r.center.y); var path = Sf("concrete", "#D2CABB"); var edge = Sf("concrete", "#BFB8AA"); var foam = Shapes.Mat(Shapes.Hex("#E6F1F4"), 0.8f); const int N = 44; Vector3 E(int i, float o) { float a = i * Mathf.PI * 2 / N, w = 1 + 0.12f * Mathf.Sin(a * 3); return c + V(Mathf.Cos(a) * (32 * w + o), 0, Mathf.Sin(a) * (38 * w + o)); }
            for (int i = 0; i < N; i++) { Vector3 a = E(i, 0), b = E(i + 1, 0); k.Quad(WestPool, c + Vector3.up * 0.06f, b + Vector3.up * 0.06f, a + Vector3.up * 0.06f, c + Vector3.up * 0.06f, Vector2.zero, new Vector2(b.x - c.x, b.z - c.z) / 4, new Vector2(a.x - c.x, a.z - c.z) / 4, Vector2.zero); k.Tube(edge, a + Vector3.up * 0.16f, b + Vector3.up * 0.16f, 0.3f, 8, false); Vector3 p = E(i, 3), q = E(i + 1, 3), u = E(i, 6), v = E(i + 1, 6); foreach (float y in new[] { 0.03f }) k.Quad(path, p + Vector3.up * y, q + Vector3.up * y, v + Vector3.up * y, u + Vector3.up * y, Vector2.zero, Vector2.up * 2, new Vector2(1.5f, 2), Vector2.right * 1.5f); if (i % 11 == 10) yield return null; }
            // The lake itself stops you a strip at a time, right along its edge.
            for (float z = c.z - 44; z < c.z + 44; z += 2) { float lo = 1e9f, hi = -1e9f; for (int i = 0; i < N; i++) { Vector3 a = E(i, 0), b = E(i + 1, 0); if (a.z <= z + 1 == b.z <= z + 1) continue; float x = Mathf.Lerp(a.x, b.x, (z + 1 - a.z) / (b.z - a.z)); lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x); } if (hi > lo + 2) Solids.Add(Rect.MinMaxRect(lo + 0.6f, z, hi - 0.6f, z + 2)); }
            k.Tube(foam, c, c + Vector3.up * 13, 0.4f, 10, false, 0.12f); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; Vector3 was = c + Vector3.up * 12.6f; for (int j = 1; j <= 6; j++) { float t = j / 6f; var q = c + V(Mathf.Cos(a) * t * 3.2f, 12.6f + t * 1.4f - t * t * 13, Mathf.Sin(a) * t * 3.2f); k.Tube(foam, was, q, 0.09f, 5, false); was = q; } }
            { var s = V(r.xMin + 14, 0, r.yMin + 20); var white = Pt("#F4F1E8", 0.4f); k.Block(Sf("timber", "#A8794C"), s, V(9, 1, 14)); Solids.Add(new Rect(s.x - 4.5f, s.z - 7, 9, 14)); for (int j = 0; j < 5; j++) for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = a + Mathf.PI / 10, r0 = 7 - j * 0.9f, r1 = 7 - (j + 1) * 0.9f, x0 = s.x + 4 - j * 1.7f, x1 = x0 - 1.7f; Sheet(k, white, V(x0, 1 + Mathf.Sin(a) * r0, s.z - Mathf.Cos(a) * r0), V(x0, 1 + Mathf.Sin(b) * r0, s.z - Mathf.Cos(b) * r0), V(x1, 1 + Mathf.Sin(b) * r1, s.z - Mathf.Cos(b) * r1), V(x1, 1 + Mathf.Sin(a) * r1, s.z - Mathf.Cos(a) * r1)); } }
            yield return null; for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13; var q = c + V(Mathf.Cos(a) * 45, 0, Mathf.Sin(a) * 51); q.x = Mathf.Clamp(q.x, r.xMin + 3, r.xMax - 3); q.z = Mathf.Clamp(q.z, r.yMin + 3, r.yMax - 3); if (q.x < r.xMin + 22 && q.z < r.yMin + 32) continue; if (i % 3 == 0) StreetTree(q, i); else Palm(q, 13 + i % 4); if (i % 4 == 1) GlobeLamp(k, E(i * N / 26, 6.8f), 4); }
            fronts.Details.Add(d => { for (int i = 0; i < N; i += 4) { var q = E(i, 7); var p = PenAt(d, Vector3.zero); var to = (c - q).normalized; Bench(p, q.x, q.z, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + 180); if (i % 8 == 0) Bin(d, q + V(1.7f, 0, 0.6f)); } });
            LawnLife(k, fronts, Rect.MinMaxRect(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3), 0.03f, (x, z, q) => { if (x < r.xMin + 24 && z < r.yMin + 34 || x > r.xMax - 30 && z > r.yMax - 28 || x < r.xMin + 42 && z < r.yMin + 12 || x > r.xMax - 9 && Mathf.Abs(z - r.center.y) < 13) return false; var o = V(x, 0, z) - c; o.y = 0; float far = o.magnitude; if (far < 1) return false; o /= far; for (int i = 0; i < N; i++) { var e = E(i, 7.5f) - c; e.y = 0; float m = e.magnitude; if (Vector3.Dot(e / m, o) > 0.985f && far < m + 0.6f + q) return false; } for (int i = 0; i < 26; i++) { float a = i * Mathf.PI / 13; var t = c + V(Mathf.Cos(a) * 45, 0, Mathf.Sin(a) * 51); t.x = Mathf.Clamp(t.x, r.xMin + 3, r.xMax - 3); t.z = Mathf.Clamp(t.z, r.yMin + 3, r.yMax - 3); if ((t - V(x, t.y, z)).sqrMagnitude < (q * 0.6f + 0.5f) * (q * 0.6f + 0.5f)) return false; } return true; }, 71); yield return null;
            var done = Done(k, lit, fronts, "Lake park"); while (done.MoveNext()) yield return null;
        }

        // ---------- Downtown and south ----------

        /// The old stadium: a bowl of seats you walk into through its row of arches, the torch over the middle one.
        IEnumerator LaStadiumSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = LaPick; var c = V(r.center.x, 0, r.center.y); var wall = Sf("concrete", "#D8CDB6"); var seat = Pt("#B5382E", 0.3f); var step = Sf("concrete", "#C2B8A4"); float ax = r.width / 2 - 3, az = r.height / 2 - 3; const int N = 48; const float H = 13; Vector3 P(int i, float t, float y) { float a = i * Mathf.PI * 2 / N + Mathf.PI / 2; return c + V(Mathf.Cos(a) * Mathf.Lerp(24, ax, t), y, Mathf.Sin(a) * Mathf.Lerp(30, az, t)); }
            // The gate side is open: arches instead of seats.
            bool Gate(int i) => i < 4 || i >= N - 4;
            k.Ground(Sf("grass", "#5F9A3C"), Rect.MinMaxRect(c.x - 15, c.z - 25, c.x + 15, c.z + 25), 0.05f); for (int i = 0; i < N; i++) k.Quad(Sf("asphalt", "#B5684A"), c + Vector3.up * 0.03f, P(i, 0, 0.03f), P(i + 1, 0, 0.03f), c + Vector3.up * 0.03f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); var line = Pt("#F4F4F0", 0.2f); for (int i = 0; i <= 10; i++) k.Ground(line, Rect.MinMaxRect(c.x - 14, c.z - 22.6f + i * 4.5f, c.x + 14, c.z - 22.45f + i * 4.5f), 0.06f);
            for (int i = 0; i < N; i++)
            {
                if (Gate(i)) continue; for (int j = 0; j < 12; j++) { float t0 = j / 12f, t1 = (j + 1) / 12f, y0 = 1.4f + j * (H - 1.4f) / 12, y1 = 1.4f + (j + 1) * (H - 1.4f) / 12; k.Quad(j % 6 == 5 ? step : seat, P(i, t0, y0), P(i, t1, y0 + 0.1f), P(i + 1, t1, y0 + 0.1f), P(i + 1, t0, y0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(step, P(i, t1, y0), P(i, t1, y1), P(i + 1, t1, y1), P(i + 1, t1, y0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } Sheet(k, wall, P(i, 0, 0), P(i + 1, 0, 0), P(i + 1, 0, 1.4f), P(i, 0, 1.4f)); Sheet(k, wall, P(i, 1, 0), P(i + 1, 1, 0), P(i + 1, 1, H + 1.2f), P(i, 1, H + 1.2f)); { Vector3 a = P(i, 1.012f, 0), b = P(i + 1, 1.012f, 0), m = (a + b) / 2; k.Box(Pt("#3A332A", 0.3f), m + Vector3.up * 4, V(0.2f, 6, 2.4f), Mathf.Atan2((b - a).x, (b - a).z) * Mathf.Rad2Deg, 0.5f, true, true); }
                foreach (float t in new[] { 0.01f, 0.99f }) { Vector3 a = P(i, t, 0), b = P(i + 1, t, 0); int bits = Mathf.CeilToInt((b - a).magnitude / 1.2f); for (int j = 0; j < bits; j++) { Vector3 u = Vector3.Lerp(a, b, j / (float)bits), v = Vector3.Lerp(a, b, (j + 1f) / bits); Solids.Add(Rect.MinMaxRect(Mathf.Min(u.x, v.x) - 0.2f, Mathf.Min(u.z, v.z) - 0.2f, Mathf.Max(u.x, v.x) + 0.2f, Mathf.Max(u.z, v.z) + 0.2f)); } }
                // Where the seats stop beside the gate, the end of the stand is a wall too.
                if (Gate(i - 1) || Gate(i + 1)) { int n = Gate(i - 1) ? i : i + 1; for (int j = 0; j < 12; j++) { float y1 = 1.4f + (j + 1) * (H - 1.4f) / 12; Vector3 a = P(n, j / 12f, 0), b = P(n, (j + 1) / 12f, 0); foreach (bool flip in new[] { false, true }) Sheet(k, wall, flip ? b : a, flip ? a : b, (flip ? a : b) + Vector3.up * y1, (flip ? b : a) + Vector3.up * y1); int bits = Mathf.CeilToInt((b - a).magnitude / 1.2f); for (int q = 0; q < bits; q++) { Vector3 u = Vector3.Lerp(a, b, q / (float)bits), v = Vector3.Lerp(a, b, (q + 1f) / bits); Solids.Add(Rect.MinMaxRect(Mathf.Min(u.x, v.x) - 0.2f, Mathf.Min(u.z, v.z) - 0.2f, Mathf.Max(u.x, v.x) + 0.2f, Mathf.Max(u.z, v.z) + 0.2f)); } } }
                if (i % 6 == 5) yield return null;
            }
            float gz = P(0, 0.86f, 0).z; for (int i = -5; i <= 5; i++) { float x = c.x + i * 4.6f, h = i == 0 ? 15 : 9.5f; foreach (int e in new[] { -1, 1 }) { k.Block(wall, V(x + e * 1.9f, 0, gz), V(0.8f, h - 2.6f, 3)); Solids.Add(new Rect(x + e * 1.9f - 0.4f, gz - 1.5f, 0.8f, 3)); } for (int j = 0; j < 8; j++) { float a = j * Mathf.PI / 8, b = a + Mathf.PI / 8; Sheet(k, wall, V(x - Mathf.Cos(a) * 1.5f, h - 2.6f + Mathf.Sin(a) * 1.5f, gz - 1.5f), V(x - Mathf.Cos(b) * 1.5f, h - 2.6f + Mathf.Sin(b) * 1.5f, gz - 1.5f), V(x - Mathf.Cos(b) * 1.5f, h - 2.6f + Mathf.Sin(b) * 1.5f, gz + 1.5f), V(x - Mathf.Cos(a) * 1.5f, h - 2.6f + Mathf.Sin(a) * 1.5f, gz + 1.5f)); foreach (int f in new[] { -1, 1 }) Sheet(k, wall, V(x - Mathf.Cos(a) * 1.5f, h - 2.6f + Mathf.Sin(a) * 1.5f, gz + f * 1.5f), V(x - Mathf.Cos(b) * 1.5f, h - 2.6f + Mathf.Sin(b) * 1.5f, gz + f * 1.5f), V(x - Mathf.Cos(b) * 1.5f, h, gz + f * 1.5f), V(x - Mathf.Cos(a) * 1.5f, h, gz + f * 1.5f)); } k.Block(wall, V(x, h, gz), V(4.7f, 1.2f, 3.4f)); }
            k.Cyl(Pt("#C9A45C", 0.7f), V(c.x, 16.2f, gz), 0.5f, 5, 12, true, 0.5f, 1.1f); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFB050")), V(c.x, 21.2f, gz), 0.8f, 2.6f, 10, true, 0.5f, 0.05f); Sign(V(c.x, 15.5f, gz + 1.75f), 0, "MEMORIAL COLISEUM", "#7A2E26", 4.4f, 0.8f, root); var done = Done(k, lit, fronts, "Stadium"); while (done.MoveNext()) yield return null;
        }

        /// The square with the purple bell tower, its pool and orange trees.
        IEnumerator LaPershingSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = DowntownPick; var c = V(r.center.x, 0, r.center.y); var purple = Sf("stucco", "#7A5AA0"); var ochre = Sf("stucco", "#E0A83C"); k.Ground(Sf("slabs", "#C9AE8E"), r, 0.02f); for (float x = r.xMin + 6; x < r.xMax; x += 12) k.Ground(Sf("slabs", "#A8836A"), Rect.MinMaxRect(x - 0.3f, r.yMin, x + 0.3f, r.yMax), 0.026f);
            Wide(k, purple, c.x - 14, 0, c.z - 10, 4, 34, 4); Solids.Add(new Rect(c.x - 16, c.z - 12, 4, 4)); foreach (float y in new[] { 26f, 30 }) foreach (int e in new[] { -1, 1 }) { k.Box(Pt("#2A2030", 0.3f), V(c.x - 14, y, c.z - 10 + e * 2.02f), V(2, 2.6f, 0.06f), 0, 0.5f, true, true); k.Box(Pt("#2A2030", 0.3f), V(c.x - 14 + e * 2.02f, y, c.z - 10), V(0.06f, 2.6f, 2), 0, 0.5f, true, true); } k.Dome(Pt("#E8762E", 0.45f), V(c.x - 14, 34, c.z - 10), 1.9f, 3.8f, 20, 10);
            Wide(k, purple, c.x - 14, 0, c.z + 10, 0.8f, 7, 36); Solids.Add(new Rect(c.x - 14.4f, c.z - 8, 0.8f, 36)); for (int i = 0; i < 6; i++) k.Box(Pt("#2A2030", 0.3f), V(c.x - 14, 4.6f, c.z - 4 + i * 5.6f), V(0.86f, 2, 2), 0, 0.5f, true, true); k.Disc(Sf("concrete", "#D8CDB6"), V(c.x + 6, 0.05f, c.z + 6), 14, 40); k.Ring(Sf("concrete", "#C9B79C"), V(c.x + 6, 0, c.z + 6), 14, 0.45f, 40); k.Disc(WestPool, V(c.x + 6, 0.3f, c.z + 6), 13.7f, 40); SolidRound(new Vector2(c.x + 6, c.z + 6), 14.2f, 14.2f);
            Wide(k, ochre, r.xMax - 12, 0, r.yMin + 14, 12, 4.6f, 10); Solids.Add(new Rect(r.xMax - 18, r.yMin + 9, 12, 10)); Sign(V(r.xMax - 12, 3.7f, r.yMin + 19.06f), 0, "PERSHING SQUARE CAFE", "#7A5AA0", 8, 0.8f, root);
            {
                // The cafe: glass on all four sides between purple posts, striped awnings, a roof with a brim, tins of herbs on the ledge.
                float x = r.xMax - 12, z = r.yMin + 14; var glass = Pt("#2E3A40", 0.8f); var frame = Pt("#2A2030", 0.35f); var cloth = Pt("#E8762E", 0.15f); var white = Pt("#F4EFE4", 0.15f); void On(Material m, bool wide, int e, float along, float y, float w, float h, float deep) { float o = (wide ? 5 : 6) + deep / 2; k.Box(m, wide ? V(x + along, y, z + e * o) : V(x + e * o, y, z + along), wide ? V(w, h, deep) : V(deep, h, w), 0, 0.5f, true, true); }
                foreach (bool wide in new[] { true, false }) foreach (int e in new[] { -1, 1 }) { int n = wide ? 4 : 3; float step = (wide ? 11f : 9f) / n; for (int i = 0; i < n; i++) { float at = (i - (n - 1) / 2f) * step; bool door = wide && e > 0 && i == 1; On(glass, wide, e, at, door ? 1.25f : 1.75f, step - 0.5f, door ? 2.4f : 1.5f, 0.04f); On(frame, wide, e, at, 2.5f, step - 0.3f, 0.1f, 0.09f); if (!door) { On(frame, wide, e, at, 0.95f, step - 0.3f, 0.1f, 0.22f); On(frame, wide, e, at, 1.75f, 0.06f, 1.5f, 0.07f); } for (int j = 0; j < 6; j++) { float a = at + (j - 2.5f) * (step - 0.4f) / 6, half = (step - 0.4f) / 12; Vector3 P(float u, float y, float o) => wide ? V(x + u, y, z + e * (5 + o)) : V(x + e * (6 + o), y, z + u); Sheet(k, j % 2 == 0 ? cloth : white, P(a - half, 3.1f, 0.05f), P(a + half, 3.1f, 0.05f), P(a + half, 2.65f, 1.1f), P(a - half, 2.65f, 1.1f)); } } for (int i = 0; i <= n; i++) On(purple, wide, e, (i - n / 2f) * step, 2.2f, 0.26f, 4.4f, 0.12f); }
                k.Box(purple, V(x, 4.72f, z), V(13.6f, 0.26f, 11.6f), 0, 0.5f, true, true); k.Box(Pt("#B9BEC2", 0.5f), V(x + 2.6f, 5.3f, z - 1.4f), V(1.8f, 0.95f, 1.4f), 0, 0.5f, true, true); k.Cyl(Pt("#9AA0A2", 0.5f), V(x - 3, 4.8f, z + 1), 0.22f, 1.1f, 12);
            } yield return null; for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; var q = c + V(Mathf.Cos(a) * (r.width / 2 - 5), 0, Mathf.Sin(a) * (r.height / 2 - 5)); if (q.x > r.xMax - 20 && q.z < r.yMin + 22) continue; if (i % 3 == 0) Palm(q, 13); else if (i % 3 == 1) StreetTree(q, i); else GlobeLamp(k, q, 4.4f); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) { BayTable(d, V(r.xMax - 17 + i % 3 * 4.4f, 0.03f, r.yMin + 22 + i / 3 * 4), i * 31, i % 2 == 0 ? "#E8762E" : "#7A5AA0", "#30363B"); Bench(p, c.x - 11.8f, c.z - 5 + i * 5, 90); } }); var done = Done(k, lit, fronts, "Pershing Square"); while (done.MoveNext()) yield return null;
        }

        /// City Hall: the white tower with its stepped crown, over long civic wings.
        IEnumerator LaCityHallSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(Rect.MinMaxRect(r.center.x - 24, r.center.y - 20, r.center.x + 24, r.center.y + 20)); fronts.Pick = DowntownPick; var s = LookOf(CivicLook); float cx = r.center.x, cz = r.center.y; float fh = s.Cell.y; Rect Mid(float w, float d) => new Rect(cx - w / 2, cz - d / 2, w, d);
            CityBuilding(k, fronts, Mid(38, 34), CivicLook, 4, 15, 0, 5063, lobby: "City Hall", shops: false); float y = ShopTall + 4 * fh; yield return null; Shaft(k, s, Mid(22, 22), y, 19, 5064); y += 19 * fh; Belt(k, s.Stone, Mid(22, 22), y, y + 0.7f, 0.5f); yield return null;
            // The crown: a colonnade, steps, a lantern.
            Wide(k, s.Plain, cx, y, cz, 15, 8, 15); for (int i = 0; i < 7; i++) foreach (int e in new[] { -1, 1 }) { k.Cyl(s.Stone, V(cx - 9 + i * 3, y + 0.7f, cz + e * 9.4f), 0.55f, 7, 12); k.Cyl(s.Stone, V(cx + e * 9.4f, y + 0.7f, cz - 9 + i * 3), 0.55f, 7, 12); } Wide(k, s.Stone, cx, y + 7.7f, cz, 20.6f, 0.9f, 20.6f); for (int i = 0; i < 9; i++) Wide(k, s.Plain, cx, y + 8.6f + i * 1.3f, cz, 17 - i * 1.7f, 1.3f, 17 - i * 1.7f); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFE9B8")), V(cx, y + 20.2f, cz), 1, 2.4f, 8); k.Cyl(s.Stone, V(cx, y + 22.6f, cz), 1.3f, 1.6f, 8, true, 0.5f, 0.1f);
            for (int i = 0; i < 6; i++) foreach (int e in new[] { -1, 1 }) Palm(V(r.xMax - 5 - i * 3.4f, 0, cz + e * (7 + i % 2 * 3)), 11 + i % 3); var done = Done(k, lit, fronts, "City Hall"); while (done.MoveNext()) yield return null;
        }

        /// The concert hall: great curling sheets of steel over a pale stone foot.
        IEnumerator LaConcertSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = DowntownPick; var steel = Sf("brushed", "#D3D8DB"); var steel2 = Sf("brushed", "#BCC4C9"); var stone = Sf("ashlar", "#DDD0B4"); var glass = Pt("#5E7C8C", 0.85f); float cx = r.center.x, cz = r.center.y; k.Ground(Sf("slabs", "#D6CCB8"), r, 0.02f);
            Wide(k, stone, cx - 4, 0, cz, 62, 6, 66); Wide(k, stone, cx - 6, 6, cz, 40, 13, 44); Solids.Add(new Rect(cx - 35, cz - 33, 62, 66));
            // A sail: along a bow from a to b that bulges by `bow`, its foot at y0, its top edge from h0 to h1, leaning out by `lean`.
            void Sail(Material m, Vector2 a, Vector2 b, float bow, float y0, float h0, float h1, float lean) { var d = (b - a); var n = new Vector2(-d.y, d.x).normalized; const int U = 14, W = 6; Vector3 P(float u, float v) { var q = Vector2.Lerp(a, b, u) + n * (bow * 4 * u * (1 - u) + lean * v * v * (0.55f + 0.45f * Mathf.Sin(u * 5))); float top = Mathf.Lerp(h0, h1, u) + 1.6f * Mathf.Sin(u * Mathf.PI); return V(cx + q.x, y0 + top * v, cz + q.y); } for (int i = 0; i < U; i++) for (int j = 0; j < W; j++) Sheet(k, m, P(i / (float)U, j / (float)W), P((i + 1f) / U, j / (float)W), P((i + 1f) / U, (j + 1f) / W), P(i / (float)U, (j + 1f) / W)); }
            Sail(steel, new Vector2(28, -30), new Vector2(26, 4), 6, 5, 20, 27, -7); Sail(steel2, new Vector2(26, 0), new Vector2(24, 32), 7, 5, 24, 15, -8); yield return null; Sail(steel, new Vector2(-34, 28), new Vector2(-32, -30), 7, 5, 18, 23, -6); Sail(steel2, new Vector2(24, 31), new Vector2(-30, 32), 6, 5, 17, 21, -6); Sail(steel, new Vector2(-30, -31), new Vector2(26, -33), 5, 5, 19, 24, -7); yield return null; Sail(steel, new Vector2(16, -20), new Vector2(12, 22), 8, 15, 14, 20, -9); Sail(steel2, new Vector2(-24, 20), new Vector2(-22, -20), 8, 15, 17, 12, -8); Sail(steel, new Vector2(8, 22), new Vector2(-20, 20), 5, 15, 16, 11, -5);
            k.Box(glass, V(cx + 27.1f, 3.4f, cz), V(0.2f, 5.6f, 22), 0, 0.5f, true, true); for (int i = 0; i <= 8; i++) k.Box(Pt("#3A4146", 0.5f), V(cx + 27.25f, 3.4f, cz - 11 + i * 2.75f), V(0.12f, 5.6f, 0.12f)); Sign(V(cx + 27.4f, 6.6f, cz), 90, "GRAND AVENUE CONCERT HALL", "#6E767B", 17, 0.9f, root); for (int i = 0; i < 8; i++) { StreetTree(V(r.xMin + 6 + i * 13, 0, r.yMin + 6), i); StreetTree(V(r.xMin + 6 + i * 13, 0, r.yMax - 6), i + 9); } fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 6; i++) Bench(p, r.xMax - 7, r.yMin + 18 + i * 14, 270); });
            var done = Done(k, lit, fronts, "Concert hall"); while (done.MoveNext()) yield return null;
        }

        /// Union Station: a white mission front with a tall arch, tiled roofs and the clock tower.
        IEnumerator LaStationSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = DowntownPick; var white = Sf("stucco", "#F2EBDC"); var tile = Sf("rooftile", "#B05C3A"); var glass = Pt("#3A4A50", 0.8f); var wood = Sf("timber", "#6B4A30"); float cx = r.center.x, z0 = r.yMin + 40; k.Ground(Sf("slabs", "#D8CDB6"), r, 0.02f);
            void Hall(float x, float w, float z, float d, float h) { Wide(k, white, x, 0, z + d / 2, w, h, d); Solids.Add(new Rect(x - w / 2, z, w, d)); Map.Add((new Rect(x - w / 2, z, w, d), MapBlock, 3)); foreach (int e in new[] { -1, 1 }) Sheet(k, tile, V(x + e * (w / 2 + 0.7f), h - 0.1f, z - 0.7f), V(x + e * (w / 2 + 0.7f), h - 0.1f, z + d + 0.7f), V(x, h + w * 0.22f, z + d + 0.7f), V(x, h + w * 0.22f, z - 0.7f)); foreach (float q in new[] { z, z + d }) Sheet(k, white, V(x - w / 2, h - 0.1f, q), V(x + w / 2, h - 0.1f, q), V(x, h + w * 0.22f - 0.15f, q), V(x, h + w * 0.22f - 0.15f, q)); }
            void Arch(float x, float w, float y, float h) { k.Box(glass, V(x, y + h / 2, z0 - 0.06f), V(w, h, 0.14f), 0, 0.5f, true, true); k.Tube(glass, V(x, y + h, z0 - 0.13f), V(x, y + h, z0), w / 2, 24); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = a + Mathf.PI / 10; k.Tube(tile, V(x + Mathf.Cos(a) * w * 0.55f, y + h + Mathf.Sin(a) * w * 0.55f, z0 - 0.15f), V(x + Mathf.Cos(b) * w * 0.55f, y + h + Mathf.Sin(b) * w * 0.55f, z0 - 0.15f), 0.18f, 6, false); } }
            Hall(cx, 24, z0, 44, 13); Hall(cx - 31, 36, z0 + 8, 24, 8.4f); Hall(cx + 31, 36, z0 + 8, 24, 8.4f); Arch(cx, 7.4f, 0.2f, 7.4f); for (int i = 0; i < 4; i++) k.Box(wood, V(cx - 2.7f + i * 1.8f, 1.5f, z0 - 0.18f), V(1.6f, 3, 0.1f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { float x = cx + e * (17 + i * 6.6f); k.Box(glass, V(x, 3, z0 + 7.94f), V(3, 4.4f, 0.14f), 0, 0.5f, true, true); k.Tube(glass, V(x, 5.2f, z0 + 7.87f), V(x, 5.2f, z0 + 8), 1.5f, 18); }
            { float tx = cx - 17, tz = z0 + 5; Wide(k, white, tx, 0, tz, 7, 30, 7); Solids.Add(new Rect(tx - 3.5f, tz - 3.5f, 7, 7)); k.Box(tile, V(tx, 24, tz), V(7.5f, 0.4f, 7.5f), 0, 0.5f, true, true); Wide(k, white, tx, 30, tz, 5, 5, 5); k.Cyl(tile, V(tx, 35, tz), 4.4f, 2.6f, 4, true, 0.5f, 0.1f); foreach (int e in new[] { -1, 1 }) { foreach (bool side in new[] { false, true }) { var n = side ? V(e, 0, 0) : V(0, 0, e); var f = V(tx, 27, tz) + n * 3.52f; k.Tube(Pt("#F7F3E6", 0.5f), f, f + n * 0.12f, 1.9f, 28); k.Tube(Pt("#2B2E33", 0.5f), f + n * 0.05f, f + n * 0.1f, 2.05f, 28); k.Tube(Pt("#F7F3E6", 0.5f), f + n * 0.1f, f + n * 0.13f, 1.85f, 28); var u = side ? V(0, 0, 1) : V(1, 0, 0); k.Tube(Pt("#2B2E33", 0.5f), f + n * 0.17f, f + n * 0.17f + Vector3.up * 1.5f, 0.07f, 6); k.Tube(Pt("#2B2E33", 0.5f), f + n * 0.17f, f + n * 0.17f + u * 1.05f, 0.09f, 6); } } }
            Sign(V(cx, 11.6f, z0 - 0.12f), 180, "UNION STATION", "#7A3E2A", 12, 1.3f, root); yield return null; foreach (int e in new[] { -1, 1 }) { CoastLot(k, lit, fronts, Rect.MinMaxRect(e < 0 ? r.xMin + 4 : cx + 14, r.yMin + 8, e < 0 ? cx - 14 : r.xMax - 4, r.yMin + 30)); for (int i = 0; i < 4; i++) Palm(V(cx + e * 6.5f, 0, r.yMin + 7 + i * 8.6f), 14 + i % 3); }
            fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { Agave(p, cx + e * (15 + i * 9), z0 + 6.4f, 1, i); Shrub(p, cx + e * (18 + i * 9), z0 + 6.6f, 0.5f, "4C7D3A", "#C2387E", i); Bench(p, cx + e * 9.4f, r.yMin + 10 + i * 7, e > 0 ? 270 : 90); } }); var done = Done(k, lit, fronts, "Union Station"); while (done.MoveNext()) yield return null;
        }

        /// The arena by Figueroa: a glass oval under a leaning steel roof, screens over its plaza.
        IEnumerator LaArenaSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var fronts = OpenFronts(r); fronts.Pick = DowntownPick; var c = V(r.center.x + 4, 0, r.center.y + 4); var glass = Pt("#4E6E80", 0.85f); var steel = Sf("brushed", "#C9CED2"); var dark = Pt("#30363B", 0.5f); float ax = r.width / 2 - 9, az = r.height / 2 - 9; const int N = 48; Vector3 P(int i, float s, float y) { float a = i * Mathf.PI * 2 / N; return c + V(Mathf.Cos(a) * ax * s, y, Mathf.Sin(a) * az * s); } float Top(int i) => 17 + 4 * Mathf.Cos(i * Mathf.PI * 2 / N); k.Ground(Sf("slabs", "#C6C0B4"), r, 0.02f);
            for (int i = 0; i < N; i++) { Sheet(k, glass, P(i, 1, 0), P(i + 1, 1, 0), P(i + 1, 1, 9), P(i, 1, 9)); Sheet(k, steel, P(i, 1.03f, 9), P(i + 1, 1.03f, 9), P(i + 1, 1.09f, Top(i + 1)), P(i, 1.09f, Top(i))); Sheet(k, steel, P(i, 1.09f, Top(i)), P(i + 1, 1.09f, Top(i + 1)), P(i + 1, 0.5f, Top(i + 1) + 2.4f), P(i, 0.5f, Top(i) + 2.4f)); Sheet(k, steel, P(i, 0.5f, Top(i) + 2.4f), P(i + 1, 0.5f, Top(i + 1) + 2.4f), c + Vector3.up * 21, c + Vector3.up * 21); k.Tube(dark, P(i, 1.004f, 0), P(i, 1.004f, 9), 0.09f, 6, false); k.Tube(dark, P(i, 1.004f, 4.5f), P(i + 1, 1.004f, 4.5f), 0.07f, 6, false); if (i % 12 == 11) yield return null; }
            for (float x = -ax; x < ax - 0.5f; x += 1.2f) { float u = Mathf.Max(Mathf.Abs(x), Mathf.Abs(x + 1.2f)) / ax, h = az * Mathf.Sqrt(Mathf.Max(0, 1 - u * u)); if (h > 1) Solids.Add(new Rect(c.x + x, c.z - h, 1.2f, h * 2)); }
            { var p = V(r.xMin + 5, 0, r.yMin + 26); foreach (float z in new[] { -7f, 7 }) k.Cyl(dark, p + V(0, 0, z), 0.4f, 13, 10); k.Box(dark, p + V(0, 9.6f, 0), V(0.8f, 6.8f, 15), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) { lit.Box(Shapes.Glow(Shapes.Hex("#6E3CC0")), p + V(e * 0.42f, 9.6f, 0), V(0.04f, 6.2f, 14.4f), 0, 0.5f, true, true); Sign(p + V(e * 0.47f, 9.6f, 0), e * 90, "TONIGHT  TIP-OFF 7:30", "#F2B92E", 12, 1.8f, root); } } Sign(P(N / 2, 1.1f, 12.4f), 270, "FIGUEROA ARENA", "#30363B", 16, 1.9f, root);
            for (int i = 0; i < 8; i++) { Palm(V(r.xMin + 3, 0, r.yMin + 40 + i * 9), 12 + i % 3); if (i < 6) GlobeLamp(k, V(r.xMin + 9 + i * 18, 0, r.yMin + 3), 4.6f); } fronts.Details.Add(d => { var p = PenAt(d, Vector3.zero); for (int i = 0; i < 5; i++) { Bench(p, r.xMin + 6.5f, r.yMin + 42 + i * 13, 90); Bin(d, V(r.xMin + 6.5f, 0, r.yMin + 45 + i * 13)); } }); var done = Done(k, lit, fronts, "Arena"); while (done.MoveNext()) yield return null;
        }

        /// The tallest of them: a round tower that steps in on its way up to a lit glass crown.
        IEnumerator LaLibrarySteps(Rect r)
        {
            var k = new Kit { Chart = true }; var lit = new Kit(); var c = V(r.xMax - 26, 0, r.yMax - 26); var fronts = OpenFronts(new Rect(c.x - 24, c.z - 24, 48, 48)); fronts.Pick = DowntownPick; var stone = Sf("ashlar", "#DAD3C4"); var glass = Pt("#54707E", 0.85f); var steps3 = Sf("concrete", "#CFC6B4"); float y = 0;
            k.Cyl(glass, c, 17, 9, 40, false); for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; k.Cyl(stone, c + V(Mathf.Cos(a) * 17.6f, 0, Mathf.Sin(a) * 17.6f), 0.7f, 9, 10); } k.Cyl(stone, c + Vector3.up * 9, 18.6f, 1.2f, 40); y = 10.2f;
            foreach (var (floors, rad) in new[] { (22, 17.6f), (12, 15.4f), (9, 13), (6, 10.4f) })
            {
                for (int f = 0; f < floors; f++) { k.Cyl(stone, c + Vector3.up * y, rad, 1.5f, 36, false); k.Cyl(glass, c + Vector3.up * (y + 1.5f), rad - 0.12f, 2.3f, 36, false); y += 3.8f; if (f % 6 == 5) yield return null; } float h = floors * 3.8f; for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; k.Box(stone, c + V(Mathf.Cos(a) * rad, y - h / 2, Mathf.Sin(a) * rad), V(0.5f, h, 0.9f), -a * Mathf.Rad2Deg); } k.Cyl(stone, c + Vector3.up * y, rad + 0.5f, 1, 36);
            }
            k.Cyl(glass, c + Vector3.up * y, 9.6f, 9, 36); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFF1CF")), c + Vector3.up * (y + 1.2f), 9.75f, 1.1f, 36, false); lit.Cyl(Shapes.Glow(Shapes.Hex("#FFF1CF")), c + Vector3.up * (y + 6.6f), 9.75f, 1.1f, 36, false); k.Cyl(stone, c + Vector3.up * (y + 9), 10, 0.8f, 36); for (int i = -8; i < 8; i++) { float n = i * 2.2f, m = n + 2.2f, w = Mathf.Sqrt(17.7f * 17.7f - (n + m) * (n + m) / 4); Solids.Add(Rect.MinMaxRect(c.x - w, c.z + n, c.x + w, c.z + m)); } Sign(c + V(18.8f, 9.6f, 0), 90, "LIBRARY TOWER", "#6E5640", 8, 0.8f, root);
            for (int i = 0; i < 6; i++) StreetTree(c + V(-21, 0, -20 + i * 7.5f), i); fronts.Details.Add(g => { var p = PenAt(g, Vector3.zero); for (int i = 0; i < 5; i++) Bench(p, c.x - 19.2f, c.z - 14 + i * 6, 270); }); var done = Done(k, lit, fronts, "Library Tower"); while (done.MoveNext()) yield return null;
        }
    }
}
