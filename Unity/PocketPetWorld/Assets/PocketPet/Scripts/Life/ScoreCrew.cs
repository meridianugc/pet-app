using System;
using System.Collections.Generic;

namespace PocketPet
{
    /// Somebody you can bring on a score: what they're for, how good they are, what they take, and what's wrong with them.
    public class ScoreHand
    {
        public enum Job { Driver, Muscle, Hacker, Safe, Face }
        /// Talks: brags about it after. Shaky: loses their nerve when the clock gets low. Greedy: wants more when the money's on the table.
        /// Trigger: fires one into the ceiling, and the police come sooner. Slow: good hands, no hurry.
        public enum Flaw { Talks, Shaky, Greedy, Trigger, Slow }

        public string Name, Body, Says, Weak; public Job Does; public Flaw Bad; public float Skill, Cut; public int Skin, Hair, Top, Bottom;

        public static readonly ScoreHand[] All =
        {
            new ScoreHand { Name = "Marlow", Does = Job.Driver, Skill = 0.9f, Cut = 0.16f, Bad = Flaw.Greedy, Weak = "Asks for more at the split", Says = "I don't get lost and I don't get caught.", Body = "Casual_Male", Skin = 1, Hair = 5, Top = 10, Bottom = 1 },
            new ScoreHand { Name = "Penny Shift", Does = Job.Driver, Skill = 0.62f, Cut = 0.10f, Bad = Flaw.Shaky, Weak = "Leaves if you cut it too close", Says = "Engine's running. Don't make me wait.", Body = "Casual3_Female", Skin = 2, Hair = 4, Top = 3, Bottom = 0 },
            new ScoreHand { Name = "Big Rusk", Does = Job.Muscle, Skill = 0.88f, Cut = 0.15f, Bad = Flaw.Trigger, Weak = "Puts one in the ceiling", Says = "Nobody moves when I'm in the room.", Body = "Casual_Bald", Skin = 1, Hair = 0, Top = 1, Bottom = 1 },
            new ScoreHand { Name = "Ivy Stone", Does = Job.Muscle, Skill = 0.68f, Cut = 0.11f, Bad = Flaw.Slow, Weak = "Takes her time with the bag", Says = "Loud is easy. Careful is hard.", Body = "Casual2_Female", Skin = 3, Hair = 0, Top = 1, Bottom = 3 },
            new ScoreHand { Name = "Pixel", Does = Job.Hacker, Skill = 0.92f, Cut = 0.17f, Bad = Flaw.Talks, Weak = "Talks about it online", Says = "Cameras see what I tell them to see.", Body = "Casual3_Male", Skin = 0, Hair = 7, Top = 6, Bottom = 1 },
            new ScoreHand { Name = "Ori", Does = Job.Hacker, Skill = 0.65f, Cut = 0.10f, Bad = Flaw.Shaky, Weak = "Panics when the clock runs down", Says = "I can give you a minute. Maybe two.", Body = "Casual2_Male", Skin = 3, Hair = 0, Top = 8, Bottom = 2 },
            new ScoreHand { Name = "Old Walt", Does = Job.Safe, Skill = 0.95f, Cut = 0.18f, Bad = Flaw.Slow, Weak = "Sixty-eight and in no hurry", Says = "She'll open. They always open.", Body = "Casual_Male", Skin = 0, Hair = 6, Top = 9, Bottom = 4 },
            new ScoreHand { Name = "Fingers Dunn", Does = Job.Safe, Skill = 0.7f, Cut = 0.12f, Bad = Flaw.Greedy, Weak = "Asks for more at the split", Says = "Two minutes. For two more percent.", Body = "Casual2_Male", Skin = 4, Hair = 0, Top = 4, Bottom = 1 },
            new ScoreHand { Name = "Marguerite", Does = Job.Face, Skill = 0.93f, Cut = 0.17f, Bad = Flaw.Greedy, Weak = "Asks for more at the split", Says = "Darling, they'll carry it out for us.", Body = "Suit_Female", Skin = 1, Hair = 3, Top = 1, Bottom = 1 },
            new ScoreHand { Name = "Dash Collins", Does = Job.Face, Skill = 0.66f, Cut = 0.11f, Bad = Flaw.Talks, Weak = "Can't keep a good story in", Says = "I once sold a man his own boat.", Body = "Suit_Male", Skin = 2, Hair = 1, Top = 1, Bottom = 1 },
        };
        public static int[] Of(Job j) { var l = new List<int>(); for (int i = 0; i < All.Length; i++) if (All[i].Does == j) l.Add(i); return l.ToArray(); }
    }

    /// One score, as far as you've got with it. Saved.
    [Serializable]
    public class ScoreSave
    {
        public int told = -1;            // the day you heard about it
        public int photos;               // bit n: you have picture n
        public int approach = -1;        // 0 loud, 1 quiet, 2 in disguise
        public int driver = -1, partner = -1;
        public bool planned, gear;
        public int bag, star;            // what you got away with, waiting to be split
        public int doneDay = -99, times; // last time you pulled it, and how often
        public int banned = -99;         // the guard threw you out that day
        public int talkDay = -1, talker = -1;   // somebody's going to talk
    }
}
