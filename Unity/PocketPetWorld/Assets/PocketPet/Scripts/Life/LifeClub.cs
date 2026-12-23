using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Club Nova, the nightclub on Hillcrest Road in Maple City. Open 9 PM to 4 AM: pay the
    /// cover, dance, drink at the bar, request songs, sit in VIP. Rico sells you the place
    /// for $75,000, and then it's yours: set the cover, book headliners and theme nights,
    /// upgrade the sound, lights, VIP and bar, DJ your own sets, and collect the take every
    /// morning at 4. In the after-dark life, the club also cleans dirty cash and the party
    /// crowd buys from you in the restrooms (none of that shows otherwise).
    public partial class Life
    {
        public const int ClubPrice = 75000;
        static readonly (string name, int price, string what)[] ClubUpgrades =
        {
            ("Sound system", 8000, "Bigger speakers and subs. +25% crowd."),
            ("Light show", 6000, "Lasers and more moving heads. +15% crowd."),
            ("VIP expansion", 12000, "Bottle service in the booths. +20% crowd, +$650 a night."),
            ("Second bar", 10000, "A second bartender. Bar sales +25%, $150 a night in wages."),
        };
        static readonly string[] ThemeNames = { "Neon Night", "Throwback Night", "Glow Party", "White Party" };

        Workplace clubRoom;
        /// Built when you walk in, gone a little while after you leave (LifeRoomStay.cs).
        Workplace Club => clubRoom != null ? clubRoom : BuildClub();
        ClubBeat clubBeat;
        Groove youGroove;
        Avatar lou;
        Thing clubDoorThing, kaiaThing;
        readonly List<Avatar> clubLine = new List<Avatar>();
        Avatar partner;
        int clubBeatShown = -1, clubPalette, clubShown = -1;
        bool clubLitShown, clubOpenShown;
        float clubChatter = 6;

        static bool ClubOpenAt(float minute) => minute >= 21 * 60 || minute < 4 * 60;
        bool ClubOpen => ClubOpenAt(Save.minute);
        bool InClub => clubRoom != null && ShopIn == clubRoom;
        int ClubCleanPerNight => (Save.club ? 2500 : 0) + (Save.lounge ? 3000 : 0);

        void SetUpClub()
        {
            clubBeat = new GameObject("Club music").AddComponent<ClubBeat>();
            clubBeat.transform.SetParent(transform, false);
            youGroove = You.gameObject.AddComponent<Groove>();
            youGroove.Now = Groove.Mode.Off;
            ClubDoorway();
        }

        Workplace BuildClub()
        {
            var c = clubRoom = Workplace.Build(transform, "club", new Vector3(700, 0, 30));
            clubShown = clubBeatShown = -1;

            c.Exit.Add(new Act { Name = "Leave the club", Minutes = 0, OnDone = l => l.LeaveClub() });

            c.Floor.Add(new Act
            {
                Name = "Dance", Minutes = 40, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Social, 20f), (Need.Energy, -6f) }, Trains = Skill.Fitness, Xp = 25,
                Line = "This is my song!", Done = "You danced your heart out.", Blocked = s => !ClubOpenAt(s.minute) ? "The floor's empty until 9 PM" : null,
            });
            c.Floor.Add(new Act
            {
                Name = "Dance with someone", Minutes = 30, Main = Need.Social, Gain = 70, Also = new[] { (Need.Fun, 30f) }, Trains = Skill.Charisma, Xp = 20,
                Line = "Mind if I join you?", Done = "You traded moves with a stranger. New friend!", Blocked = s => !ClubOpenAt(s.minute) ? "Nobody's here yet" : null,
            });

            c.Bar.Add(new Act { Name = "Order a drink · $12", Minutes = 15, Cost = 12, Main = Need.Fun, Gain = 30, Also = new[] { (Need.Social, 15f) }, Prop = "mug", Line = "Whatever's good tonight.", Done = "Nikki makes a mean drink.", OnDone = l => l.Sip(1) });
            c.Bar.Add(new Act
            {
                Name = "Buy the bar a round · $150", Minutes = 2, Cost = 150, Line = "Next round's on me!",
                Blocked = s => !ClubOpenAt(s.minute) ? "There's nobody to buy for" : null,
                OnDone = l => l.BuyRound(),
            });
            c.Nikki.Add(new Act { Name = "Chat with Nikki", Minutes = 15, Main = Need.Social, Gain = 60, Trains = Skill.Charisma, Xp = 12, Line = "Busy night?", OnDone = l => l.NpcLine(l.Club.Nikki.GetComponent<Avatar>(), l.NikkiLine()) });

            c.Decks.Add(new Act { Name = "Request a song · $20", Minutes = 1, Cost = 20, Line = "Can you play something we can jump to?", Blocked = s => !ClubOpenAt(s.minute) ? "The DJ starts at 9 PM" : null, OnDone = l => l.RequestSong() });
            var kaia = c.Dj.gameObject;
            var kc = kaia.AddComponent<CapsuleCollider>(); kc.center = new Vector3(0, 0.8f, 0); kc.height = 1.6f; kc.radius = 0.35f;
            kaiaThing = kaia.AddComponent<Thing>();
            kaiaThing.Id = "kaia"; kaiaThing.Title = "DJ Kaia";
            kaiaThing.Stand = c.DjSpot + new Vector3(-1.0f, 0, 0.1f); kaiaThing.Face = 180;
            c.Things.Add(kaiaThing);
            kaiaThing.Add(new Act { Name = "Talk to Kaia", Minutes = 5, Main = Need.Social, Gain = 50, Line = "Your set is fire tonight.", OnDone = l => l.NpcLine(l.Club.Dj, l.KaiaLine()) });
            kaiaThing.Add(new Act
            {
                Name = "DJ back-to-back with Kaia", Minutes = 45, Main = Need.Fun, Gain = 50, Trains = Skill.Creativity, Xp = 45, Line = "Let me take the next one.",
                Blocked = s => !s.club ? "Only the owner gets on the decks" : !ClubOpenAt(s.minute) ? "Wait for the doors to open at 9 PM" : null,
                Done = "The crowd went wild for your set.", OnDone = l => { l.Save.clubHype = Mathf.Min(1, l.Save.clubHype + 0.5f); l.Cheer(10); },
            });

            c.Vip.Add(new Act
            {
                Name = "Get a VIP table · $300", Minutes = 45, Cost = 300, Pose = Pose.Sit, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 35f) }, Line = "Bottle service, please.",
                Blocked = s => s.club ? "It's your club. Just sit down" : !ClubOpenAt(s.minute) ? "VIP opens at 9 PM" : null,
                Done = "You lived the VIP life for a while.",
            });
            c.Vip.Add(new Act
            {
                Name = "Sit in your booth", Minutes = 45, Pose = Pose.Sit, Main = Need.Social, Gain = 60, Also = new[] { (Need.Fun, 35f) }, Line = "Good to be the owner.",
                Blocked = s => !s.club ? "That's for VIPs. Get a table" : null,
            });
            c.Restroom2.Add(new Act { Name = "Use the restroom", Minutes = 8, Main = Need.Bladder, Gain = 600, Line = "Be right back." });

            c.Rico.Add(new Act { Name = "Ask Rico about the club", Minutes = 3, Main = Need.Social, Gain = 40, OnDone = l => l.NpcLine(l.Club.Rico.GetComponent<Avatar>(), l.RicoLine(), 4.5f) });
            c.Rico.Add(new Act
            {
                Name = "Buy Club Nova · $" + ClubPrice.ToString("N0"), Minutes = 5, Line = "Name your price. Actually, I know your price.",
                Blocked = s => s.club ? "It's already yours" : !CanBuy(s, ClubPrice) ? ShortBy(s, ClubPrice) : null,
                OnDone = l => l.BuyClub(),
            });
            c.Rico.Add(new Act { Name = "Talk business", Minutes = 0, Blocked = s => !s.club ? "Rico only talks business with the owner" : null, OnDone = l => l.OpenClubOffice() });
            c.Office.Add(new Act { Name = "Run the club", Minutes = 0, Blocked = s => !s.club ? "Staff only" : null, OnDone = l => l.OpenClubOffice() });
            BartendingAct(c);
            return c;
        }

        void ClubDoorway()
        {
            var door = new GameObject("Club Nova door");
            door.transform.SetParent(Town.transform, false);
            door.transform.position = Town.ClubDoor;
            var t = door.AddComponent<Thing>();
            t.Id = "clubnova"; t.Title = "Club Nova";
            t.Stand = Town.ClubStand; t.Face = 180;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.3f); box.size = new Vector3(2.6f, 2.7f, 1.2f);
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = ClubBlocked, OnDone = l => l.EnterClub() });
            t.Add(new Act { Name = "Talk to Lou at the door", Minutes = 3, Main = Need.Social, Gain = 40, Line = "Hey Lou. How's the line?", OnDone = l => l.NpcLine(l.lou, l.LouLine(), 4f) });
            clubDoorThing = t;

            // Lou on the door, and the line along the rope.
            var front = Town.ClubFront.position;
            lou = Avatar.Spawn(Town.transform, "Suit_Male", 4, 0, 1, 1, "Lou");
            lou.transform.position = front + new Vector3(-1.9f, 0, 1.1f);
            lou.transform.rotation = Quaternion.Euler(0, 20, 0);
            lou.Play("idle");
            for (int i = 0; i < 5; i++)
            {
                var rng = new System.Random(900 + i);
                string body = new[] { "Casual2_Female", "Casual3_Male", "Suit_Female", "Casual2_Male", "Casual3_Female" }[i];
                var a = Avatar.Spawn(Town.transform, body, rng.Next(6), rng.Next(8), new[] { 1, 6, 7, 3, 10 }[i], rng.Next(8), "In line " + i);
                a.transform.position = Town.ClubLinePos + new Vector3(i * 1.25f + (float)rng.NextDouble() * 0.2f, 0, (float)rng.NextDouble() * 0.3f);
                a.transform.rotation = Quaternion.Euler(0, 270 + (i % 2 == 0 ? 0 : 35), 0);
                a.Play("idle");
                if (i % 2 == 1) { var g = a.gameObject.AddComponent<Groove>(); g.Now = Groove.Mode.Chat; }
                clubLine.Add(a);
            }
        }

        string ClubBlocked(LifeSave s)
        {
            if (s.wanted > 0) return "Lou: \"Not with the cops on you.\"";
            if (s.clubBan == NightId) return "Lou: \"You're done for tonight.\"";
            if (!s.club && !ClubOpenAt(s.minute)) return "Open 9 PM to 4 AM";
            if (!s.club && !CanBuy(s, s.clubCover)) return "The cover is $" + s.clubCover;
            return null;
        }

        // ---------- In and out ----------

        void EnterClub()
        {
            string why = ClubBlocked(Save);
            if (why != null) { Toast(why, true); return; }
            if (!Save.club) Spend(Save.clubCover, "Club Nova cover");
            ShopIn = Club;
            You.ResetAll();
            You.Grid = Club.Grid;
            You.Place(Club.Entry, 90);
            MochiAway = true;
            ClubSalesAct();
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = Club.Bounds;
            Rig.Focus = Club.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 21;
            Rig.Snap();
            Rig.EnterRoom(45);
            Sfx("ui_open_002", 0.5f);
            clubShown = -1;
            if (Save.First("clubnova"))
                Toast(Save.club ? "Welcome to your club." : "Club Nova. Bar on the left, VIP on the right, DJ Kaia in the back. Rico runs the place.");
            else if (ClubOpen && !Save.club) Toast("Paid the $" + Save.clubCover + " cover. Lou waves you in.");
        }

        void LeaveClub()
        {
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            You.Place(Town.ClubStand, 0);
            youGroove.Now = Groove.Mode.Off;
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = Town.ClubStand; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        /// The restroom deals only exist in the after-dark life.
        void ClubSalesAct()
        {
            var r = Club.Restroom2;
            var have = r.Get("Sell to the party crowd");
            if (Save.dealOn && have == null)
                r.Add(new Act { Name = "Sell to the party crowd", Minutes = 0, Blocked = s => s.wanted > 0 ? "Not with the police after you" : !ClubOpenAt(s.minute) ? "Nobody's partying yet" : null, OnDone = l => l.OpenClubSales() });
            else if (!Save.dealOn && have != null) r.Acts.Remove(have);
        }

        // ---------- Buying and the books ----------

        void BuyClub()
        {
            if (Save.club) return;
            if (!CanBuy(Save, ClubPrice)) { Toast(ShortBy(Save, ClubPrice), true); return; }
            PayBusiness(ClubPrice, "Club Nova");
            Save.club = true;
            Save.clubPaidDay = Save.minute >= 4 * 60 ? Save.day : Save.day - 1;
            Save.clubCover = 20;
            Sfx("jingle_skill", 0.7f);
            Cheer(14);
            Burst(You.Head, Shapes.Hex("#C13BFF"));
            NpcLine(Club.Rico.GetComponent<Avatar>(), "It's all yours, boss. The take lands at 4 every morning.", 4.5f);
            Toast("You own Club Nova! Tap the office door or Rico to run it.");
        }

        float ClubFactor(int night)
        {
            float f = 1 + (Save.clubSound ? 0.25f : 0) + (Save.clubLights ? 0.15f : 0) + (Save.clubVip ? 0.2f : 0)
                + (Save.clubDjNight == night ? 0.5f : 0) + (Save.clubThemeNight == night ? 0.6f : 0) + Save.clubHype * 0.3f;
            float cover = Save.clubCover <= 10 ? 1.3f : Save.clubCover >= 40 ? 0.65f : 1f;
            string dn = DayName(night);
            float weekend = dn == "Friday" || dn == "Saturday" ? 1.4f : 1f;
            return f * cover * weekend;
        }

        int ClubGuests(int night) => Mathf.RoundToInt(70 * ClubFactor(night));

        int ClubTake(int night, out int guests)
        {
            guests = ClubGuests(night);
            int door = guests * Save.clubCover;
            int bar = Mathf.RoundToInt(guests * 16 * (Save.clubBar2 ? 1.25f : 1f));
            int vip = Save.clubVip ? 650 : 0;
            int costs = 450 + (Save.clubDjNight == night ? 900 : 0) + (Save.clubBar2 ? 150 : 0);
            return door + bar + vip - costs;
        }

        void ClubPayout()
        {
            int night = Save.day - 1;
            int take = ClubTake(night, out int guests);
            Save.clubPaidDay = Save.day;
            Save.clubNights++;
            Save.clubTotal += take;
            Save.clubLast = take;
            Save.clubLastGuests = guests;
            Save.clubHype = 0;
            Save.money += take;
            Toast("Club Nova last night: " + guests + " guests, " + (take >= 0 ? "+$" : "-$") + Mathf.Abs(take).ToString("N0") + ".");
        }

        void OpenClubOffice()
        {
            Hud.OpenModal("Club Nova", new Vector2(1300, 690), out var body);
            int tonight = NightId;
            int est = ClubTake(tonight, out int guests);
            var sum = Ui.Label("Sum", body, "Tonight: about " + guests + " guests, about $" + est.ToString("N0") + "  ·  last night $" + Save.clubLast.ToString("N0") + "  ·  all time $" + Save.clubTotal.ToString("N0"), 22, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1240, 30));

            // Tonight: cover, headliner, theme night.
            var night = new List<(string, bool, Action)>();
            int next = Save.clubCover == 10 ? 20 : Save.clubCover == 20 ? 40 : 10;
            night.Add(("Cover: $" + Save.clubCover + "  ·  change to $" + next, true, () => { Save.clubCover = next; Hud.CloseModal(); OpenClubOffice(); }));
            bool booked = Save.clubDjNight == tonight;
            night.Add((booked ? "Headliner booked ✓" : "Book a headliner · $900", !booked, () => { Save.clubDjNight = tonight; Sfx("jingle_skill", 0.5f); Hud.CloseModal(); OpenClubOffice(); }));
            bool themeReady = Save.day - Save.clubThemeDay >= 7;
            string theme = ThemeNames[Save.day % ThemeNames.Length];
            night.Add((Save.clubThemeNight == tonight ? theme + " tonight ✓" : themeReady ? "Throw a " + theme + " · $400" : "Next theme night in " + (7 - (Save.day - Save.clubThemeDay)) + " days",
                themeReady && Save.clubThemeNight != tonight && CanBuy(Save, 400),
                () => { Spend(400, "Theme night"); Save.clubThemeNight = tonight; Save.clubThemeDay = Save.day; Save.clubHype = Mathf.Min(1, Save.clubHype + 0.3f); Hud.CloseModal(); OpenClubOffice(); }));
            RoomCard(body, 0, 3, "Tonight", "lights", "#C13BFF",
                "Lower cover brings more people, higher cover makes more per head. A headliner pulls +50% (paid from the take). Theme nights pull +60%, once a week. Fridays and Saturdays are busiest.", night);

            // Upgrades: the next two you don't own.
            var ups = new List<(string, bool, Action)>();
            var owned = new List<string>();
            bool[] have = { Save.clubSound, Save.clubLights, Save.clubVip, Save.clubBar2 };
            for (int i = 0; i < ClubUpgrades.Length; i++)
            {
                if (have[i]) { owned.Add(ClubUpgrades[i].name); continue; }
                if (ups.Count >= 2) continue;
                int k = i;
                var u = ClubUpgrades[i];
                ups.Add((u.name + " · $" + u.price.ToString("N0"), CanBuy(Save, u.price), () =>
                {
                    Spend(u.price, u.name);
                    if (k == 0) Save.clubSound = true; else if (k == 1) Save.clubLights = true; else if (k == 2) Save.clubVip = true; else Save.clubBar2 = true;
                    Sfx("jingle_skill", 0.6f);
                    Hud.CloseModal(); OpenClubOffice();
                }));
            }
            string upText = "";
            for (int i = 0; i < ClubUpgrades.Length; i++) if (!have[i]) upText += ClubUpgrades[i].name + ": " + ClubUpgrades[i].what + "\n";
            if (owned.Count > 0) upText += "Done: " + string.Join(", ", owned) + ".";
            RoomCard(body, 1, 3, "Upgrades", "up", "#2EC5FF", upText.Trim(), ups);

            // The books.
            string books = Save.clubNights + " nights run. Last night " + Save.clubLastGuests + " guests made $" + Save.clubLast.ToString("N0") + ".\nStaff costs $450 a night. The take lands every morning at 4 AM.";
            if (Save.dealOn) books += "\nThe club also cleans up to $" + ClubCleanPerNight.ToString("N0") + " of dirty cash a night.";
            var bookButtons = new List<(string, bool, Action)> { ("Done", true, () => Hud.CloseModal()) };
            RoomCard(body, 2, 3, "The books", "shield", "#E0A32E", books, bookButtons);
        }

        // ---------- The night ----------

        void BuyRound()
        {
            Save[Need.Social] += 30;
            Save.clubHype = Mathf.Min(1, Save.clubHype + 0.3f);
            Cheer(8);
            NpcLine(Club.Nikki.GetComponent<Avatar>(), "Round on " + Save.name + "!", 3f);
        }

        void RequestSong()
        {
            clubPalette++;
            Save.clubHype = Mathf.Min(1, Save.clubHype + 0.2f);
            NpcLine(Club.Dj, new[] { "This one's for you!", "Say less. Here we go!", "Ooh, good pick. Let's get loud!", "Coming right up. Hands up!" }[UnityEngine.Random.Range(0, 4)], 3f);
            Cheer(6);
        }

        /// A few people on the floor throw their hands up and cheer.
        void Cheer(int count)
        {
            if (clubRoom == null) return;
            for (int i = 0; i < count; i++)
            {
                var d = Club.Dancers[UnityEngine.Random.Range(0, Club.Dancers.Count)];
                if (d == null || !d.gameObject.activeInHierarchy) continue;
                d.Play("victory", true);
                StartCoroutine(BackToIdle(d, UnityEngine.Random.Range(1.6f, 2.6f)));
            }
        }

        IEnumerator BackToIdle(Avatar a, float wait)
        {
            yield return new WaitForSeconds(wait);
            if (a != null) a.Play("idle");
        }

        string LouLine() =>
            Save.club ? "Line's around the block, boss. Good night for us." :
            !ClubOpen ? "Doors open at nine. Come back looking sharp." :
            !CanBuy(Save, Save.clubCover) ? "Cover's $" + Save.clubCover + ". Come back when you've got it." :
            new[] { "You're on the list. Twenty at the door.", "Kaia's spinning tonight. It's packed in there.", "Behave and we're friends." }[UnityEngine.Random.Range(0, 3)];

        string NikkiLine() =>
            new[] { "Slammed tonight. I'm not complaining, tips are great.", "Rico says the new speakers rattle the bottles. I love it.", "You see the guy in VIP? Ordered six bottles of the cheap stuff.", "If Kaia plays one more remix of that song, I'm quitting. Kidding." }[UnityEngine.Random.Range(0, 4)];

        string KaiaLine() =>
            Save.club ? "Boss! You want to hop on after this track?" : new[] { "Thanks! Request something, I take requests.", "Been spinning since I was fifteen. This crowd's the best in Maple City.", "Stay till four. The last hour's my favorite." }[UnityEngine.Random.Range(0, 3)];

        string RicoLine() =>
            Save.club ? "Numbers look good, boss. Weekends are where we make it. Book a headliner on a Friday." :
            "I've run this place nine years. The owner wants out. $" + ClubPrice.ToString("N0") + " and Club Nova is yours, staff, sound and all.";

        // ---------- Selling to the party crowd (after dark only) ----------

        float ClubRisk(bool lounge = false) => Mathf.Clamp01(BustRisk() * ((lounge ? Save.lounge : Save.club) ? 0.35f : 0.6f) + (lounge ? 0.05f : 0.03f));
        int ClubBuyersLeft => 6 - (Save.clubSoldNight == NightId ? Save.clubSold : 0);

        void OpenClubSales(bool lounge = false)
        {
            if (!Save.dealOn) return;
            bool own = lounge ? Save.lounge : Save.club;
            float mult = lounge ? 1.6f : 1.35f;
            int shown = 0; for (int q = 0; q < Goods.Length; q++) if (!GoodLocked(q) && !BulkOnly(q)) shown++;
            Hud.OpenModal(lounge ? "The high rollers" : "The party crowd", new Vector2(1100, Mathf.Max(600, 150 + (shown + 1) / 2 * 104)), out var body);
            int left = ClubBuyersLeft;
            float risk = ClubRisk(lounge);
            var sum = Ui.Label("Sum", body, left + " buyers left tonight  ·  they pay " + Mathf.RoundToInt((mult - 1) * 100) + "% over street  ·  " + Mathf.RoundToInt(risk * 100) + "% chance security spots you" + (own ? " (your staff looks away)" : ""), 21, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1060, 30));
            int row = 0;
            for (int g = 0; g < Goods.Length; g++)
            {
                if (GoodLocked(g) || BulkOnly(g)) continue;
                int good = g;
                int price = Mathf.RoundToInt(StreetPrice(g, You.transform.position) * mult);
                var card = Hud.Card("Good", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((row % 2) * 540, -44 - (row / 2) * 104), new Vector2(520, 94));
                var n = Ui.Label("Name", card.transform, Goods[g].name + "  ·  " + Save.dealStock[g] + " on you", 23, Color.white, true, TextAnchor.UpperLeft);
                Ui.Stretch(n.rectTransform, 18, 200, 10, 46);
                var p = Ui.Label("Price", card.transform, "$" + price + " a bag", 20, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Stretch(p.rectTransform, 18, 200, 50, 8);
                bool ok = Save.dealStock[g] > 0 && left > 0;
                var b = Hud.Pill(card.transform, ok ? "Sell 1" : left <= 0 ? "No buyers" : "None left", ok ? Hud.Mint : new Color(1, 1, 1, 0.06f), ok ? Hud.Ink : Hud.Muted, 21, () => { if (ok) ClubSell(good, price, lounge); });
                Ui.Place((RectTransform)b.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(170, 58));
                row++;
            }
        }

        void ClubSell(int g, int price, bool lounge = false)
        {
            if (Save.clubSoldNight != NightId) { Save.clubSoldNight = NightId; Save.clubSold = 0; }
            Save.dealStock[g]--;
            Save.clubSold++;
            if (UnityEngine.Random.value < ClubRisk(lounge))
            {
                Save.heat = Mathf.Min(100, Save.heat + 8);
                Hud.CloseModal();
                Sfx("ui_error_004", 0.6f);
                if (lounge)
                {
                    if (Save.lounge) Toast("Vivian took the bag off you. \"Not in my lounge, even if it's yours.\" Heat +8.", true);
                    else { Save.loungeBan = NightId; Toast("Security caught you. They took the bag and walked you out for the night. Heat +8.", true); LeaveLounge(); }
                    return;
                }
                if (Save.club)
                {
                    NpcLine(Club.Bouncer, "Boss. Not in here. People talk.", 3.5f);
                    Toast("Dre caught you and took the bag. Heat +8. Careful in your own club.", true);
                }
                else
                {
                    Save.clubBan = NightId;
                    Toast("Security caught you dealing. They took the bag and threw you out for the night. Heat +8.", true);
                    LeaveClub();
                    NpcLine(lou, "Out. Don't come back tonight.", 3f);
                }
                return;
            }
            DirtyEarn(price);
            Save.dealSales++;
            Save.heat = Mathf.Min(100, Save.heat + 2);
            Sfx("impactTin_medium_001", 0.4f);
            Toast("Sold " + Goods[g].name.ToLower() + (lounge ? " to a big tipper in a suit" : " to a guy in a sequin jacket") + ". +$" + price + " dirty.");
            Hud.CloseModal();
            OpenClubSales(lounge);
        }

        // ---------- Every frame ----------

        void ClubTick()
        {
            if (clubBeat == null) return;
            bool open = ClubOpen;
            float hour = Save.minute / 60f;
            bool night = hour >= 19.5f || hour < 5.5f;

            // The take lands at 4 AM.
            if (Save.club && Save.minute >= 4 * 60 && Save.clubPaidDay != Save.day) ClubPayout();

            // Street side: neon, lights, Lou and the line.
            bool lit = night;
            if (lit != clubLitShown)
            {
                clubLitShown = lit;
                foreach (var l in Town.ClubLights) l.enabled = lit;
                for (int i = 0; i < Town.ClubNeon.Count; i++)
                {
                    var r = Town.ClubNeon[i];
                    if (r == null) continue;
                    if (!lit) { if (r.sharedMaterial != Town.ClubNeonOff) { neonOn[r] = r.sharedMaterial; r.sharedMaterial = Town.ClubNeonOff; } }
                    else if (neonOn.TryGetValue(r, out var m)) r.sharedMaterial = m;
                }
            }
            if (open != clubOpenShown)
            {
                clubOpenShown = open;
                if (lou != null) lou.gameObject.SetActive(open || hour >= 20.5f);
                for (int i = 0; i < clubLine.Count; i++) clubLine[i].gameObject.SetActive(open && (hour >= 21 || hour < 1.5f));
            }

            // Music: loud inside, a muffled thump on the street.
            var me = MePos;
            float street = Vector3.Distance(new Vector3(me.x, 0, me.z), Town.ClubDoor);
            float street2 = Vector3.Distance(new Vector3(me.x, 0, me.z), Town.LoungeDoor);
            bool nearLounge = street2 < street;
            clubBeat.Tempo = InLounge || (!InClub && nearLounge) ? 96 : 124;
            clubBeat.Smooth = clubBeat.Tempo < 100;
            if (InClub && open) clubBeat.Set(0.34f, 0);
            else if (InLounge && open) clubBeat.Set(0.3f, 0);
            else if (ShopIn == null && open && Mathf.Min(street, street2) < 34) clubBeat.Set(0.2f * (1 - Mathf.Min(street, street2) / 34f), 0.92f);
            else clubBeat.Set(0, 0.9f);

            if (!InClub) { if (clubRoom != null && clubRoom.CrowdRoot.gameObject.activeSelf) clubRoom.CrowdRoot.gameObject.SetActive(false); if (!InLounge) youGroove.Now = Groove.Mode.Off; return; }

            // Inside.
            Save.clubHype = Mathf.MoveTowards(Save.clubHype, 0, Time.deltaTime * 0.004f);
            Groove.Hype = open ? 0.25f + 0.75f * Save.clubHype : 0;
            if (Club.CrowdRoot.gameObject.activeSelf != open) Club.CrowdRoot.gameObject.SetActive(open);
            Club.Dj.gameObject.SetActive(open);
            int want = open ? Mathf.Clamp(Mathf.RoundToInt(Club.Dancers.Count * Mathf.Clamp(ClubFactor(NightId) / 1.6f, 0.45f, 1f)), 8, Club.Dancers.Count) : 0;
            if (want != clubShown)
            {
                clubShown = want;
                for (int i = 0; i < Club.Dancers.Count; i++) Club.Dancers[i].gameObject.SetActive(i < want);
            }
            ClubLights(open);
            YouDance(open);

            // Now and then someone near you says something.
            clubChatter -= Time.deltaTime;
            if (open && clubChatter <= 0)
            {
                clubChatter = UnityEngine.Random.Range(9f, 18f);
                Avatar near = null; float best = 4.5f;
                foreach (var a in Club.Dancers)
                {
                    if (a == null || !a.gameObject.activeInHierarchy) continue;
                    float d = Vector3.Distance(a.transform.position, You.transform.position);
                    if (d < best) { best = d; near = a; }
                }
                if (near != null) NpcLine(near, ClubChatter(), 2.6f);
            }
        }

        readonly Dictionary<Renderer, Material> neonOn = new Dictionary<Renderer, Material>();

        string ClubChatter() => new[]
        {
            "I love this song!", "Kaia never misses.", "One more and I'm going home. Okay two.", "Who's got the VIP table?",
            "My feet hurt but I don't care!", "Did you see that light show?", "Let's go!", "This place is packed tonight.",
            "Best club in Maple City, no contest.", "Wait for the drop!",
        }[UnityEngine.Random.Range(0, 10)];

        void ClubLights(bool open)
        {
            float t = Time.time;
            float beatF = Groove.Beat;
            int beat = Mathf.FloorToInt(beatF);
            float onBeat = Mathf.Pow(Mathf.Abs(Mathf.Cos(beatF * Mathf.PI)), 3);
            var c = Club;
            foreach (var l in c.HouseLights) l.intensity = open ? 0.45f : 1.1f;
            if (!open)
            {
                if (clubBeatShown != -2)
                {
                    clubBeatShown = -2;
                    foreach (var r in c.FloorTiles) r.sharedMaterial = c.FloorColors[1];
                    foreach (var m in c.FloorColors) Shapes.SetColor(m, Color.Lerp(Color.black, m.color, 0.25f));
                    foreach (var l in c.MovingLights) l.enabled = false;
                    foreach (var z in c.Lasers) z.gameObject.SetActive(false);
                    foreach (var m in c.WallPanels) Shapes.SetColor(m, Shapes.Hex("#1A1030"));
                    Shapes.SetColor(c.DeckGlow, Shapes.Hex("#2A1A44"));
                }
                return;
            }
            if (clubBeatShown == -2) { foreach (var l in c.MovingLights) l.enabled = true; ResetFloorColors(); }
            // Floor: a new pattern every 16 beats, stepping on every beat.
            if (beat != clubBeatShown)
            {
                clubBeatShown = beat;
                int pattern = (beat / 16 + clubPalette) % 4;
                for (int i = 0; i < c.FloorTiles.Count; i++)
                {
                    var cell = c.TileCells[i];
                    int x = cell.x, z = cell.y, idx;
                    switch (pattern)
                    {
                        case 0: idx = x + z + beat; break;                                                   // diagonal wave
                        case 1: idx = ((x + z + beat) % 2 == 0 ? 0 : 2) + (beat / 4); break;                 // checker flash
                        case 2: idx = Mathf.RoundToInt(Mathf.Sqrt((x - 4.5f) * (x - 4.5f) + (z - 3.5f) * (z - 3.5f))) - beat; break;   // rings
                        default: idx = (x == beat % 10 || z == beat % 8) ? 4 : 1 + (beat / 8) % 2; break;   // chase
                    }
                    idx = ((idx + clubPalette) % c.FloorColors.Count + c.FloorColors.Count) % c.FloorColors.Count;
                    c.FloorTiles[i].sharedMaterial = c.FloorColors[idx];
                }
                // The moving heads change color every bar.
                if (beat % 4 == 0)
                    for (int i = 0; i < c.MovingLights.Count; i++)
                        c.MovingLights[i].color = Color.HSVToRGB(((beat / 4) * 0.13f + i * 0.25f + clubPalette * 0.17f) % 1f, 0.8f, 1);
                bool lasers = (beat / 32) % 2 == 1 || Save.clubLights;
                foreach (var z in c.Lasers) if (z.gameObject.activeSelf != lasers) z.gameObject.SetActive(lasers);
            }
            for (int i = 0; i < c.MovingLights.Count; i++)
            {
                var l = c.MovingLights[i];
                var dir = new Vector3(Mathf.Sin(t * 0.7f + i * 1.7f) * 0.55f, -1, Mathf.Cos(t * 0.9f + i * 2.3f) * 0.5f);
                l.transform.rotation = Quaternion.LookRotation(dir);
                l.intensity = 2.4f + 2.0f * onBeat;
            }
            for (int k = 0; k < c.Lasers.Count; k++)
                c.Lasers[k].rotation = Quaternion.Euler(9 + 6 * Mathf.Sin(t * 1.3f + k), 180 + (k - 2.5f) * 13 + 22 * Mathf.Sin(t * 0.6f + k * 0.3f), 0);
            if (c.MirrorBall != null) c.MirrorBall.Rotate(0, 35 * Time.deltaTime, 0, Space.World);
            for (int p = 0; p < c.WallPanels.Count; p++)
            {
                float h = (t * 0.06f + p * 0.07f + clubPalette * 0.17f) % 1f;
                float v = 0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos((beatF - p * 0.1f) * Mathf.PI)), 4);
                Shapes.SetColor(c.WallPanels[p], Color.HSVToRGB(h, 0.85f, v));
            }
            Shapes.SetColor(c.DeckGlow, Color.HSVToRGB((t * 0.05f + 0.75f) % 1f, 0.8f, 0.6f + 0.4f * onBeat));
            Shapes.SetColor(c.StripGlow, Color.HSVToRGB((t * 0.03f + 0.8f) % 1f, 0.75f, 0.9f));
        }

        void ResetFloorColors()
        {
            string[] hex = { "#FF2E88", "#7B2CFF", "#2EC5FF", "#16E0A0", "#FFB020", "#FF4D2E" };
            for (int i = 0; i < Club.FloorColors.Count; i++) Shapes.SetColor(Club.FloorColors[i], Shapes.Hex(hex[i]));
        }

        /// While you dance or DJ, your body moves to the beat too.
        void YouDance(bool open)
        {
            var j = You.Current;
            bool doing = open && j != null && j.Step == Sim.Job.Phase.Do;
            var mode = Groove.Mode.Off;
            if (doing && j.Thing == Club.Floor) mode = Groove.Mode.Dance;
            else if (doing && j.Thing == kaiaThing && j.Act.Name.StartsWith("DJ")) mode = Groove.Mode.Dj;
            if (mode != youGroove.Now)
            {
                youGroove.Restart();
                youGroove.Now = mode;
                youGroove.Style = UnityEngine.Random.Range(0, 6);
                youGroove.Energy = 1.1f;
                youGroove.TurnBody = false;
                // Dancing with someone: the nearest dancer turns to you.
                if (partner != null) { var pg = partner.GetComponent<Groove>(); if (pg != null) pg.Face = Club.DjSpot; partner = null; }
                if (mode == Groove.Mode.Dance && j.Act.Name == "Dance with someone")
                {
                    float best = 3.5f;
                    foreach (var a in Club.Dancers)
                    {
                        if (a == null || !a.gameObject.activeInHierarchy) continue;
                        float d = Vector3.Distance(a.transform.position, You.transform.position);
                        if (d < best) { best = d; partner = a; }
                    }
                    if (partner != null)
                    {
                        var pg = partner.GetComponent<Groove>();
                        if (pg != null) pg.Face = You.transform.position;
                        var to = partner.transform.position - You.transform.position; to.y = 0;
                        if (to.sqrMagnitude > 0.01f) You.transform.rotation = Quaternion.LookRotation(to);
                        NpcLine(partner, new[] { "Okay, show me what you got!", "Ha! Nice moves!", "Let's go!" }[UnityEngine.Random.Range(0, 3)], 2.5f);
                    }
                }
            }
        }

        // ---------- Side hustles card ----------

        void NightlifeCard(RectTransform body)
        {
            string lines = Save.club
                ? "You own it. " + Save.clubNights + " nights, $" + Save.clubTotal.ToString("N0") + " all time.\nLast night: " + Save.clubLastGuests + " guests, $" + Save.clubLast.ToString("N0") + ".\nCover $" + Save.clubCover + ". The take lands at 4 AM."
                : "Maple City's hottest club, on Hillcrest Road. Open 9 PM to 4 AM, $" + Save.clubCover + " cover. Rico the manager will sell it for $" + ClubPrice.ToString("N0") + ".";
            var buttons = new List<(string, bool, Action)>();
            if (Save.club) buttons.Add(("Run the club", true, () => { Hud.CloseModal(); OpenClubOffice(); }));
            buttons.Add(("Take me there", true, () => { Hud.CloseModal(); SetWaypoint(Town.ClubStand, "Club Nova"); }));
            HustleCard(body, 0, "Club Nova", "lights", "#C13BFF", lines, buttons);
            LoungeCard(body);
        }

        // ---------- Screenshot tour ----------

        IEnumerator ClubShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            if (InCar) ExitCar();
            if (ShopIn != null) ShopIn = null;
            You.ResetAll(); You.Grid = null;
            Save.wanted = 0; Save.day = 5; Save.minute = 22 * 60 + 30;
            Save.money = 120000; Save.club = false; Save.dealOn = true; Save.heat = 20;
            for (int g = 0; g < 3; g++) Save.dealStock[g] = Mathf.Max(Save.dealStock[g], 6);
            Rig.Bounds = Town.CamBounds;
            // Outside at night: neon, the line and Lou.
            You.Place(Town.ClubStand + new Vector3(-3, 0, 2.5f), 180);
            Cam(Town.ClubStand + new Vector3(0, 2, -2), 200, 18, 16);
            yield return snap("184-club-outside", 3.5f);
            Cam(Town.ClubStand + new Vector3(0, 3, -3), 160, 30, 30);
            yield return snap("185-club-street", 2.0f);
            // Inside, packed.
            EnterClub();
            Hud.CloseModal();
            yield return snap("186-club-inside", 3.5f);
            Cam(Club.Center + new Vector3(0, 0, 1), 0, 34, 15);
            yield return snap("187-club-floor", 2.0f);
            Cam(Club.O + new Vector3(3.6f, 0, 9.5f), 250, 24, 9);
            yield return snap("188-club-bar", 2.0f);
            Cam(Club.O + new Vector3(13, 0, 14.5f), 0, 20, 9);
            yield return snap("189-club-dj", 2.0f);
            // You dancing.
            var dance = Club.Floor.Get("Dance");
            You.Place(Club.Floor.Stand, 0);
            You.Enqueue(Club.Floor, dance);
            Cam(Club.Floor.Stand + new Vector3(0, 0, 0.6f), 160, 24, 6.5f);
            yield return snap("190-club-you-dance", 3.0f);
            You.ResetAll();
            // VIP.
            Cam(Club.O + new Vector3(23.5f, 0, 12), 90, 30, 9);
            yield return snap("191-club-vip", 2.0f);
            // Buy it and run it.
            BuyClub();
            OpenClubOffice();
            yield return snap("192-club-office", 1.5f);
            Hud.CloseModal();
            OpenClubSales();
            yield return snap("193-club-sales", 1.2f);
            Hud.CloseModal();
            hustlePage = 4;
            OpenHustles();
            yield return snap("194-club-hustles", 1.2f);
            Hud.CloseModal();
            hustlePage = 0;
            LeaveClub();
        }
    }
}
