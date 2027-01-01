using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What people on the street notice, and the small things that happen between them. Heads turn, phones come up,
    /// they jump clear of your car, they run for a door when it starts to pour. Now and then: a purse snatcher, a
    /// proposal, a breakup, a dropped wallet, a dog that got away. LifeReact.cs decides when; this moves the people.
    public partial class StreetCrowd
    {
        /// Set by Life: the car you're driving, or null.
        public static System.Func<Car> YourCar;
        /// Somebody had to jump out of the way of your car.
        public static System.Action<Avatar, Car> Dodged;

        // ---------- Looking ----------

        /// Their eyes follow something for a while, as far as a neck turns.
        internal void Watch(Passer p, Transform what, float seconds, float up = 1.4f) { p.Eye = what; p.EyeFor = seconds; p.EyeUp = up; }

        void Eyes(Passer p, float dt)
        {
            if (p.EyeFor <= 0) return;
            var a = p.Body.A; p.EyeFor -= dt;
            if (p.EyeFor <= 0 || p.Eye == null || !p.Eye.gameObject.activeInHierarchy) { p.Eye = null; p.EyeFor = 0; a.LookAt = null; return; }
            var d = p.Eye.position - p.P; d.y = 0;
            if (Vector3.Angle(Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward, d) < 95) a.LookAt = p.Eye.position + Vector3.up * p.EyeUp; else a.LookAt = null;
        }

        /// They stop and do something about it. False when they're in no position to.
        internal bool Stops(Passer p, Why why, float seconds, Transform what = null, float up = 1.4f)
        {
            if (!Free(p) || p.Now != Doing.Walk && p.Now != Doing.Stop || p.OnRoad) return false;
            bool hands = p.Pram == null;
            if (!hands && (why == Why.Film || why == Why.Pet || why == Why.Cheer || why == Why.Phone)) why = Why.Stare;
            Halt(p, why, seconds); if (what != null) Watch(p, what, seconds, up); return true;
        }

        /// Out there, on their own feet, and not in the middle of something else.
        internal bool Free(Passer p) => !p.Gone && p.Body != null && !p.Body.A.Limp && !Lent(p.Body) && p.Lead == null && p.In == null && p.FleeFor <= 0 && !p.Shaken && p.Rush <= 0 && p.Now != Doing.Inside && !Scared.On(p.Body.A);

        /// Away from this, in a hurry.
        internal void Bolt(Passer p, Vector3 from) { p.Rush = p.Pram != null ? 2.0f : 3.1f; p.Body.Hands.Clear(); p.Way.Clear(); p.At = 0; Run(p, from); if (!p.Asked) p.Rush = 0; }

        void React(Passer p, float dt)
        {
            var f = p.Body; if (p.Eye != null) Face(p, p.Eye.position - p.P, dt, 260);
            var want = Gesture.Kind.None;
            switch (p.Reason)
            {
                case Why.Film: want = Gesture.Kind.Film; break;
                case Why.Wave: want = Gesture.Kind.Wave; break;
                case Why.Cheer: want = Gesture.Kind.Clap; break;
                case Why.Phone: want = Gesture.Kind.Call; break;
                case Why.Shout: want = p.Timer > 1.1f ? Gesture.Kind.Point : Gesture.Kind.Arms; break;
                case Why.Pet:
                    if (p.Eye != null && p.Timer > 0.7f && f.Pose.Crouch < 0.1f && Flat(p.Eye.position - p.P) > 0.78f) { var y = p.P.y; Move(p, p.Eye.position, 1.3f, dt); p.P.y = y; return; }
                    Clip(p, "idle");
                    f.Pose.Crouch = Mathf.MoveTowards(f.Pose.Crouch, p.Timer > 0.7f ? 1.1f : 0, dt * 2.2f);
                    if (p.Timer > 0.7f && f.Pose.Crouch > 0.6f && p.Eye != null) { f.Hands.Set(Gesture.Kind.HoldRight, p.Eye.position + Vector3.up * (0.52f + 0.03f * Mathf.Sin(Time.time * 5)) - p.Eye.forward * 0.1f * Mathf.Sin(Time.time * 2.5f)); return; }
                    break;
            }
            if (f.Hands.Now != want) { if (want == Gesture.Kind.None) f.Hands.Clear(); else f.Hands.Set(want); }
        }

        internal readonly List<Passer> Around = new List<Passer>();
        /// Everybody out within `reach` of p, nearest first.
        internal List<Passer> Within(Vector3 p, float reach)
        {
            Around.Clear();
            foreach (var f in frames) if (f.P != null && f.Out && f.A.gameObject.activeSelf && f.P.Now != Doing.Inside && Mathf.Abs(f.P.P.y - p.y) < 3 && Flat(f.P.P - p) < reach) Around.Add(f.P);
            Around.Sort((a, b) => (a.P - p).sqrMagnitude.CompareTo((b.P - p).sqrMagnitude));
            return Around;
        }

        // ---------- Cars ----------

        float rainWas; bool poured;

        void Notice(float dt)
        {
            if (moment != null) moment.Tick(dt);
            var car = YourCar?.Invoke();
            if (car != null && Mathf.Abs(car.Speed) > 4.5f)
            {
                var t = car.transform; float dir = Mathf.Sign(car.Speed), speed = Mathf.Abs(car.Speed);
                foreach (var f in frames)
                {
                    var p = f.P; if (p == null || !f.Out || p.FleeFor > 0 || p.Now == Doing.Inside || p.Now == Doing.Sit || f.A.Limp || Lent(f)) continue;
                    var d = p.P - t.position; if (Mathf.Abs(d.y) > 2) continue;
                    float ahead = Vector3.Dot(d, t.forward) * dir - car.Length / 2, off = Vector3.Dot(d, t.right);
                    if (ahead < -car.Length || ahead > speed * 0.95f + 0.6f || Mathf.Abs(off) > 1.55f) continue;
                    Jump(p, t, off, car);
                }
            }
            // The sky opens: whoever has no umbrella runs for the nearest door that isn't somebody's home.
            if (rain > 0.14f && rainWas <= 0.14f && !jumped) poured = true;
            rainWas = rain;
            if (poured)
            {
                poured = false; int i = 0;
                foreach (var p in strangers)
                {
                    if (!Free(p) || p.Now != Doing.Walk || p.Sort == Sort.DogWalker || p.With.Count > 0 && p.Sort == Sort.Parent || i++ % 3 == 2) continue;
                    WalkNet.Place best = null; float close = 70;
                    foreach (var c in near) { if (c.K != WalkNet.Kind.Food && c.K != WalkNet.Kind.Shop) continue; float d = Flat(c.Door - p.P); if (d > 4 && d < close) { close = d; best = c; } }
                    if (best == null) continue;
                    p.Goal = best; p.Asked = true; asking.Enqueue(p); p.Rush = p.Pram != null ? 1.9f : 2.9f; p.Body.Hands.Clear();
                }
            }
        }

        void Jump(Passer p, Transform car, float off, Car by)
        {
            float side = off >= 0 ? 1 : -1; Vector3 to = default; bool ok = false;
            for (int k = 0; k < 2 && !ok; k++, side = -side)
                foreach (float far in new[] { 2.7f, 2.1f })
                {
                    to = p.P + car.right * (side * far - off); to.y = p.P.y;
                    if (town.Walkable(to) && town.Walkable((to + p.P) / 2)) { ok = true; break; }
                }
            if (!ok) to = p.P + car.right * (side * 1.7f - off);
            // Not everybody sees it coming, and some just stand there. Somebody with a stroller always looks out.
            bool faces = Vector3.Dot(Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward, car.position - p.P) > 0; float late = p.Pram != null || p.With.Exists(w => w.Pram != null) ? 0 : Random.value < 0.18f ? 1.2f : faces ? Random.Range(0.05f, 0.75f) : Random.Range(0.25f, 1.05f);
            foreach (var w in p.With) if (w.FleeFor <= 0 && w.Body != null) { w.Flee = w.P + (to - p.P); w.FleeFor = 0.9f; w.FleeLate = late; }
            p.Flee = to; p.FleeFor = 0.9f; p.FleeLate = late; p.Body.Hands.Clear(); p.Body.Pose.Crouch = 0; p.In?.Lost(p);
            Watch(p, by.transform, 4, 0.8f); Dodged?.Invoke(p.Body.A, by);
        }

        void Leap(Passer p, float dt)
        {
            if (p.FleeLate > 0) { p.FleeLate -= dt; Clip(p, "idle"); return; }
            p.FleeFor -= dt; var d = p.Flee - p.P; d.y = 0; float left = d.magnitude;
            if (left > 0.06f && p.FleeFor > 0) { Face(p, d, dt, 900); p.P += d / left * Mathf.Min(left, 5.4f * dt); Clip(p, "run"); return; }
            p.FleeFor = 0; p.Body.Clip = null; if (p.OnRoad) return;
            if (p.Lead == null) Halt(p, Why.Shout, Random.Range(2.2f, 3.4f));
        }

        // ---------- Small dramas ----------

        internal enum Drama { Snatch, Proposal, Breakup, Wallet, LostDog, Fan, Grudge }
        internal Moment moment;

        /// Something going on between two people, one at a time.
        internal class Moment
        {
            public Drama Kind; public Passer A, B; public float T; public int Step; public StreetCrowd C;
            public GameObject Prop; public Transform Hand; public Pup Dog; public Vector3 At; public bool Over, Won; public string Last;
            /// What they say out loud: who, what, for how long. Life puts it on screen.
            public System.Action<Passer, string, float> Says;

            public bool Drives(Passer p) => Kind == Drama.Proposal || Kind == Drama.Breakup || Kind == Drama.Fan || Kind == Drama.Grudge || Kind == Drama.LostDog && p == A || Kind == Drama.Snatch && (p == B ? Step > 0 : Step == 0);

            /// One of them is out of it (gone in, hurt, scared off).
            public void Lost(Passer p) 
            {
                // The thief made it through a door with the bag.
                if (p == A && Kind == Drama.Snatch && Step == 1) { p.In = null; p.Rush = 0; if (Prop != null) Object.Destroy(Prop); Prop = null; A = null; Step = 4; T = 0; Says(B, "He's gone. My whole life was in there.", 3.6f); return; }
                End();
            }

            public void End()
            {
                if (Over) return; Over = true;
                foreach (var p in new[] { A, B }) if (p != null && p.In == this) { p.In = null; p.Rush = 0; if (p.Body != null) { p.Body.Pose.Crouch = 0; p.Body.Hands.Clear(); p.Body.Clip = null; p.Body.A.LookAt = null; if (p.Now == Doing.Stop) p.Timer = 0; } }
                if (Prop != null) Object.Destroy(Prop);
                if (Dog != null && Dog.Owner == null) Object.Destroy(Dog.gameObject);
                if (C.moment == this) C.moment = null;
            }

            void Hold(Passer p, Gesture.Kind k) { if (p.Body.Hands.Now == k) return; if (k == Gesture.Kind.None) p.Body.Hands.Clear(); else p.Body.Hands.Set(k); }

            public void Tick(float dt)
            {
                if (Over) return; T += dt;
                if (A != null && (A.Body == null || A.Gone || A.Body.A.Limp || A.Shaken) || B != null && (B.Body == null || B.Gone || B.Body.A.Limp || B.Shaken)) { if (A == null || Kind != Drama.Snatch || Step < 3) { End(); return; } }
                switch (Kind)
                {
                    case Drama.Snatch: Snatching(dt); break;
                    case Drama.Wallet: if (T > 100 || C.gone) End(); break;
                    case Drama.LostDog: if (T > 170 || C.gone) End(); else if (Dog.Owner == null && ((Dog.Roam ?? Dog.transform.position) - Dog.transform.position).sqrMagnitude < 0.3f && Random.value < dt * 0.5f) Dog.Roam = C.Stray(At, 16) ?? Dog.Roam; break;
                    case Drama.Fan: case Drama.Grudge: Meeting(); break;
                    case Drama.Proposal: if (Step == 0 && T > 0.9f || Step == 1 && T > 3 || Step == 2 && T > 6.2f || Step == 3 && T > 11) { Step++; Proposing(); } break;
                    case Drama.Breakup: if (Step == 0 && T > 0.8f || Step == 1 && T > 4 || Step == 2 && T > 7.4f || Step == 3 && T > 10.4f || Step == 4 && T > 19) { Step++; Splitting(); } break;
                }
            }

            // A thief comes up behind, takes the bag and is off down the street. Yours to stop.
            void Snatching(float dt)
            {
                if (Step == 0)
                {
                    float d = Flat(B.P - A.P); A.P.y = Mathf.Lerp(A.P.y, B.P.y, dt * 4);
                    if (d > 0.75f && T < 15) { A.Now = Doing.Stop; C.Move(A, B.P, 3.4f, dt); if (B.Now == Doing.Inside) End(); return; }
                    if (T >= 15) { End(); return; }
                    Step = 1; T = 0; At = B.P; Prop.SetActive(true); Says(B, Last = "Hey! My purse! Stop him!", 3.4f);
                    B.Body.Hands.Clear(); B.Way.Clear(); B.At = 0; B.Goal = null; B.Here = null; B.Now = Doing.Stop; B.Reason = Why.Stare; B.Timer = 1e6f; B.Body.Clip = null;
                    A.Now = Doing.Walk; A.Way.Clear(); A.At = 0; A.Rush = 4.4f; C.Run(A, B.P);
                    foreach (var p in C.Within(At, 22)) if (p != A && p != B) { if (!C.Stops(p, Random.value < 0.3f ? Why.Film : Why.Stare, Random.Range(3f, 6f), A.Body.A.transform)) C.Watch(p, A.Body.A.transform, 5); }
                }
                else if (Step == 1)
                {
                    if (A.Goal == null && !A.Asked && A.At >= A.Way.Count) C.Run(A, At);
                    if (T > 45 || Flat(A.P - C.eye) > 85) { Says(B, "He's gone. My whole life was in there.", 3.6f); Step = 4; T = 0; }
                }
                else if (Step == 2 && T > 1.6f)
                {
                    // Bag on the ground (you have it now): he runs for it.
                    Step = 3; A.Body.Hands.Clear(); A.In = null; A.Now = Doing.Walk; A.Way.Clear(); A.At = 0; A.Rush = 4.6f; C.Run(A, C.eye); A = null; T = 0;
                }
                else if (Step == 3 && T > 90 || Step == 4 && T > 4) End();
            }

            // Somebody walks up to you: a fan with a phone, or a brother with a question.
            void Meeting()
            {
                var you = Avatar.Player; if (you == null || C.gone || T > 60) { End(); return; }
                float d = Flat(you.position - A.P);
                if (Step == 0) { if (d < 1.55f) { Step = 1; T = 0; } else if (d > 45 || T > 25) End(); }
                else if (Kind == Drama.Fan)
                {
                    // Stand still for it and they get their picture.
                    if (Step == 1 && T > 3.6f) { Step = d < 3 ? 2 : 3; T = 0; } else if (Step == 1 && d > 4.5f) { Step = 3; T = 0; } else if (Step >= 2 && T > 2.6f) End();
                }
                else if (d > 30) End();
            }

            /// You got hold of him.
            public void Caught() { Step = 2; T = 0; A.Rush = 0; A.Way.Clear(); A.At = 0; A.Goal = null; A.Now = Doing.Stop; A.Reason = Why.Stare; A.Timer = 1e6f; A.Body.Clip = null; if (Prop != null) { Object.Destroy(Prop); Prop = null; } }

            void Proposing()
            {
                switch (Step)
                {
                    case 1: Says(A, OneOf("I've been carrying this around for a month.", "Okay. I'm so nervous. Okay.", "I had a whole speech."), 2.4f); break;
                    case 2: Says(A, OneOf("Will you marry me?", "Marry me?"), 2.8f); foreach (var p in C.Within(A.P, 16)) if (p != A && p != B) C.Stops(p, Random.value < 0.4f ? Why.Film : Why.Stare, 4.5f, A.Body.A.transform, 1); break;
                    case 3: Says(B, Last = OneOf("Yes! Yes, of course, yes!", "Yes! Get up here!"), 3); foreach (var p in C.Within(A.P, 18)) if (p != A && p != B) C.Stops(p, Why.Cheer, Random.Range(3f, 4.5f), B.Body.A.transform); break;
                    default: Won = true; End(); break;
                }
            }

            void Splitting()
            {
                switch (Step)
                {
                    case 1: Says(A, OneOf("You said you'd call. You always say you'll call.", "I found the messages, okay?"), 3); break;
                    case 2: Says(B, OneOf("Can we not do this here?", "It's not what you think."), 3); foreach (var p in C.Within(A.P, 12)) if (p != A && p != B) C.Watch(p, B.Body.A.transform, 4); break;
                    case 3: Says(A, Last = OneOf("I'm done. Keep the couch.", "We're over. Don't follow me."), 3); break;
                    case 4:
                    {
                        // One of them walks. They aren't a couple any more.
                        A.With.Remove(B); B.Lead = null; A.Sort = B.Sort = Sort.Shopper; B.Next = 20; A.In = null; A.Body.Hands.Clear(); A.Body.Clip = null; A.Body.A.LookAt = null; A.Pace = 1.7f; A.Now = Doing.Walk;
                        B.Edge = A.Edge; B.Along = A.Along; break;
                    }
                    default: B.Way.Clear(); B.At = 0; B.Goal = null; B.Now = Doing.Walk; End(); break;
                }
            }

            /// Where the people in it stand and what their hands do.
            public void Move(Passer p, float dt)
            {
                var f = p.Body; var o = p == A ? B : A;
                switch (Kind)
                {
                    case Drama.Snatch when p == A: return;      // closing in: Snatching walks him
                    case Drama.Snatch:      // the one who was robbed: after him a few steps, then on the phone
                        if (Step == 1 && T < 4 && A != null && Flat(A.P - p.P) > 1.5f && Flat(p.P - At) < 8) { C.Move(p, A.P, 2.9f, dt); return; }
                        C.Clip(p, "idle"); C.Face(p, (Step >= 2 ? C.eye : A != null ? A.P : C.eye) - p.P, dt, 220); Hold(p, Step == 1 ? T < 7 ? Gesture.Kind.Point : Gesture.Kind.Call : Gesture.Kind.None); return;
                    case Drama.Fan: case Drama.Grudge:
                    {
                        var you = Avatar.Player; if (you == null) return; float d = Flat(you.position - p.P); var y = p.P.y;
                        if (Step == 0 || Kind == Drama.Grudge && d > 2.2f) { C.Move(p, you.position, Kind == Drama.Fan ? 2.7f : 1.9f, dt); p.P.y = Mathf.MoveTowards(y, you.position.y, dt); Hold(p, Gesture.Kind.None); return; }
                        C.Clip(p, "idle"); f.A.LookAt = you.position + Vector3.up * 1.6f;
                        if (Kind == Drama.Fan && Step == 1) { C.Face(p, -(you.position - p.P), dt, 200); Hold(p, T > 1 ? Gesture.Kind.Film : Gesture.Kind.None); f.A.LookAt = null; }      // back to you, phone up: both of you in the picture
                        else { C.Face(p, you.position - p.P, dt, 260); Hold(p, Kind == Drama.Fan ? Step == 2 ? Gesture.Kind.Wave : Gesture.Kind.None : Mathf.Repeat(T, 4) < 2 ? Gesture.Kind.Point : Gesture.Kind.Arms); }
                        return;
                    }
                    case Drama.LostDog:
                        C.Clip(p, "idle"); if (Dog.Owner == null) { p.Yaw += Mathf.Sin(T * 0.7f) * 50 * dt; Hold(p, Mathf.Repeat(T, 9) < 3.5f ? Gesture.Kind.Wave : Gesture.Kind.None); } else C.Face(p, Dog.transform.position - p.P, dt, 200); return;
                    case Drama.Proposal:
                    {
                        if (p == A) { C.Clip(p, "idle"); C.Face(p, B.P - p.P, dt, 220); f.Pose.Crouch = Mathf.MoveTowards(f.Pose.Crouch, Step >= 1 && Step < 3 ? 1.1f : 0, dt * 1.6f); Hold(p, Step >= 1 && Step < 3 ? Gesture.Kind.Cup : Gesture.Kind.None); }
                        else
                        {
                            var spot = A.P + Quaternion.Euler(0, A.Yaw, 0) * Vector3.forward * (Step >= 3 ? 0.55f : 0.95f); spot.y = p.P.y; if (Flat(spot - p.P) > 0.12f) { C.Move(p, spot, 1.1f, dt); return; }
                            C.Face(p, A.P - p.P, dt, 240); C.Clip(p, Step == 3 && T < 8.4f ? "victory" : "idle"); Hold(p, Gesture.Kind.None);
                        }
                        f.A.LookAt = o.P + Vector3.up * (o.Body.Pose.Crouch > 0.5f ? 1.1f : 1.6f); return;
                    }
                    case Drama.Breakup:
                        C.Clip(p, "idle"); if (Step < 4) { C.Face(p, o.P - p.P, dt, 240); f.A.LookAt = o.P + Vector3.up * 1.6f; bool talks = Step % 2 == (p == A ? 1 : 0); Hold(p, talks ? Gesture.Kind.Talk : Gesture.Kind.Arms); }
                        else { f.A.LookAt = p.P + Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward * 1.5f; Hold(p, T < 14 ? Gesture.Kind.None : Gesture.Kind.Text); }
                        return;
                }
            }
        }

        static string OneOf(params string[] of) => of[Random.Range(0, of.Length)];

        /// Off to somewhere a good way from here.
        void Run(Passer p, Vector3 from)
        {
            WalkNet.Place best = null; float top = -1;
            foreach (var c in near) { if (c.K == WalkNet.Kind.Bench || c.K == WalkNet.Kind.Stop) continue; float d = Flat(c.Door - from); float s = d + Random.Range(0f, 25f); if (d > 40 && s > top) { top = s; best = c; } }
            if (best == null) return;
            p.Goal = best; p.Here = null; p.Asked = true; p.Edge = net.Nearest(p.P, 40, out p.Along); asking.Enqueue(p);
        }

        /// Somewhere a loose dog could trot to.
        internal Vector3? Stray(Vector3 round, float reach)
        {
            for (int k = 0; k < 10; k++) { int e = nearEdges.Count > 0 ? nearEdges[Random.Range(0, nearEdges.Count)] : -1; if (e < 0) return null; var q = net.On(e, Random.value); if (Flat(q - round) < reach) return q; }
            return null;
        }

        /// Starts something, if the right people are around. Null when they aren't.
        internal Moment Begin(Drama kind, System.Action<Passer, string, float> says)
        {
            if (moment != null || gone || net == null || !MovedIn) return null;
            var m = new Moment { Kind = kind, C = this, Says = says };
            bool Good(Passer p, float from, float to) { float d = Flat(p.P - eye); return p.Who == null && Free(p) && p.Now == Doing.Walk && !p.OnRoad && d > from && d < to && p.At < p.Way.Count && p.Way[p.At].Via >= 0 && !net.Edges[p.Way[p.At].Via].Crossing; }
            switch (kind)
            {
                case Drama.Snatch:
                    m.B = strangers.Find(p => Good(p, 8, 32) && p.With.Count == 0 && p.Pram == null && p.Dog == null && p.Sort != Sort.Jogger && p.Body.A.Model.Contains("Female") && InView(p.P, 40) && p.Goal != null && Flat(p.Goal.Door - p.P) > 24);      // not about to step inside
                    if (m.B == null) return null;
                    foreach (var p in strangers) if (p != m.B && Good(p, 6, 55) && p.With.Count == 0 && p.Pram == null && p.Dog == null && !p.Bag && !p.Body.A.Model.Contains("Female") && !p.Body.A.Model.StartsWith("Suit") && (m.A == null || Flat(p.P - m.B.P) < Flat(m.A.P - m.B.P))) m.A = p;
                    if (m.A == null || Flat(m.A.P - m.B.P) > 26) return null;
                    m.Prop = StreetThings.Purse(m.A.Body.A.transform); m.Prop.SetActive(false); foreach (var t in m.A.Body.A.GetComponentsInChildren<Transform>(true)) if (t.name == "Fist.R") m.Hand = t;
                    break;
                case Drama.Proposal: case Drama.Breakup:
                    m.A = strangers.Find(p => Good(p, 7, 34) && p.Sort == Sort.Couple && p.With.Count == 1 && p.With[0].Body != null && p.With[0].Now != Doing.Inside && InView(p.P, 45));
                    if (m.A == null) return null;
                    m.B = m.A.With[0]; foreach (var p in new[] { m.A, m.B }) { p.Body.Hands.Clear(); p.Body.Clip = null; }
                    break;
                case Drama.Fan: case Drama.Grudge:
                    m.A = strangers.Find(p => Good(p, kind == Drama.Fan ? 4 : 10, kind == Drama.Fan ? 18 : 40) && p.With.Count == 0 && p.Pram == null && p.Dog == null && !p.Bag && p.Sort != Sort.Jogger && (kind == Drama.Fan || !p.Body.A.Model.Contains("Female")));
                    if (m.A == null) return null;
                    m.A.Body.Hands.Clear(); break;
                case Drama.Wallet:
                    m.A = strangers.Find(p => Good(p, 3, 26) && p.With.Count == 0 && p.Pram == null && p.Sort != Sort.Jogger && InView(p.P, 45) && Open(p.P) && Vector3.Dot((p.P - eye).normalized, Quaternion.Euler(0, p.Yaw, 0) * Vector3.forward) > -0.4f);
                    if (m.A == null) return null;
                    m.At = m.A.P; m.Prop = StreetThings.Wallet(transform); m.Prop.transform.SetPositionAndRotation(m.At + Vector3.up * 0.012f, Quaternion.Euler(0, Random.value * 360, 0));
                    break;
                case Drama.LostDog:
                    m.A = strangers.Find(p => Good(p, 9, 34) && p.With.Count == 0 && p.Pram == null && p.Dog == null && p.Sort != Sort.Jogger); if (m.A == null) return null;
                    m.At = m.A.P; var spot = Stray(m.At, 24); if (spot == null) return null;
                    bool small = Random.value < 0.5f; m.Dog = Pup.Spawn(transform, small ? "ShibaInu" : "Husky", "lost dog", Shapes.Hex(small ? "#FFFFFF" : "#F2E2C4"), spot.Value, small ? 0.95f : 1.1f); m.Dog.Roam = spot;
                    m.A.Body.Hands.Clear(); break;
            }
            foreach (var p in new[] { m.A, m.B }) if (p != null) p.In = kind == Drama.Wallet ? null : m;
            moment = m; return m;
        }

        /// Room to stand there: no planter, sign or wall in the way (people don't count).
        static bool Open(Vector3 at) { foreach (var c in Physics.OverlapSphere(at + Vector3.up * 0.95f, 0.45f, ~0, QueryTriggerInteraction.Ignore)) if (c.GetComponentInParent<Avatar>() == null) return false; return true; }

        void HoldProp() { var m = moment; if (m != null && m.Kind == Drama.Snatch && m.Prop != null && m.Hand != null) m.Prop.transform.SetPositionAndRotation(m.Hand.position - Vector3.up * 0.05f, m.A.Body.A.transform.rotation * Quaternion.Euler(0, 90, 0)); }
    }
}
