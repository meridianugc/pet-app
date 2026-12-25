using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Blood that stays: thrown over the ground, splashed up walls and cars with runs down from it, drips behind
    /// somebody wounded, smears behind somebody crawling, and the footprints of whoever walked through it. It all lies
    /// in a few sheets with a fixed number of squares (the oldest is used again), one draw each.
    public class BloodMarks : MonoBehaviour
    {
        const int OnGround = 320, OnWalls = 70, OnCar = 12, CarsMarked = 8;

        static BloodMarks me;
        static BloodMarks I { get { if (me == null) { me = new GameObject("Blood").AddComponent<BloodMarks>(); me.SetUp(); } return me; } }

        class CarSheet { public Car Car; public Bullets.Sheet Sheet; }

        Material wet;
        Bullets.Sheet ground, walls;
        readonly List<CarSheet> cars = new List<CarSheet>();
        readonly List<(Vector3 at, float r, float until)> puddles = new List<(Vector3, float, float)>();
        readonly List<Vector3> laid = new List<Vector3>(); int laidNext;      // where the last marks on the ground went
        float lift;
        Vector3 marksAt;

        /// How many marks there are (for the test tours).
        public static int Count => me == null ? 0 : me.ground.Count + me.walls.Count;
        public static int Walls { get { if (me == null) return 0; int n = me.walls.Count; foreach (var c in me.cars) n += c.Sheet.Count; return n; } }

        void SetUp()
        {
            wet = new Material(Resources.Load<Shader>("PocketPet/BloodMark")) { name = "Blood marks" };
            var map = Resources.Load<Texture2D>("PocketPet/Tex/blood");
            wet.SetTexture("_BaseMap", map);
            ground = new Bullets.Sheet(transform, wet, OnGround, "Blood on the ground");
            walls = new Bullets.Sheet(transform, wet, OnWalls, "Blood on walls");
        }

        void LateUpdate() { ground.Flush(); walls.Flush(); foreach (var c in cars) if (c.Car != null) c.Sheet.Flush(); }

        static Rect Tile(int x, int y) { const float E = 0.002f; return new Rect(x * 0.25f + E, 1 - (y + 1) * 0.25f + E, 0.25f - E * 2, 0.25f - E * 2); }
        static Color32 Tint(float shine, float show) => new Color32((byte)(Mathf.Clamp01(shine) * 255), 255, 255, (byte)(Mathf.Clamp01(show) * 255));

        void Down(Vector3 at, Vector3 along, float wide, float tall, Rect tile, bool mirror, Color32 tint)
        {
            if ((marksAt - at).sqrMagnitude > 200 * 200) { ground.Clear(); walls.Clear(); puddles.Clear(); laid.Clear(); laidNext = 0; }      // you're somewhere else now
            marksAt = at;
            // The ground there is soaked already: one more on top would only look like a heap.
            int here = 0; foreach (var o in laid) if ((o.x - at.x) * (o.x - at.x) + (o.z - at.z) * (o.z - at.z) < 0.09f) here++;
            if (here >= 4) return;
            if (laid.Count < 120) laid.Add(at); else { laid[laidNext] = at; laidNext = (laidNext + 1) % laid.Count; }
            at.y = Floor(at) + 0.011f + lift; lift = Mathf.Repeat(lift + 0.0004f, 0.004f);
            ground.Lay(at, Vector3.up, along, wide, tall, tile, mirror, tint);
        }

        /// The street, the sand or the floor somebody stands on.
        static float Floor(Vector3 at) => Mathf.Abs(at.y) < 0.05f ? SandFeet.Ground(at) : at.y;

        /// Thrown over the ground behind somebody who was hit. At is on the ground under them.
        public static void Cast(Vector3 at, Vector3 dir, float size)
        {
            dir.y = 0; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward; dir.Normalize();
            var along = Quaternion.Euler(0, Random.Range(-16f, 16f), 0) * dir;
            float tall = size * Random.Range(1.1f, 1.7f);
            I.Down(at + along * tall * 0.42f, along, size, tall, Tile(Random.Range(0, 4), 0), Random.value < 0.5f, Tint(1, 1));
        }

        /// A round one, straight down.
        public static void Blot(Vector3 at, float size) =>
            I.Down(at, Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward, size, size, Tile(2 + Random.Range(0, 2), 3), false, Tint(1, 1));

        /// Drips behind somebody on the move.
        public static void Drip(Vector3 at, Vector3 along, float size) =>
            I.Down(at, along, size, size * Random.Range(1f, 1.5f), Tile(1 + Random.Range(0, 2), 2), Random.value < 0.5f, Tint(1, 1));

        /// Dragged along the ground, under somebody crawling.
        public static void Smear(Vector3 at, Vector3 along, float wide, float tall) =>
            I.Down(at, along, wide, tall, Tile(0, 2), Random.value < 0.5f, Tint(0.8f, 0.9f));

        /// Up a wall or on a car, with runs down from it.
        public static void Splash(Vector3 at, Vector3 n, float size, Car car = null, int row = 1, int col = -1, float show = 1)
        {
            var tile = Tile(col >= 0 ? col : Random.Range(0, 4), row); var tint = Tint(0.9f, show); bool flip = Random.value < 0.5f;
            var at2 = at - Vector3.up * (row == 1 ? size * 0.2f : 0);         // the splash sits high in its square, the runs below it
            bool flat = Mathf.Abs(n.y) > 0.75f; if (flat) at2 = at;
            if (car == null) { I.walls.Lay(at2 + n * 0.006f, n, Vector3.up, size, size, tile, flip, tint); return; }
            var b = I; var s = b.cars.Find(x => x.Car == car);
            if (s == null)
            {
                b.cars.RemoveAll(x => { if (x.Car != null) return false; x.Sheet.Drop(); return true; });
                if (b.cars.Count >= CarsMarked) { b.cars[0].Sheet.Drop(); b.cars.RemoveAt(0); }
                s = new CarSheet { Car = car, Sheet = new Bullets.Sheet(car.Body, b.wet, OnCar, "Blood on the car") }; b.cars.Add(s);
            }
            var t = car.Body; float k = 1 / Mathf.Max(0.01f, t.lossyScale.x);
            s.Sheet.Lay(t.InverseTransformPoint(at2 + n * 0.006f), t.InverseTransformDirection(n), t.InverseTransformDirection(flat ? car.transform.right : Vector3.up), size * k, size * k, tile, flip, tint);
        }

        /// How big a splash can be here without hanging over an edge into thin air.
        public static bool Fits(GunProbe.Look look, Vector3 p, Vector3 n, float size, float slack, out float fit)
        {
            foreach (float k in new[] { 1, 0.75f, 0.5f, 0.32f })
            {
                fit = size * k; float u = Mathf.Min(0.95f, fit * 0.42f / look.Half); bool all = true;
                for (int i = 0; i < 4 && all; i++) all = look.At(i % 2 == 0 ? -u : u, i < 2 ? -u : u, out var q, out _) && Mathf.Abs(Vector3.Dot(q - p, n)) < slack;
                if (all) return true;
            }
            fit = 0; return false;
        }

        /// On the side of a car: the exact panel is found first, because doors curve in.
        public static void OnDoor(Vector3 at, Vector3 n, float size, Car car, int row)
        {
            // From right behind their back: any further out and it's them it finds, not the door.
            GunProbe.Ask(at, -n, 0, 0.12f, 0.06f, look => { if (car != null && look.At(0, 0, out var p, out var pn) && Vector3.Dot(at - p, n) < 0.45f) Splash(p, pn, size, car, row, row == 2 ? 0 : -1); });
        }

        /// A bloody hand on something.
        public static void Hand(Vector3 at, Vector3 n, Car car = null) => Splash(at, n, 0.27f, car, 2, 3, 0.85f);

        /// What flies on past somebody and lands on whatever's close behind them.
        public static void Behind(Vector3 at, Vector3 dir, float power)
        {
            if (!FightMap.On || dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            float far = 1.6f + power * 0.8f;
            if (!FightMap.Ray(at + dir * 0.05f, dir, far, out var wall, true, false))
            {
                // It comes down as it goes: onto a hood or a trunk, or a low wall.
                dir = (dir + Vector3.down * 0.42f).normalized;
                if (!FightMap.Ray(at + dir * 0.05f, dir, far, out wall, true, false)) return;
            }
            float size = Mathf.Lerp(0.5f, 1.15f, wall.Distance / far) * Mathf.Lerp(0.8f, 1.35f, Mathf.InverseLerp(0.6f, 2.2f, power));
            var car = wall.Car; bool onCar = car != null;
            if (onCar) size = Mathf.Min(size, 0.8f);
            // It starts past the one who was hit, or it finds them instead of what's behind them.
            GunProbe.Ask(at, dir, wall.Distance, size * 0.55f, Mathf.Clamp(wall.Distance - 0.35f, 0.05f, 0.45f), look =>
            {
                if (!look.At(0, 0, out var p, out var n) || !onCar && Mathf.Abs(n.y) >= 0.75f || onCar && car == null) return;
                if (Mathf.Abs(Vector3.Dot(p - at, dir) - wall.Distance) > (car != null ? 1 : 0.4f)) return;      // somebody walked in between
                if (Fits(look, p, n, size, onCar ? 0.12f : 0.05f, out float fit)) Splash(p, n, fit, car);
                else if (onCar) Splash(p, n, 0.24f, car);       // a mirror, a wheel arch: only a few drops
            });
        }

        // ---------- Footprints ----------

        /// Somewhere that wets the shoes of whoever steps in it.
        public static void Puddle(Vector3 at, float r)
        {
            var l = I.puddles; l.RemoveAll(p => p.until < Time.time);
            if (l.Count > 16) l.RemoveAt(0);
            l.Add((at, r, Time.time + 100));
        }

        public static bool InPuddle(Vector3 at)
        {
            if (me == null) return false;
            foreach (var p in me.puddles) { float x = p.at.x - at.x, z = p.at.z - at.z; if (p.until > Time.time && x * x + z * z < p.r * p.r) return true; }
            return false;
        }

        public static void Print(Vector3 at, Vector3 forward, bool left, float show) =>
            I.Down(at, forward, 0.31f, 0.31f, Tile(left ? 0 : 1, 3), false, Tint(0.35f, show));

        /// Gone: you're far away, or it's a new day.
        public static void Clear() { if (me == null) return; me.ground.Clear(); me.walls.Clear(); me.puddles.Clear(); }
    }

    /// Leaves bloody footprints for a dozen steps after somebody walks through a pool.
    public class BloodFeet : MonoBehaviour
    {
        const int Steps = 13;
        Vector3 last;
        int left;
        bool side;

        public static void On(Avatar a) { if (a != null && a.GetComponent<BloodFeet>() == null) a.gameObject.AddComponent<BloodFeet>().last = a.transform.position; }

        void Update()
        {
            var p = transform.position; var d = p - last; d.y = 0;
            float far = d.sqrMagnitude;
            if (far > 9) { last = p; return; }
            if (far < 0.62f * 0.62f) return;
            last = p; side = !side;
            if (BloodMarks.InPuddle(p)) left = Steps;
            else if (left > 0)
            {
                var f = d.normalized; var r = new Vector3(f.z, 0, -f.x);
                BloodMarks.Print(p + r * (side ? -0.1f : 0.1f), f, side, Mathf.Lerp(0.15f, 0.95f, left / (float)Steps)); left--;
            }
        }
    }
}
