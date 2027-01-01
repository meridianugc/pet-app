using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The museum: three wings of a palace round a court with a glass pyramid in it. The river wing is a gallery you walk
    /// into, 140 m of red walls and gold frames. What hangs there can go missing at night (LifeMuseum.cs). And under the
    /// left bank, the city of bones: two stairs, a loop of passages, a round chapel and a room smugglers use.
    public partial class Paris
    {
        public class Painting { public string Name, By; public int Worth; public GameObject Go; public Vector3 At; public float Yaw; }
        public static readonly List<Painting> Paintings = new List<Painting>();
        // The gallery inside: from x G0 to G1, z GS to GN, its doors on the court.
        const float G0 = 70, G1 = 212, GS = -66, GN = -46, GHigh = 9; public const float GDoor = 100;
        public static Rect Gallery => new Rect(-6000 + G0, -12600 + GS, G1 - G0, GN - GS);
        public static Vector3 GalleryDoor => new Vector3(-6000 + GDoor, 0, -12600 + GN + 4);
        public static Vector3 GalleryAt(float x, float z) => new Vector3(-6000 + x, 0, -12600 + z);
        public static Transform Museum;

        IEnumerator Louvre()
        {
            Piazza(62, -70, 246, 61.5f, 13, "#8E887E", "#E3D8C4"); Wing(66, 38, 242, 58, true, false); yield return null; Wing(222, -44, 242, 38, false, false); yield return null; Wing(66, -68, 242, -44, true, true); yield return null; yield return Hang(); yield return null;
            // The pyramid: glass on thin steel, a door in its west side, a spiral stair and a statue under it.
            { var k = K(150, -4); const float r = 15, h = 18; Vector3 c = P(150, -4), top = c + Vector3.up * h; const int n = 12; Vector3 E(int f, float t, float y) { var q = Quaternion.Euler(0, f * 90, 0); float s = r * (1 - y / h); return c + q * new Vector3(Mathf.Lerp(-s, s, t), y, -s); }
              for (int f = 0; f < 4; f++) { k.Tube(steel, E(f, 0, 0), top, 0.12f, 6, false); for (int i = 1; i < n; i++) { float t = i / (float)n; float reach = h * (1 - Mathf.Abs(t * 2 - 1)); var q = Quaternion.Euler(0, f * 90, 0); float s = Mathf.Lerp(-r, r, t); bool door = f == 1 && Mathf.Abs(s) < 2; Vector3 a = c + q * new Vector3(s, door ? 3 : 0, door ? -r * (1 - 3 / h) : -r), b = c + q * new Vector3(s, reach, -r * (1 - reach / h)); k.Tube(steel, a, b, 0.05f, 4, false); foreach (int e in new[] { -1, 1 }) { float len = e < 0 ? t : 1 - t; Vector3 g = c + q * new Vector3(s, 0, -r), z = Vector3.Lerp(E(f, e < 0 ? 0 : 1, 0), top, len); if (!door) k.Tube(steel, g, z, 0.04f, 4, false); } }
                  if (f != 1) { k.Tri(Town.Fit.HouseGlass, E(f, 0, 0), top, E(f, 1, 0), Vector2.zero, Vector2.up, Vector2.right); k.Tri(Town.Fit.HouseGlass, E(f, 1, 0), top, E(f, 0, 0), Vector2.right, Vector2.up, Vector2.zero); } else { Vector3 a = E(f, 0, 3), b = E(f, 1, 3); k.Tri(Town.Fit.HouseGlass, a, top, b, Vector2.zero, Vector2.up, Vector2.right); k.Tri(Town.Fit.HouseGlass, b, top, a, Vector2.right, Vector2.up, Vector2.zero); foreach (var (p, q2) in new[] { (0f, 0.43f), (0.57f, 1f) }) { Vector3 u = E(f, p, 0), v = E(f, p, 3), w = E(f, q2, 3), x = E(f, q2, 0); k.Face(Town.Fit.HouseGlass, u, v, w, x, Vector2.one); k.Face(Town.Fit.HouseGlass, x, w, v, u, Vector2.one); } } }
              Solid(135, -19, 165, -18.4f); Solid(135, 10.4f, 165, 11); Solid(164.4f, -19, 165, 11); Solid(135, -19, 135.6f, -6.2f); Solid(135, -1.8f, 135.6f, 11); k.Ground(EuroTex.Slabs("#D8CDB8"), L.R(135, -19, 165, 11), 0.03f, 0.4f); k.Cyl(marble, P(154, 0, -4), 2.2f, 1.4f, 24); Town.EuroStatue(k, marble, P(154, 1.4f, -4), 6, -90, 6); Solid(151.8f, -6.2f, 156.2f, -1.8f); Benches(145, -14, 160, -14, 2, 0); Benches(145, 6, 160, 6, 2, 180); Someone(144, 0.03f, -1, 90); Someone(158, 0.03f, 3, 200);
              foreach (var (x, z) in new[] { (112f, -4f), (182f, -26f), (182f, 18f) }) { k = K(x, z); k.Disc(water, P(x, 0.1f, z), 8, 3, 0.2f); k.Ring(slabs, P(x, 0, z), 8, 0.2f, 3); SolidShape(new List<Vector2> { new Vector2(x + 8, z), new Vector2(x - 4, z + 6.93f), new Vector2(x - 4, z - 6.93f) }, 0.6f); } }
            foreach (int e in new[] { -1, 1 }) { Lamps(74, -4 + e * 34, 206, -4 + e * 34, 8); K(68, -4 + e * 20).Block(sand, P(68, 0, -4 + e * 20), new Vector3(4, 4.4f, 2.4f)); Rider(K(68, -4 + e * 20), P(68, 4.4f, -4 + e * 20), -90, bronze); Solid(66, -4 + e * 20 - 1.2f, 70, -4 + e * 20 + 1.2f); } Stroll(66, -4, 130, -4); Stroll(76, 32, 214, 32); Stroll(214, -38, 76, -38); Stroll(200, -30, 200, 26);
        }

        /// A wing of the palace: arches below, tall windows above, flat columns, a tall slate roof with round windows. hollow: the gallery.
        void Wing(float x0, float z0, float x1, float z1, bool alongX, bool hollow)
        {
            const float H = 17; var m = sand; var slate = M("#5F6C78", 0.3f); var kits = new List<Kit>(); Kit At2(float x, float z) => K(x, z);
            void Shell(float a, float b, float c, float d, float lo, float hi) { for (float x = a; x < b - 0.1f; x += 60) { float e = Mathf.Min(b, x + 60); B(At2((x + e) / 2, (c + d) / 2), m, x, e, lo, hi, c, d); } }
            if (!hollow) { Shell(x0, x1, z0, z1, 0, H); Solid(x0, z0, x1, z1); }
            else
            {
                Shell(x0, x1, z0, GS, 0, H); Shell(x0, G0, GS, GN, 0, H); Shell(G1, x1, GS, GN, 0, H); Shell(x0, GDoor - 5, GN, z1, 0, H); Shell(GDoor + 5, x1, GN, z1, 0, H); Shell(GDoor - 5, GDoor + 5, GN, z1, 7.5f, H); Solid(x0, z0, x1, GS); Solid(x0, GS, G0, GN); Solid(G1, GS, x1, GN); Solid(x0, GN, GDoor - 5, z1); Solid(GDoor + 5, GN, x1, z1);
                var k = K(GDoor, z1); Town.EuroArches(k, m, P(GDoor + 5, 0, z1 + 0.05f), P(GDoor - 5, 0, z1 + 0.05f), 8, 3, 0.8f, 4.6f, 1, 0.8f, null, ash, true); foreach (float x in new[] { GDoor - 5, GDoor - 1.67f, GDoor + 1.67f, GDoor + 5 }) Solid(x - 0.34f, z1 - 0.8f, x + 0.34f, z1); Letters(P(GDoor, 8.5f, z1 + 0.5f), 0, "GRANDE GALERIE", "#8A6A3A", 9, 0.8f);
            }
            // The four outsides.
            foreach (var (at, yaw, len) in new[] { (P(x0, z0), 0f, x1 - x0), (P(x1, z0), -90f, z1 - z0), (P(x1, z1), 180f, x1 - x0), (P(x0, z1), 90f, z1 - z0) })
            {
                var s = new Site(L, at, yaw); int n = Mathf.Max(3, Mathf.RoundToInt(len / 6.2f)); float bay = len / n; bool gate = hollow && yaw == 180;
                for (int i = 0; i <= n; i++)
                {
                    float u = i * bay; var p = s.W(u, 0, 0); var k = K(p.x - L.Origin.x, p.z - L.Origin.y); bool open = gate && Mathf.Abs(p.x - L.Origin.x - GDoor) < 6.4f; if (!open) s.Box(k, ash, Mathf.Max(0, u - 0.5f), Mathf.Min(len, u + 0.5f), 0, 8.2f, -0.35f, 0); s.Box(k, ash, Mathf.Max(0, u - 0.45f), Mathf.Min(len, u + 0.45f), 9.2f, 15.6f, -0.3f, 0); s.Box(k, ash, Mathf.Max(0, u - 0.65f), Mathf.Min(len, u + 0.65f), 14.9f, 15.6f, -0.42f, 0); if (i % 2 == 0 && i < n) Town.EuroStatue(k, ash, s.W(u, H + 1.3f, 0.5f), 2.2f, yaw + 180, i); if (i == n) break;
                    float mid = u + bay / 2; var q = s.W(mid, 0, 0); k = K(q.x - L.Origin.x, q.z - L.Origin.y); if (!(gate && Mathf.Abs(q.x - L.Origin.x - GDoor) < 7)) Opening(k, s, mid, 0.9f, 2.5f, 6.2f, false, ash, dark, 0.3f); s.Box(k, ash, mid - 1.6f, mid + 1.6f, 9.6f, 14.4f, -0.14f, 0); s.Box(k, dark, mid - 1.15f, mid + 1.15f, 9.9f, 13.6f, -0.18f, -0.1f); s.Box(k, glass, mid - 1.1f, mid + 1.1f, 9.95f, 13.55f, -0.2f, -0.17f); s.Box(k, white, mid - 0.05f, mid + 0.05f, 9.9f, 13.6f, -0.24f, -0.18f); s.Box(k, white, mid - 1.1f, mid + 1.1f, 12.2f, 12.3f, -0.24f, -0.18f); if (i % 2 == 0) Town.EuroPediment(k, ash, ash, s.W(mid - 1.9f, 14.2f, -0.05f), s.W(mid + 1.9f, 14.2f, -0.05f), 0.9f, 0.3f); k.Tube(ash, s.W(mid, 19.3f, 1.4f), s.W(mid, 19.3f, 0.5f), 1, 14); k.Tube(dark, s.W(mid, 19.3f, 0.6f), s.W(mid, 19.3f, 0.46f), 0.72f, 14);
                }
                for (float u = 0; u < len - 0.1f; u += 60) { float e = Mathf.Min(len, u + 60); var p = s.W((u + e) / 2, 0, 0); var k = K(p.x - L.Origin.x, p.z - L.Origin.y); if (!gate || u > 0 && e < len) { } Town.EuroLedge(k, ash, s.W(u, 8.2f, 0), s.W(e, 8.2f, 0), 0.9f, 0.6f); Town.EuroLedge(k, ash, s.W(u, 15.6f, 0), s.W(e, 15.6f, 0), 1.2f, 0.9f); Town.EuroBalusters(k, ash, s.W(u, H, 0.3f), s.W(e, H, 0.3f), 1.1f); }
            }
            // The roof, higher over the ends and the middle.
            float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0, d = z1 - z0; void Slope(float a0, float a1, float b0, float b1, float foot, float rise, float lean) { var k = K((a0 + a1) / 2, (b0 + b1) / 2); Vector3 A(float x, float y, float z) => P(x, y, z); float t = foot + rise; Vector3 p = A(a0, foot, b0), q = A(a1, foot, b0), r = A(a1, foot, b1), s = A(a0, foot, b1), pt = A(a0 + lean, t, b0 + lean), qt = A(a1 - lean, t, b0 + lean), rt = A(a1 - lean, t, b1 - lean), st = A(a0 + lean, t, b1 - lean); k.Face(slate, p, pt, qt, q, Vector2.one * 0.4f); k.Face(slate, q, qt, rt, r, Vector2.one * 0.4f); k.Face(slate, r, rt, st, s, Vector2.one * 0.4f); k.Face(slate, s, st, pt, p, Vector2.one * 0.4f); k.Face(zinc, pt, st, rt, qt, Vector2.one * 0.4f); }
            Slope(x0 + 0.8f, x1 - 0.8f, z0 + 0.8f, z1 - 0.8f, H, 5.4f, 3.4f); foreach (float f in alongX ? new[] { 0.06f, 0.5f, 0.94f } : new[] { 0.5f }) { float x = alongX ? Mathf.Lerp(x0, x1, f) : cx, z = alongX ? cz : Mathf.Lerp(z0, z1, f), hx = alongX ? 9 : w / 2 - 0.5f, hz = alongX ? d / 2 - 0.5f : 9; float a = Mathf.Max(x0 + 0.5f, x - hx), b = Mathf.Min(x1 - 0.5f, x + hx); B(K(x, z), m, a, b, H, H + 4.4f, z - hz, z + hz); Town.EuroLedge(K(x, z), ash, P(a, H + 3.8f, z - hz), P(b, H + 3.8f, z - hz), 0.8f, 0.6f); Town.EuroLedge(K(x, z), ash, P(b, H + 3.8f, z + hz), P(a, H + 3.8f, z + hz), 0.8f, 0.6f); Slope(a, b, z - hz, z + hz, H + 4.4f, 8.6f, 3.2f); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Opening(K(x, z), new Site(L, P(x, 0, z + e * hz), e < 0 ? 0 : 180), (i - 1) * 4, H + 0.8f, 1.8f, 2.7f, false, ash, dark, 0.2f); }
            Museum = L.Root;
        }

        /// The gallery: oak floor, red walls, a vault with daylight along the top, benches, marbles down the middle, and the pictures.
        IEnumerator Hang()
        {
            var red = M("#7A2A2C", 0.12f); var oak = PocketPet.Look.Wood("#9A6B3E"); var panel = PocketPet.Look.Wood("#4A2E1C"); var plaster = M("#EFE6D2", 0.15f); Paintings.Clear();
            for (float x = G0; x < G1 - 0.1f; x += 35.5f)
            {
                float e = x + 35.5f; var k = K(x + 17, -56); k.Ground(oak, L.R(x, GS, e, GN), 0.03f, 0.6f); k.Face(red, P(x, 0, GS + 0.02f), P(x, 0, GS + 0.02f), P(x, GHigh, GS + 0.02f), P(e, GHigh, GS + 0.02f), Vector2.one); B(k, red, x, e, 0, GHigh, GS, GS + 0.12f); B(k, panel, x, e, 0, 1.1f, GS + 0.12f, GS + 0.2f); B(k, gold, x, e, 7.7f, 7.95f, GS + 0.12f, GS + 0.24f);
                foreach (var (a, b) in Cut(x, e, new[] { (GDoor - 5, GDoor + 5) })) { B(k, red, a, b, 0, GHigh, GN - 0.12f, GN); B(k, panel, a, b, 0, 1.1f, GN - 0.2f, GN - 0.12f); B(k, gold, a, b, 7.7f, 7.95f, GN - 0.24f, GN - 0.12f); }
                const int cut = 8; for (int i = 0; i < cut; i++) { Vector3 V(int j, float at) { float t = Mathf.PI * j / cut; return P(at, GHigh + Mathf.Sin(t) * 4.6f, (GS + GN) / 2 - Mathf.Cos(t) * (GN - GS) / 2); } bool sky = i == 3 || i == 4; k.Face(sky ? glow : plaster, V(i, x), V(i, e), V(i + 1, e), V(i + 1, x), Vector2.one * 0.3f); for (float r = x; r < e; r += 7.1f) k.Tube(i == 3 || i == 4 ? white : gold, V(i, r), V(i + 1, r), 0.12f, 4, false); }
                yield return null;
            }
            foreach (var (x, s) in new[] { (G0, 1), (G1, -1) }) { var k = K(x + s * 3, -56); B(k, red, Mathf.Min(x, x + s * 0.12f), Mathf.Max(x, x + s * 0.12f), 0, GHigh + 4.6f, GS, GN); B(k, panel, Mathf.Min(x, x + s * 0.2f), Mathf.Max(x, x + s * 0.2f), 0, 1.1f, GS, GN); } B(K(GDoor, GN), red, GDoor - 5, GDoor + 5, 7.5f, GHigh, GN - 0.12f, GN);
            for (int i = 0; i < 6; i++) { float x = 88 + i * 21; if (i > 0) { Town.EuroBenchAt(L, P(x - 9, -56), 90, false); Solid(x - 9.4f, -57, x - 8.6f, -55); } var k = K(x, -56); k.Block(marble, P(x, 0, -56), new Vector3(1.4f, 1.1f, 1.4f)); Town.EuroStatue(k, marble, P(x, 1.1f, -56), 2.5f, i % 2 == 0 ? 0 : 180, i + 5); Solid(x - 0.7f, -56.7f, x + 0.7f, -55.3f); }
            var all = new (string, string, int, float, float)[] { ("The Raft at Dawn", "T. Géraud", 420000, 4.6f, 3.2f), ("Water Lilies, Evening", "C. Mounet", 780000, 3.8f, 2), ("The King in Blue", "H. Rigault", 350000, 2.2f, 3), ("Liberty on the Barricade", "E. Delacour", 640000, 4, 3.2f), ("Dancers in the Wings", "E. Degard", 560000, 2.4f, 2.2f), ("Oranges and a Blue Jug", "P. Cézard", 510000, 2.4f, 1.8f), ("Night over the Harbor", "V. van Gael", 890000, 2.8f, 2.2f), ("The Lacemaker's Window", "J. Vermeel", 720000, 1.5f, 1.8f), ("Storm at Étretat", "G. Courbin", 380000, 3.4f, 2.4f), ("The Card Players", "P. Cézard", 600000, 2.8f, 2.2f) };
            for (int i = 0; i < all.Length; i++) { var (name, by, worth, w, h) = all[i]; bool south = i % 2 == 0; float x = 82 + i / 2 * 27 + (south ? 0 : 12); if (!south && Mathf.Abs(x - GDoor) < 8) x = GDoor + 12; Add(name, by, worth, P(x, 3.4f, south ? GS + 0.16f : GN - 0.16f), south ? 180 : 0, w, h, i); yield return null; }
            Add("The Lady Who Knows", "L. da Monti", 2400000, P(G1 - 0.18f, 3.2f, -56), 90, 1.7f, 2.3f, 10); { var k = K(G1, -56); for (int i = 0; i < 7; i++) { var p = P(G1 - 5, 0, -61 + i * 1.66f); k.Cyl(gold, p, 0.2f, 0.05f, 10); k.Cyl(gold, p, 0.03f, 0.95f, 6); k.Dome(gold, p + Vector3.up * 0.95f, 0.05f, 0.08f, 6, 3); if (i < 6) k.Tube(M("#8E1F24"), p + Vector3.up * 0.85f, p + new Vector3(0, 0.85f, 1.66f), 0.03f, 5, false); } }
            void Add(string name, string by, int worth, Vector3 at, float yaw, float w, float h, int kind) { var go = Canvas(L.Tile(at), at, yaw, w, h, kind); Paintings.Add(new Painting { Name = name, By = by, Worth = worth, Go = go, At = at, Yaw = yaw }); var p = at + Quaternion.Euler(0, yaw, 0) * new Vector3(w / 2 + 0.6f, -1.5f, -0.02f); var k = K(at.x - L.Origin.x, at.z - L.Origin.y); k.Box(gold, p, new Vector3(0.44f, 0.26f, 0.03f), yaw, 1, true, true); }
        }

        /// An old master in a deep gold frame, painted in a few dozen strokes. It hangs with its back to +z.
        GameObject Canvas(Transform parent, Vector3 at, float yaw, float w, float h, int kind)
        {
            var k = new Kit(); int layer = 0; void S(string hex, float x0, float x1, float y0, float y1) => k.Box(M(hex, 0.3f), new Vector3((x0 + x1) / 2 * w, (y0 + y1) / 2 * h, -0.06f - ++layer * 0.0012f), new Vector3((x1 - x0) * w, (y1 - y0) * h, 0.002f), 0, 1, true, true); void O(string hex, float x, float y, float r) { layer++; var p = new Vector3(x * w, y * h, 0); k.Tube(M(hex, 0.3f), p + Vector3.back * 0.05f, p + Vector3.back * (0.06f + layer * 0.0012f), r * h, 18); } void T(string hex, float ax, float ay, float bx, float by, float cx, float cy) { layer++; float z = -0.062f - layer * 0.0012f; Vector3 a = new Vector3(ax * w, ay * h, z), b = new Vector3(bx * w, by * h, z), c = new Vector3(cx * w, cy * h, z); if (Vector3.Cross(b - a, c - a).z > 0) (b, c) = (c, b); k.Tri(M(hex, 0.3f), a, b, c, Vector2.zero, Vector2.up, Vector2.right); }
            var r = new System.Random(kind * 31 + 7); float N() => (float)r.NextDouble();
            void Sky(params string[] bands) { for (int i = 0; i < bands.Length; i++) S(bands[i], -0.5f, 0.5f, 0.5f - (i + 1f) / bands.Length, 0.5f - i / (float)bands.Length); }
            switch (kind)
            {
                case 0: Sky("#6E7A84", "#8E8F88", "#C9B07A", "#D9A860", "#3E5660", "#2B444E", "#22383F"); T("#5A3A20", -0.36f, -0.3f, 0.34f, -0.3f, 0.26f, -0.14f); T("#5A3A20", -0.36f, -0.3f, 0.26f, -0.14f, -0.3f, -0.16f); T("#D9CDB0", -0.12f, -0.12f, -0.1f, 0.36f, 0.16f, -0.04f); S("#4A2E1A", -0.115f, -0.095f, -0.2f, 0.4f); for (int i = 0; i < 9; i++) { float x = -0.26f + i * 0.06f; T(i % 3 == 0 ? "#8E3A2A" : "#B98A5E", x - 0.03f, -0.18f, x + 0.03f, -0.18f, x + 0.02f, -0.02f + i * 0.02f); O("#D9A988", x + 0.02f, 0.01f + i * 0.02f, 0.022f); } break;
                case 1: Sky("#5A7A8A", "#6E8A7A", "#4F7A6E", "#3E6A6A", "#355E66", "#2E5060"); for (int i = 0; i < 26; i++) { float x = N() - 0.5f, y = N() * 0.8f - 0.46f; S(i % 2 == 0 ? "#6E9A5E" : "#8AAE6E", Mathf.Max(-0.5f, x - 0.06f), Mathf.Min(0.5f, x + 0.06f), y - 0.012f, y + 0.012f); if (i % 3 == 0) { O("#E9A9BC", Mathf.Clamp(x, -0.46f, 0.46f), y + 0.03f, 0.024f); O("#F9E4EA", Mathf.Clamp(x, -0.46f, 0.46f), y + 0.034f, 0.012f); } } break;
                case 2: Sky("#5A2A22", "#6E3228", "#4A221C"); T("#7A3A30", -0.5f, 0.5f, -0.1f, 0.5f, -0.5f, -0.3f); T("#24408A", -0.36f, -0.5f, 0.4f, -0.5f, 0.02f, 0.26f); T("#EDE6D4", -0.2f, -0.5f, 0.02f, -0.5f, -0.02f, 0.2f); for (int i = 0; i < 12; i++) O("#C9A227", N() * 0.3f, -0.45f + N() * 0.5f, 0.012f); O("#5A4030", 0.02f, 0.34f, 0.1f); O("#E3B594", 0.02f, 0.31f, 0.066f); S("#F3ECDC", -0.05f, 0.09f, 0.2f, 0.25f); break;
                case 3: Sky("#8E8A78", "#B9A880", "#C9B48A", "#8A7A5E", "#5A4A38"); T("#6E5A44", -0.5f, -0.5f, 0.5f, -0.5f, 0.1f, -0.06f); T("#D9B877", -0.1f, -0.16f, 0.16f, -0.16f, 0.05f, 0.2f); O("#E3B594", 0.05f, 0.24f, 0.04f); S("#4A2E1A", 0.115f, 0.128f, 0.05f, 0.46f); S("#0055A4", 0.128f, 0.2f, 0.26f, 0.45f); S("#F3EEE2", 0.2f, 0.27f, 0.25f, 0.44f); S("#C8322E", 0.27f, 0.34f, 0.23f, 0.42f); for (int i = 0; i < 12; i++) { float x = -0.42f + i * 0.07f; T(i % 2 == 0 ? "#2E3440" : "#5A3A2A", x - 0.04f, -0.42f, x + 0.04f, -0.42f, x, -0.18f + N() * 0.1f); O("#C99A7A", x, -0.14f + N() * 0.06f, 0.026f); } break;
                case 4: Sky("#3E5A5E", "#4F6E6A", "#7A6E52", "#9A7E54"); for (int i = 0; i < 4; i++) { float x = -0.33f + i * 0.22f, y = -0.14f + i % 2 * 0.08f; T("#EAF0F0", x - 0.13f, y - 0.1f, x + 0.13f, y - 0.1f, x, y + 0.14f); T("#9FC3CE", x - 0.05f, y + 0.02f, x + 0.05f, y + 0.02f, x, y + 0.22f); O("#E3B594", x, y + 0.24f, 0.036f); O("#6A3A22", x + 0.01f, y + 0.262f, 0.026f); S("#E3B594", x - 0.018f, x - 0.004f, y - 0.32f, y - 0.1f); S("#E3B594", x + 0.02f, x + 0.034f, y - 0.32f, y - 0.1f); } break;
                case 5: Sky("#7E94A0", "#8FA0A0", "#A8A890"); S("#8A5A34", -0.5f, 0.5f, -0.5f, -0.18f); T("#F1ECDE", -0.4f, -0.4f, 0.3f, -0.42f, 0.1f, -0.1f); O("#2F5F9A", 0.24f, 0.02f, 0.15f); S("#2F5F9A", 0.19f, 0.29f, 0.1f, 0.3f); foreach (var (x, y) in new[] { (-0.24f, -0.16f), (-0.12f, -0.18f), (-0.18f, -0.06f), (0, -0.2f), (-0.3f, -0.24f) }) { O("#D9731F", x, y, 0.085f); O("#F0A040", x - 0.015f, y + 0.025f, 0.04f); } break;
                case 6: Sky("#152A5A", "#1B3A78", "#24508E", "#2B5F92", "#1E4470", "#142E4E"); foreach (var (x, y, s) in new[] { (-0.34f, 0.34f, 0.05f), (-0.1f, 0.4f, 0.036f), (0.12f, 0.28f, 0.056f), (0.36f, 0.36f, 0.08f), (-0.22f, 0.2f, 0.034f), (0.28f, 0.16f, 0.034f) }) { O("#5E86A8", x, y, s * 1.7f); O("#E8C94A", x, y, s); O("#FBF3C0", x, y, s * 0.5f); } for (int i = 0; i < 9; i++) { float x = -0.44f + i * 0.11f; S("#E8B93A", x, x + 0.02f, -0.34f, -0.06f); S("#0F1E30", x - 0.04f, x + 0.06f, -0.06f, 0.0f + N() * 0.07f); } T("#0F1A28", -0.4f, -0.5f, 0, -0.5f, -0.24f, -0.3f); break;
                case 7: Sky("#C9BE9E", "#BDB08C", "#A89A78"); S("#DDE3DA", -0.48f, -0.3f, -0.1f, 0.46f); T("#D9B23A", -0.28f, -0.5f, 0.36f, -0.5f, 0.06f, 0.16f); T("#2F5F9A", -0.1f, -0.5f, 0.36f, -0.5f, 0.12f, -0.16f); O("#E9C4A4", 0.02f, 0.2f, 0.095f); O("#6A4628", 0.05f, 0.26f, 0.09f); O("#E9C4A4", 0, 0.18f, 0.075f); S("#F1ECE0", -0.3f, 0.08f, -0.3f, -0.24f); break;
                case 8: Sky("#4A5560", "#5E6A72", "#7E8886", "#3E5A5E", "#2E4A50"); T("#D9D2BE", 0.14f, -0.14f, 0.5f, -0.14f, 0.5f, 0.32f); T("#C9C0A8", 0.14f, -0.14f, 0.3f, 0.22f, 0.5f, 0.3f); for (int i = 0; i < 12; i++) { float y = -0.14f - i * 0.028f; S("#DDE6E4", -0.5f + N() * 0.5f, 0.1f + N() * 0.3f, y - 0.006f, y + 0.006f); } T("#2A2420", -0.34f, -0.24f, -0.12f, -0.24f, -0.2f, -0.3f); T("#C9BFA4", -0.24f, -0.23f, -0.23f, 0.02f, -0.12f, -0.2f); break;
                case 9: Sky("#6A4A2E", "#5A3E28", "#7A5432"); S("#8E5A2A", -0.3f, 0.3f, -0.26f, -0.14f); S("#6E421E", -0.26f, -0.2f, -0.5f, -0.26f); S("#6E421E", 0.2f, 0.26f, -0.5f, -0.26f); foreach (int e in new[] { -1, 1 }) { T(e < 0 ? "#3E4A6A" : "#A88A5A", e * 0.46f, -0.4f, e * 0.16f, -0.4f, e * 0.3f, 0.24f); O("#C98F6A", e * 0.28f, 0.27f, 0.066f); S(e < 0 ? "#5A3A22" : "#8A6A3A", e * 0.28f - 0.09f, e * 0.28f + 0.09f, 0.32f, 0.36f); S("#F3ECDC", e * 0.1f - 0.02f, e * 0.1f + 0.02f, -0.1f, -0.03f); } S("#24382E", -0.025f, 0.025f, -0.14f, 0.14f); break;
                default: Sky("#8A9A7E", "#93A080", "#7E8E6A", "#6E7A56", "#5E6644"); T("#5E7A7E", -0.5f, 0, -0.1f, 0, -0.34f, 0.22f); T("#54706E", 0.5f, 0.02f, 0.1f, 0.02f, 0.36f, 0.2f); S("#A89A6A", 0.24f, 0.28f, -0.2f, 0); S("#A89A6A", 0.2f, 0.27f, -0.1f, -0.07f); T("#2E2418", -0.44f, -0.5f, 0.44f, -0.5f, 0, 0.24f); O("#2A1C12", 0, 0.24f, 0.155f); S("#2A1C12", -0.19f, -0.1f, -0.02f, 0.26f); S("#2A1C12", 0.1f, 0.19f, -0.02f, 0.26f); O("#DDB27E", 0, 0.22f, 0.108f); O("#DDB27E", 0, 0.16f, 0.09f); T("#DDB27E", -0.13f, 0.02f, 0.13f, 0.02f, 0, 0.16f); O("#D2A46E", 0, -0.02f, 0.09f); foreach (int e in new[] { -1, 1 }) { S("#4A3020", e * 0.055f - 0.026f, e * 0.055f + 0.026f, 0.235f, 0.247f); S("#C99A66", e * 0.055f - 0.03f, e * 0.055f + 0.03f, 0.262f, 0.27f); } S("#C4925E", -0.008f, 0.012f, 0.18f, 0.24f); S("#A8583E", -0.036f, 0.04f, 0.148f, 0.156f); S("#A8583E", 0.034f, 0.048f, 0.154f, 0.162f); S("#C99A66", -0.28f, 0.2f, -0.36f, -0.28f); S("#C99A66", -0.1f, 0.24f, -0.33f, -0.25f); break;
            }
            foreach (var (x0, x1, y0, y1) in new[] { (-0.5f, 0.5f, 0.5f, 0.5f), (-0.5f, 0.5f, -0.5f, -0.5f) }) k.Box(gold, new Vector3(0, (y0 < 0 ? -1 : 1) * (h / 2 + 0.09f), -0.05f), new Vector3(w + 0.4f, 0.2f, 0.12f), 0, 1, true, true); foreach (int e in new[] { -1, 1 }) { k.Box(gold, new Vector3(e * (w / 2 + 0.09f), 0, -0.05f), new Vector3(0.2f, h + 0.4f, 0.12f), 0, 1, true, true); k.Box(dark, new Vector3(e * (w / 2 - 0.01f), 0, -0.09f), new Vector3(0.03f, h, 0.05f), 0, 1, true, true); foreach (int f in new[] { -1, 1 }) k.Dome(gold, new Vector3(e * (w / 2 + 0.09f), f * (h / 2 + 0.09f), -0.08f), 0.13f, 0.13f, 8, 3); }
            var go = k.Build(parent, "Painting", false, true); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); return go;
        }

        // ---------- Under the streets ----------

        /// The four walls and the steps of one of the stairs down.
        void StairDown(Rect r)
        {
            var wall = EuroTex.Stone("#A89C84", 0.9f); var k = K(r.center.x, r.center.y); int n = 40; for (int i = 0; i < n; i++) { float z0 = Mathf.Lerp(r.yMin, r.yMax, i / (float)n), z1 = Mathf.Lerp(r.yMin, r.yMax, (i + 1f) / n), y = Mathf.Lerp(Bones, 0, (i + 0.5f) / n); B(k, slabs, r.xMin, r.xMax, y - 0.6f, y + 0.02f, z0, z1); }
            k.Face(wall, P(r.xMin, Bones, r.yMin), P(r.xMin, 0, r.yMin), P(r.xMin, 0, r.yMax), P(r.xMin, Bones, r.yMax), Vector2.one * 0.5f); k.Face(wall, P(r.xMax, Bones, r.yMax), P(r.xMax, 0, r.yMax), P(r.xMax, 0, r.yMin), P(r.xMax, Bones, r.yMin), Vector2.one * 0.5f);
            // The end over the way in, with a round arch in it.
            float x = r.center.x; B(k, wall, r.xMin, x - 2, Bones, 0, r.yMin - 0.3f, r.yMin); B(k, wall, x + 2, r.xMax, Bones, 0, r.yMin - 0.3f, r.yMin); B(k, wall, x - 2, x + 2, Bones + 3, 0, r.yMin - 0.3f, r.yMin); Letters(P(x, Bones + 3.8f, r.yMin + 0.06f), 0, "ARRÊTE ! C'EST ICI L'EMPIRE DE LA MORT", "#2B2622", 6.4f, 0.42f);
            var cope = EuroTex.Stone("#D2C7AF"); foreach (int e in new[] { -1, 1 }) { float a = e < 0 ? r.xMin - 0.4f : r.xMax; B(k, cope, a, a + 0.4f, 0, 1, r.yMin - 0.4f, r.yMax); foreach (float z in new[] { r.yMin, r.yMax }) { k.Block(cope, P(a + 0.2f, 0, z), new Vector3(0.7f, 1.4f, 0.7f)); k.Dome(warm, P(a + 0.2f, 1.4f, z), 0.24f, 0.4f, 8, 3); } } B(k, cope, r.xMin, r.xMax, 0, 1, r.yMin - 0.4f, r.yMin);
            foreach (float t in new[] { 0.3f, 0.7f }) foreach (int e in new[] { -1, 1 }) { var p = P(e < 0 ? r.xMin + 0.1f : r.xMax - 0.1f, Mathf.Lerp(Bones, 0, t) + 2, Mathf.Lerp(r.yMin, r.yMax, t)); k.Dome(warm, p, 0.16f, 0.26f, 8, 3); }
        }

        void Catacombs()
        {
            // Up on the square: the bronze lion, two little green houses, a queue.
            foreach (var r in Without(Rect.MinMaxRect(62, -411.5f, 149.5f, -334.5f), Holes())) K(r.center.x, r.center.y).Ground(slabs, L.R(r.xMin, r.yMin, r.xMax, r.yMax), 0.016f, 0.5f); StairDown(DownA); var k = K(124, -356);
            k.Block(sand, P(124, 0, -372), new Vector3(9, 4, 5)); k.Tube(bronze, P(120.6f, 5.4f, -372), P(126, 5.7f, -372), 1.3f, 14, true, 1.6f); k.Dome(bronze, P(127, 5.4f, -372), 1.9f, 2.4f, 14, 6); k.Dome(bronze, P(128.2f, 6.2f, -372), 1.1f, 1.2f, 12, 5); foreach (int e in new[] { -1, 1 }) { k.Tube(bronze, P(126.6f, 4.3f, -372 + e * 1.1f), P(129, 4.2f, -372 + e * 1.1f), 0.42f, 8); k.Tube(bronze, P(121, 4.4f, -372 + e * 1.2f), P(123.4f, 4.3f, -372 + e * 1.4f), 0.55f, 8); k.Dome(bronze, P(127.6f, 7.3f, -372 + e * 0.8f), 0.3f, 0.4f, 7, 3); } Solid(119.5f, -374.5f, 128.5f, -369.5f);
            foreach (float x in new[] { 86f, 112f }) { var g = EuroTex.Stone("#E2D8C2"); B(k, g, x - 3.4f, x + 3.4f, 0, 5, -346, -339); Solid(x - 3.4f, -346, x + 3.4f, -339); var s = At(x, -346, 0); Town.EuroArches(k, g, s.W(-3.4f, 0, -0.05f), s.W(3.4f, 0, -0.05f), 5, 3, 0.6f, 2.6f, 1, 0.5f, dark, ash); Town.EuroLedge(k, ash, s.W(-3.4f, 4.6f, 0), s.W(3.4f, 4.6f, 0), 0.6f, 0.5f); k.Hip(zinc, P(x, 5.2f, -342.5f), 6.8f, 7, 1.6f, 0); }
            Letters(P(100, 2.6f, -375.6f), 0, "CATACOMBES", "#F6EBD2", 5, 0.6f); { B(k, green, 97, 103, 2.2f, 3, -375.9f, -375.7f); foreach (float x in new[] { 97.1f, 102.9f }) k.Cyl(green, P(x, 0, -375.8f), 0.08f, 3.1f, 8); Letters(P(100, 2.6f, -375.95f), 180, "CATACOMBES", "#F6EBD2", 5, 0.6f); }
            Trees(Town.EuroPlant.Linden, 8, 70, -344, 70, -360, 70, -376, 70, -392, 142, -344, 142, -360, 142, -392, 122, -396); Benches(76, -352, 76, -390, 4, 90); Lamps(82, -360, 138, -360, 4); Stroll(76, -365, 144, -365); Stroll(134, -340, 134, -406); foreach (int i in new[] { 0, 1, 2 }) Someone(99 + i * 0.8f, 0.02f, -370 + i * 1.3f, 180);
            // Down below: from one stair to the other, a round chapel halfway, and a passage the maps leave out.
            void Deep(string name, float half, float high, params float[] xz) { var d = new Abroad.Deck { Name = name, Half = half, Roof = high }; for (int i = 0; i < xz.Length; i += 2) d.P.Add(P(xz[i], Bones, xz[i + 1])); L.Decks.Add(d.Close()); }
            Deep("Catacombes", 1.7f, 3, 100, -406.5f, 100, -444, 12, -444, 12, -406.5f); Deep("Chapelle", 6.6f, 5, 52, -444, 60, -444); Deep("Le passage", 1.2f, 3, 56, -450, 56, -474); Deep("La cache", 4.6f, 3, 53, -478, 59, -478);
            Tunnel(100, -444, 100, -408.3f, 2, 0); Tunnel(66.5f, -444, 100, -444, 2, 3); Tunnel(12, -444, 45.5f, -444, 2, 3); Tunnel(12, -444, 12, -408.3f, 2, 0); Tunnel(56, -473.4f, 56, -450.4f, 1.5f, 3); Room(45.4f, -451, 66.6f, -437, 5, 1); Room(48, -483, 64, -473.4f, 3, 2);
            { var q = K(56, -478); foreach (var (x, z, s) in new[] { (50f, -481f, 1.1f), (51.4f, -481.2f, 0.9f), (50.4f, -480.8f, 0.7f), (62f, -481.4f, 1.1f), (62.2f, -475f, 1f) }) { q.Block(wood, P(x, Bones + (s < 0.8f ? 1.1f : 0), z), new Vector3(s, s, s)); q.Box(iron, P(x, Bones + s * 0.5f + (s < 0.8f ? 1.1f : 0), z), new Vector3(s + 0.03f, 0.06f, s + 0.03f), 0, 1, true, true); } q.Block(M("#3A4A3A"), P(56, Bones, -481.6f), new Vector3(1.8f, 0.8f, 0.9f)); q.Block(gold, P(56, Bones + 0.8f, -481.6f), new Vector3(0.9f, 0.18f, 0.5f)); q.Cyl(wood, P(58.4f, Bones, -481), 0.4f, 0.9f, 12); q.Cyl(warm, P(58.4f, Bones + 0.9f, -481), 0.05f, 0.24f, 6); }
        }

        /// A passage under the ground along x or z: rough stone, a lamp every few meters, and (at its ends: bits 1, 2) nothing in the way.
        void Tunnel(float x0, float z0, float x1, float z1, float half, int bones)
        {
            var wall = EuroTex.Stone("#8E8370", 0.8f); var floor = Surf.Get("gravel", "#7A6E5A", 1, true) ?? gravel; bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0); float len = alongX ? x1 - x0 : z1 - z0, y = Bones, high = 3; for (float s = 0; s < len - 0.1f; s += 12)
            {
                float e = Mathf.Min(len, s + 12); var k = K(alongX ? x0 + (s + e) / 2 : x0, alongX ? z0 : z0 + (s + e) / 2); Vector3 A(float t, float side, float up) => alongX ? P(x0 + t, y + up, z0 + side) : P(x0 - side, y + up, z0 + t);
                k.Face(floor, A(s, half, 0), A(e, half, 0), A(e, -half, 0), A(s, -half, 0), Vector2.one * 0.4f); k.Face(wall, A(s, -half, high), A(e, -half, high), A(e, half, high), A(s, half, high), Vector2.one * 0.4f); k.Face(wall, A(s, half, 0), A(s, half, high), A(e, half, high), A(e, half, 0), Vector2.one * 0.5f); k.Face(wall, A(e, -half, 0), A(e, -half, high), A(s, -half, high), A(s, -half, 0), Vector2.one * 0.5f);
                foreach (int o in new[] { -1, 1 }) k.Face(slabs, A(s, o * half, 0.01f), A(s, o * half, 0.01f), A(e, o * half, 0.01f), A(e, o * half, 0.01f), Vector2.one); k.Dome(warm, A((s + e) / 2, half - 0.12f, 2.1f), 0.12f, 0.24f, 7, 3); k.Tube(iron, A((s + e) / 2, half, 2), A((s + e) / 2, half - 0.16f, 2.1f), 0.03f, 5, false);
                if (bones > 0) for (float t = s + 0.6f; t < e; t += 1.2f) foreach (int o in new[] { -1, 1 }) Skull(k, A(t, o * (half - 0.1f), 1.5f), alongX ? (o < 0 ? 180 : 0) : o < 0 ? 90 : -90);
            }
            // Where it bends, the corner is part of the long one.
            foreach (var (cx, cz) in new[] { (100f, -444f), (12f, -444f) }) if (!alongX && x0 == cx) { var k = K(cx, cz); B(k, floor, cx - half, cx + half, y - 0.1f, y, cz - half, cz + half); B(k, wall, cx - half, cx + half, y + high, y + high + 0.1f, cz - half, cz + half); B(k, wall, cx - half - 0.2f, cx + half + 0.2f, y, y + high, cz - half - 0.2f, cz - half); float w = cx > 50 ? cx + half : cx - half - 0.2f; B(k, wall, w, w + 0.2f, y, y + high, cz - half, cz + half); }
        }

        /// A chamber with openings where the passages come in: 1 the chapel, 2 the smugglers' room.
        void Room(float x0, float z0, float x1, float z1, float high, int kind)
        {
            var wall = EuroTex.Stone("#8E8370", 0.8f); var bone = M("#D9CDB0", 0.15f); var floor = EuroTex.Slabs("#6E6454"); float y = Bones; var k = K((x0 + x1) / 2, (z0 + z1) / 2); B(k, floor, x0, x1, y - 0.1f, y, z0, z1); B(k, wall, x0, x1, y + high, y + high + 0.2f, z0, z1);
            void Side(float ax, float az, float bx, float bz, float gap, float at) { bool alongX = az == bz; float a = alongX ? ax : az, b = alongX ? bx : bz; foreach (var (p, q, lo) in gap > 0 ? new[] { (a, at - gap, 0f), (at + gap, b, 0f), (at - gap, at + gap, 3f) } : new[] { (a, b, 0f) }) if (alongX) B(k, wall, p, q, y + lo, y + high, az - 0.15f, az + 0.15f); else B(k, wall, ax - 0.15f, ax + 0.15f, y + lo, y + high, p, q); }
            if (kind == 2) { Side(x0, z0, x1, z0, 0, 0); Side(x0, z1, x1, z1, 1.5f, 56); Side(x0, z0, x0, z1, 0, 0); Side(x1, z0, x1, z1, 0, 0); k.Dome(warm, P(56, y + 2.2f, z0 + 0.4f), 0.16f, 0.3f, 8, 3); return; }
            Side(x0, z0, x1, z0, 1.5f, 56); Side(x0, z1, x1, z1, 0, 0); Side(x0, z0, x0, z1, 2, -444); Side(x1, z0, x1, z1, 2, -444);
            // Bones stacked to the shoulder, rows of skulls between them, a barrel of bones in the middle, an altar and a lamp.
            foreach (var (z, yaw) in new[] { (z0 + 0.35f, 180f), (z1 - 0.35f, 0f) }) { B(k, bone, x0 + 1.6f, z < -444 ? 53.6f : x1 - 1.6f, y, y + 2.1f, z - 0.2f, z + 0.2f); if (z < -444) B(k, bone, 58.4f, x1 - 1.6f, y, y + 2.1f, z - 0.2f, z + 0.2f); for (int row = 0; row < 3; row++) for (float x = x0 + 1.8f; x < x1 - 1.6f; x += 0.42f) { if (z < -444 && Mathf.Abs(x - 56) < 2.5f) continue; Skull(k, P(x, y + 0.5f + row * 0.72f, z + (z < -444 ? 0.18f : -0.18f)), yaw); } }
            k.Cyl(bone, P(56, y, -441), 0.7f, 2.2f, 16, true, 0.5f, 0.9f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; Skull(k, P(56 + Mathf.Cos(a) * 0.85f, y + 1.1f, -441 + Mathf.Sin(a) * 0.85f), -a * Mathf.Rad2Deg - 90); Skull(k, P(56 + Mathf.Cos(a) * 0.95f, y + 1.9f, -441 + Mathf.Sin(a) * 0.95f), -a * Mathf.Rad2Deg - 90); } k.Cyl(iron, P(56, y + 4.9f, -445), 0.03f, -1.6f, 5); k.Cyl(gold, P(56, y + 3.1f, -445), 0.5f, 0.1f, 14); k.Dome(warm, P(56, y + 3.2f, -445), 0.3f, 0.4f, 10, 4);
            foreach (var (x, z) in new[] { (x0 + 0.8f, z0 + 0.8f), (x1 - 0.8f, z0 + 0.8f), (x0 + 0.8f, z1 - 0.8f), (x1 - 0.8f, z1 - 0.8f) }) { Town.EuroColumn(k, wall, P(x, y, z), 0.42f, high); k.Dome(warm, P(x, y + 2.4f, z + (z < -444 ? 0.55f : -0.55f)), 0.12f, 0.24f, 7, 3); }
        }

        /// It looks away from the wall behind it (its back to yaw's far side).
        void Skull(Kit k, Vector3 at, float yaw)
        {
            var bone = M("#E3D8BC", 0.15f); var q = Quaternion.Euler(0, yaw, 0); k.Dome(bone, at, 0.14f, 0.13f, 7, 3); k.Box(bone, at + q * new Vector3(0, -0.06f, -0.03f), new Vector3(0.17f, 0.13f, 0.16f), q, Vector2.one, true, true); foreach (int e in new[] { -1, 1 }) k.Box(dark, at + q * new Vector3(e * 0.05f, 0.01f, -0.125f), new Vector3(0.055f, 0.05f, 0.03f), q, Vector2.one, true, true);
        }

        /// Woods and fields round the city, between it and the airport.
        void Woods()
        {
            Grove(0, 0, 720, 1000, 150, 5, Town.EuroPlant.Plane, Town.EuroPlant.Linden, Town.EuroPlant.Birch); var r = new System.Random(88); for (int i = 0; i < 70; i++) { float x = (float)r.NextDouble() * 1900 - 950, z = -590 - (float)r.NextDouble() * 310; if (NearWay(x, z, 8)) continue; Trees(i % 3 == 0 ? Town.EuroPlant.Birch : Town.EuroPlant.Linden, 9, x, z); }
            foreach (var (x, z, s) in new[] { (-820f, -120f, 1), (-840f, 260f, 2), (800f, -260f, 3), (820f, 380f, 4), (780f, -40f, 5) }) { House(x, z, x + 14, z + 9, "old paris", 2, 700 + s, 15, s, false); House(x + 22, z + 3, x + 32, z + 11, "old paris", 1, 710 + s, 15, s + 2, false); }
        }

        protected override void Spots()
        {
            Counter("cafe", -300, 14, "CAFÉ DES CHAMPS", "#F6EBD2", "#8E1F24"); Counter("cafe", -60, 74, "CAFÉ MARLY", "#F6EBD2", "#1B2F63"); Counter("bakery", -200, 74, "BOULANGERIE JULIEN", "#F6EBD2", "#7A4A22"); Counter("bakery", 200, -188, "PÂTISSERIE DE L'ÎLE", "#FFFFFF", "#C9708A"); Counter("bistro", 160, 74, "BISTROT LUCIEN", "#F6EBD2", "#8E1F24"); Counter("bistro", 30, -250, "CHEZ GEORGES", "#F6EBD2", "#4A2A1C"); Counter("crepe", -290, 300, "CRÊPERIE DU TERTRE", "#FFFFFF", "#27405A"); Counter("wine", 300, -190, "CAVE NOTRE-DAME", "#F6EBD2", "#5A1F2C"); Counter("seafood", -180, 148, "HUÎTRERIE RÉGIS", "#FFFFFF", "#1F5F8A"); Counter("cafe", 40, -330, "CAFÉ DE FLORE", "#FFFFFF", "#1F4E3C");
            Doors["biz-moulin"] = FrontDoor(-346, 250, "LE COQ ÉCARLATE", "#F2C230", "#8E1F24"); Doors["biz-parfum"] = FrontDoor(-60, 157, "MAISON DELAROCHE", "#E8C35A", "#1B2F63"); Doors["parisflat"] = FrontDoor(40, 200, "APPARTEMENT HAUSSMANN", "#F6EBD2", "#1E2124", true); Doors["parisatelier"] = FrontDoor(-290, 338, "ATELIER", "#F6EBD2", "#3E5A6A", true);
            Doors["parisboat"] = new Aurelia.DoorSpot { Door = P(-176, RivN + 0.4f), Stand = P(-176, RivN + 1.7f), Face = 180, Ok = true };
            Stroll(-540, 73, 540, 73); Stroll(-630, 157, 250, 157); Stroll(62, -540, 62, -252); Stroll(246.5f, 10, 246.5f, 440); Stroll(-346, -140, -346, 440); Stroll(-134, 10, -134, 440); Stroll(394, -60, 394, 440); Stroll(100, -249, 440, -249); Stroll(-620, -249, -530, -249);
        }
    }
}
