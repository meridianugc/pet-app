using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The race course over Eastgate Field: two straights and two half circles, flown to the left, down low, with the crowd
    /// inside the last turn before the line. Positions along it count in meters from the start of the south straight.
    /// No scene code in here, so a whole race can be flown and checked alone.
    public static class PylonLine
    {
        public const float X0 = 800, X1 = 1498, Zc = 2090, R = 230, Leg = X1 - X0, Turn = Mathf.PI * R, Lap = 2 * (Leg + Turn), Line = Leg + Turn / 2, Go = 300, High = 130;
        public const int Laps = 3; public static float End => Line + Laps * Lap;
        /// The tall cones you may not cut: pass them on your left.
        public static readonly Vector2[] Pylons = { new Vector2(1150, 1897), new Vector2(1636, 1945), new Vector2(1636, 2235), new Vector2(1150, 2283), new Vector2(662, 2235), new Vector2(662, 1945) };

        public static void At(float s, out Vector3 at, out Vector3 dir)
        {
            s = Mathf.Repeat(s, Lap); if (s < Leg) { at = new Vector3(X0 + s, 0, Zc - R); dir = new Vector3(1, 0, 0); return; } s -= Leg;
            if (s < Turn) { float a = s / R; at = new Vector3(X1 + Mathf.Sin(a) * R, 0, Zc - Mathf.Cos(a) * R); dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); return; } s -= Turn;
            if (s < Leg) { at = new Vector3(X1 - s, 0, Zc + R); dir = new Vector3(-1, 0, 0); return; } s -= Leg;
            { float a = s / R; at = new Vector3(X0 - Mathf.Sin(a) * R, 0, Zc + Mathf.Cos(a) * R); dir = new Vector3(-Mathf.Cos(a), 0, -Mathf.Sin(a)); }
        }

        /// How far along you are, and how far outside the line (inside is less than nothing).
        public static (float s, float wide) Near(float x, float z)
        {
            if (x >= X0 && x <= X1) return z < Zc ? (x - X0, Zc - R - z) : (Leg + Turn + X1 - x, z - Zc - R);
            if (x > X1) { float a = Mathf.Atan2(x - X1, Zc - z); return (Leg + a * R, new Vector2(x - X1, z - Zc).magnitude - R); }
            { float a = Mathf.Atan2(X0 - x, z - Zc); return (2 * Leg + Turn + a * R, new Vector2(x - X0, z - Zc).magnitude - R); }
        }
        public static bool Turning(float s) { s = Mathf.Repeat(s, Lap); return s > Leg && s < Leg + Turn || s > 2 * Leg + Turn; }
    }

    /// Somebody in the race. Yours is moved by you, the others keep to the line in their own way.
    public class PylonPilot
    {
        public string Name, Plane, Hex, Trim; public float Pace, Nerve, Lane, High, Run, V, Out, Time, Late; public bool Me, Done; public int Cuts; public float Seed; float last = -1, lane0, bank; public float Bank => bank;
        public float Total => Time + Late; public int LapNow => Mathf.Clamp(1 + Mathf.FloorToInt((Run - PylonLine.Line) / PylonLine.Lap), 1, PylonLine.Laps);

        public void Fly(float dt, float clock, float gap)
        {
            if (last < 0) { last = 0; lane0 = Lane; } bool turn = PylonLine.Turning(Run + 40); float mood = Mathf.Sin(clock * 0.31f + Seed * 7) * 0.018f + Mathf.Sin(clock * 0.83f + Seed * 3) * 0.010f;
            // Everybody flies harder with somebody on their tail, and eases off a little with nobody near.
            float want = Pace * (1 + mood) * (turn ? 0.955f + 0.02f * Nerve : 1.02f) * (1 + Mathf.Clamp(-gap / 9000, -0.022f, 0.03f)); V = Mathf.MoveTowards(V, want, dt * 9); Run += V * dt * (PylonLine.R / (PylonLine.R + (turn ? Lane * 0.6f : 0)));
            Lane = lane0 + Mathf.Sin(clock * 0.23f + Seed * 5) * 9; bank = Mathf.Lerp(bank, PylonLine.Turning(Run + V * 0.35f) && PylonLine.Turning(Run - V * 0.25f) ? -Mathf.Atan(V * V / (PylonLine.R * 9.81f)) * Mathf.Rad2Deg : Mathf.Sin(clock * 0.7f + Seed) * 5, 1 - Mathf.Exp(-dt * 3.2f));
        }

        public Vector3 Spot(float clock, out Vector3 dir) { PylonLine.At(Run, out var at, out dir); var side = new Vector3(dir.z, 0, -dir.x); return at + side * Lane + Vector3.up * (High + Mathf.Sin(clock * 0.4f + Seed * 9) * 4); }

        /// You, wherever you really are: true each time a pylon was cut.
        public bool Track(Vector3 at)
        {
            var (s, wide) = PylonLine.Near(at.x, at.z); float was = Run; if (last < 0) { last = s; Run = s > PylonLine.Lap * 0.75f ? s - PylonLine.Lap : s; Out = wide; return false; } float d = Mathf.Repeat(s - last + PylonLine.Lap / 2, PylonLine.Lap) - PylonLine.Lap / 2; last = s; Run += d; Out = wide; bool cut = false;
            if (Run > Best) foreach (var p in PylonLine.Pylons) { var (ps, pw) = PylonLine.Near(p.x, p.y); float a = Mathf.Repeat(Best - ps, PylonLine.Lap), b = a + (Run - Best); if (b >= PylonLine.Lap && Run > PylonLine.Go && wide < pw - 2) { Cuts++; Late += 2; cut = true; } }
            Best = Mathf.Max(Best, Run); return cut;
        }
        public float Best = -9999;
    }

    /// Watches how you fly and says what it was: loops, rolls, a pass on your back. Points for what it was, how low, how near the
    /// people, how well it hung together, and less each time they've seen it.
    public class StuntJudge
    {
        public class Trick { public string Name; public int Points; public float At; public bool Linked; }
        public readonly List<Trick> Done = new List<Trick>(); public float Score, Chain = 1; public Vector3 Crowd = new Vector3(1640, 0, 2070); public Action<Trick> Seen = t => { };
        public float Linked, LowSum; public int Kinds => seen.Count; readonly Dictionary<string, int> seen = new Dictionary<string, int>(); float clock, roll0, pull0, rolled, pulled, rollIdle, pullIdle, pullRoll, back, edge, low, lastAt = -99, quarterAt = -99, wasUp; int quarters, quarterSide; bool pivot, loopSaid; Vector3 pullFrom; float pullUp;

        static readonly Dictionary<string, int> Worth = new Dictionary<string, int> { { "Roll", 60 }, { "Double roll", 110 }, { "Four-point roll", 150 }, { "Loop", 100 }, { "Double loop", 170 }, { "Immelmann", 120 }, { "Split S", 120 }, { "Inverted pass", 90 }, { "Knife edge", 110 }, { "Low pass", 50 }, { "Hammerhead", 150 } };
        public static IEnumerable<string> Names => Worth.Keys;

        void Add(string name, Vector3 at, float ground)
        {
            seen.TryGetValue(name, out int n); seen[name] = n + 1; float h = Mathf.Max(0, at.y - ground), far = new Vector2(at.x - Crowd.x, at.z - Crowd.z).magnitude; bool linked = clock - lastAt < 6.5f; Chain = linked ? Mathf.Min(1.6f, Chain + 0.12f) : 1; lastAt = clock; if (linked) Linked++; LowSum += Mathf.InverseLerp(260, 40, h);
            float p = Worth[name] * (n == 0 ? 1 : n == 1 ? 0.6f : n == 2 ? 0.3f : 0.12f) * Mathf.Lerp(0.75f, 1.45f, Mathf.InverseLerp(320, 40, h)) * Mathf.Lerp(1, 0.45f, Mathf.InverseLerp(500, 1500, far)) * Chain; var t = new Trick { Name = name, Points = Mathf.Max(5, Mathf.RoundToInt(p / 5) * 5), At = clock, Linked = linked }; Done.Add(t); Score += t.Points; Seen(t);
        }

        public void Watch(FlightModel f, float ground, float dt)
        {
            clock += dt; if (!f.Wild) { roll0 = f.Rolled; pull0 = f.Pulled; rolled = pulled = 0; back = edge = 0; quarters = 0; LowPass(f, ground, dt); return; }
            float dr = f.Rolled - roll0, dp = f.Pulled - pull0; roll0 = f.Rolled; pull0 = f.Pulled; float rs = Mathf.Abs(dr) / Mathf.Max(dt, 1e-4f), ps = Mathf.Abs(dp) / Mathf.Max(dt, 1e-4f), bank = Mathf.Abs(f.Bank), pitch = Mathf.Abs(f.Pitch);
            // A hammerhead: she runs out of speed going straight up, and swaps ends.
            if (f.Pivot && !pivot) Add("Hammerhead", f.Pos, ground); pivot = f.Pivot; if (pivot) { rolled = pulled = 0; return; }
            // Rolling: count while she turns, look at the sum when she stops.
            if (rs > 25) { if (rolled != 0 && Mathf.Sign(dr) != Mathf.Sign(rolled)) EndRoll(f, ground); rolled += dr; rollIdle = 0; if (Mathf.Abs(rolled) > 700) { Add("Double roll", f.Pos, ground); rolled = 0; quarters = 0; } }
            else if (rolled != 0 && (rollIdle += dt) > 0.22f) EndRoll(f, ground);
            // Pulling round: a whole circle is a loop, half of one with a roll at either end has a name of its own.
            if (ps > 9 && (pulled == 0 || Mathf.Sign(dp) == Mathf.Sign(pulled))) { if (pulled == 0) { pullFrom = f.Pos; pullUp = f.Bank; pullRoll = 0; loopSaid = false; } pulled += dp; pullRoll += Mathf.Abs(dr); pullIdle = 0; if (!loopSaid && Mathf.Abs(pulled) > 335 && pullRoll < 150 && f.Pos.y - pullFrom.y < 400) { loopSaid = true; Add("Loop", f.Pos, ground); } if (Mathf.Abs(pulled) > 690) { Add("Double loop", f.Pos, ground); pulled = 0; } }
            else if (pulled != 0 && (pullIdle += dt) > 0.45f) EndPull(f);
            if (halfAt > 0 && clock - halfAt > 5) halfAt = 0;
            // Held: on her back, on a wing tip, or low along the runway.
            back = bank > 150 && pitch < 18 && rs < 25 ? back + dt : 0; if (back > 2.4f) { Add("Inverted pass", f.Pos, ground); back = -6; }
            edge = Mathf.Abs(bank - 90) < 20 && pitch < 18 && rs < 25 && ps < 12 ? edge + dt : 0; if (edge > 1.9f) { Add("Knife edge", f.Pos, ground); edge = -6; }
            LowPass(f, ground, dt);
        }

        float halfAt, halfRise; bool halfUp;
        void EndPull(FlightModel f)
        {
            float a = Mathf.Abs(pulled); if (a > 145 && a < 225 && pullRoll < 90) { float rise = f.Pos.y - pullFrom.y; bool onBack = Mathf.Abs(f.Bank) > 110; if (rise > 40 && onBack) { halfAt = clock; halfUp = true; } else if (rise < -40 && !onBack && clock - flipAt < 7) { pulled = 0; Add("Split S", f.Pos, FloorSeen); return; } } pulled = 0;
        }
        float flipAt = -99, FloorSeen;
        void EndRoll(FlightModel f, float ground)
        {
            FloorSeen = ground; float a = Mathf.Abs(rolled); int side = rolled > 0 ? 1 : -1; rolled = 0; rollIdle = 0; bool onBack = Mathf.Abs(f.Bank) > 135, up = Mathf.Abs(f.Bank) < 45;
            if (a > 310) { quarters = 0; Add("Roll", f.Pos, ground); return; }
            if (a > 130 && a < 230) { if (up && halfAt > 0 && halfUp) { halfAt = 0; Add("Immelmann", f.Pos, ground); } if (onBack) flipAt = clock; quarters = 0; return; }
            if (a > 62 && a < 118) { quarters = side == quarterSide && clock - quarterAt < 2.2f ? quarters + 1 : 1; quarterSide = side; quarterAt = clock; if (quarters == 4) { quarters = 0; Add("Four-point roll", f.Pos, ground); } return; }
            quarters = 0;
        }

        void LowPass(FlightModel f, float ground, float dt) { low = !f.OnGround && f.Pos.y - ground < 24 && Mathf.Abs(f.Pitch) < 12 && f.V > 45 ? low + dt : 0; if (low > 2.2f) { Add("Low pass", f.Pos, ground); low = -9; } }

        /// What each of the three thinks, out of ten: one wants it low and brave, one wants to be surprised, one wants it to flow.
        public (float brave, float fresh, float flow) Marks()
        {
            float all = Mathf.Clamp01(Score / 1150), n = Mathf.Max(1, Done.Count); float M(float own) => Done.Count == 0 ? 1 : Mathf.Clamp(Mathf.Round((1.5f + 6.4f * Mathf.Pow(all, 0.75f) + 2.3f * own) * 10) / 10, 1, 10);
            return (M(Mathf.Clamp01(LowSum / n * 1.4f)), M(Mathf.Clamp01(Kinds / 7f)), M(Mathf.Clamp01(Linked / n * 1.25f)));
        }
        public float Mark { get { var (a, b, c) = Marks(); return Mathf.Round((a + b + c) / 3 * 10) / 10; } }
    }
}
