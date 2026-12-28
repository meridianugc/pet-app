using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Something somebody at the airline wants to know from you. Pick answers with what came of it.
    public class AirAsk
    {
        public string Key, From, Text, Icon = "airplane"; public class Way { public string Label, Sub, Icon; public int Cost; public Func<string> Pick; } public readonly List<Way> Ways = new List<Way>(); public Action Lapse;     // lapse: what happens if nobody answers
        public AirAsk Keyed(string key) { Key = key; return this; }
        public AirAsk Or(string label, string sub, string icon, int cost, Func<string> pick) { Ways.Add(new Way { Label = label, Sub = sub, Icon = icon, Cost = cost, Pick = pick }); return this; }
    }

    /// The people: crews with moods, friends and limits, and the regulars who keep turning up in your seats. Nothing here is
    /// on a schedule. Most trips nothing happens at all, and you can't tell which one it will be.
    public partial class Airline
    {
        public Action<AirAsk> Ask = a => { };

        public static readonly string[] Roles = { "Pilot", "Cabin crew", "Mechanic", "Gate agent" };
        public static readonly string[] Quirks = { "Never been late in their life", "Sings on the intercom", "Can't stand storms", "Learns fast", "Comes alive at night", "Friends with everybody", "Says what they think", "Collects hotel pens", "Naps anywhere", "Knows every constellation" };
        public static int Pay(int role, float skill) => Mathf.RoundToInt((role == 0 ? 380 + skill * 150 : role == 1 ? 140 + skill * 45 : role == 2 ? 200 + skill * 60 : 110 + skill * 35) / 10) * 10;
        static string Tag(AirHand c) => c.First;

        AirHand New(int role, float skill)
        {
            string name; int tries = 0; do name = Ceo.Name(R); while (tries++ < 9 && (A.crew.Exists(c => c.name == name) || A.asking.Exists(c => c.name == name))); var h = new AirHand { name = name, role = role, skill = skill, look = R.Next(1000), quirk = R.Next(Quirks.Length), mood = 62 + R.Next(22) }; h.wage = h.ask = Pay(role, skill); return h;
        }

        /// Who's looking for work. A better name brings better people.
        public void Applicants(bool more = false)
        {
            if (A.asking.Count > 0 && !more && R.NextDouble() < 0.5) return; if (A.asking.Count >= 8) A.asking.RemoveRange(0, 3);
            for (int role = 0; role < 4; role++) if (!A.asking.Exists(c => c.role == role) || R.Next(4) == 0) A.asking.Add(New(role, Mathf.Clamp(2.2f + A.stars * 0.55f + A.fame * 0.2f + (float)R.NextDouble() * 3.2f - 1, 2, 9)));
        }
        public void Hire(AirHand h, OwnedPlane p = null) { A.asking.Remove(h); if (!A.crew.Contains(h)) A.crew.Add(h); h.plane = p != null && h.role <= 1 ? p.tail : ""; h.mood = Mathf.Max(h.mood, 72); if (p == null) return; Friends(h); }
        public void Drop(AirHand h) { A.crew.Remove(h); foreach (var c in A.crew) { if (c.friend == h.name) { c.friend = ""; c.mood -= 14; } if (c.foe == h.name) { c.foe = ""; c.mood += 8; } } }
        void Friends(AirHand h) { foreach (var c in A.crew) if (c != h && c.plane == h.plane && h.plane != "" && c.friend == "" && h.friend == "" && R.NextDouble() < 0.3) { c.friend = h.name; h.friend = c.name; } }

        /// The first plane on the first route shouldn't stand there for want of a pilot.
        public void Staff(OwnedPlane p)
        {
            foreach (int role in NeedsCabin(p.Spec) ? new[] { 0, 1 } : new[] { 0 }) { if (Crew(p, role).Count > 0) continue; var idle = A.crew.Find(c => c.role == role && (c.plane == "" || !Planes.Exists(o => o.tail == c.plane))); if (idle != null) { idle.plane = p.tail; continue; } if (!A.asking.Exists(c => c.role == role)) Applicants(true); var h = A.asking.Find(c => c.role == role) ?? New(role, 4); Hire(h, p); News(h.name + " came on as " + Roles[role].ToLower() + "."); }
        }

        public int CourseCost(AirHand h) => Mathf.RoundToInt((h.role == 0 ? 2400 : 700) * (0.6f + h.skill * 0.12f) / 100) * 100;
        /// Off to the simulator (or a class) until the next midnight or so.
        public void Train(AirHand h) { h.course = 1; h.off = A.clock + 420 + R.Next(240); }

        // ---------- Every minute ----------

        void LivesTick(double minutes)
        {
            float h = (float)minutes / 60; foreach (var c in A.crew)
            {
                bool up = c.role <= 1 && c.plane != "" && Planes.Exists(p => p.tail == c.plane && p.trip != null && p.trip.route > 0); if (!up) c.tired = Mathf.Max(0, c.tired - h * 4.2f); float want = 66 + (c.wage - c.ask) * 0.05f + (c.friend != "" ? 7 : 0) - (c.foe != "" ? 12 : 0) - Mathf.Max(0, c.tired - 55) * 0.5f + (A.stars - 3) * 7; c.mood = Mathf.MoveTowards(c.mood, Mathf.Clamp(want, 5, 97), h * 0.9f);
                if (c.course > 0 && c.off <= A.clock) { c.course = 0; float was = c.skill; c.skill = Mathf.Min(10, c.skill + 0.35f + (float)R.NextDouble() * 0.6f); c.mood = Mathf.Min(100, c.mood + 6); Say("aircourse" + c.name, c.First, c.role == 0 ? R.Next(2) == 0 ? "Lost both engines four times today and walked away from all of them. I'm back on the line." : "That simulator is meaner than you are. I'm better for it." : "Class is done. I picked up a thing or two."); }
                if (c.wage < Pay(c.role, c.skill) * 0.97f) c.ask = Pay(c.role, c.skill);
            }
            if (A.crew.Count == 0 || R.NextDouble() > h / 24f * Mathf.Min(0.8f, 0.16f + A.crew.Count * 0.05f)) return; Life(A.crew[R.Next(A.crew.Count)]);
        }

        /// Something in somebody's life. Which one depends on who they are and how they're doing, so it's never the same list.
        void Life(AirHand c)
        {
            if (c.off > A.clock) return; var other = c.friend != "" ? A.crew.Find(o => o.name == c.friend) : null; int roll = R.Next(100); string n = c.First; double days(double d) => A.clock + Day * d;
            if (c.mood < 34 && roll < 70) { Ask(new AirAsk { Key = "airquit" + c.name, From = n, Icon = "door", Text = "I'm not doing well here. I've been thinking about leaving." }.Or("Give " + n + " a raise", "Fifteen percent, starting now.", "money-bag", 0, () => { c.wage = Mathf.RoundToInt(Mathf.Max(c.wage, c.ask) * 1.15f / 10) * 10; c.mood += 26; return n + ": \"That helps. More than you know.\""; }).Or("Send " + n + " home for two days", "Paid. Somebody else has to cover.", "bed", 0, () => { c.off = days(2); c.tired = 0; c.mood += 20; return n + " left before you could change your mind."; }).Or("Let " + n + " go", "Shake hands on it.", "waving-hand", 0, () => { Drop(c); return n + " cleaned out the locker and left a note: thanks for the sky."; })); return; }
            if (c.tired > 72 && roll < 60) { Ask(new AirAsk { Key = "airtired" + c.name, From = n, Icon = "bed", Text = c.role == 0 ? One("I read the same line on the checklist three times this morning. I need a day.", "I put my hat on the wrong way round and nobody told me until Cleared for takeoff. I need sleep.", "I called the tower Mom. On the radio. Can I go home?", "I can fly today. I'm just not sure I should.") : One("I poured coffee into a sugar bowl. I need a day.", "I told a man to fasten his seat belt. He was in the bathroom line. I need a day off.", "I've said \"chicken or pasta\" in my sleep three nights running.") }.Or("Take the day", "The plane may have to wait.", "bed", 0, () => { c.off = days(1); c.tired = 0; c.mood += 14; return n + " was asleep before the car left the lot."; }).Or("Can you do one more?", "Tired people make mistakes.", "hot-beverage", 0, () => { c.mood -= 14; if (R.Next(3) == 0) { A.stars = Mathf.Max(1, A.stars - 0.08f); return n + " bounced one hard. People clapped anyway, but not the nice kind."; } return n + " nodded and didn't say anything."; })); return; }
            if (c.skill > 6 && c.wooed < A.clock && roll < 45 && A.trips > 25)
            {
                string who = Rivals[R.Next(Rivals.Length)]; int more = Mathf.RoundToInt(c.wage * (1.2f + (float)R.NextDouble() * 0.3f) / 10) * 10; c.wooed = days(9); Ask(new AirAsk { Key = "airwoo" + c.name + A.day, From = n, Icon = "handshake", Text = who + " offered me $" + more.ToString("N0") + " a day. I wanted you to hear it from me." }.Or("Match it", "$" + more.ToString("N0") + " a day.", "money-bag", 0, () => { c.wage = c.ask = more; c.mood += 18; return n + ": \"Good. I already told them no.\""; })
                    .Or("Ask " + n + " to stay", c.mood > 72 ? "You think they like it here." : "They haven't been smiling much.", "red-heart", 0, () => { if (R.Next(100) < c.mood - 18) { c.mood += 6; return n + " looked out at the runway for a while. \"Fine. But fix the coffee.\""; } Drop(c); return n + " starts at " + who + " on Monday."; }).Or("Wish them luck", "You'll need somebody new.", "waving-hand", 0, () => { Drop(c); A.fame = Mathf.Min(10, A.fame + 0.05f); return n + " hugged you. That was a surprise."; })); return;
            }
            if (roll < 14) { bool baby = R.Next(2) == 0, girl = R.Next(2) == 0; Ask(new AirAsk { Key = "airfam" + c.name + A.day, From = n, Icon = baby ? "baby" : "house", Text = baby ? (girl ? "It's a girl! She" : "It's a boy! He") + " came two weeks early! I'm at the hospital, I'm supposed to be at the gate!" : "My dad's moving in with us. I could use a couple of days to get the house ready." }.Or("Go. Take the time", "Two days, paid.", "red-heart", 0, () => { c.off = days(2); c.mood = Mathf.Min(100, c.mood + 24); return baby ? n + " sent a picture. " + (girl ? "She" : "He") + " has your airline's blanket." : n + ": \"He wants to know if he can see the planes.\""; }).Or("Send flowers too", "And two days off.", "bouquet", 250, () => { c.off = days(2); c.mood = 100; return "The whole crew signed the card."; }).Or("After this flight", "You're short today.", "spiral-calendar", 0, () => { c.mood -= 20; return n + " flew it. Nobody in the crew room talked to you."; })); return; }
            var mate = A.crew.Find(o => o != c && o.plane == c.plane && c.plane != "" && o.foe == "" && o.friend != c.name);
            if (mate != null && c.foe == "" && roll < 26) { Ask(new AirAsk { Key = "airfoe" + c.name + A.day, From = n, Icon = "boxing-glove", Text = new[] { mate.First + " rearranged my flight bag. By color. I'm not flying with that person again.", "Tell " + mate.First + " to stop correcting me in front of passengers.", mate.First + " ate my lunch at forty thousand feet and lied about it." }[R.Next(3)] }.Or("Sit them down together", "It could go either way.", "handshake", 0, () => { if (R.Next(100) < 62) { c.friend = mate.name; mate.friend = c.name; c.mood += 10; mate.mood += 10; return "It started loud and ended with both of them laughing. They're inseparable now."; } c.foe = mate.name; mate.foe = c.name; return "That made it worse."; }).Or("Put them on different planes", "One of them goes on the bench.", "airplane", 0, () => { mate.plane = ""; return mate.First + " is without a plane until you find one."; }).Or("Stay out of it", "They're grown-ups.", "locked", 0, () => { if (R.Next(2) == 0) return "It blew over by Thursday."; c.foe = mate.name; mate.foe = c.name; return "They talk through a third person now."; })); return; }
            if (roll < 40 && other != null) { c.mood += 8; other.mood += 8; Say("airpal" + A.day, n, new[] { other.First + " and I just watched the sun come up twice in one flight.", other.First + " taught the back row a card trick. Row 22 owes me eleven dollars.", "Somebody has to stop " + other.First + " from buying snow globes. We're overweight." }[R.Next(3)]); return; }
            if (roll < 58) { c.mood += 5; string line = c.quirk switch { 1 => "The intercom was on. All of it. People asked for the second verse.", 2 => "Went around a storm the size of Texas. I'd like that noted.", 4 => "Midnight, no moon, city lights all the way down. This is why I do it.", 7 => "Pen number two hundred. A good one, too. It clicks.", 8 => "I fell asleep on the bags. The bags got loaded. I'm fine.", 9 => "Showed a kid in 3A where Orion is. He showed me where he thinks it is.", 6 => "Your coffee is bad. The planes are good. Fix the coffee.", _ => R.Next(2) == 0 ? "A passenger drew us. We all have very big heads." : "Somebody left a wedding dress on board. We're trying to find her before Saturday." }; Say("airline" + A.day + n, n, line); }
        }
        public static readonly string[] Rivals = { "Skyline", "Nordvind", "Maple Air" };

        // ---------- The regulars ----------

        class Guest { public string Id, Name, Model; public int Look; public Beat[] Steps; }
        /// One moment with one of them. Gap: how many of the airline's days at least until the next. When: only on a route like this.
        class Beat { public float Gap = 1; public Func<AirRoute, bool> When; public Func<Airline, AirGuest, OwnedPlane, AirRoute, AirAsk> Do; }
        static Beat At(float gap, Func<Airline, AirGuest, OwnedPlane, AirRoute, AirAsk> act, Func<AirRoute, bool> when = null) => new Beat { Gap = gap, Do = act, When = when };

        string Hand(OwnedPlane p) { var c = A.crew.FindAll(x => x.plane == p.tail); return c.Count == 0 ? "Hank" : c[R.Next(c.Count)].First; }
        string One(params string[] of) => of[R.Next(of.Length)];
        void Star(float n) => A.stars = Mathf.Clamp(A.stars + n, 1, 5);
        void Fame(float n) => A.fame = Mathf.Clamp(A.fame + n, 0, 10);
        static AirAsk Tell(string from, string text, string icon) => new AirAsk { From = from, Text = text, Icon = icon };

        static readonly Guest[] Guests =
        {
            new Guest { Id = "walt", Name = "Marcus Bell", Model = "Suit_Male", Look = 21, Steps = new Beat[]
            {
                At(2, (l, g, p, r) => Tell(l.Hand(p), l.One("The man in 4A asked me three times if a ring box counts as a carry-on.", "4A is sweating through his jacket. He keeps patting one pocket."), "ring")),
                At(2, (l, g, p, r) => Tell(l.Hand(p), "4A is back. Marcus. He wants to propose on board, today, and he wants to use the intercom. She's in 4B. She can hear us talking about it.", "ring")
                    .Or("Give him the intercom", "Let him do it his way.", "microphone", 0, () => { g.like += 25; bool yes = l.R.Next(100) < 80; if (yes) { l.Star(0.12f); l.Fame(0.25f); g.step = 3; return "He forgot every word. She said yes before he got to the question. The whole plane lost it."; } g.step = 4; return "She said she'd think about it. There were two hours left in the flight."; })
                    .Or("Champagne for the whole cabin", "Make it something.", "bottle-with-popping-cork", 600, () => { g.like += 35; l.Star(0.16f); l.Fame(0.35f); g.step = 3; return "She said yes. Forty strangers cried. Somebody filmed it, and it's everywhere."; })
                    .Or("Not on my plane", "Seat belts on, please.", "chair", 0, () => { g.like -= 20; g.step = 4; return "He asked her at the baggage belt instead. A suitcase went by in the background of every photo."; })),
                At(1, (l, g, p, r) => null),
                At(5, (l, g, p, r) => { l.Fame(0.1f); return Tell("Marcus", "It's us from 4A and 4B. We booked the honeymoon. With you, obviously. Same seats.", "red-heart"); }),
                At(6, (l, g, p, r) => { bool good = l.R.Next(3) > 0; g.step = 5; return Tell("Marcus", good ? "You won't remember me. 4A. We had a long talk after that flight. The wedding's in June. You're invited, and please bring a plane." : "4A here. It didn't work out. But I fly every month now and I sit by the window. Turns out I like it up there.", good ? "church" : "airplane"); }),
            } },
            new Guest { Id = "june", Name = "June Okafor", Model = "Casual_Female", Look = 44, Steps = new Beat[]
            {
                At(2, (l, g, p, r) => Tell(l.Hand(p), l.One("There's a woman in the last row who won't take her sunglasses off. She paid cash and she only has a backpack.", "Last row, window. She jumped when I said her name. I don't think it's her name."), "smiling-face-with-sunglasses")),
                At(1.5f, (l, g, p, r) => Tell(l.Hand(p), "The backpack woman is on again. There's a man at the gate showing people her photo. He says he's her brother. He doesn't look like anybody's brother.", "detective")
                    .Or("Get her on board, quietly", "Through the crew door.", "door", 0, () => { g.like += 40; if (l.R.Next(4) == 0) l.Star(-0.04f); return "She was in the galley with a cup of tea before he got through the line. She hasn't let go of the cup."; })
                    .Or("Call airport police on him", "Let them sort it out.", "police-car-light", 0, () => { g.like += 25; l.Fame(0.05f); return "He ran. They found somebody else's passport in his jacket."; })
                    .Or("Not your business", "She has a ticket like everyone.", "admission-tickets", 0, () => { g.like -= 35; return "She saw him first. Her seat was empty when the door closed."; })),
                At(3, (l, g, p, r) => { if (g.like < 40) { g.step = 9; return Tell("Hank", "A lady left a bag in lost and found with your name on the tag. Inside there's a boarding pass and a note: I hope you never need anybody.", "envelope"); } g.like += 10; return Tell("June", l.One("I can't say where I am. It's warm. Thank you for the tea.", "New name, new hair, terrible job. I love it. I won't forget what you did."), "envelope"); }),
                At(6, (l, g, p, r) => { l.PayNow(25000); l.Fame(0.2f); return Tell("June", "He's in prison. I testified. There was a reward, and I want your crew to have some of it. $25,000. Don't argue.", "balance-scale"); }),
            } },
            new Guest { Id = "critic", Name = "Pierre Lavoie", Model = "OldClassy_Male", Look = 63, Steps = new Beat[]
            {
                At(3, (l, g, p, r) => { l.critic = l.A.stars; return Tell(l.Hand(p), l.One("7C sent the soup back. We don't serve soup.", "7C asked how old the pillow was. Then he smelled it."), "bed"); }, r => r.Km > 700),
                At(2, (l, g, p, r) =>
                {
                    float mood = 0; var c = l.A.crew.FindAll(x => x.plane == p.tail); foreach (var x in c) mood += x.mood; mood = c.Count > 0 ? mood / c.Count : 50; bool good = l.A.stars * 14 + mood * 0.5f + l.R.Next(30) > 92; l.Star(good ? 0.22f : -0.14f); l.Fame(good ? 0.6f : 0.15f); g.like += good ? 25 : -20;
                    return Tell("Hank", good ? "You know the guy with the pillow? Pierre Lavoie. He writes for The Window Seat. Half a page: \"I came to be cruel and was handed a warm towel.\" Phones are ringing." : "Remember 7C? He's Pierre Lavoie. The critic. Half a page: \"The plane arrived. I can say no more in its favor.\" We'll live.", "newspaper");
                }, r => r.Km > 700),
                At(6, (l, g, p, r) => Tell(l.Hand(p), "Lavoie is on board again. He's asleep. He's snoring. There are phones out.", "sleeping-face")
                    .Or("Put a blanket over him", "And ask for the phones down.", "bed", 0, () => { l.Star(0.1f); g.like += 40; return "He sent a card. \"I heard what your crew did. It won't be in the paper. It will be in the next review.\""; })
                    .Or("Let them film", "Everybody flies the same.", "camera", 0, () => { l.Fame(0.35f); l.Star(-0.08f); g.like -= 40; return "Eleven million people have heard him snore. He's writing something. It's long."; })),
            } },
            new Guest { Id = "rosa", Name = "Rosa Delgado", Model = "OldClassy_Female", Look = 8, Steps = new Beat[]
            {
                At(2, (l, g, p, r) => Tell(l.Hand(p), "Lady in 12F is eighty-one and it's her first flight ever. She held my hand until we leveled off. Then she asked if it goes any faster.", "beaming-face-with-smiling-eyes")),
                At(2, (l, g, p, r) => { g.like += 10; return Tell("Rosa", l.One("I brought cookies for the pilots. One of them had four.", "I sat in 12F again. It's my seat now. I told the young man in it and he moved."), "cookie"); }),
                At(3, (l, g, p, r) => Tell(l.Hand(p), "Rosa wants to see the front. She says she's been practicing on her grandson's computer.", "airplane")
                    .Or("Let her sit up there", "On the ground, engines off.", "red-heart", 0, () => { g.like += 30; l.Star(0.08f); l.Fame(0.1f); return "She pushed the throttles forward and made the noise with her mouth. She has the cap now."; })
                    .Or("Tell her not today", "Rules.", "locked", 0, () => { g.like -= 8; return "\"I'm eighty-one,\" she said. \"I'll ask again.\""; })),
                At(4, (l, g, p, r) => { g.like += 5; return Tell("Rosa", "I have now been to more places in a month than in eighty-one years. My doctor says slow down. I've changed doctors.", "world-map"); }, r => r.Km > 900),
                At(9, (l, g, p, r) => { l.Fame(0.3f); return Tell("Rosa", "I counted. Fifty flights. My granddaughter starts pilot school in the fall, because of me. She'll need a job after. I told her I know a guy.", "graduation-cap"); }),
            } },
            new Guest { Id = "dex", Name = "Dex Harlan", Model = "Casual3_Male", Look = 31, Steps = new Beat[]
            {
                At(2, (l, g, p, r) => Tell(l.Hand(p), l.One("Nineteen B won't look out the window. Won't look at anything. He's counting ceiling panels.", "19B threw up before we pushed back. We hadn't moved."), "stethoscope")),
                At(2, (l, g, p, r) => Tell(l.Hand(p), "19B again. Dex. He plays guitar for a living and he's got forty shows booked, and he's scared to death of flying. What do we do with him?", "guitar")
                    .Or("Put somebody next to him", "One of the crew, the whole way.", "handshake", 0, () => { g.like += 30; return "They talked about dogs for two hours. He didn't notice the landing."; })
                    .Or("Ask him to play", "Take his mind off it.", "guitar", 0, () => { bool good = l.R.Next(4) > 0; g.like += good ? 35 : -5; if (good) { l.Star(0.1f); l.Fame(0.2f); } return good ? "Row by row they stopped talking. He played till the wheels touched." : "He got one chord out and needed the bag."; })
                    .Or("Sell him a train ticket", "He'll be happier.", "locomotive", 0, () => { g.like -= 15; return "He took the train. It took nineteen hours. He came back."; })),
                At(4, (l, g, p, r) => { if (g.like < 55) return Tell(l.Hand(p), "19B looked out the window today. For about a second. He said it was high.", "eyes"); g.like += 5; return Tell("Dex", "Wrote one about you. It's called 19B. It's about being scared of the wrong things.", "guitar"); }),
                At(6, (l, g, p, r) => { bool hit = g.like > 60 || l.R.Next(3) == 0; if (hit) { l.Fame(0.8f); l.Star(0.05f); l.A.buzz.Add(new AirBuzz { port = r.to, what = "Dex Harlan on tour", much = 1.9f, until = l.A.clock + Day * 2.5 }); } return Tell("Dex", hit ? "19B went to number one. You're in the chorus. Sorry in advance about the phones. First show's in " + r.B.Name + "." : "The label dropped me. The song's still good. I played it for the baggage guys and one of them cried.", "guitar"); }),
            } },
            new Guest { Id = "kid", Name = "Theo", Model = "Kid", Look = 5, Steps = new Beat[]
            {
                At(2, (l, g, p, r) => Tell(l.Hand(p), "We've got a seven-year-old flying alone. Theo. Dad's at one end, Mom's at the other. He knows the engine type. He corrected the captain.", "teddy-bear")),
                At(1.5f, (l, g, p, r) => Tell(l.Hand(p), l.One("Theo's back. He left his bear on the last flight. He's being very brave about it, which is worse.", "It's Theo. The bear didn't make it off the plane last time. He asked if bears can use the lost and found."), "teddy-bear")
                    .Or("Turn the airport upside down", "Every bag, every bin.", "eyes", 0, () => { g.like += 40; l.Star(0.06f); foreach (var c in l.A.crew) c.tired += 4; return "Found him in a snack cart in another city, wearing a tiny seat belt. He has a boarding pass now. The bear."; })
                    .Or("Buy him a new one", "A big one.", "wrapped-gift", 80, () => { g.like += 8; return "He said thank you. He named it Not Bear."; })
                    .Or("These things happen", "", "thinking-face", 0, () => { g.like -= 20; return "He drew a picture of the bear on the sick bag and left it in the seat."; })),
                At(3, (l, g, p, r) => { g.like += 5; return Tell(l.Hand(p), l.One("Theo gave the safety talk today. All of it. He does the arms.", "Theo asked if you're real. I said mostly."), "teddy-bear"); }),
                At(6, (l, g, p, r) => { l.Fame(0.15f); return Tell("Theo", "HI IT IS THEO. MOM AND DAD LIVE IN THE SAME CITY NOW. I DONT HAVE TO FLY ANYMORE. CAN I STILL COME ON THE PLANE", "teddy-bear"); }),
            } },
            new Guest { Id = "nadia", Name = "Dr. Nadia Rahman", Model = "Suit_Female", Look = 52, Steps = new Beat[]
            {
                At(3, (l, g, p, r) => { l.Star(0.05f); g.like += 15; return Tell(l.Hand(p), "Man in row 9 went gray and slid out of his seat. The woman behind him was a surgeon. She had him talking before I got the kit open. Then she finished her sandwich.", "stethoscope"); }),
                At(3, (l, g, p, r) => Tell("Dr. Rahman", "I run a clinic that has no road to it. Medicine goes in by plane or not at all. I can't pay what a seat costs.", "stethoscope")
                    .Or("Fly it for free", "For as long as she needs.", "red-heart", 0, () => { g.like += 40; l.Star(0.12f); l.Fame(0.4f); return "She doesn't say much. She shook every hand in the hangar."; })
                    .Or("Half price", "Fuel isn't free.", "handshake", 0, () => { g.like += 12; l.Fame(0.1f); return "\"That's half more than anybody else offered,\" she said."; })
                    .Or("You can't", "It's a business.", "locked", 0, () => { g.like -= 30; return "She thanked you for your time and meant it, which was worse."; })),
                At(6, (l, g, p, r) => { if (g.like > 70) { l.Star(0.15f); l.Fame(0.5f); foreach (var c in l.A.crew) c.mood = Mathf.Min(100, c.mood + 10); return Tell("Dr. Rahman", "Four hundred and twelve children vaccinated. I had the crew paint your tail number over the door. It's the only sign we have.", "hospital"); } return Tell("Dr. Rahman", "We found another plane. An old one, a slow one. I still fly with you when I'm going home. The crew is kind.", "hospital"); }),
            } },
            new Guest { Id = "vic", Name = "Vic Santoro", Model = "Suit_Male", Look = 77, Steps = new Beat[]
            {
                At(3, (l, g, p, r) => Tell(l.Hand(p), l.One("Gentleman in 1A travels with four suitcases and no clothes. He tipped me two hundred dollars to not ask.", "1A bought the seat next to him for a suitcase. He put its seat belt on."), "briefcase")),
                At(2, (l, g, p, r) => Tell("Vic", "I like your airline. Nobody looks at anybody. I'd like it to stay that way on Thursdays. There's $40,000 in it for you.", "briefcase")
                    .Or("Take it", "He'll be back for more.", "money-bag", 0, () => { g.like += 20; l.PayNow(40000); g.step = 3; return "The envelope smelled like cologne. So did the hangar, for a week."; })
                    .Or("No thanks", "Buy a ticket like everyone.", "waving-hand", 0, () => { g.like -= 10; g.step = 4; return "He smiled with half his face. \"Everybody says that on the first day.\""; })),
                At(1, (l, g, p, r) => null),
                At(5, (l, g, p, r) => { g.step = 9; bool bad = l.R.Next(2) == 0; if (bad) { l.Star(-0.12f); return Tell("Hank", "Two people from the government went through 1A's seat with tweezers. They asked who else knew. I said nobody looks at anybody. They wrote that down.", "detective"); } l.Fame(0.1f); return Tell("Vic", "I'm retired. I grow tomatoes. You were always very polite. There's a box of them at your gate.", "tomato"); }),
                At(5, (l, g, p, r) => { g.step = 9; l.Star(0.05f); return Tell("Hank", "They arrested the fellow from 1A at Skyline's gate this morning. Four suitcases. Their whole terminal is shut. Good call.", "police-car-light"); }),
            } },
        };
        float critic; void PayNow(int n) { A.purse += n; A.earned += n; }

        /// Who's on board, decided as the door closes. Usually nobody you'd know.
        void Board(OwnedPlane p, AirRoute r, AirTrip t)
        {
            t.who = ""; SomebodyMatters(p, r, t); if (t.who != "" || Freight(p.Spec) || A.trips < 3 || R.NextDouble() > 0.11) return; var can = new List<string>(); foreach (var g in Guests) { var s = A.guests.Find(x => x.id == g.Id); int step = s?.step ?? 0; if (step >= g.Steps.Length || s != null && s.next > A.clock) continue; if (s == null && A.guests.FindAll(x => { var o = Array.Find(Guests, y => y.Id == x.id); return o != null && x.step < o.Steps.Length; }).Count >= 3) continue; var w = g.Steps[step].When; if (w != null && !w(r)) continue; can.Add(g.Id); }
            if (can.Count > 0) t.who = can[R.Next(can.Count)];
        }
        public static (string name, string model, int look) Who(string id, int day = 0) { var o = SpecialWho(id, day); if (o.name != null) return o; var g = Array.Find(Guests, x => x.Id == id); return g == null ? ("", "Casual_Male", 0) : (g.Name, g.Model, g.Look); }

        void Stories(OwnedPlane p, AirRoute r, AirTrip t, int take)
        {
            if (string.IsNullOrEmpty(t.who)) return; if (Array.IndexOf(Special, t.who) >= 0) { HowItWent(p, r, t); return; } var g = Array.Find(Guests, x => x.Id == t.who); if (g == null) return; var s = A.guests.Find(x => x.id == g.Id); if (s == null) A.guests.Add(s = new AirGuest { id = g.Id }); if (s.step >= g.Steps.Length) return; s.trips++; var now = g.Steps[s.step]; s.step++; s.next = A.clock + Day * now.Gap * (0.8 + R.NextDouble() * 2.6);
            var a = now.Do(this, s, p, r); if (a == null) return; a.Key = "air" + g.Id + s.step + A.day; if (a.Ways.Count == 0) { Say(a.Key, a.From, a.Text); News(a.Text); } else Ask(a);
        }
    }
}
