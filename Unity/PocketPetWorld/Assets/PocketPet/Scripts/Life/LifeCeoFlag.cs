using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The deep side of the six flagships: Maple Trust Bank loans, Brightline shipping contracts,
    /// Lumen Labs product sprints and IPO, the Hawks' season, Bolt Burger franchises and Keystone's city bids.
    public partial class Life
    {
        static readonly string[] LoanWho = { "Rosa's Tacos", "A young couple", "Dr. Patel", "Vince the contractor", "A nail salon", "A food truck", "A tech founder", "A car dealer", "A retired teacher", "A bakery", "A landlord", "A barber" };
        static readonly string[] LoanWhy = { "a second location", "their first house", "new equipment", "a new truck", "a remodel", "payroll", "a big order", "a new roof" };
        static readonly string[] ShipClient = { "Harbor Foods", "Maple Hardware", "Bayside Pharma", "City Hospital", "Northwind Retail", "Coastline Beverages", "Summit Electronics", "Pinecrest Lumber", "Palm Shores Resorts", "Old Town Furniture" };
        static readonly string[] CityJob = { "Repave Copper Ave", "New fire station", "School gym", "Port warehouse", "Library remodel", "City park pavilion", "Bridge repairs", "Parking garage", "Apartment block", "Water main" };
        static readonly string[] Pos = { "PG", "SG", "SF", "PF", "C" };

        void FlagStart(BizState b, BizDef d, System.Random rng)
        {
            switch (d.Id)
            {
                case "bank": b.capital = 1500000; b.loanRate = 12; b.savings = 2; break;
                case "logistics": b.trucks = 1; b.fuel = 400; break;
                case "lumen": b.users = 2000; b.bugs = 30; b.hype = 10; b.arpu = 5; b.rating = 3.1f; b.equity = 100; b.valuation = 400000; break;
                case "hawks":
                    b.coach = 58; b.ticket = 45;
                    for (int i = 0; i < 10; i++) b.roster.Add(NewPlayer(rng, 52, 72));
                    break;
            }
        }

        HawksPlayer NewPlayer(System.Random rng, int lo, int hi)
        {
            var p = new HawksPlayer { name = Ceo.Name(rng), pos = Pos[rng.Next(Pos.Length)], rating = rng.Next(lo, hi + 1), age = 20 + rng.Next(14) };
            p.salary = Mathf.RoundToInt(Mathf.Pow(Mathf.Max(1, p.rating - 40), 1.8f) * 6);
            return p;
        }

        void UpgradeBought(BizState b, BizDef d, int k)
        {
            if (d.Id == "logistics" && k == 2) b.compartments = 1;
            if (d.Id == "hawks" && k == 1) foreach (var p in b.roster) p.rating = Mathf.Min(99, p.rating + 3);
            if (d.Id == "lumen" && k == 1) b.rating = Mathf.Min(5, b.rating + 0.5f);
        }

        /// Extra money from the flagship side today (can be negative).
        float FlagDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            switch (d.Id)
            {
                case "bank": return BankDay(b, d, rng, notes);
                case "logistics": return ShipDay(b, d, rng, notes);
                case "lumen": return LumenDay(b, d, rng, notes);
                case "hawks": return HawksDay(b, d, rng, notes);
                case "bolt": return b.franchises * 700f;
                case "keystone": return BuildDay(b, d, rng, notes);
            }
            return 0;
        }

        void FlagTab(RectTransform a, BizState b, BizDef d)
        {
            switch (d.Id)
            {
                case "bank": BankTab(a, b, d); break;
                case "logistics": ShipTab(a, b, d); break;
                case "lumen": LumenTab(a, b, d); break;
                case "hawks": HawksTab(a, b, d); break;
                case "bolt": FranchiseTab(a, b, d); break;
                case "keystone": BidsTab(a, b, d); break;
            }
        }

        // ---------- Maple Trust Bank ----------

        float BankDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float earn = 0;
            // Deposits grow with stars and the savings rate you pay; the bank pays savers out of it.
            float deposits = 4000000 * (0.6f + b.stars * 0.12f) * (0.7f + b.savings * 0.15f);
            earn -= deposits * b.savings / 100f / 365f;
            b.capital += Mathf.RoundToInt(deposits * 0.0005f);
            for (int i = b.loans.Count - 1; i >= 0; i--)
            {
                var l = b.loans[i];
                float interest = l.amount * l.rate / 100f / 30f;
                // Risk is the chance (percent) they default over the whole loan.
                if (rng.NextDouble() < l.risk / 100f / Mathf.Max(1, l.days + 1) * (l.quiet ? 0.5f : 1))
                {
                    if (l.quiet) { Save.heat = Mathf.Min(100, Save.heat + 6); notes.Add(l.who + " couldn't pay the quiet loan. Your crew collected half. Heat +6."); b.capital += l.amount / 2; }
                    else notes.Add(l.who + " defaulted on a $" + l.amount.ToString("N0") + " loan at Maple Trust.");
                    b.loans.RemoveAt(i);
                    continue;
                }
                earn += interest;
                if (--l.days <= 0) { b.capital += l.amount; b.loans.RemoveAt(i); notes.Add(l.who + " paid back their $" + l.amount.ToString("N0") + " loan in full."); }
            }
            return earn;
        }

        List<BankLoan> LoanApps(BizState b)
        {
            if (E.loanAppsDay != Save.day)
            {
                E.loanAppsDay = Save.day;
                E.loanApps.Clear();
                var rng = new System.Random(Save.day * 313);
                int n = 2 + rng.Next(3) + (Has(b, 1) ? 1 : 0);
                for (int i = 0; i < n; i++)
                {
                    int risk = 3 + rng.Next(45);
                    E.loanApps.Add(new BankLoan { who = LoanWho[rng.Next(LoanWho.Length)], why = LoanWhy[rng.Next(LoanWhy.Length)], amount = (20 + rng.Next(280)) * 1000, days = 10 + rng.Next(21), risk = risk, rate = b.loanRate });
                }
                if (Save.dealOn && rng.NextDouble() < 0.5)
                    E.loanApps.Add(new BankLoan { who = "A guy from the Flats", why = "no questions asked", amount = (40 + rng.Next(120)) * 1000, days = 7 + rng.Next(8), risk = 30 + rng.Next(30), rate = 35, quiet = true });
            }
            return E.loanApps;
        }

        void BankTab(RectTransform a, BizState b, BizDef d)
        {
            int out_ = 0; foreach (var l in b.loans) out_ += l.amount;
            PicStat(a, new Vector2(0, 0), new Vector2(170, TopH), "bank", "$" + b.capital.ToString("N0"), "To lend", Hud.Gold);
            PicStat(a, new Vector2(178, 0), new Vector2(170, TopH), "handshake", "$" + out_.ToString("N0"), b.loans.Count + (b.loans.Count == 1 ? " loan out" : " loans out"));
            StepTile(a, 356, 0, 270, "chart-increasing", b.loanRate + "%", b.loanRate > 16 ? "Loan rate, scares some off" : "Loan rate a month", b.loanRate > 4, () => { b.loanRate--; E.loanAppsDay = -1; Refresh(); }, b.loanRate < 30, () => { b.loanRate++; E.loanAppsDay = -1; Refresh(); });
            StepTile(a, 634, 0, 270, "locked", b.savings + "%", "Savings rate, brings deposits", b.savings > 0, () => { b.savings--; Refresh(); }, b.savings < 6, () => { b.savings++; Refresh(); });
            PicButton(a, 912, 0, 156, TopH, "money-bag", "Put in $100,000", Save.money >= 100000, () => { Spend(100000, "Bank capital"); b.capital += 100000; Refresh(); });
            PicButton(a, 1076, 0, 156, TopH, "money-with-wings", "Take out $100,000", b.capital >= 100000, () => { b.capital -= 100000; Save.money += 100000; Refresh(); });

            var apps = LoanApps(b).FindAll(l => l.quiet || b.loanRate <= 16 || (l.amount / 1000 + l.risk) % 3 != 0);   // the rest are priced out
            float cards = apps.Count == 0 ? 50 : (apps.Count + 3) / 4 * 288;
            var content = ScrollArea(a, TopH + 10, 0, 34 + cards + 40 + (b.loans.Count + 3) / 4 * 92);
            Line(content, "Loan applications today", 0, 0, 600, 21, Hud.Gold, true);
            if (apps.Count == 0) Line(content, "Nobody else is asking today.", 0, 40, 900, 19, Hud.Muted);
            for (int i = 0; i < apps.Count; i++)
            {
                var l = apps[i];
                int rate = l.quiet ? l.rate : b.loanRate, earn = Mathf.RoundToInt(l.amount * rate / 100f / 30f * l.days);
                var c = JobCard(content, i % 4 * 308, 34 + i / 4 * 288, 300, 280, LoanArt(l.who), l.who, "for " + l.why, "$" + l.amount.ToString("N0"), l.quiet);
                var info = Line(c, "earns $" + earn.ToString("N0") + " in " + l.days + " days", 14, 172, 272, 16, l.quiet ? Hud.Gold : Hud.Mint, true, 24); Hud.Fit(info, 11);
                MiniBar(c, 14, 196, 272, (100 - l.risk) + "% likely to pay it back", 1 - l.risk / 60f);
                Btn(c, "Approve", 12, 232, 160, b.capital >= l.amount, () => { b.capital -= l.amount; l.rate = l.quiet ? l.rate : b.loanRate; b.loans.Add(l); E.loanApps.Remove(l); if (l.quiet) Save.heat = Mathf.Min(100, Save.heat + 2); Toast("Approved. " + l.who + " thanks you."); Refresh(); }, true, 42);
                Btn(c, "Deny", 180, 232, 108, true, () => { E.loanApps.Remove(l); Refresh(); }, false, 42);
            }
            float y = 34 + cards + 4;
            if (b.loans.Count > 0) Line(content, "On the books", 0, y, 600, 21, Hud.Gold, true);
            for (int i = 0; i < b.loans.Count; i++)
            {
                var l = b.loans[i];
                SmallCard(content, i % 4 * 308, y + 34 + i / 4 * 92, 300, LoanArt(l.who), l.who, "$" + l.amount.ToString("N0") + " at " + l.rate + "%", l.days + (l.days == 1 ? " day left" : " days left"), l.quiet ? Hud.Gold : Hud.Muted);
            }
        }

        const float TopH = 118;

        /// A picture tile with a number you turn up or down.
        void StepTile(Transform p, float x, float y, float w, string icon, string value, string label, bool less, Action down, bool more, Action up)
        {
            PicStat(p, new Vector2(x, -y), new Vector2(w, TopH), icon, value, label, Hud.Gold);
            Btn(p, "–", x + 10, y + 20, 56, less, down);
            Btn(p, "+", x + w - 66, y + 20, 56, more, up);
        }

        /// The top of an offer card: a picture, who it is, what they want and the money.
        RectTransform JobCard(Transform p, float x, float y, float w, float h, Sprite art, string title, string sub, string money, bool shady = false)
        {
            var card = Hud.Card("Offer", p, shady ? new Color(0.56f, 0.42f, 0.87f, 0.28f) : new Color(1, 1, 1, 0.08f));
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            ArtTile(card.transform, new Vector2(12, -12), 96, new Color(1, 1, 1, 0.1f), art, 78);
            var m = Line(card.rectTransform, money, 120, 22, w - 130, 28, Hud.Gold, true, 40); Hud.Fit(m, 15);
            if (shady) { var q = Line(card.rectTransform, "Quiet, your crew collects", 120, 62, w - 130, 15, Hud.Muted, true, 40); Hud.Fit(q, 10); }
            var t = Line(card.rectTransform, title, 14, 114, w - 28, 20, Color.white, true); Hud.Fit(t, 12);
            var s = Line(card.rectTransform, sub, 14, 142, w - 28, 16, Hud.Muted, false, 26); Hud.Fit(s, 11);
            return card.rectTransform;
        }

        /// Something already under way: a small picture with two short lines.
        void SmallCard(Transform p, float x, float y, float w, Sprite art, string title, string line, string left, Color color)
        {
            var card = Hud.Card("Running", p, new Color(1, 1, 1, 0.06f));
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, 84));
            ArtTile(card.transform, new Vector2(10, -10), 64, new Color(1, 1, 1, 0.1f), art, 50);
            var t = Line(card.rectTransform, title, 84, 8, w - 92, 18, Color.white, true, 26); Hud.Fit(t, 11);
            var l = Line(card.rectTransform, line, 84, 33, w - 92, 15, Hud.Gold, true, 22); Hud.Fit(l, 10);
            var r = Line(card.rectTransform, left, 84, 56, w - 92, 14, color, true, 22); Hud.Fit(r, 10);
        }

        static readonly Dictionary<string, string> FlagPics = new Dictionary<string, string>
        {
            { "Rosa's Tacos", "taco" }, { "A young couple", "red-heart" }, { "Dr. Patel", "stethoscope" }, { "Vince the contractor", "hammer" }, { "A nail salon", "nail-polish" }, { "A food truck", "hot-dog" }, { "A tech founder", "laptop" }, { "A car dealer", "automobile" }, { "A retired teacher", "graduation-cap" }, { "A bakery", "croissant" }, { "A landlord", "key" }, { "A barber", "barber-pole" }, { "A guy from the Flats", "detective" },
            { "grocery run", "shopping-cart" }, { "freight haul", "package" }, { "rush delivery", "high-voltage" }, { "cross-country load", "motorway" }, { "port pickup", "ship" },
            { "Repave Copper Ave", "motorway" }, { "New fire station", "fire" }, { "School gym", "basketball" }, { "Port warehouse", "factory" }, { "Library remodel", "open-book" }, { "City park pavilion", "national-park" }, { "Bridge repairs", "bridge-at-night" }, { "Parking garage", "automobile" }, { "Apartment block", "office-building" }, { "Water main", "droplet" },
        };
        static Sprite LoanArt(string who) => ActIcons.Art(FlagPics.TryGetValue(who, out var n) ? n : "briefcase");

        // ---------- Brightline Logistics ----------

        int TrucksBusy(BizState b) { int n = 0; foreach (var j in b.jobs) n += j.trucks; return n; }

        float ShipDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float earn = 0;
            int drivers = b.staff.FindAll(w => w.role == 0).Count;
            float skill = 5; if (b.staff.Count > 0) { skill = 0; foreach (var w in b.staff) skill += w.skill; skill /= b.staff.Count; }
            earn -= b.trucks * 90;        // insurance and upkeep per truck
            earn -= b.fuel / 100f * 30;   // fuel price swings are part of the job
            for (int i = b.jobs.Count - 1; i >= 0; i--)
            {
                var j = b.jobs[i];
                if (drivers < TrucksBusy(b) && rng.NextDouble() < 0.4) j.late = true;
                if (!Has(b, 0) && rng.NextDouble() < 0.06 - skill * 0.004) j.late = true;
                if (!Has(b, 1) && rng.NextDouble() < 0.04) { j.days++; notes.Add("A Brightline truck broke down on the " + j.what + " run. One day late."); }
                if (--j.days > 0) continue;
                int pay = j.late ? j.pay * 7 / 10 : j.pay;
                if (Has(b, 1)) pay = pay * 11 / 10;
                earn += pay - j.cost;
                b.done++;
                b.stars = Mathf.Clamp(b.stars + (j.late ? -0.15f : 0.05f), 0.5f, 5);
                notes.Add("Brightline finished " + j.client + "'s " + j.what + (j.late ? " late (paid 70%)" : " on time") + ": +$" + (pay - j.cost).ToString("N0") + ".");
                b.jobs.RemoveAt(i);
            }
            b.fuel = Mathf.Clamp(b.fuel + rng.Next(-40, 41), 250, 650);
            return earn;
        }

        List<BizJob> ShipOffers(BizState b)
        {
            if (b.offersDay != Save.day)
            {
                b.offersDay = Save.day; b.offers.Clear();
                var rng = new System.Random(Save.day * 571);
                int n = 3 + Mathf.Min(3, Mathf.RoundToInt(b.stars) - 2);
                for (int i = 0; i < n; i++)
                {
                    int trucks = 1 + rng.Next(Mathf.Clamp(b.trucks, 1, 4));
                    int days = 1 + rng.Next(4);
                    var what = new[] { "grocery run", "freight haul", "rush delivery", "cross-country load", "port pickup" }[rng.Next(5)];
                    int pay = trucks * days * (2200 + rng.Next(1800));
                    b.offers.Add(new BizJob { client = ShipClient[rng.Next(ShipClient.Length)], what = what, trucks = trucks, days = days, pay = pay, cost = Mathf.RoundToInt(trucks * days * 220 * b.fuel / 400f) });
                }
            }
            return b.offers;
        }

        void ShipTab(RectTransform a, BizState b, BizDef d)
        {
            int drivers = b.staff.FindAll(w => w.role == 0).Count, busy = TrucksBusy(b);
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 200, 0), new Vector2(192, TopH), icon, value, label, c);
            Stat(0, "delivery-truck", b.trucks - busy + " of " + b.trucks, b.compartments > 0 ? "Trucks free, hidden bays" : "Trucks free", Hud.Gold);
            Stat(1, "beaming-face-with-smiling-eyes", drivers.ToString(), drivers < b.trucks ? "Drivers, hire more" : "Drivers", drivers < b.trucks ? Hud.Coral : (Color?)null);
            Stat(2, "fuel-pump", "$" + (b.fuel / 100f).ToString("0.00"), "Diesel a gallon");
            Stat(3, "trophy", b.done.ToString(), "Jobs done");
            PicButton(a, 800, 0, 424, TopH, "delivery-truck", "Buy a truck · $45,000", CanBuy(Save, 45000), () => { PayBusiness(45000, "Box truck"); b.trucks++; Toast("A new Brightline truck rolls into the Port yard."); Refresh(); });
            var offers = ShipOffers(b);
            float cards = offers.Count == 0 ? 50 : (offers.Count + 3) / 4 * 258;
            var content = ScrollArea(a, TopH + 10, 0, 34 + cards + 40 + (b.jobs.Count + 3) / 4 * 92);
            Line(content, "Contract offers today", 0, 0, 600, 21, Hud.Gold, true);
            if (offers.Count == 0) Line(content, "All taken. New offers come every morning.", 0, 40, 900, 19, Hud.Muted);
            for (int i = 0; i < offers.Count; i++)
            {
                var job = offers[i];
                bool can = b.trucks - busy >= job.trucks;
                var c = JobCard(content, i % 4 * 308, 34 + i / 4 * 258, 300, 250, LoanArt(job.what), job.client, char.ToUpper(job.what[0]) + job.what.Substring(1) + ", " + job.days + (job.days == 1 ? " day" : " days"), "+$" + (job.pay - job.cost).ToString("N0"));
                for (int t = 0; t < job.trucks; t++) Hud.Art(c, ActIcons.Art("delivery-truck"), new Vector2(-150 + 138 + t * 36, 125 - 86), 34);
                var info = Line(c, "pays $" + job.pay.ToString("N0") + ", fuel $" + job.cost.ToString("N0"), 14, 168, 272, 15, Hud.Muted, false, 24); Hud.Fit(info, 11);
                Btn(c, can ? "Take it" : "Needs " + job.trucks + (job.trucks == 1 ? " free truck" : " free trucks"), 12, 198, 276, can, () => { b.offers.Remove(job); b.jobs.Add(job); Toast("Brightline took the " + job.client + " contract."); Refresh(); }, true, 42);
            }
            float y = 34 + cards + 4;
            if (b.jobs.Count > 0) Line(content, "On the road", 0, y, 600, 21, Hud.Gold, true);
            for (int i = 0; i < b.jobs.Count; i++)
            {
                var j = b.jobs[i];
                SmallCard(content, i % 4 * 308, y + 34 + i / 4 * 92, 300, LoanArt(j.what), j.client, j.trucks + (j.trucks == 1 ? " truck" : " trucks") + ", $" + j.pay.ToString("N0"), j.late ? "Running late" : j.days + (j.days == 1 ? " day left" : " days left"), j.late ? Hud.Coral : Hud.Muted);
            }
        }

        // ---------- Lumen Labs ----------

        float LumenDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float eng = 0, des = 0, mkt = 0;      // better people get more done
            foreach (var w in b.staff) { float h = StaffGrowth.Hands(w); if (w.role == 1) des += h; else if (w.role == 2) mkt += h; else eng += h; }
            b.bugs = Mathf.Max(0, b.bugs + 6 - eng * 2.5f + b.users / 4000f);
            b.rating = Mathf.Clamp(b.rating + (des * 0.02f) - b.bugs / 1500f + 0.01f, 1, 5);
            b.hype = Mathf.Max(0, b.hype * 0.9f + mkt * 3);
            float growth = (b.users * 0.02f + b.hype * 30) * (b.rating / 3f) * (1 + Ceo.AdLift[b.ads]);
            float churn = b.users * (0.01f + b.bugs / 4000f);
            b.users = Mathf.Max(0, b.users + growth - churn);
            b.lastCustomers = Mathf.RoundToInt(growth);
            float revenue = b.users * b.arpu / 30f;
            b.valuation = Mathf.RoundToInt(b.users * 140 * b.rating / 3f + b.hype * 2000);
            if (b.ipo > 0) revenue *= 1.2f;
            return revenue;
        }

        void LumenTab(RectTransform a, BizState b, BizDef d)
        {
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 206, 0), new Vector2(198, TopH), icon, value, label, c);
            Stat(0, "mobile-phone", Mathf.RoundToInt(b.users).ToString("N0"), "Users", Hud.Gold);
            Stat(1, "glowing-star", b.rating.ToString("0.0"), "App rating, designers lift it");
            Stat(2, "bug", Mathf.RoundToInt(b.bugs).ToString(), "Bugs, engineers fix them", b.bugs > 60 ? Hud.Coral : (Color?)null);
            Stat(3, "megaphone", Mathf.RoundToInt(b.hype).ToString(), "Hype, marketers build it");
            Stat(4, "chart-increasing", "$" + b.valuation.ToString("N0"), b.ipo > 0 ? "Valuation, public (LMN)" : "Valuation");
            Stat(5, "crown", b.equity + "%", "You own");

            // One sprint a day, and what people pay for the app.
            const float y2 = TopH + 8, y3 = TopH + 8 + 186, ch = 180;
            StepTile(a, 0, y2 + 31, 300, "credit-card", "$" + b.arpu.ToString("0"), "Per user a month, more slows growth", b.arpu > 1, () => { b.arpu -= 1; b.rating = Mathf.Min(5, b.rating + 0.05f); Refresh(); }, b.arpu < 15, () => { b.arpu += 1; b.rating = Mathf.Max(1, b.rating - 0.08f); Refresh(); });
            bool sprint = b.sprintDay != Save.day;
            string wait = sprint ? null : "Tomorrow";
            PicCard(a, 308, y2, 302, ch, ActIcons.Art("sparkles"), "Ship a big feature", "+25 hype, +20 bugs", wait ?? "Free", sprint, false, () => { b.sprintDay = Save.day; b.hype += 25; b.bugs += 20; b.users *= 1.04f; Toast("Shipped. Users love it. QA is crying."); Refresh(); });
            PicCard(a, 618, y2, 302, ch, ActIcons.Art("bug"), "Bug bash", "-60% bugs", wait ?? "Free", sprint, false, () => { b.sprintDay = Save.day; b.bugs *= 0.4f; b.rating = Mathf.Min(5, b.rating + 0.1f); Toast("Crushed the bug list."); Refresh(); });
            PicCard(a, 928, y2, 302, ch, ActIcons.Art("megaphone"), "Launch campaign", "+60 hype", wait ?? "$5,000", sprint && Save.money >= 5000, false, () => { Spend(5000, "Launch campaign"); b.sprintDay = Save.day; b.hype += 60; Toast("Lumen is trending."); Refresh(); });

            // Investors, and the back room if you built one.
            var deals = new List<(string art, string title, string sub, string tag, bool on, Action act)>();
            string[] rounds = { "Seed", "Series A", "Series B", "Series C" };
            if (b.round < rounds.Length && b.ipo == 0)
            {
                int give = 15;
                int cash = Mathf.RoundToInt(b.valuation * give / 100f);
                deals.Add(("handshake", rounds[b.round] + " round", "sell " + give + "% of Lumen", "+$" + cash.ToString("N0"), b.equity > 40 && b.valuation > 50000, () =>
                {
                    b.equity -= give; b.round++; Save.money += cash; b.hype += 20;
                    Toast("Closed the " + rounds[b.round - 1] + ". $" + cash.ToString("N0") + " in the bank and the press loves it.");
                    Refresh();
                }));
            }
            if (b.ipo == 0)
                deals.Add(("bell", "Go public (IPO)", b.valuation >= 3000000 ? "Ring the bell" : "Needs a $3,000,000 valuation", b.valuation >= 3000000 ? "Ready" : null, b.valuation >= 3000000, () =>
                {
                    b.ipo = Save.day;
                    int cash = Mathf.RoundToInt(b.valuation * b.equity / 100f * 0.3f);
                    Save.money += cash;
                    Sfx("jingle_skill", 0.8f);
                    Toast("Lumen Labs is public! You sold part of your shares for $" + cash.ToString("N0") + " and the company earns 20% more.");
                    Refresh();
                }));
            if (Has(b, 2) && Save.dealOn)
            {
                bool ready = b.blackhat != Save.day;
                string when = ready ? "Black hat" : "Tomorrow";
                deals.Add(("police-car-light", "Wipe your records", "Heat -25", when, ready, () => { b.blackhat = Save.day; Save.heat = Mathf.Max(0, Save.heat - 25); Toast("Records scrubbed. Heat -25."); Refresh(); }));
                deals.Add(("detective", "Steal a rival's code", "+40 hype, could be traced", when, ready, () => { b.blackhat = Save.day; b.hype += 40; b.users *= 1.05f; if (UnityEngine.Random.value < 0.2f) { Save.heat = Mathf.Min(100, Save.heat + 15); Toast("Got the code, but they traced the hack. Heat +15.", true); } else Toast("Their whole roadmap, copied. Ship it."); Refresh(); }));
                deals.Add(("coin", "Drain a crypto wallet", "Dirty cash, heat +6", when, ready, () => { b.blackhat = Save.day; int take = UnityEngine.Random.Range(4000, 15000); Save.dirty += take; Save.heat = Mathf.Min(100, Save.heat + 6); Toast("+$" + take.ToString("N0") + " dirty. Heat +6."); Refresh(); }));
            }
            float dw = Mathf.Min(302, 1230f / Mathf.Max(1, deals.Count) - 8);
            for (int i = 0; i < deals.Count; i++)
            {
                var (art, title, sub, tag, on, act) = deals[i];
                PicCard(a, i * (dw + 8), y3, dw, ch, ActIcons.Art(art), title, sub, tag, on, false, act);
            }
        }

        // ---------- Maple City Hawks ----------

        public static bool HawksGameTonight(LifeSave s) => s.day % 2 == 0 && s.minute >= 17 * 60 && s.minute < 22 * 60;

        int TeamRating(BizState b)
        {
            if (b.roster.Count == 0) return 30;
            var r = new List<HawksPlayer>(b.roster);
            r.Sort((x, y) => y.rating.CompareTo(x.rating));
            float t = 0; int n = Mathf.Min(8, r.Count);
            for (int i = 0; i < n; i++) t += r[i].rating * (i < 5 ? 1.2f : 0.6f);
            return Mathf.RoundToInt(t / (Mathf.Min(5, n) * 1.2f + Mathf.Max(0, n - 5) * 0.6f) + (b.coach - 60) / 4f);
        }

        float HawksDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float pay = 0;
            foreach (var p in b.roster) pay += p.salary;
            float earn = -pay;
            if (Save.day % 2 != 1) return earn;   // the game was last night
            b.games++;
            int us = TeamRating(b), them = 60 + rng.Next(24);
            int ptsUs = 90 + (us - 60) / 2 + rng.Next(25), ptsThem = 90 + (them - 60) / 2 + rng.Next(25);
            if (ptsUs == ptsThem) ptsUs++;
            bool win = ptsUs > ptsThem;
            if (win) b.wins++; else b.losses++;
            b.lastGame = Save.day; b.lastScore = (win ? "W " : "L ") + ptsUs + "-" + ptsThem + " vs " + new[] { "Bayport Storm", "Pinecrest Peaks", "Palm Shores Waves", "River City Kings", "Desert Hawks" }[rng.Next(5)];
            float winPct = b.games > 0 ? b.wins / (float)b.games : 0.5f;
            float fill = Mathf.Clamp01((0.35f + winPct * 0.6f + b.stars * 0.04f) * (1 + Ceo.AdLift[b.ads]) * (Has(b, 0) ? 1.1f : 1) * Mathf.Clamp(2f - b.ticket / 45f, 0.2f, 1.3f));
            int fans = Mathf.RoundToInt(18000 * fill);
            b.lastCustomers = fans;
            earn += fans * (b.ticket * 0.12f + 1.5f) * StaffGrowth.Upsell(b) + 20000 + (Has(b, 2) ? 6000 : 0);   // your cut of tickets, food and jerseys, plus TV money
            notes.Add("Hawks " + b.lastScore + " in front of " + fans.ToString("N0") + " fans.");
            if (b.games >= 20)
            {
                bool playoffs = b.wins >= 11;
                if (playoffs && rng.NextDouble() < 0.2f + (us - 60) * 0.02f)
                {
                    b.titles++; earn += 250000; b.stars = 5;
                    notes.Add("THE HAWKS WIN THE CHAMPIONSHIP! +$250,000 and a parade down Exchange Ave.");
                }
                else notes.Add("Hawks season " + b.season + " is over: " + b.wins + "-" + b.losses + (playoffs ? ", out in the playoffs." : ", no playoffs."));
                b.season++; b.wins = 0; b.losses = 0; b.games = 0;
                foreach (var p in b.roster) { p.age++; if (p.age > 31) p.rating = Mathf.Max(40, p.rating - rng.Next(1, 5)); else if (p.age < 26) p.rating = Mathf.Min(99, p.rating + rng.Next(0, 4)); }
            }
            return earn;
        }

        List<HawksPlayer> FreeAgents(BizState b)
        {
            if (b.offersDay != Save.day)
            {
                b.offersDay = Save.day; b.agents.Clear();
                var rng = new System.Random(Save.day * 733);
                for (int i = 0; i < 4; i++) b.agents.Add(NewPlayer(rng, 55, rng.NextDouble() < 0.25 ? 94 : 80));
            }
            return b.agents;
        }

        void HawksTab(RectTransform a, BizState b, BizDef d)
        {
            int pay = 0; foreach (var p in b.roster) pay += p.salary;
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 172, 0), new Vector2(164, TopH), icon, value, label, c);
            Stat(0, "basketball", b.wins + "-" + b.losses, "Season " + b.season + ", playoffs at 11", Hud.Gold);
            Stat(1, "glowing-star", TeamRating(b).ToString(), "Team rating");
            Stat(2, "money-with-wings", "$" + pay.ToString("N0"), "Payroll a day");
            Stat(3, "trophy", b.titles.ToString(), b.lastScore != "" ? b.lastScore : "Titles");
            StepTile(a, 688, 0, 270, "admission-tickets", "$" + b.ticket, "Ticket price", b.ticket > 15, () => { b.ticket -= 5; Refresh(); }, b.ticket < 200, () => { b.ticket += 5; Refresh(); });
            PicButton(a, 966, 0, 264, TopH, "clipboard", "Better coach (now " + b.coach + ") · $40,000", b.coach < 95 && CanBuy(Save, 40000), () => { PayBusiness(40000, "Hawks coach"); b.coach += 8; Toast("A new coaching staff is in. Team rating up."); Refresh(); });
            var roster = new List<HawksPlayer>(b.roster);
            roster.Sort((x, z) => z.rating.CompareTo(x.rating));
            var agents = FreeAgents(b);
            const float ph = 176;
            float rows = (roster.Count + 3) / 4 * (ph + 8);
            var content = ScrollArea(a, TopH + 10, 0, 34 + rows + 40 + (agents.Count + 3) / 4 * (ph + 8));
            Line(content, "Roster  " + b.roster.Count + "/13", 0, 0, 600, 21, Hud.Gold, true);
            for (int i = 0; i < roster.Count; i++)
            {
                var pl = roster[i];
                var c = PlayerCard(content, i % 4 * 308, 34 + i / 4 * (ph + 8), 300, ph, pl, new Color(1, 1, 1, 0.08f));
                Btn(c, "Trade for $" + (pl.salary * 10).ToString("N0"), 12, 126, 276, b.roster.Count > 8, () => { b.roster.Remove(pl); Save.money += pl.salary * 10; Toast(pl.name + " was traded. +$" + (pl.salary * 10).ToString("N0") + " in the deal."); Refresh(); }, false, 42);
            }
            float y = 34 + rows + 4;
            Line(content, "Free agents today", 0, y, 600, 21, Hud.Gold, true);
            for (int i = 0; i < agents.Count; i++)
            {
                var pl = agents[i];
                int bonus = pl.salary * 12;
                var c = PlayerCard(content, i % 4 * 308, y + 34 + i / 4 * (ph + 8), 300, ph, pl, new Color(1, 0.82f, 0.4f, 0.14f));
                Btn(c, "Sign · $" + bonus.ToString("N0"), 12, 126, 276, b.roster.Count < 13 && CanBuy(Save, bonus), () => { PayBusiness(bonus, "Signing bonus"); b.agents.Remove(pl); b.roster.Add(pl); Toast(pl.name + " signed with the Hawks!"); Refresh(); }, true, 42);
            }
        }

        /// A player's trading card: face, position and rating.
        RectTransform PlayerCard(Transform p, float x, float y, float w, float h, HawksPlayer pl, Color color)
        {
            var card = Hud.Card("Player", p, color);
            Ui.Place(card.rectTransform, TopLeft, TopLeft, new Vector2(x, -y), new Vector2(w, h));
            NameFace(card.transform, new Vector2(12, -12), 100, pl.name, pl.name.Length * 13 + pl.name[pl.name.Length - 1] * 5, "#8E2B34");
            var n = Line(card.rectTransform, pl.name, 124, 10, w - 132, 19, Color.white, true); Hud.Fit(n, 11);
            Line(card.rectTransform, pl.rating.ToString(), 124, 38, 70, 36, pl.rating >= 85 ? Hud.Gold : pl.rating >= 70 ? Hud.Mint : Color.white, true, 46);
            Line(card.rectTransform, pl.pos, 196, 40, 90, 20, Hud.Gold, true, 26);
            Line(card.rectTransform, "age " + pl.age, 196, 64, 90, 15, Hud.Muted, true, 22);
            var s = Line(card.rectTransform, "$" + pl.salary.ToString("N0") + " a day", 124, 92, w - 132, 15, Hud.Muted, true, 22); Hud.Fit(s, 10);
            return card.rectTransform;
        }

        void WatchHawks()
        {
            var b = E.Get("hawks");
            int us = b != null ? TeamRating(b) : 64;
            bool win = UnityEngine.Random.Range(0, 100) < 30 + (us - 60) * 2;
            Toast(win ? "What a game! The Hawks won at the buzzer." : "The Hawks lost a close one. Still a great night.");
            if (b != null) b.stars = Mathf.Min(5, b.stars + 0.02f);
        }

        // ---------- Bolt Burger franchises ----------

        void FranchiseTab(RectTransform a, BizState b, BizDef d)
        {
            int fee = 40000;
            bool ready = b.locations >= 2 && b.stars >= 4f;
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 310, 0), new Vector2(300, 160), icon, value, label, c);
            Stat(0, "convenience-store", b.locations.ToString(), b.locations < 2 ? "Your stores, needs 2" : "Your stores", b.locations < 2 ? Hud.Coral : (Color?)null);
            Stat(1, "glowing-star", b.stars.ToString("0.0"), b.stars < 4f ? "Stars, needs 4" : "Stars", b.stars < 4f ? Hud.Coral : Hud.Gold);
            Stat(2, "hamburger", b.franchises + " of 12", "Franchises");
            Stat(3, "money-bag", "$" + (b.franchises * 700).ToString("N0"), "Royalties a day", Hud.Mint);
            PicCard(a, 0, 172, 610, 326, ActIcons.Art("handshake"), "Sell a franchise", "$700 a day from each. A bad owner can cost you stars.", ready ? "+$" + fee.ToString("N0") : "Needs 2 stores and 4 stars", ready && b.franchises < 12, false, () =>
            {
                b.franchises++; Save.money += fee;
                if (UnityEngine.Random.value < 0.25f) { b.stars = Mathf.Max(0.5f, b.stars - 0.3f); Toast("The new franchise in Palm Shores got a bad health grade. Your stars dipped.", true); }
                else Toast("Bolt Burger #" + (b.locations + b.franchises) + " opens next week.");
                Refresh();
            });
            PicCard(a, 620, 172, 610, 326, ActIcons.Art("key"), "Buy one back", "Lifts your stars a little", "$60,000", b.franchises > 0 && CanBuy(Save, 60000), false, () => { PayBusiness(60000, "Franchise buyback"); b.franchises--; b.stars = Mathf.Min(5, b.stars + 0.1f); Refresh(); });
        }

        // ---------- Keystone Construction ----------

        float BuildDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float earn = 0;
            int crews = b.staff.Count;
            float pace = 0; foreach (var w in b.staff) pace += StaffGrowth.Hands(w) - 1; if (crews > 0) pace /= crews;
            for (int i = b.jobs.Count - 1; i >= 0; i--)
            {
                var j = b.jobs[i];
                if (crews < 3 && rng.NextDouble() < 0.3) continue;   // short-handed, no progress today
                j.days -= Has(b, 1) ? 2 : 1;
                if (rng.NextDouble() < pace) j.days--;               // a skilled, quick crew gets ahead of schedule
                if (j.days > 0) continue;
                earn += j.pay - j.cost;
                b.done++;
                notes.Add("Keystone finished the " + j.what + ": +$" + (j.pay - j.cost).ToString("N0") + ".");
                b.stars = Mathf.Min(5, b.stars + 0.08f);
                b.jobs.RemoveAt(i);
            }
            return earn;
        }

        List<BizJob> Bids(BizState b)
        {
            if (b.offersDay != Save.day)
            {
                b.offersDay = Save.day; b.offers.Clear();
                var rng = new System.Random(Save.day * 911);
                for (int i = 0; i < 3; i++)
                {
                    int cost = (30 + rng.Next(170)) * 1000;
                    b.offers.Add(new BizJob { client = "City of Silver Bay", what = CityJob[rng.Next(CityJob.Length)], cost = cost, days = 3 + rng.Next(6), margin = 20 });
                }
            }
            return b.offers;
        }

        void BidsTab(RectTransform a, BizState b, BizDef d)
        {
            int max = Has(b, 0) ? 3 : 2;
            void Stat(int k, string icon, string value, string label, Color? c = null) => PicStat(a, new Vector2(k * 310, 0), new Vector2(300, TopH), icon, value, label, c);
            Stat(0, "building-construction", b.jobs.Count + " of " + max, "Projects running", Hud.Gold);
            Stat(1, "trophy", b.done.ToString(), "Finished");
            Stat(2, "mechanic", b.staff.Count.ToString(), b.staff.Count < 3 ? "Workers, too few" : "Workers", b.staff.Count < 3 ? Hud.Coral : (Color?)null);
            Stat(3, "crossed-swords", Mathf.RoundToInt(b.rival * 100) + "%", "Granite Build Co. bids too");
            var bids = Bids(b);
            const float bh = 338;
            float rows = bids.Count == 0 ? 50 : (bids.Count + 2) / 3 * (bh + 8);
            var content = ScrollArea(a, TopH + 10, 0, rows + 40 + (b.jobs.Count + 3) / 4 * 92);
            if (bids.Count == 0) Line(content, "No bids left. The city posts new ones every morning.", 0, 10, 900, 19, Hud.Muted);
            int[] marks = { 10, 25, 45 };
            for (int i = 0; i < bids.Count; i++)
            {
                var job = bids[i];
                var c = JobCard(content, i % 3 * 412, i / 3 * (bh + 8), 402, bh, LoanArt(job.what), job.what, "City of Silver Bay, " + job.days + " days", "costs $" + job.cost.ToString("N0"));
                Line(c, "Your profit if you win", 14, 172, 300, 15, Hud.Muted, true, 22);
                for (int m = 0; m < 3; m++)
                {
                    int mk = marks[m];
                    int win = Mathf.Clamp(85 - mk * 1 - Mathf.RoundToInt(b.rival * 20) + (Has(b, 2) ? 10 : 0) + Mathf.RoundToInt((b.stars - 3) * 6), 5, 95);
                    float x = 12 + m * 127;
                    Btn(c, "$" + Mathf.RoundToInt(job.cost * mk / 100f).ToString("N0"), x, 196, 122, b.jobs.Count < max, () =>
                    {
                        b.offers.Remove(job);
                        if (UnityEngine.Random.Range(0, 100) < win) { job.pay = Mathf.RoundToInt(job.cost * (1 + mk / 100f)); b.jobs.Add(job); Toast("Keystone won the " + job.what + " bid!"); }
                        else Toast("Granite Build Co. underbid you on the " + job.what + ".");
                        Refresh();
                    }, m == 1, 48);
                    MiniBar(c, x + 8, 248, 106, win + "% to win", win / 100f);
                }
                if (Save.dealOn)
                    Btn(c, "Pay off the council · $5,000", 12, 288, 378, b.jobs.Count < max && Save.money >= 5000, () =>
                    {
                        Spend(5000, "Council envelope");
                        b.offers.Remove(job);
                        job.pay = Mathf.RoundToInt(job.cost * 1.45f); b.jobs.Add(job);
                        Save.heat = Mathf.Min(100, Save.heat + 5);
                        Toast("The council loved your bid. +45% markup. Heat +5.");
                        Refresh();
                    }, false, 42);
            }
            if (b.jobs.Count > 0) Line(content, "Projects", 0, rows, 600, 21, Hud.Gold, true);
            for (int i = 0; i < b.jobs.Count; i++)
            {
                var j = b.jobs[i];
                SmallCard(content, i % 4 * 308, rows + 34 + i / 4 * 92, 300, LoanArt(j.what), j.what, "$" + j.pay.ToString("N0") + " contract", j.days + (j.days == 1 ? " day left" : " days left"), Hud.Muted);
            }
        }
    }
}
