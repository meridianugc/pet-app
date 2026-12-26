using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Living Town: hands the clock and the weather to the people on the sidewalks, and lets you talk to them.
    /// A stranger says a word in passing. A local tells you who they are, and next time you know their name.
    public partial class Life
    {
        readonly Dictionary<Avatar, Thing> streetThings = new Dictionary<Avatar, Thing>();

        void SetUpLocals()
        {
            Locals.Load(Save);
            StreetCrowd.Clock = () => (Save.day, Save.minute, Weather.Rain, Sniping || Underground || Deployed || AtWork || ShopIn != null && ShopIn.transform.position.z > 2000);
            StreetCrowd.Joined = JoinStreet; SetUpReact(); SetUpGossip();
            StreetCrowd.Changed = a => { if (streetThings.TryGetValue(a, out var t) && t != null) t.Title = StreetName(a); };
        }

        void SetUpCrowd() => Traffic.Crowd.MakeReady();

        static string StreetName(Avatar a) { var l = Locals.Of(a); if (l != null && l.OnRounds(StreetCrowd.Clock().day, StreetCrowd.Clock().minute)) return l.Cop ? "Officer " + l.Last : l.Memo.met ? l.First + ", your mail carrier" : "Mail carrier"; return l != null && l.Memo.met ? l.Name : "Passer-by"; }

        /// Everybody on the street can be tapped.
        void JoinStreet(Avatar who)
        {
            var col = who.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            var t = who.gameObject.AddComponent<Thing>();
            t.Id = "passerby"; t.Title = "Passer-by";
            t.Dynamic = true; t.Follow = who.transform;
            t.Refresh(); streetThings[who] = t;
            t.Add(new Act { Name = "Say hi", Minutes = 1, Main = Need.Social, Gain = 8, Line = "Hey, how's it going?", OnDone = l => l.SaidHi(who) });
            t.Add(new Act
            {
                Name = "Offer to sell", Minutes = 1, Line = "Psst. Need anything?",
                Blocked = s => !s.dealOn ? "Only with the after-dark side hustle" : s.wanted > 0 ? "Not with the police after you" :  Stock() == 0 ? "Your stash is empty" : null,
                OnDone = l => l.StreetPitch(who),
            });
        }

        static string OneOf(params string[] lines) => lines[UnityEngine.Random.Range(0, lines.Length)];

        void SaidHi(Avatar who)
        {
            var p = StreetCrowd.PasserOf(who); if (p == null) return;
            pitchWho = who; pitchUntil = Time.time + 4.5f;      // they stand and talk a moment
            string part = Save.minute < 12 * 60 ? "Morning" : Save.minute < 18 * 60 ? "Afternoon" : "Evening";
            var l = p.Who;
            if (l == null)
            {
                NpcLine(who, p.Sort switch
                {
                    StreetCrowd.Sort.Commuter => OneOf("Hey. Sorry, I'm late.", part + ". Can't stop, big meeting.", "Hi! Walk with me if you want to talk."),
                    StreetCrowd.Sort.Jogger => OneOf("Can't stop, my heart rate!", "Two more miles!", "Hey! Join me sometime."),
                    StreetCrowd.Sort.Couple => OneOf("Oh, hi! We were just out for a walk.", "Hey. Date night, sort of.", part + "! Isn't it nice out?"),
                    StreetCrowd.Sort.Friend => OneOf("Hey! We were just talking about lunch.", "Hi! Do you know a good place around here?", part + "!"),
                    StreetCrowd.Sort.Parent => OneOf("Shh, just got them to sleep.", "Hi! First walk of the day.", "Say hello, little one."),
                    StreetCrowd.Sort.DogWalker => OneOf("You can pet him, he's a softie.", "Hey! Don't mind her, she sniffs everybody.", part + "! We do this twice a day."),
                    _ => Weather.Rain > 0.12f ? OneOf("What a day to forget a coat.", "Hey. Get inside, you're soaked!") : OneOf(part + "!", "Hey, how's it going?", "Hi! Love this street.", "Hey there. New around here?"),
                }, 3.2f);
                return;
            }
            var m = l.Memo; bool first = !m.met; m.met = true;
            if (m.talkDay != Save.day) { m.talkDay = Save.day; m.talks++; m.like = Mathf.Clamp(m.like + 3, -100, 100); }
            if (streetThings.TryGetValue(who, out var t) && t != null) t.Title = StreetName(who);
            if (l.OnRounds(Save.day, Save.minute) && DutyTalk(who, l, first)) return;
            if (m.like < -25) { NpcLine(who, OneOf("You've got some nerve.", "Keep walking.", "I remember you. Stay away from me."), 3.2f); return; }
            string news = first ? null : Rumor(l); if (news != null) { NpcLine(who, news, 4); return; }
            string line = first ? part + "! I'm " + l.First + ". " + l.Job() + "." : (m.talks > 4 ? "There you are! " : part + "! ") + Doing(l, p);
            NpcLine(who, line, first ? 4.2f : 3.6f);
        }

        /// Where they're off to, in their own words.
        string Doing(Local l, StreetCrowd.Passer p)
        {
            var to = p.Goal ?? p.Here;
            if (to == l.Work) return Save.minute < l.Starts + 90 ? "Off to " + l.Work.Name + ". Same as every day." : "Break's over, back to " + l.Work.Name + ".";
            if (to == l.Home) return l.Trait == Local.Habit.Homebody ? "Heading home. My favorite place." : "Heading home. Long day.";
            if (to == null) return "Just getting some air.";
            if (to.K == WalkNet.Kind.Bench) return "Going to sit outside for a bit.";
            if (to.K == WalkNet.Kind.Food) return l.Trait == Local.Habit.Foodie ? "You have to try " + to.Name + ". I'm going right now." : "Grabbing something at " + to.Name + ".";
            return l.Trait == Local.Habit.Grump ? "Errands. " + to.Name + ". Don't ask." : "Just popping into " + to.Name + ".";
        }
    }
}
