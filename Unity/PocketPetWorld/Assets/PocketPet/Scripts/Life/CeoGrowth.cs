using System;
using UnityEngine;

namespace PocketPet
{
    /// How the people at your businesses get better: every shift teaches them something, and each
    /// level adds a point of skill, speed or charm. No scene code, so it can be run and checked alone.
    public static class StaffGrowth
    {
        public const int MaxLevel = 15, QuickHands = 5, Mentor = 10, Legend = 15;
        public static readonly string[] Stats = { "skill", "speed", "charm" };

        /// Shift points it takes to leave this level. A plain day is worth about 10.
        public static int Need(int level) => 10 + 4 * level + level * level;

        public static string Title(int level) => level >= Legend ? "Legend" : level >= 11 ? "Star" : level >= 8 ? "Pro" : level >= 5 ? "Skilled" : level >= 3 ? "Regular" : "Rookie";

        /// About one in five people picks things up faster than everyone else.
        public static bool FastLearner(BizWorker w) => w.model % 5 == 0;

        public static int Stat(BizWorker w, int k) => k == 0 ? w.skill : k == 1 ? w.speed : w.charm;

        /// One more point in a stat. Better people cost more, and anyone paid what they ask gets the difference
        /// in their pay on their own, so a promotion never quietly turns into an unhappy worker.
        public static bool Raise(BizDef d, BizWorker w, int k)
        {
            if (Stat(w, k) >= 10) return false;
            int stats = w.skill + w.speed + w.charm;
            if (k == 0) w.skill++; else if (k == 1) w.speed++; else w.charm++;
            int more = Ceo.Wage(d, stats + 1) - Ceo.Wage(d, stats);
            bool happy = w.wage >= w.ask;
            w.ask += more;
            if (happy) w.wage = Mathf.Max(w.wage, w.ask);
            return true;
        }

        /// Adds shift points and hands out any levels they reach. Returns the levels gained.
        public static int Learn(BizDef d, BizWorker w, float points, int day)
        {
            int up = 0;
            if (w.level < 1) w.level = 1;
            if (w.level >= MaxLevel) { w.level = MaxLevel; w.xp = 0; return 0; }
            w.xp += points;
            while (w.level < MaxLevel && w.xp >= Need(w.level))
            {
                w.xp -= Need(w.level);
                w.level++; up++;
                // The points go around evenly, starting somewhere different for each person.
                for (int i = 0; i < 3; i++)
                {
                    int k = (w.model + w.level + i) % 3;
                    if (Raise(d, w, k)) { Mark(w, k, day); break; }
                }
                if (w.level % 3 == 0 && w.honesty < 10) w.honesty++;     // people who grow with you stop skimming
            }
            if (w.level >= MaxLevel) w.xp = 0;
            return up;
        }

        /// Remembers what just went up, so the card can show it.
        static void Mark(BizWorker w, int k, int day)
        {
            if (w.upDay != day) w.upStats = 0;
            w.upDay = day; w.upStats |= 1 << k;
        }

        /// What a shift is worth to this worker today.
        public static float Shift(BizState b, BizWorker w, float load)
        {
            float k = 0.6f + w.morale / 140f;                  // happy people learn, miserable ones coast
            if (load > 0.8f) k *= 1.2f;                       // a busy floor teaches more
            float help = 0;
            foreach (var o in b.staff)
            {
                if (o == w) continue;
                if (o.manager) help += (o.skill + o.charm) * 0.015f;       // up to +30% from a great manager
                if (o.level >= Mentor) help += 0.1f;
            }
            k *= 1 + Mathf.Min(0.6f, help);
            if (FastLearner(w)) k *= 1.35f;
            return 10 * k;
        }

        /// The night after a shift: points, and any class they took. Returns the levels gained.
        public static int EndOfDay(BizState b, BizDef d, BizWorker w, float load, int day)
        {
            int up = Learn(d, w, Shift(b, w, load), day);
            if (w.course > 0)
            {
                int k = w.course - 1;
                w.course = 0;
                if (Raise(d, w, k)) Mark(w, k, day);
            }
            return up;
        }

        /// Someone hired before staff could grow gets credit for every day they've already worked.
        public static void CatchUp(BizState b, BizDef d)
        {
            foreach (var w in b.staff)
                if (w.level < 1) { w.level = 1; Learn(d, w, w.days * 10, -1); }
        }

        /// What a class costs: more for a better worker, more at a bigger company.
        public static int ClassCost(BizDef d, int stat) => stat * (d.Tier == 0 ? 130 : d.Tier == 1 ? 90 : 60);
        public static int WorkshopCost(BizDef d, int staff) => staff * (d.Tier == 0 ? 130 : d.Tier == 1 ? 90 : 60);
        public const float WorkshopPoints = 15;

        public static int TeamLevel(BizState b)
        {
            if (b.staff.Count == 0) return 0;
            int t = 0; foreach (var w in b.staff) t += Mathf.Max(1, w.level);
            return Mathf.RoundToInt(t / (float)b.staff.Count);
        }

        /// Charming staff sell the extra side, the upgrade and the second round: up to 14% more per customer.
        public static float Upsell(BizState b)
        {
            if (b.staff.Count == 0) return 1;
            float c = 0; foreach (var w in b.staff) c += w.charm;
            return 1 + Mathf.Max(0, c / b.staff.Count - 5.5f) * 0.031f;
        }

        /// Up to three legends on the payroll each draw people in on their name alone.
        public static float LegendStars(BizState b)
        {
            int n = 0; foreach (var w in b.staff) if (w.level >= Legend) n++;
            return 0.1f * Mathf.Min(3, n);
        }

        /// How much one person gets done where heads are counted instead of customers (1 when new, 1.4 at best).
        public static float Hands(BizWorker w) => 1 + Mathf.Max(0, (w.skill + w.speed) / 2f - 5.5f) * 0.09f;
    }
}
