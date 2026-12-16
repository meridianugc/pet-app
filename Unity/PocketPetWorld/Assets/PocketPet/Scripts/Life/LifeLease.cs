using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Leasing office floors: companies come looking, you negotiate every term of the deal
    /// (rent, length, free months, build-out, yearly bumps, deposit, who pays utilities, and a
    /// cash-under-the-table slice if you're that kind of landlord), they counter, and either sign
    /// or walk. Plus renegotiating with tenants you already have, and the trading floor.
    public partial class Life
    {
        public class Prospect
        {
            public int co, floors, prefTerm, budget, patience;
            public bool likesHigh;
        }

        /// Today's companies looking for space (the same list all day).
        List<Prospect> Prospects()
        {
            var list = new List<Prospect>();
            if (!R.office) return list;
            int vacant = 0; foreach (var f in OfficeFloors) if (LeaseOn(f) == null) vacant++;
            if (vacant == 0) return list;
            var rng = new System.Random(Save.day * 101 + 3);
            int stagedFloors = 0; foreach (var f in OfficeFloors) if ((R.staged & (1 << f)) != 0 && LeaseOn(f) == null) stagedFloors++;
            int want = 2 + (R.broker ? 2 : 0) + Mathf.Min(2, stagedFloors) + (OfficeOcc > 0.6f ? 1 : 0);
            var order = new List<int>();
            for (int i = 0; i < Companies.Length; i++) order.Add(i);
            for (int i = order.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            foreach (var co in order)
            {
                if (list.Count >= want) break;
                if (R.leases.Exists(l => l.co == co)) continue;
                var c = Companies[co];
                int floors = c.big ? 1 + rng.Next(3) : 1;
                floors = Mathf.Min(floors, vacant);
                float market = OfficeMarket(14) * Prestige(OfficeOcc);
                float budget = market * (c.big ? 1.08f : 0.94f) * (0.9f + (float)rng.NextDouble() * 0.28f);
                if (stagedFloors > 0) budget *= 1.06f;
                list.Add(new Prospect
                {
                    co = co, floors = floors,
                    prefTerm = c.big ? (rng.NextDouble() < 0.5 ? 90 : 60) : (rng.NextDouble() < 0.5 ? 14 : 30),
                    budget = Mathf.RoundToInt(budget / 5) * 5,
                    patience = 3 + SkillLevel(Skill.Charisma) / 3 - Used(co),
                    likesHigh = rng.NextDouble() < 0.6,
                });
            }
            return list;
        }

        readonly Dictionary<int, int> patienceUsed = new Dictionary<int, int>();
        int patienceDay = -1;
        int Used(int co) { if (patienceDay != Save.day) { patienceDay = Save.day; patienceUsed.Clear(); } return patienceUsed.TryGetValue(co, out var n) ? n : 0; }
        void UsePatience(int co, int n) { Used(co); patienceUsed[co] = Used(co) + n; }

        bool Walked(int co) => R.walkedDay == Save.day && (R.walked & (1 << co)) != 0;

        void OpenProspects(int floor = -1)
        {
            var list = Prospects();
            Hud.OpenModal("Companies looking for space", new Vector2(1300, 700), out var body);
            if (list.Count == 0)
            {
                var none = Ui.Label("None", body, !R.office ? "You don't own Halden Tower." : OfficeFloors.Length == R.leases.Count ? "Every floor is leased. A full building means everyone pays top dollar." : "Nobody's looking today. Stage a floor or hire a broker (ask Dana on 24) to bring more companies in.", 22, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(none.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1230, 200));
                return;
            }
            var head = Ui.Label("Head", body, "Market rent about $" + Mathf.RoundToInt(OfficeMarket(14) * Prestige(OfficeOcc)).ToString("N0") + "/day a floor (with your " + Mathf.RoundToInt(OfficeOcc * 100) + "% occupancy premium). Tap a company to negotiate.", 19, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(head.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1230, 30));
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                var c = Companies[p.co];
                bool gone = Walked(p.co);
                var card = Hud.Card("Prospect", body, new Color(1, 1, 1, gone ? 0.03f : 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((i % 3) * 414, -44 - (i / 3) * 266), new Vector2(402, 254));
                var dot = Ui.Panel("Logo", card.transform, Shapes.Hex(c.color), false, 2f);
                Ui.Place(dot.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(46, 46));
                var n = Ui.Label("Name", card.transform, c.name, 22, gone ? Hud.Muted : Color.white, true, TextAnchor.UpperLeft);
                n.resizeTextForBestFit = true; n.resizeTextMinSize = 14; n.resizeTextMaxSize = 22;
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(72, -14), new Vector2(316, 30));
                var d = Ui.Label("Info", card.transform, c.field + " · " + (c.big ? "big company" : "small company") + "\nCredit " + CreditNames[c.credit] + " · wants " + p.floors + (p.floors == 1 ? " floor" : " floors") + "\nPrefers " + p.prefTerm + "-day leases" + (p.likesHigh ? ", high floors" : ""), 17, Hud.Muted, false, TextAnchor.UpperLeft);
                Ui.Place(d.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -66), new Vector2(370, 100));
                var prospect = p;
                var b = Hud.Pill(card.transform, gone ? "Walked away today" : "Negotiate", gone ? new Color(1, 1, 1, 0.06f) : Hud.Mint, gone ? Hud.Muted : Hud.Ink, 20, () => { if (!Walked(prospect.co)) OpenDeal(prospect, floor); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(374, 56));
            }
        }

        // ---------- The deal table ----------

        class Offer
        {
            public int rent, term = 30, free, build, esc = 2, deposit = 7, cash, floor;
            public bool net;
            public bool researched;
            public int counter = -1;
            public string say = "";
        }

        static readonly int[] Terms = { 14, 30, 60, 90 };
        static readonly int[] Frees = { 0, 3, 5, 10 };
        static readonly int[] Builds = { 0, 5000, 15000, 30000 };
        static readonly int[] Escs = { 0, 2, 4, 6 };
        static readonly int[] Deposits = { 0, 7, 14 };
        static readonly int[] Cashes = { 0, 20, 40 };

        Offer deal;
        Prospect dealWith;

        void OpenDeal(Prospect p, int floor)
        {
            if (dealWith == null || dealWith.co != p.co || deal == null)
            {
                dealWith = p;
                deal = new Offer { rent = Mathf.RoundToInt(OfficeMarket(14) * Prestige(OfficeOcc) * 1.25f / 25) * 25, term = p.prefTerm };
                deal.floor = floor >= 0 && LeaseOn(floor) == null ? floor : BestFloorFor(p);
            }
            DrawDeal();
        }

        int BestFloorFor(Prospect p)
        {
            int best = -1;
            foreach (var f in OfficeFloors)
                if (LeaseOn(f) == null && (best < 0 || (p.likesHigh ? f > best : f < best))) best = f;
            return best;
        }

        /// What the deal is worth to them per day, against their budget. Positive = they'd sign.
        float Margin(Prospect p, Offer o)
        {
            var c = Companies[p.co];
            float rent = o.rent;
            float cost = rent * (1 + o.esc / 100f * o.term / 60f);
            cost -= rent * o.free / (float)o.term;
            cost -= o.build * 1.3f / o.term;
            if (o.net) cost += 90;
            cost += rent * o.deposit * 0.015f / o.term * 10;
            float fit = 0;
            fit += o.term == p.prefTerm ? 60 : -Mathf.Abs(Array.IndexOf(Terms, o.term) - Array.IndexOf(Terms, p.prefTerm)) * 45;
            if (p.likesHigh) fit += (o.floor - 12) * 4;
            if (o.cash > 0) fit -= c.credit <= 1 ? 9999 : o.cash * (c.credit == 2 ? 6 : 2);
            fit += Mathf.Max(0, (p.floors > 1 ? 30 : 0));
            return p.budget - cost + fit;
        }

        /// Their counter: the rent that would just work with everything else as offered.
        int CounterRent(Prospect p, Offer o)
        {
            int lo = 100, hi = o.rent;
            var t = new Offer { term = o.term, free = o.free, build = o.build, esc = o.esc, deposit = o.deposit, cash = o.cash, net = o.net, floor = o.floor };
            for (int i = 0; i < 20; i++)
            {
                int mid = (lo + hi) / 2; t.rent = mid;
                if (Margin(p, t) >= 0) lo = mid; else hi = mid;
            }
            return Mathf.FloorToInt(lo / 25f) * 25;
        }

        void DrawDeal()
        {
            var p = dealWith; var o = deal; var c = Companies[p.co];
            Hud.OpenModal("Negotiate with " + c.name, new Vector2(1400, 760), out var body);
            float margin = Margin(p, o);
            float interest = Mathf.Clamp01(0.5f + margin / (p.budget * 0.5f));

            // Left: the terms with steppers.
            float y = 0;
            void Row(string label, string value, Action less, Action more, string hint = null)
            {
                var l = Ui.Label("L", body, label, 20, Hud.Muted, false, TextAnchor.MiddleLeft);
                Ui.Place(l.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(230, 52));
                var m = Hud.Pill(body, "–", new Color(1, 1, 1, 0.12f), Color.white, 26, () => { less(); o.counter = -1; DrawDeal(); });
                Ui.Place((RectTransform)m.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(236, y), new Vector2(60, 52));
                var v = Ui.Label("V", body, value, 21, Color.white, true);
                Ui.Place(v.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(302, y), new Vector2(240, 52));
                var pl = Hud.Pill(body, "+", new Color(1, 1, 1, 0.12f), Color.white, 26, () => { more(); o.counter = -1; DrawDeal(); });
                Ui.Place((RectTransform)pl.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(548, y), new Vector2(60, 52));
                if (hint != null)
                {
                    var h = Ui.Label("H", body, hint, 15, Hud.Muted, false, TextAnchor.MiddleLeft);
                    Ui.Place(h.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(618, y), new Vector2(160, 52));
                }
                y -= 58;
            }
            int Step(int[] arr, int v, int d) { int i = Mathf.Clamp(Array.IndexOf(arr, v) + d, 0, arr.Length - 1); return arr[i]; }
            var vac = new List<int>(); foreach (var f in OfficeFloors) if (LeaseOn(f) == null) vac.Add(f);
            if (vac.Count == 0) { Hud.CloseModal(); Toast("Every floor is leased now.", true); return; }
            if (!vac.Contains(o.floor)) o.floor = vac[0];
            Row("Floor" + (p.floors > 1 ? "s" : ""), p.floors > 1 ? o.floor + " + " + (p.floors - 1) + " more" : "Floor " + o.floor,
                () => { int i = vac.IndexOf(o.floor); o.floor = vac[Mathf.Max(0, i - 1)]; }, () => { int i = vac.IndexOf(o.floor); o.floor = vac[Mathf.Min(vac.Count - 1, i + 1)]; }, p.likesHigh ? "likes high" : null);
            Row("Rent per floor", "$" + o.rent.ToString("N0") + "/day", () => o.rent = Mathf.Max(300, o.rent - 25), () => o.rent += 25, "market $" + Mathf.RoundToInt(OfficeMarket(o.floor) * Prestige(OfficeOcc)).ToString("N0"));
            Row("Lease length", o.term + " days", () => o.term = Step(Terms, o.term, -1), () => o.term = Step(Terms, o.term, 1), "they like " + p.prefTerm);
            Row("Free days up front", o.free == 0 ? "None" : o.free + " days", () => o.free = Step(Frees, o.free, -1), () => o.free = Step(Frees, o.free, 1));
            Row("Build-out you pay", o.build == 0 ? "As is" : "$" + o.build.ToString("N0"), () => o.build = Step(Builds, o.build, -1), () => o.build = Step(Builds, o.build, 1), "they value it 1.3x");
            Row("Rent bump every 30 days", o.esc == 0 ? "None" : o.esc + "%", () => o.esc = Step(Escs, o.esc, -1), () => o.esc = Step(Escs, o.esc, 1));
            Row("Security deposit", o.deposit == 0 ? "None" : o.deposit + " days", () => o.deposit = Step(Deposits, o.deposit, -1), () => o.deposit = Step(Deposits, o.deposit, 1));
            Row("Utilities", o.net ? "They pay (net)" : "You pay (gross)", () => o.net = false, () => o.net = true, "gross costs you $140/day");
            if (Save.dealOn)
                Row("Paid in cash, off the books", o.cash == 0 ? "None" : o.cash + "%", () => o.cash = Step(Cashes, o.cash, -1), () => o.cash = Step(Cashes, o.cash, 1), "dirty, +heat");

            // Right: the company, their mood, the buttons.
            const float X = 800;
            var card = Hud.Card("Them", body, new Color(1, 1, 1, 0.06f));
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, 0), new Vector2(530, 370));
            var logo = Ui.Panel("Logo", card.transform, Shapes.Hex(c.color), false, 2f);
            Ui.Place(logo.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -18), new Vector2(52, 52));
            var nm = Ui.Label("Name", card.transform, c.name, 24, Color.white, true, TextAnchor.UpperLeft);
            Ui.Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -16), new Vector2(430, 30));
            var info = Ui.Label("Info", card.transform, c.field + " · credit " + CreditNames[c.credit] + " · " + p.floors + (p.floors == 1 ? " floor" : " floors") + "\nPatience left: " + new string('●', Mathf.Max(0, p.patience)) + new string('○', Mathf.Max(0, 6 - p.patience)) + (o.researched ? "\nTheir budget: about $" + p.budget.ToString("N0") + "/day a floor" : ""), 17, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(84, -50), new Vector2(430, 80));
            var meterBg = Ui.Panel("Meter", card.transform, new Color(1, 1, 1, 0.1f), false, 4f);
            Ui.Place(meterBg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -150), new Vector2(494, 22));
            var meter = Ui.Panel("Fill", meterBg.transform, Color.Lerp(Hud.Coral, Hud.Mint, interest), false, 4f);
            Ui.Place(meter.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(494 * Mathf.Max(0.04f, interest), 22));
            var ml = Ui.Label("ML", card.transform, interest > 0.5f ? "Interested" : interest > 0.3f ? "On the fence" : "Not feeling it", 16, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(ml.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -176), new Vector2(494, 24));
            var said = Ui.Label("Said", card.transform, string.IsNullOrEmpty(o.say) ? "\"Walk us through the numbers.\"" : o.say, 19, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(said.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -208), new Vector2(494, 150));

            // Summary of what you'd get.
            int floors = p.floors;
            int perDay = Mathf.RoundToInt(o.rent * floors * (1 - o.cash / 100f));
            int perDayCash = Mathf.RoundToInt(o.rent * floors * o.cash / 100f);
            var sum = Ui.Label("Sum", body, "You'd get $" + perDay.ToString("N0") + "/day" + (perDayCash > 0 ? " + $" + perDayCash.ToString("N0") + " cash" : "") + " for " + o.term + " days" + (o.free > 0 ? " after " + o.free + " free" : "") + (o.build > 0 ? ". Build-out costs you $" + (o.build * floors).ToString("N0") + " now." : "."), 18, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -382), new Vector2(530, 60));

            var send = Hud.Pill(body, o.counter > 0 ? "Send the offer again" : "Send the offer", Hud.Mint, Hud.Ink, 22, () => SendOffer());
            Ui.Place((RectTransform)send.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -450), new Vector2(530, 62));
            if (o.counter > 0)
            {
                var take = Hud.Pill(body, "Take their counter: $" + o.counter.ToString("N0") + "/day", Hud.Gold, Hud.Ink, 21, () => { o.rent = o.counter; o.counter = -1; SignDeal(); });
                Ui.Place((RectTransform)take.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, -520), new Vector2(530, 58));
            }
            var research = Hud.Pill(body, o.researched ? "Financials pulled ✓" : "Pull their financials · $500", new Color(1, 1, 1, o.researched ? 0.05f : 0.12f), o.researched ? Hud.Muted : Color.white, 19, () =>
            {
                if (o.researched) return;
                if (!CanBuy(Save, 500)) { Toast("You need $500.", true); return; }
                Spend(500, "Background check");
                o.researched = true;
                DrawDeal();
            });
            Ui.Place((RectTransform)research.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X, o.counter > 0 ? -588 : -520), new Vector2(260, 54));
            var back = Hud.Pill(body, "Back", new Color(1, 1, 1, 0.12f), Color.white, 19, () => OpenProspects(o.floor));
            Ui.Place((RectTransform)back.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(X + 270, o.counter > 0 ? -588 : -520), new Vector2(260, 54));
        }

        void SendOffer()
        {
            var p = dealWith; var o = deal; var c = Companies[p.co];
            if (o.floor < 0 || LeaseOn(o.floor) != null) { Toast("Pick a vacant floor.", true); return; }
            float m = Margin(p, o);
            if (o.cash > 0 && c.credit <= 1)
            {
                p.patience -= 2; UsePatience(p.co, 2);
                o.say = "\"Cash? Off the books? Our auditors would have a heart attack. Don't insult us.\"";
            }
            else if (m >= 0) { SignDeal(); return; }
            else
            {
                p.patience--; UsePatience(p.co, 1);
                int counter = CounterRent(p, o);
                if (m > -p.budget * 0.3f && counter >= 300)
                {
                    o.counter = counter;
                    string[] lines = { "\"We can do $" + counter.ToString("N0") + " a day on those terms. Final-ish.\"", "\"Our board approved $" + counter.ToString("N0") + ". Meet us there?\"", "\"Knock it down to $" + counter.ToString("N0") + " and we'll sign today.\"" };
                    o.say = lines[(p.co + p.patience) % lines.Length];
                }
                else o.say = "\"That's way outside what we can do. Sharpen your pencil.\"";
            }
            if (p.patience <= 0)
            {
                R.walked |= 1 << p.co; R.walkedDay = Save.day;
                Hud.CloseModal();
                Toast(c.name + " walked away. They'll look elsewhere today.", true);
                deal = null; dealWith = null;
                return;
            }
            DrawDeal();
        }

        void SignDeal()
        {
            var p = dealWith; var o = deal; var c = Companies[p.co];
            var floors = new List<int> { o.floor };
            // Big companies take more floors: nearest vacant ones.
            var vac = new List<int>(); foreach (var f in OfficeFloors) if (LeaseOn(f) == null && f != o.floor) vac.Add(f);
            vac.Sort((a, b) => Mathf.Abs(a - o.floor).CompareTo(Mathf.Abs(b - o.floor)));
            for (int i = 0; i < p.floors - 1 && i < vac.Count; i++) floors.Add(vac[i]);
            int build = o.build * floors.Count;
            if (build > 0 && !CanBuy(Save, build)) { Toast("The build-out costs $" + build.ToString("N0") + ". You can't cover it.", true); return; }
            if (build > 0) Spend(build, "Build-out for " + c.name);
            foreach (var f in floors)
                R.leases.Add(new OfficeLease { floor = f, co = p.co, rent = o.rent, days = o.term + o.free, term = o.term, free = o.free, esc = o.esc, deposit = o.rent * o.deposit, cash = o.cash, net = o.net, rel = 65 });
            R.staged &= ~(1 << o.floor);
            Hud.CloseModal();
            You.Hands?.Set(PocketPet.Gesture.Kind.Write);
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Hud.Gold);
            Toast(c.name + " signed! " + (floors.Count > 1 ? "Floors " + string.Join(", ", floors) : "Floor " + o.floor) + " at $" + o.rent.ToString("N0") + "/day for " + o.term + " days. Building " + Mathf.RoundToInt(OfficeOcc * 100) + "% leased.");
            deal = null; dealWith = null;
            if (InTower && towerIn == 0 && floors.Contains(Tower.OnFloor)) BuildFloor(0, Tower.OnFloor);
        }

        // ---------- Renegotiating with tenants ----------

        void OpenRenegotiate(int f)
        {
            var l = LeaseOn(f);
            if (l == null || l.front) return;
            var c = Companies[l.co];
            Hud.OpenModal("Lease · " + c.name, new Vector2(1100, 600), out var body);
            int market = Mathf.RoundToInt(OfficeMarket(f) * Prestige(OfficeOcc));
            var t = Ui.Label("Text", body, "Floor " + f + " · $" + l.rent.ToString("N0") + "/day (market $" + market.ToString("N0") + ") · " + l.days + " days left of " + l.term + "\nBumps " + l.esc + "% every 30 days · " + (l.net ? "they pay utilities" : "you pay utilities") + (l.cash > 0 ? " · " + l.cash + "% in cash" : "") + "\nHappiness " + l.rel + "/100 · credit " + CreditNames[Companies[l.co].credit], 20, Color.white, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1030, 120));
            var opts = new List<(string, Action)>
            {
                ("Ask for 5% more rent", () => AskRaise(f, 5)),
                ("Ask for 10% more rent", () => AskRaise(f, 10)),
                ("Offer a 5% discount for a longer lease", () => { l.rent = Mathf.RoundToInt(l.rent * 0.95f); l.days += 60; l.term = Mathf.Max(l.term, 60); l.rel = Mathf.Min(100, l.rel + 12); Toast(c.name + " extended 60 days at $" + l.rent.ToString("N0") + "/day."); Hud.CloseModal(); }),
                (l.net ? "Take back the utilities (+goodwill)" : "Make them pay utilities", () => { if (!l.net) { bool ok = l.rel > 55; if (ok) { l.net = true; l.rel -= 10; Toast(c.name + " agreed to pay their own utilities."); } else { l.rel -= 6; Toast(c.name + ": \"Not happening.\"", true); } } else { l.net = false; l.rel = Mathf.Min(100, l.rel + 8); Toast("You cover their utilities again. They appreciate it."); } Hud.CloseModal(); }),
            };
            for (int i = 0; i < opts.Count; i++)
            {
                var (label, act) = opts[i];
                var b = Hud.Pill(body, label, i == 0 ? Hud.Mint : new Color(1, 1, 1, 0.12f), i == 0 ? Hud.Ink : Color.white, 20, () => act());
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((i % 2) * 520, -150 - (i / 2) * 76), new Vector2(510, 64));
            }
        }

        void AskRaise(int f, int pct)
        {
            var l = LeaseOn(f);
            if (l == null) return;
            var c = Companies[l.co];
            int market = Mathf.RoundToInt(OfficeMarket(f) * Prestige(OfficeOcc));
            int asked = Mathf.RoundToInt(l.rent * (1 + pct / 100f));
            float odds = 0.25f + l.rel / 200f + (asked < market ? 0.3f : asked < market * 1.1f ? 0.05f : -0.25f) + SkillLevel(Skill.Charisma) * 0.03f - (pct > 5 ? 0.15f : 0);
            Hud.CloseModal();
            if (UnityEngine.Random.value < odds)
            {
                l.rent = asked; l.rel = Mathf.Max(0, l.rel - pct);
                Sfx("jingle_money", 0.5f);
                Toast(c.name + " agreed: $" + asked.ToString("N0") + "/day.");
            }
            else
            {
                l.rel = Mathf.Max(0, l.rel - pct * 2);
                Toast(c.name + " said no, and they're annoyed you asked. Happiness " + l.rel + "/100.", true);
            }
        }

        // ---------- The trading floor ----------

        void OpenTrading()
        {
            if (R.tradesDay != Save.day) { R.tradesDay = Save.day; R.trades = 0; }
            Hud.OpenModal("Summit Trading · your terminal", new Vector2(1200, 620), out var body);
            bool tip = R.tipDay == Save.day && R.tipCo >= 0;
            string info = tip
                ? "INSIDE TIP: " + Companies[R.tipCo].name + " is about to go " + (R.tipUp ? "UP" : "DOWN") + ". Trading on it is a near-sure thing, and very illegal."
                : "No tips today. Tap the tenants' network on 21, plant bugs, or steal their mail to get some.";
            var t = Ui.Label("Text", body, info + "\nTrades left today: " + (3 - R.trades) + "  ·  Business skill makes your picks better.", 20, tip ? Hud.Gold : Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1130, 90));
            int[] stakes = { 1000, 5000, 25000, 100000 };
            for (int i = 0; i < stakes.Length; i++)
            {
                int stake = stakes[i];
                bool ok = R.trades < 3 && CanBuy(Save, stake);
                var b = Hud.Pill(body, "Market trade · $" + stake.ToString("N0"), ok ? new Color(1, 1, 1, 0.14f) : new Color(1, 1, 1, 0.05f), ok ? Color.white : Hud.Muted, 20, () => { if (ok) Trade(stake, false); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((i % 2) * 565, -110 - (i / 2) * 74), new Vector2(555, 62));
                if (tip)
                {
                    var bt = Hud.Pill(body, "Trade the tip · $" + stake.ToString("N0"), ok ? Hud.Gold : new Color(1, 1, 1, 0.05f), ok ? Hud.Ink : Hud.Muted, 20, () => { if (ok) Trade(stake, true); });
                    Ui.Place((RectTransform)bt.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2((i % 2) * 565, -270 - (i / 2) * 74), new Vector2(555, 62));
                }
            }
        }

        void Trade(int stake, bool inside)
        {
            if (!CanBuy(Save, stake)) return;
            R.trades++;
            Spend(stake, inside ? "Position in " + Companies[R.tipCo].name : "Market position");
            float r;
            if (inside)
            {
                r = UnityEngine.Random.Range(0.18f, 0.42f);
                Save.heat = Mathf.Min(100, Save.heat + 6);
                if (UnityEngine.Random.value < 0.12f) { Save.heat = Mathf.Min(100, Save.heat + 15); Toast("The SEC sent a letter asking about your trading. Heat +15.", true); }
            }
            else
            {
                float edge = SkillLevel(Skill.Business) * 0.006f;
                r = UnityEngine.Random.Range(-0.09f + edge, 0.11f + edge);
            }
            int back = Mathf.Max(0, Mathf.RoundToInt(stake * (1 + r)));
            Save.money += back;
            int net = back - stake;
            Sfx(net >= 0 ? "jingle_money" : "ui_error_004", 0.5f);
            Toast((net >= 0 ? "Closed up " : "Closed down ") + Mathf.RoundToInt(r * 100) + "%: " + (net >= 0 ? "+$" : "-$") + Mathf.Abs(net).ToString("N0"), net < 0);
            if (inside) { R.tipDay = -1; }
            OpenTrading();
        }
    }
}
