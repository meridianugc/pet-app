using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// A rival on one of your routes. Price: next to the plain fare. Grit: how much more of it they'll put up with.
    [Serializable] public class AirFoe { public int route, who, since; public float price = 1, grit = 1; }
    /// Something somebody wants flown, and when it has to be there. Heavy: only a freighter's door will take it.
    [Serializable] public class AirLoad { public int id, tons, all, pay; public string what, who, port, icon; public double due; public bool heavy, tender; }

    /// The rest of the trade: rivals who turn up on your routes, freight people ring you about, passengers who matter more than
    /// a seat, and the night side, where some of the boxes aren't what the label says. None of it runs on a timetable.
    public partial class Airline
    {
        double Dice => R.NextDouble();
        float Rnd(float a, float b) => a + (float)R.NextDouble() * (b - a);

        // ---------- Rivals ----------

        /// How they fly: Skyline is slick and fights on price, Nordvind is good and dear, Maple Air is cheap and late.
        static readonly (float good, float bite, float grit)[] FoeWays = { (1.0f, 0.55f, 1.0f), (1.25f, 0.2f, 1.4f), (0.8f, 0.75f, 0.7f) };
        public static readonly string[] FoeHex = { "#9B7BE8", "#5B8DEF", "#F0605A" };
        public AirFoe Foe(int route) { foreach (var f in A.foes) if (f.route == route) return f; return null; }

        /// Your part of the people on a route. Alone it's all of them; two airlines on it bring more people out, and split them.
        public float Share(AirRoute r)
        {
            var f = Foe(r.id); if (f == null) return 1; float me = Mathf.Exp(-1.9f * (r.price - 1)) * (0.4f + 0.2f * A.stars), them = Mathf.Exp(-1.9f * (f.price - 1)) * FoeWays[f.who].good * (Array.IndexOf(A.term.gates, 2 + f.who) >= 0 && Stage() >= 3 ? 1.12f : 1); return Mathf.Min(1, 1.25f * me / (me + them));
        }
        public int FoeTicket(AirSpec s, AirRoute r) { var f = Foe(r.id); return f == null ? 0 : Mathf.Max(5, Mathf.RoundToInt(Plain(s, r.Km) * f.price / 5) * 5); }

        /// Overnight they look at your prices, and now and then one of them looks at your best route.
        void Rivalry()
        {
            for (int i = A.foes.Count - 1; i >= 0; i--)
            {
                var f = A.foes[i]; var r = Route(f.route); if (r == null) { A.foes.RemoveAt(i); continue; } string who = Rivals[f.who]; float mine = Share(r) / 1.25f; bool flown = Daily(r.id) > 0;
                f.grit += flown ? (0.52f - mine) * 1.6f : 0.05f; f.grit = Mathf.Min(f.grit, 1.6f); if (f.price < 0.72f) f.grit -= 0.12f;
                if (AtWar(f.who)) { f.price = Mathf.Max(0.55f, Mathf.Min(f.price, r.price * 0.8f)); f.grit = Mathf.Max(f.grit, 0.2f); continue; } if (f.grit <= 0 && Dice < 0.7) { A.foes.RemoveAt(i); Fame(0.15f); Say("foeout" + r.id + A.day, "Hank", One(who + " took their name off the " + r.B.Name + " desk this morning. It's all ours again.", who + " is done with " + r.B.Name + ". Somebody left their sign in our trash.", "Guess who isn't flying to " + r.B.Name + " anymore. " + who + ". Guess who still is.")); News(who + " gave up on " + r.B.Name + "."); continue; }
                if (Dice > 0.45 || Quiet(f.who)) continue; float was = f.price; if (R.NextDouble() < FoeWays[f.who].bite && f.price > r.price - 0.04f) f.price = Mathf.Max(0.62f, r.price * Rnd(0.82f, 0.96f)); else f.price = Mathf.Clamp(Mathf.Lerp(f.price, FoeWays[f.who].good * Rnd(0.95f, 1.1f), 0.5f), 0.62f, 1.6f);
                if (was - f.price > 0.09f && flown && Dice < 0.6) Say("foecut" + r.id + A.day, "Hank", One(who + " cut their price to " + r.B.Name + ". " + Percent(r.price, f.price), "There's a man outside our desk with a " + who + " sandwich board. " + r.B.Name + ", cheap. " + Percent(r.price, f.price)));
            }
            if (A.foes.Count >= Mathf.Min(4, 1 + A.trips / 90) || Dice > 0.13 + A.fame * 0.012) return; AirRoute best = null; float most = 0; foreach (var r in A.routes) { if (Foe(r.id) != null || r.flown < 14 || r.B.Near || r.earned <= 0 || Daily(r.id) == 0) continue; float k = r.full * Mathf.Sqrt(r.earned) * Rnd(0.4f, 1); if (k > most) { most = k; best = r; } } if (best == null) return;
            int w = Loud(); if (w < 0) return; for (int i = 0; i < 3 && (Quiet(w) || A.foes.FindAll(x => x.who == w).Count > 1); i++) w = (w + 1) % 3; if (Quiet(w)) return; var foe = new AirFoe { route = best.id, who = w, since = A.day, grit = FoeWays[w].grit * Rnd(0.8f, 1.2f), price = Mathf.Clamp(best.price * Rnd(0.85f, 1.02f) * (w == 1 ? 1.15f : 1), 0.65f, 1.6f) }; A.foes.Add(foe);
            Say("foein" + best.id + A.day, "Hank", One(Rivals[w] + " just put a plane on " + best.B.Name + ". Our route. " + Percent(best.price, foe.price), "You'll want to see this. " + Rivals[w] + " is flying to " + best.B.Name + " now, same hour as us. " + Percent(best.price, foe.price), Rivals[w] + " bought every billboard on the way to the airport. \"" + best.B.Name + ", but better.\"")); News(Rivals[w] + " started flying to " + best.B.Name + ".");
        }
        static string Percent(float mine, float theirs) { int d = Mathf.RoundToInt((theirs / mine - 1) * 100); return d < -2 ? "They're " + -d + "% cheaper than us." : d > 2 ? "They're " + d + "% dearer than us." : "Same price as us."; }

        // ---------- Freight ----------

        static readonly (string what, string who, string icon, int least, int most, bool heavy, bool tender, float worth)[] Goods =
        {
            ("tuna on ice", "Captain Ray", "fish", 2, 9, false, false, 1.1f), ("roses", "Petals & Stem", "rose", 1, 5, false, true, 1.3f), ("letters and parcels", "Maple Post", "envelope", 1, 6, false, false, 0.9f), ("vaccines", "St. Agnes Hospital", "syringe", 1, 3, false, false, 1.7f), ("guitars and amps", "Nine Volt Records", "guitar", 2, 7, false, true, 1.2f),
            ("race cars", "Redline Dragway", "racing-car", 14, 60, true, false, 1.4f), ("two horses and their hay", "Halloran Stables", "carrot", 3, 6, true, true, 2.2f), ("a dinosaur, in crates", "the museum", "bone", 12, 40, true, true, 1.7f), ("server racks", "Copperline", "desktop-computer", 20, 120, true, false, 1.2f), ("a wind turbine blade", "Mesa Power", "high-voltage", 18, 45, true, false, 1.5f),
            ("nineteen penguins", "the aquarium", "bird", 4, 8, true, true, 2.6f), ("disaster tents and water", "Relief Now", "tent", 20, 110, true, false, 0.9f), ("a movie set", "Big Lantern Pictures", "clapper-board", 16, 70, true, true, 1.4f), ("new phones nobody's supposed to know about", "a man with no name tag", "mobile-phone", 8, 50, true, false, 1.5f),
        };
        /// The most of somebody else's boxes that fits under the floor, or behind the big door.
        public static int Room(AirSpec s) => Freight(s) ? Seats(s) : s.Stock.seats >= 160 ? 8 : s.Stock.seats >= 60 ? 4 : s.Stock.seats >= 20 ? 2 : s.Stock.seats >= 9 ? 1 : 0;

        /// Somebody rings about freight. What they ask for fits what you fly, or nearly.
        void Shippers()
        {
            for (int i = A.loads.Count - 1; i >= 0; i--) { var l = A.loads[i]; if (l.due > A.clock) continue; A.loads.RemoveAt(i); Star(-0.05f); Fame(-0.05f); Say("late" + l.id, Up(l.who), One("The " + l.what + " never got to " + AirWorld.Of(l.port).Name + ". We've found somebody else.", "I waited. I called. I've put the rest of it on a truck.")); }
            if (A.loads.Count >= 5 || A.trips < 4 || Dice > 0.42) return; int big = 0; bool door = false; foreach (var p in Planes) { big = Mathf.Max(big, Room(p.Spec)); door |= Freight(p.Spec); } if (big == 0) return; var fit = new List<int>(); for (int i = 0; i < Goods.Length; i++) if ((door || !Goods[i].heavy) && !A.loads.Exists(l => l.what == Goods[i].what)) fit.Add(i); if (fit.Count == 0) return; var g = Goods[fit[R.Next(fit.Count)]];
            AirWorld.Port to = null; for (int n = 0; n < 12 && to == null; n++) { var r = A.routes.Count > 0 && Dice < 0.75 ? A.routes[R.Next(A.routes.Count)].B : AirWorld.Ports[2 + R.Next(AirWorld.Ports.Length - 2)]; if (!r.Home && (!g.heavy || !r.Near) && (A.routes.Exists(x => x.to == r.Code) || A.rights.Contains(r.Code) || r.Rights == 0)) to = r; } if (to == null) return;
            int tons = Mathf.Clamp(R.Next(g.least, g.most + 1), 1, Mathf.Max(g.least, big * 3)); float km = AirWorld.Km(AirWorld.Of("MPL"), to); int pay = Mathf.RoundToInt(tons * (62 + 0.42f * Mathf.Pow(km, 0.78f)) * g.worth * Rnd(0.85f, 1.35f) * (g.heavy ? 3 : 18) / 50) * 50; double days = 2 + tons / (double)Mathf.Max(1, big) + Dice * 2.5;
            var load = new AirLoad { id = ++A.nextLoad, what = g.what, who = g.who, icon = g.icon, port = to.Code, tons = tons, all = tons, pay = pay, due = A.clock + Day * days, heavy = g.heavy, tender = g.tender }; bool fly = A.routes.Exists(x => x.to == to.Code); string T() => tons == 1 ? "a ton" : tons + " tons";
            Ask(new AirAsk { Key = "load" + load.id, From = Up(g.who), Icon = g.icon, Text = One("I need " + g.what + " in " + to.Name + " inside " + Days(days) + ". " + Up(T()) + ". $" + pay.ToString("N0") + ".", "Can you get " + T() + " to " + to.Name + "? It's " + g.what + ". " + Up(Days(days)) + ", $" + pay.ToString("N0") + ".") + (fly ? "" : " I know you don't fly there yet.") }
                .Or("Take it", fly ? "It goes out with your next flights there." : "You'd have to open the route.", "handshake", 0, () => { A.loads.Add(load); return One("\"I'll have it at your door in an hour.\"", "\"Good. Please don't drop it.\"", "It's on the ramp already. They were very sure of you."); })
                .Or("Ask for more", "They might hang up.", "money-bag", 0, () => { if (R.Next(100) < 48 + (int)(A.fame * 3)) { load.pay = Mathf.RoundToInt(load.pay * 1.25f / 50) * 50; A.loads.Add(load); return "\"Fine. $" + load.pay.ToString("N0") + ". You people.\""; } return One("They hung up.", "\"" + Rivals[R.Next(3)] + " will do it for less,\" and that was that."); })
                .Or("Not this one", "", "waving-hand", 0, () => null));
        }
        static string Up(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        static string Days(double d) => d < 1.5 ? "a day" : (int)Math.Round(d) + " days";

        /// She's back from there: whatever was waiting for that place went along.
        void Deliver(OwnedPlane p, AirRoute r, AirTrip t)
        {
            int room = Room(p.Spec) - (p.hid > 0 ? 1 : 0); bool door = Freight(p.Spec); for (int i = 0; i < A.loads.Count && room > 0; i++)
            {
                var l = A.loads[i]; if (l.port != r.to || l.heavy && !door) continue; int n = Mathf.Min(room, l.tons); room -= n; l.tons -= n; bool bad = l.tender && t.rate < 2.1f && Dice < 0.6; if (bad) l.pay = l.pay * 3 / 4; if (l.tons > 0) continue; A.loads.RemoveAt(i--); PayNow(l.pay); Fame(0.06f); if (!bad) Star(0.02f);
                Say("load" + l.id + "done", Up(l.who), bad ? One("It got there. Some of it's in more pieces than before. $" + l.pay.ToString("N0") + ", and not a dollar more.", "What did you DO to it? I've taken a quarter off.") : l.what switch { "nineteen penguins" => "All nineteen walked off in a line. One of them bowed. $" + l.pay.ToString("N0") + ".", "two horses and their hay" => "They slept the whole way. Better than I do. $" + l.pay.ToString("N0") + ".", "a dinosaur, in crates" => "Every bone's here. We counted twice, because last time there was an extra one. $" + l.pay.ToString("N0") + ".", _ => One("It's here, all of it. $" + l.pay.ToString("N0") + ", as agreed.", "Signed for. $" + l.pay.ToString("N0") + ". I'll call you again.") });
            }
        }

        // ---------- Passengers who matter more ----------

        static readonly string[] Special = { "vip", "team", "patient", "first" };
        static readonly string[] FirstNames = { "Wendell", "Agnes", "Big Pete", "Mrs. Kowalski", "Otis", "Bea", "Clarence", "Dolores", "Uncle Ray", "Winnie", "Lou", "Mabel" }; static readonly (string name, string who, string model)[] Sick = { ("Eli", "nine years old", "Casual_Male"), ("Marisol", "a school bus driver, forty-one", "Casual_Female"), ("Mr. Duarte", "seventy-one, and annoyed about all of it", "OldClassy_Male"), ("Hannah", "nineteen, first week of college", "Casual2_Female") };
        /// Who they are and what they look like in a seat. Team: a dozen of them.
        static (string name, string model, int look) SpecialWho(string id, int day) => id switch { "vip" => (new[] { "Somebody famous", "The governor", "The woman from that movie" }[day % 3], new[] { "Suit_Male", "Suit_Male", "Suit_Female" }[day % 3], 17 + day % 40), "team" => ("Number " + (7 + day % 80), "Casual2_Male", 12), "patient" => (Sick[day % 4].name, Sick[day % 4].model, 40 + day % 9), "first" => (FirstNames[day % FirstNames.Length], day % 2 == 0 ? "OldClassy_Male" : "OldClassy_Female", day % 60), _ => (null, null, 0) };

        /// Decided as the door closes. You find out when the crew does.
        void SomebodyMatters(OwnedPlane p, AirRoute r, AirTrip t)
        {
            if (t.who != "" || Freight(p.Spec) || A.trips < 2 || A.nextSpecial > A.clock || Dice > 0.16) return; int seats = Seats(p.Spec); if (t.paxOut < 1) return; A.nextSpecial = A.clock + Day * (0.7 + Dice * 3.4); string id = Special[R.Next(4)]; if (id == "team" && (seats < 40 || t.paxOut < 24)) id = Dice < 0.5 ? "vip" : "first"; if (id == "patient" && seats < 3) id = "first"; t.who = id; t.seen = A.day; string crew = Hand(p); if (!t.mine && Dice < 0.45) return;
            Ask((id switch
            {
                "vip" => new AirAsk { From = crew, Icon = "star", Text = One("There's a black car on the ramp and a person in it who'd rather not walk through the terminal. We're supposed to act normal.", "Seat 1A brought a bodyguard, and the bodyguard brought a dog. Everybody's pretending not to look.") }
                    .Or("Side door, no fuss", "Treat them like anybody.", "door", 0, () => { t.rate += 0.25f; return "They fell asleep before the wheels were up. Nobody asked for a photo. Nearly nobody."; }).Or("Roll out the carpet", "Champagne, flowers, the works.", "bottle-with-popping-cork", 900, () => { bool like = Dice < 0.6; t.rate += like ? 0.45f : -0.1f; Fame(like ? 0.25f : 0.05f); return like ? "They posted a picture of the wing. It has your name on it." : "\"I said quietly,\" said the bodyguard."; }).Or("Tell the papers", "They'd want to know.", "camera-with-flash", 0, () => { Fame(0.5f); t.rate -= 0.6f; return "Front page. They won't fly with you again, but plenty of other people will."; }),
                "team" => new AirAsk { From = crew, Icon = "trophy", Text = One("Twenty-two very large people just sat down in the back and one of them has a drum. They have a game tonight in " + r.B.Name + ".", "It's a whole team. Their bags are heavier than they are. They want to know if they can sing.") }
                    .Or("Let them sing", "The whole cabin will know the words.", "party-popper", 0, () => { bool good = Dice < 0.65; t.rate += good ? 0.35f : -0.3f; return good ? "By the second verse, 14C was conducting." : "Row 9 wrote a letter. By hand. During the song."; }).Or("Extra legroom", "Move people round.", "chair", 400, () => { t.rate += 0.15f; Fame(0.08f); return "Their coach shook every hand on the way out."; }).Or("Quiet, please", "People are working.", "headphone", 0, () => { t.rate += 0.05f; return "They hummed it instead. All of it."; }),
                "patient" => new AirAsk { From = crew, Icon = "stethoscope", Text = "We've got a stretcher across the last row and a nurse who hasn't blinked. " + Sick[A.day % 4].name + ", " + Sick[A.day % 4].who + ". There's a surgeon waiting in " + r.B.Name + "." }
                    .Or("Go now", "Leave the late ones behind.", "right-arrow", 0, () => { t.late = 0; t.paxOut = Mathf.Max(1, t.paxOut - 3 - R.Next(6)); t.go = Mathf.RoundToInt(t.go * 0.9f); t.rate += 0.1f; return "The doors shut four minutes early. The ones at the gate were angry until somebody told them why."; }).Or("Fly low and gentle", "Longer, but easier back there.", "red-heart", 0, () => { t.go = Mathf.RoundToInt(t.go * 1.1f); t.rate += 0.3f; return "The nurse blinked somewhere over the mountains."; }).Or("Like any other flight", "The crew knows what to do.", "airplane", 0, () => null),
                _ => new AirAsk { From = crew, Icon = "hugging-face", Text = One(SpecialWho(id, A.day).name + " has never been on a plane. Has read the safety card four times and found a spelling mistake.", SpecialWho(id, A.day).name + " would like to know which of the engines is the good one. First time up.") }
                    .Or("Window seat, up front", "So they can see it's real.", "eyes", 0, () => { bool good = Dice < 0.7; t.rate += good ? 0.3f : -0.15f; return good ? "Talked about the clouds the whole way. To everyone." : "Eyes shut from gate to gate."; }).Or("Let the captain say hello", "Two minutes, door open.", "airplane", 0, () => { t.rate += 0.3f; t.left += 2; return "\"So you just... hold it like that?\" \"Just like that.\" They sat down very straight after that."; }).Or("A drink on the house", "It's worked before.", "wine-glass", 12, () => { t.rate += 0.1f; return "Two of them, in the end. Then a nap."; }),
            }).Keyed("who" + id + A.day));
        }

        /// How it ended, once they're there.
        void HowItWent(OwnedPlane p, AirRoute r, AirTrip t)
        {
            string crew = Hand(p); var w = SpecialWho(t.who, t.seen); switch (t.who)
            {
                case "vip": if (t.rate >= 3.4f) { Fame(0.3f); PayNow(R.Next(4, 30) * 500); Say("vip" + A.day, crew, One("1A left a tip in an envelope and a note: \"Nobody asked me anything. Thank you.\"", "1A wants the same crew next time. And there's a next time.")); } else if (t.rate < 2.5f) { Fame(-0.1f); Star(-0.06f); Say("vip" + A.day, crew, "1A went out without a word. The bodyguard shook his head at us. So did the dog."); } break;
                case "team": { bool won = Dice < 0.35 + t.rate * 0.09; if (won) Fame(0.35f); Say("team" + A.day, "Hank", won ? One("They won. The coach said on TV it was the good night's sleep on the plane. OUR plane.", "They won by one, and they held up your boarding passes for the cameras.") : t.late > 20 || t.rate < 2.4f ? "They lost, and the coach is telling everybody they landed with ten minutes to spare. We heard about it. A lot." : One("They lost. They sang all the way home anyway.", "They lost badly. The drum stayed quiet the whole way back.")); break; }
                case "patient": { bool good = Dice < 0.62 + (t.late < 5 ? 0.22 : -0.1) + (t.rate > 3.4f ? 0.12 : 0); if (good) { Star(0.1f); Fame(0.3f); } foreach (var c in A.crew) if (c.plane == p.tail) c.mood = Mathf.Clamp(c.mood + (good ? 12 : -8), 0, 100); Say("eli" + A.day, crew, good ? One("The surgeon called us. Us! " + w.name + "'s awake, and asking what kind of plane it was.", w.name + " is going to be fine. The nurse sat down in the empty cabin and cried for ten minutes, and then she thanked the plane.") : w.name + " got there, and they're doing what they can. Nobody in the crew has said much since."); break; }
                case "first": if (t.rate >= 3) { Star(0.03f); Say("first" + A.day, w.name, One("I've booked again. I don't even have anywhere to go.", "I sat by the window. It just stays UP there. My whole life I've been driving.", "I told everyone at church about your airline. There are two hundred of us.")); } else Say("first" + A.day, w.name, One("I'll be taking the train home. Thank you.", "Is it always like that? Don't answer. I don't want to know.")); break;
            }
        }

        // ---------- The night side ----------

        /// What it goes out as. Dog: how well it hides a smell. Look: how little anybody wants to open it.
        public static readonly (string name, string say, string icon, float dog, float look)[] Covers =
        {
            ("Frozen fish", "No dog alive likes the smell. It has to stay cold, so nobody opens it for long.", "fish", 0.85f, 0.45f), ("Coffee beans", "The old trick. The dogs hate it. The people know it.", "hot-beverage", 0.9f, 0.2f), ("Car parts", "Heavy, greasy, and there's always one box more than the paper says.", "gear", 0.35f, 0.7f), ("Flowers", "They wilt if they wait, so they get waved through.", "tulip", 0.55f, 0.6f), ("A coffin", "Nobody wants to be the one who asks.", "candle", 0.4f, 0.9f), ("Teddy bears", "Eight hundred of them. One is heavier.", "teddy-bear", 0.3f, 0.65f),
        };
        /// Somebody in an office with a wall of photographs. Eye: how sure she is, out of a hundred.
        public const string Agent = "Agent Calder";
        public static int HidRoom(AirSpec s) => Freight(s) ? 160 + Seats(s) * 8 : s.Stock.seats >= 60 ? 160 : s.Stock.seats >= 9 ? 60 : 24;
        /// Far away it's worth more, and closer to a big city more again.
        public static float HidWorth(AirWorld.Port p, float km) => Mathf.Clamp(0.92f + km / 9000f + p.Size * 0.12f, 0.9f, 1.85f);

        /// The odds somebody opens a box, for the dial. Nobody ever knows them this well, but you get a feeling.
        public float HidRisk(OwnedPlane p, int cover, int qty, AirRoute r)
        {
            var s = p.Spec; var c = Covers[cover]; int again = 0; foreach (int u in A.hidLately) if (u == cover) again++; bool real = A.loads.Exists(l => l.port == r.to) || Freight(s); float dog = 0.10f * (1 - c.dog) + 0.03f, eyes = 0.09f * (1 - c.look) + 0.02f, much = 0.13f * Mathf.Clamp01(qty / (float)HidRoom(s)); return Mathf.Clamp(dog + eyes + much + again * 0.075f + A.eye * 0.0032f + (real ? -0.03f : 0.05f) + (r.B.Size > 0.8f ? 0.03f : 0), 0.03f, 0.8f);
        }
        public Action<OwnedPlane, int> Night = (p, n) => { };        // it's sold: this much cash, the kind you can't bank
        public Action<OwnedPlane, bool> Busted = (p, all) => { };     // they found it; all: they came for everything

        /// The far end of a flight with something in the hold that isn't on the paper.
        void Customs(OwnedPlane p, AirRoute r, AirTrip t)
        {
            if (p.hid <= 0 || p.hidSold || p.hidHeld) return; int cover = Mathf.Clamp(p.hidCover, 0, Covers.Length - 1); var c = Covers[cover]; float risk = HidRisk(p, cover, p.hid, r); A.hidLately.Add(cover); while (A.hidLately.Count > 5) A.hidLately.RemoveAt(0); string name = c.name.ToLowerInvariant().Replace("a coffin", "coffin");
            if (Dice >= risk) { HidThrough(p, r); if (Dice < 0.3) Say("hid" + p.tail + A.day, "Hank", One("The " + name + " went through at " + r.B.Name + ". The man with the stamp was watching football.", r.B.Name + ": they opened one box, the wrong one, and said sorry.", "It's through at " + r.B.Name + ". The dog wagged at everybody else's boxes.", "Done. They were short two people at " + r.B.Name + " and long on coffee breaks.", "Your " + name + " went by so fast I had to sign for it running.", "It's off our hands. Nobody at " + r.B.Name + " wanted to stand next to it.")); return; }
            p.hidHeld = true; bool dog = Dice < 0.55 + (0.5 - c.dog) * 0.6; int pay = Mathf.Max(2000, Mathf.RoundToInt(p.hidPay * 0.22f / 500) * 500);
            Ask(new AirAsk { Key = "customs" + p.tail + A.day + A.trips, From = r.B.Name + (r.Km < 4200 && r.B.Code != "CUN" ? " cargo inspection" : " customs"), Icon = dog ? "dog-face" : "passport-control", Text = dog ? One("One of our dogs has sat down in front of your " + name + ". She doesn't usually sit down.", "The dog's on her third lap round your " + name + ". Is there something you'd like to tell us?") : One("Your paper says " + name + ". It says forty boxes. I have forty-one.", "Just a routine look. Unless there's a reason it shouldn't be?"), Lapse = () => Seize(p, r, false) }
                .Or("Talk your way out", c.look > 0.6f ? "It helps that nobody wants to open it." : "You'll need a good story.", "speech-balloon", 0, () => { if (Dice < 0.34 + c.look * 0.3 + (dog ? c.dog * 0.2 : 0.1) - A.eye * 0.003) { A.eye = Mathf.Min(100, A.eye + 6); HidThrough(p, r); return dog ? "\"Her handler had ham for lunch,\" you said. He had. Off it went." : "You talked about your grandmother for eleven minutes. They stamped it to make you stop."; } Seize(p, r, true); return "They'd heard that one."; })
                .Or("Make it go away", "An envelope, and a long look at the ceiling.", "money-with-wings", pay, () => { if (Dice < 0.78) { A.eye = Mathf.Min(100, A.eye + 9); HidThrough(p, r); return "The dog was called away. So was everybody else."; } Seize(p, r, true); return "He took the envelope. Then he took out a badge."; })
                .Or("Never seen it before", "Leave it standing there and lose the lot.", "waving-hand", 0, () => { Seize(p, r, false); return "\"Somebody must have mixed up the pallets.\" They wrote that down, word for word."; }));
        }
        void HidThrough(OwnedPlane p, AirRoute r) { int cash = Mathf.RoundToInt(p.hidPay * HidWorth(r.B, r.Km)); A.eye = Mathf.Min(100, A.eye + 2.2f + 5 * Mathf.Clamp01(p.hid / (float)HidRoom(p.Spec))); A.nights++; p.hidHeld = false; p.hidSold = true; Night(p, cash); Clear(p); }
        /// Nobody ever answered them (or the game was closed): they kept it.
        public void Forgotten(OwnedPlane p) { if (p.hidHeld) { Clear(p); A.eye = Mathf.Min(100, A.eye + 13); News("Something of ours got left behind at customs."); } }
        static void Clear(OwnedPlane p) { p.hid = 0; p.hidPay = 0; p.hidHeld = p.hidSold = false; }
        void Seize(OwnedPlane p, AirRoute r, bool hard) { if (p.hid <= 0) return; Clear(p); A.eye = Mathf.Min(100, A.eye + (hard ? 26 : 13)); if (hard) { Star(-0.05f); Busted(p, false); } News("Something of ours got left behind at " + r.B.Name + " customs."); }

        /// The agent's own days. She gets bored if you give her nothing, and she never says what she's going to do.
        void Watching()
        {
            float was = A.eye; A.eye = Mathf.Max(0, A.eye - (A.eye > 60 ? 3.5f : 5)); if (A.eye < 12 || A.agent > A.clock) return; double wait = Day * (1.2 + Dice * 3); if (A.eye >= 88 && Dice < 0.6)
            {
                A.agent = A.clock + Day * 6; OwnedPlane with = Planes.Find(p => p.hid > 0); foreach (var p in Planes) if (p.hid > 0) Clear(p); A.eye = with != null ? 48 : 30; if (with == null) { Fame(0.1f); Say("raid" + A.day, Agent, "I took your hangar apart today, down to the light switches. Nothing. I don't like being wrong. We'll see each other again."); return; }
                Busted(with, true); Star(-0.2f); int took = A.purse / 4; A.purse -= took; Say("raid" + A.day, Agent, "You know why I'm here. The " + with.Spec.Name + " stays with us for a few days. So does what was in her."); return;
            }
            if (Dice > 0.3 + A.eye * 0.004) return; A.agent = A.clock + wait; if (A.eye < 32) { Say("agent" + A.day, "Hank", One("There's been a gray sedan at the fence three mornings running. Whoever's in it eats a lot of sunflower seeds.", "A woman bought a coffee at the gate and photographed our tail numbers. All of them.", "Somebody called and asked what we fly at night. I said planes.")); return; }
            if (A.eye < 60) { Ask(new AirAsk { Key = "agent" + A.day, From = Agent, Icon = "detective", Text = One("My name's Calder. I look at patterns. You have one plane that comes home lighter than it should.", "It's Calder. I like your airline. I've been flying on it. Six times. You have very interesting freight.") }
                .Or("Offer her the grand tour", "Hangars, holds, everything. Hope they're clean.", "handshake", 0, () => { bool dirty = Planes.Exists(p => p.hid > 0); if (dirty && Dice < 0.5) { var p = Planes.Find(x => x.hid > 0); Clear(p); A.eye = Mathf.Min(100, A.eye + 30); Busted(p, false); return "She stopped at one crate and knocked on it. Twice."; } A.eye = Mathf.Max(0, A.eye - 22); return "She looked in everything and thanked you for your time. She seemed a little sad about it."; })
                .Or("Give her a name", "A rival's. She'll go and look.", "right-arrow", 0, () => { if (Dice < 0.5) { A.eye = Mathf.Max(0, A.eye - 28); if (A.foes.Count > 0) A.foes[R.Next(A.foes.Count)].grit -= 0.6f; return "By Friday there were four gray sedans outside " + Rivals[R.Next(3)] + "."; } A.eye += 8; return "\"That's what the last one said about you,\" she told you."; })
                .Or("Call your lawyer", "She'll know what that means.", "briefcase", 5000, () => { A.eye = Mathf.Max(0, A.eye - 9); return "\"Of course,\" said Calder, and wrote something down."; })); return; }
            Say("agent" + A.day, Agent, One("I've asked for a warrant. I thought you'd like to hear it from me.", "I had your freight weighed on the way in. And on the way out. Funny thing, scales.", "My boss says to drop it. I've told my boss about you."));
        }
    }
}
