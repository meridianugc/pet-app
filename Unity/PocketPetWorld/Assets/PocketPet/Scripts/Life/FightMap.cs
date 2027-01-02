using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stops a bullet around a gunfight, and how tall it is. The town's own map only knows where you can't
    /// walk; this adds heights (seen from above by GunProbe, once every dozen meters you move) and the cars, so a
    /// planter covers you crouched but not standing, a wall covers you either way and a pond covers nothing.
    /// It's only kept while a gun is out or somebody is shooting.
    public static class FightMap
    {
        public const float Half = 40, Inner = 24, Tall = 99;
        const int Cells = 160;                      // half-meter squares for finding a way around things

        public class Box { public Rect R; public float Top, Base; public bool Post, Known; }      // Base: the ground it stands on, over the middle's (hills)

        public struct Hit
        {
            public Vector3 Point, Normal;
            public float Distance;
            public Car Car;                         // null: a wall, a planter, the ground...
            public CarPart Part;
            public Box Box;
            public bool Ground;
        }
        public enum CarPart { Body, Glass, Engine, Wheel }

        static readonly List<Box> boxes = new List<Box>();
        /// A war zone's own walls, exactly as they stand (null anywhere else), the low walls of its windows, and its shut doors:
        /// a door stops eyes and bullets, but it's still the way through.
        public static List<Rect> Exact; public static List<float> ExactTops;       // how tall each is, where that's known
        public static readonly List<Box> Sills = new List<Box>(), Leaves = new List<Box>();
        /// Low ground people go round, over the bridges.
        public static readonly List<Rect> Beds = new List<Rect>();
        static readonly List<Town.Window> windows = new List<Town.Window>();
        static readonly bool[] taken = new bool[Cells * Cells];
        static readonly int[] from = new int[Cells * Cells];
        static readonly Queue<int> queue = new Queue<int>();
        static Vector3 center = new Vector3(0, -9999, 0);
        static float ground;
        static int version, step;
        static float[] low;
        static System.Func<Vector3, bool> walkable;

        public static bool On { get; private set; }
        public static float Ground => ground;
        public static int Count => boxes.Count;
        /// Close enough to the middle to find a way from here.
        public static bool Inside(Vector3 p) => On && Mathf.Abs(p.x - center.x) < Half - 1 && Mathf.Abs(p.z - center.z) < Half - 1;
        /// Where the other side is: when that's far off, heights get measured around them too.
        public static Vector3? Focus;
        static Vector3 probe; static float nextProbe;
        static readonly Dictionary<Rect, float> tops = new Dictionary<Rect, float>();      // heights found before
        static bool hills;
        /// The ground at a spot: the same all over in town, up and down abroad.
        public static float GroundAt(Vector3 p) => On && hills ? Town.GroundY(p.x, p.z, ground) : ground;
        public static void Stale() => center.y = -9999;
        /// How many of the boxes got their height by looking (for the test tour).
        public static int Measured { get; private set; }

        /// Every frame of a fight. Outside means the town itself (its map is a list of footprints); anywhere else,
        /// can you stand there is asked spot by spot.
        public static void Tick(Vector3 me, float groundY, bool town, System.Func<Vector3, bool> canStand)
        {
            walkable = canStand;
            // A big land goes up block by block: new walls since the last look mean a new map.
            if (On && town && hills && Time.time > nextCount) { nextCount = Time.time + 1; var l = Abroad.At(new Vector2(me.x, me.z)); if (l != null && l.Solids.Count != counted) center.y = -1000; }
            if (!On || center.y < -999 || Mathf.Abs(groundY - ground) > 1.2f || (new Vector2(me.x - center.x, me.z - center.z)).sqrMagnitude > 12 * 12) Build(me, groundY, town);
            // Two looks from above, a frame apart: under the awnings and trees first, then over everything.
            if (step == 1)
            {
                int v = version;
                if (GunProbe.FromAbove(probe, Inner, ground + 2.15f, ground - 0.6f, look => { if (v == version) low = look.Far; })) step = 2;
            }
            else if (step == 2 && low != null)
            {
                int v = version;
                if (GunProbe.FromAbove(probe, Inner, ground + 40, ground - 0.6f, look => { if (v == version && low != null) Measure(low, look.Far, look.Size, town); })) step = 3;
            }
            else if (step == 3 && low == null && Focus.HasValue && Time.time > nextProbe)
            {
                var off = Focus.Value - center; off.y = 0; off = Vector3.ClampMagnitude(off, 32); var at = center + off; at = new Vector3(Mathf.Round(at.x), 0, Mathf.Round(at.z));
                if ((at - probe).sqrMagnitude > 15 * 15) { probe = at; step = 1; nextProbe = Time.time + 4; }
            }
        }

        static int counted; static float nextCount;

        public static void Stop()
        {
            if (!On) return;
            On = false; boxes.Clear(); windows.Clear(); low = null; step = 0; version++;
            GunProbe.Rest();
        }

        static void Build(Vector3 me, float groundY, bool town)
        {
            On = true; version++; step = 1; low = null; Measured = 0;
            center = probe = new Vector3(Mathf.Round(me.x), 0, Mathf.Round(me.z)); ground = groundY; nextProbe = 0; hills = Exact == null && me.z < -5000;
            boxes.Clear(); windows.Clear();
            var area = new Rect(center.x - 60, center.z - 60, 120, 120);
            var land = town && hills ? Abroad.At(new Vector2(me.x, me.z)) : null;
            if (land != null)
            {
                counted = land.Solids.Count;
                // Another country or the West: its own walls, each on its own piece of ground. Some only stand between two heights.
                for (int i = 0; i < land.Solids.Count; i++)
                {
                    var r = land.Solids[i]; if (!r.Overlaps(area)) continue;
                    float at = Town.GroundY(r.center.x, r.center.y, ground), side = Mathf.Min(r.width, r.height), top = side < 0.8f ? 3.2f : Tall;
                    if (i < land.Tall.Count && land.Tall[i].y < 1e5f) { if (land.Tall[i].y < at + 0.3f || land.Tall[i].x > at + 2) continue; top = land.Tall[i].y - at; }
                    boxes.Add(new Box { R = r, Top = tops.TryGetValue(r, out float seen) ? seen : top, Base = at - ground, Post = Mathf.Max(r.width, r.height) < 0.8f });
                }
                foreach (var w in Town.I.Windows) if (w.Shop != null && area.Contains(new Vector2(w.Shop.position.x, w.Shop.position.z))) windows.Add(w);
            }
            else if (town && Town.I != null)
            {
                foreach (var r in Town.I.Solids)
                {
                    if (!r.Overlaps(area)) continue;
                    float side = Mathf.Min(r.width, r.height);
                    boxes.Add(new Box { R = r, Top = side < 0.8f ? 3.2f : Tall, Post = Mathf.Max(r.width, r.height) < 0.8f });
                }
                foreach (var w in Town.I.Windows) if (w.Shop != null && area.Contains(new Vector2(w.Shop.position.x, w.Shop.position.z))) windows.Add(w);
                foreach (var (foot, top) in Town.I.Roofs)
                {
                    if (!foot.Overlaps(area)) continue;
                    foreach (var b in boxes) if (b.Top >= Tall && foot.Contains(b.R.center) && b.R.width * b.R.height > 6) b.Top = Mathf.Max(3, top);
                }
                foreach (var b in boxes) if (tops.TryGetValue(b.R, out float t)) b.Top = t;
            }
            else if (Exact != null)
            {
                for (int i = 0; i < Exact.Count; i++) if (Exact[i].Overlaps(area)) boxes.Add(new Box { R = Exact[i], Top = ExactTops != null ? ExactTops[i] - ground : Tall, Known = ExactTops != null });
                foreach (var b in Sills) if (b.R.Overlaps(area)) boxes.Add(b);
                // Nobody runs through a riverbed; it stops no bullets.
                foreach (var r in Beds) if (r.Overlaps(area)) boxes.Add(new Box { R = r, Top = 0 });
            }
            else
            {
                // Spot by spot, in strips: finely close by, coarser further out.
                Scan(-Inner, -Inner, Inner * 2, Inner * 2, 0.5f);
                Scan(-Half, -Half, Half * 2, Half - Inner, 1); Scan(-Half, Inner, Half * 2, Half - Inner, 1); Scan(-Half, -Inner, Half - Inner, Inner * 2, 1); Scan(Inner, -Inner, Half - Inner, Inner * 2, 1);
                if (hills) foreach (var b in boxes) b.Base = Town.GroundY(b.R.center.x, b.R.center.y, ground) - ground;
            }
            void Scan(float xa, float za, float wide, float deep, float S)
            {
                int nx = Mathf.RoundToInt(wide / S), nz = Mathf.RoundToInt(deep / S); xa += center.x; za += center.z;
                for (int z = 0; z < nz; z++)
                {
                    int start = -1;
                    for (int x = 0; x <= nx; x++)
                    {
                        float px = xa + (x + 0.5f) * S, pz = za + (z + 0.5f) * S;
                        bool solid = x < nx && !walkable(new Vector3(px, hills ? Town.GroundY(px, pz, me.y) : me.y, pz));
                        if (solid && start < 0) start = x;
                        if (solid || start < 0) continue;
                        var r = new Rect(xa + start * S, za + z * S, (x - start) * S, S);
                        var above = boxes.Count > 0 ? boxes.FindLast(b => Mathf.Abs(b.R.xMin - r.xMin) < 0.01f && Mathf.Abs(b.R.xMax - r.xMax) < 0.01f && Mathf.Abs(b.R.yMax - r.yMin) < 0.01f) : null;
                        if (above != null) above.R = new Rect(above.R.x, above.R.y, above.R.width, above.R.height + S); else boxes.Add(new Box { R = r, Top = Tall });
                        start = -1;
                    }
                }
            }
            Fill();
        }

        static readonly List<float> a = new List<float>(), b2 = new List<float>();

        static void Measure(float[] under, float[] over, int size, bool town)
        {
            float cell = Inner * 2 / size, x0 = probe.x - Inner, z0 = probe.z - Inner;
            if (tops.Count > 1500) tops.Clear();
            foreach (var b in boxes)
            {
                if (b.Known || b.Top <= 0 || Sills.Contains(b)) continue;
                if (b.R.xMax < x0 + 0.5f || b.R.xMin > x0 + Inner * 2 - 0.5f || b.R.yMax < z0 + 0.5f || b.R.yMin > z0 + Inner * 2 - 0.5f) continue;
                a.Clear(); b2.Clear();
                int i0 = Mathf.Clamp(Mathf.FloorToInt((b.R.xMin - x0) / cell), 0, size - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((b.R.xMax - x0) / cell) - 1, i0, size - 1);
                int j0 = Mathf.Clamp(Mathf.FloorToInt((b.R.yMin - z0) / cell), 0, size - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((b.R.yMax - z0) / cell) - 1, j0, size - 1);
                int skip = Mathf.Max(1, Mathf.Max(i1 - i0, j1 - j0) / 24);
                for (int j = j0; j <= j1; j += skip)
                    for (int i = i0; i <= i1; i += skip)
                    {
                        float u = under[j * size + i], o = over[j * size + i];
                        a.Add(u < 0 ? 0 : 2.15f + 0.05f - u); b2.Add(o < 0 ? 0 : 40 + 0.05f - o);
                    }
                a.Sort(); b2.Sort();
                float lo = a[Mathf.Min(a.Count - 1, a.Count * 6 / 10)], hi = b2[Mathf.Min(b2.Count - 1, b2.Count * 6 / 10)];
                if (Mathf.Abs(b.Base) > 0.35f) { hi -= b.Base; lo = 0; if (hi > 0.3f) b.Top = hi; }      // on a slope only the look from high up counts
                else if (lo > 0.3f && lo < 2.1f) b.Top = lo;
                else if (hi > 2.1f) b.Top = Mathf.Max(hi, 2.2f);
                else if (b.Post) b.Top = Mathf.Max(b2[b2.Count - 1], 1);
                else if (town) b.Top = PocketPet.Num.Max(lo, hi, 0);      // a pond, a flower bed, a painted-off corner
                if (town) tops[b.R] = b.Top;
                Measured++;
            }
            low = null;
            Fill();
        }

        /// The half-meter squares you can't step on.
        static void Fill()
        {
            System.Array.Clear(taken, 0, taken.Length);
            foreach (var b in boxes) Mark(b.R.xMin - 0.3f, b.R.xMax + 0.3f, b.R.yMin - 0.3f, b.R.yMax + 0.3f, taken);
        }

        static void Mark(float xa, float xb, float za, float zb, bool[] grid)
        {
            float x0 = center.x - Half, z0 = center.z - Half;
            int i0 = Mathf.Max(0, Mathf.CeilToInt((xa - x0) * 2 - 0.5f)), i1 = Mathf.Min(Cells - 1, Mathf.FloorToInt((xb - x0) * 2 - 0.5f));
            int j0 = Mathf.Max(0, Mathf.CeilToInt((za - z0) * 2 - 0.5f)), j1 = Mathf.Min(Cells - 1, Mathf.FloorToInt((zb - z0) * 2 - 0.5f));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) grid[j * Cells + i] = true;
        }

        // ---------- Cars ----------

        static readonly Dictionary<Car, float> heights = new Dictionary<Car, float>();

        /// How tall a car stands (measured once).
        public static float HeightOf(Car c)
        {
            if (heights.TryGetValue(c, out float h)) return h;
            if (heights.Count > 60) heights.Clear();
            h = 0;
            foreach (var r in c.Body.GetComponentsInChildren<MeshRenderer>()) h = Mathf.Max(h, r.bounds.max.y - c.transform.position.y);
            h = c.Spec != null && c.Spec.Bike ? 0.8f : Mathf.Clamp(h, 1.1f, 3.6f);
            heights[c] = h;
            return h;
        }

        static bool Counts(Car c) => c != null && c.isActiveAndEnabled && c.Body != null && c.Length > 1.5f && !(c.Spec != null && c.Spec.Bike);

        /// The nearest car within reach of a spot.
        public static IEnumerable<Car> CarsNear(Vector3 p, float reach)
        {
            foreach (var c in Car.All)
                if (Counts(c) && (c.transform.position - p).sqrMagnitude < (reach + 4) * (reach + 4)) yield return c;
        }

        /// A bullet against one car. The body is a low box with a smaller one of glass and pillars on top; a van is
        /// one tall box. The first fifth is the engine.
        internal static bool RayCar(Car c, Vector3 p, Vector3 d, float max, out Hit hit)
        {
            hit = default;
            var t = c.transform;
            var o = t.InverseTransformPoint(p); var v = t.InverseTransformDirection(d);
            float w = c.Width / 2, l = c.Length / 2, h = HeightOf(c);
            if (o.sqrMagnitude > (max + l + 3) * (max + l + 3)) return false;
            bool van = h > 1.85f;
            float belt = van ? h : h * 0.64f;
            bool body = Slab(o, v, new Vector3(-w, 0.22f, -l), new Vector3(w, belt, l), max, out float at, out var n);
            bool cabin = Slab(o, v, new Vector3(-w * 0.8f, belt, van ? 0 : -l * 0.62f), new Vector3(w * 0.8f, h, van ? l : l * 0.38f), max, out float at2, out var n2) && !van;
            if (cabin && (!body || at2 < at)) { at = at2; n = n2; } else { if (!body) return false; cabin = false; }
            var q = o + v * at;
            hit.Distance = at; hit.Point = p + d * at; hit.Normal = t.TransformDirection(n); hit.Car = c;
            bool pane = cabin && q.y < h - 0.1f && n.y < 0.5f || van && q.y > h * 0.5f && q.y < h * 0.82f && q.z > l * 0.35f;
            hit.Part = pane ? CarPart.Glass : q.z > l * 0.52f && q.y < belt ? CarPart.Engine
                : q.y < 0.62f && Mathf.Abs(n.x) > 0.5f && (Mathf.Abs(Mathf.Abs(q.z) - l * 0.62f) < 0.33f) ? CarPart.Wheel : CarPart.Body;
            return true;
        }

        static bool Slab(Vector3 o, Vector3 v, Vector3 min, Vector3 max, float far, out float at, out Vector3 normal)
        {
            at = 0; normal = Vector3.zero;
            float near = -1e9f, end = far;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(v[i]) < 1e-6f) { if (o[i] < min[i] || o[i] > max[i]) return false; continue; }
                float a = (min[i] - o[i]) / v[i], b = (max[i] - o[i]) / v[i];
                float s = -Mathf.Sign(v[i]);
                if (a > b) { (a, b) = (b, a); }
                if (a > near) { near = a; normal = Vector3.zero; normal[i] = s; }
                end = Mathf.Min(end, b);
                if (near > end) return false;
            }
            if (near < 0) return false;           // starts inside: leaning over it, let it out
            at = near;
            return true;
        }

        // ---------- Bullets ----------

        /// The first thing in the way from p, going along d. Skip leaves one car out (you're shooting over it).
        public static bool Ray(Vector3 p, Vector3 d, float max, out Hit hit, bool cars = true, bool floor = true, Car skip = null, Box skipBox = null)
        {
            hit = default; hit.Distance = max;
            bool any = false;
            foreach (var b in boxes)
            {
                if (b.Top < 0.25f || b == skipBox) continue;
                if (!Slab(p, d, new Vector3(b.R.xMin, ground + b.Base - 1, b.R.yMin), new Vector3(b.R.xMax, ground + b.Base + b.Top, b.R.yMax), hit.Distance, out float at, out var n)) continue;
                hit = new Hit { Distance = at, Point = p + d * at, Normal = n, Box = b }; any = true;
            }
            foreach (var b in Leaves)
                if (Slab(p, d, new Vector3(b.R.xMin, ground + b.Base - 1, b.R.yMin), new Vector3(b.R.xMax, ground + b.Base + b.Top, b.R.yMax), hit.Distance, out float at, out var n)) { hit = new Hit { Distance = at, Point = p + d * at, Normal = n, Box = b }; any = true; }
            if (cars)
                foreach (var c in Car.All)
                {
                    if (c == skip || !Counts(c)) continue;
                    if (RayCar(c, p, d, hit.Distance, out var h)) { hit = h; any = true; }
                }
            if (WarCity.Earth(p, d, hit.Distance, out float dirt)) { hit = new Hit { Distance = dirt, Point = p + d * dirt, Normal = d.y < -0.3f ? Vector3.up : -new Vector3(d.x, 0, d.z).normalized, Ground = true }; any = true; }
            if (floor && hills)
            {
                for (float at = 1.5f; at < hit.Distance; at += 1.5f)
                {
                    var q = p + d * at; if (q.y > Town.GroundY(q.x, q.z, q.y)) continue;
                    hit = new Hit { Distance = at - 0.75f, Point = p + d * (at - 0.75f), Normal = Vector3.up, Ground = true }; any = true; break;
                }
            }
            else if (floor && d.y < -1e-4f && !(WarCity.Here != null && WarCity.Here.Zone == 3))
            {
                float at = (ground - p.y) / d.y;
                if (at > 0 && at < hit.Distance) { hit = new Hit { Distance = at, Point = p + d * at, Normal = Vector3.up, Ground = true }; any = true; }
            }
            return any;
        }

        /// The shop window a bullet goes into, if it goes into one before max.
        public static bool Pane(Vector3 p, Vector3 d, float max, out Vector3 at, out Vector3 normal)
        {
            at = normal = Vector3.zero;
            bool any = false;
            foreach (var w in windows)
            {
                if (w.Shop == null) continue;
                var o = w.Shop.InverseTransformPoint(p); var v = w.Shop.InverseTransformDirection(d);
                if (Mathf.Abs(v.z) < 1e-3f) continue;
                float k = (w.Z - o.z) / v.z; var q = o + v * k;
                if (k < 0 || k > max || q.x < w.X0 || q.x > w.X1 || q.y < w.Y0 || q.y > w.Y1) continue;
                max = k; at = p + d * k; normal = w.Shop.TransformDirection(new Vector3(0, 0, -Mathf.Sign(v.z))); any = true;
            }
            return any;
        }

        /// Nothing solid between two points. Glass counts as open: you can see (and shoot) through it.
        public static bool Clear(Vector3 a, Vector3 b)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 0.05f) return true;
            d /= len; if (WarCity.Earth(a, d, len - 0.3f, out _)) return false;
            if (hills) for (int i = 1; i < 6; i++) { var q = a + d * (len * i / 6); if (q.y < Town.GroundY(q.x, q.z, q.y)) return false; }      // over the brow of a hill
            foreach (var x in boxes)
                if (x.Top >= 0.25f && !x.Post && Slab(a, d, new Vector3(x.R.xMin, ground + x.Base - 1, x.R.yMin), new Vector3(x.R.xMax, ground + x.Base + x.Top, x.R.yMax), len, out _, out _)) return false;
            foreach (var x in Leaves) if (Slab(a, d, new Vector3(x.R.xMin, ground - 1, x.R.yMin), new Vector3(x.R.xMax, ground + x.Top, x.R.yMax), len, out _, out _)) return false;
            foreach (var c in Car.All)
                if (Counts(c) && RayCar(c, a, d, len, out var h) && h.Part != CarPart.Glass) return false;
            return true;
        }

        /// Standing here would be inside something.
        public static bool Blocked(Vector3 p, float room = 0.25f)
        {
            foreach (var b in boxes)
                if (p.x > b.R.xMin - room && p.x < b.R.xMax + room && p.z > b.R.yMin - room && p.z < b.R.yMax + room) return true;
            return InCar(p, room);
        }

        public static bool InCar(Vector3 p, float room)
        {
            foreach (var c in Car.All)
            {
                if (!Counts(c) || (c.transform.position - p).sqrMagnitude > 49) continue;
                var q = c.transform.InverseTransformPoint(p);
                if (Mathf.Abs(q.x) < c.Width / 2 + room && Mathf.Abs(q.z) < c.Length / 2 + room && Mathf.Abs(q.y) < 3) return true;
            }
            return false;
        }

        /// Every solid thing close to a spot, as boxes (middle, size, turn), for bodies to fall against.
        public static void Solids(Vector3 p, float reach, System.Action<Vector3, Vector3, Quaternion> each)
        {
            if (!On) return;
            foreach (var b in boxes)
            {
                if (b.Top < 0.25f || b.R.xMin - p.x > reach || p.x - b.R.xMax > reach || b.R.yMin - p.z > reach || p.z - b.R.yMax > reach) continue;
                float top = Mathf.Min(b.Top, 4);
                each(new Vector3(b.R.center.x, ground + b.Base + top / 2, b.R.center.y), new Vector3(b.R.width, top, b.R.height), Quaternion.identity);
            }
            foreach (var c in CarsNear(p, reach))
            {
                var t = c.transform; float h = HeightOf(c), belt = h > 1.85f ? h : h * 0.64f, l = c.Length;
                each(t.TransformPoint(new Vector3(0, (belt + 0.25f) / 2, 0)), new Vector3(c.Width * 0.96f, belt - 0.25f, l * 0.97f), t.rotation);
                if (belt < h) each(t.TransformPoint(new Vector3(0, (belt + h) / 2, -l * 0.06f)), new Vector3(c.Width * 0.78f, h - belt, l * 0.46f), t.rotation);
            }
        }

        // ---------- Places to take cover ----------

        /// One side of something you can put your back to.
        public struct Face
        {
            public Vector3 A, B;            // the two ends, on the ground, along the face
            public Vector3 Out;             // away from it
            public float Top;               // how tall it is
            public Car Car;
            public Box Box;
            public float Deep;              // how thick it is, for climbing over
            public Vector3 Along => (B - A).normalized;
            public float Length => (B - A).magnitude;
            public bool Low => Top < 1.5f;
            /// The spot a person stands in, k meters along from A.
            public Vector3 Spot(float k) => A + Along * k + Out * 0.40f;
        }

        public static void Faces(Vector3 near, float reach, List<Face> into)
        {
            into.Clear();
            foreach (var b in boxes)
            {
                if (b.Top < 0.75f || b.Known && near.y > ground + b.Top - 0.3f || b.R.xMin - near.x > reach || near.x - b.R.xMax > reach || b.R.yMin - near.z > reach || near.z - b.R.yMax > reach) continue;
                float x0 = b.R.xMin, x1 = b.R.xMax, z0 = b.R.yMin, z1 = b.R.yMax;
                void Add(float ax, float az, float bx, float bz, Vector3 o, float deep)
                {
                    var f = new Face { A = new Vector3(ax, 0, az), B = new Vector3(bx, 0, bz), Out = o, Top = b.Top, Box = b, Deep = deep };
                    if (f.Length >= 0.8f) into.Add(f);
                }
                Add(x0, z0, x1, z0, Vector3.back, z1 - z0); Add(x1, z1, x0, z1, Vector3.forward, z1 - z0);
                Add(x0, z1, x0, z0, Vector3.left, x1 - x0); Add(x1, z0, x1, z1, Vector3.right, x1 - x0);
            }
            foreach (var c in CarsNear(near, reach))
            {
                if (Mathf.Abs(c.Speed) > 0.5f) continue;
                into.Add(Side(c, 0)); into.Add(Side(c, 1)); into.Add(Side(c, 2)); into.Add(Side(c, 3));
            }
        }

        public static Face Side(Car c, int k)
        {
            var t = c.transform; float w = c.Width / 2, l = c.Length / 2, h = HeightOf(c);
            Vector3 P(float x, float z) { var p = t.TransformPoint(new Vector3(x, 0, z)); p.y = 0; return p; }
            Vector3 D(Vector3 v) { v = t.TransformDirection(v); v.y = 0; return v.normalized; }
            float low = h > 1.85f ? h : k < 2 ? h * 0.92f : h * 0.66f;       // the roof covers you from the side, the hood from the front
            switch (k)
            {
                case 0: return new Face { A = P(w, -l), B = P(w, l), Out = D(Vector3.right), Top = low, Car = c, Deep = c.Width };
                case 1: return new Face { A = P(-w, l), B = P(-w, -l), Out = D(Vector3.left), Top = low, Car = c, Deep = c.Width };
                case 2: return new Face { A = P(w, l), B = P(-w, l), Out = D(Vector3.forward), Top = low, Car = c, Deep = 9 };
                default: return new Face { A = P(-w, -l), B = P(w, -l), Out = D(Vector3.back), Top = low, Car = c, Deep = 9 };
            }
        }

        // ---------- A way around things ----------

        static int CellAt(Vector3 p)
        {
            int i = Mathf.FloorToInt((p.x - center.x + Half) * 2), j = Mathf.FloorToInt((p.z - center.z + Half) * 2);
            return i < 0 || j < 0 || i >= Cells || j >= Cells ? -1 : j * Cells + i;
        }
        static Vector3 PlaceOf(int c) => new Vector3(center.x - Half + (c % Cells + 0.5f) / 2, 0, center.z - Half + (c / Cells + 0.5f) / 2);

        static readonly bool[] now = new bool[Cells * Cells];
        static readonly int[] stepX = { 1, -1, 0, 0, 1, 1, -1, -1 }, stepZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        /// The way from a to b on foot, as corners to walk to. False when there isn't one inside the map.
        public static bool Way(Vector3 a, Vector3 b, List<Vector3> path)
        {
            path.Clear();
            int start = CellAt(a), end = CellAt(b);
            if (!On || start < 0 || end < 0) return false;
            System.Array.Copy(taken, now, now.Length);
            foreach (var c in CarsNear(center, Half))
            {
                // Cars park at any angle: test the squares around them one by one.
                var p = c.transform.position; float r = c.Length / 2 + 0.6f;
                for (float x = p.x - r; x <= p.x + r; x += 0.5f)
                    for (float z = p.z - r; z <= p.z + r; z += 0.5f)
                    {
                        int k = CellAt(new Vector3(x, 0, z)); if (k < 0) continue;
                        var q = c.transform.InverseTransformPoint(PlaceOf(k) + Vector3.up * p.y);
                        if (Mathf.Abs(q.x) < c.Width / 2 + 0.25f && Mathf.Abs(q.z) < c.Length / 2 + 0.25f) now[k] = true;
                    }
            }
            now[start] = false; now[end] = false;
            for (int i = 0; i < from.Length; i++) from[i] = -1;
            queue.Clear(); queue.Enqueue(end); from[end] = end;           // from the goal back, so the steps come out in order
            while (queue.Count > 0 && from[start] < 0)
            {
                int c = queue.Dequeue(), x = c % Cells, z = c / Cells;
                for (int k = 0; k < 8; k++)
                {
                    int nx = x + stepX[k], nz = z + stepZ[k];
                    if (nx < 0 || nz < 0 || nx >= Cells || nz >= Cells) continue;
                    int n = nz * Cells + nx;
                    if (now[n] || from[n] >= 0) continue;
                    if (k > 3 && (now[z * Cells + nx] || now[nz * Cells + x])) continue;
                    from[n] = c; queue.Enqueue(n);
                }
            }
            if (from[start] < 0) return false;
            // Straight runs only need their far end.
            int at = start, dir = 0;
            for (int guard = 0; at != end && guard < 400; guard++)
            {
                int next = from[at], d = next - at;
                if (d != dir && at != start) path.Add(PlaceOf(at));
                dir = d; at = next;
            }
            path.Add(new Vector3(b.x, 0, b.z));
            return true;
        }
    }
}
