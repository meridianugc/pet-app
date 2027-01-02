using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The after-dark side hustle: buy from Vic behind the old shed in Maple Park, meet
    /// buyers who text you around town, and watch your heat. Too much heat and Maple
    /// Police bust you: fines, lost stock, and a cop loses their badge.
    public partial class Life
    {
        static readonly (string name, int buy, int sell, string color)[] Goods =
        {
            ("Weed", 40, 90, "#5BAA6E"),
            ("Shrooms", 60, 140, "#C98F5E"),
            ("Molly", 90, 220, "#8E6CDE"),
            ("Pills", 70, 170, "#4FA3FF"),
            ("Cocaine", 180, 420, "#8FA3BF"),
            ("Heroin", 220, 520, "#B5654A"),
            // The big-money tier (all in-game fiction). Margins per bag: heroin $300,
            // Crystal $460, Velvet $900, Halo $1,700 (and Halo comes in off the plane at 45%).
            ("Crystal", 280, 740, "#5FD3E6"),
            ("Velvet", 480, 1380, "#C2185B"),
            ("Halo", 760, 2460, "#F2C94C"),
        };
        public const int GoodsN = 9;
        const int Crystal = 6, Velvet = 7, Halo = 8;
        static readonly string[] GoodTag = { "Least heat", "", "Good money", "Steady buyers", "High heat", "Most heat (street)", "Big margins", "Bulk orders only", "Plane only, bulk only" };
        /// Pills, cocaine and heroin open up once you've got a crew; Crystal once you own a
        /// block, Velvet at Kingpin, and Halo only flies in with Los Halcones.
        bool GoodLocked(int g) => LockWhy(g) != null;
        string LockWhy(int g) =>
            g >= 3 && DealRank < 1 ? "Unlocks at Crew rank" :
            g == Crystal && DealRank < 2 ? "Unlocks when you own a block" :
            g == Velvet && DealRank < 3 ? "Unlocks at Kingpin" :
            g == Halo && !Save.cartel ? "Only Los Halcones fly it in" : null;
        /// Halo never sits in Vic's shed: you order it from the plane.
        static bool PlaneOnly(int g) => g == Halo;
        static readonly Vector3 VicAt = new Vector3(-72f, 0, -101f);
        static readonly string[] BuyerNames = { "Jax", "Remy", "Kit", "Dee", "Zane", "Lou", "Mags", "Sly", "Bo", "Nico" };

        Avatar vic, buyer;
        Thing vicThing, buyerThing, shedThing;
        GameObject vicSpot;
        Light vicLamp;
        int buyerSpot = -1, buyerGood, buyerQty, buyerPay;
        long buyerUntil;
        float textClock, textNext = 30;
        string buyerKey = "buyer";
        int textCount;

        static bool NightOut(int minute) => minute >= 20 * 60 || minute < 3 * 60;

        void SetUpNight()
        {
            ClearTrees(VicAt, 7f);
            vicSpot = new GameObject("Old shed");
            vicSpot.transform.SetParent(Town.transform, false);
            vicSpot.transform.position = VicAt;
            var brick = Shapes.Mat(Shapes.Hex("#7A4E3A"), 0.15f);
            var dark = Shapes.Mat(Shapes.Hex("#2C2F36"), 0.3f);
            Shapes.Box(vicSpot.transform, new Vector3(0, 1.4f, -2.2f), new Vector3(5.0f, 2.8f, 2.4f), brick, "Shed");
            Shapes.Box(vicSpot.transform, new Vector3(0, 2.9f, -2.2f), new Vector3(5.4f, 0.2f, 2.8f), dark, "Roof");
            Shapes.Box(vicSpot.transform, new Vector3(1.2f, 1.0f, -0.98f), new Vector3(1.0f, 2.0f, 0.06f), Shapes.Mat(Shapes.Hex("#4A5A3C"), 0.3f), "Door");
            for (int i = 0; i < 4; i++)
                Shapes.Box(vicSpot.transform, new Vector3(-1.6f + i * 0.4f, 1.2f + (i % 2) * 0.3f, -0.97f), new Vector3(0.36f, 0.24f, 0.02f), Shapes.Mat(Shapes.Hex(i % 2 == 0 ? "#E86BA0" : "#3FA8A0"), 0.2f), "Graffiti");
            Town.Dumpsters.Add(VicAt + new Vector3(-2.9f, 0, -0.4f));
            var bin = Shapes.RoundedBox(vicSpot.transform, new Vector3(-2.9f, 0.6f, -0.4f), new Vector3(1.6f, 1.2f, 1.0f), Shapes.Mat(Shapes.Hex("#2F5E3A"), 0.4f), "Dumpster", false, 0.04f);
            Shapes.Box(bin.transform, new Vector3(0, 0.52f, 0), new Vector3(1.04f, 0.06f, 1.06f), dark, "Lid");
            Shapes.Box(vicSpot.transform, new Vector3(2.4f, 1.6f, -0.2f), new Vector3(0.1f, 3.2f, 0.1f), dark, "Lamp post");
            Shapes.Ball(vicSpot.transform, new Vector3(2.4f, 3.25f, -0.2f), 0.18f, Shapes.Glow(Shapes.Hex("#FFB35A")), "Bulb");
            vicLamp = new GameObject("Lamp").AddComponent<Light>();
            vicLamp.transform.SetParent(vicSpot.transform, false);
            vicLamp.transform.localPosition = new Vector3(2.4f, 3.0f, -0.2f);
            vicLamp.type = LightType.Point; vicLamp.range = 9; vicLamp.intensity = 1.4f; vicLamp.color = Shapes.Hex("#FFB35A"); vicLamp.shadows = LightShadows.None;
            Town.Solids.Add(new Rect(VicAt.x - 2.6f, VicAt.z - 3.5f, 5.2f, 2.6f));
            Town.Solids.Add(new Rect(VicAt.x - 3.7f, VicAt.z - 0.9f, 1.6f, 1.0f));

            vic = Avatar.Spawn(Town.transform, "Casual_Bald", 4, 0, 1, 1, "Vic");
            vic.transform.position = VicAt + new Vector3(0.2f, 0, 0.1f);
            vic.transform.rotation = Quaternion.Euler(0, 0, 0);   // back to the shed, facing the path
            vic.Play("idle", false, true);
            var col = vic.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            vicThing = vic.gameObject.AddComponent<Thing>();
            vicThing.Id = "vic"; vicThing.Title = "Vic";
            vicThing.Stand = VicAt + new Vector3(0.2f, 0, 1.4f); vicThing.Face = 180;   // in the open, not against the shed wall
            vicThing.Add(new Act { Name = "Buy stock", Minutes = 0, Line = "What have you got?", OnDone = l => l.OpenVic() });
            vicThing.Add(new Act { Name = "Ask Vic for advice", Minutes = 5, Main = Need.Social, Gain = 20, OnDone = l => l.Toast("Vic: \"" + l.VicAdvice() + "\"") });
            vic.gameObject.SetActive(false);
            // The shed itself: tap it any time of day to buy stock (Vic leaves it inside).
            var shedGo = new GameObject("Shed thing");
            shedGo.transform.SetParent(vicSpot.transform, false);
            var shedBox = shedGo.AddComponent<BoxCollider>();
            shedBox.center = new Vector3(0, 1.5f, -2.2f); shedBox.size = new Vector3(5.2f, 3.0f, 2.6f);
            shedThing = shedGo.AddComponent<Thing>();
            shedThing.Id = "shed"; shedThing.Title = "Old shed";
            shedThing.Stand = VicAt + new Vector3(1.2f, 0, 0.5f); shedThing.Face = 180;   // at the shed door
            shedThing.Add(new Act { Name = "Buy stock", Minutes = 0, Line = "Let's see what Vic left.", Blocked = s => !s.dealOn ? "Get Vic's number in the Hustles app first" : null, OnDone = l => l.OpenVic() });
            Town.Pins.Add((new Vector2(VicAt.x, VicAt.z), Shapes.Hex("#5E4B8B"), "Old shed"));
        }

        string VicAdvice() =>
            Save.heat >= 70 ? "The cops are watching you. Lay low for a few days." :
            Save.heat >= 40 ? "Don't get greedy. Space out your deals." :
            Save.dealSales == 0 ? "Buyers text you any time. Meet them, hand it over, walk away. Keep it quiet." :
            Save.kingpinMode ? "You don't need me anymore, boss. The plane's your supplier now." :
            DealRank >= 3 ? "Velvet's the money now. And if Los Halcones trust you, Halo. That's millions." :
            DealRank >= 2 ? "Crystal pays way better than heroin. Sell it in bulk, not bag by bag." :
            DealRank >= 1 ? "Cocaine and heroin pay the most for now. They also bring the most heat." : "Molly pays best, but it draws the most heat.";

        void NightTick(float minutes)
        {
            bool out_ = NightOut((int)Save.minute);
            if (vic != null && vic.gameObject.activeSelf != Save.dealOn) vic.gameObject.SetActive(Save.dealOn);   // Vic deals any hour now
            CrewTick(out_);
            Town.SolidSwitchTick();
            SmuggleTick();
            ClientsTick();
            HeistTick();
            RaidSceneTick(); VaultUpsTick(Time.deltaTime);
            FavorTick();
            CornersTick();
            CornerRunnersTick(minutes);
            BlockStallTick(minutes);
            EmpireTick();
            StashTick();
            DoorTick(minutes, true);   // buyers come any time of day
            FlatsTick(out_);
            ScannerTick();
            DoorCamTick();
            if (vicLamp != null) vicLamp.intensity = darkness > 0.3f ? 1.4f + Mathf.Sin(Time.time * 23) * 0.25f * (UnityEngine.Random.value > 0.92f ? 1 : 0) : 0;
            if (!Save.dealOn) return;
            if (buyer != null && Now > buyerUntil)
            {
                Toast(BuyerNames[buyerSpot % BuyerNames.Length] + " stopped waiting and left.");
                ClearBuyer();
            }
            if (buyer != null && !buyerGreeted && (buyer.transform.position - You.transform.position).magnitude < 4) { buyerGreeted = true; NpcLine(buyer, Lines.BuyerHello()); }
            if (buyer != null || Stock() == 0 || Inside || Save.kingpinMode) return;
            buyerGreeted = false;
            textClock += Time.deltaTime;   // seconds of play (fast-forward speeds it up)
            if (textClock < textNext) return;
            textClock = 0;
            textNext = Save.openShop ? UnityEngine.Random.Range(18f, 40f) : UnityEngine.Random.Range(70f, 150f);
            NewBuyer();
        }

        bool buyerGreeted;
        string buyerWho;

        int Stock() { int n = 0; foreach (var s in Save.dealStock) n += s; return n; }

        void NewBuyer()
        {
            if (PartnerAround) return;   // texts wait until you're on your own
            var have = new List<int>();
            for (int g = 0; g < Goods.Length; g++) if (Save.dealStock[g] > 0 && !BulkOnly(g)) have.Add(g);
            if (have.Count == 0) return;   // only bulk product left: no corner sale
            // Half the texts come from regulars, who want their usual and tip by loyalty.
            buyerClient = forcedClient >= 0 ? forcedClient : PickClient();
            if (buyerClient >= 0 && (Save.dealStock[Save.clients[buyerClient].fav] <= 0 || BulkOnly(Save.clients[buyerClient].fav))) buyerClient = forcedClient >= 0 ? -1 : -1;
            if (forcedClient >= 0 && buyerClient < 0) return;
            buyerGood = buyerClient >= 0 ? Save.clients[buyerClient].fav : have[UnityEngine.Random.Range(0, have.Count)];
            buyerQty = Mathf.Min(Save.dealStock[buyerGood], UnityEngine.Random.Range(1, 4) + (buyerClient >= 0 && Save.clients[buyerClient].loyalty >= 70 ? 2 : 0));
            buyerSpot = UnityEngine.Random.Range(0, RideSpots.Length);
            string who = buyerClient >= 0 ? Save.clients[buyerClient].name : BuyerNames[UnityEngine.Random.Range(0, BuyerNames.Length)];
            var at = RideSpots[buyerSpot].at;
            buyerPay = buyerQty * Mathf.RoundToInt(StreetPrice(buyerGood, at) * UnityEngine.Random.Range(0.9f, 1.15f) * ClientTip(buyerClient));
            buyerWho = who;
            RollSting();
            if (buyerSting || (buyerTells & 4) != 0) buyerPay = buyerQty * Mathf.RoundToInt(StreetPrice(buyerGood, at) * UnityEngine.Random.Range(1.0f, 1.2f));
            buyer = Avatar.Spawn(Town.transform, Avatar.Bodies[UnityEngine.Random.Range(0, Avatar.Bodies.Length)].model, UnityEngine.Random.Range(0, 6), UnityEngine.Random.Range(0, 8), 1, 0, who);
            buyer.Mirror = true;
            buyer.transform.position = at;
            buyer.transform.rotation = Quaternion.Euler(0, 270, 0);
            buyer.Play("idle", false, true);
            DressSting(buyer);
            var col = buyer.gameObject.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 0.8f, 0); col.height = 1.6f; col.radius = 0.4f;
            buyerThing = buyer.gameObject.AddComponent<Thing>();
            buyerThing.Id = "buyer"; buyerThing.Title = who;
            buyerThing.Stand = at + new Vector3(1.0f, 0, 0); buyerThing.Face = 270;
            buyerThing.Add(new Act { Name = "Make the deal · $" + buyerPay + " · " + Mathf.RoundToInt(BustRisk() * 100) + "% risk", Minutes = 3, Anim = "pickup", Loop = false, Line = "Here you go.", Blocked = s => s.wanted > 0 ? "Not with the police after you" : null, OnDone = l => l.MakeDeal() });
            buyerThing.Add(new Act { Name = "Size them up", Minutes = 0, OnDone = l => l.SizeUp() });
            buyerThing.Add(new Act { Name = "Walk away", Minutes = 1, OnDone = l => { if (l.buyerSting) l.StingDodged(); else l.Toast(who + ": \"Whatever.\""); l.ClientSnubbed(); l.ClearBuyer(); } });
            buyerUntil = Now + 90;
            ShowNightGoal(at);
            Buzz();
            Sfx("ui_confirmation_002", 0.4f);
            string place = RideSpots[buyerSpot].name;
            buyerKey = "buyer" + (++textCount);
            var me = buyer;
            Notify(buyerKey, who, BuyerText(place) + "  $" + buyerPay, "Take me there", () => SetWaypoint(at, who + " at " + place), 5, () => buyer != null && buyer == me, ClearBuyer);
            SetAlt(buyerKey, "Come over", () => InviteBuyer(who));
        }

        void ShowNightGoal(Vector3? at)
        {
            if (rideStage >= 2) return;    // a Hopp ride has the marker
            beacon.SetActive(at != null);
            if (at != null) beacon.transform.position = at.Value;
            Dash.SetTarget(at, Shapes.Hex("#B98CFF"));
        }

        void ClearBuyer()
        {
            if (buyer != null) Destroy(buyer.gameObject);
            buyer = null; buyerThing = null;
            ShowNightGoal(null);
            HideNotice(buyerKey);
        }

        void MakeDeal()
        {
            if (Save.dealStock[buyerGood] < buyerQty) { Toast("You don't have enough left.", true); ClearBuyer(); return; }
            if (buyerSting) { StingBust(); return; }
            Save.dealStock[buyerGood] -= buyerQty;
            float risk = BustRisk();
            if (UnityEngine.Random.value < risk) { ClearBuyer(); Busted(); return; }
            Save.heat = Mathf.Min(100, Save.heat + 6 + buyerGood * 3 + buyerQty + (Save.openShop ? 3 : 0));
            Save.dealSales += buyerQty;
            Save.lastDealDay = Save.day;
            DirtyEarn(buyerPay);
            AfterStreetDeal(buyerGood, buyerQty, buyerWho);
            NpcLine(buyer, Lines.BuyerThanks());
            Toast("Deal done. +$" + buyerPay + " dirty cash   Heat " + Mathf.RoundToInt(Save.heat) + "/100", Save.heat >= 60);
            if (Save.heat >= 60) Hud.Say("I should lay low for a while...", Hud.Coral, 4);
            ClearBuyer();
        }

        /// The police show up for real: officers come running from close by and you're wanted.
        /// Run and break their line of sight to get away, duck inside, ditch the stash, or
        /// get cuffed. Nothing happens to you until they actually catch you.
        /// Tonight's night (a night runs 8 PM to 3 AM, so after midnight it's still yesterday's).
        int NightId => Save.minute < 3 * 60 ? Save.day - 1 : Save.day;
        bool Grace => Save.graceNight == NightId;

        /// The chance a street deal turns into a bust right now. Shown before every deal.
        float BustRisk() => Grace ? 0 : GearRisk((Save.heat - 25) / 120f + (Save.career == "police" ? 0.05f : 0) + (InFlats ? 0.08f : 0) + (Save.dealOn && You != null && Crackdown(You.transform.position) ? 0.08f : 0));

        void Busted()
        {
            Save.busts++;
            // One bust a night: the cops have their hands full until tomorrow, and the heat cools.
            Save.graceNight = NightId;
            Save.heat = Mathf.Min(Save.heat, 30);
            Save.wanted = Mathf.Max(Save.wanted, 1);
            lostFor = 0;
            copClock = 3.5f;
            var me = You.transform.position;
            int made = 0;
            for (int tries = 0; tries < 30 && made < 2; tries++)
            {
                var spot = me + Quaternion.Euler(0, UnityEngine.Random.Range(0, 360f), 0) * Vector3.forward * UnityEngine.Random.Range(7f, 11f);
                if (!Town.Walkable(spot) || !Town.World.Contains(new Vector2(spot.x, spot.z))) continue;
                SpawnFoe(1, spot, 0, 65, false);
                made++;
            }
            Sfx("ui_error_004", 0.8f);
            Buzz();
            string copLine = Lines.Cop();
            Hud.Say("\"" + copLine + "\"", Hud.Coral, 3);
            Voice.Say(copLine, false, 3, 0.85f, 1.05f, 1f, true);
            Toast("Cops! RUN and break their line of sight, or duck inside somewhere. Tap yourself to ditch the stash. If they grab you, you're cuffed.", true);
        }

        void NightNewDay()
        {
            Save.heat = Mathf.Max(0, Save.heat - 12);
            Save.homeHeat = Mathf.Max(0, Save.homeHeat - 15);
            CrewNewDay();
            EmpireNewDay();
            NetworkNewDay();
            SmuggleNewDay();
            MarketNewDay();
            CaseNewDay();
            HeistNewDay();
            CartelNewDay();
            CornersNewDay();
        }

        void OpenVic()
        {
            Hud.OpenModal(vic != null && vic.gameObject.activeSelf ? "Vic" : "Old shed  ·  Vic's stock", new Vector2(1340, 680), out var body);
            var head = Ui.Label("Head", body, (Save.kingpinMode ? "\"Kingpin mode, huh? Plane's cheaper, but I'm here if you're short.\"" : "\"Cash only. Don't make me regret this.\"") + "   ·   Heat " + Mathf.RoundToInt(Save.heat) + "/100   ·   Dirty cash $" + Save.dirty.ToString("N0"), 23, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1200, 32));
            const int cols = 5;
            float w = (1290 - 14 * (cols - 1)) / (float)cols, h = 246;
            for (int g = 0; g < Goods.Length; g++)
            {
                var (name, buy, sell, color) = Goods[g];
                float x = (g % cols) * (w + 14), top = -44 - (g / cols) * (h + 14);
                bool locked = GoodLocked(g) || PlaneOnly(g);
                var card = Hud.Card(name, body, new Color(1, 1, 1, locked ? 0.04f : 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, top), new Vector2(w, h));
                var band = Ui.Panel("Band", card.transform, locked ? new Color(1, 1, 1, 0.07f) : Shapes.Hex(color), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(10, -10), new Vector2(w - 20, 118));
                Hud.Art(band.transform, ActIcons.Card(name, "stash"), new Vector2(-w * 0.2f, 0), 100).color = new Color(1, 1, 1, locked ? 0.35f : 1);
                var title = Ui.Label("Name", band.transform, name, 24, Color.white, true, TextAnchor.MiddleRight);
                Hud.Fit(title, 15);
                Ui.Place(title.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 22), new Vector2(w * 0.46f, 34));
                var worth = Ui.Label("Sells", band.transform, "sells $" + sell.ToString("N0"), 17, new Color(1, 1, 1, 0.85f), true, TextAnchor.MiddleRight);
                Hud.Fit(worth, 12);
                Ui.Place(worth.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, -6), new Vector2(w * 0.46f, 24));
                var bag = Ui.Label("Have", band.transform, "x" + Save.dealStock[g].ToString("N0"), 22, Hud.Gold, true, TextAnchor.MiddleRight);
                Ui.Place(bag.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, -34), new Vector2(w * 0.46f, 28));
                if (locked) Hud.Art(band.transform, ActIcons.Art(PlaneOnly(g) ? "parachute" : "locked"), new Vector2(-w * 0.2f, 0), 58);
                string why = LockWhy(g);
                string info = why != null ? (g < Crystal ? "Move " + CrewAt + " bags to unlock" : why) : PlaneOnly(g) ? "Plane drops only (Network)" : "$" + buy + " a bag";
                var infoL = Ui.Label("Info", card.transform, info, 18, Hud.Muted, true, TextAnchor.MiddleCenter);
                Hud.Fit(infoL, 12);
                Ui.Place(infoL.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -132), new Vector2(w - 24, 46));
                if (PlaneOnly(g)) continue;
                int k = g;
                int small = Save.stash ? 50 : 10;   // the stash house buys in bulk
                int i = 0;
                foreach (var qty in Save.stash ? new[] { 50, 250 } : new[] { 10, 50 })   // stock up for the runners: same price a bag
                {
                    int cost = Mathf.RoundToInt(buy * qty * (Save.stash ? 0.7f : 1f));
                    bool ok = !locked && Save.money + Save.dirty >= cost;
                    var b = Hud.Pill(card.transform, qty + "\n$" + (cost >= 10000 ? (cost / 1000f).ToString("0.#") + "k" : cost.ToString("N0")), ok ? (qty == small ? Hud.Mint : new Color(1, 1, 1, 0.14f)) : new Color(1, 1, 1, 0.06f), ok && qty == small ? Hud.Ink : ok ? Color.white : Hud.Muted, 19, () =>
                    {
                        if (!ok) { Sfx("ui_error_004", 0.4f); return; }
                        PayMixed(cost);
                        Save.dealStock[k] += qty;
                        AddQuality(k, qty, 2);
                        Hud.CloseModal(); OpenVic();
                    });
                    float bw = (w - 30) / 2f;
                    Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(10 + i * (bw + 10), 10), new Vector2(bw, 50));
                    i++;
                }
            }
        }

        void NightCard(RectTransform body)
        {
            string lines = !Save.dealOn
                ? "Risky money, any hour. Buy from Vic behind the old shed in Maple Park, then meet buyers who text you. The more you deal, the more heat you draw from Maple Police."
                : RankNames[DealRank] + "  ·  " + StockLine() + "\nDirty cash $" + Save.dirty.ToString("N0") + "  ·  heat " + Mathf.RoundToInt(Save.heat) + "/100  ·  " + Save.dealSales + " sold" + (Save.busts > 0 ? "  ·  busted " + Save.busts + "x" : "") + "\nVic is at the shed day and night. Maple Outfitters is open to you.";
            var buttons = new List<(string, bool, Action)>();
            if (!Save.dealOn) buttons.Add(("Get Vic's number", true, () => { Save.dealOn = true; Hud.CloseModal(); Toast("Vic: \"Old shed, south end of the park. Any time. And tell Dusty at Maple Outfitters I sent you. You'll want protection.\""); }));
            else
            {
                buttons.Add(("Walk to Vic", true, () => { Hud.CloseModal(); GoTo(vicThing, "Buy stock"); }));
                buttons.Add(("Delete Vic's number", true, () => { Save.dealOn = false; ClearBuyer(); Hud.CloseModal(); Toast("You're out of that game."); }));
            }
            HustleCard(body, 0, "After dark", "lights", "#5E4B8B", lines, buttons);
        }

        // ---------- Screenshot tour ----------

        IEnumerator NightShots(Func<string, float, IEnumerator> snap)
        {
            void Cam(Vector3 focus, float yaw, float pitch, float dist) { Rig.Mode = CameraRig.View.Overview; Rig.FollowTarget = null; Rig.Focus = focus; Rig.Yaw = yaw; Rig.Pitch = pitch; Rig.Distance = dist; }
            Hud.CloseModal();
            You.ResetAll();
            if (InCar) ExitCar();
            Save.day = 3; Save.minute = 22 * 60;
            Save.money = 30000; Save.dealOn = true; Save.heat = 20;
            NightTick(0);
            You.Place(vicThing.Stand, 180);
            Cam(VicAt + new Vector3(0, 1, -1), 200, 24, 8f);
            yield return snap("76-vic", 3f);
            OpenVic();
            yield return snap("77-vic-stock", 1.2f);
            Hud.CloseModal();
            Save.dealStock = new[] { 3, 2, 1, 0, 0, 0, 0, 0, 0 };
            NewBuyer();
            var at = RideSpots[buyerSpot].at;
            You.Place(buyerThing.Stand, 270);
            Cam(at + Vector3.up, 160, 26, 8f);
            yield return snap("78-buyer", 2.5f);
            ClearBuyer();
            Busted();
            Cam(You.transform.position + Vector3.up, 160, 34, 14f);
            yield return snap("79-busted", 2.5f);
            Hud.CloseModal();
            Save.wanted = 0;
            Save.dealOn = false; Save.busts = 0; Save.heat = 0; Save.billsDue = 0; Save.career = "";
            NightTick(0);
        }
    }
}
