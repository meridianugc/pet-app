using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace PocketPet
{
    /// The country past the edge of the map, for when you're up in a plane: farms with hedgerows and lanes to the
    /// north and east, more of the mountains to the west, and open ocean to the south, out to where the haze ends it.
    /// Nobody walks here, so it only stands while you fly. It's worked out on another core and put up over a few
    /// frames the first time you're near your plane.
    public static class Beyond
    {
        // One square net of points for everything, 20 m apart, lined up with the edges the town already has:
        // its east lawn ends at x 1930, its north lawn at z 2620, the mountains at x -2050 and z 1560.
        const float Step = 20, East = 1930, North = 2620, West = -2050, MtnE = -490, Coast = -700;
        const int I0 = -332, I1 = 154, J0 = -166, J1 = 120;           // the net's ends: x -4710..5010, z -700..5020
        const int JM = -53;                                           // the row of the net along the mountains' north foot (z 1560): west of there the net starts further south
        const int Seam = -200;                                        // the column of the net along the town's mountains
        const int SecW = 16, SecD = 12;                               // a section of farmland: 320 x 240 m, with a lane round it
        const float Trees1 = 1500;                                    // how far out trees are planted; past that the haze has them

        static readonly (float x, float z, float r)[] ponds = { (2230, 430, 46), (2480, -210, 60), (2900, 900, 85), (120, 2930, 52), (900, 3180, 75), (1580, 2850, 40), (2380, 1640, 58), (-180, 3540, 90), (3300, 260, 70) };

        static GameObject root; static bool on, built; static Task<Plan> work;

        public static bool Owns(Transform t) => root != null && t.IsChildOf(root.transform);
        public static string Report { get; private set; } = "not built";

        public static void Show(Town town, bool show)
        {
            on = show; if (show) Prepare(town);
            if (root != null) root.SetActive(show);
        }

        /// Starts putting it up, out of sight, so it's there by the time you leave the ground.
        public static void Prepare(Town town)
        {
            if (root != null) return;
            root = new GameObject("Beyond the map"); root.transform.SetParent(town.transform, false); root.SetActive(on); built = false;
            Mtn.Grid(0, 0);
            work = Task.Run(Draw); town.StartCoroutine(Raise(town, root));
        }

        /// You've walked away from the plane: it goes, a little each frame, and is made again when you come back to it.
        public static void Drop(Town town)
        {
            if (root == null || !built || on) return;
            var old = root; root = null; built = false; town.StartCoroutine(Sweep(old, new List<Object>(mine))); mine.Clear();
        }
        static readonly List<Object> mine = new List<Object>(); static GameObject kept; static readonly GameObject[] farms = new GameObject[2];

        static IEnumerator Sweep(GameObject old, List<Object> shapes)
        {
            for (int i = 0; i < shapes.Count; i++) { Object.Destroy(shapes[i]); if (i % 12 == 11) yield return null; }
            for (int i = old.transform.childCount - 1, n = 0; i >= 0; i--) { Object.Destroy(old.transform.GetChild(i).gameObject); if (++n % 12 == 0) yield return null; }
            Object.Destroy(old);
        }

        // ---------- The lie of the land ----------

        static float Ease(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));
        static bool Mountains(float x) => x < MtnE;

        static float Hills(float x, float z)
        {
            float dx = Mathf.Max(x - East, 0), dz = Mathf.Max(z - North, 0), away = Mathf.Sqrt(dx * dx + dz * dz);
            float h = Mathf.PerlinNoise(x / 640 + 21.3f, z / 640 + 8.1f) * 44 + Mathf.PerlinNoise(x / 210 + 3.1f, z / 210 + 14.2f) * 11 - 12;
            h = Mathf.Max(h, 0) * Ease(30, 520, away);
            // Bigger country on the horizon.
            h += 120 * Ease(1500, 2700, away) * Mathf.PerlinNoise(x / 480 + 40, z / 480 + 2);
            return h * Ease(-690, -430, z) * Ease(MtnE, MtnE + 160, x);
        }

        static float Ridge(float x, float z) { float n = 1 - Mathf.Abs(Mathf.PerlinNoise(x, z) * 2 - 1); return n * n; }

        /// The back country: massifs a kilometre across with long ridges, up to about 380 m.
        static float Big(float x, float z)
        {
            float n1 = Mathf.PerlinNoise(x / 1150 + 12.2f, z / 1150 + 15.5f), r1 = Ridge(x / 620 + 11.3f, z / 620 + 14.1f), r2 = Ridge(x / 270 + 23.7f, z / 270 + 19.2f), n3 = Mathf.PerlinNoise(x / 105 + 61.1f, z / 105 + 44.4f);
            float h = 18 + 165 * n1 + 135 * r1 * (0.35f + n1) + 42 * r2 * (0.4f + r1) + 10 * n3;
            // Down to the beach in the south, to the plain in the east, and to the gap by the airport.
            float end = Mtn.NorthEnd, gap = z < end ? Ease(end - 10, end - 190, z) : Ease(end + 40, end + 460, z), east = z > end - 10 ? Ease(MtnE - 60, MtnE - 520, x) : 1;
            return h * Ease(-610, -440, z) * east * Mathf.Lerp(gap, 1, Ease(0, 520, West - x));
        }

        static float Raw(float x, float z)
        {
            if (z < Coast + 1) return 0;
            if (Mountains(x))
            {
                // The mountains go on. Where they meet the town's they have its heights, drawn out into spurs that
                // soften as they go, and then it's bigger, broader country.
                var f = Mtn.Field; float qx = Mathf.Max(x, f.xMin), qz = Mathf.Min(z, f.yMax), away = Mathf.Sqrt((x - qx) * (x - qx) + (z - qz) * (z - qz)); if (away <= 0) return Mtn.Grid(qx, qz);
                float t = Ease(0, 460, away), big = t > 0 ? Big(x, z) : 0; if (t >= 1) return big;
                float near = 0; for (int k = -3; k <= 3; k++) near += Mtn.Grid(qx, Mathf.Clamp(qz + k * away * 0.22f, f.yMin, f.yMax)) / 7;
                return Mathf.Lerp(near * Ease(-610, -470, z), big, t);
            }
            float h = Hills(x, z);
            foreach (var p in ponds)
            {
                float d = Mathf.Sqrt((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z)); if (d > p.r + 90) continue;
                float level = Hills(p.x, p.z); h = Mathf.Lerp(level - 2.6f * (1 - Ease(p.r * 0.5f, p.r + 6, d)), h, Ease(p.r + 12, p.r + 90, d));
            }
            return h;
        }

        /// The ground's height out here, exactly as it's drawn (0 inside the map, the water's top at sea).
        public static float H(float x, float z)
        {
            if (z < Town.SandEdge) return Town.OceanY;
            if (!Ours(x, z)) return 0;
            float fx = (x - East) / Step, fz = (z - North) / Step; int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz); fx -= i; fz -= j;
            float A(int a, int b) => Raw(East + a * Step, North + b * Step);
            // Each square is cut from its low corner to its high one, as in Draw.
            float lo = A(i, j), hi = A(i + 1, j + 1);
            return fx > fz ? lo + (A(i + 1, j) - lo) * fx + (hi - A(i + 1, j)) * fz : lo + (A(i, j + 1) - lo) * fz + (hi - A(i, j + 1)) * fx;
        }

        // ---------- Drawing it up, on another core ----------

        enum Skin { Pasture, Meadow, Hay, Wheat, Green, Plowed, Woods, Sand, Snow, Lane, Line, Count }

        class Sheet { public Skin Skin; public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Vector2> U = new List<Vector2>(); public List<int> T = new List<int>(); }
        class Plan
        {
            public List<Sheet> Sheets = new List<Sheet>(); public List<Trees.Mix> Woods = new List<Trees.Mix>();
            public List<(int kind, Vector3 at, float yaw, float size)> Groves = new List<(int, Vector3, float, float)>();
            public List<(int kind, Vector3 at, float yaw)> Farms = new List<(int, Vector3, float)>(), Bales = new List<(int, Vector3, float)>();
            public Color32[] Paint; public int Planted;
        }

        const int PaintW = 1024, PaintH = 1390;
        static Rect PaintArea => Rect.MinMaxRect(East + I0 * Step, Coast, MtnE, North + J1 * Step);

        static int Div(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
        static uint Hash(int a, int b, int c = 0) { unchecked { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791); h ^= h >> 13; h *= 0x5bd1e995; return h ^ h >> 15; } }
        static float Dice(int a, int b, int c) => (Hash(a, b, c) & 0xffff) / 65536f;

        /// Which field of its section a square is in, and what grows there.
        static (int field, Skin skin) Field(int i, int j)
        {
            int si = Div(i, SecW), sj = Div(j, SecD), a = i - si * SecW, b = j - sj * SecD; float d = Dice(si, sj, 1);
            if (Mathf.PerlinNoise(si * 0.31f + 7.7f, sj * 0.37f + 2.9f) > 0.62f) return (0, Skin.Woods);
            int cutX = 5 + (int)(Dice(si, sj, 2) * 6), cutZ = 4 + (int)(Dice(si, sj, 3) * 5), n;
            if (d < 0.18f) n = 0; else if (d < 0.42f) n = a < cutX ? 0 : 1; else if (d < 0.62f) n = b < cutZ ? 0 : 1;
            else if (d < 0.84f) n = a < cutX ? 0 : b < cutZ ? 1 : 2; else n = (a < cutX ? 0 : 1) + (b < cutZ ? 0 : 2);
            float k = Dice(si, sj, 10 + n);
            return (n, k < 0.24f ? Skin.Pasture : k < 0.38f ? Skin.Meadow : k < 0.52f ? Skin.Hay : k < 0.68f ? Skin.Wheat : k < 0.86f ? Skin.Green : k < 0.95f ? Skin.Plowed : Skin.Woods);
        }

        static bool Ours(float x, float z) => !(x > West && x < East && z < (Mountains(x) ? Mtn.NorthEnd : North));
        /// How far a place is from the part of the world you can fly over freely.
        static float Out(float x, float z) { float dx = PocketPet.Num.Max(x - East, West - x, 0), dz = Mathf.Max(z - (Mountains(x) ? Mtn.NorthEnd : North), 0); return Mathf.Sqrt(dx * dx + dz * dz); }

        static Plan Draw()
        {
            var plan = new Plan(); int ni = I1 - I0 + 1, nj = J1 - J0 + 1; var h = new float[ni * nj];
            Parallel.For(0, ni, a => { for (int b = 0; b < nj; b++) { float x = East + (a + I0) * Step, z = North + (b + J0) * Step; if (Ours(x + Step, z) || Ours(x - Step, z) || Ours(x, z + Step)) h[a * nj + b] = Raw(x, z); } });
            float At(int i, int j) => h[Mathf.Clamp(i - I0, 0, ni - 1) * nj + Mathf.Clamp(j - J0, 0, nj - 1)];
            // H, from the heights already worked out.
            float Quick(float x, float z)
            {
                float fx = (x - East) / Step, fz = (z - North) / Step; int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz); fx -= i; fz -= j; float lo = At(i, j), hi = At(i + 1, j + 1);
                return fx > fz ? lo + (At(i + 1, j) - lo) * fx + (hi - At(i + 1, j)) * fz : lo + (At(i, j + 1) - lo) * fz + (hi - At(i, j + 1)) * fx;
            }
            float Flat(float x, float z) => Quick(x, z);
            var sheets = new Dictionary<(Skin, int, int), Sheet>();
            Sheet On(Skin s, int i, int j) { var key = (s, Div(i, 48), Div(j, 48)); if (!sheets.TryGetValue(key, out var sh)) { sheets[key] = sh = new Sheet { Skin = s }; plan.Sheets.Add(sh); } return sh; }
            Vector3 Up(int i, int j) => new Vector3(At(i - 1, j) - At(i + 1, j), Step * 2, At(i, j - 1) - At(i, j + 1)).normalized;

            for (int i = I0; i < I1; i++)
                for (int j = J0; j < J1; j++)
                {
                    float x = East + i * Step, z = North + j * Step; if (!Ours(x + Step / 2, z + Step / 2)) continue;
                    bool rock = x + Step / 2 < MtnE - 25 - 75 * Mathf.PerlinNoise(z / 130 + 5.2f, 3.3f); var (field, skin) = rock ? (0, Skin.Snow) : Field(i, j);
                    // Rough pasture along the foot of the mountains, with an edge that wanders.
                    if (!rock && x < MtnE + 60 + 150 * Mathf.PerlinNoise(z / 170 + 1.7f, 8.8f)) { field = 9; skin = Skin.Pasture; }
                    if (i == Seam && j < JM) continue;
                    if (!rock && z < Coast + 60) skin = z < Coast + 20 ? Skin.Sand : Skin.Meadow;
                    var sh = On(skin, i, j); int v = sh.V.Count; bool turn = !rock && (Hash(Div(i, SecW), Div(j, SecD), 20 + field) & 1) == 1;
                    for (int q = 0; q < 4; q++)
                    {
                        int a = i + (q & 1), b = j + (q >> 1); var p = new Vector3(East + a * Step, At(a, b), North + b * Step);
                        sh.V.Add(p); sh.N.Add(Up(a, b)); sh.U.Add(turn ? new Vector2(p.z, p.x) / 2 : new Vector2(p.x, p.z) / 2);
                    }
                    sh.T.Add(v); sh.T.Add(v + 3); sh.T.Add(v + 1); sh.T.Add(v); sh.T.Add(v + 2); sh.T.Add(v + 3);
                }

            // The strip against the town's mountains: points where the town has them (every 12 m) down its right side, the
            // net's own down its left, so there's no crack between the two.
            {
                var cuts = new SortedSet<float>(); for (int j = J0; j <= JM; j++) cuts.Add(North + j * Step); for (float z = Mtn.Field.yMin; z < Mtn.NorthEnd; z += 12) cuts.Add(z);
                float TownY(float z) { if (z <= Mtn.Field.yMin) return At(Seam + 1, J0); float y = Mtn.Grid(West, z); return y + (Mathf.Abs(y) < 0.05f ? -0.03f : 0.006f); }
                float Right(float z) { float k = Mathf.Floor((z - Mtn.Field.yMin) / 12 + 0.001f), z0 = Mtn.Field.yMin + k * 12, z1 = Mathf.Min(z0 + 12, Mtn.NorthEnd); return z >= Mtn.NorthEnd ? TownY(Mtn.NorthEnd) : Mathf.Lerp(TownY(z0), TownY(z1), (z - z0) / (z1 - z0)); }
                float had = float.NaN;
                foreach (float z in cuts)
                {
                    if (!float.IsNaN(had))
                    {
                        int j = Mathf.Clamp(Mathf.FloorToInt(((had + z) / 2 - North) / Step), J0, JM - 1); var sh = On(Skin.Snow, Seam, j); int v = sh.V.Count;
                        foreach (float at in new[] { had, z })
                        {
                            float k = (at - North) / Step - j;
                            sh.V.Add(new Vector3(West - Step, Mathf.Lerp(At(Seam, j), At(Seam, j + 1), k), at)); sh.N.Add(Vector3.Lerp(Up(Seam, j), Up(Seam, j + 1), k).normalized); sh.U.Add(new Vector2(West - Step, at) / 2);
                            sh.V.Add(new Vector3(West, Right(at), at)); sh.N.Add(new Vector3(Mtn.Grid(West, at) - Mtn.Grid(West + 4, at), 4, Mtn.Grid(West, at - 2) - Mtn.Grid(West, at + 2)).normalized); sh.U.Add(new Vector2(West, at) / 2);
                        }
                        foreach (int q in new[] { 0, 2, 3, 0, 3, 1 }) sh.T.Add(v + q);
                    }
                    had = z;
                }
            }

            // The beach running into the sea.
            void Apron(Skin s, Vector3 a, Vector3 b, Vector3 down, Vector3 face)
            {
                var sh = On(s, Mathf.FloorToInt((a.x - East) / Step), Mathf.FloorToInt((a.z - North) / Step)); int v = sh.V.Count;
                foreach (var p in new[] { a, b, a + down, b + down }) { sh.V.Add(p); sh.N.Add(face); sh.U.Add(new Vector2(p.x + p.y, p.z) / 2); }
                foreach (int t in new[] { 0, 1, 3, 0, 3, 2, 0, 3, 1, 0, 2, 3 }) sh.T.Add(v + t);
            }
            for (int i = I0; i < I1; i++)
            {
                float x = East + i * Step; if (x >= West && x < East) continue;
                Apron(Skin.Sand, new Vector3(x, 0, Coast), new Vector3(x + Step, 0, Coast), new Vector3(0, -3.2f, -22), new Vector3(0, 0.99f, -0.14f));
            }

            // Lanes round every other section, laid on the ground at every point of the net.
            void Lane(int i, int j, bool alongX)
            {
                float x = East + i * Step, z = North + j * Step, x1 = x + (alongX ? Step : 0), z1 = z + (alongX ? 0 : Step); var side = alongX ? Vector3.forward : Vector3.right;
                if (!Ours((x + x1) / 2 + (alongX ? 0 : 1), (z + z1) / 2 + (alongX ? 1 : 0)) || x1 < MtnE + 40 || z1 < Coast + 80) return;
                foreach (var p in ponds) if (Mathf.Abs(x - p.x) < p.r + 24 && Mathf.Abs(z - p.z) < p.r + 24) return;
                void Strip(Skin s, float half, float lift)
                {
                    var sh = On(s, i, j); int v = sh.V.Count;
                    foreach (var c in new[] { new Vector2(x, z), new Vector2(x1, z1) }) foreach (int e in new[] { -1, 1 })
                    {
                        var p = new Vector3(c.x, 0, c.y) + side * (e * half); p.y = Flat(p.x, p.z) + lift; sh.V.Add(p); sh.N.Add(Vector3.up); sh.U.Add(new Vector2(p.x, p.z) / 2);
                    }
                    foreach (int t in alongX ? new[] { 0, 1, 3, 0, 3, 2 } : new[] { 0, 3, 1, 0, 2, 3 }) sh.T.Add(v + t);
                }
                Strip(Skin.Lane, 3.6f, 0.35f); if (((alongX ? i : j) & 1) == 0) Strip(Skin.Line, 0.14f, 0.42f);
            }
            for (int i = I0; i < I1; i++) for (int j = J0; j < J1; j++)
            {
                if (Div(j, SecD) * SecD == j && (Div(j, SecD) & 1) == 0) Lane(i, j, true);
                if (Div(i, SecW) * SecW == i && (Div(i, SecW) & 1) == 0) Lane(i, j, false);
            }

            // Trees: whole groves with all their detail near the map, joined light ones past that.
            var rng = new System.Random(311); float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var far = new Dictionary<(int, int), List<Trees.Spot>>();
            bool Wet(float x, float z) { foreach (var p in ponds) if ((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) < (p.r + 7) * (p.r + 7)) return true; return false; }
            void Plant(float x, float z, bool pine, float size)
            {
                float o = Out(x, z); if (o > Trees1 || !Ours(x, z) || z < Coast + 50 || Wet(x, z)) return;
                float y = Flat(x, z) - 0.15f;
                if (o < 300 && !pine && plan.Groves.Count < 300) { if (rng.Next(3) == 0) plan.Groves.Add((rng.Next(5) == 0 ? 6 : rng.Next(3), new Vector3(x, y, z), R(0, 360), R(0.85f, 1.2f))); return; }
                var key = (Mathf.FloorToInt(x / 640), Mathf.FloorToInt(z / 640)); if (!far.TryGetValue(key, out var list)) far[key] = list = new List<Trees.Spot>();
                list.Add(new Trees.Spot { Kind = pine ? Trees.Kind.Spruce : rng.Next(4) == 0 ? Trees.Kind.Birch : rng.Next(3) == 0 ? Trees.Kind.Linden : Trees.Kind.Oak, Which = rng.Next(4), At = new Vector3(x, y, z), Yaw = R(0, 360), Size = size }); plan.Planted++;
            }
            for (int i = I0; i < I1; i++) for (int j = J0; j < J1; j++)
            {
                float x = East + i * Step, z = North + j * Step; if (Out(x, z) > Trees1 || !Ours(x + 10, z + 10)) continue;
                if (x + Step < MtnE)
                {
                    float y = At(i, j), s = new Vector2(At(i + 1, j) - y, At(i, j + 1) - y).magnitude / Step;
                    if (Town.PineLand(x, z, y, s) && Out(x, z) < 1100 && rng.NextDouble() < 0.42) Plant(x + R(0, Step), z + R(0, Step), true, R(0.9f, 1.5f));
                    continue;
                }
                var f = Field(i, j);
                if (f.skin == Skin.Woods) { if (rng.NextDouble() < (Out(x, z) < 700 ? 0.95 : 0.6)) Plant(x + R(3, 17), z + R(3, 17), rng.Next(5) == 0, R(1.05f, 1.6f)); continue; }
                // Hedgerows where two fields meet, with gaps.
                bool edgeX = Field(i - 1, j).field != f.field || i - Div(i, SecW) * SecW == 0, edgeZ = Field(i, j - 1).field != f.field || j - Div(j, SecD) * SecD == 0; double row = Out(x, z) < 700 ? 0.62 : 0.34;
                if (edgeX && Dice(Div(i, SecW), Div(j, SecD), 40) < 0.7f && rng.NextDouble() < row) Plant(x + 7 + R(-1.5f, 1.5f), z + R(0, Step), false, R(0.75f, 1.25f));
                if (edgeZ && Dice(Div(i, SecW), Div(j, SecD), 41) < 0.7f && rng.NextDouble() < row) Plant(x + R(0, Step), z + 7 + R(-1.5f, 1.5f), false, R(0.75f, 1.25f));
                if (f.skin == Skin.Hay && Out(x, z) < 800 && rng.NextDouble() < 0.16) { var at = new Vector3(x + R(4, 16), 0, z + R(4, 16)); at.y = Flat(at.x, at.z); if (!Wet(at.x, at.z)) plan.Bales.Add((0, at, R(0, 360))); }
            }

            // A farm in about one section of six, beside its lane.
            for (int si = Div(I0, SecW); si < Div(I1, SecW); si++) for (int sj = Div(J0, SecD); sj < Div(J1, SecD); sj++)
            {
                float x = East + si * SecW * Step + 62, z = North + sj * SecD * Step + 56;
                if (x < MtnE + 120 || z < Coast + 120 || !Ours(x, z) || !Ours(x - 50, z) && !Ours(x, z - 50) || Out(x, z) > 1500 || Dice(si, sj, 60) > 0.24f || Wet(x, z) || Wet(x + 30, z + 20)) continue;
                float lo = 1e9f, hi = -1e9f; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { float y = Flat(x + a * 28, z + b * 24); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
                if (hi - lo > 2.4f) continue;
                plan.Farms.Add(((int)(Hash(si, sj, 61) % 2), new Vector3(x, hi + 0.05f, z), (Hash(si, sj, 62) & 1) * 180));
            }
            foreach (var (_, at, _) in plan.Farms)
            {
                plan.Groves.RemoveAll(g => Mathf.Abs(g.at.x - at.x) < 44 && Mathf.Abs(g.at.z - at.z) < 40); plan.Bales.RemoveAll(g => Mathf.Abs(g.at.x - at.x) < 40 && Mathf.Abs(g.at.z - at.z) < 36);
                foreach (var l in far.Values) l.RemoveAll(s => Mathf.Abs(s.At.x - at.x) < 40 && Mathf.Abs(s.At.z - at.z) < 36);
            }
            foreach (var l in far.Values) if (l.Count > 0) plan.Woods.Add(Trees.Joined(l));

            // The mountains' snow, rock and woods, the same colors as the ones you can walk on.
            var area = PaintArea; plan.Paint = new Color32[PaintW * PaintH];
            Parallel.For(0, PaintH, b =>
            {
                for (int a = 0; a < PaintW; a++)
                {
                    float x = area.xMin + (a + 0.5f) / PaintW * area.width, z = area.yMin + (b + 0.5f) / PaintH * area.height; if (x > West + 30 && z < Mtn.NorthEnd - 30) continue;
                    float y = Quick(x, z), s = new Vector2(Quick(x + 6, z) - Quick(x - 6, z), Quick(x, z + 6) - Quick(x, z - 6)).magnitude / 12;
                    plan.Paint[b * PaintW + a] = Town.SnowPaint(x, z, y, s, Ease(MtnE - 300, MtnE - 105, x + (Mathf.PerlinNoise(x / 60, z / 60) - 0.5f) * 150), true);
                }
            });
            return plan;
        }

        // ---------- Putting it up ----------

        static Material Rows(string hex, float dark)
        {
            // Crops from the air: narrow rows with the odd thin patch, and the wheel tracks through them.
            const int S = 256; var tex = new Texture2D(S, S, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, name = "Crop rows" }; mine.Add(tex); var px = new Color32[S * S]; var c = Shapes.Hex(hex);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float row = 0.5f + 0.5f * Mathf.Cos(x * Mathf.PI * 2 / 16), k = Mathf.Lerp(1, 1 - dark, row);
                float n = Mathf.PerlinNoise(Mathf.Cos(x * Mathf.PI * 2 / S) * 2 + 9, Mathf.Sin(x * Mathf.PI * 2 / S) * 2 + Mathf.Cos(y * Mathf.PI * 2 / S) * 2 + 9) * 0.6f + Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.4f; k *= 0.8f + 0.36f * n;
                if (x % 128 > 58 && x % 128 < 62 || x % 128 > 66 && x % 128 < 70) k *= 0.72f;
                px[y * S + x] = new Color(c.r * k, c.g * k, c.b * k);
            }
            tex.SetPixels32(px); tex.Apply(true, true);
            var m = Shapes.Mat(Color.white, 0.06f); m = new Material(m) { name = "Crop rows", mainTexture = tex, mainTextureScale = Vector2.one * (2f / 40) }; mine.Add(m); return m;
        }

        static Material Look(Skin s)
        {
            switch (s)
            {
                case Skin.Pasture: return Surf.Get("grass", "#6B8842", 1, true);
                case Skin.Meadow: return Surf.Get("grass", "#879450", 1, true);
                case Skin.Hay: return Surf.Get("grass", "#A9A35C", 1, true);
                case Skin.Wheat: return Rows("#C2A65E", 0.16f);
                case Skin.Green: return Rows("#5F7F3A", 0.34f);
                case Skin.Plowed: return Rows("#7A5F47", 0.3f);
                case Skin.Woods: return Surf.Get("grass", "#465C34", 1, true);
                case Skin.Sand: return Surf.Get("sand", "#D9C7A0", 1);
                case Skin.Lane: return Surf.Get("asphalt", "#56565A", 1);
                default: return Shapes.Mat(Shapes.Hex("#E3DCC4"), 0.2f);
            }
        }

        static IEnumerator Raise(Town town, GameObject at)
        {
            while (!work.IsCompleted) yield return null;
            if (work.IsFaulted) { Debug.LogError("[PocketPet] The land past the edge couldn't be drawn: " + work.Exception); Report = "failed"; yield break; }
            // As much as fits in a small part of each frame.
            var clock = System.Diagnostics.Stopwatch.StartNew(); bool Full() => clock.Elapsed.TotalMilliseconds > Mathf.Clamp(Time.unscaledDeltaTime * 90, 1.5f, 120);
            var plan = work.Result; work = null; var t = at.transform; int points = 0;
            GameObject Piece(string name, Mesh mesh, Material m)
            {
                mine.Add(mesh); var go = new GameObject(name); go.transform.SetParent(t, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return go;
            }
            // The sea goes on: the same water, round the piece the town has.
            var water = Surf.Water("#14607F", 0f); var deep = Shapes.Mat(Shapes.Hex("#1F5F84"), 0.2f); var w = town.World;
            float sx0 = w.xMin - 300, sx1 = w.xMax + 300, sz0 = Town.SandEdge - 900, x0 = East + I0 * Step, x1 = East + I1 * Step, zs = -4300, zn = Coast + 6;
            foreach (var r in new[] { Rect.MinMaxRect(x0, zs, x1, sz0), Rect.MinMaxRect(x0, sz0, sx0, zn), Rect.MinMaxRect(sx1, sz0, x1, zn) })
                foreach (var (m, y) in new[] { (water, Town.OceanY), (deep, Town.OceanY - 3) })
                {
                    // In pieces, because the waves are worked out from the corners.
                    int nx = Mathf.CeilToInt(r.width / 700), nz = Mathf.CeilToInt(r.height / 700);
                    for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++) mine.Add(PocketPet.Look.Ground(t, Rect.MinMaxRect(r.xMin + r.width * a / nx, r.yMin + r.height * b / nz, r.xMin + r.width * (a + 1) / nx, r.yMin + r.height * (b + 1) / nz), y, m, "Open sea").GetComponent<MeshFilter>().sharedMesh);
                    if (Full()) { yield return null; clock.Restart(); }
                }
            var skins = new Material[(int)Skin.Count];
            for (int s = 0; s < skins.Length; s++) { if (s != (int)Skin.Snow) skins[s] = Look((Skin)s); if (Full()) { yield return null; clock.Restart(); } }
            var paint = new Texture2D(PaintW, PaintH, TextureFormat.RGB24, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = "Far mountains" };
            paint.SetPixels32(plan.Paint); plan.Paint = null; if (Full()) { yield return null; clock.Restart(); } paint.Apply(true, true); if (Full()) { yield return null; clock.Restart(); }
            skins[(int)Skin.Snow] = Town.SnowOver(paint, PaintArea); mine.Add(paint); mine.Add(skins[(int)Skin.Snow]);
            foreach (var s in plan.Sheets)
            {
                var mesh = new Mesh { name = "Beyond " + s.Skin, indexFormat = s.V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(s.V); mesh.SetNormals(s.N); mesh.SetUVs(0, s.U); var tan = new Vector4[s.V.Count]; for (int i = 0; i < tan.Length; i++) tan[i] = new Vector4(1, 0, 0, -1);
                mesh.SetTangents(tan); mesh.SetTriangles(s.T, 0); mesh.RecalculateBounds(); MeshPack.Pack(mesh); mesh.UploadMeshData(true); points += s.V.Count; s.V = s.N = null; s.U = null; s.T = null;
                Piece(s.Skin.ToString(), mesh, skins[(int)s.Skin]); if (Full()) { yield return null; clock.Restart(); }
            }
            foreach (var p in ponds)
            {
                var mesh = new Mesh { name = "Pond" }; const int n = 40; var v = new Vector3[n + 1]; var u = new Vector2[n + 1]; var nr = new Vector3[n + 1]; var tan = new Vector4[n + 1]; var tr = new int[n * 3];
                for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; v[i] = i == n ? Vector3.zero : new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (p.r + 8); u[i] = new Vector2(v[i].x + p.x, v[i].z + p.z) / 2; nr[i] = Vector3.up; tan[i] = new Vector4(1, 0, 0, -1); if (i < n) { tr[i * 3] = n; tr[i * 3 + 1] = (i + 1) % n; tr[i * 3 + 2] = i; } }
                mesh.vertices = v; mesh.uv = u; mesh.normals = nr; mesh.tangents = tan; mesh.triangles = tr; mesh.RecalculateBounds();
                Piece("Pond", mesh, Surf.Water("#2B6478", 0.6f)).transform.position = new Vector3(p.x, Hills(p.x, p.z) - 0.7f, p.z);
            }
            if (Full()) { yield return null; clock.Restart(); }
            if (Trees.Material != null)
            {
                foreach (var mix in plan.Woods) { var mesh = Trees.Whole("Far woods", mix); points += mix.V.Count; mix.V.Clear(); mix.V.Capacity = 0; mix.N.Clear(); mix.N.Capacity = 0; mix.C.Clear(); mix.C.Capacity = 0; mix.U.Clear(); mix.U.Capacity = 0; mix.T.Clear(); mix.T.Capacity = 0; Piece("Far woods", mesh, Trees.Material); if (Full()) { yield return null; clock.Restart(); } }
                var sets = Town.GroveSets();
                foreach (var (kind, p, yaw, size) in plan.Groves) { Trees.Stand(t, sets[kind], p, yaw, size, "Grove", 0.42f, 0.16f); if (Full()) { yield return null; clock.Restart(); } }
            }
            if (kept == null) { kept = new GameObject("Farm patterns"); kept.transform.SetParent(town.transform, false); kept.SetActive(false); farms[0] = farms[1] = null; }
            for (int i = 0; i < 2; i++) { if (farms[i] == null) farms[i] = Farm(kept.transform, i); if (Full()) { yield return null; clock.Restart(); } }
            foreach (var (kind, p, yaw) in plan.Farms) { var f = Object.Instantiate(farms[kind], t); f.name = "Farm"; f.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); f.SetActive(true); if (Full()) { yield return null; clock.Restart(); } }
            // All the bales are one shape: each on its own was a hundred things to draw.
            if (plan.Bales.Count > 0)
            {
                var bales = new Kit(); var weave = Surf.Get("weave", "#C9AE6A", 1); foreach (var (_, p, yaw) in plan.Bales) { var half = Quaternion.Euler(0, yaw, 0) * Vector3.right * 0.65f; bales.Tube(weave, p + Vector3.up * 0.72f - half, p + Vector3.up * 0.72f + half, 0.75f, 14); }
                foreach (var f in bales.Build(t, "Hay bales").GetComponentsInChildren<MeshFilter>(true)) { f.gameObject.layer = 0; mine.Add(f.sharedMesh); }
                if (Full()) { yield return null; clock.Restart(); }
            }
            built = true; Report = $"{plan.Sheets.Count} pieces of land, {points / 1000}k points, {plan.Planted} far trees, {plan.Groves.Count} groves, {plan.Farms.Count} farms, {plan.Bales.Count} bales";
            Debug.Log("[PocketPet] Beyond the map: " + Report);
        }

        public static bool Built => built;

        /// A farm: a big barn with its silos, the house, a machine shed, a wind pump and a fenced yard.
        static GameObject Farm(Transform parent, int kind)
        {
            var k = new Kit(); Material M(string set, string hex) => Surf.Get(set, hex); Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            var red = M("planks", kind == 0 ? "#8E3B30" : "#D8D3C6"); var trim = Shapes.Mat(Shapes.Hex("#EFEBE0"), 0.2f); var tin = M("corrugated", kind == 0 ? "#9AA0A4" : "#7B4A3C"); var stone = M("ashlar", "#A39A8B"); var dark = Shapes.Mat(Shapes.Hex("#2C2A28"), 0.3f);
            var yard = M("gravel", "#A89F8E"); var wood = M("timber", "#8A6B4B"); var steel = M("corrugated", "#C3C8CB"); var siding = M("siding", kind == 0 ? "#F1EEE6" : "#B9CBD3"); var roof = M("shingle", "#5B5550"); var glass = Shapes.Mat(Shapes.Hex("#24323E"), 0.92f);
            k.Box(yard, V(0, -1.4f, 0), V(58, 2.9f, 46));                               // the yard, built up level over the slope
            // The barn: stone foot, boards, a steep tin roof, tall doors with their braces, a loft door and a row of windows.
            k.Block(stone, V(-13, 0, 6), V(13, 0.9f, 22)); k.Block(red, V(-13, 0.9f, 6), V(12.6f, 5.2f, 21.6f)); k.Gable(tin, red, V(-13, 6.1f, 6), 21.6f, 12.6f, 4.6f, 90, 0.7f);
            foreach (int e in new[] { -1, 1 })
            {
                float z = 6 + e * 10.85f; k.Box(trim, V(-13, 2.35f, z), V(5.4f, 4.7f, 0.1f)); k.Box(red, V(-13, 2.3f, z + e * 0.06f), V(5.0f, 4.4f, 0.1f)); k.Box(trim, V(-13, 2.3f, z + e * 0.12f), V(0.16f, 4.4f, 0.08f));
                foreach (int s in new[] { -1, 1 }) foreach (int d in new[] { -1, 1 }) k.Tube(trim, V(-13 + s * 0.1f, 2.3f - d * 2.1f, z + e * 0.13f), V(-13 + s * 2.45f, 2.3f + d * 2.1f, z + e * 0.13f), 0.07f, 4);
                k.Box(trim, V(-13, 7.4f, z), V(1.9f, 2.2f, 0.1f)); k.Box(dark, V(-13, 7.4f, z + e * 0.06f), V(1.5f, 1.8f, 0.06f));
                foreach (int s in new[] { -1, 1 }) { k.Box(trim, V(-13 + s * 6.32f, 3.5f, z), V(0.24f, 5.2f, 0.12f)); for (int q = 0; q < 5; q++) { float wz = 6 + (q - 2) * 4; if (e < 0) continue; k.Box(trim, V(-13 + s * 6.33f, 3.6f, wz), V(0.1f, 1.4f, 1.5f)); k.Box(glass, V(-13 + s * 6.37f, 3.6f, wz), V(0.08f, 1.1f, 1.2f)); k.Box(trim, V(-13 + s * 6.4f, 3.6f, wz), V(0.08f, 1.1f, 0.07f)); } }
            }
            for (int q = 0; q < 2; q++) { float z = 6 + (q * 2 - 1) * 5; k.Block(red, V(-13, 10.3f, z), V(1.3f, 1.1f, 1.3f)); k.Gable(tin, red, V(-13, 11.4f, z), 1.3f, 1.3f, 0.6f, 90, 0.15f); }
            // Silos with their hoops and the pipe up the side.
            for (int q = 0; q < 2; q++)
            {
                var c = V(-23.4f, 0, 12 - q * 6.4f); float high = 13 - q * 2.2f; k.Cyl(stone, c, 2.6f, 0.7f, 20); k.Cyl(steel, c, 2.45f, high, 20, false); k.Dome(steel, c + Vector3.up * high, 2.5f, 1.5f, 20, 5);
                for (float y = 1.6f; y < high; y += 1.5f) k.Cyl(tin, c + Vector3.up * y, 2.52f, 0.08f, 20, false); k.Tube(tin, c + V(2.6f, 0.4f, 0), c + V(2.6f, high + 0.8f, 0), 0.16f, 6);
            }
            // The house: two floors, a wing, a porch on posts, windows with frames, a chimney.
            var h = V(15, 0, 10); k.Block(stone, h, V(10.6f, 0.6f, 8.6f)); k.Block(siding, h + V(0, 0.6f, 0), V(10.2f, 5.6f, 8.2f)); k.Gable(roof, siding, h + V(0, 6.2f, 0), 10.2f, 8.2f, 3, 0, 0.5f);
            k.Block(siding, h + V(7.4f, 0.3f, 0.8f), V(4.8f, 3, 6)); k.Gable(roof, siding, h + V(7.4f, 3.3f, 0.8f), 4.8f, 6, 1.9f, 0, 0.4f); k.Block(stone, h + V(-3.2f, 6, 1.6f), V(0.9f, 4.2f, 0.9f));
            k.Block(wood, h + V(0, 0, -5.4f), V(10.2f, 0.55f, 2.6f)); k.Box(roof, h + V(0, 3.25f, -5.4f), V(10.8f, 0.14f, 3.1f), Quaternion.Euler(-9, 0, 0), new Vector2(0.5f, 0.5f)); for (int q = 0; q < 5; q++) k.Block(trim, h + V(-4.8f + q * 2.4f, 0.55f, -6.5f), V(0.16f, 2.5f, 0.16f));
            foreach (int e in new[] { -1, 1 }) for (int fl = 0; fl < 2; fl++) for (int q = 0; q < 4; q++)
            {
                if (e < 0 && fl == 0 && q == 1) { k.Box(trim, h + V(-3.6f + q * 2.4f, 1.75f, -4.13f), V(1.3f, 2.4f, 0.08f)); k.Box(M("planks", "#3F5B4C"), h + V(-3.6f + q * 2.4f, 1.7f, -4.17f), V(1.05f, 2.2f, 0.08f)); continue; }
                var c = h + V(-3.6f + q * 2.4f, 2.1f + fl * 2.7f, e * 4.13f); k.Box(trim, c, V(1.3f, 1.6f, 0.08f)); k.Box(glass, c + V(0, 0, e * 0.03f), V(1.05f, 1.35f, 0.08f)); k.Box(trim, c + V(0, 0, e * 0.06f), V(1.05f, 0.07f, 0.06f));
            }
            // An open shed on posts, with a trailer load of timber under it.
            k.Box(tin, V(11, 4.3f, -13), V(18, 0.12f, 8.6f), Quaternion.Euler(6, 0, 0), new Vector2(0.5f, 0.5f)); for (int q = 0; q < 5; q++) foreach (int e in new[] { -1, 1 }) k.Block(wood, V(2.6f + q * 4.2f, 0, -13 + e * 3.8f), V(0.24f, 4.1f - e * 0.35f, 0.24f));
            k.Box(red, V(11, 2, -9.1f - 8), V(17.6f, 4, 0.12f)); for (int q = 0; q < 3; q++) for (int r = 0; r < 3 - q; r++) k.Tube(wood, V(6.5f, 0.5f + q * 0.8f, -14.4f + r * 0.95f + q * 0.47f), V(12.5f, 0.5f + q * 0.8f, -14.4f + r * 0.95f + q * 0.47f), 0.45f, 9);
            // The wind pump.
            var m0 = V(25, 0, -17); foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) { k.Tube(steel, m0 + V(a * 1.4f, 0, b * 1.4f), m0 + V(a * 0.15f, 10, b * 0.15f), 0.06f, 5); for (int q = 1; q < 4; q++) { float s0 = Mathf.Lerp(1.4f, 0.15f, q / 4f); k.Tube(steel, m0 + V(-s0, q * 2.5f, b * s0), m0 + V(s0, q * 2.5f, b * s0), 0.04f, 4); } }
            for (int q = 0; q < 14; q++) { var r = Quaternion.Euler(0, 0, q * 360f / 14); k.Box(steel, m0 + V(0, 10.3f, -0.5f) + r * V(0, 0.95f, 0), V(0.3f, 1.2f, 0.03f), r * Quaternion.Euler(0, 24, 0), new Vector2(0.5f, 0.5f)); } k.Box(steel, m0 + V(0, 10.3f, 1.2f), V(0.04f, 0.8f, 1.2f)); k.Tube(steel, m0 + V(0, 10.3f, -0.5f), m0 + V(0, 10.3f, 1), 0.05f, 5);
            // Rails round the yard.
            void Rail(Vector3 a, Vector3 b) { int n = Mathf.RoundToInt((b - a).magnitude / 2.9f); for (int q = 0; q <= n; q++) k.Block(trim, Vector3.Lerp(a, b, q / (float)n), V(0.14f, 1.3f, 0.14f)); foreach (float y in new[] { 0.5f, 0.85f, 1.2f }) k.Tube(trim, a + Vector3.up * y, b + Vector3.up * y, 0.05f, 4); }
            Rail(V(-28.4f, 0, -22.4f), V(-6, 0, -22.4f)); Rail(V(2, 0, -22.4f), V(28.4f, 0, -22.4f)); Rail(V(28.4f, 0, -22.4f), V(28.4f, 0, 22.4f)); Rail(V(28.4f, 0, 22.4f), V(-28.4f, 0, 22.4f)); Rail(V(-28.4f, 0, 22.4f), V(-28.4f, 0, -22.4f));
            return k.Build(parent, "Farm " + kind);
        }
    }
}
