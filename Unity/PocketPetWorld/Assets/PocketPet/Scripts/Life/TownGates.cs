using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The stands round the concourses at Maple International, seen from outside. Across the field each one is a light plane and a
    /// plain bridge; the few you're nearest to are the real thing, with the ramp crew at work round them (LifeMaple.cs says which).
    public partial class Town
    {
        /// The stand's own space: the glass at zero, the plane nosing in from behind.
        static Quaternion StandTurn(MapleGates.Stand st) => Quaternion.Euler(0, st.Yaw, 0);

        internal void DressGate(MapleGates.Stand st)
        {
            FarGone(st.Far); FarGone(st.Near); st.Near = null; bool mine = st.Gate >= 0 && MapleGates.Mine[st.Gate]; var s = st.S; st.Shown = GateKey(st);
            var far = st.Far = new GameObject("Far").transform; far.SetParent(st.Root, false); var k = new Kit { Chart = true }; string hex = mine ? MapleGates.Hex : st.Hex; var white = Shapes.Mat(Shapes.Hex("#ECEBE6"), 0.3f); var trim = Shapes.Mat(Shapes.Hex(hex), 0.4f); var glass = Shapes.Mat(Shapes.Hex("#33475A"), 0.88f); var steel = Shapes.Mat(Shapes.Hex("#8E969E"), 0.5f);
            // A plain bridge: the arm, its window band, the cab at the door, one leg.
            var (hub, door) = AirYard.BridgeEnds(0, 0, MapleGates.Stand.Nose, s != null, s); Vector3 a = hub + V(0, 1.3f, 0), b = door + V(0, 1.25f, 0), d = b - a; var q = Quaternion.LookRotation(d); k.Box(white, V(1.6f, 5.2f, hub.z), V(3.8f, 2.6f, 2.4f), 0, 0.5f, true, true); k.Box(white, (a + b) / 2, V(2.2f, 2.6f, d.magnitude), q, Vector2.one, true, true); k.Box(glass, (a + b) / 2 + V(0, 0.25f, 0), V(2.26f, 0.8f, d.magnitude - 1), q, Vector2.one, true, true); k.Box(trim, (a + b) / 2 - V(0, 1.0f, 0), V(2.28f, 0.36f, d.magnitude), q, Vector2.one, true, true); k.Box(white, b + V(0, 0, 0.2f), V(3, 2.8f, 2.4f), 0, 0.5f, true, true); var leg = Vector3.Lerp(a, b, 0.76f); k.Box(steel, V(leg.x, leg.y / 2 - 0.7f, leg.z), V(0.5f, leg.y - 1.4f, 2.2f), q.eulerAngles.y);
            k.Build(far, "Bridge", true, true); Place(far, st);
            if (s != null && !mine) { var p = new Kit { Chart = true }; MapleGates.FarPlane(p, s, st.Paint); var t = p.Build(far, "Plane", true, true).transform; t.SetParent(st.Root, false); t.SetPositionAndRotation(st.Spot(s), StandTurn(st)); t.SetParent(far, true); }
            Sign(st.Wall + StandTurn(st) * V(6, 8.9f, -0.35f), st.Yaw + 180, st.Label, hex, 2.4f, 1.3f, far); if (mine) Sign(st.Wall + StandTurn(st) * V(0, 8.9f, -0.35f), st.Yaw + 180, MapleGates.Brand, hex, 8.4f, 1.1f, far);
        }

        /// Drawn at the middle of the map facing west, then put where it belongs.
        static void Place(Transform t, MapleGates.Stand st) { t.SetPositionAndRotation(st.Wall, Quaternion.Euler(0, st.Yaw - 270, 0)); }
        internal static string GateKey(MapleGates.Stand st) => st.Gate < 0 ? "" : MapleGates.Key(st.Gate) + (st.S == null ? "-" : st.S.Id);
        static void FarGone(Transform t) { if (t == null) return; foreach (var f in t.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.name == Kit.KitMesh) Object.Destroy(f.sharedMesh); Object.Destroy(t.gameObject); }

        /// The real thing: the plane, its bridge with steps, paint on the ground, belts and trucks and people. solid: what stops you.
        internal void NearGate(MapleGates.Stand st, System.Action<Rect> solid, Material clear, bool full)
        {
            var near = st.Near = new GameObject("Near").transform; near.SetParent(st.Root, false); bool mine = st.Gate >= 0 && MapleGates.Mine[st.Gate]; var s = st.S; int seed = st.Label.GetHashCode2() % 97; string hex = mine ? MapleGates.Hex : st.Hex; var turn = Quaternion.Euler(0, st.Yaw - 270, 0); const float nose = MapleGates.Stand.Nose;
            void Block(float x0, float z0, float x1, float z1) { Vector3 a = st.Wall + turn * V(x0, 0, z0), b = st.Wall + turn * V(x1, 0, z1); solid(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z))); }
            var y = new AirYard { Root = near, Clear = clear, Solid = Block, Sign = (at, yaw, text, c, w, h) => Sign(at, yaw, text, c, w, h, near) };
            y.Bridge(0, 0, nose, st.Label, hex, s != null, s); var k = new Kit { Chart = true }; if (s == null || s.Span < 19) y.StandPaint(k, nose, 0, 44, st.Label); k.Build(near, "Paint", false, true); if (mine) Sign(V(0.14f, 9.3f, 0), 90, MapleGates.Brand, hex, 8.4f, 1.0f, near);
            if (s != null)
            {
                if (!mine) y.Plane(s.Name, V(nose + s.NoseD, 0, 0), 270, s, st.Paint); if (full) { y.Turnround(nose, 0, seed, st.Paint.Tail, true, seed % 3 != 0, seed % 4 != 1, s, true); float wide = Mathf.Max(0, s.Half - 1.98f), hold = nose + (s.Holds.Length > 0 ? s.Holds[0] : 9.6f); near.gameObject.AddComponent<BagBelt>().Set(V(hold + 0.3f, 1.27f, 5.7f + wide + 4.1f), V(hold + 0.3f, s.Belly + 0.78f, 5.7f + wide - 3.9f), seed); }
            }
            Place(near, st);
        }

        /// Maple Air's maintenance hangar, open to the taxi lane: you walk or roll straight in under a plane up on jacks. What's
        /// inside goes up as you come near (LifeFieldIn.cs).
        public static readonly Rect MapleBay = Rect.MinMaxRect(579, 853, 629, 909); internal static readonly Vector3 MapleJacked = new Vector3(606.6f, AirYard.OnJacks, 881);
        void MapleHangar()
        {
            var on = new GameObject("Maple hangar").transform; on.SetParent(AirRoot, false); var b = MapleBay; var y = new AirYard { Root = on, Solid = (x0, z0, x1, z1) => Solids.Add(Rect.MinMaxRect(x0, z0, x1, z1)), Sign = (at, yaw, text, hex, w, h) => Sign(at, yaw, text, hex, w, h, on) };
            y.Hangar(b.xMin, b.yMin, b.xMax, b.yMax, "MAPLE AIR MAINTENANCE", "#C8372D", false); Airframe.Bare = -1; y.Plane("On jacks", MapleJacked, 270, AirSpec.Medium, Jet.MapleAir); Airframe.Bare = 0; Roofs.Add((b, 19)); Map.Add((b, Shapes.Hex("#C7CBD1"), 3));
        }

        /// Who works there, in the world's own space: feeding the belt, minding the fuel, a chief with a clipboard, somebody walking the wing.
        internal static List<AirYard.Person> GateCrew(MapleGates.Stand st)
        {
            var list = new List<AirYard.Person>(); var s = st.S; if (s == null) return list; var turn = Quaternion.Euler(0, st.Yaw - 270, 0); const float n = MapleGates.Stand.Nose; float wide = Mathf.Max(0, s.Half - 1.98f), hold = n + (s.Holds.Length > 0 ? s.Holds[0] : 9.6f); int look = Mathf.Abs(st.Label.GetHashCode2()) % 40;
            void Add(float x, float z, float yaw, string model, Gesture.Kind does) => list.Add(new AirYard.Person { At = st.Wall + turn * V(x, 0, z), Yaw = yaw + turn.eulerAngles.y, Model = model, Look = look++, Does = does });
            Add(hold + 1.7f, 5.7f + wide + 4.4f, 270, "Worker_Male", Gesture.Kind.Lift); Add(hold - 1.2f, 5.7f + wide + 4.9f, 90, "Worker_Female", Gesture.Kind.Box); Add(n + s.WingD - 2.6f, -s.Span * 0.74f + 1.5f, 90, "Worker_Male", Gesture.Kind.Watch); Add(n - 1.2f, 1.9f, 60, "Worker_Female", Gesture.Kind.Clipboard); return list;
        }
    }

    /// Bags riding up the belt into the hold, one after another, with a gap now and then.
    public class BagBelt : MonoBehaviour
    {
        Vector3 low, top; readonly List<(Transform t, float at)> bags = new List<(Transform, float)>(); static readonly string[] Colors = { "#7A1F24", "#1F3E6B", "#26282E", "#B98350", "#2E6E73", "#5E4B8B" };
        public void Set(Vector3 a, Vector3 b, int seed)
        {
            low = a; top = b; var rng = new System.Random(seed); for (int i = 0; i < 5; i++) { var k = new Kit { Chart = true }; float h = 0.3f + (float)rng.NextDouble() * 0.16f; k.Box(Shapes.Mat(Shapes.Hex(Colors[rng.Next(Colors.Length)]), 0.3f), new Vector3(0, h / 2, 0), new Vector3(0.46f, h, 0.64f), 0, 0.5f, true, true); k.Box(Shapes.Mat(Shapes.Hex("#2A2F35"), 0.3f), new Vector3(0, h + 0.02f, 0), new Vector3(0.05f, 0.04f, 0.2f)); var t = k.Build(transform, "Bag", false, true).transform; bags.Add((t, i / 5f + (float)rng.NextDouble() * 0.08f)); }
        }
        void Update()
        {
            var tilt = Quaternion.LookRotation(top - low); foreach (var (t, at) in bags) { float u = Mathf.Repeat(Time.time * 0.055f + at, 1.12f); bool on = u < 1; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (on) { t.localPosition = Vector3.Lerp(low, top, u); t.localRotation = tilt; } }
        }
    }
}
