using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// What stands where in your terminal, and what's owed to you.
    [Serializable] public class AirTerm
    {
        public int[] rooms = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 }, gates = { 0, 1, 1, 0, 1, 1, 0 }, lanes = { 1, 1, 0 }, halls = { 0, 0 };
        public float mood = 0.5f; public int due, best, moved; public double next; public bool dress = true;      // dress: new planes come in your colors
    }

    /// The airport as a machine for people: they check in, stand in line, walk down the pier past everything you put there, and get
    /// on a plane. Where things stand decides who walks past them. No scene code in here, so a year of it can be run alone.
    public partial class Airline
    {
        [Flags] public enum Need2 { None = 0, Coffee = 1, Food = 2, Toilet = 4, Shop = 8, Drink = 16, Charge = 32, Kids = 64, Quiet = 128, Lounge = 256, Spa = 512, Play = 1024 }
        /// How many of a hundred people want it on the way to their plane.
        static readonly (Need2 n, float want, float pain, string missing)[] Wants =
        {
            (Need2.Coffee, 0.36f, 0.10f, "coffee"), (Need2.Food, 0.34f, 0.16f, "anything to eat"), (Need2.Toilet, 0.46f, 0.42f, "a restroom"), (Need2.Shop, 0.22f, 0.02f, "a shop"), (Need2.Drink, 0.12f, 0.02f, "a bar"), (Need2.Charge, 0.18f, 0.06f, "a socket"), (Need2.Kids, 0.08f, 0.06f, "somewhere for the kids"), (Need2.Quiet, 0.09f, 0.04f, "somewhere quiet"), (Need2.Lounge, 0.05f, 0, "a lounge"), (Need2.Spa, 0.02f, 0, "a spa"), (Need2.Play, 0.06f, 0, "games"),
        };

        public class RoomKind { public string Name, Short, Icon, Hex, Say; public Need2 Is; public int Hour, Spend, Keep, Cost; public float Joy; }
        static RoomKind Kind(string name, string shorty, string icon, string hex, Need2 n, int hour, int spend, int keep, int cost, float joy, string say) => new RoomKind { Name = name, Short = shorty, Icon = icon, Hex = hex, Is = n, Hour = hour, Spend = spend, Keep = keep, Cost = cost, Joy = joy, Say = say };
        public const int Empty = 17;
        public static readonly RoomKind[] Rooms =
        {
            Kind("Runway Coffee", "Coffee", "hot-beverage", "#3E2A20", Need2.Coffee, 70, 8, 0, 9000, 0, "A latte before anything else."), Kind("Cloud Nine Books", "Books", "books", "#2A4A52", Need2.Shop, 34, 16, 0, 8000, 0.01f, "Something to read, something to forget on the seat."), Kind("Little Wings Toys", "Toys", "teddy-bear", "#8E5CC4", Need2.Shop | Need2.Kids, 26, 29, 0, 8000, 0.01f, "\"I promised I'd bring something back.\""), Kind("Noodle Hangar", "Noodles", "steaming-bowl", "#A8322A", Need2.Food, 58, 16, 0, 12000, 0, "Slow, loud, very good."),
            Kind("Restrooms", "Restrooms", "restroom", "#2D5F8A", Need2.Toilet, 150, 0, 420, 7000, 0, "Earns nothing. Try being without."), Kind("Shades", "Shades", "sunglasses", "#1E2430", Need2.Shop, 16, 62, 0, 14000, 0, "Few buy. The ones who do, pay."), Kind("Kids' Field", "Kids", "slide", "#1F9E8A", Need2.Kids, 60, 0, 260, 9000, 0.03f, "A foam airfield. Loud."), Kind("Charge Up", "Sockets", "high-voltage", "#E8742A", Need2.Charge, 90, 0, 120, 5000, 0.01f, "Chairs, tables, sockets that work."),
            Kind("The Holding Pattern", "Bar", "beer-mug", "#4A2E1E", Need2.Drink | Need2.Food, 40, 24, 0, 13000, 0, "It's always five o'clock at some gate."), Kind("Pinecrest Outfitters", "Outdoors", "hiking-boot", "#3F5E3A", Need2.Shop, 22, 48, 0, 11000, 0, "For people who forgot it snows there."), Kind("Before the Jets", "Museum", "camera", "#12315E", Need2.None, 40, 0, 140, 9000, 0.045f, "This was all grass once."), Kind("Quiet Room", "Quiet", "sleeping-face", "#4B5B6B", Need2.Quiet, 30, 0, 160, 7000, 0.03f, "Deep chairs, a fish tank, no announcements."),
            Kind("Slice of Sky", "Pizza", "pizza", "#C8452F", Need2.Food, 105, 11, 0, 12000, 0, "Fast. The line moves."), Kind("Golden Hour", "Lounge", "crown", "#6B4E1E", Need2.Lounge | Need2.Quiet, 26, 40, 300, 26000, 0.02f, "Leather, low light, a card at the door."), Kind("Sky Spa", "Spa", "lotus-position", "#3F7F7A", Need2.Spa | Need2.Quiet, 9, 75, 0, 18000, 0.01f, "Twenty minutes on your shoulders."), Kind("Petals & Stem", "Flowers", "tulip", "#4F8F5A", Need2.Shop, 24, 26, 0, 6000, 0.015f, "For whoever's at the other end."),
            Kind("Free Play", "Arcade", "joystick", "#3A2A6B", Need2.Play | Need2.Kids, 55, 9, 0, 13000, 0.015f, "Twelve cabinets and a claw machine that hates you."), Kind("Space for lease", "Empty", "locked", "#5B6470", Need2.None, 0, 0, 0, 0, -0.02f, "Brown paper on the windows."),
        };
        /// What a gate can be: yours, open to whoever needs one, a rival's, or no gate at all but the best view in the house.
        public static readonly (string name, string say, string icon, int rent, int people)[] GateKinds =
        {
            ("Yours", "For your own planes that leave from Eastgate.", "airplane-departure", 0, 0), ("Anybody's", "Whoever needs a gate today pays for it.", "handshake", 2600, 620), ("Skyline's", "They pay well, and they learn your airport.", "airplane", 5200, 820), ("Nordvind's", "They pay very well. They notice dust.", "airplane", 6400, 700), ("Maple Air's", "They pay late. They bring a lot of people.", "airplane", 3900, 980), ("The view", "No planes. Big glass, soft seats, people calm down.", "eyes", 0, 0),
        };
        public static readonly (string name, string say, string icon, int hour, int keep)[] LaneKinds = { ("Closed", "A rope across it.", "locked", 0, 0), ("Open", "Shoes off, laptops out.", "check-mark-button", 150, 700), ("Fast lane", "Twenty-five dollars and you keep your shoes on.", "money-with-wings", 90, 850) };
        public static readonly (string name, string say, string icon, float joy, int cost)[] HallKinds = { ("Self check-in", "Six kiosks. The line gets short.", "mobile-phone", 0, 8000), ("Coffee cart", "Somebody hands them a cup while they wait.", "hot-beverage", 0.03f, 5000), ("Somewhere to sit", "Benches under a tree.", "chair", 0.045f, 4000), ("Photo wall", "Your colors, two wings and a place to stand between them.", "camera", 0.025f, 6000) };

        /// Two next to each other: what it does to their takings, and to how people feel.
        public static (float money, float joy, string say) Pair(int a, int b)
        {
            if (a > b) { int t = a; a = b; b = t; } return (a, b) switch
            {
                (0, 1) => (1.22f, 0.01f, "Coffee next to books. People stay for a chapter."), (2, 6) => (1.35f, 0, "Toys next to the kids' field. The parents never had a chance."), (12, 16) => (1.25f, 0, "Pizza next to the arcade. Greasy joysticks, happy tills."), (2, 16) => (1.2f, 0, "Toys next to the arcade sell each other."), (13, 14) => (1.25f, 0.01f, "The lounge sends people to the spa, and back."), (5, 9) => (1.15f, 0, "Shades next to the outdoors shop. One trip, two bags."),
                (6, 11) => (1, -0.07f, "The quiet room is next to the kids' field. It isn't one."), (11, 16) => (1, -0.07f, "You can hear the arcade in the quiet room."), (8, 11) => (1, -0.04f, "The bar sings through the quiet room's wall."), (6, 8) => (0.95f, -0.03f, "The bar's next to the kids. Nobody's happy about it."), (13, 16) => (0.8f, -0.03f, "You can hear the claw machine in the lounge."), (6, 14) => (0.75f, -0.02f, "Massages with screaming. The spa's asking for a discount."),
                (3, 4) or (4, 12) => (0.82f, -0.02f, "The food's right beside the restrooms. People notice."), (4, 13) => (0.88f, 0, "The lounge's door is right by the restrooms."), _ => (1, 0, null),
            };
        }

        /// One day at the airport, worked out from where everything stands.
        public class TermDay { public float[] Visits = new float[12], Line = new float[12], Money = new float[12], Pass = new float[12]; public int[] When = new int[12]; public float Hall, HallWait, Guard, GuardWait, Mood, Late; /// Hour by hour: who stands in line at each room, at security and at check-in, and how many walk through.
            public float[,] Queue = new float[24, 12]; public float[] GuardH = new float[24], HallH = new float[24], Walk = new float[24]; public int HallAt, GuardAt, People, Rent, GateRent, Keep, Fast; public readonly List<(string say, bool good, int room)> Notes = new List<(string, bool, int)>(); }

        const float RoomAt = 11, RoomStep = 24, GateAt = 28, GateStep = 40;
        /// Whether somebody on the way to a gate walks past a room.
        public static bool Passes(int room, int gate) => RoomAt + room * RoomStep < GateAt + gate * GateStep + 40;

        public TermDay Terminal()
        {
            var t = A.term; var d = new TermDay(); var perGate = new float[7]; int ours = 0, mine = 0; foreach (int g in t.gates) if (g == 0) mine++; float own = 0; foreach (var p in Planes) if (p.slots != null && !Freight(p.Spec)) foreach (var s in p.slots) { var r = Route(s.route); if (r == null || r.from != "EAS") continue; ours++; own += Fill(p.Spec, r, s.at, Mathf.Max(1, Daily(r.id))); }
            for (int g = 0; g < 7; g++) { int k = t.gates[g]; if (k == 0) perGate[g] = own / Mathf.Max(1, mine); else { perGate[g] = GateKinds[k].people * (0.8f + 0.1f * A.stars); d.GateRent += GateKinds[k].rent; } } float people = 0; foreach (float n in perGate) people += n; d.People = Mathf.RoundToInt(people);
            float norm = 0; for (int h = 5; h < 23; h++) norm += Hour(h * 60); int kiosks = 0; float joy = 0; foreach (int h in t.halls) { if (h == 0) kiosks++; joy += HallKinds[h].joy; } float hallHour = 210 + kiosks * 150, guardHour = 0; int fast = 0, open = 0; foreach (int l in t.lanes) { d.Keep += LaneKinds[l].keep; if (l == 1) { guardHour += LaneKinds[1].hour; open++; } if (l == 2) fast++; }
            float hall = 0, guard = 0, quick = 0; var line = new float[12]; float unmet = 0, waited = 0; var gone = new float[Wants.Length]; var worst = new int[Wants.Length]; for (int i = 0; i < worst.Length; i++) worst[i] = 99;
            for (int h = 5; h < 23; h++)
            {
                float share = Hour(h * 60) / norm, come = people * share; hall += come; float into = Mathf.Min(hall, hallHour); hall -= into; if (hall > d.Hall) { d.Hall = hall; d.HallAt = h; d.HallWait = hall / hallHour * 60; }
                float pay = fast > 0 ? into * (open == 0 ? 1 : Mathf.Clamp(0.07f + guard / 900f, 0.07f, 0.3f)) : 0; quick += pay; float went = Mathf.Min(quick, fast * LaneKinds[2].hour); quick -= went; d.Fast += Mathf.RoundToInt(went * 25); guard += into - pay; if (quick > 60) { guard += quick - 60; quick = 60; } float through = Mathf.Min(guard, guardHour); guard -= through; float all = guard + (open == 0 ? quick : 0); if (all > d.Guard) { d.Guard = all; d.GuardAt = h; d.GuardWait = guardHour > 0 ? all / guardHour * 60 : 90; }
                float past = through + went; d.GuardH[h] = guard + (open == 0 ? quick : 0); d.HallH[h] = hall; d.Walk[h] = past; if (past < 1) continue; float wait = guardHour > 0 ? guard / guardHour * 60 : 90, calm = Mathf.Clamp(1.05f - wait / 50, 0.3f, 1); waited += wait * past; if (wait > 40) d.Late += past * 0.2f;
                for (int i = 0; i < 12; i++) line[i] *= 0.35f; var ask = new float[12]; float Pull(int r, Need2 n) => (Rooms[t.rooms[r]].Is & n) == 0 ? 0 : (1 + r * 0.05f) * (n != Need2.Toilet && Array.IndexOf(t.rooms, t.rooms[r]) < r ? 0.35f : 1); for (int g = 0; g < 7; g++)
                {
                    float here = people > 0 ? past * perGate[g] / people : 0; if (here <= 0) continue; for (int r = 0; r < 12; r++) if (Passes(r, g)) d.Pass[r] += here;
                    for (int w = 0; w < Wants.Length; w++) { float sum = 0; for (int r = 0; r < 12; r++) if (Passes(r, g)) sum += Pull(r, Wants[w].n); float want = here * Wants[w].want; if (sum <= 0) { gone[w] += want; unmet += want * Wants[w].pain; worst[w] = Mathf.Min(worst[w], g); continue; } if (Wants[w].n != Need2.Toilet) want *= calm; for (int r = 0; r < 12; r++) if (Passes(r, g)) ask[r] += want * Pull(r, Wants[w].n) / sum; }
                }
                for (int r = 0; r < 12; r++) { var k = Rooms[t.rooms[r]]; if (k.Hour <= 0) continue; float n = ask[r] + line[r], in1 = Mathf.Min(n, k.Hour); line[r] = Mathf.Min(n - in1, k.Hour * 0.6f); float lost = n - in1 - line[r]; unmet += lost * (k.Is == Need2.Toilet ? 0.35f : 0.05f); d.Visits[r] += in1; d.Money[r] += in1 * k.Spend; d.Queue[h, r] = line[r]; if (line[r] > d.Line[r]) { d.Line[r] = line[r]; d.When[r] = h; } }
            }
            for (int r = 0; r < 12; r++) { var k = Rooms[t.rooms[r]]; if (k.Is == Need2.None) d.Visits[r] = Mathf.Min(k.Hour * 9, d.Pass[r] * 0.05f); joy += (k.Joy > 0 && Array.IndexOf(t.rooms, t.rooms[r]) < r ? 0 : k.Joy) * (k.Is == Need2.None && k.Joy > 0 ? 1 : Mathf.Clamp01(d.Pass[r] / Mathf.Max(1, people) + 0.3f)); d.Keep += k.Keep; for (int o = r - 1; o <= r + 1; o += 2) { if (o < 0 || o > 11) continue; var pair = Pair(t.rooms[r], t.rooms[o]); d.Money[r] *= pair.money; if (o > r && pair.say != null) { joy += pair.joy; d.Notes.Add((pair.say, pair.money > 1 && pair.joy >= 0, r)); } } }
            int views = 0; foreach (int g in t.gates) if (g == 5) views++; joy += Mathf.Min(views, 2) * 0.035f; float busy = Mathf.Max(1, people); float over = Mathf.Max(0, ours - mine * 7); if (over > 0) d.Notes.Add((over + " of your flights a day wait for a gate. Take one back.", false, -1)); joy -= Mathf.Min(0.12f, over * 0.015f);
            d.Mood = Mathf.Clamp01(0.6f + joy - unmet / busy * 0.9f - Mathf.Clamp(waited / busy / 60, 0, 0.35f) - Mathf.Clamp(d.HallWait / 200, 0, 0.12f));
            int told = 0; foreach (int w in new[] { 0, 5, 1, 2 }) if (gone[w] > busy * Wants[w].want * 0.15f && told++ < 2) d.Notes.Insert(0, ("Nobody going to gate" + (worst[w] == 0 ? " 1" : "s 1 to " + (LastWithout(t, Wants[w].n) + 1)) + " walks past " + Wants[w].missing + ".", false, -1)); int slow = 0; for (int r = 1; r < 12; r++) if (d.Line[r] > d.Line[slow]) slow = r; if (d.Line[slow] > 12) d.Notes.Insert(0, ("The line at " + Rooms[t.rooms[slow]].Name + " is " + Mathf.RoundToInt(d.Line[slow]) + " long at " + Clock(d.When[slow]) + ".", false, slow));
            if (open + fast == 0) d.Notes.Insert(0, ("Security's shut. Nobody's going anywhere.", false, -2)); else if (d.Guard > 25) d.Notes.Insert(0, ("At " + Clock(d.GuardAt) + " there are " + Mathf.RoundToInt(d.Guard / 10) * 10 + " people waiting at security.", false, -2)); if (d.Hall > 30) d.Notes.Insert(0, ("Check-in backs up to the doors at " + Clock(d.HallAt) + ".", false, -3));
            float take = 0; foreach (float m in d.Money) take += m; d.Rent = Mathf.RoundToInt(take * 0.26f) + d.GateRent + d.Fast - d.Keep; return d;
        }
        static int LastWithout(AirTerm t, Need2 n) { for (int g = 6; g >= 0; g--) { bool has = false; for (int r = 0; r < 12; r++) has |= Passes(r, g) && (Rooms[t.rooms[r]].Is & n) != 0; if (!has) return g; } return 0; }
        static string Clock(int h) => (h % 12 == 0 ? 12 : h % 12) + (h < 12 ? " AM" : " PM");

        /// How your terminal feels makes people choose you, a little, when they leave from there.
        float Hall2(AirRoute r) => r.from == "EAS" && Stage() >= 3 ? 0.88f + 0.24f * A.term.mood : 1;

        void TermNight()
        {
            if (Stage() < 3) return; var t = A.term; var d = Terminal(); int rent = Mathf.RoundToInt(d.Rent * Rnd(0.88f, 1.12f)); t.due = Mathf.Clamp(t.due + rent, 0, Mathf.Max(rent, 0) * 6 + 200000); t.best = Mathf.Max(t.best, rent); t.mood = Mathf.Lerp(t.mood, d.Mood, 0.4f); if (Planes.Count > 0) Star((t.mood - 0.5f) * 0.03f); if (d.Late > 40 && Dice < 0.3) Say("termlate" + A.day, "Hank", Mathf.RoundToInt(d.Late / 10) * 10 + " people missed their flight yesterday, standing in line with their shoes in their hands.");
            if (A.clock < t.next) return; t.next = A.clock + Day * Rnd(1.6f, 6); if (Dice < 0.75) TenantAsks(d);
        }

        /// People who rent from you want things, at no particular time.
        void TenantAsks(TermDay d)
        {
            var t = A.term; int at = R.Next(12), kind = t.rooms[at]; var k = Rooms[kind]; string key = "term" + A.day; switch (R.Next(8))
            {
                case 0: if (k.Spend == 0) return; int off = Mathf.RoundToInt(d.Money[at] * 0.26f * 5 / 100) * 100; Ask(new AirAsk { Key = key, From = k.Name, Icon = k.Icon, Text = One("Slow week. Could we skip the rent until things pick up?", "The oven died. The new one costs more than my car. Can the rent wait?", "I'm short this month. I hate asking. I'm asking.") }.Or("Skip it", "Five days, on you.", "handshake", 0, () => { t.due = Mathf.Max(0, t.due - off); t.mood = Mathf.Min(1, t.mood + 0.05f); return One("\"I won't forget this.\"", "\"You just made my whole family like airports.\""); }).Or("Rent's rent", "It's in the lease.", "money-bag", 0, () => { if (Dice < 0.25) { t.rooms[at] = Empty; return "There's brown paper on the windows by morning. They're gone."; } return "\"Okay. Okay. I'll find it somewhere.\""; })); break;
                case 1: Ask(new AirAsk { Key = key, From = "A chef you've seen on TV", Icon = "man-cook", Text = "I want a place in your airport for one week. No sign, no menu. People will walk past it and then tell everybody they didn't." }.Or("Clear a space", "One of your shops shuts for a week.", "handshake", 0, () => { Star(0.06f); Fame(0.3f); t.due += 14000; return "It was full by nine in the morning. A senator missed a flight over a sandwich."; }).Or("No thanks", "We have noodles.", "cross-mark", 0, () => "\"Your loss. And your soup.\"")); break;
                case 2: if (!Array.Exists(t.rooms, x => x == 4)) return; Ask(new AirAsk { Key = key, From = "Hank", Icon = "wrench", Text = One("A pipe let go in the restrooms. There's a small river going to gate 3.", "The ceiling over the restrooms is raining. Outside it's sunny.") }.Or("Get it fixed tonight", "Whatever it costs.", "money-bag", 6500, () => "Dry by five. The plumber wants to marry the pump.").Or("Put out a bucket", "And a yellow sign.", "warning", 0, () => { t.mood = Mathf.Max(0, t.mood - 0.12f); return "Somebody made a video of a suitcase floating by. Four million people have seen it."; }).Or("Fix it yourself", "You own a wrench.", "wrench", 0, () => { if (Dice < 0.55) { Fame(0.15f); return "You, on your back, under a sink, in a suit. Somebody took a picture. People love it."; } t.mood = Mathf.Max(0, t.mood - 0.08f); return "It was the wrong valve. It was the main valve."; })); break;
                case 3: Ask(new AirAsk { Key = key, From = "A piano student", Icon = "musical-notes", Text = "Would it be okay if I played at the end of the pier on Fridays? I'm good. I'm pretty good. I'm getting good." }.Or("Play", "Friday it is.", "check-mark-button", 0, () => { t.mood = Mathf.Min(1, t.mood + 0.08f); return One("Forty people stopped walking. One of them was crying, and said it was allergies.", "They only know three songs. By now, so does everybody else."); }).Or("Not here", "It's an airport.", "cross-mark", 0, () => "\"Sure. No, sure. Sorry.\"")); break;
                case 4: if (k.Spend == 0) return; Ask(new AirAsk { Key = key, From = k.Name, Icon = k.Icon, Text = "We'd like to do your whole front window. Lights, a moving thing, the works. We'll pay for it if we get our name on the floor by the escalators." }.Or("Do it", "It'll be bright.", "light-bulb", 0, () => { t.due += 5200; if (Dice < 0.4) { t.mood = Mathf.Max(0, t.mood - 0.04f); return "It moves. It also hums. You can hear it in the tower."; } return "It's beautiful. People take pictures of the floor."; }).Or("Keep it plain", "Floors are for feet.", "cross-mark", 0, () => "\"You have no idea what you just missed.\"")); break;
                case 5: Ask(new AirAsk { Key = key, From = "Airport security", Icon = "police-officer", Text = One("There's a bag on its own by gate 4. Big one. Nobody's.", "Somebody left a suitcase under the clock. It's ticking. It might be the clock.") }.Or("Clear the pier", "Everybody out. By the book.", "warning", 0, () => { t.due = Mathf.Max(0, t.due - 3000); Star(0.01f); return One("It was cheese. Eleven kilos of cheese. A very sad man came to get it.", "An alarm clock, two hundred postcards and a wig."); }).Or("Ask around first", "Somebody's in the restroom.", "megaphone", 0, () => { if (Dice < 0.7) return "\"That's mine!\" shouts a man with half a shave."; Star(-0.05f); return "It got into the papers that nobody did anything. It was only laundry, but still."; })); break;
                case 6: Ask(new AirAsk { Key = key, From = One("The Maple Marathon", "The school board", "The film festival"), Icon = "trophy", Text = "Could we have a stand in your terminal for a few days? We'd bring people. We'd also bring balloons." }.Or("Of course", "Balloons and all.", "party-popper", 0, () => { t.mood = Mathf.Min(1, t.mood + 0.04f); Fame(0.1f); return "There's a balloon stuck to the ceiling. It has outlived the event."; }).Or("Charge them", "It's a business.", "money-bag", 0, () => { t.due += 4000; return "They paid. The balloons were smaller."; })); break;
                default: int free = Array.IndexOf(t.rooms, Empty); if (free < 0) return; int want; do want = R.Next(Empty); while (Rooms[want].Spend == 0); Ask(new AirAsk { Key = key, From = Rooms[want].Name, Icon = Rooms[want].Icon, Text = "You've got an empty space behind brown paper. We'd take it. We'd even pay for the paint." }.Or("It's yours", "They move in tonight.", "handshake", 0, () => { if (t.rooms[free] == Empty) t.rooms[free] = want; return "\"We open at five. Bring your appetite. Or your credit card.\""; }).Or("Not this one", "Something else is going there.", "cross-mark", 0, () => "\"Call us if it doesn't.\"")); break;
            }
        }
    }
}
