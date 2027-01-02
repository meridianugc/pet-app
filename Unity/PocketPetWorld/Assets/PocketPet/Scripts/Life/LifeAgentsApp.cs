using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// The Agents pages of the phone: every sector as a photo, three faces to pick from for a job, and one agent's
    /// own page with what they did and the businesses they run.
    public partial class Life
    {
        static readonly string[] HerSuits = { "Suit_Female", "Casual3_Female" }, HisSuits = { "Suit_Male", "Casual3_Male" };

        static readonly int[] SuitTops = { 102, 106, 108, 103, 1, 10 };   // navy, black, burgundy, green, slate, petrol

        /// The agent's face: dressed for the office, the same one every time.
        void AgentFace(Transform parent, float x, float y, float size, BizAgent a)
        {
            var dot = Ui.Panel("Face", parent, Shapes.Hex(Sectors.Get(a.sector).Color), true); dot.raycastTarget = false; At(dot.rectTransform, x, y, size, size);
            bool her = HerNames.Contains(a.name.Split(' ')[0]); int seed = a.model;
            var looks = her ? HerSuits : HisSuits;
            FacePhoto(dot, new People.Person
            {
                Id = "agent" + seed + (her ? "f" : "m"), Name = a.name, Color = Sectors.Get(a.sector).Color, Model = looks[seed / 288 % 5 == 0 ? 1 : 0],
                Skin = seed % Avatar.SkinTones.Length, Hair = seed / 6 % Avatar.HairColors.Length, Top = SuitTops[seed / 48 % SuitTops.Length], Bottom = 1,
            }, size);
        }

        /// What an agent is good at: a picture, a word and a bar for each.
        static void AgentTraits(Transform p, float x, float y, float w, BizAgent a, float step = 50)
        {
            for (int k = 0; k < 3; k++)
            {
                int v = Sectors.Trait(a, k); float ty = y + k * step;
                Pic(p, Sectors.TraitIcons[k], x, ty, 36); Words(p, Sectors.TraitNames[k], x + 46, ty, 104, 36, 19, Color.white);
                var bg = Ui.Panel("Bar", p, new Color(1, 1, 1, 0.12f), false, 4f); bg.raycastTarget = false; At(bg.rectTransform, x + 154, ty + 10, w - 154, 16);
                var f = Ui.Panel("Fill", bg.transform, v >= 7 ? Hud.Mint : v >= 5 ? Hud.Gold : Hud.Coral, false, 4f); f.raycastTarget = false; At(f.rectTransform, 0, 0, (w - 154) * v / 10f, 16);
            }
        }

        /// Everything you own in a sector, best earner first.
        List<(OwnPlace p, BizState b, int made)> SectorPlaces(string sector)
        {
            var l = new List<(OwnPlace p, BizState b, int made)>();
            if (sector == "property")
            {
                if (R.office) l.Add((PlaceOf("halden"), null, R.lastOffice));
                if (R.apts) l.Add((PlaceOf("tower"), null, R.lastApts));
                foreach (var id in R.biz) { var s = Array.Find(Shops, k => k.id == id); if (s.id == id) l.Add((PlaceOf(id), null, s.daily)); }
            }
            else foreach (var b in InSector(sector)) l.Add((PlaceOf(b.id), b, b.lastProfit));
            foreach (var s in SideIn(sector)) l.Add((AgentPlace(s.Key), null, s.Made(this)));
            l.RemoveAll(k => k.p == null);
            l.Sort((a, b) => a.made != b.made ? b.made.CompareTo(a.made) : string.CompareOrdinal(a.p.Key, b.p.Key));
            return l;
        }

        /// A place by its key, also for a business that isn't in EveryPlace.
        OwnPlace AgentPlace(string key)
        {
            var p = PlaceOf(key); if (p != null) return p;
            var s = SideBizes.Find(o => o.Key == key); return s == null ? null : new OwnPlace { Key = s.Key, Name = s.Name, What = s.What, Land = s.Land, Group = "Business" };
        }

        /// The picture for a card without a photo.
        static Sprite AgentArt(OwnPlace p) { var s = SideBizes.Find(o => o.Key == p.Key); return s != null ? ActIcons.Art(s.Icon) : ArtOf(p); }

        int SectorWaiting(string sector) { int n = 0; if (sector != "property") foreach (var b in InSector(sector)) n += (b.evt >= 0 ? 1 : 0) + (b.report >= 0 ? 1 : 0); return n; }

        // ---------- All seven sectors ----------

        public void OpenAgents()
        {
            var body = PhonePage("Agents", "necktie", () => OpenBusinesses()); PhoneBadge();
            var open = OpenSectors(); int pay = 0;
            foreach (var s in open) { var a = BestApplicant(AgentApplicants(s.Id)); if (a != null) pay += a.pay; }
            Pic(body, "handshake", 0, 5, 52); Words(body, "One agent runs a whole sector: staff, prices and every decision", 66, 0, open.Count > 0 ? 860 : 1500, 62, 25, Color.white);
            if (open.Count > 0) IconButton(body, PhoneW - 600, 0, 600, 62, "handshake", (open.Count == 1 ? "Hire the best for " + open[0].Name.ToLower() : "Hire the best for all " + open.Count) + "  ·  $" + pay.ToString("N0") + " a day", Hud.Mint, Hud.Ink, () => { HireAllAgents(); OpenAgents(); }, 22).name = "Hire all";

            const float top = 80, gap = 16; float cw = (PhoneW - gap * 3) / 4, ch = (PhoneH - top - gap) / 2;
            int hired = 0, wages = 0, made = 0;
            for (int i = 0; i < Sectors.All.Length; i++)
            {
                var s = Sectors.All[i]; var a = AgentFor(s.Id); var places = SectorPlaces(s.Id); int n = places.Count;
                if (a != null) { hired++; wages += a.hired == Save.day ? a.pay : a.lastPay; made += a.hired == Save.day ? SectorMade(s.Id) : a.lastMade - a.lastPay; }
                float x = i % 4 * (cw + gap), y = top + i / 4 * (ch + gap);
                Action go = n == 0 ? () => { saleGroup = s.Id == "property" ? "Offices" : "Business"; salePick = null; if (s.Id == "property") saleLand = ""; OpenForSale(); } : a != null ? (Action)(() => OpenAgent(s.Id)) : () => OpenAgentHire(s.Id);
                var c = PhotoCard(body, x, y, cw, ch, n > 0 ? PhotoOf(places[0].p) : null, n > 0 ? AgentArt(places[0].p) : ActIcons.Art(s.Icon), Shapes.Hex(s.Color), a != null, go); c.name = "Sector " + s.Id;
                var tag = Box(c, 14, 14, 58, 58, Shapes.Hex(s.Color)); Pic(tag.transform, s.Icon, 9, 9, 40);
                if (n > 0) { PriceTag(c, Money(SectorMade(s.Id)), 84, 22); Badge(c, a == null ? SectorWaiting(s.Id) : 0, 12, 12); }
                string count = n == 0 ? "Nothing yet. See what's for sale" : n + (s.Id == "property" ? (n == 1 ? " property" : " properties") : n == 1 ? " business" : " businesses");
                if (a != null)
                {
                    Box(c, 50, ch - 148, cw - 64, 68, new Color(0.06f, 0.08f, 0.14f, 0.88f)); AgentFace(c, 14, ch - 158, 88, a);
                    Words(c, a.name, 114, ch - 144, cw - 126, 36, 24, Hud.Mint); Words(c, "Level " + a.level + "  ·  " + Sectors.Titles[Sectors.Best(a)], 114, ch - 110, cw - 126, 26, 17, Color.white, TextAnchor.MiddleLeft, false);
                }
                else if (n > 0) { var none = Box(c, 14, ch - 132, 214, 46, Hud.Coral); Words(none.transform, "Nobody runs it", 10, 0, 194, 46, 21, Color.white, TextAnchor.MiddleCenter); }
                CardWords(c, s.Name, count);
            }
            // All of them together.
            var t = Box(body, 3 * (cw + gap), top + ch + gap, cw, ch, Panel1);
            Pic(t.transform, "necktie", 18, 18, 62); Words(t.transform, hired + " of 7 hired", 94, 18, cw - 108, 62, 27, Color.white);
            Words(t.transform, hired == 0 ? "$0" : Money(made), 18, 98, cw - 36, 70, 50, made >= 0 ? Hud.Mint : Hud.Coral); Words(t.transform, "yours yesterday, after their pay", 20, 164, cw - 36, 28, 18, Color.white);
            Words(t.transform, "Their pay: $" + wages.ToString("N0"), 20, 208, cw - 36, 36, 22, Hud.Gold);
        }

        // ---------- Who to hire ----------

        void OpenAgentHire(string sector, Action back = null)
        {
            var s = Sectors.Get(sector); var places = SectorPlaces(sector);
            if (places.Count == 0) { Toast("You don't own anything there yet."); return; }
            var body = PhonePage(s.Name, s.Icon, back ?? OpenAgents);
            const float lw = 330, gap = 16;
            // What they'd run.
            const float ph = 200; float full = places.Count * (ph + 12) - 12;
            int wait = SectorWaiting(sector); float sh = PhoneH - (wait > 0 ? 66 : 0);
            var strip = Drag(body, 0, 0, lw, sh, new Vector2(lw, Mathf.Max(sh, full)), "agent-hire-" + sector);
            for (int i = 0; i < places.Count; i++)
            {
                var k = places[i]; var c = PhotoCard(strip, 0, i * (ph + 12), lw, ph, PhotoOf(k.p), AgentArt(k.p), ColorOf(k.p), false, () => OpenPlaceFrom(k.p, k.b, () => OpenAgentHire(sector)));
                CardWords(c, k.p.Name, Money(k.made) + " yesterday", 23); if (k.b != null) Badge(c, (k.b.evt >= 0 ? 1 : 0) + (k.b.report >= 0 ? 1 : 0), 10, 10);
            }
            // The three people who want the job.
            var who = AgentApplicants(sector); float x0 = lw + 20, cw = (PhoneW - x0 - gap * 2) / 3;
            var best = BestApplicant(who);
            for (int i = 0; i < who.Count; i++)
            {
                var a = who[i]; int t = Sectors.Best(a);
                var c = Box(body, x0 + i * (cw + gap), 0, cw, PhoneH, Panel1); c.name = "Applicant";
                AgentFace(c.transform, 22, 22, 150, a);
                Words(c.transform, a.name, 188, 34, cw - 200, 44, 29, Color.white);
                Pic(c.transform, Sectors.TraitIcons[t], 188, 88, 40); Words(c.transform, Sectors.Titles[t], 236, 86, cw - 246, 44, 22, Hud.Gold);
                if (a == best) Words(c.transform, "Best this week", 188, 134, cw - 200, 32, 19, Hud.Mint);
                Words(c.transform, Sectors.TitleLines[t], 24, 190, cw - 48, 40, 20, new Color(0.8f, 0.85f, 0.94f), TextAnchor.MiddleLeft, false);
                AgentTraits(c.transform, 24, 250, cw - 48, a, 58);
                var pay = Box(c.transform, 22, 432, cw - 44, 84, Panel2); Pic(pay.transform, "money-bag", 14, 16, 52);
                Words(pay.transform, "$" + a.pay + " a day", 80, 8, cw - 140, 38, 25, Color.white); Words(pay.transform, "and " + a.cut + "% of what they make you", 80, 44, cw - 140, 30, 18, Hud.Muted);
                IconButton(c.transform, 22, PhoneH - 106, cw - 44, 84, "handshake", "Hire " + a.name.Split(' ')[0], Hud.Mint, Hud.Ink, () => { HireAgent(a); OpenAgent(sector); }, 28).name = "Hire " + (i + 1);
            }
            if (wait > 0 && who.Count > 0) { var w = Box(body, 0, PhoneH - 54, lw, 54, Hud.Coral); Words(w.transform, wait + (wait == 1 ? " decision" : " decisions") + " waiting for them", 10, 0, lw - 20, 52, 20, Color.white, TextAnchor.MiddleCenter); }
        }

        /// Opens a business, a tower or a business abroad, with the arrow leading back to where you were.
        void OpenPlaceFrom(OwnPlace p, BizState b, Action back)
        {
            if (b != null) { ceoBack = back; ShowCeo(b.id, 0); }
            else if (p.Key == "halden" || p.Key == "tower") OpenFrom(back, () => OpenRealtyApp(0));
            else if (p.Shop >= 0) OpenFrom(back, () => OpenRealtyApp(2));
            else if (PlaceOf(p.Key) != null) OpenPlace(p, back);
            else if (p.Key == "summitpictures") { if (Save.films.Count == 0) { Toast("No pictures yet. They start at the studio gate on Melrose."); return; } Hud.CloseModal(); ShowPictures(); }
        }

        // ---------- One agent ----------

        string agentGo; float agentGoAt;

        void OpenAgent(string sector)
        {
            var a = AgentFor(sector); if (a == null) { OpenAgentHire(sector); return; }
            var s = Sectors.Get(sector); var body = PhonePage(a.name, s.Icon, OpenAgents); var soft = new Color(0.8f, 0.85f, 0.94f);

            // Left: who they are and what they cost.
            const float lw = 390; var who = Box(body, 0, 0, lw, PhoneH, Panel1).transform; int t = Sectors.Best(a);
            AgentFace(who, 20, 20, 132, a); Words(who, s.Name, 166, 24, lw - 180, 40, 25, Color.white); Words(who, Sectors.Titles[t], 166, 62, lw - 180, 32, 20, Hud.Gold); Words(who, "Level " + a.level, 166, 96, 100, 30, 19, soft);
            var xp = Ui.Panel("Bar", who, new Color(1, 1, 1, 0.12f), false, 5f); xp.raycastTarget = false; At(xp.rectTransform, 166, 130, lw - 186, 10);
            var xf = Ui.Panel("Fill", xp.transform, Hud.Gold, false, 5f); xf.raycastTarget = false; At(xf.rectTransform, 0, 0, (lw - 186) * (a.level >= Sectors.MaxLevel ? 1 : Mathf.Clamp01(a.xp / Sectors.Need(a.level))), 10);
            AgentTraits(who, 20, 176, lw - 40, a, 46);
            void Sum(int i, string icon, string value, string label, Color c) { float y = 326 + i * 68; var r = Box(who, 16, y, lw - 32, 60, Panel2); Pic(r.transform, icon, 12, 9, 42); Words(r.transform, value, 66, 2, lw - 110, 32, 22, c); Words(r.transform, label, 66, 32, lw - 110, 24, 16, soft, TextAnchor.MiddleLeft, false); }
            Sum(0, "money-bag", a.hired == Save.day ? "First day" : Money(a.lastMade - a.lastPay), a.hired == Save.day ? "Money comes in tomorrow" : "yours yesterday, after their pay", a.lastMade >= a.lastPay ? Hud.Mint : Hud.Coral);
            Sum(1, "necktie", "$" + a.pay + " a day + " + a.cut + "%", a.calls + (a.calls == 1 ? " decision" : " decisions") + " made, " + a.hires + " hired", Color.white);
            Sum(2, "seedling", "$" + a.fund.ToString("N0"), "set aside to grow the businesses", Color.white);
            bool sure = agentGo == sector && Time.unscaledTime - agentGoAt < 6;
            IconButton(who, 16, PhoneH - 82, lw - 32, 66, "door", sure ? "Tap again to let go" : "Let go", sure ? Hud.Coral : Panel2, Color.white, () =>
            {
                if (agentGo == sector && Time.unscaledTime - agentGoAt < 6) { agentGo = null; LetAgentGo(a); OpenAgents(); return; }
                agentGo = sector; agentGoAt = Time.unscaledTime; OpenAgent(sector);
            }, 22).name = "Let go";

            // Middle: how much they may put back in, and what they did.
            const float mx = lw + 16, mw = 540; float sw = (mw - 24) / 3;
            var how = new[] { "No spending", "15% goes back in", "35% goes back in" };
            for (int i = 0; i < 3; i++)
            {
                int k = i; bool on = a.style == i; var c = Box(body, mx + i * (sw + 12), 0, sw, 176, on ? Hud.Gold : Panel1, () => { a.style = k; if (k == 0) a.fund = 0; if (!Shooting) Save.Write(); OpenAgent(sector); }); c.name = "Style " + i;
                Pic(c.transform, Sectors.StyleIcons[i], sw / 2 - 40, 14, 80); Words(c.transform, Sectors.StyleNames[i], 6, 102, sw - 12, 34, 20, on ? Hud.Ink : Color.white, TextAnchor.MiddleCenter); Words(c.transform, how[i], 6, 136, sw - 12, 26, 15, on ? Hud.Ink : soft, TextAnchor.MiddleCenter, false);
            }
            const float fy = 192, row = 88; float fh = PhoneH - fy;
            var feed = Drag(body, mx, fy, mw, fh, new Vector2(mw, Mathf.Max(fh, a.log.Count * (row + 8) - 8)), "agent-log-" + sector);
            if (a.log.Count == 0) { var c = Box(feed, 0, 0, mw, 120, Panel1); Pic(c.transform, "check-mark-button", 20, 26, 68); Words(c.transform, "Nothing needed doing yet", 108, 0, mw - 124, 120, 24, Color.white); }
            for (int i = 0; i < a.log.Count; i++)
            {
                var n = a.log[i]; var c = Box(feed, 0, i * (row + 8), mw, row, Panel1); Pic(c.transform, n.icon, 14, 16, 56);
                var place = string.IsNullOrEmpty(n.at) ? null : AgentPlace(n.at); int ago = Save.day - n.day;
                Words(c.transform, (place != null ? place.Name + "  ·  " : "") + (ago <= 0 ? "Today" : ago == 1 ? "Yesterday" : ago + " days ago"), 84, 6, mw - 98, 24, 16, soft, TextAnchor.MiddleLeft, false);
                var say = Words(c.transform, n.text, 84, 28, mw - 98, 56, 20, Color.white); say.horizontalOverflow = HorizontalWrapMode.Wrap; say.resizeTextMinSize = 13;
            }

            // Right: the businesses. The pill on top hands one back to you, or to them.
            const float gx = mx + mw + 16; float gw = PhoneW - gx, cw = (gw - 14) / 2; const float ch = 246; var places = SectorPlaces(sector); string first = a.name.Split(' ')[0];
            var grid = Drag(body, gx, 0, gw, PhoneH, new Vector2(gw, Mathf.Max(PhoneH, (places.Count + 1) / 2 * (ch + 14) - 14)), "agent-" + sector);
            for (int i = 0; i < places.Count; i++)
            {
                var k = places[i]; var c = PhotoCard(grid, i % 2 * (cw + 14), i / 2 * (ch + 14), cw, ch, PhotoOf(k.p), AgentArt(k.p), ColorOf(k.p), false, () => OpenPlaceFrom(k.p, k.b, () => OpenAgent(sector)));
                CardWords(c, k.p.Name, k.b != null ? Ceo.Stars(k.b.stars) + "  ·  " + k.b.staff.Count + " staff" : k.p.What, 22); PriceTag(c, Money(k.made), 14, ch - 116);
                if (k.b == null) continue;
                var b = k.b; var pill = Box(c, 10, 10, cw - 20, 54, b.mine ? Hud.Gold : new Color(0.06f, 0.08f, 0.14f, 0.9f), () => { StepIn(b, !b.mine); OpenAgent(sector); }); pill.name = "Who runs " + b.id;
                if (b.mine) Pic(pill.transform, "crown", 8, 8, 38); else AgentFace(pill.transform, 7, 6, 42, a);
                Words(pill.transform, b.mine ? "You run it" : first + " runs it", 58, 0, cw - 90, 54, 20, b.mine ? Hud.Ink : Color.white);
            }
        }

        /// Take a business over yourself, or hand it to the sector's agent, who goes through it at once.
        void StepIn(BizState b, bool mine)
        {
            var d = DefOf(b); b.mine = mine; var a = AgentFor(Sectors.Of(d));
            if (mine) Toast("You run " + d.Name + " yourself now.");
            else if (a != null) { AgentWork(a, false); Toast(a.name + " runs " + d.Name + " from here."); }
            PhoneBadge(); if (!Shooting) Save.Write();
        }

        /// On a business's own page: who runs it, and one tap to change that.
        void AgentStrip(Transform p, float x, float y, float w, BizState b, BizDef d)
        {
            string sector = Sectors.Of(d); var a = AgentFor(sector);
            var c = Box(p, x, y, w, 62, a != null && !b.mine ? Panel2 : Hud.Gold, () =>
            {
                if (a == null) { var id = b.id; var was = ceoBack; OpenAgentHire(sector, () => { ceoBack = was; ShowCeo(id, 0); }); return; }
                StepIn(b, !b.mine); Refresh();
            }); c.name = "Agent strip";
            if (a == null) { Pic(c.transform, "necktie", 12, 9, 44); Words(c.transform, "Hire an agent to run it", 68, 0, w - 80, 62, 22, Hud.Ink); return; }
            AgentFace(c.transform, 8, 7, 48, a); string first = a.name.Split(' ')[0];
            Words(c.transform, b.mine ? "Let " + first + " run it" : first + " runs it", 68, 0, b.mine ? w - 80 : w - 200, 62, 22, b.mine ? Hud.Ink : Color.white);
            if (!b.mine) { var t = Box(c.transform, w - 130, 9, 120, 44, Hud.Gold); Words(t.transform, "Take over", 8, 0, 104, 44, 18, Hud.Ink, TextAnchor.MiddleCenter); }
        }
    }
}
