using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    public enum LifeStage { Baby, Kid, Teen, Adult }

    /// How far the pet has grown: level, XP toward the next level, the bricks it has
    /// earned for building, and the "firsts" it has hit along the way.
    [Serializable]
    public class Progress
    {
        public int level = 1;
        public int xp;
        public int bricks = 120;
        public List<string> firsts = new List<string>();
        public List<float> skills = new List<float>();
        public List<string> outfits = new List<string>();   // outfits unlocked by surprises
        public string outfit = "";                          // what the pet is wearing
        public string lastGift = "";                        // date of the last daily surprise
        public List<string> notesRead = new List<string>();
        public bool named;
        public List<Goals.Wish> wishes = new List<Goals.Wish>();
        public List<string> wishesDone = new List<string>();
        public int wishesGranted;
        public List<string> collection = new List<string>();
        public List<string> dreamsDone = new List<string>();
        public int harvests;
        public List<PlotState> plots = new List<PlotState>();
        public List<float> traits = new List<float>();
        public string career = "";                          // careers: chef, musician, scientist, ranger, boss
        public int careerLevel = 1;
        public int careerShifts;                            // good shifts since the last promotion
        public int totalShifts;
        public int bestShift;
        public string lastShift = "";
        public int shiftsToday;
        public List<string> bag = new List<string>();       // shopping being carried
        public List<string> pantry = new List<string>();    // groceries at home
        public List<string> toys = new List<string>();      // toys the pet owns
        public List<Friendship> friends = new List<Friendship>();
        public List<Friendship> folks = new List<Friendship>();     // townsfolk Mochi has met
        public List<string> ribbons = new List<string>();   // "week|event|medal"
        public int bestEvent;
        public int chapter = 1;                             // life chapters: 2 once Mochi adopts a little one
        public string kid = "";
        public int kidLevel = 1;
        public int kidXp;
        public float kidFed = 0.8f, kidFun = 0.8f;
        public string theme = "";
        public int streak, bestStreak;                      // days in a row with all daily wishes done
        public int cozyTier;                                // best cozy rating reached (rewards paid)
        public string lastVisit = "";                       // day a neighbor last came over
        public string streakDay = "";
        public string weekId = "", weekly = "";             // this week's goal
        public int weeklyCount;
        public bool weeklyDone;                           // world theme picked at the start
        public int bots = 1;                                // builder bots
        public List<BuildJob> jobs = new List<BuildJob>();  // things being built right now

        void Fill()
        {
            if (skills == null) skills = new List<float>();
            if (traits == null) traits = new List<float>();
            while (skills.Count < Personality.Skills.Length) skills.Add(0);
            while (traits.Count < Personality.Traits.Length) traits.Add(0);
        }

        public float SkillXp(Skill s) { Fill(); return skills[(int)s]; }
        public int SkillLevel(Skill s) => Personality.Level(SkillXp(s));

        /// Adds skill practice and returns the new level if it went up, otherwise -1.
        public int Practice(Skill s, float amount)
        {
            Fill();
            int before = Personality.Level(skills[(int)s]);
            skills[(int)s] += amount;
            int after = Personality.Level(skills[(int)s]);
            return after > before ? after : -1;
        }

        public void Nudge(Trait t, float amount) { Fill(); traits[(int)t] += amount; }

        /// The strongest trait once there's enough to tell, otherwise null.
        public Trait? Character
        {
            get
            {
                Fill();
                float total = 0, best = 0; int bestIndex = -1;
                for (int i = 0; i < traits.Count; i++) { total += traits[i]; if (traits[i] > best) { best = traits[i]; bestIndex = i; } }
                if (total < 12 || bestIndex < 0) return null;
                return (Trait)bestIndex;
            }
        }

        public static int StageStart(LifeStage stage) => stage == LifeStage.Baby ? 1 : stage == LifeStage.Kid ? 4 : stage == LifeStage.Teen ? 7 : 10;

        public LifeStage Stage => level >= 10 ? LifeStage.Adult : level >= 7 ? LifeStage.Teen : level >= 4 ? LifeStage.Kid : LifeStage.Baby;

        public int XpToNext => 20 + level * 12;

        public float XpFraction => Mathf.Clamp01(xp / (float)XpToNext);

        /// Body size for each stage, as a share of the grown-up size.
        public float Scale
        {
            get
            {
                switch (Stage)
                {
                    case LifeStage.Baby: return 0.55f + (level - 1) * 0.04f;
                    case LifeStage.Kid: return 0.72f + (level - 4) * 0.04f;
                    case LifeStage.Teen: return 0.86f + (level - 7) * 0.03f;
                    default: return 1f;
                }
            }
        }

        public static string StageName(LifeStage stage)
        {
            switch (stage)
            {
                case LifeStage.Baby: return "Baby";
                case LifeStage.Kid: return "Kid";
                case LifeStage.Teen: return "Teen";
                default: return "Grown-up";
            }
        }

        /// Adds XP and returns how many levels were gained.
        public int AddXp(int amount)
        {
            int gained = 0;
            xp += amount;
            while (xp >= XpToNext && level < 30)
            {
                xp -= XpToNext;
                level++;
                gained++;
            }
            return gained;
        }

        public bool HasFirst(string id) => firsts.Contains(id);

        public bool MarkFirst(string id)
        {
            if (firsts.Contains(id)) return false;
            firsts.Add(id);
            return true;
        }
    }

    /// Turns what the pet wants to say into how it can say it at its age:
    /// babble as a baby, short words as a kid, full sentences later.
    public static class Voice
    {
        static readonly string[] Babble = { "Ba-ba!", "Goo goo!", "Ah-boo!", "*giggles*", "Da da da!", "Mmm-ba!", "*happy squeal*", "Bwah!" };
        static readonly string[] SadBabble = { "Waaah!", "*sniffle*", "Uh-uh-uh...", "*fussy noises*" };

        public static string Speak(LifeStage stage, string line, bool sad = false)
        {
            if (stage == LifeStage.Baby)
            {
                var pool = sad ? SadBabble : Babble;
                return pool[UnityEngine.Random.Range(0, pool.Length)];
            }
            if (stage == LifeStage.Kid)
            {
                // Kids talk in short bursts: keep the first few words.
                var words = line.Split(' ');
                if (words.Length > 4) return string.Join(" ", words, 0, 4).TrimEnd(',', '.') + "!";
            }
            return line;
        }
    }
}
