using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PocketPet
{
    /// Higher ranks in every career get bigger daily duties and real perks.
    ///   Senior (level 3 and up): coach a teammate; free morning coffee (energy boost).
    ///   Leadership (the top three ranks): set the budget and lead the huddle; a daily
    ///     leadership bonus; leaving early no longer hurts performance.
    ///   Top job: one big call a day that shapes the business; free lunch, a bigger bonus,
    ///     and free rides to work.
    public partial class Life
    {
        /// 0 = starting out, 1 = senior, 2 = leadership, 3 = the top job.
        int Tier
        {
            get
            {
                if (MyCareer == null) return 0;
                int last = MyCareer.Titles.Length - 1, lvl = Mathf.Clamp(Save.careerLevel, 0, last);
                return lvl == last ? 3 : lvl >= last - 2 ? 2 : lvl >= 2 ? 1 : 0;
            }
        }

        static readonly string[] TierNames = { "Starting out", "Senior", "Leadership", "Top job" };

        int DailyBonus => Tier == 3 ? PayRate * 4 : Tier == 2 ? PayRate * 2 : 0;

        static readonly Dictionary<string, string> RankTaskNames = new Dictionary<string, string>
        {
            ["coach"] = "Coach a teammate",
            ["huddle"] = "Lead the team huddle",
            ["budget"] = "Set the budget",
            ["bigcall"] = "Make the big call",
        };

        /// Called after the day's normal tasks are picked.
        void AddRankTasks()
        {
            int t = Tier;
            if (t == 1) Save.tasks.Add("coach1");
            if (t >= 2)
            {
                Save.tasks.Add(t == 3 ? "bigcall1" : "budget1");
                Save.tasks.Add(Biz ? "coach1" : "huddle1");   // the office already has a stand-up
            }
        }

        /// The perks you have now, one short line each.
        List<string> Perks(int tier)
        {
            var list = new List<string>();
            if (tier >= 1) list.Add("Free coffee: +30 energy when you get to work");
            if (tier >= 2) list.Add("Bonus: $" + (tier == 3 ? PayRate * 4 : PayRate * 2) + " a day on top of pay");
            if (tier >= 2) list.Add("Flexible hours: leaving early costs no performance");
            if (tier == 3) list.Add("Free lunch: hunger refilled at work");
            if (tier == 3) list.Add("Free rides to work");
            return list;
        }

        void ArrivalPerks()
        {
            int t = Tier;
            if (t >= 1) Save[Need.Energy] += 30;
            if (t == 3) Save[Need.Hunger] = 100;
            if (t >= 1) Toast(t == 3 ? "Perks: coffee's ready and lunch is on the company." : "Perk: your morning coffee is on the house.  Energy +30");
        }

        // ---------- The duties ----------

        void SetUpRanks()
        {
            var places = new List<(Thing boss, Thing team)>();
            places.Add((Office.Boss, Office.Coworkers.Values.FirstOrDefault() ?? Office.Boss));
            foreach (var w in Jobs.Values) places.Add((w.Boss, w.Crew.Count > 0 ? w.Crew[0] : w.Boss));
            foreach (var (boss, team) in places)
            {
                if (boss == null) continue;
                team.Add(new Act { Name = "Coach a teammate", Minutes = 20, Trains = Skill.Charisma, Xp = 34, Also = new[] { (Need.Social, 10f) }, Line = "Got a minute? Let me show you.", Blocked = s => Open("coach") ? null : "Not today", Ask = () => Pick(Coaching), OnDone = l => l.Finish("coach", l.Asked) });
                boss.Add(new Act { Name = "Lead the team huddle", Minutes = 20, Trains = Skill.Charisma, Xp = 34, Also = new[] { (Need.Social, 12f) }, Line = "Okay team, gather round.", Blocked = s => Open("huddle") ? null : "Not today", Ask = () => Pick(Huddles), OnDone = l => l.Finish("huddle", l.Asked) });
                boss.Add(new Act { Name = "Set the budget", Minutes = 25, Pose = Pose.Stand, Anim = "idle", Prop = "book", Trains = Skill.Business, Xp = 36, Blocked = s => Open("budget") ? null : "Not today", Ask = () => Pick(Budgets()), OnDone = l => l.Finish("budget", l.Asked) });
                boss.Add(new Act { Name = "Make the big call", Minutes = 30, Trains = Skill.Business, Xp = 40, Line = "Here's what we're going to do.", Blocked = s => Open("bigcall") ? null : "Not today", Ask = () => Pick(BigCalls()), OnDone = l => l.BigCallDone() });
            }
        }

        void BigCallDone()
        {
            int score = Asked;
            if (score >= 2)
            {
                int prize = PayRate * 5;
                Save.money += prize;
                Finish("bigcall", score, "The big call paid off!  +$" + prize);
                Burst(You.Head + Vector3.up * 0.4f, Hud.Gold);
            }
            else Finish("bigcall", score);
        }

        static Careers.Choice C(string title, string text, params (string, int)[] options) => new Careers.Choice { Title = title, Text = text, Options = options };

        static readonly Careers.Choice[] Coaching =
        {
            C("The new hire is struggling", "Your newest teammate keeps making the same mistake.", ("Walk them through it step by step", 2), ("Just do it for them", 0), ("Tell them to figure it out", -1)),
            C("Feedback time", "A teammate asks how they're doing.", ("Honest, kind and specific", 2), ("Only the good stuff", 0), ("List everything wrong", -1)),
            C("Two teammates clash", "They keep snapping at each other.", ("Sit down with both of them", 2), ("Pick a side", -1), ("Let it blow over", 0)),
            C("Can I shadow you?", "A junior teammate wants to learn your job.", ("Bring them along today", 2), ("They can watch for an hour", 1), ("Too busy, sorry", -1)),
        };

        static readonly Careers.Choice[] Huddles =
        {
            C("Rough week", "The team looks worn out.", ("Thank them and set one clear goal", 2), ("Push for more speed", 0), ("Skip the huddle", -1)),
            C("Big rush coming", "Tomorrow will be the busiest day of the month.", ("Plan who does what", 2), ("Ask for volunteers", 1), ("Wing it", -1)),
            C("A great save", "Someone saved the day yesterday.", ("Thank them in front of everyone", 2), ("Mention it privately later", 1), ("Move on to the agenda", 0)),
        };

        Careers.Choice[] Budgets()
        {
            switch (Save.career)
            {
                case "army": return ArmyBudget();
                case "chef": return new[]
                {
                    C("Kitchen budget", "The stove is old and the walk-in fridge is acting up.", ("Fix the fridge first, food safety", 2), ("Buy a shiny new stove", 0), ("Wait and see", -1)),
                    C("Menu costs", "Steak prices jumped 30%.", ("Swap in a seasonal special", 2), ("Raise the price a little", 1), ("Quietly use cheaper cuts", -1)),
                };
                case "mechanic": return new[]
                {
                    C("Shop budget", "One lift is wobbling and the crew wants a new scanner.", ("Repair the lift, safety first", 2), ("Buy the scanner", 1), ("Neither, keep going", -1)),
                    C("Parts supplier", "A new supplier is 20% cheaper but slower.", ("Use them for jobs that can wait", 2), ("Switch everything over", 0), ("Never change suppliers", 0)),
                };
                case "medical": return new[]
                {
                    C("Clinic budget", "There's money for one: a second nurse shift or a new X-ray machine.", ("Second nurse shift, shorter waits", 2), ("New X-ray machine", 1), ("Save it for next year", -1)),
                    C("Supplies", "Bandage brand A is cheaper, brand B holds better.", ("B for wounds, A for small cuts", 2), ("All brand B", 1), ("All brand A", 0)),
                };
                case "police": return new[]
                {
                    C("Station budget", "Radios keep cutting out, and patrols want overtime.", ("Fix the radios", 2), ("Pay the overtime", 1), ("New coffee machine for the break room", -1)),
                    C("Community fund", "There's $5,000 left over this year.", ("Sponsor the youth soccer league", 2), ("Keep it for emergencies", 1), ("Flashy lights on the cruisers", -1)),
                };
                case "pharmacy": return new[]
                {
                    C("Pharmacy budget", "Restock the shelves or add a second register?", ("Restock the fast sellers", 2), ("Second register", 1), ("Redo the front window", -1)),
                    C("Staffing", "The after-work rush is getting long.", ("Hire a part-time tech for the rush", 2), ("Shorten store hours", 0), ("Everyone stays late", -1)),
                };
                default: return new[]
                {
                    C("Quarter budget", "There's $40,000 left. Where does it go?", ("Hire one more analyst", 2), ("Fancy new office chairs", 0), ("Throw a huge party", -1)),
                    C("Marketing ask", "Marketing wants double their budget.", ("Fund the half that's working", 2), ("Cut them to zero", 0), ("Give them all of it", -1)),
                };
            }
        }

        Careers.Choice[] BigCalls()
        {
            switch (Save.career)
            {
                case "army": return ArmyBigCall();
                case "chef": return new[]
                {
                    C("The critic is coming", "A famous food critic booked a table tonight.", ("Cook what we're known for", 2), ("Try a risky new dish", 0), ("Make the whole meal free", -1)),
                    C("Second restaurant", "An investor wants a Hearth Kitchen in Willow Heights.", ("Yes, with my best sous chef in charge", 2), ("Yes, and I'll run both myself", 0), ("Not yet", 1)),
                };
                case "mechanic": return new[]
                {
                    C("Fleet contract", "Maple Bus Co. wants you to service all 30 buses.", ("Take it and hire two more mechanics", 2), ("Take it with the crew we have", -1), ("Turn it down", 0)),
                    C("New shop", "A second garage is for sale out by the highway.", ("Buy it and promote my best mechanic", 2), ("Buy it and run both myself", 0), ("Pass this time", 1)),
                };
                case "medical": return new[]
                {
                    C("Flu season", "Flu cases are climbing in Maple.", ("Open a free walk-in flu clinic", 2), ("Bring in temp nurses", 1), ("Business as usual", -1)),
                    C("New wing", "The town will pay for one new wing.", ("Children's wing", 2), ("Fancy private rooms", 0), ("A bigger parking lot", -1)),
                };
                case "police": return new[]
                {
                    C("Town safety plan", "The mayor asks how to make downtown safer.", ("Foot patrols and talks with shop owners", 2), ("Cameras on every corner", 1), ("Checkpoints everywhere", -1)),
                    C("Big festival", "Maple Fest brings 5,000 visitors this weekend.", ("Plan every shift and exit route", 2), ("Ask the next town for help", 1), ("Same as a normal weekend", -1)),
                };
                case "pharmacy": return new[]
                {
                    C("Buyout offer", "A big chain wants to buy your pharmacy.", ("Stay independent", 2), ("Partner with Maple Clinic", 1), ("Sell it", 0)),
                    C("Delivery service", "Customers want prescriptions delivered.", ("Start with seniors and new parents", 2), ("Deliver to everyone at once", 0), ("No deliveries", -1)),
                };
                default: return new[]
                {
                    C("Buyout offer", "A big rival wants to buy Brightside Co.", ("Say no, we're growing", 2), ("Ask the team first", 1), ("Sell and walk away rich", 0)),
                    C("Expansion", "Open a second office in a new city?", ("Start small, one floor", 2), ("Not this year", 1), ("Go big, three floors", -1)),
                };
            }
        }

        System.Collections.IEnumerator RankShots(Func<string, float, System.Collections.IEnumerator> snap)
        {
            Hud.CloseModal();
            if (ShopIn != null) LeaveVilla();
            You.ResetAll();
            if (InCar) ExitCar();
            Hire(Careers.Find("police"));
            Hud.CloseModal();
            Save.day = 1; Save.minute = 9 * 60 + 10; Save.endedDay = -1; Save.careerLevel = MyCareer.Titles.Length - 1; Save.perf = 85;
            Save.taskDay = -1; Save.lastWorkedDay = -1;
            EnterOffice();
            yield return snap("143-top-job-tasks", 3f);
            OpenJobs();
            yield return snap("144-top-job-perks", 1.2f);
            Hud.CloseModal();
            Decide(Pick(BigCalls()), _ => { });
            yield return snap("145-big-call", 1.2f);
            Hud.CloseModal();
            ResumeAfterDecision();
            You.ResetAll();
            LeaveOffice();
        }
    }
}
