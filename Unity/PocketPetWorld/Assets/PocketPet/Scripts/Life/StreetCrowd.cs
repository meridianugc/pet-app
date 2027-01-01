using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Everybody out on the sidewalks. The sixty locals walk their own day whether you see them or not (far away
    /// they're only a spot on the map moving along); around you, strangers fill the streets the way the hour would:
    /// packed at eight and five, nearly empty at two in the morning. They come out of real doors, wait for the
    /// lights, stop to tie a shoe or take a call, sit on benches, walk in pairs, and go in somewhere again.
    public partial class StreetCrowd : MonoBehaviour
    {
        public enum Doing { Inside, Walk, Wait, Stop, Sit }
        public enum Sort { Local, Commuter, Shopper, Jogger, Couple, Friend, Parent, DogWalker }
        internal enum Why { None, Look, Tie, Browse, Post, Watch, Text, Talk, Hello, Film, Stare, Wave, Shout, Pet, Cheer, Phone }

        public class Passer
        {
            public Vector3 P; public float Yaw, Pace = 1.35f;
            public Doing Now; public Sort Sort;
            public readonly List<WalkNet.Leg> Way = new List<WalkNet.Leg>(); public int At;
            public WalkNet.Place Goal, Here;
            public int Edge = -1; public float Along;      // the sidewalk they're on, for finding a way from here
            public Local Who;
            internal Frame Body; internal Why Reason;
            internal float Timer, Next, HandsOff, Side, Aside, Look; internal bool Asked, OnRoad, Bag, Held, Gone, Shaken; internal Vector3 Gaze; internal int Seat = -1;
            internal Passer Lead; internal readonly List<Passer> With = new List<Passer>(); internal float Beside;
            internal GameObject Pram; internal Pup Dog;
            internal Transform Eye; internal float EyeFor, EyeUp, Rush, FleeFor, FleeLate; internal Vector3 Flee; internal Moment In;
            public bool Bagged => Bag && Body != null && Body.Bag != null && Body.Bag.activeSelf;
        }

        /// A body people take turns in.
        internal class Frame
        {
            public Avatar A; public Gesture Hands; public GunPose Pose; public Passer P; public Local As; public bool Out;
            public GameObject Bag; public Transform Fist; public bool Satchel;
            public string Clip; public bool Duty;
        }

        /// Set by Life: the day, the minute, how hard it's raining, and whether the streets should be empty (you're somewhere else).
        public static System.Func<(int day, float minute, float rain, bool away)> Clock;
        /// A new body joined the crowd.
        public static System.Action<Avatar> Joined;
        /// Somebody else is in this body now.
        public static System.Action<Avatar> Changed;

        static readonly Dictionary<Avatar, Frame> byBody = new Dictionary<Avatar, Frame>();
        /// The local in this body right now, or null.
        public static Local WhoIs(Avatar a) => byBody.TryGetValue(a, out var f) && f.P != null ? f.P.Who : null;
        /// The beat cop nearest to p who is out on the street within `reach`, and which one it is.
        public static Avatar CopNear(Vector3 p, float reach, out Local who)
        {
            Avatar best = null; who = null; float near = reach * reach;
            foreach (var kv in byBody) { var l = kv.Value.P?.Who; if (l == null || !l.Cop || kv.Key == null || kv.Key.Limp || !kv.Key.isActiveAndEnabled) continue; float d = (kv.Key.transform.position - p).sqrMagnitude; if (d < near) { near = d; best = kv.Key; who = l; } }
            return best;
        }
        public static Passer PasserOf(Avatar a) => byBody.TryGetValue(a, out var f) ? f.P : null;

        Town town; WalkNet net; Traffic traffic; bool gone;
        readonly List<Frame> frames = new List<Frame>();
        readonly List<Passer> strangers = new List<Passer>(), locals = new List<Passer>();
        readonly Queue<Passer> asking = new Queue<Passer>();
        /// People on the road right now, for the cars.
        public readonly List<Vector3> OnRoad = new List<Vector3>();
        public IEnumerable<Avatar> People { get { foreach (var f in frames) if (f.A != null) yield return f.A; } }
        public int Strangers => strangers.Count;
        public int Bodies { get { int n = 0; foreach (var f in frames) if (f.Out) n++; return n; } }
        public int Made => frames.Count;
        public bool MovedIn { get; private set; }

        static bool Older => PerfLog.OlderPhone;
        int MostStrangers => Older ? 26 : 38;
        const int MostLocalBodies = 14;
        const float Seen = 108, Lost = 124;

        Vector3 eye, eyeWas = new Vector3(1e6f, 0, 0); Camera cam;
        int day, tick, localAt; float minute = -1, rain; bool jumped;
        float spawnWait, makeWait, lookWait; System.Collections.IEnumerator moving;
        readonly List<WalkNet.Place> near = new List<WalkNet.Place>(); readonly List<int> nearEdges = new List<int>(); float nearLen;

        public static StreetCrowd Build(Traffic traffic, Town town)
        {
            var c = traffic.gameObject.AddComponent<StreetCrowd>(); c.town = town; c.traffic = traffic; byBody.Clear(); return c;
        }

        void OnDestroy() => byBody.Clear();

        /// Everybody a full street needs, made while the game loads: made on the street, each one is a hitch.
        public void MakeReady() { while (frames.Count < MostStrangers + 3) if (NewFrame(null) == null) return; }
        /// The longest any one body took to make or change since the game started, for the test tour.
        public double Worst { get; private set; }

        // ---------- The hour ----------

        static readonly float[] Weekday = { 0.10f, 0.07f, 0.05f, 0.05f, 0.08f, 0.18f, 0.40f, 0.78f, 1.00f, 0.80f, 0.66f, 0.72f, 0.92f, 0.84f, 0.68f, 0.72f, 0.86f, 1.00f, 0.92f, 0.76f, 0.62f, 0.48f, 0.32f, 0.18f };
        static readonly float[] Weekend = { 0.24f, 0.18f, 0.10f, 0.05f, 0.05f, 0.08f, 0.16f, 0.28f, 0.42f, 0.60f, 0.78f, 0.90f, 0.95f, 0.95f, 0.95f, 0.92f, 0.86f, 0.82f, 0.84f, 0.84f, 0.76f, 0.64f, 0.50f, 0.36f };

        /// How busy the sidewalks are, 0 to 1.
        public static float Busy(int day, float minute, float rain)
        {
            var t = Careers.IsWorkday(day) ? Weekday : Weekend; float h = Mathf.Repeat(minute / 60, 24); int i = (int)h;
            return Mathf.Lerp(t[i], t[(i + 1) % 24], h - i) * (1 - 0.45f * Mathf.Clamp01(rain * 1.5f));
        }

        int Wanted()
        {
            if (near.Count == 0) return 0;
            float room = Mathf.Min(nearLen / 26, near.Count * 1.6f + 3);       // a lane with six houses doesn't get a crowd
            return Mathf.RoundToInt(Mathf.Min(MostStrangers, room) * Busy(day, minute, rain));
        }

        // ---------- Every frame ----------

        void Update()
        {
            using var part = FrameParts.In("sidewalk people");
            float dt = Time.deltaTime; net = town.Net;
            if (dt <= 0 || traffic.Paused || net == null || !net.Ready || Clock == null) return;
            if (!MovedIn) { moving ??= Locals.MoveIn(net); if (moving.MoveNext()) return; Settle(); }
            if (cam == null) cam = Camera.main; if (cam == null) return;
            eye = cam.transform.position; tick++;
            var (d, m, wet, away) = Clock();
            away |= eye.y > 170 || eye.y < -2.5f || !town.World.Contains(new Vector2(eye.x, eye.z));
            gone = away; bool clockJump = d != day || Mathf.Abs(m - minute) > 6; day = d; minute = m; rain = wet;
            jumped = (eye - eyeWas).sqrMagnitude > 45 * 45; eyeWas = eye;
            if (clockJump) Rewind();
            if (jumped || (lookWait -= Time.unscaledDeltaTime) <= 0) { lookWait = 1.3f; LookAround(); }

            LocalsFar(dt);
            if (away) { OnRoad.Clear(); for (int i = strangers.Count - 1; i >= 0; i--) Leave(strangers[i]); foreach (var p in locals) if (p.Body != null) Undress(p); return; }
            if (jumped) for (int i = strangers.Count - 1; i >= 0; i--) if (Flat(strangers[i].P - eye) > Seen) Leave(strangers[i]);
            Fill();
            OneWay();
            OnRoad.Clear(); Elbows(dt);
            Notice(dt);
            for (int i = strangers.Count - 1; i >= 0; i--) Step(strangers[i], dt);
            foreach (var p in locals) if (p.Body != null) Step(p, dt);
            strangers.RemoveAll(p => p.Gone);
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }

        readonly List<Passer> about = new List<Passer>();

        /// Nobody stands inside anybody else: people who end up too close step apart, each to their own right.
        void Elbows(float dt)
        {
            about.Clear();
            foreach (var f in frames) { var p = f.P; if (p != null && f.Out && !p.Shaken && p.In == null && p.FleeFor <= 0 && p.Now != Doing.Sit && p.Now != Doing.Inside && !Lent(f)) about.Add(p); }
            for (int i = 0; i < about.Count; i++)
                for (int j = i + 1; j < about.Count; j++)
                {
                    Passer a = about[i], b = about[j]; var d = b.P - a.P; if (Mathf.Abs(d.x) > 1.7f || Mathf.Abs(d.z) > 1.7f || Mathf.Abs(d.y) > 1) continue; d.y = 0;
                    bool party = a.Lead == b || b.Lead == a || a.Lead != null && a.Lead == b.Lead;
                    float room = party ? 0.46f : a.Pram != null || b.Pram != null ? 0.95f : 0.62f, far = d.magnitude; if (far >= room) continue;
                    var apart = far > 0.03f ? d / far : Quaternion.Euler(0, i * 73, 0) * Vector3.forward;
                    float push = Mathf.Min((room - far) / 2 + 0.004f, 0.9f * dt);
                    Nudge(a, -apart, push); Nudge(b, apart, push);
                }
        }

        void Nudge(Passer p, Vector3 way, float far)
        {
            // Walking straight at each other they'd only stop dead: go round.
            var right = Quaternion.Euler(0, p.Yaw, 0) * Vector3.right; var to = p.P + (p.Now == Doing.Walk ? (way + right * 0.8f).normalized : way) * far;
            if (town.FreeStep(to)) p.P = new Vector3(to.x, p.P.y, to.z);
        }

        /// Which side of the line to walk on so a lamp post or a tree isn't in the way.
        float Round(Passer p, Vector3 from, Vector3 way, Vector3 right, float side)
        {
            var on = from + way * Vector3.Dot(p.P - from, way); on.y = 0;
            bool Free(float s) { for (float a = -0.3f; a < 1.8f; a += 0.45f) if (!town.FreeStep(on + way * a + right * s)) return false; return true; }
            if (Free(side)) return side;
            foreach (float s in Sides) if (Free(s)) return s;
            return side;
        }
        static readonly float[] Sides = { 0.5f, -0.3f, 0.7f, -0.55f, -0.8f, 0.95f };

        void Settle()
        {
            MovedIn = true; moving = null;
            foreach (var l in Locals.All)
            {
                var p = new Passer { Who = l, Sort = Sort.Local, Pace = l.Trait == Local.Habit.EarlyBird ? 1.5f : l.Trait == Local.Habit.Homebody ? 1.2f : 1.36f, Now = Doing.Inside, Here = l.Home, Next = 40 + l.Index };
                l.Walk = p; locals.Add(p); PutIn(p, l.Home);
            }
            minute = -1;
        }

        /// There already, without the walk.
        void PutIn(Passer p, WalkNet.Place at) { Stand(p); p.Here = null; p.Goal = at; p.Now = Doing.Walk; GoIn(p); }

        /// The clock was moved (you slept, or skipped ahead): everybody you can't see is where they'd be by now.
        void Rewind()
        {
            foreach (var p in locals)
            {
                if (p.Body != null && InView(p.P, 60)) continue;
                var at = p.Who.Plan(day, minute, rain > 0.12f);
                if (p.Body != null) Undress(p);
                PutIn(p, at);
            }
        }

        void LookAround()
        {
            near.Clear(); nearLen = 0; net.Near(eye, 95, nearEdges);
            for (int i = nearEdges.Count - 1; i >= 0; i--) { var e = net.Edges[nearEdges[i]]; if (e.Bad || e.Crossing) nearEdges.RemoveAt(i); else nearLen += e.Len; }
            foreach (var p in net.Places) if (p.Ok && (p.Door - eye).sqrMagnitude < 150 * 150) near.Add(p);
        }

        bool InView(Vector3 p, float far)
        {
            if (Flat(p - eye) > far) return false;
            var v = cam.WorldToViewportPoint(p + Vector3.up); return v.z > 0 && v.x > -0.12f && v.x < 1.12f && v.y > -0.3f && v.y < 1.3f;
        }

        // ---------- Locals you can't see ----------

        void LocalsFar(float dt)
        {
            if (locals.Count == 0) return;
            // Each one gets looked at about once a second.
            int n = Mathf.Max(1, Mathf.CeilToInt(locals.Count * Mathf.Min(dt, 0.2f)));
            for (; n > 0; n--)
            {
                var p = locals[localAt = (localAt + 1) % locals.Count]; float late = Time.time - p.Look; p.Look = Time.time; if (late > 3) late = 1;
                Decide(p);
                if (p.Body == null)
                {
                    if (p.Now == Doing.Stop) { p.Now = Doing.Sit; p.Seat = -1; if (p.Here == null) Loiter(p); }
                    if (p.Now == Doing.Walk || p.Now == Doing.Wait) FarWalk(p, late * p.Pace);
                    if (p.Now != Doing.Inside && Flat(p.P - eye) < Seen && LocalBodies() < MostLocalBodies && makeWait <= 0 && !gone) { makeWait = 0.12f; Dress(p); }
                }
                else if (Flat(p.P - eye) > Lost) Undress(p);
            }
        }

        int LocalBodies() { int n = 0; foreach (var p in locals) if (p.Body != null) n++; return n; }

        /// Time to be somewhere else?
        void Decide(Passer p)
        {
            if (p.Asked || p.Now == Doing.Walk || p.Now == Doing.Wait || p.Now == Doing.Stop) return;
            var want = p.Who.Plan(day, minute, rain > 0.12f);
            if (want == p.Here || want == p.Goal) return;
            p.Goal = want; p.Asked = true; asking.Enqueue(p);
        }

        void FarWalk(Passer p, float far)
        {
            p.Now = Doing.Walk;
            while (far > 0 && p.At < p.Way.Count)
            {
                var to = p.Way[p.At].P; float d = (to - p.P).magnitude;
                if (d > far) { var f = to - p.P; f.y = 0; if (f.sqrMagnitude > 0.01f) p.Yaw = Quaternion.LookRotation(f).eulerAngles.y; p.P = Vector3.MoveTowards(p.P, to, far); return; }
                p.P = to; far -= d; Passed(p);
            }
            if (p.At >= p.Way.Count) GoIn(p);
        }

        // ---------- Finding the way: one person a frame ----------

        readonly List<WalkNet.Leg> route = new List<WalkNet.Leg>();

        void OneWay()
        {
            if (asking.Count == 0) return;
            var p = asking.Dequeue(); p.Asked = false; if (p.Gone || p.Goal == null) return;
            if (p.Edge < 0) p.Edge = net.Nearest(p.P, 40, out p.Along);
            if (!net.Route(p.Edge, p.Along, p.Goal.Edge, p.Goal.At, route)) { if (p.Who != null) { if (p.Body == null) PutIn(p, p.Goal); else p.Goal = null; } else p.Goal = null; return; }
            p.Way.Clear(); p.At = 0;
            if (p.Here != null && p.Now != Doing.Walk)
            {
                // Out of the door and down the steps first, or up off the bench.
                if (p.Here.Top != null) p.Way.Add(new WalkNet.Leg { P = p.Here.Top.Value, Via = -1 });
                if (p.Here.Step != null) p.Way.Add(new WalkNet.Leg { P = p.Here.Step.Value, Via = -1 });
                p.Way.Add(new WalkNet.Leg { P = p.Here.Walk, Via = -1 });
                if (p.Now == Doing.Inside) { p.P = p.Here.Door; p.Yaw = Quaternion.LookRotation(-p.Here.Into).eulerAngles.y; }
            }
            p.Way.AddRange(route);
            if (p.Goal.K == WalkNet.Kind.Bench || p.Goal.K == WalkNet.Kind.Stop) p.Way.Add(new WalkNet.Leg { P = p.Goal.Door + p.Goal.Into * (p.Goal.K == WalkNet.Kind.Bench ? 0.62f : 0.4f), Via = -1 });
            else
            {
                if (p.Goal.Step != null) p.Way.Add(new WalkNet.Leg { P = p.Goal.Step.Value, Via = -1 });
                if (p.Goal.Top != null) p.Way.Add(new WalkNet.Leg { P = p.Goal.Top.Value, Via = -1 });
                p.Way.Add(new WalkNet.Leg { P = p.Goal.Door, Via = -1 });
            }
            Stand(p); p.Here = null; p.Now = Doing.Walk;
        }

        void Passed(Passer p)
        {
            int via = p.Way[p.At].Via;
            if (via >= 0) { p.Edge = via; var e = net.Edges[via]; if (e.Crossing) p.OnRoad = false; p.Along = (net.Corners[e.A].P - p.P).sqrMagnitude < (net.Corners[e.B].P - p.P).sqrMagnitude ? 0 : 1; }
            p.At++;
        }

        // ---------- Bodies ----------

        static readonly string[] Models = { "Casual2_Female", "Casual_Male", "Casual3_Female", "Suit_Male", "Casual2_Male", "OldClassy_Female", "Suit_Female", "Casual_Bald", "Casual3_Male", "Worker_Female" };

        Frame NewFrame(Local l)
        {
            long began = Launch.Now; try { return NewBody(l); } finally { Took(began); }
        }

        void Took(long began) { double ms = (Launch.Now - began) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; if (MovedIn && ms > Worst) Worst = ms; }

        Frame NewBody(Local l)
        {
            int i = frames.Count; string model = Models[i % Models.Length];
            var a = l != null ? Avatar.Spawn(transform, l.Model, l.Skin, l.Hair, l.Top, l.Bottom, l.Name) : Avatar.Spawn(transform, model, (i * 5 + 1) % 6, (i * 3) % 8, (i * 7 + 2) % 12, (i * 3 + 1) % 8, "Passer-by");
            if (a == null) return null; a.Ease = 0.22f + i * 7 % 10 * 0.014f;
            var f = new Frame { A = a, As = l, Hands = a.gameObject.AddComponent<Gesture>(), Pose = GunPose.On(a) };
            a.gameObject.SetActive(false); frames.Add(f); byBody[a] = f; Joined?.Invoke(a);
            return f;
        }

        /// Put away by somebody else (hurt, or cleared off the street for a shot): theirs until they hand it back.
        static bool Lent(Frame f) => f.Out && !f.A.gameObject.activeSelf;

        Frame Spare()
        {
            foreach (var f in frames) if (f.A != null && f.P == null && f.As == null && !f.A.Limp) return f;
            return null;
        }

        void Dress(Passer p)
        {
            Frame f = null, any = null; int mine = 0;
            foreach (var x in frames) if (x.A != null && x.As != null) { mine++; if (x.P != null || x.A.Limp) continue; if (x.As == p.Who) { f = x; break; } any = x; }
            if (f == null && mine >= MostLocalBodies) f = any;
            if (f == null) { if (mine >= MostLocalBodies) return; f = NewFrame(p.Who); if (f == null) return; }
            var l = p.Who; bool duty = l.OnRounds(day, minute);
            if (f.As != l || f.Duty != duty)
            {
                long began = Launch.Now;
                f.As = l; f.Duty = duty; if (f.A.TryGetComponent<Umbrella>(out var u)) { Destroy(u); var shade = f.A.transform.Find("Umbrella"); if (shade != null) Destroy(shade.gameObject); }
                if (f.Bag != null) Destroy(f.Bag); f.Bag = null; f.Satchel = false;
                ArmyKit.Clear(f.A); Uniform(f, l, duty); f.A.name = l.Name; f.Hands.Restart(); f.Fist = null; Took(began);
            }
            Wear(p, f);
        }

        /// Their own clothes, or the ones that come with the job.
        void Uniform(Frame f, Local l, bool duty)
        {
            if (!duty) { f.A.Rebuild(l.Model, l.Skin, l.Hair, l.Top, l.Bottom); return; }
            bool her = l.Female; f.A.Rebuild(her ? "Casual3_Female" : "Casual3_Male", l.Skin, l.Hair, l.Cop ? 102 : 109, 102);
            if (l.Cop) ArmyKit.Hat(f.A, ArmyKit.Police); else { f.Fist = null; f.Bag = StreetThings.Satchel(f.A.transform); f.Satchel = true; }
        }

        void Wear(Passer p, Frame f)
        {
            p.Body = f; f.P = p; f.Out = true; f.Clip = null; p.Held = false;
            f.A.gameObject.SetActive(p.Now != Doing.Inside); f.Hands.Clear(); f.Pose.Crouch = 0;
            f.A.transform.SetPositionAndRotation(p.P, Quaternion.Euler(0, p.Yaw, 0));
            if (p.Now == Doing.Sit && p.Here != null) SitDown(p);
            if (p.Now == Doing.Inside) f.Out = false;       // nobody's out yet: don't take it for lent
            if (f.Satchel) f.Bag.SetActive(true);
            Changed?.Invoke(f.A);
        }

        void Undress(Passer p)
        {
            var f = p.Body; if (f == null || Lent(f)) return;
            p.Body = null; f.P = null; f.Out = false; p.OnRoad = false;
            f.Hands.Clear(); f.Pose.Crouch = 0; f.A.LookAt = null; p.Eye = null; p.EyeFor = p.FleeFor = 0; f.A.gameObject.SetActive(false);
            if (f.Bag != null) f.Bag.SetActive(false);
            if (p.Pram != null) { Destroy(p.Pram); p.Pram = null; }
            if (p.Dog != null) { Destroy(p.Dog.gameObject); p.Dog = null; }
        }

        void Leave(Passer p)
        {
            if (p.Gone) return;
            if (p.Body != null && Lent(p.Body)) return;
            p.In?.Lost(p);
            foreach (var w in p.With.ToArray()) { w.Lead = null; Leave(w); }
            Stand(p); Undress(p); if (p.Body == null) { p.Gone = true; if (p.Lead != null) p.Lead.With.Remove(p); }
        }

        // ---------- Filling the street ----------

        void Fill()
        {
            float dt = Time.unscaledDeltaTime; spawnWait -= dt; makeWait -= dt;
            strangers.RemoveAll(p => p.Gone);
            int want = Wanted();
            // Bodies are made one at a time, a few a second, and then kept.
            int spare = 0; foreach (var f in frames) if (f.P == null && f.As == null) spare++;
            if (strangers.Count < want && spare < 3 && frames.Count < MostStrangers + MostLocalBodies + 4 && makeWait <= 0) { makeWait = 0.22f; NewFrame(null); }
            if (strangers.Count >= want) return;
            if (!jumped && spawnWait > 0) return;
            spawnWait = 0.35f;
            // You just got here: the street is already full. Otherwise one at a time.
            for (int n = jumped ? want - strangers.Count : 1; n > 0; n--) if (!Arrive()) break;
        }

        /// Somebody new: out of a door, or round a corner you aren't looking at.
        bool Arrive()
        {
            var f = Spare(); if (f == null || near.Count == 0 || nearEdges.Count == 0) return false;
            var p = new Passer { Pace = Random.Range(1.2f, 1.55f), Next = Random.Range(5f, 30f) };
            bool night = minute < 6 * 60 || minute > 21 * 60, rush = Careers.IsWorkday(day) && (minute > 7 * 60 && minute < 9.5f * 60 || minute > 16.5f * 60 && minute < 18.5f * 60);
            float roll = Random.value;
            p.Sort = rush && roll < 0.55f || f.A.Model.StartsWith("Suit") ? Sort.Commuter : roll < 0.64f ? Sort.Shopper : Sort.Couple;
            if (p.Sort == Sort.Couple) { float r2 = Random.value; p.Sort = r2 < 0.34f ? Sort.Couple : r2 < 0.64f ? Sort.Friend : r2 < 0.78f && rain < 0.1f ? Sort.Jogger : r2 < 0.90f && !night ? Sort.Parent : rain < 0.2f ? Sort.DogWalker : Sort.Shopper; }
            // A street with this many people on it has a pram, a dog and somebody running for their health.
            if (!night && !rush && rain < 0.1f && strangers.Count > 11 && Random.value < 0.35f) p.Sort = !strangers.Exists(s => s.Pram != null) ? Sort.Parent : !strangers.Exists(s => s.Dog != null) ? Sort.DogWalker : !strangers.Exists(s => s.Sort == Sort.Jogger) ? Sort.Jogger : p.Sort;
            if (p.Sort == Sort.Parent && strangers.Exists(s => s.Pram != null) || p.Sort == Sort.DogWalker && strangers.Exists(s => s.Dog != null)) p.Sort = Sort.Shopper;
            if (p.Sort == Sort.Commuter) p.Pace = Random.Range(1.45f, 1.7f);
            if (p.Sort == Sort.Jogger) p.Pace = Random.Range(2.6f, 3.0f);
            if (p.Sort == Sort.Couple || p.Sort == Sort.Parent) p.Pace = Random.Range(1.05f, 1.2f);

            bool placed = false;
            bool athletic = p.Sort == Sort.Jogger || p.Sort == Sort.DogWalker || p.Sort == Sort.Parent; if (!jumped && Random.value < 0.6f)
                for (int k = 0; k < 6 && !placed; k++)
                {
                    var door = near[Random.Range(0, near.Count)]; float d = Flat(door.Door - eye);
                    if (d < 9 || d > (athletic ? 55 : 100) || door.K == WalkNet.Kind.Bench || door.K == WalkNet.Kind.Stop || athletic && door.K != WalkNet.Kind.Home) continue;
                    if (night && door.K != WalkNet.Kind.Home && door.K != WalkNet.Kind.Food) continue;
                    p.Now = Doing.Inside; p.Here = door; p.Edge = door.Edge; p.Along = door.At; p.P = door.Door; placed = true;
                    p.Bag = door.K == WalkNet.Kind.Shop && Random.value < 0.6f;
                }
            for (int k = 0; k < 14 && !placed; k++)
            {
                int e = nearEdges[Random.Range(0, nearEdges.Count)]; float t = Random.value; var q = net.On(e, t); float d = Flat(q - eye);
                if (d > Seen - 6 || d < (jumped ? 7 : 24) || !jumped && InView(q, 85)) continue;
                bool crowded = false; foreach (var s in strangers) if ((s.P - q).sqrMagnitude < 9) { crowded = true; break; }
                if (crowded) continue;
                var edge = net.Edges[e]; bool back = Random.value < 0.5f; int end = back ? edge.A : edge.B;
                p.Now = Doing.Walk; p.Edge = e; p.Along = t; p.P = q; p.Way.Add(new WalkNet.Leg { P = net.Corners[end].P, Via = e }); placed = true;
                var f2 = net.Corners[end].P - q; f2.y = 0; if (f2.sqrMagnitude > 0.01f) p.Yaw = Quaternion.LookRotation(f2).eulerAngles.y;
            }
            if (!placed) return false;
            strangers.Add(p); Wear(p, f); Somewhere(p);
            if (p.Sort == Sort.Couple || p.Sort == Sort.Friend || p.Sort == Sort.Jogger && Random.value < 0.5f)
            {
                int more = p.Sort == Sort.Friend && Random.value < 0.35f ? 2 : 1;
                for (int k = 0; k < more; k++)
                {
                    var g = Spare(); if (g == null) break;
                    var w = new Passer { Sort = p.Sort, Pace = p.Pace, Lead = p, Now = p.Now, Here = p.Here, P = p.P - Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward * (0.7f * (k + 1)), Yaw = p.Yaw, Beside = k == 0 ? (Random.value < 0.5f ? -1 : 1) : 0, Next = 1e9f };
                    p.With.Add(w); strangers.Add(w); Wear(w, g);
                }
                if (p.With.Count == 0 && p.Sort != Sort.Jogger) p.Sort = Sort.Shopper;
            }
            if (p.Sort == Sort.Parent) { p.Pram = StreetThings.Pram(transform); p.Pram.SetActive(p.Now == Doing.Walk); }
            if (p.Sort == Sort.DogWalker) { int b = Random.Range(0, 5); p.Dog = Pup.Spawn(transform, b % 2 == 0 ? "ShibaInu" : "Husky", "stranger's dog", Shapes.Hex(new[] { "#FFFFFF", "#9A9AA6", "#D98A5A", "#FFFFFF", "#F2E2C4" }[b]), p.P - Vector3.right, b % 2 == 0 ? 0.95f : 1.1f); p.Dog.Owner = f.A.transform; }
            return true;
        }

        /// Picks somewhere to go.
        void Somewhere(Passer p)
        {
            if (p.Asked || p.Lead != null) return;
            WalkNet.Place best = null; float top = -1; bool night = minute < 6 * 60 || minute > 21 * 60, wet = rain > 0.12f;
            bool home = p.Sort == Sort.Commuter && minute > 15 * 60;
            for (int k = 0; k < 7; k++)
            {
                var c = near.Count > 0 ? near[Random.Range(0, near.Count)] : null; if (c == null || c == p.Here) continue;
                float d = Flat(c.Door - p.P); if (d < 22) continue;
                bool sit = c.K == WalkNet.Kind.Bench, bus = c.K == WalkNet.Kind.Stop;
                if ((sit || bus) && (c.Taken >= (bus ? 3 : 2) || wet && sit || p.Sort == Sort.Jogger || p.Sort == Sort.DogWalker || p.Sort == Sort.Parent || p.With.Count > 1 || night)) continue;
                float score = Random.value + Mathf.Min(d, 140) / 200;
                switch (c.K)
                {
                    case WalkNet.Kind.Home: score += p.Sort == Sort.Jogger || home || night ? 0.7f : 0; break;
                    case WalkNet.Kind.Office: score += p.Sort == Sort.Commuter && !home ? 0.8f : night ? -1 : -0.2f; break;
                    case WalkNet.Kind.Food: score += night ? 0.5f : 0.3f; break;
                    case WalkNet.Kind.Shop: score += night ? -0.8f : p.Sort == Sort.Shopper ? 0.7f : 0.2f; break;
                    default: score += p.Sort == Sort.Commuter ? -0.1f : 0.25f; break;
                }
                if (score > top) { top = score; best = c; }
            }
            if (best == null) return;
            p.Goal = best; p.Asked = true; asking.Enqueue(p);
        }

        // ---------- One person, one frame ----------

        void Clip(Passer p, string clip) { var f = p.Body; if (f.Clip == clip && f.A.Current == clip) return; f.Clip = clip; f.A.Play(clip, false, true); }

        void Face(Passer p, Vector3 way, float dt, float speed = 300)
        {
            way.y = 0; if (way.sqrMagnitude < 1e-4f) return;
            p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Quaternion.LookRotation(way).eulerAngles.y, speed * dt);
        }

        void Step(Passer p, float dt)
        {
            var f = p.Body; if (f == null || p.Gone) return;
            if (f.A == null) { p.Body = null; p.Gone = p.Who == null; return; }
            if (p.Now != Doing.Inside && Lent(f)) return;
            if (f.A.Limp || Scared.On(f.A)) { p.Shaken = true; p.P = f.A.transform.position; p.Yaw = f.A.transform.eulerAngles.y; f.Clip = null; if (p.Pram != null) p.Pram.SetActive(true); return; }
            if (p.Shaken) { p.Shaken = false; p.FleeFor = p.FleeLate = 0; p.P = f.A.transform.position; f.Clip = null; if (p.Now == Doing.Sit && p.Here != null) SitDown(p); else if (p.Now == Doing.Stop) p.Timer = 0; }
            float far = Flat(p.P - eye);
            if (p.Who == null && (far > Lost || far > (minute < 5 * 60 ? 30 : 60) && p.Lead == null && p.In == null && strangers.Count > Wanted() + 3 && !InView(p.P, 200))) { Leave(p); return; }

            // You walked up to talk: stop, turn round, wait.
            if (p.Now != Doing.Inside && Traffic.Hold != null && Traffic.Hold(f.A))
            {
                if (!p.Held) { p.Held = true; f.Hands.Clear(); if (p.Now != Doing.Sit) Clip(p, "idle"); }
                if (p.Now != Doing.Sit && Traffic.Watcher != null) Face(p, Traffic.Watcher.position - p.P, dt, 260);
                Put(p, dt); return;
            }
            if (p.Held) { p.Held = false; if (p.Now == Doing.Stop) p.Timer = 0.5f; }
            if (p.FleeFor > 0) { Leap(p, dt); Put(p, dt); return; }
            if (p.In != null && p.In.Drives(p)) { p.In.Move(p, dt); if (!p.Gone && p.Body != null) Put(p, dt); return; }
            if (p.Lead != null) { Along(p, dt); Put(p, dt); return; }

            switch (p.Now)
            {
                case Doing.Inside:
                    if (p.Who == null && (p.Timer -= dt) < 0 && !p.Asked && p.Goal == null) Somewhere(p);
                    if (p.Who == null && (p.Timer < -25 || p.Lead == null && strangers.Count > Wanted() + 3)) Leave(p);
                    return;
                case Doing.Walk: Walk(p, dt); break;
                case Doing.Wait:
                    Clip(p, "idle"); p.Timer += dt;
                    if (p.At >= p.Way.Count) { p.Now = Doing.Walk; break; }
                    var over = p.Way[p.At]; Face(p, over.P - p.P, dt);
                    if (p.Timer > 32 || (p.Timer > 0.4f + p.Beside && CanCross(p, net.Edges[over.Via]))) { p.Now = Doing.Walk; p.OnRoad = true; }
                    break;
                case Doing.Stop: Pause(p, dt); break;
                case Doing.Sit:
                    if (p.Here == null) Clip(p, "idle");
                    if (p.Who == null && (p.Timer -= dt) < 0 && !p.Asked) Somewhere(p);
                    break;
            }
            if (p.Gone || p.Body == null) return;
            Put(p, dt);
        }

        bool CanCross(Passer p, WalkNet.Edge e)
        {
            if (e.Light != null) return WalkNet.MayCross(e);
            // No lights: look both ways.
            if (p.Timer > 5) return true;
            var to = p.Way[p.At].P; var mid = (p.P + to) / 2;
            foreach (var c in Car.All)
            {
                if (c == null || Mathf.Abs(c.Speed) < 2) continue; var d = mid - c.transform.position; d.y = 0;
                if (d.sqrMagnitude < 24 * 24 && Vector3.Dot(d, c.transform.forward) > 0) return false;
            }
            return true;
        }

        void Walk(Passer p, float dt)
        {
            var f = p.Body;
            if (p.At >= p.Way.Count) { if (p.Goal != null && !p.Asked) GoIn(p); else { Clip(p, "idle"); if (p.Who == null) Somewhere(p); else if (!p.Asked) { if (p.Here != null) { p.Now = Doing.Sit; p.Seat = -1; } else Loiter(p); } } return; }
            if (p.Way[p.At].Via >= 0 && p.At < p.Way.Count - 1 && Flat(p.Way[p.At].P - p.P) < 0.5f) { Passed(p); return; }
            var leg = p.Way[p.At]; bool cross = leg.Via >= 0 && net.Edges[leg.Via].Crossing;
            var from = p.At > 0 ? p.Way[p.At - 1].P : p.P;
            if (cross && !p.OnRoad)
            {
                var e = net.Edges[leg.Via];
                if (p.Rush < 4 && !CanCross(p, e)) { p.Now = Doing.Wait; p.Timer = 0; return; }
                p.OnRoad = true;
            }
            if (p.OnRoad) { if (cross) OnRoad.Add(p.P); else p.OnRoad = false; }

            // Keep right, and swing out a little for whoever is coming.
            var way = leg.P - from; way.y = 0; bool last = p.At == p.Way.Count - 1;
            var right = way.sqrMagnitude > 0.05f ? new Vector3(way.z, 0, -way.x).normalized : Vector3.zero;
            if ((tick + p.GetHashCode()) % 7 == 0) { p.Aside = Room(p); if (leg.Via >= 0 && !cross && right != Vector3.zero) p.Aside = Round(p, from, way.normalized, right, 0.17f + p.Aside) - 0.17f; }
            p.Side = Mathf.MoveTowards(p.Side, leg.Via < 0 ? 0 : 0.17f + p.Aside, dt * 0.9f);
            var to = leg.P + right * p.Side; var d = to - p.P; d.y = 0; float left = d.magnitude;
            bool jog = p.Sort == Sort.Jogger || p.Rush > 2;
            if (left < (leg.Via >= 0 && !last ? 0.5f : 0.1f)) { Passed(p); return; }
            Face(p, d, dt, jog ? 420 : 300);
            float turn = Mathf.Clamp01(Vector3.Dot(Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward, d / left));
            float pace = p.Rush > 0 ? p.Rush : p.Pace * (cross ? Mathf.Max(1, 1.5f / p.Pace) : 1) * (f.Hands.Now == Gesture.Kind.Text ? 0.78f : 1) * (rain > 0.2f && !jog ? 1.15f : 1);
            var step = d / left * Mathf.Min(left, pace * turn * dt);
            Clip(p, jog ? "run" : "walk"); p.P += step;
            // Up and down steps and hills with the leg.
            float whole = Flat(leg.P - from); p.P.y = whole > 0.05f ? Mathf.Lerp(leg.P.y, from.y, Mathf.Clamp01(Flat(leg.P - p.P) / whole)) : leg.P.y;
            if (leg.Via >= 0 && p.P.x < Mtn.East) p.P.y = Mtn.H(p.P.x, p.P.z) + 0.03f;

            if (p.In != null) return;
            if (p.HandsOff > 0 && (p.HandsOff -= dt) <= 0) f.Hands.Clear();
            if ((p.Next -= dt) < 0 && leg.Via >= 0 && !cross && !jog && Flat(leg.P - p.P) > 4 && Flat(from - p.P) > 3) Whim(p);
        }

        /// A local with nowhere to be: stands there until the day says otherwise.
        void Loiter(Passer p) { p.Goal = p.Here = null; p.Seat = -1; p.Now = Doing.Sit; }

        /// How far to swing over for somebody coming the other way, or somebody slow in front.
        float Room(Passer p)
        {
            var fwd = Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward; var right = new Vector3(fwd.z, 0, -fwd.x);
            foreach (var f in frames)
            {
                var o = f.P; if (o == null || o == p || !f.Out || o.Lead == p || p.Lead == o) continue;
                var d = o.P - p.P; if (Mathf.Abs(d.y) > 1) continue; float a = Vector3.Dot(d, fwd); if (a < 0.1f || a > 3.2f) continue;
                float s = Vector3.Dot(d, right); if (Mathf.Abs(s) > 0.75f) continue;
                bool coming = o.Now == Doing.Walk && Vector3.Dot(Quaternion.Euler(0, o.Yaw, 0) * Vector3.forward, fwd) < 0;
                return coming ? 0.26f : -0.55f;
            }
            return 0;
        }

        /// A reason to stop, or something to do on the way.
        void Whim(Passer p)
        {
            p.Next = Random.Range(18f, 55f); var f = p.Body; bool hands = p.Pram == null && p.Dog == null && !p.Bag && p.Sort != Sort.Couple && (rain < 0.12f || !f.A.TryGetComponent<Umbrella>(out _));
            float r = Random.value;
            if (hands && r < 0.24f) { f.Hands.Set(Gesture.Kind.Text); p.HandsOff = Random.Range(6f, 18f); return; }
            if (hands && r < 0.42f) { f.Hands.Set(Gesture.Kind.Call); p.HandsOff = Random.Range(12f, 35f); return; }
            if (hands && r < 0.52f && p.With.Count == 0) { Halt(p, Why.Tie, Random.Range(4.5f, 7f)); return; }
            if (hands && r < 0.60f) { Halt(p, Why.Watch, 2.4f); return; }
            if (r < 0.86f && p.Sort != Sort.Commuter)
                foreach (var s in near) if ((s.K == WalkNet.Kind.Shop || s.K == WalkNet.Kind.Food) && s.Trade != "lobby" && (s.Walk - p.P).sqrMagnitude < 5 * 5) { p.Gaze = s.Into; Halt(p, Why.Browse, Random.Range(3.5f, 9f)); return; }
            if (r > 0.93f) Halt(p, Why.Look, Random.Range(1.5f, 3.5f));
        }

        void Halt(Passer p, Why why, float seconds) { p.Now = Doing.Stop; p.Reason = why; p.Timer = seconds; p.Body.Hands.Clear(); p.HandsOff = 0; }

        void Pause(Passer p, float dt)
        {
            var f = p.Body; Clip(p, "idle"); p.Timer -= dt;
            switch (p.Reason)
            {
                case Why.Tie:
                    if (p.Timer > 0.9f) { f.Pose.Crouch = Mathf.MoveTowards(f.Pose.Crouch, 1.1f, dt * 2.2f); if (f.Pose.Crouch > 0.5f && f.Hands.Now != Gesture.Kind.Tie) f.Hands.Set(Gesture.Kind.Tie); }
                    else { f.Hands.Clear(); f.Pose.Crouch = Mathf.MoveTowards(f.Pose.Crouch, 0, dt * 2.2f); }
                    break;
                case Why.Watch: if (f.Hands.Now == Gesture.Kind.None && p.Timer > 0.7f) f.Hands.Set(Gesture.Kind.Watch); else if (p.Timer <= 0.7f) f.Hands.Clear(); break;
                case Why.Post: case Why.Browse: Face(p, p.Gaze, dt, 200); break;
                default: React(p, dt); break;
            }
            if (p.Timer > 0) return;
            if (p.Reason >= Why.Film || p.Reason == Why.Post) { f.Hands.Clear(); f.Clip = null; }
            f.Pose.Crouch = 0; p.Now = Doing.Walk;
        }

        /// Beside whoever they came with: in step, and stopping when they do.
        void Along(Passer p, float dt)
        {
            var l = p.Lead; var f = p.Body;
            if (l.Gone) { p.Lead = null; p.Next = 10; return; }
            if (l.Now == Doing.Inside)
            {
                if (p.Now == Doing.Inside) return;
                var door = l.Here; if (door == null) { Leave(p); return; }
                var d0 = door.Door - p.P; if (Flat(d0) < 0.35f) { p.Now = Doing.Inside; p.Here = door; Show(p, false); return; }
                Move(p, door.Door, 1.4f, dt); return;
            }
            if (p.Now == Doing.Inside) { if (Flat(l.P - p.P) < 1.3f) return; p.Yaw = l.Yaw; p.Now = Doing.Walk; p.P = l.Way.Count > 0 ? p.P : l.P; Show(p, true); }
            var turn = Quaternion.Euler(0, l.Yaw, 0); bool narrow = l.At < l.Way.Count && l.Way[l.At].Via < 0;
            float gap = p.Sort == Sort.Couple ? 0.52f : 0.64f;
            var spot = l.P + (p.Beside == 0 || narrow ? turn * Vector3.back * (p.Beside == 0 ? 0.95f : 0.8f) : turn * Vector3.right * (gap * p.Beside)); spot.y = l.P.y;
            bool still = l.Now != Doing.Walk;
            if (l.Now == Doing.Sit) spot = l.P + turn * new Vector3(0.95f, 0, 0.35f);
            float far = Flat(spot - p.P);
            if (far > (still ? 0.22f : 0.04f)) Move(p, spot, still ? 1.2f : Mathf.Clamp(l.Pace + (far - 0.05f) * 1.6f, 0.4f, 3.4f), dt, still ? (float?)null : l.Yaw);
            else { Clip(p, still ? "idle" : p.Sort == Sort.Jogger ? "run" : "walk"); if (still) Face(p, l.P - p.P, dt, 200); else p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, l.Yaw, 200 * dt); }
            p.P.y = l.P.y; if (l.OnRoad) OnRoad.Add(p.P);
            // Hand in hand, or talking away.
            bool hold = p.Sort == Sort.Couple && !narrow && !still && far < 0.35f && l.HandsOff <= 0;
            if (hold)
            {
                var mid = (l.P + p.P) / 2 + Vector3.up * 0.80f;
                l.Body.Hands.At = p.Body.Hands.At = mid;
                var his = p.Beside > 0 ? Gesture.Kind.HoldRight : Gesture.Kind.HoldLeft; var hers = p.Beside > 0 ? Gesture.Kind.HoldLeft : Gesture.Kind.HoldRight;
                if (l.Body.Hands.Now != his) l.Body.Hands.Set(his, mid); if (f.Hands.Now != hers) f.Hands.Set(hers, mid);
            }
            else if (p.Sort == Sort.Couple) { if (f.Hands.Now == Gesture.Kind.HoldLeft || f.Hands.Now == Gesture.Kind.HoldRight) f.Hands.Clear(); if (l.Body != null && (l.Body.Hands.Now == Gesture.Kind.HoldLeft || l.Body.Hands.Now == Gesture.Kind.HoldRight)) l.Body.Hands.Clear(); }
            else if (p.Sort == Sort.Friend)
            {
                p.Timer -= dt; if (p.Timer < 0) { p.Timer = Random.Range(2.5f, 6f); bool mine = Random.value < 0.5f; var a = mine ? f : l.Body; var b = mine ? l.Body : f; if (a != null && b != null && l.HandsOff <= 0 && l.Now != Doing.Stop) { a.Hands.Set(Gesture.Kind.Talk); b.Hands.Clear(); } }
                if (l.Body != null) { f.A.LookAt = l.Body.A.transform.position + Vector3.up * 1.6f; l.Body.A.LookAt = p.P + Vector3.up * 1.6f; }
            }
        }

        void Move(Passer p, Vector3 to, float speed, float dt, float? yaw = null)
        {
            var d = to - p.P; d.y = 0; float left = d.magnitude; if (left < 0.01f) return;
            p.P += d / left * Mathf.Min(left, speed * dt); if (yaw != null && left < 0.5f) p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, yaw.Value, 240 * dt); else Face(p, d, dt);
            Clip(p, speed > 2.3f ? "run" : "walk");
        }

        void Show(Passer p, bool on)
        {
            var f = p.Body; if (f == null) return;
            f.Out = on; f.A.gameObject.SetActive(on); f.Clip = null; if (p.Pram != null) p.Pram.SetActive(on);
            if (f.Satchel) f.Bag.SetActive(on); else if (on && p.Bag) CarryBag(f); else if (f.Bag != null) f.Bag.SetActive(false);
        }

        /// They got there: in through the door, or onto the bench.
        void GoIn(Passer p)
        {
            var g = p.Goal; p.Goal = null; p.Here = g; if (g == null) { p.Now = Doing.Inside; return; }
            p.Edge = g.Edge; p.Along = g.At; p.Way.Clear(); p.At = 0; p.OnRoad = false;
            if (g.K == WalkNet.Kind.Bench || g.K == WalkNet.Kind.Stop)
            {
                p.Now = Doing.Sit; p.Timer = Random.Range(25f, 90f); p.Seat = g.Taken++;
                if (p.Body != null) SitDown(p); else p.P = g.Door;
                return;
            }
            // The mail goes in the box, the beat cop tries the handle; neither goes in.
            if (p.Who != null && p.Who.Rounds.Count > 0 && p.Who.OnRounds(day, minute) && g != p.Who.Home)
            {
                p.Gaze = g.Into; p.P = g.K == WalkNet.Kind.Home ? g.Door : p.P; if (p.Body != null) { Halt(p, Why.Post, p.Who.Cop ? Random.Range(3f, 7f) : 2.6f); if (!p.Who.Cop) p.Body.Hands.Set(Gesture.Kind.Knock); } else p.Now = Doing.Stop;
                return;
            }
            p.Now = Doing.Inside; p.P = g.Door; p.Timer = Random.Range(7f, 26f); p.HandsOff = p.Rush = 0; p.In?.Lost(p);
            if (p.Who != null) { if (p.Body != null) { Show(p, false); Undress(p); } return; }
            // Some come out again with a bag; the rest are in for good, and their place on the street goes to somebody else.
            bool again = g.K == WalkNet.Kind.Shop && p.With.Count == 0 && Random.value < 0.4f && p.Pram == null && p.Dog == null;
            if (again) { p.Bag = Random.value < 0.75f; Show(p, false); }
            else if (p.With.Count > 0) { Show(p, false); p.Timer = 4; }
            else Leave(p);
        }

        void SitDown(Passer p)
        {
            var g = p.Here; var f = p.Body; if (g.K != WalkNet.Kind.Bench && g.K != WalkNet.Kind.Stop) { Clip(p, "idle"); return; }
            var across = new Vector3(g.Into.z, 0, -g.Into.x); f.Hands.Clear(); f.Pose.Crouch = 0;
            p.Yaw = Quaternion.LookRotation(g.Into).eulerAngles.y; if (p.Seat < 0) p.Seat = 0;
            if (g.K == WalkNet.Kind.Stop)
            {
                p.P = g.Door + g.Into * 0.4f + across * ((p.Seat % 3 - 1) * 0.9f); p.P.y = g.Door.y + 0.03f; Clip(p, "idle");
                f.Hands.Set(p.Seat % 2 == 0 ? Gesture.Kind.Text : Gesture.Kind.Arms); return;
            }
            p.P = g.Door + across * (p.Seat % 2 == 0 ? -0.43f : 0.43f) + Vector3.up * (0.45f + Sim.SitLift);
            f.A.Freeze("sitdown"); f.Clip = "sitdown";
            if (Random.value < 0.45f) f.Hands.Set(Gesture.Kind.Text);
        }

        /// Up off the bench (nothing to do if they weren't on one).
        void Stand(Passer p)
        {
            if (p.Here != null && p.Seat >= 0) { p.Here.Taken = Mathf.Max(0, p.Here.Taken - 1); p.P = p.Here.Door + p.Here.Into * (p.Here.K == WalkNet.Kind.Bench ? 0.62f : 0.4f); p.P.y = p.Here.Walk.y; }
            p.Seat = -1; if (p.Body != null) { p.Body.Hands.Clear(); p.Body.Clip = null; if (p.Now == Doing.Inside) Show(p, true); }
        }

        void CarryBag(Frame f)
        {
            if (f.Fist == null) foreach (var t in f.A.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.L") { f.Fist = t; break; }
            if (f.Bag == null) f.Bag = StreetThings.Bag(f.A.transform, frames.IndexOf(f));
            f.Bag.SetActive(true);
        }

        /// Moves the body to where they are, stepping round you, with whatever they're pushing or carrying.
        void Put(Passer p, float dt)
        {
            var f = p.Body; if (f == null || !f.A.gameObject.activeSelf) return; var t = f.A.transform;
            var you = Avatar.Player;
            if (you != null && you.gameObject.activeInHierarchy && p.Now != Doing.Sit)
            {
                var away = p.P - you.position; float dy = away.y; away.y = 0; float d = away.magnitude; const float room = 0.95f;
                if (d < room && Mathf.Abs(dy) < 1.5f && p.In == null)
                {
                    var side = t.right * (Vector3.Dot(away, t.right) >= 0 ? 1 : -1);
                    p.P += ((d > 0.05f ? away / d : side) + side * 0.9f).normalized * Mathf.Min(room - d + 0.02f, 2.4f * dt);
                }
            }
            t.SetPositionAndRotation(p.P, Quaternion.Euler(0, p.Yaw, 0));
            Eyes(p, dt);
            if (p.Pram != null)
            {
                p.Pram.transform.SetPositionAndRotation(p.P + t.forward * 0.98f, t.rotation);
                var bar = p.P + t.forward * 0.44f + Vector3.up * 1.03f; if (f.Hands.Now != Gesture.Kind.Push) f.Hands.Set(Gesture.Kind.Push, bar); f.Hands.At = bar;
            }
        }

        void LateUpdate()
        {
            HoldProp();
            // Bags hang straight down from the hand, whatever the arm does.
            foreach (var f in frames)
                if (f.Bag != null && !f.Satchel && f.Bag.activeInHierarchy && f.Fist != null)
                { var a = f.A.transform; f.Bag.transform.SetPositionAndRotation(f.Fist.position - a.up * 0.06f, a.rotation * Quaternion.Euler(0, 90, 0)); }
        }

        // ---------- For the test tour ----------

        internal IEnumerable<Passer> Out { get { foreach (var p in strangers) yield return p; foreach (var p in locals) if (p.Body != null) yield return p; } }
        public Passer Find(System.Predicate<Passer> what) => strangers.Find(what) ?? locals.Find(p => p.Body != null && what(p));
        public int Company(Passer p) => p.With.Count;
        /// Nobody else close by, apart from whoever they came with.
        public bool Alone(Passer p) { foreach (var f in frames) { var o = f.P; if (o != null && f.Out && o != p && o.Lead != p && p.Lead != o && Flat(o.P - p.P) < 2.5f) return false; } return true; }
        public Transform BodyOf(Passer p) => p?.Body?.A != null ? p.Body.A.transform : null;
        /// How many of the people walking stand somewhere a person can't.
        public int Stuck(out string where)
        {
            int n = 0; where = "";
            foreach (var p in strangers) if (p.Body != null && p.Now == Doing.Walk && p.At < p.Way.Count && p.Way[p.At].Via >= 0 && !town.Walkable(p.P)) { n++; where += " " + p.P.ToString("0.0"); }
            return n;
        }
        internal static void ShowDoing(Passer p, string what)
        {
            if (p.Body == null) return;
            switch (what) { case "tie": p.Now = Doing.Stop; p.Reason = Why.Tie; p.Timer = 6; break; case "watch": p.Now = Doing.Stop; p.Reason = Why.Watch; p.Timer = 4; break; case "call": p.Body.Hands.Set(Gesture.Kind.Call); p.HandsOff = 20; break; }
        }
    }

    /// What people on the street push and carry.
    static class StreetThings
    {
        static readonly Dictionary<string, GameObject> made = new Dictionary<string, GameObject>();
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static GameObject Copy(string key, Transform parent, System.Action<Kit> build)
        {
            if (!made.TryGetValue(key, out var first) || first == null) { var k = new Kit { Chart = true }; build(k); first = k.Build(null, key); first.SetActive(false); made[key] = first; }
            var go = Object.Instantiate(first, parent); go.name = key; go.SetActive(true); return go;
        }

        /// A paper shopping bag with rope handles and tissue sticking out. Its origin is the hand that holds it.
        public static GameObject Bag(Transform parent, int look)
        {
            string[] colors = { "#C9A06A", "#F2EDE4", "#2F5A45", "#D98A9C", "#2A2C33", "#5E86B8" }; string c = colors[look % colors.Length];
            return Copy("Shopping bag " + c, parent, k =>
            {
                var paper = Shapes.Mat(Shapes.Hex(c), 0.22f); var rope = Shapes.Mat(Shapes.Hex("#E6DAC2"), 0.15f); var tissue = Shapes.Mat(Shapes.Hex("#FBF7F0"), 0.1f); var label = Shapes.Mat(Shapes.Hex(c == "#F2EDE4" ? "#2A2C33" : "#F6EFE0"), 0.2f);
                const float w = 0.28f, h = 0.33f, d = 0.12f, top = -0.13f;
                k.Box(paper, V(0, top - h / 2, 0), V(w, h, d), 0, 0.5f, false, true);
                k.Box(paper, V(0, top - 0.012f, 0), V(w + 0.004f, 0.024f, d + 0.004f), 0, 0.5f, false);
                for (int i = 0; i < 5; i++) k.Box(tissue, V(-0.1f + i * 0.05f, top + 0.012f, (i % 2 - 0.5f) * 0.04f), V(0.06f, 0.06f, 0.03f), i * 31);
                foreach (int s in new[] { -1, 1 })
                {
                    k.Box(label, V(0, top - 0.16f, s * (d / 2 + 0.001f)), V(0.1f, 0.1f, 0.002f));
                    var last = V(-0.075f, top - 0.02f, s * d * 0.45f);
                    for (int i = 1; i <= 8; i++) { float a = i / 8f; var q = V(-0.075f + 0.15f * a, top - 0.02f + Mathf.Sin(a * Mathf.PI) * 0.15f, s * d * 0.45f * (1 - 0.8f * Mathf.Sin(a * Mathf.PI))); k.Tube(rope, last, q, 0.0035f, 5); last = q; }
                }
            });
        }

        /// The mail carrier's satchel: on the hip, strap over the other shoulder, letters sticking out.
        public static GameObject Satchel(Transform body)
        {
            var go = Copy("Satchel", body, k =>
            {
                var hide = Shapes.Mat(Shapes.Hex("#6A4526"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#3F2814"), 0.35f); var paper = Shapes.Mat(Shapes.Hex("#F4F0E6"), 0.15f); var brass = Shapes.Mat(Shapes.Hex("#C9A24B"), 0.8f);
                k.Box(hide, V(0.27f, 0.86f, 0.02f), V(0.13f, 0.27f, 0.36f), 0, 0.5f, true, true); k.Box(dark, V(0.337f, 0.91f, 0.02f), V(0.008f, 0.17f, 0.364f), 0, 0.5f, true, true); foreach (float z in new[] { -0.08f, 0.12f }) k.Box(brass, V(0.343f, 0.84f, z), V(0.005f, 0.03f, 0.025f), 0, 0.5f, true, true);
                for (int i = 0; i < 7; i++) k.Box(paper, V(0.23f + i * 0.012f, 1.01f + (i * 5 % 4) * 0.008f, -0.06f + (i * 3 % 5) * 0.035f), V(0.004f, 0.09f, 0.2f), 0, 0.5f, true, true);
                // Front and back of the strap, over the left shoulder.
                Vector3[] front = { V(0.24f, 0.98f, 0.14f), V(0.14f, 1.12f, 0.165f), V(0.02f, 1.27f, 0.165f), V(-0.09f, 1.40f, 0.12f), V(-0.12f, 1.475f, 0.0f), V(-0.09f, 1.40f, -0.12f), V(0.02f, 1.27f, -0.155f), V(0.14f, 1.12f, -0.155f), V(0.24f, 0.98f, -0.1f) };
                for (int i = 0; i + 1 < front.Length; i++) k.Tube(dark, front[i], front[i + 1], 0.011f, 6, false);
            });
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; return go;
        }

        /// A lady's purse. Its origin is the hand on the strap.
        public static GameObject Purse(Transform parent) => Copy("Purse", parent, k =>
        {
            var hide = Shapes.Mat(Shapes.Hex("#8E2F3A"), 0.45f); var edge = Shapes.Mat(Shapes.Hex("#5E1C25"), 0.4f); var gold = Shapes.Mat(Shapes.Hex("#D8B25A"), 0.85f);
            k.Box(hide, V(0, -0.27f, 0), V(0.27f, 0.17f, 0.09f), 0, 0.5f, true, true); k.Box(edge, V(0, -0.215f, 0.047f), V(0.272f, 0.09f, 0.008f), 0, 0.5f, true, true); k.Box(edge, V(0, -0.182f, 0), V(0.275f, 0.012f, 0.1f), 0, 0.5f, true, true);
            k.Box(gold, V(0, -0.255f, 0.054f), V(0.035f, 0.024f, 0.008f), 0, 0.5f, true, true);
            foreach (int x in new[] { -1, 1 }) { k.Tube(gold, V(x * 0.125f, -0.19f, 0), V(x * 0.125f, -0.165f, 0), 0.007f, 8); }
            var last = V(-0.125f, -0.165f, 0); for (int i = 1; i <= 12; i++) { float a = i / 12f; var q = V(-0.125f + 0.25f * a, -0.165f + Mathf.Sin(a * Mathf.PI) * 0.165f, 0); k.Tube(edge, last, q, 0.006f, 6); last = q; }
        });

        /// A wallet lying open on the ground, bills showing.
        public static GameObject Wallet(Transform parent) => Copy("Wallet", parent, k =>
        {
            var hide = Shapes.Mat(Shapes.Hex("#5A3620"), 0.4f); var dark = Shapes.Mat(Shapes.Hex("#3A2212"), 0.3f); var bill = Shapes.Mat(Shapes.Hex("#8FA886"), 0.12f); var card = Shapes.Mat(Shapes.Hex("#3D6FB0"), 0.5f); var pale = Shapes.Mat(Shapes.Hex("#E9E4D6"), 0.3f);
            foreach (int s in new[] { -1, 1 }) { k.Box(hide, V(s * 0.052f, 0.006f, 0), V(0.1f, 0.012f, 0.095f), Quaternion.Euler(0, 0, s * 5), Vector2.one * 0.5f); k.Box(dark, V(s * 0.052f, 0.0135f, -0.005f), V(0.088f, 0.003f, 0.08f), Quaternion.Euler(0, 0, s * 5), Vector2.one * 0.5f); }
            k.Box(bill, V(-0.01f, 0.017f, 0.03f), V(0.16f, 0.002f, 0.066f), 3); k.Box(bill, V(0.004f, 0.019f, 0.034f), V(0.156f, 0.002f, 0.066f), -4);
            k.Box(card, V(0.054f, 0.02f, -0.012f), V(0.074f, 0.002f, 0.046f), Quaternion.Euler(0, 3, 5), Vector2.one * 0.5f); k.Box(pale, V(-0.054f, 0.02f, -0.012f), V(0.074f, 0.002f, 0.046f), Quaternion.Euler(0, -2, -5), Vector2.one * 0.5f);
        });

        /// A pram: tub, folding hood, four wheels, a basket underneath and a blanket over the baby.
        public static GameObject Pram(Transform parent) => Copy("Pram", parent, k =>
        {
            var cloth = Shapes.Mat(Shapes.Hex("#33465E"), 0.15f); var dark = Shapes.Mat(Shapes.Hex("#1C2026"), 0.35f); var steel = Shapes.Mat(Shapes.Hex("#B9BEC5"), 0.8f); var rubber = Shapes.Mat(Shapes.Hex("#17181A"), 0.25f); var wool = Shapes.Mat(Shapes.Hex("#F0E3CC"), 0.08f); var leather = Shapes.Mat(Shapes.Hex("#7A4E2E"), 0.4f); var skin = Shapes.Mat(Shapes.Hex("#EBC09A"), 0.3f);
            // Wheels with spokes.
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            {
                var c = V(x * 0.25f, 0.15f, z * 0.3f); const int n = 16;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n;
                    k.Tube(rubber, c + V(0, Mathf.Sin(a), Mathf.Cos(a)) * 0.135f, c + V(0, Mathf.Sin(b), Mathf.Cos(b)) * 0.135f, 0.016f, 6);
                    if (i % 2 == 0) k.Tube(steel, c, c + V(0, Mathf.Sin(a), Mathf.Cos(a)) * 0.13f, 0.003f, 4, false);
                }
                k.Tube(steel, c - V(0.03f, 0, 0), c + V(0.03f, 0, 0), 0.02f, 8);
                k.Tube(steel, c, V(x * 0.2f, 0.52f, -z * 0.18f), 0.011f, 7);
            }
            foreach (int z in new[] { -1, 1 }) k.Tube(steel, V(-0.25f, 0.15f, z * 0.3f), V(0.25f, 0.15f, z * 0.3f), 0.009f, 7);
            // Basket.
            k.Box(dark, V(0, 0.27f, 0), V(0.36f, 0.02f, 0.46f), 0, 0.5f, true, true);
            foreach (int x in new[] { -1, 1 }) k.Box(dark, V(x * 0.18f, 0.32f, 0), V(0.012f, 0.1f, 0.46f), 0, 0.5f, true, true);
            // The tub: rings that swell and close.
            const int side = 20; var rows = new[] { (0.50f, 0.15f, 0.29f), (0.55f, 0.19f, 0.36f), (0.66f, 0.21f, 0.40f), (0.76f, 0.215f, 0.41f) };
            Vector3 R(int r, int i) { float a = i * Mathf.PI * 2 / side; var (y, rx, rz) = rows[r]; float cx = Mathf.Cos(a), sz = Mathf.Sin(a); return V(Mathf.Sign(cx) * Mathf.Pow(Mathf.Abs(cx), 0.6f) * rx, y, Mathf.Sign(sz) * Mathf.Pow(Mathf.Abs(sz), 0.6f) * rz); }
            for (int r = 0; r + 1 < rows.Length; r++) for (int i = 0; i < side; i++) { k.Quad(cloth, R(r, i), R(r + 1, i), R(r + 1, i + 1), R(r, i + 1), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(cloth, R(r, i + 1), R(r + 1, i + 1), R(r + 1, i), R(r, i), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            for (int i = 0; i < side; i++) { k.Tube(leather, R(3, i), R(3, i + 1), 0.011f, 6); k.Tri(cloth, V(0, 0.5f, 0), R(0, i), R(0, i + 1), default, default, default); k.Tri(cloth, V(0, 0.5f, 0), R(0, i + 1), R(0, i), default, default, default); }
            // Mattress, blanket, a small sleeping head.
            k.Box(wool, V(0, 0.64f, 0), V(0.36f, 0.05f, 0.68f)); k.Dome(wool, V(0, 0.66f, 0.1f), 0.17f, 0.12f, 14, 5); k.Dome(skin, V(0, 0.675f, -0.17f), 0.062f, 0.085f, 12, 5); k.Dome(wool, V(0, 0.705f, -0.19f), 0.06f, 0.07f, 12, 4);
            // The hood: five ribs fanned over the near end, cloth between them.
            Vector3 H(int rib, int i) { float a = Mathf.Lerp(8, 100, rib / 4f) * Mathf.Deg2Rad, b = i * Mathf.PI / 10; float y = Mathf.Sin(b) * 0.34f, x = Mathf.Cos(b) * 0.215f; return V(x, 0.76f + y * Mathf.Sin(a), -0.08f - y * Mathf.Cos(a) * 0.98f); }
            for (int rib = 0; rib < 5; rib++) for (int i = 0; i < 10; i++)
            {
                k.Tube(dark, H(rib, i), H(rib, i + 1), 0.006f, 5);
                if (rib < 4) { k.Quad(cloth, H(rib, i), H(rib, i + 1), H(rib + 1, i + 1), H(rib + 1, i), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(cloth, H(rib + 1, i), H(rib + 1, i + 1), H(rib, i + 1), H(rib, i), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); }
            }
            // The bar the hands go on (this end faces whoever pushes).
            foreach (int x in new[] { -1, 1 }) k.Tube(steel, V(x * 0.2f, 0.52f, -0.3f), V(x * 0.2f, 1.03f, -0.54f), 0.011f, 8);
            k.Tube(leather, V(-0.21f, 1.03f, -0.54f), V(0.21f, 1.03f, -0.54f), 0.017f, 10);
        });
    }
}
