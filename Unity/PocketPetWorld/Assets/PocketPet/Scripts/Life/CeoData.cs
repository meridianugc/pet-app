using System;
using System.Collections.Generic;

namespace PocketPet
{
    /// One worker at one of your businesses.
    [Serializable]
    public class BizWorker
    {
        public string name;
        public int role;                 // index into the business's roles
        public int skill, speed, charm, honesty;   // 1-10 (honesty only shows after a background check)
        public int morale = 70;          // 0-100
        public int wage;                 // per day
        public int ask;                  // what they wanted when hired
        public bool manager, checkedOut;
        public int days;                 // days on the job
        public int model;                // look seed
        public int level;                // 1-15 (0: hired before staff could grow, see StaffGrowth.CatchUp)
        public float xp;                 // shift points toward the next level
        public int course;               // the class they're taking today: 0 none, 1 skill, 2 speed, 3 charm
        public int upDay = -1, upStats;  // the day something last went up, and which stats (a bit each)
    }

    /// A loan on Maple Trust Bank's books.
    [Serializable]
    public class BankLoan
    {
        public string who, why;
        public int amount, rate, days, risk;
        public bool quiet;               // a street loan; your crew collects
    }

    /// A shipping contract at Brightline, or a city job at Keystone.
    [Serializable]
    public class BizJob
    {
        public string client, what;
        public int pay, cost, days, trucks, win, margin;
        public bool late;
    }

    /// A player on the Hawks.
    [Serializable]
    public class HawksPlayer
    {
        public string name, pos;
        public int rating, salary, age;
    }

    /// Everything about one business you own.
    [Serializable]
    public class BizState
    {
        public string id;
        public int bought;               // day bought
        public float stars = 3.2f;       // reputation, 0-5
        public int[] prices = new int[0];   // percent of the fair price, per item
        public int supplier = 1;         // 0 budget, 1 standard, 2 premium
        public int ads;                  // 0 none, 1 flyers, 2 social, 3 TV and billboards
        public int wash = 1;             // 0 off, 1 safe, 2 max
        public List<BizWorker> staff = new List<BizWorker>();
        public int upgrades;             // bit per upgrade
        public int locations = 1;
        public float rival = 0.5f;       // the rival's strength, 0-1
        public int rivalHit = -1, rivalMove = -1;     // day of your last hit on them / their last move
        public string rivalNews = "";
        public int lastRev, lastProfit, lastCustomers, lastWashed, lastLost, total, week, weekRev;
        public int visit;                // last day you were there or ran the desk
        public int evt = -1, evtDay = -1;   // pending event
        public int boost, boostDays;     // temporary demand change (percent, days left)
        public int report = -1;          // pending weekly decision
        public int bonus;                // today's extra (shifts you worked)
        public int workshopDay = -1;     // last day the whole team had a workshop
        public List<float> history = new List<float>();   // profit per day, last 14
        // Flagship numbers.
        public int capital, savings = 2, loanRate = 12, trucks = 1, fuel = 400, compartments;
        public List<BankLoan> loans = new List<BankLoan>();
        public List<BizJob> jobs = new List<BizJob>();
        public List<BizJob> offers = new List<BizJob>();
        public int offersDay = -1, done;
        public float users, bugs, hype, arpu = 1, rating = 3;
        public int equity = 100, round, valuation, ipo, sprintDay = -1, blackhat;
        public List<HawksPlayer> roster = new List<HawksPlayer>();
        public List<HawksPlayer> agents = new List<HawksPlayer>();
        public int wins, losses, games, season = 1, coach = 60, ticket = 45, titles, lastGame = -1;
        public string lastScore = "";
        public int franchises;
        public bool mine;                // you run it yourself, whatever agent has the sector
    }

    [Serializable]
    public class EmpireSave
    {
        public List<BizState> owned = new List<BizState>();
        public int paidDay = -1, total, lastTotal, lastWashed;
        public int applicantsDay = -1;
        public List<BizWorker> applicants = new List<BizWorker>();
        public string applicantsFor = "";
        public List<BankLoan> loanApps = new List<BankLoan>();
        public int loanAppsDay = -1;
        public List<BizAgent> hired = new List<BizAgent>();   // one agent a sector (AgentData.cs)
        public int agentsDay = -1;

        public void Fix()
        {
            if (owned == null) owned = new List<BizState>();
            if (applicants == null) applicants = new List<BizWorker>();
            if (loanApps == null) loanApps = new List<BankLoan>();
            if (hired == null) hired = new List<BizAgent>();
            foreach (var a in hired) if (a.log == null) a.log = new List<AgentNote>();
            foreach (var b in owned)
            {
                if (b.staff == null) b.staff = new List<BizWorker>();
                if (b.prices == null) b.prices = new int[0];
                if (b.loans == null) b.loans = new List<BankLoan>();
                if (b.jobs == null) b.jobs = new List<BizJob>();
                if (b.offers == null) b.offers = new List<BizJob>();
                if (b.roster == null) b.roster = new List<HawksPlayer>();
                if (b.agents == null) b.agents = new List<HawksPlayer>();
                if (b.history == null) b.history = new List<float>();
                if (b.rivalNews == null) b.rivalNews = "";
                if (b.lastScore == null) b.lastScore = "";
                var def = Ceo.Def(b.id);
                if (def != null) StaffGrowth.CatchUp(b, def);
            }
        }

        public BizState Get(string id) => owned.Find(b => b.id == id);
    }

    /// What a business is: price, what it sells, who works there and who it's up against.
    public class BizDef
    {
        public string Id, Name, Kind, Room, Rival, Boss, Pitch, Shift, ShiftMove;
        public int Tier;                 // 0 flagship, 1 mid-size, 2 cozy
        public int Price, Base, Clean, Upkeep, PerStaff, StartStaff;
        public (string name, int price, float cost)[] Items;
        public string[] Roles;
        public (string name, int cost, string what)[] Ups;
        public int MaxLocations = 1, LocationCost;
        public string Special;           // the flagship tab
        public string Sector;            // which agent runs it (AgentData.cs); empty: read from Kind
    }

