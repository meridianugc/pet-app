using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A baggage tug and the carts behind it. You drive it with the walk stick; the carts follow round
    /// corners the way real ones do, cutting in a little. The same thing with a crew member at the wheel goes round by itself.
    /// (Puts you in the seat after your body is posed, 50, and before the view looks out of your eyes, 54.)
    [DefaultExecutionOrder(53)]
    public class UnderTug : MonoBehaviour
    {
        const float Hitch = 1.35f, Bar = 1.0f, CartHalf = 1.15f;
        Workplace w; Transform body, wheel; readonly List<Transform> wheels = new List<Transform>(); Transform[] carts; Vector3[] at; float[] yaws;
        Vector3 home; float homeYaw, yaw, turn, steer, spin; Avatar driver; Sim rider;
        public float Speed { get; private set; }
        public Sim Rider => rider;
        public Vector3 Home => home;
        public Transform Beacon { get; private set; }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public void Set(Workplace place, Vector3 spot, float facing, string paint, int trailers)
        {
            w = place; home = spot; homeYaw = yaw = facing;
            transform.SetPositionAndRotation(spot, Quaternion.Euler(0, facing, 0));
            body = new GameObject("Tug").transform; body.SetParent(transform, false);
            var k = new Kit(); Body(k, paint); var g = k.Build(body, "Tug body", true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
            var tire = Shapes.Mat(Shapes.Hex("#17181B"), 0.25f); var hub = Shapes.Mat(Shapes.Hex("#D5D8DC"), 0.6f);
            foreach (var (x, z) in new[] { (-0.62f, 0.78f), (0.62f, 0.78f), (-0.62f, -0.72f), (0.62f, -0.72f) })
            {
                var t = new GameObject("Wheel").transform; t.SetParent(body, false); t.localPosition = V(x, 0.3f, z);
                k = new Kit(); k.Tube(tire, V(-0.12f, 0, 0), V(0.12f, 0, 0), 0.3f, 18); k.Tube(hub, V(-0.13f, 0, 0), V(0.13f, 0, 0), 0.15f, 12); for (int i = 0; i < 5; i++) { float a = i * 1.2566f; k.Tube(tire, V(-0.135f, Mathf.Sin(a) * 0.1f, Mathf.Cos(a) * 0.1f), V(0.135f, Mathf.Sin(a) * 0.1f, Mathf.Cos(a) * 0.1f), 0.018f, 6); }
                var m = k.Build(t, "Tire", true); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; wheels.Add(t);
            }
            wheel = new GameObject("Steering wheel").transform; wheel.SetParent(body, false); wheel.localPosition = V(0, 1.12f, 0.28f); wheel.localRotation = Quaternion.Euler(-28, 0, 0);
            k = new Kit(); for (int i = 0; i < 18; i++) { float a = i * Mathf.PI / 9, b = (i + 1) * Mathf.PI / 9; k.Tube(tire, V(Mathf.Cos(a) * 0.19f, 0, Mathf.Sin(a) * 0.19f), V(Mathf.Cos(b) * 0.19f, 0, Mathf.Sin(b) * 0.19f), 0.017f, 6, false); if (i % 6 == 0) k.Tube(hub, V(0, -0.02f, 0), V(Mathf.Cos(a) * 0.18f, 0, Mathf.Sin(a) * 0.18f), 0.012f, 5); }
            var sw = k.Build(wheel, "Rim", false); sw.transform.localPosition = Vector3.zero; sw.transform.localRotation = Quaternion.identity;
            carts = new Transform[trailers]; at = new Vector3[trailers]; yaws = new float[trailers];
            for (int i = 0; i < trailers; i++)
            {
                carts[i] = new GameObject("Bag cart").transform; carts[i].SetParent(transform.parent != null ? transform.parent : transform, false);
                k = new Kit(); Cart(k, Vector3.zero, 0, i * 5 + (int)facing + paint.Length); var c = k.Build(carts[i], "Cart", true); c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity;
            }
            Straighten(); PlaceCarts();
        }

        /// The tug by itself, nose to +z: a low steel body, a seat for two, lights, bumper and beacon.
        static void Body(Kit k, string paint)
        {
            var p = Shapes.Mat(Shapes.Hex(paint), 0.55f); var dark = Shapes.Mat(Shapes.Hex("#22262B"), 0.4f); var steel = Shapes.Mat(Shapes.Hex("#9AA0A8"), 0.7f); var seat = Surf.Get("leather", "#2B2D31", 1); var lamp = Shapes.Glow(Shapes.Hex("#FFF4D2")); var red = Shapes.Glow(Shapes.Hex("#D8372B")); var hazard = Shapes.Mat(Shapes.Hex("#F0C230"), 0.4f);
            k.Box(dark, V(0, 0.34f, 0), V(1.1f, 0.2f, 2.5f), 0, 0.5f, true, true);
            // Nose: a sloped hood with a grille, headlights and a rubber bumper.
            k.Box(p, V(0, 0.66f, 0.86f), V(1.2f, 0.5f, 0.86f), 0, 0.5f); k.Box(p, V(0, 0.94f, 0.8f), V(1.14f, 0.1f, 0.74f), Quaternion.Euler(7, 0, 0), Vector2.one * 0.5f, true, true);
            for (int i = 0; i < 6; i++) k.Box(dark, V(0, 0.5f + i * 0.06f, 1.295f), V(0.56f, 0.03f, 0.02f), 0, 0.5f, true, true);
            foreach (var s in new[] { -0.45f, 0.45f }) { k.Tube(dark, V(s, 0.68f, 1.27f), V(s, 0.68f, 1.31f), 0.12f, 14); k.Tube(lamp, V(s, 0.68f, 1.3f), V(s, 0.68f, 1.32f), 0.095f, 14); k.Box(red, V(s, 0.62f, -1.27f), V(0.16f, 0.09f, 0.03f), 0, 0.5f, true, true); }
            for (int i = 0; i < 8; i++) k.Box(i % 2 == 0 ? hazard : dark, V(-0.56f + i * 0.16f, 0.36f, 1.32f), V(0.16f, 0.18f, 0.1f), 0, 0.5f, true, true);
            // Fenders and floor, dash, seat, back rack, tow pin.
            foreach (var s in new[] { -0.6f, 0.6f }) { k.Box(p, V(s, 0.66f, 0.78f), V(0.26f, 0.08f, 0.86f), 0, 0.5f, true, true); k.Box(p, V(s, 0.66f, -0.72f), V(0.28f, 0.34f, 1.0f), 0, 0.5f, true, true); k.Tube(steel, V(s * 0.96f, 0.86f, -1.12f), V(s * 0.96f, 1.32f, -1.12f), 0.025f, 8); k.Tube(steel, V(s * 0.96f, 1.32f, -1.12f), V(s * 0.96f, 1.32f, -0.5f), 0.025f, 8); k.Tube(steel, V(s * 0.96f, 1.32f, -0.5f), V(s * 0.96f, 0.84f, -0.36f), 0.025f, 8); }
            k.Box(dark, V(0, 0.45f, 0.1f), V(1.1f, 0.03f, 0.8f), 0, 0.5f); k.Box(p, V(0, 0.95f, 0.46f), V(1.16f, 0.24f, 0.1f), 0, 0.5f, true, true); k.Box(dark, V(0, 1.04f, 0.4f), V(0.7f, 0.12f, 0.03f), 0, 0.5f, true, true); foreach (var s in new[] { -0.22f, 0.02f, 0.2f }) k.Box(Shapes.Glow(Shapes.Hex("#6FE3A1")), V(s, 1.05f, 0.38f), V(0.05f, 0.03f, 0.01f), 0, 0.5f);
            k.Tube(steel, V(0, 0.92f, 0.42f), V(0, 1.12f, 0.28f), 0.022f, 8);
            k.Box(seat, V(0, 0.74f, -0.42f), V(1.0f, 0.16f, 0.5f), 0, 0.5f, true, true); k.Box(seat, V(0, 1.04f, -0.68f), V(1.0f, 0.46f, 0.12f), Quaternion.Euler(-10, 0, 0), Vector2.one * 0.5f, true, true);
            k.Box(p, V(0, 0.6f, -0.98f), V(1.0f, 0.46f, 0.5f), 0, 0.5f, true, true); k.Tube(steel, V(0, 0.36f, -1.24f), V(0, 0.5f, -1.24f), 0.04f, 8); k.Box(steel, V(0, 0.38f, -1.2f), V(0.24f, 0.05f, 0.2f), 0, 0.5f, true, true);
            k.Tube(steel, V(0.42f, 0.82f, -1.1f), V(0.42f, 1.7f, -1.1f), 0.018f, 6); k.Cyl(Shapes.Glow(Shapes.Hex("#FF9A2E")), V(0.42f, 1.7f, -1.1f), 0.07f, 0.13f, 12);
        }

        /// One bag cart, nose to +z: a deck on four small wheels, end frames, a canopy with side curtains rolled up, and a load.
        public static void Cart(Kit k, Vector3 at, float yaw, int seed)
        {
            var r = Quaternion.Euler(0, yaw, 0); Vector3 Q(float x, float y, float z) => at + r * V(x, y, z);
            var steel = Shapes.Mat(Shapes.Hex("#8F969E"), 0.6f); var deck = Shapes.Mat(Shapes.Hex("#4E555D"), 0.4f); var tire = Shapes.Mat(Shapes.Hex("#17181B"), 0.25f); var canvas = Surf.Get("weave", "#2F5D50", 1);
            k.Box(deck, Q(0, 0.42f, 0), V(1.24f, 0.09f, 2.3f), yaw, 0.5f, true, true); foreach (var z in new[] { -0.8f, 0.8f }) foreach (var s in new[] { -0.5f, 0.5f }) { k.Tube(tire, Q(s - 0.05f, 0.18f, z), Q(s + 0.05f, 0.18f, z), 0.18f, 14); k.Tube(steel, Q(s - 0.06f, 0.18f, z), Q(s + 0.06f, 0.18f, z), 0.07f, 8); }
            k.Tube(steel, Q(0, 0.36f, 1.1f), Q(0, 0.4f, 1.15f + Bar), 0.03f, 8); k.Tube(steel, Q(-0.3f, 0.38f, 1.1f), Q(0, 0.39f, 1.8f), 0.02f, 6); k.Tube(steel, Q(0.3f, 0.38f, 1.1f), Q(0, 0.39f, 1.8f), 0.02f, 6);
            foreach (var z in new[] { -1.12f, 1.12f }) { foreach (var s in new[] { -0.58f, 0, 0.58f }) k.Tube(steel, Q(s, 0.46f, z), Q(s, 1.72f, z), 0.022f, 8); foreach (var y in new[] { 0.85f, 1.3f, 1.72f }) k.Tube(steel, Q(-0.58f, y, z), Q(0.58f, y, z), 0.018f, 6); }
            k.Box(canvas, Q(0, 1.77f, 0), V(1.32f, 0.05f, 2.4f), yaw, 0.5f, true, true); foreach (var s in new[] { -0.64f, 0.64f }) k.Tube(canvas, Q(s, 1.7f, -1.15f), Q(s, 1.7f, 1.15f), 0.06f, 8);
            for (int i = 0; i < 7; i++)
            {
                var kind = Luggage.Pick(seed * 3 + i * 5, false); int row = i % 4; float y = 0.47f + (i / 4) * 0.29f;
                Luggage.Lay(k, kind, seed + i * 3, Q((row % 2 - 0.5f) * 0.5f + (i / 4) * 0.08f, y, (row / 2 - 0.5f) * 1.0f + (i > 3 ? 0.15f : 0)), yaw + 90 + (seed * 7 + i * 31) % 16 - 8);
            }
        }

        // ---------- Carts ----------

        Vector3 Pin(Vector3 p, float y, float back) => p - Quaternion.Euler(0, y, 0) * Vector3.forward * back;

        void Straighten()
        {
            var pin = Pin(transform.position, yaw, Hitch);
            for (int i = 0; i < carts.Length; i++) { yaws[i] = yaw; at[i] = Pin(pin, yaw, Bar + CartHalf); pin = Pin(at[i], yaw, CartHalf + 0.05f); }
        }

        void PlaceCarts()
        {
            var pin = Pin(transform.position, yaw, Hitch);
            for (int i = 0; i < carts.Length; i++)
            {
                // Each one is pulled by its bar: it points at the pin and stays one bar's length behind it.
                var d = pin - at[i]; d.y = 0; if (d.sqrMagnitude > 1e-6f) yaws[i] = Quaternion.LookRotation(d).eulerAngles.y;
                at[i] = Pin(pin, yaws[i], Bar + CartHalf); carts[i].SetPositionAndRotation(at[i], Quaternion.Euler(0, yaws[i], 0)); pin = Pin(at[i], yaws[i], CartHalf + 0.05f);
            }
        }

        public IEnumerable<Vector3> CartSpots => at;

        // ---------- You at the wheel ----------

        public void Mount(Sim who)
        {
            if (rider != null || driver != null) return;
            who.ResetAll(); rider = who; who.Place(new Vector3(transform.position.x, 0, transform.position.z), yaw); who.Mover = Drive;
            GetComponent<Collider>().enabled = false; who.Sitting = true; Speed = turn = 0;
        }

        public void Dismount()
        {
            var who = rider; if (who == null) return;
            rider = null; who.Mover = null; who.Sitting = false; Speed = 0; who.Look.Body.localPosition = Vector3.zero; who.Look.Body.localRotation = Quaternion.identity; who.Look.Play("idle"); GetComponent<Collider>().enabled = true;
            var here = transform.position;
            foreach (var side in new[] { -transform.right * 1.4f, transform.right * 1.4f, transform.forward * 2.2f, -transform.right * 2.2f, transform.right * 2.2f }) if (w.Grid.Walkable(HouseGrid.ToCell(here + side))) { here += side; break; }
            who.Place(new Vector3(here.x, 0, here.z), yaw);
        }

        /// Back in its bay with the carts lined up.
        public void GoHome() { if (rider != null) Dismount(); yaw = homeYaw; transform.SetPositionAndRotation(home, Quaternion.Euler(0, yaw, 0)); Straighten(); PlaceCarts(); }

        bool Free(Vector3 p)
        {
            var c = HouseGrid.ToCell(p); if (!w.Grid.InBounds(c) || !w.Grid.Walkable(c) || p.z - w.O.z > 35.2f || p.z - w.O.z < 0.6f) return false;
            // The other tug and its carts are solid too.
            if (w.Works != null && w.Works.Tug != null && w.Works.Tug != this) { if ((w.Works.Tug.transform.position - p).sqrMagnitude < 2.4f) return false; foreach (var q in w.Works.Tug.CartSpots) if ((q - p).sqrMagnitude < 1.6f) return false; }
            return true;
        }

        bool Clear(Vector3 p, float y)
        {
            var r = Quaternion.Euler(0, y, 0); foreach (var (x, z) in new[] { (-0.55f, 1.25f), (0.55f, 1.25f), (-0.6f, 0), (0.6f, 0), (0, 1.35f) }) if (!Free(p + r * V(x, 0, z))) return false; return true;
        }

        /// Room to go half a meter that way.
        bool Way(Vector3 p, float y) => Clear(p + Quaternion.Euler(0, y, 0) * Vector3.forward * 0.5f, y);

        /// One step of driving: the stick points where to go; pull it back and you reverse.
        bool Drive(Vector3 stick, bool run, float dt)
        {
            if (rider == null || dt <= 0) return false;
            float push = Mathf.Clamp01(stick.magnitude), off = 0; if (push > 0.08f) off = Mathf.DeltaAngle(yaw, Quaternion.LookRotation(stick).eulerAngles.y); else push = 0;
            bool back = push > 0 && Mathf.Abs(off) > 135 && Speed < 0.6f; if (back) off = Mathf.DeltaAngle(0, off + 180);
            float top = push * (back ? -1.8f : (run ? 7.5f : 5.2f) * Mathf.Lerp(0.35f, 1, Mathf.InverseLerp(110, 20, Mathf.Abs(off))));
            Speed = Mathf.MoveTowards(Speed, top, (Mathf.Abs(top) > Mathf.Abs(Speed) ? 2.6f : 5) * dt);
            float most = Mathf.Clamp(Mathf.Abs(Speed) * 38, 0, 95); turn = Mathf.MoveTowards(turn, Mathf.Clamp(off * 3, -most, most) * (back ? -1 : 1), 260 * dt);
            float y2 = yaw + turn * dt; var p = transform.position; var q = p + Quaternion.Euler(0, y2, 0) * Vector3.forward * Speed * dt;
            if (Clear(q, y2) || Speed < 0 && Free(Pin(q, y2, 1.2f)) || !Clear(p, yaw)) { yaw = Mathf.Repeat(y2, 360); }
            else if (Clear(p, y2)) { yaw = Mathf.Repeat(y2, 360); q = p; Speed = Mathf.MoveTowards(Speed, 0.4f, 14 * dt); }
            else
            {
                q = p; if (Speed > 1.5f) Bumped = Speed; Speed = 0;
                // Nose against a column: it works its way round the nearer side while you keep pushing.
                if (push > 0 && !back) for (int a = 10; a <= 70; a += 10)
                {
                    int s = Way(p, yaw + a) ? 1 : Way(p, yaw - a) ? -1 : 0; if (s == 0) continue;
                    float y3 = Mathf.MoveTowards(yaw, yaw + s * a, 60 * dt); var r = p + Quaternion.Euler(0, y3, 0) * Vector3.forward * 0.9f * dt; yaw = Mathf.Repeat(y3, 360); if (Clear(r, y3)) q = r; break;
                }
            }
            Move(q, dt); rider.transform.SetPositionAndRotation(new Vector3(q.x, 0, q.z), Quaternion.Euler(0, yaw, 0));
            return true;
        }
        /// How hard it just hit something (read and cleared by Life).
        public float Bumped;

        void Move(Vector3 q, float dt)
        {
            float go = Vector3.Dot(q - transform.position, Quaternion.Euler(0, yaw, 0) * Vector3.forward); spin = Mathf.Repeat(spin + go / 0.3f * Mathf.Rad2Deg, 360);
            transform.SetPositionAndRotation(q, Quaternion.Euler(0, yaw, 0)); steer = Mathf.Lerp(steer, Mathf.Clamp(turn * 0.45f, -32, 32), 1 - Mathf.Exp(-dt * 8));
            for (int i = 0; i < 4; i++) wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steer : 0, 0) * Quaternion.Euler(spin, 0, 0);
            wheel.localRotation = Quaternion.Euler(-28, 0, 0) * Quaternion.Euler(0, steer * 3, 0); PlaceCarts();
        }

        // ---------- Somebody else at the wheel ----------

        public void Crew(Avatar who) { driver = who; who.transform.SetParent(body, false); who.transform.localPosition = V(-0.02f, 0.82f + Sim.SitLift, -0.4f); who.transform.localRotation = Quaternion.identity; who.Freeze("sitdown"); }

        public void Follow(Vector3 to, float facing, float turning, float dt) { yaw = facing; turn = turning; Move(to, dt); }

        readonly RiderRig bones = new RiderRig();
        void LateUpdate()
        {
            if (rider == null) return;
            if (rider.Look.Current != "sitdown") { rider.Look.Play("sitdown"); rider.Look.Freeze("sitdown"); }
            var b = rider.Look.Body; if (b == null) return; b.localRotation = Quaternion.identity; b.localPosition = V(0, 0.82f + Sim.SitLift, -0.4f);
            if (!bones.Ready) bones.Find(rider.Look);
            foreach (int e in new[] { -1, 1 }) bones.Hand(e, body, wheel.TransformPoint(V(e * 0.17f, 0.02f, 0.05f)));
        }
    }

    /// A sorting loop: overlapping black plates going round, and the bags on them. The plates are one shape
    /// per loop, drawn at each of a few positions along one plate's length, so five loops cost five shapes to show.
    public class UnderLoop : MonoBehaviour
    {
        public const int Phases = 20;
        const float Wide = 1.0f, Long = 0.62f;
        Workplace w; Mesh[] belt; MeshFilter shown; Vector3 at; float len, speed, gone, half, turn; Transform[] bags; float[] askew;

        static int Count(float half, float turn) => Mathf.RoundToInt((4 * half + 2 * Mathf.PI * turn) / 0.5f);

        /// The whole belt with every plate moved on by phase/Phases of a plate.
        public static Mesh Plates(float half, float turn, int phase)
        {
            var v = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int count = Count(half, turn); float len = 4 * half + 2 * Mathf.PI * turn; const float bevel = 0.03f, high = 0.016f;
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { int i = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int j = 0; j < 4; j++) { nrm.Add(n); uv.Add(Vector2.one * 0.5f); } t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
            for (int p = 0; p < count; p++)
            {
                var (at, yaw) = On((p + phase / (float)Phases) * len / count, half, turn); var r = Quaternion.Euler(1.6f, yaw, 0); float x = Wide / 2, z = Long / 2;
                Vector3 Q(float a, float y, float b) => at + r * new Vector3(a, y, b);
                Quad(Q(-x, high, -z), Q(-x, high, z), Q(x, high, z), Q(x, high, -z), r * Vector3.up);
                Quad(Q(-x, high, z), Q(-x, -high, z + bevel), Q(x, -high, z + bevel), Q(x, high, z), r * new Vector3(0, 0.7f, 0.7f));
                Quad(Q(x, high, -z), Q(x, -high, -z - bevel), Q(-x, -high, -z - bevel), Q(-x, high, -z), r * new Vector3(0, 0.7f, -0.7f));
                Quad(Q(x, high, -z), Q(x, high, z), Q(x + bevel, -high, z), Q(x + bevel, -high, -z), r * new Vector3(0.7f, 0.7f, 0)); Quad(Q(-x, high, z), Q(-x, high, -z), Q(-x - bevel, -high, -z), Q(-x - bevel, -high, z), r * new Vector3(-0.7f, 0.7f, 0));
            }
            var m = new Mesh { name = "Sorting belt" }; m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); MeshPack.Finish(m); return m;
        }

        public void Set(Workplace place, Mesh[] frames, Vector3 middle, float speed, int count, int seed)
        {
            w = place; belt = frames; at = middle; this.speed = speed; half = Workplace.LoopHalf; turn = Workplace.LoopTurn; len = 4 * half + 2 * Mathf.PI * turn;
            var g = new GameObject("Belt plates"); g.transform.SetParent(transform, false); g.transform.position = middle; shown = g.AddComponent<MeshFilter>(); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Shapes.Mat(Shapes.Hex("#24272C"), 0.45f); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var rng = new System.Random(seed); bags = new Transform[count]; askew = new float[count];
            for (int i = 0; i < count; i++) { var k = new Kit(); Luggage.Lay(k, Luggage.Pick(seed + i * 5, false), seed + i * 3, Vector3.zero, 0); bags[i] = k.Build(transform, "Bag", false, true).transform; askew[i] = rng.Next(-32, 33) + (rng.Next(3) == 0 ? 90 : 0); }
            Place();
        }

        static (Vector3 at, float yaw) On(float d, float half, float turn)
        {
            float side = 2 * half, bend = Mathf.PI * turn; d = Mathf.Repeat(d, 2 * (side + bend));
            if (d < side) return (new Vector3(turn, 0, -half + d), 0);
            d -= side; if (d < bend) { float a = d / turn; return (new Vector3(Mathf.Cos(a) * turn, 0, half + Mathf.Sin(a) * turn), -a * Mathf.Rad2Deg); }
            d -= bend; if (d < side) return (new Vector3(-turn, 0, half - d), 180);
            d -= side; float b = d / turn; return (new Vector3(-Mathf.Cos(b) * turn, 0, -half - Mathf.Sin(b) * turn), 180 - b * Mathf.Rad2Deg);
        }

        void Place()
        {
            float plate = len / Count(half, turn); shown.sharedMesh = belt[Mathf.FloorToInt(Mathf.Repeat(gone / plate, 1) * Phases) % Phases];
            for (int i = 0; i < bags.Length; i++) { var (p, yaw) = On(gone + (i + 0.3f * Mathf.Sin(i * 2.4f)) * len / bags.Length, half, turn); bags[i].SetPositionAndRotation(at + p + Vector3.up * 0.03f, Quaternion.Euler(0, yaw + askew[i], 0)); }
        }

        void Update() { if (w == null || Hall.In != w) return; gone = Mathf.Repeat(gone + speed * Time.deltaTime, len); Place(); }
    }

    /// What keeps moving on the levels down there: bags along straight belts and chutes, the crew's tug, and
    /// (in the Lost Machine) wheels and arms. Only runs while you're on that level.
    public class UnderMoves : MonoBehaviour
    {
        class Run { public Vector3[] Path; public float[] At; public float Len, Speed, Gone; public Transform[] Bags; public float[] Askew; }
        class Turning { public Transform T; public Vector3 Axis; public float Speed, Swing; public Quaternion Home; public float Phase; }
        Workplace w; readonly List<Run> runs = new List<Run>(); readonly List<Turning> turning = new List<Turning>();
        public UnderTug Tug { get; private set; }
        /// 0 still, 1 everything running (the Lost Machine starts at 0).
        public float Power = 1;
        Rect road; float roadAt, tugSpeed;

        public void Set(Workplace place) => w = place;

        /// Bags riding along a path of straight pieces, one after another, starting over at the end.
        public void Line(Vector3[] path, float speed, int count, int seed)
        {
            var r = new Run { Path = path, At = new float[path.Length], Speed = speed, Bags = new Transform[count], Askew = new float[count] }; for (int i = 1; i < path.Length; i++) r.At[i] = r.At[i - 1] + (path[i] - path[i - 1]).magnitude; r.Len = r.At[path.Length - 1];
            for (int i = 0; i < count; i++) { var k = new Kit(); Luggage.Lay(k, Luggage.Pick(seed + i * 5, false), seed + i * 3, Vector3.zero, 0); r.Bags[i] = k.Build(transform, "Bag", false, true).transform; r.Askew[i] = (seed * 13 + i * 37) % 50 - 25 + (i % 3 == 0 ? 90 : 0); }
            runs.Add(r); Place(r);
        }

        static void Place(Run r)
        {
            for (int i = 0; i < r.Bags.Length; i++)
            {
                float d = Mathf.Repeat(r.Gone + (i + 0.3f * Mathf.Sin(i * 2.4f)) * r.Len / r.Bags.Length, r.Len); int s = 1; while (s < r.Path.Length - 1 && r.At[s] < d) s++;
                var a = r.Path[s - 1]; var b = r.Path[s]; r.Bags[i].SetPositionAndRotation(Vector3.Lerp(a, b, (d - r.At[s - 1]) / Mathf.Max(0.01f, r.At[s] - r.At[s - 1])), Quaternion.LookRotation(b - a) * Quaternion.Euler(0, r.Askew[i], 0));
            }
        }

        public void Turn(Transform t, Vector3 axis, float speed, float swing = 0, float phase = 0) => turning.Add(new Turning { T = t, Axis = axis, Speed = speed, Swing = swing, Home = t.localRotation, Phase = phase });

        public void Round(UnderTug tug, Rect loop, Avatar driver) { Tug = tug; road = loop; tug.Crew(driver); roadAt = 20; }

        const float R = 5;
        /// Where the road is d meters round (clockwise from the north side's west end), which way it runs and how it's turning.
        (Vector3 at, float yaw, float bend) Road(float d)
        {
            float wx = road.width - 2 * R, dz = road.height - 2 * R, arc = Mathf.PI * R / 2, all = 2 * (wx + dz) + 4 * arc; d = Mathf.Repeat(d, all); float x0 = road.xMin, x1 = road.xMax, z0 = road.yMin, z1 = road.yMax;
            Vector3 P(float x, float z) => w.O + new Vector3(x, 0, z);
            (Vector3, float, float) Arc(float cx, float cz, float yaw, float t) { float a = yaw + t * 90; var o = Quaternion.Euler(0, a, 0) * Vector3.left * R; return (P(cx, cz) + o, a, 1 / R); }
            if (d < wx) return (P(x0 + R + d, z1), 90, 0); d -= wx; if (d < arc) return Arc(x1 - R, z1 - R, 90, d / arc); d -= arc;
            if (d < dz) return (P(x1, z1 - R - d), 180, 0); d -= dz; if (d < arc) return Arc(x1 - R, z0 + R, 180, d / arc); d -= arc;
            if (d < wx) return (P(x1 - R - d, z0), 270, 0); d -= wx; if (d < arc) return Arc(x0 + R, z0 + R, 270, d / arc); d -= arc;
            if (d < dz) return (P(x0, z0 + R + d), 0, 0); d -= dz; return Arc(x0 + R, z1 - R, 0, d / arc);
        }

        void Update()
        {
            if (w == null || Hall.In != w) return; float dt = Time.deltaTime;
            foreach (var r in runs) { r.Gone = Mathf.Repeat(r.Gone + r.Speed * Power * dt, r.Len); Place(r); }
            foreach (var t in turning)
            {
                if (t.T == null) continue; t.Phase += t.Speed * Power * dt;
                t.T.localRotation = t.Home * Quaternion.AngleAxis(t.Swing > 0 ? Mathf.Sin(t.Phase * Mathf.Deg2Rad) * t.Swing : t.Phase, t.Axis);
            }
            if (Tug == null) return;
            // Somebody in the road, or your tug: it waits.
            var (at, yaw, bend) = Road(roadAt); var ahead = Quaternion.Euler(0, yaw, 0) * Vector3.forward; bool blocked = false; var me = Avatar.Player != null ? Avatar.Player.position : Vector3.one * 9999; me.y = 0;
            foreach (var look in new[] { 1.6f, 2.8f, 4.2f }) { var spot = Road(roadAt + look).at; if ((me - spot).sqrMagnitude < 2.2f) blocked = true; if (w.PlayerTug != null) { if ((w.PlayerTug.transform.position - spot).sqrMagnitude < 3.2f) blocked = true; foreach (var c in w.PlayerTug.CartSpots) if ((c - spot).sqrMagnitude < 2.6f) blocked = true; } }
            tugSpeed = Mathf.MoveTowards(tugSpeed, blocked ? 0 : bend > 0 ? 2.3f : 3.4f, (blocked ? 5 : 1.5f) * dt); roadAt += tugSpeed * dt; (at, yaw, bend) = Road(roadAt); Tug.Follow(at, yaw, bend * tugSpeed * Mathf.Rad2Deg, dt);
            _ = ahead;
        }
    }
}
