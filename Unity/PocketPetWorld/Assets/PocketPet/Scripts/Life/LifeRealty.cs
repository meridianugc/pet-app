using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketPet
{
    /// Real estate: Halden Tower (25 floors of offices), The Vantage (25 floors of apartments)
    /// and the Service Row shops (car wash, laundromat, dry cleaners, diner, barber, tattoo).
    /// Buy outright or finance with 20% down. Every morning the rent comes in, the loan and
    /// upkeep go out, and the shops clean dirty cash. A fuller building pays more: tenants pay
    /// a premium to be in a building everyone wants to be in.
    public partial class Life
    {
        RealtySave R => Save.realty;

        public const int OfficePrice = 950000, AptsPrice = 720000;
        public const float DownShare = 0.2f, LoanDaily = 0.012f;
        public const int FloorSqft = 18000;

        /// Halden Tower's leasable floors. The rest are amenity, your own or black-hat floors.
        public static readonly int[] OfficeFloors = { 3, 4, 5, 6, 7, 9, 10, 11, 13, 14, 15, 17, 19, 20 };
        public const int AptFirst = 4, AptLast = 22, UnitsPerFloor = 4;

        public static readonly string[] HaldenFloorNames =
        {
            "", "Lobby", "Mail & loading", "", "", "", "", "", "Food court", "", "", "", "Fitness center", "", "", "", "Conference center", "",
            "Security & building ops", "", "", "Server room", "Trading floor", "Boiler room", "Executive floor", "Rooftop helipad",
        };
        public static readonly string[] VantageFloorNames =
        {
            "", "Lobby", "Pool, spa & gym", "Laundry & storage", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "",
            "Sky lounge", "Penthouse", "Rooftop pool",
        };

        /// Companies looking for space. style picks the office look: 0 law, 1 tech, 2 finance,
        /// 3 agency, 4 medical, 5 crypto, 6 architects, 7 logistics, 8 cubicles.
        public static readonly (string name, string field, bool big, int credit, int style, string color)[] Companies =
        {
            ("Northwind Capital", "Private equity", true, 0, 2, "#1F4E79"),
            ("Calder & Wynn LLP", "Law firm", true, 1, 0, "#6B3E26"),
            ("Orbit Labs", "Software", true, 2, 1, "#4F7CC7"),
            ("Granite Trust Bank", "Banking", true, 0, 2, "#2E5E3A"),
            ("Halcyon Health", "Medical billing", true, 1, 4, "#3FA8A0"),
            ("Summit Logistics", "Logistics", true, 2, 7, "#C8732B"),
            ("Redline Games", "Game studio", true, 2, 1, "#D9443A"),
            ("Kite Insurance", "Insurance", true, 1, 8, "#355C7D"),
            ("Lumen Agency", "Ad agency", false, 2, 3, "#E0A32E"),
            ("Ferro Architects", "Architecture", false, 1, 6, "#5B6478"),
            ("Paxton Coin", "Crypto exchange", false, 4, 5, "#8E6CDE"),
            ("Pixel & Pine", "Design studio", false, 3, 3, "#5BAA6E"),
            ("Two Rivers Accounting", "Accounting", false, 1, 8, "#2F4F6F"),
            ("Juniper Therapy", "Therapy practice", false, 2, 4, "#7FAF9B"),
            ("Nimbus AI", "AI startup", false, 3, 1, "#2EC5FF"),
            ("Quill Recruiting", "Recruiting", false, 3, 8, "#B05CC8"),
            ("Bolt Couriers", "Delivery startup", false, 4, 7, "#F2C14E"),
            ("Saffron Travel", "Travel agency", false, 3, 3, "#E5484D"),
        };
        public static readonly string[] CreditNames = { "AAA", "AA", "A", "BBB", "B" };
        public const string FrontName = "Pinnacle Holdings";

        /// The Service Row shops on Summit Street.
        public static readonly (string id, string name, string kind, int price, int daily, int clean, string color)[] Shops =
        {
            ("carwash", "Sudsy Car Wash", "Car wash", 140000, 650, 1500, "#2EC5FF"),
            ("laundromat", "Spin City Laundromat", "Laundromat", 85000, 380, 1200, "#8E6CDE"),
            ("drycleaners", "Pressed Dry Cleaners", "Dry cleaners", 95000, 420, 1200, "#3FA8A0"),
            ("diner", "Ruby Diner", "Diner", 120000, 560, 1000, "#B23A48"),
            ("barber", "Sharp Edge Barbers", "Barber shop", 60000, 300, 700, "#2F3542"),
            ("tattoo", "Iron & Ink Tattoo", "Tattoo studio", 75000, 380, 900, "#1B1B22"),
        };
        static readonly string[] Coming = { "Crown Hotel · 40 floors", "Skyline Parking Garage", "Dockside Warehouses" };

        public static readonly string[] Fixes = { "a leaky sink", "a dead heater", "a broken AC", "a dead fridge", "a jammed lock", "a clogged shower" };
        public static readonly string[] UnitKinds = { "Vacant", "Rented", "Grow room", "Stash unit", "Short-stay", "Card room", "Safe house" };
        static readonly string[] UnitPics = { "door", "key", "herb", "package", "bed", "joker", "detective" };
        public static readonly int[] UnitKindCost = { 0, 0, 8000, 3000, 4000, 12000, 6000 };
        public static readonly string[] AptTierNames = { "Budget", "Market", "Premium", "Luxury" };
        static readonly int[] AptTierRent = { 95, 140, 195, 260 };
        static readonly float[] AptTierFill = { 0.5f, 0.34f, 0.2f, 0.11f };
        public static readonly string[] ScreenNames = { "Anyone", "Standard", "Strict" };
        static readonly string[] Firsts = { "Maya", "Jordan", "Priya", "Luis", "Hana", "Derek", "Imani", "Theo", "Rosa", "Kenji", "Aisha", "Grant", "Nadia", "Owen", "Bea", "Marco", "Tessa", "Andre", "Lena", "Victor" };
        static readonly string[] Lasts = { "Park", "Reyes", "Okafor", "Novak", "Shah", "Brennan", "Castillo", "Ito", "Moss", "Varga", "Kim", "Duarte", "Fox", "Lund", "Abara", "Quinn" };
        public static string TenantName(int seed) => Firsts[Mathf.Abs(seed) % Firsts.Length] + " " + Lasts[Mathf.Abs(seed / 7) % Lasts.Length];

        // ---------- Numbers ----------

        public static int OfficeMarket(int floor) => 1050 + floor * 18;
        int AptMarket(int floor) => Mathf.RoundToInt(AptTierRent[R.aptTier] * (1 + floor * 0.01f));
        OfficeLease LeaseOn(int floor) => R.leases.Find(l => l.floor == floor);
        float OfficeOcc { get { int n = 0; foreach (var f in OfficeFloors) if (LeaseOn(f) != null) n++; return n / (float)OfficeFloors.Length; } }
        int AptRented { get { int n = 0; foreach (var u in R.units) if (u.kind == 1) n++; return n; } }
        int AptRentable { get { int n = 0; foreach (var u in R.units) if (u.kind <= 1) n++; return n; } }
        float AptOcc => AptRentable == 0 ? 1 : AptRented / (float)AptRentable;
        /// Tenants pay more to be in a building that's nearly full.
        static float Prestige(float occ) => 1 + 0.35f * occ * occ;
        AptUnit Unit(int floor, int slot) => R.units.Find(u => u.floor == floor && u.slot == slot);
        bool OwnsShop(string id) => R.biz.Contains(id);

        int RealtyCleanPerNight
        {
            get
            {
                int n = (R.office ? 3000 : 0) + (R.apts ? 2000 : 0);
                foreach (var s in Shops) if (OwnsShop(s.id)) n += s.clean;
                return n;
            }
        }

        // ---------- Buying ----------

        int Price(int tower) => tower == 0 ? OfficePrice : AptsPrice;
        int Down(int tower) => Save.vetTier >= 2 ? 0 : Mathf.RoundToInt(Price(tower) * DownShare);   // veterans' zero-down loans

        void BuyTower(int tower, bool finance)
        {
            bool owned = tower == 0 ? R.office : R.apts;
            if (owned) return;
            int pay = finance ? Down(tower) : Price(tower);
            if (finance && Save.credit < 600 && Save.vetTier < 2) { Toast("The bank wants a 600+ credit score to finance a tower. Yours is " + Save.credit + ".", true); return; }
            if (!CanBuy(Save, pay)) { Toast("You need $" + pay.ToString("N0") + (finance ? " for the down payment." : "."), true); return; }
            PayBusiness(pay, tower == 0 ? "Halden Tower" : "The Vantage");
            int loan = finance ? Price(tower) - pay : 0;
            if (tower == 0)
            {
                R.office = true; R.officeLoan = loan; R.officePay = Mathf.CeilToInt(loan * LoanDaily);
                SeedOfficeTenants();
            }
            else
            {
                R.apts = true; R.aptsLoan = loan; R.aptsPay = Mathf.CeilToInt(loan * LoanDaily);
                SeedUnits();
            }
            if (R.paidDay < 0) R.paidDay = Save.day;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Hud.Gold);
            Toast(tower == 0
                ? "Halden Tower is yours! " + R.leases.Count + " floors already have tenants. Lease the rest from your office on 24."
                : "The Vantage is yours! " + AptRented + " of " + R.units.Count + " units are rented. The penthouse on 24 is yours too.");
            JustBought(tower == 0 ? "halden" : "tower");
            RealtyPins();
        }

        /// The seller hands over the tenants already in the building.
        void SeedOfficeTenants()
        {
            R.leases.Clear();
            var rng = new System.Random(Save.day * 17 + 5);
            var used = new HashSet<int>();
            foreach (var f in OfficeFloors)
            {
                if (rng.NextDouble() > 0.45) continue;
                int co;
                int tries = 0;
                do { co = 8 + rng.Next(Companies.Length - 8); } while (used.Contains(co) && ++tries < 20);
                used.Add(co);
                int rent = Mathf.RoundToInt(OfficeMarket(f) * (0.85f + (float)rng.NextDouble() * 0.15f) / 10f) * 10;
                R.leases.Add(new OfficeLease { floor = f, co = co, rent = rent, days = 6 + rng.Next(30), term = 30, esc = 2, net = false, rel = 55 + rng.Next(25) });
            }
        }

        void SeedUnits()
        {
            R.units.Clear();
            var rng = new System.Random(Save.day * 31 + 7);
            for (int f = AptFirst; f <= AptLast; f++)
                for (int s = 0; s < UnitsPerFloor; s++)
                {
                    var u = new AptUnit { floor = f, slot = s, who = rng.Next(10000) };
                    if (rng.NextDouble() < 0.6) { u.kind = 1; u.rent = Mathf.RoundToInt(AptMarket(f) * (0.9f + (float)rng.NextDouble() * 0.1f)); u.days = 3 + rng.Next(28); u.mood = 55 + rng.Next(35); }
                    R.units.Add(u);
                }
        }

        void BuyShop(string id)
        {
            var s = Array.Find(Shops, x => x.id == id);
            if (s.id == null || OwnsShop(id)) return;
            if (!CanBuy(Save, s.price)) { Toast(ShortBy(Save, s.price), true); return; }
            PayBusiness(s.price, s.name);
            R.biz.Add(id);
            if (R.paidDay < 0) R.paidDay = Save.day;
            Sfx("jingle_skill", 0.7f);
            Burst(You.Head, Hud.Gold);
            Toast(s.name + " is yours! It makes about $" + s.daily + " a day and cleans up to $" + s.clean.ToString("N0") + " of dirty cash a night.");
            JustBought(id);
            RealtyPins();
        }

        void PayLoan(int tower, int amount)
        {
            int left = tower == 0 ? R.officeLoan : R.aptsLoan;
            amount = Mathf.Min(amount, left);
            if (amount <= 0) return;
            if (!CanBuy(Save, amount)) { Toast(ShortBy(Save, amount), true); return; }
            Spend(amount, "Loan payment");
            if (tower == 0) { R.officeLoan -= amount; if (R.officeLoan <= 0) { R.officeLoan = 0; R.officePay = 0; } }
            else { R.aptsLoan -= amount; if (R.aptsLoan <= 0) { R.aptsLoan = 0; R.aptsPay = 0; } }
            Toast(left - amount <= 0 ? "Loan paid off! It's all yours." : "Paid $" + amount.ToString("N0") + " off the loan.");
        }

        // ---------- Every morning ----------

        /// Rent in, loans and upkeep out, leases tick down, tenants come and go.
        void RealtyNewDay()
        {
            if (!R.office && !R.apts && R.biz.Count == 0) return;
            if (R.paidDay == Save.day) return;
            R.paidDay = Save.day;
            if (R.walkedDay != Save.day) { R.walkedDay = Save.day; R.walked = 0; R.talks = 0; }
            var notes = new List<string>();
            int office = 0, apts = 0, biz = 0, dirtyIn = 0;
            var rng = new System.Random(Save.day * 97 + 13);

            if (R.office)
            {
                int rent = 0, upkeep = 1400;
                for (int i = R.leases.Count - 1; i >= 0; i--)
                {
                    var l = R.leases[i];
                    if (!l.net && !l.front) upkeep += 140;
                    if (l.front)
                    {
                        // Your shell company "pays rent" with dirty cash, and it comes back clean.
                        int wash = Mathf.Min(Save.dirty, 2500);
                        Save.dirty -= wash; rent += wash; Save.laundered += wash;
                        Save.heat = Mathf.Min(100, Save.heat + 0.4f);
                        continue;
                    }
                    if (l.free > 0) l.free--;
                    else
                    {
                        bool late = rng.NextDouble() < 0.015 + Companies[l.co].credit * 0.02;
                        if (late) l.owed += l.rent;
                        else
                        {
                            int cashPart = Mathf.RoundToInt(l.rent * l.cash / 100f);
                            rent += l.rent - cashPart;
                            if (cashPart > 0) { dirtyIn += cashPart; Save.heat = Mathf.Min(100, Save.heat + 0.15f); }
                        }
                    }
                    l.sinceEsc++;
                    if (l.esc > 0 && l.sinceEsc >= 30) { l.sinceEsc = 0; l.rent = Mathf.RoundToInt(l.rent * (1 + l.esc / 100f)); }
                    if (R.mining && rng.NextDouble() < 0.05) { l.rel -= 6; notes.Add(Companies[l.co].name + " complained their power bill spiked."); }
                    l.days--;
                    if (l.days <= 0)
                    {
                        float stay = 0.25f + l.rel / 140f - (l.owed > 0 ? 0.2f : 0);
                        if (rng.NextDouble() < stay)
                        {
                            l.days = l.term;
                            l.rent = Mathf.RoundToInt(l.rent * (1 + Mathf.Max(l.esc, 2) / 100f));
                            notes.Add(Companies[l.co].name + " renewed floor " + l.floor + " at $" + l.rent.ToString("N0") + "/day.");
                        }
                        else
                        {
                            rent += Mathf.Min(l.deposit, l.owed);
                            notes.Add(Companies[l.co].name + " moved out of floor " + l.floor + ".");
                            R.leases.RemoveAt(i);
                        }
                    }
                }
                foreach (var f in OfficeFloors) if (LeaseOn(f) == null) upkeep += 60;
                if (R.guard) upkeep += 200;
                if (R.broker) upkeep += 350;
                if (R.stalls) rent += 300;
                if (R.mining) { dirtyIn += 900; Save.heat = Mathf.Min(100, Save.heat + 0.3f); }
                if (R.callers > 0) { dirtyIn += R.callers * 260; Save.heat = Mathf.Min(100, Save.heat + R.callers * 0.5f); }
                office = rent - upkeep;
                R.lastOffice = office;
            }

            if (R.apts)
            {
                int rent = 0, upkeep = 900;
                float occ = AptOcc;
                foreach (var u in R.units)
                {
                    switch (u.kind)
                    {
                        case 0:
                        {
                            float p = AptTierFill[R.aptTier] * (1 + 0.6f * occ) * (R.concierge ? 1.15f : 1f) * (R.screening == 0 ? 1.25f : R.screening == 2 ? 0.75f : 1f);
                            if (u.shown >= 0 && Save.day - u.shown <= 1) p = 1;
                            if (rng.NextDouble() < p)
                            {
                                u.kind = 1; u.who = rng.Next(10000); u.rent = AptMarket(u.floor); u.days = 30; u.owed = 0; u.fix = -1; u.mood = 70; u.shown = -1;
                            }
                            break;
                        }
                        case 1:
                        {
                            upkeep += 25;
                            float lateP = R.screening == 0 ? 0.1f : R.screening == 2 ? 0.015f : 0.045f;
                            if (rng.NextDouble() < lateP) u.owed += u.rent; else rent += u.rent;
                            if (u.fix < 0 && rng.NextDouble() < 0.035) { u.fix = rng.Next(Fixes.Length); u.fixDays = 0; }
                            if (u.fix >= 0) { u.fixDays++; u.mood = Mathf.Max(0, u.mood - 8); }
                            u.days--;
                            if (u.days <= 0)
                            {
                                float stay = 0.3f + u.mood / 200f - R.aptTier * 0.04f - (u.owed > 0 ? 0.25f : 0);
                                if (rng.NextDouble() < stay) { u.days = 30; u.rent = Mathf.Max(u.rent, AptMarket(u.floor)); }
                                else { u.kind = 0; u.owed = 0; u.fix = -1; }
                            }
                            break;
                        }
                        case 2:   // grow room: product grows itself
                            Save.dealStock[0] += 6;
                            Save.heat = Mathf.Min(100, Save.heat + (R.concierge ? 0.15f : 0.35f));
                            break;
                        case 4:   // short-stay: cash guests every night
                            dirtyIn += 320;
                            break;
                        case 5:   // card room: a high-stakes game every night
                            dirtyIn += 650;
                            Save.heat = Mathf.Min(100, Save.heat + (R.concierge ? 0.2f : 0.5f));
                            break;
                    }
                }
                if (R.concierge) upkeep += 100;
                if (R.cages) rent += 150;
                apts = rent - upkeep;
                R.lastApts = apts;
            }

            foreach (var s in Shops) if (OwnsShop(s.id)) biz += Mathf.RoundToInt(s.daily * (0.85f + (float)rng.NextDouble() * 0.3f));
            R.lastBiz = biz;

            // Loans.
            int loanDue = Mathf.Min(R.officePay, R.officeLoan) + Mathf.Min(R.aptsPay, R.aptsLoan);
            int net = office + apts + biz;
            Save.money += net;
            R.total += net;
            if (dirtyIn > 0) { if (Save.dealOn) DirtyEarn(dirtyIn); else Save.money += dirtyIn; }
            if (loanDue > 0)
            {
                if (Save.money >= loanDue)
                {
                    Save.money -= loanDue;
                    R.officeLoan = Mathf.Max(0, R.officeLoan - Mathf.Min(R.officePay, R.officeLoan));
                    R.aptsLoan = Mathf.Max(0, R.aptsLoan - Mathf.Min(R.aptsPay, R.aptsLoan));
                    R.missed = 0;
                    if (R.officeLoan == 0) R.officePay = 0;
                    if (R.aptsLoan == 0) R.aptsPay = 0;
                }
                else
                {
                    R.missed++;
                    Save.credit = Mathf.Max(300, Save.credit - 12);
                    R.officeLoan += Mathf.RoundToInt(Mathf.Min(R.officePay, R.officeLoan) * 0.05f);
                    R.aptsLoan += Mathf.RoundToInt(Mathf.Min(R.aptsPay, R.aptsLoan) * 0.05f);
                    notes.Add("You missed the loan payment ($" + loanDue.ToString("N0") + "). Late fee added, credit down. " + (R.missed >= 7 ? "FINAL WARNING: the bank forecloses at 10 missed payments." : ""));
                    if (R.missed >= 10) Foreclose(notes);
                }
            }
            R.lastNet = net - loanDue;
            var head = new List<string>();
            if (R.office) head.Add("Halden " + Money(office));
            if (R.apts) head.Add("Vantage " + Money(apts));
            if (biz != 0) head.Add("shops " + Money(biz));
            if (loanDue > 0) head.Add("loans -$" + loanDue.ToString("N0"));
            if (dirtyIn > 0) head.Add("cash on the side $" + dirtyIn.ToString("N0"));
            string text = string.Join(", ", head) + ". " + string.Join(" ", notes);
            Notify("realty" + Save.day, "Realty report", text.Trim(), "Realty", () => OpenRealtyApp(), 6);
        }

        static string Money(int v) => (v >= 0 ? "+$" : "-$") + Mathf.Abs(v).ToString("N0");

        void Foreclose(List<string> notes)
        {
            // The bank takes the building with the biggest loan.
            bool office = R.office && (R.officeLoan >= R.aptsLoan || !R.apts);
            if (office) { R.office = false; R.officeLoan = 0; R.officePay = 0; R.leases.Clear(); }
            else { R.apts = false; R.aptsLoan = 0; R.aptsPay = 0; R.units.Clear(); }
            R.missed = 0;
            Save.credit = Mathf.Max(300, Save.credit - 80);
            notes.Add("The bank foreclosed on " + (office ? "Halden Tower" : "The Vantage") + ".");
            RealtyPins();
        }

        // ---------- Map pins ----------

        void RealtyPins()
        {
            if (Town == null) return;
            Town.Pins.RemoveAll(p => p.label == "Your tower" || p.label == "Your apartments" || p.label == "Your shops");
            if (R.office) Town.Pins.Add((new Vector2(Town.HaldenDoor.x, Town.HaldenDoor.z + 14), Shapes.Hex("#3DDC97"), "Your tower"));
            if (R.apts) Town.Pins.Add((new Vector2(Town.VantageDoor.x, Town.VantageDoor.z + 14), Shapes.Hex("#3DDC97"), "Your apartments"));
            if (R.biz.Count > 0) Town.Pins.Add((new Vector2(Town.RowCenter.x, Town.RowCenter.z), Shapes.Hex("#3DDC97"), "Your shops"));
        }

        // ---------- The Realty app ----------

        int realtyTab;

        public void OpenRealtyApp() => OpenRealtyApp(realtyTab);

        void OpenRealtyApp(int tab)
        {
            realtyTab = tab;
            Hud.OpenModal("Realty", new Vector2(1300, 700), out var body);
            var tabs = new[] { "Towers", "Shops", "Mine", "Beach", "Italia", "Sverige", "Cabins" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                var b = Hud.Pill(body, tabs[i], i == tab ? Hud.Gold : new Color(1, 1, 1, 0.1f), i == tab ? Hud.Ink : Color.white, 21, () => OpenRealtyApp(k));
                Ui.Place((RectTransform)b.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-70 - (tabs.Length - 1 - i) * 142, 76), new Vector2(136, 52));
            }
            var cash = Ui.Label("Cash", body, "Cash $" + Save.money.ToString("N0") + (Save.dealOn ? "  ·  dirty $" + Save.dirty.ToString("N0") + " (sellers take it at +25%)" : "") + "  ·  credit " + Save.credit, 19, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(cash.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(1240, 26));
            if (tab == 0) TowersTab(body);
            else if (tab == 1) ShopsTab(body);
            else if (tab == 3) BeachHomesTab(body);
            else if (tab == 4) ItalyHomesTab(body);
            else if (tab == 5) SwedenHomesTab(body);
            else if (tab == 6) PineCabinsTab(body);
            else PortfolioTab(body);
        }

        void TowersTab(RectTransform body)
        {
            for (int t = 0; t < 2; t++)
            {
                int tower = t;
                bool owned = t == 0 ? R.office : R.apts;
                var card = Hud.Card("Tower", body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(t * 627, -40), new Vector2(613, 528));
                var band = Ui.Panel("Band", card.transform, Shapes.Hex(t == 0 ? "#22324A" : "#E9E4DA"), false, 1.6f);
                Ui.Place(band.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(589, 112));
                // A little skyline drawing: the tower and its neighbors.
                for (int i = 0; i < 9; i++)
                {
                    float h = i == 4 ? 96 : 24 + ((i * 37) % 50);
                    var bar = Ui.Panel("B", band.transform, i == 4 ? Shapes.Hex(t == 0 ? "#9FD4FF" : "#C9A227") : new Color(t == 0 ? 1 : 0, t == 0 ? 1 : 0, t == 0 ? 1 : 0, 0.14f), false, 3f);
                    Ui.Place(bar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(150 + i * 34, 0), new Vector2(i == 4 ? 40 : 28, h));
                }
                var name = Ui.Label("Name", card.transform, t == 0 ? "Halden Tower" : "The Vantage", 30, Color.white, true, TextAnchor.UpperLeft);
                Ui.Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -134), new Vector2(570, 40));
                if (!owned)
                {
                    var perks = t == 0
                        ? new[] { ("briefcase", "14", "Office floors"), ("chart-increasing", "Trading", "Floor"), ("person-lifting-weights", "Gym", "Food court"), ("helicopter", "Helipad", "On the roof") }
                        : new[] { ("key", "76", "Apartments"), ("person-swimming", "Pools", "And a spa"), ("cocktail-glass", "Lounge", "In the sky"), ("crown", "Penthouse", "All yours") };
                    for (int i = 0; i < 4; i++) PicStat(card.transform, new Vector2(16 + i * 146, -180), new Vector2(140, 142), perks[i].Item1, perks[i].Item2, perks[i].Item3);
                    PicLine(card.transform, new Vector2(20, -334), 570, "money-bag", "$" + Price(t).ToString("N0") + "   or $" + Down(t).ToString("N0") + " down, $" + Mathf.CeilToInt((Price(t) - Down(t)) * LoanDaily).ToString("N0") + " a day", 20, Hud.Gold);
                }
                else
                {
                    int loan = t == 0 ? R.officeLoan : R.aptsLoan, pay = t == 0 ? R.officePay : R.aptsPay;
                    PicStat(card.transform, new Vector2(16, -180), new Vector2(140, 142), t == 0 ? "office-building" : "key", t == 0 ? R.leases.Count + "/" + OfficeFloors.Length : AptRented + "/" + AptRentable, t == 0 ? "Floors leased" : "Units rented");
                    PicStat(card.transform, new Vector2(162, -180), new Vector2(140, 142), "bar-chart", Mathf.RoundToInt((t == 0 ? OfficeOcc : AptOcc) * 100) + "%", "Full");
                    PicStat(card.transform, new Vector2(308, -180), new Vector2(140, 142), "money-bag", Money(t == 0 ? R.lastOffice : R.lastApts), "Yesterday", Hud.Gold);
                    PicStat(card.transform, new Vector2(454, -180), new Vector2(140, 142), loan > 0 ? "bank" : "check-mark-button", loan > 0 ? "$" + loan.ToString("N0") : "Paid", loan > 0 ? "Loan, $" + pay.ToString("N0") + "/day" : "No loan");
                }
                var buttons = new List<(string, bool, Action)>();
                if (!owned)
                {
                    buttons.Add(("Buy · $" + Price(t).ToString("N0"), CanBuy(Save, Price(t)), () => { Hud.CloseModal(); BuyTower(tower, false); }));
                    buttons.Add(("Finance · $" + Down(t).ToString("N0") + " down", CanBuy(Save, Down(t)) && (Save.credit >= 600 || Save.vetTier >= 2), () => { Hud.CloseModal(); BuyTower(tower, true); }));
                }
                else
                {
                    buttons.Add((t == 0 ? "Manage floors and leases" : "Manage units and rent", true, () => { if (tower == 0) OpenOfficeBooks(); else OpenAptBooks(); }));
                    if (t == 0) buttons.Add(("Prospects · " + Prospects().Count + " looking", true, () => OpenProspects()));
                    else buttons.Add(("Rent: " + AptTierNames[R.aptTier] + " · change", true, () => { R.aptTier = (R.aptTier + 1) % 4; OpenRealtyApp(0); }));
                }
                buttons.Add(("Go there", true, () => { Hud.CloseModal(); SetWaypoint(tower == 0 ? Town.HaldenStand : Town.VantageStand, tower == 0 ? "Halden Tower" : "The Vantage"); }));
                for (int i = 0; i < buttons.Count; i++)
                {
                    var (label, ok, click) = buttons[i];
                    bool primary = i == 0 && ok;
                    var b = Hud.Pill(card.transform, label, primary ? Hud.Mint : ok ? new Color(1, 1, 1, 0.14f) : new Color(1, 1, 1, 0.06f), primary ? Hud.Ink : ok ? Color.white : Hud.Muted, 20, () => { if (ok) click(); else Sfx("ui_error_004", 0.4f); });
                    Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14 + (i % 2) * 296, 14 + (i < 2 && buttons.Count > 2 ? 68 : 0)), new Vector2(290, 58));
                }
            }
        }

        void ShopsTab(RectTransform body)
        {
            for (int i = 0; i < Shops.Length + Coming.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var card = Hud.Card("Shop", body, new Color(1, 1, 1, i < Shops.Length ? 0.07f : 0.03f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 418, -40 - row * 178), new Vector2(406, 168));
                if (i >= Shops.Length)
                {
                    var cn = Ui.Label("Name", card.transform, Coming[i - Shops.Length], 22, Hud.Muted, true, TextAnchor.UpperLeft);
                    Ui.Place(cn.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -18), new Vector2(380, 30));
                    var cs = Ui.Label("Soon", card.transform, "Coming in the next build", 18, Hud.Muted, false, TextAnchor.UpperLeft);
                    Ui.Place(cs.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -54), new Vector2(380, 26));
                    continue;
                }
                var s = Shops[i];
                bool own = OwnsShop(s.id);
                ArtTile(card.transform, new Vector2(12, -12), 88, new Color(Shapes.Hex(s.color).r, Shapes.Hex(s.color).g, Shapes.Hex(s.color).b, 0.6f), PlaceArt(s.name, "Shops"), 72);
                var n = Ui.Label("Name", card.transform, s.name, 22, Color.white, true, TextAnchor.UpperLeft);
                Hud.Fit(n, 14);
                Ui.Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(112, -10), new Vector2(284, 28));
                PicLine(card.transform, new Vector2(110, -38), 284, "money-bag", own ? "Yours  ·  $" + s.daily + " a day" : "$" + s.price.ToString("N0") + "  ·  $" + s.daily + " a day", 17, Hud.Gold);
                PicLine(card.transform, new Vector2(110, -70), 284, "soap", "Cleans $" + s.clean.ToString("N0") + " a night", 17);
                string id = s.id;
                var buy = Hud.Pill(card.transform, own ? "Owned ✓" : "Buy", own ? new Color(1, 1, 1, 0.08f) : CanBuy(Save, s.price) ? Hud.Mint : new Color(1, 1, 1, 0.1f), own ? Hud.Muted : CanBuy(Save, s.price) ? Hud.Ink : Hud.Muted, 19, () => { if (!own && CanBuy(Save, Array.Find(Shops, x => x.id == id).price)) { BuyShop(id); OpenRealtyApp(1); } else if (!own) Toast("Not enough money.", true); });
                Ui.Place((RectTransform)buy.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 12), new Vector2(186, 50));
                var go = Hud.Pill(card.transform, "Go there", new Color(1, 1, 1, 0.12f), Color.white, 19, () => { Hud.CloseModal(); SetWaypoint(Town.ShopStand(id), Array.Find(Shops, x => x.id == id).name); });
                Ui.Place((RectTransform)go.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(206, 12), new Vector2(186, 50));
            }
        }

        void PortfolioTab(RectTransform body)
        {
            if (!R.office && !R.apts && R.biz.Count == 0)
            {
                Hud.Art(body, ActIcons.Art("office-building"), new Vector2(0, 40), 220);
                var none = Ui.Label("None", body, "Nothing here yet. Full towers pay the most.", 24, Hud.Muted, true);
                Ui.Place(none.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(900, 40));
            }
            float px = 0;
            void Block(string icon, string title, string big, string small, string color)
            {
                var card = Hud.Card(title, body, new Color(1, 1, 1, 0.07f));
                Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(px, -40), new Vector2(302, 268));
                Hud.ArtBand(card.transform, new Vector2(10, -10), new Vector2(282, 138), Shapes.Hex(color), ActIcons.Art(icon), 112);
                var n = Ui.Label("Name", card.transform, title, 21, Color.white, true);
                Ui.Place(n.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(286, 30));
                var b = Ui.Label("Big", card.transform, big, 28, Hud.Gold, true);
                Hud.Fit(b, 16);
                Ui.Place(b.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(286, 38));
                var s = Ui.Label("Small", card.transform, small, 16, Hud.Muted, true);
                Hud.Fit(s, 11);
                Ui.Place(s.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(286, 24));
                px += 312;
            }
            if (R.office) Block("office-building", "Halden Tower", Money(R.lastOffice), R.leases.Count + "/" + OfficeFloors.Length + " floors" + (R.officeLoan > 0 ? "  ·  loan $" + R.officeLoan.ToString("N0") : "  ·  paid off"), "#22324A");
            if (R.apts) Block("cityscape", "The Vantage", Money(R.lastApts), AptRented + "/" + AptRentable + " units" + (R.aptsLoan > 0 ? "  ·  loan $" + R.aptsLoan.ToString("N0") : "  ·  paid off"), "#A98B3D");
            if (R.biz.Count > 0) Block("convenience-store", "Shops", Money(R.lastBiz), R.biz.Count + (R.biz.Count == 1 ? " shop" : " shops") + "  ·  yesterday", "#3FA8A0");
            if (R.paidDay >= 0) Block("money-bag", "All of it", "$" + R.total.ToString("N0"), "Last morning " + Money(R.lastNet), "#2E7D5B");
            float ly = -326;
            if (R.biz.Count > 0)
            {
                float sx = 0;
                foreach (var s in Shops)
                    if (OwnsShop(s.id)) { ArtTile(body, new Vector2(sx, ly), 76, new Color(Shapes.Hex(s.color).r, Shapes.Hex(s.color).g, Shapes.Hex(s.color).b, 0.6f), PlaceArt(s.name, "Shops"), 60); sx += 86; }
                ly -= 90;
            }
            if (RealtyCleanPerNight > 0) { PicLine(body, new Vector2(0, ly), 620, "soap", "Cleans up to $" + RealtyCleanPerNight.ToString("N0") + " a night (10% fee)", 20); ly -= 36; }
            if (R.missed > 0) PicLine(body, new Vector2(0, ly), 620, "warning", R.missed + " missed loan payments (foreclosure at 10)", 20, Hud.Coral);
            int x = 0;
            var homes = Hud.Pill(body, "Your house, lots and villa  ›", new Color(1, 1, 1, 0.12f), Color.white, 20, () => OpenRealty());
            Ui.Place((RectTransform)homes.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(400, 62));
            if (R.officeLoan > 0)
            {
                int amt = Mathf.Min(R.officeLoan, 100000);
                var b = Hud.Pill(body, "Pay $" + amt.ToString("N0") + " on Halden", CanBuy(Save, amt) ? Hud.Mint : new Color(1, 1, 1, 0.08f), CanBuy(Save, amt) ? Hud.Ink : Hud.Muted, 20, () => { PayLoan(0, amt); OpenRealtyApp(2); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 0), new Vector2(400, 62)); x += 414;
            }
            if (R.aptsLoan > 0)
            {
                int amt = Mathf.Min(R.aptsLoan, 100000);
                var b = Hud.Pill(body, "Pay $" + amt.ToString("N0") + " on The Vantage", CanBuy(Save, amt) ? Hud.Mint : new Color(1, 1, 1, 0.08f), CanBuy(Save, amt) ? Hud.Ink : Hud.Muted, 20, () => { PayLoan(1, amt); OpenRealtyApp(2); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(x, 0), new Vector2(400, 62));
            }
        }

        // ---------- Scrolling lists ----------

        /// A vertical scrolling area filling the body above the bottom padding.
        static readonly Dictionary<string, ScrollRect> scrolls = new Dictionary<string, ScrollRect>();

        /// Tapping a button in a list redraws the whole panel. If the same list was still on screen
        /// a moment ago, the new one carries on from where you had scrolled to. A list you open
        /// fresh starts at the top.
        static void KeepScroll(ScrollRect scroll, string key)
        {
            // A destroyed panel lives until the end of the frame, so finding it here means a redraw.
            if (scrolls.TryGetValue(key, out var old) && old != null)
            {
                scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, old.content.anchoredPosition.y);
                scroll.velocity = old.velocity;
            }
            scrolls[key] = scroll;
        }

        RectTransform ScrollArea(RectTransform body, float top, float bottom, float height, [System.Runtime.CompilerServices.CallerMemberName] string key = "")
        {
            var view = Ui.Rect("Viewport", body);
            Ui.Stretch(view, 0, 0, top, bottom);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Rect("Content", view);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.viewport = view; scroll.content = content; scroll.scrollSensitivity = 30;
            Ui.Place(content, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1232, height));
            KeepScroll(scroll, key);
            return content;
        }

        // ---------- Office books ----------

        void OpenOfficeBooks()
        {
            Hud.OpenModal("Halden Tower · floors", new Vector2(1300, 700), out var body);
            // The building, floor by floor. Lit windows are leased; tap a floor to go up there.
            const float TW = 700;
            float fh = 498f / OfficeFloors.Length;
            for (int i = OfficeFloors.Length - 1, r = 0; i >= 0; i--, r++)
            {
                int f = OfficeFloors[i];
                var l = LeaseOn(f);
                var tint = l == null ? new Color(0.13f, 0.17f, 0.25f) : l.front ? Shapes.Hex("#3E2F5E") : Color.Lerp(Shapes.Hex(Companies[l.co].color), new Color(0.08f, 0.1f, 0.17f), 0.5f);
                var slab = Ui.Panel("Floor", body, tint, false, 6f);
                Ui.Place(slab.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -r * fh), new Vector2(TW, fh - 3));
                var no = Ui.Label("No", slab.transform, f.ToString(), 18, Hud.Gold, true);
                Ui.Place(no.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(40, 28));
                for (int k = 0; k < 9; k++)
                {
                    var win = Ui.Panel("Window", slab.transform, l != null ? new Color(1f, 0.87f, 0.55f, 0.9f) : new Color(1, 1, 1, 0.07f), false, 9f);
                    win.raycastTarget = false;
                    Ui.Place(win.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(50 + k * 22, 0), new Vector2(16, fh - 15));
                }
                if (l != null) { var pic = Hud.Art(slab.transform, l.front ? ActIcons.Art("detective") : FieldArt(Companies[l.co].field), Vector2.zero, fh - 6); pic.rectTransform.anchoredPosition = new Vector2(-TW / 2 + 268, 0); }
                var w = Ui.Label("Who", slab.transform, l == null ? "Vacant" + ((R.staged & (1 << f)) != 0 ? "  ·  staged" : "") : l.front ? FrontName : Companies[l.co].name, 17, l == null ? Hud.Muted : Color.white, true, TextAnchor.MiddleLeft);
                Hud.Fit(w, 11);
                Ui.Place(w.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(292, 0), new Vector2(208, 28));
                string money = l == null ? "$" + Mathf.RoundToInt(OfficeMarket(f) * Prestige(OfficeOcc)).ToString("N0") + " market" : l.front ? "cleans $2,500" : l.owed > 0 ? "owes $" + l.owed.ToString("N0") : "$" + l.rent.ToString("N0") + "  ·  " + l.days + " days";
                var m = Ui.Label("Money", slab.transform, money, 16, l != null && l.owed > 0 ? Color.white : l == null ? Hud.Muted : Hud.Gold, true, TextAnchor.MiddleRight);
                Hud.Fit(m, 11);
                Ui.Place(m.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(180, 28));
                int floor = f;
                slab.gameObject.AddComponent<Button>().onClick.AddListener(() => { Hud.CloseModal(); VisitFloor(0, floor); });
            }
            PicStat(body, new Vector2(TW + 24, 0), new Vector2(252, 238), "office-building", R.leases.Count + " / " + OfficeFloors.Length, "Floors leased");
            PicStat(body, new Vector2(TW + 288, 0), new Vector2(252, 238), "money-bag", Money(R.lastOffice), "Yesterday", Hud.Gold);
            PicStat(body, new Vector2(TW + 24, -250), new Vector2(252, 238), "bar-chart", "$" + OfficeMarket(10).ToString("N0"), "Market rent a floor");
            PicStat(body, new Vector2(TW + 288, -250), new Vector2(252, 238), "chart-increasing", "+" + Mathf.RoundToInt((Prestige(OfficeOcc) - 1) * 100) + "%", "Full-building bonus", Hud.Mint);
            var p = Hud.Pill(body, "Prospects · " + Prospects().Count + " looking", Hud.Mint, Hud.Ink, 21, () => OpenProspects());
            Ui.Place((RectTransform)p.transform, new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(360, 62));
            var back = Hud.Pill(body, "Back", new Color(1, 1, 1, 0.12f), Color.white, 21, () => OpenRealtyApp(0));
            Ui.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(200, 62));
        }

        // ---------- Apartment books ----------

        void OpenAptBooks()
        {
            Hud.OpenModal("The Vantage · units", new Vector2(1300, 700), out var body);
            int fixes = 0, late = 0, black = 0, owed = 0;
            foreach (var u in R.units) { if (u.fix >= 0 && u.kind == 1) fixes++; if (u.owed > 0) { late++; owed += u.owed; } if (u.kind >= 2) black++; }
            var sum = Ui.Label("Sum", body, "Rented " + AptRented + "/" + AptRentable + " (" + Mathf.RoundToInt(AptOcc * 100) + "%)  ·  " + fixes + " repair requests  ·  " + late + " late ($" + owed.ToString("N0") + ")" + (black > 0 ? "  ·  " + black + " private units" : ""), 20, Hud.Gold, true, TextAnchor.UpperLeft);
            Ui.Place(sum.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1240, 28));

            // Rent tier and screening.
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var b = Hud.Pill(body, AptTierNames[i] + " $" + Mathf.RoundToInt(AptTierRent[i] * 1.12f), R.aptTier == i ? Hud.Gold : new Color(1, 1, 1, 0.1f), R.aptTier == i ? Hud.Ink : Color.white, 18, () => { R.aptTier = k; OpenAptBooks(); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 158, -40), new Vector2(150, 50));
            }
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var b = Hud.Pill(body, ScreenNames[i], R.screening == i ? Hud.Gold : new Color(1, 1, 1, 0.1f), R.screening == i ? Hud.Ink : Color.white, 18, () => { R.screening = k; OpenAptBooks(); });
                Ui.Place((RectTransform)b.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(680 + i * 150, -40), new Vector2(142, 50));
            }
            var help = Ui.Label("Help", body, "Rent level (left): higher rent fills slower but pays more; Luxury needs a full, quiet building.  Screening (right): stricter means fewer late payers but slower to fill.", 16, Hud.Muted, false, TextAnchor.UpperLeft);
            Ui.Place(help.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -96), new Vector2(1240, 24));

            // One row per floor: four unit chips.
            int floors = AptLast - AptFirst + 1;
            var content = ScrollArea(body, 128, 74, floors * 62);
            float y = 0;
            for (int f = AptLast; f >= AptFirst; f--)
            {
                var no = Ui.Label("No", content, f.ToString(), 24, Hud.Gold, true);
                Ui.Place(no.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y - 6), new Vector2(60, 44));
                for (int s = 0; s < UnitsPerFloor; s++)
                {
                    var u = Unit(f, s);
                    if (u == null) continue;
                    var col = u.kind == 0 ? new Color(1, 1, 1, 0.05f) : u.kind == 1 ? (u.owed > 0 ? Shapes.Hex("#5A2E35") : u.fix >= 0 ? Shapes.Hex("#5A4A2A") : Shapes.Hex("#24443A")) : Shapes.Hex("#3E2F5E");
                    var chip = Ui.Panel("Unit", content, col, false, 2.5f);
                    Ui.Place(chip.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70 + s * 288, y), new Vector2(280, 54));
                    string label = f + "ABCD"[s].ToString() + "  " + (u.kind == 0 ? "Vacant" : u.kind == 1 ? TenantName(u.who) + " $" + u.rent + (u.owed > 0 ? " · late" : u.fix >= 0 ? " · repair" : "") : UnitKinds[u.kind]);
                    var lt = Ui.Label("L", chip.transform, label, 17, u.kind == 0 ? Hud.Muted : Color.white, false, TextAnchor.MiddleLeft);
                    lt.resizeTextForBestFit = true; lt.resizeTextMinSize = 12; lt.resizeTextMaxSize = 17;
                    Ui.Stretch(lt.rectTransform, 50, 8, 4, 4);
                    var pic = Hud.Art(chip.transform, ActIcons.Art(u.kind == 1 && u.owed > 0 ? "warning" : u.kind == 1 && u.fix >= 0 ? "wrench" : UnitPics[Mathf.Clamp(u.kind, 0, UnitPics.Length - 1)]), new Vector2(-114, 0), 38);
                    if (u.kind == 0) pic.color = new Color(1, 1, 1, 0.35f);
                    int floor = f;
                    var btn = chip.gameObject.AddComponent<Button>();
                    btn.onClick.AddListener(() => { Hud.CloseModal(); VisitFloor(1, floor); });
                }
                y -= 62;
            }
            var hint = Ui.Label("Hint", body, "Tap a unit to go to its floor", 16, Hud.Muted, false);
            Ui.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(400, 24));
            var back = Hud.Pill(body, "Back", new Color(1, 1, 1, 0.12f), Color.white, 21, () => OpenRealtyApp(0));
            Ui.Place((RectTransform)back.transform, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, new Vector2(200, 62));
        }
    }
}
