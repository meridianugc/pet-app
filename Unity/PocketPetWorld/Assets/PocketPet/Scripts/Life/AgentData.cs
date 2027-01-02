using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One thing an agent did, for their page.
    [Serializable]
    public class AgentNote { public int day; public string at, icon, text; }

    /// A business agent: runs every business you own in one sector.
    [Serializable]
    public class BizAgent
    {
        public string sector, name;
        public int model;                // look seed
        public int eye, calm, deal;      // 1-10: finds good people, handles surprises, saves money and wins bids
        public int pay, cut;             // a day, and percent of what the sector makes
        public int hired;                // day
        public int style = 1;            // how much of the profit they may put back in: see Sectors.Share
        public int level = 1;
        public float xp;
        public int fund;                 // what they may still spend on growing: only ever a share of profit already made
        public int lastPay, lastMade, made, hires, calls;
        public List<AgentNote> log = new List<AgentNote>();

        public int Total => eye + calm + deal;
    }

    /// The seven kinds of business an agent can run, who applies, and what they cost. No scene code.
    public static class Sectors
    {
        public class Sector { public string Id, Name, Icon, Color; public string[] Words; }

        /// The order matters: the first one whose words fit a business's kind gets it. Shops take the rest.
        public static readonly Sector[] All =
        {
            new Sector { Id = "food", Name = "Food & drink", Icon = "fork-and-knife-with-plate", Color = "#D9573A", Words = new[] { "burger", "brew", "pizz", "coffee", "cafe", "café", "bar ", "trattoria", "gelat", "ice cream", "winery", "restaurant", "bakery", "seafood", "food", "pub ", "diner", "bistro", "tavern", "taproom", "tapas", "noodle", "tea house" } },
            new Sector { Id = "stays", Name = "Hotels & stays", Icon = "hotel", Color = "#3D6DA8", Words = new[] { "hotel", "motel", "resort", "lodge", "glamping", "cabins", "hostel", " inn ", "guesthouse" } },
            new Sector { Id = "fun", Name = "Fun & sports", Icon = "ferris-wheel", Color = "#8E44AD", Words = new[] { "casino", " team", "gym", "golf", "amusement", "kart", "bowling", "movie", "theater", "theatre", "record label", "club", "arcade", "music", "museum", " park " } },
            new Sector { Id = "shops", Name = "Shops & style", Icon = "shopping-bags", Color = "#C2418C", Words = new string[0] },
            new Sector { Id = "wheels", Name = "Cars, boats & planes", Icon = "automobile", Color = "#C8732B", Words = new[] { "truck", "boat", "gondola", "helicopter", "bike", "scooter", "auto ", "car ", "cars", "yacht", "airfield", "charter", "ferry", "taxi", "garage", "cruise", "motorcycle" } },
            new Sector { Id = "money", Name = "Banks, tech & building", Icon = "bank", Color = "#2E8C5A", Words = new[] { "bank", "startup", "tech ", "tv station", "construction", "storage", "logging", "sawmill", "shipyard", "factory", "insurance", "newspaper", "mining" } },
            new Sector { Id = "property", Name = "Real estate", Icon = "office-building", Color = "#C9962E", Words = new string[0] },
        };

        // Looked at in this order: "Casino and resort" is fun, "Ski resort" is a stay, "Food truck" is food.
        static readonly string[] Order = { "money", "fun", "stays", "food", "wheels" };
        static readonly Dictionary<string, string> found = new Dictionary<string, string>();

        public static Sector Get(string id) => Array.Find(All, s => s.Id == id);

        public static string Of(BizDef d)
        {
            if (!string.IsNullOrEmpty(d.Sector)) return d.Sector;
            if (found.TryGetValue(d.Id, out var s)) return s;
            return found[d.Id] = OfWords(d.Kind);
        }

        /// The sector that fits a few words about a business.
        public static string OfWords(string what)
        {
            string kind = " " + what.ToLowerInvariant() + " ";
            foreach (var id in Order)
                foreach (var w in Get(id).Words)
                    if (kind.Contains(w)) return id;
            return "shops";
        }

        public static readonly string[] StyleNames = { "Keep it lean", "Grow steadily", "Grow fast" };
        public static readonly string[] StyleIcons = { "locked", "seedling", "chart-increasing" };
        public static readonly float[] Share = { 0, 0.15f, 0.35f };

        public const int MaxLevel = 10;
        public static int Need(int level) => 20 + level * 15;

        /// The three people looking for the job this week: a talent spotter, a calm hand and a deal maker.
        public static List<BizAgent> Applicants(string sector, int day)
        {
            var l = new List<BizAgent>();
            int n = Array.FindIndex(All, s => s.Id == sector);
            for (int i = 0; i < 3; i++)
            {
                // Close seeds give look-alikes, so they are spread far apart first.
                int week = day / 7; var rng = new System.Random((int)(((uint)(week * 64 + n * 4 + i + 1) * 2654435761u) >> 1));
                for (int k = 0; k < 8; k++) rng.Next();
                var a = new BizAgent { sector = sector, name = Ceo.Name(n * 3 + i + week * 5, rng.Next(1000)), model = rng.Next(100000), eye = 3 + rng.Next(4), calm = 3 + rng.Next(4), deal = 3 + rng.Next(4) };
                if (i == 0) a.eye = 7 + rng.Next(3); else if (i == 1) a.calm = 7 + rng.Next(3); else a.deal = 7 + rng.Next(3);
                a.pay = Mathf.RoundToInt((150 + a.Total * 20) / 10f) * 10;
                a.cut = a.Total >= 20 ? 5 : a.Total >= 17 ? 4 : 3;
                l.Add(a);
            }
            return l;
        }

        /// What someone is best at: 0 people, 1 surprises, 2 money.
        public static int Best(BizAgent a) => a.eye >= a.calm && a.eye >= a.deal ? 0 : a.calm >= a.deal ? 1 : 2;
        public static readonly string[] Titles = { "Talent spotter", "Cool head", "Deal maker" };
        public static readonly string[] TitleLines = { "Finds the best people and keeps them", "Surprises usually end well", "Pays less and wins more bids" };
        public static readonly string[] TraitNames = { "People", "Surprises", "Deals" };
        public static readonly string[] TraitIcons = { "eyes", "lotus-position", "handshake" };
        public static int Trait(BizAgent a, int k) => k == 0 ? a.eye : k == 1 ? a.calm : a.deal;

        /// They learn on the job. True when they went up a level.
        public static bool Learn(BizAgent a, float points)
        {
            if (a.level >= MaxLevel) return false;
            a.xp += points;
            if (a.xp < Need(a.level)) return false;
            a.xp -= Need(a.level); a.level++;
            if (a.eye <= a.calm && a.eye <= a.deal) a.eye = Mathf.Min(10, a.eye + 1); else if (a.calm <= a.deal) a.calm = Mathf.Min(10, a.calm + 1); else a.deal = Mathf.Min(10, a.deal + 1);
            return true;
        }

        /// The price that earns the most: a little over fair when the goods cost a lot, never so high that stars suffer.
        public static int BestPrice(float ticket, float cost, bool full)
        {
            float r = ticket <= 0 ? 1 : 1 + cost / (2 * ticket);
            if (full) r = 1.15f;                                  // people are being turned away: fewer, better paying
            return Mathf.RoundToInt(Mathf.Clamp(r, 1, 1.15f) * 20) * 5;
        }

        /// The ads that bring in more than they cost (`plain`: customers a day without any, `margin`: earned on each).
        public static int BestAds(float plain, float capacity, float margin, Func<int, int> cost)
        {
            int best = 0; float most = float.MinValue;
            for (int i = 0; i < Ceo.AdCost.Length; i++)
            {
                float v = Mathf.Min(capacity, plain * (1 + Ceo.AdLift[i])) * margin - cost(i);
                if (v > most + 1) { most = v; best = i; }
            }
            return best;
        }
    }
}
