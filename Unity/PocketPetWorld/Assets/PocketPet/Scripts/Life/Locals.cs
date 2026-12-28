using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What you did to somebody, or in front of them.
    public enum Deed { Hit, Robbed, Threatened, Helped, BrokeIn }

    /// What a neighbor remembers about you. Saved.
    [Serializable]
    public class LocalMemo
    {
        public string id;
        public bool met;
        public float like;                  // -100 can't stand you, 100 would help you bury it
        public int lastDeed = -1, deedDay = -1, times, talks, talkDay = -1;
        public int heard = -1, heardDay = -99, garble;          // what others say you did, and how far the story has come
        public string heardFrom = "", heardAbout = ""; public bool told;
    }

    /// Somebody who lives here: a name, a front door, a job, habits, and a day of their own.
    public class Local
    {
        public enum Habit { EarlyBird, NightOwl, Runner, Homebody, Social, Grump, Foodie, Shopper }

        public int Index;
        public string Id, First, Last, Model;
        public Habit Trait;
        public int Skin, Hair, Top, Bottom;
        public WalkNet.Place Home, Work;
        public int Starts, Ends, Up, Bed;                // minutes of the day
        public LocalMemo Memo;
        public readonly List<WalkNet.Place> ByHome = new List<WalkNet.Place>(), ByWork = new List<WalkNet.Place>();
        internal StreetCrowd.Passer Walk;
        /// Somebody nobody follows about the streets (out west): they're home whenever they aren't at work.
        internal Func<float> Clock;

        /// Somebody whose job is the street itself: the mail, or the beat.
        public enum Duty { None, Mail, ByTheBook, OnTheTake, KindCop }
        public Duty On;
        public bool Cop => On >= Duty.ByTheBook;
        /// The doors they do, in order, and how many minutes apart.
        public readonly List<WalkNet.Place> Rounds = new List<WalkNet.Place>(); public float Each = 1.4f;
        /// In uniform right now.
        public bool OnRounds(int day, float minute) => On != Duty.None && Working(day) && minute >= Starts && minute < Ends;

        public string Name => First + " " + Last;
        public bool Female => Model.Contains("Female");
        /// Behind their own front door right now.
        public bool AtHome => Clock != null ? Clock() is var m && (Resting(m) || m < Starts || m >= Ends) : Walk != null && Walk.Now == StreetCrowd.Doing.Inside && Walk.Here == Home;
        public bool AtWork => Walk != null && Walk.Now == StreetCrowd.Doing.Inside && Walk.Here == Work;
        /// Home with the lights off.
        public bool Asleep(float minute) => AtHome && Resting(minute);
        public Vector3 Front => Home.Step ?? Home.Door;

        internal bool Resting(float m) => Bed > Up ? m < Up || m >= Bed : m >= Bed && m < Up;

        /// The same answer every time for the same person, day and moment, so a day can be picked up anywhere in it.
        static int Roll(int a, int b, int c) { unchecked { uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (int)(h % 1000); } }

        public bool Working(int day) { int d = (day + Index) % 7; return Starts < Ends && (On == Duty.Mail ? day % 7 != 0 : Work.K == WalkNet.Kind.Office ? Careers.IsWorkday(day) : d != 0 && d != 3); }

        /// Where they mean to be at this moment of this day.
        public WalkNet.Place Plan(int day, float minute, bool wet)
        {
            if (Resting(minute)) return Home;
            if (Rounds.Count > 0 && OnRounds(day, minute)) return Rounds[(int)((minute - Starts) / Each) % Rounds.Count];
            int slot = (int)(minute / 20), roll = Roll(Index, day, slot);
            if (Working(day) && minute >= Starts && minute < Ends)
            {
                int lunch = Starts + 220 + Index % 5 * 20;
                if (minute >= lunch && minute < lunch + 40) return Pick(ByWork, WalkNet.Kind.Food, Roll(Index, day, 900)) ?? Work;
                if (!wet && roll < 70) return Pick(ByWork, WalkNet.Kind.Bench, roll) ?? Work;
                return Work;
            }
            // Time of their own.
            int stay = Trait == Habit.Homebody ? 830 : Trait == Habit.Social || Trait == Habit.Runner ? 470 : 640;
            if (wet) stay += 150;
            if (minute < 6 * 60 || minute > 22.5f * 60) stay += Trait == Habit.NightOwl ? 60 : 250;
            if (roll < stay) return Home;
            // An outing lasts two slots or so: the first half of the pair decides where to.
            int why = Roll(Index, day, 500 + slot / 2);
            var want = Trait == Habit.Foodie ? (why < 650 ? WalkNet.Kind.Food : WalkNet.Kind.Shop) : Trait == Habit.Shopper ? (why < 700 ? WalkNet.Kind.Shop : WalkNet.Kind.Food)
                : why < 330 ? WalkNet.Kind.Bench : why < 640 ? WalkNet.Kind.Food : WalkNet.Kind.Shop;
            if (wet && want == WalkNet.Kind.Bench) want = WalkNet.Kind.Food;
            return Pick(ByHome, want, why) ?? Home;
        }

        static WalkNet.Place Pick(List<WalkNet.Place> from, WalkNet.Kind kind, int roll)
        {
            int n = 0; foreach (var p in from) if (p.K == kind) n++;
            if (n == 0) return null;
            n = roll % n; foreach (var p in from) if (p.K == kind && n-- == 0) return p;
            return null;
        }

        /// What they do, the way they'd say it.
        public string Job()
        {
            if (On == Duty.Mail) return "I carry the mail. Rain, snow, dogs, all of it"; if (Cop) return On == Duty.KindCop ? "I walk this beat. Wave if you need me" : On == Duty.OnTheTake ? "This is my street. I look after my friends" : "I walk this beat, and I write everything down";
            string at = Work.Name;
            switch (Work.Trade)
            {
                case "cafe": case "bakery": return "I bake at " + at;
                case "diner": return "I cook at " + at;
                case "deli": return "I run the counter at " + at;
                case "salon": return "I cut hair at " + at;
                case "tattoo": return "I do ink at " + at;
                case "flowers": return "I do the flowers at " + at;
                case "books": return "I look after the shelves at " + at;
                case "tech": return "I fix gadgets at " + at;
                case "clinic": return "I'm at the front desk of " + at;
                case "desk": return "I push paper at " + at;
                case "pharmacy": return "I fill prescriptions at " + at;
                case "laundry": return "I press shirts at " + at;
                case "parts": return "I sell parts at " + at;
                default: return "I work at " + at;
            }
        }
    }

    /// Everybody who lives in town, by name. For the rest of the game: who is this, are they in, and what did you do to them.
    public static class Locals
    {
        public static readonly List<Local> All = new List<Local>();
        /// Somebody had something done to them (or saw it): who, what, how much (1 = the usual).
        public static event Action<Local, Avatar, Deed, float> Happened;
        static LifeSave save;

        const int Many = 60;
        static readonly string[] Women = { "Rosa", "Priya", "Hannah", "Mei", "Tasha", "Ingrid", "Camila", "Joan", "Aisha", "Nora", "Bea", "Yuki", "Dolores", "Simone", "Freya", "Lupe", "Gwen", "Imani", "Petra", "Kira", "Odette", "Marisol", "Ruth", "Anouk", "Della", "Sana", "Winnie", "Greta", "Paloma", "Joy" };
        static readonly string[] Men = { "Marcus", "Theo", "Hiro", "Dmitri", "Omar", "Walt", "Andre", "Felix", "Rafael", "Gus", "Kofi", "Niall", "Vikram", "Otis", "Lars", "Mateo", "Ernie", "Jamal", "Pavel", "Cole", "Benny", "Sal", "Tomas", "Desmond", "Ravi", "Hank", "Leon", "Arlo", "Yusuf", "Milo" };
        static readonly string[] Lasts = { "Delgado", "Whitlock", "Nakamura", "Osei", "Kowalski", "Brandt", "Reyes", "Fontaine", "Achebe", "Lindqvist", "Marchetti", "Pham", "Sorensen", "Vargas", "Haddad", "Tran", "Beckett", "Moreau", "Castillo", "Iyer", "Novak", "Sinclair", "Abara", "Petrov", "Quinn", "Hale", "Ferreira", "Dubois", "Yoon", "Bright", "Calloway", "Zielinski", "Mbeki", "Ortiz", "Larkin", "Stone", "Ibarra", "Webb", "Kaplan", "Rossi" };

        internal static void Load(LifeSave s) { if (save == s) return; save = s; foreach (var l in All) l.Memo = MemoOf(l.Id); }

        static LocalMemo MemoOf(string id)
        {
            if (save == null) return new LocalMemo { id = id };
            var m = save.locals.Find(x => x.id == id);
            if (m == null) { m = new LocalMemo { id = id }; save.locals.Add(m); }
            return m;
        }

        /// The local in this body, or null for a stranger.
        public static Local Of(Avatar a) => a == null ? null : StreetCrowd.WhoIs(a);

        /// You did this to them. Strangers just take it; neighbors remember.
        public static void Did(Avatar a, Deed what, float howMuch = 1)
        {
            var l = Of(a);
            if (l != null) Did(l, what, howMuch);
            Happened?.Invoke(l, a, what, howMuch);
        }

        public static void Did(Local l, Deed what, float howMuch = 1)
        {
            float by = what == Deed.Helped ? 18 : what == Deed.Hit ? -30 : what == Deed.Robbed ? -45 : what == Deed.BrokeIn ? -40 : -20;
            var m = l.Memo; m.like = Mathf.Clamp(m.like + by * howMuch, -100, 100); m.lastDeed = (int)what; m.times++;
            if (save != null) m.deedDay = save.day;
        }

        /// Whoever lives behind the door nearest to p, within `reach`.
        public static Local AtDoor(Vector3 p, float reach = 3)
        {
            Local best = null; float near = reach * reach;
            foreach (var l in All) { var d = l.Home.Door - p; d.y = 0; if (d.sqrMagnitude < near) { near = d.sqrMagnitude; best = l; } }
            return best;
        }

        static int Mix(Vector3 p, int salt) { unchecked { uint h = (uint)(Mathf.RoundToInt(p.x * 2) * 73856093) ^ (uint)(Mathf.RoundToInt(p.z * 2) * 19349663) ^ (uint)(salt * 83492791); h ^= h >> 13; h *= 1274126177u; h ^= h >> 16; return (int)(h & 0x7fffffff); } }

        /// Gives sixty of the homes in town somebody to live in them, with a job they can walk to. The same people
        /// every time, whatever order the streets were built in.
        internal static System.Collections.IEnumerator MoveIn(WalkNet net)
        {
            All.Clear();
            var homes = net.Places.FindAll(p => p.Ok && p.K == WalkNet.Kind.Home); var jobs = net.Places.FindAll(p => p.Ok && (p.K == WalkNet.Kind.Shop || p.K == WalkNet.Kind.Food || p.K == WalkNet.Kind.Office));
            homes.Sort((a, b) => Mix(a.Door, 1).CompareTo(Mix(b.Door, 1)));
            var inCell = new Dictionary<Vector2Int, int>(); var crew = new Dictionary<WalkNet.Place, int>(); int looked = 0;
            for (int pass = 0; pass < 2 && All.Count < Many; pass++)
                foreach (var home in homes)
                {
                    if (All.Count >= Many) break;
                    var cell = new Vector2Int(Mathf.FloorToInt(home.Door.x / 260), Mathf.FloorToInt(home.Door.z / 260)); inCell.TryGetValue(cell, out int here);
                    float middle = new Vector2(home.Door.x - 30, home.Door.z + 60).magnitude;
                    if (here >= (middle < 260 ? 16 : 6) * (pass + 1) || pass == 1 && All.Exists(l => l.Home == home && home.Trade != "lobby")) continue;
                    // A job close enough to walk to that doesn't have a crew already.
                    WalkNet.Place work = null; float best = 1e9f;
                    foreach (var j in jobs)
                    {
                        float d = (j.Door - home.Door).magnitude; crew.TryGetValue(j, out int busy);
                        if (d < 25 || d > 330 || busy >= 3) continue;
                        float score = d + busy * 60 + Mix(j.Door, All.Count) % 160; if (score < best) { best = score; work = j; }
                    }
                    if (++looked % 4 == 0) yield return null;
                    if (work == null) continue;
                    inCell[cell] = here + 1; crew.TryGetValue(work, out int had); crew[work] = had + 1;
                    Add(net, home, work);
                }
            yield return null; Duties(net);
        }

        /// Two mail carriers and three beat cops, picked from the people who live closest to where they're needed.
        static void Duties(WalkNet net)
        {
            void Give(Local.Duty duty, Vector3 near, System.Predicate<WalkNet.Place> stops, int most, float from, float to, float each)
            {
                Local who = null; float best = 1e9f; foreach (var l in All) { float d = (l.Home.Door - near).sqrMagnitude; if (l.On == Local.Duty.None && !l.Model.Contains("Suit") && !l.Model.Contains("Classy") && d < best) { best = d; who = l; } }
                if (who == null) return;
                // From door to door, always the nearest one left.
                var left = net.Places.FindAll(p => p.Ok && stops(p) && (p.Door - near).sqrMagnitude < 260 * 260); var at = near;
                while (left.Count > 0 && who.Rounds.Count < most) { WalkNet.Place next = null; float d0 = 1e9f; foreach (var p in left) { float d = (p.Walk - at).sqrMagnitude; if (d < d0) { d0 = d; next = p; } } left.Remove(next); who.Rounds.Add(next); at = next.Walk; }
                if (who.Rounds.Count < 4) { who.Rounds.Clear(); return; }
                who.On = duty; who.Each = each; who.Starts = (int)(from * 60); who.Ends = (int)(to * 60); who.Up = Mathf.Min(who.Up, who.Starts - 60); who.Bed = duty == Local.Duty.OnTheTake ? 60 : who.Bed;
            }
            bool Homes(WalkNet.Place p) => p.K == WalkNet.Kind.Home; bool Shops(WalkNet.Place p) => p.K == WalkNet.Kind.Shop || p.K == WalkNet.Kind.Food;
            Give(Local.Duty.Mail, new Vector3(-20, 0, -10), Homes, 60, 9.5f, 15, 1.4f); Give(Local.Duty.Mail, new Vector3(80, 0, -185), Homes, 60, 9.5f, 15, 1.4f);
            Give(Local.Duty.KindCop, new Vector3(20, 0, -62), Shops, 24, 7, 15, 2.2f); Give(Local.Duty.OnTheTake, new Vector3(60, 0, -112), Shops, 24, 15, 23, 2.2f); Give(Local.Duty.ByTheBook, new Vector3(430, 0, -254), Shops, 24, 8, 18, 2.2f);
        }

        /// Somebody who lives behind a door out west. They aren't one of the neighbors, and nobody gossips about them.
        public static Local Stranger(int i, WalkNet.Place home, System.Func<float> clock)
        {
            var rng = new System.Random(i * 7919 + 17); var body = Avatar.Bodies[(i * 5 + 3) % Avatar.Bodies.Length].model; bool her = body.Contains("Female"); if (body == "Chef_Female" || body == "Doctor_Female_Young") body = "Casual2_Female";
            var l = new Local { Index = i, First = (her ? Women : Men)[i / 2 % 30], Last = Lasts[i * 7 % Lasts.Length], Model = body, Trait = (Local.Habit)rng.Next(8), Skin = rng.Next(6), Hair = rng.Next(8), Top = rng.Next(12), Bottom = rng.Next(8), Home = home, Work = home, Clock = clock };
            l.Id = "west" + i; l.Starts = 8 * 60 + rng.Next(8) * 15; l.Ends = l.Starts + 8 * 60 + 30; l.Up = l.Starts - 60; l.Bed = 22 * 60 + rng.Next(6) * 15; l.Memo = new LocalMemo { id = l.Id }; return l;
        }

        static void Add(WalkNet net, WalkNet.Place home, WalkNet.Place work)
        {
            int i = All.Count; var rng = new System.Random(i * 7919 + 17);
            var body = Avatar.Bodies[(i * 5 + 3) % Avatar.Bodies.Length].model; bool her = body.Contains("Female");
            if (body == "Chef_Female" || body == "Doctor_Female_Young") body = "Casual2_Female";
            var l = new Local
            {
                Index = i, Id = "local" + i, First = (her ? Women : Men)[i / 2 % 30], Last = Lasts[i * 7 % Lasts.Length], Model = body, Trait = (Local.Habit)rng.Next(8),
                Skin = rng.Next(6), Hair = rng.Next(8), Top = rng.Next(12), Bottom = rng.Next(8), Home = home, Work = work,
            };
            l.Id = l.First.ToLowerInvariant() + "-" + l.Last.ToLowerInvariant();
            bool office = work.K == WalkNet.Kind.Office, food = work.K == WalkNet.Kind.Food;
            l.Starts = office ? 8 * 60 + rng.Next(5) * 15 : food ? (rng.Next(2) == 0 ? 6 * 60 + 30 + rng.Next(3) * 20 : 14 * 60) : 8 * 60 + 40 + rng.Next(6) * 15;
            l.Ends = l.Starts + (office ? 8 * 60 + 30 : 8 * 60);
            int shift = l.Trait == Local.Habit.EarlyBird ? -50 : l.Trait == Local.Habit.NightOwl ? 100 : 0;
            l.Up = Mathf.Min(l.Starts - 60, 7 * 60 + shift); l.Bed = Mathf.Max(l.Ends + 60, 22 * 60 + 20 + shift + rng.Next(4) * 15) % (24 * 60);
            foreach (var p in net.Places)
            {
                if (!p.Ok || p.K == WalkNet.Kind.Home || p.K == WalkNet.Kind.Stop) continue;
                if (l.ByHome.FindAll(q => q.K == p.K).Count < 7 && (p.Door - home.Door).sqrMagnitude < 230 * 230) l.ByHome.Add(p);
                if (p != work && l.ByWork.FindAll(q => q.K == p.K).Count < 5 && (p.Door - work.Door).sqrMagnitude < 120 * 120) l.ByWork.Add(p);
            }
            l.Memo = MemoOf(l.Id);
            All.Add(l);
        }
    }
}
