using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// What is on each part of a business's page: the team, prices, supply, the rival and growing it.
    public partial class Life
    {
        string BayDistrictName(Town.BizSite s)
        {
            if (s == null) return "Silver Bay";
            if (WestBiz(s.Id)) return WestEstate.Biz(s.Id).City;
            if (s.Id == "golf") return "the Hills";
            if (Array.IndexOf(ItalyBiz, s.Id) >= 0) return "Italia";
            if (Array.IndexOf(SwedenBiz, s.Id) >= 0) return "Sverige";
            if (Array.IndexOf(PineBiz, s.Id) >= 0 || s.Id == "cinema") return "Pinecrest";
            if (s.Id == "pinline") return "Maple City";
            if (s.Id == "starlite") return "the Flats";
            if (s.Id == "casino") return "Silver Bay";
            if (s.Id == "eastgate") return "Eastgate";
            if (s.Id == "nestnook" || s.Id == "threadhem") return "Main Street";
            if (s.Id == "yachts" || s.Id == "harborfish" || s.Id == "reeldeal") return "Palm Shores Harbor";
            return Town.BayDistrict(s.Stand) ?? "Silver Bay";
        }

        // ---------- The parts of a business's page (LifeBoss.cs) ----------

        Text Line(RectTransform p, string text, float x, float y, float w, int size, Color c, bool bold = false, float h = 30)
        {
            var t = Ui.Label("L", p, text, size, c, bold, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        Button Btn(Transform p, string text, float x, float y, float w, bool on, Action click, bool primary = false, float h = 52)
        {
            var bg = !on ? new Color(1, 1, 1, 0.06f) : primary ? Hud.Mint : new Color(1, 1, 1, 0.14f);
            var b = Hud.Pill(p, text, bg, !on ? Hud.Muted : primary ? Hud.Ink : Color.white, 19, () => { if (on) click(); });
            Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            return b;
        }

        void CeoStaff(RectTransform a, BizState b, BizDef d)
        {
            int wages = 0; foreach (var w in b.staff) wages += w.wage;
            Line(a, b.staff.Count + " staff  ·  team level " + TeamLevel(b) + "  ·  wages $" + wages.ToString("N0") + "/day  ·  everyone learns on the job, faster when they're happy and well managed", 0, 0, 1240, 19, Hud.Muted);
            // Everyone is a card with their face on it, three across.
            const float w3 = 402, h3 = 190;
            var apps = Applicants(b, d);
            int rows = (b.staff.Count + 2) / 3, more = (apps.Count + 2) / 3;
            var content = ScrollArea(a, 34, 0, rows * (h3 + 10) + 54 + Mathf.Max(1, more) * (h3 + 10));
            for (int i = 0; i < b.staff.Count; i++)
            {
                var worker = b.staff[i];
                var c = StaffCard(content, i % 3 * (w3 + 10), i / 3 * (h3 + 10), w3, h3, worker, worker.manager ? "Manager" : d.Roles[Mathf.Clamp(worker.role, 0, d.Roles.Length - 1)], new Color(1, 1, 1, 0.07f));
                Btn(c, "–", 12, 126, 44, worker.wage > 40, () => { worker.wage -= 10; worker.morale = Mathf.Max(0, worker.morale - 4); Refresh(); });
                var pay = Ui.Label("Pay", c, "$" + worker.wage, 22, worker.wage < worker.ask ? Hud.Coral : Hud.Gold, true);
                Hud.Fit(pay, 13);
                Ui.Place(pay.rectTransform, TopLeft, TopLeft, new Vector2(58, worker.wage < worker.ask ? -122 : -136), new Vector2(60, 32));
                if (worker.wage < worker.ask)
                {
                    var ask = Ui.Label("Ask", c, "wants $" + worker.ask, 13, Hud.Muted, true);
                    Hud.Fit(ask, 9);
                    Ui.Place(ask.rectTransform, TopLeft, TopLeft, new Vector2(58, -154), new Vector2(60, 22));
                }
                Btn(c, "+", 120, 126, 44, true, () => { worker.wage += 10; worker.morale = Mathf.Min(100, worker.morale + 3); Refresh(); });
                PicButton(c, 172, 116, 54, 66, "graduation-cap", worker.course > 0 ? "In class" : "Train", true, () => OpenTraining(b, d, worker));
                PicButton(c, 229, 116, 54, 66, "detective", worker.checkedOut ? "Checked" : "$250", !worker.checkedOut, () => { if (Save.money < 250) { Toast("You need $250.", true); return; } Spend(250, "Background check"); worker.checkedOut = true; Toast(worker.name + "'s honesty: " + worker.honesty + "/10." + (worker.honesty <= 3 ? " They've been skimming the register." : "")); Refresh(); });
                PicButton(c, 286, 116, 54, 66, "crown", worker.manager ? "Boss" : "Promote", !worker.manager, () => { foreach (var o in b.staff) o.manager = false; worker.manager = true; worker.wage += 60; worker.ask = worker.wage; worker.morale = Mathf.Min(100, worker.morale + 20); Toast(worker.name + " runs " + d.Name + " when you're not there now."); Refresh(); });
                PicButton(c, 343, 116, 54, 66, "door", "Fire", true, () => { b.staff.Remove(worker); BizMorale(b, -5); Toast(worker.name + " cleared out their locker."); Refresh(); });
            }
            float y = rows * (h3 + 10) + 6;
            Line(content, "Applicants today", 0, y, 600, 22, Hud.Gold, true); y += 38;
            if (apps.Count == 0) Line(content, "Nobody else applied today. New applicants come every morning.", 0, y, 900, 19, Hud.Muted);
            for (int i = 0; i < apps.Count; i++)
            {
                var worker = apps[i];
                var c = StaffCard(content, i % 3 * (w3 + 10), y + i / 3 * (h3 + 10), w3, h3, worker, d.Roles[Mathf.Clamp(worker.role, 0, d.Roles.Length - 1)], new Color(1, 0.82f, 0.4f, 0.12f));
                Btn(c, "Hire · $" + worker.ask + "/day", 12, 126, w3 - 24, true, () => Hire(b, worker), true);
            }
        }

        /// A person's face, name and role, with what they're good at as bars.
        Transform StaffCard(Transform parent, float x, float y, float w, float h, BizWorker p, string role, Color color)
        {
            var card = Hud.Card("Worker", parent, color);
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            WorkerFace(card.transform, new Vector2(12, -10), 96, p);
            if (p.manager) Hud.Art(card.transform, ActIcons.Art("crown"), new Vector2(-w / 2 + 96, h / 2 - 22), 34);
            var n = Line(card.rectTransform, p.name, 120, 8, w - 130, 22, Color.white, true); Hud.Fit(n, 13);
            var r = Line(card.rectTransform, StaffGrowth.Title(p.level) + " " + char.ToLower(role[0]) + role.Substring(1) + (StaffGrowth.FastLearner(p) ? "  ·  fast learner" : ""), 120, 38, w - 130, 16, Hud.Muted, false, 24); Hud.Fit(r, 11);
            var bars = new List<(string, float)> { ("skill", p.skill / 10f), ("speed", p.speed / 10f), ("charm", p.charm / 10f), ("mood", p.morale / 100f) };
            if (p.checkedOut) bars.Add(("honest", p.honesty / 10f));
            for (int i = 0; i < bars.Count; i++) MiniBar(card.transform, 120 + i * 55, 70, 48, bars[i].Item1, bars[i].Item2);
            // What went up last night or this morning.
            if (p.upDay >= 0 && Save.day - p.upDay <= 1)
                for (int k = 0; k < 3; k++) if ((p.upStats & (1 << k)) != 0) Line(card.rectTransform, "+1", 120 + k * 55, 98, 48, 16, Hud.Mint, true, 20);
            LevelBadge(card.transform, p);
            return card.transform;
        }

        public static int TeamLevel(BizState b) => StaffGrowth.TeamLevel(b);

        /// The level on the corner of their face, and how close the next one is.
        void LevelBadge(Transform card, BizWorker p)
        {
            bool top = p.level >= StaffGrowth.MaxLevel;
            var color = p.level >= 11 ? Hud.Gold : p.level >= 5 ? Hud.Mint : new Color(0.62f, 0.72f, 0.86f);
            var dot = Ui.Panel("Level", card, color, true); dot.type = Image.Type.Simple; dot.raycastTarget = false;
            Ui.Place(dot.rectTransform, TopLeft, TopLeft, new Vector2(78, -70), new Vector2(34, 34));
            var n = Ui.Label("Number", dot.transform, Mathf.Max(1, p.level).ToString(), 18, Hud.Ink, true);
            Ui.Stretch(n.rectTransform, 0, 0, 0, 0);
            var bg = Ui.Panel("Progress", card, new Color(1, 1, 1, 0.14f), false, 6f); bg.raycastTarget = false;
            Ui.Place(bg.rectTransform, TopLeft, TopLeft, new Vector2(12, -109), new Vector2(96, 8));
            float v = top ? 1 : Mathf.Clamp(p.xp / StaffGrowth.Need(Mathf.Max(1, p.level)), 0.05f, 1);
            var f = Ui.Panel("Fill", bg.transform, color, false, 6f); f.raycastTarget = false;
            Ui.Place(f.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(96 * v, 8));
        }

        /// Classes for one person, or a workshop for everybody, picked on the dial.
        void OpenTraining(BizState b, BizDef d, BizWorker w)
        {
            var items = new List<RadialDial.Item>();
            void Class(int k, string label, string icon, string what)
            {
                int now = StaffGrowth.Stat(w, k), cost = StaffGrowth.ClassCost(d, now);
                bool full = now >= 10, busy = w.course > 0;
                items.Add(new RadialDial.Item
                {
                    Label = label, Icon = icon, Tag = full ? "Maxed" : now + " to " + (now + 1) + "  ·  $" + cost.ToString("N0"),
                    Sub = full ? w.name + " is already a 10." : busy ? "Already in a class today." : Save.money < cost ? "You need $" + cost.ToString("N0") + "." : what,
                    Enabled = !full && !busy && Save.money >= cost, Current = w.course == k + 1,
                    Pick = () =>
                    {
                        Spend(cost, label);
                        w.course = k + 1; w.morale = Mathf.Min(100, w.morale + 2);
                        Toast(w.name + " is in class today. +1 " + StaffGrowth.Stats[k] + " by tomorrow.");
                        Refresh();
                    },
                });
            }
            Class(0, "Trade class", "open-book", "Better work, happier customers, more stars.");
            Class(1, "Speed drills", "running-shoe", "Serves more people every day.");
            Class(2, "People skills", "speech-balloon", "Customers spend more and leave better reviews.");
            int all = StaffGrowth.WorkshopCost(d, b.staff.Count);
            bool done = b.workshopDay == Save.day;
            items.Add(new RadialDial.Item
            {
                Label = "Team workshop", Icon = "busts-in-silhouette", Tag = "$" + all.ToString("N0"),
                Sub = done ? "They had one today." : Save.money < all ? "You need $" + all.ToString("N0") + "." : "Everyone here learns a day and a half's worth, right now.",
                Enabled = !done && Save.money >= all,
                Pick = () => Workshop(b, d),
            });
            string next = w.level >= StaffGrowth.MaxLevel ? "As good as it gets." : "Next level: " + Mathf.FloorToInt(w.xp) + " of " + StaffGrowth.Need(w.level) + " shift points.";
            string perk = w.level < StaffGrowth.QuickHands ? "At level 5: quick hands, serves 10% more." : w.level < StaffGrowth.Mentor ? "Quick hands. At level 10: a mentor, everyone around them learns faster."
                : w.level < StaffGrowth.Legend ? "Quick hands and a mentor. At level 15: a legend people come in to see." : "Quick hands, a mentor and a legend.";
            Hud.OpenDial(w.name, items, new RadialDial.Options
            {
                Icon = "graduation-cap", Closed = Refresh,
                Text = "Level " + w.level + ", " + StaffGrowth.Title(w.level) + ".\n" + next + "\n\n" + perk + "\n\nThey learn on every shift. Good pay, a busy floor and a strong manager all speed it up.",
            });
        }

        List<BizWorker> Applicants(BizState b, BizDef d)
        {
            if (E.applicantsDay != Save.day || E.applicantsFor != b.id)
            {
                E.applicantsDay = Save.day; E.applicantsFor = b.id;
                E.applicants.Clear();
                var rng = new System.Random(Save.day * 977 + b.id.GetHashCode());
                int n = 2 + rng.Next(3);
                for (int i = 0; i < n; i++) E.applicants.Add(NewWorker(d, rng, rng.Next(Mathf.Max(1, d.Roles.Length - 1)), 2 + rng.Next(3), 6 + rng.Next(5)));
            }
            return E.applicants;
        }

        void CeoPrices(RectTransform a, BizState b, BizDef d)
        {
            if (d.Items.Length == 0) { Line(a, d.Id == "lumen" ? "Lumen earns from app users. Set the subscription price and run sprints on the Product tab." : "Nothing to price here.", 0, 0, 1200, 21, Hud.Muted); return; }
            float r = PriceRatio(b, d);
            Line(a, "Higher earns more per sale, lower brings crowds.  Right now: " + Mathf.RoundToInt(r * 100) + "% average, demand x" + Mathf.Clamp(2f - r, 0.15f, 1.35f).ToString("0.00"), 0, 0, 1240, 19, Hud.Muted, false, 56);
            float w = Mathf.Min(240, 1240f / d.Items.Length - 8);
            for (int i = 0; i < d.Items.Length; i++)
            {
                int k = i;
                var it = d.Items[i];
                int pct = b.prices[i];
                var card = Hud.Card("P", a, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(i * (w + 8), -64), new Vector2(w, 400));
                int price = Mathf.RoundToInt(it.price * pct / 100f);
                Hud.Art(card.transform, ItemArt(it.name, d), new Vector2(0, 112), 140);
                Text Mid(string text, float at, int size, Color c, bool bold)
                {
                    var t = Ui.Label("T", card.transform, text, size, c, bold);
                    Hud.Fit(t, 11);
                    Ui.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -at), new Vector2(w - 16, size + 14));
                    return t;
                }
                Mid(it.name, 168, 20, Color.white, true);
                Mid("$" + price.ToString("N0"), 204, 34, pct > 120 ? Hud.Coral : pct < 85 ? Hud.Gold : Hud.Mint, true);
                Mid(pct + "%  ·  costs you $" + Mathf.RoundToInt(it.cost * Ceo.SupplierCost[b.supplier]).ToString("N0"), 254, 15, Hud.Muted, false);
                float half = (w - 32) / 2;
                Btn(card.transform, "-10%", 12, 284, half, pct > 50, () => { b.prices[k] -= 10; Refresh(); });
                Btn(card.transform, "+10%", 20 + half, 284, half, pct < 200, () => { b.prices[k] += 10; Refresh(); });
                Btn(card.transform, "Fair price", 12, 340, w - 24, pct != 100, () => { b.prices[k] = 100; Refresh(); });
            }
        }

        void CeoSupply(RectTransform a, BizState b, BizDef d)
        {
            Line(a, "Supplier", 0, 0, 600, 22, Hud.Gold, true);
            for (int i = 0; i < 3; i++) { int k = i; PicCard(a, i * 202, 32, 192, 210, ActIcons.Art(new[] { "chart-decreasing", "package", "gem-stone" }[i]), Ceo.SupplierNames[i], new[] { "costs -20%, -0.5 stars", "normal", "costs +25%, +0.5 stars" }[i], null, b.supplier != i, b.supplier == i, () => { b.supplier = k; Refresh(); }); }
            if (Save.dealOn)
            {
                Line(a, "Cleaning dirty cash", 634, 0, 600, 22, Hud.Gold, true);
                for (int i = 0; i < 3; i++) { int k = i; PicCard(a, 634 + i * 202, 32, 192, 210, ActIcons.Art(new[] { "cross-mark", "soap", "money-with-wings" }[i]), Ceo.WashNames[i], new[] { "none", "$" + d.Clean.ToString("N0") + " a day, a little heat", "$" + (d.Clean * 2).ToString("N0") + " a day, 5% audit risk" }[i], null, b.wash != i, b.wash == i, () => { b.wash = k; Refresh(); }); }
            }
            Line(a, "Advertising" + (E.Get("news") != null && b.id != "news" ? "  ·  TV is half price, you own Channel 9" : ""), 0, 258, 900, 22, Hud.Gold, true);
            for (int i = 0; i < 4; i++)
            {
                int k = i; int cost = Ceo.AdCost[i]; if (i == 3 && E.Get("news") != null && b.id != "news") cost /= 2;
                PicCard(a, i * 202, 290, 192, 210, ActIcons.Art(new[] { "cross-mark", "mobile-phone", "megaphone", "television" }[i]), Ceo.AdNames[i], i == 0 ? "free" : "$" + cost + " a day, +" + Mathf.RoundToInt(Ceo.AdLift[i] * 100) + "%", null, b.ads != i, b.ads == i, () => { b.ads = k; Refresh(); });
            }
        }

        void CeoRival(RectTransform a, BizState b, BizDef d)
        {
            Line(a, d.Rival, 0, 0, 800, 28, Hud.Coral, true, 36);
            var bg = Ui.Panel("Bar", a, new Color(1, 1, 1, 0.1f), false, 3f);
            Ui.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -44), new Vector2(800, 22));
            var f = Ui.Panel("Fill", bg.transform, Hud.Coral, false, 3f);
            Ui.Place(f.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(800 * Mathf.Max(0.04f, b.rival), 22));
            Line(a, "Strength " + Mathf.RoundToInt(b.rival * 100) + "%. Keep your stars up and they shrink." + (b.rivalNews != "" ? "\nLatest: " + b.rivalNews : ""), 0, 78, 1240, 19, Hud.Muted, false, 80);
            bool ready = Save.day - b.rivalHit >= 3;
            if (!ready) Line(a, "You can make another move in " + (3 - (Save.day - b.rivalHit)) + " days.", 0, 160, 900, 19, Hud.Gold);
            int slot = 0;
            void Move(string icon, string label, int odds, int cost, Action<bool> act)
            {
                PicCard(a, slot * 249, 196, 239, 310, ActIcons.Art(icon), label, odds + "% it works", cost > 0 ? "$" + cost.ToString("N0") : "Free", ready && Save.money >= cost, false, () =>
                {
                    if (cost > 0) Spend(cost, "Rival move");
                    b.rivalHit = Save.day;
                    act(UnityEngine.Random.Range(0, 100) < odds);
                    Refresh();
                });
                slot++;
            }
            Move("balance-scale", "Match their prices", 90, 0, ok => { BizBoost(b, -10, 7); b.rival = Mathf.Max(0, b.rival - (ok ? 0.15f : 0.05f)); Toast(ok ? d.Rival + " can't keep up with your prices." : "They matched you right back."); });
            Move("megaphone", "Ad blitz", 80, Mathf.Max(2000, d.Price / 40), ok => { b.rival = Mathf.Max(0, b.rival - (ok ? 0.2f : 0.05f)); if (ok) BizBoost(b, 15, 5); Toast(ok ? "Everyone's talking about you, not them." : "The ads were forgettable."); });
            Move("handshake", "Steal their best worker", 60, 3000, ok => { if (ok) { var rng = new System.Random(Save.day); var w = NewWorker(d, rng, 0, 7, 10); w.morale = 85; b.staff.Add(w); b.rival = Mathf.Max(0, b.rival - 0.1f); Toast(w.name + " left " + d.Rival + " for you."); } else Toast("They said no."); });
            if (Save.dealOn)
            {
                Move("speech-balloon", "Spread rumors", 70, 500, ok => { b.rival = Mathf.Max(0, b.rival - (ok ? 0.2f : 0)); if (!ok) b.stars = Mathf.Max(0.5f, b.stars - 0.3f); Toast(ok ? "Their reviews tanked overnight." : "It got traced back to you. Your stars took a hit."); });
                Move("smiling-face-with-sunglasses", "Send the crew", 70, 0, ok => { b.rival = Mathf.Max(0, b.rival - (ok ? 0.4f : 0.1f)); Save.heat = Mathf.Min(100, Save.heat + (ok ? 6 : 14)); Toast(ok ? d.Rival + " closed early all week. Heat +6." : "Someone called the cops. Heat +14."); });
            }
        }

        void CeoGrowth(RectTransform a, BizState b, BizDef d)
        {
            Line(a, "Upgrades", 0, 0, 600, 23, Hud.Gold, true);
            float y, uw = Mathf.Min(300, 1250f / Mathf.Max(1, d.Ups.Length));
            for (int i = 0; i < d.Ups.Length; i++)
            {
                int k = i;
                var u = d.Ups[i];
                bool have = Has(b, i);
                bool after = u.what.Contains("after-dark");
                PicCard(a, i * uw, 34, uw - 10, 290, ActIcons.Name(u.name) != null ? ActIcons.For(u.name) : ActIcons.Art("wrench"), u.name, u.what, have ? "Done" : after && !Save.dealOn ? "After dark only" : "$" + u.cost.ToString("N0"), !have && (!after || Save.dealOn) && CanBuy(Save, u.cost), have, () =>
                {
                    PayBusiness(u.cost, u.name);
                    b.upgrades |= 1 << k;
                    UpgradeBought(b, d, k);
                    Sfx("jingle_skill", 0.6f);
                    Toast(d.Name + ": " + u.name + " done.");
                    Refresh();
                });
            }
            y = 330;
            if (d.MaxLocations > 1)
            {
                y += 10;
                Line(a, "Locations: " + b.locations + " of " + d.MaxLocations + ". Each new one adds 80% more customers and needs more staff.", 0, y, 1000, 20, Hud.Muted); y += 34;
                Btn(a, b.locations >= d.MaxLocations ? "All locations open" : "Open location " + (b.locations + 1) + " · $" + d.LocationCost.ToString("N0"), 0, y, 500, b.locations < d.MaxLocations && CanBuy(Save, d.LocationCost), () =>
                {
                    PayBusiness(d.LocationCost, d.Name + " location");
                    b.locations++;
                    var rng = new System.Random(Save.day * 7 + b.locations);
                    for (int i = 0; i < 2; i++) b.staff.Add(NewWorker(d, rng, i, 4, 7));
                    Toast(d.Name + " location " + b.locations + " is open. Two new hires came with it.");
                    Refresh();
                }, true);
                y += 62;
            }
            y += 16;
            int sell = Mathf.RoundToInt(d.Price * (0.55f + b.stars * 0.06f));
            Btn(a, "Sell " + d.Name + " · $" + sell.ToString("N0"), 0, y, 500, true, () => ConfirmSell(b, d, sell));
        }

        void ConfirmSell(BizState b, BizDef d, int sell)
        {
            Hud.OpenStory("money-bag", "Sell " + d.Name + "?", new Vector2(900, 360), out var body);
            Line(body, "A buyer will pay $" + sell.ToString("N0") + " (based on your " + b.stars.ToString("0.0") + " stars). Your staff stays with the new owner.", 0, 0, 840, 22, Color.white, false, 100);
            Btn(body, "Sell it", 0, 200, 400, true, () =>
            {
                Hud.CloseModal();
                E.owned.Remove(b);
                Save.money += sell;
                OpenBusinesses(); Toast("Sold " + d.Name + " for $" + sell.ToString("N0") + ".");
                if (!Shooting) Save.Write();
            });
            Btn(body, "Keep it", 440, 200, 400, true, Refresh, true);
        }
    }
}
