using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Every car that just stands there: car parks, curbs, driveways, loading docks, at home and abroad. Each is a light copy
    /// of a real car (Tools/blender/parked.py): NAME-park up close, and NAME-parkfar, which is one draw, past Close meters.
    /// Say where one stands with Put, as often as you like: the same spot twice is one car. The cars are shared shapes, so a
    /// full lot costs hardly any memory, and only the ones near enough to see are switched on.
    public class ParkedCars : MonoBehaviour
    {
        const float Close = 55, Seen = 420, SeenBig = 640, Slack = 8;
        const int Turns = 4;

        /// The paints, in the order parked.py puts them in CarPark.png.
        static readonly string[] Paints = { "#B9BEC4", "#1F2226", "#E9E8E4", "#8E1F24", "#23426B", "#5C6369", "#2F4A3C", "#C9A45C", "#E0702B", "#3B6E8F", "#F2B83A", "#1E2A50", "#E9A71E", "#7FB2B8", "#6E7B5A", "#C8322E" };
        /// What stands about in an ordinary car park.
        static readonly string[] Everyday = { "bl-sedan", "bl-hatch", "bl-suv", "bl-wagon", "bl-sedan", "bl-hauler", "bl-luxe", "bl-hatch", "bl-sedan", "bl-suv", "bl-sprint", "bl-wagon", "bl-van" };

        class Spot { public Vector3 At; public Quaternion Turn; public string Kind; public int Paint; public Transform Owner; public bool Mine, Big; public GameObject Near, Far; public int Shows; }

        static ParkedCars I;
        readonly List<Spot> spots = new List<Spot>(); readonly Dictionary<Vector3Int, Spot> at = new Dictionary<Vector3Int, Spot>();
        static readonly Dictionary<string, Mesh> shapes = new Dictionary<string, Mesh>();
        static readonly Material[] paint = new Material[16], rest = new Material[16]; static Material glass;
        int turn;

        /// How many stand somewhere, how many of them show now, and how many of those are the close-up shape (tests).
        public static (int all, int shown, int near) Count { get { if (I == null) return (0, 0, 0); int s = 0, n = 0; foreach (var p in I.spots) { if (p.Shows > 0) s++; if (p.Shows == 2) n++; } return (I.spots.Count, s, n); } }

        /// Where they all stand (tests).
        public static List<(string kind, Vector3 at, float yaw)> All() { var l = new List<(string, Vector3, float)>(); if (I != null) foreach (var s in I.spots) l.Add((s.Kind, s.At, s.Turn.eulerAngles.y)); return l; }

        public static string Any(int seed) => Everyday[(seed % Everyday.Length + Everyday.Length) % Everyday.Length];

        /// A car of this kind at a spot in the world. It goes when owner goes (a country you leave); no owner: the home town.
        public static void Put(string kind, Vector3 where, float yaw, string hex, Transform owner = null)
        {
            if (I == null) I = new GameObject("Parked cars").AddComponent<ParkedCars>();
            // A piece of the West is made around zero and moved to its place later: its cars go straight there.
            if (owner == null && Town.I != null) { var piece = Town.I.Making; if (piece != null) { where = piece.W(where); yaw += piece.Yaw; owner = piece.Root; } else owner = Town.I.HomeRoot; }
            var key = Vector3Int.RoundToInt(where * 4);
            if (I.at.TryGetValue(key, out var old)) { if (old.Kind == kind && (old.Turn * Vector3.forward - Quaternion.Euler(0, yaw, 0) * Vector3.forward).sqrMagnitude < 0.01f) { old.Owner = owner; old.Mine = owner != null; return; } I.Drop(old); I.spots.Remove(old); }
            var s = new Spot { At = where, Turn = Quaternion.Euler(0, yaw, 0), Kind = kind, Paint = Nearest(hex), Owner = owner, Mine = owner != null, Big = kind == "bl-semi" || kind == "bl-bus" || kind == "bl-tractor" };
            I.spots.Add(s); I.at[key] = s;
        }

        /// One that is always there in full, for a room or a story: not switched by distance.
        public static GameObject Make(Transform parent, string kind, Vector3 local, float yaw, string hex, params Material[] wear)
        {
            var go = new GameObject("Parked " + kind); go.transform.SetParent(parent, false); go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            Dress(go, kind, Nearest(hex), true); if (wear.Length == 3) go.GetComponent<MeshRenderer>().sharedMaterials = wear;
            return go;
        }

        static int Nearest(string hex)
        {
            var c = Shapes.Hex(hex); int best = 0; float d = 9;
            for (int i = 0; i < Paints.Length; i++) { var p = Shapes.Hex(Paints[i]); float e = (p.r - c.r) * (p.r - c.r) + (p.g - c.g) * (p.g - c.g) + (p.b - c.b) * (p.b - c.b); if (e < d) { d = e; best = i; } }
            return best;
        }

        static Mesh Shape(string name)
        {
            if (shapes.TryGetValue(name, out var m) && m != null) return m;
            var model = Catalog.Find(name); var f = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null; m = f != null ? f.sharedMesh : null;
            if (m == null) Debug.LogError("[PocketPet] No parked car " + name);
            shapes[name] = m; return m;
        }

        static Material Lit(Color c, float smooth, float metal) { var m = new Material(Shapes.Mat(c, smooth)); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal); return m; }

        static Material Rest(int p)
        {
            if (rest[p] != null) return rest[p];
            var m = Lit(Color.white, 0.6f, 0.1f); m.name = "Car park " + p; m.SetTexture("_BaseMap", Resources.Load<Texture2D>("PocketPet/CarPark"));
            m.SetTextureScale("_BaseMap", Vector2.one / 4); m.SetTextureOffset("_BaseMap", new Vector2(p % 4 / 4f, 0.75f - p / 4 / 4f)); return rest[p] = m;
        }

        static void Dress(GameObject go, string kind, int p, bool near)
        {
            go.AddComponent<MeshFilter>().sharedMesh = Shape(kind + (near ? "-park" : "-parkfar")); var r = go.AddComponent<MeshRenderer>();
            if (near)
            {
                if (glass == null) glass = Lit(Shapes.Hex("#1B242B"), 0.95f, 0.1f); if (paint[p] == null) paint[p] = Lit(Shapes.Hex(Paints[p]), 0.82f, 0.4f);
                r.sharedMaterials = new[] { paint[p], glass, Rest(p) };
            }
            else { r.sharedMaterial = Rest(p); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        }

        GameObject New(Spot s, bool near)
        {
            var go = new GameObject(s.Kind + (near ? "" : " far")); go.transform.SetParent(transform, false); go.transform.SetPositionAndRotation(s.At, s.Turn); Dress(go, s.Kind, s.Paint, near); if (!s.Big) go.layer = Reach.Lamp; return go;
        }

        void Drop(Spot s) { if (s.Near != null) Destroy(s.Near); if (s.Far != null) Destroy(s.Far); s.Near = s.Far = null; s.Shows = 0; }

        void OnDestroy() { if (I == this) I = null; }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            var me = cam.transform.position; float zoom = Reach.Zoom; turn = (turn + 1) % Turns; bool gone = false;
            for (int i = turn; i < spots.Count; i += Turns)
            {
                var s = spots[i]; int want = 0;
                if (s.Mine && s.Owner == null) { Drop(s); s.Kind = null; gone = true; continue; }
                if (s.Owner == null || s.Owner.gameObject.activeInHierarchy)
                {
                    float d = Vector3.Distance(me, s.At) / zoom, far = s.Big ? SeenBig : Seen;
                    want = d < Close + (s.Shows == 2 ? Slack : 0) ? 2 : d < far + (s.Shows > 0 ? Slack : 0) ? 1 : 0;
                    if (want == 0 && d > far + 200) Drop(s);
                }
                if (want == s.Shows) continue;
                if (want == 2 && s.Near == null) s.Near = New(s, true); if (want == 1 && s.Far == null) s.Far = New(s, false);
                if (s.Near != null) s.Near.SetActive(want == 2); if (s.Far != null) s.Far.SetActive(want == 1);
                s.Shows = want;
            }
            if (gone) { for (int i = spots.Count - 1; i >= 0; i--) if (spots[i].Kind == null) { at.Remove(Vector3Int.RoundToInt(spots[i].At * 4)); spots.RemoveAt(i); } }
        }
    }
}
