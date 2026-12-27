using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Town life: cars that keep to their lane, stop at red lights, queue behind each
    /// other and pick a way at every crossing; and people strolling the sidewalks.
    public class Traffic : MonoBehaviour
    {
        class Driver
        {
            public Car Car;
            public int From, To, Next;
            public bool Turning, Fast;
            public float S, Len, T, Speed, Cruise, Stuck, Ghost;
            public Vector3 A, B, P0, P1, P2, Dir, Shift;
            public float Horn;
        }

        class Walker
        {
            public Avatar Look;
            public List<Vector3> Loop;
            public int Index;
            public float Speed, Pause;
            public bool Held;
        }
        /// Stops a passer-by (you walked up to talk or deal). Set by Life.
        public static System.Func<Avatar, bool> Hold;
        public static Transform Watcher;
        public IEnumerable<Avatar> People { get { foreach (var w in walkers) yield return w.Look; } }

        /// Every car and passer-by, with how far off it stops being drawn.
        public IEnumerable<(Transform, float)> Everyone() { foreach (var d in drivers) yield return (d.Car.transform, 260); foreach (var w in walkers) yield return (w.Look.transform, 120); }

        Town town;
        readonly List<Driver> drivers = new List<Driver>();
        readonly List<Walker> walkers = new List<Walker>();
        public bool Night;
        public bool Paused;
        public int Count => drivers.Count;

        public static readonly string[] Kits = { "bl-wagon", "taxi", "bl-suv", "van", "bl-hatch", "bl-sprint", "bl-luxe", "police", "delivery", "bl-hauler", "bl-wagon", "bl-suv", "taxi", "bl-hatch", "bl-v8", "bl-trail" };
        public static readonly string[] TrafficPaints = { "#8A9BB0", "#B8A88E", "#2F4F6F", "#D9443A", "#E8E4DC", "#1E1E24", "#3E6E4C", "#C8CBD0", "#6B3A5A", "#D98A3A" };

        public static Traffic Build(Transform parent, Town town, int cars = 14, int people = 14)
        {
            var go = new GameObject("Traffic");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Traffic>();
            t.town = town;
            var rng = new System.Random(3);
            for (int i = 0; i < cars; i++) t.SpawnCar(rng, i);
            t.SpawnPeople(rng, people);
            return t;
        }

        // ---------- Lanes ----------

        static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x);

        float HalfCross(Town.Node n, Vector3 d) => (Mathf.Abs(d.x) > 0.5f ? n.V.Width : n.H.Width) / 2;

        /// The I-5 has five lanes each way: traffic keeps to the middle one.
        static float LaneOf(Town.Node n, Vector3 d) { var r = Mathf.Abs(d.x) > 0.5f ? n.H : n.V; return r.Wide ? r.Width * 0.3f : Town.Lane; }

        Vector3 Exit(Town.Node n, Vector3 d) => n.P + d * HalfCross(n, d) + Right(d) * LaneOf(n, d);
        Vector3 Entry(Town.Node n, Vector3 d) => n.P - d * HalfCross(n, d) + Right(d) * LaneOf(n, d);

        Vector3 DirOf(int a, int b) => (town.Nodes[b].P - town.Nodes[a].P).normalized;

        int PickNext(int from, int to, System.Random rng = null)
        {
            var links = town.Nodes[to].Links;
            var options = links.FindAll(l => l != from);
            if (options.Count == 0) return from;
            // Going straight is a bit more likely than turning.
            var d = DirOf(from, to);
            int si = options.FindIndex(l => Vector3.Dot(DirOf(to, l), d) > 0.9f);
            if (town.IsOverpass(town.Nodes[to])) return si >= 0 ? options[si] : from;   // over (or under) an overpass: straight on, or turn round where a street ends under it
            float r = rng != null ? (float)rng.NextDouble() : Random.value;
            if (si >= 0 && r < 0.45f) return options[si];
            int i = rng != null ? rng.Next(options.Count) : Random.Range(0, options.Count);
            return options[i];
        }

        void StartRoad(Driver d, float s = 0)
        {
            d.Turning = false;
            d.Dir = DirOf(d.From, d.To);
            d.A = Exit(town.Nodes[d.From], d.Dir);
            d.B = Entry(town.Nodes[d.To], d.Dir);
            d.Len = (d.B - d.A).magnitude;
            d.S = s;
            var road = Mathf.Abs(d.Dir.x) > 0.5f ? town.Nodes[d.From].H : town.Nodes[d.From].V;
            d.Fast = road.Highway;
            d.Next = PickNext(d.From, d.To);
        }

        void StartTurn(Driver d)
        {
            var n = town.Nodes[d.To];
            var d2 = DirOf(d.To, d.Next);
            d.Turning = true;
            d.T = 0;
            d.P0 = d.B;
            d.P2 = Exit(n, d2);
            if (Vector3.Dot(d.Dir, d2) > 0.9f) d.P1 = (d.P0 + d.P2) / 2;
            else if (Vector3.Dot(d.Dir, d2) < -0.9f) d.P1 = (d.P0 + d.P2) / 2 + d.Dir * 6;      // a U-turn
            else d.P1 = d.P0 + d.Dir * Vector3.Dot(d.P2 - d.P0, d.Dir);
            d.Len = ((d.P1 - d.P0).magnitude + (d.P2 - d.P1).magnitude) * 0.85f + 0.1f;
        }

        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;

        // ---------- Spawning ----------

        void SpawnCar(System.Random rng, int i)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                var n = town.Nodes[rng.Next(town.Nodes.Count)];
                if (n.Links.Count == 0) continue;   // a lone junction between two stubs (Exit 74) has nowhere to drive to
                int to = n.Links[rng.Next(n.Links.Count)];
                var d = new Driver { From = n.Index, To = to };
                StartRoad(d, 0);
                d.S = (float)rng.NextDouble() * d.Len * 0.8f;
                var p = d.A + d.Dir * d.S;
                if (drivers.Exists(o => (o.Car.transform.position - p).magnitude < 9)) continue;
                if ((p - new Vector3(16.6f, 0, -12)).magnitude < 10) continue;   // keep the end of our driveway clear
                string kit = Kits[i % Kits.Length];
                var spec = new Car.Model { Brand = "", Name = kit, Kit = kit, TopSpeed = 14, Paint = kit == "taxi" ? "#F2C14E" : kit == "police" ? "#1E2A50" : kit == "delivery" ? "#E8E4DC" : TrafficPaints[i % TrafficPaints.Length] };
                d.Car = Car.Spawn(transform, spec, p, Quaternion.LookRotation(d.Dir).eulerAngles.y, kit, kit == "delivery" || kit == "truck" || kit == "bl-hauler" ? 2.3f : 2.1f);
                d.Car.Ai = d.Car.Shovable = true;
                d.Cruise = 9.5f + (float)rng.NextDouble() * 2.5f;
                d.Speed = d.Cruise * 0.6f;
                drivers.Add(d);
                return;
            }
        }

        void SpawnPeople(System.Random rng, int count)
        {
            var loops = new List<List<Vector3>>();
            var hs = town.Roads.FindAll(r => r.Horizontal && !r.Highway); hs.Sort((a, b) => b.At.CompareTo(a.At));
            var vs = town.Roads.FindAll(r => !r.Horizontal && !r.Highway); vs.Sort((a, b) => a.At.CompareTo(b.At));
            for (int i = 0; i + 1 < hs.Count; i++)
                for (int j = 0; j + 1 < vs.Count; j++)
                {
                    // Only real blocks: both streets run the whole width and both avenues the whole height.
                    bool real = hs[i].From <= vs[j].At + 0.1f && hs[i].To >= vs[j + 1].At - 0.1f && hs[i + 1].From <= vs[j].At + 0.1f && hs[i + 1].To >= vs[j + 1].At - 0.1f
                        && vs[j].From <= hs[i + 1].At + 0.1f && vs[j].To >= hs[i].At - 0.1f && vs[j + 1].From <= hs[i + 1].At + 0.1f && vs[j + 1].To >= hs[i].At - 0.1f;
                    if (!real) continue;
                    float x0 = vs[j].At + vs[j].Width / 2 + 0.8f, x1 = vs[j + 1].At - vs[j + 1].Width / 2 - 0.8f;
                    float z0 = hs[i].At - hs[i].Width / 2 - 0.8f, z1 = hs[i + 1].At + hs[i + 1].Width / 2 + 0.8f;
                    loops.Add(new List<Vector3> { new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), new Vector3(x0, 0, z1) });
                }
            var maple = hs.Find(r => r.Name == "Maple Lane") ?? hs[0];
            loops.Add(new List<Vector3> { new Vector3(-44, 0, maple.At + maple.Width / 2 + 0.8f), new Vector3(-10, 0, maple.At + maple.Width / 2 + 0.8f), new Vector3(110, 0, maple.At + maple.Width / 2 + 0.8f) });
            loops.AddRange(town.ExtraWalks);     // Silver Bay's blocks
            for (int i = 0; i < count; i++)
            {
                var loop = i < loops.Count / 2 ? loops[i % loops.Count] : loops[rng.Next(loops.Count)];
                if (i >= loops.Count && rng.Next(2) == 0) { loop = new List<Vector3>(loop); loop.Reverse(); }
                var body = Avatar.Bodies[rng.Next(Avatar.Bodies.Length)].model;
                var a = Avatar.Spawn(transform, body, rng.Next(6), rng.Next(8), rng.Next(12), rng.Next(8), "Passer-by");
                int k = rng.Next(loop.Count);
                float t = (float)rng.NextDouble();
                a.transform.position = Vector3.Lerp(loop[k], loop[(k + 1) % loop.Count], t);
                a.Play("walk", false, true);
                walkers.Add(new Walker { Look = a, Loop = loop, Index = (k + 1) % loop.Count, Speed = 1.15f + (float)rng.NextDouble() * 0.4f });
            }
        }

        // ---------- Every frame ----------

        void Update()
        {
            using var part = FrameParts.In("traffic");
            float dt = Time.deltaTime;
            if (dt <= 0 || Paused) return;
            foreach (var d in drivers) Step(d, dt);
            foreach (var w in walkers) Stroll(w, dt);
        }

        void Step(Driver d, float dt)
        {
            var car = d.Car;
            if (car.Upset) { Recover(d, dt); return; }
            var pos = car.transform.position;
            var fwd = car.transform.forward;
            float target = d.Fast ? d.Cruise * 2.1f : d.Cruise;   // highway speed on Loop 1, Route 9 and the I-5

            if (!d.Turning)
            {
                float left = d.Len - d.S;
                var n = town.Nodes[d.To];
                bool horizontal = Mathf.Abs(d.Dir.x) > 0.5f;
                bool straight = Vector3.Dot(DirOf(d.To, d.Next), d.Dir) > 0.9f;
                if (!straight && left < 14) target = Mathf.Min(target, 4.5f + left * 0.3f);
                if (n.Signal)
                {
                    int light = town.Light(n, horizontal);
                    float toLine = left - 3.4f;
                    if (light != 0 && toLine > -0.5f && !(light == 1 && toLine < 4 && d.Speed > 5))
                        target = Mathf.Min(target, Mathf.Sqrt(2 * 4.5f * Mathf.Max(toLine, 0)));
                }
            }
            else target = Mathf.Min(target, 5f);

            // Keep a gap to whoever is ahead, the player included.
            if (d.Ghost > 0) d.Ghost -= dt;
            else
            {
                float gap = float.MaxValue; bool behindYou = false;
                foreach (var o in Car.All)
                {
                    if (o == car) continue;
                    var rel = o.transform.position - pos;
                    float ahead = Vector3.Dot(rel, fwd);
                    // You're about to hit them: they stand on the brakes and lean on the horn.
                    if (o.Player && ahead > 0 && ahead < 40 && Mathf.Abs(rel.y) < 2.5f)
                    {
                        var close = o.Vel - car.Vel; close.y = 0; rel.y = 0;
                        float when = -Vector3.Dot(rel, close) / Mathf.Max(close.sqrMagnitude, 1);
                        if (close.sqrMagnitude > 49 && when > 0 && when < 1.4f && (rel + close * when).magnitude < 2.4f && Vector3.Dot(o.transform.forward, fwd) < 0.97f)
                        {
                            target = 0;
                            Honk(d, car, 2.5f);
                        }
                    }
                    if (ahead <= 0 || ahead > 16) continue;
                    // Only queue behind cars going our way; the lights keep cross traffic apart.
                    if (Vector3.Dot(o.transform.forward, fwd) < 0.2f && !o.Player && !o.Upset) continue;
                    if (Mathf.Abs(rel.y) > 3) continue;
                    float side = Mathf.Abs(Vector3.Dot(rel, car.transform.right));
                    if (side > (d.Turning ? 2.2f : 1.5f)) continue;
                    float room = ahead - (car.Length + o.Length) / 2;
                    if (room < gap) { gap = room; behindYou = o.Player; }
                }
                if (gap < float.MaxValue) target = Mathf.Min(target, Mathf.Sqrt(2 * 6f * Mathf.Max(gap - 1.2f, 0)));
                if (behindYou && d.Stuck > 2.2f) Honk(d, car, 4.5f);       // you're holding them up
            }
            bool braking = target < d.Speed - 0.3f;
            d.Speed = Mathf.MoveTowards(d.Speed, target, (target > d.Speed ? 2.6f : 8f) * dt);
            // Never stay jammed forever: after a long wait, ease through.
            if (d.Speed < 0.1f && target < 0.1f) { d.Stuck += dt; if (d.Stuck > 6) { d.Ghost = 2.5f; d.Stuck = 0; } } else d.Stuck = 0;

            Vector3 p, dir;
            if (!d.Turning)
            {
                d.S += d.Speed * dt;
                if (d.S >= d.Len) { StartTurn(d); d.T = 0; }
                p = d.Turning ? d.P0 : d.A + d.Dir * d.S;
                dir = d.Dir;
            }
            else
            {
                d.T += d.Speed * dt / d.Len;
                if (d.T >= 1)
                {
                    float over = (d.T - 1) * d.Len;
                    d.From = d.To; d.To = d.Next;
                    StartRoad(d, over);
                    p = d.A + d.Dir * d.S;
                    dir = d.Dir;
                }
                else
                {
                    p = Bez(d.P0, d.P1, d.P2, d.T);
                    dir = (Bez(d.P0, d.P1, d.P2, Mathf.Min(d.T + 0.05f, 1)) - Bez(d.P0, d.P1, d.P2, Mathf.Max(d.T - 0.05f, 0))).normalized;
                }
            }
            if (dir.sqrMagnitude < 0.01f) dir = fwd;
            // Up and over the overpasses.
            if (town.Spans.Count > 0)
            {
                var from = town.Nodes[d.From];
                var road = Mathf.Abs(d.Dir.x) > 0.5f ? from.H : from.V;
                if (town.HasSpans(road))
                {
                    float sAt = road.Horizontal ? p.x : p.z;
                    float h = town.DeckOn(road, sAt);
                    if (h > 0)
                    {
                        p.y = h;
                        float ahead = town.DeckOn(road, sAt + 1) - town.DeckOn(road, sAt - 1);
                        float along = road.Horizontal ? dir.x : dir.z;
                        dir = new Vector3(dir.x, ahead * 0.5f * along, dir.z).normalized;
                    }
                }
            }
            // Up and down the mountain roads.
            if (p.x < Mtn.East)
            {
                float g = Mtn.H(p.x, p.z);
                if (Mathf.Abs(g) > 0.01f)
                {
                    p.y = g;
                    var flat = new Vector3(dir.x, 0, dir.z).normalized;
                    dir = new Vector3(flat.x, Mtn.H(p.x + flat.x, p.z + flat.z) - g, flat.z).normalized;
                }
            }
            if (d.Shift.sqrMagnitude > 0) { p += d.Shift; d.Shift = Vector3.MoveTowards(d.Shift, Vector3.zero, dt * Mathf.Min(1, d.Speed * 0.3f)); }
            car.Drive(p, Quaternion.Slerp(car.transform.rotation, Quaternion.LookRotation(dir), Mathf.Min(1, dt * 12)), d.Speed, braking || d.Speed < 0.2f);
            car.SetLights(Night);
        }

        void Honk(Driver d, Car car, float again)
        {
            if (Time.time < d.Horn) return;
            d.Horn = Time.time + again + Random.value * 2;
            Car.HonkAt(car.transform.position);
        }

        /// Knocked out of the lane: find the way back and carry on from there.
        void Recover(Driver d, float dt)
        {
            var car = d.Car;
            d.Speed = 0; d.Stuck = 0;
            if (car.Loose) return;
            if (d.Turning) { d.From = d.To; d.To = d.Next; StartRoad(d); }       // carry on along the street it was turning into
            float at = Mathf.Clamp(Vector3.Dot(car.transform.position - d.A, d.Dir), 0, d.Len);
            if (!car.SteerBack(d.A + d.Dir * (at + 6), d.Dir, dt)) return;
            d.S = at;
            d.Shift = car.transform.position - (d.A + d.Dir * at); d.Shift.y = 0;
            d.Speed = Mathf.Max(0, car.Speed);
        }

        /// For the test drives: a car going straight with room ahead, and how far one is from its lane.
        public Car TestCar(bool highway) { var d = drivers.Find(o => !o.Turning && !o.Car.Upset && o.Fast == highway && o.S > 40 && o.Len - o.S > 40 && o.Speed > 6 && o.Car.transform.position.y < (highway ? 99 : 0.1f)); return d?.Car; }
        public float OffLane(Car c) { var d = drivers.Find(o => o.Car == c); if (d == null) return -1; var q = c.transform.position - d.A; q.y = 0; return (q - d.Dir * Vector3.Dot(q, d.Dir)).magnitude; }

        /// People step round you instead of walking through you.
        static void RoomForYou(Walker w, float dt)
        {
            var you = Avatar.Player;
            if (you == null || !you.gameObject.activeInHierarchy) return;
            var t = w.Look.transform; var away = t.position - you.position; if (Mathf.Abs(away.y) > 1.5f) return;
            away.y = 0; float d = away.magnitude; const float room = 0.95f;
            if (d >= room) return;
            var aside = t.right * (Vector3.Dot(away, t.right) >= 0 ? 1 : -1);
            var way = ((d > 0.05f ? away / d : aside) + aside * 0.9f).normalized;
            t.position += way * Mathf.Min(room - d + 0.02f, 2.4f * dt);
        }

        void Stroll(Walker w, float dt)
        {
            if (!w.Look.gameObject.activeSelf || Scared.On(w.Look)) return;
            if (Hold != null && Hold(w.Look))
            {
                // Stop, turn to face you, and wait.
                if (!w.Held) { w.Held = true; w.Look.Play("idle"); }
                if (Watcher != null)
                {
                    var f = Watcher.position - w.Look.transform.position; f.y = 0;
                    if (f.sqrMagnitude > 0.01f) w.Look.transform.rotation = Quaternion.Slerp(w.Look.transform.rotation, Quaternion.LookRotation(f), dt * 5);
                }
                return;
            }
            if (w.Held) { w.Held = false; w.Pause = 0.6f; }
            RoomForYou(w, dt);
            if (w.Pause > 0) { w.Pause -= dt; if (w.Pause <= 0) w.Look.Play("walk", false, true); return; }
            var target = w.Loop[w.Index];
            var p = w.Look.transform.position;
            var to = target - p; to.y = 0;
            float step = w.Speed * dt;
            if (to.magnitude <= step)
            {
                w.Look.transform.position = target;
                w.Index = (w.Index + 1) % w.Loop.Count;
                if (Random.value < 0.25f) { w.Pause = 2 + Random.value * 4; w.Look.Play("idle"); }
                return;
            }
            w.Look.transform.position = p + to.normalized * step;
            var look = Quaternion.LookRotation(to);
            w.Look.transform.rotation = Quaternion.Slerp(w.Look.transform.rotation, look, dt * 6);
        }
    }
}
