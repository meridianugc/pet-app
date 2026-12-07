using System;
using System.Collections.Generic;

namespace PocketPet
{
    /// The reasons to come back each day: three daily wishes with a streak that pays
    /// more the longer it runs, and one bigger goal each week.
    public static class Daily
    {
        public const int PerDay = 3;

        public class Weekly
        {
            public string Id, Text;
            public string[] Match;   // action labels or report words that count
            public int Target, Reward;
        }

        public static readonly List<Weekly> Goals = new List<Weekly>
        {
            new Weekly { Id = "wishes", Text = "Make 15 wishes come true", Match = new[] { "wish" }, Target = 15, Reward = 200 },
            new Weekly { Id = "friends", Text = "Spend time with neighbors 12 times", Match = new[] { "Say hi", "Play tag", "Share a snack", "Give a gift" }, Target = 12, Reward = 180 },
            new Weekly { Id = "shop", Text = "Go shopping 6 times", Match = new[] { "Have a treat", "Buy a toy", "Get groceries" }, Target = 6, Reward = 160 },
            new Weekly { Id = "build", Text = "Build 8 new things", Match = new[] { "built" }, Target = 8, Reward = 180 },
            new Weekly { Id = "outside", Text = "Go on 10 outings (pond, slide, hike, park)", Match = new[] { "Splash around", "Go down the slide", "Hike to the top", "Sit and people-watch", "Feed the ducks" }, Target = 10, Reward = 170 },
            new Weekly { Id = "care", Text = "Do 30 caring things at home", Match = new[] { "care" }, Target = 30, Reward = 160 },
        };

        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

        /// Bricks for finishing all of today's wishes, growing with the streak.
        public static int StreakReward(int streak) => 20 + 10 * Math.Min(streak, 8);

        /// Called when the day's last wish comes true. Returns the reward, or 0 if already counted.
        public static int FinishDay(Progress p)
        {
            if (p.streakDay == Today) return 0;
            p.streak = p.streakDay == Yesterday ? p.streak + 1 : 1;
            p.streakDay = Today;
            p.bestStreak = Math.Max(p.bestStreak, p.streak);
            int reward = StreakReward(p.streak);
            if (p.streak % 7 == 0) reward += 100;   // a big bonus every full week
            return reward;
        }

        /// The streak, as it stands today (it breaks if a whole day was missed).
        public static int CurrentStreak(Progress p) => p.streakDay == Today || p.streakDay == Yesterday ? p.streak : 0;

        public static Weekly ThisWeek(Progress p)
        {
            string week = TownEvents.WeekId(DateTime.Now);
            if (p.weekId != week || Get(p.weekly) == null)
            {
                p.weekId = week;
                p.weekly = Goals[(TownEvents.WeekNumber(DateTime.Now) * 7 + DateTime.Now.Year) % Goals.Count].Id;
                p.weeklyCount = 0;
                p.weeklyDone = false;
            }
            return Get(p.weekly);
        }

        public static Weekly Get(string id) => Goals.Find(g => g.Id == id);

        /// Counts something toward the weekly goal. Returns the goal if this finished it.
        public static Weekly Count(Progress p, string what)
        {
            var goal = ThisWeek(p);
            if (goal == null || p.weeklyDone) return null;
            if (Array.IndexOf(goal.Match, what) < 0) return null;
            p.weeklyCount++;
            if (p.weeklyCount < goal.Target) return null;
            p.weeklyDone = true;
            return goal;
        }
    }
}
