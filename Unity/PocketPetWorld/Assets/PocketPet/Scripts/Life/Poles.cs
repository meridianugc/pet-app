using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A street lamp or traffic signal. It never stops a car: hit it, head on or sideways in a drift, and it
    /// snaps off at the foot, goes dark and tumbles away. Once you're gone and not looking it's back in place.
    public class Pole : MonoBehaviour
    {
        const float Cell = 16, Thick = 0.13f;
        const int MostDown = 40;

        public string Kind = "street";
        public float High = 5.6f;
        /// Which way its arm sticks out (its own direction; zero: none, or the same all round).
        public Vector3 Arm;
        /// Its bulb, which goes out, and the light it throws, which goes at once.
        readonly List<Lit> bulbs = new List<Lit>(), glare = new List<Lit>();

        /// Something that shines. It's shrunk to nothing to put it out: whether it's drawn at all is up to the time of day.
        class Lit
        {
            readonly Transform t; readonly Light light; readonly Vector3 size; readonly float range; public bool On { get; private set; } = true;
            public Lit(Transform t) { this.t = t; size = t.localScale; if (t.TryGetComponent(out light)) range = light.range; }
            public void Show(bool on)
            {
                if (on == On || t == null) return;
                On = on; t.localScale = on ? size : Vector3.zero; if (light != null) light.range = on ? range : 0;
            }
        }

        public Pole Bulb(Transform t) { bulbs.Add(new Lit(t)); return this; }
        public Pole Glare(Transform t) { glare.Add(new Lit(t)); return this; }
        static void Show(List<Lit> some, bool on) { foreach (var l in some) l.Show(on); }

        public bool Down { get; private set; }
        public Vector3 Foot { get; private set; }

        // ---------- Where they stand ----------

        static readonly Dictionary<(int, int), List<Pole>> cells = new Dictionary<(int, int), List<Pole>>();
        static readonly List<Pole> down = new List<Pole>();
        static readonly List<Pole> found = new List<Pole>();
        public static int Standing { get; private set; }
        public static IReadOnlyList<Pole> Fallen => down;

        /// For the tests: every pole that's up right now.
        public static List<Pole> All() { var l = new List<Pole>(); foreach (var c in cells.Values) l.AddRange(c); return l; }

        static (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));
        (int, int) key; Vector3 homeAt; Quaternion homeTurn;

        void OnEnable()
        {
            homeAt = transform.localPosition; homeTurn = transform.localRotation; Foot = transform.position;
            key = Key(Foot.x, Foot.z);
            if (!cells.TryGetValue(key, out var l)) cells[key] = l = new List<Pole>();
            l.Add(this); Standing++;
        }

        void OnDisable()
        {
            if (cells.TryGetValue(key, out var l) && l.Remove(this)) Standing--;
            if (Down) Restore();
        }

        /// Every pole that belongs within a few meters of here, standing or not. Good until the next call.
        public static List<Pole> Around(Vector3 p, float reach)
        {
            found.Clear();
            var (x0, z0) = Key(p.x - reach, p.z - reach); var (x1, z1) = Key(p.x + reach, p.z + reach);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (cells.TryGetValue((x, z), out var l)) found.AddRange(l);
            return found;
        }

        /// Is this small footprint a pole's?
        public static bool Owns(Rect r)
        {
            if (r.width > 0.9f || r.height > 0.9f) return false;
            var c = r.center; var (x0, z0) = Key(c.x - 0.5f, c.y - 0.5f); var (x1, z1) = Key(c.x + 0.5f, c.y + 0.5f);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    if (cells.TryGetValue((x, z), out var l))
                        foreach (var q in l) if (Mathf.Abs(q.Foot.x - c.x) < 0.4f && Mathf.Abs(q.Foot.z - c.y) < 0.4f) return true;
            return false;
        }

        // ---------- Lamps drawn in a Kit ----------

        /// The same lamp stands in hundreds of places: its shape is made once.
        static readonly Dictionary<string, GameObject> patterns = new Dictionary<string, GameObject>();
        static Transform shelf;

        /// Puts up a lamp. draw fills the post, the bulb and the light on the ground, standing at zero with its
        /// arm along z. glows gets the bulb and the light, to be lit after dark (null: they're always on).
        public static Pole Stand(Transform parent, string kind, Vector3 at, Quaternion turn, float high, Vector3 arm, List<Renderer> glows, Action<Kit, Kit, Kit> draw, Action<Transform> more = null, bool shadows = true)
        {
            if (!patterns.TryGetValue(kind, out var pattern) || pattern == null)
            {
                if (shelf == null) { shelf = new GameObject("Lamp patterns").transform; shelf.position = Vector3.down * 500; shelf.gameObject.SetActive(false); }
                pattern = new GameObject("Street lamp"); pattern.transform.SetParent(shelf, false);
                var body = new Kit { Chart = true }; var bulb = new Kit(); var glare = new Kit();
                draw(body, bulb, glare);
                body.Build(pattern.transform, "Post", shadows, true); more?.Invoke(pattern.transform);
                bulb.Build(pattern.transform, "Bulb", false, true); glare.Build(pattern.transform, "Glare", false, true);
                foreach (var f in pattern.GetComponentsInChildren<MeshFilter>(true)) f.sharedMesh.name = "lamp pattern";     // shared: the ShapeShelf leaves it alone
                foreach (var r in pattern.GetComponentsInChildren<MeshRenderer>(true)) r.gameObject.layer = Reach.Lamp;
                foreach (var part in new[] { "Bulb", "Glare" }) foreach (var r in pattern.transform.Find(part).GetComponentsInChildren<Renderer>(true)) r.receiveShadows = false;
                patterns[kind] = pattern;
            }
            var go = Instantiate(pattern, parent, false); go.name = pattern.name;
            go.transform.localPosition = at; go.transform.localRotation = turn;
            var p = Of(go, high, arm); p.Kind = kind;
            foreach (var part in new[] { "Bulb", "Glare" })
            {
                var t = go.transform.Find(part);
                if (part == "Bulb") p.Bulb(t); else p.Glare(t);
                if (glows != null) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { r.enabled = false; glows.Add(r); }
            }
            return p;
        }

        /// Makes something that already stands there one of the poles.
        public static Pole Of(GameObject go, float high, Vector3 arm)
        {
            var p = go.AddComponent<Pole>(); p.High = high; p.Arm = arm;
            return p;
        }

        // ---------- Knocked down ----------

        Vector3 a, b, va, vb;          // its foot and its top, and how they move
        float roll, age, quiet, struck, dark; bool still;
        readonly List<Rect> near = new List<Rect>();

        /// Hit at the foot by something moving at v; side is which way it's off the middle of what hit it.
        public void Snap(Vector3 v, Vector3 side)
        {
            if (Down) return;
            if (down.Count >= MostDown) down[0].Restore();
            Down = true; still = false; age = quiet = 0; struck = 0.5f; down.Add(this);
            v.y = 0; float s = v.magnitude; var go = s > 0.1f ? v.normalized : side;
            if (s > 20) s = Mathf.Min(20 + (s - 20) * 0.6f, 38);        // on the highway it would go on for blocks
            a = transform.position; b = a + transform.up * High;
            if (s < 4)
            {
                // Nudged: it keels over the way you're going.
                va = go * s * 0.5f; vb = go * (s * 0.6f + 1.4f);
            }
            else
            {
                // The foot is swept away and the top comes after it, end over end, up and off to one side.
                var off = side * (1.2f + s * 0.1f) * UnityEngine.Random.Range(0.8f, 1.4f);
                float up = 3.2f + s * 0.17f;
                va = go * s * 1.28f + off + Vector3.up * (up + s * 0.06f);
                vb = go * s * UnityEngine.Random.Range(0.72f, 0.86f) + off * 0.7f + Vector3.up * up;
            }
            roll = UnityEngine.Random.Range(-1f, 1f) * Mathf.Min(40 + s * 9, 300);
            Show(glare, false);
            dark = 0.35f;
            near.Clear();
            foreach (var r in Car.Solids) if (Mathf.Max(r.width, r.height) > 0.9f && r.xMin < a.x + 45 && r.xMax > a.x - 45 && r.yMin < a.z + 45 && r.yMax > a.z - 45) near.Add(r);
            var hit = a + Vector3.up * 0.5f;
            Car.Crunch(hit, Mathf.Clamp(s * 0.62f, 3, 24));
            if (s > 5) Bullets.Burst(hit, -go, go, Bullets.Kind.Metal, Mathf.Clamp(s / 12, 0.8f, 2.5f));
        }

        /// Run into while it lies there or is still in the air: it gets kicked along.
        public void Kick(Vector3 v, Vector3 side, bool foot)
        {
            if (struck > 0) return;
            struck = 0.4f; still = false; quiet = 0;
            var push = v * 0.8f + side * (1.5f + v.magnitude * 0.12f) + Vector3.up * Mathf.Min(1 + v.magnitude * 0.08f, 3.5f);
            if (foot) { va = push; vb = Vector3.Lerp(vb, push, 0.45f); } else { vb = push; va = Vector3.Lerp(va, push, 0.45f); }
            Car.Crunch(foot ? a : b, Mathf.Clamp(v.magnitude * 0.35f, 2, 8));
        }

        /// For the tests: come to rest.
        public bool AtRest => Down && still;

        /// The two ends, for the car that may run over it.
        public (Vector3 foot, Vector3 top) Ends => (a, b);

        void Update()
        {
            if (!Down) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            age += dt; struck = Mathf.Max(0, struck - dt);
            if (dark > 0)
            {
                // The bulb stutters and dies.
                dark -= dt; bool on = dark > 0 && Mathf.Repeat(dark * 17, 1) > 0.5f;
                Show(bulbs, on);
            }
            if (still) { Leave(); return; }

            float ga = Town.GroundY(a.x, a.z, a.y + 0.4f), gb = Town.GroundY(b.x, b.z, b.y + 0.4f);
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.009f)); float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                va.y -= 13 * h; vb.y -= 13 * h;
                Vector3 a0 = a, b0 = b;
                a += va * h; b += vb * h;
                var d = b - a; float len = Mathf.Max(d.magnitude, 0.01f); var fix = d * ((len - High) / len * 0.5f);
                a += fix; b -= fix;
                va = (a - a0) / h; vb = (b - b0) / h;
                Land(ref a, ref va, ga, h); Land(ref b, ref vb, gb, h);
                Wall(ref a, ref va); Wall(ref b, ref vb);
            }
            var dir = (b - a).normalized; var turn = transform.rotation;
            turn = Quaternion.FromToRotation(turn * Vector3.up, dir) * turn;
            bool lying = a.y < ga + 0.4f && b.y < gb + 0.6f;
            if (lying)
            {
                // Its arm comes to rest on the ground instead of in it.
                float lean = Arm.sqrMagnitude > 0 ? (turn * Arm).y : 0;
                float way = Vector3.Dot(Vector3.Cross(dir, turn * Arm), Vector3.up);
                roll += -lean * (way >= 0 ? 1 : -1) * 900 * dt; roll *= Mathf.Exp(-5 * dt);
            }
            transform.SetPositionAndRotation(a, Quaternion.AngleAxis(roll * dt, dir) * turn);
            quiet = lying && va.sqrMagnitude + vb.sqrMagnitude < 0.12f && Mathf.Abs(roll) < 12 ? quiet + dt : 0;
            if (quiet > 0.4f || age > 14 && lying) still = true;
        }

        void Land(ref Vector3 p, ref Vector3 v, float ground, float h)
        {
            if (p.y > ground + Thick) return;
            p.y = ground + Thick;
            if (v.y < -3.5f) Car.Crunch(p, Mathf.Min(-v.y * 0.8f, 7));
            if (v.y < 0) v.y = v.y < -1 ? -v.y * 0.3f : 0;
            float y = v.y; v.y = 0; v = Vector3.MoveTowards(v, Vector3.zero, 9 * h); v.y = y;
        }

        void Wall(ref Vector3 p, ref Vector3 v)
        {
            foreach (var r in near)
            {
                if (p.x <= r.xMin || p.x >= r.xMax || p.z <= r.yMin || p.z >= r.yMax) continue;
                float w = p.x - r.xMin, e = r.xMax - p.x, s = p.z - r.yMin, n = r.yMax - p.z, least = Mathf.Min(Mathf.Min(w, e), Mathf.Min(s, n));
                if (least > 2.5f) continue;        // it started out in there
                if (least == w) { p.x = r.xMin; v.x = -Mathf.Abs(v.x) * 0.3f; }
                else if (least == e) { p.x = r.xMax; v.x = Mathf.Abs(v.x) * 0.3f; }
                else if (least == s) { p.z = r.yMin; v.z = -Mathf.Abs(v.z) * 0.3f; }
                else { p.z = r.yMax; v.z = Mathf.Abs(v.z) * 0.3f; }
            }
        }

        /// Lying there: once you're well away and can't see either end of the change, it stands again.
        void Leave()
        {
            if (age < 25 || (Time.frameCount + key.Item1 + key.Item2) % 30 != 0) return;
            var cam = Camera.main; if (cam == null) return;
            bool Unseen(Vector3 p) { var d = p - cam.transform.position; float far = d.magnitude; return far > 220 || far > 45 && Vector3.Dot(d, cam.transform.forward) < 0; }
            if (Unseen(transform.position) && Unseen(Foot)) Restore();
        }

        public void Restore()
        {
            if (!Down) return;
            Down = false; down.Remove(this);
            transform.localPosition = homeAt; transform.localRotation = homeTurn;
            Show(bulbs, true); Show(glare, true);
        }
    }

    /// Bulbs strung between two lamps come down with either of them.
    public class PoleString : MonoBehaviour
    {
        readonly List<Pole> posts = new List<Pole>(); Vector3 from, to; bool looked; Renderer[] parts; bool up = true;

        public static void Hang(Transform parent, Vector3 a, Vector3 b, Action<Kit> draw)
        {
            var k = new Kit { Chart = true }; draw(k);
            var go = k.Build(parent, "Light string", false, true);
            var s = go.AddComponent<PoleString>(); s.from = a; s.to = b; s.parts = go.GetComponentsInChildren<Renderer>(true);
        }

        void Update()
        {
            if (!looked)
            {
                looked = true;
                foreach (var end in new[] { from, to })
                {
                    var p = transform.parent.TransformPoint(end);
                    foreach (var q in Pole.Around(p, 1)) if (Mathf.Abs(q.Foot.x - p.x) < 0.5f && Mathf.Abs(q.Foot.z - p.z) < 0.5f) posts.Add(q);
                }
            }
            if (Pole.Fallen.Count == 0 && up) return;
            bool want = true;
            foreach (var q in posts) if (q != null && q.Down) want = false;
            if (want == up) return;
            up = want;
            foreach (var r in parts) if (r != null) r.enabled = up;
        }
    }
}
