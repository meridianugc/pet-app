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
            Line(a, "Capital to lend $" + b.capital.ToString("N0") + "  ·  out on loan $" + out_.ToString("N0") + " (" + b.loans.Count + " loans)", 0, 0, 1240, 22, Hud.Gold, true);
            Line(a, "Loan rate " + b.loanRate + "% a month", 0, 40, 300, 20, Color.white);
            Btn(a, "-1%", 300, 30, 80, b.loanRate > 4, () => { b.loanRate--; E.loanAppsDay = -1; Refresh(); });
            Btn(a, "+1%", 390, 30, 80, b.loanRate < 30, () => { b.loanRate++; E.loanAppsDay = -1; Refresh(); });
            Line(a, "Savings rate " + b.savings + "% a year (higher brings more deposits)", 500, 40, 520, 20, Color.white);
            Btn(a, "-1%", 1040, 30, 80, b.savings > 0, () => { b.savings--; Refresh(); });
            Btn(a, "+1%", 1130, 30, 80, b.savings < 6, () => { b.savings++; Refresh(); });
            var content = ScrollArea(a, 96, 0, 900);
            float y = 0;
            Line(content, "Loan applications today (" + (b.loanRate > 16 ? "fewer people apply at high rates" : "rates are friendly") + ")", 0, y, 1000, 21, Hud.Gold, true); y += 34;
            foreach (var app in LoanApps(b))
            {
                var l = app;
                if (!l.quiet && b.loanRate > 16 && (l.amount / 1000 + l.risk) % 3 == 0) continue;   // priced out
                var row = Hud.Card("L", content, l.quiet ? new Color(0.56f, 0.42f, 0.87f, 0.18f) : new Color(1, 1, 1, 0.06f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1224, 72));
                Line((RectTransform)row.transform, l.who + " wants $" + l.amount.ToString("N0") + " for " + l.why, 14, 8, 800, 21, Color.white, true);
                int earn = Mathf.RoundToInt(l.amount * l.rate / 100f / 30f * l.days);
                Line((RectTransform)row.transform, (l.quiet ? "Quiet loan · your crew collects · " : "") + l.days + " days at " + l.rate + "%/mo  ·  earns $" + earn.ToString("N0") + "  ·  risk of default " + l.risk + "%", 14, 38, 860, 17, l.risk > 30 ? Hud.Coral : Hud.Muted);
                Btn(row.transform, "Approve", 900, 10, 150, b.capital >= l.amount, () => { b.capital -= l.amount; l.rate = l.quiet ? l.rate : b.loanRate; b.loans.Add(l); E.loanApps.Remove(l); if (l.quiet) Save.heat = Mathf.Min(100, Save.heat + 2); Toast("Approved. " + l.who + " thanks you."); Refresh(); }, true);
                Btn(row.transform, "Deny", 1060, 10, 150, true, () => { E.loanApps.Remove(l); Refresh(); });
                y += 80;
            }
            y += 10;
            Line(content, "On the books", 0, y, 600, 21, Hud.Gold, true); y += 34;
            foreach (var l in b.loans) { Line(content, l.who + " · $" + l.amount.ToString("N0") + " · " + l.days + " days left · " + l.rate + "%" + (l.quiet ? " · quiet" : ""), 0, y, 1200, 18, Hud.Muted); y += 28; }
            y += 10;
            Btn(content, "Add $100,000 of your cash to the bank's capital", 0, y, 600, Save.money >= 100000, () => { Spend(100000, "Bank capital"); b.capital += 100000; Refresh(); });
            Btn(content, "Take $100,000 out", 620, y, 400, b.capital >= 100000, () => { b.capital -= 100000; Save.money += 100000; Refresh(); });
        }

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
            int drivers = b.staff.FindAll(w => w.role == 0).Count;
            Line(a, b.trucks + " trucks (" + TrucksBusy(b) + " on the road)  ·  " + drivers + " drivers  ·  diesel " + (b.fuel / 100f).ToString("0.00") + "/gal  ·  " + b.done + " jobs done" + (b.compartments > 0 ? "  ·  hidden compartments" : ""), 0, 0, 1240, 21, Hud.Gold, true);
            Btn(a, "Buy a truck · $45,000", 0, 36, 340, CanBuy(Save, 45000), () => { PayBusiness(45000, "Box truck"); b.trucks++; Toast("A new Brightline truck rolls into the Port yard."); Refresh(); }, true);
            if (drivers < b.trucks) Line(a, "You have more trucks than drivers. Hire drivers on the Staff tab or jobs run late.", 360, 48, 860, 18, Hud.Coral);
            var content = ScrollArea(a, 104, 0, 900);
            float y = 0;
            Line(content, "Contract offers today", 0, y, 600, 21, Hud.Gold, true); y += 34;
            foreach (var o in ShipOffers(b))
            {
                var job = o;
                var row = Hud.Card("J", content, new Color(1, 1, 1, 0.06f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1224, 72));
                Line((RectTransform)row.transform, job.client + " · " + job.what, 14, 8, 700, 21, Color.white, true);
                Line((RectTransform)row.transform, job.trucks + " trucks for " + job.days + " days  ·  pays $" + job.pay.ToString("N0") + "  ·  fuel about $" + job.cost.ToString("N0") + "  ·  profit $" + (job.pay - job.cost).ToString("N0"), 14, 38, 880, 17, Hud.Muted);
                Btn(row.transform, "Take it", 1000, 10, 210, b.trucks - TrucksBusy(b) >= job.trucks, () => { b.offers.Remove(job); b.jobs.Add(job); Toast("Brightline took the " + job.client + " contract."); Refresh(); }, true);
                y += 80;
            }
            y += 10;
            Line(content, "On the road", 0, y, 600, 21, Hud.Gold, true); y += 34;
            if (b.jobs.Count == 0) { Line(content, "No trucks out.", 0, y, 600, 18, Hud.Muted); y += 28; }
            foreach (var j in b.jobs) { Line(content, j.client + " · " + j.what + " · " + j.trucks + " trucks · " + j.days + " days left" + (j.late ? " · running late" : ""), 0, y, 1200, 18, j.late ? Hud.Coral : Hud.Muted); y += 28; }
        }

        // ---------- Lumen Labs ----------

        float LumenDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            int eng = b.staff.FindAll(w => w.role == 0 || w.role == 3).Count;
            int des = b.staff.FindAll(w => w.role == 1).Count;
            int mkt = b.staff.FindAll(w => w.role == 2).Count;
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
            Line(a, Mathf.RoundToInt(b.users).ToString("N0") + " users  ·  app rating " + b.rating.ToString("0.0") + "  ·  " + Mathf.RoundToInt(b.bugs) + " bugs  ·  hype " + Mathf.RoundToInt(b.hype) + "  ·  valuation $" + b.valuation.ToString("N0") + "  ·  you own " + b.equity + "%" + (b.ipo > 0 ? "  ·  public (LMN)" : ""), 0, 0, 1240, 21, Hud.Gold, true);
            Line(a, "Engineers fix bugs, designers lift the rating, marketers build hype. Hire them on the Staff tab.", 0, 32, 1240, 18, Hud.Muted);
            Line(a, "Subscription: $" + b.arpu.ToString("0") + "/user a month (higher earns more per user but slows growth)", 0, 70, 900, 20, Color.white);
            Btn(a, "-$1", 920, 60, 140, b.arpu > 1, () => { b.arpu -= 1; b.rating = Mathf.Min(5, b.rating + 0.05f); Refresh(); });
            Btn(a, "+$1", 1070, 60, 140, b.arpu < 15, () => { b.arpu += 1; b.rating = Mathf.Max(1, b.rating - 0.08f); Refresh(); });
            bool sprint = b.sprintDay != Save.day;
            Line(a, "Today's sprint" + (sprint ? "" : " (done, next one tomorrow)"), 0, 130, 600, 22, Hud.Gold, true);
            Btn(a, "Ship a big feature · +hype, +bugs", 0, 166, 400, sprint, () => { b.sprintDay = Save.day; b.hype += 25; b.bugs += 20; b.users *= 1.04f; Toast("Shipped. Users love it. QA is crying."); Refresh(); }, true);
            Btn(a, "Bug bash · -60% bugs", 412, 166, 400, sprint, () => { b.sprintDay = Save.day; b.bugs *= 0.4f; b.rating = Mathf.Min(5, b.rating + 0.1f); Toast("Crushed the bug list."); Refresh(); });
            Btn(a, "Launch campaign · $5,000", 824, 166, 400, sprint && Save.money >= 5000, () => { Spend(5000, "Launch campaign"); b.sprintDay = Save.day; b.hype += 60; Toast("Lumen is trending."); Refresh(); });
            Line(a, "Investors", 0, 240, 600, 22, Hud.Gold, true);
            string[] rounds = { "Seed", "Series A", "Series B", "Series C" };
            if (b.round < rounds.Length && b.ipo == 0)
            {
                int give = 15;
                int cash = Mathf.RoundToInt(b.valuation * give / 100f);
                Btn(a, rounds[b.round] + ": sell " + give + "% for $" + cash.ToString("N0"), 0, 276, 600, b.equity > 40 && b.valuation > 50000, () =>
                {
                    b.equity -= give; b.round++; Save.money += cash; b.hype += 20;
                    Toast("Closed the " + rounds[b.round - 1] + ". $" + cash.ToString("N0") + " in the bank and the press loves it.");
                    Refresh();
                }, true);
            }
            if (b.ipo == 0)
                Btn(a, b.valuation >= 3000000 ? "Ring the bell: go public (IPO)" : "IPO at a $3,000,000 valuation", 620, 276, 600, b.valuation >= 3000000, () =>
                {
                    b.ipo = Save.day;
                    int cash = Mathf.RoundToInt(b.valuation * b.equity / 100f * 0.3f);
                    Save.money += cash;
                    Sfx("jingle_skill", 0.8f);
                    Toast("Lumen Labs is public! You sold part of your shares for $" + cash.ToString("N0") + " and the company earns 20% more.");
                    Refresh();
                }, true);
            if (Has(b, 2) && Save.dealOn)
            {
                Line(a, "The black-hat floor", 0, 350, 600, 22, Hud.Coral, true);
                bool ready = b.blackhat != Save.day;
                Btn(a, "Wipe your police records · heat -25", 0, 386, 400, ready, () => { b.blackhat = Save.day; Save.heat = Mathf.Max(0, Save.heat - 25); Toast("Records scrubbed. Heat -25."); Refresh(); }, true);
                Btn(a, "Steal a rival's code · +hype", 412, 386, 400, ready, () => { b.blackhat = Save.day; b.hype += 40; b.users *= 1.05f; if (UnityEngine.Random.value < 0.2f) { Save.heat = Mathf.Min(100, Save.heat + 15); Toast("Got the code, but they traced the hack. Heat +15.", true); } else Toast("Their whole roadmap, copied. Ship it."); Refresh(); });
                Btn(a, "Drain a crypto wallet", 824, 386, 400, ready, () => { b.blackhat = Save.day; int take = UnityEngine.Random.Range(4000, 15000); Save.dirty += take; Save.heat = Mathf.Min(100, Save.heat + 6); Toast("+$" + take.ToString("N0") + " dirty. Heat +6."); Refresh(); });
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
            earn += fans * (b.ticket * 0.12f + 1.5f) + 20000 + (Has(b, 2) ? 6000 : 0);   // your cut of tickets, food and jerseys, plus TV money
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
            Line(a, "Season " + b.season + ": " + b.wins + "-" + b.losses + "  ·  team rating " + TeamRating(b) + "  ·  payroll $" + pay.ToString("N0") + "/day  ·  titles " + b.titles + (b.lastScore != "" ? "  ·  last game " + b.lastScore : ""), 0, 0, 1240, 21, Hud.Gold, true);
            Line(a, "Games every other night at 7 PM. 20 games a season; 11 wins makes the playoffs. Tickets $" + b.ticket, 0, 32, 900, 18, Hud.Muted);
            Btn(a, "Tickets -$5", 920, 22, 150, b.ticket > 15, () => { b.ticket -= 5; Refresh(); });
            Btn(a, "Tickets +$5", 1080, 22, 150, b.ticket < 200, () => { b.ticket += 5; Refresh(); });
            Btn(a, "Hire a better coach · $40,000 (coach " + b.coach + ")", 0, 70, 520, b.coach < 95 && CanBuy(Save, 40000), () => { PayBusiness(40000, "Hawks coach"); b.coach += 8; Toast("A new coaching staff is in. Team rating up."); Refresh(); });
            var content = ScrollArea(a, 134, 0, (b.roster.Count + 6) * 62 + 80);
            float y = 0;
            Line(content, "Roster (" + b.roster.Count + "/13)", 0, y, 600, 21, Hud.Gold, true); y += 32;
            var roster = new List<HawksPlayer>(b.roster);
            roster.Sort((x, z) => z.rating.CompareTo(x.rating));
            foreach (var p in roster)
            {
                var pl = p;
                Line(content, pl.pos + "  " + pl.name + "  ·  rating " + pl.rating + "  ·  age " + pl.age + "  ·  $" + pl.salary.ToString("N0") + "/day", 0, y + 12, 840, 19, Color.white);
                Btn(content, "Trade away", 900, y, 200, b.roster.Count > 8, () => { b.roster.Remove(pl); Save.money += pl.salary * 10; Toast(pl.name + " was traded. +$" + (pl.salary * 10).ToString("N0") + " in the deal."); Refresh(); });
                y += 58;
            }
            y += 10;
            Line(content, "Free agents today", 0, y, 600, 21, Hud.Gold, true); y += 32;
            foreach (var p in FreeAgents(b))
            {
                var pl = p;
                int bonus = pl.salary * 12;
                Line(content, pl.pos + "  " + pl.name + "  ·  rating " + pl.rating + "  ·  age " + pl.age + "  ·  $" + pl.salary.ToString("N0") + "/day", 0, y + 12, 840, 19, pl.rating >= 85 ? Hud.Gold : Color.white);
                Btn(content, "Sign · $" + bonus.ToString("N0"), 900, y, 300, b.roster.Count < 13 && CanBuy(Save, bonus), () => { PayBusiness(bonus, "Signing bonus"); b.agents.Remove(pl); b.roster.Add(pl); Toast(pl.name + " signed with the Hawks!"); Refresh(); }, true);
                y += 58;
            }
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
            Line(a, b.locations + " company locations  ·  " + b.franchises + " franchises paying you $700 a day each", 0, 0, 1240, 22, Hud.Gold, true);
            Line(a, "Franchising sells the Bolt Burger name to an outside owner for a fee plus a daily royalty. Bad franchise owners can hurt your stars, so keep your own stores great first (4+ stars).", 0, 36, 1240, 18, Hud.Muted, false, 60);
            int fee = 40000;
            Btn(a, "Sell a franchise · +$" + fee.ToString("N0") + " now", 0, 110, 520, b.locations >= 2 && b.stars >= 4f && b.franchises < 12, () =>
            {
                b.franchises++; Save.money += fee;
                if (UnityEngine.Random.value < 0.25f) { b.stars = Mathf.Max(0.5f, b.stars - 0.3f); Toast("The new franchise in Palm Shores got a bad health grade. Your stars dipped.", true); }
                else Toast("Bolt Burger #" + (b.locations + b.franchises) + " opens next week.");
                Refresh();
            }, true);
            if (b.locations < 2 || b.stars < 4f) Line(a, "You need 2 locations and 4 stars to franchise.", 540, 124, 700, 18, Hud.Coral);
            Btn(a, "Buy back a franchise · $60,000", 0, 176, 520, b.franchises > 0 && CanBuy(Save, 60000), () => { PayBusiness(60000, "Franchise buyback"); b.franchises--; b.stars = Mathf.Min(5, b.stars + 0.1f); Refresh(); });
        }

        // ---------- Keystone Construction ----------

        float BuildDay(BizState b, BizDef d, System.Random rng, List<string> notes)
        {
            float earn = 0;
            int crews = b.staff.Count;
            for (int i = b.jobs.Count - 1; i >= 0; i--)
            {
                var j = b.jobs[i];
                if (crews < 3 && rng.NextDouble() < 0.3) continue;   // short-handed, no progress today
                j.days -= Has(b, 1) ? 2 : 1;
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
            Line(a, b.jobs.Count + " of " + max + " projects running  ·  " + b.done + " finished  ·  " + b.staff.Count + " workers", 0, 0, 1240, 22, Hud.Gold, true);
            Line(a, "Pick a markup for each bid. A low markup wins more often but earns less. Granite Build Co. bids too.", 0, 34, 1240, 18, Hud.Muted);
            var content = ScrollArea(a, 70, 0, 900);
            float y = 0;
            foreach (var o in Bids(b))
            {
                var job = o;
                var row = Hud.Card("B", content, new Color(1, 1, 1, 0.06f));
                Ui.Place(row.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -y), new Vector2(1224, 120));
                Line((RectTransform)row.transform, job.what + "  ·  costs $" + job.cost.ToString("N0") + " to build  ·  " + job.days + " days", 14, 8, 1000, 21, Color.white, true);
                int[] marks = { 10, 25, 45 };
                for (int m = 0; m < 3; m++)
                {
                    int mk = marks[m];
                    int win = Mathf.Clamp(85 - mk * 1 - Mathf.RoundToInt(b.rival * 20) + (Has(b, 2) ? 10 : 0) + Mathf.RoundToInt((b.stars - 3) * 6), 5, 95);
                    Btn(row.transform, "+" + mk + "% · $" + Mathf.RoundToInt(job.cost * mk / 100f).ToString("N0") + " · " + win + "% win", 14 + m * 300, 50, 290, b.jobs.Count < max, () =>
                    {
                        b.offers.Remove(job);
                        if (UnityEngine.Random.Range(0, 100) < win) { job.pay = Mathf.RoundToInt(job.cost * (1 + mk / 100f)); b.jobs.Add(job); Toast("Keystone won the " + job.what + " bid!"); }
                        else Toast("Granite Build Co. underbid you on the " + job.what + ".");
                        Refresh();
                    }, m == 1);
                }
                if (Save.dealOn)
                    Btn(row.transform, "Pay off the council · $5,000", 914, 50, 300, b.jobs.Count < max && Save.money >= 5000, () =>
                    {
                        Spend(5000, "Council envelope");
                        b.offers.Remove(job);
                        job.pay = Mathf.RoundToInt(job.cost * 1.45f); b.jobs.Add(job);
                        Save.heat = Mathf.Min(100, Save.heat + 5);
                        Toast("The council loved your bid. +45% markup. Heat +5.");
                        Refresh();
                    });
                y += 128;
            }
            y += 10;
            Line(content, "Projects", 0, y, 600, 21, Hud.Gold, true); y += 34;
            foreach (var j in b.jobs) { Line(content, j.what + " · $" + j.pay.ToString("N0") + " contract · " + j.days + " days left", 0, y, 1200, 18, Hud.Muted); y += 28; }
        }
    }
}
