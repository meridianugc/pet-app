using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The 20 Silver Bay businesses and the CEO Desk that runs them. Every business has named
    /// workers with skills and morale, prices per item, a supplier, ads, a named rival across
    /// town, surprise events with the odds shown, a weekly board report with one big call,
    /// upgrades and more locations, and a daily cap on how much dirty cash it can clean.
    /// The six flagships also have their own deep side (loans, contracts, product, season,
    /// franchise, bids) in LifeCeoFlag.cs.
    public partial class Life
    {
        EmpireSave E => Save.empire;
        readonly Dictionary<string, Workplace> bizRooms = new Dictionary<string, Workplace>();
        string bizIn;

        // ---------- Setup ----------

        void SetUpCeo()
        {
            // Silver Bay buyers for bulk loads (the bridge and tunnel connect it by road).
            AddMarket(new Market { Crew = "Port dockworkers", Place = "the Silver Bay port", City = "Silver Bay", At = new Vector3(1012, 0, -340), Premium = 0.87f, Likes = Crystal, Coast = true });
            AddMarket(new Market { Crew = "Exchange Ave traders", Place = "the Financial District", City = "Silver Bay", At = new Vector3(1236, 0, 190), Premium = 0.97f, Likes = Velvet });
            AddMarket(new Market { Crew = "Arena District promoters", Place = "the Arena District", City = "Silver Bay", At = new Vector3(1425, 0, -283), Premium = 0.92f, Likes = Halo });
            foreach (var site in Town.BaySites) if (site.Door != Vector3.zero) MakeBizDoor(site, Town.transform);
        }

        /// A business's front door: walk in, run it, buy it, read about it.
        void MakeBizDoor(Town.BizSite site, Transform parent)
        {
            var d = Ceo.Def(site.Id);
            if (d == null) return;
            var door = new GameObject(d.Name + " entrance");
            door.transform.SetParent(parent, false);
            door.transform.position = site.Door;
            door.transform.rotation = Quaternion.Euler(0, site.Face + 180, 0);
            var t = door.AddComponent<Thing>();
            t.Id = "biz-" + d.Id; t.Title = d.Name;
            t.Stand = site.Stand; t.Face = site.Face;
            var box = door.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1.3f, 0.3f); box.size = new Vector3(2.6f, 2.7f, 1.4f);
            string id = d.Id;
            t.Add(new Act { Name = "Go inside", Minutes = 1, Blocked = s => s.wanted > 0 ? "Not with the police after you" : null, OnDone = l => l.EnterBiz(id) });
            t.Add(new Act { Name = "Run the business", Minutes = 0, Blocked = s => s.empire.Get(id) == null ? "You don't own it yet" : null, OnDone = l => l.OpenCeo(id) });
            t.Add(new Act
            {
                Name = "Buy " + d.Name + " · $" + d.Price.ToString("N0"), Minutes = 5, Line = "I'd like to make an offer on this place.",
                Blocked = s => s.empire.Get(id) != null ? "It's yours" : !CanBuy(s, d.Price) ? ShortBy(s, d.Price) : null,
                OnDone = l => l.BuyBiz(id),
            });
            t.Add(new Act { Name = "About this place", Minutes = 0, OnDone = l => l.OpenBizAbout(id) });
            if (id == "hawks") t.Add(new Act { Name = "Go to the game · $45", Minutes = 120, Cost = 45, Main = Need.Fun, Gain = 45, Also = new[] { (Need.Social, 20f) }, Line = "Let's go Hawks!", Blocked = s => !HawksGameTonight(s) ? "No game tonight. Games are every other night at 7 PM" : null, OnDone = l => l.WatchHawks() });
        }

        public static int EmpireCount(LifeSave s) => s.empire.owned.Count;
        /// Every 5 businesses you own adds 5% to all of them.
        public static float EmpireBonus(LifeSave s) => 1 + 0.05f * (EmpireCount(s) / 5);

        // ---------- Buying ----------

        void BuyBiz(string id)
        {
            var d = Ceo.Def(id);
            if (d == null || E.Get(id) != null) return;
            if (!CanBuy(Save, d.Price)) { Toast(ShortBy(Save, d.Price), true); return; }
            PayBusiness(d.Price, d.Name);
            var b = new BizState { id = id, bought = Save.day, visit = Save.day, week = Save.day };
            b.prices = new int[d.Items.Length];
            for (int i = 0; i < b.prices.Length; i++) b.prices[i] = 100;
            var rng = new System.Random(Save.day * 31 + id.GetHashCode());
            for (int i = 0; i < d.StartStaff; i++) b.staff.Add(NewWorker(d, rng, i < d.Roles.Length - 1 ? i % (d.Roles.Length - 1) : 0, 4, 7));
            b.stars = d.Tier == 0 ? 2.8f : 3.2f;
            FlagStart(b, d, rng);
            E.owned.Add(b);
            if (E.paidDay < 0) E.paidDay = Save.day;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Shapes.Hex(Town.Site(id)?.Color ?? "#FFD166"));
            Hud.OpenModal(d.Name + " is yours", new Vector2(980, 520), out var body);
            var text = Ui.Label("Text", body, d.Boss + " hands you the keys.\n\n\"" + BossHello(d) + "\"\n\nRun it from the CEO Desk inside, or from the Empire app on your phone. It cleans up to $" + d.Clean.ToString("N0") + " of dirty cash a day." + (EmpireCount(Save) % 5 == 0 ? "\n\nEmpire bonus: you own " + EmpireCount(Save) + " businesses, so every one of them earns " + Mathf.RoundToInt((EmpireBonus(Save) - 1) * 100) + "% more." : ""), 24, Color.white, false, TextAnchor.UpperLeft);
            Ui.Stretch(text.rectTransform, 0, 0, 0, 90);
            var ok = Hud.Pill(body, "Open the CEO Desk", Hud.Mint, Hud.Ink, 24, () => { Hud.CloseModal(); OpenCeo(id); });
            Ui.Place((RectTransform)ok.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(320, 70));
            if (!Shooting) Save.Write();
        }

        static string BossHello(BizDef d) => d.Tier == 0
            ? "It's a big operation and it's been run badly. Give me good people and smart calls and we'll own this town."
            : d.Tier == 1 ? "We've got regulars and a rival who wants us gone. Let's show them." : "Folks love this place. Keep it cozy and they'll keep coming back.";

        BizWorker NewWorker(BizDef d, System.Random rng, int role, int lo, int hi)
        {
            var w = new BizWorker
            {
                name = Ceo.Name(rng), role = Mathf.Clamp(role, 0, d.Roles.Length - 1),
                skill = rng.Next(lo, hi + 1), speed = rng.Next(lo, hi + 1), charm = rng.Next(lo, hi + 1), honesty = rng.Next(2, 11),
                morale = 60 + rng.Next(25), model = rng.Next(1000), level = 1,
            };
            w.ask = WageFor(d, w);
            w.wage = w.ask;
            return w;
        }

        static int WageFor(BizDef d, BizWorker w) => Ceo.Wage(d, w.skill + w.speed + w.charm);

        // ---------- A day of business ----------

        void CeoNewDay()
        {
            if (E.owned.Count == 0 || E.paidDay == Save.day) return;
            E.paidDay = Save.day;
            int total = 0, washed = 0;
            var notes = new List<string>();
            grew = 0; grewBest = null;
            foreach (var b in E.owned)
            {
                var d = Ceo.Def(b.id);
                if (d == null) continue;
                var rng = new System.Random(Save.day * 131 + b.id.GetHashCode());
                int profit = RunDay(b, d, rng, notes, out int w);
                total += profit; washed += w;
                MaybeEvent(b, d, rng);
                if (Save.day - b.week >= 7) { b.week = Save.day; b.report = rng.Next(Reports.Length); AddMessage("bizreport-" + b.id, d.Boss, "Weekly report for " + d.Name + " is ready: " + Money(b.weekRev) + " this week. One big call needs you.", "Read the report", () => { Hud.CloseModal(); OpenCeo(b.id, 0); }, () => b.report >= 0, null); b.weekRev = 0; }
            }
            E.lastTotal = total; E.total += total; E.lastWashed = washed;
            Save.money += total;
            string head = "Empire: " + Money(total) + " yesterday across " + E.owned.Count + (E.owned.Count == 1 ? " business" : " businesses") + (washed > 0 ? ", $" + washed.ToString("N0") + " cleaned" : "") + ".";
            Toast(head, total < 0);
            foreach (var n in notes) Toast(n);
            if (grew > 0) Toast((grew == 1 ? "" : grew + " of your staff leveled up. ") + grewBest.name + " at " + grewAt + " is now level " + grewBest.level + ", " + StaffGrowth.Title(grewBest.level) + ".");
        }

        // Who leveled up last night, for one line in the morning instead of one per person.
        int grew;
        BizWorker grewBest;
        string grewAt;

        float PriceRatio(BizState b, BizDef d)
        {
            if (d.Items.Length == 0 || b.prices.Length == 0) return 1;
            float sum = 0; foreach (var p in b.prices) sum += p; return sum / b.prices.Length / 100f;
        }

        public float Ticket(BizState b, BizDef d)
        {
            if (d.Items.Length == 0) return 0;
            float t = 0;
            for (int i = 0; i < d.Items.Length; i++) t += d.Items[i].price * (i < b.prices.Length ? b.prices[i] : 100) / 100f;
            float up = Has(b, 2) && (d.Id == "pawn" || d.Id == "golf" || d.Id == "spa") ? 1.1f : 1;
            return t / d.Items.Length * up;
        }

        float CostShare(BizState b, BizDef d)
        {
            if (d.Items.Length == 0) return 0;
            float t = 0;
            foreach (var it in d.Items) t += it.cost;
            float cut = (d.Id == "greenleaf" && Has(b, 0)) || (d.Id == "flowers" && Has(b, 0)) || (d.Id == "coffee" && Has(b, 0)) ? 0.78f : 1;
            return t / d.Items.Length * Ceo.SupplierCost[b.supplier] * cut;
        }

        public static bool Has(BizState b, int up) => (b.upgrades & (1 << up)) != 0;

        public float Capacity(BizState b, BizDef d)
        {
            float cap = 0;
            foreach (var w in b.staff)
                cap += d.PerStaff * (0.55f + w.skill * 0.06f + w.speed * 0.045f) * (0.55f + w.morale / 220f) * (w.level >= StaffGrowth.QuickHands ? 1.1f : 1);
            if (d.Id == "bolt" && Has(b, 1)) cap *= 1.1f;
            return cap;
        }

        public float StarsTarget(BizState b, BizDef d)
        {
            float skill = 5, morale = 60;
            if (b.staff.Count > 0) { skill = 0; morale = 0; foreach (var w in b.staff) { skill += (w.skill + w.charm) / 2f; morale += w.morale; } skill /= b.staff.Count; morale /= b.staff.Count; }
            float t = 3.0f + Ceo.SupplierStars[b.supplier] + (skill - 5) * 0.14f + (morale - 60) / 120f + StaffGrowth.LegendStars(b);
            float r = PriceRatio(b, d);
            if (r > 1.15f) t -= (r - 1.15f) * 3;
            if (r < 0.85f) t += (0.85f - r) * 1.2f;
            // Star upgrades.
            if ((d.Id == "records" && Has(b, 2)) || (d.Id == "pizza" && Has(b, 0)) || (d.Id == "gym" && Has(b, 2)) || (d.Id == "news" && Has(b, 1)) || (d.Id == "spa" && Has(b, 1)) || (d.Id == "pets" && Has(b, 0)) || (d.Id == "coffee" && Has(b, 2)) || (d.Id == "lumen" && Has(b, 1))
                || ((d.Id == "pier" || d.Id == "resort" || d.Id == "surf" || d.Id == "tiki" || d.Id == "air" || d.Id == "rideroll") && Has(b, 2)) || PineStar(b, d)) t += 0.4f;
            if (Save.day - b.visit > 4 && !b.staff.Exists(w => w.manager)) t -= 0.4f;     // nobody's minding the store
            return Mathf.Clamp(t, 0.5f, 5);
        }

        float DemandLift(BizState b, BizDef d)
        {
            float k = 1;
            void If(string id, int up, float v) { if (d.Id == id && Has(b, up)) k *= v; }
            If("bank", 1, 1.2f); If("bolt", 0, 1.15f); If("bolt", 2, 1.08f); If("records", 0, 1.15f); If("greenleaf", 1, 1.2f); If("brewery", 1, 1.15f);
            If("pawn", 0, 1.15f); If("gym", 0, 1.15f); If("gym", 1, 1.1f); If("pizza", 1, 1.2f); If("pizza", 2, 1.08f); If("news", 0, 1.2f); If("storage", 0, 1.2f);
            If("spa", 0, 1.15f); If("pets", 1, 1.15f); If("coffee", 1, 1.15f); If("golf", 0, 1.3f); If("karts", 0, 1.15f); If("karts", 1, 1.15f); If("hawks", 0, 1.1f);
            foreach (var beach in new[] { "pier", "resort", "surf", "tiki", "air", "rideroll" }) { If(beach, 0, 1.15f); If(beach, 1, 1.15f); }
            // The beach is busiest on sunny weekends.
            if (Array.IndexOf(new[] { "pier", "resort", "surf", "tiki", "air", "rideroll" }, d.Id) >= 0 && (Save.day % 7 == 0 || Save.day % 7 == 6)) k *= 1.12f;
            k *= PineLift(b, d);
            k *= FunLift(b, d);
            k *= AutoLift(b, d);
            k *= CasinoLift(b, d);
            k *= FieldLift(b, d);
            return k;
        }

        /// Customers come in, the staff serves who they can, money changes hands.
        int RunDay(BizState b, BizDef d, System.Random rng, List<string> notes, out int washed)
        {
            washed = 0;
            float r = PriceRatio(b, d);
            float priceMul = Mathf.Clamp(2f - r, 0.15f, 1.35f);
            bool weekend = Save.day % 7 == 0 || Save.day % 7 == 6;
            float demand = d.Base * (1 + 0.8f * (b.locations - 1)) * DemandLift(b, d)
                * (0.5f + b.stars * 0.13f) * (1 + Ceo.AdLift[b.ads]) * (1 - b.rival * 0.25f) * priceMul
                * (1 + b.boost / 100f) * (weekend ? 1.15f : 1) * (0.9f + (float)rng.NextDouble() * 0.2f) * EmpireBonus(Save);
            if (b.boostDays > 0 && --b.boostDays == 0) b.boost = 0;
            float cap = Capacity(b, d);
            float served = Mathf.Min(demand, cap);
            float lost = demand - served;
            float revenue = served * Ticket(b, d) * StaffGrowth.Upsell(b) + b.bonus;
            float cogs = served * CostShare(b, d);
            int wages = 0; foreach (var w in b.staff) wages += w.wage;
            int ads = Ceo.AdCost[b.ads];
            if (ads > 0 && b.ads == 3 && E.Get("news") != null && b.id != "news") ads /= 2;     // your own TV station
            float upkeep = d.Upkeep * b.locations;
            // Low-honesty workers skim the register.
            float stolen = 0;
            foreach (var w in b.staff) if (w.honesty <= 3 && rng.NextDouble() < 0.25) stolen += revenue * (0.02f + (float)rng.NextDouble() * 0.04f);
            float flag = FlagDay(b, d, rng, notes);
            int profit = Mathf.RoundToInt(revenue - cogs - wages - ads - upkeep - stolen + flag);
            b.bonus = 0;
            b.lastRev = Mathf.RoundToInt(revenue + Mathf.Max(0, flag));
            b.lastCustomers = Mathf.RoundToInt(served);
            b.lastLost = Mathf.RoundToInt(lost);
            b.lastProfit = profit; b.total += profit; b.weekRev += profit;
            b.history.Add(profit); if (b.history.Count > 14) b.history.RemoveAt(0);
            // Reputation drifts toward what the place deserves; a line out the door hurts.
            float lostShare = demand > 0 ? lost / demand : 0;
            b.stars = Mathf.Clamp(b.stars + (StarsTarget(b, d) - b.stars) * 0.18f - lostShare * 0.25f, 0.5f, 5);
            // Morale.
            float load = cap > 0 ? demand / cap : 2;
            for (int i = b.staff.Count - 1; i >= 0; i--)
            {
                var w = b.staff[i];
                w.days++;
                w.morale += w.wage >= w.ask ? 1 : -3;
                if (load > 1.2f) w.morale -= 3;
                if (load < 0.6f) w.morale -= 1;   // bored
                w.morale = Mathf.Clamp(w.morale, 0, 100);
                if (StaffGrowth.EndOfDay(b, d, w, load, Save.day) > 0)
                {
                    grew++;
                    if (grewBest == null || w.level > grewBest.level) { grewBest = w; grewAt = d.Name; }
                }
                if (w.morale < 20 && rng.NextDouble() < 0.35) { notes.Add(w.name + " quit " + d.Name + " (morale was " + w.morale + ")."); b.staff.RemoveAt(i); }
            }
            // The rival gets stronger when you're weak and weaker when you're great.
            b.rival = Mathf.Clamp01(b.rival + (b.stars < 3 ? 0.015f : b.stars > 4.2f ? -0.02f : 0.003f));
            if (rng.NextDouble() < 0.12) RivalMove(b, d, rng);
            // Laundering.
            if (Save.dealOn && Save.dirty > 0 && b.wash > 0)
            {
                int cap2 = d.Clean * (b.wash == 2 ? 2 : 1);
                if (d.Id == "bank" && Has(b, 2)) cap2 += 50000;
                if (d.Id == "pawn" && Has(b, 2)) cap2 += 3000;
                washed = Mathf.Min(Save.dirty, cap2);
                Save.dirty -= washed; Save.money += washed; Save.laundered += washed;
                Save.heat = Mathf.Min(100, Save.heat + 0.25f + (b.wash == 2 ? 0.6f : 0));
                b.lastWashed = washed;
                if (b.wash == 2 && rng.NextDouble() < 0.05)
                {
                    int fine = washed / 2;
                    Save.money -= fine; Save.heat = Mathf.Min(100, Save.heat + 12);
                    notes.Add("Tax auditors flagged " + d.Name + "'s books. Fine: $" + fine.ToString("N0") + ". Heat went up.");
                }
            }
            else b.lastWashed = 0;
            return profit;
        }

        void RivalMove(BizState b, BizDef d, System.Random rng)
        {
            b.rivalMove = Save.day;
            int k = rng.Next(4);
            if (k == 0) { b.boost = -12; b.boostDays = 4; b.rivalNews = d.Rival + " cut their prices. You're losing some customers this week."; }
            else if (k == 1 && b.staff.Count > 1)
            {
                var best = b.staff[0]; foreach (var w in b.staff) if (w.skill > best.skill && !w.manager) best = w;
                b.rivalNews = d.Rival + " is trying to poach " + best.name + ". A raise would keep them.";
                best.morale = Mathf.Max(0, best.morale - 25);
            }
            else if (k == 2) { b.boost = -8; b.boostDays = 3; b.rivalNews = d.Rival + " is running a big ad blitz."; }
            else { b.rival = Mathf.Min(1, b.rival + 0.08f); b.rivalNews = d.Rival + " opened a shiny new location nearby."; }
        }

        // ---------- Events ----------

        public class BizEvent
        {
            public string Title, Text;
            public (string label, int odds, Action<Life, BizState, bool> result)[] Options;
        }

        BizEvent EventOf(BizState b, BizDef d, int k)
        {
            if (k >= 8 && Array.IndexOf(PineBiz, d.Id) >= 0) return PineEvent(b, d, k);
            switch (k)
            {
                case 0: return new BizEvent
                {
                    Title = "Surprise inspection", Text = "An inspector walked in with a clipboard and wants to see everything. How clean is it really?",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Close an hour and deep-clean first · $800", 92, (l, x, ok) => { l.Save.money -= 800; if (ok) l.BizNote(x, 0.15f, 0, "Passed with flying colors."); else l.BizNote(x, -0.3f, -10, "Failed anyway. A fine and a bad grade on the door."); }),
                        ("Wing it", 55 + (int)(b.stars * 6), (l, x, ok) => { if (ok) l.BizNote(x, 0.05f, 0, "Passed."); else { l.Save.money -= 2500; l.BizNote(x, -0.5f, -15, "Failed: $2,500 fine and customers saw the notice."); } }),
                        ("Slip the inspector $2,000", Save.dealOn ? 80 : 0, (l, x, ok) => { l.Save.money -= 2000; if (ok) l.BizNote(x, 0.1f, 0, "\"Everything looks great.\" He pockets the envelope."); else { l.Save.heat = Mathf.Min(100, l.Save.heat + 10); l.BizNote(x, -0.4f, -10, "He reported the bribe. Heat went up and the place failed."); } }),
                    },
                };
                case 1: return new BizEvent
                {
                    Title = "A review went viral", Text = "A food and lifestyle creator with a million followers posted about " + d.Name + ". People are lining up.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Run a promo to ride the wave · $1,000", 85, (l, x, ok) => { l.Save.money -= 1000; l.BizBoost(x, ok ? 45 : 15, 4); l.BizNote(x, ok ? 0.3f : 0.1f, 5, ok ? "The promo blew up. Lines around the block." : "A decent bump."); }),
                        ("Bring in extra staff for the rush · $600", 90, (l, x, ok) => { l.Save.money -= 600; l.BizBoost(x, 30, 3); l.BizNote(x, 0.2f, 5, "Handled the rush."); }),
                        ("Enjoy it", 100, (l, x, ok) => { l.BizBoost(x, 20, 2); l.BizNote(x, 0.1f, 0, "A nice little bump."); }),
                    },
                };
                case 2: return new BizEvent
                {
                    Title = "Bad review", Text = "Someone posted a one-star rant about " + d.Name + " and it's getting shared.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Reply kindly and offer them a free visit", 75, (l, x, ok) => { l.BizNote(x, ok ? 0.1f : -0.15f, 0, ok ? "They updated it to five stars." : "They didn't reply. It blew over."); }),
                        ("Clap back in the comments", 30, (l, x, ok) => { l.BizNote(x, ok ? 0.2f : -0.5f, 0, ok ? "Your comeback went viral. People love you." : "That made it worse."); }),
                        ("Pay someone to bury it · $1,500", 85, (l, x, ok) => { l.Save.money -= 1500; l.BizNote(x, ok ? 0 : -0.3f, 0, ok ? "Gone." : "It got screenshotted anyway."); }),
                    },
                };
                case 3: return new BizEvent
                {
                    Title = "Staff drama", Text = "Two of your people at " + d.Name + " got into a shouting match on the floor. Everyone's tense.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Sit them down and sort it out", 70, (l, x, ok) => { l.BizMorale(x, ok ? 8 : -6); l.BizNote(x, 0, 0, ok ? "Handshakes all round." : "It's still awkward."); }),
                        ("Team dinner on you · $500", 90, (l, x, ok) => { l.Save.money -= 500; l.BizMorale(x, 12); l.BizNote(x, 0, 0, "Good food fixes a lot."); }),
                        ("Tell them to grow up", 40, (l, x, ok) => { l.BizMorale(x, ok ? 2 : -12); l.BizNote(x, 0, 0, ok ? "They got the message." : "Now everyone's mad at you."); }),
                    },
                };
                case 4: return new BizEvent
                {
                    Title = "Power cut", Text = "The whole block lost power at " + d.Name + ".",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Rent a generator · $800", 95, (l, x, ok) => { l.Save.money -= 800; l.BizNote(x, 0.05f, 0, "Open as usual. Customers noticed you stayed open."); }),
                        ("Close for the day", 100, (l, x, ok) => { l.BizBoost(x, -60, 1); l.BizNote(x, 0, 0, "Closed today."); }),
                    },
                };
                case 5: return new BizEvent
                {
                    Title = "Holiday rush", Text = "It's a holiday weekend and " + d.Name + " is going to be slammed.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Hire temps for the weekend · $700", 90, (l, x, ok) => { l.Save.money -= 700; l.BizBoost(x, 45, 2); l.BizNote(x, 0.1f, 0, "Packed and handled."); }),
                        ("Holiday prices: +20% for two days", 70, (l, x, ok) => { l.BizBoost(x, ok ? 30 : 10, 2); for (int i = 0; i < x.prices.Length; i++) x.prices[i] += 0; l.BizNote(x, ok ? 0 : -0.15f, 0, ok ? "People paid it happily." : "Some grumbling about prices."); }),
                        ("Run it like a normal day", 100, (l, x, ok) => { l.BizBoost(x, 25, 2); l.BizMorale(x, -6); l.BizNote(x, -0.1f, 0, "A long, hard weekend for the staff."); }),
                    },
                };
                case 6: return new BizEvent
                {
                    Title = "Robbery", Text = "A guy in a hoodie just robbed the register at " + d.Name + " and ran out the door.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Call the police and let insurance cover it", 100, (l, x, ok) => { l.Save.money -= 300; l.BizNote(x, 0, -4, "Insurance paid most of it. $300 deductible."); }),
                        ("Check the cameras and track him down", 50, (l, x, ok) => { if (ok) { l.Save.money += 1200; l.BizNote(x, 0.1f, 8, "You found him and got the money back, plus some."); } else l.BizNote(x, 0, -6, "He got away clean."); }),
                        ("Send your crew after him", Save.dealOn ? 80 : 0, (l, x, ok) => { if (ok) { l.Save.money += 2000; l.Save.heat = Mathf.Min(100, l.Save.heat + 4); l.BizNote(x, 0, 6, "Your crew brought it all back. Nobody robs you twice."); } else { l.Save.heat = Mathf.Min(100, l.Save.heat + 10); l.BizNote(x, 0, -6, "It got messy and the cops showed up."); } }),
                    },
                };
                case 7: return new BizEvent
                {
                    Title = "A celebrity walked in", Text = "A famous pro athlete is at " + d.Name + " right now, and everyone has their phones out.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("It's on the house", 90, (l, x, ok) => { l.Save.money -= 300; l.BizBoost(x, ok ? 30 : 10, 3); l.BizNote(x, ok ? 0.35f : 0.1f, 6, ok ? "They posted about it. You're the hot spot now." : "A nice photo for the wall."); }),
                        ("Ask for a photo for the wall", 80, (l, x, ok) => { l.BizNote(x, ok ? 0.2f : 0, 4, ok ? "Framed and hung by the door." : "They were in a rush."); }),
                        ("Treat them like anyone else", 100, (l, x, ok) => { l.BizNote(x, 0.05f, 0, "Cool and classy."); }),
                    },
                };
                case 8: return new BizEvent
                {
                    Title = "Supplier price hike", Text = "Your " + Ceo.SupplierNames[b.supplier].ToLower() + " supplier is raising prices 15% next week.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Negotiate", 55, (l, x, ok) => { if (ok) l.BizNote(x, 0, 0, "They backed down."); else { l.BizBoost(x, -6, 7); l.BizNote(x, 0, 0, "No deal: your margins get thinner this week."); } }),
                        ("Switch to a cheaper supplier", 100, (l, x, ok) => { x.supplier = Mathf.Max(0, x.supplier - 1); l.BizNote(x, 0, 0, "Switched to " + Ceo.SupplierNames[x.supplier] + "."); }),
                        ("Eat the cost", 100, (l, x, ok) => { l.Save.money -= 1000; l.BizNote(x, 0, 0, "Paid it. $1,000."); }),
                    },
                };
                default: return new BizEvent
                {
                    Title = d.Rival + " is poaching", Text = d.Rival + " offered your best worker at " + d.Name + " a job with more money.",
                    Options = new (string, int, Action<Life, BizState, bool>)[]
                    {
                        ("Counter with a 20% raise", 85, (l, x, ok) => { var w = l.BestWorker(x); if (w != null) { w.wage = Mathf.RoundToInt(w.wage * 1.2f); w.ask = Mathf.Max(w.ask, w.wage); w.morale = Mathf.Min(100, w.morale + (ok ? 25 : 5)); l.BizNote(x, 0, 0, ok ? w.name + " is staying." : w.name + " stays, but they're thinking about it."); } }),
                        ("Let them go", 100, (l, x, ok) => { var w = l.BestWorker(x); if (w != null) { x.staff.Remove(w); l.BizNote(x, -0.1f, -5, w.name + " left for " + l.DefOf(x).Rival + "."); } }),
                        ("Make " + d.Rival + " regret it", Save.dealOn ? 70 : 0, (l, x, ok) => { x.rival = Mathf.Max(0, x.rival - (ok ? 0.2f : 0.05f)); l.Save.heat = Mathf.Min(100, l.Save.heat + (ok ? 3 : 9)); l.BizNote(x, 0, 0, ok ? "Their new shop had a rough week. Your worker came back." : "It didn't go well. People are talking."); }),
                    },
                };
            }
        }

        const int EventKinds = 10;
        BizDef DefOf(BizState b) => Ceo.Def(b.id);
        BizWorker BestWorker(BizState b) { BizWorker best = null; foreach (var w in b.staff) if (best == null || w.skill + w.speed > best.skill + best.speed) best = w; return best; }

        void MaybeEvent(BizState b, BizDef d, System.Random rng)
        {
            if (b.evt >= 0 || rng.NextDouble() > 0.16) return;
            b.evt = rng.Next(EventKinds);
            if (b.evt == 6 && d.Id == "bank" && Has(b, 0) && rng.NextDouble() < 0.5) { b.evt = -1; return; }
            b.evtDay = Save.day;
            var ev = EventOf(b, d, b.evt);
            string id = b.id;
            AddMessage("bizevent-" + id, d.Boss, d.Name + ": " + ev.Title.ToLower() + ". " + ev.Text, "Decide", () => { Hud.CloseModal(); OpenBizEvent(id); }, () => E.Get(id) != null && E.Get(id).evt >= 0, null);
        }

        void BizNote(BizState b, float stars, int morale, string text)
        {
            b.stars = Mathf.Clamp(b.stars + stars, 0.5f, 5);
            if (morale != 0) BizMorale(b, morale);
            Toast(DefOf(b).Name + ": " + text, stars < 0 || morale < 0);
        }

        void BizMorale(BizState b, int m) { foreach (var w in b.staff) w.morale = Mathf.Clamp(w.morale + m, 0, 100); }
        void BizBoost(BizState b, int pct, int days) { b.boost = pct; b.boostDays = days; }

        void OpenBizEvent(string id)
        {
            var b = E.Get(id);
            if (b == null || b.evt < 0) { Toast("Nothing needs you there right now."); return; }
            var d = DefOf(b);
            var ev = EventOf(b, d, b.evt);
            var items = new List<RadialDial.Item>();
            foreach (var (label, odds, result) in ev.Options)
            {
                if (odds <= 0) continue;
                var opt = (label, odds, result);
                items.Add(new RadialDial.Item
                {
                    Label = label, Tag = odds + "%", Sub = odds + "% it goes well", Icon = ActIcons.Name(label) ?? "thinking-face",
                    Pick = () =>
                    {
                        bool ok = UnityEngine.Random.Range(0, 100) < opt.odds;
                        b.evt = -1;
                        opt.result(this, b, ok);
                        if (!Shooting) Save.Write();
                    }
                });
            }
            Hud.OpenDial(ev.Title, items, new RadialDial.Options { Text = d.Name + " · " + d.Boss + "\n\n" + ev.Text });
        }

        // ---------- Weekly report ----------

        static readonly (string title, string text, string a, string b)[] Reports =
        {
            ("Longer hours?", "Customers keep asking if you can open earlier and close later.", "Extend hours: +12% customers, +$250 a day in costs", "Keep the hours"),
            ("Raises?", "The team's been working hard. A raise would lift morale.", "Give everyone a 8% raise: +15 morale", "Hold wages for now"),
            ("Renovate?", "The place is looking tired. A refresh would make it shine.", "Renovate now: +0.4 stars", "Not this week"),
            ("Loyalty program?", "Regulars want points and perks.", "Start one: +10% customers for 2 weeks", "Skip it"),
            ("Price war?", "Your rival is weak right now. You could go after them hard.", "Undercut them for a week: rival -0.25, -10% income this week", "Stay put"),
        };

        void ApplyReport(BizState b, bool first)
        {
            var d = DefOf(b);
            int k = b.report;
            b.report = -1;
            if (!first) { Toast("Noted. Nothing changes this week."); return; }
            switch (k)
            {
                case 0: BizBoost(b, 12, 7); Save.money -= 250 * 7; Toast(d.Name + " is open longer this week."); break;
                case 1: foreach (var w in b.staff) { w.wage = Mathf.RoundToInt(w.wage * 1.08f); w.morale = Mathf.Min(100, w.morale + 15); } Toast("Raises went out. Smiles all round."); break;
                case 2: { int cost = Mathf.Max(3000, d.Price / 20); Spend(cost, "Renovation"); b.stars = Mathf.Min(5, b.stars + 0.4f); Toast(d.Name + " renovated for $" + cost.ToString("N0") + "."); break; }
                case 3: BizBoost(b, 10, 14); Save.money -= 200 * 7; Toast("The loyalty program launched."); break;
                case 4: b.rival = Mathf.Max(0, b.rival - 0.25f); BizBoost(b, -10, 7); Toast("Price war on. " + d.Rival + " is reeling."); break;
            }
        }

        // ---------- Visiting ----------

        void EnterBiz(string id)
        {
            var d = Ceo.Def(id);
            var site = Town.Site(id);
            if (d == null || site == null) return;
            if (!bizRooms.TryGetValue(id, out var room))
            {
                room = Ready("biz:" + id);
                bizRooms[id] = room;
                DressBizRoom(room, d);
            }
            bizIn = id;
            ShopIn = room;
            You.ResetAll();
            You.Grid = room.Grid;
            You.Place(room.Entry, 90);
            MochiAway = true;
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Bounds = room.Bounds;
            Rig.Focus = room.Center; Rig.Yaw = 0; Rig.Pitch = 46; Rig.Distance = 20;
            Rig.Snap();
            Rig.EnterRoom(50);
            Sfx("ui_open_002", 0.5f);
            var b = E.Get(id);
            if (b != null) b.visit = Save.day;
            if (Save.First("biz-" + id)) Toast(d.Name + ". " + (b != null ? "Your desk is in the back right corner." : "Talk to " + d.Boss + " to ask about buying it."));
        }

        void LeaveBiz()
        {
            var site = Town.Site(bizIn ?? "");
            bizIn = null;
            ShopIn = null;
            You.ResetAll();
            You.Grid = null;
            var at = site != null ? site.Stand : You.transform.position;
            You.Place(at, site != null ? site.Face + 180 : 0);
            Rig.Mode = CameraRig.View.Overview;
            Rig.Bounds = Town.CamBounds;
            Rig.Focus = at; Rig.Yaw = 0; Rig.Pitch = 42; Rig.Distance = 22;
            Rig.FollowTarget = You.transform;
            Rig.Snap();
        }

        /// Hooks up the room's things: the exit, your desk, your shift spot, the customer spot and the manager.
        void DressBizRoom(Workplace r, BizDef d)
        {
            string id = d.Id;
            r.Exit?.Add(new Act { Name = "Leave", Minutes = 0, OnDone = l => l.LeaveBiz() });
            if (r.St.TryGetValue("ceo", out var desk))
            {
                desk.Add(new Act { Name = "Run the business (CEO Desk)", Minutes = 0, Blocked = s => s.empire.Get(id) == null ? "Not your desk" : null, OnDone = l => l.OpenCeo(id) });
                desk.Add(new Act { Name = "Go over the books", Minutes = 30, Move = "Type", Trains = Skill.Business, Xp = 60, Line = "Let's see where the money goes.", Blocked = s => s.empire.Get(id) == null ? "Not your desk" : null, OnDone = l => { var b = l.E.Get(id); if (b != null) { b.visit = l.Save.day; b.stars = Mathf.Min(5, b.stars + 0.02f); } l.Toast("You found a few savings in the books."); } });
                desk.Add(new Act { Name = "Count the day's cash", Minutes = 20, Move = "Count", Blocked = s => s.empire.Get(id) == null ? "Not your desk" : null, Done = "All there. Probably." });
            }
            if (r.St.TryGetValue("work", out var work))
                work.Add(new Act { Name = d.Shift, Minutes = 60, Move = d.ShiftMove, Trains = Skill.Business, Xp = 40, Also = new[] { (Need.Energy, -6f) }, Line = "Let's get to work.", Blocked = s => s.empire.Get(id) == null ? "Only the owner works here" : null, OnDone = l => l.BizShift(id) });
            if (r.St.TryGetValue("buy", out var buy)) foreach (var a in CustomerActs(d)) buy.Add(a);
            if (r.Boss != null)
            {
                r.Boss.Title = d.Boss;
                r.Boss.Add(new Act { Name = "Talk to " + d.Boss.Split(' ')[0], Minutes = 3, Main = Need.Social, Gain = 30, OnDone = l => l.NpcLine(r.People["boss"], l.BossLine(id), 4.5f) });
                r.Boss.Add(new Act { Name = "Ask about buying the place", Minutes = 0, Blocked = s => s.empire.Get(id) != null ? "It's yours" : null, OnDone = l => l.OpenBizAbout(id) });
            }
            DressDesignRoom(r, d);
            DressHarborRoom(r, d);
            DressFunRoom(r, d);
            DressAutoRoom(r, d);
            DressCasinoRoom(r, d);
            DressFieldRoom(r, d);
        }

        IEnumerable<Act> CustomerActs(BizDef d)
        {
            switch (d.Room)
            {
                case "food": yield return new Act { Name = d.Id == "coffee" ? "Order a latte · $6" : d.Id == "pizza" ? "Order a slice · $4" : "Order a combo · $12", Minutes = 25, Cost = d.Id == "coffee" ? 6 : d.Id == "pizza" ? 4 : 12, Main = d.Id == "coffee" ? Need.Energy : Need.Hunger, Gain = 80, Prop = d.Id == "coffee" ? "mug" : "plate", Line = "One please!" }; break;
                case "taproom": yield return new Act { Name = "Order a pint · $8", Minutes = 20, Cost = 8, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Social, 20f) }, Prop = "mug", Line = "What's on tap?", OnDone = l => l.Sip(1) }; break;
                case "gym": yield return new Act { Name = "Work out · $15", Minutes = 60, Cost = 15, Anim = "punch", Trains = Skill.Fitness, Xp = 90, Also = new[] { (Need.Energy, -20f), (Need.Hygiene, -15f) }, Line = "Leg day." }; break;
                case "spa": yield return new Act { Name = "Get a massage · $110", Minutes = 50, Cost = 110, Main = Need.Energy, Gain = 60, Also = new[] { (Need.Fun, 30f), (Need.Hygiene, 20f) }, Line = "I need this." }; break;
                case "track": yield return new Act { Name = "Race a kart · $25", Minutes = 20, Cost = 25, Main = Need.Fun, Gain = 120, Trains = Skill.Driving, Xp = 60, Line = "Let's race!" }; break;
                case "club": yield return new Act { Name = "Play a round of golf · $120", Minutes = 120, Cost = 120, Main = Need.Fun, Gain = 40, Also = new[] { (Need.Social, 25f) }, Trains = Skill.Charisma, Xp = 30, Line = "Fore!" }; yield return new Act { Name = "Dinner at the club · $60", Minutes = 40, Cost = 60, Main = Need.Hunger, Gain = 120, Prop = "plate" }; break;
                case "arena": yield return new Act { Name = "Watch from the owner's seats", Minutes = 60, Pose = Pose.Sit, Main = Need.Fun, Gain = 50, Blocked = s => s.empire.Get("hawks") == null ? "Owners only" : null }; break;
                case "storage": yield return new Act { Name = "Rent a small unit · $14/day", Minutes = 5, Cost = 14, Line = "Just need somewhere to keep a few things.", Done = "Unit 104 is yours. It's just boxes. Probably." }; break;
                case "studio": yield return new Act { Name = "Record a song · $120", Minutes = 60, Cost = 120, Trains = Skill.Creativity, Xp = 80, Main = Need.Fun, Gain = 40, Line = "Let's lay down a track." }; break;
                case "newsroom": yield return new Act { Name = "Sit in on the broadcast", Minutes = 30, Main = Need.Fun, Gain = 30, Line = "Is this live?" }; break;
                case "bank": yield return new Act { Name = "Banking", Minutes = 0, App = true, OnDone = l => l.OpenBank() }; break;
                case "office": yield return new Act { Name = "Wait in the lobby", Minutes = 10, Pose = Pose.Sit, Main = Need.Energy, Gain = 10 }; break;
                default:
                    if (d.Id == "pawn") yield return new Act { Name = "Browse the cases", Minutes = 15, Main = Need.Fun, Gain = 20, Done = "A gold watch, three guitars and a sword. Classic." };
                    else if (d.Id == "flowers") yield return new Act { Name = "Buy a bouquet · $45", Minutes = 10, Cost = 45, Main = Need.Social, Gain = 40, Done = "Fresh flowers. Someone's going to smile." };
                    else if (d.Id == "pets") yield return new Act { Name = "Buy Mochi a treat · $15", Minutes = 10, Cost = 15, Done = "Mochi is going to love this." };
                    else if (d.Id == "greenleaf") yield return new Act { Name = "Browse the menu", Minutes = 10, Main = Need.Fun, Gain = 20, Done = "Twelve strains and a vape wall." };
                    else yield return new Act { Name = "Browse", Minutes = 15, Main = Need.Fun, Gain = 20 };
                    break;
            }
        }

        string BossLine(string id)
        {
            var d = Ceo.Def(id); var b = E.Get(id);
            if (b == null) return "Welcome to " + d.Name + ". If you're ever looking to buy, the owner wants $" + d.Price.ToString("N0") + ".";
            if (b.evt >= 0) return "Boss, we've got a situation. Check your desk.";
            if (b.report >= 0) return "The weekly report's on your desk. One big call to make.";
            if (b.lastLost > b.lastCustomers / 4) return "We turned away " + b.lastLost + " customers yesterday. We need more hands.";
            if (b.rival > 0.7f) return d.Rival + " is eating our lunch. We need to hit back.";
            if (b.stars > 4.3f) return "Best week we've ever had. People love this place.";
            return "Yesterday we did " + Money(b.lastProfit) + ". Steady.";
        }

        void BizShift(string id)
        {
            var b = E.Get(id); var d = Ceo.Def(id);
            if (b == null) return;
            int extra = Mathf.RoundToInt(Mathf.Max(200, d.Base * Ticket(b, d) * 0.06f));
            b.bonus += extra;
            b.visit = Save.day;
            b.stars = Mathf.Min(5, b.stars + 0.04f);
            BizMorale(b, 2);
            foreach (var w in b.staff) StaffGrowth.Learn(d, w, 2, Save.day);     // they pick things up working next to you
            Toast("You worked a shift at " + d.Name + ": +$" + extra.ToString("N0") + " in sales today, and the team liked seeing the boss on the floor.");
        }

        void OpenBizAbout(string id)
        {
            var d = Ceo.Def(id);
            bool own = E.Get(id) != null;
            Hud.OpenModal(d.Name, new Vector2(1000, 580), out var body);
            string tier = d.Tier == 0 ? "Flagship company" : d.Tier == 1 ? "Mid-size business" : "Cozy business";
            var tint = Shapes.Hex(Town.Site(id)?.Color ?? "#FFD166");
            Hud.ArtBand(body, Vector2.zero, new Vector2(330, 260), new Color(tint.r, tint.g, tint.b, 0.8f), BizArt(d), 200);
            var t = Ui.Label("Text", body, tier + " · " + d.Kind + (own ? " · yours" : "") + "\n\n" + d.Pitch, 21, Color.white, false, TextAnchor.UpperLeft);
            Hud.Fit(t, 14);
            Ui.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(350, 0), new Vector2(580, 150));
            PicStat(body, new Vector2(350, -158), new Vector2(186, 142), "money-bag", "$" + d.Price.ToString("N0"), Save.dealOn ? "Dirty cash +25%" : "Price", Hud.Gold);
            PicStat(body, new Vector2(546, -158), new Vector2(186, 142), "crossed-swords", d.Rival, "Rival");
            PicStat(body, new Vector2(742, -158), new Vector2(186, 142), "soap", "$" + d.Clean.ToString("N0"), "Cleans a day");
            if (!own)
            {
                var buy = Hud.Pill(body, "Buy · $" + d.Price.ToString("N0"), CanBuy(Save, d.Price) ? Hud.Mint : new Color(1, 1, 1, 0.1f), CanBuy(Save, d.Price) ? Hud.Ink : Hud.Muted, 23, () => { if (CanBuy(Save, d.Price)) { Hud.CloseModal(); BuyBiz(id); } else Toast("You need $" + d.Price.ToString("N0") + ".", true); });
                Ui.Place((RectTransform)buy.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(320, 68));
            }
            var go = Hud.Pill(body, "Go there", new Color(1, 1, 1, 0.14f), Color.white, 23, () => { Hud.CloseModal(); GoToSite(id); });
            Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(240, 68));
        }
    }
}
