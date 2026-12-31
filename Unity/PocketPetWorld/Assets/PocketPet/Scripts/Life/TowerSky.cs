using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What the tower is in charge of: every plane near one airport, on the ground and in the air, what each may be told, and what
    /// happens when it's told the wrong thing. No pictures and no words in here, so it can be run and tested by itself; Life.Tower
    /// draws it, speaks for it and pays for it. The same rules run the assistant beside you and the controllers you hire.
    public class TowerSky
    {
        /// Along: the landing or takeoff run from Start on. Strip: which piece of concrete it is, since 36 and 18 are the same one.
        public class Run { public string Name; public Vector3 Start, End; public int Strip; public float Mark = 130; public Vector3 Way => (End - Start).normalized; public float Long => (End - Start).magnitude; }
        public class Gate { public string Name; public Vector3 At; public float Yaw; public Flight Who; public Vector3 Way => Spin(Yaw, Vector3.forward); }

        public abstract class Field
        {
            public string Name; public Vector3 Eye; public readonly List<Run> Runs = new List<Run>(); public readonly List<Gate> Gates = new List<Gate>(); public int Flow, Flows = 1; public float Side = 1, Brake = 5, Pull = 5;
            public abstract Run Land { get; } public abstract Run Leave { get; }
            /// Tail first from the gate until she's pointing the right way on the taxiway, then up to the line, then onto the runway.
            public abstract List<Vector3> Push(Gate g); public abstract List<Vector3> Out(Gate g); public abstract List<Vector3> LineUp(Run r);
            /// Off the runway to where her tail's clear of it, and from there to a gate.
            public abstract List<Vector3> Off(Run r, Vector3 from); public abstract List<Vector3> In(Vector3 from, Gate g);
        }

        /// One long runway you can use from either end, and one taxiway beside it. There's no room to pass on it, so everybody goes round the same way: off at the far end, back past the gates, out at the near end.
        public class Eastgate : Field
        {
            const float X = 1728, T = 1690; static Vector3 V(float x, float z) => new Vector3(x, 0, z);
            public Eastgate() { Name = "Eastgate"; Flows = 2; Eye = new Vector3(1600, 32.2f, 1046); Runs.Add(new Run { Name = "36", Start = V(X, 664), End = V(X, 2164) }); Runs.Add(new Run { Name = "18", Start = V(X, 2164), End = V(X, 664) }); for (int i = 0; i < 7; i++) Gates.Add(new Gate { Name = "" + (i + 1), At = V(1631.6f, 740 + i * 40), Yaw = 270 }); for (int i = 0; i < 4; i++) Gates.Add(new Gate { Name = "N" + (i + 1), At = V(1625.6f, 1580 + i * 45), Yaw = 270 }); }
            public override Run Land => Runs[Flow]; public override Run Leave => Runs[Flow]; float Goes => Flow == 0 ? -1 : 1; float Door(Gate g) => Flow == 0 ? 690 : 1790;
            float Way(Gate g) => Mathf.Sign(Door(g) - g.At.z);
            public override List<Vector3> Push(Gate g) => new List<Vector3> { g.At, V(T, g.At.z), V(T, g.At.z - Way(g) * 46) };
            public override List<Vector3> Out(Gate g) => new List<Vector3> { V(T, g.At.z - Way(g) * 46), V(T, Door(g) - Way(g) * 36) };
            public override List<Vector3> LineUp(Run r) { float z = Flow == 0 ? 690 : 1790, w = -Goes; return new List<Vector3> { V(T, z + w * 36), V(T, z), V(X, z), V(X, z + w * 26) }; }
            public override List<Vector3> Off(Run r, Vector3 from) { float best = r.Way.z > 0 ? 1790 : 690; int room = 0; foreach (var g in Gates) if (g.At.z < 1100 && g.Who == null) room++; if (r.Way.z > 0 && from.z < 1530 && room > 2) best = from.z < 1306 ? 1330 : 1556; if (r.Way.z > 0 && from.z > 1760) best = from.z > 1950 ? 2140 : 1980; return new List<Vector3> { from, V(X, best), V(T - 5, best) }; }
            public override List<Vector3> In(Vector3 from, Gate g) { float s = Mathf.Sign(g.At.z - from.z); return Mathf.Abs(g.At.z - from.z) < 30 ? new List<Vector3> { from, V(T - 22, g.At.z), g.At } : new List<Vector3> { from, V(T - 5.5f, from.z), V(T - 5.5f, from.z + s * 24), V(T, from.z + s * 40), V(T, g.At.z), g.At }; }
        }

        /// Two short runways either side of the concourses: down on the west one, off from the east one, and lanes between.
        public class Maple : Field
        {
            const float W = -101, E = 701, S = 828, N = 1184, Tw = -48, Te = 648, Top = 1170; static readonly float[] Lanes = { 826, 937, 1083 }; static Vector3 V(float x, float z) => new Vector3(x, 0, z);
            public Maple(IEnumerable<(Vector3 at, float yaw, string gate)> gates)
            {
                Name = "Maple"; Side = -1; Brake = 6.8f; Pull = 7.4f; Eye = new Vector3(560, 49.8f, 1160); Runs.Add(new Run { Name = "35 Left", Start = V(W, S), End = V(W, N), Strip = 0, Mark = 40 }); Runs.Add(new Run { Name = "17 Left", Start = V(E, N), End = V(E, S), Strip = 1 });
                foreach (var g in gates) { var at = new Vector3(g.at.x, 0, g.at.z); float l = Lane(at); if (Mathf.Abs(l - at.z) > 22 && Mathf.Abs(l - at.z) < 78 && at.x > 60 && at.x < 540) Gates.Add(new Gate { Name = g.gate, At = at, Yaw = g.yaw }); }
            }
            static float Lane(Vector3 at) { float best = Lanes[0]; foreach (float l in Lanes) if (Mathf.Abs(l - at.z) < Mathf.Abs(best - at.z)) best = l; return best; }
            public override Run Land => Runs[0]; public override Run Leave => Runs[1];
            public override List<Vector3> Push(Gate g) { float l = Lane(g.At); return new List<Vector3> { g.At, V(g.At.x, l), V(g.At.x - 46, l) }; }
            public override List<Vector3> Out(Gate g) { float l = Lane(g.At); return new List<Vector3> { V(g.At.x - 46, l), V(Te, l), V(Te, Top - 34) }; }
            public override List<Vector3> LineUp(Run r) => new List<Vector3> { V(Te, Top - 34), V(Te, Top), V(E, Top), V(E, Top - 26) };
            public override List<Vector3> Off(Run r, Vector3 from) => new List<Vector3> { from, V(W, Top), V(Tw - 8, Top) };
            public override List<Vector3> In(Vector3 from, Gate g) { float l = Lane(g.At); return new List<Vector3> { from, V(Tw, Top), V(Tw, l), V(g.At.x, l), g.At }; }
        }

        // ---------- A plane ----------

        public enum Do { Coming, Rolling, Off, Clear, TaxiIn, Parked, Ready, Push, TaxiOut, Short, LineUp, Lined, Takeoff, Gone, Wreck }
        public enum Order { Land, GoAround, Orbit, Resume, Slower, Faster, Push, Taxi, Hold, Move, LineUp, TakeOff, Abort, Gate, SayAgain, GreenLight, RedLight, GearDown, GearUp, Wake, Priority }
        public enum Quirk { None, Fuel, Sick, Mishears, NoRadio, Gear, Asleep, Vip, Argues, First }

        public class Flight
        {
            public string Id, Call, Kind, Tail; public int Slot, Voice; public bool Mine, Small; public Do Now; public Quirk Q; public int Truth; public float Half = 17, Length = 39;
            public Vector3 At; public float Yaw, Pitch, Bank, V, Want; public List<Vector3> Path; public List<float> Along; public float D; public bool Back;
            public bool Cleared, Orbiting, Stopped, Told, Emergency, Known, Low, Close; public float OrbitA, Slow = 1, Wait, Asked, Fuel = 9999, Late, Since, Quiet; public Run On; public Gate Gate;
            public Order? Next; public float NextAt; public Gate NextGate; public bool Wrong; public Vector3 OrbitC; public int Rounds, Naps; public float Up, UpTo;
            public bool Air => At.y > 1; public float Left => Path == null ? 0 : Along[Along.Count - 1] - D; public bool Moving => V > 0.5f;
            public bool OnStrip => Now == Do.Rolling || Now == Do.LineUp && D > 24 || Now == Do.Lined || Now == Do.Takeoff && At.y < 60 || Now == Do.Off && (Path == null || Left > 14) || Now == Do.Wreck;
        }

        /// A plane the pictures already have: the rules only send out ones from this list, when there is one.
        public class Slot { public int I; public string Id, Line, Call, Tail; public bool Small, Mine, Used; public float Half = 17, Length = 39; }
        public readonly List<Slot> Pool = new List<Slot>();

        public enum Talk { Inbound, WantLand, Final, WantGate, WantPush, AtLine, Readback, Refuse, GoingAround, NoRunway, Landed, Airborne, Docked, Bored, Angry, NoseToNose, NearMiss, StoppedShort, TooClose, Crash, Fuel, FuelOut, Sick, WrongTurn, GearAsk, GearLook, Belly, Awake, Vip, Animal, AnimalGone, Wind, Wake, BlockedWarning, Resumed }

        public readonly Field F; public readonly List<Flight> All = new List<Flight>(); public Action<Flight, Talk> Say = (f, t) => { }; public float Clock, Score = 100, Pay, NextIn = 3, Until = 420, AnimalFor, AnimalNext = 1e9f, Wind, WindTo, WindNext = 1e9f; public Vector3 AnimalAt; public int Landed, Left, Misses, Crashes, Around, Most = 3, Late; public bool Ground, Runway, Sky = true, Events = true, Closed, Night, Quiet; public string Kinds = "";
        public readonly System.Random R; float step;
        public TowerSky(Field f, int seed) { F = f; R = new System.Random(seed); }
        public float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a); bool Luck(float p) => R.NextDouble() < p;
        public int Busy => All.FindAll(f => f.Now != Do.Parked && f.Now != Do.Gone).Count;

        // ---------- Paths ----------

        /// Turned round by this many degrees, clockwise from above.
        public static Vector3 Spin(float yaw, Vector3 v) { float a = yaw * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s); }

        /// Corners cut with curves, and how far along each point is.
        static void Lay(Flight f, List<Vector3> p, float round)
        {
            var o = new List<Vector3> { p[0] }; for (int i = 1; i < p.Count - 1; i++) { float r = Mathf.Min(round, Mathf.Min((p[i] - p[i - 1]).magnitude, (p[i + 1] - p[i]).magnitude) * 0.5f); if (r < 0.5f) { o.Add(p[i]); continue; } var a = p[i] + (p[i - 1] - p[i]).normalized * r; var b = p[i] + (p[i + 1] - p[i]).normalized * r; for (int s = 0; s <= 8; s++) { float t = s / 8f; o.Add(Vector3.Lerp(Vector3.Lerp(a, p[i], t), Vector3.Lerp(p[i], b, t), t)); } }
            o.Add(p[p.Count - 1]); f.Path = o; f.Along = new List<float> { 0 }; for (int i = 1; i < o.Count; i++) f.Along.Add(f.Along[i - 1] + (o[i] - o[i - 1]).magnitude); f.D = 0;
        }
        static Vector3 On(Flight f, float d)
        {
            var l = f.Along; int n = l.Count; if (d <= 0) return f.Path[0]; if (d >= l[n - 1]) return f.Path[n - 1]; int lo = 0, hi = n - 1; while (hi - lo > 1) { int m = (lo + hi) / 2; if (l[m] <= d) lo = m; else hi = m; } float gap = l[hi] - l[lo]; return gap < 0.001f ? f.Path[hi] : Vector3.Lerp(f.Path[lo], f.Path[hi], (d - l[lo]) / gap);
        }
        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        /// Down a slope to the mark, from this far out.
        List<Vector3> Final(Run r, float from) { var w = r.Way; var mark = r.Start + w * r.Mark; const float Slope = 0.078f; return new List<Vector3> { mark - w * from + Vector3.up * from * Slope, mark - w * 60 + Vector3.up * 3.2f, mark }; }

        void Approach(Flight f, bool far)
        {
            var r = F.Land; f.On = r; f.Now = Do.Coming; f.Cleared = false; f.Orbiting = false; f.Told = false; var w = r.Way; var side = new Vector3(w.z, 0, -w.x) * F.Side * (r.Way.z > 0 ? 1 : -1); var p = Final(r, 1900); int way = R.Next(3); if (way == 0) p.Insert(0, r.Start - w * 3900 + Vector3.up * 330); else { p.Insert(0, r.Start - w * (way == 1 ? 1900 : 2300) + side * 750 + Vector3.up * 260); p.Insert(0, r.Start - w * (way == 1 ? 500 : 3000) + side * (way == 1 ? 1500 : 2300) + Vector3.up * 350); } Lay(f, p, 420); f.At = f.Path[0]; f.V = f.Small ? 50 : 62;
        }

        void Round(Flight f, bool own)
        {
            if (f.Now != Do.Coming) return; f.Rounds++; Around++; f.Cleared = false; f.Orbiting = false; f.Told = false; f.Close = false; var r = F.Land; f.On = r; var w = r.Way; var side = new Vector3(w.z, 0, -w.x) * F.Side * (w.z > 0 ? 1 : -1); bool tight = f.Emergency; var p = tight ? new List<Vector3> { f.At, f.At + w * 300 + Vector3.up * 40, f.At + w * 800 + side * 300 + Vector3.up * 110, f.At + w * 500 + side * 620 + Vector3.up * 130, r.Start - w * 900 + side * 620 + Vector3.up * 130 } : new List<Vector3> { f.At, f.At + w * 300 + Vector3.up * 30, r.End + w * 350 + Vector3.up * 200, r.End + w * 500 + side * 900 + Vector3.up * 260, r.Start - w * 1300 + side * 900 + Vector3.up * 240 }; var fin = Final(r, tight ? 1000 : 1500); p.AddRange(fin); Lay(f, p, tight ? 240 : 380); f.V = Mathf.Max(f.V, 60); Say(f, own ? Talk.GoingAround : Talk.Readback);
        }

        // ---------- Who comes ----------

        static readonly (string id, bool small)[] Fly = { ("737", false), ("737", false), ("a320", false), ("e175", false), ("atr72", false), ("max8", false), ("a321", false), ("a220", false), ("crj7", false), ("dash8", false), ("cj4", true), ("lear45", true), ("kingair", true), ("caravan", true), ("sr22", true), ("pc12", true), ("sf50", true), ("baron", true) };
        static readonly string[] Lines = { "Maple", "Skyline", "Aurelia", "Nordvind", "Eastgate" }; int made;

        string Letters() => "November " + R.Next(1, 10) + R.Next(10) + (char)('A' + R.Next(26));

        Flight Make(bool arrives, Gate g)
        {
            Flight f; if (Pool.Count > 0) { var free = Pool.FindAll(p => !p.Used); if (free.Count == 0) return null; var p1 = free[R.Next(free.Count)]; p1.Used = true; f = new Flight { Id = p1.Id, Small = p1.Small, Slot = p1.I, Mine = p1.Mine, Tail = p1.Tail, Half = p1.Half, Length = p1.Length, Call = p1.Call ?? (p1.Small ? Letters() : p1.Line + " " + R.Next(11, 990)) }; }
            else { var pick = Fly[R.Next(Fly.Length)]; if (R.Next(3) == 0) pick = Fly[R.Next(4)]; f = new Flight { Id = pick.id, Small = pick.small, Slot = -1 }; f.Call = pick.small ? Letters() : Lines[R.Next(Lines.Length)] + " " + R.Next(11, 990); f.Half = f.Small ? 8 : f.Id is "atr72" or "dash8" or "crj7" ? 14 : 17; f.Length = f.Small ? 14 : f.Id is "e175" or "crj7" or "dash8" ? 32 : f.Id == "atr72" ? 27 : f.Id == "a321" ? 44 : 38; }
            f.Voice = made++; f.Truth = R.Next(60);
            if (Events && Luck(0.24f)) f.Q = arrives ? (Quirk)new[] { 1, 1, 2, 3, 4, 5, 7, 8, 9 }[R.Next(9)] : (Quirk)new[] { 3, 4, 6, 6, 7, 8, 9 }[R.Next(7)]; if (All.Exists(x => x.Q == f.Q && x.Q != Quirk.None && x.Now != Do.Gone && x.Now != Do.Parked)) f.Q = Quirk.None;
            if (arrives) { Approach(f, true); if (f.Q == Quirk.Fuel) f.Fuel = Rnd(185, 290); if (f.Q == Quirk.Sick) f.Fuel = 9999; } else { f.Gate = g; g.Who = f; f.At = g.At; f.Yaw = g.Yaw; f.Now = Do.Parked; f.Wait = Rnd(2, 25); } All.Add(f); return f;
        }

        /// How it is when you sit down: some at their gates, somebody a few miles out.
        public void Open(int parked) { for (int i = 0; i < parked; i++) { var free = F.Gates.FindAll(g => g.Who == null); if (free.Count < 3) break; Make(false, free[R.Next(free.Count)]); } if (Events) { AnimalNext = Rnd(90, 700); WindNext = F.Flows > 1 ? Rnd(100, 500) : 1e9f; } }

        void Come(float dt)
        {
            if (Closed || Clock > Until || (NextIn -= dt) > 0) return; int live = Busy; if (live >= Most) { NextIn = Rnd(3, 9); return; } NextIn = Rnd(5, 38) * (live < Most / 2 ? 0.5f : 1);
            // Somebody at a gate gets going, or somebody new shows up over the horizon.
            var free = F.Gates.FindAll(g => g.Who == null); int coming = All.FindAll(f => f.Now <= Do.TaxiIn).Count, sky = All.FindAll(f => f.Now == Do.Coming).Count; var idle = All.FindAll(f => f.Now == Do.Parked && f.Wait > 40); if (idle.Count > 0 && Luck(0.45f)) idle[R.Next(idle.Count)].Wait = Rnd(1, 6); else if (sky < 2 + Most / 4 && coming + 1 < free.Count && !All.Exists(f => f.Now == Do.Coming && f.D < 500)) Make(true, null); else NextIn = 4;
        }

        // ---------- What you may tell them ----------

        public List<Order> Can(Flight f)
        {
            var l = new List<Order>(); if (f == null || f.Now == Do.Gone || f.Now == Do.Wreck) return l; if (f.Next != null) { if (Mine(f)) l.Add(Order.SayAgain); return l; } if (f.Q == Quirk.NoRadio && f.Known) { if (f.Now == Do.Coming && !f.Cleared || f.Now == Do.Short || f.Now == Do.Clear) l.Add(Order.GreenLight); if (f.Now == Do.Coming || f.Moving && !f.Air) l.Add(Order.RedLight); if (l.Count > 0) return l; }
            if (f.Low) { if (Runway) return l; l.Add(Order.GearDown); l.Add(Order.GearUp); return l; } if (f.Q == Quirk.Asleep && f.Naps > 0) { if (Runway) return l; l.Add(Order.Wake); return l; }
            switch (f.Now)
            {
                case Do.Coming: if (!f.Cleared && !Runway) l.Add(Order.Land); if (!Runway) l.Add(Order.GoAround); if (Sky) { l.Add(f.Orbiting ? Order.Resume : Order.Orbit); if (f.Slow > 0.9f) l.Add(Order.Slower); if (f.Slow < 1.1f) l.Add(Order.Faster); } break;
                case Do.Clear: if (!Ground) l.Add(Order.Gate); break;
                case Do.TaxiIn: case Do.TaxiOut: if (!Ground) l.Add(f.Stopped ? Order.Move : Order.Hold); break;
                case Do.Ready: if (!Ground) l.Add(Order.Push); break;
                case Do.Short: if (!Runway) { l.Add(Order.TakeOff); l.Add(Order.LineUp); } break;
                case Do.LineUp: case Do.Lined: if (!Runway) l.Add(Order.TakeOff); break;
                case Do.Takeoff: if (!Runway && f.At.y < 0.5f && f.V < 45) l.Add(Order.Abort); break;
            }
            return l;
        }

        /// Whether it's yours to talk to, or the one beside you has it.
        public bool Mine(Flight f) => f.Now is Do.Ready or Do.Push or Do.Clear or Do.TaxiIn or Do.TaxiOut ? !Ground : f.Now == Do.Coming ? !Runway || Sky : !Runway;
        /// Waiting for a word from you.
        public bool Needs(Flight f)
        {
            if (f.Next != null || !Mine(f)) return false; if (f.Low) return !Runway; if (f.Q == Quirk.Asleep && f.Naps > 0) return !Runway; return f.Now is Do.Ready or Do.Clear or Do.Short || f.Stopped || f.Now == Do.Lined && !f.Cleared || f.Now == Do.Coming && !f.Cleared && !f.Orbiting && !Runway && f.Left < 1900;
        }

        /// Told. They say it back first, and some of them say it back wrong.
        public void Tell(Flight f, Order o, Gate g = null)
        {
            if (o == Order.SayAgain) { f.Next = null; f.Wrong = false; f.Q = f.Q == Quirk.Mishears ? Quirk.None : f.Q; Say(f, Talk.Resumed); return; } if (f.Q == Quirk.NoRadio && !(o is Order.GreenLight or Order.RedLight)) { f.Known = true; Say(f, Talk.Refuse); return; }
            f.Wait = 0; f.Asked = 0; f.Wrong = false; f.Next = o; f.NextGate = g; f.NextAt = Clock + Rnd(1.1f, 2.4f); if (f.Q == Quirk.Mishears) { Order? bad = o == Order.LineUp ? Order.TakeOff : o == Order.Orbit ? Order.Land : o == Order.GoAround ? Order.Land : o == Order.Hold ? Order.Move : (Order?)null; if (o == Order.Gate && g != null) { var other = F.Gates.FindAll(x => x != g && x.Who != null && x.Who != f); if (other.Count > 0) { f.NextGate = other[R.Next(other.Count)]; f.Wrong = true; } } else if (bad != null) { f.Next = bad; f.Wrong = true; } if (f.Wrong) { f.NextAt = Clock + 5.5f; } }
            Say(f, Talk.Readback);
        }

        void Obey(Flight f)
        {
            var o = f.Next.Value; var g = f.NextGate; f.Next = null; f.NextGate = null; if (f.Wrong) { f.Wrong = false; f.Q = Quirk.None; }
            switch (o)
            {
                case Order.Land: if (f.Now == Do.Coming) { f.Cleared = true; f.Orbiting = false; } break;
                case Order.GreenLight: if (f.Now == Do.Coming) { f.Cleared = true; f.Orbiting = false; } else if (f.Now == Do.Short) { f.Now = Do.LineUp; f.Cleared = true; Lay(f, F.LineUp(f.On), 17); } else if (f.Now == Do.Clear) { var free = F.Gates.Find(x => x.Who == null); if (free != null) Into(f, free); } break;
                case Order.RedLight: if (f.Now == Do.Coming) Round(f, false); else f.Stopped = true; break;
                case Order.GoAround: if (f.Now == Do.Coming && f.Fuel < 105) { Say(f, Talk.Refuse); break; } Round(f, true); break;
                case Order.Orbit: if (f.Now == Do.Coming && f.At.y > 45) { f.Orbiting = true; f.Cleared = false; f.OrbitC = f.At + Spin(f.Yaw, new Vector3(F.Side * 330, 0, 0)); f.OrbitA = 0; } break;
                case Order.Resume: f.Told = true; break;       // finishes the circle first
                case Order.Slower: f.Slow = Mathf.Max(0.78f, f.Slow - 0.16f); break;
                case Order.Faster: f.Slow = Mathf.Min(1.22f, f.Slow + 0.16f); break;
                case Order.Push: if (f.Now == Do.Ready) { f.Now = Do.Push; f.Back = true; Lay(f, F.Push(f.Gate), 24); f.On = F.Leave; } break;
                case Order.Hold: f.Stopped = true; break;
                case Order.Move: f.Stopped = false; break;
                case Order.LineUp: if (f.Now == Do.Short) { f.Now = Do.LineUp; f.Cleared = false; Lay(f, F.LineUp(f.On), 17); } break;
                case Order.TakeOff: if (f.Now == Do.Short) { f.Now = Do.LineUp; f.Cleared = true; Lay(f, F.LineUp(f.On), 17); } else if (f.Now == Do.LineUp) f.Cleared = true; else if (f.Now == Do.Lined) Go(f); break;
                case Order.Abort: if (f.Now == Do.Takeoff && f.At.y < 0.5f) { f.Now = Do.Rolling; f.Late += 60; } break;
                case Order.Gate: if (f.Now == Do.Clear) Into(f, g ?? F.Gates.Find(x => x.Who == null)); break;
                case Order.GearDown: case Order.GearUp: { bool down = f.Truth % 2 == 0; f.Low = false; f.Q = Quirk.None; f.Known = o == Order.GearDown != down; if (!down && o == Order.GearUp) f.Emergency = true; Score += f.Known ? -8 : 4; f.Truth = down ? 2 : 1; f.Close = !down; } break;     // Close: she'll land on her belly
                case Order.Wake: f.Naps--; if (f.Naps <= 0) { f.Q = Quirk.None; Say(f, Talk.Awake); } break;
            }
        }

        void Into(Flight f, Gate g) { if (g == null) { Say(f, Talk.Refuse); return; } if (g.Who != null) { f.Gate = null; f.NextGate = null; Score -= 5; Say(f, Talk.WrongTurn); return; } g.Who = f; f.Gate = g; f.Now = Do.TaxiIn; f.Stopped = false; Lay(f, F.In(f.At, g), 21); }
        void Go(Flight f) { f.Now = Do.Takeoff; f.Since = 0; var r = f.On; var w = r.Way; Lay(f, new List<Vector3> { f.At, f.At + w * (r.Long * 0.62f), f.At + w * (r.Long * 0.62f + 900) + Vector3.up * 130, f.At + w * (r.Long * 0.62f + 2100) + Vector3.up * 330 + new Vector3(w.z, 0, -w.x) * F.Side * 500 }, 260); }

        // ---------- Time ----------

        public void Tick(float dt) { step += Mathf.Min(dt, 0.5f); while (step >= 0.1f) { step -= 0.1f; One(0.1f); } }

        void One(float dt)
        {
            Clock += dt; Come(dt); Weather(dt); if (Ground || Runway || !Sky) Help(dt); for (int i = 0; i < All.Count; i++) Fly1(All[i], dt); Apart(); foreach (var f in All) if (f.Now == Do.Gone) { foreach (var p in Pool) if (p.I == f.Slot) p.Used = false; if (f.Gate != null && f.Gate.Who == f) f.Gate.Who = null; } All.RemoveAll(f => f.Now == Do.Gone);
        }

        void Weather(float dt)
        {
            if ((WindNext -= dt) <= 0) { WindNext = Rnd(160, 600); WindTo = Wind > 0 ? -Rnd(5, 12) : Rnd(5, 12); } if (Mathf.Abs(WindTo) > 0.1f && Wind != WindTo) { float was = Wind; Wind = Mathf.MoveTowards(Wind, WindTo, dt * 0.35f); if (Tailwind >= 5 && (F.Flow == 0 ? was : -was) < 5) Say(null, Talk.Wind); }
            if (AnimalFor > 0) { AnimalFor -= dt; if (AnimalFor <= 0) Say(null, Talk.AnimalGone); } else if ((AnimalNext -= dt) <= 0) { AnimalNext = Rnd(220, 900); AnimalFor = Rnd(35, 80); var r = F.Land; AnimalAt = r.Start + r.Way * r.Long * Rnd(0.3f, 0.6f); Say(null, Talk.Animal); }
        }
        /// How hard the wind pushes from behind on the runway you're using. Wind blows toward the north when it's positive.
        public float Tailwind => F.Flows < 2 ? 0 : F.Flow == 0 ? Wind : -Wind;
        /// Somebody drives out there with a horn.
        public void Shoo() { if (AnimalFor > 7) AnimalFor = Rnd(3.5f, 7); }
        /// The other end of the runway. Whoever's already on the way in goes round and joins again.
        /// Somebody you know is on the way down to this end: the wind can wait.
        public Func<bool> Coming = () => false;
        public bool Turn() { if (F.Flows < 2 || Coming() || All.Exists(f => f.Now is Do.Push or Do.TaxiOut or Do.Short or Do.LineUp or Do.Lined || f.Now == Do.Takeoff && f.At.y < 60 || f.Now == Do.Rolling)) return false; F.Flow = 1 - F.Flow; foreach (var f in All) if (f.Now == Do.Coming) Approach2(f); return true; }
        void Approach2(Flight f) { var r = F.Land; f.On = r; f.Cleared = f.Orbiting = f.Told = false; var w = r.Way; var out1 = new Vector3(F.Side, 0, 0); var p = new List<Vector3> { f.At, f.At + Spin(f.Yaw, Vector3.forward) * 260 + Vector3.up * Mathf.Max(20, 230 - f.At.y), (r.Start + r.End) / 2 + out1 * 1200 + Vector3.up * 270, r.Start - w * 1300 + out1 * 1000 + Vector3.up * 240 }; p.AddRange(Final(r, 1500)); Lay(f, p, 380); }

        bool Taken(Run r, Flight but) => All.Exists(f => f != but && f.OnStrip && f.On != null && f.On.Strip == r.Strip) || Guest != null && Guest(r); /// Somebody real, flying their own plane, has the runway.
        public Func<Run, bool> Guest; public bool Blocked(Run r) => AnimalFor > 0 && r.Strip == F.Land.Strip;

        void Fly1(Flight f, float dt)
        {
            if (f.Next != null && Clock >= f.NextAt) Obey(f); f.Since += dt; if (f.Now == Do.Gone || f.Now == Do.Wreck) return;
            float want = 0, pull = 3; switch (f.Now)
            {
                case Do.Parked: f.Wait -= dt; if (f.Wait <= 0 && !Closed && Clock < Until + 40) { f.Now = Do.Ready; f.Wait = 0; f.Since = 0; Ask(f, Talk.WantPush); if (f.Q == Quirk.Vip) Say(f, Talk.Vip); } return;
                case Do.Ready: case Do.Short: case Do.Lined: case Do.Clear: Waits(f, dt); if (f.Now == Do.Lined && f.Cleared) Go(f); f.V = 0; return;
                case Do.Coming: Air1(f, dt); return;
                case Do.Rolling: want = f.On.Strip == 0 && F is Maple && f.Left > 60 ? 14 : 11; pull = F.Brake; if (f.At.y > 0) f.At.y = Mathf.Max(0, f.At.y - dt * 3); f.V = Mathf.MoveTowards(f.V, want, pull * (f.Close ? 1.3f : 1) * dt); f.At += f.On.Way * f.V * dt; f.Pitch = Mathf.MoveTowards(f.Pitch, 0, dt * 4); if (f.Close && f.V < 12) { f.V = 0; f.Now = Do.Off; f.Path = null; Belly(f); return; } if (f.V <= want + 0.2f) { f.Now = Do.Off; Lay(f, F.Off(f.On, f.At), 20); Landed++; Pay += f.Small ? 45 : 90; if (f.Q == Quirk.Sick || f.Q == Quirk.Fuel) { Score += 5; Pay += 250; } if (f.Q == Quirk.Vip) Pay += 200; if (All.Exists(o => o != f && !o.Air && o.OnStrip && o.On != null && o.On.Strip == f.On.Strip && Flat(o.At, f.At) < 400 && Vector3.Dot(o.At - f.At, f.On.Way) > 0)) { Misses++; Score -= Runway ? 0 : 14; Say(f, Talk.StoppedShort); } else Say(f, Talk.Landed); } return;
                case Do.Takeoff: Leaves(f, dt); return;
                case Do.Push: if (f.D < 1 && !Clearway(f)) { f.V = 0; return; } want = 2.6f; pull = 1; break;
                case Do.Off: if (f.Path != null && f.Left > 110) { want = 19; break; } if (f.Path == null) { f.Wait += dt; if (f.Wait > 45) { f.Now = Do.Gone; } return; } want = 10; break;
                case Do.LineUp: want = 8; break; default: want = f.Small ? 11 : 12; break;
            }
            // On the ground: slow for corners, stop behind whoever's in front, stop when told.
            if (f.Stopped) want = 0; float turn = Vector3.Angle(Tan(f, f.D), Tan(f, f.D + 16)); if (turn > 14 && f.Now != Do.Push) want = Mathf.Min(want, 6.5f); want = Mathf.Min(want, 0.9f + f.Left * 0.34f); var block = Ahead(f); if (block != null) { want = 0; f.Quiet += dt; if (f.Quiet > 9 && f.V < 0.1f && Facing(f, block)) Nose(f, block); } else f.Quiet = 0; f.V = Mathf.MoveTowards(f.V, want, (want < f.V ? 4 : 1.8f) * dt); f.D += f.V * dt; f.At = On(f, f.D); Face(f, dt, f.Now == Do.Push ? 180 : 0);
            if (f.Left > 0.6f) return; f.V = 0; f.Wait = 0; f.Since = 0; switch (f.Now)
            {
                case Do.Push: f.Now = Do.TaxiOut; f.Back = false; var g = f.Gate; g.Who = null; f.Gate = null; Lay(f, F.Out(g), 21); if (f.Q == Quirk.Asleep) f.Naps = 0; break;
                case Do.TaxiOut: f.Now = Do.Short; Ask(f, Talk.AtLine); if (f.Q == Quirk.Asleep) f.Naps = 2 + f.Truth % 2; break;
                case Do.LineUp: f.Now = Do.Lined; if (f.Cleared) Go(f); break;
                case Do.Off: f.Now = Do.Clear; Ask(f, Talk.WantGate); break;
                case Do.TaxiIn: f.Now = Do.Parked; f.Wait = Rnd(45, 130); f.Q = Quirk.None; f.Fuel = 9999; f.Late = 0; f.Rounds = 0; f.Emergency = f.Known = f.Close = false; f.Slow = 1; if (Luck(0.12f) && Events) f.Q = (Quirk)new[] { 3, 6, 8 }[R.Next(3)]; f.Pitch = f.Bank = 0; Pay += 20; Say(f, Talk.Docked); break;
            }
        }
        static Vector3 Tan(Flight f, float d) { var v = On(f, d + 2) - On(f, d - 2); v.y = 0; return v; }
        static void Face(Flight f, float dt, float add) { var t = On(f, f.D + 5) - On(f, f.D - 5); if (t.x * t.x + t.z * t.z > 0.01f) { float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg + add; f.Yaw = Mathf.MoveTowardsAngle(f.Yaw, yaw, (f.Air ? 14 : 26) * dt * Mathf.Max(0.4f, f.V / 8)); } }

        void Ask(Flight f, Talk t) { f.Wait = 0; f.Asked = 0; if (f.Q == Quirk.NoRadio) { f.Known = true; return; } Say(f, t); }

        /// Nothing said to them for a while: they ask again, then they stop being polite, and it's late.
        void Waits(Flight f, float dt)
        {
            f.Wait += dt; f.Asked += dt; bool mine = f.Now == Do.Ready || f.Now == Do.Clear ? !Ground : !Runway; if (!mine) return; if (f.Wait > 40) { f.Late += dt; Score -= dt * (f.Q == Quirk.Vip ? 0.16f : 0.05f); } if (f.Asked > 32) { f.Asked = Rnd(-14, 4); if (f.Q == Quirk.Asleep && f.Naps > 0) return; if (f.Wait > 95) { Late++; Say(f, Talk.Angry); } else Say(f, Talk.Bored); }
        }

        /// They look out of the window too: the one behind climbs over the one in front. It's your job that it never comes to that.
        void Air1(Flight f, float dt)
        {
            f.At.y -= f.Up; f.Up = Mathf.MoveTowards(f.Up, f.UpTo, (f.UpTo > f.Up ? 9 : 5) * dt); f.UpTo = Mathf.MoveTowards(f.UpTo, 0, 4 * dt); Air2(f, dt); if (f.Now != Do.Coming) { f.Up = f.UpTo = 0; return; } f.At.y += f.Up; if (f.Left < 420 && f.Up > 14 && !f.Orbiting && !f.Low) { Say(f, Talk.GoingAround); f.At.y -= f.Up; Round(f, false); f.At.y += f.Up; }
        }
        void Air2(Flight f, float dt)
        {
            float fast = (f.Small ? 50 : 62) * (f.Emergency ? 1.12f : f.Slow), land = f.Small ? 42 : 56, left = f.Left; if (f.Fuel < 9000) { if (!Runway || f.Fuel > 50) f.Fuel -= dt; if (!f.Known && f.D > 220) { f.Known = f.Emergency = true; Say(f, Talk.Fuel); } if (f.Fuel <= 0) { f.Fuel = 9999; f.Now = Do.Gone; Score -= 45; Crashes++; Say(f, Talk.FuelOut); return; } } if (f.Q == Quirk.Sick && !f.Known && f.D > 350) { f.Known = f.Emergency = true; f.Since = 0; Say(f, Talk.Sick); } if (f.Q == Quirk.Sick && f.Known) Score -= dt * Mathf.Clamp01((f.Since - 110) / 60) * 0.25f;
            if (!f.Told && f.D > 60 && f.Asked == 0) { f.Asked = 1; if (f.Q == Quirk.NoRadio) f.Known = true; else Say(f, Talk.Inbound); if (f.Q == Quirk.Vip) Say(f, Talk.Vip); }
            if (f.Orbiting)
            {
                // A circle of its own to the side of the way in. Told to come on, it leaves where it started.
                float r = 330; f.V = Mathf.MoveTowards(f.V, fast * 0.86f, 4 * dt); f.OrbitA += f.V * dt / r * Mathf.Rad2Deg; if (f.OrbitA >= 360) { f.OrbitA -= 360; if (f.Told) { f.Orbiting = false; f.Told = false; } } var from = f.OrbitC; var rel = On(f, f.D) - from; rel.y = 0; f.At = from + Spin(f.OrbitA * F.Side, rel) + Vector3.up * (On(f, f.D).y - from.y); var tan = Spin(f.OrbitA * F.Side + 90 * F.Side, rel); f.Yaw = Mathf.Atan2(tan.x, tan.z) * Mathf.Rad2Deg; f.Bank = Mathf.MoveTowards(f.Bank, 24 * F.Side, 12 * dt); f.Pitch = 2; return;
            }
            f.V = Mathf.MoveTowards(f.V, left < 700 ? land : fast, 2.4f * dt); float was = f.Yaw; f.D += f.V * dt; f.At = On(f, f.D); Face(f, dt, 0); f.Bank = Mathf.MoveTowards(f.Bank, Mathf.Clamp(Mathf.DeltaAngle(was, f.Yaw) / dt * 2.4f, -28, 28), 14 * dt); var up = On(f, f.D + 20) - On(f, f.D - 20); f.Pitch = Mathf.MoveTowards(f.Pitch, up.y > 1.5f ? 8 : left < 260 ? 4 : 1.5f, 3 * dt); left = f.Left;
            // Wheels that won't say if they're down: past the tower, low, so that you can look.
            if (f.Q == Quirk.Gear && !f.Known && f.D > 260) { f.Known = f.Emergency = true; Say(f, Talk.GearAsk); } if (f.Q == Quirk.Gear && !f.Low && left < 620) { f.Low = true; f.Asked = 0; Say(f, Talk.GearLook); var r = f.On; var w = r.Way; var side = new Vector3(w.z, 0, -w.x) * F.Side * (w.z > 0 ? 1 : -1); var p = new List<Vector3> { f.At, r.Start + w * 60 + Vector3.up * 38, r.End + Vector3.up * 60, r.End + w * 600 + side * 300 + Vector3.up * 210, r.End + w * 300 + side * 1000 + Vector3.up * 260, r.Start - w * 1300 + side * 900 + Vector3.up * 240 }; p.AddRange(Final(r, 1500)); Lay(f, p, 380); f.Cleared = false; return; }
            if (f.Low) { if (left < 900) { f.Low = false; f.Q = Quirk.None; f.Close = f.Truth % 2 == 1; f.Known = f.Close; } return; }
            if (!f.Cleared && left < 1250 && f.Asked < 2) { f.Asked = 2; if (!Runway) Say(f, Talk.Final); }
            if (!f.Cleared && left < 330) { if (f.Fuel < 60 || f.Emergency && !(Taken(f.On, f) || Blocked(f.On))) { f.Cleared = true; Score -= 6; } else { Score -= Runway ? 0 : 3; Say(f, Talk.NoRunway); Round(f, true); return; } }
            // Nearly there and somebody's on it. Most of them look out of the window.
            if (f.Cleared && left < 210 && left > 90 && f.Wrong == false && f.Asked < 3 && (Taken(f.On, f) || Blocked(f.On))) { f.Asked = 3; if (Luck(f.Q == Quirk.First || Night ? 0.6f : 0.82f)) { Misses++; Score -= Runway ? 0 : 14; Say(f, Talk.NearMiss); Round(f, false); return; } Say(f, Talk.BlockedWarning); }
            if (left < 2) { f.Now = Do.Rolling; f.At.y = 0; f.Since = 0; f.D = 0; if (Tailwind > 5) f.V += Tailwind; }
        }

        void Leaves(Flight f, float dt)
        {
            f.V = Mathf.MoveTowards(f.V, f.Small ? 62 : 80, F.Pull * (f.V > 45 ? 0.8f : 1) * dt); f.D += f.V * dt; f.At = On(f, f.D); Face(f, dt, 0); var up = On(f, f.D + 30) - f.At; f.Pitch = Mathf.MoveTowards(f.Pitch, up.y > 1 ? 11 : 0, 5 * dt); f.Bank = Mathf.MoveTowards(f.Bank, 0, 9 * dt);
            if (!f.Told && f.At.y > 25) { f.Told = true; Left++; Pay += f.Small ? 45 : 90; if (f.Late < 5) { Score += 1.5f; Pay += 25; } Say(f, Talk.Airborne); } if (f.Left < 5) f.Now = Do.Gone;
        }

        void Belly(Flight f) { f.Wait = -20; f.Emergency = true; Landed++; Pay += 150; Score += f.Known ? -10 : 10; Say(f, Talk.Belly); f.Known = true; }

        // ---------- Too close ----------

        Flight Ahead(Flight f)
        {
            if (f.Now == Do.LineUp && f.D > 20) return null; float reach = f.Length * 0.5f + 12 + f.V * 2.2f; var way = Tan(f, f.D); if (f.Now == Do.Push) reach = 26; if (way.sqrMagnitude < 0.0001f) return null; foreach (var o in All)
            {
                if (o == f || o.Air || o.Now == Do.Parked || o.Now == Do.Ready || o.Now == Do.Gone) continue; float body = o.Length * 0.5f + 5; var to = o.At - f.At; to.y = 0; if (to.sqrMagnitude > (reach + body) * (reach + body) && o.Now != Do.Push) continue;
                if (o.Now == Do.Push && (o.D < 1 || f.Now == Do.Push && f.D >= 1)) continue; if (f.Now == Do.Push && f.D >= 1) continue;
                // Will my path go through where they are? Look along it.
                bool hit = false; for (float a = 6; a < reach + body * 0.5f; a += 6) { if (f.D + a > f.Along[f.Along.Count - 1] + 5) break; var p = On(f, f.D + a); if (Flat(p, o.At) < body * 0.5f + 10 && Flat(p, o.At) < to.magnitude || o.Now == Do.Push && Sweeps(o, p, 30) && !Sweeps(o, f.At, 24)) { hit = true; break; } } if (!hit) continue;
                // Both waiting for each other at a corner: whoever got here first goes.
                if (o.Moving || o.Stopped || o.Now is Do.Clear or Do.Short or Do.Off or Do.Wreck || Facing(f, o) || o.Quiet < f.Quiet || o.Quiet == f.Quiet && All.IndexOf(o) < All.IndexOf(f)) return o; if (Vector3.Dot(way.normalized, to.normalized) > 0.8f) return o;
            }
            return null;
        }
        /// Being pushed out there: the tail comes round over all of this.
        static bool Sweeps(Flight push, Vector3 p, float near) { if (Flat(push.At, p) < near) return true; for (int i = 0; i < push.Path.Count; i++) if (Flat(push.Path[i], p) < near) return true; return false; }
        bool Clearway(Flight f) { foreach (var o in All) if (o != f && !o.Air && !(o.Now is Do.Parked or Do.Ready or Do.Gone) && !(o.Now == Do.Push && o.D < 1) && (Sweeps(f, o.At, 24 + o.Length * 0.5f + o.V * 3) || o.Now == Do.Push && Sweeps(f, o.Path[o.Path.Count - 1], 44))) return false; return true; }
        static bool Facing(Flight a, Flight b) { var d = (b.At - a.At); d.y = 0; d.Normalize(); var fa = Spin(a.Yaw, Vector3.forward); var fb = Spin(b.Yaw, Vector3.forward); return Vector3.Dot(fa, d) > 0.7f && Vector3.Dot(fb, d) < -0.7f && b.Now is Do.TaxiIn or Do.TaxiOut && a.Now is Do.TaxiIn or Do.TaxiOut; }
        /// Nose to nose on one taxiway. A tug has to drag one of them out of there.
        void Nose(Flight a, Flight b) { var who = a.Now == Do.TaxiOut ? a : b; if (who.Now != Do.TaxiOut) who = a; Score -= 8; who.Late += 60; Say(who, Talk.NoseToNose); who.Quiet = 0; var g = F.Gates.Find(x => x.Who == null && x != who.Gate); if (g == null) { who.Now = Do.Gone; return; } if (who.Now == Do.TaxiIn && who.Gate != null) who.Gate.Who = null; g.Who = who; who.Gate = g; who.Now = Do.Parked; who.Wait = 25; who.At = g.At; who.Yaw = g.Yaw; who.V = 0; }

        readonly HashSet<long> warned = new HashSet<long>();
        void Apart()
        {
            for (int i = 0; i < All.Count; i++) for (int j = i + 1; j < All.Count; j++)
            {
                var a = All[i]; var b = All[j]; if (a.Now is Do.Gone or Do.Parked or Do.Ready or Do.Wreck && b.Now is Do.Wreck || b.Now is Do.Gone or Do.Parked or Do.Ready) continue; float flat = Flat(a.At, b.At), high = Mathf.Abs(a.At.y - b.At.y); long key = (long)a.Voice * 100000 + b.Voice;
                if (a.Air && b.Air && (a.Now == Do.Coming || b.Now == Do.Coming) && flat < 340 && high < 75) { var over = b.Now != Do.Coming ? a : a.Now != Do.Coming ? b : a.Left > b.Left || a.Left == b.Left && a.Voice > b.Voice ? a : b; var under = over == a ? b : a; if (over.At.y < under.At.y - 30 && under.Now == Do.Coming) over = under; over.UpTo = 85; }
                if (flat < (a.Half + b.Half) * 0.8f && high < 7 && !(a.Air && b.Air && a.Now == b.Now) && Mathf.Max(a.V, b.V) > 14) { Wreck(a, b); return; } if (a.Air && b.Air && a.Now == Do.Coming && b.Now == Do.Coming && flat < 260 && high < 60) { if (warned.Add(key)) { Score -= Sky && !Runway ? 6 : 1; Say(a.D > b.D ? b : a, Talk.TooClose); var late = a.Left > b.Left ? a : b; if (!late.Orbiting && late.Left > 700) { late.Orbiting = true; late.Told = true; late.OrbitA = 0; late.OrbitC = late.At + Spin(late.Yaw, new Vector3(F.Side * 330, 0, 0)); } } } else if (flat > 700) warned.Remove(key);
            }
            if (AnimalFor > 0) foreach (var f in All) if (f.OnStrip && f.V > 20 && f.At.y < 3 && Flat(f.At, AnimalAt) < 14) { AnimalFor = 0; Score -= 18; f.Late += 60; Say(f, Talk.Animal); }
        }
        public Flight HitA, HitB;
        void Wreck(Flight a, Flight b) { Crashes++; Score -= 80; HitA = a; HitB = b; foreach (var f in new[] { a, b }) { f.Now = Do.Wreck; f.V = 0; f.On = f.On ?? F.Land; if (f.At.y < 12) f.At.y = 0; } Closed = true; Say(a, Talk.Crash); }

        // ---------- The one beside you, and the ones you hire ----------

        float helpAt; public float Skill = 1;
        /// Somebody good takes your chair for a moment: does what you'd do.
        public void Assist(float dt) { bool g = Ground, r = Runway; Ground = Runway = true; Help(dt); Ground = g; Runway = r; }
        /// What a good controller would say next. Ground and Runway: which of it is theirs.
        void Help(float dt)
        {
            // Somebody's nearly down and it isn't clear: that one can't wait its turn.
            if (Runway && Skill > 0.4f) foreach (var f in All) if (f.Now == Do.Coming && f.Cleared && !f.Orbiting && !f.Low && f.Next == null && f.Left < 520 && f.Left > 190 && (Taken(f.On, f) || Blocked(f.On)) && f.Rounds < 4) { Give(f, Order.GoAround); f.NextAt = Mathf.Min(f.NextAt, Clock + 1.2f); return; }
            if ((helpAt -= dt) > 0) return; helpAt = Rnd(0.8f, 1.8f) / Mathf.Max(0.3f, Skill); bool east = F.Flows > 1;
            if (Ground) foreach (var f in All)
            {
                if (f.Next != null) continue; if (f.Q == Quirk.NoRadio && f.Now is Do.Clear or Do.Short) { } if (f.Now == Do.Ready && f.Since > 1.5f)
                {
                    // Not out into somebody's way, and not head on into somebody coming.
                    bool oppose = east && All.Exists(o => o != f && (o.Now is Do.Clear or Do.TaxiIn or Do.Off || o.Now == Do.Rolling) && Against(f, o)); bool close = All.Exists(o => o != f && !o.Air && o.Now is Do.Push or Do.TaxiOut or Do.TaxiIn or Do.Clear && Flat(o.At, F.Push(f.Gate)[1]) < 85); if (!oppose && !close && All.FindAll(o => o.Now is Do.Push or Do.TaxiOut or Do.Short or Do.LineUp or Do.Lined).Count < 4) { Give(f, Order.Push); return; }
                }
                if (f.Now == Do.Clear) { var free = F.Gates.FindAll(g => g.Who == null); Gate best = null; float low = 1e9f; foreach (var g in free) { float d = Flat(g.At, f.At); if (east && (g.At.z - f.At.z) * F.Land.Way.z > 40) d += 5000; if (d < low) { low = d; best = g; } } bool oppose = east && All.Exists(o => o.Now is Do.TaxiOut or Do.Push && best != null && Mathf.Min(f.At.z, best.At.z) - 40 < o.At.z && Head(o) * Mathf.Sign(best.At.z - f.At.z) < 0 && (o.At.z - f.At.z) * Mathf.Sign(best.At.z - f.At.z) > 0); if (best != null && !oppose) { Give(f, Order.Gate, best); return; } }
                if (f.Stopped && f.Now is Do.TaxiIn or Do.TaxiOut && f.Stopped) { Give(f, Order.Move); return; }
            }
            if (!Runway && Sky) return; var r0 = F.Land; var r1 = F.Leave; var come = All.FindAll(f => f.Now == Do.Coming); come.Sort((a, b) => Eta(a).CompareTo(Eta(b))); bool waiting = All.Exists(f => f.Now == Do.Short && f.Since > 25); var first = come.Find(f => !f.Orbiting && !f.Low);
            for (int i = 0; i + 1 < come.Count; i++) { var a = come[i]; var e = come[i + 1]; if (e.Emergency && !a.Emergency && !a.Orbiting && !a.Low && a.Next == null && a.Left > 900 && Eta(e) - Eta(a) < 60) { Give(a, Order.Orbit); return; } }
            for (int i = 1; i < come.Count; i++) { var a = come[i - 1]; var b = come[i]; if (b.Next == null && !b.Orbiting && !b.Low && !b.Emergency && b.Left > 1300 && Eta(b) - Eta(a) < (east ? waiting ? 118 : 74 : 34)) { Give(b, Order.Orbit); return; } }
            foreach (var f in come) if (f.Emergency && f.Orbiting && !f.Told && f.Next == null) { Give(f, Order.Resume); return; }
            foreach (var f in come) { if (f.Next != null) continue; if (f.Low) { if (!Runway) continue; if (f.Since > 0 && f.Left < 2600) { Give(f, f.Truth % 2 == 0 ? Order.GearDown : Order.GearUp); return; } continue; } if (f.Orbiting && !f.Told && f.OrbitA > 250) { bool room = true; foreach (var o in come) if (o != f && (!o.Orbiting || o.Told) && Mathf.Abs(f.Left / 58 + 8 - Eta(o)) < (east ? waiting ? 105 : 66 : 30)) room = false; if (room) { Give(f, Order.Resume); return; } } }
            if (!Runway) return;
            if (first != null && first.Next == null) { if (!first.Cleared && first.Left < 1500 && !Taken(r0, first) && !Blocked(r0)) { Give(first, Order.Land); return; } }
            bool one = r1.Strip == r0.Strip; float next = one && first != null ? Eta(first) - (first.Emergency ? 22 : 0) : 999; foreach (var f in All)
            {
                if (f.Next != null) continue; if (f.Q == Quirk.Asleep && f.Naps > 0) { Give(f, Order.Wake); return; }
                if (f.Now == Do.Short && f.Since > 1 && next > 46 && !Blocked(r1)) { if (!Taken(r1, f)) { Give(f, Order.TakeOff); return; } if (f.Q != Quirk.NoRadio && next > 62 && !All.Exists(o => o != f && o.OnStrip && o.On.Strip == r1.Strip && !(o.Now is Do.Rolling or Do.Off or Do.Takeoff && Vector3.Dot(o.At - f.At, r1.Way) > 130))) { Give(f, Order.LineUp); return; } }
                if (f.Now == Do.Lined && !f.Cleared && !Taken(r1, f) && !Blocked(r1)) { Give(f, Order.TakeOff); return; }
            }
        }
        float Head(Flight f) => f.Now == Do.Push ? Mathf.Sign(F.Out(f.Gate)[1].z - F.Out(f.Gate)[0].z) : Mathf.Sign(Tan(f, f.D).z);
        bool Against(Flight dep, Flight arr) { float to = Mathf.Sign(F.Out(dep.Gate)[1].z - dep.Gate.At.z); float end = F.Out(dep.Gate)[1].z; float z = arr.Now == Do.Rolling ? arr.At.z + arr.On.Way.z * 200 : arr.At.z; return (z - dep.Gate.At.z) * to > -60 && (end - z) * to > -120; }
        static float Eta(Flight f) => f.Left / (58 * f.Slow) + (f.Orbiting ? (360 - f.OrbitA) / 9.5f : 0);
        void Give(Flight f, Order o, Gate g = null)
        {
            if (f.Q == Quirk.NoRadio) { f.Known = true; o = o is Order.Land or Order.TakeOff or Order.Gate ? Order.GreenLight : o is Order.GoAround ? Order.RedLight : o; if (!(o is Order.GreenLight or Order.RedLight)) f.Q = Quirk.None; } Tell(f, o, g); if (f.Wrong && Luck(0.93f * Mathf.Min(1, Skill))) { Tell(f, Order.SayAgain); Tell(f, o, g); }
        }
    }
}
