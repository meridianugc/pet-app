using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A grand prix: ten cars, the start, slipstreaming, tires, pit stops, contact and the flag.
    /// The rivals run the same racing line and speed limits the player's car is built on, each at
    /// their own share of it. Nobody waits for you and nobody speeds up because you're winning.
    /// No scene objects in here, so whole races can be simulated and tuned outside the game.
    public class FormulaRace
    {
        public class Runner
        {
            public string Code; public int Team; public bool Me;
            public float S, Off, V; public int Lap = -1;            // laps completed (-1: still behind the line on the grid)
            public float Pace = 0.9f, React = 0.25f;
            public int Kind = 1, Used; public float Wear; public int Stops; public float StopAt = -1;   // the lap it means to pit on
            public bool Pitting, Boxed; public float BoxLeft; public int NextKind = 2;
            public float LapStart, Best = -1, Last = -1, Done = -1, Penalty; public int DoneLap;
            public float Yaw, Slip, Wobble; public bool Braking, Drs;
            public float Dodge, DodgeLeft, Nerve; public float Bump;
            public float Dist => Lap * Circuit.Length + S;
            public float Box;                                       // where along the pit lane its crew stands (x)
        }

        public readonly List<Runner> Cars = new List<Runner>();
        public readonly List<Runner> Order = new List<Runner>();
        public Runner Me; public FormulaSim Sim;                    // the player's car (null: watch the rivals run)
        public int Laps; public float Clock = -1;                   // race time; below 0 before lights out
        public bool Over => Me != null ? Me.Done >= 0 : Cars.TrueForAll(c => c.Done >= 0);
        public bool MustStop;                                       // two kinds of tire, or a time penalty
        public const float PitSpeed = 23, NoStop = 30;
        public bool WantPit;                                        // the player asked for tires: the crew is ready
        public int PitKind = 1;
        public float Contact;                                       // hardest knock since last read
        readonly System.Random rng;

        public FormulaRace(int laps, int seed) { Laps = laps; rng = new System.Random(seed); }
        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        public static float GridS(int place) => Circuit.Wrap(-9 - place * 8f);
        public static float GridOff(int place) => place % 2 == 0 ? 3.1f : -3.1f;
        public static float BoxX(int team, bool second) => 1118 + team * 48 + (second ? 20 : 0);

        public Runner Add(string code, int team, bool second, int place, float pace, float react, int kind, bool me)
        {
            var r = new Runner { Code = code, Team = team, Me = me, S = GridS(place), Off = GridOff(place), Pace = pace, React = react, Kind = kind, Used = 1 << kind, Box = BoxX(team, second), Nerve = Rnd(0.6f, 1.2f) };
            r.Yaw = Circuit.Yaw(r.S);
            if (!me)
            {
                float life = FormulaSim.Tires[kind].Life / Circuit.Length;      // laps this set is good for
                if (MustStop || life < Laps - 0.4f)
                {
                    r.StopAt = Mathf.Clamp(Mathf.Floor(Mathf.Min(life * 0.95f, Laps * Rnd(0.35f, 0.7f))), 1, Laps - 1);
                    r.NextKind = kind == 0 ? 1 : kind == 1 ? (Laps - r.StopAt <= 3 ? 0 : 2) : 1;
                }
            }
            Cars.Add(r); Order.Add(r);
            if (me) Me = r;
            return r;
        }

        public void Tick(float dt, float gas, float brake, float steer, bool boost)
        {
            bool go = Clock >= 0; Clock += dt;
            foreach (var r in Cars) if (!r.Me) Rival(r, dt, go);
            if (Me != null && Sim != null) Player(dt, gas, brake, steer, boost, go);
            Knocks();
            Sort();
        }

        // ---------- Crossing the line ----------

        void Travel(Runner r, float was)
        {
            if (was > Circuit.Length * 0.75f && r.S < Circuit.Length * 0.25f)
            {
                r.Lap++;
                if (r.Lap >= 1) { r.Last = Clock - r.LapStart; if (r.Best < 0 || r.Last < r.Best) r.Best = r.Last; }
                r.LapStart = r.Lap == 0 && Cars.Count > 1 ? 0 : Clock;   // a race is timed from lights out
                bool flag = Cars.Exists(c => c.Done >= 0);
                if (r.Done < 0 && (r.Lap >= Laps || flag && r.Lap >= 1))
                {
                    r.Done = Clock; r.DoneLap = r.Lap;
                    if (MustStop && (r.Used & (r.Used - 1)) == 0) r.Penalty += NoStop;
                }
            }
            else if (was < Circuit.Length * 0.25f && r.S > Circuit.Length * 0.75f) r.Lap--;       // rolled backwards over it
        }

        /// Pit entry is the right-hand side of the track just as the main straight starts.
        public static bool AtEntry(float s, float off) { var p = Circuit.Point(s, 0); return p.y < Circuit.StraightZ + 4 && p.x > Circuit.PitX0 - 28 && p.x < Circuit.PitX1 && off < -5.6f; }

        /// Drives down the pit lane: slows to the limit, stops at its crew, rejoins at the end. True while it's in there.
        bool PitLane(Runner r, float dt)
        {
            if (!r.Pitting) return false;
            float x = Circuit.Point(r.S, 0).x, toBox = r.Box - x;
            if (r.BoxLeft > 0)
            {
                r.V = 0; r.BoxLeft -= dt; r.Braking = true;
                if (r.BoxLeft <= 0) { r.Boxed = true; r.Kind = r.NextKind; r.Used |= 1 << r.Kind; r.Wear = 0; r.Stops++; }
                return true;
            }
            float want = PitSpeed;
            if (!r.Boxed) want = Mathf.Min(want, Mathf.Sqrt(Mathf.Max(0.15f, 2 * 13 * Mathf.Max(0, toBox))));
            r.Braking = r.V > want + 0.5f;
            r.V = Mathf.MoveTowards(r.V, want, (r.V > want ? 34 : 12) * dt);
            if (!r.Boxed && toBox < 0.35f) { r.V = 0; r.BoxLeft = r.Me ? 2.3f : Rnd(2.2f, 3.4f); }
            float lane = Circuit.PitLane(x);
            float stand = !r.Boxed || toBox > -14 ? Mathf.Clamp01(1 - Mathf.Abs(toBox) / 15) * -3.2f : 0;     // pull over to the garage
            r.Off = Mathf.MoveTowards(r.Off, x < Circuit.PitX0 + 8 ? Mathf.Min(r.Off, -5.8f) : Mathf.Min(lane, x < 1250 ? -5.8f : 0) + stand, Mathf.Max(3, r.V * 0.55f) * dt);
            if (x > Circuit.PitX3 - 4 || x < Circuit.PitX0 - 60) { r.Pitting = false; r.Boxed = false; r.DodgeLeft = 0; return false; }
            return true;
        }

        void Along(Runner r, float dt)
        {
            float was = r.S;
            r.S = Circuit.Wrap(r.S + r.V * dt / Mathf.Max(0.5f, 1 - Circuit.At(Circuit.K, r.S) * r.Off));
            Travel(r, was);
        }

        // ---------- The rivals ----------

        void Rival(Runner r, float dt, bool go)
        {
            float before = r.Off;
            if (!go || Clock < r.React) { r.V = 0; r.Braking = false; r.Yaw = Circuit.Yaw(r.S); return; }
            if (PitLane(r, dt)) { Along(r, dt); Face(r, before, dt); return; }

            float grip = FormulaSim.TireGrip(r.Kind, r.Wear) / FormulaSim.Tires[1].Grip;
            float look = r.S + r.V * 0.05f;
            float want = Circuit.At(Circuit.Pace, look) * r.Pace * Mathf.Sqrt(grip);
            if (r.Done >= 0) want *= 0.7f;                                         // slowing-down lap
            // Everyone makes the odd mistake: a little wide, a little slow.
            if (r.Wobble > 0) { r.Wobble -= dt; want *= 0.90f; }
            else if (rng.NextDouble() < dt * 0.012f * (1.05f - r.Pace) * 10) r.Wobble = Rnd(0.5f, 1.2f);

            // What's in front?
            Runner front = null; float gap = 60;
            foreach (var o in Cars)
            {
                if (o == r || o.Pitting) continue;
                float d = Circuit.Ahead(r.S, o.S);
                if (d > 0 && d < gap && Mathf.Abs(o.Off - r.Off) < 2.4f) { gap = d; front = o; }
            }
            bool straight = Mathf.Abs(Circuit.At(Circuit.K, r.S)) < 0.004f;
            float tow = front != null && straight ? Mathf.Clamp01(1 - gap / 45) : 0;
            if (front != null && Circuit.InDrs(r.S) && gap < r.V * 1.0f && r.Lap >= 1) r.Drs = true;
            if (!Circuit.InDrs(r.S)) r.Drs = false;
            want *= 1 + 0.025f * tow + (r.Drs ? 0.03f : 0);

            float line = Mathf.Clamp(Circuit.At(Circuit.Line, r.S + 6), -5.7f, 5.7f);
            bool pitNow = r.StopAt >= 0 && r.Stops == 0 && r.Lap + 1 >= r.StopAt && r.Lap + 1 < Laps && r.S > Circuit.Length - 330;
            if (pitNow)
            {
                line = -6.2f;
                if (AtEntry(r.S, r.Off)) { r.Pitting = true; r.Boxed = false; return; }
            }
            if (r.DodgeLeft > 0) r.DodgeLeft -= dt;
            if (front != null && gap < 9 + Mathf.Max(0, r.V - front.V) * 1.3f && want > front.V + 0.4f && r.DodgeLeft <= 0 && !pitNow)
            {
                // Pull out to whichever side has room, if nobody is already there.
                float a = front.Off + 3.0f, b = front.Off - 3.0f;
                bool okA = a < 5.9f && Free(r, a), okB = b > -5.9f && Free(r, b);
                float side = okA && okB ? (Mathf.Abs(a - line) < Mathf.Abs(b - line) ? a : b) : okA ? a : okB ? b : float.NaN;
                if (!float.IsNaN(side)) { r.Dodge = side; r.DodgeLeft = 1.6f * r.Nerve; }
            }
            float target = r.DodgeLeft > 0 ? r.Dodge : line;
            if (r.DodgeLeft > 0 && !straight) want *= 0.975f;                         // off line is slower
            if (r.DodgeLeft <= 0 && Mathf.Abs(target - r.Off) > 1.2f && !Free(r, r.Off + Mathf.Sign(target - r.Off) * 2.0f)) target = r.Off;   // don't turn in on someone
            r.Off = Mathf.MoveTowards(r.Off, target, Mathf.Clamp(r.V * 0.085f, 0.2f, 4.6f) * dt);
            // Stuck behind: sit on the gearbox instead of driving through it.
            if (front != null && gap < 6.6f && Mathf.Abs(front.Off - r.Off) < 2.0f) want = Mathf.Min(want, Mathf.Max(0, front.V - (6.6f - gap) * 2.5f));

            r.Braking = r.V > want + 1.2f;
            float push = FormulaSim.Push(r.V) * Mathf.Lerp(0.90f, 1, r.Pace) - FormulaSim.DragAt(r.V) * (1 - 0.3f * tow);
            r.V = r.V > want ? Mathf.Max(want, r.V - (FormulaSim.Stop(r.V) + 4) * dt) : Mathf.Min(want, r.V + push * dt);
            r.Wear += r.V * dt / FormulaSim.Tires[r.Kind].Life * 0.93f;
            Along(r, dt); Face(r, before, dt);
        }

        bool Free(Runner r, float off)
        {
            foreach (var o in Cars)
            {
                if (o == r || o.Pitting) continue;
                float d = Circuit.Ahead(r.S, o.S);
                if (d > -7.5f && d < 7.5f && Mathf.Abs(o.Off - off) < 2.1f) return false;
            }
            return true;
        }

        void Face(Runner r, float before, float dt)
        {
            float side = dt > 0 && r.V > 1 ? Mathf.Atan2(r.Off - before, r.V * dt) * Mathf.Rad2Deg : 0;
            r.Yaw = Mathf.LerpAngle(r.Yaw, Circuit.Yaw(r.S) - Mathf.Clamp(side, -14, 14), 1 - Mathf.Exp(-dt * 14));
        }

        // ---------- The player ----------

        void Player(float dt, float gas, float brake, float steer, bool boost, bool go)
        {
            var r = Me;
            float was = Sim.S;
            r.Drs = Circuit.InDrs(Sim.S) && (r.Drs || Sim.LastBrake < 0.1f && CanDrs());
            if (r.Pitting)
            {
                float before = r.Off;
                r.NextKind = PitKind;
                bool still = PitLane(r, dt);
                Along(r, dt); Face(r, before, dt);
                float wear = Sim.Wear, hurt = Sim.Damage; int kind = Sim.Kind;
                Sim.Place(r.S, r.Off, r.V);
                if (r.Boxed) { Sim.Kind = r.Kind; Sim.Wear = r.Wear = 0; Sim.Damage = 0; WantPit = false; }     // new tires, new nose
                else { Sim.Wear = wear; Sim.Damage = hurt; Sim.Kind = kind; }
                Sim.Heading = r.Yaw; Sim.Slide = 0;
                if (!still) Sim.Heading = Circuit.Yaw(r.S);
                return;
            }
            if (!go) return;
            // Slipstream: tuck in behind someone.
            float tow = 0;
            foreach (var o in Cars)
            {
                if (o == r || o.Pitting) continue;
                float d = Circuit.Ahead(Sim.S, o.S);
                if (d > 3 && d < 45 && Mathf.Abs(o.Off - Sim.Off) < 2.6f) tow = Mathf.Max(tow, 1 - d / 45);
            }
            Sim.Tow = Mathf.MoveTowards(Sim.Tow, tow, dt * 2);
            Sim.Tick(dt, gas, brake, steer, boost, r.Drs);
            r.S = Sim.S; r.Off = Sim.Off; r.V = Sim.V; r.Yaw = Sim.Heading; r.Slip = Sim.Slip; r.Wear = Sim.Wear; r.Kind = Sim.Kind; r.Braking = brake > 0.1f;
            Travel(r, was);
            if (r.Done < 0 && Cars.Count > 1 && r.Lap >= 0 && AtEntry(r.S, r.Off) && (WantPit || r.Off < -8.4f)) { r.Pitting = true; r.Boxed = false; }
        }

        /// The rear wing may open if you're within a second of the car ahead (any time when you're alone out there).
        public bool CanDrs()
        {
            if (Cars.Count < 2) return true;
            if (Me.Lap < 1) return false;
            foreach (var o in Cars) if (o != Me && !o.Pitting) { float d = Circuit.Ahead(Sim.S, o.S); if (d > 0 && d < Sim.V * 1.0f) return true; }
            return false;
        }

        // ---------- Contact ----------

        void Knocks()
        {
            for (int i = 0; i < Cars.Count; i++)
                for (int j = i + 1; j < Cars.Count; j++)
                {
                    var a = Cars[i]; var b = Cars[j];
                    if (a.Pitting || b.Pitting) continue;
                    float d = Circuit.Ahead(a.S, b.S), side = b.Off - a.Off;
                    if (Mathf.Abs(d) > 5.2f || Mathf.Abs(side) > 1.95f) continue;
                    if (Clock < 0) continue;
                    float hit = Mathf.Abs(a.V - b.V);
                    bool mine = a.Me || b.Me;
                    if (Mathf.Abs(d) > 3.4f && Mathf.Abs(side) < 1.6f)
                    {
                        // Nose to tail: the one behind is slowed, the one in front gets a shove.
                        var back = d > 0 ? a : b; var fore = d > 0 ? b : a;
                        float slow = Mathf.Max(0, back.V - fore.V);
                        SetV(back, Mathf.Min(back.V, fore.V - 1.5f)); if (slow > 1) SetV(fore, fore.V + Mathf.Min(3, slow * 0.25f));
                        Shift(back, -(5.2f - Mathf.Abs(d)) * 0.5f);
                        if (mine && slow > 2) { Contact = Mathf.Max(Contact, slow); if (back.Me) Sim.Damage = Mathf.Min(1, Sim.Damage + slow / 42f); if (!fore.Me) fore.Wobble = Mathf.Min(1.2f, slow * 0.12f); }
                    }
                    else
                    {
                        float push = (1.95f - Mathf.Abs(side)) * 0.5f * (side >= 0 ? 1 : -1);
                        Lean(a, -push); Lean(b, push);
                        if (mine) { Contact = Mathf.Max(Contact, 2 + hit * 0.3f); if (a.Me || b.Me) Sim.V *= 0.996f; }
                    }
                }
        }

        void SetV(Runner r, float v) { r.V = Mathf.Max(0, v); if (r.Me) Sim.V = r.V; }
        void Shift(Runner r, float ds) { float was = r.S; if (r.Me) { Sim.P += Circuit.Dir(r.S) * ds; return; } r.S = Circuit.Wrap(r.S + ds); Travel(r, was); }
        void Lean(Runner r, float by)
        {
            if (!r.Me) { r.Off = Mathf.Clamp(r.Off + by, -8, 8); return; }
            var d = Circuit.Dir(r.S); Sim.P += new Vector2(-d.y, d.x) * by;
        }

        // ---------- Who's where ----------

        static float Finish(Runner r) => r.Done + r.Penalty;
        void Sort()
        {
            Order.Sort((a, b) =>
            {
                if (a.Done >= 0 && b.Done >= 0) return a.DoneLap != b.DoneLap ? b.DoneLap.CompareTo(a.DoneLap) : Finish(a).CompareTo(Finish(b));
                if (a.Done >= 0 && a.DoneLap >= Laps || b.Done >= 0 && b.DoneLap >= Laps) return a.Done >= 0 && a.DoneLap >= Laps ? -1 : 1;
                return b.Dist.CompareTo(a.Dist);
            });
        }

        public int Place(Runner r) => Order.IndexOf(r) + 1;

        /// Seconds between two cars on the road, by how fast that stretch is driven.
        public float Gap(Runner ahead, Runner behind)
        {
            if (ahead.Done >= 0 && behind.Done >= 0) return Finish(behind) - Finish(ahead);
            return Mathf.Max(0, ahead.Dist - behind.Dist) / Mathf.Max(20, (ahead.V + behind.V) / 2 + 12);
        }

        /// The race is over for you: let everyone else run home (worked out in one go).
        public void RunHome()
        {
            for (int i = 0; i < 30 * 300 && Cars.Exists(c => c.Done < 0 && !c.Me); i++)
            {
                Clock += 1 / 30f;
                foreach (var r in Cars) if (!r.Me) Rival(r, 1 / 30f, true);
            }
            Sort();
        }

        /// How long a rival's flying lap takes at this pace on fresh softs (for qualifying).
        public static float LapAt(float pace)
        {
            float t = 0, v = Circuit.Pace[0] * pace, g = Mathf.Sqrt(FormulaSim.Tires[0].Grip);
            for (int i = 0; i < Circuit.N * 2; i++)
            {
                int k = i % Circuit.N; float want = Circuit.Pace[k] * pace * g * 1.01f;
                float a = FormulaSim.Push(v) * Mathf.Lerp(0.90f, 1, pace) - FormulaSim.DragAt(v);
                v = Mathf.Min(want, Mathf.Sqrt(v * v + 2 * Mathf.Max(0, a) * Circuit.Step));
                if (i >= Circuit.N) t += Circuit.Step / Mathf.Max(5, v);
            }
            return t;
        }
    }
}
