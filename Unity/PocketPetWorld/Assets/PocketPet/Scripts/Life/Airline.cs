using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A way between two airports that you have the right to fly.
    [Serializable]
    public class AirRoute
    {
        public int id; public string from, to; public float price = 1; public int opened, flown, people; public long earned; public float full;     // full: how full the seats have been lately
        public AirWorld.Port A => AirWorld.Of(from); public AirWorld.Port B => AirWorld.Of(to); public float Km => AirWorld.Km(A, B);
    }
    /// One departure on a plane's day wheel: which route, and the minute of the day it leaves. It's always there and back.
    [Serializable] public class AirSlot { public int route, at; }
    /// A trip that's on its way right now.
    [Serializable]
    public class AirTrip
    {
        public int route; public double left; public int go, turn, back, paxOut, paxBack, late; public bool there, mine; public string who = ""; public float rate; public int seen;
        public int All => go + turn + back;
    }
    /// Somebody who works for your airline. Role: 0 pilot, 1 cabin crew, 2 mechanic, 3 gate staff.
    [Serializable]
    public class AirHand
    {
        public string name, plane = "", friend = "", foe = ""; public int role, look, wage, ask, quirk, days, flights, landings; public float skill = 4, mood = 70, tired; public double off, wooed; public int course; public bool woman;
        public string First => name.Split(' ')[0];
    }
    /// Something going on somewhere that makes everybody want to fly there, or nobody.
    [Serializable] public class AirBuzz { public string port, what; public float much; public double until; }
    /// Where one of the regulars is in their story, and how they feel about you.
    [Serializable] public class AirGuest { public string id; public int step, trips; public float like = 50; public double next; }

    [Serializable]
    public class AirlineSave
    {
        public string name = "", hex = "#12315E", trim = "#2D6CDF"; public double clock = 6 * 60; public float stars = 3, fame, hands; public int purse, day, nextRoute = 1, trips, people, paid, rivalAt, oddsFlown; public long earned; public bool open;
        public AirShowSave show = new AirShowSave(); public bool noRings; public List<int> gates = new List<int>(); public List<AirRoute> routes = new List<AirRoute>(); public List<AirHand> crew = new List<AirHand>(), asking = new List<AirHand>(); public List<AirBuzz> buzz = new List<AirBuzz>(); public List<AirGuest> guests = new List<AirGuest>(); public List<string> news = new List<string>(), rights = new List<string>(), odds = new List<string>(); public List<AirFoe> foes = new List<AirFoe>(); public List<AirLoad> loads = new List<AirLoad>(); public int nextLoad, nights; public double nextSpecial, agent; public float eye; public List<int> hidLately = new List<int>(); public AirTerm term = new AirTerm(); public AirWar war = new AirWar();     // rights: cities you may land at
    }

    /// How the airline runs: who wants to fly, when planes leave and come back, what it earns, how people feel about it.
    /// It keeps its own clock (a day on the wheel takes about forty minutes of play) and its own purse, which can run dry but
    /// never touches your money. No scene code in here, so whole months can be run and checked alone.
    public partial class Airline
    {
        public AirlineSave A; public List<OwnedPlane> Planes; public System.Random R = new System.Random();
        /// What the game tells it and what it tells the game.
        public Func<int> Stage = () => 3; public Func<OwnedPlane, string> Base = p => "MPL"; public Func<OwnedPlane, bool> Busy = p => false; public Func<float> Storm = () => 0;     // storm: 0 fine to 1 nothing flies
        public Func<int> Month = () => 6; public Func<bool> Rush = () => false; public Action<string, string, string> Say = (key, from, text) => { }; public Action<int> PayOut = n => { };
        public Action<OwnedPlane, AirTrip> Left = (p, t) => { }, Home = (p, t) => { };

        public const int Day = 1440;
        public int Minute => (int)(A.clock % Day); public int Today => (int)(A.clock / Day);
        public AirRoute Route(int id) { foreach (var r in A.routes) if (r.id == id) return r; return null; }

        // ---------- What a plane can do ----------

        /// How far she goes in kilometers, how fast in km/h, and what her seats go for next to an airliner's: small ones are hired whole.
        public static (float km, float kmh, float fare) Legs(string id) => id switch
        {
            "sr22" => (1500, 330, 3.0f), "baron" => (2300, 370, 3.0f), "caravan" => (1700, 310, 2.7f), "dhc6" => (1400, 300, 2.9f), "kingair" => (3300, 540, 4.2f), "cj4" => (3900, 800, 5.6f), "lear" => (3300, 830, 5.2f), "g650" => (13500, 920, 8.2f),
            "cv440" => (1900, 460, 1.7f), "atr72" => (1500, 510, 1.35f), "e175" => (4000, 830, 1.35f), "737" => (5600, 830, 1.12f), "a320" => (6100, 830, 1.12f), "787" => (14100, 905, 1.35f), 
            "p51" or "pitts" or "extra" or "geebee" => (1, 300, 0),      // one seat: nobody books it
            "cub" => (420, 125, 3.4f), "a5" => (680, 165, 3.8f), "kestrel" => (1800, 340, 3.0f), "kodiak" => (2000, 320, 2.75f), "dhc6s" => (1500, 315, 2.95f), "pc12" => (3300, 520, 4.0f), "dc3" => (2400, 300, 1.8f), "sf50" => (2200, 560, 5.2f), "lear45" => (3700, 835, 5.4f), "cl650" => (7400, 870, 6.8f), "f8x" => (11900, 910, 8.0f),
            "dash8" => (2000, 640, 1.35f), "crj7" => (2700, 830, 1.35f), "a220" => (6300, 830, 1.24f), "max8" => (6500, 838, 1.17f), "a321" => (7400, 833, 1.12f), "757" => (7200, 850, 1.13f), "767" => (11000, 850, 1.28f), "a330" => (13400, 870, 1.33f), "777" => (13600, 905, 1.42f),
            "737f" => (5400, 830, 1.12f), "767f" => (8200, 850, 1.28f), "747f" => (9200, 910, 1.45f), "conc" => (7200, 2150, 3.9f), _ => (14300, 910, 1.55f),
        };
        /// Seats you can sell: up front in a small one somebody has to fly it.
        public static int Seats(AirSpec s) => s.Card.seats - (!Freight(s) && s.Card.seats <= 10 ? 1 : 0);
        public static bool Small(AirSpec s) => s.Stock.seats < 20;
        /// Seats out, a big door in her side: what she sells is tons.
        public static bool Freight(AirSpec s) => s.Fit != null && s.Fit.Freight;
        /// How far she goes with what's been bolted onto her.
        public static float Range(AirSpec s) => Legs(s.Id).km * (s.Fit?.Reach ?? 1);

        /// Minutes in the air one way, on the airline's clock. The world's a bit smaller here than the real one.
        public static int Air(AirSpec s, float km) => Mathf.RoundToInt(16 + km / Legs(s.Id).kmh * 60 * 0.62f);
        public static int Turn(AirSpec s) => Small(s) ? 20 : s.Stock.seats < 100 ? 30 : s.Stock.seats < 200 ? 40 : 65;
        /// The whole block on the wheel: out, a turn there, back, and getting ready for the next one.
        public static int Block(AirSpec s, AirRoute r) => Air(s, r.Km) * 2 + Turn(s) * 2;

        /// Why she can't fly it, or null.
        public string Cannot(AirSpec s, AirRoute r)
        {
            if (r.Km > Range(s)) return "Too far for her. She runs dry at " + Mathf.RoundToInt(Range(s) * 0.621f / 10) * 10 + " miles."; int need = s.Card.need;
            foreach (var p in new[] { r.A, r.B }) { int run = Runway(p, out bool grass); if (need > run && !(need <= 700 && run >= 700)) return "The runway at " + p.Name + " is too short for her."; if (grass && !s.Grass) return p.Name + " is grass, and she needs pavement."; }
            return null;
        }
        public int Runway(AirWorld.Port p, out bool grass) { int st = Stage(); grass = p.Code == "EAS" && st <= 1; return p.Code != "EAS" ? p.Run : st >= 3 ? 1500 : st == 2 ? 1100 : 700; }

        /// How many routes you may have open: more gates, more routes.
        public int MostRoutes => (Stage() >= 3 ? 30 : Stage() == 2 ? 10 : 4) + A.gates.Count * 2;
        /// What a gate at Maple costs a day, out of the purse. The two long stands at the ends of C cost more.
        public static int GateRent(int g) => g == 17 || g == 23 ? 22000 : 12000;
        /// A plane with her own gate turns round faster, and people would rather walk down a bridge than out in the rain.
        static float Bridge(OwnedPlane p) => p.gate > 0 ? 1.12f : 1; static int Turn(OwnedPlane p) => p.gate > 0 ? Turn(p.Spec) * 3 / 4 : Turn(p.Spec);

        // ---------- Who wants to go ----------

        /// One seat, one way, before you turn the dial.
        public static float Fare(AirSpec s, float km) => Plain(s, km) * (s.Fit?.Fare(km, Small(s)) ?? 1); static float Plain(AirSpec s, float km) => (62 + 0.42f * Mathf.Pow(km, 0.78f)) * Legs(s.Id).fare;
        public static int Ticket(AirSpec s, AirRoute r) => Mathf.Max(5, Mathf.RoundToInt(Fare(s, r.Km) * r.price / 5) * 5);

        /// How a place sells right now: skiers in winter, beaches when it's cold at home, a big game, a holiday.
        public float Season(AirWorld.Port p)
        {
            float k = 1; int m = Month(); bool cold = m == 12 || m <= 3, hot = m >= 6 && m <= 8; if (p.Ski) k *= cold ? 1.7f : hot ? 0.75f : 0.9f; if (p.Beach) k *= p.Lat < 0 ? (cold ? 1.4f : 0.9f) : cold ? 1.25f : hot ? 1.45f : 1; if (!p.Near && !p.Home && p.Lon > -30 && p.Lon < 40 && hot) k *= 1.3f; if (Rush()) k *= 1.45f;
            foreach (var b in A.buzz) if (b.port == p.Code && b.until > A.clock) k *= b.much; return k;
        }
        public AirBuzz BuzzAt(string port) { foreach (var b in A.buzz) if (b.port == port && b.until > A.clock) return b; return null; }

        /// People a day who'd fly it at the plain price.
        public float Want(AirRoute r)
        {
            float home = (r.A.Home ? r.A.Size : 0.5f) * (0.45f + 0.19f * A.stars + Mathf.Min(0.5f, A.fame * 0.05f)), far = r.B.Size; return 1050 * home * Mathf.Pow(far, 0.85f) * Season(r.B) * (r.B.Near ? 0.5f : 1) * Share(r) * Hall2(r);
        }
        public static float Mood(float price) => Mathf.Exp(-1.25f * (price - 1));
        /// Mornings and early evenings fill up. Nobody loves a flight at three.
        public static float Hour(int minute) { float h = minute / 60f; float Bump(float at, float wide) { float d = Mathf.Abs(Mathf.DeltaAngle(h * 15, at * 15)) / 15; return Mathf.Exp(-d * d / (wide * wide)); } return 0.34f + 0.72f * Mathf.Max(Bump(8.2f, 2.6f), Mathf.Max(Bump(17.6f, 3.0f), 0.62f * Bump(13, 3.4f))); }
        /// Flights a day on a route, all planes together.
        public int Daily(int route) { int n = 0; foreach (var p in Planes) if (p.slots != null) foreach (var s in p.slots) if (s.route == route) n++; return n; }

        /// Seats that would fill on this departure, before luck.
        public float Fill(AirSpec s, AirRoute r, int at, int flights)
        {
            float day = Want(r); if (Freight(s)) return Mathf.Min(Seats(s), (8 + day * 0.10f) * Mood(r.price) / (0.5f + 0.5f * Mathf.Max(1, flights)));      // boxes don't mind what time it is
            if (Small(s)) { float few = (5 + day * 0.05f) * (0.55f + Seats(s) * 0.09f); return Mathf.Min(Seats(s), few * Hour(at) * Mood(r.price) / (0.35f + 0.65f * Mathf.Max(1, flights)) * 2.2f); }
            return Mathf.Min(Seats(s), day * Hour(at) * Mood(r.price) / (0.6f + Mathf.Max(1, flights)) * 1.25f);
        }

        /// Fuel, fees, food and wear for the round trip, and what a mechanic's worth takes off it.
        public float Cost(AirSpec s, AirRoute r) { float full = (s.Stock.seats - (Small(s) ? 1 : 0)) * Plain(s, r.Km); return 2 * (full * (Small(s) ? 0.3f : 0.36f) * (s.Fit?.Thirst ?? 1) + 30 + (Freight(s) ? 0 : s.Card.seats * 1.5f)) * (1 - 0.012f * Mathf.Min(8, Skill(2) * Count(2) / Mathf.Max(1, Planes.Count))); }

        /// What a trip at this time should bring in, for the wheel and the price dial.
        public int Guess(AirSpec s, AirRoute r, int at, int flights) => Mathf.RoundToInt(2 * Fill(s, r, at, flights) * Ticket(s, r) - Cost(s, r));

        // ---------- The wheel ----------

        /// Is this stretch of her day free? `skip` is the flight being moved.
        public bool Free(OwnedPlane p, AirRoute r, int at, AirSlot skip = null)
        {
            int len = Block(p.Spec, r); if (len > Day) return false; foreach (var s in p.slots) { if (s == skip) continue; var o = Route(s.route); if (o == null) continue; int gap = Mod(at - s.at), other = Block(p.Spec, o); if (gap < other || Mod(s.at - at) < len) return false; } return true;
        }
        static int Mod(int m) => (m % Day + Day) % Day;
        /// The best-selling free moment for one more, or -1.
        public int Best(OwnedPlane p, AirRoute r) { int best = -1; float most = 0; for (int at = 0; at < Day; at += 15) if (Free(p, r, at)) { float h = Hour(at) + 0.6f * Hour(Mod(at + Block(p.Spec, r) / 2)); if (h > most) { most = h; best = at; } } return best; }
        /// Minutes a day she's working.
        public int Worked(OwnedPlane p) { int n = 0; foreach (var s in p.slots) { var r = Route(s.route); if (r != null) n += Block(p.Spec, r); } return n; }

        // ---------- The crew she needs ----------

        /// One team flies twelve hours. A longer day takes a second.
        public int Teams(OwnedPlane p) { int w = Worked(p); return w == 0 ? 0 : w > 720 ? 2 : 1; }
        public List<AirHand> Crew(OwnedPlane p, int role) => A.crew.FindAll(c => c.role == role && c.plane == p.tail);
        bool Ready(AirHand c) => c.off <= A.clock && c.course == 0;
        public bool NeedsCabin(AirSpec s) => s.Stock.seats >= 20 && !Freight(s);
        int Count(int role) { int n = 0; foreach (var c in A.crew) if (c.role == role) n++; return n; }
        float Skill(int role) { float s = 0; int n = 0; foreach (var c in A.crew) if (c.role == role) { s += c.skill; n++; } return n == 0 ? 0 : s / n; }

        /// Why she isn't going anywhere, or null.
        public string Grounded(OwnedPlane p)
        {
            if (p.slots == null || p.slots.Count == 0) return "Nothing on her wheel."; if (Worn(p) is string worn) return worn; if (!Crew(p, 0).Exists(Ready)) return Crew(p, 0).Count == 0 ? "No pilot." : "Her pilot is off."; if (NeedsCabin(p.Spec) && !Crew(p, 1).Exists(Ready)) return Crew(p, 1).Count == 0 ? "No cabin crew." : "Her cabin crew is off."; return null;
        }

        /// The part that keeps her on the ground, in words, or null.
        public static string Worn(OwnedPlane p) => (p.Spec.Fit?.Dead ?? -1) switch { 0 => "Her engines are worn out. Get her in the hangar.", 1 => "Her tires are down to the cords. Get her in the hangar.", 2 => "There's a crack in her skin. Get her in the hangar.", 3 => "Her instruments are dead. Get her in the hangar.", _ => null };

        // ---------- Time ----------

        /// Lets the clock run. A night's sleep comes in one go and is walked through five minutes at a time.
        public void Run(double minutes)
        {
            minutes = Math.Min(minutes, 2 * Day); while (minutes > 0) { double step = Math.Min(5, minutes); minutes -= step; double was = A.clock; A.clock += step; Step(was, A.clock); if ((int)(was / Day) != (int)(A.clock / Day)) Midnight(); }
        }

        void Step(double was, double now)
        {
            foreach (var p in Planes)
            {
                if (p.slots == null) p.slots = new List<AirSlot>(); var t = p.trip != null && p.trip.route > 0 ? p.trip : null;
                if (t != null && !t.mine) { if (!t.there && now >= t.left + t.go) { t.there = true; Landed(p, t); } if (now >= t.left + t.All) { p.trip = null; Finish(p, t); } continue; }
                if (t != null) continue; int a = (int)(was % Day), b = a + (int)Math.Ceiling(now - was); AirSlot due = null; foreach (var s in p.slots) if (s.at >= a && s.at < b || s.at + Day >= a && s.at + Day < b) { due = s; break; } if (due != null) Leave(p, due);
            }
            LivesTick(now - was);
        }

        /// How much good people in the tower help: 0 is nobody, 1 is never late.
        public Func<OwnedPlane, float> Tower = p => 0;
        void Leave(OwnedPlane p, AirSlot slot)
        {
            var r = Route(slot.route); if (r == null || Busy(p)) return; var s = p.Spec; if (Cannot(s, r) != null || Grounded(p) != null) return; if (p.leased && p.missed >= 2) return; float storm = Storm();
            if (R.NextDouble() < storm * 0.55 - 0.1) { News("The " + s.Name + " to " + r.B.Name + " was called off. Nothing's flying in this."); return; }
            int n = Daily(r.id); float luck = (0.82f + 0.34f * (float)R.NextDouble()) * Bridge(p); var t = new AirTrip { route = r.id, left = A.clock, go = Air(s, r.Km), turn = Turn(p), back = Air(s, r.Km) }; t.paxOut = Mathf.Clamp(Mathf.RoundToInt(Fill(s, r, slot.at, n) * luck), 1, Seats(s)); t.paxBack = Mathf.Clamp(Mathf.RoundToInt(Fill(s, r, Mod(slot.at + t.go + t.turn), n) * (0.82f + 0.34f * (float)R.NextDouble()) * Bridge(p)), 1, Seats(s));
            // Late: tired people, bad weather, not enough hands on the ground.
            float bad = 0.07f + storm * 0.6f; foreach (var c in A.crew) if (c.plane == p.tail) bad += Mathf.Max(0, c.tired - 60) * 0.004f + Mathf.Max(0, 35 - c.mood) * 0.004f; float gates = (Count(3) + 1f) * (0.6f + 0.08f * Skill(3)) / Mathf.Max(1, Planes.Count); bad += Mathf.Clamp01(0.7f - gates) * 0.22f; float hands = (Count(2) + 0.5f) * (0.6f + 0.08f * Skill(2)) / Mathf.Max(1, Planes.Count); bad += Mathf.Clamp01(0.6f - hands) * 0.22f;
            bad += s.Fit?.Risk ?? 0; bad *= 1 - Tower(p); if (R.NextDouble() < bad) { t.late = 10 + (int)(R.NextDouble() * R.NextDouble() * 90) + (int)(storm * 40); t.left += t.late; }
            p.trip = t; Board(p, r, t); Left(p, t);
        }

        /// You're flying this one yourself, or sitting in the back of it: it leaves when you do.
        public AirTrip Mine(OwnedPlane p, AirRoute r)
        {
            var s = p.Spec; int n = Mathf.Max(1, Daily(r.id)); var t = new AirTrip { route = r.id, left = A.clock, mine = true, go = Air(s, r.Km), turn = Turn(p), back = Air(s, r.Km) }; int Some(int at) => Mathf.Clamp(Mathf.RoundToInt(Fill(s, r, at, n) * (0.82f + 0.34f * (float)R.NextDouble()) * Bridge(p)), 1, Seats(s)); t.paxOut = Some(Minute); t.paxBack = Some(Mod(Minute + t.go + t.turn)); p.trip = t; Board(p, r, t); return t;
        }

        void Landed(OwnedPlane p, AirTrip t) { var r = Route(t.route); if (r != null) Customs(p, r, t); }
        /// You set her down there yourself.
        public void There(OwnedPlane p, AirTrip t) => Landed(p, t);

        /// Back at the gate: the money, what people thought of it, and who learned something.
        public void Finish(OwnedPlane p, AirTrip t)
        {
            var r = Route(t.route); var s = p.Spec; if (r == null) { Home(p, t); return; } int seats = Seats(s); float skill = 0, care = 0, joy = 0; int a = 0, b = 0;
            foreach (var c in A.crew) if (c.plane == p.tail) { if (c.role == 0) { skill += c.skill; a++; } else if (c.role == 1) { care += c.skill; b++; } joy += c.mood; } if (a > 0) skill /= a; if (b > 0) care /= b; if (a + b > 0) joy /= a + b; if (!NeedsCabin(s)) care = skill * 0.7f + 2; if (t.mine) skill = Mathf.Max(skill, 7);
            // Out of five: good hands up front, a smile in the back, on time, a fair price.
            float rate = 2.55f + 0.09f * skill + 0.12f * care + 0.006f * (joy - 50) - 0.018f * t.late - Mathf.Max(0, r.price - 1.15f) * 1.5f + Mathf.Max(0, 1 - r.price) * 0.5f + ((float)R.NextDouble() - 0.5f) * 0.7f + t.rate + (s.Fit?.Joy(r.Km) ?? 0); bool boxes = Freight(s); if (p.fame > 1) rate += 0.15f; rate = Mathf.Clamp(rate, 1, 5); int people = t.paxOut + t.paxBack; t.rate = rate; if (s.Fit != null) for (int leg = 0; leg < 2; leg++) s.Fit.Fly(t.go / 60f, people / 2, R);
            if (!boxes) A.stars = Mathf.Lerp(A.stars, rate, Mathf.Clamp(0.03f + people * 0.00006f, 0.03f, 0.06f)); int take = Mathf.RoundToInt(people * Ticket(s, r) - Cost(s, r)); A.purse += take; A.earned += take; A.trips++; if (!boxes) A.people += people; if (!boxes) A.fame = Mathf.Min(10, A.fame + (rate - 3) * 0.004f * Mathf.Sqrt(people / 40f)); if (A.fame < 0) A.fame = 0;
            r.flown++; if (!boxes) r.people += people; r.earned += take; r.full = r.flown == 1 ? people / (2f * seats) : Mathf.Lerp(r.full, people / (2f * seats), 0.3f); p.flights += 2; p.hours += t.go / 30f;
            foreach (var c in A.crew) if (c.plane == p.tail) { c.flights += 2; Learn(c, 0.02f + t.All * 0.00005f); c.tired = Mathf.Min(100, c.tired + t.All / 60f * 5.2f / Mathf.Max(1, Crew(p, c.role).Count)); }
            Mechanics(); Deliver(p, r, t); if (!boxes) Stories(p, r, t, take); Home(p, t);
        }

        void Learn(AirHand c, float n) => c.skill = Mathf.Min(10, c.skill + n * (c.quirk == 3 ? 1.6f : 1) * (1.15f - c.skill * 0.1f));

        /// Every midnight on the airline's clock: wages, what's left over goes to you, and something new somewhere in the world.
        void Midnight()
        {
            A.day++; int pay = 0; foreach (var c in A.crew) { pay += c.wage; c.days++; } if (A.purse >= pay) A.purse -= pay; else { bool any = pay > 0; A.purse = 0; if (any) { foreach (var c in A.crew) c.mood = Mathf.Max(0, c.mood - 9); Say("airpay", "Hank", "The airline couldn't cover everybody's pay today. They won't take that many times."); } }
            float hands = 0; foreach (var c in A.crew) if (c.role == 2 && Ready(c)) hands += 0.03f + 0.055f * c.skill; A.hands = Mathf.Min(hands * 1.5f, A.hands + hands); Mechanics(); int rent = Rents(); int keep = pay * 2 + rent * 2 + 4000 + Planes.Count * 1500; if (A.purse > keep * 1.3f) { int over = (A.purse - keep) / 100 * 100; A.purse -= over; over -= Owners(over); A.paid += over; PayOut(over); }
            A.buzz.RemoveAll(b => b.until <= A.clock); if (A.routes.Count > 0 && R.NextDouble() < 0.16) Buzz(); Applicants(); Rivalry(); Shippers(); Watching(); TermNight(); WarNight();
        }

        /// A day's rent for every gate at Maple. One the purse can't cover goes back to the airport; it never comes to you for the money.
        int Rents()
        {
            int all = 0; for (int i = 0; i < A.gates.Count; i++)
            {
                int g = A.gates[i], rent = GateRent(g); if (A.purse >= rent) { A.purse -= rent; all += rent; continue; }
                A.gates.RemoveAt(i--); foreach (var p in Planes) if (p.gate == g + 1) p.gate = 0; Say("gate" + g, "Maple International", "The airline couldn't cover the rent on Gate " + "ABC"[g / 8] + (g % 8 + 1) + ", so it's back with the airport. You can have it again whenever you like.");
            }
            return all;
        }

        /// Overnight, and whenever one comes home, your mechanics take the worst part first, for as long as their hands and the purse last.
        void Mechanics()
        {
            for (int i = 0; i < 40 && A.hands > 0.01f; i++)
            {
                OwnedPlane p = null; float most = 0.3f; foreach (var o in Planes) if (o.trip == null && o.Spec.Fit is AirFit x && x.Most > most) { most = x.Most; p = o; } if (p == null) return; var f = p.Spec.Fit; int part = f.Worst; float by = Mathf.Min(A.hands, f.worn[part]); int cost = Mathf.RoundToInt(f.MendCost(p.Spec.Stock.price, part, true) * by / Mathf.Max(0.05f, f.worn[part])); if (cost > A.purse) return; A.purse -= cost; A.hands -= by; f.worn[part] -= by; if (f.worn[part] < 0.02f) f.Mend(part);
            }
        }

        static readonly (string what, float much, Func<AirWorld.Port, bool> fits)[] Buzzes =
        {
            ("the championship game", 2.4f, p => p.Big), ("a music festival", 2.0f, p => p.Beach || p.Big), ("fresh powder, two feet of it", 2.2f, p => p.Ski), ("a film shoot everybody wants to see", 1.6f, p => !p.Near), ("a trade show", 1.7f, p => p.Size > 0.6f), ("a meteor shower, best seen from there", 1.8f, p => p.Near || p.Ski),
            ("a hurricane warning", 0.35f, p => p.Beach && p.Lat < 35 && p.Lat > 0 && !p.Near), ("an airport strike", 0.5f, p => p.Lon > -30), ("a reunion tour nobody saw coming", 2.1f, p => p.Size > 0.5f),
        };
        void Buzz()
        {
            var r = A.routes[R.Next(A.routes.Count)]; var p = R.Next(3) > 0 ? r.B : AirWorld.Ports[2 + R.Next(AirWorld.Ports.Length - 2)]; if (BuzzAt(p.Code) != null) return; var fit = new List<(string what, float much, Func<AirWorld.Port, bool> fits)>(); foreach (var b in Buzzes) if (b.fits(p)) fit.Add(b); if (fit.Count == 0) return; var x = fit[R.Next(fit.Count)];
            A.buzz.Add(new AirBuzz { port = p.Code, what = x.what, much = x.much, until = A.clock + Day * (1.2 + R.NextDouble() * 2.4) }); bool mine = A.routes.Exists(o => o.to == p.Code); Say("airbuzz" + A.day, "Hank", p.Name + " has " + x.what + ". " + (x.much < 1 ? "Nobody's booking it. Might want that plane somewhere else for a bit." : mine ? "The phones won't stop. You could charge more, or fly more." : "Everybody wants in, and we don't fly there."));
        }

        public void News(string line) { A.news.Add(line); while (A.news.Count > 24) A.news.RemoveAt(0); }

        // ---------- Routes ----------

        public string NoRoute(AirWorld.Port a, AirWorld.Port b)
        {
            if (a == b) return ""; if (!a.Home) return "Your planes live at Eastgate and Maple. Start there."; if (A.routes.Exists(r => r.from == a.Code && r.to == b.Code || r.from == b.Code && r.to == a.Code)) return "You already fly that."; if (A.routes.Count >= MostRoutes) return Stage() < 3 ? "No more gates. Grow the airfield first." : "Every gate is taken."; return null;
        }
        public AirRoute Open(AirWorld.Port a, AirWorld.Port b, int today) { var r = new AirRoute { id = A.nextRoute++, from = a.Code, to = b.Code, opened = today }; A.routes.Add(r); A.open = true; return r; }
        public void Close(AirRoute r) { A.routes.Remove(r); A.foes.RemoveAll(f => f.route == r.id); foreach (var p in Planes) p.slots?.RemoveAll(s => s.route == r.id); }
        /// Puts her on it at the best free moment. Null when it worked.
        public string Add(OwnedPlane p, AirRoute r, int at = -1)
        {
            p.slots ??= new List<AirSlot>(); var no = Cannot(p.Spec, r); if (no != null) return no; if (at < 0) at = Best(p, r); if (at < 0 || !Free(p, r, at)) return "There's no room left in her day."; p.slots.Add(new AirSlot { route = r.id, at = at }); p.slots.Sort((x, y) => x.at.CompareTo(y.at)); return null;
        }
    }
}
