using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The CEO Desk (one per business) and the Empire phone app (all 20 at a glance).
    public partial class Life
    {
        static readonly string[] CeoPics = { "bar-chart", "handshake", "money-bag", "delivery-truck", "crossed-swords", "chart-increasing" };
        static readonly string[] CeoTabs = { "Overview", "Staff", "Prices", "Supply & ads", "Rival", "Growth" };
        string ceoId;

        int EmpireBadge()
        {
            int n = 0;
            foreach (var b in E.owned) if (b.evt >= 0 || b.report >= 0) n++;
            return n;
        }

        // ---------- Empire app ----------

        public void OpenEmpire()
        {
            Hud.OpenModal("Empire", new Vector2(1300, 700), out var body);
            int worth = 0; foreach (var b in E.owned) worth += Ceo.Def(b.id).Price;
            var sum = Ui.Label("Sum", body, "You own " + E.owned.Count + " of " + Ceo.Defs.Length + " businesses  ·  yesterday " + Money(E.lastTotal) + "  ·  all-time " + Money(E.total) + "  ·  empire bonus +" + Mathf.RoundToInt((EmpireBonus(Save) - 1) * 100) + "%" + (Save.dealOn && E.lastWashed > 0 ? "  ·  cleaned $" + E.lastWashed.ToString("N0") : ""), 20, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1240, 28));
            var cash = Ui.Label("Cash", body, "Cash $" + Save.money.ToString("N0") + (Save.dealOn ? "  ·  dirty $" + Save.dirty.ToString("N0") + " (sellers take it at +25%)" : "") + "  ·  every 5 businesses you own adds 5% to all of them", 18, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(cash.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -30), new Vector2(1240, 26));
            var list = new List<BizDef>();
            foreach (var d in Ceo.Defs) if (E.Get(d.Id) != null) list.Add(d);
            foreach (var d in Ceo.Defs) if (E.Get(d.Id) == null) list.Add(d);
            // Your businesses first, then the ones for sale: tap a picture to run it or read about it.
            const float w = 236, h = 212;
            var content = ScrollArea(body, 66, 0, (list.Count + 4) / 5 * (h + 12));
            for (int i = 0; i < list.Count; i++)
            {
                var d = list[i];
                var b = E.Get(d.Id);
                string id = d.Id;
                var tint = Shapes.Hex(Town.Site(id)?.Color ?? "#FFD166");
                var card = Hud.Card("Business", content, b != null ? new Color(0.24f, 0.86f, 0.59f, 0.22f) : new Color(1, 1, 1, 0.06f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i % 5 * (w + 12), -(i / 5) * (h + 12)), new Vector2(w, h));
                Hud.ArtBand(card.transform, new Vector2(8, -8), new Vector2(w - 16, 116), new Color(tint.r, tint.g, tint.b, 0.7f), BizArt(d), 94).raycastTarget = false;
                var name = Ui.Label("Name", card.transform, d.Name, 19, Color.white, true);
                Hud.Fit(name, 12);
                Ui.Place(name.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(w - 14, 28));
                var t = Ui.Label("Info", card.transform, b != null ? Money(b.lastProfit) : "$" + d.Price.ToString("N0"), 21, b != null ? Hud.Mint : CanBuy(Save, d.Price) ? Hud.Gold : Hud.Muted, true);
                Ui.Place(t.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 27), new Vector2(w - 14, 28));
                var wh = Ui.Label("Where", card.transform, b != null ? Ceo.Stars(b.stars) : BayDistrictName(Town.Site(id)), 14, b != null ? Hud.Gold : Hud.Muted, true);
                Ui.Place(wh.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(w - 14, 20));
                if (b != null && (b.evt >= 0 || b.report >= 0))
                {
                    var bell = Ui.Panel("Alert", card.transform, Hud.Coral, true); bell.type = Image.Type.Simple; bell.raycastTarget = false;
                    Ui.Place(bell.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -12), new Vector2(40, 40));
                    Hud.Art(bell.transform, ActIcons.Art("bell"), Vector2.zero, 28);
                }
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => { Sfx("ui_click_002", 0.5f); if (E.Get(id) != null) OpenCeo(id); else OpenBizAbout(id); });
            }
        }

        string BayDistrictName(Town.BizSite s)
        {
            if (s == null) return "Silver Bay";
            if (s.Id == "golf") return "the Hills";
            if (Array.IndexOf(ItalyBiz, s.Id) >= 0) return "Italia";
            if (Array.IndexOf(SwedenBiz, s.Id) >= 0) return "Sverige";
            if (Array.IndexOf(PineBiz, s.Id) >= 0) return "Pinecrest";
            return Town.BayDistrict(s.Stand) ?? "Silver Bay";
        }

        // ---------- The CEO Desk ----------

        void OpenCeo(string id) => OpenCeo(id, -1);

        void OpenCeo(string id, int tab)
        {
            var b = E.Get(id); var d = Ceo.Def(id);
            if (b == null || d == null) { Toast("You don't own that yet."); return; }
            if (tab < 0) tab = ceoId == id ? Mathf.Max(0, ceoTab) : 0;
            ceoId = id; ceoTab = tab;
            b.visit = Save.day;
            Hud.OpenModal(d.Name + " · CEO Desk", new Vector2(1300, 700), out var body);
            int tabs = CeoTabs.Length + (d.Special != null ? 1 : 0);
            for (int i = 0; i < tabs; i++)
            {
                int k = i;
                string label = i < CeoTabs.Length ? CeoTabs[i] : d.Special;
                var btn = Hud.Pill(body, label, i == tab ? Hud.Gold : new Color(1, 1, 1, 0.1f), i == tab ? Hud.Ink : Color.white, 19, () => OpenCeo(id, k));
                Ui.Place((RectTransform)btn.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 176, 0), new Vector2(168, 50));
                Hud.Art(btn.transform, i < CeoPics.Length ? ActIcons.Art(CeoPics[i]) : BizArt(d), new Vector2(-62, 0), 34);
                var tl = btn.GetComponentInChildren<Text>(); Hud.Fit(tl, 12); Ui.Stretch(tl.rectTransform, 42, 8, 2, 2);
            }
            var area = Ui.Rect("Area", body);
            Ui.Stretch(area, 0, 0, 62, 0);
            switch (tab)
            {
                case 0: CeoOverview(area, b, d); break;
                case 1: CeoStaff(area, b, d); break;
                case 2: CeoPrices(area, b, d); break;
                case 3: CeoSupply(area, b, d); break;
                case 4: CeoRival(area, b, d); break;
                case 5: CeoGrowth(area, b, d); break;
                default: FlagTab(area, b, d); break;
            }
        }
        int ceoTab;

        void Refresh() { if (ceoId != null) OpenCeo(ceoId, ceoTab); }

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

        void CeoOverview(RectTransform a, BizState b, BizDef d)
        {
            float cap = Capacity(b, d);
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 162, 0), new Vector2(152, 178), icon, value, label, c);
            Stat(0, "glowing-star", b.stars.ToString("0.0"), "Heading for " + StarsTarget(b, d).ToString("0.0"), Hud.Gold);
            Stat(1, "beaming-face-with-smiling-eyes", b.lastCustomers.ToString("N0"), b.lastLost > 0 ? b.lastLost + " turned away" : d.Id == "lumen" ? "New users" : "Customers", b.lastLost > 0 ? Hud.Coral : (Color?)null);
            Stat(2, "money-bag", Money(b.lastProfit), "Yesterday", b.lastProfit >= 0 ? Hud.Mint : Hud.Coral);
            Stat(3, "spiral-calendar", Money(b.weekRev), "This week");
            Stat(4, "man-cook", b.staff.Count.ToString(), "Staff, room for " + Mathf.RoundToInt(cap));
            // Profit chart, last 14 days.
            var chart = Ui.Panel("Chart", a, new Color(1, 1, 1, 0.05f), false, 2f);
            Ui.Place(chart.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -190), new Vector2(800, 170));
            float max = 1; foreach (var p in b.history) max = Mathf.Max(max, Mathf.Abs(p));
            for (int i = 0; i < b.history.Count; i++)
            {
                float v = b.history[i];
                var bar = Ui.Panel("Bar", chart.transform, v >= 0 ? Hud.Mint : Hud.Coral, false, 3f);
                float h = Mathf.Max(4, Mathf.Abs(v) / max * 70);
                Ui.Place(bar.rectTransform, new Vector2(0, 0.5f), new Vector2(0, v >= 0 ? 0 : 1), new Vector2(20 + i * 55, 0), new Vector2(40, h));
            }
            Line(a, "Profit, last " + b.history.Count + " days", 12, 196, 400, 16, Hud.Muted);
            // What needs you.
            float y = 0;
            if (b.evt >= 0) { var ev = EventOf(b, d, b.evt); Btn(a, "Decide: " + ev.Title, 830, y, 400, true, () => OpenBizEvent(b.id), true); y += 62; }
            if (b.report >= 0)
            {
                var r = Reports[b.report];
                Line(a, "Weekly report: " + r.title, 830, y, 400, 22, Hud.Gold, true); y += 32;
                Line(a, r.text, 830, y, 400, 18, Hud.Muted, false, 50); y += 54;
                Btn(a, r.a, 830, y, 400, true, () => { ApplyReport(b, true); Refresh(); }, true, 64); y += 72;
                Btn(a, r.b, 830, y, 400, true, () => { ApplyReport(b, false); Refresh(); }); y += 64;
            }
            if (b.rivalNews != "" && Save.day - b.rivalMove <= 2) { Line(a, "Rival news: " + b.rivalNews, 830, y, 400, 18, Hud.Coral, false, 80); y += 86; }
            if (y == 0) Line(a, d.Boss + ": \"" + BossLine(b.id) + "\"", 830, 0, 400, 20, Color.white, false, 160);
            Btn(a, "Go there", 830, 470, 195, true, () => { Hud.CloseModal(); GoToSite(b.id); });
            Btn(a, "Empire app", 1035, 470, 195, true, () => OpenEmpire());
        }

        void CeoStaff(RectTransform a, BizState b, BizDef d)
        {
            int wages = 0; foreach (var w in b.staff) wages += w.wage;
            Line(a, b.staff.Count + " staff  ·  wages $" + wages.ToString("N0") + "/day  ·  a manager keeps things running when you're away", 0, 0, 1240, 19, Hud.Muted);
            var content = ScrollArea(a, 34, 0, (b.staff.Count + 4) * 80 + 60);
            float y = 0;
            foreach (var w in b.staff)
            {
                var worker = w;
                var row = Hud.Card("W", content, new Color(1, 1, 1, 0.06f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1224, 72));
                StaffLook(row.transform, w, w.manager ? "Manager" : d.Roles[Mathf.Clamp(w.role, 0, d.Roles.Length - 1)], w.manager, "$" + w.wage + (w.wage < w.ask ? " (wants $" + w.ask + ")" : ""));
                MiniBar(row.transform, 566, 18, 78, "mood", w.morale / 100f);
                Btn(row.transform, "-$10", 660, 10, 80, w.wage > 40, () => { worker.wage -= 10; worker.morale = Mathf.Max(0, worker.morale - 4); Refresh(); });
                Btn(row.transform, "+$10", 748, 10, 80, true, () => { worker.wage += 10; worker.morale = Mathf.Min(100, worker.morale + 3); Refresh(); });
                Btn(row.transform, w.checkedOut ? "Checked" : "Check $250", 836, 10, 130, !w.checkedOut, () => { if (Save.money < 250) { Toast("You need $250.", true); return; } Spend(250, "Background check"); worker.checkedOut = true; Toast(worker.name + "'s honesty: " + worker.honesty + "/10." + (worker.honesty <= 3 ? " They've been skimming the register." : "")); Refresh(); });
                Btn(row.transform, w.manager ? "Manager" : "Promote", 974, 10, 120, !w.manager, () => { foreach (var o in b.staff) o.manager = false; worker.manager = true; worker.wage += 60; worker.ask = worker.wage; worker.morale = Mathf.Min(100, worker.morale + 20); Toast(worker.name + " runs " + d.Name + " when you're not there now."); Refresh(); });
                Btn(row.transform, "Fire", 1102, 10, 108, true, () => { b.staff.Remove(worker); BizMorale(b, -5); Toast(worker.name + " cleared out their locker."); Refresh(); });
                y += 80;
            }
            y += 10;
            Line(content, "Applicants today", 0, y, 600, 22, Hud.Gold, true); y += 34;
            var apps = Applicants(b, d);
            if (apps.Count == 0) { Line(content, "Nobody else applied today. New applicants come every morning.", 0, y, 900, 19, Hud.Muted); y += 40; }
            foreach (var w in apps)
            {
                var worker = w;
                var row = Hud.Card("A", content, new Color(1, 0.82f, 0.4f, 0.08f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1224, 72));
                StaffLook(row.transform, w, d.Roles[Mathf.Clamp(w.role, 0, d.Roles.Length - 1)], false, "wants $" + w.ask);
                Btn(row.transform, "Hire · $" + w.ask + "/day", 960, 10, 250, true, () => { E.applicants.Remove(worker); worker.morale = 75; b.staff.Add(worker); Toast(worker.name + " starts tomorrow."); Refresh(); }, true);
                y += 80;
            }
        }

        /// Who they are and what they're good at, as a picture and bars.
        void StaffLook(Transform row, BizWorker w, string role, bool boss, string pay)
        {
            ArtTile(row, new Vector2(8, -8), 56, new Color(1, 1, 1, 0.1f), boss ? ActIcons.Art("crown") : ActIcons.Art(ActIcons.Name(role) ?? "beaming-face-with-smiling-eyes"), 44);
            var n = Line((RectTransform)row, w.name, 74, 8, 200, 20, Color.white, true); Hud.Fit(n, 12);
            var r = Line((RectTransform)row, role + "  ·  " + pay, 74, 38, 200, 16, Hud.Muted, false, 26); Hud.Fit(r, 10);
            MiniBar(row, 286, 18, 60, "skill", w.skill / 10f);
            MiniBar(row, 356, 18, 60, "speed", w.speed / 10f);
            MiniBar(row, 426, 18, 60, "charm", w.charm / 10f);
            if (w.checkedOut) MiniBar(row, 496, 18, 60, "honest", w.honesty / 10f);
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
            float y = 70;
            for (int i = 0; i < d.Items.Length; i++)
            {
                int k = i;
                var it = d.Items[i];
                int pct = b.prices[i];
                var row = Hud.Card("P", a, new Color(1, 1, 1, 0.06f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1240, 72));
                int price = Mathf.RoundToInt(it.price * pct / 100f);
                ArtTile(row.transform, new Vector2(8, -8), 56, new Color(1, 1, 1, 0.1f), ActIcons.Name(it.name) != null ? ActIcons.For(it.name) : BizArt(d), 44);
                Line((RectTransform)row.transform, it.name, 78, 10, 420, 22, Color.white, true);
                Line((RectTransform)row.transform, "$" + price.ToString("N0") + " (" + pct + "%)  ·  costs you $" + Mathf.RoundToInt(it.cost * Ceo.SupplierCost[b.supplier]).ToString("N0"), 78, 40, 560, 17, pct > 120 ? Hud.Coral : pct < 85 ? Hud.Gold : Hud.Muted);
                Btn(row.transform, "-10%", 700, 10, 110, pct > 50, () => { b.prices[k] -= 10; Refresh(); });
                Btn(row.transform, "Fair", 820, 10, 110, pct != 100, () => { b.prices[k] = 100; Refresh(); });
                Btn(row.transform, "+10%", 940, 10, 110, pct < 200, () => { b.prices[k] += 10; Refresh(); });
                y += 80;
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
            Hud.OpenModal("Sell " + d.Name + "?", new Vector2(900, 360), out var body);
            Line(body, "A buyer will pay $" + sell.ToString("N0") + " (based on your " + b.stars.ToString("0.0") + " stars). Your staff stays with the new owner.", 0, 0, 840, 22, Color.white, false, 100);
            Btn(body, "Sell it", 0, 200, 400, true, () =>
            {
                Hud.CloseModal();
                E.owned.Remove(b);
                Save.money += sell;
                Toast("Sold " + d.Name + " for $" + sell.ToString("N0") + ".");
                if (!Shooting) Save.Write();
            });
            Btn(body, "Keep it", 440, 200, 400, true, () => OpenCeo(b.id), true);
        }
    }
}
