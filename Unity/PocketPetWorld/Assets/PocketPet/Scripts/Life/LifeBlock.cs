using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The Buried Block, level 5: the cart that goes there, five buildings you can buy, a bank that asks no questions,
    /// and a market the police have never heard of.
    public partial class Life
    {
        const int BankCleans = 6000;
        class BlockDeal { public string Id, Name, Why, Color; public int Price, Nightly; }
        static readonly BlockDeal[] BlockDeals =
        {
            new BlockDeal { Id = "diner", Name = "Dot's Diner", Price = 60000, Nightly = 900, Color = "#B9C0C5", Why = "Dot stays. So does the pie." },
            new BlockDeal { Id = "movie", Name = "The Lantern", Price = 90000, Nightly = 1200, Color = "#1F6A6C", Why = "One film, sold out every night." },
            new BlockDeal { Id = "office", Name = "Strata House", Price = 140000, Nightly = 1900, Color = "#A39C8C", Why = "Permits pay double when you own the stamp." },
            new BlockDeal { Id = "hotel", Name = "The Hollow Hotel", Price = 220000, Nightly = 2800, Color = "#A9805A", Why = "You sleep free. Nobody ever checks out." },
            new BlockDeal { Id = "bank", Name = "First Underground Bank", Price = 400000, Nightly = 3500, Color = "#CBC1AA", Why = "Cleans $6,000 of dirty cash every night, and the vault is yours." },
        };

        bool OwnsBlock(int n) => (Save.blockOwned >> n & 1) != 0;
        int BlocksOwned { get { int n = 0; for (int i = 0; i < 5; i++) if (OwnsBlock(i)) n++; return n; } }
        static int BlockIndex(string id) => Array.FindIndex(BlockDeals, d => d.Id == id);

        // ---------- The iron door and the cart ----------

        void WireIronDoor(Workplace w)
        {
            if (Save.ironDoorOpen) w.IronDoor(1);
            w.St["irondoor"].Add(new Act { Name = "Turn the iron key", Minutes = 0, Blocked = s => s.ironDoorOpen ? "It's open" : !s.underIronKey ? "Locked. There's a 5 scratched in the plate, and a big old keyhole. The Chairman would have a key like that." : null, OnDone = l => l.StartCoroutine(l.IronDoorOpens(w)) });
            w.St["cart"].Add(new Act { Name = "Ride the cart down", Minutes = 0, OnDone = l => l.StartCoroutine(l.CartTo(5)) });
        }

        IEnumerator IronDoorOpens(Workplace w)
        {
            Save.ironDoorOpen = true; AirSounds.Under("latch", 1); Buzz(); yield return new WaitForSeconds(0.35f); AirSounds.Under("door", 0.9f);
            yield return Over(1.6f, t => { if (w != null) w.IronDoor(t); }); Hud.Say("Rails. Of course there are rails.", Hud.Gold, 3);
        }

        /// Sitting in the cart on a level's own rails.
        void CartSeatFrame(Workplace w, float yaw) => BeltFrame(w.CartSeat, Quaternion.Euler(0, yaw, 0));

        IEnumerator CartTo(int level)
        {
            if (garageRide) yield break;
            BeginUnderRide(); if (under.UnderLevel == 4) Calmed(); BeltSeat(true); var from = under; bool down = level == 5; float yaw = down ? 90 : 270; StartCoroutine(BuildWay("undercart"));
            Hud.Say(down ? "Level 5. Please remain seated." : "Back to the hoods.", Hud.Gold, 2.5f); AirSounds.Under("latch", 0.6f);
            for (float t = 0, v = 0; t < 1; t += v * Time.deltaTime) { v = Mathf.MoveTowards(v, 0.62f, Time.deltaTime * 0.35f); from.MoveCart(t, yaw); CartSeatFrame(from, yaw); AirSounds.Ride("cart", v * 0.5f); yield return null; }
            while (underWay == null || underWay.Unfinished) { from.MoveCart(1, yaw); CartSeatFrame(from, yaw); yield return null; }
            NowIn(underWay); Underground = true; PlanUnder(level);
            yield return Tunnel(down, () => UnderReady, "cart");
            NowIn(under);
            for (float t = 1, v = 0.6f; t > 0; t -= v * Time.deltaTime) { v = Mathf.Lerp(0.12f, 0.6f, Mathf.Min(1, t * 2)); under.MoveCart(t, yaw); CartSeatFrame(under, yaw); AirSounds.Ride("cart", v * 0.5f); yield return null; }
            under.MoveCart(0, yaw); AirSounds.Ride("cart", 0); UnderStand(under, under.St["cart"].Stand, down ? 90 : 270); Arrived(level); garageRide = false; TakeDown(ref underWay);
        }

        // ---------- Wiring ----------

        float blockChatAt; readonly Dictionary<string, int> blockLine = new Dictionary<string, int>();

        void WireBlock(Workplace w)
        {
            blockChatAt = Time.time + 6;
            w.St["cart"].Add(new Act { Name = "Ride the cart up", Minutes = 0, OnDone = l => l.StartCoroutine(l.CartTo(4)) });
            Flames.Burn(w.MarketFire + Vector3.up * 0.75f, 0.2f, 1e6f, false, w.LevelCart.parent);
            foreach (var d in BlockDeals) { var deal = d; w.St["deed_" + d.Id].Add(new Act { Name = "Read the plate", Minutes = 0, OnDone = l => l.DeedDial(BlockIndex(deal.Id)) }); }
            Wrong(w, 0, "diner", "RENID", "The sign's on backwards. DINER, seen from inside the wall."); Wrong(w, 4, "bank", "Watch the clock", "The clock runs backwards. That explains the interest rates.");
            w.St["news"].Add(new Act { Name = "Read today's paper", Minutes = 1, OnDone = l => l.BlockNews() });
            foreach (var t in new[] { "talk0", "talk1", "talk2" }) { var id = t; w.St[t].Add(new Act { Name = "Say hello", Minutes = 1, OnDone = l => l.BlockTalk(w, id) }); }
            w.St["fence"].Add(new Act { Name = "Sell from the stash", Minutes = 0, Blocked = s => !s.dealOn ? "The buyer looks you over. \"Come back when you've got something.\"" : CornerLanes().Count == 0 ? "Your stash is empty" : null, OnDone = l => l.FenceDial() });
            w.St["bulk"].Add(new Act { Name = "Buy by the bale", Minutes = 0, Blocked = s => !s.dealOn ? "\"Who sent you?\" Nobody. Nobody sent you." : null, OnDone = l => l.BaleDial() });
            w.St["arms"].Add(new Act { Name = "Look in the long crates", Minutes = 0, OnDone = l => l.OpenVicArms() });
            w.St["papers"].Add(new Act { Name = "See what can be printed", Minutes = 0, OnDone = l => l.PapersDial() });
            w.St["noodles"].Add(new Act { Name = "A bowl of noodles · $8", Minutes = 15, Cost = 8, Main = Need.Hunger, Gain = 260, Also = new[] { (Need.Fun, 40f) }, Prop = "plate", Line = "Extra everything.", Done = "Best noodles under any airport." });
            w.St["stall"].Add(new Act { Name = "Check on your stall", Minutes = 0, Blocked = s => BlocksOwned == 0 ? "This pitch is for people who own something down here." : null, OnDone = l => l.StallDial() });
            WireMetro(w); ShowDeeds(w);
        }

        /// The plates by the doors, and your stall in the market.
        void ShowDeeds(Workplace w)
        {
            for (int i = 0; i < 5; i++) { var h = w.House(BlockDeals[i].Id); h.ForSale.SetActive(!OwnsBlock(i)); h.Yours.SetActive(OwnsBlock(i)); }
            w.YourStall.SetActive(BlocksOwned > 0); w.YourStallEmpty.SetActive(BlocksOwned == 0);
        }

        /// A building's inside has just been finished: everything in it starts working.
        void WireHouse(Workplace w, Workplace.BlockHouse h)
        {
            void On(string id, params Act[] acts) { var t = w.St[id]; t.Acts.Clear(); foreach (var a in acts) t.Add(a); }
            bool mine = OwnsBlock(BlockIndex(h.Id));
            switch (h.Id)
            {
                case "diner":
                    Act Meal(string name, int cost, Need need, float gain, string prop, string line) => new Act { Name = mine ? name : name + " · $" + cost, Minutes = 25, Cost = mine ? 0 : cost, Main = need, Gain = gain, Also = new[] { (Need.Fun, 20f) }, Pose = Pose.Sit, Prop = prop, Line = line };
                    On("dinercounter", Meal("Burger, fries and a shake", 14, Need.Hunger, 170, "plate", "The usual. Wait, I have a usual?"), Meal("Coffee and hot pie", 6, Need.Energy, 90, "mug", "What kind of pie is it?"), new Act { Name = "Talk to Dot", Minutes = 1, OnDone = l => l.BlockSays(w, "dot", DotSays) });
                    On("jukebox", new Act { Name = mine ? "Play a song" : "Play a song · $1", Minutes = 5, Cost = mine ? 0 : 1, Main = Need.Fun, Gain = 240, Move = "Type", OnDone = l => l.PlayJukebox() });
                    break;
                case "hotel":
                    On("hotelbed", new Act { Name = mine ? "Sleep" : "Sleep · $95", Cost = mine ? 0 : 95, Minutes = 480, Main = Need.Energy, Gain = 14, UntilFull = true, Pose = Pose.Lie, Asleep = true, Line = "Good night...", Done = "Morning. Probably." }, new Act { Name = "Nap", Minutes = 90, Main = Need.Energy, Gain = 12, Pose = Pose.Lie, Asleep = true });
                    On("frontdesk", new Act { Name = "Ring the bell", Minutes = 1, OnDone = l => l.BlockSays(w, "clerk", ClerkSays) }, new Act { Name = "Ask about buying", Minutes = 0, Blocked = _ => OwnsBlock(3) ? "It's yours already" : null, OnDone = l => l.DeedDial(3) });
                    On("dnd", new Act { Name = "Knock on 110", Minutes = 0, OnDone = l => l.KnockOn110() });
                    Wrong(w, 3, "hotel", "Look up the stairs", "The grand staircase goes up to the ceiling and stops. There is no upstairs.");
                    break;
                case "movie":
                    On("popcorn", new Act { Name = mine ? "Popcorn" : "Popcorn · $1", Minutes = 5, Cost = mine ? 0 : 1, Main = Need.Hunger, Gain = 320, Prop = "plate", Line = "It's still warm.", Done = "Five cents, plus thirty years." });
                    On("film", new Act { Name = mine ? "Watch The Sky" : "Watch The Sky · $5", Minutes = 90, Cost = mine ? 0 : 5, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Energy, 8f) }, Pose = Pose.Sit, Line = "Shh, it's starting.", OnDone = l => l.Toast(FilmLines[l.Save.blockTalks++ % FilmLines.Length]) });
                    Wrong(w, 1, "movie", "Look at the picture", "The Sky is upside down, and nobody has said a word about it.");
                    break;
                case "bank":
                    On("teller", new Act { Name = "Hand over some cash", Minutes = 0, Blocked = s => s.dirty <= 0 ? "\"We only take the other kind of money, dear.\"" : null, OnDone = l => l.BankDial() });
                    On("deeds", new Act { Name = "See what's for sale", Minutes = 0, OnDone = l => l.DeedDial(-1) });
                    On("bankvault", new Act { Name = mine ? "Open your vault" : "Crack the vault", Minutes = 0, Blocked = _ => vaultOpen ? "It's open" : null, OnDone = l => { if (OwnsBlock(4)) l.StartCoroutine(l.VaultOpens(w)); else SafePanel.Open(l, () => l.StartCoroutine(l.VaultOpens(w))); } });
                    On("bankcash", new Act { Name = mine ? "Count your money" : "Fill a bag", Minutes = 2, Anim = "pickup", Loop = false, Blocked = s => s.day - s.blockVaultDay < 7 ? mine ? "Counted. All of it. Twice." : "They only fill the table once a week." : null, OnDone = l => l.VaultTake() });
                    vaultOpen = false; if (mine) { vaultOpen = true; w.BankVault(1); }
                    break;
                case "office":
                    On("permits", new Act { Name = "Stamp permits", Minutes = 60, Main = Need.Energy, Gain = -8, Move = "Type", Blocked = s => s.blockPermitDay == s.day ? "The tray's empty until tomorrow" : null, Line = "Approved. Approved. What's a \"sky permit\"?", OnDone = l => { l.Save.blockPermitDay = l.Save.day; l.Earn(OwnsBlock(2) ? 900 : 450, "Permits stamped"); } });
                    On("plans", new Act { Name = "Read the plan", Minutes = 1, OnDone = l => l.PaperPlan() });
                    Wrong(w, 2, "office", "Look at the desks", "Twelve desks, bolted to the ceiling. The movers followed the drawing exactly.");
                    break;
            }
        }

        bool vaultOpen;

        /// Every building has one thing in it that was put in wrong.
        void Wrong(Workplace w, int n, string id, string act, string found)
        {
            var t = w.St["wrong_" + id]; t.Acts.Clear(); t.Add(new Act { Name = act, Minutes = 0, OnDone = l => l.SpotWrong(n, found) });
        }

        void SpotWrong(int n, string found)
        {
            if ((Save.blockWrong >> n & 1) != 0) { Toast(found); return; }
            Save.blockWrong |= 1 << n; int have = 0; for (int i = 0; i < 5; i++) if ((Save.blockWrong >> i & 1) != 0) have++;
            Save[Need.Fun] += 12; Sfx("jingle_skill", 0.5f); Toast(found + " " + have + " of 5 mistakes found."); if (have < 5) return;
            Earn(25000, "The surveyor's bet");
            PaperPanel.Open(this, "THE SURVEYOR'S BET", "", "To whoever counts all five:\n\nWe put every one of them up wrong, on purpose, and bet the Chairman $25,000 that nobody would ever notice. The money's in your pocket. Don't ask how.\n\nWe built it badly so they'd bury it. It had to be buried. He needed something to sleep under that sounded like a street.", "Signed, everyone at Strata House", -1);
        }

        // ---------- Every frame ----------

        void BlockPlayTick(float dt)
        {
            var w = under; var me = You.transform.position; w.LampTick(me, dt); w.FrontTick(dt); w.FilmTick(dt); w.BlockTick(me, dt, Shooting ? 12 : 2, h => WireHouse(w, h));
            if (Time.time < blockChatAt || You.Current != null || Hud.Busy) return;
            // Somebody nearby has something to say about it.
            Avatar near = null; float best = 5.5f; string key = null;
            foreach (var id in BlockChat.Keys) { if (!w.People.TryGetValue(id, out var a) || a == null || !a.gameObject.activeInHierarchy) continue; float d = Flat(a.transform.position - me).magnitude; if (d < best) { best = d; near = a; key = id; } }
            if (near == null) { blockChatAt = Time.time + 0.5f; return; }
            blockChatAt = Time.time + 14; near.LookAt = You.Head; blockLine.TryGetValue(key, out int n); blockLine[key] = n + 1; NpcLine(near, BlockChat[key][(n + Save.day) % BlockChat[key].Length], 3.4f);
        }

        static readonly Dictionary<string, string[]> BlockChat = new Dictionary<string, string[]>
        {
            ["fence"] = new[] { "No police down here. No sky either. You get used to both.", "I pay more than anyone up top. Know why? Nobody up top is me." },
            ["arms"] = new[] { "They fell off a plane. The plane was parked.", "Point it at the dirt, please." },
            ["noodles"] = new[] { "Hot noodles! Older than you!", "The secret is the pipe water." },
            ["papers"] = new[] { "You look like a Gerald. Want to be a Gerald?", "I can make you born anywhere. Anywhere but here." },
            ["bulk"] = new[] { "By the bale or not at all.", "Lift with your knees." },
            ["dot"] = new[] { "Sit anywhere, hon. Not there. That's Walter's.", "Pie's hot. Pie's always hot." },
            ["clerk"] = new[] { "Welcome to the Hollow. Will you be staying forever?", "Mind the stairs. They don't go anywhere." },
            ["usher"] = new[] { "You've missed the start. Everybody has.", "No talking during the clouds." },
            ["teller1"] = new[] { "Window three. Always window three.", "Cash? We love cash. We don't ask it questions." },
            ["receptionist"] = new[] { "Do you have an appointment? Nobody has ever had an appointment.", "Watch your head. The desks." },
        };
        static readonly string[] DotSays = { "Open since the lid went on, hon. Haven't had a day off since. Haven't had a day.", "Somebody told me it's not 1995 anymore. I said, that's upstairs' problem.", "The man in the crown? Tips well. Never seen his feet." };
        static readonly string[] ClerkSays = { "We have two rooms. We have eleven doors. Please don't ask.", "Your view tonight is limestone. It's limestone every night.", "The guest in 110? Paid through 2121." };
        static readonly string[] FilmLines = { "Ninety minutes of clouds. You cried at the end.", "Someone in row four whispered: \"I remember that.\"", "It rained in the second half. The whole audience held out their hands." };
        static readonly string[][] TalkSays =
        {
            new[] { "Is it still 1995 up there?", "We felt the thump when they put the runway on.", "Is the music still good? Don't tell me." },
            new[] { "I came down for one coffee.", "The cart only goes down at night. It's always night.", "My sister lives in the hotel. She says the stairs are a disgrace." },
            new[] { "Warm your hands. Everyone does.", "A policeman came down once. He runs the noodle cart now.", "There's a train under this. You can feel it at quarter past." },
        };

        void BlockSays(Workplace w, string id, string[] lines) { if (!w.People.TryGetValue(id, out var a)) return; a.LookAt = You.Head; blockChatAt = Time.time + 8; NpcLine(a, lines[Save.blockTalks++ % lines.Length], 4.2f); Save[Need.Social] += 6; }
        void BlockTalk(Workplace w, string id) => BlockSays(w, id, TalkSays[id[4] - '0']);

        void KnockOn110()
        {
            AirSounds.Under("latch", 0.5f); Buzz(); int n = Save.blockTalks++ % 4;
            Hud.Reply(() => under != null ? under.O + new Vector3(26.8f, 1.8f, 55.7f) : You.Head, n switch { 0 => "...No thank you.", 1 => "Is it checkout?", 2 => "We're still unpacking.", _ => "(Something heavy is dragged in front of the door.)" }, 3);
        }

        void BlockNews()
        {
            string[] page =
            {
                "SKY STILL MISSING\n\nDay eleven thousand and something. Officials say they are looking up.\n\nWEATHER: Rock.\n\nSPORTS: The Buried Block Moles drew with nobody, nil all.",
                "RUNWAY OPENS OVERHEAD\n\nResidents report a noise \"like the sky, but closer.\"\n\nFOR RENT: Room with view of room.\n\nLOST: One avenue. Answers to \"Lost.\"",
                "BANK CLOCK CORRECT TWICE A DAY, BACKWARDS\n\n\"It's all relative,\" says the manager, who is.\n\nOBITUARIES: None. Nobody has left.\n\nCROSSWORD: 1 Across, a place with no sky, four letters.",
            };
            PaperPanel.Open(this, "THE LOST AVENUE TIMES", "", page[Save.day % page.Length], "Today's edition, sort of", -1);
        }

        void PaperPlan()
        {
            if (Save.First("blockplan")) { Save[Need.Fun] += 15; Sfx("jingle_skill", 0.5f); }
            PaperPanel.Open(this, "LOST AVENUE, PHASE ONE", "", "Five buildings. Correct height, correct street, wrong everything else.\n\nPhase two: cover.\nPhase three: deny.\n\nNote from the Chairman: \"He says it's too quiet down there. He says he misses traffic. Build him a street. Put people in it. Make sure the pie is good.\"", "Under the drawing, in green ink: LOWER. FOLLOW THE TRAIN.", -1);
        }

        // ---------- Buying ----------

        /// The building, small, for the dial.
        static GameObject BlockModel(Transform p, int n) => Prop(p, k =>
        {
            var d = BlockDeals[n]; var wall = Shapes.Mat(Shapes.Hex(d.Color), 0.3f); var dark = Shapes.Mat(Shapes.Hex("#20262B"), 0.6f); var lit = Shapes.Glow(Shapes.Hex("#FFD98A")); var gold = Shapes.Mat(Shapes.Hex("#CDA24B"), 0.8f); float w = n == 0 ? 1.3f : 1.1f, h = n == 0 ? 0.42f : n == 4 ? 0.7f : 0.95f;
            void B(Material m, float x, float y, float z, float sx, float sy, float sz) => k.Box(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), 0, 0.5f, true, true);
            B(wall, 0, h / 2, 0, w, h, 0.6f); B(dark, 0, 0.12f, 0.302f, 0.16f, 0.24f, 0.01f);
            for (int r = 0; r < (n == 0 || n == 4 ? 1 : 3); r++) for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * w * 0.23f; if (r == 0 && Mathf.Abs(x) < 0.1f) continue; B((i * 3 + r) % 4 == 1 ? dark : lit, x, 0.2f + r * 0.27f, 0.303f, w * 0.15f, 0.15f, 0.01f); }
            if (n == 0) { B(Shapes.Mat(Shapes.Hex("#B3332E"), 0.5f), 0, 0.36f, 0.31f, w, 0.06f, 0.02f); B(dark, 0, 0.56f, 0.2f, 0.7f, 0.2f, 0.04f); B(Shapes.Glow(Shapes.Hex("#FF4F5E")), 0, 0.56f, 0.222f, 0.6f, 0.05f, 0.01f); }
            if (n == 1) { B(Shapes.Mat(Shapes.Hex("#8E2A2A"), 0.4f), 0, 0.36f, 0.4f, 0.8f, 0.14f, 0.22f); B(Shapes.Glow(Shapes.Hex("#F4ECD6")), 0, 0.36f, 0.512f, 0.7f, 0.09f, 0.01f); B(gold, 0, 0.75f, 0.33f, 0.1f, 0.6f, 0.08f); }
            if (n == 3) { B(Shapes.Mat(Shapes.Hex("#6B1F2A"), 0.3f), 0, 0.29f, 0.4f, 0.3f, 0.05f, 0.24f); B(Shapes.Glow(Shapes.Hex("#FF6A5A")), 0.42f, 0.62f, 0.36f, 0.05f, 0.5f, 0.12f); }
            if (n == 4) { for (int i = 0; i < 6; i++) k.Cyl(wall, new Vector3(-0.48f + i * 0.192f, 0, 0.38f), 0.035f, 0.55f, 12); B(wall, 0, 0.59f, 0.32f, 1.16f, 0.09f, 0.24f); foreach (var z in new[] { 0.2f, 0.44f }) k.Tri(wall, new Vector3(0.58f, 0.63f, z), new Vector3(0, 0.88f, z), new Vector3(-0.58f, 0.63f, z), Vector2.zero, Vector2.up, Vector2.one); k.Tube(Shapes.Glow(Shapes.Hex("#EFE6CC")), new Vector3(0, 0.73f, 0.44f), new Vector3(0, 0.73f, 0.45f), 0.06f, 16); }
        });

        /// One building's plate, or all five at the bank.
        void DeedDial(int only)
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < 5; i++)
            {
                if (only >= 0 && i != only) continue; int n = i; var d = BlockDeals[i]; bool own = OwnsBlock(i), can = CanBuy(Save, d.Price);
                items.Add(new RadialDial.Item { Label = d.Name, Tag = own ? "Yours" : "$" + d.Price.ToString("N0"), Current = own, Enabled = !own && can, ModelKey = "block" + d.Id, Model = p => BlockModel(p, n), Sub = own ? "Pays you $" + d.Nightly.ToString("N0") + " a night." : (can ? "$" + d.Nightly.ToString("N0") + " a night. " + d.Why : ShortBy(Save, d.Price)), Pick = () => BuyBlock(n) });
            }
            Hud.OpenDial(only < 0 ? "Deeds and titles" : BlockDeals[only].Name, items, new RadialDial.Options { Icon = "house", Text = BlocksOwned + " of 5 yours. No taxes: nobody knows it's here.", Confirm = true });
        }

        void BuyBlock(int n)
        {
            var d = BlockDeals[n]; if (OwnsBlock(n) || !CanBuy(Save, d.Price)) return;
            float heat = Save.heat; PayBusiness(d.Price, d.Name); Save.heat = heat;   // nobody up top ever hears about it
            Save.blockOwned |= 1 << n; Save[Need.Fun] += 30; Sfx("jingle_skill", 0.7f); Burst(You.Head, Hud.Gold); Toast(d.Name + " is yours. $" + d.Nightly.ToString("N0") + " a night." + (BlocksOwned == 1 ? " There's a pitch for you in the market now, too." : BlocksOwned == 5 ? " That's the whole street. Lost Avenue is found." : ""));
            if (under == null || under.UnderLevel != 5) return;
            ShowDeeds(under); var h = under.House(d.Id); if (h.Wired) WireHouse(under, h);
        }

        void BlockNewDay()
        {
            int pay = 0; for (int i = 0; i < 5; i++) if (OwnsBlock(i)) pay += BlockDeals[i].Nightly; if (pay == 0) return;
            Save.money += pay; Toast("Lost Avenue paid $" + pay.ToString("N0") + " last night.");
        }

        // ---------- The bank ----------

        void BankDial()
        {
            if (Save.blockWashDay != Save.day) { Save.blockWashDay = Save.day; Save.blockWashed = 0; }
            bool own = OwnsBlock(4); int cap = own ? 100000 : 10000; float keep = own ? 0.95f : 0.85f; var items = new List<RadialDial.Item>();
            foreach (var amt in own ? new[] { 5000, 20000, 50000, 100000 } : new[] { 1000, 2500, 5000, 10000 })
            {
                int a = amt; bool ok = Save.dirty >= a && Save.blockWashed + a <= cap;
                items.Add(new RadialDial.Item
                {
                    Label = "$" + a.ToString("N0"), Tag = "+$" + Mathf.RoundToInt(a * keep).ToString("N0") + " clean", Icon = "money-with-wings", Enabled = ok, Sub = Save.dirty < a ? "Not that much dirty cash on you" : Save.blockWashed + a > cap ? "They only take $" + cap.ToString("N0") + " a day from you" : "In at window three, out at window three. The bank keeps " + Mathf.RoundToInt((1 - keep) * 100) + "%. No heat: nobody's looking.",
                    Pick = () => { Save.dirty -= a; Save.blockWashed += a; Save.laundered += a; Earn(Mathf.RoundToInt(a * keep), "First Underground Bank"); if (under != null && under.People.TryGetValue("teller1", out var t)) NpcLine(t, "Pressed, dried and dated 1995. Next!", 3); },
                });
            }
            Hud.OpenDial("Window three", items, new RadialDial.Options { Icon = "bank", Text = "Taken today: $" + Save.blockWashed.ToString("N0") + " of $" + cap.ToString("N0") + ".", Confirm = true });
        }

        IEnumerator VaultOpens(Workplace w)
        {
            vaultOpen = true; AirSounds.Under("latch", 1); Buzz(); yield return Over(1.1f, t => { if (w != null && w.BankWheel != null) w.BankWheel.localRotation = Quaternion.Euler(0, 0, -400 * Mathf.SmoothStep(0, 1, t)); });
            AirSounds.Under("stone", 0.7f); yield return Over(2.6f, t => { if (w != null) w.BankVault(t); });
        }

        void VaultTake()
        {
            bool first = Save.First("blockvault"), own = OwnsBlock(4); Save.blockVaultDay = Save.day; Earn(own ? 5000 : first ? 12000 : 3500, own ? "Counted your own vault" : "First Underground Bank's vault"); Save[Need.Fun] += 15;
            if (!own && under != null && under.People.TryGetValue("banker", out var b)) NpcLine(b, "Take it, take it. We print it on Tuesdays.", 3.5f);
        }

        // ---------- The market ----------

        int MarketPrice(int g) => Mathf.RoundToInt(Goods[g].sell * 1.35f * QualMult(g) * BrandMult);
        int FenceLeft { get { if (Save.blockSoldDay != Save.day) { Save.blockSoldDay = Save.day; Save.blockSold = 0; } return (Boss ? 500 : BlocksOwned > 0 ? 150 : 60) - Save.blockSold; } }

        /// A stack of bags in a good's own color.
        static GameObject BagStack(Transform p, string hex, int n) => Prop(p, k => { var m = Shapes.Mat(Shapes.Hex(hex), 0.35f); var tape = Shapes.Mat(Shapes.Hex("#E9E4D8"), 0.3f); for (int i = 0; i < n; i++) { var at = new Vector3((i % 3 - 1) * 0.36f + i / 3 % 2 * 0.06f, 0.09f + i / 3 * 0.17f, 0); k.Box(m, at, new Vector3(0.33f, 0.16f, 0.46f), i * 5 - 8, 0.5f, true, true); k.Box(tape, at, new Vector3(0.335f, 0.165f, 0.07f), i * 5 - 8, 0.5f, true, true); } });

        void FenceDial()
        {
            int left = FenceLeft; var items = new List<RadialDial.Item>();
            foreach (int lane in CornerLanes())
            {
                int g = lane, n = Mathf.Min(Save.dealStock[g], left), pay = n * MarketPrice(g);
                items.Add(new RadialDial.Item { Label = n + " " + Goods[g].name, Tag = "+$" + pay.ToString("N0"), Enabled = n > 0, ModelKey = "bags" + g, Model = p => BagStack(p, Goods[g].color, 6), Sub = n > 0 ? "$" + MarketPrice(g).ToString("N0") + " a bag, about a third over the street. No heat." : "That's all the buyer takes today",
                    Pick = () => { n = Mathf.Min(n, Save.dealStock[g]); if (n <= 0) return; Save.dealStock[g] -= n; Save.blockSold += n; Save.dealSales += n; BrandSold(g, n); DirtyEarn(n * MarketPrice(g)); Sfx("jingle_money", 0.5f); Burst(You.Head, Hud.Gold); Toast("+$" + (n * MarketPrice(g)).ToString("N0") + " dirty for " + n + " " + Goods[g].name.ToLower() + "."); } });
            }
            Hud.OpenDial("The buyer", items, new RadialDial.Options { Icon = "money-bag", Text = "Takes " + left + " more bags today. Never sleeps." });
        }

        void BaleDial()
        {
            var items = new List<RadialDial.Item>();
            for (int i = 0; i < Goods.Length; i++)
            {
                int g = i; if (GoodLocked(g) || PlaneOnly(g)) continue; const int bale = 25; int cost = Mathf.RoundToInt(Goods[g].buy * 0.85f) * bale; bool ok = Save.dirty + Save.money >= cost;
                items.Add(new RadialDial.Item { Label = bale + " " + Goods[g].name, Tag = "$" + cost.ToString("N0"), Enabled = ok, ModelKey = "bale" + g, Model = p => BagStack(p, Goods[g].color, 9), Sub = ok ? "15% under Vic, three stars, straight into your stash. Dirty cash is fine." : "Needs $" + cost.ToString("N0"),
                    Pick = () => { PayMixed(cost); Save.dealStock[g] += bale; AddQuality(g, bale, 3); Toast(bale + " " + Goods[g].name.ToLower() + " in your stash."); } });
            }
            Hud.OpenDial("By the bale", items, new RadialDial.Options { Icon = "package", Text = "Straight off the freight belt.", Confirm = true });
        }

        void PapersDial()
        {
            var items = new List<RadialDial.Item>(); bool done = Save.blockPapersDay == Save.day;
            foreach (var (name, cost, cool, sub, hex) in new[] { ("Clean plates", 500, 8, "Two sets, and a sticker from another state.", "#E9E4D8"), ("Stamped passport", 1400, 18, "You were in Portugal all week. Look how tan you are.", "#1F3C5E"), ("A new name", 4200, 45, "You're Gerald now. Gerald has never done anything.", "#6B1F2A") })
            {
                bool ok = !done && CanBuy(Save, cost) && Save.heat > 0; items.Add(new RadialDial.Item { Label = name, Tag = "$" + cost.ToString("N0"), Enabled = ok, Sub = done ? "One a day. The ink has to dry." : Save.heat <= 0 ? "Nobody's looking for you" : "Heat down " + cool + ". " + sub, ModelKey = "paper" + cool, Model = p => Prop(p, k => { var c = Shapes.Mat(Shapes.Hex(hex), 0.35f); var gold = Shapes.Mat(Shapes.Hex("#CDA24B"), 0.8f); var tilt = Quaternion.Euler(-18, 0, 0); k.Box(c, new Vector3(0, 0.4f, 0), cool == 8 ? new Vector3(1.0f, 0.5f, 0.04f) : new Vector3(0.56f, 0.76f, 0.06f), tilt, Vector2.one, true, true); k.Tube(gold, new Vector3(0, 0.44f, 0.05f), new Vector3(0, 0.45f, 0.075f), 0.13f, 20); k.Box(gold, new Vector3(0, 0.2f, 0.1f), new Vector3(0.34f, 0.04f, 0.02f), tilt, Vector2.one, true, true); }),
                    Pick = () => { PayMixed(cost); Save.blockPapersDay = Save.day; Save.heat = Mathf.Max(0, Save.heat - cool); AirSounds.Under("latch", 0.6f); Toast(name + ": done. Heat " + Mathf.RoundToInt(Save.heat) + "/100."); } });
            }
            if (!Save.deepPass) { bool can = CanBuy(Save, DeepPassPrice); items.Add(new RadialDial.Item { Label = "Deep Line pass", Tag = "$" + DeepPassPrice.ToString("N0"), Icon = "admission-tickets", Enabled = can, Sub = can ? "For the train that isn't there. The stairs are at the west end." : ShortBy(Save, DeepPassPrice), Pick = BuyDeepPass }); }
            Hud.OpenDial("Papers", items, new RadialDial.Options { Icon = "passport-control", Text = "Heat " + Mathf.RoundToInt(Save.heat) + "/100.", Confirm = true });
        }

        void StallDial()
        {
            if (Save.blockStallDay != Save.day) { Save.blockStallDay = Save.day; Save.blockStallToday = 0; }
            var green = Shapes.Mat(Shapes.Hex("#1F5F55"), 0.3f); var cream = Shapes.Mat(Shapes.Hex("#E3D9BC"), 0.3f); var wood = Shapes.Mat(Shapes.Hex("#8A6844"), 0.2f);
            GameObject Mini(Transform p, bool open) => Prop(p, k => { k.Box(wood, new Vector3(0, 0.3f, 0), new Vector3(1, 0.6f, 0.4f), 0, 0.5f, true, true); foreach (var x in new[] { -0.48f, 0.48f }) k.Box(wood, new Vector3(x, 0.6f, 0), new Vector3(0.05f, 1.2f, 0.05f), 0, 0.5f, true, true); if (open) for (int i = 0; i < 6; i++) k.Box(i % 2 == 0 ? green : cream, new Vector3(-0.42f + i * 0.168f, 1.15f, 0), new Vector3(0.168f, 0.05f, 0.7f), Quaternion.Euler(14, 0, 0), Vector2.one, true, true); else k.Box(green, new Vector3(0, 0.88f, 0.03f), new Vector3(0.94f, 0.55f, 0.04f), 0, 0.5f, true, true); });
            Hud.OpenDial("Your stall", new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Open", Current = !Save.blockStallOff, ModelKey = "stallopen", Model = p => Mini(p, true), Sub = "Sells from your stash all day and all night, " + 30 * BlocksOwned + " bags a day. Your seller keeps 20%. No heat.", Pick = () => { Save.blockStallOff = false; Toast("Open. It's always night down here, so it's always market night."); } },
                new RadialDial.Item { Label = "Shut", Current = Save.blockStallOff, ModelKey = "stallshut", Model = p => Mini(p, false), Sub = "Keeps your stash for you.", Pick = () => { Save.blockStallOff = true; Toast("Shut for now."); } },
            }, new RadialDial.Options { Icon = "money-bag", Text = "Took $" + Save.blockStallToday.ToString("N0") + " today." });
        }

        float stallAcc; int stallLane;

        /// Your stall sells round the clock, wherever you are: more of it for each building you own.
        void BlockStallTick(float minutes)
        {
            if (Save.blockOwned == 0 || Save.blockStallOff || !Save.dealOn || minutes <= 0) return;
            if (Save.blockStallDay != Save.day) { Save.blockStallDay = Save.day; Save.blockStallToday = 0; }
            stallAcc += minutes * 30 * BlocksOwned / 1440f; int cash = 0;
            while (stallAcc >= 1)
            {
                stallAcc -= 1; var lanes = CornerLanes(); int g = lanes.Count == 0 ? -1 : NextLane(ref stallLane, lanes); if (g < 0 || Save.dealStock[g] <= 0) { stallAcc = 0; break; }
                Save.dealStock[g]--; Save.dealSales++; BrandSold(g, 1); cash += Mathf.RoundToInt(MarketPrice(g) * 0.8f);
            }
            if (cash > 0) { DirtyEarn(cash); Save.blockStallToday += cash; }
        }
    }
}
