using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The street side of the phone: Stash, Crew, Runners and Kingpin are four pages side by side, with the
    /// same four pictures across the top of each, so any of them is one tap from the others.
    public partial class Life
    {
        void StreetTabs(RectTransform body, int on)
        {
            int out_ = 0; foreach (var c in Save.corners) out_ += CornerWorkers(c);
            var tabs = new (string name, string icon, int n, Action open)[]
            {
                ("Stash", "herb", 0, OpenStreetApp), ("Crew", "smiling-face-with-sunglasses", Save.runners + Save.dealerNames.Count, OpenCrewApp),
                ("Runners", "man-running", out_, () => OpenRunners()), ("Kingpin", "crown", 0, OpenKingpin),
            };
            const float w = 176, gap = 10;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool cur = i == on; var t = tabs[i]; var b = Box(body, 350 + i * (w + gap), -92, w, 72, cur ? Hud.Mint : Panel2, () => { if (!cur) t.open(); }); b.name = "Tab";
                Pic(b.transform, t.icon, 14, 13, 46); Words(b.transform, t.name, 70, 0, w - 76, 72, 23, cur ? Hud.Ink : Color.white);
                if (t.n > 0) { var dot = Ui.Panel("N", b.transform, cur ? Hud.Ink : Hud.Mint, true); dot.type = Image.Type.Simple; dot.raycastTarget = false; Ui.Place(dot.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(4, 6), new Vector2(32, 32)); Ui.Stretch(Ui.Label("N", dot.transform, t.n.ToString(), 17, cur ? Color.white : Hud.Ink, true).rectTransform); }
            }
        }

        // ---------- Crew ----------

        static readonly int[] RunnerLoads = { 25, 50, 75, 100, 150, 200 }, DealerLoads = { 100, 150, 200, 300, 400, 600 };
        static int StepLoad(int[] loads, int now, int dir)
        {
            int i = 0; for (int k = 0; k < loads.Length; k++) if (loads[k] <= now) i = k;
            return loads[Mathf.Clamp(i + dir, 0, loads.Length - 1)];
        }

        /// Everyone who works for you, by face: runners on top, dealers under them.
        void OpenCrewApp()
        {
            var body = PhonePage("Crew", "smiling-face-with-sunglasses"); StreetTabs(body, 1);
            const float cw = 326, gap = 14; const float ch = (PhoneH - gap) / 2;
            void Person(int col, int row, string name, string job, string line, string color, string icon, string button, bool can, Action go)
            {
                var c = Box(body, col * (cw + gap), row * (ch + gap), cw, ch, Panel1); CrewFace(c.transform, 20, 20, 128, name, color);
                Words(c.transform, name, 164, 26, cw - 176, 46, 32, Color.white); Words(c.transform, job, 164, 72, cw - 176, 30, 20, row == 0 ? Hud.Mint : Hud.Gold); Words(c.transform, line, 164, 104, cw - 176, 30, 18, Hud.Muted);
                IconButton(c.transform, 16, ch - 100, cw - 32, 84, icon, button, can ? Panel2 : Dim, can ? Color.white : Hud.Muted, go, 22);
            }
            void Spot(int col, int row, string icon, string name, string line, bool can, Action go)
            {
                var c = Box(body, col * (cw + gap), row * (ch + gap), cw, ch, can ? new Color(Hud.Mint.r, Hud.Mint.g, Hud.Mint.b, 0.16f) : Dim, go);
                Pic(c.transform, icon, cw / 2 - 60, 34, 120).color = new Color(1, 1, 1, can ? 1 : 0.4f);
                Words(c.transform, name, 12, 176, cw - 24, 44, 29, can ? Color.white : Hud.Muted, TextAnchor.MiddleCenter); var t = Words(c.transform, line, 16, 222, cw - 32, 64, 20, can ? Hud.Gold : Hud.Muted, TextAnchor.UpperCenter, false); t.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            for (int i = 0; i < 3; i++)
            {
                int k = i; string name = RunnerName(i);
                if (i < Save.runners) { string why = PromoteWhy(); Person(i, 0, name, "Runner", Save.runnerPacks + " bags a day", "#3D5A80", "crown", "Promote · $" + PromotePrice.ToString("N0"), why == null, () => { if (PromoteWhy() is string no) Toast(no + ".", true); else Promote(k); }); }
                else if (Save.dealSales < CrewAt) Spot(i, 0, "locked", "Runner spot", "Sell " + (CrewAt - Save.dealSales) + " more bags to earn a crew", false, () => OpenFrom(OpenCrewApp, () => OpenMarket(0)));
                else if (i == Save.runners) { bool can = Save.money + Save.dirty >= RunnerPrice; Spot(i, 0, "handshake", "Hire " + name, "$" + RunnerPrice + ", then 25% of what they sell", can, () => { if (!can) Toast("You need $" + RunnerPrice + ".", true); else HireRunner(); }); }
                else Spot(i, 0, "man-running", "Open spot", "Hire " + RunnerName(Save.runners) + " first", false, () => Toast("Hire " + RunnerName(Save.runners) + " first."));
            }
            for (int i = 0; i < MaxDealers; i++)
            {
                if (i < Save.dealerNames.Count) Person(i, 1, Save.dealerNames[i], "Dealer", DealerBlock(i), "#6B45C6", "package", Save.dealerPacks + " bags a day", true, OpenDealerPacks);
                // An empty spot says what it takes to fill it, and tapping it does that.
                else if (Save.dealSales < CrewAt && TurfCount == 0) Spot(i, 1, "locked", "Dealer spot", "Sell " + (CrewAt - Save.dealSales) + " more bags to earn a crew", false, () => OpenFrom(OpenCrewApp, () => OpenMarket(0)));
                else if (Save.runners == 0) { bool can = Save.money + Save.dirty >= RunnerPrice; Spot(i, 1, "handshake", "Hire a runner", "Dealers start as runners. The first step is $" + RunnerPrice, can, () => { if (!can) Toast("You need $" + RunnerPrice + ".", true); else HireRunner(); }); }
                else if (TurfCount <= i) Spot(i, 1, "triangular-flag", "Claim a block", "Every dealer runs one of your blocks. You own " + TurfCount, true, ClaimTurf);
                else if (Save.money + Save.dirty < PromotePrice) { int gap_ = PromotePrice - Save.money - Save.dirty; Spot(i, 1, "crown", "Dealer spot", "$" + PromotePrice.ToString("N0") + ". You're $" + gap_.ToString("N0") + " short", false, () => Toast("You're $" + gap_.ToString("N0") + " short.", true)); }
                else Spot(i, 1, "crown", "Add a dealer", "$" + PromotePrice.ToString("N0") + ", to run " + DealerBlock(i), true, PickDealer);
            }

            // How much they carry, what it made, and the rest of the operation.
            const float x0 = 3 * (cw + gap); float w = PhoneW - x0; int risk = Mathf.RoundToInt(RunnerRisk(Save.runnerPacks) * 100);
            var load = Box(body, x0, 0, w, 196, Panel1); Words(load.transform, "Each runner sells", 24, 14, w - 48, 36, 23, Color.white);
            foreach (int dir in new[] { -1, 1 })
            {
                int to = StepLoad(RunnerLoads, Save.runnerPacks, dir); bool can = to != Save.runnerPacks;
                var b = Box(load.transform, dir < 0 ? 24 : w - 124, 60, 100, 92, can ? Panel2 : Dim, () => { if (!can) return; Save.runnerPacks = to; if (!Shooting) Save.Write(); OpenCrewApp(); }); b.name = dir < 0 ? "Fewer bags" : "More bags";
                Ui.Stretch(Ui.Label("Sign", b.transform, dir < 0 ? "–" : "+", 52, can ? Color.white : Hud.Muted, true).rectTransform);
            }
            Words(load.transform, Save.runnerPacks.ToString(), 134, 56, w - 268, 70, 60, Hud.Mint, TextAnchor.MiddleCenter); Words(load.transform, "bags a day", 134, 124, w - 268, 28, 19, Hud.Muted, TextAnchor.MiddleCenter);
            Words(load.transform, risk + "% chance of a pickup each", 24, 158, w - 48, 30, 20, risk >= 25 ? Hud.Coral : risk > 8 ? Hud.Gold : Hud.Mint, TextAnchor.MiddleCenter);
            var made = Box(body, x0, 210, w, 116, Panel1); Pic(made.transform, "money-with-wings", 22, 18, 80);
            Words(made.transform, "+$" + (Save.runCash + Save.dlrCash).ToString("N0"), 122, 14, w - 140, 52, 40, Hud.Gold); Words(made.transform, (Save.runBags + Save.dlrBags) + " bags sold today", 122, 66, w - 140, 34, 21, Hud.Muted);
            float bw = (w - gap) / 2, bh = (PhoneH - 340 - gap) / 2;
            void Do(int i, string icon, string name, string sub, Color subInk, Action go)
            {
                var b = Box(body, x0 + i % 2 * (bw + gap), 340 + i / 2 * (bh + gap), bw, bh, Panel2, go);
                Pic(b.transform, icon, 14, bh / 2 - 34, 68); Words(b.transform, name, 94, bh / 2 - 40, bw - 102, 40, 24, Color.white); Words(b.transform, sub, 94, bh / 2, bw - 102, 32, 18, subInk);
            }
            Do(0, "triangular-flag", "Turf", Save.turfHit >= 0 ? "Vipers on it!" : TurfCount + " of " + Blocks.Length + " blocks", Save.turfHit >= 0 ? Hud.Coral : Hud.Muted, () =>
            {
                if (Save.turfHit >= 0) { Hud.CloseModal(); SetWaypoint(BlockAt(Save.turfHit), "Vipers"); }
                else ClaimTurf();
            });
            Do(1, "crossed-swords", "Crew war", "Hit rival crews", Hud.Muted, () => OpenFrom(OpenCrewApp, () => { hustlePage = 7; OpenHustles(); }));
            Do(2, "speech-balloon", "Get a job", jobKind >= 0 ? JobNames[jobKind] : "Ask the crew", Hud.Muted, () =>
            {
                if (CanTakeJob) { Hud.CloseModal(); OfferJob(true); }
                else Toast(jobKind >= 0 ? "You're already on a job." : Save.runners == 0 ? "Hire a runner first." : Save.guns.Count == 0 ? "You need a gun for the jobs they get." : jobDay == Save.day ? "One job a day. Ask again tomorrow." : "Jobs come up after dark.", true);
            });
            Do(3, "detective", "Cops & planes", Save.cops > 0 ? Save.cops + " on the payroll" : "Nobody paid off", Hud.Muted, () => OpenFrom(OpenCrewApp, () => { hustlePage = 5; OpenHustles(); }));
        }

        /// The line to the next block nobody runs yet.
        void ClaimTurf()
        {
            int free = Array.FindIndex(Save.turf, t => t == 0);
            if (free < 0) Toast("Every block is yours.");
            else if (Save.runners == 0 && TurfCount == 0) Toast("Hire a runner first. They work the blocks you claim.", true);
            else { Hud.CloseModal(); SetWaypoint(BlockAt(free), BlockName(free), () => TagPrompt(free)); Toast("Follow the line to the gray flag and spray your tag."); }
        }

        /// Filling an empty dealer spot: your runners by face, and one tap moves that one up.
        void PickDealer()
        {
            if (PromoteWhy() is string no) { Toast(no + ".", true); return; }
            string block = DealerBlock(Save.dealerNames.Count); var items = new List<RadialDial.Item>();
            for (int i = 0; i < Save.runners; i++)
            {
                int k = i; var p = NamePerson(RunnerName(i), CrewSeed(RunnerName(i)), "#3D5A80");
                items.Add(new RadialDial.Item { Label = p.Name, Tag = "$" + PromotePrice.ToString("N0"), Sub = "Runs " + block + " for you", ModelKey = "face" + p.Id, Face = true, Pick = () => Promote(k), Model = t => { var a = Avatar.Spawn(t, p.Model, p.Skin, p.Hair, p.Top, p.Bottom, p.Name); a.Play("idle", true, true); return a.gameObject; } });
            }
            Hud.OpenDial("Who moves up to dealer?", items, new RadialDial.Options { Icon = "crown", Back = OpenCrewApp, Text = "A dealer runs " + block + " with two runners of their own and buys up to " + Save.dealerPacks + " bags a day from your stash. Their runner spot opens up again." });
        }

        /// The same face for somebody on the crew wherever they show up.
        static int CrewSeed(string name) => name.Length * 37 + name[0] * 3 + name[1];
        void CrewFace(Transform p, float x, float y, float size, string name, string color) => NameFace(p, new Vector2(x, -y), size, name, CrewSeed(name), color);

        void HireRunner()
        {
            PayMixed(RunnerPrice); Save.runners++;
            foreach (var f in flags) if (f != null) f.SetActive(true);
            if (!Shooting) Save.Write();
            Sfx("jingle_skill", 0.5f); OpenCrewApp(); Toast(RunnerName(Save.runners - 1) + " is on your crew. Keep them stocked.");
        }

        // ---------- Kingpin ----------

        /// The territory map and Los Halcones on the left, the big moves as pictures on the right.
        void OpenKingpin()
        {
            var body = PhonePage("Kingpin", "crown"); StreetTabs(body, 3);
            var left = Ui.Rect("Territory", body); At(left, 0, -92, 640, PhoneH + 92); EmpireTab(left); Navy(left);
            const float x0 = 660, gap = 14; float cw = (PhoneW - x0 - gap * 2) / 3, ch = (PhoneH - gap) / 2; int slot = 0;
            void Move(string icon, string name, string line, string button, bool can, Color bg, Color ink, Action go)
            {
                var c = Box(body, x0 + slot % 3 * (cw + gap), slot / 3 * (ch + gap), cw, ch, Panel1); slot++;
                Pic(c.transform, icon, cw / 2 - 46, 16, 92); Words(c.transform, name, 12, 112, cw - 24, 40, 26, Color.white, TextAnchor.MiddleCenter);
                var t = Words(c.transform, line, 14, 152, cw - 28, 72, 18, Hud.Muted, TextAnchor.UpperCenter, false); t.horizontalOverflow = HorizontalWrapMode.Wrap;
                var b = Box(c.transform, 14, ch - 80, cw - 28, 66, can ? bg : Dim, () => { if (can) go(); else Toast(line, true); }); Words(b.transform, button, 10, 0, cw - 48, 66, 22, can ? ink : Hud.Muted, TextAnchor.MiddleCenter);
            }
            string needStash = "Run your own stash house first", needPlane = !Save.stash ? needStash : "Meet Los Halcones first";
            if (Save.stash) Move("house", "Stash house", "Vic's shed is yours. Stock is 30% cheaper there", "Take me there", true, Panel2, Color.white, () => { Hud.CloseModal(); SetWaypoint(VicAt, "Stash house"); });
            else { bool own = DealRank >= 3, can = own && Save.money + Save.dirty >= BuyoutPrice; Move("house", "Stash house", own ? can ? "Buy out Vic and stock gets 30% cheaper" : "Buying out Vic takes $" + BuyoutPrice.ToString("N0") : "Own every block first: " + TurfCount + " of " + Blocks.Length, "Buy out Vic · $" + BuyoutPrice.ToString("N0"), can, Hud.Gold, Hud.Ink, () => { Hud.CloseModal(); BuyOutVic(); }); }
            if (Save.stash && !Save.cartel) { bool can = Save.money + Save.dirty >= CartelPrice; Move("airplane", "Plane drops", can ? "Los Halcones drop bulk into your backyard at night" : "The connection costs $" + CartelPrice.ToString("N0"), "Meet them · $" + CartelPrice.ToString("N0"), can, Hud.Gold, Hud.Ink, MeetCartel); }
            else if (Save.dropCrate >= 0) Move("package", "Plane drops", Save.dropCrateQty + " " + Goods[Save.dropCrate].name.ToLower() + " in your backyard", "Go unload it", true, Hud.Mint, Hud.Ink, () => { Hud.CloseModal(); SetWaypoint(DropAt, "The drop"); });
            else Move("airplane", "Plane drops", !Save.cartel ? needPlane : Save.dropGood >= 0 ? Save.dropQty + " " + Goods[Save.dropGood].name.ToLower() + " lands at 1 AM" : Mathf.RoundToInt(DropRisk * 100) + "% chance a patrol scares it off", Save.dropGood >= 0 ? "On the way" : "Order a drop", Save.cartel && Save.dropGood < 0, Hud.Mint, Hud.Ink, OpenDrops);
            int orders = Save.bulk.FindAll(o => o.route < 0).Count;
            Move("delivery-truck", "Bulk orders", !BulkOpen ? needStash : orders == 0 ? "Crews call in new ones every morning" : "The biggest pays $" + BestOrderPay().ToString("N0"), orders > 0 ? orders + (orders == 1 ? " order" : " orders") : "No orders", BulkOpen && orders > 0, Hud.Mint, Hud.Ink, OpenOrders);
            Move("crown", "Kingpin mode", !CanKingpin ? needPlane : Save.kingpinMode ? "Big packs only. Crews pay 8% more and heat cools faster" : "You still sell bag by bag", Save.kingpinMode ? "On · turn it off" : "Turn it on", CanKingpin, Save.kingpinMode ? Hud.Mint : Panel2, Save.kingpinMode ? Hud.Ink : Color.white, () => { SetKingpinMode(!Save.kingpinMode); OpenKingpin(); });
            Move("detective", "Police case", Mathf.RoundToInt(Save.probe) + " of 100" + (Save.lawyer ? ". Your lawyer is on it" : ". No lawyer yet"), "See the case", true, Panel2, Color.white, () => OpenFrom(OpenKingpin, () => OpenMarket(3)));
            Move("balance-scale", "Lawyer", Save.lawyer ? "On retainer. They handle one raid" : DealRank < 2 ? "Own a block first" : CanBuy(Save, LawyerPrice) ? "Handles it once if the police raid you" : "A retainer is $" + LawyerPrice.ToString("N0"), Save.lawyer ? "Hired" : "Hire · $" + LawyerPrice.ToString("N0"), !Save.lawyer && DealRank >= 2 && CanBuy(Save, LawyerPrice), Hud.Gold, Hud.Ink, () => { Spend(LawyerPrice, "Lawyer"); Save.lawyer = true; OpenKingpin(); Toast("Your lawyer will handle it if the police ever raid you. Once."); });
        }
    }
}