    public static class Ceo
    {
        public static readonly BizDef[] Defs = WithWest(new[]
        {
            // ---------- The 6 flagships ----------
            new BizDef { Id = "bank", Name = "Maple Trust Bank", Kind = "Bank", Room = "bank", Tier = 0, Price = 650000, Base = 240, Clean = 12000, Upkeep = 1800, PerStaff = 45, StartStaff = 5,
                Items = new[] { ("Checking accounts", 14, 2f), ("Wire transfers", 35, 6f), ("Safe deposit boxes", 25, 3f), ("ATM fees", 4, 0.6f) },
                Roles = new[] { "Teller", "Loan officer", "Security guard", "Branch manager" }, Rival = "Northline Bank", Boss = "Eleanor Vance",
                Pitch = "A small downtown bank with a vault, four tellers and a loan desk. Set the rates, approve loans and grow it into the city's biggest lender.",
                Shift = "Work the teller window", ShiftMove = "Count", Special = "Loans",
                Ups = new[] { ("New vault door", 60000, "Cuts robbery odds in half"), ("Mobile banking app", 90000, "+20% customers"), ("Private banking floor", 150000, "Cleans up to $50,000 a day when you run the after-dark life") } },
            new BizDef { Id = "logistics", Name = "Brightline Logistics", Kind = "Trucking", Room = "office", Tier = 0, Price = 250000, Base = 26, Clean = 6000, Upkeep = 700, PerStaff = 10, StartStaff = 3,
                Items = new[] { ("Local deliveries", 95, 30f), ("Freight runs", 420, 160f), ("Rush jobs", 260, 80f) },
                Roles = new[] { "Driver", "Dispatcher", "Mechanic", "Operations manager" }, Rival = "Redline Freight", Boss = "Tony Brix",
                Pitch = "One box truck and a dispatch office at the Port. Win shipping contracts, hire drivers, buy trucks and run the highways.",
                Shift = "Drive a delivery run", ShiftMove = "Carry", Special = "Contracts",
                Ups = new[] { ("GPS fleet tracking", 40000, "Fewer late deliveries"), ("Truck wash and shop", 60000, "Fewer breakdowns, +10% contract pay"), ("Hidden compartments", 30000, "Every truck can move a load for the after-dark life") } },
            new BizDef { Id = "lumen", Name = "Lumen Labs", Kind = "Tech startup", Room = "office", Tier = 0, Price = 120000, Base = 0, Clean = 8000, Upkeep = 600, PerStaff = 1, StartStaff = 3,
                Items = new (string, int, float)[0],
                Roles = new[] { "Engineer", "Designer", "Marketer", "CTO" }, Rival = "Copycat Apps Inc.", Boss = "Priya Nair",
                Pitch = "A garage startup with one half-built app. Run sprints, pitch investors, survive launch day and take it all the way to an IPO.",
                Shift = "Code all night", ShiftMove = "Type", Special = "Product",
                Ups = new[] { ("Cloud servers", 50000, "Launch days don't crash"), ("Designer office", 70000, "+0.5 app rating"), ("The black-hat floor", 80000, "Hacks for the after-dark life: wipe records, steal code") } },
            new BizDef { Id = "hawks", Name = "Maple City Hawks", Kind = "Pro basketball team", Room = "arena", Tier = 0, Price = 1500000, Base = 0, Clean = 30000, Upkeep = 4000, PerStaff = 1, StartStaff = 2,
                Items = new[] { ("Tickets", 45, 6f), ("Concessions", 14, 5f), ("Jerseys", 90, 30f) },
                Roles = new[] { "Scout", "Trainer", "Ticket rep", "General manager" }, Rival = "Bayport Storm", Boss = "Coach Dale Rivers",
                Pitch = "A losing team in a big arena. Draft, sign and trade players, set ticket prices, fill the seats and win a championship.",
                Shift = "Run the owner's box", ShiftMove = "Talk", Special = "Season",
                Ups = new[] { ("New scoreboard", 120000, "+10% attendance"), ("Training center", 200000, "+3 to every player's rating"), ("Luxury suites", 300000, "+$6,000 every game night") } },
            new BizDef { Id = "bolt", Name = "Bolt Burger", Kind = "Burger chain", Room = "food", Tier = 0, Price = 90000, Base = 230, Clean = 4000, Upkeep = 380, PerStaff = 70, StartStaff = 4,
                Items = new[] { ("Bolt Burger", 7, 2.2f), ("Double Bolt", 10, 3.4f), ("Fries", 3, 0.7f), ("Shakes", 5, 1.3f), ("Combo meal", 12, 4.1f) },
                Roles = new[] { "Line cook", "Cashier", "Drive-thru", "Shift manager" }, Rival = "Crown Chicken", Boss = "Marisol Diaz",
                Pitch = "One run-down burger shop with a drive-thru. Build the menu, speed up the line, beat Crown Chicken and grow into a chain you can franchise.",
                Shift = "Work the grill", ShiftMove = "Wipe", Special = "Franchise", MaxLocations = 4, LocationCost = 75000,
                Ups = new[] { ("Second drive-thru lane", 30000, "+15% customers"), ("New fryers", 20000, "Faster kitchen, +10% capacity"), ("Late-night menu", 25000, "+20% after the clubs close") } },
            new BizDef { Id = "keystone", Name = "Keystone Construction", Kind = "Construction", Room = "office", Tier = 0, Price = 300000, Base = 3, Clean = 9000, Upkeep = 900, PerStaff = 1, StartStaff = 4,
                Items = new[] { ("Home repairs", 1800, 900f), ("Remodels", 6500, 3800f) },
                Roles = new[] { "Laborer", "Operator", "Foreman", "Project manager" }, Rival = "Granite Build Co.", Boss = "Hank Morrow",
                Pitch = "A builder with a yard, a crane and a few crews. Bid on city jobs, run crews and equipment, and build the city.",
                Shift = "Work on the job site", ShiftMove = "Lift", Special = "Bids",
                Ups = new[] { ("Second crane", 80000, "Run one more project at a time"), ("Equipment fleet", 120000, "Projects finish a day sooner"), ("A friend at City Hall", 50000, "+10% to win every bid") } },
            // ---------- The 8 mid-size businesses ----------
            new BizDef { Id = "records", Name = "Neon Records", Kind = "Record label and studio", Room = "studio", Tier = 1, Price = 180000, Base = 24, Clean = 5000, Upkeep = 400, PerStaff = 10, StartStaff = 2,
                Items = new[] { ("Studio hours", 120, 30f), ("Vinyl and streams", 35, 12f), ("Merch", 30, 9f) },
                Roles = new[] { "Producer", "Engineer", "A&R scout", "Label manager" }, Rival = "Static Sound", Boss = "Jules Okafor",
                Pitch = "A recording studio and a small label in Old Town. Sign artists, book sessions, climb the charts and send your acts on tour at Club Nova.",
                Shift = "Produce a session", ShiftMove = "Type",
                Ups = new[] { ("Vocal booth", 25000, "+15% studio bookings"), ("Tour van", 40000, "Your artists play Club Nova: +$800 a weekend"), ("Big-name producer", 60000, "+0.5 stars") } },
            new BizDef { Id = "greenleaf", Name = "Greenleaf Dispensary", Kind = "Legal weed shop", Room = "shop", Tier = 1, Price = 140000, Base = 120, Clean = 7000, Upkeep = 350, PerStaff = 45, StartStaff = 3,
                Items = new[] { ("Pre-rolls", 12, 3f), ("Eighths", 40, 12f), ("Edibles", 22, 6f), ("Vapes", 35, 11f) },
                Roles = new[] { "Budtender", "Security", "Grower", "Store manager" }, Rival = "Higher Ground", Boss = "Sky Moreno",
                Pitch = "A clean, legal dispensary in Old Town. Strain menu, ID checks, compliance visits, and a perfect front for moving your own supply.",
                Shift = "Work the counter", ShiftMove = "Count",
                Ups = new[] { ("Grow room", 45000, "Grow your own: cost of goods -25%"), ("Delivery service", 30000, "+20% customers"), ("Compliance consultant", 20000, "State visits always pass") } },
            new BizDef { Id = "brewery", Name = "Two Barrels Brewery", Kind = "Brewery and distillery", Room = "taproom", Tier = 1, Price = 160000, Base = 130, Clean = 4500, Upkeep = 380, PerStaff = 50, StartStaff = 3,
                Items = new[] { ("Pints", 8, 1.5f), ("Growlers", 22, 6f), ("Kegs to bars", 160, 50f), ("Whiskey", 14, 3f) },
                Roles = new[] { "Brewer", "Bartender", "Distiller", "Head brewer" }, Rival = "Hoppy Days", Boss = "Gus Harlan",
                Pitch = "A brewhouse with copper tanks and a taproom. Brew and age batches, sell kegs to Club Nova and the diner, and pour pints yourself.",
                Shift = "Pour at the taproom", ShiftMove = "Pour",
                Ups = new[] { ("Barrel room", 35000, "Aged whiskey: +30% on whiskey"), ("Beer garden", 30000, "+15% customers"), ("Bottling line", 50000, "Kegs to every bar in town") } },
            new BizDef { Id = "pawn", Name = "Gold Coast Pawn", Kind = "Pawn shop", Room = "shop", Tier = 1, Price = 60000, Base = 20, Clean = 6000, Upkeep = 200, PerStaff = 14, StartStaff = 2,
                Items = new[] { ("Jewelry", 220, 120f), ("Electronics", 140, 70f), ("Tools and guitars", 60, 25f) },
                Roles = new[] { "Appraiser", "Clerk", "Security", "Shop manager" }, Rival = "Lucky Loan & Pawn", Boss = "Sal Brennan",
                Pitch = "Customers bring things in, you appraise and haggle. Some of it is stolen, some of it is a rare find, and it all washes money quietly.",
                Shift = "Appraise at the counter", ShiftMove = "Count",
                Ups = new[] { ("Display cases", 15000, "+15% sales"), ("Rare-coin desk", 25000, "Rare finds pay double"), ("No-questions back room", 20000, "+$3,000 a day of cleaning") } },
            new BizDef { Id = "gym", Name = "Ironworks Gym", Kind = "Gym chain", Room = "gym", Tier = 1, Price = 110000, Base = 110, Clean = 3500, Upkeep = 420, PerStaff = 60, StartStaff = 3,
                Items = new[] { ("Day passes and dues", 15, 1f), ("Personal training", 60, 20f), ("Smoothie bar", 8, 2f) },
                Roles = new[] { "Trainer", "Front desk", "Cleaner", "Gym manager" }, Rival = "FlexZone", Boss = "Rocco Vega",
                Pitch = "A big warehouse gym. Sell memberships, hire trainers, run classes and work out yourself to get stronger.",
                Shift = "Coach a class", ShiftMove = "Point", MaxLocations = 3, LocationCost = 80000,
                Ups = new[] { ("New machines", 30000, "+15% members"), ("Boxing ring", 25000, "+10% members, fight nights"), ("Sauna and spa", 40000, "+0.4 stars") } },
            new BizDef { Id = "pizza", Name = "Slice Society Pizza", Kind = "Pizzeria and delivery", Room = "food", Tier = 1, Price = 70000, Base = 150, Clean = 3500, Upkeep = 260, PerStaff = 55, StartStaff = 3,
                Items = new[] { ("Large pies", 18, 5f), ("Slices", 4, 1f), ("Wings", 12, 4f), ("Sodas", 3, 0.4f) },
                Roles = new[] { "Pizza maker", "Delivery driver", "Cashier", "Shift manager" }, Rival = "Papa Volcano", Boss = "Tony Russo",
                Pitch = "Ovens, a counter and delivery drivers on the real map. Late-night rushes, and a pizza box can hide a delivery.",
                Shift = "Toss dough", ShiftMove = "Wipe", MaxLocations = 3, LocationCost = 55000,
                Ups = new[] { ("Brick oven", 20000, "+0.3 stars"), ("Two more delivery cars", 25000, "+20% customers"), ("Late-night window", 15000, "+15% after midnight") } },
            new BizDef { Id = "news", Name = "Channel 9 News", Kind = "TV station", Room = "newsroom", Tier = 1, Price = 400000, Base = 5, Clean = 8000, Upkeep = 1200, PerStaff = 2, StartStaff = 4,
                Items = new[] { ("Ad spots", 900, 150f), ("Sponsored segments", 2500, 400f) },
                Roles = new[] { "Anchor", "Reporter", "Camera operator", "News director" }, Rival = "WBAY 4", Boss = "Diane Holloway",
                Pitch = "A TV station with a studio, anchors and a ratings war. Pick the stories, bury the ones about you, and run hit pieces on rivals.",
                Shift = "Produce the 6 o'clock news", ShiftMove = "Clipboard",
                Ups = new[] { ("News helicopter", 90000, "+20% ratings"), ("HD studio", 60000, "+0.4 stars"), ("Friendly editor", 30000, "Bury a story: heat -15 once a day") } },
            new BizDef { Id = "storage", Name = "Lockbox Self-Storage", Kind = "Self-storage", Room = "storage", Tier = 1, Price = 80000, Base = 260, Clean = 4000, Upkeep = 300, PerStaff = 200, StartStaff = 1,
                Items = new[] { ("Unit rent", 14, 1f), ("Locks and boxes", 9, 3f) },
                Roles = new[] { "Clerk", "Security", "Maintenance", "Site manager" }, Rival = "U-Stash-It", Boss = "Darlene Pike",
                Pitch = "Rows of roll-up units. Rent them out, run storage auctions on abandoned units, and keep a few that the cops can't search.",
                Shift = "Run a storage auction", ShiftMove = "Point",
                Ups = new[] { ("Climate units", 30000, "+20% rent"), ("Camera system", 15000, "No break-ins"), ("Off-the-books units", 20000, "Safe stash: busts can't reach it") } },
            // ---------- The 6 cozy businesses ----------
            new BizDef { Id = "flowers", Name = "Bloom & Co.", Kind = "Flower shop", Room = "shop", Tier = 2, Price = 45000, Base = 26, Clean = 2000, Upkeep = 150, PerStaff = 20, StartStaff = 2,
                Items = new[] { ("Bouquets", 45, 14f), ("Plants and seeds", 25, 9f), ("Wedding orders", 600, 220f) },
                Roles = new[] { "Florist", "Clerk", "Delivery", "Head florist" }, Rival = "Petal Pushers", Boss = "June Calloway",
                Pitch = "Arrange bouquets, sell plants and seeds, and supply the cottage garden. Weddings and holidays are big days.",
                Shift = "Arrange bouquets", ShiftMove = "Wipe",
                Ups = new[] { ("Greenhouse", 20000, "Cost of goods -20%"), ("Wedding planner", 25000, "Twice the wedding orders"), ("Cottage delivery", 5000, "Free flowers at the cottage") } },
            new BizDef { Id = "spa", Name = "Serenity Spa & Salon", Kind = "Spa and salon", Room = "spa", Tier = 2, Price = 90000, Base = 34, Clean = 3000, Upkeep = 280, PerStaff = 10, StartStaff = 3,
                Items = new[] { ("Massages", 110, 30f), ("Nails", 45, 10f), ("Facials", 90, 25f), ("Haircuts", 55, 12f) },
                Roles = new[] { "Therapist", "Stylist", "Front desk", "Spa manager" }, Rival = "Glow Studio", Boss = "Amara Lee",
                Pitch = "Massage, nails, facials and hair. Book a couples day together.",
                Shift = "Give a massage", ShiftMove = "Wipe",
                Ups = new[] { ("Couples suite", 25000, "+15% customers"), ("Steam room", 20000, "+0.3 stars"), ("Product line", 15000, "+10% on every visit") } },
            new BizDef { Id = "pets", Name = "Paws & Claws", Kind = "Pet shop and grooming", Room = "shop", Tier = 2, Price = 55000, Base = 46, Clean = 2500, Upkeep = 180, PerStaff = 18, StartStaff = 2,
                Items = new[] { ("Grooming", 65, 15f), ("Pet food", 30, 18f), ("Toys and treats", 15, 5f) },
                Roles = new[] { "Groomer", "Clerk", "Vet tech", "Store manager" }, Rival = "PetMart", Boss = "Toby Kerr",
                Pitch = "Groom pets, sell supplies, and rescue and adopt out capybaras. Mochi gets free spa days.",
                Shift = "Groom a dog", ShiftMove = "Wipe",
                Ups = new[] { ("Capybara rescue", 15000, "+0.4 stars and happy capybaras"), ("Self-wash station", 10000, "+15% customers"), ("Mochi's spa", 5000, "Mochi gets pampered for free") } },
            new BizDef { Id = "coffee", Name = "Daily Grind Coffee", Kind = "Coffee roaster and cafe", Room = "food", Tier = 2, Price = 50000, Base = 280, Clean = 2500, Upkeep = 170, PerStaff = 90, StartStaff = 2,
                Items = new[] { ("Lattes", 6, 1.2f), ("Drip coffee", 3, 0.5f), ("Pastries", 4, 1.2f), ("Cold brew", 5, 1f) },
                Roles = new[] { "Barista", "Roaster", "Baker", "Cafe manager" }, Rival = "Starbright Coffee", Boss = "Nell Adair",
                Pitch = "Roast beans, pour latte art, and serve the morning rush and the regulars who remember you.",
                Shift = "Pull espresso shots", ShiftMove = "Pour", MaxLocations = 3, LocationCost = 40000,
                Ups = new[] { ("Own roaster", 20000, "Cost of goods -20%"), ("Bakery case", 10000, "+15% customers"), ("Loyalty app", 8000, "+0.3 stars") } },
            new BizDef { Id = "golf", Name = "Fairway Country Club", Kind = "Golf and country club", Room = "club", Tier = 2, Price = 850000, Base = 48, Clean = 15000, Upkeep = 2000, PerStaff = 12, StartStaff = 4,
                Items = new[] { ("Rounds of golf", 120, 20f), ("Member dues", 400, 40f), ("Clubhouse dinners", 60, 22f) },
                Roles = new[] { "Caddie", "Groundskeeper", "Chef", "Club manager" }, Rival = "Oak Hollow Club", Boss = "Winston Hale",
                Pitch = "A 9-hole course you can play, memberships, clubhouse dinners, and tee-time deals with rich clients and tenants.",
                Shift = "Host the clubhouse", ShiftMove = "Talk",
                Ups = new[] { ("Back nine", 200000, "+30% rounds"), ("Pro shop", 40000, "+10% on everything"), ("Members' cigar room", 30000, "Rich clients: +$1,500 a day") } },
            new BizDef { Id = "karts", Name = "Thunder Alley", Kind = "Go-karts and mini-golf", Room = "track", Tier = 2, Price = 75000, Base = 140, Clean = 2500, Upkeep = 240, PerStaff = 50, StartStaff = 2,
                Items = new[] { ("Kart races", 25, 5f), ("Party packages", 300, 90f), ("Mini-golf", 12, 2f) },
                Roles = new[] { "Track marshal", "Mechanic", "Party host", "Park manager" }, Rival = "Speedway Fun Park", Boss = "Ricky Blaze",
                Pitch = "Race karts on a real track, run mini-golf, birthday parties and kart upgrades.",
                Shift = "Marshal the track", ShiftMove = "Point",
                Ups = new[] { ("Faster karts", 20000, "+15% races"), ("Night lights", 15000, "Open late: +15% customers"), ("Party room", 20000, "Twice the party packages") } },
            // ---------- Palm Shores (the beach city) ----------
            new BizDef { Id = "pier", Name = "Sunset Pier", Kind = "Amusement pier", Room = "office", Tier = 0, Price = 900000, Base = 400, Clean = 20000, Upkeep = 2600, PerStaff = 80, StartStaff = 6,
                Items = new[] { ("Ride tickets", 10, 1.5f), ("Ferris wheel", 8, 1f), ("Pacific Plunge", 12, 2f), ("Games and prizes", 5, 1.8f), ("Funnel cake and churros", 7, 2f) },
                Roles = new[] { "Ride operator", "Game attendant", "Food vendor", "Pier manager" }, Rival = "Neptune's Boardwalk", Boss = "Rosalind Shore",
                Pitch = "The whole pier: the Ferris wheel, the Pacific Plunge, the game booths and the food stands. Set ticket prices, staff the rides and fill the boardwalk every summer weekend.",
                Shift = "Run the coaster", ShiftMove = "Point",
                Ups = new[] { ("Drop tower", 120000, "+15% riders"), ("Fireworks every weekend", 60000, "+20% on Friday and Saturday crowds"), ("LED Ferris wheel", 80000, "+0.4 stars") } },
            new BizDef { Id = "resort", Name = "Shoreline Resort", Kind = "Beach resort hotel", Room = "club", Tier = 0, Price = 1200000, Base = 60, Clean = 28000, Upkeep = 4200, PerStaff = 14, StartStaff = 6,
                Items = new[] { ("Ocean-view rooms", 320, 60f), ("Suites", 780, 140f), ("Pool cabanas", 150, 20f), ("Spa and dining", 90, 30f) },
                Roles = new[] { "Front desk", "Housekeeper", "Pool attendant", "General manager" }, Rival = "The Pacific Grand", Boss = "Victor Ames",
                Pitch = "A curved white tower over the pool deck on the Strip. Fill the rooms, price the suites, run the cabanas and book the big weddings.",
                Shift = "Work the front desk", ShiftMove = "Talk",
                Ups = new[] { ("Rooftop bar", 150000, "+15% guests"), ("Wedding lawn", 90000, "+20% guests on weekends"), ("Penthouse suites", 200000, "+0.4 stars") } },
            new BizDef { Id = "surf", Name = "Swell Surf", Kind = "Surf shop and school", Room = "shop", Tier = 2, Price = 65000, Base = 40, Clean = 2500, Upkeep = 160, PerStaff = 18, StartStaff = 2,
                Items = new[] { ("Board rentals", 25, 4f), ("Surf lessons", 70, 15f), ("Wetsuits and wax", 45, 20f) },
                Roles = new[] { "Surf instructor", "Shop clerk", "Board shaper", "Shop manager" }, Rival = "Breakline Surf Co.", Boss = "Kai Mahoe",
                Pitch = "The board shack on the sand below Surf Town. Rent boards, teach lessons, shape your own boards and host the Saturday contest.",
                Shift = "Teach a surf lesson", ShiftMove = "Point",
                Ups = new[] { ("Shaping bay", 15000, "Sell your own boards: +15% customers"), ("Surf camp", 20000, "+20% customers in summer"), ("Pro team", 25000, "+0.4 stars") } },
            new BizDef { Id = "tiki", Name = "Tiki Tide", Kind = "Beach bar", Room = "taproom", Tier = 2, Price = 85000, Base = 120, Clean = 4000, Upkeep = 220, PerStaff = 50, StartStaff = 3,
                Items = new[] { ("Mai tais", 14, 3f), ("Beers", 7, 1.5f), ("Fish tacos", 12, 4f), ("Coconut shrimp", 15, 5f) },
                Roles = new[] { "Bartender", "Cook", "Server", "Bar manager" }, Rival = "Salty Pelican", Boss = "Lani Brooks",
                Pitch = "A thatched beach bar on Main Beach with tiki torches and sunset views. Mix the drinks, run the grill and throw the bonfire parties.",
                Shift = "Mix drinks at the bar", ShiftMove = "Pour",
                Ups = new[] { ("Sunset happy hour", 12000, "+15% customers"), ("Live music nights", 18000, "+20% on weekends"), ("Beachfront deck", 25000, "+0.4 stars") } },
            new BizDef { Id = "air", Name = "Coastal Air Tours", Kind = "Helicopter tours", Room = "office", Tier = 1, Price = 350000, Base = 14, Clean = 9000, Upkeep = 1200, PerStaff = 5, StartStaff = 3,
                Items = new[] { ("Coastline tour", 220, 60f), ("Sunset flight", 380, 90f), ("City skyline charter", 900, 260f) },
                Roles = new[] { "Pilot", "Mechanic", "Booking agent", "Chief pilot" }, Rival = "SkyHigh Charters", Boss = "Captain Dana Wells",
                Pitch = "A helipad on the harbor quay and two helicopters. Fly tourists over the coast, Silver Bay and the Skyline towers, and run private charters nobody asks about.",
                Shift = "Fly a tour", ShiftMove = "Clipboard",
                Ups = new[] { ("Second helicopter", 140000, "+25% flights"), ("Night flights", 40000, "+15% customers"), ("Luxury cabin", 60000, "+0.4 stars") } },
            new BizDef { Id = "rideroll", Name = "Ride and Roll", Kind = "Bike and scooter rentals", Room = "shop", Tier = 2, Price = 40000, Base = 90, Clean = 1800, Upkeep = 110, PerStaff = 40, StartStaff = 2,
                Items = new[] { ("Beach cruisers", 15, 2f), ("E-scooters", 12, 3f), ("Surreys", 35, 6f) },
                Roles = new[] { "Rental clerk", "Mechanic", "Delivery", "Shop manager" }, Rival = "Boardwalk Wheels", Boss = "Tess Navarro",
                Pitch = "A rental kiosk on the boardwalk with cruisers, e-scooters and four-seat surreys. Cheap to run and busy every sunny day.",
                Shift = "Fix bikes", ShiftMove = "Lift",
                Ups = new[] { ("E-bike fleet", 12000, "+15% customers"), ("Second kiosk", 15000, "+20% customers"), ("Guided rides", 8000, "+0.4 stars") } },
            // ---------- Italia (buy them from home in the Empire app, or walk in over there) ----------
            new BizDef { Id = "trattoria", Name = "Trattoria da Nonna Rosa", Kind = "Family trattoria", Room = "food", Tier = 2, Price = 180000, Base = 160, Clean = 5000, Upkeep = 380, PerStaff = 60, StartStaff = 3,
                Items = new[] { ("Cacio e pepe", 16, 3f), ("Carbonara", 18, 4f), ("Saltimbocca", 26, 8f), ("House wine", 9, 2f) },
                Roles = new[] { "Cook", "Server", "Pasta maker", "Maitre d'" }, Rival = "Osteria del Gallo", Boss = "Nonna Rosa",
                Pitch = "Twelve tables on Piazza Lunga, a kitchen run by a grandmother who rolls the pasta by hand, and tourists lined up every night.",
                Shift = "Roll the pasta", ShiftMove = "Knead",
                Ups = new[] { ("Tables out on the piazza", 25000, "+20% customers"), ("Wood-fired oven", 30000, "Pizza on the menu, +15% customers"), ("A star from the guide", 60000, "+0.5 stars") } },
            new BizDef { Id = "gelato", Name = "Gelateria del Ponte", Kind = "Gelato shop", Room = "food", Tier = 2, Price = 60000, Base = 260, Clean = 2500, Upkeep = 150, PerStaff = 80, StartStaff = 2,
                Items = new[] { ("Two scoops", 5, 1f), ("Pistachio cup", 6, 1.4f), ("Affogato", 7, 1.6f), ("Granita", 4, 0.8f) },
                Roles = new[] { "Scooper", "Gelato maker", "Cashier", "Shop manager" }, Rival = "Gelato Mio", Boss = "Paolo Vitti",
                Pitch = "A tiny gelato counter by the bridge over the Fiume Aureo. Twenty-four flavors made every morning and a line out the door all summer.",
                Shift = "Scoop gelato", ShiftMove = "Pour",
                Ups = new[] { ("Night hours", 8000, "+15% customers"), ("Own pistachio farm", 15000, "Cost of goods -20%"), ("A cart in the Laguna", 12000, "+20% customers") } },
            new BizDef { Id = "cantina", Name = "Cantina Val d'Oro", Kind = "Winery", Room = "taproom", Tier = 1, Price = 750000, Base = 50, Clean = 14000, Upkeep = 1500, PerStaff = 18, StartStaff = 5,
                Items = new[] { ("Tasting flights", 35, 8f), ("Bottles of rosso", 28, 6f), ("Riserva cases", 320, 80f), ("Vineyard tours", 45, 6f) },
                Roles = new[] { "Vineyard hand", "Cellar master", "Sommelier", "Estate manager" }, Rival = "Tenuta Rossi", Boss = "Giulia Ferri",
                Pitch = "Forty hectares of vines in the Val d'Oro hills, a stone cellar of oak barrels and a tasting room with a view of Montecielo's towers.",
                Shift = "Work the harvest", ShiftMove = "Carry",
                Ups = new[] { ("New oak barrels", 80000, "Riserva sells for 30% more"), ("Agriturismo rooms", 120000, "+25% visitors"), ("Export deal abroad", 150000, "Cleans up to $40,000 a day when you run the after-dark life") } },
            new BizDef { Id = "gondole", Name = "Gondole Serena", Kind = "Gondola company", Room = "office", Tier = 2, Price = 220000, Base = 70, Clean = 6000, Upkeep = 420, PerStaff = 30, StartStaff = 4,
                Items = new[] { ("Canal rides", 90, 12f), ("Sunset serenades", 160, 30f), ("Water taxi trips", 60, 10f) },
                Roles = new[] { "Gondolier", "Boat builder", "Booking agent", "Head gondolier" }, Rival = "Remi d'Oro", Boss = "Marco Zen",
                Pitch = "Six black gondolas at the quay by Piazza del Leone and the oldest licence on the lagoon. Rides, serenades and a water taxi that asks no questions.",
                Shift = "Row a canal tour", ShiftMove = "Lift",
                Ups = new[] { ("Two more gondolas", 50000, "+25% rides"), ("Singing gondoliers", 20000, "+0.4 stars"), ("Night water taxi", 40000, "Moves a load across the lagoon for the after-dark life") } },
            new BizDef { Id = "hotelf", Name = "Hotel Fontana", Kind = "Boutique hotel", Room = "club", Tier = 1, Price = 1100000, Base = 36, Clean = 20000, Upkeep = 2600, PerStaff = 14, StartStaff = 6,
                Items = new[] { ("Fountain-view rooms", 420, 90f), ("Suites", 980, 200f), ("Rooftop bar", 22, 5f) },
                Roles = new[] { "Concierge", "Housekeeper", "Chef", "General manager" }, Rival = "Grand Hotel Aureo", Boss = "Signora Bellini",
                Pitch = "Forty rooms in the palazzo that holds the Fontana dei Sogni, a rooftop bar over the domes and guests who pay anything for the view.",
                Shift = "Work the front desk", ShiftMove = "Type",
                Ups = new[] { ("Rooftop pool", 140000, "+0.5 stars"), ("Michelin chef", 90000, "+20% bar sales"), ("Private floor", 160000, "Cleans up to $60,000 a day when you run the after-dark life") } },
            new BizDef { Id = "moda", Name = "Moda Aurelia", Kind = "Fashion house", Room = "studio", Tier = 1, Price = 900000, Base = 22, Clean = 16000, Upkeep = 2000, PerStaff = 9, StartStaff = 4,
                Items = new[] { ("Ready-to-wear", 380, 90f), ("Handbags", 1200, 260f), ("Couture gowns", 6500, 1500f) },
                Roles = new[] { "Tailor", "Designer", "Model", "Creative director" }, Rival = "Casa Vento", Boss = "Valentina Moro",
                Pitch = "A flagship on Piazza Lunga and an atelier upstairs. Design the collection, put on the runway show and dress the whole city.",
                Shift = "Sew in the atelier", ShiftMove = "Type",
                Ups = new[] { ("Runway show", 120000, "+30% sales for a season"), ("Milan-style flagship", 160000, "+20% customers"), ("Celebrity muse", 90000, "+0.5 stars") } },
            // Sverige.
            new BizDef { Id = "fika", Name = "Fikabaren Kanel", Kind = "Café and bakery", Room = "food", Tier = 2, Price = 70000, Base = 240, Clean = 2800, Upkeep = 170, PerStaff = 75, StartStaff = 2,
                Items = new[] { ("Coffee and a cinnamon bun", 6, 1.2f), ("Cardamom buns", 4, 0.8f), ("Princess cake slices", 8, 2f), ("Open sandwiches", 9, 2.4f) },
                Roles = new[] { "Barista", "Baker", "Cashier", "Café manager" }, Rival = "Kafé Kringlan", Boss = "Elsa Lind",
                Pitch = "A corner café on the Norrmalm quay with a wood oven, buns out of it every hour and the whole city stopping in for fika at three.",
                Shift = "Bake the buns", ShiftMove = "Knead",
                Ups = new[] { ("Tables on the quay", 9000, "+20% customers"), ("Sourdough program", 14000, "Cost of goods -15%"), ("Second café on Söder", 30000, "+25% customers") } },
            new BizDef { Id = "krogen", Name = "Gamla Krogen", Kind = "Old-town restaurant", Room = "food", Tier = 2, Price = 240000, Base = 120, Clean = 6500, Upkeep = 480, PerStaff = 40, StartStaff = 4,
                Items = new[] { ("Meatballs and lingonberries", 22, 6f), ("Herring plates", 18, 4.5f), ("Reindeer fillet", 46, 14f), ("Aquavit", 9, 1.5f) },
                Roles = new[] { "Cook", "Server", "Sommelier", "Head chef" }, Rival = "Den Röda Hatten", Boss = "Gustav Berg",
                Pitch = "A candle-lit cellar restaurant under Stortorget, six hundred years old, where the meatballs have not changed since anyone can remember.",
                Shift = "Cook the meatballs", ShiftMove = "Pour",
                Ups = new[] { ("Midsummer menu", 20000, "+20% customers in summer"), ("Vaulted wine cellar", 35000, "+15% sales"), ("A star from the guide", 60000, "+0.5 stars") } },
            new BizDef { Id = "skargard", Name = "Skärgårdsbåtar", Kind = "Archipelago boats", Room = "office", Tier = 2, Price = 320000, Base = 70, Clean = 7500, Upkeep = 560, PerStaff = 28, StartStaff = 4,
                Items = new[] { ("Island hopping tickets", 45, 8f), ("Sunset cruises", 120, 22f), ("Boat rentals", 90, 14f) },
                Roles = new[] { "Deckhand", "Skipper", "Ticket seller", "Harbor master" }, Rival = "Ölinjen", Boss = "Captain Ingrid",
                Pitch = "Three white ferries and a fleet of rental boats on the Norrmalm quay, out to the archipelago's islands every hour all summer.",
                Shift = "Work the ferry", ShiftMove = "Lift",
                Ups = new[] { ("A fourth ferry", 60000, "+25% riders"), ("Sauna boat", 40000, "+0.4 stars"), ("Night runs to the outer islands", 50000, "Moves a load across the water for the after-dark life") } },
            new BizDef { Id = "nordstjarna", Name = "Hotell Nordstjärnan", Kind = "Grand hotel", Room = "club", Tier = 1, Price = 1300000, Base = 34, Clean = 22000, Upkeep = 2900, PerStaff = 14, StartStaff = 6,
                Items = new[] { ("Park-view rooms", 380, 80f), ("Tower suites", 1100, 220f), ("Champagne bar", 24, 6f) },
                Roles = new[] { "Concierge", "Housekeeper", "Chef", "General manager" }, Rival = "Grand Hotell Kungsholm", Boss = "Fru Ekström",
                Pitch = "A grand stone hotel on Kungsparken with a copper tower, a winter-garden bar and the city's best brunch.",
                Shift = "Work the front desk", ShiftMove = "Type",
                Ups = new[] { ("Spa and sauna floor", 150000, "+0.5 stars"), ("Rooftop bar", 90000, "+20% bar sales"), ("Private floor", 170000, "Cleans up to $60,000 a day when you run the after-dark life") } },
            new BizDef { Id = "norrsken", Name = "Norrsken Design", Kind = "Design house", Room = "studio", Tier = 1, Price = 850000, Base = 24, Clean = 15000, Upkeep = 1900, PerStaff = 9, StartStaff = 4,
                Items = new[] { ("Lamps and glassware", 220, 50f), ("Furniture pieces", 1400, 320f), ("Whole-home design jobs", 9000, 2000f) },
                Roles = new[] { "Carpenter", "Designer", "Glassblower", "Creative director" }, Rival = "Hemma Form", Boss = "Linnea Holm",
                Pitch = "Pale wood, white walls and lamps that glow like the northern lights. A flagship on Norrmalm and a workshop the whole world copies.",
                Shift = "Build furniture in the workshop", ShiftMove = "Type",
                Ups = new[] { ("Design fair show", 110000, "+30% sales for a season"), ("Glass studio", 80000, "+20% customers"), ("Famous collab", 90000, "+0.5 stars") } },
            new BizDef { Id = "bryggeri", Name = "Bryggeri Söder", Kind = "Craft brewery", Room = "taproom", Tier = 1, Price = 600000, Base = 60, Clean = 12000, Upkeep = 1200, PerStaff = 20, StartStaff = 5,
                Items = new[] { ("Pints in the taproom", 9, 2f), ("Six-packs", 18, 5f), ("Kegs to bars", 240, 70f), ("Brewery tours", 30, 5f) },
                Roles = new[] { "Brewer", "Bartender", "Delivery driver", "Brewmaster" }, Rival = "Kvarnens Öl", Boss = "Anders Nyberg",
                Pitch = "Copper kettles in an old brick bakery up on Söder, a taproom with long tables and a view over the water to the old town.",
                Shift = "Brew a batch", ShiftMove = "Carry",
                Ups = new[] { ("New fermenters", 70000, "+25% output"), ("Beer garden", 50000, "+20% visitors"), ("Export deal", 140000, "Cleans up to $40,000 a day when you run the after-dark life") } },
            // ---------- Pinecrest (the mountain town) ----------
            new BizDef { Id = "skiresort", Name = "Summit Ski Resort", Kind = "Ski resort", Room = "club", Tier = 0, Price = 2000000, Base = 900, Clean = 40000, Upkeep = 7000, PerStaff = 110, StartStaff = 8,
                Items = new[] { ("Lift tickets", 110, 12f), ("Ski and board rentals", 40, 8f), ("Ski school lessons", 95, 30f), ("Lodge food and cocoa", 16, 5f) },
                Roles = new[] { "Lift operator", "Ski instructor", "Ski patroller", "Mountain manager" }, Rival = "Powder King Mountain", Boss = "Gunnar Lindqvist",
                Pitch = "The whole hill: the Summit Express, Cub Run, Timberline and the Widowmaker, the Bear Den park, the base lodge and the rental shop. Price the tickets, staff the lifts and the patrol, and keep the mountain open through blizzards and avalanche days.",
                Shift = "Run the lift line", ShiftMove = "Point",
                Ups = new[] { ("Snowmaking guns", 250000, "+15% skiers: the hill opens even when it hasn't snowed"), ("Back Bowl expansion", 300000, "+15% skiers"), ("High-speed six-pack lift", 400000, "+0.4 stars") } },
            new BizDef { Id = "timber", Name = "Timber Lodge", Kind = "Mountain hotel and spa", Room = "club", Tier = 1, Price = 750000, Base = 40, Clean = 16000, Upkeep = 2000, PerStaff = 12, StartStaff = 5,
                Items = new[] { ("Lake-view rooms", 260, 50f), ("Fireplace suites", 520, 100f), ("Hot tub deck and spa", 70, 15f), ("Ski packages", 380, 110f) },
                Roles = new[] { "Front desk", "Housekeeper", "Spa therapist", "Lodge manager" }, Rival = "Alpenglow Inn", Boss = "Martha Greer",
                Pitch = "The big log lodge on Crystal Lake: a stone fireplace two floors tall, rooms over the water, a steaming hot tub deck and ski packages with the resort.",
                Shift = "Work the front desk", ShiftMove = "Talk",
                Ups = new[] { ("Hot tub deck", 60000, "+15% guests"), ("Ski package deal", 80000, "+15% guests in ski season"), ("Stone spa", 120000, "+0.4 stars") } },
            new BizDef { Id = "outfit", Name = "Pinecrest Outfitters", Kind = "Gear and rentals", Room = "shop", Tier = 2, Price = 60000, Base = 60, Clean = 2400, Upkeep = 150, PerStaff = 26, StartStaff = 2,
                Items = new[] { ("Jackets and boots", 140, 60f), ("Camping gear rentals", 35, 6f), ("Snowshoe rentals", 20, 3f), ("Hand warmers and wax", 8, 2f) },
                Roles = new[] { "Sales clerk", "Rental tech", "Boot fitter", "Store manager" }, Rival = "Summit Sports", Boss = "Hank Olsen",
                Pitch = "The gear shop on Main Street: parkas, boots, snowshoes, tents and stoves. Rent out the camping kit all summer and sell the ski crowd everything they forgot.",
                Shift = "Fit boots", ShiftMove = "Lift",
                Ups = new[] { ("Rental fleet", 12000, "+15% customers"), ("Trailhead kiosk", 15000, "+15% customers"), ("Guided snowshoe tours", 10000, "+0.4 stars") } },
            new BizDef { Id = "blackbear", Name = "Black Bear Brewing Co.", Kind = "Mountain brewpub", Room = "taproom", Tier = 2, Price = 95000, Base = 130, Clean = 4200, Upkeep = 240, PerStaff = 50, StartStaff = 3,
                Items = new[] { ("Pints of Black Bear Stout", 8, 1.6f), ("Elk burgers", 17, 6f), ("Seasonal growlers", 22, 6f), ("Live music cover", 10, 1f) },
                Roles = new[] { "Brewer", "Bartender", "Cook", "Pub manager" }, Rival = "Avalanche Ale House", Boss = "Dottie McCall",
                Pitch = "A false-front brewpub on Main Street with copper kettles behind the bar, elk burgers, a stage for bluegrass nights and a new seasonal on tap every month.",
                Shift = "Brew a batch", ShiftMove = "Pour",
                Ups = new[] { ("Bluegrass nights", 12000, "+15% customers"), ("Seasonal taps", 15000, "+15% customers"), ("Fire pit patio", 20000, "+0.4 stars") } },
            new BizDef { Id = "ridgeline", Name = "Ridgeline Lumber Co.", Kind = "Logging and sawmill", Room = "office", Tier = 1, Price = 280000, Base = 18, Clean = 7000, Upkeep = 900, PerStaff = 6, StartStaff = 4,
                Items = new[] { ("Lumber loads", 900, 380f), ("Log truck runs", 600, 240f), ("Firewood bundles", 9, 2f) },
                Roles = new[] { "Faller", "Sawyer", "Log truck driver", "Yard boss" }, Rival = "Cascade Timber", Boss = "Earl Hatch",
                Pitch = "The sawmill yard on the Old Logging Road: log trucks, a working head saw and stacks of fresh lumber. Sell loads to builders across the map, and if you own Keystone Construction they buy every board you cut.",
                Shift = "Run the head saw", ShiftMove = "Lift",
                Ups = new[] { ("Second log truck", 60000, "+15% loads"), ("Kiln dryer", 50000, "+15% loads"), ("Sustainable forestry seal", 40000, "+0.4 stars") } },
            new BizDef { Id = "glamp", Name = "Glamp Hollow", Kind = "Cabins and glamping", Room = "office", Tier = 2, Price = 180000, Base = 26, Clean = 5000, Upkeep = 420, PerStaff = 12, StartStaff = 3,
                Items = new[] { ("Geodesic domes", 190, 30f), ("Safari tents", 120, 18f), ("S'mores kits", 14, 3f) },
                Roles = new[] { "Host", "Housekeeper", "Fire tender", "Camp manager" }, Rival = "Starlight Basecamp", Boss = "Juniper Hale",
                Pitch = "Clear domes and canvas tents in the meadow by the deer, each with a wood stove and a fire pit. Set the prices for holiday weekends and keep the reviews five stars.",
                Shift = "Turn over the domes", ShiftMove = "Wipe",
                Ups = new[] { ("Stargazing domes", 25000, "+15% guests"), ("Wood-fired hot tubs", 30000, "+15% guests"), ("Five-star reviews push", 20000, "+0.4 stars") } },
            // ---------- Design life (Main Street) ----------
            new BizDef { Id = "nestnook", Name = "Nest & Nook Interiors", Kind = "Interior design studio", Room = "designshop", Tier = 2, Price = 140000, Base = 22, Clean = 4000, Upkeep = 320, PerStaff = 6, StartStaff = 3,
                Items = new[] { ("Design packages", 900, 260f), ("Furniture sales", 420, 250f), ("Paint and decor", 60, 24f), ("Event planning", 1800, 700f) },
                Roles = new[] { "Designer", "Sales associate", "Event planner", "Studio director" }, Rival = "Casa Moderna", Boss = "Margot Vale",
                Pitch = "A Main Street showroom with a living room, a bedroom and a dining set, a paint-chip wall and a design desk. Clients walk in and order online, and the events team throws weddings and parties.",
                Shift = "Help a client pick a sofa", ShiftMove = "Point",
                Ups = new[] { ("Online design studio", 30000, "+20% clients"), ("Event warehouse", 40000, "Twice the events"), ("Celebrity client list", 50000, "+0.5 stars") } },
            new BizDef { Id = "threadhem", Name = "Thread & Hem", Kind = "Clothing boutique", Room = "boutique", Tier = 2, Price = 95000, Base = 40, Clean = 3000, Upkeep = 240, PerStaff = 14, StartStaff = 2,
                Items = new[] { ("Dresses and suits", 140, 52f), ("Jeans and tees", 55, 18f), ("Shoes", 110, 44f), ("Alterations", 35, 6f) },
                Roles = new[] { "Stylist", "Sales associate", "Tailor", "Boutique manager" }, Rival = "Fast Fashion Co.", Boss = "Celeste Moreau",
                Pitch = "A Main Street boutique with rails of clothes, a shoe wall, fitting rooms and a tailor. Pick the season's line and dress the window.",
                Shift = "Style a customer", ShiftMove = "Point", MaxLocations = 2, LocationCost = 60000,
                Ups = new[] { ("Own label", 35000, "Cost of goods -20%"), ("Personal shopping", 20000, "+15% customers"), ("Glimmer collab", 15000, "+0.4 stars and new followers") } },
            // ---------- The casino ----------
            new BizDef { Id = "casino", Name = "Golden Ace Casino", Kind = "Casino and resort", Room = "casino", Tier = 2, Price = 3500000, Base = 900, Clean = 60000, Upkeep = 4200, PerStaff = 45, StartStaff = 12,
                Items = new[] { ("Slots", 40, 8f), ("Table games", 180, 30f), ("Hotel rooms", 240, 60f), ("Steakhouse and bar", 85, 30f) },
                Roles = new[] { "Dealer", "Cocktail server", "Security", "Pit boss" }, Rival = "The Emerald Palace", Boss = "Vivian Sterling",
                Pitch = "The Golden Ace by Hawks Arena: slots, blackjack, roulette, a high-limit room and a hotel tower with a giant ace on the roof. The house always wins, and it washes more cash than anything in the state.",
                Shift = "Walk the floor", ShiftMove = "Clipboard",
                Ups = new[] { ("Headliner shows", 250000, "+20% customers on weekends"), ("Whale suites", 400000, "+0.5 stars"), ("Sportsbook", 300000, "+15% customers") } },
            new BizDef { Id = "eastgate", Name = "Eastgate Field", Kind = "Airfield", Room = "field", Tier = 1, Price = 450000, Base = 26, Clean = 15000, Upkeep = 900, PerStaff = 30, StartStaff = 2,
                Items = new[] { ("Hangar rent", 450, 60f), ("Fuel", 120, 70f), ("Scenic flights", 180, 40f) },
                Roles = new[] { "Line tech", "Flight instructor", "Ramp agent", "Airport manager" }, Rival = "Maple International", Boss = "Hank Delaney",
                Pitch = "A grass strip out past Eastgate Boulevard: a rusty hangar, a trailer for an office and a windsock. Fix it up and fly your own plane, then pave it into Eastgate Regional, then build Eastgate International with jets at seven gates.",
                Shift = "Fuel the planes", ShiftMove = "Point",
                Ups = new[] { ("Fuel truck", 40000, "+15% customers"), ("Runway lights", 60000, "Night flights: +20% customers"), ("Flight school", 90000, "+0.4 stars") } },
            // ---------- Cars and rooms ----------
            new BizDef { Id = "autobody", Name = "Ironside Auto & Body", Kind = "Auto repair and body shop", Room = "autobody", Tier = 2, Price = 210000, Base = 70, Clean = 7000, Upkeep = 420, PerStaff = 30, StartStaff = 3,
                Items = new[] { ("Oil changes", 69, 25f), ("Repairs", 420, 160f), ("Body and paint", 1200, 420f) },
                Roles = new[] { "Mechanic", "Body tech", "Service writer", "Shop foreman" }, Rival = "QuickLube Express", Boss = "Dez Romero",
                Pitch = "An old brick garage in Silver Bay's port: three bays, a paint booth, a tow truck, and a back room Dez doesn't talk about. Fix cars out front. Strip boosted ones out back.",
                Shift = "Work a bay", ShiftMove = "Repair",
                Ups = new[] { ("Paint booth", 35000, "+15% customers"), ("Second tow truck", 25000, "+0.4 stars"), ("Dyno and tuning", 40000, "+20% customers on weekends") } },
            new BizDef { Id = "starlite", Name = "Starlite Motel", Kind = "Motel", Room = "motel", Tier = 1, Price = 95000, Base = 40, Clean = 4000, Upkeep = 260, PerStaff = 25, StartStaff = 2,
                Items = new[] { ("Rooms by the night", 59, 12f), ("Vending and ice", 3, 1f), ("Weekly rates", 300, 60f) },
                Roles = new[] { "Night clerk", "Housekeeper", "Handyman", "Manager" }, Rival = "Route 9 Inn", Boss = "Earl Pruitt",
                Pitch = "Twelve rooms on two floors round a cracked lot, an ice machine and a sign with a dead letter. Fix it up into the Starlite Inn, then tear out the lot for a pool and make it a real hotel.",
                Shift = "Clean the rooms", ShiftMove = "Wipe",
                Ups = new[] { ("New mattresses", 12000, "+0.4 stars"), ("Free breakfast", 15000, "+15% customers"), ("Online booking", 10000, "+10% customers") } },
            // ---------- Entertainment you own ----------
            new BizDef { Id = "pinline", Name = "Pinline Lanes", Kind = "Bowling alley and arcade", Room = "bowl", Tier = 2, Price = 380000, Base = 120, Clean = 6000, Upkeep = 520, PerStaff = 30, StartStaff = 4,
                Items = new[] { ("Lane rentals", 32, 4f), ("Arcade tokens", 6, 1f), ("Snack bar", 9, 3f), ("Birthday parties", 260, 80f) },
                Roles = new[] { "Lane tech", "Snack bar cook", "Front desk", "Alley manager" }, Rival = "Strike Zone", Boss = "Benny Kowalski",
                Pitch = "The retro bowling alley next to Club Nova: eight lanes, a snack bar, an arcade corner and a claw machine. Run league nights, add cabinets and host birthday parties.",
                Shift = "Oil the lanes", ShiftMove = "Wipe",
                Ups = new[] { ("Cosmic bowling", 30000, "+20% customers at night"), ("League nights", 20000, "+0.4 stars"), ("Party room", 25000, "+15% customers") } },
            new BizDef { Id = "cinema", Name = "Silver Screen Cinema", Kind = "Movie theater", Room = "cinema", Tier = 2, Price = 260000, Base = 140, Clean = 5000, Upkeep = 460, PerStaff = 40, StartStaff = 3,
                Items = new[] { ("Tickets", 14, 5f), ("Popcorn and drinks", 9, 1.5f), ("Private screenings", 450, 90f) },
                Roles = new[] { "Projectionist", "Concessions", "Usher", "Theater manager" }, Rival = "MegaPlex 16", Boss = "Dolores Finch",
                Pitch = "The old single-screen cinema on Pinecrest's Main Street: velvet seats, a popcorn counter and a marquee. Pick what's showing every week and pack the house.",
                Shift = "Run the projector", ShiftMove = "Type",
                Ups = new[] { ("Recliner seats", 40000, "+0.4 stars"), ("Dolby sound", 30000, "+15% customers"), ("Premiere nights", 25000, "+20% customers on weekends") } },
            // ---------- The Harbor (Palm Shores) ----------
            new BizDef { Id = "yachts", Name = "Bayside Yachts", Kind = "Yacht brokerage", Room = "yachts", Tier = 1, Price = 1200000, Base = 3, Clean = 40000, Upkeep = 2400, PerStaff = 1, StartStaff = 3,
                Items = new[] { ("Yacht sales", 18000, 11000f), ("Charter bookings", 2400, 900f), ("Slip rentals", 600, 120f) },
                Roles = new[] { "Yacht broker", "Charter agent", "Dock hand", "Sales director" }, Rival = "Gold Coast Marine", Boss = "Sterling Hayes",
                Pitch = "The Harbor's yacht brokerage in the old Marina Office. Sell cruisers, sailing yachts and superyachts to the rich, book charters and rent out slips. A yacht deal can clean a lot of money in one go.",
                Shift = "Show a yacht to a buyer", ShiftMove = "Point",
                Ups = new[] { ("Superyacht listings", 150000, "+30% sales"), ("Boat show stand", 60000, "+15% customers"), ("Offshore paperwork", 80000, "Cleans up to $120,000 a day") } },
            new BizDef { Id = "harborfish", Name = "Harbor Fish Co.", Kind = "Seafood shack and fish market", Room = "seafood", Tier = 2, Price = 160000, Base = 160, Clean = 4000, Upkeep = 300, PerStaff = 45, StartStaff = 3,
                Items = new[] { ("Fish and chips", 14, 4f), ("Lobster rolls", 28, 11f), ("Fresh fish by the pound", 22, 12f), ("Clam chowder", 9, 2f) },
                Roles = new[] { "Fry cook", "Fishmonger", "Cashier", "Shack manager" }, Rival = "The Crab Pot", Boss = "Gus Moreno",
                Pitch = "A red fish shed on the Harbor: an iced fish case, a lobster tank, fryers and picnic tables. Buy the boats' catch every morning, including yours, and serve the beach crowd.",
                Shift = "Fry a basket of fish", ShiftMove = "Pour",
                Ups = new[] { ("Your own boat's catch", 20000, "Cost of goods -20%"), ("Raw bar", 30000, "+15% customers"), ("Deck seating on the water", 25000, "+0.4 stars") } },
            new BizDef { Id = "reeldeal", Name = "Reel Deal Charters", Kind = "Sport fishing charters", Room = "charter", Tier = 2, Price = 220000, Base = 6, Clean = 5000, Upkeep = 420, PerStaff = 3, StartStaff = 2,
                Items = new[] { ("Half-day trips", 650, 160f), ("Full-day trips", 1300, 340f), ("Sunset cruises", 420, 90f) },
                Roles = new[] { "Captain", "Deckhand", "Booking agent", "Fleet manager" }, Rival = "Blue Water Charters", Boss = "Captain Rhea Lund",
                Pitch = "Charter boats out of the Harbor's Bait & Tackle shed. Take groups out to the fishing grounds for yellowtail and seabass, and keep the reviews and the tips coming.",
                Shift = "Rig the rods", ShiftMove = "Repair",
                Ups = new[] { ("Second sportfisher", 95000, "+40% trips"), ("Fish finder sonar", 20000, "Bigger catches, +0.3 stars"), ("Sunset party cruises", 30000, "+20% trips") } },
        });
        static BizDef[] WithWest(BizDef[] all) { int n = all.Length; Array.Resize(ref all, n + WestEstate.Defs.Length); WestEstate.Defs.CopyTo(all, n); return all; }

