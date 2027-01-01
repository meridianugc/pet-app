using System.Collections;
using UnityEngine;

namespace PocketPet
{
    /// Strawberry Park and Fish Creek Falls on a winter's day: trodden stone paths between the pools, people up to their chins in the
    /// warm water, robes on pegs, log benches and fires; and by the falls the trail, the picnic tables, the spyglass and a climber on the ice.
    public partial class Town
    {
        /// A path of flat stones somebody keeps clear, with the snow heaped up along both sides.
        IEnumerator StonePath(Kit k, SnowPile snow, float wide, params Vector3[] line)
        {
            var stone = new[] { Sf("rock", "#8E877C"), Sf("rock", "#A39B8C"), Sf("rock", "#7C766E") }; int n = 0;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector3 a = line[i], b = line[i + 1], d = (b - a).normalized, side = V(d.z, 0, -d.x); float len = (b - a).magnitude;
                for (float s = 0.4f; s < len; s += 0.95f, n++)
                {
                    if (Pace.Long) yield return null; float at = (n % 2 == 0 ? -1 : 1) * wide * 0.24f + (n * 37 % 7 - 3) * 0.03f; foreach (int e in new[] { 0, 1 }) { var p = a + d * (s + e * 0.42f) + side * (e == 0 ? at : -at); k.Cyl(stone[(n + e) % 3], p - V(0, 0.05f, 0), wide * (0.2f + (n * 13 + e * 5) % 5 * 0.018f), 0.075f, 7 + (n + e) % 3); }
                    if (n % 2 == 0) foreach (int e in new[] { -1, 1 }) { var p = a + d * s + side * (e * (wide * 0.5f + 0.42f)); snow.Heap(p, 0.62f + n % 3 * 0.09f, 0.2f + (n + e + 1) % 4 * 0.05f, 1, n * 40, 9, 4); }
                }
            }
        }

        /// Logs halved for a bench, on two stumps.
        static void LogBench(Kit k, Vector3 at, float yaw, float len)
        {
            var q = Quaternion.Euler(0, yaw, 0); var seat = Surf.Get("planks", "#A9835C", 0.8f); foreach (int e in new[] { -1, 1 }) k.Cyl(Hewn, at + q * V(e * len * 0.34f, -0.05f, 0), 0.17f, 0.4f, 9); k.Tube(Hewn, at + q * V(-len / 2, 0.36f, 0), at + q * V(len / 2, 0.36f, 0), 0.15f, 10); k.Box(seat, at + q * V(0, 0.45f, 0), V(len, 0.05f, 0.36f), yaw, 0.5f, true, true);
        }

