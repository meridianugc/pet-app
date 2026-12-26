using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What each big score is made of: where it is, how you hear about it, the five pictures worth taking, what the gear costs
    /// for each way in, who you need, and when it can be done. The place itself and what happens inside have files of their own.
    public class ScorePlan
    {
        public string Land = "";       // the country it is in, home if empty
        public string Place, Job, From, Tip, CaseHint, TalkTold;
        public string[] Shots, GearWhat, WayName = { "Loud", "Quiet", "Disguise" }, WayArt = { "hammer", "crescent-moon", "handshake" }, When, Opener; public int[] Gear; public ScoreHand.Job[] With;
        public Func<int, bool> Time; public Func<Vector3> Front, Wait; public Func<int, Vector3> Start; public float WaitYaw; public Func<bool> Snoop; public Func<int, (Vector3 at, float reach)> Spot; public Func<int, Vector3, bool> CanSee; public Func<bool> Around;
        public Action<ScoreSave, Transform> Model;
    }

    public partial class Life
    {
        ScorePlan[] plans;
        /// The score on the table, or the one you're in the middle of.
        int sc { get => Mathf.Clamp(Save.scoreNow, 0, BigScores.Length - 1); set => Save.scoreNow = value; }
        ScoreSave SC => Score(sc); ScorePlan Plan => BigScores[sc];

        ScorePlan[] BigScores => plans ??= new[]
        {
            new ScorePlan
            {
                Place = "Halcyon & Sons", Job = "the Halcyon job", From = "The bartender",
                Tip = "You didn't hear it from me. Halcyon's in Silver Bay, on Old Town Row. Thirteen cases, one guard, and the alarm company takes ninety seconds to call it in. Go see for yourself.",
                CaseHint = "Case it first. Look at the door, the guard, the necklace, the alarm and the alley, and take a picture of each.", TalkTold = "a jewelry store",
                Shots = new[] { "The front door", "The guard", "The Halcyon", "The alarm panel", "The alley door" }, Gear = new[] { 1800, 4500, 3200 },
                GearWhat = new[] { "two hammers, two bags and two masks", "a glass cutter, lock picks and a box that blinds cameras", "two good suits and an insurance man's badge" },
                With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Hacker, ScoreHand.Job.Face }, When = new[] { "while they're open, ten to seven", "after midnight, before five", "while they're open, ten to seven" },
                Opener = new[] { "Round the front. Masks on inside, not before.", "Alley door. You pick, I'll do the cameras.", "Smile. You're from the insurance." },
                Time = way => way == 1 ? Save.minute < 5 * 60 : Save.minute >= 10 * 60 && Save.minute < 18 * 60 + 40, Front = () => Town.JewelFront, Wait = () => Town.JewelWait, WaitYaw = 90, Start = way => way == 1 ? Town.JewelAlley : Town.JewelFront,
                Snoop = () => InJewel(You.transform.position) && JewelOpen, Around = () => jewelStep >= 20 && Flat(You.transform.position - Town.JewelFront).magnitude < 60,
                Spot = n => n == 0 ? (Town.Jewel(Town.JewelDoorX, 1.8f, -0.1f), 16) : n == 1 ? ((jewelGuard?.Body != null ? jewelGuard.Body.transform.position : Town.JewelGuard) + Vector3.up * 1.3f, 8) : n == 2 ? (Town.JewelStar + Vector3.up * 1.3f, 5.5f) : n == 3 ? (Town.JewelPanel + Vector3.up * 1.5f, 5.2f) : (Town.Jewel(Town.JewelBackX, 1.3f, Town.JewelD), 11),
                CanSee = (n, eye) => !(n == 0 && eye.z > Town.JewelZ || n == 3 && eye.z < Town.JewelZ + 9.5f || n == 4 && eye.z < Town.JewelZ + Town.JewelD), Model = JewelModel,
            },
            new ScorePlan
            {
                Place = "Maple Trust Bank", Job = "the Maple Trust job", From = "Badge with no name",
                Tip = "Heard about Halcyon's. Nice work, whoever that was. Maple Trust is the next size up: a time lock, four tellers and one silent button. The vault's never been opened by anybody who didn't work there.",
                CaseHint = "Case it first: the front steps, the vault door, the time lock beside it, the button under the counter and Ms. Vance, who has the key.", TalkTold = "a bank vault",
                Shots = new[] { "The front steps", "The vault door", "The time lock", "The silent button", "Eleanor Vance" }, Gear = new[] { 6500, 14000, 9000 },
                GearWhat = new[] { "two masks, four bags and nerves", "a diamond drill, cooling fluid and lock picks", "two armored-car uniforms and a pickup order" },
                With = new[] { ScoreHand.Job.Muscle, ScoreHand.Job.Safe, ScoreHand.Job.Face }, When = new[] { "while they're open, nine to five", "after midnight, before five", "while they're open, nine to five" },
                Opener = new[] { "Up the steps. Masks on inside. Nobody touches that button.", "Front lock first. Then I need quiet and about a minute and a half.", "We're the Tuesday pickup. Every day's Tuesday." },
                Time = way => way == 1 ? Save.minute < 5 * 60 : Save.minute >= 9 * 60 && Save.minute < 16 * 60 + 40, Front = () => Town.Site("bank").Stand, Wait = BankCurb, Start = _ => Town.Site("bank").Stand,
                Snoop = () => BankIn != null, Around = () => BankIn != null || Flat(You.transform.position - Town.Site("bank").Stand).magnitude < 50, Spot = BankShot, CanSee = (n, eye) => n == 0 == (BankIn == null), Model = BankModel,
            },
            AcePlan(), VesperPlan(), EvidencePlan(), GalaPlan(), CargoPlan(), TrainPlan(), BreakPlan(), VaultPlan(),
        };

        /// The way to one: across town, or a flight first.
        void WayTo(ScorePlan p, Vector3 at, string name) { if (p.Land == Save.abroad) SetWaypoint(at, name); else TakeMeThere(p.Place, p.Land, p.Front(), 0); }
        bool PlanHere => (Abroad.Here?.Id ?? "") == Plan.Land;

        /// The ones you know about, in order.
        List<int> KnownScores() { var l = new List<int>(); for (int i = 0; i < BigScores.Length; i++) if (Score(i).told >= 0) l.Add(i); return l; }
        /// The next one anybody would tell you about: the first you haven't heard of, two days after the last one was done.
        int NextTip() { for (int i = 0; i < BigScores.Length; i++) { if (Score(i).told >= 0) continue; if (i > 0 && (Score(i - 1).times == 0 || Save.day < Score(i - 1).doneDay + 2)) return -1; return i; } return -1; }
    }
}
