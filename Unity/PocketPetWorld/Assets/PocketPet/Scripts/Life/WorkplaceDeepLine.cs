using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Deep Line: one long silver car, the same both ways round, that runs from the Ark to a door in the mountain
    /// over Pinecrest, to Silver Bay and to your own vault. Its stations are all built here: the big one outside the
    /// blast door, and the small one at the other end, which wears the name and the colors of wherever you went.
    public partial class Workplace
    {
        public const float StopW = 84, StopD = 21, DeepZ = 4.9f, TrainAway = 44;

        /// One end of the line: what the wall says and shows.
        public class DeepEnd { public string Key, Name, Sub, Door, Hex, Icon; }
        public static readonly DeepEnd[] DeepEnds =
        {
            new DeepEnd { Key = "ark", Name = "THE ARK", Sub = "END OF THE WORLD, NORTH SIDE", Door = "", Hex = "#6A4FA0", Icon = "shield" },
            new DeepEnd { Key = "pine", Name = "PINECREST", Sub = "INSIDE THE MOUNTAIN", Door = "A STEEL DOOR  ·  THEN SNOW", Hex = "#2F6B55", Icon = "snow-capped-mountain" },
            new DeepEnd { Key = "bay", Name = "SILVER BAY", Sub = "UNDER CLIFF RIDGE", Door = "PUMP ROOM 9  ·  THEN THE CITY", Hex = "#2A6A94", Icon = "cityscape" },
            new DeepEnd { Key = "vault", Name = "PRIVATE", Sub = "NOBODY ELSE HAS THIS STOP", Door = "YOUR VAULT", Hex = "#A5803A", Icon = "bank" },
            new DeepEnd { Key = "zero", Name = "ZERO", Sub = "END OF THE LINE", Door = "NO PASSENGERS", Hex = "#3A4353", Icon = "night-with-stars" },
        };
        public static DeepEnd DeepTo(string key) => System.Array.Find(DeepEnds, e => e.Key == key);
        /// Which end the small station is built as. Set before it's built.
        public static string DeepStop = "pine";
        public DeepEnd End { get; private set; }

        // ---------- The car ----------

        /// The car standing in this place, its middle on the floor. It points along yaw 90 in a station, 0 in the tunnel.
        public Transform DeepCar { get; private set; }
        readonly Transform[,] carDoors = new Transform[2, 2];
        Vector3 trainStop, trainDark;

        /// Half the outline of the body: how far out and how high, from the skirt to the roof.
        static readonly (float x, float y)[] CarRib = { (1.2f, -0.85f), (1.5f, -0.5f), (1.56f, 0f), (1.56f, 0.92f), (1.51f, 1.95f), (1.28f, 2.42f), (0.72f, 2.7f), (0, 2.78f) };
        const float CarMid = 6.4f, CarNose = 9.6f;

        IEnumerator PutTrain(Vector3 stop, Vector3 dark, float yaw)
        {
            trainStop = stop; trainDark = dark; DeepCar = new GameObject("Deep Line car").transform; DeepCar.SetParent(root, false); DeepCar.SetPositionAndRotation(stop, Quaternion.Euler(0, yaw, 0));
            var pearl = Shapes.Mat(Shapes.Hex("#DEDBD2"), 0.82f); var skirt = Shapes.Mat(Shapes.Hex("#262B31"), 0.6f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var black = Shapes.Mat(Shapes.Hex("#0D1115"), 0.92f); var glass = Town.Fit.HouseGlass; var white = Shapes.Glow(Shapes.Hex("#F6FAFF")); var red = Shapes.Glow(Shapes.Hex("#E5382E")); var line = Shapes.Glow(Shapes.Hex("#58E0B4"));
            // Along the car: a nose, windows between pillars, the doors, windows, the other nose.
            var at = new List<float> { -CarNose, -9.25f, -8.6f, -7.6f, -CarMid }; var open = new HashSet<int>(); int door = -1;
            for (float z = -CarMid; z < CarMid - 0.1f; z += 1.6f) { bool d = Mathf.Abs(z + 0.8f) < 0.1f; if (d) door = at.Count - 1; else open.Add(at.Count); if (d) at.Add(z + 1.6f); else { at.Add(z + 0.12f); at.Add(z + 1.48f); at.Add(z + 1.6f); } }
            at.AddRange(new[] { 7.6f, 8.6f, 9.25f, CarNose }); int n = at.Count, h = CarRib.Length, c = h * 2 - 1;
            (float w, float t) Taper(float z) { float a = Mathf.InverseLerp(CarMid, CarNose, Mathf.Abs(z)); float q = Mathf.Sqrt(Mathf.Max(0.004f, 1 - a * a)); return (Mathf.Lerp(0.14f, 1, q), Mathf.Lerp(0.06f, 1, Mathf.Pow(q, 1.25f))); }
            Vector3 Rib(int i, int j, float grow) { var (x, y) = j < h ? CarRib[j] : CarRib[c - 1 - j]; float s = j < h ? 1 : -1; var (w, t) = Taper(at[i]); return V(s * x * w * grow, 0.35f + (y - 0.35f) * t * (grow < 1 && y > 1 ? 0.985f : 1), at[i]); }
            var g = new Vector3[n, c]; for (int i = 0; i < n; i++) for (int j = 0; j < c; j++) g[i, j] = Rib(i, j, 1);
            bool Side(int j, int a, int b) { int m = j < h - 1 ? j : c - 2 - j; return m >= a && m <= b; }
            var k = new Kit();
            k.Sheet(g, (i, j) =>
            {
                bool nose = i < 4 || i >= n - 5; if (i == door && Side(j, 2, 3)) return null; if (open.Contains(i) && Side(j, 3, 3)) return glass;
                if (nose) { int e = i < 4 ? i : n - 2 - i; if (e >= 1 && e <= 2 && Side(j, 4, 6)) return black; }
                return Side(j, 0, 1) ? skirt : pearl;
            });
            foreach (int e in new[] { 0, n - 1 }) { var m = V(0, 0.35f, at[e] * 1.004f); for (int j = 0; j + 1 < c; j++) { k.Tri(skirt, m, g[e, j], g[e, j + 1], Vector2.zero, Vector2.up, Vector2.one); k.Tri(skirt, m, g[e, j + 1], g[e, j], Vector2.zero, Vector2.one, Vector2.up); } }
            yield return null;
            // Trim: a bronze line under the glass, a thread of green light at the floor, lamps at both ends.
            foreach (var s in new[] { -1, 1 })
            {
                foreach (var (a, b) in new[] { (-CarMid, -0.8f), (0.8f, CarMid) }) { k.Tube(bronze, V(s * 1.575f, 0.8f, a), V(s * 1.575f, 0.8f, b), 0.018f, 6); k.Tube(line, V(s * 1.565f, 0.06f, a), V(s * 1.565f, 0.06f, b), 0.014f, 6); }
                foreach (var e in new[] { -1, 1 }) { k.Tube(e > 0 ? white : red, V(s * 0.78f, 0.62f, e * 8.7f), V(s * 0.6f, 0.6f, e * 9.12f), 0.07f, 10); k.Tube(bronze, V(s * 1.56f, 0.8f, e * CarMid), V(s * 1.15f, 0.74f, e * 8.3f), 0.018f, 6); k.Box(bronze, V(s * 1.55f, 1.0f, e * 0.82f), V(0.05f, 1.98f, 0.05f), 0, 0.5f, true, true); } k.Box(bronze, V(s * 1.52f, 1.98f, 0), V(0.06f, 0.05f, 1.7f), 0, 0.5f, true, true);
            }
            foreach (var z in new[] { -5f, 5f }) k.Box(skirt, V(0, 2.78f, z), V(0.9f, 0.1f, 1.6f), 0, 0.5f, true, true);
            var body = k.BuildSteps(DeepCar, "Body", true, true); while (body.MoveNext()) yield return null; yield return null;
            // Inside: cream leather, walnut, a carpet you could lose a shoe in.
            k = new Kit(); var cream = Shapes.Mat(Shapes.Hex("#E7DFCE"), 0.35f); var walnut = Look.Wood("#5A3823", 1); var carpet = Surf.Get("carpet", "#2F4A44", 1); var warm = Shapes.Glow(Shapes.Hex("#FFE6BC"));
            var inner = new Vector3[n - 8, c]; for (int i = 4; i < n - 4; i++) for (int j = 0; j < c; j++) inner[i - 4, c - 1 - j] = Rib(i, j, 0.965f);
            k.Sheet(inner, (i, q) => { int j = c - 2 - q; i += 4; if (i == door && Side(j, 2, 3) || Side(j, 0, 1)) return null; if (Side(j, 3, 3) && open.Contains(i)) return null; return Side(j, 2, 2) ? Shapes.Mat(Shapes.Hex("#5F4029"), 0.4f) : cream; });
            k.Box(carpet, V(0, -0.03f, 0), V(3.06f, 0.06f, CarMid * 2), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#C7A15A"), 0.3f), V(0, 0.003f, 0), V(0.06f, 0.006f, CarMid * 2 - 0.4f), 0, 0.5f);
            foreach (var e in new[] { -1, 1 })
            {
                int rib = e < 0 ? 4 : n - 5; for (int j = 0; j < c; j++) { Vector3 a = Rib(rib, j, 0.985f), b = Rib(rib, (j + 1) % c, 0.985f), m = V(0, 0.9f, a.z); a.z = b.z = m.z = e * (CarMid - 0.03f); if (e < 0) (a, b) = (b, a); k.Tri(walnut, m, b, a, new Vector2(m.x, m.y) * 0.5f, new Vector2(b.x, b.y) * 0.5f, new Vector2(a.x, a.y) * 0.5f); } k.Box(bronze, V(0, 1.55f, e * (CarMid - 0.075f)), V(1.1f, 0.8f, 0.03f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#24443C"), 0.3f), V(0, 1.55f, e * (CarMid - 0.095f)), V(1.0f, 0.7f, 0.02f), 0, 0.5f, true, true); Lizard(k, bronze, V(0, 1.55f, e * (CarMid - 0.112f)), Quaternion.Euler(0, e > 0 ? 180 : 0, 0), 0.6f);
                foreach (var s in new[] { -1, 1 }) { k.Box(walnut, V(s * 1.05f, 0.45f, e * (CarMid - 0.32f)), V(0.7f, 0.9f, 0.5f), 0, 0.5f, true, true); k.Cyl(Shapes.Mat(Shapes.Hex("#3D7A5C"), 0.85f), V(s * 1.0f, 0.9f, e * (CarMid - 0.35f)), 0.05f, 0.2f, 10); k.Cyl(Shapes.Mat(Shapes.Hex("#7A2F2A"), 0.85f), V(s * 1.16f, 0.9f, e * (CarMid - 0.28f)), 0.045f, 0.24f, 10); k.Tube(warm, V(s * 0.62f, 2.56f, e * 0.9f), V(s * 0.62f, 2.56f, e * (CarMid - 0.2f)), 0.022f, 6); }
            }
            // Two armchairs facing each other over a table, four times.
            foreach (var e in new[] { -1, 1 }) foreach (var s in new[] { -1, 1 })
            {
                foreach (var (z, way) in new[] { (1.75f, 1), (4.75f, -1) })
                {
                    float y = e * way > 0 ? 0 : 180; var q = Quaternion.Euler(0, y, 0); Vector3 A(float x, float yy, float zz) => V(s * 0.92f, 0, e * z) + q * V(x, yy, zz); k.Cyl(bronze, A(0, 0, 0), 0.24f, 0.04f, 18); k.Cyl(bronze, A(0, 0.04f, 0), 0.05f, 0.26f, 10);
                    k.Box(cream, A(0, 0.38f, 0.02f), V(0.66f, 0.17f, 0.6f), y, 0.5f, true, true); k.Box(cream, A(0, 0.8f, -0.3f), V(0.66f, 0.78f, 0.15f), q * Quaternion.Euler(-9, 0, 0), Vector2.one, true, true); k.Box(cream, A(0, 1.2f, -0.38f), V(0.4f, 0.2f, 0.13f), q * Quaternion.Euler(-9, 0, 0), Vector2.one, true, true);
                    foreach (var a in new[] { -1, 1 }) { k.Box(cream, A(a * 0.36f, 0.56f, 0), V(0.1f, 0.12f, 0.54f), y, 0.5f, true, true); k.Box(walnut, A(a * 0.36f, 0.42f, 0), V(0.05f, 0.18f, 0.5f), y, 0.5f, true, true); } for (int i = 0; i < 3; i++) k.Box(Shapes.Mat(Shapes.Hex("#CBBFA6"), 0.3f), A(0, 0.62f + i * 0.17f, -0.205f + i * -0.027f), V(0.6f, 0.012f, 0.02f), y, 0.5f, true, true);
                }
                float tz = e * 3.25f; k.Box(walnut, V(s * 1.08f, 0.68f, tz), V(0.8f, 0.05f, 0.85f), 0, 0.5f, true, true); k.Cyl(bronze, V(s * 1.0f, 0, tz), 0.05f, 0.66f, 10); k.Cyl(bronze, V(s * 1.0f, 0, tz), 0.2f, 0.03f, 16); k.Cyl(bronze, V(s * 1.3f, 0.705f, tz), 0.05f, 0.02f, 12); k.Cyl(bronze, V(s * 1.3f, 0.72f, tz), 0.012f, 0.18f, 8); k.Cyl(warm, V(s * 1.3f, 0.88f, tz), 0.1f, 0.12f, 14, true, 0.5f, 0.06f); foreach (var d in new[] { -0.22f, 0.22f }) k.Cyl(Shapes.Mat(Shapes.Hex("#C98A3C"), 0.9f), V(s * 0.86f, 0.705f, tz + d), 0.035f, 0.09f, 12); yield return null;
            }
            var bs = k.BuildSteps(DeepCar, "Cabin", false, true); while (bs.MoveNext()) yield return null;
            // The doors: two leaves a side, sliding apart along the car.
            for (int s = 0; s < 2; s++) for (int e = 0; e < 2; e++)
            {
                float x = (s == 0 ? -1 : 1) * 1.57f, z = (e == 0 ? -1 : 1) * 0.4f; k = new Kit(); k.Box(pearl, V(0, 0.46f, 0), V(0.04f, 0.94f, 0.8f), 0, 0.5f, true, true); k.Box(pearl, V(0, 1.87f, 0), V(0.04f, 0.16f, 0.8f), 0, 0.5f, true, true); foreach (var o in new[] { -0.35f, 0.35f }) k.Box(pearl, V(0, 1.36f, o), V(0.04f, 0.88f, 0.1f), 0, 0.5f, true, true); k.Box(glass, V(0, 1.36f, 0), V(0.012f, 0.86f, 0.6f)); foreach (var o in new[] { -0.03f, 0.03f }) k.Tube(bronze, V(o, 0.7f, -z * 0.7f), V(o, 1.3f, -z * 0.7f), 0.014f, 6);
                var t = new GameObject("Car door").transform; t.SetParent(DeepCar, false); t.localPosition = V(x, 0, z); k.Build(t, "Leaf", false).transform.localPosition = Vector3.zero; carDoors[s, e] = t;
            }
            foreach (var z in new[] { -3.4f, 3.4f }) { var l = UnderLamp(0, 0, 0, "#FFE2B4", 5.5f, 2.6f); l.transform.SetParent(DeepCar, false); l.transform.localPosition = V(0, 2.2f, z); }
        }

        /// The doors on one side (-1 or +1 across the car): 0 shut, 1 open.
        public void TrainDoors(int side, float open) { int s = side < 0 ? 0 : 1; for (int e = 0; e < 2; e++) { var p = carDoors[s, e].localPosition; float w = e == 0 ? -1 : 1; carDoors[s, e].localPosition = V((side < 0 ? -1 : 1) * (1.57f + 0.05f * Mathf.Min(1, open * 6)), 0, w * (0.4f + 0.76f * Mathf.SmoothStep(0, 1, open))); } }
        /// 0 at the platform, 1 gone into the dark.
        public void MoveTrain(float t) => DeepCar.position = Vector3.Lerp(trainStop, trainDark, t);
        /// Your armchair when you're heading along yaw.
        public Vector3 TrainSeat(float yaw) => DeepCar.position + Quaternion.Euler(0, yaw, 0) * V(-0.92f, 0.47f, -4.7f);
        /// Where you step across the edge, and the middle of the aisle.
        public Vector3 TrainStep => Flat5(trainStop) + V(0, 0, 2.6f);
        public Vector3 TrainAisle => Flat5(trainStop);
        static Vector3 Flat5(Vector3 p) => new Vector3(p.x, 0, p.z);

        // ---------- A station ----------

        /// Half the hall across the tracks: how the vault runs, from the wall behind the train to the platform's own wall.
        float VaultY(float z, float z1, float spring, float crown) { float u = (z - 2) / (z1 - 2) * 2 - 1; return spring + Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) * (crown - spring); }

        /// The hall of a Deep Line station: a trench with one steel beam in it, a platform, a tiled vault. dir is the way the
        /// line runs on (+1 toward larger x). The wall behind the platform is left to whoever calls.
        IEnumerator DeepHall(float x0, float x1, float z1, float spring, float crown, int dir, float stop, DeepEnd end, float floorTo = 0)
        {
            var tile = Look.Tile("#E4DFD0", "#B4AC98", 2.5f); var band = Look.Tile(end.Hex, "#1D2A2A", 2.5f); var stone = Surf.Get("marble", "#C9C0AC", 1); var dark = Surf.Get("concrete", "#4B4F54", 1); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var steel = Shapes.Mat(Shapes.Hex("#AEB5BB"), 0.8f); var edge = Shapes.Glow(Shapes.Hex("#58E0B4")); var warm = Shapes.Glow(Shapes.Hex("#FFE9C4")); var black = Shapes.Mat(Shapes.Hex("#050505"), 0.05f); float len = x1 - x0, mid = (x0 + x1) / 2;
            Look.Ground(root, new Rect(O.x + x0, O.z + 7, len, (floorTo > 0 ? floorTo : z1) - 7), 0, stone, "Platform"); yield return null; var k = new Kit();
            // The trench: the car floats over a beam. Nothing touches it.
            float far = dir > 0 ? x1 + TrainAway : x0 - TrainAway + 6, tx0 = Mathf.Min(x0 - 5, far), tx1 = Mathf.Max(x1 + 5, far); tx0 = Mathf.Max(tx0, 0.2f); tx1 = Mathf.Min(tx1, W - 0.2f); float tl = tx1 - tx0, tm = (tx0 + tx1) / 2;
            k.Box(dark, P(tm, -1.35f, 4.6f), V(tl, 0.1f, 5.6f), 0, 0.5f); k.Box(steel, P(tm, -1.12f, DeepZ), V(tl, 0.36f, 0.7f), 0, 0.5f); foreach (var s in new[] { -0.5f, 0.5f }) k.Box(edge, P(tm, -1.26f, DeepZ + s), V(tl, 0.03f, 0.04f), 0, 0.5f); for (float x = tx0 + 1; x < tx1; x += 2.5f) k.Box(dark, P(x, -1.2f, DeepZ), V(0.5f, 0.24f, 1.6f), 0, 0.5f);
            k.Box(dark, P(tm, -0.66f, 6.95f), V(tl, 1.32f, 0.1f), 0, 0.5f); k.Box(Shapes.Mat(Shapes.Hex("#EDE8DA"), 0.3f), P(mid, 0.012f, 7.16f), V(len, 0.05f, 0.5f), 0, 0.5f); k.Box(edge, P(mid, 0.04f, 7.0f), V(len, 0.012f, 0.05f), 0, 0.5f); yield return null;
            // The wall behind the train, and the vault over everything.
            const int n = 14; float step = 4; int cells = Mathf.RoundToInt(len / step); step = len / cells;
            k.Box(tile, P(mid, (spring - 1.3f) / 2, 1.95f), V(len, spring + 1.3f, 0.1f), 0, 0.5f); k.Box(band, P(mid, 0.55f, 2.012f), V(len, 0.5f, 0.03f), 0, 0.5f); k.Box(bronze, P(mid, 0.84f, 2.03f), V(len, 0.05f, 0.05f), 0, 0.5f, true, true); k.Box(bronze, P(mid, spring, 2.06f), V(len, 0.12f, 0.14f), 0, 0.5f, true, true); k.Box(bronze, P(mid, spring, z1 - 0.06f), V(len, 0.12f, 0.14f), 0, 0.5f, true, true);
            float Z(int i) => Mathf.Lerp(2, z1, (1 - Mathf.Cos(i * Mathf.PI / n)) / 2); Vector3 Q(int i, float x) { float z = Z(i), a = i * Mathf.PI / n; return P(x, spring + Mathf.Sin(a) * (crown - spring), z); }
            for (int q = 0; q < cells; q++) { float a = x0 + q * step, b = a + step; for (int i = 0; i < n; i++) k.Quad(tile, Q(i, a), Q(i, b), Q(i + 1, b), Q(i + 1, a), new Vector2(a, i) * 0.5f, new Vector2(b, i) * 0.5f, new Vector2(b, i + 1) * 0.5f, new Vector2(a, i + 1) * 0.5f); if (q % 4 == 3) yield return null; }
            for (int q = 0; q <= cells; q++) { float x = Mathf.Clamp(x0 + q * step, x0 + 0.1f, x1 - 0.1f); for (int i = 0; i < n; i++) { Vector3 a = Q(i, x), b = Q(i + 1, x), m = (a + b) / 2; k.Box(q % 2 == 0 ? bronze : band, m + Vector3.down * 0.06f, V(0.22f, 0.16f, (b - a).magnitude * 1.04f), Quaternion.LookRotation(b - a), Vector2.one * 0.5f, true, true); } k.Box(q % 2 == 0 ? bronze : band, P(x, spring / 2, 2.05f), V(0.22f, spring, 0.12f), 0, 0.5f); if (q % 4 == 3) yield return null; }
            // Two rows of lamps hung under the vault.
            foreach (var z in new[] { 7.6f, z1 - 3.2f }) for (float x = x0 + step; x < x1 - 1; x += step * 2) { float y = VaultY(z, z1, spring, crown); k.Tube(bronze, P(x, y, z), P(x, spring - 0.55f, z), 0.014f, 6); k.Cyl(bronze, P(x, spring - 0.6f, z), 0.2f, 0.08f, 16, true, 0.5f, 0.05f); Ball(k, warm, P(x, spring - 0.78f, z), 0.2f, 14); }
            for (float x = x0 + step * 1.5f; x < x1 - 2; x += step * 2.5f) UnderLamp(x, spring - 1.0f, z1 - 4.4f, "#FFE8C6", 15, 9); for (float x = x0 + step; x < x1; x += step * 3) UnderLamp(x, 3.0f, 3.1f, "#E8F2FF", 9, 4); yield return null;
            // The end walls, each with the tunnel's mouth in it.
            foreach (var (x, s) in new[] { (x0, -1), (x1, 1) })
            {
                void Wall(float za, float zb, Func5 lo) { int m = zb - za < 6 ? 16 : 12; for (int i = 0; i < m; i++) { float a = Mathf.Lerp(za, zb, i / (float)m), b = Mathf.Lerp(za, zb, (i + 1f) / m); if (s > 0) (a, b) = (b, a); Vector3 A(float z, bool top) => P(x, top ? VaultY(z, z1, spring, crown) + 0.05f : lo(z), z); Vector2 U(Vector3 q) => new Vector2(q.z, q.y) * 0.5f; Vector3 p0 = A(a, false), p1 = A(a, true), p2 = A(b, true), p3 = A(b, false); k.Quad(tile, p0, p1, p2, p3, U(p0), U(p1), U(p2), U(p3)); } }
                float Mouth(float z) { float d = (z - DeepZ) / 2.25f; return Mathf.Abs(d) < 1 ? 1.0f + Mathf.Sqrt(1 - d * d) * 2.5f : -1.3f; } Wall(2, 7.15f, Mouth); Wall(7.15f, z1, _ => 0); k.Box(band, P(x - s * 0.01f, 0.55f, (7.4f + z1) / 2), V(0.05f, 0.5f, z1 - 7.4f), 0, 0.5f);
                for (int i = 0; i < 13; i++) { float a = (i + 0.5f) * Mathf.PI / 13; k.Box(stone, P(x - s * 0.06f, 1.0f + Mathf.Sin(a) * 2.62f, DeepZ - Mathf.Cos(a) * 2.4f), V(0.3f, 0.7f, 0.4f), Quaternion.Euler(a * Mathf.Rad2Deg - 90, 0, 0), Vector2.one * 0.5f, true, true); } foreach (var z in new[] { DeepZ - 2.4f, DeepZ + 2.4f }) k.Box(stone, P(x - s * 0.06f, 0.4f, z), V(0.3f, 1.3f, 0.4f), 0, 0.5f, true, true);
                // The tunnel beyond it: ribs, a cable, a last lamp, and then nothing.
                float e = s == dir ? Mathf.Clamp(x + s * TrainAway, 0.5f, W - 0.5f) : x + s * 4.6f, tw = Mathf.Abs(e - x), c = (x + e) / 2; foreach (var z in new[] { DeepZ - 2.2f, DeepZ + 2.2f }) k.Box(dark, P(c, 1.1f, z), V(tw, 4.9f, 0.1f), 0, 0.5f); k.Box(dark, P(c, 3.5f, DeepZ), V(tw, 0.1f, 4.5f), 0, 0.5f, true, true); k.Box(black, P(e, 1, DeepZ), V(0.1f, 5, 4.6f), 0, 0.5f);
                for (float d = 3; d < tw - 1; d += 6) { float xx = x + s * d; foreach (var z in new[] { DeepZ - 2.1f, DeepZ + 2.1f }) k.Box(steel, P(xx, 1.1f, z), V(0.16f, 4.8f, 0.14f), 0, 0.5f); k.Box(steel, P(xx, 3.38f, DeepZ), V(0.16f, 0.16f, 4.3f), 0, 0.5f, true, true); if (d < 22) k.Box(edge, P(xx, 2.6f, DeepZ - 2.0f), V(0.5f, 0.08f, 0.05f), 0, 0.5f, true, true); }
                yield return null;
            }
            // A glass rail along the edge, open where the doors stop, with a lit gate each side.
            foreach (var (a, b) in new[] { (x0 + 0.1f, stop - 1.2f), (stop + 1.2f, x1 - 0.1f) }) { float w = b - a; k.Box(Town.Fit.HouseGlass, P((a + b) / 2, 0.62f, 7.55f), V(w, 0.98f, 0.014f)); k.Tube(bronze, P(a, 1.14f, 7.55f), P(b, 1.14f, 7.55f), 0.03f, 8); int posts = Mathf.Max(2, Mathf.RoundToInt(w / 2)); for (int i = 0; i <= posts; i++) k.Box(bronze, P(Mathf.Lerp(a, b, i / (float)posts), 0.58f, 7.55f), V(0.05f, 1.14f, 0.05f), 0, 0.5f, true, true); }
            foreach (var s in new[] { -1, 1 }) { k.Box(steel, P(stop + s * 1.24f, 0.75f, 7.55f), V(0.22f, 1.5f, 0.3f), 0, 0.5f, true, true); k.Box(edge, P(stop + s * 1.12f, 0.8f, 7.55f), V(0.02f, 1.2f, 0.1f), 0, 0.5f, true, true); k.Dome(edge, P(stop + s * 1.24f, 1.5f, 7.55f), 0.09f, 0.09f, 12, 4); }
            for (int i = 0; i < 3; i++) k.Box(Shapes.Mat(Shapes.Hex(end.Hex), 0.3f), P(stop, 0.006f, 8.3f + i * 0.42f), V(1.7f - i * 0.4f, 0.012f, 0.16f), 0, 0.5f); yield return null;
            // Benches back to back, and the name of the place, twice, in letters as tall as you.
            foreach (var x in new[] { stop - 9, stop + 9 }) { if (x < x0 + 2 || x > x1 - 2) continue; k.Box(Look.Wood("#5A3823", 1), P(x, 0.45f, 11.5f), V(2.6f, 0.07f, 1.1f), 0, 0.5f, true, true); k.Box(Look.Wood("#5A3823", 1), P(x, 0.8f, 11.5f), V(2.6f, 0.6f, 0.08f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) k.Box(bronze, P(x + s * 1.2f, 0.22f, 11.5f), V(0.08f, 0.44f, 1.0f), 0, 0.5f); Block(V(x, 0, 11.5f), 0, V(2.6f, 0.9f, 1.1f)); }
            var b2 = k.BuildSteps(root, "Station", true, true); while (b2.MoveNext()) yield return null;
            foreach (var x in new[] { stop - 10, stop + 10 }) Sign(P(x, spring - 0.95f, 2.12f), 0, end.Name, end.Hex, 6.4f, 0.95f); for (int i = -1; i < 2; i += 2) Sign(P(stop + i * 5.2f, spring - 0.25f, 7.55f), 180, "DEEP LINE  ·  " + end.Name, "#20262B", 3.6f, 0.42f); for (int i = -1; i < 2; i += 2) Sign(P(stop + i * 5.2f, spring - 0.25f, 7.58f), 0, "DEEP LINE  ·  " + end.Name, "#20262B", 3.6f, 0.42f);
            for (int x = (int)x0; x < x1; x++) for (int z = 7; z < 8; z++) Grid.Block(HouseGrid.ToCell(P(x + 0.5f, 0, z + 0.5f)));
        }
        delegate float Func5(float z);

        // ---------- The small station ----------

        IEnumerator DeepStopSteps()
        {
            End = DeepTo(DeepStop); const float x0 = 46, x1 = 82, z1 = 18; float stop = 62; entryAt = P(stop, 0, 10.5f); centerAt = entryAt;
            CutCells(x0, 7, x1, z1); cutZones.Add((Rect.MinMaxRect(x0, 2, x1, z1), 4.8f)); CutCells(74, 18, 76, 20); cutZones.Add((Rect.MinMaxRect(74, z1 - 0.9f, 76, 20), 2.5f)); CutTheRest();
            var hall = DeepHall(x0, x1, z1, 4.6f, 7.2f, -1, stop, End); while (hall.MoveNext()) yield return null;
            var train = PutTrain(P(stop, 0, DeepZ), P(stop - TrainAway, 0, DeepZ), 90); while (train.MoveNext()) yield return null;
            var art = StopWall(x0, x1, z1); while (art.MoveNext()) yield return null;
            Station(BoxAt("Train", V(stop, 1.2f, 6.4f), V(4, 2.4f, 1.6f)), "train", "The Deep Line", V(stop + 0.5f, 0, 8.5f), 180);
        }

        /// The wall behind the platform: a picture of what's on the other side of it, and the door out.
        IEnumerator StopWall(float x0, float x1, float z1)
        {
            var tile = Look.Tile("#E4DFD0", "#B4AC98", 2.5f); var band = Look.Tile(End.Hex, "#1D2A2A", 2.5f); var bronze = Shapes.Mat(Shapes.Hex("#A87B44"), 0.85f); var steel = Surf.Get("brushed", "#8C949B", 1); var dark = Shapes.Mat(Shapes.Hex("#23282D"), 0.5f); var k = new Kit(); const float d0 = 74, d1 = 76, dh = 2.5f, h = 4.6f;
            foreach (var (a, b) in new[] { (x0, d0), (d1, x1) }) { k.Box(tile, P((a + b) / 2, h / 2, z1 + 0.05f), V(b - a, h, 0.1f), 0, 0.5f); k.Box(band, P((a + b) / 2, 0.55f, z1 - 0.012f), V(b - a, 0.5f, 0.03f), 0, 0.5f); k.Box(bronze, P((a + b) / 2, 0.84f, z1 - 0.03f), V(b - a, 0.05f, 0.05f), 0, 0.5f, true, true); } k.Box(tile, P((d0 + d1) / 2, (dh + h) / 2, z1 + 0.05f), V(d1 - d0, h - dh, 0.1f), 0, 0.5f, true, true);
            // The way out: a short passage and one steel door.
            foreach (var (x, s) in new[] { (d0, -1), (d1, 1) }) { k.Box(steel, P(x + s * 0.05f, dh / 2, z1 + 1), V(0.1f, dh, 2), 0, 0.5f); k.Box(bronze, P(x + s * 0.09f, dh / 2, z1 - 0.05f), V(0.18f, dh, 0.14f), 0, 0.5f, true, true); } k.Box(bronze, P(75, dh + 0.09f, z1 - 0.05f), V(2.4f, 0.18f, 0.16f), 0, 0.5f, true, true); k.Box(steel, P(75, dh + 0.05f, z1 + 1), V(2.2f, 0.1f, 2), 0, 0.5f, true, true); Look.Ground(root, new Rect(O.x + d0, O.z + z1, 2, 2), 0.002f, Surf.Get("slabs", "#8E8A80", 1), "Passage");
            k.Box(dark, P(75, 1.22f, z1 + 1.96f), V(2, 2.44f, 0.08f), 0, 0.5f); k.Box(steel, P(75, 1.1f, z1 + 1.9f), V(1.2f, 2.16f, 0.07f), 0, 0.5f, true, true); foreach (var y in new[] { 0.35f, 1.1f, 1.85f }) k.Box(dark, P(75, y, z1 + 1.855f), V(1.1f, 0.1f, 0.03f), 0, 0.5f, true, true); k.Tube(bronze, P(75.4f, 0.95f, z1 + 1.8f), P(75.4f, 1.3f, z1 + 1.8f), 0.02f, 8); k.Box(Shapes.Glow(Shapes.Hex("#58E07A")), P(75, 2.32f, z1 + 1.9f), V(0.7f, 0.12f, 0.03f), 0, 0.5f, true, true); UnderLamp(75, 2.2f, z1 + 0.9f, "#E6FFEC", 5, 2.2f); yield return null;
            // The picture: flat shapes in tile and bronze, sixteen meters of it.
            Material C(string hex, float shine = 0.35f) => Shapes.Mat(Shapes.Hex(hex), shine); float m0 = 52, m1 = 71, f = z1 - 0.03f; k.Box(bronze, P((m0 + m1) / 2, 2.55f, f + 0.022f), V(m1 - m0 + 0.24f, 2.84f, 0.05f), 0, 0.5f, true, true);
            void Flat(Material m, float x, float y, float w, float hh, float o) => k.Box(m, P(x, y, f - 0.03f - o), V(w, hh, 0.02f), 0, 0.5f, true, true);
            // Corners go round clockwise as you look at the wall.
            void Peak(Material m, float x, float y, float w, float hh, float o) => k.Tri(m, P(x - w / 2, y, f - 0.045f - o), P(x, y + hh, f - 0.045f - o), P(x + w / 2, y, f - 0.045f - o), Vector2.zero, Vector2.up, Vector2.one);
            var rng = new System.Random(End.Key.Length * 7);
            if (End.Key == "zero")
            {
                // Night: a black jet with its wings out, climbing over a field with a hole in it, and a saucer where the moon should be.
                Flat(C("#141A2A"), 61.5f, 2.55f, 19, 2.6f, 0); for (int i = 0; i < 70; i++) Flat(i % 5 == 0 ? C("#F2E4BC") : C("#8FA7C8"), 52.4f + (float)rng.NextDouble() * 18, 1.9f + (float)rng.NextDouble() * 1.85f, 0.035f, 0.035f, 0.012f); Flat(C("#23402F"), 61.5f, 1.42f, 19, 0.36f, 0.02f); Flat(C("#0C0E12"), 60.4f, 1.585f, 2.8f, 0.05f, 0.03f);
                var jet = C("#07080A", 0.7f); var edge = C("#3A4353", 0.6f); k.Tri(edge, P(58.4f, 2.12f, f - 0.055f), P(64.9f, 3.22f, f - 0.055f), P(61.0f, 1.92f, f - 0.055f), Vector2.zero, Vector2.up, Vector2.one); k.Tri(jet, P(57.9f, 2.5f, f - 0.065f), P(64.8f, 3.2f, f - 0.065f), P(59.4f, 2.05f, f - 0.065f), Vector2.zero, Vector2.up, Vector2.one); k.Tri(jet, P(58.0f, 2.45f, f - 0.075f), P(58.3f, 2.98f, f - 0.075f), P(59.5f, 2.62f, f - 0.075f), Vector2.zero, Vector2.up, Vector2.one);
                for (int i = 0; i < 9; i++) Flat(C(i % 2 == 0 ? "#6FC4FF" : "#2F6BA0"), 57.6f - i * 0.42f, 2.27f - i * 0.045f, 0.3f, 0.05f, 0.04f);
                k.Tube(bronze, P(67.6f, 3.12f, f - 0.04f), P(67.6f, 3.12f, f - 0.07f), 0.52f, 28); k.Tube(C("#141A2A"), P(67.6f, 3.36f, f - 0.07f), P(67.6f, 3.36f, f - 0.076f), 0.5f, 28); Flat(bronze, 67.6f, 3.0f, 1.9f, 0.1f, 0.06f); for (int i = 0; i < 5; i++) Flat(Shapes.Glow(Shapes.Hex("#6FF0CB")), 66.9f + i * 0.35f, 2.99f, 0.08f, 0.04f, 0.075f);
            }
            else if (End.Key == "pine")
            {
                Flat(C("#C9D8DC"), 61.5f, 2.55f, 19, 2.6f, 0); k.Tube(C("#F3E3B4"), P(56.4f, 3.3f, f - 0.03f), P(56.4f, 3.3f, f - 0.05f), 0.42f, 24); var far = C("#8FA7B4"); var near = C("#5B7685"); var snow = C("#F4F6F5");
                for (int i = 0; i < 6; i++) { float x = 53.8f + i * 3.1f, hh = 1.5f + i * 37 % 5 * 0.12f; Peak(far, x, 1.3f, Mathf.Min(4.4f, 2 * Mathf.Min(x - m0, m1 - x)), hh, 0.03f); } for (int i = 0; i < 5; i++) { float x = 54.6f + i * 3.5f, hh = 1.75f + i * 23 % 4 * 0.16f, w = Mathf.Min(4.2f, 2 * Mathf.Min(x - m0, m1 - x)); Peak(near, x, 1.25f, w, hh, 0.05f); Peak(snow, x, 1.25f + hh * 0.66f, w * 0.34f, hh * 0.34f, 0.062f); }
                for (int i = 0; i < 26; i++) { float x = 52.5f + i * 0.72f, s = 0.55f + (float)rng.NextDouble() * 0.5f; for (int j = 0; j < 3; j++) Peak(C(i % 3 == 0 ? "#234B3D" : "#2F6B55"), x, 1.25f + j * s * 0.32f, s * (0.8f - j * 0.18f), s * 0.6f, 0.075f + j * 0.006f + i % 2 * 0.012f); }
            }
            else if (End.Key == "bay")
            {
                Flat(C("#E3C9A2"), 61.5f, 2.95f, 19, 1.8f, 0); Flat(C("#2A6A94", 0.6f), 61.5f, 1.65f, 19, 0.8f, 0.01f); k.Tube(C("#F2E4BC"), P(65.8f, 3.0f, f - 0.03f), P(65.8f, 3.0f, f - 0.05f), 0.6f, 28);
                for (int i = 0; i < 24; i++) { float x = 61.5f + i * 0.38f, hh = 0.5f + (float)rng.NextDouble() * 1.3f; Flat(C(i % 3 == 0 ? "#55788C" : i % 3 == 1 ? "#6F93A3" : "#44606F"), x, 2.04f + hh / 2, 0.34f, hh, 0.02f + i % 3 * 0.008f); } var red = C("#B4503A"); foreach (var x in new[] { 54.6f, 59.4f }) Flat(red, x, 2.45f, 0.18f, 1.7f, 0.05f); Flat(red, 57, 2.02f, 10, 0.1f, 0.06f); for (int i = 0; i < 12; i++) { float u = i / 12f, v = (i + 1) / 12f; float Y(float t) => 2.3f + Mathf.Pow(2 * t - 1, 2) * 0.95f; k.Tube(red, P(54.6f + u * 4.8f, Y(u), f - 0.09f), P(54.6f + v * 4.8f, Y(v), f - 0.09f), 0.02f, 5); k.Tube(red, P(54.6f + v * 4.8f, Y(v), f - 0.09f), P(54.6f + v * 4.8f, 2.04f, f - 0.09f), 0.009f, 4); }
                for (int i = 0; i < 40; i++) Flat(C("#9CC4D6"), 52.4f + (float)rng.NextDouble() * 18, 1.35f + (float)rng.NextDouble() * 0.6f, 0.5f, 0.02f, 0.03f);
            }
            else
            {
                Flat(C("#17191D", 0.6f), 61.5f, 2.55f, 19, 2.6f, 0); for (int i = 0; i < 9; i++) for (int j = 0; j < 5; j++) { float x = 53.1f + i * 2.1f + j % 2 * 1.05f, y = 1.45f + j * 0.55f; if (x > 70.7f) continue; k.Tube(j % 2 == 0 ? bronze : C("#C9A24A", 0.85f), P(x, y, f - 0.045f), P(x, y, f - 0.07f), 0.2f, 6); k.Tube(C("#17191D", 0.6f), P(x, y, f - 0.07f), P(x, y, f - 0.076f), 0.14f, 6); } k.Tube(bronze, P(61.5f, 2.55f, f - 0.05f), P(61.5f, 2.55f, f - 0.14f), 0.95f, 36); k.Tube(C("#17191D", 0.6f), P(61.5f, 2.55f, f - 0.14f), P(61.5f, 2.55f, f - 0.15f), 0.84f, 36); k.Tube(bronze, P(61.5f, 2.55f, f - 0.14f), P(61.5f, 2.55f, f - 0.2f), 0.3f, 24); for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 2 / 5; k.Tube(bronze, P(61.5f, 2.55f, f - 0.18f), P(61.5f + Mathf.Cos(a) * 0.72f, 2.55f + Mathf.Sin(a) * 0.72f, f - 0.18f), 0.05f, 8); }
            }
            var bs = k.BuildSteps(root, "Far wall", true, true); while (bs.MoveNext()) yield return null;
            Sign(P(75, 3.05f, z1 - 0.05f), 180, End.Door, End.Hex, 3.4f, 0.4f); Sign(P(61.5f, 4.22f, z1 - 0.06f), 180, End.Sub, "#20262B", 5, 0.34f); Station(BoxAt("Way out", V(75, 1.1f, z1 + 1.8f), V(1.4f, 2.2f, 0.4f)), "way", "The way out", V(75.5f, 0, z1 + 1.2f), 0); Put(new[] { "palmPot" }, V(72.6f, 0, 17.2f), 0, V(1, 2, 1), false); Grid.Block(HouseGrid.ToCell(P(72.6f, 0, 17.2f))); yield return null; Put(new[] { "vending" }, V(79.5f, 0, 17.4f), 180, V(1, 1.9f, 0.8f)); yield return null;
        }

        // ---------- The tunnel between ----------

        /// The eyes in the rock: they go past once.
        public Transform Watcher { get; private set; }

        /// Bored rock and rings of light. It goes past; you, the car and your drink stay put.
        IEnumerator DeepTunnelSteps()
        {
            entryAt = P(4, 0, 40); var car = PutTrain(P(4, 0, 40), P(4, 0, 40), 0); while (car.MoveNext()) yield return null; const float every = 12, half = 48, R = 3.0f, cy = 0.9f; const int n = 14;
            var rock = Surf.Get("concrete", "#565B61", 1); var steel = Shapes.Mat(Shapes.Hex("#8E979E"), 0.7f); var glow = Shapes.Glow(Shapes.Hex("#BFE9FF")); var green = Shapes.Glow(Shapes.Hex("#58E0B4")); var amber = Shapes.Glow(Shapes.Hex("#FFB452")); var pipe = Shapes.Mat(Shapes.Hex("#4A5258"), 0.5f); var k = new Kit();
            Vector3 Q(int i, float z, float r) { float a = i * Mathf.PI * 2 / n; return V(Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z); }
            for (float z = -half; z < half; z += every)
            {
                for (int q = 0; q < 3; q++) { float a = z + q * 4, b = a + 4; for (int i = 0; i < n; i++) k.Quad(rock, Q(i, a, R), Q(i, b, R), Q(i + 1, b, R), Q(i + 1, a, R), new Vector2(0, i * 0.6f), new Vector2(2, i * 0.6f), new Vector2(2, i * 0.6f + 0.6f), new Vector2(0, i * 0.6f + 0.6f)); }
                for (int i = 0; i < n; i++) { foreach (var (o, m, r) in new[] { (2f, glow, 2.9f), (6f, steel, 2.93f), (10f, steel, 2.93f) }) { var a = Q(i, z + o, r); var b = Q(i + 1, z + o, r); k.Box(m, (a + b) / 2, V((b - a).magnitude * 1.02f, 0.08f, m == glow ? 0.07f : 0.3f), Quaternion.Euler(0, 0, (i + 0.5f) * 360f / n + 90), Vector2.one, true, true); } }
                foreach (var s in new[] { -1, 1 }) { foreach (var (y, r) in new[] { (1.9f, 0.05f), (2.08f, 0.035f), (0.3f, 0.09f) }) k.Tube(pipe, V(s * (y > 1 ? 2.6f : 2.85f), y, z), V(s * (y > 1 ? 2.6f : 2.85f), y, z + every), r, 6, false); k.Box(amber, V(s * 2.78f, 1.35f, z + 8), V(0.05f, 0.1f, 0.6f), 0, 0.5f, true, true); }
                k.Box(steel, V(0, -1.12f, z + every / 2), V(0.7f, 0.36f, every), 0, 0.5f); foreach (var s in new[] { -0.5f, 0.5f }) k.Box(green, V(s, -1.26f, z + every / 2), V(0.04f, 0.03f, every), 0, 0.5f); yield return null;
            }
            var hold = new GameObject("Tunnel").transform; hold.SetParent(root, false); hold.position = P(4, 0, 40); var go = k.Build(hold, "Rings", false); go.transform.localPosition = Vector3.zero; ShaftBand = go.transform; BandEvery = every; bandHome = Vector3.zero; bandDir = Vector3.back; yield return null;
            // A window in the rock, and something behind it that watches trains.
            k = new Kit(); k.Box(Shapes.Mat(Shapes.Hex("#050807"), 0.6f), V(-2.74f, 1.4f, 0), V(0.1f, 1.7f, 4.2f), 0, 0.5f, true, true); foreach (var s in new[] { -1, 1 }) { k.Box(steel, V(-2.68f, 1.4f, s * 2.15f), V(0.14f, 1.9f, 0.14f), 0, 0.5f, true, true); k.Box(steel, V(-2.68f, 1.4f + s * 0.9f, 0), V(0.14f, 0.14f, 4.4f), 0, 0.5f, true, true); Ball(k, green, V(-2.68f, 1.62f, s * 0.42f), 0.17f, 12); k.Box(Shapes.Mat(Shapes.Hex("#050807"), 0.6f), V(-2.5f, 1.62f, s * 0.42f), V(0.03f, 0.32f, 0.06f), 0, 0.5f, true, true); }
            Watcher = new GameObject("Watcher").transform; Watcher.SetParent(hold, false); k.Build(Watcher, "Window", false).transform.localPosition = Vector3.zero; Watcher.localPosition = V(0, -60, 0);
            UnderLamp(1.7f, 1.6f, 43, "#BFE9FF", 8, 3); UnderLamp(6.3f, 1.6f, 37, "#BFE9FF", 8, 3); UnderLamp(4, 2.9f, 52, "#BFE9FF", 12, 5);
        }
    }
}
