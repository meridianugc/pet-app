using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Somebody takes the seat across from you, and it's never the same somebody twice in a row: a card shark, a girl
    /// who'd rather not be found, a buyer, a policeman who'd like you to think he's a buyer, or one of the people who
    /// know everybody in the country you're going to (Save.knows). Tap their picture to deal with them; the tells are in
    /// what they say.
    public partial class Life
    {
        enum OddKind { Shark, Runaway, Buyer, Cop, Friend }

        class EuroOdd
        {
            public OddKind Kind; public Avatar A, Coat; public int Train, Car, Seat, Round, Lost, Want; public Vector3 From, At; public float Yaw, Walk, Next, CoatAt = -1, CoatZ; public bool Sat, Done, Cheated, Helped, Asked; public string Name, Tip;
        }

        EuroOdd euroOdd; float euroOddIn = 14; string euroTube = ""; int euroOddForce = -1;

        /// One line per thing each connector can want: what they let slip, and which of the three answers is the right one.
        static readonly (string name, string model, string line, int want)[] OddFriends =
        {
            ("Margaux", "OldClassy_Female", "I sell paintings to men who never look at them. Forgive me, I haven't eaten since yesterday morning.", 0), ("Anselm", "Suit_Male", "Everyone on this train wants to tell me something. My ears are tired.", 1), ("Ilse", "Suit_Female", "I left my brother's letters in the rack by the door, and with this knee I may as well have left them in Spain.", 2),
            ("Teodor", "Casual_Bald", "Forty years I ran the customs shed. They gave me a clock and a sandwich. I ate the sandwich.", 0), ("Renske", "Casual3_Female", "Shh. This is the part where the light comes through the trees.", 1), ("Viktor", "Casual2_Male", "That blue case up there is mine, and I am too old and too proud to ask for it.", 2),
        };

        /// The people you know look after you: nobody opens your bags in their country and the conductor nods you through.
        bool Knows(string land) { string n = Nation(land); return n != "" && (Save.midnight >= 2 || Save.knows.Contains(n)); }

        /// The free seat that looks straight at yours.
        int EuroAcross()
        {
            if (euroSeat < 0) return -1; var seats = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats; var me = seats[euroSeat];
            for (int i = 0; i < seats.Count; i++) { var s = seats[i]; if (i == euroSeat || Mathf.Abs(s.At.x - me.At.x) > 0.1f || Mathf.Abs(Mathf.DeltaAngle(s.Yaw, me.Yaw)) < 90 || (s.At.z - me.At.z) * (me.Yaw < 90 ? 1 : -1) < 0.5f || Mathf.Abs(s.At.z - me.At.z) > 1.7f) continue; return euroFolk.Exists(f => f.Train == euroTrain && f.Car == euroCar && f.Seat == i) ? -1 : i; }
            return -1;
        }

        void EuroOddGone() { var o = euroOdd; if (o == null) return; euroOdd = null; if (o.A != null) Destroy(o.A.gameObject); if (o.Coat != null) Destroy(o.Coat.gameObject); }

        void EuroOddTick(EuroRail line, float dt)
        {
            var o = euroOdd; bool rolling = EuroAboard && euroDo[euroTrain].Stop < 0;
            if (!EuroAboard) { EuroOddGone(); euroOddIn = 14; return; }
            if (o == null)
            {
                if (!rolling || euroSeat < 0 || ScoreOn || TripLove != null || MateOnMyTrain || MidnightOn || MidnightDue || (euroOddIn -= dt) > 0) return; int seat = EuroAcross(); if (seat < 0) { euroOddIn = 4; return; } EuroOddComes(seat); return;
            }
            if (o.A == null || o.Train != euroTrain) { EuroOddGone(); euroOddIn = 45; return; }
            var t = euroCars[o.Train, o.Car].T;
            if (!o.Sat)
            {
                // Down the aisle, then into the seat.
                o.Walk += dt * 1.25f; var aisle = new Vector3(Town.TrainAisle, EuroRail.FloorY, o.At.z); float along = Mathf.Abs(aisle.z - o.From.z); var p = Vector3.MoveTowards(o.From, aisle, o.Walk); if (o.Walk > along) p = Vector3.MoveTowards(aisle, new Vector3(o.At.x, EuroRail.FloorY, o.At.z), o.Walk - along);
                var way = o.Walk > along ? new Vector3(o.At.x - aisle.x, 0, 0) : new Vector3(0, 0, aisle.z - o.From.z); o.A.transform.localPosition = p; if (way.sqrMagnitude > 0.001f) o.A.transform.localRotation = Quaternion.RotateTowards(o.A.transform.localRotation, Quaternion.LookRotation(way), dt * 400);
                if (o.Walk < along + Mathf.Abs(o.At.x - aisle.x)) return;
                o.Sat = true; o.A.transform.localPosition = o.At + Vector3.up * Sim.SitLift; o.A.transform.localRotation = Quaternion.Euler(0, o.Yaw, 0); o.A.Freeze("sitdown"); o.A.LookAt = You.Head; Sfx("cloth1", 0.3f); o.Next = Time.time + 3.4f; NpcLine(o.A, OddHello(o), 4.2f); return;
            }
            // The man in the gray coat.
            if (o.CoatAt > 0 && Time.time > o.CoatAt && rolling)
            {
                if (o.Coat == null) { o.Coat = Avatar.Spawn(t, "Suit_Male", 1, 2, 7, 7, "Man in a gray coat"); o.CoatZ = o.At.z > 0 ? -9.6f : 9.6f; o.Coat.Play("walk"); }
                float stand = o.At.z, z = o.CoatZ = Mathf.MoveTowards(o.CoatZ, o.Asked ? stand + (o.At.z > 0 ? 9.6f - stand : -9.6f - stand) : stand, dt * 1.2f); float dir = o.At.z > 0 ? 1 : -1; bool here = !o.Asked && Mathf.Abs(z - stand) < 0.05f;
                o.Coat.transform.localPosition = new Vector3(Town.TrainAisle, EuroRail.FloorY, z); o.Coat.transform.localRotation = Quaternion.RotateTowards(o.Coat.transform.localRotation, here ? Quaternion.Euler(0, o.At.x < 0 ? -90 : 90, 0) : Quaternion.Euler(0, dir > 0 ? 0 : 180, 0), dt * 300);
                if (here && !Hud.Busy) { o.Asked = true; o.Coat.Play("idle"); o.Coat.LookAt = You.Head; CoatDial(o); }
                if (o.Asked && Mathf.Abs(z) > 9.5f && z * dir > 0) { Destroy(o.Coat.gameObject); o.Coat = null; o.CoatAt = -1; if (o.Helped) OddThanks(o); else { o.Done = true; EuroOddLeaves(o, null); } }
            }
        }

        void EuroOddComes(int seat)
        {
            int kind = euroOddForce; if (kind < 0) { do kind = UnityEngine.Random.Range(0, 5); while (kind == Save.railOdd); string to = Nation(EuroLandAhead()); if (kind == (int)OddKind.Friend && (to == "" || Knows(to) || Save.forgets.Contains(to))) kind = (Save.railOdd + 1) % 4; }
            euroOddForce = -1; Save.railOdd = kind; var s = Town.TrainPlans[euroCars[euroTrain, euroCar].Kind].Seats[seat]; var o = euroOdd = new EuroOdd { Kind = (OddKind)kind, Train = euroTrain, Car = euroCar, Seat = seat, At = s.At, Yaw = s.Yaw };
            string model = o.Kind switch { OddKind.Shark => "Suit_Male", OddKind.Runaway => "Casual2_Female", OddKind.Buyer => "Casual2_Male", OddKind.Cop => "Casual_Male", _ => "" }; o.Name = o.Kind switch { OddKind.Shark => "Lucky Renzo", OddKind.Runaway => "Mila", OddKind.Buyer => "A man with a briefcase", OddKind.Cop => "A man with a briefcase", _ => "" };
            if (o.Kind == OddKind.Friend) { var f = OddFriends[(Mathf.Abs(Nation(EuroLandAhead()).GetHashCode() % 97) + Save.knows.Count) % OddFriends.Length]; model = f.model; o.Name = f.name; o.Tip = f.line; o.Want = f.want; }
            o.From = new Vector3(Town.TrainAisle, EuroRail.FloorY, s.At.z > 0 ? -9.6f : 9.6f); o.A = Avatar.Spawn(euroCars[euroTrain, euroCar].T, model, 1 + kind % 4, (kind * 2 + 1) % 6, (kind * 3 + 2) % 8, (kind + 1) % 5, o.Name); o.A.transform.localPosition = o.From; o.A.transform.localRotation = Quaternion.Euler(0, s.At.z > 0 ? 0 : 180, 0); o.A.Play("walk");
        }

        /// The country this train is taking you to.
        string EuroLandAhead() { string to = euroTrip != null ? euroTrip.To : EuroHeading(euroLine, euroTrain); return EuroNet.Of(to)?.Land ?? ""; }

        string OddHello(EuroOdd o) => o.Kind switch
        {
            OddKind.Shark => "Long way to sit and look at trees, friend. You play cards?",
            OddKind.Runaway => "Please. If a man in a gray coat comes through here, I'm your cousin.",
            OddKind.Buyer => Pick("You have the look of someone who isn't on holiday. Neither am I.", "No names. I find it keeps things friendly."),
            // His tells: he says what ought to be left out, and sits like he's on duty.
            OddKind.Cop => Pick("Good afternoon, citizen. Would you happen to be selling any illegal items today?", "I, too, am a criminal. Boots? No, these are just very clean boots."),
            _ => o.Tip,
        };

        /// Their picture on the button: what you think they are, not what they are.
        bool EuroOddButton()
        {
            var o = euroOdd; if (o == null || !o.Sat || o.Done || o.A == null || o.Coat != null || euroSeat < 0 || Time.time < o.Next) return false; if ((o.A.transform.position - You.transform.position).sqrMagnitude > 6) return false; if (o.Kind == OddKind.Runaway && o.Helped) return false;
            JobButton(o.Kind switch { OddKind.Shark => "joker", OddKind.Runaway => "eyes", OddKind.Friend => "speech-balloon", _ => "briefcase" }, () => { switch (o.Kind) { case OddKind.Shark: SharkDial(o); break; case OddKind.Runaway: RunawayDial(o); break; case OddKind.Friend: FriendDial(o); break; default: BriefcaseDial(o); break; } }, 0, Hud.Gold); return true;
        }

        static RadialDial.Item OddItem(string label, string sub, string icon, System.Action pick, string tag = null, bool on = true) => new RadialDial.Item { Label = label, Sub = sub, Icon = icon, Tag = tag, Enabled = on, Pick = pick };

        void OddSays(EuroOdd o, string line, float seconds = 4) { o.Next = Time.time + 2.2f; NpcLine(o.A, line, seconds); }

        /// Gets up and goes the way they came.
        void EuroOddLeaves(EuroOdd o, string line)
        {
            o.Done = true; if (line != null) NpcLine(o.A, line, 3.6f); if (!Shooting) Save.Write();
        }

        // ---------- Lucky Renzo ----------

        static readonly string[] CardNames = { "a two", "a three", "a four", "a five", "a six", "a seven", "an eight", "a nine", "a ten", "a jack", "a queen", "a king", "an ace" };

        void SharkDial(EuroOdd o)
        {
            var l = new List<RadialDial.Item>(); foreach (int bet in new[] { 50, 250, 1000 }) { int b = bet; l.Add(OddItem("Cut for $" + b.ToString("N0"), "High card takes it.", "joker", () => SharkCut(o, b), null, Save.money >= b)); }
            if (o.Round > 0) l.Add(OddItem("Check his sleeve", "Right, and he pays you back double. Wrong, and the game's over.", "eyes", () => SharkCaught(o))); l.Add(OddItem("Enough cards", "Look out of the window instead.", "waving-hand", () => EuroOddLeaves(o, "Suit yourself. The trees are free.")));
            Hud.OpenDial("Lucky Renzo", l, new RadialDial.Options { Icon = "joker" });
        }

        void SharkCut(EuroOdd o, int bet)
        {
            // The first cut is yours: that's how it's done. After that his sleeve helps him every other time, and he talks when it does.
            o.Cheated = o.Round > 0 && UnityEngine.Random.value < 0.5f; int mine = UnityEngine.Random.Range(0, 12), his = UnityEngine.Random.Range(0, 12); while (his == mine) his = UnityEngine.Random.Range(0, 12);
            if (o.Round == 0 && mine < his) (mine, his) = (his, mine); if (o.Cheated) { mine = Mathf.Min(mine, 10); his = UnityEngine.Random.Range(mine + 1, 13); } o.Round++; Sfx("cloth1", 0.5f); Haptics.Hit(0.25f); bool won = mine > his;
            Hud.Say("You cut " + CardNames[mine] + ". He cuts " + CardNames[his] + ".", won ? Hud.Mint : Hud.Coral, 3.2f); if (won) Earn(bet, "Cards"); else { Spend(bet, "Cards"); o.Lost += bet; }
            OddSays(o, o.Cheated ? Pick("Would you look at that, a cow on a roof! Anyway. Mine.", "Is that your luggage by the door? No? My mistake. And my card.") : won ? Pick("Beginner's luck. Best kind there is.", "You're bleeding me. Again?") : Pick("The cards don't know either of us.", "Close. Again?"));
        }

        void SharkCaught(EuroOdd o)
        {
            if (o.Cheated) { int back = Mathf.Max(100, o.Lost * 2); NpcLine(o.A, "All right, all right! Keep your voice down. Here.", 3.4f); Earn(back, "Renzo's sleeve"); Hud.Say("Three aces and a train ticket in there", Hud.Gold, 3); EuroOddLeaves(o, null); }
            else { Hud.Say("Just an arm in there", Hud.Coral, 2.6f); EuroOddLeaves(o, "An honest man, insulted on a train. We're finished here."); }
        }

        // ---------- Mila ----------

        void RunawayDial(EuroOdd o) => Hud.OpenDial("Mila", new List<RadialDial.Item>
        {
            OddItem("You're my cousin", "Say it like you mean it when he comes.", "handshake", () => { o.Helped = true; o.CoatAt = Time.time + 7; OddSays(o, "Thank you. We grew up on a farm. You were the boring one."); }),
            OddItem("Lend her your coat", "He's looking for a girl in that jacket.", "t-shirt", () => { o.Helped = true; o.CoatAt = Time.time + 7; OddSays(o, "It smells like engine oil. It's perfect."); }),
            OddItem("Not my trouble", "Look out of the window.", "waving-hand", () => { o.CoatAt = Time.time + 7; OddSays(o, "No. Of course. Why would it be."); o.Next = Time.time + 999; }),
        }, new RadialDial.Options { Icon = "eyes" });

        void CoatDial(EuroOdd o) => Hud.OpenDial("The man in the gray coat", new List<RadialDial.Item>
        {
            OddItem("That's my cousin", o.Helped ? "You've got the story straight." : "She's stopped breathing.", "handshake", () => { o.Helped = true; NpcLine(o.Coat, "Family resemblance. Enjoy your trip.", 3); o.Coat.Play("walk"); }),
            OddItem("She went that way", "Point him down the train.", "right-arrow", () => { o.Helped = true; NpcLine(o.Coat, "Much obliged.", 2.6f); o.Coat.Play("walk"); }),
            OddItem("It's her", "He pays for that sort of thing.", "money-with-wings", () => { o.Helped = false; Earn(600, "The gray coat's thanks"); EuroForget(Nation(EuroLandAhead())); NpcLine(o.Coat, "Get up, miss. Quietly.", 3); o.Coat.Play("walk"); }),
        }, new RadialDial.Options { Icon = "detective", Text = "\"I'm looking for a young woman. Traveling alone. Is anybody traveling alone here?\"", MustPick = true });

        void OddThanks(EuroOdd o)
        {
            o.Done = true; Earn(900, "Mila's ring, she won't take it back"); NpcLine(o.A, "It was my grandmother's. She'd have liked you. She liked liars.", 4.5f); string n = Nation(EuroLandAhead()); Save.forgets.Remove(n); if (n != "" && !Save.knows.Contains(n) && Save.railKind++ % 2 == 1) EuroMeet(n, "Mila's aunt");
        }

        // ---------- The man with the briefcase, whichever one he is ----------

        void BriefcaseDial(EuroOdd o)
        {
            int best = -1; for (int g = 0; g < Save.dealStock.Length; g++) if (Save.dealStock[g] > 0 && (best < 0 || Goods[g].sell > Goods[best].sell)) best = g; int n = best < 0 ? 0 : Mathf.Min(10, Save.dealStock[best]), pay = best < 0 ? 0 : Mathf.RoundToInt(n * Goods[best].sell * 1.6f); var l = new List<RadialDial.Item>();
            if (n > 0) l.Add(OddItem("Sell him " + n, "Away from home it's worth more.", "package", () =>
            {
                if (o.Kind == OddKind.Cop) { OddBusted(o); return; } Save.dealStock[best] -= n; Save.dirty += pay; Toast("+$" + pay.ToString("N0") + " in dirty cash"); Sfx("jingle_money", 0.5f); EuroOddLeaves(o, "A pleasure. We never met, and you were very good company.");
            }, "$" + pay.ToString("N0")));
            l.Add(OddItem("Carry his tube", "Off the train at the next stop, no questions. Somebody takes it from you there.", "page-facing-up", () => { if (o.Kind == OddKind.Cop) { OddBusted(o); return; } euroTube = euroTrip != null ? euroTrip.To : EuroHeading(euroLine, euroTrain); EuroOddLeaves(o, "Don't open it. Don't bend it. Don't sneeze on it."); }, "$1,500"));
            l.Add(OddItem("You're police", "Say it quietly.", "police-officer", () =>
            {
                if (o.Kind == OddKind.Cop) { Save.heat = Mathf.Max(0, Save.heat - 20); EuroOddLeaves(o, "Was it the boots? It's always the boots. You never saw me, I never saw you."); Hud.Say("He tears a page out of his notebook", Hud.Mint, 3.4f); } else EuroOddLeaves(o, "I have been called many things. Never that. Good day.");
            }));
            l.Add(OddItem("Just the view", "Say nothing and watch the fields.", "waving-hand", () => EuroOddLeaves(o, o.Kind == OddKind.Cop ? "Very lawful of you. Carry on." : "Wise. Wiser than me.")));
            Hud.OpenDial(o.Name, l, new RadialDial.Options { Icon = "briefcase" });
        }

        void OddBusted(EuroOdd o)
        {
            int had = Stock(); for (int i = 0; i < Save.dealStock.Length; i++) Save.dealStock[i] = 0; int fine = Mathf.Min(Mathf.Max(0, Save.money), 1500); if (fine > 0) Spend(fine, "Fine"); Save.heat = Mathf.Min(100, Save.heat + 15); Buzz(); EuroOddLeaves(o, "Ha! Police! I did the voice and everything!");
            Toast((had > 0 ? "He took all " + had + " bags and fined" : "He fined") + " you $" + fine + ".", true);
        }

        /// On the platform where the tube was going.
        void EuroTubeTick(string city) { if (euroTube == "" || euroTube != city) return; euroTube = ""; Earn(1500, "For the tube, and for not asking"); }

        // ---------- Who you know ----------

        void FriendDial(EuroOdd o)
        {
            void Answer(int which) { if (which == o.Want) { string n = Nation(EuroLandAhead()); OddSays(o, which == 0 ? "Now that is how you treat a stranger. Who do you know where we're going? Well, now you know me." : which == 1 ? "You know how to sit still. That's rare. Take my card." : "You got up without being asked twice. People hear about that sort of thing from me."); o.Done = true; EuroMeet(n, o.Name); } else EuroOddLeaves(o, which == 3 ? "Oh, put that away. I'm not a parking meter." : "How kind. I think I'll read now."); }
            Hud.OpenDial(o.Name, new List<RadialDial.Item>
            {
                OddItem("Dinner's on you", "Two plates from the bar car, and the good bottle.", "fork-and-knife-with-plate", () => { Spend(180, "Dinner for two"); Answer(0); }, "$180", CanBuy(Save, 180)), OddItem("Sit quietly", "Look out of the same window.", "national-park", () => Answer(1)),
                OddItem("Fetch the case", "Down the car and back.", "luggage", () => Answer(2)), OddItem("Offer money", "Everybody has a number.", "money-bag", () => Answer(3), "$2,000", CanBuy(Save, 2000)),
            }, new RadialDial.Options { Icon = "speech-balloon", Text = "\"" + o.Tip + "\"" });
        }

        /// Word travels. That door stays shut until you do right by somebody on the way there.
        void EuroForget(string nation) { if (nation == "") return; if (Save.knows.Remove(nation)) Toast("They heard about that in " + CountryOf(nation) + ". Nobody knows you there any more.", true); if (!Save.forgets.Contains(nation)) Save.forgets.Add(nation); }

        /// Somebody in this country picks up the phone for you now.
        void EuroMeet(string nation, string who)
        {
            if (nation == "" || Save.knows.Contains(nation)) return; Save.forgets.Remove(nation); Save.knows.Add(nation); Haptics.Hit(0.3f); Hud.Say(who + " knows everybody in " + CountryOf(nation), Hud.Gold, 4); Toast("Nobody opens your bags in " + CountryOf(nation) + " now, and its trains are on the house."); if (!Shooting) Save.Write();
        }
    }
}