        public static BizDef Def(string id) => Array.Find(Defs, d => d.Id == id);

        /// A worker's daily wage from their three visible stats (3-30).
        public static int Wage(BizDef d, int stats)
        {
            int b = d.Tier == 0 ? 140 : d.Tier == 1 ? 110 : 90;
            if (d.Id == "lumen") b = 300;
            if (d.Id == "hawks") b = 220;
            if (d.Id == "news") b = 200;
            return b + stats * b / 30;
        }

        /// How many days a business takes to pay for itself when run plainly (3 stars, fair prices,
        /// no ads, starting staff). Smart running (ads, upgrades, better staff, beating the rival,
        /// more locations, the empire bonus) roughly halves it.
        static float Payback(BizDef d) => d.Special == "Loans" || d.Special == "Contracts" || d.Special == "Bids" ? 110 : d.Tier == 0 ? 45 : d.Tier == 1 ? 40 : 34;

        /// Sets each business's daily customers and staff capacity so the money works out.
        static Ceo()
        {
            foreach (var d in Defs)
            {
                if (d.Items.Length == 0 || d.Id == "hawks") continue;
                float margin = 0;
                foreach (var it in d.Items) margin += it.price - it.cost;
                margin /= d.Items.Length;
                float target = d.Price / Payback(d);
                float wages = d.StartStaff * Wage(d, 17);
                float served = (target + wages + d.Upkeep) / UnityEngine.Mathf.Max(0.5f, margin);
                d.Base = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.RoundToInt(served / ((0.5f + 3f * 0.13f) * (1 - 0.5f * 0.25f))));
                // Starting staff can serve about 10% more than the plain demand, so ads and stars need new hires.
                float perWorker = (0.55f + 5.5f * 0.06f + 5.5f * 0.045f) * (0.55f + 72f / 220f);
                d.PerStaff = UnityEngine.Mathf.Max(1, UnityEngine.Mathf.CeilToInt(served * 1.1f / (d.StartStaff * perWorker)));
            }
        }

