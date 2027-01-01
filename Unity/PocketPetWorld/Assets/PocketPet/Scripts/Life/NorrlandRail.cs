using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Kiruna's railway: one platform under a green canopy beside the old wooden station, a double track east across the
    /// valley and into the fell, where the night train comes from (EuroNet.cs), and the ore line out to the mine in the west.
    public static partial class Norrland
    {
        const float RailZ = -333, PlatX = 612, PlatLong = 150, MouthX = 1610, CutX = 1444, LineX = PlatX - 2, OreEnd = 800, Deep = 170;
        /// The ground round the tunnel's mouth, laid in smaller squares than the rest.
        static readonly Rect Fine = Rect.MinMaxRect(1440, -380, 1640, -280);

        static void B(Kit k, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool under = true)
            => k.Box(m, P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), Quaternion.identity, Vector2.one * 0.5f, true, under);

        static void PlanRail()
        {
            const float mouth = MouthX - LineX, end = mouth + Deep; var p = new List<Vector3>(); for (float s = 0; s <= end + 0.1f; s += 10) p.Add(P(LineX + s, 0, RailZ));
            float Half(float s) => Mathf.SmoothStep(5.65f, 2.3f, Mathf.InverseLerp(170, 285, s)); float Most(float s) => s < 290 ? 24 : 46;
            float first = 8 + EuroRail.TrainLength / 2, last = mouth + EuroRail.TrainLength / 2 + 14; var net = EuroNet.On("norrland");
            var r = L.Line = new EuroRail(p, Half, Most, first, last, true) { Fare = 118, RealMinutes = 910, Veil = last - 2 };
            var stop = r.Stops[0] = new EuroRail.Stop { City = net.City, Name = net.Station, Sign = net.Sign, Middle = first, Front = P(600, -321), FrontYaw = 90, Track = P(PlatX - 6, RailZ) }; stop.Side[0] = 1; stop.Side[1] = -1;
            stop.Boards.Add((P(PlatX + 7.4f, 3.9f, RailZ), 270, 0.42f)); stop.Places.Add(P(PlatX + 34, RailZ + 1.7f)); stop.Places.Add(P(PlatX + 34, RailZ - 1.7f)); r.Goes[0].AddRange(EuroNet.From(net.City));
        }

        /// The platform with the slopes onto it, and the cutting. -1: ordinary ground.
        static float RailGround(float x, float z)
        {
            float dz = Mathf.Abs(z - RailZ); if (dz >= 8 || x < PlatX - 4 || x >= MouthX) return -1; if (dz >= 4 || x > PlatX + PlatLong + 3.5f) return 0;
            return Mathf.Clamp01(Mathf.Min(Mathf.InverseLerp(PlatX - 3.5f, PlatX, x), Mathf.InverseLerp(PlatX + PlatLong + 3.5f, PlatX + PlatLong, x))) * EuroRail.PlatformY;
        }

        /// The snow round the tunnel's mouth. Its rim meets the big squares outside exactly.
        static void FineGround()
        {
            float[] zs = { -380, -370, -360, -350, RailZ - 8, RailZ + 8, -315, -305, -295, -285, -280 }; const float e = 0.02f; var gravel = Surf.Get("gravel", "#8E8A84") ?? rock;
            float Rim(float x, float z)
            {
                if (z <= Fine.yMin + 0.1f || z >= Fine.yMax - 0.1f) { float a = Mathf.Floor(x / 20 + 0.001f) * 20; return Mathf.Lerp(Height(a, z), Height(a + 20, z), (x - a) / 20); }
                if (x >= Fine.xMax - 0.1f) { float a = Mathf.Floor(z / 20 + 0.001f) * 20; return Mathf.Lerp(Height(x, a), Height(x, a + 20), (z - a) / 20); }
                return Height(x, z);
            }
            for (float x = Fine.xMin; x < Fine.xMax; x += 10) for (int i = 0; i + 1 < zs.Length; i++)
            {
                float z0 = zs[i], z1 = zs[i + 1]; var k = K(x + 5, (z0 + z1) / 2); if (z0 == RailZ - 8 && x < MouthX) { k.Ground(gravel, L.R(x, z0, x + 10, z1), 0, 0.3f); continue; }
                float a0 = z0 == RailZ + 8 ? z0 + e : z0, a1 = z1 == RailZ - 8 ? z1 - e : z1; float xa = x == MouthX ? x + e : x; float h00 = Rim(xa, a0), h01 = Rim(xa, a1), h11 = Rim(x + 10, a1), h10 = Rim(x + 10, a0);
                k.Hill(snow, P(x, h00, z0), P(x, h01, z1), P(x + 10, h11, z1), P(x + 10, h10, z0), new Vector2(x, z0) * 0.05f, new Vector2(x, z1) * 0.05f, new Vector2(x + 10, z1) * 0.05f, new Vector2(x + 10, z0) * 0.05f);
            }
        }

        static IEnumerator Trains()
        {
            var r = L.Line; const float up = EuroRail.PlatformY; float x1 = PlatX + PlatLong, z0 = RailZ - 4, z1 = RailZ + 4; var uv = Vector2.one * 0.5f; var y = Vector3.up;
            var concrete = PocketPet.Look.Concrete(1); var slab = Surf.Get("slabs", "#A9A49A") ?? rock; var yellow = Shapes.Mat(Shapes.Hex("#E8C23A"), 0.3f); var green = Shapes.Mat(Shapes.Hex("#2F4F3E"), 0.3f); var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.4f); var blue = Shapes.Mat(Shapes.Hex("#1E3A5F"), 0.4f);
            PocketPet.Town.EuroLineBed(L, r, K, 0, MouthX - LineX + 4); yield return null;
            // The platform: swept slabs, a white edge and a yellow line, a slope at each end, snow shoveled to the middle.
            for (float x = PlatX; x < x1 - 1; x += 50)
            {
                var k = K(x + 25, RailZ); B(k, concrete, x, x + 50, 0, up, z0, z1, false); k.Ground(slab, L.R(x, z0 + 0.5f, x + 50, z1 - 0.5f), up + 0.006f, 0.5f);
                foreach (int e in new[] { -1, 1 }) { float c = RailZ + e * 3.75f; B(k, white, x, x + 50, up - 0.02f, up + 0.012f, c - 0.25f, c + 0.25f, false); c = RailZ + e * 3.1f; B(k, yellow, x, x + 50, up, up + 0.014f, c - 0.08f, c + 0.08f, false); }
            }
            foreach (var (x, xx) in new[] { (PlatX, PlatX - 3.5f), (x1, x1 + 3.5f) })
            {
                var k = K(x, RailZ); Vector3 l0 = P(xx, 0.025f, z1), l1 = P(x, up, z1), r1 = P(x, up, z0), r0 = P(xx, 0.025f, z0); if (xx < x) k.Face(concrete, l0, l1, r1, r0, Vector2.one * 0.2f); else k.Face(concrete, l1, l0, r0, r1, Vector2.one * 0.2f);
                foreach (var (s, t) in new[] { (l0, l1), (r0, r1) }) { var foot = new Vector3(t.x, 0, t.z); k.Tri(concrete, s, t, foot, Vector2.zero, Vector2.one, Vector2.right); k.Tri(concrete, foot, t, s, Vector2.right, Vector2.one, Vector2.zero); }
            }
            K(PlatX - 8, RailZ).Ground(packed, L.R(PlatX - 34, RailZ - 8, PlatX - 1, -312), 0.032f, 0.5f);
            // The canopy: green iron posts with brackets, warm lamps, a foot of snow on top, the name every few steps.
            for (int c = 0; c < 13; c++)
            {
                float x = PlatX + 6 + c * 11; var k = K(x, RailZ); var p = P(x, up, RailZ); Solid(x - 0.24f, RailZ - 0.24f, x + 0.24f, RailZ + 0.24f); k.Cyl(green, p, 0.24f, 0.5f, 8); k.Cyl(green, p + y * 0.5f, 0.12f, 3.5f, 8, false); foreach (int e in new[] { -1, 1 }) { k.Tube(green, p + y * 2.8f, p + new Vector3(0, 3.95f, e * 2.2f), 0.06f, 5); k.Tube(green, p + y * 2.8f, p + new Vector3(e * 1.6f, 3.95f, 0), 0.06f, 5); }
                B(k, green, x - 5.5f, x + 5.5f, 4.5f, 4.7f, RailZ - 3.5f, RailZ + 3.5f); foreach (int e in new[] { -1, 1 }) { B(k, green, x - 5.5f, x + 5.5f, 4.3f, 4.8f, RailZ + e * 3.5f - 0.05f, RailZ + e * 3.5f + 0.05f); B(k, lamp, x + 1.5f, x + 4, 4.42f, 4.5f, RailZ + e * 1.7f - 0.1f, RailZ + e * 1.7f + 0.1f); } B(k, snowTop, x - 5.5f, x + 5.5f, 4.7f, 5, RailZ - 3.2f, RailZ + 3.2f, false);
                if (c % 3 == 1) { B(k, blue, x + 3.4f, x + 7.4f, 3, 3.7f, RailZ - 0.06f, RailZ + 0.06f); foreach (int e in new[] { -1, 1 }) { k.Tube(green, P(x + 5.4f + e * 1.6f, 3.7f, RailZ), P(x + 5.4f + e * 1.6f, 4.5f, RailZ), 0.025f, 5, false); var t = L.Tile(P(x + 5.4f, RailZ)); Jet.Letters(t, t.InverseTransformPoint(P(x + 5.4f, 3.35f, RailZ + e * 0.075f)), e > 0 ? 0 : 180, "KIRUNA", "#F2F0EA", 3, 0.4f); } }
                else if (c < 12) { PocketPet.Town.EuroBenchAt(L, P(x + 5, up, RailZ), 0, true); Solid(x + 4.1f, RailZ - 0.35f, x + 5.9f, RailZ + 0.35f); }
            }
            yield return null;
            // Buffers where the rails begin.
            foreach (int e in new[] { -1, 1 }) { var at = P(PlatX - 0.8f, RailZ + e * 5.65f); Buffer(K(PlatX, RailZ), at, 1); Solid(PlatX - 1.25f, RailZ + e * 5.65f - 1.2f, PlatX - 0.35f, RailZ + e * 5.65f + 1.2f); }
            Buffer(K(OreEnd, TrackZ), P(OreEnd + 0.8f, TrackZ), -1); Solid(OreEnd + 0.35f, TrackZ - 1.2f, OreEnd + 1.25f, TrackZ + 1.2f);
            // Snow fences along the tracks out to the fell, then stone walls that hold it.
            var stone = Surf.Get("ashlar", "#7E848C") ?? rock; int n = 0;
            foreach (int e in new[] { -1, 1 })
            {
                float z = RailZ + e * 8; for (float x = PlatX; x < CutX - 0.1f; x += 8) { var k = K(x + 4, z); float to = Mathf.Min(CutX, x + 8); B(k, wood, x, to, 0.95f, 1.12f, z - 0.03f, z + 0.03f); B(k, wood, x, to, 0.5f, 0.67f, z - 0.03f, z + 0.03f); B(k, snowTop, x, to, 1.12f, 1.17f, z - 0.05f, z + 0.05f, false); foreach (float q in new[] { x, x + 4 }) B(k, wood, q - 0.07f, q + 0.07f, 0, 1.3f, z - 0.07f, z + 0.07f); }
                Solid(PlatX, z - 0.15f, CutX, z + 0.15f);
                for (float x = CutX; x < MouthX; x += 8) { float to = Mathf.Min(MouthX, x + 8), h = Mathf.Max(Height(x, z + e * 0.5f), Height(to, z + e * 0.5f)) + 1; var k = K(x + 4, z); B(k, stone, x, to, 0, h, z - 0.3f, z + 0.3f); B(k, snowTop, x, to, h, h + 0.2f, z - 0.42f, z + 0.42f); }
                Solid(CutX, z - 0.3f, MouthX, z + 0.3f); if (++n % 2 == 0) yield return null;
            }
            // Masts and wires.
            for (float x = PlatX + 170; x < MouthX - 4; x += 60) foreach (int e in new[] { -1, 1 }) { var k = K(x, RailZ); var at = P(x, RailZ + e * 7.3f); k.Tube(dark, at, at + y * 7, 0.12f, 6, false, 0.08f); k.Tube(dark, at + y * 6.2f, P(x, 5.9f, RailZ + e * r.Half(x - LineX)), 0.05f, 5, false); Solid(x - 0.14f, RailZ + e * 7.3f - 0.14f, x + 0.14f, RailZ + e * 7.3f + 0.14f); }
            foreach (int t in new[] { 0, 1 }) for (float s = 4; s < MouthX - LineX; s += 30) K(LineX + s + 8, RailZ).Tube(dark, r.At(t, s) + y * 5.4f, r.At(t, s + 30) + y * 5.4f, 0.02f, 3, false);
            // The mouth in the fell: a stone front with icicles, dark behind it.
            float top = Height(MouthX + 1, RailZ) + 1; var km = K(MouthX - 1, RailZ); PocketPet.Town.LinePortal(L, r, km, MouthX - LineX + 0.6f, 1, stone, stone); B(km, stone, MouthX, MouthX + 1.2f, 7.2f, top, RailZ - 8.3f, RailZ + 8.3f); B(km, snowTop, MouthX - 0.3f, MouthX + 1.5f, top, top + 0.35f, RailZ - 8.6f, RailZ + 8.6f); foreach (int e in new[] { -1, 1 }) B(km, stone, MouthX, MouthX + 1.2f, 0, 7.2f, RailZ + Mathf.Min(e * 6, e * 8), RailZ + Mathf.Max(e * 6, e * 8));
            for (int i = 0; i < 26; i++) { float z = RailZ - 6 + i * 0.48f; km.Tube(ice, P(MouthX - 0.95f, 5.75f, z), P(MouthX - 0.95f, 5.55f - (i * 7 + 3) % 5 * 0.09f, z), 0.05f, 5, false, 0.01f); }
            Solid(MouthX, RailZ - 8, MouthX + 1.2f, RailZ + 8); var black = Shapes.Mat(Shapes.Hex("#0B0B0C"), 0);
            for (float s = 1; s < Deep; s += 50)
            {
                var k = K(MouthX + s, RailZ); float ss = Mathf.Min(Deep, s + 50); Vector3 V(float side, float h, float at) => P(MouthX + at, h, RailZ - side);
                k.Face(black, V(-6.2f, 0, s), V(-6.2f, 8, s), V(-6.2f, 8, ss), V(-6.2f, 0, ss), Vector2.one); k.Face(black, V(6.2f, 0, ss), V(6.2f, 8, ss), V(6.2f, 8, s), V(6.2f, 0, s), Vector2.one); k.Face(black, V(-6.2f, 8, s), V(6.2f, 8, s), V(6.2f, 8, ss), V(-6.2f, 8, ss), Vector2.one); k.Face(black, V(-6.2f, 0.02f, s), V(-6.2f, 0.02f, ss), V(6.2f, 0.02f, ss), V(6.2f, 0.02f, s), Vector2.one); if (ss >= Deep) k.Face(black, V(-6.2f, 0, ss), V(-6.2f, 8, ss), V(6.2f, 8, ss), V(6.2f, 0, ss), Vector2.one);
            }
            yield return null;
            // The ore train from the mine, waiting for its turn: a black engine and heaped hoppers.
            var hopper = Shapes.Mat(Shapes.Hex("#4A4440"), 0.35f); var rust = Shapes.Mat(Shapes.Hex("#6E4A38"), 0.15f); var ore = Surf.Get("gravel", "#3A3634") ?? dark; const float front = 500; PocketPet.Town.EuroCoach(K(front - 13, TrackZ), P(front - 13, 0.45f, TrackZ), 24, "#2A2C2E", "#C8322E", 1);
            for (int c = 0; c < 14; c++)
            {
                float a = front - 27.5f - (c + 1) * 11, b = a + 10.2f; var k = K((a + b) / 2, TrackZ); var body = c % 5 == 2 ? rust : hopper; float zs = TrackZ - 1.45f, zn = TrackZ + 1.45f; B(k, body, a, b, 1.7f, 3.6f, zs, zn); B(k, body, a + 1.6f, b - 1.6f, 0.95f, 1.7f, zs + 0.3f, zn - 0.3f); B(k, dark, a - 0.05f, b + 0.05f, 3.6f, 3.74f, zs - 0.06f, zn + 0.06f);
                for (int i = 0; i < 6; i++) foreach (float z in new[] { zs - 0.05f, zn + 0.05f }) B(k, dark, a + 0.6f + i * 1.8f - 0.06f, a + 0.6f + i * 1.8f + 0.06f, 1.7f, 3.6f, z - 0.05f, z + 0.05f); foreach (float x in new[] { a + 2.6f, b - 2.6f }) { k.Dome(ore, P(x, 3.68f, TrackZ), 2.2f, 0.7f, 11, 3); } k.Dome(snowTop, P((a + b) / 2, 3.85f, TrackZ), 1.6f, 0.62f, 9, 3);
                foreach (float x in new[] { a + 1, a + 2.6f, b - 2.6f, b - 1 }) foreach (int e in new[] { -1, 1 }) k.Tube(dark, P(x, 0.95f, TrackZ + e * 0.66f), P(x, 0.95f, TrackZ + e * 0.8f), 0.45f, 14); k.Tube(dark, P(a - 0.45f, 1.15f, TrackZ), P(a, 1.15f, TrackZ), 0.09f, 6);
            }
            L.Solid(L.R(front - 28 - 14 * 11, TrackZ - 1.6f, front, TrackZ + 1.6f));
        }

        static void Buffer(Kit k, Vector3 at, int way)
        {
            var red = Shapes.Mat(Shapes.Hex("#C8322E"), 0.4f); k.Box(red, at + Vector3.up * 0.95f, new Vector3(0.35f, 0.4f, 2.4f), 0, 1, true, true); k.Box(snowTop, at + Vector3.up * 1.2f, new Vector3(0.4f, 0.12f, 2.4f), 0, 1, true);
            foreach (int e in new[] { -1, 1 }) { var s = Vector3.forward * (e * 0.75f); k.Box(dark, at + s + Vector3.up * 0.5f, new Vector3(0.3f, 1, 0.2f), 0, 1, true, true); k.Tube(dark, at + s + new Vector3(way * 0.15f, 0.95f, 0), at + s + new Vector3(way * 0.5f, 0.95f, 0), 0.16f, 10); }
        }
    }
}
