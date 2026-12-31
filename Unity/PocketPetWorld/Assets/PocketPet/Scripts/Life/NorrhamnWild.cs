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
            var shoreM = Surf.Get("gravel", "#B9A98A", 1, true) ?? Shapes.Mat(Shapes.Hex("#B9A98A"), 0.05f);
            var rockM = EuroTex.Stone("#8C8884");
            var whiteTrim = Shapes.Mat(Shapes.Hex("#F2F0EA"), 0.3f);
            Town.GrowWoods(Town.EuroWoods.North);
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
                        k.Ground(shoreM, L.R(q.xMin - 3, q.yMin - 3, q.xMax + 3, q.yMax + 3), 0.02f, 0.5f);
                        k.Ground(lakeM, L.R(q.xMin, q.yMin, q.xMax, q.yMax), 0.06f, 0.15f);
                    }
                // Boulders around the shore.
                for (int b = 0; b < 30; b++)
                {
                    bool alongX = b % 2 == 0;
                    float x = alongX ? R(r.xMin, r.xMax) : (b % 4 == 1 ? r.xMin - 2 : r.xMax + 2);
                    float z = alongX ? (b % 4 == 0 ? r.yMin - 2 : r.yMax + 2) : R(r.yMin, r.yMax);
                    float big = R(0.8f, 2.2f); for (int q = 0; q < 3; q++) K(x, z).Box(rockM, P(x + q * big * 0.8f - big * 0.8f, big * (0.24f - q % 2 * 0.1f), z + (q * 7 + b) % 3 * 0.3f), new Vector3(big * 1.2f, big * (0.9f - q % 2 * 0.3f), big), Quaternion.Euler(b * 31 % 24 - 12, b * 67 + q * 50, b * 13 % 20 - 10), Vector2.one * 0.5f, true, true);
                    for (int q = 0; q < 2; q++) Reeds(P(x + 2.5f + q * 1.6f, 0, z + (alongX ? (z < r.center.y ? 3 : -3) : 0)), b + q);
                }
                // The jetty and the cabin on the south shore.
                float jx = r.center.x, jz = r.yMin;
                var kk = K(jx, jz);
                Jetty(P(jx, jz), 18, false);
                L.Dry.Add(L.R(jx - 1.2f, jz - 1, jx + 1.2f, jz + 18));
                var cab = Rect.MinMaxRect(jx - 14, jz - 22, jx - 4, jz - 14);
                Town.EuroCottage(L, cab, 0, 1, li % 2 == 0 ? "#8E2A20" : "#7E241C", 2, 1, li * 5 + 1, false);
                var sauna = Rect.MinMaxRect(jx + 4, jz - 10, jx + 9, jz - 5);
                Town.EuroCottage(L, sauna, 0, 1, "#8E2A20", 1, 0, li * 3 + 1, false);
                if (li == 0) SaunaDoor = P(sauna.center.x, sauna.yMax + 1.2f);
                // A canoe pulled up on the shore.
                Town.EuroThing(L, P(jx - 5, 0.24f, jz - 3.5f), 3, 1, (k, p) => Town.EuroRowboat(k, p, 20, "#C8322E", 4.8f)); Town.EuroThing(L, P(jx + 3, Town.OceanY > 0.1f ? Town.OceanY : 0.16f, jz + 11), 3, 1, (k, p) => Town.EuroRowboat(k, p, 6, "#3E5F48", 4.8f));
                Town.EuroBenchAt(L, P(jx - 9, jz - 10), 0, true); Town.EuroTree(L, P(jx - 17, jz - 12), Town.EuroPlant.Birch, 11); Town.EuroTree(L, P(jx - 1, jz - 17), Town.EuroPlant.Birch, 9); for (int f = 0; f < 5; f++) Town.EuroTree(L, P(jx - 15 + f * 2.6f, jz - 11.4f), Town.EuroPlant.Flowers, 0.9f);
            }
            yield return null;

            // Farms, cottages, the village and its church along the roads, then the forest in whatever is left.
            yield return Roadside();
            yield return Town.EuroForest(L, Rect.MinMaxRect(-2990, -1490, -1405, -268), Height, (x, z) => z < -1310 ? 0.7f : 1, keep, Town.EuroWoods.North, 11);
            yield return Town.EuroForest(L, Rect.MinMaxRect(-2990, 160, 2990, 1490), Height, (x, z) => x < -1000 ? 0.9f : x > 1500 ? 0.55f : 0.75f, keep, Town.EuroWoods.North, 12);
            // Djurö is a park: groves and meadow between the museums, the old village and the fair.
            var park = new List<Rect> { Rect.MinMaxRect(478, -165, 712, 98), Rect.MinMaxRect(1000, -196, 1296, 94), Rect.MinMaxRect(450, -196, 1300, -184), Rect.MinMaxRect(450, 84, 1300, 100), Rect.MinMaxRect(717, -165, 728, 70), Rect.MinMaxRect(785, -184, 855, -150), Rect.MinMaxRect(880, 30, 950, 70) };
            yield return Town.EuroForest(L, Djuro, Height, (x, z) => x > 690 && x < 960 ? 0.5f : 0.66f, park, Town.EuroWoods.North, 13);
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
                // Smooth pink-grey granite, worn into long humps by the ice, stepping down into the water.
                IsletRock(k, r, i); IsletMeadow(k, r, i);
                // Wind-bent pines and junipers.
                int trees = Mathf.RoundToInt(r.width * r.height / 260);
                for (int t = 0; t < trees; t++)
                {
                    float tx = IR(r.xMin + 6, r.xMax - 6), tz = IR(r.yMin + 6, r.yMax - 6);
                    var at = P(tx, tz);
                    float high = IR(5, 8), wide = IR(1.8f, 2.8f); IR(0, 1); IR(0, 1); Town.EuroTree(L, at, wide > 2.5f ? Town.EuroPlant.Birch : Town.EuroPlant.Pine, high);
                    if (t % 2 == 0) Town.EuroTree(L, at + new Vector3(2.2f, 0, 1), Town.EuroPlant.Bush, 1);
                    Solid(tx - 0.3f, tz - 0.3f, tx + 0.3f, tz + 0.3f);
                }
                // Heather, juniper and grass in the cracks of the rock, a few of each together.
                for (int t = 0; t < Mathf.Min(16, r.width * r.height / 260); t++)
                {
                    float hx = IR(r.xMin + 7, r.xMax - 7), hz = IR(r.yMin + 7, r.yMax - 7); if (Mathf.Abs(hx - r.center.x) < 11 && Mathf.Abs(hz - r.center.y) < 10) continue;
                    for (int h = 0; h < 4; h++) Town.EuroTree(L, P(hx + Mathf.Cos(h * 2.4f) * h * 0.7f, hz + Mathf.Sin(h * 2.4f) * h * 0.7f), (t + h) % 3 == 0 ? Town.EuroPlant.Bush : Town.EuroPlant.Flowers, 0.45f + h % 3 * 0.18f);
                }
                // A red summer house, a boathouse and a little jetty on every third islet.
                if (i % 3 == 0 && r.width > 50 && r.height > 40)
                {
                    Town.EuroCottage(L, Rect.MinMaxRect(r.center.x - 6, r.center.y - 4, r.center.x + 6, r.center.y + 4), 0, 0, i % 2 == 0 ? "#8E2A20" : "#D9A441", 2, 2, i * 3 + 1, false);
                    Jetty(P(r.center.x, r.yMin + 4), 12, true); Town.EuroThing(L, P(r.center.x + 2.4f, Town.OceanY + 0.1f, r.yMin - 5), 3, 1, (kk, p) => Town.EuroRowboat(kk, p, 0, "#F2F0EA", 5));
                    L.Dry.Add(L.R(r.center.x - 1.1f, r.yMin - 8, r.center.x + 1.1f, r.yMin + 4));
                    var bh = Rect.MinMaxRect(r.center.x + 4, r.yMin + 2, r.center.x + 10, r.yMin + 8);
                    Town.EuroCottage(L, bh, 0, 0, "#8E2A20", 1, 0, i + 1, false);
                    // A flag pole with a blue-and-yellow pennant.
                    var fp = P(r.center.x - 9, r.center.y + 6); if (Basement.Driveway(fp.x, fp.z)) fp.x += 20;
                    var blueF = Shapes.Mat(Shapes.Hex("#2D5DA8"), 0.15f); var yellowF = Shapes.Mat(Shapes.Hex("#E0B330"), 0.15f); Town.EuroThing(L, fp, 2.4f, 9, (kk, p) => { kk.Tube(whiteTrim, p, p + Vector3.up * 8.4f, 0.07f, 7, true, 0.04f); kk.Dome(gold, p + Vector3.up * 8.4f, 0.09f, 0.14f, 7, 2); for (int s = 0; s < 8; s++) { Vector3 W(float t, float y) => p + new Vector3(t * 2, 7.1f + y, Mathf.Sin(t * 7) * 0.14f * t); void Bit(Material m, float t0, float t1, float y0, float y1) { kk.Quad(m, W(t0, y0), W(t0, y1), W(t1, y1), W(t1, y0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); kk.Quad(m, W(t1, y0), W(t1, y1), W(t0, y1), W(t0, y0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } float a = s / 8f, b = (s + 1) / 8f; if (s == 2) Bit(yellowF, a, b, 0, 1.2f); else { Bit(blueF, a, b, 0, 0.48f); Bit(yellowF, a, b, 0.48f, 0.72f); Bit(blueF, a, b, 0.72f, 1.2f); } } });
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
                // Banded tower on a granite foot, door and slit windows, a gallery with its rail, the lamp behind panes, a red cap.
                var up = Vector3.up; for (int s = 0; s < 3; s++) k.Cyl(rockM, at + up * s * 0.35f, 4.2f - s * 0.5f, 0.35f, 16); float RadiusAt(float y) => Mathf.Lerp(2.7f, 1.75f, y / 16); for (int s = 0; s < 4; s++) k.Cyl(s % 2 == 0 ? whiteTrim : red, at + up * (1 + s * 4), RadiusAt(s * 4), 4, 20, false, 0.5f, RadiusAt(s * 4 + 4));
                k.Box(whiteTrim, at + new Vector3(0, 2.2f, -2.62f), new Vector3(1.5f, 2.5f, 0.4f)); k.Box(Look.Wood("#5A3A26"), at + new Vector3(0, 2.1f, -2.7f), new Vector3(1.05f, 2.1f, 0.4f)); for (int s = 0; s < 4; s++) { float y = 5.4f + s * 3, w = RadiusAt(y - 1); var q = Quaternion.Euler(0, s * 90, 0); k.Box(whiteTrim, at + up * y + q * new Vector3(0, 0, -w), new Vector3(0.8f, 1.3f, 0.3f), q, Vector2.one * 0.5f, true, true); k.Box(dark, at + up * y + q * new Vector3(0, 0, -w - 0.05f), new Vector3(0.5f, 1, 0.3f), q, Vector2.one * 0.5f); }
                k.Cyl(whiteTrim, at + up * 16.6f, 1.8f, 0.5f, 20, false, 0.5f, 2.7f); k.Cyl(rockM, at + up * 17.1f, 2.75f, 0.16f, 20, true); for (int s = 0; s < 20; s++) { float a = s * Mathf.PI / 10, b = a + Mathf.PI / 10; Vector3 C(float g, float y, float rr) => at + new Vector3(Mathf.Cos(g) * rr, y, Mathf.Sin(g) * rr); k.Tube(red, C(a, 17.2f, 2.6f), C(a, 18.3f, 2.6f), 0.03f, 4, false); foreach (float y in new[] { 17.75f, 18.3f }) k.Tube(red, C(a, y, 2.6f), C(b, y, 2.6f), 0.03f, 4, false); if (s % 2 == 0) k.Tube(red, C(a, 17.9f, 1.6f), C(a, 20.1f, 1.6f), 0.05f, 5, false); }
                k.Cyl(whiteTrim, at + up * 17.2f, 1.62f, 0.7f, 20, false); k.Cyl(glass, at + up * 17.9f, 1.55f, 2.2f, 10, false); k.Cyl(Shapes.Glow(Shapes.Hex("#FFF3C4")), at + up * 18.3f, 0.7f, 1.3f, 12); k.Cyl(red, at + up * 20.1f, 1.95f, 0.2f, 20); Town.EuroDome(k, red, red, at + up * 20.3f, 1.8f, 1.5f, 10, 0.3f, 20, 5);
                Solid(far.center.x - 2.7f, far.center.y - 2.7f, far.center.x + 2.7f, far.center.y + 2.7f);
            }
            L.Districts.Insert(0, (L.R(1400, -1500, 3000, 150), "Skärgården"));
            L.Districts.Insert(0, (L.R(-3000, -1500, -1400, -260), "Sjöskogen"));
            L.Spots.Add(("Sjöskogen lake sauna", P(Lakes[0].center.x + 6, Lakes[0].yMin - 3), 0));
        }

        /// Planks on posts, a ladder down to the water, a bathing ring. at: where it leaves the shore.
        static void Jetty(Vector3 at, float len, bool south)
        {
            float way = south ? -1 : 1; var end = at + new Vector3(0.5f, 0, way * len); end.y = 0;
            Rooftops.Add(new Rooftops.Climb { A = end + new Vector3(0, -0.75f, way * 0.35f), B = end + new Vector3(0, 0.4f, way * 0.35f), Foot = end - new Vector3(0, 0, way * 0.35f), Land = end - new Vector3(0, 0, way * 0.35f), Yaw = south ? 0 : 180, Dip = true });
            Town.EuroSwap(L, at + new Vector3(0, 0, way * len / 2), len / 2, 1.5f, (k, p) => k.Box(wood, p + Vector3.up * 0.35f, new Vector3(2.4f, 0.12f, len), 0, 0.5f), (k, p) =>
            {
                var a = Look.Wood("#9A8468"); var b = Look.Wood("#8A7458"); var s = p - new Vector3(0, 0, way * len / 2); int i = 0; for (float t = 0.08f; t < len; t += 0.17f, i++) k.Box(i % 3 == 0 ? b : a, s + new Vector3(0, 0.37f + i % 5 * 0.002f, way * t), new Vector3(2.4f + i % 4 * 0.02f, 0.045f, 0.155f), 0, 0.5f, true, true);
                foreach (int e in new[] { -1, 1 }) { k.Box(b, p + new Vector3(e * 0.9f, 0.27f, 0), new Vector3(0.12f, 0.16f, len), 0, 0.5f); for (float t = 1.2f; t < len; t += 2.6f) { k.Cyl(bark, s + new Vector3(e * 1.12f, -1.6f, way * t), 0.1f, 2.4f, 8); } }
                foreach (int e in new[] { -1, 1 }) k.Tube(steel, s + new Vector3(e * 0.25f + 0.5f, -0.8f, way * (len + 0.05f)), s + new Vector3(e * 0.25f + 0.5f, 1.2f, way * (len + 0.05f)), 0.022f, 6); for (int q = 0; q < 5; q++) k.Tube(steel, s + new Vector3(0.25f, -0.7f + q * 0.27f, way * (len + 0.05f)), s + new Vector3(0.75f, -0.7f + q * 0.27f, way * (len + 0.05f)), 0.018f, 5, false);
                var post = s + new Vector3(-1.1f, 0.4f, way * (len - 1)); k.Box(white, post + Vector3.up * 0.6f, new Vector3(0.1f, 1.2f, 0.1f)); for (int q = 0; q < 12; q++) { float g = q * Mathf.PI / 6, h = g + Mathf.PI / 6; k.Tube(q % 3 == 0 ? white : Shapes.Mat(Shapes.Hex("#D9552E"), 0.4f), post + new Vector3(0.09f, 0.85f + Mathf.Sin(g) * 0.28f, Mathf.Cos(g) * 0.28f), post + new Vector3(0.09f, 0.85f + Mathf.Sin(h) * 0.28f, Mathf.Cos(h) * 0.28f), 0.055f, 6, false); }
            });
        }

        /// A clump of reeds at the water's edge.
        static void Reeds(Vector3 at, int s)
        {
            var g = Shapes.Mat(Shapes.Hex(s % 2 == 0 ? "#7E8F4A" : "#93A05A"), 0.08f); var head = Shapes.Mat(Shapes.Hex("#6B4A30"), 0.05f);
            Town.EuroSwap(L, at, 1, 1.7f, null, (k, p) => { for (int i = 0; i < 22; i++) { float a = i * 2.4f + s, r = 0.9f * Mathf.Sqrt(i / 22f), h = 1 + (i * 7 + s) % 5 * 0.14f; var b = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); var t = b + new Vector3(Mathf.Cos(a * 3) * 0.16f, h, Mathf.Sin(a * 3) * 0.16f); k.Tube(g, b, t, 0.012f, 3, false, 0.004f); if (i % 4 == 0) k.Tube(head, t - Vector3.up * 0.05f, t + Vector3.up * 0.14f, 0.022f, 5); } });
        }

        /// A point on the shoreline of an islet: `grow` metres out from its flat back.
        static Vector3 IsletEdge(Rect r, int seed, int i, float grow, float y)
        {
            const int n = 28; float hx = r.width / 2 - 2, hz = r.height / 2 - 2; i = (i + n) % n;
            float g = i * Mathf.PI * 2 / n, q = Mathf.Pow(Mathf.Pow(Mathf.Abs(Mathf.Cos(g)), 3.2f) + Mathf.Pow(Mathf.Abs(Mathf.Sin(g)), 3.2f), -1 / 3.2f), wob = 0.7f * Mathf.Sin(i * 1.7f + seed) + 0.5f * Mathf.Sin(i * 2.9f + seed * 2);
            return P(r.center.x, r.center.y) + new Vector3(Mathf.Cos(g) * q * (hx + grow + (grow > 0 ? wob : 0)), y + (grow > 0 && grow < 4 ? wob * 0.12f : 0), Mathf.Sin(g) * q * (hz + grow + (grow > 0 ? wob : 0)));
        }

        /// How far the turf reaches from the middle of an islet toward its edge: in tongues, down into the hollows.
        static float Turf(int seed, int i) => 0.66f + 0.11f * Mathf.Sin(i * 0.9f + seed) + 0.08f * Mathf.Sin(i * 2.24f + seed * 3);

        /// The meadow on an islet's back: thin turf over the rock, its edge running out into bare granite.
        static void IsletMeadow(Kit k, Rect r, int seed)
        {
            const int n = 28; var c = P(r.center.x, 0.05f, r.center.y);
            Vector3 M(int i, float t, float y) { i = (i + n) % n; var p = IsletEdge(r, seed, i, 0, 0); return new Vector3(Mathf.Lerp(c.x, p.x, Turf(seed, i) * t), c.y + y, Mathf.Lerp(c.z, p.z, Turf(seed, i) * t)); }
            Vector2 T(Vector3 p) => new Vector2(p.x - L.Origin.x, p.z - L.Origin.y) * 0.1f;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = M(i, 0.92f, 0), b = M(i + 1, 0.92f, 0), a1 = M(i, 1, -0.09f), b1 = M(i + 1, 1, -0.09f);
                k.Flat(grass, c, b, a, T); k.Flat(grass, b1, b, a, T); k.Flat(grass, b1, a, a1, T);
            }
        }

        /// An islet from far away: its rock and its meadow, nothing on them.
        static void IsletTop(Kit k, Rect r, int seed)
        {
            const int n = 28; var c = P(r.center.x, r.center.y); Vector2 T(Vector3 p) => new Vector2(p.x - L.Origin.x, p.z - L.Origin.y) / 2;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = IsletEdge(r, seed, i, 0, 0), b = IsletEdge(r, seed, i + 1, 0, 0), a1 = IsletEdge(r, seed, i, 6, Town.OceanY - 1.4f), b1 = IsletEdge(r, seed, i + 1, 6, Town.OceanY - 1.4f);
                k.Flat(granite, c, b, a, T); k.Quad(granite, b1, b, a, a1, T(b1), T(b), T(a), T(a1));
            }
            IsletMeadow(k, r, seed);
        }

        /// The rock of an islet: a flat back to walk on, its edge running down under the water in rounded shelves.
        static void IsletRock(Kit k, Rect r, int seed)
        {
            var a = Surf.Get("concrete", "#A1958E", 2.4f, true) ?? granite; var b = Surf.Get("concrete", "#8E8580", 2.4f, true) ?? granite; const int n = 28; float hx = r.width / 2 - 2, hz = r.height / 2 - 2; var c = P(r.center.x, r.center.y); float deep = Town.OceanY - 1.4f;
            Vector3 E(int i, float grow, float y) => IsletEdge(r, seed, i, grow, y);
            Vector2 T(Vector3 p) => new Vector2(p.x - L.Origin.x, p.z - L.Origin.y) / 2; var rings = new[] { (0f, 0f), (1.4f, -0.22f), (3f, Town.OceanY * 0.7f), (6f, deep) };
            for (int i = 0; i < n; i++)
            {
                k.Flat(i % 5 == 0 ? b : a, c, E(i + 1, 0, 0), E(i, 0, 0), T);
                for (int s = 0; s + 1 < rings.Length; s++) { var p0 = E(i, rings[s].Item1, rings[s].Item2); var p1 = E(i + 1, rings[s].Item1, rings[s].Item2); var q0 = E(i, rings[s + 1].Item1, rings[s + 1].Item2); var q1 = E(i + 1, rings[s + 1].Item1, rings[s + 1].Item2); k.Quad((i + s) % 4 == 0 ? b : a, q1, p1, p0, q0, T(q1), T(p1), T(p0), T(q0)); }
            }
            // Boulders the ice left behind, and heather in the cracks.
            var heather = Shapes.Mat(Shapes.Hex("#9A6A86"), 0.05f); var moss = Shapes.Mat(Shapes.Hex("#7A8A4A"), 0.05f); for (int i = 0; i < 12; i++) { float g = i * 2.4f + seed, d = 0.55f + i % 4 * 0.12f; var p = c + new Vector3(Mathf.Cos(g) * hx * d, 0, Mathf.Sin(g) * hz * d); if (i % 3 == 0) k.Box(b, p + Vector3.up * 0.3f, new Vector3(1.6f, 0.9f, 1.2f), Quaternion.Euler(i * 7 % 18 - 9, i * 47, i * 5 % 16 - 8), Vector2.one * 0.5f, true, true); else for (int q = 0; q < 4; q++) k.Dome(q % 2 == 0 ? heather : moss, p + new Vector3(q * 0.5f - 0.7f, -0.02f, q % 3 * 0.4f), 0.5f, 0.24f, 7, 2); }
        }
    }
}