        /// Pegs on a rail between posts, with towels and robes on them, boots in a row underneath.
        static void RobeRail(Kit k, Vector3 at, float yaw, int seed)
        {
            var q = Quaternion.Euler(0, yaw, 0); string[] hue = { "#F1ECE0", "#B3342B", "#2F5D8A", "#D9A441", "#3E6B4F", "#E7DDC4", "#8A4FB0" }; foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, at + q * V(e * 1.5f, -0.1f, 0), at + q * V(e * 1.5f, 1.85f, 0), 0.07f, 7); foreach (float y in new[] { 1.05f, 1.7f }) k.Tube(Hewn, at + q * V(-1.65f, y, 0), at + q * V(1.65f, y, 0), 0.05f, 6);
            k.Box(Surf.Get("boards", "#7A5A40", 1), at + q * V(0, 1.95f, 0), V(3.6f, 0.06f, 0.8f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(12, 0, 0), Vector2.one, true, true); k.Box(PineSnow, at + q * V(0, 2.02f, 0), V(3.6f, 0.1f, 0.8f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(12, 0, 0), Vector2.one, true, true);
            for (int i = 0; i < 7; i++)
            {
                float x = -1.26f + i * 0.42f; var cloth = Sf("weave", hue[(i * 3 + seed) % 7], 2); k.Tube(PineIron, at + q * V(x, 1.7f, 0), at + q * V(x, 1.74f, 0.12f), 0.012f, 5); float len = i % 3 == 0 ? 1.05f : 0.62f; k.Box(cloth, at + q * V(x, 1.68f - len / 2, 0.1f), V(0.3f, len, 0.05f), yaw + i * 7 % 5 - 2, 0.5f, true, true); k.Box(cloth, at + q * V(x + 0.05f, 1.6f - len / 2, 0.145f), V(0.14f, len * 0.9f, 0.04f), yaw + 6, 0.5f, true, true);
                if (i % 3 == 0) foreach (int e in new[] { -1, 1 }) k.Tube(cloth, at + q * V(x + e * 0.13f, 1.6f, 0.1f), at + q * V(x + e * 0.24f, 1.12f, 0.12f), 0.065f, 7);
                if (i % 2 == 0) foreach (int e in new[] { -1, 1 }) { var foot = at + q * V(x + e * 0.07f, 0, 0.3f); var hide = Pt(new[] { "#4A3222", "#23272B", "#7A5638" }[(i + seed) % 3], 0.35f); k.Cyl(hide, foot, 0.05f, 0.26f, 8); k.Box(hide, foot + q * V(0, 0.045f, 0.08f), V(0.09f, 0.09f, 0.2f), yaw, 0.5f, true, true); }
            }
        }

        IEnumerator SpringsLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var fronts = OpenFronts(r); var pools = new[] { (V(-5776, 0, 5548), 7f), (V(-5782, 0, 5567), 6f), (V(-5774, 0, 5584), 5.4f), (V(-5759, 0, 5594), 4.6f) };
            // From the bathhouse and the car park to every pool.
            foreach (var line in new[] { new[] { V(-5746, 0, 5572), V(-5756, 0, 5569), V(-5765, 0, 5561), V(-5772, 0, 5557.6f) }, new[] { V(-5756, 0, 5569), V(-5764, 0, 5570), V(-5773.8f, 0, 5568.4f) }, new[] { V(-5764, 0, 5570), V(-5767, 0, 5576), V(-5768.5f, 0, 5580) }, new[] { V(-5756, 0, 5569), V(-5756, 0, 5578), V(-5758, 0, 5587) }, new[] { V(-5746, 0, 5554), V(-5752, 0, 5560), V(-5756, 0, 5569) } }) for (var p = StonePath(k, snow, 1.9f, line); p.MoveNext();) yield return null;
            // The warm water runs from pool to pool over a sill of stones.
            var water = Surf.Water("#6FC0C2", 0.5f); foreach (int i in new[] { 0, 1, 2 })
            {
                var (a, ra) = pools[i]; var (b, rb) = pools[i + 1]; var d = (b - a).normalized; Vector3 p = a + d * (ra + 0.5f), q = b - d * (rb + 0.5f); float len = (q - p).magnitude, yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; if (len > 0.5f) { k.Box(water, (p + q) / 2 + V(0, 0.06f, 0), V(0.9f, 0.04f, len + 0.8f), yaw); var side = V(d.z, 0, -d.x); int m = Mathf.CeilToInt(len / 0.7f); for (int j = 0; j <= m; j++) foreach (int e in new[] { -1, 1 }) { float s = 0.24f + (j * 3 + e + 1) % 4 * 0.05f; k.Dome(PineRock, Vector3.Lerp(p, q, j / (float)m) + side * (e * 0.62f), s, s * 0.8f, 8, 3); } }
                yield return null;
            }
            // Bathers with the water at their shoulders, their backs to the stones. A few have their faces to the hills.
            for (int i = 0; i < 4; i++) { var (c, rad) = pools[i]; int many = new[] { 6, 4, 4, 3 }[i]; for (int j = 0; j < many; j++) { float a = j * 360f / many + i * 50 + j % 2 * 14; SeatAt(c + Quaternion.Euler(0, a, 0) * V(0, -0.68f, rad - 1.2f), a + 180 + j * 23 % 30 - 15, Rest.Chair); } }
            // Fires with chairs round them, benches along the paths.
            foreach (var f in new[] { V(-5763, 0, 5552), V(-5748, 0, 5583) }) { FirePit(k, f); Solids.Add(new Rect(f.x - 0.9f, f.z - 0.9f, 1.8f, 1.8f)); for (int i = 0; i < 4; i++) { float a = i * 90 + 45; var c = f + Quaternion.Euler(0, a, 0) * V(0, 0, 3); Adirondack(k, c, a + 180, i % 2 == 0 ? "#B3342B" : "#D9A441", i % 3 == 1); if (i != 1) SeatAt(c, a + 180, Rest.Chair); } yield return null; }
            foreach (var (x, z, yaw) in new[] { (-5766.4f, 5564.8f, 250f), (-5753.6f, 5575, 90), (-5784, 5557.4f, 0), (-5767, 5587.6f, 300) }) { var at = V(x, 0, z); LogBench(k, at, yaw, 2.4f); SeatAt(at + Quaternion.Euler(0, yaw, 0) * V(-0.5f, 0, 0.1f), yaw, Rest.Chair); }
            foreach (var (x, z, yaw, s) in new[] { (-5754.6f, 5557.4f, 60f, 0), (-5766.6f, 5573.6f, 180, 2), (-5753, 5588.6f, 270, 4) }) { fronts.Details.Add(d => RobeRail(d, V(x, 0, z), yaw, s)); var half = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.7f ? V(0.4f, 0, 1.6f) : V(1.6f, 0, 0.4f); if (s != 0) Solids.Add(new Rect(x - half.x, z - half.z, half.x * 2, half.z * 2)); }
            // Lanterns on hooked poles, firewood, the board with the rules, firs that shelter the pools.
            foreach (var (x, z) in new[] { (-5750.6f, 5569.4f), (-5760.4f, 5567.4f), (-5768.6f, 5561.6f), (-5765, 5578), (-5754.4f, 5582) }) { var p = V(x, 0, z); k.Tube(PineIron, p, p + V(0, 2.3f, 0), 0.03f, 6); k.Tube(PineIron, p + V(0, 2.3f, 0), p + V(0.42f, 2.42f, 0), 0.022f, 5); k.Cyl(PineWarm, p + V(0.42f, 2.05f, 0), 0.085f, 0.24f, 8); k.Cyl(PineIron, p + V(0.42f, 2.29f, 0), 0.13f, 0.1f, 8, true, 0.5f, 0.02f); k.Cyl(PineIron, p + V(0.42f, 2.02f, 0), 0.11f, 0.03f, 8); }
            WoodPile(k, snow, V(-5742, 0, 5556.4f), 3.4f, 1.3f, 0.6f, 5); Solids.Add(new Rect(-5743.8f, 5556, 3.6f, 0.9f)); { var b = V(-5749.4f, 0, 5566); foreach (int e in new[] { -1, 1 }) k.Tube(Hewn, b + V(0, -0.1f, e * 1.1f), b + V(0, 2.3f, e * 1.1f), 0.08f, 7); k.Box(Surf.Get("planks", "#8A6A4C"), b + V(0, 1.6f, 0), V(0.08f, 1, 2.5f), 0, 0.5f, true, true); Sign(b + V(0.06f, 1.8f, 0), 90, "SOAK QUIETLY", "#5A3E2B", 2.1f, 0.32f, root); Sign(b + V(0.06f, 1.4f, 0), 90, "104 F  ·  NO GLASS", "#5A3E2B", 2.1f, 0.26f, root); snow.Heap(b + V(0, 2.1f, 0), 0.2f, 0.12f, 1, 0, 8, 3); } yield return null;
            int n = 0; foreach (var (x, z, h) in new[] { (-5788f, 5556f, 11f), (-5791, 5566, 9), (-5786, 5580, 12), (-5781, 5593, 10), (-5768, 5600, 11), (-5751, 5602, 9), (-5766, 5538, 12), (-5786, 5538, 10), (-5736, 5588, 11), (-5735, 5580, 8.5f), (-5761.4f, 5583, 6) }) { Fir(k, k, V(x, -0.2f, z), h, h * 0.27f, n++ * 7 + 3, 9, 0.75f, true); Solids.Add(new Rect(x - 0.4f, z - 0.4f, 0.8f, 0.8f)); yield return null; }
            for (int i = 0; i < 4; i++) { var (c, rad) = pools[i]; for (int j = 0; j < 5; j++) { float a = j * 1.3f + i; Aspen(k, c + V(Mathf.Cos(a) * (rad + 4), 0, Mathf.Sin(a) * (rad + 4) * (c.z > 5590 ? 1 : 0.9f)), 5 + j % 3, j + i * 9); if (Pace.Long) yield return null; } }
            // People on their way from the bathhouse, and two who talk by the fire.
            SeatAt(V(-5752.4f, 0.03f, 5569.8f), 262, Rest.Stand); SeatAt(V(-5751.4f, 0.03f, 5571), 250, Rest.Stand); SeatAt(V(-5756.4f, 0.03f, 5575.4f), 10, Rest.Stand); SeatAt(V(-5766, 0.03f, 5551), 70, Rest.Stand); SeatAt(V(-5749.6f, 0.03f, 5558), 220, Rest.Stand);
            fronts.Details.Add(d => { for (int i = 0; i < 26; i++) { float a = i * 2.39996f, s = 6 + i * 1.05f; var p = V(-5766 + Mathf.Cos(a) * s, 0, 5570 + Mathf.Sin(a) * s); bool ok = r.Contains(new Vector2(p.x, p.z)); foreach (var (c, rad) in pools) ok &= (p - c).magnitude > rad + 1.6f; if (ok) SnowBrush(d, p, 0.6f + i % 4 * 0.15f, i); } });
            snow.Build(root, PineSnow, "Snow"); yield return null; var close = CloseFrontsSteps(fronts, k, new Kit(), "Springs life"); while (close.MoveNext()) yield return null;
        }

