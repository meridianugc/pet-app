using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Winter in Breckenridge outside the shops: the walk along the Blue River with its lamps, benches and bridges of bulbs, the snow
    /// sculptures of January, and the fronts of the two base villages: the gate over the road, the ski bus at its stop, families on their way.
    public partial class Town
    {
        void PlanPeakLife()
        {
            const float T = West.TownY; for (int i = 0; i < 12; i++) { int n = i; float x0 = -4850 + i * 110; Put("Riverwalk " + i, x0, 7881, x0 + 110, 7899, 280, T, t => t.BlueWalkSteps(n)); }
            Put("Peak 8 front", -4606, 7764, -4508, 7800, 330, T, t => t.BaseFrontSteps(-4520, "PEAK 8", 0)); Put("Peak 9 front", -3806, 7764, -3708, 7800, 330, T, t => t.BaseFrontSteps(-3720, "PEAK 9", 3));
        }

        static void SnowBall(Kit k, Vector3 c, float r, float tall = 1) { k.Dome(PineSnow, c, r, r * tall, 18, 6); k.Dome(PineSnow, c, r, -r * tall, 18, 6); }
        /// Four metres of carved snow on its block, lit from below.
        void SnowArt(Kit k, Vector3 at, float yaw, int kind)
        {
            var q = Quaternion.Euler(0, yaw, 0); Vector3 P(float x, float y, float z) => at + q * V(x, y, z); var s = PineSnow; var ice = MtIce; var coal = Pt("#23272B", 0.3f);
            k.Box(s, P(0, 0.25f, 0), V(3.4f, 0.6f, 3.4f), yaw, 0.5f, true, true); for (int i = 0; i < 4; i++) { float a = i * 90; var o = Quaternion.Euler(0, a, 0) * V(0, 0, 1.72f); k.Box(ice, at + q * (o + V(0, 0.22f, 0)), Mathf.Abs(o.x) > 1 ? V(0.05f, 0.3f, 2.9f) : V(2.9f, 0.3f, 0.05f), yaw, 0.5f, true, true); }
            switch (kind % 6)
            {
                case 0: // a bear who sits down with a fish
                    SnowBall(k, P(0, 1.55f, -0.1f), 1.05f, 1.05f); SnowBall(k, P(0, 1.35f, 0.35f), 0.85f); SnowBall(k, P(0, 2.95f, 0.05f), 0.64f, 0.95f); k.Tube(s, P(0, 2.82f, 0.45f), P(0, 2.76f, 0.95f), 0.32f, 12, true, 0.2f); k.Dome(coal, P(0, 2.8f, 0.96f), 0.1f, 0.1f, 8, 3);
                    foreach (int e in new[] { -1, 1 }) { SnowBall(k, P(e * 0.45f, 3.48f, 0), 0.2f); k.Dome(coal, P(e * 0.25f, 3.05f, 0.6f), 0.055f, 0.06f, 7, 3); k.Tube(s, P(e * 0.6f, 0.85f, 0.4f), P(e * 0.95f, 0.8f, 1.35f), 0.42f, 12, true, 0.34f); SnowBall(k, P(e * 0.97f, 0.85f, 1.4f), 0.36f, 1.1f); k.Tube(s, P(e * 0.85f, 2.2f, 0.1f), P(e * 0.95f, 1.6f, 0.85f), 0.33f, 10, true, 0.26f); k.Tube(s, P(e * 0.95f, 1.6f, 0.85f), P(e * 0.35f, 1.75f, 1.35f), 0.26f, 10, true, 0.2f); }
                    k.Tube(ice, P(-0.65f, 1.95f, 1.45f), P(0, 1.9f, 1.55f), 0.06f, 10, true, 0.2f); k.Tube(ice, P(0, 1.9f, 1.55f), P(0.6f, 1.95f, 1.45f), 0.2f, 10, true, 0.05f); k.Tri(ice, P(-0.6f, 1.95f, 1.45f), P(-0.95f, 2.2f, 1.4f), P(-0.95f, 1.7f, 1.4f), Vector2.zero, Vector2.up, Vector2.right); break;
                case 1: // a dragon that dives in and out of its block
                {
                    Vector3 last = P(-1.5f, 0.5f, 0); for (int i = 1; i <= 26; i++) { float t = i / 26f; var p = P(-1.5f + t * 2.6f, 0.45f + Mathf.Abs(Mathf.Sin(t * 5.2f)) * (1 + t * 2.4f), Mathf.Sin(t * 6) * 0.55f); float r = 0.2f + 0.3f * Mathf.Sin(Mathf.Min(1, t * 1.15f) * 2.4f); k.Tube(s, last, p, r, 10, true, r); k.Dome(s, p, r, r, 10, 3); if (i % 2 == 0) k.Cyl(ice, p + Vector3.up * r * 0.8f, 0.11f, 0.42f, 5, false, 0.5f, 0.01f); last = p; }
                    var h = last + q * V(0.1f, 0.25f, 0.1f); SnowBall(k, h, 0.44f, 0.85f); k.Tube(s, h, h + q * V(0.85f, -0.05f, 0.1f), 0.33f, 10, true, 0.2f); k.Tube(s, h + q * V(0.1f, -0.2f, 0), h + q * V(0.75f, -0.42f, 0.1f), 0.2f, 8, true, 0.11f); foreach (int e in new[] { -1, 1 }) { k.Tube(ice, h + q * V(-0.1f, 0.3f, e * 0.2f), h + q * V(-0.75f, 0.85f, e * 0.42f), 0.1f, 7, true, 0.015f); k.Dome(coal, h + q * V(0.3f, 0.2f, e * 0.3f), 0.07f, 0.07f, 7, 3); k.Cyl(ice, h + q * V(0.7f, -0.42f, e * 0.1f), 0.035f, 0.2f, 5, false, 0.5f, 0.005f); } break;
                }
                case 2: // a castle
                    k.Box(s, P(0, 1.2f, 0), V(1.9f, 1.4f, 1.9f), yaw, 0.5f, true, true); k.Box(coal, P(0, 0.95f, 0.955f), V(0.55f, 0.85f, 0.02f), yaw, 0.5f, true, true); k.Cyl(s, P(0, 1.8f, 0), 0.6f, 1.7f, 16); k.Cyl(ice, P(0, 3.5f, 0), 0.74f, 1.2f, 16, true, 0.5f, 0.02f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) { float h = 2.1f + (e * f + 1) * 0.3f; k.Cyl(s, P(e * 1.05f, 0.5f, f * 1.05f), 0.42f, h, 14); k.Ring(s, P(e * 1.05f, 0.5f + h, f * 1.05f), 0.5f, 0.22f, 12); k.Cyl(ice, P(e * 1.05f, 0.62f + h, f * 1.05f), 0.5f, 0.9f, 14, true, 0.5f, 0.02f); for (int i = 0; i < 3; i++) k.Box(coal, P(e * 1.05f, 1 + i * 0.62f, f * 1.05f + f * 0.415f), V(0.1f, 0.3f, 0.04f), yaw, 0.5f, true, true); }
                    for (int i = 0; i < 5; i++) foreach (int f in new[] { -1, 1 }) k.Box(s, P(-0.6f + i * 0.3f, 2, f * 0.88f), V(0.17f, 0.22f, 0.16f), yaw, 0.5f, true, true); break;
                case 3: // three ribbons that wind up round a ball
                    for (int e = 0; e < 3; e++) { Vector3 W(float t) => P(Mathf.Cos(e * 2.094f + t * 5) * (1.35f - t * 0.75f), 0.5f + t * 3.4f, Mathf.Sin(e * 2.094f + t * 5) * (1.35f - t * 0.75f)); for (int i = 0; i < 22; i++) { float a = i / 22f, b = (i + 1) / 22f; k.Tube(e == 1 ? ice : s, W(a), W(b), 0.27f - a * 0.12f, 9, false, 0.27f - b * 0.12f); } } SnowBall(k, P(0, 4, 0), 0.55f); SnowBall(k, P(0, 1.35f, 0), 0.5f); break;
                case 4: // an owl
                    SnowBall(k, P(0, 1.75f, 0), 1.02f, 1.3f); SnowBall(k, P(0, 3.1f, 0.05f), 0.8f, 0.82f); foreach (int e in new[] { -1, 1 }) { k.Cyl(s, P(e * 0.5f, 3.55f, 0.05f), 0.22f, 0.6f, 8, false, 0.5f, 0.02f); k.Tube(ice, P(e * 0.32f, 3.2f, 0.66f), P(e * 0.34f, 3.2f, 0.84f), 0.3f, 18); k.Tube(coal, P(e * 0.33f, 3.2f, 0.84f), P(e * 0.33f, 3.2f, 0.87f), 0.14f, 12); for (int i = 0; i < 7; i++) k.Tube(s, P(e * (0.98f - i * 0.02f), 2.5f - i * 0.22f, 0.25f - i * 0.1f), P(e * (1.12f - i * 0.05f), 2.1f - i * 0.24f, 0.05f - i * 0.13f), 0.2f, 7, true, 0.06f); for (int i = 0; i < 3; i++) k.Tube(coal, P(e * 0.4f + (i - 1) * 0.12f, 0.62f, 0.85f), P(e * 0.4f + (i - 1) * 0.15f, 0.58f, 1.12f), 0.05f, 6, true, 0.02f); }
                    k.Cyl(coal, P(0, 2.88f, 0.86f), 0.12f, 0.26f, 6, true, 0.5f, 0.02f); for (int r = 0; r < 4; r++) for (int i = 0; i < 5 - r % 2; i++) k.Dome(ice, P((i - 2 + r % 2 * 0.5f) * 0.26f, 1.15f + r * 0.32f, 0.86f + Mathf.Sin(r * 0.9f) * 0.1f), 0.1f, 0.1f, 7, 2); break;
                default: // a whale's tail going down between waves
                    for (int i = 0; i < 12; i++) { float t = i / 12f, u = (i + 1) / 12f; Vector3 B(float a) => P(0, 0.4f + a * 2.7f, -0.6f + Mathf.Sin(a * 2.6f) * 0.55f); k.Tube(s, B(t), B(u), 0.85f - t * 0.58f, 14, false, 0.85f - u * 0.58f); }
                    foreach (int e in new[] { -1, 1 }) { Vector3 o = P(0, 3, -0.3f); for (int i = 0; i < 6; i++) { float t = i / 6f, u = (i + 1) / 6f; Vector3 F(float a) => o + q * V(e * a * 1.6f, Mathf.Sin(a * 2.2f) * 0.75f, -a * 0.3f); k.Tube(s, F(t), F(u), 0.3f - t * 0.24f, 9, true, 0.3f - u * 0.24f); k.Tube(s, F(t) + q * V(0, 0.22f, 0), F(u) + q * V(0, 0.14f, 0), 0.26f - t * 0.2f, 8, true, 0.26f - u * 0.2f); } }
                    for (int w = 0; w < 9; w++) { float a = w * 0.7f; var c = P(Mathf.Cos(a) * 1.15f, 0.5f, Mathf.Sin(a) * 1.15f); for (int i = 0; i < 5; i++) { float t = i * 0.5f, u = t + 0.5f; Vector3 C(float b) => c + q * V(Mathf.Cos(a) * (1 - Mathf.Cos(b)) * 0.22f, Mathf.Sin(b * 0.8f) * 0.55f, Mathf.Sin(a) * (1 - Mathf.Cos(b)) * 0.22f); k.Tube(ice, C(t), C(u), 0.17f - i * 0.025f, 7, true, 0.145f - i * 0.025f); } } break;
            }
            foreach (int e in new[] { -1, 1 }) { var l = P(e * 1.9f, 0.08f, 2.1f); k.Tube(coal, l, l + q * V(-e * 0.08f, 0.14f, -0.12f), 0.1f, 8); k.Dome(PineWarm, l + q * V(-e * 0.08f, 0.14f, -0.12f), 0.085f, 0.04f, 8, 2); } Solids.Add(new Rect(at.x - 1.7f, at.z - 1.7f, 3.4f, 3.4f));
        }

        static readonly string[] SnowTeams = { "TEAM NORWAY", "TEAM MONGOLIA", "TEAM BRECK", "TEAM SWITZERLAND", "TEAM VERMONT", "TEAM MEXICO" };
        /// The board beside a sculpture that says who carved it.
        void TeamBoard(Kit k, Vector3 at, float yaw, int n) { var q = Quaternion.Euler(0, yaw, 0); foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, at + q * V(e * 0.6f, -0.1f, 0), at + q * V(e * 0.6f, 1.15f, 0), 0.05f, 6); k.Box(Pt("#1F3F5F", 0.3f), at + V(0, 0.9f, 0), V(1.5f, 0.5f, 0.05f), yaw, 0.5f, true, true); k.Box(PineSnow, at + V(0, 1.18f, 0), V(1.56f, 0.09f, 0.14f), yaw, 0.5f, true, true); Sign(at + q * V(0, 0.9f, 0.04f), yaw, SnowTeams[n % 6], "#1F3F5F", 1.4f, 0.42f, root); }

        /// 110 metres of the walk by the river, between Park Avenue and the water.
        IEnumerator BlueWalkSteps(int n)
        {
            float x0 = -4850 + n * 110, x1 = x0 + 110; var k = new Kit { Chart = true }; var snow = new SnowPile(); var fronts = OpenFronts(Rect.MinMaxRect(x0, 7881, x1, 7899)); var slab = Sf("slabs", "#A9A7A2"); float Z(float x) => 7889.5f + Mathf.Sin(x * 0.045f) * 1.6f; bool Free(float x, float pad) => West.RoadAt(x, 7889, pad) == null && x > -4846 && x < -3500 && Mathf.Abs(SnowY(x, 7889)) < 0.15f;
            for (float x = x0; x < x1 - 0.1f; x += 2.75f) { if (!Free(x, 0.5f) || !Free(x + 2.75f, 0.5f)) continue; float a = Z(x), b = Z(x + 2.75f); k.Quad(slab, V(x, 0.05f, a - 1.5f), V(x, 0.05f, a + 1.5f), V(x + 2.75f, 0.05f, b + 1.5f), V(x + 2.75f, 0.05f, b - 1.5f), new Vector2(x * 0.5f, 0), new Vector2(x * 0.5f, 1.5f), new Vector2(x * 0.5f + 1.375f, 1.5f), new Vector2(x * 0.5f + 1.375f, 0)); foreach (int e in new[] { -1, 1 }) snow.Heap(V(x + 1.3f, -0.05f, (a + b) / 2 + e * 2.1f), 1.75f, 0.32f + (int)Mathf.Abs(x * 7) % 4 * 0.05f, 0.42f, (int)x * 9 % 14 - 7, 9, 3); if (Pace.Long) yield return null; }
            yield return null; Vector3 before = Vector3.zero; for (int i = 0; i < 5; i++) { float x = x0 + 11 + i * 22, z = Z(x) + 2.3f; if (!Free(x, 2)) { before = Vector3.zero; continue; } var p = V(x, 0.05f, z); int d = n * 5 + i; InPine(() => PineLamp(k, p, V(0, 0, -1), d % 6)); if (before != Vector3.zero) LampString(k, before + Vector3.up * 3.9f, p + Vector3.up * 3.9f, 0.8f, d); before = p; if (Pace.Long) yield return null; }
            var up = PinesUp(); while (up.MoveNext()) yield return null;
            // Benches that look over the water, a rail of poles along the bank, firs in groups, a sculpture in every other stretch.
            for (int i = 0; i < 4; i++)
            {
                float x = x0 + 22 + i * 22; if (!Free(x - 4, 1) || !Free(x + 4, 1)) continue; float z = Z(x); int d = n * 4 + i; BuckRail(k, snow, V(x - 9, 0, 7883), V(x + 9, 0, 7883)); yield return null;
                if (d % 3 == 0) { var at = V(x, 0, z + 5.6f); if (at.z < 7896.6f) { SnowArt(k, at, 180, d / 3 + n); TeamBoard(k, at + V(3, 0, -1.6f), 180, d / 3 + n); for (int j = 0; j < 3; j++) SeatAt(V(x - 1.8f + j * 1.9f, 0.05f, z + 0.4f - j % 2 * 0.7f), j * 14 - 14, Rest.Stand); } yield return null; }
                else if (d % 3 == 1) { foreach (var (dx, dz, h) in new[] { (-2.6f, 5.4f, 9f), (0.4f, 6.4f, 7), (2.9f, 5, 8.2f) }) { var at = V(x + dx, -0.1f, Mathf.Min(z + dz, 7896.8f)); Fir(k, k, at, h, h * 0.27f, d * 5 + (int)h, 10, 0.75f, true); Solids.Add(new Rect(at.x - 0.35f, at.z - 0.35f, 0.7f, 0.7f)); } yield return null; }
                else { var at = V(x, 0, z + 4.9f); FirePit(k, at); Solids.Add(new Rect(at.x - 0.9f, at.z - 0.9f, 1.8f, 1.8f)); for (int j = 0; j < 3; j++) { float a = 90 + j * 90; var c = at + Quaternion.Euler(0, a, 0) * V(0, 0, 2.7f); if (c.z > 7898) continue; Adirondack(k, c, a + 180, j % 2 == 0 ? "#B3342B" : "#2F5D8A", j == 1); if (j != 1) SeatAt(c, a + 180, Rest.Chair); } yield return null; }
                fronts.Details.Add(t => { var p = PenAt(t, Vector3.zero); Bench(p, x - 5.5f, z - 2.5f, 180); Bin(t, V(x - 3.6f, 0, z - 2.4f)); if (d % 4 == 2) SnowMan(t, V(x + 5.5f, 0, z - 3.4f), 180, d); if (d % 4 == 0) Sleigh(t, V(x + 6, 0.02f, z + 3.6f), 60); for (int j = 0; j < 5; j++) SnowBrush(t, V(x - 8 + j * 3.7f, 0, 7884.4f + j % 2 * 0.8f), 0.7f + j % 3 * 0.2f, d + j); });
                if (d % 2 == 0) { SeatAt(V(x + 8, 0.05f, z - 0.4f), 90, Rest.Stand); SeatAt(V(x + 8.9f, 0.05f, z + 0.5f), 262, Rest.Stand); }
            }
            snow.Build(root, PineSnow, "Snow"); yield return null; var close = CloseFrontsSteps(fronts, k, new Kit(), "Riverwalk"); while (close.MoveNext()) yield return null;
        }

        /// In front of a base village. c is the middle of the road that comes up to it from town.
        IEnumerator BaseFrontSteps(float c, string name, int seed)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var fronts = OpenFronts(Rect.MinMaxRect(c - 86, 7764, c + 12, 7800)); var iron = Pt("#2A2D31", 0.4f);
            // The gate: stone feet, a beam of whole logs, the mountain's name.
            foreach (int e in new[] { -1, 1 }) { var p = V(c + e * 9.9f, 0, 7797); k.Block(PineRubble, p, V(1.5f, 2.4f, 1.5f)); k.Box(PineSnow, p + V(0, 2.46f, 0), V(1.65f, 0.16f, 1.65f), 0, 0.5f, true, true); foreach (int f in new[] { -1, 1 }) k.Tube(Hewn, p + V(f * 0.3f, 2.4f, 0), p + V(f * 0.3f, 7, 0), 0.2f, 9); k.Tube(Hewn, p + V(-e * 0.4f, 4.4f, 0), p + V(-e * 2.6f, 6.4f, 0), 0.15f, 8); Solids.Add(new Rect(p.x - 0.75f, p.z - 0.75f, 1.5f, 1.5f)); }
            foreach (float y in new[] { 6.5f, 7.15f }) k.Tube(Hewn, V(c - 11.4f, y, 7797), V(c + 11.4f, y, 7797), 0.27f, 10); k.Box(PineSnow, V(c, 7.5f, 7797), V(22.6f, 0.2f, 0.62f), 0, 0.5f, true, true); foreach (int e in new[] { -1, 1 }) foreach (float x in new[] { -1.9f, 1.9f }) k.Tube(iron, V(c + x, 6.4f, 7797), V(c + x, 5.9f, 7797), 0.03f, 5); k.Box(Pt("#2E4A3A", 0.25f), V(c, 5.55f, 7797), V(5, 1, 0.16f), 0, 0.5f, true, true); foreach (int e in new[] { 0, 180 }) Sign(V(c, 5.55f, 7797 + (e == 0 ? 0.1f : -0.1f)), e, name, "#2E4A3A", 4.7f, 0.86f, root); LampString(k, V(c - 9.6f, 6.2f, 7797), V(c + 9.6f, 6.2f, 7797), 0.5f, seed); yield return null;
            // Where the ski bus turns: plowed ground, the bus, its shelter with skis leaning on it.
            var lane = Rect.MinMaxRect(c - 64, 7779.5f, c - 6, 7787); k.Ground(Sf("asphalt", "#6A6C70"), lane, 0.03f); Map.Add((lane, MapLot, 2)); k.Ground(Sf("slabs", "#B4ADA0"), Rect.MinMaxRect(c - 64, 7766, c - 9, 7779.5f), 0.028f); ParkedCars.Put("bl-bus", V(c - 32, 0.03f, 7785), 90, "#2F6FB8"); Solids.Add(new Rect(c - 38, 7783.7f, 12, 2.6f));
            for (float x = c - 63; x < c - 11; x += 3) { snow.Heap(V(x, 0, 7788.2f), 2, 0.6f + (int)Mathf.Abs(x) % 4 * 0.12f, 0.6f, (int)x * 13 % 20, 10, 4); if (Pace.Long) yield return null; }
            { var p = V(c - 32, 0, 7777.4f); foreach (int e in new[] { -1, 1 }) { k.Tube(Hewn, p + V(e * 2.6f, 0, 0.8f), p + V(e * 2.6f, 2.6f, 0.8f), 0.12f, 8); k.Tube(Hewn, p + V(e * 2.6f, 0, -0.9f), p + V(e * 2.6f, 2.6f, -0.9f), 0.12f, 8); k.Box(Pt("#8C5E3C", 0.2f), p + V(e * 2.6f, 1.1f, -0.05f), V(0.07f, 1.9f, 1.6f), 0, 0.5f, true, true); } k.Box(Pt("#8C5E3C", 0.2f), p + V(0, 1.1f, -0.92f), V(5.2f, 1.9f, 0.07f), 0, 0.5f, true, true); Sheet(k, Hewn, p + V(-3.1f, 2.6f, 1.3f), p + V(3.1f, 2.6f, 1.3f), p + V(3.1f, 3.1f, -1.3f), p + V(-3.1f, 3.1f, -1.3f)); for (float x = -2.5f; x < 3; x += 1.25f) snow.Heap(p + V(x, 2.72f, 0), 1.25f, 0.42f, 0.95f, 0, 9, 4, 0.05f); k.Box(Hewn, p + V(0, 0.48f, -0.5f), V(4.4f, 0.09f, 0.45f), 0, 0.5f, true, true); foreach (float x in new[] { -1.9f, 0, 1.9f }) k.Block(Hewn, p + V(x, 0, -0.5f), V(0.12f, 0.46f, 0.4f)); Sign(p + V(0, 2.35f, 1.0f), 0, "FREE RIDE  ·  MAIN STREET", "#1F3F5F", 3.6f, 0.4f, root); Solids.Add(Rect.MinMaxRect(p.x - 2.7f, p.z - 1, p.x + 2.7f, p.z - 0.2f)); foreach (float x in new[] { -1.5f, 0.6f }) SeatAt(p + V(x, 0, -0.5f), 0, Rest.Chair); for (int i = 0; i < 4; i++) SeatAt(p + V(3.8f + i * 1.1f, 0, 0.9f + i % 2 * 0.4f), i * 50 - 40, Rest.Stand); }
            for (int i = 0; i < 6; i++) { float x = c - 26 + i * 0.34f; k.Box(Pt(new[] { "#E2463F", "#2D6CDF", "#F2C230" }[i / 2], 0.5f), V(x, 0.95f, 7776.6f), V(0.09f, 1.75f, 0.03f), Quaternion.Euler(-9, 0, i % 2 * 3), Vector2.one * 0.5f, true, true); } yield return null;
            // Three sculptures on the way to the lodge, and those who stop for a picture.
            for (int i = 0; i < 3; i++) { var p = V(c - 18 - i * 17, 0, 7770.5f); SnowArt(k, p, 0, seed + i); TeamBoard(k, p + V(3.2f, 0, 1.6f), 0, seed + i); yield return null; for (int j = 0; j < 2 + i % 2; j++) SeatAt(p + V(-1.4f + j * 1.5f, 0.03f, 3.6f + j % 2 * 0.6f), 172 + j * 9, Rest.Stand); }
            // Flags of the countries that raced here, along the plaza.
            string[] flag = { "#C8372D", "#1F4E8A", "#F4F2EA", "#E3B52E", "#2E7D46", "#F28C28" }; for (int i = 0; i < 7; i++) { var p = V(c - 62 + i * 8, 0, 7766.6f); if (Solids.Exists(s => s.Contains(new Vector2(p.x, p.z)))) continue; k.Tube(Pt("#C9CFD4", 0.6f), p, p + Vector3.up * 7, 0.06f, 7); k.Dome(PineWarm, p + Vector3.up * 7, 0.1f, 0.1f, 7, 2); for (int s = 0; s < 3; s++) { var m = Pt(flag[(i * 2 + s + seed) % 6], 0.2f); float y = 6.8f - s * 0.45f; for (int j = 0; j < 4; j++) { Vector3 F(int a, float h) => p + V(0.05f + a * 0.5f, h - a * 0.04f, Mathf.Sin(a * 1.3f + i) * 0.13f); Sheet(k, m, F(j, y - 0.45f), F(j + 1, y - 0.45f), F(j + 1, y), F(j, y)); Sheet(k, m, F(j + 1, y - 0.45f), F(j, y - 0.45f), F(j, y), F(j + 1, y)); } } if (Pace.Long) yield return null; }
            // The waffle hut, a family with a sled, lamps.
            CocoaHut(k, snow, V(c - 72, 0, 7774)); Solids.Add(new Rect(c - 73.8f, 7772.2f, 3.6f, 3.6f)); for (int i = 0; i < 4; i++) SeatAt(V(c - 72 + (i - 1.5f) * 1.1f, 0.03f, 7777.6f + i % 2 * 0.7f), 180 + i * 12 - 18, Rest.Stand);
            for (int i = 0; i < 4; i++) { var p = V(c - 12 - i * 16, 0.03f, 7778.6f); int d = i; if (Mathf.Abs(p.x - c + 32) < 4) continue; InPine(() => PineLamp(k, p, V(0, 0, 1), d + seed)); } var up = PinesUp(); while (up.MoveNext()) yield return null;
            fronts.Details.Add(d => { Sleigh(d, V(c - 44, 0.03f, 7775), 30); SnowMan(d, V(c - 78, 0, 7768.5f), 20, seed); var p = PenAt(d, Vector3.zero); foreach (float x in new[] { -15f, -50 }) { Bench(p, c + x, 7776.5f, 0); Bin(d, V(c + x + 1.8f, 0, 7776.5f)); } });
            snow.Build(root, PineSnow, "Snow"); yield return null; var close = CloseFrontsSteps(fronts, k, new Kit(), "Base front"); while (close.MoveNext()) yield return null;
        }
    }
}
