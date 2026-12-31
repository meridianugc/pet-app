using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PocketPet
{
    /// All of Karsa, 360 by 360 meters (Tools/blender/karsa/city.py). The sun never moves there, so thirty-two houses were
    /// lit once, each kind facing each way, and stand about in hundreds of places: the whole city costs the phone little more
    /// shape and light than one street of it did. The ground and the thirteen landmarks were lit where they are.
    public class WarCity
    {
        public const int Size = 360;
        /// The first street's own corner, in the city's meters.
        public const float StreetX = 140;

        public class Place { public string Name; public Rect R; }

        /// Everything here is in the world's meters.
        public readonly List<Rect> Solids = new List<Rect>(), Streets = new List<Rect>(), Lanes = new List<Rect>(), Beds = new List<Rect>();
        /// How tall each of Solids is.
        public readonly List<float> Tops = new List<float>();
        /// Ladders up the backs of the houses: the footprint, where its foot is, the way it faces and how high the edge is.
        public readonly List<(Rect foot, Vector3 at, float yaw, float top)> Ladders = new List<(Rect, Vector3, float, float)>();
        public readonly List<Place> Places = new List<Place>();
        /// The Narrows (ridge.py) and Port Selka (quay.py) are read the same way: no houses off a shelf, but ledges men fire down from, the middle of the road from
        /// south to north, and a valley floor with rock all round it.
        public readonly int Zone; public bool Pass => Zone == 1;
        public readonly List<Vector3> Ridges = new List<Vector3>(), Road = new List<Vector3>();
        bool[] floor;
        public bool Floor(int x, int z) => floor == null || x >= 0 && z >= 0 && x < Size && z < Size && floor[z * (Size + 1) + x] && floor[z * (Size + 1) + x + 1] && floor[(z + 1) * (Size + 1) + x] && floor[(z + 1) * (Size + 1) + x + 1];
        /// How far the yard of the base reaches south of the city wall, and the spots in it, by name (base.py).
        public const int Yard = 70;
        public readonly Dictionary<string, (Vector3 at, float yaw)> Spots = new Dictionary<string, (Vector3, float)>();
        readonly List<(Vector3, int)>[] stands = new List<(Vector3, int)>[32];
        readonly Vector3 corner; readonly Transform parent; byte[] low;
        public int Houses { get; private set; }
        public readonly List<WarGround> Grounds = new List<WarGround>();
        /// The longest one step of its coming in held the game up, in milliseconds, and in which part.
        public float Longest { get; private set; }
        public string LongestIn { get; private set; }
        readonly System.Diagnostics.Stopwatch step = new System.Diagnostics.Stopwatch();

        /// The city you're in, if any.
        public static WarCity Here;

        /// Where the front of a house on the shelf is (houses.py spot()).
        static Vector3 Shelf(int i) => new Vector3(-64 * (i % 8), 0, 24 + 64 * (i / 8));

        public WarCity(Transform parent, Vector3 corner, int zone = 0)
        {
            this.parent = parent; this.corner = corner; Zone = zone; Here = this; string at = "PocketPet/War/" + new[] { "karsacity/", "pass/", "port/", "front/" }[zone];
            var file = Resources.Load<TextAsset>(at + "city"); if (file == null) { Debug.LogError("[PocketPet] No city"); return; }
            float N(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
            foreach (var line in file.text.Split('\n'))
            {
                var w = line.Split(' '); if (w.Length < (w[0] == "N" ? 4 : 5)) continue; if (w[0] == "B") { Spots[w[1]] = (corner + new Vector3(N(w[2]), 0, N(w[3])), N(w[4])); continue; }
                if (w[0] == "N") { Ridges.Add(corner + new Vector3(N(w[1]), N(w[2]), N(w[3]))); continue; } if (w[0] == "W") { Road.Add(corner + new Vector3(N(w[1]), 0, N(w[2]))); continue; }
                if (w[0] == "H" || w[0] == "O") { int id = int.Parse(w[1]); (stands[id] ??= new List<(Vector3, int)>()).Add((new Vector3(N(w[2]), 0, N(w[3])) - Shelf(id), int.Parse(w[4]))); Houses++; continue; }
                var r = Rect.MinMaxRect(corner.x + N(w[1]), corner.z + N(w[3]), corner.x + N(w[2]), corner.z + N(w[4]));
                if (w[0] == "S") { Solids.Add(r); Tops.Add(w.Length > 5 ? N(w[5]) : FightMap.Tall); } else if (w[0] == "T") Ladders.Add((r, new Vector3(corner.x + N(w[5]), 0, corner.z + N(w[6])), N(w[7]), N(w[8]))); else if (w[0] == "R") Streets.Add(r); else if (w[0] == "L") Lanes.Add(r); else if (w[0] == "P") Places.Add(new Place { R = r, Name = string.Join(" ", w, 5, w.Length - 5).Trim() });
            }
            Resources.UnloadAsset(file);
            var deep = Resources.Load<TextAsset>(at + "low"); if (deep != null) { low = deep.bytes; Resources.UnloadAsset(deep); }
            int one = (Size + 1) * (Size + 1); if (low != null && low.Length >= one * 2) { floor = new bool[one]; for (int i = 0; i < one; i++) floor[i] = low[one + i] != 0; }
            // The riverbed as strips two meters wide, for whoever goes round it.
            for (int x = 0; low != null && zone != 3 && x < Size; x += 2)
            {
                int from = -1;
                for (int z = 0; z <= Size; z++) { bool wet = z < Size && low[z * (Size + 1) + x + 1] > 12; if (wet && from < 0) from = z; if (!wet && from >= 0) { Beds.Add(new Rect(corner.x + x, corner.z + from, 2, z - from)); from = -1; } }
            }
        }

        /// Down in the riverbed: how high the ground is there (below zero). False anywhere else.
        public static bool Low(Vector3 p, out float y)
        {
            y = 0; var c = Here; if (c == null || c.low == null) return false; float x = p.x - c.corner.x, z = p.z - c.corner.z; if (x < 0 || z < 0 || x >= Size || z >= Size) return false;
            int i = (int)x, j = (int)z, n = Size + 1, o = j * n + i; float fx = x - i, fz = z - j; int a = c.low[o], b = c.low[o + 1], d = c.low[o + n], e = c.low[o + n + 1]; if (a + b + d + e == 0) return false;
            y = -0.01f * Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(d, e, fx), fz); return y < -0.02f;
        }

        /// Low ground nobody on foot goes into. A trench isn't that: it's where you want to be.
        public static bool Wet(Vector3 p) => Low(p, out _) && Here.Zone != 3;

        /// In the front's trenches the earth itself stops a bullet: how far along the ground gets in the way, if it does before max.
        public static bool Earth(Vector3 a, Vector3 d, float max, out float at)
        {
            at = 0; if (Here == null || Here.Zone != 3) return false; if (a.y >= 0 && d.y >= 0) return false; float t = 0.12f; if (a.y > 0) t = Mathf.Max(t, a.y / -d.y);
            for (; t < max; t += 0.18f)
            {
                var p = a + d * t; if (p.y > 0 && d.y >= 0) return false; float g = Low(p, out float y) ? y : 0; if (p.y >= g - 0.02f) continue;
                float lo = Mathf.Max(0, t - 0.18f), hi = t; for (int i = 0; i < 5; i++) { float m = (lo + hi) / 2; var q = a + d * m; if (q.y < (Low(q, out float z) ? z : 0) - 0.02f) hi = m; else lo = m; } at = hi; return true;
            }
            return false;
        }

        /// The bridge is gone: what was under it is all there is (the third part of low.bytes).
        public void NoBridge(HouseGrid dry)
        {
            int n = Size + 1, one = n * n; if (low == null || low.Length < one * 3) return;
            for (int i = 0; i < one; i++) { if (low[i] == low[one * 2 + i]) continue; low[i] = low[one * 2 + i]; if (low[i] < 12) continue; float x = corner.x + i % n, z = corner.z + i / n; Beds.Add(new Rect(x - 0.5f, z - 0.5f, 1, 1)); FightMap.Beds.Add(new Rect(x - 0.5f, z - 0.5f, 1, 1)); if (dry != null) for (int k = 0; k < 4; k++) dry.Block(new Vector2Int(Mathf.FloorToInt(x) - k % 2, Mathf.FloorToInt(z) - k / 2)); }
        }

        /// All of it, a few milliseconds a frame. Nothing here waits for anything that happens in the game.
        public IEnumerator Build()
        {
            foreach (var (id, use) in Zone > 0 ? new[] { (Zone == 1 ? "pass" : Zone == 2 ? "port" : "front", (List<(Vector3, int)>[])null) } : new[] { ("karsacity/base", (List<(Vector3, int)>[])null), ("karsacity/ground", null), ("karsacity/houses", stands), ("karsacity/marks", null) })
            {
                Grounds.Add(WarGround.Later(parent, id, corner, use, out var work));
                while (true) { step.Restart(); bool more = work.MoveNext(); float ms = (float)step.Elapsed.TotalMilliseconds; if (ms > Longest) { Longest = ms; LongestIn = id; } if (!more) break; yield return work.Current; }
            }
        }

        public void Gone() { if (Here == this) Here = null; }
    }
}
