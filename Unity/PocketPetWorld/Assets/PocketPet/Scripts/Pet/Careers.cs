using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The five careers. Once the pet is a teen it can take a job at one of the
    /// workplaces in town. Each shift is a short mini-game; good shifts lead to
    /// promotions, a bigger paycheck and a new title.
    public static class Careers
    {
        public class Career
        {
            public string Id, Name, Place, Game, Pitch, How, Header;
            public Skill Skill;
            public string[] Titles;
        }

        public static readonly List<Career> All = new List<Career>
        {
            new Career { Id = "chef", Name = "Chef", Place = "Cafe", Game = "orders", Skill = Skill.Cooking,
                Pitch = "Cook up orders at the cafe.", How = "Tap the food in the order. Finish as many plates as you can!",
                Titles = new[] { "Dishwasher", "Line cook", "Sous chef", "Head chef", "Master chef" } },
            new Career { Id = "musician", Name = "Musician", Place = "Music hall", Game = "rhythm", Skill = Skill.Music,
                Pitch = "Play gigs at the music hall.", How = "Tap a lane when its note reaches the line.",
                Titles = new[] { "Street busker", "Band member", "Lead singer", "Touring star", "Music legend" } },
            new Career { Id = "scientist", Name = "Scientist", Place = "Lab", Game = "potions", Skill = Skill.Smarts,
                Pitch = "Mix potions and make discoveries.", How = "Watch the flasks light up, then tap them in the same order.",
                Titles = new[] { "Lab helper", "Researcher", "Inventor", "Lead scientist", "Genius" } },
            new Career { Id = "ranger", Name = "Ranger", Place = "Trail lookout", Game = "cleanup", Skill = Skill.Fitness,
                Pitch = "Keep the park and trail clean and safe.", How = "Tap the litter before it blows away. Leave the flowers!",
                Titles = new[] { "Trail helper", "Junior ranger", "Park ranger", "Head ranger", "Forest guardian" } },
            new Career { Id = "boss", Name = "Boss", Place = "Office", Game = "decisions", Skill = Skill.Charm,
                Pitch = "Run the office and make big calls.", How = "Red stamp means do it now. Blue means later. Sort fast!",
                Titles = new[] { "Intern", "Assistant", "Manager", "Director", "CEO" } },
        };

        public const int ShiftsPerPromotion = 3;
        public const int ShiftsPerDay = 3;
        public const int GoodScore = 12;

        public static Career Get(string id) => string.IsNullOrEmpty(id) ? null : All.Find(c => c.Id == id);
        public static Career AtPlace(string place) => All.Find(c => c.Place == place);
        public static Career Current(Progress p) => Get(p.career);

        public static int Pay(int level, int score) => 15 + level * 10 + Mathf.Clamp(score, 0, 30);

        public static string Title(Progress p)
        {
            var c = Get(p.career);
            if (c == null) return null;
            return c.Titles[Mathf.Clamp(p.careerLevel - 1, 0, c.Titles.Length - 1)];
        }

        public static bool IsShift(PetAction a) => a.Label.StartsWith("Work a shift");
        public static bool IsJoin(PetAction a) => a.Label.StartsWith("Become a") || a.Label.StartsWith("Switch to");

        public static int ShiftsLeftToday(Progress p)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            return p.lastShift == today ? Mathf.Max(0, ShiftsPerDay - p.shiftsToday) : ShiftsPerDay;
        }

        /// Fills a workplace's actions for this pet: take the job, or work a shift.
        public static void Prepare(Interactable spot, Progress p)
        {
            var career = AtPlace(spot.Title);
            if (career == null) return;
            spot.Actions.RemoveAll(a => IsShift(a) || IsJoin(a));
            if (p.career == career.Id)
                spot.Actions.Insert(0, new PetAction { Label = "Work a shift", Need = NeedKind.Social, Gain = 0.15f, Seconds = 2, Pose = PetPose.Stand, Line = "Time to work!", Xp = 0, MinStage = LifeStage.Teen });
            else
            {
                string label = (string.IsNullOrEmpty(p.career) ? "Become a " : "Switch to ") + career.Name.ToLowerInvariant();
                spot.Actions.Insert(0, new PetAction { Label = label, Need = NeedKind.Social, Gain = 0.05f, Seconds = 2, Pose = PetPose.Stand, Line = "I want this job!", Xp = 5, MinStage = LifeStage.Teen });
            }
        }

        /// Takes the job. Switching starts over at the first title.
        public static Career Join(Progress p, string place)
        {
            var c = AtPlace(place);
            if (c == null) return null;
            p.career = c.Id;
            p.careerLevel = 1;
            p.careerShifts = 0;
            return c;
        }

        public class Result
        {
            public int Pay;
            public bool Promoted;
            public string NewTitle;
            public bool Good;
        }

        /// Records a finished shift: pays, and promotes after enough good shifts.
        public static Result Finish(Progress p, int score)
        {
            var c = Current(p);
            var r = new Result { Pay = Pay(p.careerLevel, score), Good = score >= GoodScore };
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (p.lastShift != today) { p.lastShift = today; p.shiftsToday = 0; }
            p.shiftsToday++;
            p.totalShifts++;
            p.bestShift = Mathf.Max(p.bestShift, score);
            if (r.Good) p.careerShifts++;
            if (c != null && p.careerShifts >= ShiftsPerPromotion && p.careerLevel < c.Titles.Length)
            {
                p.careerLevel++;
                p.careerShifts = 0;
                r.Promoted = true;
                r.NewTitle = c.Titles[p.careerLevel - 1];
                r.Pay += 25;
            }
            return r;
        }
    }
}
