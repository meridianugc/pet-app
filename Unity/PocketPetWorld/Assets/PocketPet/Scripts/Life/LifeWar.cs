using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The airline war as you see it: three faces with their tempers, what they're worth and what they're up to, and your own
    /// shares with a line that jumps when something happens. Now and then one of them is standing in your terminal. Rules: AirWar.cs.
    public partial class Life
    {
        // ---------- The war room ----------

        static readonly Color CardC = new Color(1, 1, 1, 0.06f);
        static Color BossC(int w) => Shapes.Hex(Airline.FoeHex[w]);
        static string Big(float n) => n >= 9.95e6f ? "$" + (n / 1e6f).ToString("0") + "M" : n >= 1e6f ? "$" + (n / 1e6f).ToString("0.0") + "M" : "$" + (n / 1e3f).ToString("0") + "K";
        GameObject BossBody(Transform t, int w) { var b = Airline.Bosses[w]; return Avatar.Spawn(t, b.model, b.look, b.hair, Avatar.Dyed(Airline.FoeHex[w]), 1, b.name).gameObject; }
        /// A jagged line of what something was worth, newest on the right.
        static void Trend(AirSheet s, List<float> past, float now, Vector2 low, Vector2 size, Color c, float half)
        {
            if (past.Count == 0) return; var l = new List<float>(past) { now }; float min = float.MaxValue, max = 0; foreach (float v in l) { min = Mathf.Min(min, v); max = Mathf.Max(max, v); } if (max - min < max * 0.08f) { float mid = (max + min) / 2; min = mid * 0.96f; max = mid * 1.04f; }
            var p = new List<Vector2>(); for (int i = 0; i < l.Count; i++) p.Add(low + new Vector2(size.x * i / (l.Count - 1), size.y * (l[i] - min) / (max - min))); Color32 top = new Color(c.r, c.g, c.b, 0.34f), none = new Color(c.r, c.g, c.b, 0.02f); for (int i = 1; i < p.Count; i++) s.Quad(new Vector2(p[i - 1].x, low.y), p[i - 1], p[i], new Vector2(p[i].x, low.y), none, top, top, none); s.Line(p, half, c); s.Disc(p[p.Count - 1], half * 2.6f, Color.white, c);
        }

        void OpenWar()
        {
            if (FieldTier < 3) { Toast("They'll notice you once Eastgate is international", true); return; }
            var air = Air; var war = air.War; Hud.Back = OpenAirMap; var card = Hud.OpenModal("", AirPage2, out var body); AirTop(card, body); float whole = air.Whole(); var own = Shapes.Hex(Save.airline.hex); var mineC = Color.Lerp(own, Color.white, own.grayscale < 0.35f ? 0.35f : 0.05f);
            for (int i = 0; i < 3; i++)
            {
                int w = i; var b = war.bosses[w]; var who = Airline.Bosses[w]; var c = BossC(w); var tap = Hud.Pill(body, "", CardC, Color.white, 20, () => BossDial(w)); Ui.Place(((Image)tap.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(172 + w * 358, 442), new Vector2(344, 456)); var on = tap.transform;
                var pic = Photo.Into(on, Vector2.zero, Vector2.zero, new Vector2(156, 206), "warboss" + w, Color.Lerp(c, Color.black, 0.45f), t => BossBody(t, w), 0, 4, true); Ui.Place(pic.rectTransform, Vector2.zero, Mid, new Vector2(92, 339), new Vector2(156, 206));
                var name = AirText(on, who.name, 25, Color.white, new Vector2(254, 420), new Vector2(156, 34), TextAnchor.MiddleLeft); Hud.Fit(name, 15); AirText(on, Airline.Rivals[w], 20, c, new Vector2(254, 392), new Vector2(156, 26), TextAnchor.MiddleLeft); AirText(on, Big(b.worth * 1e6f), 30, Color.white, new Vector2(254, 350), new Vector2(156, 40), TextAnchor.MiddleLeft);
                // Their temper: five flames.
                for (int f = 0; f < 5; f++) { var fire = AirIcon(on, "fire", new Vector2(190 + f * 31, 312), 30); if (b.bought || b.heat < f * 20 + 8) fire.color = new Color(0.4f, 0.45f, 0.55f, 0.28f); }
                string state = b.bought ? "Yours" : b.truce > air.A.day ? "Truce" : b.war > air.A.day ? "Price war" : !b.met ? "Never met" : null; if (state != null) { var tag = AirPanel(on, b.bought ? Hud.Mint : state == "Price war" ? CrossC : new Color(1, 1, 1, 0.18f), new Vector2(249, 264), new Vector2(146, 38)); AirText(tag.transform, state, 19, b.bought ? Hud.Ink : Color.white, new Vector2(73, 19), new Vector2(140, 30)); }
                // How much of them is yours, with a notch where it tips over.
                AirSheet.Make("Stake", on, s => { var at = new Vector2(70, 152); s.Slice(at, 36, 56, 0, 360, new Color(c.r, c.g, c.b, 0.35f)); s.Slice(at, 36, 56, 0, 3.6f * b.mine, Hud.Mint); float g = 51 * 3.6f * Mathf.Deg2Rad; var d = new Vector2(Mathf.Sin(g), Mathf.Cos(g)); s.Line(at + d * 32, at + d * 62, 2, Color.white); Trend(s, b.past, b.worth, new Vector2(152, 104), new Vector2(172, 92), c, 2.2f); });
                AirText(on, Mathf.RoundToInt(b.mine) + "%", 23, Color.white, new Vector2(70, 152), new Vector2(80, 30)); bool seen = b.spy > air.A.day && !b.bought; var next = AirPanel(on, new Color(0, 0, 0, 0.28f), new Vector2(172, 44), new Vector2(316, 62)); AirIcon(next.transform, b.bought ? "coin" : seen ? Airline.Moves[b.next].icon : "detective", new Vector2(34, 31), 42);
                int pays = Mathf.RoundToInt(b.worth * 1e4f * b.mine * 0.012f); var word = AirText(next.transform, b.bought ? "Pays you " + Dollars(pays) + " a day" : seen ? Airline.Moves[b.next].say : "You don't know what " + who.name.Split(' ')[0] + " is planning", 17, seen || b.bought ? Color.white : Hud.Muted, new Vector2(184, 31), new Vector2(246, 54), TextAnchor.MiddleLeft, false); Hud.Fit(word, 12);
            }
            // Who owns the sky: the four of you, by what you're worth.
            float all = whole; foreach (var b in war.bosses) all += b.worth * 1e6f; AirSheet.Make("Sky", body, s => { float x = 0; void Part(float v, Color c) { float w = 1060 * v / all; if (w > 6) s.Box(new Vector2(x + w / 2, 186), new Vector2(w - 4, 26), 0, c); x += w; } Part(whole, mineC); for (int w = 0; w < 3; w++) Part(war.bosses[w].worth * 1e6f, war.bosses[w].bought ? Color.Lerp(mineC, Color.black, 0.3f) : BossC(w)); }); AirIcon(body, "airplane", new Vector2(Mathf.Max(26, 530 * whole / all), 186), 34);
            var guard = Hud.Pill(body, "", war.guard ? new Color(0.24f, 0.86f, 0.59f, 0.22f) : CardC, Color.white, 20, () => { war.guard = !war.guard; Sfx("confirmation_002", 0.4f); OpenWar(); }); Ui.Place(((Image)guard.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(172, 82), new Vector2(344, 132)); AirIcon(guard.transform, "flashlight", new Vector2(62, 66), 76); AirText(guard.transform, war.guard ? "Night guards: on" : "Night guards: off", 22, Color.white, new Vector2(222, 82), new Vector2(230, 30), TextAnchor.MiddleLeft); AirText(guard.transform, "$4,000 a night. They catch most of it", 16, Hud.Muted, new Vector2(222, 46), new Vector2(230, 42), TextAnchor.MiddleLeft, false);
            bool leak = war.mole != ""; var mole = Hud.Pill(body, "", leak ? new Color(0.55f, 0.16f, 0.18f, 0.95f) : CardC, Color.white, 20, () => { if (leak) MoleDial(); else Toast("Nobody on your crew is talking, as far as you know"); }); Ui.Place(((Image)mole.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(530, 82), new Vector2(344, 132)); AirIcon(mole.transform, leak ? "magnifying-glass-tilted-left" : "zipper-mouth-face", new Vector2(62, 66), 76); AirText(mole.transform, leak ? "Somebody's talking" : "Your crew is quiet", 22, Color.white, new Vector2(222, 82), new Vector2(230, 30), TextAnchor.MiddleLeft); AirText(mole.transform, leak ? "Find out who tells " + Airline.Rivals[war.moleWho] + " everything" : "Happy people don't tell secrets", 16, leak ? Color.white : Hud.Muted, new Vector2(222, 46), new Vector2(230, 42), TextAnchor.MiddleLeft, false);
            var paper = AirPanel(body, CardC, new Vector2(888, 82), new Vector2(344, 132)); AirIcon(paper.transform, "newspaper", new Vector2(52, 66), 62); var news = AirText(paper.transform, air.A.news.Count > 0 ? air.A.news[air.A.news.Count - 1] : "No news yet.", 17, Color.white, new Vector2(214, 66), new Vector2(246, 112), TextAnchor.MiddleLeft, false); Hud.Fit(news, 12);

            // Your own shares, on the right.
            AirPanel(body, CardC, new Vector2(1354, 340), new Vector2(556, 660)); var hist = war.past; float price = air.Price(), was = hist.Count > 1 ? hist[hist.Count - 2] : hist.Count > 0 ? hist[0] : price; bool up = price >= was; var line = up ? Hud.Mint : CrossC; AirText(body, AirName, 24, Hud.Muted, new Vector2(1240, 636), new Vector2(290, 34), TextAnchor.MiddleLeft); AirText(body, "$" + price.ToString("0.00"), 52, Color.white, new Vector2(1210, 588), new Vector2(230, 64), TextAnchor.MiddleLeft); AirText(body, hist.Count > 1 ? (up ? "+" : "") + ((price / was - 1) * 100).ToString("0.0") + "%" : "a share", 24, hist.Count > 1 ? line : Hud.Muted, new Vector2(1384, 582), new Vector2(110, 34), TextAnchor.MiddleLeft); AirText(body, "All of it: " + Big(whole), 20, Hud.Muted, new Vector2(1210, 542), new Vector2(230, 28), TextAnchor.MiddleLeft, false);
            AirSheet.Make("Shares", body, s =>
            {
                for (int i = 0; i < 4; i++) s.Line(new Vector2(1100, 336 + i * 52), new Vector2(1608, 336 + i * 52), 0.8f, new Color(1, 1, 1, 0.07f)); if (hist.Count > 0) Trend(s, hist, price, new Vector2(1104, 340), new Vector2(494, 150), line, 3); var at = new Vector2(1536, 584); float a = 0; void Part(float p, Color c) { if (p <= 0) return; s.Slice(at, 34, 62, a, 3.6f * p - (p < 99.9f ? 1.4f : 0), c); a += 3.6f * p; } Part(100 - war.sold, mineC); for (int w = 0; w < 3; w++) Part(war.bosses[w].owns, BossC(w)); Part(air.Loose(), new Color(1, 1, 1, 0.3f));
            });
            AirText(body, Mathf.RoundToInt(100 - war.sold) + "%", 22, Color.white, new Vector2(1536, 590), new Vector2(76, 28)); AirText(body, "yours", 14, Hud.Muted, new Vector2(1536, 570), new Vector2(76, 20), TextAnchor.MiddleCenter, false); if (hist.Count == 0) AirText(body, "Sell some of the airline and people can bet on you.\nWhat you get for it is yours to spend.", 20, Hud.Muted, new Vector2(1354, 418), new Vector2(480, 80), TextAnchor.MiddleCenter, false);
            // Who holds how much of you, if anybody does.
            int row = 0; void Holder(string name, float part, Color c) { if (part < 0.5f) return; float x = 1104 + row % 2 * 256, y = 296 - row / 2 * 34; var dot = AirPanel(body, c, new Vector2(x + 10, y), new Vector2(18, 18), 4); AirText(body, name + "  " + Mathf.RoundToInt(part) + "%", 19, part > 40 && row > 0 ? CrossC : Color.white, new Vector2(x + 136, y), new Vector2(222, 28), TextAnchor.MiddleLeft, false); row++; }
            for (int w = 0; w < 3; w++) Holder(Airline.Bosses[w].name, war.bosses[w].owns, BossC(w)); if (war.sold > 0) Holder("Everybody else", air.Loose(), new Color(1, 1, 1, 0.4f));
            var sell = Hud.Pill(body, "", war.sold < Airline.MostSold ? Hud.Gold : CardC, Hud.Ink, 24, SellDial); Ui.Place(((Image)sell.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1224, 92), new Vector2(256, 136)); AirIcon(sell.transform, "money-with-wings", new Vector2(128, 86), 70); AirText(sell.transform, "Sell shares", 23, war.sold < Airline.MostSold ? Hud.Ink : Hud.Muted, new Vector2(128, 28), new Vector2(240, 32));
            var back = Hud.Pill(body, "", new Color(1, 1, 1, war.sold > 0 ? 0.18f : 0.06f), Color.white, 24, BackDial); Ui.Place(((Image)back.targetGraphic).rectTransform, Vector2.zero, Mid, new Vector2(1490, 92), new Vector2(256, 136)); AirIcon(back.transform, "shield", new Vector2(128, 86), 70); AirText(back.transform, "Buy them back", 23, war.sold > 0 ? Color.white : Hud.Muted, new Vector2(128, 28), new Vector2(240, 32));
        }

        void WarDone(string say, string icon = null) { if (!string.IsNullOrEmpty(say)) { Air.News(say); Notify("war" + say.GetHashCode(), AirName, say, null, null, 7); } if (!Shooting) Save.Write(); OpenWar(); }
        bool WarPay(int cost, string what) { if (Funds < cost) { Toast(ShortBy(Save, cost), true); return false; } if (cost > 0) Spend(cost, what); return true; }

        // ---------- What you do about them ----------

        void BossDial(int w)
        {
            var air = Air; var b = air.War.bosses[w]; var who = Airline.Bosses[w]; string first = who.name.Split(' ')[0], t = Airline.Rivals[w]; if (b.bought) { Hud.Say(Pick(t + " is yours. It still hums along, and it pays you every night.", "You own that one. " + first + " still waters the plants."), Hud.Mint, 4); return; } bool done = air.Busy1; string once = "You've done enough mischief for one day."; int fights = 0; foreach (var f in air.A.foes) if (f.who == w) fights++; int truce = air.TruceFor(w), poach = air.PoachFor(w), spy = air.SpyFor(w); bool calm = b.truce > air.A.day; string ends = calm ? " It ends the truce." : "";
            RadialDial.Item It(string label, string sub, string icon, int cost, bool ok, Action go) => new RadialDial.Item { Label = label, Sub = sub, Icon = icon, Tag = cost > 0 ? Dollars(cost) : null, Enabled = ok && Funds >= cost, Pick = go };
            Hud.OpenDial(who.name, new List<RadialDial.Item>
            {
                new RadialDial.Item { Label = "Buy shares", Sub = b.mine > 0 ? "You have " + Mathf.RoundToInt(b.mine) + "%. At 51% " + t + " is yours." : "At 51% " + t + " is yours, with a plane to go with it.", Icon = "chart-increasing", Tint = Hud.Mint, Pick = () => StakeDial(w) },
                It("Undercut them", fights == 0 ? "They aren't on any of your routes." : "Eight percent under them, on " + (fights == 1 ? "the route" : "all " + fights + " routes") + " they share with you." + ends, "chart-decreasing", 0, fights > 0, () => { int n = air.Undercut(w); WarDone("You're now the cheapest way to " + (n == 1 ? "get there" : n + " places") + ". " + first + " noticed."); }),
                It("Hire their best", done ? once : "A recruiter takes somebody good to dinner." + ends, "handshake", poach, !done, () => { if (WarPay(poach, "A recruiter")) WarDone(air.Poach(w)); }),
                It("Put somebody inside", done ? once : b.spy > air.A.day ? "You already know what they're planning." : "You'll see each move before they make it." + ends, "detective", spy, !done && b.spy <= air.A.day, () => { if (WarPay(spy, "Office supplies")) WarDone(air.Spy(w)); }),
                It("Play a trick on them", done ? once : "Nobody gets hurt. Probably." + ends, "party-popper", Airline.PrankFor, !done, () => { if (WarPay(Airline.PrankFor, "Balloons and glue")) WarDone(air.Prank(w)); }),
                It("Shake hands", calm ? "You already have a deal." : "They leave you alone for a week or two. They like to be asked nicely.", "dove", truce, !calm && b.met, () => { if (WarPay(truce, "A truce with " + t)) WarDone(air.Truce(w)); }),
            }, new RadialDial.Options { Icon = "office-building", Text = who.say, Confirm = true });
        }
        void StakeDial(int w)
        {
            var air = Air; var b = air.War.bosses[w]; var l = new List<RadialDial.Item>(); int need = Mathf.CeilToInt(51 - b.mine); foreach (int n in new[] { 5, 10, 25, need }) { int part = n; if (n > need || n == need && l.Exists(x => x.Label == n + "%")) continue; int cost = air.StakeFor(w, n); l.Add(new RadialDial.Item { Label = n + "%", Sub = n == need ? "That's the one that does it. " + Airline.Rivals[w] + " would be yours." : "You'd have " + Mathf.RoundToInt(b.mine + n) + "%, and " + Dollars(Mathf.RoundToInt(b.worth * 1e4f * (b.mine + n) * 0.006f)) + " a day from it.", Icon = n == need ? "crown" : "coin", Tag = Dollars(cost), Enabled = Funds >= cost, Tint = n == need ? Hud.Gold : BossC(w), Pick = () => { if (WarPay(cost, Airline.Rivals[w] + " shares")) { Sfx("jingle_money", 0.6f); WarDone(air.BuyStake(w, part)); } } }); }
            Hud.OpenDial("Shares in " + Airline.Rivals[w], l, new RadialDial.Options { Icon = "chart-increasing", Confirm = true });
        }

        // ---------- Your shares ----------

        void SellDial()
        {
            var air = Air; var war = air.War; if (war.sold >= Airline.MostSold) { Toast("You've sold as much as anybody will let you", true); return; } var l = new List<RadialDial.Item>(); foreach (int n in new[] { 10, 20, 35, 49 }) { int part = n; float after = war.sold + n; if (after > Airline.MostSold) continue; int gets = air.SellFor(n); l.Add(new RadialDial.Item { Label = n + "%", Sub = "You keep " + Mathf.RoundToInt(100 - after) + "% of every payday." + (after > 50 ? " More than half would be out there. If one of the three gets it, they can buy you out." : ""), Icon = after > 50 ? "warning" : "money-bag", Tag = "+" + Dollars(gets), Tint = after > 50 ? CrossC : Hud.Gold, Pick = () => { air.Sell(part); Earn(gets, AirName + " shares"); Sfx("jingle_money", 0.7f); Burst(You.Head, Hud.Gold); WarDone(null); } }); }
            Hud.OpenDial("Sell shares", l, new RadialDial.Options { Icon = "money-with-wings", Confirm = true });
        }
        void BackDial()
        {
            var air = Air; var war = air.War; if (war.sold < 0.5f) { Toast("It's all yours already"); return; } var l = new List<RadialDial.Item>(); foreach (int n in new[] { 5, 10, 25, Mathf.CeilToInt(war.sold) }) { int part = Mathf.Min(n, Mathf.CeilToInt(war.sold)); if (l.Exists(x => x.Label == part + "%")) continue; int cost = air.BackFor(part); bool all = part >= war.sold; l.Add(new RadialDial.Item { Label = part + "%", Sub = (all ? "Every last one. It's all yours again." : "You'd own " + Mathf.RoundToInt(100 - war.sold + part) + "%.") + (part > air.Loose() ? " Some of these come from people who don't like you, and they charge for it." : ""), Icon = all ? "crown" : "shield", Tag = Dollars(cost), Enabled = Funds >= cost, Pick = () => { if (WarPay(cost, AirName + " shares")) { air.BuyBack(part); Sfx("confirmation_002", 0.5f); WarDone(null); } } }); }
            Hud.OpenDial("Buy them back", l, new RadialDial.Options { Icon = "shield", Confirm = true });
        }

        // ---------- Who's talking ----------

        /// Up to five faces round the dial and what people noticed in the middle. One more thing comes to light each day you ask.
        void MoleDial()
        {
            var air = Air; var war = air.War; if (war.mole == "") { OpenWar(); return; } var l = new List<RadialDial.Item>(); foreach (var s in war.suspects)
            {
                var h = air.A.crew.Find(c => c.name == s); if (h == null) continue; l.Add(new RadialDial.Item { Label = h.name, Sub = Airline.Roles[h.role] + (h.plane != "" ? " on " + h.plane : "") + ". " + Airline.Quirks[h.quirk] + ". " + (h.skill >= 6 ? "Good at the job." : "Still learning.") + (h.mood < 45 ? " Hasn't been smiling." : ""), Tag = "Accuse", ModelKey = "airhire" + h.look % 70, Model = t => Avatar.Spawn(t, h.look % 2 == 0 ? "Suit_Male" : "Suit_Female", h.look % 5, h.look / 7 % 6, 1, 0, h.name).gameObject, Pick = () => { bool right = h.name == war.mole; air.Accuse(h); if (!Shooting) Save.Write(); if (!right) { Hud.Say("It wasn't " + h.First + ". And now everybody knows you thought so.", CrossC, 5); OpenWar(); } else { Hud.CloseModal(); foreach (var k in airAsks.Keys) if (k.StartsWith("warfound")) { AirAnswer(k); break; } } } });
            }
            bool can = war.asked < air.A.day; l.Add(new RadialDial.Item { Label = "Ask around", Sub = can ? "Somebody always saw something." : "You asked today. Give people time to remember.", Icon = "ear", Enabled = can, Tint = Hud.Gold, Pick = () => { string c = air.Clue(); if (c != null) Hud.Say(c, Color.white, 5); if (!Shooting) Save.Write(); MoleDial(); } }); Hud.OpenDial("Who's talking?", l, new RadialDial.Options { Icon = "magnifying-glass-tilted-left", Text = war.clues.Count == 0 ? "Nobody's told you anything yet." : string.Join("\n", war.clues), Confirm = true });
        }

        // ---------- What comes with a rival ----------

        /// One of their planes, in their colors, on Fleet Row.
        void TakePrize(int w)
        {
            var s = AirSpec.Of(Airline.Bosses[w].prize); var c = Airline.FoeHex[w]; var p = new OwnedPlane { id = s.Id, tail = TailNumber(s), body = "#F4F5F7", fin = c, stripe = c, engine = "#F4F5F7", name = Airline.Rivals[w].ToUpper(), nick = "", since = Save.day, stand = FleetFree(s), fuel = 1, prize = true }; var home = HomeOf(p); p.At = home.at; p.yaw = home.yaw; Save.planes.Add(p); stoodFor = null; stoodDue = 0; Notify("prize" + w, Airline.Rivals[w], "The " + s.Name + " " + p.tail + " is on Fleet Row at Maple International. The keys are on the seat.", null, null, 8); Burst(You.Head, Hud.Gold); if (!Shooting) Save.Write();
        }
        void AirLost() { airOwedAt = 0; termDirty = true; if (Hud.Dial == null) Hud.CloseModal(); if (!Shooting) Save.Write(); }

        // ---------- One of them, in your terminal ----------

        Avatar bossMan; Thing bossSpot; int bossWho = -1; string bossKey; float bossDue;
        string BossAsk(out int who) { foreach (var kv in airAsks) for (int w = 0; w < 3; w++) if (kv.Key.StartsWith("war") && kv.Value.From == Airline.Bosses[w].name) { who = w; return kv.Key; } who = -1; return null; }
        void BossGone() { if (bossMan != null) Destroy(bossMan.gameObject); if (bossSpot != null) Destroy(bossSpot.gameObject); bossMan = null; bossSpot = null; bossWho = -1; bossKey = null; }
        /// When one of them wants an answer they come and get it: a face you know, by the shops, looking at your planes.
        void BossTick()
        {
            if (Time.time < bossDue) return; bossDue = Time.time + 0.5f; var p = fieldPlan; if (p == null || fieldInside == null || FieldTier < 3) { if (bossMan != null || bossWho >= 0) BossGone(); return; }
            string key = BossAsk(out int w); var at = V3(p.PierX0 + 8.0f, AirYard.Lift0, AirYard.ShopZ(p, 2) + AirYard.ShopStep / 2); float far = (You.transform.position - V3(at.x, You.transform.position.y, at.z)).magnitude; if (bossMan != null) { bool near = far < 14 && Mathf.Abs(ParkingGarage.FootY - at.y) < 2; if (key != bossKey && !near || far > 70) BossGone(); else if (key != bossKey && bossSpot != null) { Destroy(bossSpot.gameObject); bossSpot = null; NpcLine(bossMan, Pick("I'll be going, then.", "Nice windows.", "You have my number."), 4); } return; }
            if (key == null || far > 60 || far < 16) return; bossWho = w; bossKey = key; var b = Airline.Bosses[w]; bossMan = Avatar.Spawn(fieldInside.transform, b.model, b.look, b.hair, Avatar.Dyed(Airline.FoeHex[w]), 1, b.name); bossMan.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 90, 0)); bossMan.Play("idle"); bossSpot = FieldSpot2("fieldboss", b.name, at + V3(1.5f, 0, 0), 270, V3(1.4f, 2, 1.4f)); bossSpot.Add(new Act { Name = "Talk to " + b.name.Split(' ')[0], Minutes = 0, Dial = true, OnDone = l => { if (l.bossKey != null) l.AirAnswer(l.bossKey); } });
        }
    }
}
