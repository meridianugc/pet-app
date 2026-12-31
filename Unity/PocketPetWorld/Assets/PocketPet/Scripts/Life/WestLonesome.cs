using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// High Lonesome, Silas Crane's lodge: black timber and stone on a shelf above the trees, a wall with one gate in it, a shed for
    /// the snowcats, a pad for the helicopter, and nothing behind it but the mountain.
    public partial class Town
    {
        IEnumerator LonesomeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var rocks = new SnowPile(); const float X = -4072; void Solid(float x0, float z0, float x1, float z1) => Solids.Add(Rect.MinMaxRect(x0, z0, x1, z1));
            InPine(() => { BigLodge(V(X, 0, 7056), 0, 56, 17, 11, "#3A2A20", "#23262A", "HIGH LONESOME", "#15171B"); Cabin(V(-4111, 0, 7064), 0, 11, 9, 3.8f, "#4A3428", "#2B2F34", "SNOWCATS", "#15171B"); }); var up = PinesUp(); while (up.MoveNext()) yield return null;

            // The wall across the front, and the gate the trail comes in by.
            float wz = r.yMax - 2; foreach (var (x0, x1) in new[] { (r.xMin + 1, X - 5.4f), (X + 5.4f, r.xMax - 1) })
            {
                k.Box(PineRubble, V((x0 + x1) / 2, 0.5f, wz), V(x1 - x0, 1.5f, 0.7f), 0, 0.5f, true, true); for (float x = x0 + 0.8f; x < x1; x += 1.5f) snow.Heap(V(x, 1.22f, wz), 0.85f, 0.26f, 0.5f, 0, 10, 4); Solid(x0, wz - 0.35f, x1, wz + 0.35f); InPine(() => { for (float x = x0 + 8; x < x1 - 4; x += 14) PineLamp(k, V(x, 0, wz - 1.6f), Vector3.back, -1); });
            }
            foreach (int e in new[] { -1, 1 }) { var q = V(X + e * 6, 0, wz); k.Box(PineRubble, q + V(0, 2.1f, 0), V(1.5f, 4.4f, 1.5f), 0, 0.5f, true, true); k.Box(Hewn, q + V(0, 5.3f, 0), V(0.5f, 2.2f, 0.5f), 0, 0.5f, true, true); snow.Heap(q + V(0, 4.28f, 0), 0.95f, 0.3f, 1, 0, 10, 4); Solid(q.x - 0.75f, wz - 0.75f, q.x + 0.75f, wz + 0.75f); k.Box(PineWarm, q + V(-e * 0.8f, 2.6f, 0.3f), V(0.12f, 0.5f, 0.3f)); }
            k.Tube(Hewn, V(X - 7.6f, 6.3f, wz), V(X + 7.6f, 6.3f, wz), 0.34f, 12); k.Tube(Hewn, V(X - 6, 5.4f, wz), V(X + 6, 5.4f, wz), 0.2f, 10); for (float x = X - 7; x < X + 7.1f; x += 1) snow.Heap(V(x, 6.6f, wz), 0.6f, 0.16f, 0.6f, 0, 9, 3, 0); Sign(V(X, 5.85f, wz + 0.42f), 0, "HIGH LONESOME", "#15171B", 5.4f, 0.72f, root); yield return null;

            // In front of the door: two fires with wide chairs round them.
            foreach (float x in new[] { X - 11, X + 11 }) { var f = V(x, 0, 7070); FirePit(k, f); Solid(f.x - 0.9f, f.z - 0.9f, f.x + 0.9f, f.z + 0.9f); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; Adirondack(k, f + Quaternion.Euler(0, a, 0) * V(0, 0, 3.4f), a + 180, "#23262A", i % 2 == 0); } }

            // The pad: a black circle kept clear of snow, a ring and an H, eight lights, and what the shovels left round it.
            var pad = V(-4032, 0, 7060); const float R = 9; k.Disc(Sf("asphalt", "#3A3D42"), pad + V(0, 0.05f, 0), R, 40); k.Ring(Pt("#F4F1E8", 0.2f), pad + V(0, 0.075f, 0), R - 0.9f, 0.4f, 40); foreach (int e in new[] { -1, 1 }) k.Box(Pt("#F4F1E8", 0.2f), pad + V(e * 1.5f, 0.07f, 0), V(0.6f, 0.02f, 5)); k.Box(Pt("#F4F1E8", 0.2f), pad + V(0, 0.07f, 0), V(3, 0.02f, 0.6f));
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + 0.39f; var q = pad + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R - 0.3f); k.Cyl(PineIron, q, 0.12f, 0.14f, 10); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#6CFF9A" : "#FFD27A")), q + V(0, 0.14f, 0), 0.1f, 0.1f, 10, 4); } for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; var q = pad + V(Mathf.Cos(a), 0, Mathf.Sin(a)) * (R + 1.6f); if (r.Contains(new Vector2(q.x, q.z)) && Mathf.Sin(a) < 0.75f) snow.Heap(q, 1.7f, 0.45f + i * 7 % 5 * 0.07f, 0.8f, i * 40, 10, 4); }
            yield return null;

            // The snowcat that keeps the trail open, warm yet.
            SnowCat(k, V(-4093, 0, 7075), 65, "#B3202A"); Solid(-4095.6f, 7072.8f, -4090.4f, 7077.2f); snow.Heap(V(-4099, 0, 7079), 2.4f, 1.1f, 0.8f, 20); snow.Heap(V(-4116, 0, 7079), 2.8f, 1.3f, 0.8f, 70);

            // The rock it's cut into.
            for (int i = 0; i < 11; i++) { float x = r.xMin + 4 + i * 9.7f, h = 8 + i * 37 % 7 * 1.3f; if (Mathf.Abs(x - pad.x) < 12) h *= 0.7f; Crag(rocks, V(x, -0.6f, r.yMin + 4 - i % 2 * 2), 5.2f, h, i + 90, 13, 8); snow.Heap(V(x, h * 0.9f - 0.6f, r.yMin + 4 - i % 2 * 2), 2.8f, 0.8f, 1, i * 50); float at = r.yMin + 4 - i % 2 * 2; foreach (var (w, d) in new[] { (4.4f, 2.2f), (3.3f, 3.3f), (2.2f, 4.4f) }) Solid(x - w, at - d, x + w, at + d); }
            rocks.Build(root, PineRock, "Rock"); snow.Build(root, PineSnow, "Snow"); up = Steps(k, root, "High Lonesome"); while (up.MoveNext()) yield return null;
        }

        /// A snowcat: a cab for two high over a pair of wide tracks, a blade in front, a roller for the corduroy behind. It faces yaw.
        static void SnowCat(Kit k, Vector3 at, float yaw, string hex)
        {
            var p = new Pen(k, at.x, at.z, yaw, at.y); var paint = Pt(hex, 0.6f); var black = Pt("#1B1D21", 0.35f); var steel = Surf.Get("brushed", "#A9AFB5", 1); var glass = Pt("#22303A", 0.9f); var amber = Shapes.Glow(Shapes.Hex("#FFB13C"));
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * 1.35f; p.Box(black, x, 0.86f, 0, 0.95f, 0.1f, 3.5f, true); p.Box(black, x, 0.07f, 0, 0.95f, 0.12f, 3.0f, true); p.K.Box(black, p.P(x, 0.45f, 1.82f), V(0.95f, 0.95f, 0.12f), p.Turn * Quaternion.Euler(-24, 0, 0), Vector2.one * 0.5f, true, true); p.K.Box(black, p.P(x, 0.45f, -1.82f), V(0.95f, 0.95f, 0.12f), p.Turn * Quaternion.Euler(24, 0, 0), Vector2.one * 0.5f, true, true);
                for (int i = 0; i < 5; i++) { p.Tube(steel, V(x - 0.36f, 0.46f, -1.28f + i * 0.64f), V(x + 0.36f, 0.46f, -1.28f + i * 0.64f), 0.29f, 14); p.Tube(paint, V(x + e * 0.37f, 0.46f, -1.28f + i * 0.64f), V(x + e * 0.4f, 0.46f, -1.28f + i * 0.64f), 0.12f, 10); } for (int i = 0; i < 12; i++) p.Box(steel, x, 0.94f, -1.7f + i * 0.31f, 0.98f, 0.07f, 0.06f, true);
            }
            p.Box(paint, 0, 1.0f, -0.1f, 1.7f, 0.7f, 3.5f, true); p.Box(paint, 0, 1.55f, -1.0f, 2.2f, 0.7f, 1.7f, true); for (int i = 0; i < 6; i++) p.Box(black, 0, 1.36f + i * 0.09f, -1.87f, 1.7f, 0.04f, 0.03f);
            // The cab: posts, glass all round, a roof with a row of lamps.
            p.Box(paint, 0, 1.45f, 0.75f, 2.0f, 0.36f, 1.7f, true); p.Box(glass, 0, 2.05f, 0.75f, 1.9f, 0.86f, 1.6f, true); foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -0.06f, 0.8f, 1.56f }) p.Box(black, e * 0.97f, 2.05f, z, 0.08f, 0.88f, 0.08f, true); p.Box(paint, 0, 2.55f, 0.75f, 2.1f, 0.16f, 1.8f, true); for (int i = 0; i < 4; i++) { p.Box(black, -0.75f + i * 0.5f, 2.74f, 1.5f, 0.3f, 0.2f, 0.14f, true); p.Box(PineWarm, -0.75f + i * 0.5f, 2.74f, 1.58f, 0.24f, 0.14f, 0.02f); } p.Cyl(amber, 0, 2.63f, 0.2f, 0.09f, 0.18f, 10);
            // The blade on its two arms, and the roller.
            foreach (int e in new[] { -1, 1 }) { p.Tube(black, V(e * 0.6f, 0.7f, 1.5f), V(e * 0.7f, 0.5f, 2.6f), 0.08f, 8); p.Tube(steel, V(e * 0.6f, 1.05f, 1.6f), V(e * 0.6f, 0.75f, 2.6f), 0.05f, 8); p.K.Box(paint, p.P(e * 2.05f, 0.55f, 2.95f), V(0.8f, 0.95f, 0.08f), p.Turn * Quaternion.Euler(0, e * -28, 0), Vector2.one * 0.5f, true, true); }
            p.Box(paint, 0, 0.55f, 2.75f, 3.4f, 0.95f, 0.08f, true); p.Box(steel, 0, 0.1f, 2.8f, 3.4f, 0.1f, 0.1f, true); p.Tube(black, V(-1.8f, 0.3f, -2.5f), V(1.8f, 0.3f, -2.5f), 0.28f, 14); foreach (int e in new[] { -1, 1 }) p.Tube(steel, V(e * 0.8f, 0.8f, -1.8f), V(e * 0.8f, 0.4f, -2.5f), 0.06f, 8); foreach (int e in new[] { -1, 1 }) p.Box(Shapes.Glow(Shapes.Hex("#FF3B30")), e * 0.9f, 1.75f, -1.87f, 0.2f, 0.1f, 0.03f);
        }
    }
}
