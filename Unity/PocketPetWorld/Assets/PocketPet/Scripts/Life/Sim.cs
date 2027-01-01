using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// You: walks the house on a grid path, lines up actions in a queue and acts them
    /// out (sitting, lying in bed, cooking with a pan in hand), or walks by joystick.
    public class Sim : MonoBehaviour
    {
        public class Job
        {
            public Thing Thing;
            public Act Act;
            public float Elapsed;       // game minutes
            public enum Phase { Walk, Settle, Do, Leave }
            public Phase Step;
            /// You picked it yourself: it happens as soon as you're close enough, with no walk to the exact spot first.
            public bool Mine, Here;
            public Vector3 From, To; public float Up;       // the last step up to it
            public float Progress => Act.Minutes <= 0 ? 0 : Mathf.Clamp01(Elapsed / Act.Minutes);
        }

        public Avatar Look { get; private set; }
        /// The hands acting out what you're doing (typing, calling, counting, pressing buttons).
        public Gesture Hands { get; private set; }
        public readonly List<Job> Queue = new List<Job>();
        public Job Current => Queue.Count > 0 ? Queue[0] : null;
        public bool Driving;               // joystick mode
        public Vector3 Head => transform.position + Vector3.up * ((transform.position.y > 1.2f ? 0 : ParkingGarage.FootY) + (Lying ? 0.9f : Sitting ? 1.45f : 2.0f));
        public bool Sitting, Lying;
        public event System.Action<Job> Started, Finished;
        public float IdleTime;

        Home home;
        HouseGrid grid;
        /// The walking grid you're on: home, or a workplace's floor.
        public HouseGrid Grid { get => grid ?? home.Grid; set => grid = value; }
        List<Vector3> path = new List<Vector3>();
        Vector3 driveInput;
        GameObject prop;
        float settle;
        Vector3 settleFrom;
        float stepClock;
        AudioSource feet;

        public static Sim Spawn(Transform parent, Home home, LifeSave s, Vector3 at)
        {
            var go = new GameObject("You");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var sim = go.AddComponent<Sim>();
            sim.home = home;
            sim.Look = go.AddComponent<Avatar>();
            sim.Look.Ink = s.ink;
            sim.Look.Rebuild(s.body, s.skin, s.hair, s.top, s.bottom, s.under, s.socks, s.shoes);
            sim.Hands = go.AddComponent<Gesture>();
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 0.9f, 0); col.height = 1.8f; col.radius = 0.3f;
            sim.feet = go.AddComponent<AudioSource>();
            sim.feet.playOnAwake = false; sim.feet.spatialBlend = 0; sim.feet.volume = 0.35f;
            return sim;
        }

        public void Restyle(LifeSave s) { Look.Ink = s.ink; Look.Rebuild(s.body, s.skin, s.hair, s.top, s.bottom, s.under, s.socks, s.shoes); if (Hands != null) Hands.Restart(); }

        // ---------- Orders ----------

        public void Enqueue(Thing t, Act a, bool front = false)
        {
            HopOff();
            var job = new Job { Thing = t, Act = a };
            if (front && Queue.Count > 0) Queue.Insert(1, job);
            else if (front) Queue.Insert(0, job);
            else Queue.Add(job);
            if (Queue.Count > 6) Queue.RemoveAt(Queue.Count - 1);
        }

        /// Something you picked yourself. Close enough, it starts right now; from further off you walk over and it starts
        /// the moment you're in reach. Whatever you were doing, or on your way to, makes room for it.
        public void Use(Thing t, Act a)
        {
            if (t == null || a == null) return;
            HopOff();
            while (Queue.Count > 1) Queue.RemoveAt(1);
            if (Queue.Count == 1 && Queue[0].Step != Job.Phase.Leave) Cancel(0);
            path.Clear(); triedPath = false;
            Queue.Add(new Job { Thing = t, Act = a, Mine = true });
        }

        const float QuickReach = 4, SlowReach = 2.6f, StepReach = 3.5f;

        /// Near enough to start: quick things (your car, a desk, a counter) from a few steps off, the rest from beside them.
        bool CloseEnough(Job job, Life life)
        {
            var t = job.Thing; bool quick = Instant(job.Act); var me = transform.position;
            float stand = Flat(t.Stand - me).magnitude; if (stand < 0.36f) return true;
            float near = stand; var col = t.GetComponentInChildren<Collider>(); if (col != null) near = Mathf.Min(near, Flat(col.bounds.ClosestPoint(me) - me).magnitude);
            if (near > (quick ? QuickReach : SlowReach)) return false;
            if (t.Dynamic) return true;
            if (!quick && stand > StepReach) return false;           // its seat is round the other side
            if (Rooftops.On != null && stand > 0.8f && !ClearTo(t.Stand)) return false;
            return !life.WallTo(t.Stand);                            // round the wall first
        }

        /// Where you end up: on its spot, or right where you are when that's as good.
        Vector3 StepUpTo(Job job)
        {
            var me = transform.position; var to = new Vector3(job.Thing.Stand.x, me.y, job.Thing.Stand.z); float far = Flat(to - me).magnitude;
            if (job.Act.Dial || far > StepReach) return me;
            if (job.Thing.Dynamic && job.Thing.Follow != null) { float d = Flat(job.Thing.Follow.position - me).magnitude; if (d > 0.7f && d < 2.4f) return me; }
            return to;
        }

        /// The way to face for it: its own way from its own spot, or straight at someone you're beside.
        float FaceFor(Job job)
        {
            if (job.Here && job.Thing.Dynamic && job.Thing.Follow != null) { var d = Flat(job.Thing.Follow.position - transform.position); if (d.sqrMagnitude > 0.05f) return Quaternion.LookRotation(d).eulerAngles.y; }
            return job.Thing.Face;
        }

        public void Cancel(int index)
        {
            if (index < 0 || index >= Queue.Count) return;
            if (index == 0)
            {
                var j = Queue[0];
                if (j.Step == Job.Phase.Do || j.Step == Job.Phase.Settle) { j.Act = Stopped(j.Act); j.Step = Job.Phase.Leave; settle = 0; return; }
                Queue.RemoveAt(0);
                path.Clear(); triedPath = false;
                return;
            }
            Queue.RemoveAt(index);
        }

        static Act Stopped(Act a) => new Act { Name = a.Name, Pose = a.Pose, Minutes = 0 };

        /// For the test tours: say in the log what cut a walk short.
        public static bool TellStops;

        /// Drops everything at once (used by the screenshot tour).
        public void ResetAll() { if (TellStops && path.Count > 0) Debug.Log("WALK STOPPED at " + transform.position + "\n" + StackTraceUtility.ExtractStackTrace()); HopOff(); Queue.Clear(); path.Clear(); StandUp(); }

        public void CancelAll() { while (Queue.Count > 1) Queue.RemoveAt(1); if (Queue.Count == 1) Cancel(0); }

        public void WalkTo(Vector3 target)
        {
            HopOff();
            CancelAll();
            if (Sitting || Lying) { StandUp(); }
            PathTo(target);
        }

        /// A tap on the ground. You go there only if there's a way on open floor: never into a wall, never to the other
        /// side of one. False if there isn't, and then whatever you were doing carries on.
        public bool WalkToTap(Vector3 target, bool throughEyes)
        {
            var had = path; bool hadTapped = tapped; path = new List<Vector3>();
            PathTo(target, true);
            var way = path; path = had; tapped = hadTapped;
            // Looking at a wall, the tap lands on the floor behind it: nobody means the long way round to there.
            if (throughEyes && way.Count > 0 && Far(way) > Flat(target - transform.position).magnitude * 2.5f + 6) return false;
            if (way.Count == 0) return false;
            HopOff(); CancelAll(); if (Sitting || Lying) StandUp();
            path = way; tapped = !byRoute; tapBest = float.MaxValue; tapStuck = 0;
            return true;
        }

        float Far(List<Vector3> way) { float n = 0; var at = Flat(transform.position); foreach (var p in way) { n += Flat(p - at).magnitude; at = Flat(p); } return n; }

        /// Where the walk you're on ends (the test tours look at this).
        public Vector3? PathEnd => path.Count > 0 ? path[path.Count - 1] : (Vector3?)null;
        public IReadOnlyList<Vector3> PathAhead => path;
        /// What you're walking on moves: the way ahead moves with it.
        public void CarryAlong(System.Func<Vector3, Vector3> by) { for (int i = 0; i < path.Count; i++) path[i] = by(path[i]); }
        /// Pushing the stick and getting nowhere.
        public bool Pushing => Driving && driveInput.sqrMagnitude > 0.02f && moveSpeed < 0.05f;

        bool tapped, byRoute;        // walking to a tapped spot out in town: walls stop you there too
        float tapBest, tapStuck;

        /// Straight there, whatever is in between (into and out of an elevator).
        public void StepTo(Vector3 target) { path.Clear(); path.Add(new Vector3(target.x, 0, target.z)); }

        /// Times a script found no way round (the test tours read this).
        public static int ThroughWalls;

        /// The same, but round the walls if there's a way round them. How long the walk is.
        public float StepRound(Vector3 target)
        {
            path.Clear(); tapped = byRoute = false; GridPath(HouseGrid.ToCell(transform.position), HouseGrid.ToCell(target), Flat(target));
            if (path.Count == 0 || Flat(path[path.Count - 1] - target).magnitude > 2.5f) { ThroughWalls++; Debug.Log("No way round to " + target + " from " + transform.position); StepTo(target); return Flat(target - transform.position).magnitude; }
            if (Flat(path[path.Count - 1] - target).magnitude > 0.05f) StepOn(target);
            return Far(path);
        }

        /// Is there a wall of this room between you and there?
        public bool WallTo(Vector3 target) => WallBetween(transform.position, target);

        /// ...and then on to here, round a corner of the stairs.
        public void StepOn(Vector3 target) => path.Add(new Vector3(target.x, 0, target.z));

        public void Drive(Vector3 dir) => driveInput = dir;

        static readonly Vector3[] Gates = { new Vector3(5.5f, 0, -7.8f), new Vector3(18.8f, 0, -7.8f) };

        /// Inside the home grid, walk around walls; out in town, walk straight along the
        /// street, going in and out through the front walk or the driveway.
        void PathTo(Vector3 target, bool tap = false)
        {
            path.Clear(); tapped = byRoute = false;
            // Up on a roof: straight across it, or not at all.
            if (Rooftops.On != null) { if (ClearTo(target)) path.Add(new Vector3(target.x, 0, target.z)); return; }
            if (Vessel.Here != null) { var about = Vessel.Route(transform.position, new Vector3(target.x, 0, target.z)); if (about != null) { path.AddRange(about); byRoute = true; return; } }
            var g = Grid;
            var from = HouseGrid.ToCell(transform.position);
            var to = HouseGrid.ToCell(target);
            bool fromIn = !InTown(transform.position), toIn = !InTown(target);
            var flat = new Vector3(target.x, 0, target.z);
            // Inside a shop, the vault or any other room, there's no walking out into town:
            // doors and stairs move you. (Walking would cut across empty space to the house.)
            if (grid != null && grid != home.Grid && !toIn) return;
            if (fromIn && toIn) { GridPath(from, to, flat, tap); return; }
            if (fromIn)
            {
                var gate = Nearest(flat);
                GridPath(from, HouseGrid.ToCell(gate), gate);
                path.Add(flat);
                return;
            }
            if (toIn)
            {
                var gate = Nearest(transform.position);
                path.Add(gate);
                var cells = g.FindPath(HouseGrid.ToCell(gate), to);
                for (int i = 1; i < cells.Count; i++) path.Add(HouseGrid.ToWorld(cells[i]));
                if (EndsAt(cells, to, flat, tap)) path.Add(flat);
                return;
            }
            // In and around a parking garage: round the parked cars, on the level you're on.
            var way = ParkingGarage.Route(transform.position, flat, ParkingGarage.FootY);
            if (way != null) { path.AddRange(way); byRoute = true; return; }
            path.Add(flat);
        }

        /// Past the front sidewalk or outside the home grid, you are out in town.
        public bool InTown(Vector3 p) => !Grid.InBounds(HouseGrid.ToCell(p)) || (Grid == home.Grid && p.z < -8.7f);

        static Vector3 Nearest(Vector3 p) => (Gates[0] - p).sqrMagnitude < (Gates[1] - p).sqrMagnitude ? Gates[0] : Gates[1];

        /// May the walk end on the exact spot asked for, and not in the middle of the last open square? A tap only if
        /// that square is open floor. A thing's stand can be tight against its furniture, but never behind a wall.
        bool EndsAt(List<Vector2Int> cells, Vector2Int to, Vector3 target, bool tap)
        {
            var last = cells[cells.Count - 1];
            if (last == to) return true;
            return !tap && !Grid.Walkable(to) && Flat(target - HouseGrid.ToWorld(last)).magnitude < 2.2f && !WallBetween(HouseGrid.ToWorld(last), target);
        }

        bool WallBetween(Vector3 a, Vector3 b)
        {
            var g = Grid; var d = Flat(b - a); int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.05f)); var prev = HouseGrid.ToCell(a);
            for (int i = 1; i <= n; i++)
            {
                var c = HouseGrid.ToCell(a + d * ((float)i / n)); if (c == prev) continue;
                if (c.x == prev.x || c.y == prev.y) { if (g.HasWall(prev, c)) return true; }
                else { var c1 = new Vector2Int(c.x, prev.y); var c2 = new Vector2Int(prev.x, c.y); if ((g.HasWall(prev, c1) || g.HasWall(c1, c)) && (g.HasWall(prev, c2) || g.HasWall(c2, c))) return true; }
                prev = c;
            }
            return false;
        }

        void GridPath(Vector2Int from, Vector2Int to, Vector3 target, bool tap = false)
        {
            var cells = Grid.FindPath(from, to);
            int start = path.Count;
            for (int i = 1; i < cells.Count; i++) path.Add(HouseGrid.ToWorld(cells[i]));
            if (path.Count > start) { if (EndsAt(cells, to, target, tap)) path[path.Count - 1] = target; }
            else if (from == to) path.Add(target);
            // One step with no way round: up from a seat, or in between the furniture to a thing. Not through a wall.
            else if (Flat(target - transform.position).magnitude < 1.5f && (tap ? Grid.Walkable(to) && !Grid.Walkable(from) : !Grid.Walkable(to) || !Grid.Walkable(from)) && !WallBetween(transform.position, target)) path.Add(target);
            // Pull the path straight: skip cell centers whenever the next point is in clear view,
            // so your sim walks in smooth lines instead of zig-zagging cell to cell.
            var at = start == 0 ? Flat(transform.position) : path[start - 1];
            int k = start;
            while (k < path.Count - 1)
            {
                if (Clear(at, path[k + 1])) path.RemoveAt(k);
                else { at = path[k]; k++; }
            }
        }

        /// True when a straight walk from a to b stays on open floor and crosses no wall.
        /// Nothing solid between you and a spot you'd stand on.
        public bool SeesSpot(Vector3 at) => (at - transform.position).sqrMagnitude < 1.2f || Clear(transform.position, at);

        bool Clear(Vector3 a, Vector3 b)
        {
            var g = Grid;
            var d = b - a; d.y = 0;
            int n = Mathf.CeilToInt(d.magnitude / 0.1f);
            var side = Vector3.Cross(Vector3.up, d.normalized) * 0.22f;   // keep shoulders off corners
            foreach (var off in new[] { Vector3.zero, side, -side })
            {
                var prev = HouseGrid.ToCell(a + off);
                for (int i = 1; i <= n; i++)
                {
                    var c = HouseGrid.ToCell(a + off + d * (i / (float)n));
                    if (c == prev) continue;
                    if (!g.Walkable(c) && c != HouseGrid.ToCell(b)) return false;
                    if (c.x != prev.x && c.y != prev.y)
                    {
                        var c1 = new Vector2Int(c.x, prev.y); var c2 = new Vector2Int(prev.x, c.y);
                        if (!g.Walkable(c1) || !g.Walkable(c2) || g.HasWall(prev, c1) || g.HasWall(c1, c) || g.HasWall(prev, c2) || g.HasWall(c2, c)) return false;
                    }
                    else if (g.HasWall(prev, c)) return false;
                    prev = c;
                }
            }
            return true;
        }

        public void Place(Vector3 at, float yaw)
        {
            // Abroad you're kept flat on the map and lifted onto the level you were put on (SandFeet).
            if (at.z < -5000 && at.y != 0 && Avatar.Player == transform && !Rooftops.Aloft && Basement.Here == null && Abroad.Hilly(at)) { Abroad.Feet = at.y; at.y = 0; }
            HopOff(); path.Clear(); transform.position = at; transform.rotation = Quaternion.Euler(0, yaw, 0); }

        /// Walking somewhere by yourself, to something tapped.
        public bool OnPath => path.Count > 0;
        public bool Moving => path.Count > 0 || driveInput.sqrMagnitude > 0.01f;

        // ---------- Doing ----------

        public void Tick(float minutes, Life life)
        {
            var job = Current;
            // Look at the person you're dealing with or talking to.
            Avatar other = null;
            if (job != null && job.Step != Job.Phase.Walk && job.Thing != null) other = job.Thing.GetComponentInParent<Avatar>();
            if (Look != null) Look.LookAt = other != null && other != Look ? other.transform.position + Vector3.up * 1.55f : (Vector3?)null;
            if (job == null)
            {
                IdleTime += Time.unscaledDeltaTime;
                MoveAlong();
                return;
            }
            IdleTime = 0;
            switch (job.Step)
            {
                case Job.Phase.Walk:
                    if (job.Thing.Dynamic) job.Thing.Refresh();
                    if (job.Mine && !job.Here && !InAir && CloseEnough(job, life))
                    {
                        job.Here = true; path.Clear(); velocity = Vector3.zero; moveSpeed = 0;
                        job.From = transform.position; job.To = StepUpTo(job); job.Up = 0;
                    }
                    if (job.Here && job.Up < 1)
                    {
                        // The last step or two up to it takes a quarter of a second at most.
                        float far = Flat(job.To - job.From).magnitude; job.Up = far < 0.05f ? 1 : Mathf.Min(1, job.Up + Time.unscaledDeltaTime / Mathf.Min(0.25f, far / 9));
                        var at = Vector3.Lerp(job.From, job.To, Smooth(job.Up)); at.y = transform.position.y; transform.position = at;
                        if (job.Up < 1) break;
                    }
                    if (job.Here || path.Count == 0)
                    {
                        if (!job.Here && (Flat(transform.position) - Flat(job.Thing.Stand)).magnitude > 0.35f && !triedPath)
                        {
                            PathTo(job.Thing.Stand);
                            triedPath = true;
                            if (path.Count > 0) break;
                        }
                        triedPath = false;
                        // Underground, nothing happens from the far side of a wall: what you do there can take you with it.
                        if (!job.Here && life.Underground && !job.Thing.Dynamic && grid != null && grid != home.Grid && NoWay(job.Thing.Stand, life)) { life.Toast("There's no way over there from here.", true); Queue.RemoveAt(0); return; }
                        // Down in the street while you're on a roof: out of reach.
                        if (!job.Here && Rooftops.On != null && (Flat(transform.position) - Flat(job.Thing.Stand)).magnitude > 0.8f) { Queue.RemoveAt(0); return; }
                        var block = job.Act.Blocked?.Invoke(life.Save);
                        if (block == null && !life.CanBuy(life.Save, life.CostOf(job.Act))) block = "Not enough money (needs $" + life.CostOf(job.Act) + ").";
                        if (block != null) { life.Toast(block, true); Queue.RemoveAt(0); return; }
                        if (life.CostOf(job.Act) > 0) life.Spend(life.CostOf(job.Act), job.Act.Name);
                        job.Step = Job.Phase.Settle;
                        settle = 0;
                        settleFrom = transform.position;
                        if (!string.IsNullOrEmpty(job.Act.Line)) life.Say(job.Act.Line);
                        Started?.Invoke(job);
                        if (Instant(job.Act)) { DoNow(job, life); return; }
                    }
                    else MoveAlong();
                    break;

                case Job.Phase.Settle:
                    settle += Time.deltaTime * (job.Mine ? 4.5f : 2.2f);
                    var t = Mathf.Clamp01(settle);
                    if (job.Act.Pose == Pose.Stand)
                    {
                        Turn(FaceFor(job), job.Mine ? 20 : 12);
                        if (t >= 1) Begin(job);
                    }
                    else
                    {
                        var seat = SeatSpot(job);
                        transform.position = Vector3.Lerp(settleFrom, seat, Smooth(t));
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, job.Thing.SeatYaw, 0), Time.deltaTime * 10);
                        if (job.Act.Pose == Pose.Lie) Look.Body.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-90, 0, 0), Smooth(t));
                        if (t >= 1) Begin(job);
                    }
                    break;

                case Job.Phase.Do:
                    float m = job.Act.Asleep ? minutes : minutes * Boost(job.Act);
                    job.Elapsed += m;
                    life.Apply(job, m);
                    if (Look.Current == "idle" && job.Act.Anim != "idle" && job.Act.Pose == Pose.Stand) Look.Play(job.Act.Anim, true, job.Act.Loop);
                    bool full = job.Act.UntilFull && job.Act.Main.HasValue && life.Save[job.Act.Main.Value] >= 99.5f;
                    bool timeUp = job.Act.UntilFull ? (full || job.Elapsed >= job.Act.Minutes * 1.6f) : job.Elapsed >= job.Act.Minutes;
                    if (timeUp)
                    {
                        life.Complete(job);
                        job.Step = Job.Phase.Leave;
                        settle = 0;
                    }
                    break;

                case Job.Phase.Leave:
                    if (settle == 0) { RemoveProp(); Hands?.Clear(); if (Sitting) Look.Play("standup", true); }
                    settle += Time.deltaTime * 2f;
                    if (Lying) Look.Body.localRotation = Quaternion.Slerp(Quaternion.Euler(-90, 0, 0), Quaternion.identity, Smooth(Mathf.Clamp01(settle)));
                    if (Sitting || Lying)
                    {
                        transform.position = Vector3.Lerp(SeatSpot(job), Flat(job.Thing.Stand), Smooth(Mathf.Clamp01(settle - 0.3f)));
                    }
                    if (settle >= 1.4f || (!Sitting && !Lying))
                    {
                        Sitting = Lying = false;
                        Look.Body.localRotation = Quaternion.identity;
                        Look.Play("idle");
                        Queue.Remove(job);
                        Finished?.Invoke(job);
                        if (job.Act.ThenThing != null && job.Act.Minutes > 0) life.Chain(job.Act.ThenThing, job.Act.ThenAct);
                    }
                    break;
            }
        }

        bool triedPath;

        /// You've walked as near as you can get, and it's still out of reach.
        bool NoWay(Vector3 stand, Life life) { float far = (Flat(transform.position) - Flat(stand)).magnitude; return far > 3 || far > 1.2f && life.WallTo(stand); }

        /// Quick things (getting in the car, going through a door, buying, paying, opening an app)
        /// happen the moment you get there: no settling in, no progress bar.
        public static bool Instant(Act a) => a != null && (a.App || a.Minutes <= 5) && a.Ask == null && a.Pose == Pose.Stand && !a.Asleep && !a.UntilFull;

        /// Longer things still play out on screen so you see your sim do them, but only for a
        /// second or three; the whole action's worth of needs, skill and pay lands in that time.
        public static float Boost(Act a)
        {
            if (a == null || a.Minutes <= 0 || a.Hold) return 1;
            float secs = Drinks(a) ? 3.6f : Mathf.Clamp(0.9f + a.Minutes / 45f, 1.2f, 3.5f);      // long enough to lift it, drink and put it down
            return Mathf.Max(1, a.Minutes / (secs * 0.6f));
        }

        void DoNow(Job job, Life life)
        {
            if (job.Act.Anim != "idle" && Look != null) Look.Play(job.Act.Anim, true, false);
            if (job.Act.Sound != null) Life.Sfx(job.Act.Sound, 0.6f);
            Queue.Remove(job);
            job.Step = Job.Phase.Leave;
            life.Complete(job);
            Finished?.Invoke(job);
            if (job.Act.ThenThing != null && job.Act.Minutes > 0) life.Chain(job.Act.ThenThing, job.Act.ThenAct);
        }

        Vector3 SeatSpot(Job job)
        {
            var s = job.Thing.Seat;
            if (job.Act.Pose == Pose.Sit) s.y = job.Thing.SeatHeight + SitLift;
            if (job.Act.Pose == Pose.Lie) s.y = job.Thing.Seat.y + 0.12f;
            return s;
        }

        /// How far the sitting clip lowers the hips, so they land on the cushion.
        public static float SitLift = -0.05f;

        void Begin(Job job)
        {
            job.Step = Job.Phase.Do;
            Sitting = job.Act.Pose == Pose.Sit;
            Lying = job.Act.Pose == Pose.Lie;
            if (Sitting) Look.Freeze("sitdown");
            else if (Lying)
            {
                Look.Play("idle");
                if (!job.Thing.Id.Contains("pool")) blanket = Shapes.RoundedBox(transform, new Vector3(0, 0.11f, -0.6f), new Vector3(1.15f, 0.4f, 1.45f), Shapes.Mat(Shapes.Hex("#7F9BBF"), 0.08f), "Blanket", false, 0.17f);      // thick enough to cover your toes
            }
            else Look.Play(job.Act.Anim, true, job.Act.Loop);
            if (job.Act.Prop != null) Hold(GlassFor(job.Act));
            if (job.Act.Sound != null) Life.Sfx(job.Act.Sound, 0.6f);
            StartHands(job);
        }

        /// Puts the hands to work for this action: the act says what (or it's worked out from
        /// the name), and the thing says where (its keyboard, counter, button or door).
        void StartHands(Job job)
        {
            if (Hands == null) return;
            var kind = Gesture.Parse(job.Act.Move);
            if (kind == Gesture.Kind.None) kind = Guess(job.Act);
            if (kind == Gesture.Kind.None || Lying) { Hands.Clear(); return; }
            Vector3? at = job.Thing.Touch;
            if (kind == Gesture.Kind.Shake && at == null)
            {
                var other = job.Thing.GetComponentInParent<Avatar>();
                if (other != null && other != Look) at = (transform.position + other.transform.position) / 2 + Vector3.up * 1.0f;
            }
            Hands.Set(kind, at, job.Act.Prop == null);
        }

        /// What your hands naturally do for an everyday action, from its name.
        public static Gesture.Kind Guess(Act a)
        {
            if (a == null || a.Pose == Pose.Lie || (a.Anim != null && a.Anim != "idle")) return Gesture.Kind.None;
            string n = (a.Name ?? "").ToLowerInvariant();
            if (a.Prop == "phone") return n.StartsWith("call") || n.Contains("big call") ? Gesture.Kind.Call : Gesture.Kind.Text;
            if (Drinks(a)) return Gesture.Kind.Drink;
            if (a.Prop != null) return Gesture.Kind.None;
            if (n.Contains("lift weights")) return Gesture.Kind.Lift;
            if (n.Contains("count")) return n.Contains("log") ? Gesture.Kind.Write : Gesture.Kind.Count;
            if (n.StartsWith("sign") || n.Contains("paperwork")) return Gesture.Kind.Write;
            if (n.Contains("knock")) return Gesture.Kind.Knock;
            if (a.Pose == Pose.Sit && (n.Contains("computer") || n.Contains("email") || n.Contains("web") || n.Contains("freelance") || n.Contains("blog") || n.Contains("novel") || n.Contains("speech") || n.Contains("code") || n.Contains("online")))
                return Gesture.Kind.Type;
            if (n.StartsWith("scroll") || n.StartsWith("text")) return Gesture.Kind.Text;
            return Gesture.Kind.None;
        }

        /// Something you lift to your mouth.
        static bool Drinks(Act a) => a != null && a.Prop != null && (a.Prop == "mug" || a.Prop == "beer" || a.Prop == "whiskey" || a.Prop == "cup") && (a.Anim == null || a.Anim == "idle") && a.Pose != Pose.Lie;

        /// The right glass for what was ordered.
        static string GlassFor(Act a)
        {
            if (a.Prop != "mug") return a.Prop; string n = (a.Name ?? "").ToLowerInvariant();
            return n.Contains("pint") || n.Contains("beer") ? "pint" : n.Contains("martini") ? "martini" : n.Contains("whiskey") || n.Contains("rum") || n.Contains("a drink") || n.Contains("have one") || n.Contains("toast") ? "whiskey" : a.Prop;
        }

        void StandUp()
        {
            Sitting = Lying = false;
            Look.Body.localRotation = Quaternion.identity;
            var p = transform.position; p.y = 0; transform.position = p;
            RemoveProp();
            Hands?.Clear();
            Look.Play("idle");
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void Turn(float yaw, float speed) => transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, yaw, 0), Time.deltaTime * speed);

        float pathSpeed;           // tap-to-walk: eased, not instant
        Vector3 velocity;          // stick walking: eased, so starts and stops feel weighty
        float moveSpeed;           // how fast you're going right now (m/s)

        /// Walk speed for a stick push: a light push strolls, more walks briskly, a full push runs.
        float StickSpeed(float push)
        {
            if (push <= 0.001f) return 0;
            if (Cap < 50) return Mathf.Min(Cap, StickSpeedDry(push));
            float water = Swim != null && Swim.Swimming ? 0.5f : Swim != null && Swim.Depth > 0.3f ? 0.75f : 1f;
            return StickSpeedDry(push) * water;
        }

        float StickSpeedDry(float push)
        {
            // Run on: a real sprint, clearly faster than anything the stick does alone.
            if (Run) return Mathf.Lerp(4.6f, 6.2f, Mathf.Clamp01(push / Joystick.RunPush));
            if (push >= Joystick.RunPush) return Mathf.Lerp(2.7f, 3.3f, Mathf.InverseLerp(Joystick.RunPush, 1f, push));
            return Mathf.Lerp(0.9f, 1.9f, push / Joystick.RunPush);
        }

        /// Moves by a step, sliding along walls and buildings instead of stopping dead.
        public Vector3 Slide(Vector3 step)
        {
            if (step.sqrMagnitude < 1e-10f) return Vector3.zero;
            step = SlideIn(step);
            // In a fight a parked car is something to get behind, not to walk through.
            if (FightMap.On && FightMap.InCar(transform.position + step, 0.2f) && !FightMap.InCar(transform.position, 0.2f))
            {
                var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
                return !FightMap.InCar(transform.position + sx, 0.2f) ? sx : !FightMap.InCar(transform.position + sz, 0.2f) ? sz : Vector3.zero;
            }
            return step;
        }

        /// Nothing in the way all along the line, not just at its end: a fence is thinner than one running step on a
        /// slow frame. Already inside something, only the end counts, so you can always walk out.
        bool ClearTo(Vector3 to)
        {
            var from = transform.position;
            if (!Town.I.StepOk(from, to)) return false;
            var d = to - from; d.y = 0;
            int n = Mathf.CeilToInt(d.magnitude / 0.08f);
            if (n < 2 || !Town.I.StepOk(from, from)) return true;
            for (int i = 1; i < n; i++) if (!Town.I.StepOk(from, from + d * ((float)i / n))) return false;
            return true;
        }

        Vector3 SlideIn(Vector3 step)
        {
            var dir = step.normalized;
            var next = transform.position + step;
            var from = HouseGrid.ToCell(transform.position);
            var to = HouseGrid.ToCell(next + dir * 0.25f);
            bool inGrid = !InTown(next) && Rooftops.On == null;
            // About a ship: only her own decks, stairs and walls count, and the ground's rules where a gangway ends. Her
            // walls already keep your body clear, so a short look ahead does: stairs and doors aboard are narrow.
            if (Vessel.Here != null && Rooftops.On == null)
            {
                const float Ahead = 0.1f; var at = transform.position; bool Go(Vector3 to3) => Line(at, to3);
                bool Line(Vector3 at, Vector3 to3)
                {
                    var d = to3 - at; d.y = 0; int n = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / 0.08f));
                    for (int i = 1; i <= n; i++) { var p = at + d * ((float)i / n); var w = Vessel.Walk(at, p); if (w == Vessel.Step.No || w == Vessel.Step.Ashore && !(InTown(p) ? Town.I == null || Town.I.StepOk(at, p) : Grid.Walkable(HouseGrid.ToCell(p)))) return false; }
                    return true;
                }
                if (Go(next + dir * Ahead)) return step; var ox = new Vector3(step.x, 0, 0); var oz = new Vector3(0, 0, step.z); var on = Vector3.zero;
                if (Go(at + ox + new Vector3(Mathf.Sign(step.x) * Ahead, 0, 0))) on += ox; if (Go(at + on + oz + new Vector3(0, 0, Mathf.Sign(step.z) * Ahead))) on += oz; if (on.sqrMagnitude > step.sqrMagnitude * 0.12f) return on;
                // Caught on the end of a rail or the edge of a door with open floor right beside it: round it.
                var aside = new Vector3(dir.z, 0, -dir.x); for (float off = 0.08f; off < 0.25f; off += 0.08f) for (int e = -1; e < 2; e += 2) { var by = aside * (e * off); if (Go(at + by) && Line(at + by, at + by + dir * 0.3f)) return aside * (e * Mathf.Min(step.magnitude, off)); }
                return on;
            }
            // Onto a gangway from a naval pier.
            if (inGrid && Vessel.Walk(transform.position, next + dir * 0.25f) == Vessel.Step.Fine) return step;
            if (!inGrid && Town.I != null)
            {
                if (ClearTo(next + dir * 0.25f)) return step;
                var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
                var result = Vector3.zero;
                if (ClearTo(transform.position + sx * 2 + new Vector3(Mathf.Sign(step.x) * 0.25f, 0, 0))) result += sx;
                if (ClearTo(transform.position + sz * 2 + new Vector3(0, 0, Mathf.Sign(step.z) * 0.25f))) result += sz;
                return result;
            }
            if (inGrid && Grid.Edges != null)
            {
                // Along the wall itself, not the tile it's on. Already too close (put down there): any way out will do.
                const float Room = 0.24f; var at = transform.position; if (Grid.Stand(next, Room) || !Grid.Stand(at, Room - 0.02f) && Grid.Stand(next)) return step;
                var ax = new Vector3(step.x, 0, 0); var az = new Vector3(0, 0, step.z); if (Grid.Stand(at + ax, Room)) return ax; if (Grid.Stand(at + az, Room)) return az;
                // A wall that runs at a slant is a row of small steps, and its corners catch you: along it, whichever way is nearest to yours.
                for (int turn = 15; turn < 90; turn += 15) for (int side = -1; side < 2; side += 2) { var by = Quaternion.Euler(0, turn * side, 0) * step * Mathf.Max(Mathf.Cos(turn * Mathf.Deg2Rad), 0.35f); if (Grid.Stand(at + by, Room)) return by; }
                return Vector3.zero;
            }
            if (to == from || (Grid.Walkable(to) && !Grid.HasWall(from, to))) return step;
            {
                var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
                var cx = HouseGrid.ToCell(transform.position + sx + new Vector3(Mathf.Sign(step.x) * 0.25f, 0, 0));
                var cz = HouseGrid.ToCell(transform.position + sz + new Vector3(0, 0, Mathf.Sign(step.z) * 0.25f));
                var result = Vector3.zero;
                if (Mathf.Abs(step.x) > 1e-6f && (cx == from || (Grid.Walkable(cx) && !Grid.HasWall(from, cx)))) result += sx;
                if (Mathf.Abs(step.z) > 1e-6f && (cz == from || (Grid.Walkable(cz) && !Grid.HasWall(from, cz)))) result += sz;
                return result;
            }
        }

        /// Somebody else is moving you for now (behind cover, diving, climbing over a wall). True while it is.
        public System.Func<Vector3, bool, float, bool> Mover;
        /// Going over something: asked first, every frame. True while it's moving you; Carry is the run you come out of it with.
        public System.Func<float, bool> Leaper;
        public Vector3 Carry;
        /// The same for Mover: the run you come out of a slide with.
        public Vector3 MoverCarry;
        /// Off the ground: the legs belong to the jump, not to the walk, while you keep going and steering.
        public bool InAir;
        /// The way you're going, or facing if you're standing.
        public Vector3 Heading
        {
            get
            {
                var d = Driving && driveInput.sqrMagnitude > 0.01f ? driveInput : path.Count > 0 ? path[0] - transform.position : transform.forward;
                d.y = 0;
                return d.sqrMagnitude > 1e-4f ? d.normalized : Flat(transform.forward).normalized;
            }
        }
        /// How fast you're going, or would be if nothing was in the way (m/s).
        public float Pace => Driving && driveInput.sqrMagnitude > 0.01f ? Mathf.Max(moveSpeed, StickSpeed(Mathf.Clamp01(driveInput.magnitude))) : path.Count > 0 ? Mathf.Max(pathSpeed, 1.7f) : 0;
        /// No faster than this, in meters a second (aiming or crouched).
        public float Cap = 99;

        void MoveAlong()
        {
            float dt = Time.deltaTime;
            if (Leaper != null && Leaper(dt)) { path.Clear(); velocity = Carry; moveSpeed = velocity.magnitude; stillFor = 0; return; }
            if (Mover != null && Mover(Driving ? driveInput : Vector3.zero, Run, dt)) { path.Clear(); velocity = MoverCarry; moveSpeed = velocity.magnitude; MoverCarry = Vector3.zero; return; }
            if (Bike != null) { path.Clear(); velocity = Vector3.zero; moveSpeed = 0; if (!Bike.Held) Bike.Ride(Driving ? driveInput : Vector3.zero, Run, dt); return; }
            Vector3 step = Vector3.zero;
            bool stick = Driving && driveInput.sqrMagnitude > 0.0004f;
            if (stick || (Driving && path.Count == 0 && velocity.sqrMagnitude > 0.0004f))
            {
                if (stick && (Sitting || Lying || Current != null)) { CancelAll(); }
                if (stick) path.Clear();
                float push = Mathf.Clamp01(driveInput.magnitude);
                var want = stick ? driveInput.normalized * StickSpeed(push) : Vector3.zero;
                // Speed up quickly, ease to a stop a touch faster; turning sharply sheds a little speed.
                // Quick enough that you stop and turn where your thumb says, and quicker still where a step too far matters.
                float rate = (want.sqrMagnitude > velocity.sqrMagnitude ? 14f : 20f) * (Rooftops.On != null ? 1.4f : 1);
                velocity = Vector3.Lerp(velocity, want, 1 - Mathf.Exp(-dt * rate));
                if (!stick && velocity.magnitude < 0.08f) velocity = Vector3.zero;
                step = Slide(velocity * dt);
                transform.position += step;
                // If a wall ate most of the step, don't keep pushing into it.
                if (dt > 0 && step.sqrMagnitude < (velocity * dt).sqrMagnitude * 0.25f) velocity = step / dt;
                moveSpeed = dt > 0 ? step.magnitude / dt : 0;
                if (stick)
                {
                    float turnRate = Mathf.Lerp(22f, 16f, Mathf.InverseLerp(1f, 4f, velocity.magnitude));
                    Turn(AimYaw ?? Quaternion.LookRotation(driveInput).eulerAngles.y, AimYaw.HasValue ? 16f : turnRate);
                }
            }
            else if (path.Count > 0)
            {
                velocity = Vector3.zero;
                float top = (Run ? 5.2f : 1.7f) * (Swim != null && Swim.Swimming ? 0.5f : 1f);
                var target = path[0];
                var d = target - transform.position; d.y = 0;
                // Ease into a walk and slow down for the last stretch, like a person arriving.
                float left = d.magnitude;
                for (int i = 1; i < path.Count && left < 3; i++) left += Flat(path[i] - path[i - 1]).magnitude;
                float want = Mathf.Min(top, Mathf.Max(0.55f, left * 2.0f));
                pathSpeed = Mathf.MoveTowards(pathSpeed, want, dt * (want > pathSpeed ? 5.5f : 9f));
                float move = pathSpeed * dt;
                if (tapped && InTown(transform.position))
                {
                    // Out in town a tap walks the way the stick does: along walls and fences, never through them.
                    var by = Slide(d.normalized * Mathf.Min(move, d.magnitude)); transform.position += by; step = by;
                    float to = Flat(target - transform.position).magnitude;
                    if (to < tapBest - 0.02f) { tapBest = to; tapStuck = 0; } else tapStuck += dt;
                    if (to < 0.12f) { path.RemoveAt(0); tapBest = float.MaxValue; } else if (tapStuck > 0.6f) { path.Clear(); tapped = false; }
                }
                else
                if (d.magnitude <= move) { transform.position = new Vector3(target.x, Rooftops.On != null || Town.RailAboard ? transform.position.y : 0, target.z); path.RemoveAt(0); step = d; }
                else { transform.position += d.normalized * move; step = d; }
                // Start turning into the next leg just before the corner, so turns are curves.
                var face = d.normalized;
                if (path.Count > 1 && d.magnitude < 0.7f)
                {
                    var next = Flat(path[1] - path[0]).normalized;
                    face = Vector3.Slerp(face, next, 1 - d.magnitude / 0.7f);
                }
                if (face.sqrMagnitude > 0.0001f) Turn(Quaternion.LookRotation(face).eulerAngles.y, 8);
                moveSpeed = pathSpeed;
            }
            else { velocity = Vector3.zero; moveSpeed = 0; pathSpeed = 0; if (AimYaw.HasValue && Current == null) Turn(AimYaw.Value, 14); }
            // Stay in the walk cycle through one-frame pauses (waypoints, wall slides), so the
            // clip doesn't snap back to its first frame and jerk the body sideways.
            if (step.sqrMagnitude > 0.000001f) stillFor = 0; else stillFor += dt;
            bool walking = stillFor < 0.12f && moveSpeed > 0.15f;
            string carry = Current != null && Current.Act.Prop == "plate" ? "walk_carry" : null;
            bool running = moveSpeed > 2.6f;
            bool swimming = Swim != null && Swim.Swimming;
            if (swimming && !Sitting && !Lying)
            {
                // Front crawl when moving, a slow tread when still.
                Look.Play("run", false, true);
                Look.SetRate(walking ? 0.6f : 0.28f);
            }
            else if (!Sitting && !Lying && !InAir)
            {
                if (walking)
                {
                    Look.Play(running ? "run" : carry ?? "walk", false, true);
                    // Match the feet to the ground speed.
                    Look.SetRate(running ? Mathf.Clamp(moveSpeed / 3.6f, 0.8f, 1.65f) : Mathf.Clamp(moveSpeed / 1.7f, 0.65f, 1.25f));
                }
                else if (Look.Current == "walk" || Look.Current == "run" || Look.Current == "walk_carry") Look.Play("idle");
            }
            if (walking && !InAir)
            {
                stepClock += dt * (running ? 3.2f : 1.9f) * Mathf.Clamp(moveSpeed / (running ? 3.6f : 1.7f), 0.6f, 1.25f);
                if (stepClock > 1) { stepClock = 0; if (Swim == null || Swim.Depth < 0.05f) Footstep(); }
            }
        }

        public bool Run;
        /// The bike you're riding. Doing anything else gets you off it first.
        public BeachBike Bike;
        void HopOff() { if (Bike != null) Bike.Dismount(); }
        /// Set by Palm Shores: wading and swimming at Main Beach.
        public SwimFeet Swim;
        /// While a gun is out and locked on, you face the target and strafe instead of turning to walk.
        public float? AimYaw;
        float stillFor = 1;

        void Footstep()
        {
            string surface = home.IsInside(transform.position) ? (home.RoomName(transform.position) == "Bedroom" ? "carpet" : "wood") : (transform.position.z < -7 || Mathf.Abs(transform.position.x - 5.5f) < 0.6f ? "concrete" : "grass");
            if (!home.IsInside(transform.position) && Season.DeepAt(transform.position) > 0.22f && !Town.RoomAt(transform.position, out _, out _) && AirHouse.At(transform.position) == null) surface = "snow";
            var clip = Resources.Load<AudioClip>("PocketPet/Audio/footstep_" + surface + "_00" + Random.Range(0, 5));
            if (clip != null) feet.PlayOneShot(clip, 0.5f);
        }

        // ---------- Props ----------

        void Hold(string what)
        {
            RemoveProp();
            prop = MakeProp(Look.Hand, what);
        }

        /// Builds a small prop in a hand: a plate, mug, phone, cup of lemonade, wrench...
        public static GameObject MakeProp(Transform hand, string what)
        {
            var prop = new GameObject("Prop " + what);
            var t = prop.transform;
            t.SetParent(hand, false);
            // The hand bone is scaled with the model, so undo that to keep props in meters.
            var ls = hand.lossyScale;
            t.localScale = new Vector3(1 / Mathf.Max(ls.x, 1e-3f), 1 / Mathf.Max(ls.y, 1e-3f), 1 / Mathf.Max(ls.z, 1e-3f));
            t.localPosition = Vector3.zero;
            var inner = new GameObject("Shape").transform;
            inner.SetParent(t, false);
            inner.localPosition = new Vector3(0, 0.06f, 0.02f);
            switch (what)
            {
                case "plate":
                case "pizza":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.26f, 0.01f, 0.26f), Shapes.Mat(Color.white, 0.7f), "Plate");
                    Shapes.Ball(inner, new Vector3(0, 0.03f, 0), 0.12f, Shapes.Mat(Shapes.Hex(what == "pizza" ? "#E8A24A" : "#D9884A"), 0.3f), "Food");
                    Shapes.Ball(inner, new Vector3(0.05f, 0.04f, 0.03f), 0.07f, Shapes.Mat(Shapes.Hex("#6BAF5B"), 0.3f), "Greens");
                    break;
                case "mug":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.08f, 0.05f, 0.08f), Shapes.Mat(Shapes.Hex("#E9E1D3"), 0.6f), "Mug");
                    break;
                case "beer": BarGlass.Bottle(inner); break;
                case "pint": BarGlass.Pint(inner); break;
                case "whiskey": BarGlass.Tumbler(inner); break;
                case "martini": BarGlass.Martini(inner); break;
                case "phone":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.07f, 0.14f, 0.012f), Shapes.Mat(Shapes.Hex("#1E1E24"), 0.8f), "Phone", false, 0.01f);
                    break;
                case "book":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.16f, 0.22f, 0.04f), Shapes.Mat(Shapes.Hex("#A33A3A"), 0.3f), "Book", false, 0.005f);
                    break;
                case "brush":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.02f, 0.18f, 0.02f), Shapes.Mat(Shapes.Hex("#4FB3E8"), 0.5f), "Brush", false, 0.005f);
                    break;
                case "pan":
                    Shapes.Cylinder(inner, new Vector3(0, 0, 0.15f), new Vector3(0.24f, 0.02f, 0.24f), Shapes.Mat(Shapes.Hex("#2C2C30"), 0.6f), "Pan");
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.03f, 0.02f, 0.18f), Shapes.Mat(Shapes.Hex("#2C2C30"), 0.6f), "Handle", false, 0.005f);
                    break;
                case "apple":
                    Shapes.Ball(inner, Vector3.zero, 0.08f, Shapes.Mat(Shapes.Hex("#D8352A"), 0.6f), "Apple");
                    break;
                case "ball":
                    Shapes.Ball(inner, Vector3.zero, 0.09f, Shapes.Mat(Shapes.Hex("#C8E04A"), 0.2f), "Ball");
                    break;
                case "cup":
                    Shapes.Cylinder(inner, Vector3.zero, new Vector3(0.075f, 0.065f, 0.075f), Shapes.Mat(Shapes.Hex("#FFF4C2"), 0.5f), "Cup");
                    Shapes.Cylinder(inner, new Vector3(0, 0.06f, 0), new Vector3(0.068f, 0.004f, 0.068f), Shapes.Mat(Shapes.Hex("#F7D84A"), 0.8f), "Lemonade");
                    Shapes.Cylinder(inner, new Vector3(0.015f, 0.1f, 0), new Vector3(0.008f, 0.06f, 0.008f), Shapes.Mat(Shapes.Hex("#E0453A"), 0.4f), "Straw");
                    break;
                case "wrench":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.025f, 0.2f, 0.012f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.8f), "Wrench", false, 0.005f);
                    Shapes.RoundedBox(inner, new Vector3(0, 0.1f, 0), new Vector3(0.05f, 0.03f, 0.014f), Shapes.Mat(Shapes.Hex("#9AA3B2"), 0.8f), "Jaw", false, 0.005f);
                    break;
                case "leash":
                    Shapes.RoundedBox(inner, Vector3.zero, new Vector3(0.04f, 0.1f, 0.03f), Shapes.Mat(Shapes.Hex("#E0453A"), 0.4f), "Handle", false, 0.01f);
                    break;
            }
            return prop;
        }

        GameObject blanket;
        public void RemoveProp() { if (prop != null) Destroy(prop); prop = null; if (blanket != null) Destroy(blanket); blanket = null; }

        public void Cheer() { if (!Sitting && !Lying && Current == null) Look.Play("victory", true); }

        void Update()
        {
            if (Current == null && Look.Current == "victory" && !Moving && Look.Body != null) { }
        }
    }
}
