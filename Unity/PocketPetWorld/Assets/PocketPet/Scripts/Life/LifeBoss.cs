using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Running what you own. "My Businesses" is one page: whatever needs a decision is on the left with its
    /// choices right there, one after another until nothing is left, and every business you own is on the right.
    /// Tapping one opens its page (OpenCeo): its photo and the way out on the left, its seven parts across the
    /// top with how each one is doing, and the quick moves that most days need.
    public partial class Life
    {
        string bossLand = "all";

        // ---------- What needs you ----------

        static bool NeedsYou(BizState b) => b.evt >= 0 || b.report >= 0;

        /// How many decisions are waiting. The phone's badge and the Businesses app show it.
        int EmpireBadge() { int n = 0; foreach (var b in E.owned) n += (b.evt >= 0 ? 1 : 0) + (b.report >= 0 ? 1 : 0); return n; }

        /// The phone keeps its red number until you've read the texts and made the decisions.
        void PhoneBadge() => Hud.SetPhoneBadge(Mathf.Max(Unread, EmpireBadge()));

        List<BizState> Waiting()
        {
            var l = E.owned.FindAll(NeedsYou);
            // Surprises before weekly reports, oldest first.
            l.Sort((a, b) => (a.evt >= 0) != (b.evt >= 0) ? (a.evt >= 0 ? -1 : 1) : a.evtDay != b.evtDay ? a.evtDay.CompareTo(b.evtDay) : E.owned.IndexOf(a).CompareTo(E.owned.IndexOf(b)));
            return l;
        }

        static readonly Color Dim = Shapes.Hex("#18203A");

        /// The see-through white cards of the older parts in the phone's own blues.
        static void Navy(Transform area)
        {
            foreach (var i in area.GetComponentsInChildren<Image>(true))
            {
                var c = i.color; if (c.r < 0.99f || c.g < 0.99f || c.b < 0.99f || c.a < 0.02f || c.a > 0.16f || i.name == "Bar" || i.name == "Progress") continue;
                i.color = c.a <= 0.045f ? Dim : c.a <= 0.105f ? Panel1 : Panel2;
            }
        }

        static readonly (string word, string icon)[] ChoiceArt =
        {
            ("promo", "megaphone"), ("staff", "man-cook"), ("enjoy", "party-popper"), ("sit them", "speech-balloon"), ("dinner", "pizza"), ("grow up", "crossed-swords"), ("clean", "soap"),
            ("slip", "money-with-wings"), ("pay ", "money-with-wings"), ("reply", "speech-balloon"), ("clap back", "megaphone"), ("generator", "high-voltage"),
        };
        static string ChoiceIcon(string label)
        {
            string low = label.ToLower();
            foreach (var (word, icon) in ChoiceArt) if (low.Contains(word)) return icon;
            return ActIcons.Name(label) ?? "thinking-face";
        }

        /// The decision at a business with every choice as a button. `then` runs once you've picked.
        void DecideCard(Transform p, float x, float y, float w, float h, BizState b, bool photo, Action then)
        {
            var d = DefOf(b); var place = PlaceOf(b.id);
            var card = Box(p, x, y, w, h, Panel1); float top = 18;
            if (photo)
            {
                var pic = PhotoCard(card.transform, 0, 0, w, 168, PhotoOf(place), ArtOf(place), ColorOf(place), false, () => OpenCeo(b.id, 0));
                FlagTag(pic, place.Land, "Needs you", 14, 14); CardWords(pic, d.Name, d.Boss, 28); top = 178;
            }
            var choices = new List<(string label, int odds, string icon, Action pick)>(); string title, text;
            if (b.evt >= 0)
            {
                var ev = EventOf(b, d, b.evt); title = ev.Title; text = ev.Text;
                foreach (var o in ev.Options)
                {
                    if (o.Item2 <= 0) continue;
                    var opt = o;
                    choices.Add((opt.Item1, opt.Item2, ChoiceIcon(opt.Item1), () => { bool ok = UnityEngine.Random.Range(0, 100) < opt.Item2; b.evt = -1; opt.Item3(this, b, ok); }));
                }
            }
            else
            {
                var r = Reports[b.report]; title = r.title; text = r.text + " This week: " + Money(b.weekRev) + ".";
                choices.Add((r.a, 0, new[] { "spiral-calendar", "money-bag", "wrench", "glowing-star", "crossed-swords" }[b.report], () => ApplyReport(b, true)));
                choices.Add((r.b, 0, "cross-mark", () => ApplyReport(b, false)));
            }
            Words(card.transform, title, 24, top, w - 48, 40, 28, Hud.Gold);
            var say = Words(card.transform, text, 24, top + 42, w - 48, 84, 20, Color.white, TextAnchor.UpperLeft, false); say.horizontalOverflow = HorizontalWrapMode.Wrap;
            float cy = top + 134, gap = 10, ch = Mathf.Min(96, (h - cy - 16 - gap * (choices.Count - 1)) / choices.Count);
            for (int i = 0; i < choices.Count; i++)
            {
                var c = choices[i];
                var btn = Box(card.transform, 16, cy + i * (ch + gap), w - 32, ch, Panel2, () => { c.pick(); PhoneBadge(); if (!Shooting) Save.Write(); then(); }); btn.name = "Choice";
                float art = Mathf.Min(54, ch - 14); Pic(btn.transform, c.icon, 16, (ch - art) / 2, art);
                var t = Words(btn.transform, c.label, 84, 4, w - 32 - 84 - (c.odds > 0 ? 104 : 16), ch - 8, 21, Color.white); t.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (c.odds <= 0) continue;
                var tag = Ui.Panel("Odds", btn.transform, c.odds >= 75 ? Hud.Mint : c.odds >= 50 ? Hud.Gold : Hud.Coral, false, 2f); tag.raycastTarget = false; At(tag.rectTransform, w - 32 - 96, (ch - 42) / 2, 82, 42);
                Ui.Stretch(Ui.Label("N", tag.transform, c.odds + "%", 22, Hud.Ink, true).rectTransform);
            }
        }

        // ---------- My Businesses ----------

        /// The page itself. With an id, that business's decision comes first.
        public void OpenBusinesses(string first = null)
        {
            var body = PhonePage("My Businesses", "briefcase"); PhoneBadge();
            float x = 0;
            foreach (var land in NationIds)
            {
                string l = land; int n = E.owned.FindAll(b => Nation(PlaceOf(b.id).Land) == l).Count + (l == "" ? R.biz.Count + (R.office ? 1 : 0) + (R.apts ? 1 : 0) : 0);
                if (n == 0 && l != "" && l != "italy" && l != "sweden") continue;
                x += LandChip(body, x, 0, l, LandName(l), n, bossLand == l, () => { bossLand = bossLand == l ? "all" : l; OpenBusinesses(); });
            }
            IconButton(body, PhoneW - 230, 0, 230, 62, "key", "My Places", Panel2, Color.white, OpenMyPlaces, 22);
            IconButton(body, PhoneW - 474, 0, 230, 62, "house-with-garden", "Buy more", Panel2, Color.white, () => { saleGroup = "Business"; OpenForSale(); }, 22);

            var far = SideBizes.FindAll(s => s.Owned(this)); if (E.owned.Count > 0 || HasProperty || far.Count > 0) Badge(IconButton(body, PhoneW - 718, 0, 230, 62, "necktie", "Agents", Hud.Mint, Hud.Ink, OpenAgents, 22), OpenSectors().Count, -4, -8);

            const float top = 80, lw = 640; float h = PhoneH - top;
            var wait = Waiting(); int made = R.lastOffice + R.lastApts + R.lastBiz; foreach (var b in E.owned) made += b.lastProfit; foreach (var s in far) made += s.Made(this);
            if (E.owned.Count == 0 && far.Count == 0 && R.biz.Count == 0 && !R.office && !R.apts)
            {
                var none = PhotoCard(body, 0, top, PhoneW, h, PlacePhoto("app-sale"), null, Panel1, false, () => { saleGroup = "Business"; OpenForSale(); });
                CardWords(none, "Buy your first business", "It earns every day while you play", 40, 110);
                IconButton(none, 16, h - 100, 360, 80, "briefcase", "See what's for sale", Hud.Mint, Hud.Ink, () => { saleGroup = "Business"; OpenForSale(); });
                return;
            }
            if (wait.Count > 0)
            {
                var b = wait.Find(o => o.id == first) ?? wait[0];
                DecideCard(body, 0, top, lw, h, b, true, () => OpenBusinesses());
                int left = EmpireBadge(); if (left > 1) { var more = Ui.Panel("More", body, Hud.Coral, false, 2f); more.raycastTarget = false; At(more.rectTransform, lw - 186, top + 14, 172, 46); Ui.Stretch(Ui.Label("N", more.transform, left + " waiting", 21, Color.white, true).rectTransform); }
            }
            else
            {
                var c = Box(body, 0, top, lw, h, Panel1); Pic(c.transform, "check-mark-button", 30, 30, 100);
                Words(c.transform, "Nothing needs you", 150, 34, lw - 170, 50, 34, Color.white); Words(c.transform, "Decisions show up here with their choices", 150, 84, lw - 170, 36, 21, Hud.Muted);
                Words(c.transform, Money(made), 30, 186, lw - 60, 96, 76, made >= 0 ? Hud.Mint : Hud.Coral); Words(c.transform, "made yesterday", 34, 280, lw - 60, 38, 25, Color.white);
                int five = E.owned.Count % 5; Words(c.transform, "Empire bonus +" + Mathf.RoundToInt((EmpireBonus(Save) - 1) * 100) + "%", 34, 360, lw - 60, 40, 26, Hud.Gold);
                for (int i = 0; i < 5; i++) { var s = Ui.Panel("Step", c.transform, i < five ? Hud.Gold : new Color(1, 1, 1, 0.12f), false, 3f); s.raycastTarget = false; At(s.rectTransform, 34 + i * 116, 410, 104, 22); }
                Words(c.transform, (5 - five) + " more for another +5% on all of them", 34, 444, lw - 60, 36, 21, Hud.Muted);
            }

            // Everything you own: the ones that need you first, then the best earners.
            var cards = new List<(OwnPlace p, BizState b, int profit, Action open)>();
            foreach (var o in E.owned) { var b = o; cards.Add((PlaceOf(b.id), b, b.lastProfit, () => OpenCeo(b.id, 0))); }
            if (R.office) cards.Add((PlaceOf("halden"), null, R.lastOffice, () => OpenFrom(() => OpenBusinesses(), () => OpenRealtyApp(0))));
            if (R.apts) cards.Add((PlaceOf("tower"), null, R.lastApts, () => OpenFrom(() => OpenBusinesses(), () => OpenRealtyApp(0))));
            foreach (var id in R.biz) { var s = Array.Find(Shops, k => k.id == id); if (PlaceOf(id) != null) cards.Add((PlaceOf(id), null, s.daily, () => OpenFrom(() => OpenBusinesses(), () => OpenRealtyApp(2)))); }
            foreach (var s in far) { var p = AgentPlace(s.Key); cards.Add((p, null, s.Made(this), () => OpenPlaceFrom(p, null, () => OpenBusinesses()))); }
            cards.RemoveAll(c => bossLand != "all" && Nation(c.p.Land) != bossLand);
            cards.Sort((a, b) => { bool na = a.b != null && NeedsYou(a.b), nb = b.b != null && NeedsYou(b.b); return na != nb ? (na ? -1 : 1) : a.profit != b.profit ? b.profit.CompareTo(a.profit) : string.CompareOrdinal(a.p.Key, b.p.Key); });
            const float gx = lw + 18, cw = 304, cardH = 272, gap = 14;
            var grid = Drag(body, gx, top, PhoneW - gx, h, new Vector2(PhoneW - gx, Mathf.Max(h, (cards.Count + 2) / 3 * (cardH + gap) - gap)), "businesses");
            for (int i = 0; i < cards.Count; i++)
            {
                var k = cards[i]; var c = PhotoCard(grid, i % 3 * (cw + gap), i / 3 * (cardH + gap), cw, cardH, PhotoOf(k.p), AgentArt(k.p), ColorOf(k.p), false, k.open);
                Flag(c, k.p.Land, 14, 14, 48); CardWords(c, k.p.Name, k.b != null ? Ceo.Stars(k.b.stars) + "  ·  team Lv " + TeamLevel(k.b) : k.p.What);
                PriceTag(c, Money(k.profit), 14, cardH - 122);
                if (k.b != null) Badge(c, (k.b.evt >= 0 ? 1 : 0) + (k.b.report >= 0 ? 1 : 0), 12, 12);
                var runs = k.b != null ? AgentOf(k.b) : AgentFor(far.Find(s => s.Key == k.p.Key)?.Sector ?? "property"); if (runs != null && (k.b == null || !NeedsYou(k.b))) AgentFace(c, cw - 70, 12, 58, runs);
            }
        }

        // ---------- One business ----------

        static readonly string[] CeoPics = { "bar-chart", "man-cook", "money-bag", "delivery-truck", "crossed-swords", "chart-increasing" };
        static readonly string[] CeoTabs = { "Today", "Team", "Prices", "Supply", "Rival", "Grow" };
        string ceoId; int ceoTab; Action ceoBack;

        void OpenCeo(string id) => OpenCeo(id, 0);

        void OpenCeo(string id, int tab) { ceoBack = Hud.Back; ShowCeo(id, tab); }

        /// The same page again after a change, or another part of it: the way back stays what it was.
        void Refresh() { if (ceoId != null) ShowCeo(ceoId, ceoTab); }

        void ShowCeo(string id, int tab)
        {
            var b = E.Get(id); var d = Ceo.Def(id);
            if (b == null || d == null) { Toast("You don't own that yet."); return; }
            ceoId = id; ceoTab = tab; b.visit = Save.day;
            var place = PlaceOf(id);
            var body = PhonePage(d.Name, "briefcase", ceoBack ?? (() => OpenBusinesses()));

            // Left: the place, the next one you own, and every way out.
            const float lw = 330, x0 = 350, w = PhoneW - x0;
            var pic = PhotoCard(body, 0, 0, lw, 300, PhotoOf(place), ArtOf(place), ColorOf(place), false, () => ShowCeo(id, 0));
            FlagTag(pic, place.Land, CityOf(place.Land), 14, 14); CardWords(pic, Money(b.lastProfit) + " yesterday", Ceo.Stars(b.stars) + "  ·  " + BayDistrictName(PocketPet.Town.Site(id)), 25);
            int at = E.owned.IndexOf(b), of = E.owned.Count;
            var flip = Box(body, 0, 314, lw, 70, Panel1); Words(flip.transform, (at + 1) + " of " + of, 80, 0, lw - 160, 70, 23, Color.white, TextAnchor.MiddleCenter);
            if (of > 1) foreach (int step in new[] { -1, 1 })
            {
                string to = E.owned[(at + step + of) % of].id;
                var a = Box(flip.transform, step < 0 ? 0 : lw - 78, 0, 78, 70, Panel2, () => ShowCeo(to, ceoTab < CeoTabs.Length ? ceoTab : 0)); a.name = step < 0 ? "Previous" : "Next";
                Pic(a.transform, step < 0 ? "left-arrow" : "right-arrow", 19, 15, 40);
            }
            IconButton(body, 0, 398, lw, 74, "compass", "Take me there", Hud.Mint, Hud.Ink, () => TakeMeThere(place), 25);
            var all = IconButton(body, 0, 486, lw, 70, "briefcase", "My Businesses", Panel2, Color.white, () => OpenBusinesses(), 23); Badge(all, EmpireBadge(), -6, -6);
            IconButton(body, 0, 570, lw, 70, "key", "My Places", Panel2, Color.white, OpenMyPlaces, 23);

            // Its parts, each showing how it's doing.
            int ups = 0; for (int i = 0; i < d.Ups.Length; i++) if (Has(b, i)) ups++;
            var now = new[] { NeedsYou(b) ? "Needs you" : "All good", b.staff.Count + "  ·  Lv " + TeamLevel(b), d.Items.Length > 0 ? Mathf.RoundToInt(PriceRatio(b, d) * 100) + "%" : "Set for you", Ceo.SupplierNames[b.supplier], Mathf.RoundToInt(b.rival * 100) + "% strong", ups + " of " + d.Ups.Length + " built" };
            int tabs = CeoTabs.Length + (d.Special != null ? 1 : 0); const float g = 10; float tw = (w - g * (tabs - 1)) / tabs;
            for (int i = 0; i < tabs; i++)
            {
                int k = i; bool on = i == tab, special = i >= CeoTabs.Length;
                var t = Box(body, x0 + i * (tw + g), 0, tw, 78, on ? Hud.Gold : Panel1, () => ShowCeo(id, k)); t.name = "Tab";
                Pic(t.transform, special ? BizArt(d) : ActIcons.Art(CeoPics[i]), 10, 16, 46);
                Words(t.transform, special ? d.Special : CeoTabs[i], 64, special ? 0 : 10, tw - 70, special ? 78 : 34, 21, on ? Hud.Ink : Color.white);
                if (!special) Words(t.transform, now[i], 64, 42, tw - 70, 26, 16, on ? Hud.Ink : i == 0 && NeedsYou(b) ? Hud.Coral : Hud.Muted);
            }
            var area = Ui.Rect("Area", body); At(area, x0, 94, w, PhoneH - 94);
            switch (tab)
            {
                case 0: CeoToday(area, b, d); break;
                case 1: CeoStaff(area, b, d); break;
                case 2: CeoPrices(area, b, d); break;
                case 3: CeoSupply(area, b, d); break;
                case 4: CeoRival(area, b, d); break;
                case 5: CeoGrowth(area, b, d); break;
                default: FlagTab(area, b, d); break;
            }
            Navy(area);
        }

        /// Today: how it went, two weeks of profit, the four moves most days need, and what needs you.
        void CeoToday(RectTransform a, BizState b, BizDef d)
        {
            const float lw = 790, gap = 14, rx = lw + 18; float rw = a.sizeDelta.x - rx, h = a.sizeDelta.y, sw = (lw - gap * 3) / 4;
            PicStat(a, new Vector2(0, 0), new Vector2(sw, 158), "money-bag", Money(b.weekRev), "This week");
            PicStat(a, new Vector2(sw + gap, 0), new Vector2(sw, 158), "beaming-face-with-smiling-eyes", b.lastCustomers.ToString("N0"), b.lastLost > 0 ? b.lastLost + " turned away" : d.Id == "lumen" ? "New users" : "Customers", b.lastLost > 0 ? Hud.Coral : (Color?)null);
            PicStat(a, new Vector2((sw + gap) * 2, 0), new Vector2(sw, 158), "glowing-star", b.stars.ToString("0.0"), "Heading for " + StarsTarget(b, d).ToString("0.0"), Hud.Gold);
            PicStat(a, new Vector2((sw + gap) * 3, 0), new Vector2(sw, 158), "man-cook", Mathf.RoundToInt(Capacity(b, d)).ToString("N0"), "Can serve a day");

            var chart = Box(a, 0, 172, lw, 172, Panel1); float max = 1; foreach (var p in b.history) max = Mathf.Max(max, Mathf.Abs(p));
            Words(chart.transform, b.history.Count == 0 ? "Profit shows up here tomorrow" : "Profit, last " + b.history.Count + " days", 18, 8, 500, 28, 18, Hud.Muted);
            for (int i = 0; i < b.history.Count; i++)
            {
                float v = b.history[i], bh = Mathf.Max(5, Mathf.Abs(v) / max * 60); var bar = Ui.Panel("Bar", chart.transform, v >= 0 ? Hud.Mint : Hud.Coral, false, 3f); bar.raycastTarget = false;
                At(bar.rectTransform, 18 + i * 54, v >= 0 ? 102 - bh : 104, 42, bh);
            }

            // The quick moves.
            const float qy = 358; float qh = h - qy; int slot = 0;
            void Quick(string icon, string name, string sub, bool on, string whyNot, Action go)
            {
                var c = Box(a, slot * (sw + gap), qy, sw, qh, on ? Panel2 : Dim, () => { if (!on) { Toast(whyNot); return; } go(); }); slot++;
                Pic(c.transform, icon, sw / 2 - 42, 14, 84).color = new Color(1, 1, 1, on ? 1 : 0.4f);
                Words(c.transform, name, 6, 106, sw - 12, 34, 22, on ? Color.white : Hud.Muted, TextAnchor.MiddleCenter); Words(c.transform, sub, 6, 140, sw - 12, 30, 17, on ? Hud.Gold : Hud.Muted, TextAnchor.MiddleCenter);
            }
            BizWorker best = null; foreach (var w in Applicants(b, d)) if (best == null || w.skill + w.speed + w.charm > best.skill + best.speed + best.charm) best = w;
            Quick("handshake", "Hire the best", best != null ? best.name.Split(' ')[0] + "  ·  $" + best.ask + " a day" : "Nobody left today", best != null, "New people apply every morning.", () => Hire(b, best));
            int under = 0, raise = 0; foreach (var w in b.staff) if (w.wage < w.ask) { under++; raise += w.ask - w.wage; }
            Quick("money-with-wings", "Fair raises", under > 0 ? under + (under == 1 ? " person" : " people") + "  ·  +$" + raise + " a day" : "Everyone's happy", under > 0, "Everyone already gets what they ask for.", () =>
            {
                foreach (var w in b.staff) if (w.wage < w.ask) { w.morale = Mathf.Min(100, w.morale + 3 * Mathf.CeilToInt((w.ask - w.wage) / 10f)); w.wage = w.ask; }
                Toast("Raises went out at " + d.Name + "."); Refresh();
            });
            int class_ = StaffGrowth.WorkshopCost(d, b.staff.Count); bool had = b.workshopDay == Save.day;
            Quick("graduation-cap", "Train the team", had ? "Done today" : "$" + class_.ToString("N0"), !had && b.staff.Count > 0 && Save.money >= class_, had ? "They had a workshop today." : b.staff.Count == 0 ? "Hire someone first." : "You need $" + class_.ToString("N0") + ".", () => Workshop(b, d));
            int next = -1; for (int i = 0; i < d.Ups.Length; i++) if (!Has(b, i) && (Save.dealOn || !d.Ups[i].what.Contains("after-dark")) && (next < 0 || d.Ups[i].cost < d.Ups[next].cost)) next = i;
            Quick("building-construction", next >= 0 ? d.Ups[next].name : "All built", next >= 0 ? "$" + d.Ups[next].cost.ToString("N0") : "Every upgrade", next >= 0, "Every upgrade is in.", () => ShowCeo(b.id, 5));

            // What needs you, or what your manager thinks you should do next.
            if (NeedsYou(b)) { DecideCard(a, rx, 0, rw, h, b, false, Refresh); return; }
            var say = Box(a, rx, 0, rw, h, Panel1);
            NameFace(say.transform, new Vector2(20, -20), 104, d.Boss, d.Boss.Length * 31 + d.Boss[0], "#C9962E"); Words(say.transform, d.Boss, 140, 34, rw - 156, 40, 27, Color.white); Words(say.transform, "Runs the floor", 140, 74, rw - 156, 30, 19, Hud.Muted);
            var line = Words(say.transform, "\"" + BossLine(b.id) + "\"", 24, 146, rw - 48, 124, 23, Color.white, TextAnchor.UpperLeft, false); line.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (b.rivalNews != "" && Save.day - b.rivalMove <= 2) { var news = Words(say.transform, b.rivalNews, 24, 280, rw - 48, 84, 19, Hud.Coral, TextAnchor.UpperLeft, false); news.horizontalOverflow = HorizontalWrapMode.Wrap; }
            AgentStrip(say.transform, 20, 370, rw - 40, b, d);
            var (goTab, goIcon, goText) = b.lastLost > 0 ? (1, "handshake", "Add people") : b.rival > 0.6f ? (4, "crossed-swords", "Hit back") : b.ads == 0 ? (3, "megaphone", "Run some ads") : next >= 0 ? (5, "chart-increasing", "Grow it") : (2, "money-bag", "Check prices");
            IconButton(say.transform, 20, h - 104, rw - 40, 84, goIcon, goText, Hud.Mint, Hud.Ink, () => ShowCeo(b.id, goTab), 27);
        }

        void Hire(BizState b, BizWorker w)
        {
            E.applicants.Remove(w); w.morale = 75; b.staff.Add(w); Toast(w.name + " starts tomorrow."); Refresh();
        }

        void Workshop(BizState b, BizDef d)
        {
            Spend(StaffGrowth.WorkshopCost(d, b.staff.Count), "Team workshop");
            b.workshopDay = Save.day;
            int ups = 0;
            foreach (var o in b.staff) if (StaffGrowth.Learn(d, o, StaffGrowth.WorkshopPoints, Save.day) > 0) ups++;
            Sfx("jingle_skill", 0.6f);
            Toast("Great workshop at " + d.Name + "." + (ups > 0 ? " " + ups + (ups == 1 ? " person" : " people") + " leveled up." : " Everyone's a little closer to the next level."));
            Refresh();
        }
    }
}
