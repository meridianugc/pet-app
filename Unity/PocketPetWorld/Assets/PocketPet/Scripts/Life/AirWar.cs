using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One of the three people who'd rather you weren't here. Worth: millions. Heat: how angry, 0 to 100. Mine: how much of their
    /// airline you own, Owns: how much of yours they do. Next: what they're up to, which you only see with somebody in their office.
    [Serializable] public class AirBoss { public float worth, start, heat, mine, owns; public int truce, war, spy, next, beaten; public bool met, bought; public List<float> past = new List<float>(); }
    /// The fight for the sky, and your own shares. Sold: how much of the airline isn't yours anymore. Feel: what people think a
    /// share is worth next to what it is worth. Mole: who on your crew is talking, and to which of them.
    [Serializable]
    public class AirWar
    {
        public bool on, guard; public List<AirBoss> bosses = new List<AirBoss>(); public float sold, feel = 1, average; public long was; public List<float> past = new List<float>(); public string mole = ""; public int moleWho, moleSince, asked = -1, did = -1, grabs, lost; public List<string> suspects = new List<string>(), clues = new List<string>();
    }

    /// The airline war: three rivals with faces, who cut prices, talk to your crew, spy, make trouble and buy your shares when you
    /// sell any. You can do all of it back, until you own them or they own you. Nothing in it takes a cent you didn't choose to spend.
    public partial class Airline
    {
        public static readonly (string name, string model, int look, int hair, string port, string prize, float worth, string say)[] Bosses =
        {
            ("Rex Sterling", "Suit_Male", 1, 2, "New York", "a220", 10, "Skyline. Buys billboards the way other people buy lunch."), ("Astrid Holm", "Suit_Female", 0, 4, "Stockholm", "757", 18, "Nordvind. On time since 1951, and she'll tell you so."), ("Buddy Tuttle", "Casual_Male", 2, 1, "Maple City", "crj7", 4.5f, "Maple Air. Forty planes, one mop, and a very loud shirt."),
        };
        public AirWar War { get { var w = A.war ??= new AirWar(); while (w.bosses.Count < 3) { float v = Bosses[w.bosses.Count].worth; w.bosses.Add(new AirBoss { worth = v, start = v }); } return w; } }
        public Action<int> Taken = w => { }; public Action Lost = () => { };      // taken: that one's yours now. lost: somebody bought you
        AirBoss Boss(int w) => War.bosses[w]; static string Who(int w) => Bosses[w].name.Split(' ')[0];
        /// Won't start anything: yours already, or you two shook hands.
        bool Quiet(int w) => Boss(w).bought || Boss(w).truce > A.day; bool AtWar(int w) => Boss(w).war > A.day && !Quiet(w);
        int Loud() { int n = R.Next(3); for (int i = 0; i < 3; i++) if (!Quiet((n + i) % 3)) return (n + i) % 3; return -1; }
        void Hit(int w, float share) { var b = Boss(w); if (b.bought) return; b.worth = Mathf.Clamp(b.worth * (1 - share), b.start * 0.25f, b.start * 2); } void Anger(int w, float by) { var b = Boss(w); if (!b.bought) b.heat = Mathf.Clamp(b.heat + by, 0, 100); }

        // ---------- What things are worth ----------

        /// The whole airline, in dollars: what it earns in six weeks, the name, and a little for the fleet, which stays yours whoever owns the airline.
        public float Worth() { float v = 1e6f + A.fame * 5e5f + Mathf.Max(0, War.average) * 42; foreach (var p in Planes) if (!p.leased) v += p.Spec.Stock.price * 0.03f; return v; }
        /// One share out of a million.
        public float Price() => Worth() / 1e6f * War.feel;
        public float Whole() => Price() * 1e6f;
        public int SellFor(int percent) => Mathf.RoundToInt(Whole() * percent / 100 * (0.98f - percent * 0.0015f) / 1000) * 1000;
        public float Loose() { float n = War.sold; foreach (var b in War.bosses) n -= b.owns; return Mathf.Max(0, n); }
        /// Shares anybody can sell you go for a little over the price; one of the three wants a lot more.
        public int BackFor(int percent) { float loose = Mathf.Min(percent, Loose()), rest = Mathf.Max(0, percent - loose); return Mathf.RoundToInt(Whole() / 100 * (loose * 1.05f + rest * 1.3f) / 1000) * 1000; }
        public const int MostSold = 70;
        /// Sells part of the airline. What it brings is yours, to spend on anything.
        public int Sell(int percent) { int n = SellFor(percent); War.sold += percent; War.feel *= 1 - percent * 0.0015f; if (War.past.Count == 0) War.past.Add(Price()); News("You sold " + percent + "% of the airline for $" + n.ToString("N0") + "."); return n; }
        public void BuyBack(int percent) { float loose = Mathf.Min(percent, Loose()), rest = percent - loose; War.sold = Mathf.Max(0, War.sold - percent); War.feel *= 1 + percent * 0.001f; for (int i = 0; i < 3 && rest > 0.01f; i++) { AirBoss most = null; foreach (var b in War.bosses) if (most == null || b.owns > most.owns) most = b; float t = Mathf.Min(rest, most.owns); most.owns -= t; rest -= t; } }
        /// The part of a payday that goes to whoever owns the rest.
        int Owners(int over) => A.war == null ? 0 : Mathf.RoundToInt(over * A.war.sold / 100);

        /// Every share of theirs you own makes the next one dearer.
        public int StakeFor(int w, int percent) { var b = Boss(w); return Mathf.RoundToInt(b.worth * 1e4f * percent * (1.03f + (b.mine + percent / 2f) * 0.005f) / 1000) * 1000; }
        public string BuyStake(int w, int percent)
        {
            var b = Boss(w); b.mine = Mathf.Min(100, b.mine + percent); Anger(w, percent * 1.2f); if (b.bought || b.mine < 51) return "You own " + Mathf.RoundToInt(b.mine) + "% of " + Rivals[w] + ". " + One(Who(w) + " has stopped returning calls.", "Somebody over there just threw a stapler.", "They're having a meeting about you.");
            b.bought = true; b.heat = 0; b.war = b.spy = b.next = 0; War.sold = Mathf.Max(0, War.sold - b.owns); b.owns = 0; if (War.mole != "" && War.moleWho == w) War.mole = ""; A.foes.RemoveAll(f => f.who == w); Fame(1); War.feel *= 1.15f; Taken(w); bool all = War.bosses.TrueForAll(x => x.bought); int hand = w;
            Ask(new AirAsk { Key = "warown" + w, From = Bosses[w].name, Icon = "handshake", Text = w switch { 0 => "Well. You got me. I've cleared out the corner office. I left the good chair. I don't suppose you need a pilot? I was a pilot, before all this.", 1 => "It is done correctly, so I have no complaint. I flew for eleven years before I ran anything. I would like to do it again. For you, if you'll have me.", _ => "You bought me! ME! Nobody ever bought me anything! Listen, can I stay? I'll fly. I'll mop. I'll do both!" } }
                .Or("Give " + Who(w) + " a plane", "One of the best pilots you'll ever hire.", "airplane", 0, () => { var h = New(0, hand == 2 ? 8.6f : 9.6f); h.name = Bosses[hand].name; h.look = 800 + hand % 2; h.wage = h.ask = Pay(0, 8); h.mood = 85; A.crew.Add(h); return Who(hand) + " works for you now. Strange world."; }).Or("Shake hands and part", "No hard feelings.", "waving-hand", 0, () => { Fame(0.2f); return Who(hand) + " walked out past the planes and stopped to look at one."; }));
            return all ? "All three of them are yours. There's nobody left up there but you." : Rivals[w] + " is yours. Their planes will be out of your way by morning, and one of them is coming to your stand.";
        }

        // ---------- What you can do to them ----------

        public bool Busy1 => War.did == A.day; void Did(int w) { War.did = A.day; Boss(w).truce = Mathf.Min(Boss(w).truce, A.day - 1); }
        public int TruceFor(int w) => Mathf.RoundToInt(Boss(w).worth * 1e6f * 0.009f * (1 + Boss(w).heat / 40) / 1000) * 1000;
        public string Truce(int w) { var b = Boss(w); b.truce = A.day + 7 + R.Next(9); b.war = b.next = 0; b.heat *= 0.4f; return w switch { 0 => "Rex shook your hand and looked at his watch. It'll hold for a while.", 1 => "Astrid had it in writing before you sat down. She'll keep to it, until she doesn't have to.", _ => "Buddy hugged you. He smelled like a rental car. You've got a truce." }; }
        public int PoachFor(int w) => w == 2 ? 45000 : w == 0 ? 90000 : 120000;
        public string Poach(int w)
        {
            Did(w); Anger(w, 16); if (Dice < 0.22) return One("They turned you down, and told " + Who(w) + " about it at lunch.", "Your letter came back with a coffee ring on it and the word NO."); int role = R.Next(3) == 0 ? 1 : 0; var h = New(role, Rnd(7.6f, 9.4f)); h.wage = h.ask = Mathf.RoundToInt(h.wage * 1.2f / 10) * 10; A.crew.Add(h); Hit(w, 0.03f);
            return h.name + " just left " + Rivals[w] + " for you. " + (role == 0 ? "One of their best captains." : "Everybody over there cried.") + " " + h.First + " needs a plane.";
        }
        public int SpyFor(int w) => w == 2 ? 20000 : 60000;
        public string Spy(int w) { Did(w); if (Dice < 0.2) { Anger(w, 22); return "They found yours by lunchtime. " + Who(w) + " sent back the fake mustache."; } Boss(w).spy = A.day + 4 + R.Next(6); return "You've got somebody in " + Rivals[w] + "'s mail room. You'll see what they're planning before they do it."; }
        /// Where they are, you're cheaper.
        public int Undercut(int w) { int n = 0; foreach (var f in A.foes) { var r = f.who == w ? Route(f.route) : null; if (r == null) continue; r.price = Mathf.Clamp(f.price * 0.92f, 0.5f, 2); n++; } if (n > 0) { Anger(w, 8); Boss(w).truce = Mathf.Min(Boss(w).truce, A.day - 1); } return n; }
        public const int PrankFor = 6000;
        public string Prank(int w)
        {
            Did(w); Anger(w, 12); if (Dice < 0.24) { Star(-0.05f); Fame(-0.05f); return One("It would have worked if the van hadn't had your name on it.", "Wrong gate. You just filled your own check-in hall with balloons.", "They caught Hank with the glue. He's told them everything. Twice."); } Hit(w, Rnd(0.01f, 0.035f)); string t = Rivals[w];
            return One("Every seat pocket on the " + t + " morning flight now has your timetable in it.", "Four hundred pizzas, one name on the order: " + Bosses[w].name + ".", "The " + t + " billboard on I-410 now says something else. Everybody's slowing down to read it.", "Somebody released eleven ducks in " + t + "'s lounge. They've been given names.", "You hired a brass band to follow " + Who(w) + " around the terminal. They know three songs.");
        }

        // ---------- What they do to you ----------

        public static readonly (string icon, string say)[] Moves = { ("thinking-face", "Nothing you know of"), ("chart-decreasing", "They're about to cut their prices to the bone"), ("handshake", "They're about to call your best people"), ("wrench", "They're about to make trouble at your gates"), ("detective", "They're looking for somebody on your crew to talk"), ("newspaper", "They're feeding a story to the paper"), ("money-bag", "They're about to make you an offer"), ("chart-increasing", "They're buying your shares") };
        static bool Moved(double dice, float heat) => dice < 0.05 + heat * 0.0032;

        /// Overnight. What each of them planned happens, and each may plan something new. At most one of them makes trouble a night.
        void WarNight()
        {
            var war = War; long made = A.earned - war.was; war.was = A.earned; war.average = war.average == 0 ? made : Mathf.Lerp(war.average, made, 0.18f);
            if (!war.on) { if (Stage() < 3 || A.trips < 60 || A.fame < 1.1f || Dice > 0.4) return; war.on = true; }
            float good = war.average > 0 ? Mathf.Clamp((made / war.average - 1) * 0.05f, -0.05f, 0.05f) : 0; war.feel = Mathf.Clamp(Mathf.Lerp(war.feel, 1, 0.06f) * (1 + good + Rnd(-0.028f, 0.03f)), 0.45f, 1.9f); if (war.sold > 0) { war.past.Add(Price()); while (war.past.Count > 40) war.past.RemoveAt(0); }
            if (war.guard) { if (A.purse >= 4000) A.purse -= 4000; else war.guard = false; } long gain = 0; bool busy = false; int first = R.Next(3);
            for (int i = 0; i < 3; i++)
            {
                int w = (first + i) % 3; var b = Boss(w); b.past.Add(b.worth); while (b.past.Count > 40) b.past.RemoveAt(0); b.worth *= 1 + Rnd(-0.012f, 0.012f) + (b.start - b.worth) / b.start * 0.012f; if (b.mine > 0) gain += (long)(b.worth * 1e4f * b.mine * (b.bought ? 0.012f : 0.006f)); if (b.bought) continue;
                foreach (var f in A.foes) { var r = f.who == w ? Route(f.route) : null; if (r == null || Daily(r.id) == 0) continue; float mine = Share(r) / 1.25f; Hit(w, (mine - 0.5f) * 0.03f); if (mine > 0.55f) Anger(w, 1.5f); }
                if (AtWar(w)) Hit(w, 0.018f); b.heat = Mathf.Max(0, b.heat - (b.truce > A.day ? 5 : 1.6f)); if (b.truce > A.day) { b.next = 0; continue; } if (b.truce == A.day && b.truce > 0) Say("wartruce" + w, Bosses[w].name, One("Our deal ran out this morning. I thought you should hear it from me.", "The truce was nice. I've read it again and it's over."));
                if (!b.met) { if (busy || Dice > 0.3) continue; b.met = busy = true; Hello(w); continue; } int doing = b.next; b.next = 0; if (doing > 0 && !busy) busy = Move(w, doing); else if (doing > 0) b.next = doing;
                if (b.next == 0 && Moved(Dice, b.heat + A.fame * 3)) b.next = Plan(w);
            }
            if (gain >= 100) { PayOut((int)(gain / 100 * 100)); A.paid += (int)(gain / 100 * 100); } MoleNight(); Board();
        }

        int Plan(int w)
        {
            var war = War; var l = new List<int> { 1, 1, 3, 3, 5 }; if (A.crew.Exists(c => c.skill > 5.5f)) { l.Add(2); l.Add(2); } if (war.mole == "" && A.crew.Count >= 4) { l.Add(4); l.Add(4); } if (Whole() < Boss(w).worth * 1.6e6f) l.Add(6); if (Loose() > 0.5f) { for (int i = 0; i < 2 + war.sold / 20; i++) l.Add(7); } if (w == 1) l.RemoveAll(x => x == 3 && Dice < 0.6); if (w == 2) l.Add(3); if (w == 0) l.Add(5); return l[R.Next(l.Count)];
        }

        void Hello(int w)
        {
            Ask(new AirAsk { Key = "warhi" + w, From = Bosses[w].name, Icon = "waving-hand", Text = w switch { 0 => "Rex Sterling, Skyline. Love what you've done with the place. Really. Reminds me of my first airport. Tell you what: stay off my routes and we'll be great friends.", 1 => "This is Astrid Holm, of Nordvind. You are growing. I notice things that grow. I would prefer that you stopped.", _ => "HEY! Buddy Tuttle, Maple Air! Saw your planes! Real shiny! Mine have more character. See you out there, champ!" } }
                .Or("Welcome " + Who(w) + " in", "Coffee and a tour. It can't hurt.", "hot-beverage", 0, () => { Anger(w, -4); return w == 0 ? "Rex admired everything and took a photo of your departures board." : w == 1 ? "Astrid straightened a sign on the way out." : "Buddy ate nine cookies and asked what the planes cost. All of them."; })
                .Or("\"The sky's big enough\"", "Polite. Firm.", "airplane", 0, () => { Anger(w, 8); return "\"It isn't,\" said " + Who(w) + "."; }).Or("\"I'm coming for you\"", Who(w) + " won't forget it.", "fire", 0, () => { Anger(w, 30); Fame(0.15f); return "There was a long, quiet moment. Then " + Who(w) + " hung up. The whole crew room heard it. They clapped."; }));
        }

        /// False when there was nothing to do it to.
        bool Move(int w, int what)
        {
            var war = War; var b = Boss(w); string t = Rivals[w], n = Who(w); bool warned = b.spy > A.day;
            switch (what)
            {
                case 1:
                    AirRoute best = null; if (!A.foes.Exists(f => f.who == w)) { foreach (var r in A.routes) if (Foe(r.id) == null && Daily(r.id) > 0 && !r.B.Near && (best == null || r.earned > best.earned)) best = r; if (best == null) return false; A.foes.Add(new AirFoe { route = best.id, who = w, since = A.day, grit = 1, price = 0.7f }); }
                    b.war = A.day + 2 + R.Next(4); foreach (var f in A.foes) if (f.who == w) { var r = Route(f.route); if (r != null) f.price = Mathf.Max(0.55f, Mathf.Min(f.price, r.price * 0.78f)); f.grit = Mathf.Max(f.grit, 0.6f); }
                    Ask(new AirAsk { Key = "warprice" + A.day, From = Bosses[w].name, Icon = "chart-decreasing", Text = w == 0 ? "I just cut every fare I've got against you. I can lose money for a week. Can you?" : w == 1 ? "Starting this morning we fly your routes for less than fuel. I have done the sums. Have you?" : "BUDDY'S BIG BLOWOUT! Every seat on your routes, practically free! I can't afford it! Neither can you!" }
                        .Or("Go lower", "Undercut them everywhere. They bleed too.", "fire", 0, () => { Undercut(w); Hit(w, 0.03f); return "You're the cheapest seat in the sky. " + n + " is counting pennies."; }).Or("Hold your price", "Let the good service speak.", "star", 0, () => { bool like = A.stars >= 3.8f; if (like) Hit(w, 0.02f); return like ? "People stayed. Turns out they like getting there with their bags." : "Some seats are empty. It won't last forever."; })
                        .Or("Call " + n, "Offer a truce.", "telephone-receiver", TruceFor(w), () => Truce(w))); return true;
                case 2: AirHand c = null; foreach (var h in A.crew) if (h.skill > 5.5f && h.wooed < A.clock && (c == null || h.skill > c.skill)) c = h; if (c == null) return false; Woo(c, w); return true;
                case 3: Trouble(w, warned); return true;
                case 4: if (war.mole != "" || A.crew.Count < 4) return false; PickMole(w); return true;
                case 5:
                    string line = One("\"I SAT NEXT TO A GOAT\": PASSENGER TELLS ALL", "IS YOUR AIRLINE HAUNTED? EXPERTS SAY MAYBE", "PILOT SEEN READING MAP UPSIDE DOWN", "THE COFFEE AT EASTGATE: A TIMELINE", "LOCAL AIRLINE DENIES OWNING A SECOND PARACHUTE", "WE COUNTED THE PEANUTS. YOU WON'T LIKE IT", "LOST BAG HAS NOW SEEN MORE OF THE WORLD THAN ITS OWNER", "FORMER PASSENGER: \"I CAN STILL HEAR THE SINGING\""); war.feel *= 0.96f;
                    Ask(new AirAsk { Key = "warnews" + A.day, From = "The Maple Post", Icon = "newspaper", Text = "Tomorrow's front page: " + line + ". " + (warned ? "Your friend in the mail room says it came straight from " + n + "'s desk." : "Our source would like to stay unnamed. He flies Skyline. Forget I said that.").Replace("He flies Skyline", (w == 1 ? "She runs " : "He runs ") + t) + " Any comment?" }
                        .Or("Fly the reporter somewhere", "Good if you're good.", "airplane", 0, () => { if (Dice < (A.stars - 2.2f) / 2.4f) { Fame(0.35f); war.feel *= 1.08f; return "New headline: \"I WENT TO MAKE FUN OF IT AND CRIED AT THE SUNSET.\""; } Fame(-0.15f); return "The reporter's bag went to the wrong city. It's a two-page story now."; })
                        .Or("Tell them about " + n, "Two can play.", "megaphone", 0, () => { Anger(w, 14); Hit(w, 0.035f); Fame(-0.04f); return "Page one is about " + n + " now. The photo isn't flattering."; }).Or("No comment", "It blows over. Mostly.", "zipper-mouth-face", 0, () => { Fame(-0.12f); return "They printed \"no comment\" in very large letters."; })); return true;
                case 6:
                    float k = Rnd(0.95f, 1.25f); int offer = Mathf.RoundToInt(Whole() * k * (1 - war.sold / 100) / 10000) * 10000; Ask(new AirAsk { Key = "waroffer" + A.day, From = Bosses[w].name, Icon = "money-bag", Text = (w == 0 ? "Let's stop this. I'll buy the lot. " : w == 1 ? "I have a number for you. It is a fair number. I don't do other kinds. " : "Okay so I found some money. Don't ask. I want your airline! ") + "$" + offer.ToString("N0") + "." }
                        .Or("Not for sale", "Ever.", "locked", 0, () => { Anger(w, 5); return n + (w == 1 ? " nodded, as if you'd passed." : " said you'd regret it. You don't."); }).Or("\"How much for yours?\"", "See what happens.", "smiling-face-with-sunglasses", 0, () => { Anger(w, 10); if (Dice < 0.4) { float five = Mathf.Min(5, 50 - b.mine); if (five > 0 && b.mine + five < 51) { b.mine += five; return n + " laughed so hard a board member got nervous and sent you " + Mathf.RoundToInt(five) + "% of " + t + " as a peace offering."; } } return n + " laughed. Then stopped laughing."; })
                        .Or("Sell the airline", "The routes, the crew and the name go. Your planes and your airport stay.", "waving-hand", 0, () => SellAll(w, offer))); return true;
                case 7: float take = Mathf.Min(Loose(), Rnd(2, 6)); if (take < 0.5f) return false; b.owns += take; war.feel *= 1.03f; Say("warbuy" + A.day, "Hank", One("Somebody bought " + Mathf.RoundToInt(take) + "% of us this morning. The check says " + t + ".", n + " owns " + Mathf.RoundToInt(b.owns) + "% of us now. I looked up what that means. I don't love it.")); return true;
            }
            return false;
        }

        void Woo(AirHand c, int w)
        {
            string who = Rivals[w], n = c.First; int more = Mathf.RoundToInt(c.wage * (1.2f + (float)R.NextDouble() * 0.3f) / 10) * 10; c.wooed = A.clock + Day * 9; Ask(new AirAsk { Key = "airwoo" + c.name + A.day, From = n, Icon = "handshake", Text = (Boss(w).met ? Bosses[w].name + " took me to lunch. " + who : who) + " offered me $" + more.ToString("N0") + " a day. I wanted you to hear it from me." }.Or("Match it", "$" + more.ToString("N0") + " a day.", "money-bag", 0, () => { c.wage = c.ask = more; c.mood += 18; return n + ": \"Good. I already told them no.\""; })
                .Or("Ask " + n + " to stay", c.mood > 72 ? "You think they like it here." : "They haven't been smiling much.", "red-heart", 0, () => { if (R.Next(100) < c.mood - 18) { c.mood += 6; return n + " looked out at the runway for a while. \"Fine. But fix the coffee.\""; } Drop(c); return n + " starts at " + who + " on Monday."; }).Or("Wish them luck", "You'll need somebody new.", "waving-hand", 0, () => { Drop(c); A.fame = Mathf.Min(10, A.fame + 0.05f); return n + " hugged you. That was a surprise."; }));
        }

        /// Something isn't right at your gates. A guard, or somebody in their office, and you're there first.
        void Trouble(int w, bool warned)
        {
            string t = Rivals[w], n = Who(w); if (warned || War.guard && Dice < 0.6)
            {
                Ask(new AirAsk { Key = "warcaught" + A.day, From = warned ? "Hank" : "Night guard", Icon = "flashlight", Text = (warned ? "Your tip was good. We waited behind the bag carts and there he was: " : "Got one. ") + "Man with a ladder, a bucket and a " + t + " lanyard. He's asking if he can call his mom." }.Or("Call the police", n + " will have to explain it.", "police-officer", 0, () => { Hit(w, 0.05f); Anger(w, 10); return "It made the evening news. " + n + " has never met this man, apparently."; })
                    .Or("Send him back with cookies", "And a note.", "cookie", 0, () => { Anger(w, -18); return n + " ate the cookies. You heard they were discussed."; }).Or("Hire him", "He knows the way in.", "detective", 0, () => { Boss(w).spy = A.day + 5 + R.Next(6); return "He went back to work at " + t + " on Monday. For you."; })); return;
            }
            switch (R.Next(4))
            {
                case 0: Ask(new AirAsk { Key = "warbags" + A.day, From = "Hank", Icon = "luggage", Text = "Somebody switched the tags overnight. Sixty bags for the beach are on their way to the snow. There's a " + t + " pen on the belt." }.Or("Fly them back tonight", "Everybody has their bag by breakfast.", "airplane", 24000, () => { Star(0.03f); return "Sixty bags, sixty doorsteps. One lady kissed the driver."; }).Or("Write to everybody", "Honest, and a voucher out of the purse.", "envelope", 0, () => { A.purse = Mathf.Max(0, A.purse - 9000); Star(-0.03f); return "Most of them were kind about it. Most."; }).Or("They'll turn up", "Bags usually do.", "thinking-face", 0, () => { Star(-0.12f); return "A man is wearing ski boots at the beach. He's on the news."; })); break;
                case 1: Ask(new AirAsk { Key = "warfuel" + A.day, From = "Hank", Icon = "fuel-pump", Text = "Caught it on the morning check: there's sugar in the fuel truck. Nothing's been filled from it. I'm not saying " + t + ". I'm saying the bag was from their lounge." }.Or("Drain it and scrub it", "Nothing flies on it. Nobody's late.", "wrench", 38000, () => "The truck's cleaner than the day you got it.").Or("Hide a camera and wait", "They might come back.", "video-camera", 0, () => { if (Dice < 0.55) { Hit(w, 0.07f); Anger(w, 8); return "They came back. Smiling, on camera, in uniform. " + n + " had a very bad press conference."; } Late(25); return "All you got was nine hours of a raccoon. And a late morning."; }).Or("Park it, borrow Maple's", "Slower, but free.", "delivery-truck", 0, () => { Late(35); return "Everything left half an hour late with the right thing in the tanks."; })); break;
                case 2: Ask(new AirAsk { Key = "warpizza" + A.day, From = "Gate 3", Icon = "pizza", Text = "There are two hundred pizzas here. The order's in your name. They want paying, and it says \"love, " + n + "\"." }.Or("Pay, and feed everybody", "Everybody in the terminal.", "red-heart", 3600, () => { Star(0.08f); Fame(0.1f); return "Best delay anybody ever had. " + n + " just bought you a party."; }).Or("Send them to " + t + "'s desk", "Still hot.", "right-arrow", 0, () => { Anger(w, 6); Hit(w, 0.01f); return "You could smell it from here. " + n + " paid."; }).Or("Turn them away", "Poor drivers.", "waving-hand", 0, () => { Star(-0.02f); return "A whole gate watched the pizza leave."; })); break;
                default: Ask(new AirAsk { Key = "warscreens" + A.day, From = "Gate 1", Icon = "desktop-computer", Text = "Every screen says CANCELED. Nothing's canceled. People are leaving. One of them's crying into a neck pillow." }.Or("Get on the speaker yourself", "They'll believe a human.", "microphone", 0, () => { bool fine = Dice < 0.7; if (!fine) Late(20); Star(fine ? 0.04f : -0.03f); return fine ? "You read out every flight by hand. They cheered for the one to Tulsa." : "You left the mic on. Everybody knows about your knee now."; }).Or("Hold every plane", "Nobody gets left behind.", "stopwatch", 0, () => { Late(40); Star(0.02f); return "Late, but full. People noticed that you waited."; }).Or("Chalk and a blackboard", "Old school.", "pencil", 200, () => { Fame(0.08f); return "Somebody posted the blackboard. Half the country wants one."; })); break;
            }
        }
        void Late(int minutes) { foreach (var p in Planes) if (p.trip != null) p.trip.late += minutes; else if (p.slots != null && p.slots.Count > 0) { A.stars = Mathf.Max(1, A.stars - 0.004f); } }

        // ---------- Somebody's talking ----------

        void PickMole(int w)
        {
            var war = War; var l = new List<AirHand>(A.crew); l.RemoveAll(c => c.course > 0 || Array.Exists(Bosses, b => b.name == c.name)); if (l.Count < 4) return; for (int i = l.Count - 1; i > 0; i--) { int j = R.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); } l.Sort((a, b) => (a.mood + a.look % 40).CompareTo(b.mood + b.look % 40)); var m = l[R.Next(Mathf.Min(3, l.Count))]; l.Remove(m); war.mole = m.name; war.moleWho = w; war.moleSince = A.day; war.asked = -1; war.clues.Clear(); war.suspects.Clear(); war.suspects.Add(m.name); for (int i = 0; i < 4 && i < l.Count; i++) war.suspects.Insert(R.Next(war.suspects.Count + 1), l[i].name);
            Say("warmole" + A.day, "Hank", One(Rivals[w] + " knew about our new fares before the paint was dry. Somebody here is talking to them.", "I found a page of our schedule in " + Rivals[w] + "'s trash. Don't ask why I was in their trash. One of ours gave it to them."));
        }
        /// One more thing somebody noticed about whoever it is. It's always true, and it always clears somebody, though never more people than it has to.
        public string Clue()
        {
            var war = War; war.asked = A.day; var m = A.crew.Find(c => c.name == war.mole); if (m == null) return null; var facts = Facts(m); var fits = new List<(string say, Func<AirHand, bool> fits)>(); int least = 99; foreach (var f in facts) { if (war.clues.Contains(f.say)) continue; int clears = 0; foreach (var s in war.suspects) { var c = A.crew.Find(o => o.name == s); if (c != null && Left1(c) && !f.fits(c)) clears++; } if (clears == 0 || clears > least) continue; if (clears < least) { least = clears; fits.Clear(); } fits.Add(f); }
            if (fits.Count == 0) return "Nobody's seen anything new. You've got all you're going to get."; var pick = fits[R.Next(fits.Count)]; war.clues.Add(pick.say); return pick.say;
        }
        /// Fits everything you know so far.
        bool Left1(AirHand c) { var m = A.crew.Find(o => o.name == War.mole); if (m == null) return true; foreach (var f in Facts(m)) if (War.clues.Contains(f.say) && !f.fits(c)) return false; return true; }
        List<(string say, Func<AirHand, bool> fits)> Facts(AirHand m)
        {
            char a = m.First[0]; int role = m.role, q = m.quirk; bool good = m.skill >= 6, she = m.look % 2 == 1, up = m.plane != ""; string plane = m.plane; var l = new List<(string, Func<AirHand, bool>)>();
            l.Add((role == 0 ? "They had four stripes on the sleeve." : role == 1 ? "They were pulling a cabin crew bag." : role == 2 ? "There was grease on the envelope." : "They were wearing a gate badge.", c => c.role == role)); l.Add((good ? "Whoever it is, they're good at their job. That's what stings." : "Whoever it is, they're still learning the job.", c => c.skill >= 6 == good)); l.Add((a <= 'L' ? "The note was signed with one letter, from the first half of the alphabet." : "The note was signed with one letter, from the second half of the alphabet.", c => c.First[0] <= 'L' == a <= 'L'));
            l.Add((q switch { 0 => "They were early to the meeting. Very early.", 1 => "They were singing on the way out.", 2 => "They wouldn't cross the lot until the rain stopped.", 3 => "They learned the handshake on the first try.", 4 => "It was three in the morning and they looked wide awake.", 5 => "They knew the waiter, the busboy and the busboy's sister.", 6 => "They told " + Rivals[War.moleWho] + " their office was ugly. While selling us out.", 7 => "They took the pen. A hotel pen.", 8 => "They were asleep in the car when it was over.", _ => "They spent the whole time looking at the stars." }, c => c.quirk == q)); l.Add((she ? "The waiter kept calling her ma'am." : "The waiter kept calling him sir.", c => c.look % 2 == 1 == she)); if (up) l.Add(("They came straight off " + plane + ".", c => c.plane == plane)); return l;
        }
        public void Accuse(AirHand c)
        {
            var war = War; int w = war.moleWho; string n = c.First; if (c.name != war.mole) { c.mood = Mathf.Max(0, c.mood - 30); war.suspects.Remove(c.name); foreach (var o in A.crew) if (o != c && o.plane == c.plane && c.plane != "") o.mood = Mathf.Max(0, o.mood - 6); Say("warwrong" + A.day, n, One("Me? I've got your logo on my lunchbox.", "I was at my daughter's recital. Would you like to see the video? It's forty minutes.", "You really thought it was me. Wow. Okay.")); return; }
            war.mole = ""; war.clues.Clear(); war.suspects.Clear(); Ask(new AirAsk { Key = "warfound" + A.day, From = n, Icon = "detective", Text = c.mood < 55 ? "It was me. " + Rivals[w] + " asked how I was doing. Nobody here had, in a while." : "It was me. My brother's in trouble and they had an envelope. I've felt sick every day since." }
                .Or("Let " + n + " go", "Badge on the desk.", "door", 0, () => { Drop(c); return n + " left the badge face down."; }).Or("Keep the envelopes coming", "But you write what's in them.", "envelope", 0, () => { Hit(w, 0.1f); Anger(w, 6); c.mood += 10; return Rivals[w] + " just bought forty thousand umbrellas for a city where it never rains. " + n + " says that was their own idea."; })
                .Or("Forgive it", "And ask how they're doing.", "red-heart", 0, () => { c.mood = 96; c.ask = c.wage; c.wooed = A.clock + Day * 200; return n + " cried, then went out and flew the best day of the year."; }));
        }
        void MoleNight()
        {
            var war = War; if (war.mole == "") return; var m = A.crew.Find(c => c.name == war.mole); if (m == null || Boss(war.moleWho).bought) { war.mole = ""; return; } foreach (var f in A.foes) if (f.who == war.moleWho) { var r = Route(f.route); if (r != null) f.price = Mathf.Clamp(r.price * 0.93f, 0.55f, 1.6f); }
            if (A.day - war.moleSince > 14 && Dice < 0.35) { string w = Rivals[war.moleWho]; war.mole = ""; Drop(m); Say("warran" + A.day, "Hank", "It was " + m.name + ". The whole time. Gone this morning, straight to " + w + ". Left a hotel pen and a very short note."); News(m.name + " was talking to " + w + " all along."); return; }
            if (war.asked < 0 && A.day - war.moleSince > 1 && Dice < 0.5) Say("warmole2" + A.day, "Hank", "Whoever's talking to " + Rivals[war.moleWho] + " is still talking. Ask around. People notice things.");
        }

        // ---------- More than half ----------

        public int SaveFor(int w) => Mathf.RoundToInt(Whole() / 100 * (Boss(w).owns - 44) * 1.3f / 1000) * 1000;
        /// One of them owns more than half of you. You get three nights to do something about it.
        void Board()
        {
            var war = War; int w = -1; for (int i = 0; i < 3; i++) if (Boss(i).owns > 50) w = i; if (w < 0) { war.grabs = 0; return; } int worth = Mathf.RoundToInt(Whole() * (1 - war.sold / 100) * 1.1f / 10000) * 10000; war.grabs++; if (war.grabs > 3) { News(SellAll(w, worth)); return; } int who = w;
            Ask(new AirAsk { Key = "warboard", From = Bosses[w].name, Icon = "office-building", Text = "I own " + Mathf.RoundToInt(Boss(w).owns) + "% of your airline. That makes it mine, as soon as the board has had its coffee. " + (war.grabs == 1 ? "They meet the day after tomorrow." : war.grabs == 2 ? "They meet tomorrow." : "They meet tonight.") + " I'll pay you $" + worth.ToString("N0") + " for the rest." }
                .Or("Buy back enough to win", "They keep 44%, and a grudge.", "shield", SaveFor(w), () => { var b = Boss(who); float back = Mathf.Max(0, b.owns - 44); b.owns -= back; war.sold = Mathf.Max(0, war.sold - back); war.grabs = 0; Anger(who, 20); return "The board voted for you. " + Who(who) + " took the stairs."; }).Or("Think about it", "The clock's running.", "stopwatch", 0, () => "You have " + (war.grabs >= 3 ? "until tonight." : "a little time.")).Or("Take the money", "They get the routes, the crew and the name. Your planes and your airport stay.", "money-bag", 0, () => SellAll(who, worth)));
        }

        /// They bought you. You're paid, the planes and the airport are still yours, and there's nothing to stop you from starting over.
        public string SellAll(int w, int price)
        {
            string name = string.IsNullOrEmpty(A.name) ? "Eastgate Air" : A.name; foreach (var p in Planes) { if (p.trip != null && !p.trip.mine) p.trip = null; p.slots?.Clear(); p.gate = 0; } PayOut(price); A.paid += price; A.routes.Clear(); A.foes.Clear(); A.loads.Clear(); A.crew.Clear(); A.gates.Clear(); A.buzz.Clear(); A.purse = 0; A.stars = 3.2f; A.fame = Mathf.Min(A.fame, 1.5f); A.open = false; A.name = "";
            var war = War; int lost = war.lost + 1; for (int i = 0; i < 3; i++) { var b = Boss(i); b.owns = 0; b.next = b.war = 0; b.heat *= 0.3f; } Boss(w).worth = Mathf.Min(Boss(w).start * 2, Boss(w).worth + price / 6e6f); war.sold = 0; war.feel = 1; war.average = 0; war.past.Clear(); war.mole = ""; war.clues.Clear(); war.suspects.Clear(); war.grabs = 0; war.lost = lost; Lost();
            return Rivals[w] + " paid $" + price.ToString("N0") + " for " + name + ". The planes are yours, the airport is yours, and the map is empty. You've done it once.";
        }
    }
}