        static readonly string[] First = { "Ava", "Marcus", "Lena", "Diego", "Kira", "Owen", "Zoe", "Malik", "Hana", "Ivan", "Rosa", "Tyler", "Nia", "Felix", "Grace", "Omar", "Sade", "Wes", "Lucy", "Jamal", "Bea", "Carlos", "Mei", "Theo" };
        static readonly string[] Last = { "Reed", "Ortiz", "Cho", "Banks", "Novak", "Price", "Kaur", "Lopez", "Grant", "Ito", "Shaw", "Moreno", "Hart", "Ruiz", "Fox", "Adams", "Park", "Wolfe" };
        public static string Name(Random r) => First[r.Next(First.Length)] + " " + Last[r.Next(Last.Length)];

        /// A name by number, for when a list of people shouldn't share first names.
        public static string Name(int first, int last) => First[first % First.Length] + " " + Last[last % Last.Length];

        public static readonly string[] SupplierNames = { "Budget", "Standard", "Premium" };
        public static readonly float[] SupplierCost = { 0.8f, 1f, 1.25f };
        public static readonly float[] SupplierStars = { -0.5f, 0, 0.5f };
        public static readonly string[] AdNames = { "No ads", "Flyers", "Social media", "TV and billboards" };
        public static readonly int[] AdCost = { 0, 100, 400, 1500 };
        public static readonly float[] AdLift = { 0, 0.1f, 0.22f, 0.4f };
        public static readonly string[] WashNames = { "Off", "Safe", "Max" };

        public static string Stars(float s)
        {
            int full = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.RoundToInt(s), 0, 5);
            return new string('★', full) + new string('☆', 5 - full) + " " + s.ToString("0.0");
        }
    }
}
