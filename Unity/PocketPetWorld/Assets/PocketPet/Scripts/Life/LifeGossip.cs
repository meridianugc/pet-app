using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Somebody's brother, on his way to have a word with you. Saved.
    [Serializable]
    public class Grudge { public string who; public int due, deed; }

    /// Living Town 3: word gets around. Whoever saw what you did tells three people by morning, and the story grows on the
    /// way. Neighbors who like you call you by name; the ones who don't cross the street. Hurt somebody badly enough and
    /// family comes looking. And once you're known, strangers want a picture, or want no part of you.
    public partial class Life
    {
        /// Set by the fist fights: he swings first (true) or waits for you.
        public static Action<Avatar, bool> Brawl;
        readonly Dictionary<string, float> greeted = new Dictionary<string, float>(); float fameAt = 200, grudgeAt = 25;
        internal Grudge NextGrudge;     // for the test tour

        void SetUpGossip()
        {
            Locals.Happened -= Seen; Locals.Happened += Seen;
        }

        static float Weight(Deed d) => d == Deed.Helped ? 18 : d == Deed.Hit ? -30 : d == Deed.Robbed ? -45 : d == Deed.BrokeIn ? -40 : -20;

        /// Something just happened in front of everybody.
        void Seen(Local victim, Avatar body, Deed what, float howMuch)
        {
            if (howMuch < 0.5f || Traffic?.Crowd == null) return;
            var at = body != null ? body.transform.position : You.transform.position; string name = victim != null ? victim.First : "somebody";
            foreach (var p in Traffic.Crowd.Within(at, 24)) if (p.Who != null && p.Who != victim) Hear(p.Who, what, 0, "", name, 0.35f * howMuch);
            if (victim == null || what == Deed.Helped || what == Deed.Threatened || victim.Memo.like > -45) return;
            if (!Save.grudges.Exists(g => g.who == victim.Id)) Save.grudges.Add(new Grudge { who = victim.Id, due = Save.day + UnityEngine.Random.Range(1, 4), deed = (int)what });
        }

        /// A neighbor finds out: from their own eyes (garble 0) or from somebody who heard it from somebody.
        void Hear(Local l, Deed what, int garble, string from, string about, float share)
        {
            var m = l.Memo; if (m.heard >= 0 && m.heardDay == Save.day && m.garble <= garble) return;
            m.heard = (int)what; m.heardDay = Save.day; m.garble = garble; m.heardFrom = from; m.heardAbout = about; m.told = false; m.like = Mathf.Clamp(m.like + Weight(what) * share, -100, 100);
        }

        /// Overnight, everybody with a story tells three people: whoever they work with, and whoever lives closest.
        internal void GossipNewDay()
        {
            var tellers = new List<(Local l, Deed what, int garble, string about)>(); int y = Save.day - 1;
            foreach (var l in Locals.All)
            {
                var m = l.Memo; if (m == null) continue;
                if (m.deedDay == y && m.lastDeed >= 0) tellers.Add((l, (Deed)m.lastDeed, 0, "me"));
                else if (m.heard >= 0 && m.heardDay == y && m.garble < 4) tellers.Add((l, (Deed)m.heard, m.garble, m.heardAbout));
            }
            foreach (var (l, what, garble, about) in tellers)
            {
                var close = new List<(float d, Local o)>();
                foreach (var o in Locals.All) if (o != l && o.Memo != null && !(o.Memo.heardDay >= y && o.Memo.heard >= 0)) close.Add((o.Work == l.Work ? -1 : (o.Home.Door - l.Home.Door).sqrMagnitude, o));
                close.Sort((a, b) => a.d.CompareTo(b.d));
                for (int i = 0; i < 3 && i < close.Count; i++) Hear(close[i].o, what, garble + 1, l.First, about == "me" ? l.First : about, 0.22f);
            }
            for (int i = Save.grudges.Count - 1; i >= 0; i--) if (Save.day - Save.grudges[i].due > 14) Save.grudges.RemoveAt(i);
        }

        /// What they've heard about you, the way it got to them.
        string Rumor(Local l)
        {
            var m = l.Memo; if (m.told || m.heard < 0 || Save.day - m.heardDay > 6) return null;
            m.told = true; string who = m.heardAbout == "somebody" ? "somebody" : m.heardAbout, by = m.heardFrom; int g = Mathf.Min(m.garble, 3);
            string[] v = (Deed)m.heard switch
            {
                Deed.Hit => new[] { "I saw what you did to " + who + ". I saw it.", by + " says you put your hands on " + who + ".", "I heard you put three people in the hospital. Three!", "Is it true you knocked out a horse?" },
                Deed.Robbed => new[] { "I was right there when you robbed " + who + ".", by + " says you took " + who + "'s money.", "They say you cleaned out a whole bus. Everybody on it.", "My cousin says you stole a boat. With people on it." },
                Deed.BrokeIn => new[] { "I saw you come out of " + who + "'s place.", by + " says you were in " + who + "'s house.", "I heard you live in people's walls.", "I'm told you've got a key to every house in town." },
                Deed.Threatened => new[] { "I saw you scare " + who + ". That wasn't right.", by + " told me to keep my distance from you.", "I heard you've got a tank.", "They say you don't blink. Ever." },
                _ => new[] { "I saw what you did for " + who + ". That was kind.", by + " told me how you helped " + who + ". Good on you.", "I heard you pulled a family out of a burning car!", "Is it true you saved an entire orphanage?" },
            };
            return v[by == "" ? 0 : Mathf.Max(1, g)];
        }

        /// Neighbors you pass: a wave and your name, or a cold shoulder.
        void GreetTick(StreetCrowd crowd, Vector3 at)
        {
            foreach (var p in crowd.Within(at, 6))
            {
                var l = p.Who; if (l == null || l.Memo == null || p.In != null || p.EyeFor > 0 || !Sees(p, at)) continue;
                if (greeted.TryGetValue(l.Id, out float when) && Time.time - when < 240) continue;
                if (l.Cop && l.OnRounds(Save.day, Save.minute) && (gunOut || Save.bloodOn > 0.3f || Save.heat > 35))
                {
                    greeted[l.Id] = Time.time; crowd.Watch(p, You.transform, 5);
                    Remark(p, gunOut ? l.On == Local.Duty.OnTheTake ? "Not on my shift. Put it away." : "Put that away. Now." : Save.bloodOn > 0.3f ? l.On == Local.Duty.KindCop ? "Is that blood? Are you hurt?" : "That better be ketchup." : l.On == Local.Duty.ByTheBook ? "I know who you are. I've got a whole folder." : l.On == Local.Duty.OnTheTake ? "You and I should talk. Privately." : "Hey. People are talking about you. Be careful."); return;
                }
                float like = l.Memo.like; if (like < 25 && like > -25) continue;
                greeted[l.Id] = Time.time;
                if (like >= 25) { if (!crowd.Stops(p, StreetCrowd.Why.Wave, 1.8f, You.transform)) crowd.Watch(p, You.transform, 3); if (Time.time > sayAt) Remark(p, l.Memo.met ? like > 60 ? OneOf(Save.name + "! My favorite person!", "There they are! " + Save.name + "!") : OneOf("Hey, " + Save.name + "!", (Save.minute < 720 ? "Morning, " : "Hi there, ") + Save.name + "!") : OneOf("I've heard good things about you!", "You're the one who helped, right?")); }
                else if (like > -60) { crowd.Watch(p, You.transform, 4); if (Time.time > sayAt) Remark(p, OneOf("Hmph.", "You've got some nerve walking around here.", "Keep moving.")); }
                else { crowd.Watch(p, You.transform, 1.5f); if (Time.time > sayAt) Remark(p, OneOf("Oh no. Not you.", "Stay away from me!", "I'm calling somebody.")); if (crowd.Free(p) && p.Now == StreetCrowd.Doing.Walk) crowd.Bolt(p, at); }
                return;
            }
        }

        bool Famous => Save.glimFollowers >= 20000 || Save.kingpinMode;

        /// Now and then, when you're somebody: a fan, a wide berth, or a man with something to prove.
        void FameTick(StreetCrowd crowd, float dt)
        {
            if (drama != null || InCar || gunOut) return;
            if (NextGrudge != null || (grudgeAt -= dt) < 0)
            {
                grudgeAt = 12; var g = NextGrudge ?? Save.grudges.Find(x => Save.day >= x.due); var l = g != null ? Locals.All.Find(x => x.Id == g.who) : null;
                if (l != null) { drama = crowd.Begin(StreetCrowd.Drama.Grudge, SayDrama); if (drama != null) { NextGrudge = null; grudgeOf = g; Save.grudges.Remove(g); return; } }
            }
            if (!Famous || (fameAt -= dt) > 0) return; fameAt = 6;
            if (Save.kingpinMode && Save.heat > 50 && UnityEngine.Random.value < 0.4f)
            {
                var p = First(crowd.Within(You.transform.position, 14), q => crowd.Free(q) && q.Who == null && q.Now == StreetCrowd.Doing.Walk && Sees(q, You.transform.position)); if (p == null) return;
                fameAt = UnityEngine.Random.Range(150f, 300f); crowd.Watch(p, You.transform, 2); Remark(p, OneOf("That's them. Don't look. Keep walking.", "Other side of the street. Now.", "Is that who I think it is?")); crowd.Bolt(p, You.transform.position); return;
            }
            drama = crowd.Begin(StreetCrowd.Drama.Fan, SayDrama); if (drama != null) fameAt = UnityEngine.Random.Range(200f, 420f);
        }

        void SayDrama(StreetCrowd.Passer p, string line, float s) { if (p?.Body == null) return; NpcLine(p.Body.A, line, s); sayAt = Time.time + 5; }

        Grudge grudgeOf;

        /// A fan or a brother has walked up to you.
        void MetDrama(StreetCrowd.Moment m)
        {
            if (m.Kind == StreetCrowd.Drama.Fan)
            {
                if (m.Step == 1 && m.Last == null) { m.Last = OneOf("Oh my god, it's you! Can I get a picture?", "Sorry, I never do this. One photo?", "My sister won't believe this. Picture?"); SayDrama(m.A, m.Last, 3); }
                if (m.Step == 2 && !m.Won) { m.Won = true; int gain = Mathf.RoundToInt(20 + Save.glimFollowers * 0.004f); if (Save.glimOn) Save.glimFollowers += gain; Sfx("ui_click_002", 0.8f); SayDrama(m.A, OneOf("Best day ever!", "Thank you, thank you!", "You're shorter in person! I love it!"), 2.6f); Save.needs[(int)Need.Social] = Mathf.Min(100, Save.needs[(int)Need.Social] + 8); if (Save.glimOn) Toast("A fan tagged you  ·  +" + Short(gain) + " followers"); }
                if (m.Step == 3 && !m.Won && m.Last != "left") { m.Last = "left"; SayDrama(m.A, OneOf("Oh. Okay. Sorry.", "Rude.", "Next time, then!"), 2.2f); }
                return;
            }
            if (m.Step != 1 || m.Last != null) return;
            var l = Locals.All.Find(x => x.Id == grudgeOf.who); if (l == null) { m.End(); return; }
            string kin = OneOf("brother", "cousin"), did = (Deed)grudgeOf.deed == Deed.Hit ? "put your hands on" : (Deed)grudgeOf.deed == Deed.BrokeIn ? "broke into the home of" : "robbed";
            m.Last = "You're the one who " + did + " " + l.First + ". I'm " + l.First + "'s " + kin + "."; SayDrama(m.A, m.Last, 4.5f);
            StartCoroutine(Square(m, l));
        }

        System.Collections.IEnumerator Square(StreetCrowd.Moment m, Local l)
        {
            yield return new WaitForSeconds(3.2f); if (m.Over || m.A?.Body == null) yield break;
            var him = m.A.Body.A;
            if (Brawl != null) { NpcLine(him, "This is for " + l.First + ".", 2.4f); m.End(); Brawl(him, true); yield break; }
            if (Hud.Busy || InCar) { m.End(); yield break; }
            int bill = Mathf.Min(400, Mathf.Max(100, Save.money / 10)); bool picked = false;
            void Done(string says, float like, int pay) { picked = true; if (pay > 0) Spend(pay, "Doctor's bill"); l.Memo.like = Mathf.Clamp(l.Memo.like + like, -100, 100); if (him != null) NpcLine(him, says, 3.2f); m.End(); }
            Hud.OpenDial(l.First + "'s family", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Say you're sorry", Icon = "handshake", Pick = () => Done("Tell " + l.First + " yourself. I'll be asking.", 20, 0) },
                new RadialDial.Item { Label = "Pay the bill · $" + bill, Icon = "money-with-wings", Pick = () => Done("Fine. We're square. This time.", 45, bill) },
                new RadialDial.Item { Label = "Stare him down", Icon = "crossed-swords", Pick = () => { bool folds = UnityEngine.Random.value < 0.35f + SkillLevel(Skill.Charisma) * 0.05f; Done(folds ? "...This isn't over." : "Everybody's going to hear about this.", folds ? -5 : -25, 0); } },
            }, new RadialDial.Options { Icon = "busts-in-silhouette" });
            yield return new WaitForSeconds(20); if (!picked && !m.Over) m.End();
        }
    }
}
