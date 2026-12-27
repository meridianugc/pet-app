using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Level 8, the Nest: a hot cave at the very bottom, dug by nobody. Pools that glow, a hall with a king in it on a throne
    /// of lost suitcases, a nursery full of eggs under heaters borrowed from the terminal, a village of clay, and the hoard
    /// where everything that never came round on the carousel ended up. The rock itself is worked out in Cave.cs.
    public partial class Workplace
    {
        public const float NestW = 88, NestD = 76;
        public Cave Rock8 { get; private set; }
        public static readonly Vector3 ThroneAt = new Vector3(44, 0, 57.2f), SplashAt = new Vector3(15.5f, 0, 24);
        /// What the king has: his crown back, lettuce in the kitchen, how many eggs have hatched, and whether his egg is still there.
        public static bool CrownGone; public GameObject LostCrown { get; private set; }
        public static bool KingCrowned, KingLettuce, GoldEggGone; public static int Hatched;
        Material pool8; readonly List<(Light l, float power)> flicker8 = new List<(Light, float)>();
        public readonly List<Avatar> Scaly = new List<Avatar>(); public Transform GoldEgg { get; private set; } public Vector3 HoleAt { get; private set; }
        readonly List<Transform> geckos = new List<Transform>(); readonly List<(Vector3 at, float r)> runs8 = new List<(Vector3, float)>();

        static Material Stone8 => Surf.Get("stucco", "#7C5B45", 0.45f, false, 2.4f, 0.5f);
        static Material Roof8 => Surf.Get("stucco", "#6A4C3B", 0.4f, false, 2.4f, 0.5f);
        static Material Sand8 => Surf.Get("dirt", "#7E5E46", 1.7f, false, 0.9f, 0.35f);

        IEnumerator NestSteps()
        {
            entryAt = P(14, 0, 61.5f); centerAt = P(44, 0, 42); Motion = root.gameObject.AddComponent<HallMoves>(); Motion.Set(this); Works = root.gameObject.AddComponent<UnderMoves>(); Works.Set(this);
            var picture = Resources.LoadAsync<Texture2D>("PocketPet/UnderPhotos/level8");
            var c = Rock8 = new Cave(NestW, NestD, O); NestPlan(c); var work = c.Work(); while (work.MoveNext()) yield return null;
            for (int x = 0; x < (int)NestW; x++) { for (int z = 0; z < (int)NestD; z++) if (!c.Dry(x + 0.5f, z + 0.5f) || z >= 66) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f))); if (x % 11 == 10) yield return null; }
            var parts = new[] { NestRock(c), NestLift(), NestDrips(c), NestGrowths(c), Throne8(), Nursery8(), Village8(), Hoard8(), NestPools(c), NestPeople() };
            foreach (var p in parts) { while (p.MoveNext()) yield return null; yield return null; }
            for (int i = 0; i < 40 && !picture.isDone; i++) yield return null;
            HidePhoto(8, ThroneAt + V(0.9f, 1.35f, 1.62f), 0, ThroneAt + V(0.9f, 0, 3.1f), 180);
        }

        static void NestPlan(Cave c)
        {
            c.Tunnel(14, 66, 14, 57, 5, 6); c.Tunnel(14, 54, 28, 43, 3.3f, 4.2f);                                        // in from the elevator
            c.Hollow(44, 42, 17, 15); c.Hollow(44, 54, 11, 10); c.Pillar(36, 35.5f, 1.3f); c.Pillar(53, 34.5f, 1.5f);      // the king's hall
            c.Hollow(18, 24, 11, 9); c.Hollow(12, 33, 7, 6); c.Pillar(18.5f, 32.5f, 0.9f); c.Tunnel(24, 26, 33, 34, 3, 3.8f); c.Tunnel(14, 52, 12.5f, 36, 2.8f, 3.6f);     // the pools
            c.Hollow(74, 44, 10, 7.5f); c.Hollow(72, 54, 7, 6); c.Tunnel(58, 42, 68, 43, 3, 3.8f);                                // the eggs
            c.Hollow(46, 15, 8, 7); c.Tunnel(44, 28, 46, 19, 3, 3.8f); c.Hollow(34.3f, 13, 3.4f, 3); c.Hollow(42, 4, 3, 3); c.Hollow(51, 4, 3, 3); c.Tunnel(42, 4, 42, 10, 1.9f, 3); c.Tunnel(51, 4, 51, 10, 1.9f, 3); c.Tunnel(34, 13, 41, 13, 1.9f, 3); c.Hollow(60.5f, 15, 5, 5); c.Tunnel(53, 15, 58, 15, 2.6f, 3.6f);     // the village
            c.Hollow(75, 20, 9, 8); c.Tunnel(63, 16, 69, 19, 2.6f, 3.6f); c.Tunnel(74, 28, 74, 37, 2.7f, 3.6f);                       // the hoard
            c.Pool(18, 24, 18, 24, 5.4f); c.Pool(11, 33.5f, 13, 32, 2.6f); c.Pool(33.5f, 48, 35, 51, 2.0f); c.Pool(54.5f, 48, 53, 51, 2.0f); c.Pool(78, 50, 79, 49, 2.0f); c.Pool(46, 15.5f, 46, 15.5f, 1.2f);
        }

        Vector2Int roomAt = new Vector2Int(-1, -1); Rect roomIs;
        /// The open space round you, for the camera: worked out again each half meter.
        Rect NestRoom(float x, float z)
        {
            var at = new Vector2Int(Mathf.FloorToInt(x * 2), Mathf.FloorToInt(z * 2)); if (at != roomAt) { roomAt = at; roomIs = Rock8 != null && z < 65 ? Rock8.Room((at.x + 0.5f) / 2, (at.y + 0.5f) / 2) : Rect.MinMaxRect(x - 1, z - 1, x + 1, z + 1); if (z > 61) roomIs.yMax = Mathf.Max(roomIs.yMin + 0.5f, Mathf.Min(roomIs.yMax, z > 65 ? 68.2f : 65.9f)); }
            return Rect.MinMaxRect(O.x + roomIs.xMin, O.z + roomIs.yMin, O.x + roomIs.xMax, O.z + roomIs.yMax);
        }

        // ---------- The slide down ----------

        /// A smooth wet tube in the rock, lit by what grows in it. Only the rock moves; it runs along the belt's tunnel.
        IEnumerator RockSlideSteps()
        {
            entryAt = P(4, 0, 40); const float every = 8, half = 40; var tilt = new GameObject("Chute").transform; tilt.SetParent(root, false); tilt.position = P(4, 0.55f, 40); var rock = Surf.Get("stucco", "#6B4C3C", 0.6f, false, 2.4f, 1.4f); var wet = Shapes.Mat(Shapes.Hex("#2E2A26"), 0.93f); var run = Shapes.Glow(Shapes.Hex("#37BBA8"));
            var k = new Kit(); const int rows = 33, round = 20; var g = new Vector3[rows, round + 1]; var n = new Vector3[rows, round + 1]; var u = new Vector2[rows, round + 1];
            // One stretch that joins up with itself, laid end to end.
            Vector3 Wall(float t, int j) { float a = -Mathf.PI / 2 - j % round * Mathf.PI * 2 / round, w = t * Mathf.PI * 2; float r = 1.22f + 0.13f * Mathf.Sin(w + a * 2) + 0.09f * Mathf.Sin(w * 2 - a * 3) + 0.06f * Mathf.Sin(w * 3 + a * 5); float s = Mathf.Sin(a); return V(Mathf.Cos(a) * r, 0.72f + (s < 0 ? s * 0.8f : s * r * 0.92f), t * every); }
            for (int i = 0; i < rows; i++) for (int j = 0; j <= round; j++) { float t = i / (rows - 1f); g[i, j] = Wall(t, j); var a = Wall(t, j + 1) - Wall(t, j + round - 1); var b = Wall(t + 0.01f, j) - Wall(t - 0.01f, j); n[i, j] = Vector3.Cross(b, a).normalized; if (Vector3.Dot(n[i, j], g[i, j] - V(0, 0.72f, t * every)) > 0) n[i, j] = -n[i, j]; u[i, j] = new Vector2(t * every, j * 0.38f) * 0.5f; } yield return null;
            for (float z0 = -half - every; z0 < half; z0 += every)
            {
                var h = new Vector3[rows, round + 1]; for (int i = 0; i < rows; i++) for (int j = 0; j <= round; j++) h[i, j] = g[i, j] + V(0, 0, z0); k.Skin(rock, h, n, u, 0, rows - 1, 0, round);
                for (int i = 0; i < 16; i++) { float t = i / 16f, x = Mathf.Sin(t * Mathf.PI * 2) * 0.16f, x2 = Mathf.Sin((i + 1) / 16f * Mathf.PI * 2) * 0.16f; float za = z0 + t * every, zb = z0 + (i + 1) / 16f * every; k.Quad(wet, V(x - 0.42f, -0.015f, za), V(x2 - 0.42f, -0.015f, zb), V(x2 + 0.42f, -0.015f, zb), V(x + 0.42f, -0.015f, za), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); foreach (var s in new[] { -0.2f, 0.12f }) k.Quad(run, V(x + s, -0.005f, za), V(x2 + s, -0.005f, zb), V(x2 + s + 0.05f, -0.005f, zb), V(x + s + 0.05f, -0.005f, za), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
                Crystals(k, V(1.12f, 0.9f, z0 + 2.1f), V(-1, 0.4f, 0), 5, 0.5f, "#B45BE8", 3); Crystals(k, V(-1.05f, 1.35f, z0 + 5.6f), V(1, -0.3f, 0), 4, 0.45f, "#38C8B0", 4); Toadstools(k, V(-1.0f, 0.3f, z0 + 1.2f), 4, 0.24f, "#7BE07A", 5); Toadstools(k, V(1.0f, 0.3f, z0 + 6.6f), 4, 0.22f, "#FFB45A", 6); Lizard(k, run, V(-1.02f, 1.0f, z0 + 3.6f), Quaternion.Euler(0, 270, 0) * Quaternion.Euler(0, 0, 90), 0.5f); yield return null;
            }
            var go = k.Build(tilt, "Tunnel", false); go.transform.localPosition = Vector3.zero; ShaftBand = go.transform; BandEvery = every; bandHome = Vector3.zero; bandDir = Vector3.back; ChuteTilt = tilt; yield return null;
            k = new Kit(); foreach (int s in new[] { -1, 1 }) k.Box(Shapes.Mat(Shapes.Hex("#0C0807"), 0.05f), V(0, 0.7f, s * (half - 1)), V(3, 3, 0.05f), 0, 0.5f); k.Build(tilt, "Dark ends", false).transform.localPosition = Vector3.zero; UnderLamp(4, 1.5f, 38.5f, "#8FF0D8", 6, 2.4f); UnderLamp(4, 1.7f, 44, "#D8A0FF", 7, 2.2f);
        }

        IEnumerator NestRock(Cave c)
        {
            foreach (var (name, make) in new (string, System.Func<Kit, IEnumerator>)[] { ("Floor", k => c.Ground(k, Sand8)), ("Walls", k => c.Walls(k, Stone8)), ("Roof", k => c.Ceiling(k, Roof8)) })
            {
                var k = new Kit(); var m = make(k); while (m.MoveNext()) yield return null; var b = Built(k, "Cave " + name); while (b.MoveNext()) yield return null;
            }
            var paint = CaveWater.Paint(); while (paint.MoveNext()) yield return null; pool8 = CaveWater.Water; var w = new Kit(); c.Water(w, pool8); w.Build(root, "Glowing water", false);
        }

        // ---------- Bits of cave ----------

        /// A cluster of six-sided crystals leaning out from a spot, lit from inside: each side is its own shade.
        static void Crystals(Kit k, Vector3 at, Vector3 lean, int n, float size, string hex, int seed)
        {
            var rng = new System.Random(seed); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var c = Shapes.Hex(hex); var tones = new Material[4]; for (int i = 0; i < 4; i++) tones[i] = Shapes.Glow(Color.Lerp(c * (0.30f + i * 0.17f), Color.white, i == 3 ? 0.18f : 0) + new Color(0, 0, 0, 1));
            for (int q = 0; q < n; q++)
            {
                var up = (lean + new Vector3(R(-0.7f, 0.7f), R(0, 0.5f), R(-0.7f, 0.7f))).normalized; float len = size * (q == 0 ? 1 : R(0.35f, 0.8f)), r = len * R(0.12f, 0.17f); var foot = at + new Vector3(R(-1, 1), 0, R(-1, 1)) * size * 0.3f - up * 0.1f; var x = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(up, x);
                Vector3 D(int i) { float a = i * Mathf.PI / 3 + q; return x * Mathf.Cos(a) + y * Mathf.Sin(a); }
                for (int i = 0; i < 6; i++) { var m = tones[(i * 5 + q) % 4]; Vector3 a = foot + D(i) * r * 0.8f, b = foot + D(i + 1) * r * 0.8f, d = foot + up * len * 0.78f + D(i) * r, e = foot + up * len * 0.78f + D(i + 1) * r; k.Quad(m, a, d, e, b, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Tri(tones[(i * 5 + q + 1) % 4], d, foot + up * len, e, Vector2.zero, Vector2.up, Vector2.one); k.Quad(m, b, e, d, a, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }
        }

        static void Toadstools(Kit k, Vector3 at, int n, float size, string hex, int seed)
        {
            var rng = new System.Random(seed); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var stem = Shapes.Mat(Shapes.Hex("#CDBFA6"), 0.3f); var cap = Shapes.Glow(Shapes.Hex(hex)); var under = Shapes.Glow(Shapes.Hex(hex) * 0.55f + new Color(0, 0, 0, 1)); var dot = Shapes.Glow(Color.Lerp(Shapes.Hex(hex), Color.white, 0.6f));
            for (int i = 0; i < n; i++)
            {
                float s = size * R(0.4f, 1), h = s * R(0.7f, 1.3f), r = s * R(0.32f, 0.5f); var f = at + new Vector3(R(-1, 1), 0, R(-1, 1)) * size * 0.8f; var top = f + new Vector3(R(-0.12f, 0.12f) * s, h, R(-0.12f, 0.12f) * s);
                k.Tube(stem, f - Vector3.up * 0.1f, top, r * 0.24f, 8, false, r * 0.17f); k.Dome(cap, top - Vector3.up * r * 0.2f, r, r * 0.75f, 14, 5); k.Cyl(under, top - Vector3.up * r * 0.2f, r, 0.002f, 14, false, 0.5f, r * 0.2f); for (int j = 0; j < 14; j++) { float a = j * Mathf.PI / 7, b = a + Mathf.PI / 7; var o = top - Vector3.up * r * 0.2f; k.Tri(under, o, o + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, o + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r, Vector2.zero, Vector2.up, Vector2.one); }
                for (int j = 0; j < 5; j++) { float a = j * 1.257f + i, b = 0.75f; k.Dome(dot, top + new Vector3(Mathf.Cos(a) * Mathf.Cos(b) * r, Mathf.Sin(b) * r * 0.75f - r * 0.2f, Mathf.Sin(a) * Mathf.Cos(b) * r), r * 0.09f, r * 0.05f, 6, 2); }
            }
        }

        /// An egg standing on foot, r wide and about one and a half times as tall.
        static void Egg(Kit k, Material m, Vector3 foot, float r, Quaternion lean, Material spot = null, int seed = 0)
        {
            const int n = 14, h = 9; var g = new Vector3[n + 1, h + 1]; Vector3 On(float a, float t) { float s = Mathf.Sin(t * Mathf.PI), w = r * s * (1 + 0.22f * Mathf.Cos(t * Mathf.PI)); return foot + lean * new Vector3(Mathf.Cos(a) * w, r * 1.35f * (1 - Mathf.Cos(t * Mathf.PI)), Mathf.Sin(a) * w); }
            for (int i = 0; i <= n; i++) for (int j = 0; j <= h; j++) g[i, j] = On(i * Mathf.PI * 2 / n, j / (float)h); k.Sheet(g, (_, __) => m);
            if (spot == null) return; var rng = new System.Random(seed);
            for (int i = 0; i < 9; i++) { float a = (float)rng.NextDouble() * 6.283f, t = 0.2f + (float)rng.NextDouble() * 0.6f, s = 0.05f + (float)rng.NextDouble() * 0.06f; var c = On(a, t); var o = (c - foot - lean * Vector3.up * r * 1.35f).normalized; k.Quad(spot, On(a - s, t + s * 0.4f) + o * 0.004f, On(a - s, t + s * 0.4f + 0.05f) + o * 0.004f, On(a + s, t + s * 0.4f + 0.05f) + o * 0.004f, On(a + s, t + s * 0.4f) + o * 0.004f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
        }

        /// An iron bowl of coals on three legs, with a flame that moves.
        void Brazier(Kit k, float x, float z, float size = 1, float power = 5, float y = 0)
        {
            var iron = Shapes.Mat(Shapes.Hex("#2B2522"), 0.45f); var coal = Shapes.Glow(Shapes.Hex("#E8541E")); var dark = Shapes.Mat(Shapes.Hex("#1A1512"), 0.1f); var at = P(x, y, z); float h = 0.95f * size;
            for (int i = 0; i < 3; i++) { var d = Quaternion.Euler(0, i * 120 + 30, 0) * Vector3.forward; k.Tube(iron, at + d * 0.34f * size, at + d * 0.2f * size + Vector3.up * h, 0.025f * size, 6); }
            k.Cyl(iron, at + Vector3.up * h, 0.2f * size, 0.24f * size, 22, false, 0.5f, 0.41f * size); k.Ring(iron, at + Vector3.up * (h + 0.17f * size), 0.385f * size, 0.08f * size, 22, 0, 360, true); k.Ring(iron, at + Vector3.up * (h + 0.21f * size), 0.41f * size, 0.04f * size, 18); k.Disc(coal, at + Vector3.up * (h + 0.17f * size), 0.37f * size, 18);
            for (int i = 0; i < 9; i++) { var d = Quaternion.Euler(0, i * 77, 0) * Vector3.forward * (0.08f + i % 3 * 0.1f) * size; Rock(k, i % 3 == 0 ? coal : dark, at + d + Vector3.up * (h + 0.2f * size), 0.07f * size, i + 3); }
            Flame8(at + Vector3.up * (h + 0.18f * size), size); Grid.Block(HouseGrid.ToCell(at)); var l = UnderLamp(x, y + h + 0.95f * size, z, "#FF9A4A", 11 * size, power * size); flicker8.Add((l, power * size));
        }

        /// Where fires burn, and how big. Life lights them once the level is up.
        public readonly List<(Vector3 at, float size)> Fires8 = new List<(Vector3, float)>();
        void Flame8(Vector3 at, float size) => Fires8.Add((at, size));

        // ---------- The elevator ----------

        IEnumerator NestLift()
        {
            var k = new Kit(); LevelLift(k, 14, 66, "8", "#1E6B4A"); var stone = Surf.Get("ashlar", "#8A6A50", 0.8f); var pale = Surf.Get("ashlar", "#A98A68", 1); var glow = Shapes.Glow(Shapes.Hex("#35C98C")); var ember = Shapes.Glow(Shapes.Hex("#FF8A3C"));
            // A wall somebody cut and fitted across the end of the cave, round a door that has no business here.
            k.Box(stone, P(8.0f, 4, 66.2f), V(7.6f, 8.2f, 0.4f), 0, 0.5f, true, true); k.Box(stone, P(20.0f, 4, 66.2f), V(7.6f, 8.2f, 0.4f), 0, 0.5f, true, true); k.Box(stone, P(14, 5.5f, 66.2f), V(4.4f, 5.2f, 0.4f), 0, 0.5f, true, true);
            foreach (int s in new[] { -1, 1 })
            {
                k.Cyl(pale, P(14 + s * 3.2f, 0, 65.7f), 0.42f, 0.35f, 16); k.Cyl(pale, P(14 + s * 3.2f, 0.35f, 65.7f), 0.31f, 3.1f, 16, false, 0.5f, 0.27f); k.Cyl(pale, P(14 + s * 3.2f, 3.45f, 65.7f), 0.28f, 0.35f, 16, true, 0.5f, 0.45f); Grid.Block(HouseGrid.ToCell(P(14 + s * 3.2f, 0, 65.7f)));
                Lizard(k, glow, P(14 + s * 3.2f, 1.9f, 65.38f), Quaternion.identity, 0.7f);
            }
            k.Box(pale, P(14, 4.0f, 65.75f), V(7.6f, 0.45f, 0.7f), 0, 0.5f, true, true); k.Box(pale, P(14, 4.3f, 65.8f), V(8.2f, 0.18f, 0.9f), 0, 0.5f, true, true); for (int i = 0; i < 15; i++) k.Tri(i % 2 == 0 ? ember : glow, P(10.6f + i * 0.486f - 0.12f, 3.9f, 65.39f), P(10.6f + i * 0.486f, 4.14f, 65.39f), P(10.6f + i * 0.486f + 0.12f, 3.9f, 65.39f), Vector2.zero, Vector2.up, Vector2.right);
            Lizard(k, glow, P(14, 5.7f, 65.96f), Quaternion.Euler(0, 0, 90), 2.6f);
            // A suitcase lane marker: they have seen how the airport does things.
            Brazier(k, 10.6f, 63.5f, 1, 5); Brazier(k, 17.4f, 63.5f, 1, 5); var b = Built(k, "Way in"); while (b.MoveNext()) yield return null;
            Sign(P(14, 3.35f, 65.93f), 180, "WIPE YOUR FEET. AND YOUR TAIL.", "#5A3A26", 4.2f, 0.34f);
        }

        // ---------- What grows and hangs ----------

        IEnumerator NestDrips(Cave c)
        {
            var rng = new System.Random(8); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var k = new Kit(); var stone = Roof8; var low = Stone8; int n = 0;
            for (int i = 0; i < 2600 && n < 330; i++)
            {
                float x = R(3, NestW - 3), z = R(3, 63); float d = c.Depth(x, z); if (d < 0.5f || Mathf.Abs(x - ThroneAt.x) < 2.5f && Mathf.Abs(z - ThroneAt.z) < 3) continue; float roof = c.Roof(x, z), most = roof - 2.75f; if (most < 0.5f) continue;
                float len = Mathf.Min(most, R(0.4f, 1) * R(0.5f, 3.4f)), r = len * R(0.10f, 0.17f) + 0.05f; int parts = 3; var from = O + V(x, roof + 0.25f, z); float lx = R(-0.05f, 0.05f), lz = R(-0.05f, 0.05f);
                for (int j = 0; j < parts; j++) { float a = j / (float)parts, b = (j + 1) / (float)parts, ra = r * Mathf.Pow(1 - a, 0.8f), rb = j == parts - 1 ? 0.012f : r * Mathf.Pow(1 - b, 0.8f); k.Tube(stone, from + V(lx * a, -a * (len + 0.25f), lz * a), from + V(lx * b, -b * (len + 0.25f), lz * b), ra, 8, false, rb); }
                // Now and then its twin has been growing up to meet it.
                if (d < 1.0f || !c.Dry(x, z)) { float up = len * R(0.3f, 0.6f); if (d < 0.9f && c.Wet(x, z) < 0) k.Cyl(low, O + V(x, c.Floor(x, z) - 0.05f, z), r * 1.1f, up, 9, false, 0.5f, 0.03f); }
                n++; if (n % 14 == 13) yield return null;
            }
            var bs = Built(k, "Dripstone"); while (bs.MoveNext()) yield return null;
        }

        /// The spot on the rock at that height, going in from where the wall stands on the floor.
        static Vector3 OnWall(Cave c, Vector3 at, Vector3 inward) { for (int i = 0; i < 80; i++) { if (c.Depth(at.x, at.z) > 0 && c.Roof(at.x, at.z) >= at.y) break; at += inward * 0.1f; } return at; }

        IEnumerator NestGrowths(Cave c)
        {
            var rng = new System.Random(88); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var k = new Kit(); var rock = Stone8; int n = 0; string[] hues = { "#B45BE8", "#38C8B0", "#FF9A3C" };
            // Along the foot of the rock, where nobody walks: boulders, crystals and glowing toadstools.
            for (int i = 0; i < 4000 && n < 290; i++)
            {
                float x = R(3, NestW - 3), z = R(2, 62.5f), d = c.Depth(x, z); if (d < 0.05f || d > 0.62f || c.Wet(x, z) > 0) continue; if (z < 9 && x > 37 && x < 56 || z > 9 && z < 17 && x < 39.5f && x > 36.5f) continue; var at = O + V(x, c.Floor(x, z), z); var inward = c.Inward(x, z); n++;
                float pick = R(0, 1); bool wild = x < 32 && z < 42 || x > 62 && z < 32;
                if (pick < 0.5f) { Rock(k, rock, at, R(0.18f, 0.55f), n); if (pick < 0.3f) Rock(k, rock, at + inward * 0.1f + V(R(-0.4f, 0.4f), 0, R(-0.4f, 0.4f)), R(0.1f, 0.25f), n + 1); }
                else if (pick < (wild ? 0.75f : 0.62f)) Crystals(k, at, inward + Vector3.up * 0.8f, 3 + n % 4, R(0.5f, 1.3f), hues[x > 62 && z < 32 ? 2 : n % 2 == 0 ? 0 : 1], n);
                else Toadstools(k, at, 3 + n % 4, R(0.25f, 0.6f), z < 34 && x < 32 ? "#4FE3C0" : n % 3 == 0 ? "#FFB45A" : "#7BE07A", n);
                if (n % 9 == 8) yield return null;
            }
            // High up on the walls too, and a crown of them round the big pillars.
            foreach (var (x, z, h) in new[] { (28.8f, 40f, 5f), (31f, 33f, 6f), (57.5f, 47f, 6f), (59f, 38f, 5f), (50f, 27.5f, 6f), (39f, 26.8f, 5f), (8.4f, 21f, 4.5f), (24f, 16f, 5f), (83f, 23f, 4.5f), (67.5f, 24.5f, 4f), (82f, 41f, 4f), (9.6f, 57f, 3.4f), (18.6f, 47.6f, 2.8f), (10.5f, 43f, 2.6f), (62f, 45.4f, 2.8f), (47.5f, 23.5f, 2.8f), (76.4f, 32f, 2.8f) }) { var d = c.Inward(x, z); var at = OnWall(c, V(x, h, z), d); Crystals(k, O + at - d * 0.15f, d + Vector3.down * 0.35f, 6, 1.7f, hues[(int)(x + z) % 2], (int)(x * 7 + z)); UnderLamp(at.x + d.x * 1.2f, h - 0.7f, at.z + d.z * 1.2f, (int)(x + z) % 2 == 0 ? "#C98CFF" : "#6FEAD6", 9, 5); yield return null; }
            // Shore stones round every pool.
            for (int i = 0; i < 14000 && n < 640; i++) { float x = R(4, 84), z = R(10, 56), w = c.Wet(x, z); if (w < -0.3f || w > 0.02f || c.Depth(x, z) < 0.3f || Mathf.Abs(x - 46) < 3 && Mathf.Abs(z - 15.5f) < 3) continue; Rock(k, rock, O + V(x, -0.03f, z), R(0.08f, 0.24f), n); n++; if (n % 16 == 15) yield return null; }
            // The hall's floor has split, and it's hot down there.
            var hot = Shapes.Glow(Shapes.Hex("#FF6A1F")); var core = Shapes.Glow(Shapes.Hex("#FFD27A")); var char_ = Shapes.Mat(Shapes.Hex("#3A2920"), 0.1f);
            foreach (var (x0, z0, yaw, len) in new[] { (38f, 31f, 20f, 9f), (52f, 42f, 70f, 7f), (33f, 41f, 100f, 6f), (47f, 48f, 160f, 5f), (56f, 37f, 200f, 5f), (70f, 47f, 30f, 6f), (20f, 47.5f, 130f, 5f), (72f, 23f, 80f, 6f) })
            {
                float a = yaw; var p = V(x0, 0, z0); float w = 0.16f;
                for (float s = 0; s < len; s += 0.5f) { a += R(-32, 32); var dir = Quaternion.Euler(0, a, 0) * Vector3.forward; var q = p + dir * 0.5f; float w2 = s + 0.5f >= len ? 0 : 0.05f + R(0, 0.13f); if (!c.Dry(q.x, q.z)) break; var side = Way.Right(dir); void Strip(Material m, float y, float f) { Vector3 u = O + p + Vector3.up * y, v = O + q + Vector3.up * y; k.Quad(m, u - side * w * f, v - side * w2 * f, v + side * w2 * f, u + side * w * f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } Strip(char_, 0.004f, 1.9f); Strip(hot, 0.009f, 1); Strip(core, 0.014f, 0.45f); p = q; w = w2; }
                yield return null;
            }
            var b = Built(k, "Growths"); while (b.MoveNext()) yield return null;
        }

        // ---------- The throne ----------

        IEnumerator Throne8()
        {
            var k = new Kit(); var stone = Surf.Get("slabs", "#9A7A5C", 0.9f); var edge = Surf.Get("ashlar", "#B08E68", 1); var gold = Shapes.Mat(Shapes.Hex("#D9A93A"), 0.88f); var red = Surf.Get("carpet", "#8E1F2A", 1); var trim = Shapes.Mat(Shapes.Hex("#C9A04A"), 0.6f); var t = ThroneAt; Vector3 A(float x, float y, float z) => O + t + V(x, y, z);
            // Three round steps up, a carpet that began life on an airbridge, and a ring of lizards in gold.
            for (int i = 0; i < 3; i++) { float r = 3.3f - i * 0.5f; k.Cyl(edge, A(0, i * 0.15f, 0), r, 0.15f, 40, false); k.Disc(stone, A(0, (i + 1) * 0.15f, 0), r, 40); k.Ring(gold, A(0, (i + 1) * 0.15f - 0.035f, 0), r + 0.006f, 0.02f, 40); }
            for (float z = -13; z < -3.3f; z += 1.0f) { k.Box(red, A(0, 0.012f, z + 0.5f), V(1.9f, 0.012f, 1.0f), 0, 0.5f); foreach (int s in new[] { -1, 1 }) k.Box(trim, A(s * 0.88f, 0.02f, z + 0.5f), V(0.06f, 0.006f, 1.0f), 0, 0.5f); } for (int i = 0; i < 3; i++) { float z = -3.3f + i * 0.5f; k.Box(red, A(0, 0.15f * (i + 1) + 0.006f, z + 0.25f + (i == 2 ? 0.3f : 0)), V(1.9f, 0.012f, i == 2 ? 1.1f : 0.5f), 0, 0.5f); k.Box(red, A(0, 0.15f * i + 0.08f, z - 0.006f), V(1.9f, 0.15f, 0.012f), 0, 0.5f); }
            yield return null;
            // The seat: other people's suitcases, stacked by somebody with a good eye.
            float y0 = 0.45f; for (int i = 0; i < 2; i++) for (int s = -1; s <= 1; s += 2) Luggage.Lay(k, Luggage.Kind.Shell, i * 3 + s + 2, A(s * 0.26f, y0 + i * 0.25f - 0.01f, 0.05f), 90 * i);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) Luggage.Lay(k, i == 1 ? Luggage.Kind.Soft : Luggage.Kind.Shell, i * 2 + s + 3, A(s * 0.86f, y0 + i * 0.25f, 0.05f), i * 7 - 6); k.Dome(gold, A(s * 0.86f, y0 + 0.8f, -0.24f), 0.09f, 0.12f, 14, 5); k.Box(red, A(s * 0.86f, y0 + 0.79f, 0.08f), V(0.3f, 0.06f, 0.5f), 0, 0.5f); }
            k.Box(red, A(0, y0 + 0.53f, 0.02f), V(0.92f, 0.09f, 0.62f), 0, 0.5f); yield return null;
            // The back fans out like a tail: a row of them standing, a taller row behind, skis and golf clubs for spines.
            for (int i = -2; i <= 2; i++) Luggage.Add(k, i % 2 == 0 ? Luggage.Kind.Shell : Luggage.Kind.Soft, i + 9, A(i * 0.34f, y0 + 0.5f - Mathf.Abs(i) * 0.05f, 0.55f), Quaternion.Euler(-6, 0, -i * 12), i == 0); yield return null;
            for (int i = -3; i <= 3; i++) Luggage.Add(k, Luggage.Kind.Shell, i * 2 + 14, A(i * 0.42f, y0 + 0.95f - Mathf.Abs(i) * 0.13f, 0.86f), Quaternion.Euler(-4, 0, -i * 15)); for (int i = 0; i < 4; i++) Luggage.Add(k, Luggage.Kind.Shell, i * 5 + 1, A(-0.75f + i * 0.5f, y0, 0.86f), Quaternion.Euler(0, i * 9 - 12, 0)); yield return null;
            for (int i = -4; i <= 4; i++) { var r = Quaternion.Euler(-4, 0, -i * 13.5f); var a = A(i * 0.2f, y0 + 1.1f, 1.06f); if (i % 2 == 0) { k.Box(gold, a + r * V(0, 0.85f, 0), V(0.09f, 1.7f, 0.02f), r, Vector2.one, true, true); k.Tri(gold, a + r * V(-0.045f, 1.7f, 0), a + r * V(0, 1.95f, -0.05f), a + r * V(0.045f, 1.7f, 0), Vector2.zero, Vector2.up, Vector2.one); k.Tri(gold, a + r * V(0.045f, 1.7f, 0), a + r * V(0, 1.95f, -0.05f), a + r * V(-0.045f, 1.7f, 0), Vector2.zero, Vector2.up, Vector2.one); } else { k.Tube(trim, a, a + r * V(0, 1.45f, 0), 0.012f, 6); k.Box(gold, a + r * V(0.04f, 1.48f, 0), V(0.14f, 0.07f, 0.04f), r * Quaternion.Euler(0, 0, 20), Vector2.one, true, true); } }
            for (int i = 0; i < 26; i++) { float a = i * 2.399f, d = 1.3f + i % 5 * 0.27f; if (Mathf.Abs(Mathf.Sin(a)) > 0.6f && Mathf.Cos(a - Mathf.PI) > 0) continue; k.Cyl(gold, A(Mathf.Cos(a) * d, y0, Mathf.Sin(a) * d * 0.9f), 0.05f, 0.012f + i % 4 * 0.012f, 12); }
            yield return null;
            foreach (int s in new[] { -1, 1 }) { Brazier(k, t.x + s * 2.55f, t.z - 2.4f, 1.15f, 6); Crystals(k, A(s * 2.7f, 0.3f, 1.4f), V(s * 0.4f, 1, 0.2f), 6, 1.5f, "#38C8B0", 40 + s); }
            BlockArea(t.x - 2, t.z - 1, t.x + 2, t.z + 2); Lizard(k, gold, A(0, 0.16f, -5.2f) - V(0, 0.13f, 0), Quaternion.Euler(90, 180, 0), 1.6f);
            // Rolls of departures over the hall: a board that only knows one flight.
            var b = Built(k, "Throne"); while (b.MoveNext()) yield return null; var g = BoxAt("The king", t + V(0, 1.2f, -0.3f), V(1.8f, 2.6f, 1.6f)); Station(g, "king", "The king", t + V(0, 0, -5.6f), 0).Touch = O + t + V(0, 1.6f, -0.3f);
            UnderLamp(t.x, 5.2f, t.z - 2, "#FFC98A", 13, 9); foreach (var (x, z) in new[] { (33f, 38f), (55f, 40f), (44f, 31f) }) { k = new Kit(); Brazier(k, x, z, 1.2f, 6); k.Build(root, "Brazier", true); yield return null; }
            UnderLamp(44, 10, 43, "#FFB27A", 24, 11);
        }

        // ---------- The nursery ----------

        IEnumerator Nursery8()
        {
            var straw = Surf.Get("weave", "#B8934E", 1.6f); var straw2 = Shapes.Mat(Shapes.Hex("#D3AE62"), 0.1f); var shell = new[] { Shapes.Mat(Shapes.Hex("#E9DFC8"), 0.45f), Shapes.Mat(Shapes.Hex("#CFE3D2"), 0.45f), Shapes.Mat(Shapes.Hex("#E3C9A6"), 0.45f) }; var spot = new[] { Shapes.Mat(Shapes.Hex("#6E8F5A"), 0.4f), Shapes.Mat(Shapes.Hex("#3F8E7C"), 0.4f), Shapes.Mat(Shapes.Hex("#9A5F38"), 0.4f) }; var steel = Surf.Get("brushed", "#8D949D", 1); var hot = Shapes.Glow(Shapes.Hex("#FF7A2E")); int seed = 0;
            foreach (var (x, z) in new[] { (70f, 49.5f), (76.5f, 38.5f), (80.5f, 44.5f), (70.5f, 38f), (68.8f, 56f), (74.5f, 56.5f) })
            {
                var k = new Kit(); seed++; var rng = new System.Random(seed); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
                // Woven out of boarding passes, straw and shoelaces.
                for (int j = 0; j < 4; j++) { k.Cyl(straw, P(x, j * 0.07f, z), 1.0f + j * 0.05f, 0.08f, 22, false, 0.5f, 1.05f + j * 0.05f); k.Ring(straw, P(x, j * 0.07f, z), 0.86f + j * 0.03f, 0.1f, 22, 0, 360, true); } k.Cyl(straw, P(x, 0.27f, z), 1.2f, 0.02f, 22, false, 0.5f, 0.95f); k.Disc(straw, P(x, 0.1f, z), 0.92f, 20);
                for (int i = 0; i < 46; i++) { float a = R(0, 6.28f), r = R(0.88f, 1.18f); var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = V(-d.z, 0, d.x); var c0 = P(x, 0, z) + d * r + Vector3.up * R(0.05f, 0.32f); k.Tube(i % 9 == 0 ? shell[0] : straw2, c0 - side * R(0.1f, 0.3f), c0 + side * R(0.1f, 0.3f) + V(0, R(-0.05f, 0.09f), 0) + d * R(-0.1f, 0.12f), 0.009f, 4, false); }
                int eggs = 4 + seed % 3; for (int i = 0; i < eggs; i++) { float a = i * 6.283f / eggs + seed, r = i == 0 && eggs > 5 ? 0.05f : 0.46f; Egg(k, shell[(i + seed) % 3], P(x + Mathf.Cos(a) * r, 0.09f, z + Mathf.Sin(a) * r), 0.19f + i % 3 * 0.02f, Quaternion.Euler(R(-16, 16), 0, R(-16, 16)), spot[(i + seed) % 3], i * 7 + seed); }
                // A gate heater leans over each one.
                float hx = x + (x < 73 ? -1.35f : 1.35f); k.Cyl(steel, P(hx, 0, z + 0.4f), 0.22f, 0.05f, 16); k.Tube(steel, P(hx, 0, z + 0.4f), P(hx, 1.9f, z + 0.4f), 0.03f, 8); var tip = P(Mathf.Lerp(hx, x, 0.45f), 2.0f, z + 0.25f); k.Tube(steel, P(hx, 1.88f, z + 0.4f), tip, 0.022f, 8); var down = (P(x, 0.3f, z) - tip).normalized; k.Tube(steel, tip - down * 0.06f, tip + down * 0.1f, 0.08f, 16, true, 0.3f); k.Tube(hot, tip + down * 0.06f, tip + down * 0.105f, 0.2f, 16, true, 0.26f);
                BlockArea(x - 1.0f, z - 1.0f, x + 1.0f, z + 1.0f); k.Build(root, "Nest " + seed, true); UnderLamp(Mathf.Lerp(hx, x, 0.6f), 1.7f, z + 0.2f, "#FF9048", 6, 3.4f); yield return null;
            }
            // The one that hums, on a cushion, on a baggage scale.
            { var k = new Kit(); var gold = Shapes.Mat(Shapes.Hex("#E0B040"), 0.88f); var red = Surf.Get("weave", "#7E1C2C", 2); k.Cyl(steel, P(75.5f, 0, 47.5f), 0.55f, 0.12f, 24); k.Cyl(Surf.Get("marble", "#D8CDB8", 1), P(75.5f, 0.12f, 47.5f), 0.34f, 0.72f, 20, true, 0.5f, 0.3f); k.Dome(red, P(75.5f, 0.84f, 47.5f), 0.36f, 0.12f, 18, 4); k.Cyl(red, P(75.5f, 0.8f, 47.5f), 0.3f, 0.05f, 18, false, 0.5f, 0.36f); foreach (int i in new[] { 0, 1, 2, 3 }) { var d = Quaternion.Euler(0, 45 + i * 90, 0) * V(0, 0, 0.36f); k.Dome(gold, P(75.5f, 0.84f, 47.5f) + d, 0.035f, 0.05f, 8, 3); }
                k.Build(root, "Cushion", true); var e = new Kit(); Egg(e, gold, Vector3.zero, 0.17f, Quaternion.identity, Shapes.Glow(Shapes.Hex("#FFE9A0")), 5); GoldEgg = e.Build(root, "The golden egg", true).transform; GoldEgg.position = P(75.5f, 0.93f, 47.5f); GoldEgg.gameObject.SetActive(!GoldEggGone); Grid.Block(HouseGrid.ToCell(P(75.5f, 0, 47.5f))); UnderLamp(75.5f, 2.6f, 47.5f, "#FFD98A", 6, 3.5f); }
            var g = BoxAt("The golden egg", V(75.5f, 1.1f, 47.5f), V(0.8f, 0.9f, 0.8f)); Station(g, "goldegg", "The golden egg", V(74.5f, 0, 46.5f), 45).Touch = P(75.5f, 1.1f, 47.5f); Spot("eggs", "The nest by the pool", V(70, 0.1f, 49.5f), V(2.2f, 0.7f, 2.2f), V(71.5f, 0, 48.5f), 300);
            Sign(P(71, 3.05f, 46.6f), 180, "SHHH", "#7A3A22", 1.5f, 0.5f); { var k = new Kit(); var rope = Shapes.Mat(Shapes.Hex("#8A6A44"), 0.1f); foreach (int s in new[] { -1, 1 }) k.Tube(rope, P(71 + s * 0.6f, 3.28f, 46.6f), P(71 + s * 0.6f, Rock8.Roof(71, 46.6f), 46.6f), 0.012f, 5); k.Box(Look.Wood("#6B4A30", 1), P(71, 3.05f, 46.63f), V(1.7f, 0.62f, 0.05f), 0, 0.5f, true, true); k.Build(root, "Shh", false); }
        }

        // ---------- The village ----------

        /// A clay wall with a round-topped way through it, closing off a home in the rock. across: it runs along x.
        void ClayArch(Kit k, float x, float z, bool across, float half, float high, string hex)
        {
            var clay = Surf.Get("stucco", hex, 0.9f); var trim = Surf.Get("stucco", "#D9A066", 1); var teal = Shapes.Mat(Shapes.Hex("#2C8C86"), 0.3f); var r = Quaternion.Euler(0, across ? 0 : 90, 0); Vector3 A(float s, float y, float d) => P(x, y, z) + r * V(s, 0, d); const float hole = 0.98f, spring = 1.35f, thick = 0.5f;
            for (float s = -half; s < half - 0.01f; s += 0.14f) { float m = s + 0.07f, near = Mathf.Max(0, Mathf.Abs(m) - 0.07f), foot = Mathf.Abs(m) < hole ? spring + Mathf.Sqrt(hole * hole - near * near) : -0.05f; k.Box(clay, A(m, (foot + high) / 2, 0), V(0.141f, high - foot, thick), r, Vector2.one * 0.5f, false, foot > 0); }
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 24, b = a + Mathf.PI / 24; Vector3 U(float t, float d) => A(Mathf.Cos(t) * 0.955f, spring + Mathf.Sin(t) * 0.955f, d); k.Quad(clay, U(a, 0.26f), U(b, 0.26f), U(b, -0.26f), U(a, -0.26f), Vector2.zero, Vector2.up * 0.06f, new Vector2(0.26f, 0.06f), Vector2.right * 0.26f); k.Quad(clay, U(a, -0.26f), U(b, -0.26f), U(b, 0.26f), U(a, 0.26f), Vector2.zero, Vector2.up * 0.06f, new Vector2(0.26f, 0.06f), Vector2.right * 0.26f); }
            const int n = 18; for (int i = 0; i < n; i++) { float a = i * Mathf.PI / n, b = (i + 1) * Mathf.PI / n; foreach (int f in new[] { -1, 1 }) { Vector3 p = A(Mathf.Cos(a) * 1.08f, spring + Mathf.Sin(a) * 1.08f, f * 0.26f), q = A(Mathf.Cos(b) * 1.08f, spring + Mathf.Sin(b) * 1.08f, f * 0.26f); k.Tube(i % 3 == 0 ? teal : trim, p, q, 0.085f, 7, false); } }
            foreach (int f in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) k.Tube(trim, A(s * 1.08f, 0, f * 0.26f), A(s * 1.08f, spring, f * 0.26f), 0.085f, 7, false);
            for (int i = 0; i < 9; i++) { float s = (i - 4) * 0.52f; foreach (int f in new[] { -1, 1 }) k.Box(i % 2 == 0 ? teal : trim, A(s, 2.66f, f * 0.255f), V(0.3f, 0.12f, 0.03f), r * Quaternion.Euler(0, 0, 45), Vector2.one, true, true); }
        }

        /// A home: a nest of a bed, a rug, a shelf of things that didn't use to be theirs, and a lamp that keeps it hot.
        void Burrow(Kit k, float x, float z, float turn, int seed)
        {
            var rng = new System.Random(seed); var r = Quaternion.Euler(0, turn, 0); Vector3 A(float s, float y, float d) => P(x, y, z) + r * V(s, 0, d); var wood = Look.Wood("#7A5535", 1); var straw = Surf.Get("weave", "#B8934E", 1.6f); string[] cloths = { "#3E7C74", "#A8483A", "#C98E3A", "#6A5A93" }; var cloth = Surf.Get("weave", cloths[seed % 4], 2); var cloth2 = Surf.Get("weave", cloths[(seed + 1) % 4], 2);
            for (int j = 0; j < 3; j++) k.Cyl(straw, A(-0.7f, j * 0.1f, 1.2f), 0.95f - j * 0.02f, 0.1f, 20, j == 2, 0.5f, 0.98f - j * 0.02f); k.Dome(cloth, A(-0.7f, 0.28f, 1.2f), 0.85f, 0.16f, 18, 4); k.Dome(cloth2, A(-1.05f, 0.38f, 1.55f), 0.27f, 0.13f, 12, 3); k.Box(cloth2, A(-0.45f, 0.44f, 0.95f), V(0.8f, 0.05f, 0.5f), r * Quaternion.Euler(4, 25, 3), Vector2.one, true, true);
            k.Disc(cloth2, A(0.2f, 0.016f, -0.6f), 1.0f, 22); k.Disc(cloth, A(0.2f, 0.022f, -0.6f), 0.72f, 22); k.Disc(cloth2, A(0.2f, 0.028f, -0.6f), 0.4f, 18);
            Luggage.Lay(k, Luggage.Kind.Shell, seed * 3, A(1.35f, 0, 1.2f), turn + 8); Luggage.Lay(k, Luggage.Kind.Shell, seed * 3 + 2, A(1.35f, 0.27f, 1.2f), turn - 5); k.Dome(Shapes.Glow(Shapes.Hex("#FFB25A")), A(1.3f, 0.6f, 1.15f), 0.13f, 0.18f, 14, 5); k.Cyl(wood, A(1.3f, 0.54f, 1.15f), 0.09f, 0.07f, 12);
            k.Box(wood, A(0.55f, 1.35f, 2.0f), V(1.6f, 0.05f, 0.28f), r, Vector2.one * 0.5f, true, true); for (int i = 0; i < 6; i++) { var at = A(-0.1f + i * 0.26f, 1.375f, 1.98f); if (i % 3 == 0) { k.Dome(Shapes.Mat(Shapes.Hex("#BFE0E8"), 0.95f), at + Vector3.up * 0.03f, 0.06f, 0.09f, 12, 4); k.Cyl(wood, at, 0.065f, 0.035f, 12); } else if (i % 3 == 1) k.Cyl(Shapes.Mat(Shapes.Hex(cloths[(i + seed) % 4]), 0.5f), at, 0.045f, 0.11f + i * 0.008f, 10); else { k.Box(Shapes.Mat(Shapes.Hex("#E8E0CC"), 0.3f), at + Vector3.up * 0.07f, V(0.1f, 0.14f, 0.012f), r * Quaternion.Euler(-10, 0, 0), Vector2.one, true, true); k.Box(Shapes.Mat(Shapes.Hex(cloths[(i + seed + 2) % 4]), 0.3f), at + Vector3.up * 0.07f + r * V(0, 0, -0.008f), V(0.075f, 0.11f, 0.008f), r * Quaternion.Euler(-10, 0, 0), Vector2.one, true, true); } }
        }

        IEnumerator Village8()
        {
            var k = new Kit(); ClayArch(k, 42, 7, true, 4.5f, 5.4f, "#B06A3E"); yield return null; ClayArch(k, 51, 7, true, 4.5f, 5.4f, "#B06A3E"); yield return null; ClayArch(k, 38, 13, false, 4.4f, 5.2f, "#BA7A48"); var b = Built(k, "Clay fronts"); while (b.MoveNext()) yield return null;
            WallX(7, 36, 47, 41, 42); WallX(7, 47, 57, 50, 51); WallZ(38, 8, 19, 12, 13);
            k = new Kit(); Burrow(k, 42, 3.9f, 180, 1); BlockArea(41.8f, 1.7f, 44, 3.4f); BlockArea(39, 1.7f, 41.5f, 3.4f); Burrow(k, 51, 3.9f, 180, 2); BlockArea(50.8f, 1.7f, 53, 3.4f); BlockArea(48, 1.7f, 50.5f, 3.4f); yield return null; Burrow(k, 34.3f, 13, 270, 3); BlockArea(31.5f, 12.5f, 34, 15); BlockArea(31.5f, 10.8f, 33.6f, 12.4f); b = Built(k, "Homes"); while (b.MoveNext()) yield return null;
            foreach (var (x, z) in new[] { (42f, 4.4f), (51f, 4.4f), (34.6f, 13f) }) UnderLamp(x, 1.9f, z, "#FFB468", 6, 3);
            // The square: a well of hot water, benches made of carousel slats, and washing on the line.
            k = new Kit(); var clay = Surf.Get("stucco", "#C48A54", 1); var slat = Surf.Get("brushed", "#6E757C", 1); var rope = Shapes.Mat(Shapes.Hex("#8A6A44"), 0.1f); k.Ring(clay, P(46, -0.3f, 15.5f), 2.05f, 0.72f, 28); k.Ring(clay, P(46, -0.3f, 15.5f), 1.75f, 0.72f, 28, 0, 360, true); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14, c2 = a + Mathf.PI / 14; Vector3 D(float t, float r) => P(46 + Mathf.Cos(t) * r, 0.42f, 15.5f + Mathf.Sin(t) * r); k.Quad(clay, D(a, 1.75f), D(c2, 1.75f), D(c2, 2.05f), D(a, 2.05f), Vector2.zero, Vector2.right * 0.4f, new Vector2(0.4f, 0.3f), Vector2.up * 0.3f); }
            for (float x = -2; x < 2.1f; x++) for (float z = -2; z < 2.1f; z++) if (x * x + z * z < 5.2f) Grid.Block(HouseGrid.ToCell(P(46 + x, 0, 15.5f + z)));
            foreach (var (x, z, yaw) in new[] { (41.4f, 18.4f, 135f), (51.2f, 19.2f, 225f) }) { var r = Quaternion.Euler(0, yaw, 0); for (int i = 0; i < 6; i++) k.Box(slat, P(x, 0.45f, z) + r * V(-0.75f + i * 0.3f, 0, 0), V(0.28f, 0.04f, 0.45f), r, Vector2.one, true, true); foreach (int s in new[] { -1, 1 }) Luggage.Lay(k, Luggage.Kind.Box, 1, P(x, 0.06f, z) + r * V(s * 0.6f, 0, 0), yaw + 90); Grid.Block(HouseGrid.ToCell(P(x, 0, z))); }
            foreach (var (a, c2, n) in new[] { (V(40.5f, 3.6f, 9.5f), V(52, 3.5f, 9.2f), 11), (V(40, 3.7f, 19.5f), V(52.5f, 3.6f, 13.5f), 9) })
            {
                Vector3 On(float t) => Vector3.Lerp(a, c2, t) - Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.45f; for (int i = 0; i < 16; i++) k.Tube(rope, O + On(i / 16f), O + On((i + 1) / 16f), 0.012f, 5, false); float yaw = Mathf.Atan2(c2.x - a.x, c2.z - a.z) * Mathf.Rad2Deg - 90; string[] wash = { "#D9C9A8", "#A8483A", "#3E7C74", "#E3B04A", "#5C6B9A" };
                for (int i = 0; i < n; i++) { float t = (i + 0.8f) / (n + 0.6f); var at = O + On(t); if (i % 3 == 2) { k.Tube(rope, at, at + Vector3.down * 0.18f, 0.008f, 5, false); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#FFB25A" : "#5FE0C0")), at + Vector3.down * 0.42f, 0.12f, 0.2f, 12, 4); k.Dome(Shapes.Glow(Shapes.Hex(i % 2 == 0 ? "#E88A32" : "#38B89A")), at + Vector3.down * 0.42f, 0.12f, -0.1f, 12, 3); } else foreach (int s in new[] { 0, 1 }) k.Box(Surf.Get("weave", wash[(i + n) % 5], 2), at + Quaternion.Euler(0, yaw, 0) * V(s * 0.17f - 0.08f, i % 2 == 0 ? -0.36f : -0.3f, 0), V(i % 2 == 0 ? 0.3f : 0.13f, i % 2 == 0 ? 0.7f : 0.58f, 0.014f), Quaternion.Euler(3, yaw, 0), Vector2.one, true, true); }
            }
            Brazier(k, 51.8f, 11.4f, 1, 5); Brazier(k, 40.4f, 20.6f, 1, 5); b = Built(k, "Square"); while (b.MoveNext()) yield return null;
            // The kitchen: one pot, always on.
            k = new Kit(); var iron = Shapes.Mat(Shapes.Hex("#2B2826"), 0.5f); var stew = Shapes.Mat(Shapes.Hex("#6B7A2E"), 0.8f); var coal = Shapes.Glow(Shapes.Hex("#E8541E")); var wood = Look.Wood("#7A5535", 1); var green = Shapes.Mat(Shapes.Hex("#7FB84A"), 0.35f); var green2 = Shapes.Mat(Shapes.Hex("#A4CF66"), 0.35f);
            for (int i = 0; i < 11; i++) { float a = i * 0.571f; Rock(k, Stone8, P(61 + Mathf.Cos(a) * 0.85f, 0.05f, 17 + Mathf.Sin(a) * 0.85f), 0.2f, i); } k.Disc(coal, P(61, 0.03f, 17), 0.75f, 18); for (int j = 0; j < 6; j++) { float t0 = j / 6f, t1 = (j + 1) / 6f; float W(float t) => 0.62f * Mathf.Sin(0.5f + t * 1.75f); k.Cyl(iron, P(61, 0.28f + t0 * 0.75f, 17), W(t0), 0.125f, 22, false, 0.5f, W(t1)); } k.Ring(iron, P(61, 0.99f, 17), 0.55f, 0.06f, 22); k.Ring(iron, P(61, 0.85f, 17), 0.5f, 0.2f, 22, 0, 360, true); k.Disc(stew, P(61, 0.93f, 17), 0.52f, 20); for (int i = 0; i < 8; i++) k.Dome(i % 2 == 0 ? green : Shapes.Mat(Shapes.Hex("#C96A32"), 0.4f), P(61 + Mathf.Cos(i * 2.4f) * 0.09f * (1 + i % 4), 0.925f, 17 + Mathf.Sin(i * 2.4f) * 0.09f * (1 + i % 4)), 0.05f, 0.03f, 8, 2); k.Tube(wood, P(61.2f, 0.75f, 17.1f), P(61.6f, 1.6f, 17.3f), 0.02f, 7);
            BlockArea(60, 16, 62, 18); Flame8(P(60.55f, 0.05f, 16.5f), 0.55f); Flame8(P(61.5f, 0.05f, 16.45f), 0.5f); flicker8.Add((UnderLamp(61, 1.7f, 16, "#FF9A4A", 8, 5), 5));
            k.Box(wood, P(62.6f, 0.86f, 12.6f), V(1.9f, 0.08f, 0.8f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 2; j++) Luggage.Lay(k, Luggage.Kind.Shell, j + s + 5, P(62.6f + s * 0.6f, j * 0.27f + 0.02f, 12.6f), 90); foreach (int s in new[] { -1, 1 }) k.Box(wood, P(62.6f + s * 0.6f, 0.7f, 12.6f), V(0.5f, 0.26f, 0.5f), 0, 0.5f, true, true); BlockArea(61, 12, 64, 13); k.Box(wood, P(62.3f, 0.92f, 12.6f), V(0.5f, 0.04f, 0.35f), 12, 1); for (int i = 0; i < 5; i++) k.Cyl(clay, P(63 + i % 3 * 0.2f, 0.9f, 12.4f + i / 3 * 0.24f), 0.07f, 0.06f, 12, false, 0.5f, 0.1f);
            // Lettuce, if somebody has been bringing it.
            LettuceBox(k, P(58.6f, 0, 18), 20, KingLettuce); if (KingLettuce) { LettuceBox(k, P(58.5f, 0.36f, 18), 26, true); LettuceBox(k, P(59.3f, 0, 18.9f), -8, true); } Grid.Block(HouseGrid.ToCell(P(58.6f, 0, 18))); b = Built(k, "Kitchen"); while (b.MoveNext()) yield return null;
            Spot("stew8", "The pot", V(61, 0.3f, 17), V(1.4f, 1.0f, 1.4f), V(60.5f, 0, 15.5f), 20); Spot("well8", "The square's well", V(46, 0, 15.5f), V(3.6f, 0.5f, 3.6f), V(46.5f, 0, 18.5f), 190); Sign(P(46, 3.55f, 7.27f + 0.0f), 0, "LOST? NOT ANY MORE.", "#2C6E68", 3.0f, 0.36f); UnderLamp(46, 3.4f, 15, "#FFC08A", 11, 5);
        }

        public static void LettuceBox(Kit k, Vector3 at, float yaw, bool full)
        {
            var wood = Look.Wood("#B08A55", 1); var green = new[] { Shapes.Mat(Shapes.Hex("#6FA83C"), 0.3f), Shapes.Mat(Shapes.Hex("#93C653"), 0.3f), Shapes.Mat(Shapes.Hex("#BFE07E"), 0.3f) }; var r = Quaternion.Euler(0, yaw, 0); Vector3 A(float x, float y, float z) => at + r * new Vector3(x, y, z);
            foreach (int s in new[] { -1, 1 }) { for (int j = 0; j < 3; j++) k.Box(wood, A(0, 0.06f + j * 0.11f, s * 0.21f), new Vector3(0.62f, 0.09f, 0.015f), yaw, 1, true, true); for (int j = 0; j < 3; j++) k.Box(wood, A(s * 0.3f, 0.06f + j * 0.11f, 0), new Vector3(0.015f, 0.09f, 0.4f), yaw, 1, true, true); } k.Box(wood, A(0, 0.02f, 0), new Vector3(0.6f, 0.02f, 0.42f), yaw, 1, true, true); if (!full) return;
            for (int n = 0; n < 6; n++) { var c = A(-0.19f + n % 3 * 0.19f, 0.27f, n / 3 * 0.19f - 0.095f); for (int j = 0; j < 3; j++) for (int i = 0; i < 6; i++) { float a = i * 1.047f + j * 0.5f + n, h = 0.35f + j * 0.35f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var up = (o * (1 - h * 0.5f) + Vector3.up * h).normalized; var side = new Vector3(-o.z, 0, o.x) * (0.075f - j * 0.012f); var tip = c + up * (0.115f - j * 0.012f) + Vector3.up * 0.02f; k.Quad(green[j], c - side * 0.5f, tip - side, tip + side + Vector3.up * 0.015f, c + side * 0.5f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(green[j], c + side * 0.5f, tip + side + Vector3.up * 0.015f, tip - side, c - side * 0.5f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right); } }
        }

        // ---------- The hoard ----------

        IEnumerator Hoard8()
        {
            var rng = new System.Random(5); float R(float a, float b) => a + (b - a) * (float)rng.NextDouble(); var gold = Shapes.Mat(Shapes.Hex("#D9A93A"), 0.86f); var gold2 = Shapes.Mat(Shapes.Hex("#EBC765"), 0.86f); var silver = Shapes.Mat(Shapes.Hex("#C5CBD0"), 0.88f); int n = 0;
            // Three heaps: everything that never came round on the carousel, and a spill of coins at the foot of each.
            foreach (var (x, z, r, high) in new[] { (79.5f, 22.5f, 3.0f, 2.6f), (72.5f, 14.5f, 2.6f, 2.0f), (79.5f, 15.0f, 2.2f, 1.7f) })
            {
                var k = new Kit(); var heap = new Vector3[25, 8]; for (int i = 0; i <= 24; i++) for (int j = 0; j < 8; j++) { float a = i * Mathf.PI / 12, t = j / 7f, rr = r * (1 - t) * (1 + 0.12f * Mathf.Sin(a * 3 + x)); heap[i, j] = P(x + Mathf.Cos(a) * rr, high * 0.8f * Mathf.Pow(t, 1.3f) - 0.02f, z + Mathf.Sin(a) * rr); } k.Sheet(heap, (_, __) => gold);
                for (int i = 0; i < 130; i++) { float a = R(0, 6.28f), t = R(0, 1), d = r * (1.12f - t * 0.9f); float y = d > r ? 0.012f : high * 0.8f * Mathf.Pow(1 - d / r, 1.3f) + 0.03f; var up = Quaternion.Euler(R(-35, 35), 0, R(-35, 35)); if (d > r) up = Quaternion.identity; var c = P(x + Mathf.Cos(a) * d, y, z + Mathf.Sin(a) * d); k.Tube(i % 5 == 0 ? silver : gold2, c - up * Vector3.up * 0.006f, c + up * Vector3.up * 0.006f, 0.055f, 10); if (i % 40 == 39) yield return null; }
                int bags = (int)(r * 9); for (int i = 0; i < bags; i++) { float a = i * 2.399f, t = Mathf.Sqrt(i / (float)bags), d = r * 0.86f * t; float y = high * 0.8f * Mathf.Pow(1 - d / r, 1.3f) - 0.05f; var kind = Luggage.Pick(i * 3 + n, true); Luggage.Add(k, kind, i * 7 + n, P(x + Mathf.Cos(a) * d, y, z + Mathf.Sin(a) * d), Quaternion.Euler(R(-70, 70), R(0, 360), R(-55, 55))); if (i % 4 == 3) yield return null; }
                n += 11; BlockArea(x - r * 0.8f, z - r * 0.8f, x + r * 0.8f, z + r * 0.8f); var b = Built(k, "Hoard " + n); while (b.MoveNext()) yield return null; UnderLamp(x - 1.5f, 3.4f, z + 1, "#FFD28A", 8, 4.5f);
            }
            // Shelves of the best bits, each with its tag, and the desk where they're written down.
            {
                var k = new Kit(); var wood = Look.Wood("#6E4B2E", 1); var tag = Shapes.Mat(Shapes.Hex("#E8D9A8"), 0.2f); for (int j = 0; j < 4; j++) k.Box(wood, P(69.4f, 0.3f + j * 0.5f, 25.4f), V(2.4f, 0.05f, 0.42f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) k.Box(wood, P(69.4f + s * 1.2f, 1.0f, 25.4f), V(0.07f, 2.0f, 0.44f), 0, 0.5f); string[] c = { "#A8483A", "#3E7C74", "#D9A93A", "#5C6B9A", "#E8E0CC", "#7A4A8A" };
                for (int j = 0; j < 4; j++) for (int i = 0; i < 6; i++) { var at = P(68.45f + i * 0.38f, 0.325f + j * 0.5f, 25.38f); var m = Shapes.Mat(Shapes.Hex(c[(i * 5 + j) % 6]), 0.6f); int what = (i + j * 5) % 6; if (what == 0) { k.Cyl(m, at, 0.09f, 0.05f, 12); k.Dome(Shapes.Mat(Shapes.Hex("#CFE6EC"), 0.95f), at + Vector3.up * 0.05f, 0.085f, 0.13f, 14, 5); } else if (what == 1) { k.Cyl(m, at, 0.05f, 0.2f, 12); k.Dome(m, at + Vector3.up * 0.2f, 0.09f, 0.09f, 12, 4); } else if (what == 2) { k.Box(m, at + Vector3.up * 0.09f, V(0.17f, 0.18f, 0.12f), i * 9, 1); k.Tube(silver, at + V(0, 0.1f, -0.06f), at + V(0, 0.1f, -0.1f), 0.045f, 12); } else if (what == 3) { k.Tube(m, at + V(-0.09f, 0.09f, 0), at + V(0.09f, 0.09f, 0), 0.085f, 14); } else if (what == 4) { k.Cyl(gold, at, 0.06f, 0.03f, 12); k.Cyl(gold, at + Vector3.up * 0.03f, 0.018f, 0.09f, 8); k.Cyl(gold, at + Vector3.up * 0.12f, 0.03f, 0.1f, 12, false, 0.5f, 0.075f); } else { for (int q = 0; q < 3; q++) k.Box(Shapes.Mat(Shapes.Hex(c[(i + q) % 6]), 0.3f), at + V(q * 0.045f - 0.045f, 0.11f, 0), V(0.04f, 0.22f, 0.15f), 0, 1); } k.Box(tag, at + V(0.08f, -0.05f, -0.215f), V(0.09f, 0.05f, 0.004f), 0, 1, true, true); }
                BlockArea(68, 25, 71, 26); k.Box(wood, P(69, 0.74f, 21.4f), V(1.5f, 0.07f, 0.75f), 0, 0.5f, true, true); foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 2; j++) Luggage.Add(k, Luggage.Kind.Shell, j + s * 2 + 4, P(69 + s * 0.45f, 0, 21.25f + j * 0.3f), Quaternion.identity); for (int i = 0; i < 5; i++) k.Box(tag, P(68.7f, 0.79f + i * 0.012f, 21.4f), V(0.3f, 0.01f, 0.22f), i * 6, 1); k.Cyl(gold, P(69.45f, 0.775f, 21.5f), 0.07f, 0.02f, 14); k.Dome(Shapes.Glow(Shapes.Hex("#5FE0C0")), P(69.45f, 0.8f, 21.5f), 0.07f, 0.16f, 12, 5); BlockArea(68, 21, 70, 22);
                var b = Built(k, "Desk of tags"); while (b.MoveNext()) yield return null; Sign(P(69.4f, 2.35f, 25.18f), 180, "FINDERS", "#5A3A26", 1.6f, 0.34f);
            }
            Spot("hoard8", "The hoard", V(79.5f, 0.2f, 22.5f), V(4.6f, 1.9f, 4.6f), V(76, 0, 22.5f), 90); Spot("tags8", "Shelves of lost things", V(69.4f, 0.2f, 25.4f), V(2.4f, 2, 0.5f), V(69.5f, 0, 24.3f), 0); UnderLamp(69.5f, 2.6f, 22.8f, "#FFC48A", 6, 3.5f);
        }

        // ---------- The pools ----------

        IEnumerator NestPools(Cave c)
        {
            // Light comes up out of the water.
            foreach (var (x, z, r, p) in new[] { (15.5f, 24f, 10f, 7f), (21f, 23f, 10f, 7f), (12f, 32.8f, 7f, 5f), (34.2f, 49.5f, 7f, 4f), (53.8f, 49.5f, 7f, 4f), (78.5f, 49.5f, 6f, 3.5f), (46f, 15.5f, 5f, 3f) }) UnderLamp(x, 0.75f, z, "#3FE0C8", r, p);
            foreach (var (x, z, r) in new[] { (17f, 24f, 3.6f), (12f, 32.8f, 2f), (34.2f, 49.5f, 1.4f), (53.8f, 49.5f, 1.4f) }) CaveWater.Steam(root, P(x, 0, z), r); yield return null;
            // The hole in the wall people fall out of, worn smooth, with a trickle that never stops.
            var k = new Kit(); var dark = Shapes.Mat(Shapes.Hex("#0C0807"), 0.05f); var wet = Shapes.Mat(Shapes.Hex("#4A3428"), 0.92f); var run = Shapes.Glow(Shapes.Hex("#7FE8DA")); var h = HoleAt = OnWall(c, V(6.6f, 3.1f, 24), Vector3.right) + V(0.1f, 0, 0); for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8; Rock(k, wet, O + h + V(0.15f + 0.1f * Mathf.Sin(i * 2.3f), Mathf.Sin(a) * 1.02f, Mathf.Cos(a) * 1.02f), 0.38f, i + 50); } k.Tube(dark, O + h + V(-3f, 1.0f, 0), O + h + V(0.25f, 0, 0), 0.92f, 20, true); for (int i = 0; i < 5; i++) { float z = (i - 2) * 0.13f; k.Tube(run, O + h + V(0.3f, -0.86f, z), O + h + V(1.1f + 0.06f * i, -h.y - 0.1f, z * 1.8f), 0.018f, 5, false, 0.035f); }
            // Flat stones to sit on, towels from three airlines, and a duck.
            var towel = new[] { "#D9E3E8", "#C96A5A", "#4A8C9A" }; for (int i = 0; i < 3; i++) { float z = 28.6f + i * 0.0f; var at = P(25.2f + i * 0.35f, 0, 19.4f + i * 1.5f); Rock(k, Stone8, at + Vector3.down * 0.12f, 0.55f, 70 + i); k.Box(Surf.Get("weave", towel[i], 2), at + Vector3.up * 0.3f, V(0.42f, 0.09f, 0.3f), i * 25, 1); _ = z; } Grid.Block(HouseGrid.ToCell(P(25.4f, 0, 19.4f))); Grid.Block(HouseGrid.ToCell(P(25.5f, 0, 20.9f))); Grid.Block(HouseGrid.ToCell(P(25.9f, 0, 22.4f)));
            var b = Built(k, "Pool side"); while (b.MoveNext()) yield return null;
            { var d = new Kit(); var y = Shapes.Mat(Shapes.Hex("#F2C531"), 0.7f); var o = Shapes.Mat(Shapes.Hex("#E8782E"), 0.5f); Ball(d, y, V(0, 0.06f, 0), 0.11f, 14); Ball(d, y, V(0, 0.2f, 0.07f), 0.07f, 12); d.Tube(o, V(0, 0.19f, 0.12f), V(0, 0.18f, 0.18f), 0.028f, 8, true, 0.012f); d.Tube(y, V(0, 0.08f, -0.08f), V(0, 0.16f, -0.16f), 0.05f, 8, true, 0.01f); duck8 = d.Build(root, "Duck", false).transform; duck8.position = P(18, -0.08f, 21); }
            Spot("soak8", "The hot pool", V(20, -0.3f, 26), V(9, 0.5f, 7), V(23.5f, 0, 26.5f), 250); { var bed = Spot("rockbed8", "The warm stone", V(25.4f, 0.2f, 28.3f), V(1.9f, 0.6f, 1.0f), V(25.5f, 0, 27.2f), 0); bed.Seat = P(25.3f, 0.4f, 28.3f); bed.SeatYaw = 90; }
            k = new Kit(); var slab = Surf.Get("slabs", "#A8714A", 1); k.Box(slab, P(25.4f, 0.2f, 28.3f), V(2.0f, 0.4f, 0.95f), 0, 0.5f); k.Dome(Surf.Get("weave", "#3E7C74", 2), P(24.65f, 0.4f, 28.3f), 0.22f, 0.12f, 12, 3); foreach (var z in new[] { 27.81f, 28.79f }) for (int i = 0; i < 3; i++) k.Box(Shapes.Glow(Shapes.Hex("#FF7A2E")), P(24.8f + i * 0.6f, 0.07f, z), V(0.4f, 0.05f, 0.02f), 0, 1); BlockArea(24.4f, 28, 26.4f, 29); k.Build(root, "Warm stone", true);
        }
        Transform duck8;

        // ---------- Who lives here ----------

        IEnumerator NestPeople()
        {
            Avatar Who(string id, string name, string model, int hue, int top, int bottom, Vector3 at, float yaw, bool sit = false, float seat = 0.48f, float size = 1) { var a = Person(id, name, model, 0, 0, top, bottom, at, yaw, sit, seat); Scales.On(a, hue, size); Scaly.Add(a); return a; }
            var king = Who("king8", "The king", "Casual2_Male", 3, 108, 106, ThroneAt + V(0, 0.45f, 0.0f), 180, true, 0.56f, 1.16f); KingRobe.On(king, KingCrowned); yield return null;
            Who("guard8a", "A guard", "Casual3_Male", 0, 106, 106, V(40.8f, 0, 51.6f), 160); yield return null; Who("guard8b", "A guard", "Casual_Male", 1, 106, 106, V(47.2f, 0, 51.6f), 200); yield return null; Who("guard8c", "A guard", "Casual3_Male", 2, 106, 106, V(30.5f, 0, 44.5f), 300); yield return null;
            Who("broody8", "The egg keeper", "OldClassy_Female", 1, 2, 3, V(73.4f, 0, 50.6f), 220); yield return null; Who("cook8", "The cook", "Casual_Bald", 2, 7, 2, V(62.4f, 0, 15.4f), 330); yield return null;
            Who("tags8", "The finder", "Casual3_Female", 0, 5, 1, V(69, 0, 22.5f), 180); yield return null; Who("sun8", "Somebody asleep on a bench", "Casual2_Female", 1, 3, 4, V(41.4f, 0, 18.4f), 135, true, 0.47f); yield return null;
            Who("bather8a", "A bather", "Casual_Bald", 0, 109, 109, V(19.4f, -0.78f, 27.6f), 200, true, 0.3f); yield return null; Who("bather8b", "Another bather", "Casual2_Female", 2, 109, 109, V(21.6f, -0.78f, 25.2f), 250, true, 0.3f); yield return null; Who("home8", "Somebody at home", "Casual3_Female", 1, 6, 2, V(51.5f, 0, 5.5f), 0); yield return null;
            foreach (var (a, b, m, look, at) in new[] { (V(44.5f, 0, 22), V(44.5f, 0, 30), "Casual_Male", 2, 0.2f), (V(57, 0, 42.5f), V(69, 0, 42.5f), "Casual2_Female", 5, 0.6f), (V(50.5f, 0, 9.5f), V(50.5f, 0, 18.5f), "Casual3_Male", 3, 0.4f) }) { int had = Motion.transform.childCount; Motion.Walker(P(a.x, 0, a.z), P(b.x, 0, b.z), m, look, at, false); for (int i = had; i < Motion.transform.childCount; i++) if (Motion.transform.GetChild(i).TryGetComponent<Avatar>(out var w)) { Scales.On(w, look, 1); Scaly.Add(w); } yield return null; }
            // Hatchlings: always a few, and one more for each one you've kept warm.
            int small = 4 + Mathf.Min(6, Hatched); for (int i = 0; i < small; i++) { geckos.Add(Hatchling(i)); runs8.Add(i < 3 ? (P(75, 0, 43.5f), 2.4f) : i < 6 ? (P(46, 0, 15.5f), 3.1f) : (P(72, 0, 53), 1.6f)); yield return null; }
        }

        /// A little one on all fours, about as long as your arm.
        Transform Hatchling(int look)
        {
            var hex = new[] { "#5FA84A", "#3E9A86", "#A8B04A", "#C98E3A" }[look % 4]; var skin = Shapes.Mat(Shapes.Hex(hex), 0.45f); var belly = Shapes.Mat(Color.Lerp(Shapes.Hex(hex), Color.white, 0.5f), 0.4f); var eye = Shapes.Mat(Shapes.Hex("#17130C"), 0.95f); var top = new GameObject("Hatchling").transform; top.SetParent(root, false);
            var k = new Kit(); k.Tube(skin, V(0, 0.075f, -0.09f), V(0, 0.08f, 0.02f), 0.038f, 10, true, 0.045f); k.Tube(skin, V(0, 0.08f, 0.02f), V(0, 0.095f, 0.1f), 0.045f, 10, true, 0.03f); Ball(k, skin, V(0, 0.105f, 0.13f), 0.042f, 12); k.Tube(skin, V(0, 0.1f, 0.14f), V(0, 0.09f, 0.2f), 0.034f, 10, true, 0.018f); k.Box(belly, V(0, 0.043f, -0.02f), V(0.04f, 0.012f, 0.16f), 0, 1, true, true); foreach (int s in new[] { -1, 1 }) { Ball(k, eye, V(s * 0.032f, 0.125f, 0.145f), 0.013f, 8); foreach (var z in new[] { -0.075f, 0.045f }) { k.Tube(skin, V(s * 0.03f, 0.07f, z), V(s * 0.085f, 0.055f, z + 0.015f), 0.015f, 6); k.Tube(skin, V(s * 0.085f, 0.055f, z + 0.015f), V(s * 0.095f, 0.006f, z + 0.03f), 0.012f, 6, true, 0.016f); } }
            k.Build(top, "Body", true).transform.localPosition = Vector3.zero; var joint = top; for (int i = 0; i < 4; i++) { var t = new GameObject("Tail").transform; t.SetParent(joint, false); t.localPosition = i == 0 ? V(0, 0.075f, -0.09f) : V(0, -0.006f, -0.075f); var q = new Kit(); q.Tube(skin, Vector3.zero, V(0, -0.006f, -0.078f), 0.034f - i * 0.008f, 8, true, 0.026f - i * 0.0083f); q.Build(t, "Piece", false).transform.localPosition = Vector3.zero; joint = t; }
            top.localScale = Vector3.one * 1.5f; return top;
        }

        // ---------- Every frame ----------

        /// One more little one, by the nest it came out of.
        public void Hatch() { geckos.Add(Hatchling(geckos.Count)); runs8.Add((P(72, 0, 53), 1.6f)); }

        public void NestTick(Vector3 me, float dt)
        {
            float now = Time.time; LampTick(me, dt); if (pool8 != null) CaveWater.Drift(pool8, now);
            foreach (var (l, power) in flicker8) if (l != null && l.enabled && l.intensity > power * 0.7f) l.intensity = power * (0.9f + 0.1f * Mathf.Sin(now * 11 + power * 7) * Mathf.Sin(now * 5.1f));
            if (duck8 != null) duck8.SetPositionAndRotation(P(18 + Mathf.Sin(now * 0.11f) * 1.9f, -0.085f + Mathf.Sin(now * 1.6f) * 0.012f, 22.5f + Mathf.Cos(now * 0.13f) * 1.6f), Quaternion.Euler(0, now * 9, Mathf.Sin(now * 1.6f) * 4));
            if (GoldEgg != null && GoldEgg.gameObject.activeSelf) GoldEgg.localRotation = Quaternion.Euler(0, Mathf.Sin(now * 0.7f) * 20, Mathf.Sin(now * 23) * 1.2f * Mathf.Max(0, Mathf.Sin(now * 0.9f) - 0.8f) * 5);
            for (int i = 0; i < geckos.Count; i++)
            {
                // A dash, a stop to look about, another dash, round and round whatever they live by.
                var (at, r) = runs8[i]; float beat = now * 0.42f + i * 1.31f, whole = Mathf.Floor(beat), part = Mathf.SmoothStep(0, 1, Mathf.Clamp01((beat - whole) * 2.2f)); bool dash = part > 0 && part < 1; float a = (whole + part) * (i % 2 == 0 ? 0.75f : -0.75f) + i * 2.1f, rr = r + Mathf.Sin(i * 3.7f + a) * 0.35f; var p = at + new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr); var t = geckos[i]; if (t == null) continue; var d = p - t.position; if (d.sqrMagnitude > 1e-6f && d.sqrMagnitude < 1) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(d), 1 - Mathf.Exp(-dt * 14)); t.position = p;
                var tail = t; for (int j = 0; j < 4; j++) { tail = tail.Find("Tail"); if (tail == null) break; tail.localRotation = Quaternion.Euler(0, Mathf.Sin(now * (dash ? 22 : 3) + i - j * 0.8f) * (dash ? 24 : 11), 0); }
            }
        }
    }
}
