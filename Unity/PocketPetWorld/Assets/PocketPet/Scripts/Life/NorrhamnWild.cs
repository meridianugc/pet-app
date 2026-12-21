using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Build 6, Sweden's wild side around Norrhamn: the lake country of spruce and birch
    /// forest with still lakes, red cabins, saunas and jetties; and the archipelago east of
    /// Djurö, dozens of smooth granite islets with pines, red summer houses, boathouses and a
    /// lighthouse on the outermost skerry.
    public static partial class Norrhamn
    {
        /// The lakes (local rects). They're water inside the land: you can't walk on them.
        public static readonly Rect[] Lakes =
        {
            Rect.MinMaxRect(-2900, -820, -2480, -420),
            Rect.MinMaxRect(-1960, -780, -1620, -420),
            Rect.MinMaxRect(-2880, 360, -2480, 800),
            Rect.MinMaxRect(-2320, 960, -1820, 1360),
            Rect.MinMaxRect(1700, 700, 2300, 1150),
        };
        public static readonly List<Rect> Islets = new List<Rect>();
        public static Vector3 SaunaDoor, Lighthouse;

        static bool InLake(float x, float z, float pad)
        {
            foreach (var r in Lakes) if (x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad) return true;
            return false;
        }

        static IEnumerator Wilds()
        {
            var lakeM = EuroTex.Water("#2E5A6A");
            var shoreM = Shapes.Mat(Shapes.Hex("#B9A98A"), 0.05f);
            var rockM = EuroTex.Stone("#8C8884");
            var whiteTrim = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f);
            var roofBlack = Shapes.Mat(Shapes.Hex("#2B2B2E"), 0.3f);
            int n = 0;

            // The lakes: still water over the meadow, a pebble shore, a jetty and a red cabin with a sauna.
            for (int li = 0; li < Lakes.Length; li++)
            {
                var r = Lakes[li];
                L.Canals.Add(L.R(r.xMin, r.yMin, r.xMax, r.yMax));
                for (float x = r.xMin; x < r.xMax; x += 200)
                    for (float z = r.yMin; z < r.yMax; z += 200)
                    {
                        var q = Rect.MinMaxRect(x, z, Mathf.Min(x + 200, r.xMax), Mathf.Min(z + 200, r.yMax));
                        var k = K(q.center.x, q.center.y);
                        k.Ground(shoreM, L.R(q.xMin - 3, q.yMin - 3, q.xMax + 3, q.yMax + 3), 0.02f, 0.2f);
                        k.Ground(lakeM, L.R(q.xMin, q.yMin, q.xMax, q.yMax), 0.06f, 0.15f);
                    }
                // Boulders around the shore.
                for (int b = 0; b < 30; b++)
                {
                    bool alongX = b % 2 == 0;
                    float x = alongX ? R(r.xMin, r.xMax) : (b % 4 == 1 ? r.xMin - 2 : r.xMax + 2);
                    float z = alongX ? (b % 4 == 0 ? r.yMin - 2 : r.yMax + 2) : R(r.yMin, r.yMax);
                    K(x, z).Dome(rockM, P(x, -0.3f, z), R(0.8f, 2.2f), R(0.6f, 1.6f), 7, 2);
                }
                // The jetty and the cabin on the south shore.
                float jx = r.center.x, jz = r.yMin;
                var kk = K(jx, jz);
                kk.Box(wood, P(jx, 0.35f, jz + 9), new Vector3(2.4f, 0.12f, 18), 0, 0.5f);
                for (float z = jz + 1; z < jz + 18; z += 3) { kk.Cyl(bark, P(jx - 1.1f, -0.5f, z), 0.12f, 0.9f, 5, false); kk.Cyl(bark, P(jx + 1.1f, -0.5f, z), 0.12f, 0.9f, 5, false); }
                L.Dry.Add(L.R(jx - 1.2f, jz - 1, jx + 1.2f, jz + 18));
                var cab = Rect.MinMaxRect(jx - 14, jz - 22, jx - 4, jz - 14);
                RedCabin(cab, whiteTrim, roofBlack);
                var sauna = Rect.MinMaxRect(jx + 4, jz - 10, jx + 9, jz - 5);
                RedCabin(sauna, whiteTrim, roofBlack);
                kk.Block(brick, P(jx + 8, 2.6f, jz - 7), new Vector3(0.6f, 1.6f, 0.6f), 0, 0.5f);
                if (li == 0) SaunaDoor = P(sauna.center.x, sauna.yMax + 1.2f);
                // A canoe pulled up on the shore.
                kk.Box(Shapes.Mat(Shapes.Hex("#C8322E"), 0.5f), P(jx - 5, 0.25f, jz - 2.5f), new Vector3(0.8f, 0.4f, 4.6f), 20, 0.5f);
            }
            yield return null;

            // Spruce and birch forest in the southwest around the airport and the lakes.
            for (float x = -2990; x < -1410; x += 22)
                for (float z = -1490; z < -270; z += 22)
                {
                    float px = x + R(-8, 8), pz = z + R(-8, 8);
                    if (px > -2780 && px < -1620 && pz > -1290 && pz < -920) continue;      // the airport
                    if (Mathf.Abs(px + 2150) < 14 && pz > -1000) continue;                  // the airport road
                    if (pz > -292 && px > -2160) continue;                                  // the lakeshore road
                    if (InLake(px, pz, 26)) continue;
                    var k = K(px, pz);
                    if (rnd.NextDouble() < 0.7f) Spruce(k, P(px, pz), R(0.9f, 1.5f)); else Birch(k, P(px, pz), R(0.9f, 1.3f));
                    Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f);
                    if (++n % 400 == 0) yield return null;
                }
            // The mainland past the city's edge: forest, meadows and red houses.
            for (float x = -2990; x < 2990; x += 26)
                for (float z = 160; z < 1490; z += 26)
                {
                    if (x > NX0 - 30 && x < NX1 + 30 && z < NZ1 + 30) continue;
                    if (StadsTip.Contains(new Vector2(x, z))) continue;
                    float px = x + R(-9, 9), pz = z + R(-9, 9);
                    if (InLake(px, pz, 26)) continue;
                    var k = K(px, pz);
                    if (rnd.NextDouble() < 0.012f)
                    {
                        RedCabin(Rect.MinMaxRect(px - 5, pz - 4, px + 5, pz + 4), whiteTrim, roofBlack);
                        continue;
                    }
                    if (rnd.NextDouble() < 0.75f) Spruce(k, P(px, pz), R(0.9f, 1.4f)); else Birch(k, P(px, pz), R(0.9f, 1.3f));
                    Solid(px - 0.4f, pz - 0.4f, px + 0.4f, pz + 0.4f);
                    if (++n % 400 == 0) yield return null;
                }
            yield return null;

            // The archipelago: granite islets east of Djurö, out to the open sea.
            Islets.Clear();
            var isr = new System.Random(4242);
            float IR(float a, float b) => a + (float)isr.NextDouble() * (b - a);
            for (int tries = 0; tries < 260 && Islets.Count < 46; tries++)
            {
                float cx = IR(1480, 2940), cz = IR(-1440, 120);
                float w = IR(28, 130), d = IR(24, 110);
                var r = Rect.MinMaxRect(cx - w / 2, cz - d / 2, cx + w / 2, cz + d / 2);
                bool clash = false;
                foreach (var o in Islets) if (Rect.MinMaxRect(o.xMin - 30, o.yMin - 30, o.xMax + 30, o.yMax + 30).Overlaps(r)) { clash = true; break; }
                if (clash || r.xMin < 1440) continue;
                Islets.Add(r);
            }
            for (int i = 0; i < Islets.Count; i++)
            {
                var r = Islets[i];
                var k = K(r.center.x, r.center.y);
                L.Dry.Add(L.R(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3));
                // Smooth pink-grey granite humps with a flat top you can walk on.
                k.Ground(Shapes.Mat(Shapes.Hex("#9A8F88"), 0.15f), L.R(r.xMin + 3, r.yMin + 3, r.xMax - 3, r.yMax - 3), 0.0f, 0.1f);
                for (int b = 0; b < 6; b++)
                {
                    float bx = IR(r.xMin, r.xMax), bz = IR(r.yMin, r.yMax);
                    k.Dome(Shapes.Mat(Shapes.Hex(b % 2 == 0 ? "#A1958E" : "#8E8580"), 0.2f), P(bx, Town.OceanY - 0.6f, bz), IR(5, Mathf.Min(r.width, r.height) * 0.4f), IR(1.6f, 2.8f), 10, 3);
                }
                foreach (var (ex, ez) in new[] { (r.xMin, r.center.y), (r.xMax, r.center.y), (r.center.x, r.yMin), (r.center.x, r.yMax) })
                    k.Dome(rockM, P(ex, Town.OceanY - 1.2f, ez), Mathf.Min(r.width, r.height) * 0.35f, 2.0f, 10, 3);
                // Wind-bent pines and junipers.
                int trees = Mathf.RoundToInt(r.width * r.height / 500);
                for (int t = 0; t < trees; t++)
                {
                    float tx = IR(r.xMin + 6, r.xMax - 6), tz = IR(r.yMin + 6, r.yMax - 6);
                    var at = P(tx, tz);
                    k.Cyl(bark, at, 0.22f, IR(5, 8), 6, false, 0.5f, 0.12f);
                    k.Dome(spruce, at + Vector3.up * IR(4.6f, 7), IR(1.8f, 2.8f), IR(1.2f, 2.0f), 8, 2);
                    Solid(tx - 0.3f, tz - 0.3f, tx + 0.3f, tz + 0.3f);
                }
                // A red summer house, a boathouse and a little jetty on every third islet.
                if (i % 3 == 0 && r.width > 50 && r.height > 40)
                {
                    RedCabin(Rect.MinMaxRect(r.center.x - 6, r.center.y - 4, r.center.x + 6, r.center.y + 4), whiteTrim, roofBlack);
                    k.Box(wood, P(r.center.x, 0.35f, r.yMin - 2), new Vector3(2.2f, 0.12f, 12), 0, 0.5f);
                    L.Dry.Add(L.R(r.center.x - 1.1f, r.yMin - 8, r.center.x + 1.1f, r.yMin + 4));
                    var bh = Rect.MinMaxRect(r.center.x + 4, r.yMin + 2, r.center.x + 10, r.yMin + 8);
                    RedCabin(bh, whiteTrim, roofBlack);
                    // A flag pole with a blue-and-yellow pennant.
                    var fp = P(r.center.x - 9, r.center.y + 6);
                    k.Cyl(whiteTrim, fp, 0.06f, 8, 5, false);
                    k.Box(Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.3f), fp + new Vector3(0.9f, 7.6f, 0), new Vector3(1.8f, 0.5f, 0.03f), 0, 0.5f);
                    k.Box(Shapes.Mat(Shapes.Hex("#E0B330"), 0.3f), fp + new Vector3(0.9f, 7.6f, 0), new Vector3(1.8f, 0.12f, 0.04f), 0, 0.5f);
                }
                if (++n % 8 == 0) yield return null;
            }
            // The lighthouse on the outermost islet.
            {
                Rect far = Islets.Count > 0 ? Islets[0] : Rect.MinMaxRect(2800, -1300, 2900, -1200);
                foreach (var r in Islets) if (r.center.x > far.center.x) far = r;
                var at = P(far.center.x, far.center.y);
                Lighthouse = at;
                var k = K(far.center.x, far.center.y);
                var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.4f);
                k.Cyl(whiteTrim, at, 2.6f, 6, 14, false, 0.5f, 2.3f);
                k.Cyl(red, at + Vector3.up * 6, 2.3f, 6, 14, false, 0.5f, 2.0f);
                k.Cyl(whiteTrim, at + Vector3.up * 12, 2.0f, 5, 14, false, 0.5f, 1.8f);
                k.Cyl(glass, at + Vector3.up * 17, 1.6f, 2.2f, 12, false);
                k.Box(Shapes.Glow(Shapes.Hex("#FFF3C4")), at + Vector3.up * 18.1f, new Vector3(1.6f, 1.2f, 1.6f), 0, 0.5f);
                k.Cyl(red, at + Vector3.up * 19.2f, 1.9f, 1.6f, 12, true, 0.5f, 0.1f);
                Solid(far.center.x - 2.7f, far.center.y - 2.7f, far.center.x + 2.7f, far.center.y + 2.7f);
            }
            L.Districts.Insert(0, (L.R(1400, -1500, 3000, 150), "Skärgården"));
            L.Districts.Insert(0, (L.R(-3000, -1500, -1400, -260), "Sjöskogen"));
            L.Spots.Add(("Sjöskogen lake sauna", P(Lakes[0].center.x + 6, Lakes[0].yMin - 3), 0));
        }

        /// A Falu-red wooden house with white corners and window frames and a black roof.
        static void RedCabin(Rect hr, Material whiteTrim, Material roofM)
        {
            var k = K(hr.center.x, hr.center.y);
            float wall = Mathf.Min(hr.width, hr.height) > 7 ? 5.2f : 2.8f;
            var c = new[] { new Vector2(hr.xMin, hr.yMin), new Vector2(hr.xMax, hr.yMin), new Vector2(hr.xMax, hr.yMax), new Vector2(hr.xMin, hr.yMax) };
            for (int i = 0; i < 4; i++) { var p0 = c[i]; var p1 = c[(i + 1) % 4]; Wall(k, falu, p0, p1, -0.3f, wall, new Vector2(1 / 2f, 1 / 3.2f)); }
            bool ridgeX = hr.width >= hr.height;
            k.Gable(roofM, falu, P(hr.center.x, wall, hr.center.y), ridgeX ? hr.width : hr.height, ridgeX ? hr.height : hr.width, Mathf.Min(hr.width, hr.height) * 0.4f, ridgeX ? 0 : 90, 0.4f, 1f);
            foreach (var cx in new[] { hr.xMin, hr.xMax }) foreach (var cz in new[] { hr.yMin, hr.yMax }) k.Box(whiteTrim, P(cx, wall / 2, cz), new Vector3(0.22f, wall, 0.22f), 0, 0.5f);
            var win = Shapes.Mat(Shapes.Hex("#3A4656"), 0.8f);
            for (float x = hr.xMin + 2; x < hr.xMax - 1.5f; x += 3)
                foreach (var (z, o) in new[] { (hr.yMin, -1f), (hr.yMax, 1f) })
                {
                    k.Box(whiteTrim, P(x, wall * 0.5f, z + o * 0.04f), new Vector3(1.1f, 1.2f, 0.05f), 0, 0.5f);
                    k.Box(win, P(x, wall * 0.5f, z + o * 0.07f), new Vector3(0.85f, 0.95f, 0.04f), 0, 0.5f);
                }
            Solid(hr.xMin, hr.yMin, hr.xMax, hr.yMax);
        }
    }
}
