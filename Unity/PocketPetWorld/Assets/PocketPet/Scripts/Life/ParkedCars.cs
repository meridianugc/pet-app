using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Every car that just stands there: car parks, curbs, driveways, loading docks, at home and abroad. Each is a light copy
    /// of a real car (Tools/blender/parked.py): NAME-park up close, NAME-parkfar (one draw) past Close meters, and past Joined meters
    /// a whole square of them is one shape, made of the NAME-parkdot copies.
    /// Say where one stands with Put, as often as you like: the same spot twice is one car. The cars are shared shapes, so a
    /// full lot costs hardly any memory, and only the ones near enough to see are switched on.
    public class ParkedCars : MonoBehaviour
    {
        const float Close = 55, Joined = 130, Seen = 420, SeenBig = 640, Slack = 8, Side = 80;
        const int Turns = 4;

        /// The paints, in the order parked.py puts them in CarPark.png.
        static readonly string[] Paints = { "#B9BEC4", "#1F2226", "#E9E8E4", "#8E1F24", "#23426B", "#5C6369", "#2F4A3C", "#C9A45C", "#E0702B", "#3B6E8F", "#F2B83A", "#1E2A50", "#E9A71E", "#7FB2B8", "#6E7B5A", "#C8322E" };
        /// What stands about in an ordinary car park.
        static readonly string[] Everyday = { "bl-sedan", "bl-hatch", "bl-suv", "bl-wagon", "bl-sedan", "bl-hauler", "bl-luxe", "bl-hatch", "bl-sedan", "bl-suv", "bl-sprint", "bl-wagon", "bl-van" };

        class Spot { public Vector3 At; public Quaternion Turn; public string Kind; public int Paint; public Transform Owner; public bool Mine, Big; public GameObject Near, Far; public int Shows; public Cell In; }
        class Cell { public Transform Owner; public Vector2Int Key; public bool Mine, Big, Stale = true, On, Gone; public Bounds Box; public readonly List<Spot> Cars = new List<Spot>(); public GameObject All; }

        static ParkedCars I;
        readonly List<Spot> spots = new List<Spot>(); readonly Dictionary<Vector3Int, Spot> at = new Dictionary<Vector3Int, Spot>();
        readonly List<Cell> cells = new List<Cell>(); readonly Dictionary<(Transform, Vector2Int), Cell> find = new Dictionary<(Transform, Vector2Int), Cell>();
        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();
        static readonly Material[] paint = new Material[16], rest = new Material[16]; static Material glass, whole;
        int turn;
        /// In a full car park only the couple dozen nearest are the close-up shape: this is how far that reaches now.
        const int Many = 22; float close = Close; int closeNow;

        /// How many stand somewhere, how many of them show now, and how many of those are the close-up shape (tests).
        public static (int all, int shown, int near) Count { get { if (I == null) return (0, 0, 0); int s = 0, n = 0; foreach (var p in I.spots) { if (p.Shows > 0 || p.In.On) s++; if (p.Shows == 2) n++; } return (I.spots.Count, s, n); } }

        /// Where they all stand (tests).
        public static List<(string kind, Vector3 at, float yaw)> All(Transform owner = null) { var l = new List<(string, Vector3, float)>(); if (I != null) foreach (var s in I.spots) if (owner == null || s.Owner == owner) l.Add((s.Kind, s.At, s.Turn.eulerAngles.y)); return l; }

        public static string Any(int seed) => Everyday[(seed % Everyday.Length + Everyday.Length) % Everyday.Length];

        /// A car of this kind at a spot in the world. It goes when owner goes (a country you leave); no owner: the home town.
        public static void Put(string kind, Vector3 where, float yaw, string hex, Transform owner = null)
        {
            if (I == null) I = new GameObject("Parked cars").AddComponent<ParkedCars>();
            // A piece of the West is made around zero and moved to its place later: its cars go straight there.
            if (owner == null && Town.I != null) { var piece = Town.I.Making; if (piece != null) { where = piece.W(where); yaw += piece.Yaw; owner = piece.Root; } else owner = Town.I.HomeRoot; }
            kind = Pickups.Mix(kind, where); var key = Vector3Int.RoundToInt(where * 4);
            if (I.at.TryGetValue(key, out var old))
            {
                if (old.Owner == owner && old.Kind == kind && (old.Turn * Vector3.forward - Quaternion.Euler(0, yaw, 0) * Vector3.forward).sqrMagnitude < 0.01f) return;
                I.Drop(old); I.spots.Remove(old); old.In.Cars.Remove(old); old.In.Stale = true;
            }
            var s = new Spot { At = where, Turn = Quaternion.Euler(0, yaw, 0), Kind = kind, Paint = Nearest(hex), Owner = owner, Mine = owner != null, Big = kind == "bl-semi" || kind == "bl-bus" || kind == "bl-tractor" };
            I.spots.Add(s); I.at[key] = s;
            var square = new Vector2Int(Mathf.FloorToInt(where.x / Side), Mathf.FloorToInt(where.z / Side));
            if (!I.find.TryGetValue((owner, square), out var c)) { c = new Cell { Owner = owner, Key = square, Mine = s.Mine, Box = new Bounds(where, Vector3.zero) }; I.find[(owner, square)] = c; I.cells.Add(c); }
            s.In = c; c.Cars.Add(s); c.Stale = true; c.Big |= s.Big; c.Box.Encapsulate(where);
        }

        /// Every one of them put up as it looks from close by, for a tour that reads the shapes of the town (wallscan).
        public static Transform StandAll(Transform owner = null) { var all = new GameObject("Standing cars").transform; if (I != null) foreach (var s in I.spots) if (s.Owner != null && (owner != null ? s.Owner == owner : s.Owner.gameObject.activeInHierarchy)) I.New(s, true).transform.SetParent(all, true); return all; }

        /// One that is always there in full, for a room or a story: not switched by distance.
        public static GameObject Make(Transform parent, string kind, Vector3 local, float yaw, string hex, params Material[] wear)
        {
            var go = new GameObject("Parked " + kind); go.transform.SetParent(parent, false); go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Dress(go, kind, Nearest(hex), true); if (wear.Length == 3) Wear(go.GetComponent<MeshRenderer>(), kind, wear);
            return go;
        }

        static int Nearest(string hex)
        {
            var c = Shapes.Hex(hex); int best = 0; float d = 9;
            for (int i = 0; i < Paints.Length; i++) { var p = Shapes.Hex(Paints[i]); float e = (p.r - c.r) * (p.r - c.r) + (p.g - c.g) * (p.g - c.g) + (p.b - c.b) * (p.b - c.b); if (e < d) { d = e; best = i; } }
            return best;
        }

        /// Unity numbers the surfaces of a model in its own order: which of paint (0), glass (1) and the rest (2) each one is.
        static readonly Dictionary<string, int[]> order = new Dictionary<string, int[]>();

        static Mesh Shape(string name)
        {
            if (shapes.TryGetValue(name, out var m) && m != null) return m;
            var model = Catalog.Find(name); var f = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null; m = f != null ? f.sharedMesh : null;
            if (m == null) Debug.LogError("[PocketPet] No parked car " + name);
            else { var mats = f.GetComponent<MeshRenderer>().sharedMaterials; var o = new int[mats.Length]; for (int i = 0; i < o.Length; i++) { string n = mats[i] != null ? mats[i].name : ""; o[i] = n.Contains("Paint") ? 0 : n.Contains("Glass") ? 1 : 2; } order[name] = o; }
            shapes[name] = m; return m;
        }

        static Material Lit(Color c, float smooth, float metal) { var m = new Material(Shapes.Mat(c, smooth)); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal); return m; }

        static Material Rest(int p)
        {
            if (rest[p] != null) return rest[p];
            var m = Lit(Color.white, 0.6f, 0.1f); m.name = "Car park " + p; m.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/CarPark"));
            m.SetTextureScale("_BaseMap", Vector2.one / 4); m.SetTextureOffset("_BaseMap", new Vector2(p % 4 / 4f, 0.75f - p / 4 / 4f)); return rest[p] = m;
        }

        static void Wear(MeshRenderer r, string kind, params Material[] three) { var o = order.TryGetValue(kind + "-park", out var found) ? found : new[] { 0, 1, 2 }; var m = new Material[o.Length]; for (int i = 0; i < m.Length; i++) m[i] = three[o[i]]; r.sharedMaterials = m; }

        static void Dress(GameObject go, string kind, int p, bool near)
        {
            go.AddComponent<MeshFilter>().sharedMesh = Shape(kind + (near ? "-park" : "-parkfar")); var r = go.AddComponent<MeshRenderer>();
            if (near)
            {
                if (glass == null) glass = Lit(Shapes.Hex("#1B242B"), 0.95f, 0.1f); if (paint[p] == null) paint[p] = Lit(Shapes.Hex(Paints[p]), 0.82f, 0.4f);
                Wear(r, kind, paint[p], glass, Rest(p));
                // Its shadow is thrown by the lighter shape, a finger inside the body so it never lies on the paint: a sixth of the work, and one draw instead of three.
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; var under = new GameObject("Shade"); under.layer = go.layer; under.transform.SetParent(go.transform, false); under.transform.localScale = new Vector3(0.97f, 0.98f, 0.985f); under.AddComponent<MeshFilter>().sharedMesh = Shape(kind + "-parkfar");
                var dark = under.AddComponent<MeshRenderer>(); dark.sharedMaterial = Rest(p); dark.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
            else { r.sharedMaterial = Rest(p); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        GameObject New(Spot s, bool near)
        {
            var go = new GameObject(s.Kind + (near ? "" : " far")); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(s.At, s.Turn); Dress(go, s.Kind, s.Paint, near); if (!s.Big) { go.layer = Reach.Lamp; if (near) go.transform.GetChild(0).gameObject.layer = Reach.Lamp; } return go;
        }

        class Dot { public Vector3[] V, N; public Vector2[] U; public int[] T; }
        static readonly Dictionary<string, Dot> dots = new Dictionary<string, Dot>();
        static Dot Small(string kind) { if (dots.TryGetValue(kind, out var d)) return d; var m = Shape(kind + "-parkdot"); return dots[kind] = m == null ? null : new Dot { V = m.vertices, N = m.normals, U = m.uv, T = m.triangles }; }

        /// The whole square as one shape, around its own middle.
        void Join(Cell c)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>(); var mid = c.Box.center;
            foreach (var s in c.Cars)
            {
                var d = Small(s.Kind); if (d == null) continue; int b = v.Count; var to = s.At - mid; var off = new Vector2(s.Paint % 4 / 4f, 0.75f - s.Paint / 4 / 4f);
                for (int i = 0; i < d.V.Length; i++) { v.Add(s.Turn * d.V[i] + to); n.Add(s.Turn * d.N[i]); u.Add(d.U[i] / 4 + off); }
                foreach (int i in d.T) t.Add(b + i);
            }
            if (c.All == null) { c.All = new GameObject("Parked cars joined"); c.All.transform.SetParent(transform, false); c.All.AddComponent<MeshFilter>(); var r = c.All.AddComponent<MeshRenderer>(); if (whole == null) { whole = Lit(Color.white, 0.6f, 0.1f); whole.name = "Car park"; whole.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/CarPark")); } r.sharedMaterial = whole; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var f = c.All.GetComponent<MeshFilter>(); if (f.sharedMesh != null) Destroy(f.sharedMesh);
            var m = new Mesh { name = "Parked cars", indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.UploadMeshData(true);
            f.sharedMesh = m; c.All.transform.position = mid; if (!c.Big) c.All.layer = Reach.Lamp; c.Stale = false;
        }

        void Part(Cell c) { if (c.All == null) return; Destroy(c.All.GetComponent<MeshFilter>().sharedMesh); Destroy(c.All); c.All = null; c.On = false; c.Stale = true; }

        void Show(Spot s, int want)
        {
            if (want == s.Shows) return;
            if (want == 2 && s.Near == null) s.Near = New(s, true); if (want == 1 && s.Far == null) s.Far = New(s, false);
            if (s.Near != null) s.Near.SetActive(want == 2); if (s.Far != null) s.Far.SetActive(want == 1);
            s.Shows = want;
        }

        void Drop(Spot s) { if (s.Near != null) Destroy(s.Near); if (s.Far != null) Destroy(s.Far); s.Near = s.Far = null; s.Shows = 0; }

        void OnDestroy() { foreach (var c in cells) Part(c); if (I == this) I = null; }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            var me = cam.transform.position; float zoom = Reach.Zoom; turn = (turn + 1) % Turns; bool gone = false;
            if (turn == 0) { closeNow = 0; foreach (var c in cells) if (!c.On) foreach (var s in c.Cars) if (s.Shows == 2) closeNow++; if (closeNow > Many) close = Mathf.Max(20, close * 0.95f); else if (closeNow < Many - 6) close = Mathf.Min(Close, close * 1.03f); }
            for (int i = turn; i < cells.Count; i += Turns)
            {
                var c = cells[i];
                if (c.Mine && c.Owner == null) { foreach (var s in c.Cars) { Drop(s); at.Remove(Vector3Int.RoundToInt(s.At * 4)); s.Kind = null; } Part(c); c.Gone = gone = true; continue; }
                float d = Mathf.Sqrt(c.Box.SqrDistance(me)) / zoom, end = c.Big ? SeenBig : Seen; bool up = c.Owner == null || c.Owner.gameObject.activeInHierarchy, on = up && d < end + (c.On ? Slack : 0) && d > Joined - (c.On ? Slack : 0);
                if (on)
                {
                    if (c.Stale) Join(c); if (!c.On) { c.All.SetActive(true); c.On = true; foreach (var s in c.Cars) Drop(s); }
                    else foreach (var s in c.Cars) Show(s, 0);
                    continue;
                }
                bool near = up && d <= Joined; var sight = near && Abroad.Here == Abroad.Coast && Abroad.Coast != null && Town.I != null ? Town.I.WestSight : null; foreach (var s in c.Cars) Show(s, !near || sight != null && sight.Behind(s.At, s.Big ? 7 : 3, s.At.y + (s.Big ? 4.5f : 2.4f)) ? 0 : Vector3.Distance(me, s.At) / zoom < close + (s.Shows == 2 ? Mathf.Min(Slack, close * 0.12f) : 0) ? 2 : 1);
                if (c.On) { c.All.SetActive(false); c.On = false; } if (!near && c.All != null && d > end + 200) Part(c);
            }
            if (gone) { spots.RemoveAll(s => s.Kind == null); foreach (var c in cells) if (c.Gone) find.Remove((c.Owner, c.Key)); cells.RemoveAll(c => c.Gone); }
        }
    }
}