        /// The falls' own afternoon: x -5622 is the ice, the deck ends at -5596, the cars stand from -5572 on.
        IEnumerator FallsLifeSteps(Rect r)
        {
            var k = new Kit { Chart = true }; var snow = new SnowPile(); var fronts = OpenFronts(Rect.MinMaxRect(-5628, 6466, -5552, 6536));
            for (var p = StonePath(k, snow, 2.2f, V(-5573, 0, 6508), V(-5582, 0, 6503), V(-5589, 0, 6496), V(-5595, 0, 6494)); p.MoveNext();) yield return null; BuckRail(k, snow, V(-5574, 0, 6512), V(-5586, 0, 6507)); yield return null;
            // The spyglass and the board on the deck, a bench along its side.
            { var b = V(-5602.8f, 0.12f, 6497); k.Cyl(PineIron, b, 0.16f, 0.06f, 12); k.Cyl(PineIron, b, 0.05f, 1.15f, 8); k.Dome(Pt("#5B7F9A", 0.5f), b + V(0, 1.15f, 0), 0.17f, 0.2f, 12, 4); foreach (int e in new[] { -1, 1 }) k.Tube(Pt("#5B7F9A", 0.5f), b + V(0.12f, 1.3f, e * 0.075f), b + V(-0.3f, 1.34f, e * 0.075f), 0.06f, 9, true, 0.075f); Solids.Add(new Rect(b.x - 0.25f, b.z - 0.25f, 0.5f, 0.5f)); }
            LogBench(k, V(-5599.4f, 0.12f, 6499.2f), 180, 2.6f); SeatAt(V(-5600, 0.12f, 6499.1f), 200, Rest.Chair); SeatAt(V(-5598.9f, 0.12f, 6499.1f), 165, Rest.Chair);
            foreach (var (x, z, yaw) in new[] { (-5603f, 6492f, 270f), (-5602.9f, 6491, 285), (-5602.2f, 6497.2f, 268), (-5600, 6490, 300), (-5588, 6497.4f, 262), (-5587, 6498.8f, 250), (-5580, 6504.6f, 80) }) SeatAt(V(x, x < -5596 ? 0.12f : 0.03f, z), yaw, Rest.Stand); yield return null;
            // Tables under the firs, a fire, snowshoes stuck in the snow.
            for (int i = 0; i < 3; i++) { var at = V(-5588 + i * 4.6f, 0.02f, 6484.6f - i % 2 * 3); PicnicTable(k, at, i * 24, i + 3); snow.Heap(at + V(0.3f, 0.75f, 0), 0.34f, 0.1f, 1, 0, 9, 3); Solids.Add(new Rect(at.x - 0.9f, at.z - 0.9f, 1.8f, 1.8f)); yield return null; } { var f = V(-5594, 0, 6480); FirePit(k, f); Solids.Add(new Rect(f.x - 0.9f, f.z - 0.9f, 1.8f, 1.8f)); for (int i = 0; i < 3; i++) { float a = i * 110 + 20; SeatAt(f + Quaternion.Euler(0, a, 0) * V(0, 0, 2.5f), a + 180, Rest.Stand); } }
            fronts.Details.Add(d => { for (int i = 0; i < 4; i++) { var at = V(-5590.4f + i * 0.5f, 0, 6489.6f - i % 2 * 0.3f); var hoop = Pt(i < 2 ? "#D8452E" : "#2F7F86", 0.4f); foreach (int e in new[] { -1, 1 }) { d.Tube(hoop, at + V(e * 0.09f, 0, 0), at + V(e * 0.12f, 0.55f, 0), 0.014f, 5); d.Tube(hoop, at + V(e * 0.12f, 0.55f, 0), at + V(0, 0.74f, 0), 0.014f, 5); } for (int j = 0; j < 4; j++) d.Tube(PineIron, at + V(-0.1f, 0.12f + j * 0.12f, 0), at + V(0.1f, 0.18f + j * 0.12f, 0), 0.007f, 4); } });
            // Two on the ice: helmets, axes, a rope down to the one who holds it.
            { Vector3 foot = V(-5613.4f, 0, 6489.4f); int i = 0; foreach (float y in new[] { 11f, 0 }) { var at = y > 1 ? V(-5617.4f, y, 6489.2f) : foot; var coat = Pt(y > 1 ? "#E2463F" : "#F2C230", 0.25f); var legs = Pt("#23272B", 0.2f); var hat = Pt(y > 1 ? "#F2C230" : "#2D6CDF", 0.5f); foreach (int e in new[] { -1, 1 }) { k.Tube(legs, at + V(0, 0.08f, e * 0.16f), at + V(-0.05f, 0.5f, e * 0.17f), 0.08f, 8, true, 0.08f); k.Tube(legs, at + V(-0.05f, 0.5f, e * 0.17f), at + V(0.1f, 0.9f, e * 0.09f), 0.085f, 8, true, 0.1f); Vector3 sh = at + V(0.02f, 1.4f, e * 0.19f), hand = y > 1 ? at + V(-0.42f, 1.95f - e * 0.2f, e * 0.26f) : at + V(-0.32f, 1.12f, e * 0.12f); k.Tube(coat, sh, hand, 0.065f, 8, true, 0.05f); if (y > 1) { k.Tube(PineIron, hand, hand + V(-0.05f, 0.42f, 0), 0.016f, 5); k.Tube(PineIron, hand + V(0.05f, 0.42f, 0), hand + V(-0.32f, 0.36f, 0), 0.014f, 5); } } k.Tube(coat, at + V(0.08f, 0.88f, 0), at + V(0, 1.46f, 0), 0.17f, 11, true, 0.15f); k.Dome(Pt("#D9A586", 0.2f), at + V(-0.03f, 1.6f, 0), 0.1f, 0.12f, 11, 4); k.Dome(hat, at + V(-0.02f, 1.64f, 0), 0.13f, 0.13f, 12, 4); i++; } k.Tube(Pt("#D8457A", 0.3f), V(-5617.2f, 12, 6489.2f), foot + V(-0.3f, 1.1f, 0), 0.012f, 5); }
            yield return null; int n = 0; foreach (var (x, z, h) in new[] { (-5606f, 6476f, 12f), (-5600, 6472, 10), (-5583, 6476, 11), (-5576, 6484, 9), (-5607, 6512, 12), (-5599, 6516, 10), (-5590, 6514, 9), (-5580, 6520, 12), (-5578, 6530, 10), (-5574, 6474, 10) }) { Fir(k, k, V(x, -0.2f, z), h, h * 0.27f, n++ * 5 + 2, 9, 0.75f, true); Solids.Add(new Rect(x - 0.4f, z - 0.4f, 0.8f, 0.8f)); yield return null; }
            string[] kind = { "bl-suv", "bl-hauler", "bl-wagon", "bl-suv" }; for (int i = 0; i < 4; i++) { var at = V(-5555, 0.04f, 6505.4f + i * 5.6f); if (West.StreetAt(at.x, at.z, 2.6f)) continue; ParkedCars.Put(kind[i], at, 90, new[] { "#2F4A3C", "#B9BEC4", "#8E1F24", "#E9E8E4" }[i]); Solids.Add(new Rect(at.x - 2.4f, at.z - 0.95f, 4.8f, 1.9f)); }
            fronts.Details.Add(d => { for (int i = 0; i < 18; i++) { var p = V(-5604 + i * 13 % 30, 0, i % 2 == 0 ? 6470 + i * 5 % 14 : 6508 + i * 7 % 22); SnowBrush(d, p, 0.6f + i % 4 * 0.15f, i + 40); } });
            snow.Build(root, PineSnow, "Snow"); yield return null; var close = CloseFrontsSteps(fronts, k, new Kit(), "Falls life"); while (close.MoveNext()) yield return null;
        }
    }
}
