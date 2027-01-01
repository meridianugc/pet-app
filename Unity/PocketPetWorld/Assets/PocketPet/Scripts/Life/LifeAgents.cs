using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Business agents: hire one for a sector and they run everything you own in it. Every morning they make the
    /// waiting decisions, hire and pay the staff, set prices and ads, answer the rival, work the flagships' own
    /// side and put part of the profit back into upgrades. They never sell anything, never take the crooked way
    /// out, and never spend savings on growing. A business you run yourself (BizState.mine) is left alone.
    /// A business that isn't in Ceo.Defs (no staff, no surprises): agents count it, look after its money and can pay for
    /// its next level. They come from LifeAgentsAbroad.cs and LifeAgentsStudio.cs.
    public class SideBiz
    {
        public string Key, Name, What, Land, Icon, Sector;
        public Func<Life, bool> Owned;
        public Func<Life, int> Made;                  // yesterday, or about what it makes a day
        public Func<Life, int> GrowCost = l => 0;     // 0 when there's nothing left to build
        public Action<Life> Grow;                     // only raises the level: the agent has already paid
        public Action<Life, BizAgent> Work;           // anything of its own to do in the morning
    }

    public partial class Life
    {
        static List<SideBiz> sides;
        static List<SideBiz> SideBizes { get { if (sides == null) { sides = new List<SideBiz>(); StudioSide(sides); AbroadSides(sides); } return sides; } }
        static partial void StudioSide(List<SideBiz> to);
        static partial void AbroadSides(List<SideBiz> to);
        List<SideBiz> SideIn(string sector) => SideBizes.FindAll(s => s.Sector == sector && s.Owned(this));

        /// While this is set, what would pop up on the screen is collected here instead.
        List<string> hush;

        BizAgent AgentFor(string sector) => E.hired.Find(a => a.sector == sector);

        /// The agent running this business, or null when you do.
        BizAgent AgentOf(BizState b) { if (b.mine) return null; var d = DefOf(b); return d == null ? null : AgentFor(Sectors.Of(d)); }

        List<BizState> InSector(string sector) => E.owned.FindAll(b => DefOf(b) != null && Sectors.Of(DefOf(b)) == sector);
        bool HasProperty => R.office || R.apts || R.biz.Count > 0;
        int SectorCount(string sector) => (sector == "property" ? (R.office ? 1 : 0) + (R.apts ? 1 : 0) + R.biz.Count : InSector(sector).Count) + SideIn(sector).Count;

        /// What a sector made yesterday, before the agent's pay.
        int SectorMade(string sector)
        {
            if (sector == "property") return (R.office ? R.lastOffice : 0) + (R.apts ? R.lastApts : 0) + (R.biz.Count > 0 ? R.lastBiz : 0);
            int t = SideMade(sector); foreach (var b in InSector(sector)) t += b.lastProfit; return t;
        }

        int SideMade(string sector) { int t = 0; foreach (var s in SideIn(sector)) t += s.Made(this); return t; }

        int AgentMade(BizAgent a)
        {
            if (a.sector == "property") return SectorMade(a.sector);
            int t = SideMade(a.sector); foreach (var b in InSector(a.sector)) if (!b.mine) t += b.lastProfit; return t;
        }

        void AgentLog(BizAgent a, string at, string icon, string text)
        {
            a.log.Insert(0, new AgentNote { day = Save.day, at = at, icon = icon, text = text });
            if (a.log.Count > 60) a.log.RemoveRange(60, a.log.Count - 60);
        }

        // ---------- Hiring and letting go ----------

        void HireAgent(BizAgent a)
        {
            if (SectorCount(a.sector) == 0) { Toast("You don't own anything there yet."); return; }
            E.hired.RemoveAll(o => o.sector == a.sector);
            a.hired = Save.day; E.hired.Add(a);
            // They start with everything that's waiting, right now.
            int calls = a.calls, hires = a.hires;
            AgentWork(a, false);
            calls = a.calls - calls; hires = a.hires - hires;
            var did = new List<string>();
            if (calls > 0) did.Add("made " + calls + (calls == 1 ? " decision" : " decisions"));
            if (hires > 0) did.Add("hired " + hires + (hires == 1 ? " person" : " people"));
            Sfx("jingle_skill", 0.6f);
            Toast(a.name + " runs " + Sectors.Get(a.sector).Name.ToLower() + " for you now" + (did.Count > 0 ? " and already " + string.Join(" and ", did) : "") + ".");
            PhoneBadge();
            if (!Shooting) Save.Write();
        }

        void LetAgentGo(BizAgent a)
        {
            E.hired.Remove(a);
            Toast(a.name + " packed up. You run " + Sectors.Get(a.sector).Name.ToLower() + " yourself again.");
            if (!Shooting) Save.Write();
        }

        /// The applicants of this week who aren't already working for you.
        List<BizAgent> AgentApplicants(string sector) => Sectors.Applicants(sector, Save.day).FindAll(a => !E.hired.Exists(o => o.name == a.name));

        /// The sectors where you own something and nobody runs it.
        List<Sectors.Sector> OpenSectors() { var l = new List<Sectors.Sector>(); foreach (var s in Sectors.All) if (AgentFor(s.Id) == null && SectorCount(s.Id) > 0) l.Add(s); return l; }

        static BizAgent BestApplicant(List<BizAgent> l) { BizAgent best = null; foreach (var a in l) if (best == null || a.Total > best.Total) best = a; return best; }

        void HireAllAgents()
        {
            int n = 0;
            foreach (var s in OpenSectors()) { var a = BestApplicant(AgentApplicants(s.Id)); if (a == null) continue; hush = new List<string>(); try { HireAgent(a); } finally { hush = null; } n++; }
            if (n > 0) Toast(n + (n == 1 ? " agent" : " agents") + " started. They've already been through everything that was waiting.");
        }

        // ---------- Every morning ----------

        void AgentsNewDay()
        {
            if (E.hired.Count == 0 || E.agentsDay == Save.day) return;
            E.agentsDay = Save.day;
            int calls = 0, hires = 0, paid = 0; string up = null;
            foreach (var a in E.hired)
            {
                int c0 = a.calls, h0 = a.hires;
                int made = AgentMade(a);
                a.lastMade = made;
                a.lastPay = SectorCount(a.sector) == 0 ? 0 : a.pay + Mathf.RoundToInt(Mathf.Max(0, made) * a.cut / 100f);
                Save.money -= a.lastPay; paid += a.lastPay;
                a.made += made - a.lastPay;
                // They may put a share of what's left back in, and it doesn't pile up forever.
                a.fund = Mathf.Min(100000000, a.fund + Mathf.RoundToInt(Mathf.Max(0, made - a.lastPay) * Sectors.Share[a.style]));
                AgentWork(a, true);
                calls += a.calls - c0; hires += a.hires - h0;
                if (Sectors.Learn(a, 6 + SectorCount(a.sector))) { up = a.name + " is now a level " + a.level + " agent."; AgentLog(a, "", "graduation-cap", "Reached level " + a.level); }
            }
            string did = (calls > 0 ? ", " + calls + (calls == 1 ? " decision" : " decisions") + " made" : "") + (hires > 0 ? ", " + hires + " hired" : "");
            Toast("Your agents took care of business" + did + ". Their pay: $" + paid.ToString("N0") + ".");
            if (up != null) Toast(up);
            PhoneBadge();
        }

        /// One round through everything in the sector.
        void AgentWork(BizAgent a, bool morning)
        {
            var was = hush; hush = new List<string>();
            try
            {
                if (a.sector == "property") { AgentProperty(a); return; }
                var all = InSector(a.sector).FindAll(b => !b.mine);
                foreach (var b in all)
                {
                    var d = DefOf(b);
                    AgentDecides(a, b, d);
                    AgentStaff(a, b, d, all);
                    AgentPrices(a, b, d);
                    AgentRival(a, b, d);
                    if (d.Special != null) AgentFlag(a, b, d);
                }
                foreach (var s in SideIn(a.sector)) s.Work?.Invoke(this, a);
                AgentGrows(a, all);
            }
            finally { hush = was; }
        }

        /// Money an agent may use for running costs: what you have, down to a cushion.
        bool AgentCan(int cost) => cost <= 0 || Save.money - cost >= 2000;

        // ---------- Decisions ----------

        // The option a sensible manager picks for the everyday surprises (LifeCeo.EventOf), best first.
        static readonly int[][] Sensible = { new[] { 0, 1 }, new[] { 0, 1, 2 }, new[] { 0 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { 0, 2 }, new[] { 0 }, new[] { 0, 1 }, new[] { 0, 2 }, new[] { 0, 1 } };

        /// What an option says it costs ("Rent a generator · $800").
        static int CostIn(string label)
        {
            int at = label.IndexOf('$'), v = 0; if (at < 0) return 0;
            for (int i = at + 1; i < label.Length && (char.IsDigit(label[i]) || label[i] == ','); i++) if (label[i] != ',') v = v * 10 + (label[i] - '0');
            return v;
        }

        void AgentDecides(BizAgent a, BizState b, BizDef d)
        {
            if (b.evt >= 0)
            {
                // Asked as if there were no after-dark life, the crooked choices have no odds at all.
                bool deal = Save.dealOn; Save.dealOn = false; BizEvent ev;
                try { ev = EventOf(b, d, b.evt); } finally { Save.dealOn = deal; }
                bool own = b.evt >= 8 && Array.IndexOf(PineBiz, d.Id) >= 0;
                int pick = -1;
                if (!own && b.evt < Sensible.Length) foreach (int k in Sensible[b.evt]) if (k < ev.Options.Length && ev.Options[k].odds > 0 && AgentCan(CostIn(ev.Options[k].label))) { pick = k; break; }
                if (pick < 0) for (int k = 0; k < ev.Options.Length; k++) if (ev.Options[k].odds > 0 && AgentCan(CostIn(ev.Options[k].label)) && (pick < 0 || ev.Options[k].odds > ev.Options[pick].odds)) pick = k;
                if (pick >= 0)
                {
                    var o = ev.Options[pick];
                    int odds = o.odds >= 100 ? 100 : Mathf.Min(98, o.odds + Mathf.RoundToInt((100 - o.odds) * a.calm * 0.05f));
                    int said = hush.Count;
                    b.evt = -1;
                    o.result(this, b, UnityEngine.Random.Range(0, 100) < odds);
                    string how = hush.Count > said ? hush[hush.Count - 1] : o.label;
                    if (how.StartsWith(d.Name + ": ")) how = how.Substring(d.Name.Length + 2);
                    AgentLog(a, b.id, ChoiceIcon(o.label), ev.Title + ". " + how);
                    a.calls++;
                }
            }
            if (b.report < 0) return;
            float gain = Margin(b, d) * Mathf.Min(b.lastCustomers, Mathf.Max(0, Capacity(b, d) - b.lastCustomers)), mood = 0;
            foreach (var w in b.staff) mood += w.morale; if (b.staff.Count > 0) mood /= b.staff.Count;
            int fix = Mathf.Max(3000, d.Price / 20), r = b.report; bool yes = false;
            switch (r)
            {
                case 0: yes = Mathf.Min(gain, Margin(b, d) * b.lastCustomers * 0.12f) > 300 && AgentCan(1750); break;
                case 1: yes = mood < 55; break;
                case 2: yes = b.stars < 4 && a.fund >= fix && Save.money - 2000 >= fix; if (yes) a.fund -= fix; break;
                case 3: yes = Mathf.Min(gain, Margin(b, d) * b.lastCustomers * 0.1f) > 150 && AgentCan(1400); break;
                case 4: yes = b.rival > 0.55f; break;
            }
            ApplyReport(b, yes);
            AgentLog(a, b.id, yes ? new[] { "spiral-calendar", "money-bag", "wrench", "glowing-star", "crossed-swords" }[r] : "clipboard", yes ? new[] { "Opened longer this week", "Gave the team a raise", "Renovated the place", "Started a loyalty program", "Went after " + d.Rival }[r] : "Read the weekly report and kept things steady");
            a.calls++;
        }

        /// What's left of one customer's money after the goods.
        float Margin(BizState b, BizDef d) => Mathf.Max(0, Ticket(b, d) * StaffGrowth.Upsell(b) - CostShare(b, d));

        // ---------- People ----------

        void AgentStaff(BizAgent a, BizState b, BizDef d, List<BizState> all)
        {
            // Everyone gets what they ask for, and somebody is in charge of the floor.
            int raised = 0;
            foreach (var w in b.staff) if (w.wage < w.ask) { w.wage = w.ask; w.morale = Mathf.Min(100, w.morale + 6); raised++; }
            if (raised > 0) AgentLog(a, b.id, "money-with-wings", raised == 1 ? "Gave one person the raise they asked for" : "Gave " + raised + " people the raise they asked for");

            // Whoever has a hand in the register is found out sooner or later.
            var thief = b.staff.Find(w => w.honesty <= 3 && !w.manager);
            if (thief != null && b.staff.Count > 1 && UnityEngine.Random.Range(0, 100) < a.eye * 8)
            {
                b.staff.Remove(thief); var good = AgentPick(a, d, thief.role); b.staff.Add(good); a.hires++;
                AgentLog(a, b.id, "detective", "Caught " + thief.name + " skimming the register. " + good.name + " took the job");
            }

            // Enough hands: a full team, and more when customers are turned away and each new person pays for themselves.
            int most = 2 + a.style;
            for (int i = 0; i < most; i++)
            {
                int role = NeedsHand(b, d); if (role < 0) break;
                var from = all.Find(o => o != b && Spare(o, DefOf(o)));
                if (from != null && d.Special == null)
                {
                    var w = from.staff.FindLast(o => !o.manager); from.staff.Remove(w);
                    w.role = role; b.staff.Add(w);
                    AgentLog(a, b.id, "busts-in-silhouette", "Moved " + w.name + " over from " + DefOf(from).Name);
                    continue;
                }
                var p = AgentPick(a, d, role); b.staff.Add(p); a.hires++;
                AgentLog(a, b.id, "handshake", "Hired " + p.name + ", " + d.Roles[p.role].ToLower() + ", $" + p.wage + " a day");
            }

            if (b.staff.Count > 0 && !b.staff.Exists(w => w.manager))
            {
                BizWorker best = null; foreach (var w in b.staff) if (best == null || w.skill + w.charm > best.skill + best.charm) best = w;
                best.manager = true; best.wage += 60; best.ask = best.wage; best.morale = Mathf.Min(100, best.morale + 20);
                AgentLog(a, b.id, "crown", "Put " + best.name + " in charge of the floor");
            }

            // A tired team gets a dinner; now and then they learn something together.
            float mood = 0; foreach (var w in b.staff) mood += w.morale; if (b.staff.Count > 0) mood /= b.staff.Count;
            if (b.staff.Count > 0 && mood < 50 && AgentCan(b.staff.Count * 50))
            {
                Save.money -= b.staff.Count * 50; BizMorale(b, 14);
                AgentLog(a, b.id, "pizza", "Took the team out to dinner. They needed it");
            }
            int cost = StaffGrowth.WorkshopCost(d, b.staff.Count);
            if (a.style > 0 && b.staff.Count > 0 && b.workshopDay != Save.day && Save.day - b.workshopDay >= 7 && a.fund >= cost && AgentCan(cost))
            {
                Save.money -= cost; a.fund -= cost; b.workshopDay = Save.day;
                foreach (var o in b.staff) StaffGrowth.Learn(d, o, StaffGrowth.WorkshopPoints, Save.day);
                AgentLog(a, b.id, "graduation-cap", "Ran a workshop for the team");
            }
        }

        /// Someone honest, and better the sharper the agent's eye. Good at deals: they start for a little less.
        BizWorker AgentPick(BizAgent a, BizDef d, int role)
        {
            var rng = new System.Random(UnityEngine.Random.Range(0, int.MaxValue));
            var w = NewWorker(d, rng, role, Mathf.Min(8, 3 + a.eye / 3), Mathf.Min(10, 6 + a.eye / 2));
            w.honesty = rng.Next(6, 11); w.morale = 75; w.ask = Mathf.RoundToInt(w.ask * (1 - a.deal * 0.01f)); w.wage = w.ask;
            return w;
        }

        /// The role this place is short of, or -1 when it has the people it needs.
        int NeedsHand(BizState b, BizDef d)
        {
            int roles = Mathf.Max(1, d.Roles.Length - 1), n = b.staff.Count;
            // The role with the fewest people in it.
            int role = 0, few = int.MaxValue;
            for (int r = 0; r < roles; r++) { int c = b.staff.FindAll(w => w.role == r).Count; if (c < few) { few = c; role = r; } }
            if (d.Id == "logistics" && b.staff.FindAll(w => w.role == 0).Count < b.trucks) return 0;
            if (n < d.StartStaff) return role;
            if (d.Id == "lumen") return b.bugs > 60 && n < 12 ? 0 : -1;
            if (d.Special == "Bids" || d.Special == "Season") return -1;
            float margin = Margin(b, d), one = d.PerStaff * 1.05f, short_ = b.lastCustomers + b.lastLost - Capacity(b, d);
            // They have to bring in more than they cost.
            return short_ > one * 0.35f && Mathf.Min(short_, one) * margin > Ceo.Wage(d, 21) * 1.3f ? role : -1;
        }

        /// A place with clearly more people than it needs.
        bool Spare(BizState b, BizDef d) => d.Special == null && b.staff.Count > d.StartStaff && b.lastCustomers > 0 && Capacity(b, d) - d.PerStaff > (b.lastCustomers + b.lastLost) * 1.35f;

        // ---------- Prices, ads and the rival ----------

        void AgentPrices(BizAgent a, BizState b, BizDef d)
        {
            if (d.Items.Length == 0 || d.Id == "hawks" || b.lastCustomers + b.lastLost == 0) return;
            float cost = CostShare(b, d), fair = Ticket(b, d) / Mathf.Max(0.1f, PriceRatio(b, d));
            int now = Mathf.RoundToInt(PriceRatio(b, d) * 100), want = Sectors.BestPrice(fair, cost, b.lastLost > (b.lastCustomers + b.lastLost) * 0.15f);
            if (Mathf.Abs(now - want) >= 5)
            {
                for (int i = 0; i < b.prices.Length; i++) b.prices[i] = want;
                AgentLog(a, b.id, "money-bag", (want > now ? "Raised" : "Lowered") + " prices to " + want + "%");
            }
            float plain = (b.lastCustomers + b.lastLost) / (1 + Ceo.AdLift[b.ads]);
            int ads = Sectors.BestAds(plain, Capacity(b, d), Margin(b, d), i => i == 3 && E.Get("news") != null && b.id != "news" ? Ceo.AdCost[i] / 2 : Ceo.AdCost[i]);
            if (ads == b.ads) return;
            b.ads = ads;
            AgentLog(a, b.id, ads == 0 ? "cross-mark" : ads == 1 ? "mobile-phone" : ads == 2 ? "megaphone" : "television", ads == 0 ? "Stopped the ads, they cost more than they brought in" : "Advertising: " + (ads == 3 ? Ceo.AdNames[ads] : Ceo.AdNames[ads].ToLower()));
        }

        void AgentRival(BizAgent a, BizState b, BizDef d)
        {
            if (b.rival < 0.4f || Save.day - b.rivalHit < 3) return;
            int cost = Mathf.RoundToInt(Mathf.Max(2000, d.Price / 40) * (1 - a.deal * 0.02f));
            if (a.style > 0 && a.fund >= cost && AgentCan(cost))
            {
                bool ok = UnityEngine.Random.Range(0, 100) < 80 + a.deal;
                Save.money -= cost; a.fund -= cost; b.rivalHit = Save.day;
                b.rival = Mathf.Max(0, b.rival - (ok ? 0.2f : 0.05f)); if (ok) BizBoost(b, 15, 5);
                AgentLog(a, b.id, "megaphone", ok ? "An ad blitz pushed " + d.Rival + " back" : "Tried an ad blitz. " + d.Rival + " barely noticed");
            }
            else if (b.rival > 0.65f)
            {
                b.rivalHit = Save.day; BizBoost(b, -10, 7); b.rival = Mathf.Max(0, b.rival - 0.15f);
                AgentLog(a, b.id, "balance-scale", "Matched " + d.Rival + "'s prices for a week");
            }
        }

        // ---------- Growing ----------

        /// The cheapest thing left to build in the sector, again and again until this month's share is used up.
        void AgentGrows(BizAgent a, List<BizState> all)
        {
            for (int n = 0; n < 3; n++)
            {
                BizState at = null; SideBiz side = null; int what = -1, cost = int.MaxValue;
                foreach (var b in all)
                {
                    var d = DefOf(b);
                    for (int i = 0; i < d.Ups.Length; i++) if (!Has(b, i) && d.Ups[i].cost < cost && !AfterDark(d.Ups[i].what)) { at = b; what = i; cost = d.Ups[i].cost; }
                    if (b.locations < d.MaxLocations && d.LocationCost < cost && b.stars >= 3.5f) { at = b; what = -1; cost = d.LocationCost; }
                }
                foreach (var s in SideIn(a.sector)) { int c = s.GrowCost(this); if (c > 0 && c < cost) { side = s; cost = c; } }
                if (at == null && side == null || a.fund < cost || !AgentCan(cost)) return;
                if (side != null)
                {
                    Save.money -= cost; a.fund -= cost; side.Grow(this);
                    AgentLog(a, side.Key, "chart-increasing", "Took it up a level for $" + cost.ToString("N0"));
                    continue;
                }
                var def = DefOf(at);
                Save.money -= cost; a.fund -= cost;
                if (what < 0)
                {
                    at.locations++;
                    for (int i = 0; i < 2; i++) at.staff.Add(AgentPick(a, def, i));
                    a.hires += 2; AgentLog(a, at.id, "convenience-store", "Opened location " + at.locations + " for $" + cost.ToString("N0"));
                }
                else
                {
                    at.upgrades |= 1 << what; UpgradeBought(at, def, what);
                    AgentLog(a, at.id, "building-construction", "Built " + def.Ups[what].name + " for $" + cost.ToString("N0"));
                }
            }
        }

        static bool AfterDark(string what) => what.Contains("after-dark");

        // ---------- The flagships' own side ----------

        void AgentFlag(BizAgent a, BizState b, BizDef d)
        {
            switch (d.Id)
            {
                case "bank":
                {
                    int n = 0, sum = 0;
                    foreach (var l in LoanApps(b).ToArray())
                    {
                        if (l.quiet) continue;                       // street loans stay yours to decide
                        bool good = b.loanRate * l.days / 30f > l.risk * 1.1f;
                        if (good && b.capital - l.amount < 200000) continue;
                        E.loanApps.Remove(l);
                        if (!good) continue;
                        b.capital -= l.amount; l.rate = b.loanRate; b.loans.Add(l); n++; sum += l.amount;
                    }
                    if (n > 0) { a.calls += n; AgentLog(a, b.id, "handshake", "Approved " + n + (n == 1 ? " safe loan" : " safe loans") + ", $" + sum.ToString("N0") + " in all"); }
                    break;
                }
                case "logistics":
                {
                    var offers = ShipOffers(b); offers.Sort((x, y) => ((y.pay - y.cost) / (y.trucks * y.days)).CompareTo((x.pay - x.cost) / (x.trucks * x.days)));
                    int n = 0, pay = 0;
                    foreach (var j in offers.ToArray()) { if (j.pay <= j.cost || b.trucks - TrucksBusy(b) < j.trucks) continue; offers.Remove(j); b.jobs.Add(j); n++; pay += j.pay - j.cost; }
                    if (n > 0) { a.calls += n; AgentLog(a, b.id, "delivery-truck", "Took " + n + (n == 1 ? " contract" : " contracts") + " worth $" + pay.ToString("N0")); }
                    if (offers.Count > 0 && b.trucks - TrucksBusy(b) == 0 && b.trucks < 10 && a.fund >= 45000 && AgentCan(45000)) { Save.money -= 45000; a.fund -= 45000; b.trucks++; AgentLog(a, b.id, "delivery-truck", "Bought another truck. There's more work than trucks"); }
                    break;
                }
                case "keystone":
                {
                    int max = Has(b, 0) ? 3 : 2;
                    foreach (var j in Bids(b).ToArray())
                    {
                        if (b.jobs.Count >= max) break;
                        b.offers.Remove(j); a.calls++;
                        int win = Mathf.Clamp(85 - 25 - Mathf.RoundToInt(b.rival * 20) + (Has(b, 2) ? 10 : 0) + Mathf.RoundToInt((b.stars - 3) * 6) + a.deal, 5, 95);
                        if (UnityEngine.Random.Range(0, 100) >= win) { AgentLog(a, b.id, "cross-mark", d.Rival + " underbid us on the " + j.what); continue; }
                        j.pay = Mathf.RoundToInt(j.cost * 1.25f); b.jobs.Add(j);
                        AgentLog(a, b.id, "trophy", "Won the " + j.what + " bid, $" + (j.pay - j.cost).ToString("N0") + " profit");
                    }
                    break;
                }
                case "lumen":
                    if (b.sprintDay == Save.day) break;
                    b.sprintDay = Save.day;
                    if (b.bugs > 40) { b.bugs *= 0.4f; b.rating = Mathf.Min(5, b.rating + 0.1f); AgentLog(a, b.id, "bug", "Spent the day squashing bugs"); }
                    else if (b.hype < 60 && a.fund >= 5000 && AgentCan(5000)) { Save.money -= 5000; a.fund -= 5000; b.hype += 60; AgentLog(a, b.id, "megaphone", "Ran a launch campaign"); }
                    else { b.hype += 25; b.bugs += 20; b.users *= 1.04f; AgentLog(a, b.id, "sparkles", "Shipped a big feature"); }
                    break;
                case "hawks":
                {
                    if (b.roster.Count == 0) break;
                    var agents = FreeAgents(b); agents.Sort((x, y) => y.rating.CompareTo(x.rating));
                    b.roster.Sort((x, y) => y.rating.CompareTo(x.rating));
                    var star = agents.Count > 0 ? agents[0] : null; int bonus = star != null ? star.salary * 12 : 0;
                    if (star != null && star.rating > b.roster[Mathf.Min(4, b.roster.Count - 1)].rating && a.fund >= bonus && AgentCan(bonus))
                    {
                        Save.money -= bonus; a.fund -= bonus; agents.Remove(star); a.calls++;
                        if (b.roster.Count >= 13) { var out_ = b.roster[b.roster.Count - 1]; b.roster.Remove(out_); Save.money += out_.salary * 10; }
                        b.roster.Add(star); AgentLog(a, b.id, "basketball", "Signed " + star.name + ", rated " + star.rating);
                    }
                    else if (b.coach < 90 && a.fund >= 40000 && AgentCan(40000)) { Save.money -= 40000; a.fund -= 40000; b.coach += 8; AgentLog(a, b.id, "clipboard", "Brought in a better coaching staff"); }
                    break;
                }
                case "bolt":
                    if (b.locations < 2 || b.stars < 4.2f || b.franchises >= 12 || Save.day % 7 != 0) break;
                    b.franchises++; Save.money += 40000; a.calls++;
                    if (UnityEngine.Random.Range(0, 100) < 25 - a.deal) { b.stars = Mathf.Max(0.5f, b.stars - 0.3f); AgentLog(a, b.id, "handshake", "Sold a franchise, but it got a bad health grade"); }
                    else AgentLog(a, b.id, "handshake", "Sold a franchise for $40,000");
                    break;
            }
        }

        // ---------- Real estate ----------

        /// Fixes what's broken, collects what's owed, shows the empty flats and fills the empty floors at the going rate.
        void AgentProperty(BizAgent a)
        {
            if (R.apts)
            {
                int fixes = 0, got = 0, shown = 0;
                foreach (var u in R.units)
                {
                    if (u.kind == 1 && u.fix >= 0 && AgentCan(80)) { Save.money -= 80; u.fix = -1; u.mood = Mathf.Min(100, u.mood + 20); fixes++; }
                    if (u.kind == 1 && u.owed > 0 && UnityEngine.Random.Range(0, 100) < 60 + a.deal * 3) { Save.money += u.owed; got += u.owed; u.owed = 0; }
                    if (u.kind == 0 && u.shown != Save.day && shown < 2 + a.eye / 2) { u.shown = Save.day; shown++; }
                }
                if (fixes > 0) { a.calls += fixes; AgentLog(a, "tower", "wrench", "Fixed " + fixes + (fixes == 1 ? " thing" : " things") + " tenants reported"); }
                if (got > 0) AgentLog(a, "tower", "money-bag", "Collected $" + got.ToString("N0") + " in late rent");
                if (shown > 0) AgentLog(a, "tower", "key", "Showed " + shown + (shown == 1 ? " empty flat. It fills" : " empty flats. They fill") + " by tomorrow");
            }
            if (!R.office) return;
            foreach (var l in R.leases) if (!l.front && l.owed > 0 && UnityEngine.Random.Range(0, 100) < 60 + a.deal * 3) { Save.money += l.owed; AgentLog(a, "halden", "money-bag", "Collected $" + l.owed.ToString("N0") + " from " + Companies[l.co].name); l.owed = 0; }
            foreach (var p in Prospects())
            {
                var free = new List<int>(); foreach (var f in OfficeFloors) if (LeaseOn(f) == null) free.Add(f);
                if (free.Count == 0) break;
                if (Walked(p.co)) continue;
                if (p.likesHigh) free.Reverse();
                int n = Mathf.Min(p.floors, free.Count), rent = 0;
                for (int i = 0; i < n; i++)
                {
                    int f = free[i]; rent = Mathf.RoundToInt(Mathf.Min(p.budget, OfficeMarket(f) * Prestige(OfficeOcc) * (0.92f + a.deal * 0.012f)) / 10f) * 10;
                    R.leases.Add(new OfficeLease { floor = f, co = p.co, rent = rent, days = p.prefTerm, term = p.prefTerm, esc = 3, deposit = rent * 5, rel = 65 });
                    R.staged &= ~(1 << f);
                }
                a.calls++; AgentLog(a, "halden", "office-building", "Leased " + (n == 1 ? "a floor" : n + " floors") + " to " + Companies[p.co].name + " at $" + rent.ToString("N0") + " a day");
            }
        }
    }
}
