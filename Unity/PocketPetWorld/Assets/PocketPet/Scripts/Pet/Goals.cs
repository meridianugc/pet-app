using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Wishes are small things the pet asks for today. Dreams are big life goals.
    /// Collections are the bugs, shells, flowers and recipes it finds along the way.
    public static class Goals
    {
        // ---------- Wishes ----------

        public class WishKind
        {
            public string Id, Text, Match;   // Match: an action label, or "place:<name>", or "hug"
            public int Count = 1;
            public LifeStage Min = LifeStage.Baby;
            public bool Outdoors;
        }

        public static readonly List<WishKind> Wishes = new List<WishKind>
        {
            new WishKind { Id = "hug3", Text = "Wants 3 hugs", Match = "hug", Count = 3 },
            new WishKind { Id = "bubble", Text = "Wants a bubble bath", Match = "Bubble bath" },
            new WishKind { Id = "teddy", Text = "Wants to play with teddy", Match = "Play with teddy" },
            new WishKind { Id = "dance", Text = "Wants to dance", Match = "Dance" },
            new WishKind { Id = "pond", Text = "Wants to splash in the pond", Match = "Splash around", Outdoors = true },
            new WishKind { Id = "treat", Text = "Wants a treat at the cafe", Match = "Have a treat", Outdoors = true },
            new WishKind { Id = "toy", Text = "Wants a new toy", Match = "Buy a toy", Outdoors = true },
            new WishKind { Id = "read", Text = "Wants to read a book", Match = "Read a book", Min = LifeStage.Kid },
            new WishKind { Id = "paint", Text = "Wants to paint", Match = "Paint", Min = LifeStage.Kid },
            new WishKind { Id = "hike", Text = "Wants to hike to the top", Match = "Hike to the top", Min = LifeStage.Kid, Outdoors = true },
            new WishKind { Id = "slide", Text = "Wants to go down the slide", Match = "Go down the slide", Min = LifeStage.Kid, Outdoors = true },
            new WishKind { Id = "plant", Text = "Wants to plant something", Match = "Plant seeds", Min = LifeStage.Kid },
            new WishKind { Id = "cook", Text = "Wants to cook dinner", Match = "Cook a meal", Min = LifeStage.Teen },
            new WishKind { Id = "work", Text = "Wants to work a shift", Match = "Work a shift", Min = LifeStage.Teen, Outdoors = true },
            new WishKind { Id = "groceries", Text = "Wants to go grocery shopping", Match = "Get groceries", Min = LifeStage.Kid, Outdoors = true },
            new WishKind { Id = "hi", Text = "Wants to say hi to a neighbor", Match = "Say hi", Outdoors = true },
            new WishKind { Id = "tag", Text = "Wants to play tag with a friend", Match = "Play tag", Min = LifeStage.Kid, Outdoors = true },
            new WishKind { Id = "event", Text = "Wants to join the town event", Match = "event", Outdoors = true },
            new WishKind { Id = "find", Text = "Wants to find something new", Match = "find", Outdoors = true },
        };

        [Serializable]
        public class Wish { public string id; public int done; public string date; }

        public static WishKind Kind(string id) => Wishes.Find(w => w.Id == id);

        /// Three wishes, picked fresh each day.
        public static void Refresh(Progress p)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (p.wishes == null) p.wishes = new List<Wish>();
            p.wishes.RemoveAll(w => w.date != today || Kind(w.id) == null);
            int doneToday = p.wishesDone == null ? 0 : p.wishesDone.FindAll(x => x.StartsWith(today)).Count;
            int guard = 0;
            // Three small wishes a day. Finish all three to keep the streak going.
            while (p.wishes.Count + doneToday < Daily.PerDay && guard++ < 60)
            {
                var k = Wishes[UnityEngine.Random.Range(0, Wishes.Count)];
                if (k.Min > p.Stage || p.wishes.Exists(w => w.id == k.Id) || (p.wishesDone != null && p.wishesDone.Contains(today + k.Id))) continue;
                p.wishes.Add(new Wish { id = k.Id, date = today });
            }
        }

        /// Counts something the pet did toward its wishes. Returns the granted wish, if any.
        public static WishKind Progress(Progress p, string what)
        {
            if (p.wishes == null) return null;
            foreach (var w in p.wishes)
            {
                var k = Kind(w.id);
                if (k == null || !string.Equals(k.Match, what, StringComparison.OrdinalIgnoreCase)) continue;
                w.done++;
                if (w.done < k.Count) return null;
                p.wishes.Remove(w);
                if (p.wishesDone == null) p.wishesDone = new List<string>();
                p.wishesDone.Add(DateTime.Now.ToString("yyyy-MM-dd") + k.Id);
                if (p.wishesDone.Count > 60) p.wishesDone.RemoveAt(0);
                p.wishesGranted++;
                return k;
            }
            return null;
        }

        // ---------- Dreams ----------

        public class Dream
        {
            public string Id, Text;
            public Func<Pet, int> Value;   // current progress
            public int Target;
            public int Reward;
        }

        public static readonly List<Dream> Dreams = new List<Dream>
        {
            new Dream { Id = "grow", Text = "Grow all the way up", Value = p => p.Progress.level, Target = 10, Reward = 200 },
            new Dream { Id = "wishes", Text = "Have 20 wishes come true", Value = p => p.Progress.wishesGranted, Target = 20, Reward = 150 },
            new Dream { Id = "collector", Text = "Find 15 different treasures", Value = p => p.Progress.collection?.Count ?? 0, Target = 15, Reward = 150 },
            new Dream { Id = "gardener", Text = "Harvest 10 crops", Value = p => p.Progress.harvests, Target = 10, Reward = 100 },
            new Dream { Id = "master", Text = "Get any skill to level 5", Value = p => { int best = 0; foreach (var s in Personality.Skills) best = Mathf.Max(best, p.Progress.SkillLevel(s)); return best; }, Target = 5, Reward = 150 },
            new Dream { Id = "builder", Text = "Fill the house with 45 things", Value = p => UnityEngine.Object.FindFirstObjectByType<House>()?.Placed.Count ?? 0, Target = 45, Reward = 120 },
            new Dream { Id = "career", Text = "Reach the top of a career", Value = p => p.Progress.careerLevel * (string.IsNullOrEmpty(p.Progress.career) ? 0 : 1), Target = 5, Reward = 250 },
            new Dream { Id = "bestie", Text = "Make a best friend", Value = p => Friends.BestFriends(p.Progress), Target = 1, Reward = 200 },
            new Dream { Id = "ribbons", Text = "Win 5 gold ribbons at town events", Value = p => TownEvents.Golds(p.Progress), Target = 5, Reward = 200 },
            new Dream { Id = "family", Text = "Adopt a little one and raise them", Value = p => string.IsNullOrEmpty(p.Progress.kid) ? 0 : p.Progress.kidLevel, Target = 10, Reward = 300 },
            new Dream { Id = "explorer", Text = "Visit every place in town", Value = p => p.Journal.places.Count, Target = 12, Reward = 120 },
        };

        // ---------- Collections ----------

        public class Treasure
        {
            public string Id, Name, Set, Color;
            public int Rarity;   // 1 common, 2 uncommon, 3 rare
        }

        public static readonly string[] Sets = { "Bugs", "Shells", "Flowers", "Recipes" };

        public static readonly List<Treasure> Treasures = new List<Treasure>
        {
            new Treasure { Id = "ladybug", Name = "Ladybug", Set = "Bugs", Color = "#E45B5B", Rarity = 1 },
            new Treasure { Id = "bee", Name = "Bumblebee", Set = "Bugs", Color = "#FFC93C", Rarity = 1 },
            new Treasure { Id = "butterfly", Name = "Blue butterfly", Set = "Bugs", Color = "#7FA8FF", Rarity = 2 },
            new Treasure { Id = "firefly", Name = "Firefly", Set = "Bugs", Color = "#E8FF7A", Rarity = 2 },
            new Treasure { Id = "beetle", Name = "Rainbow beetle", Set = "Bugs", Color = "#B98CFF", Rarity = 3 },
            new Treasure { Id = "snail", Name = "Pond snail", Set = "Shells", Color = "#C9A27E", Rarity = 1 },
            new Treasure { Id = "clam", Name = "Little clam", Set = "Shells", Color = "#F3E2D0", Rarity = 1 },
            new Treasure { Id = "spiral", Name = "Spiral shell", Set = "Shells", Color = "#FFB38A", Rarity = 2 },
            new Treasure { Id = "pearl", Name = "Pearl", Set = "Shells", Color = "#FFFFFF", Rarity = 3 },
            new Treasure { Id = "daisy", Name = "Daisy", Set = "Flowers", Color = "#FFFFFF", Rarity = 1 },
            new Treasure { Id = "tulip", Name = "Tulip", Set = "Flowers", Color = "#FF7FA6", Rarity = 1 },
            new Treasure { Id = "sunflower", Name = "Sunflower", Set = "Flowers", Color = "#FFC93C", Rarity = 2 },
            new Treasure { Id = "bluebell", Name = "Bluebell", Set = "Flowers", Color = "#7FA8FF", Rarity = 2 },
            new Treasure { Id = "rainbowrose", Name = "Rainbow rose", Set = "Flowers", Color = "#B98CFF", Rarity = 3 },
            new Treasure { Id = "pancakes", Name = "Pancakes", Set = "Recipes", Color = "#E8B46A", Rarity = 1 },
            new Treasure { Id = "soup", Name = "Veggie soup", Set = "Recipes", Color = "#FF9F5A", Rarity = 1 },
            new Treasure { Id = "pie", Name = "Strawberry pie", Set = "Recipes", Color = "#E45B5B", Rarity = 2 },
            new Treasure { Id = "cake", Name = "Birthday cake", Set = "Recipes", Color = "#FFD1E3", Rarity = 3 },
        };

        /// What set can be found from an action, or null.
        public static string SetFor(string label, bool outdoors)
        {
            string l = label.ToLowerInvariant();
            if (l.Contains("cook") || l.Contains("treat") || l.Contains("groceries") || l.Contains("harvest")) return "Recipes";
            if (l.Contains("splash") || l.Contains("ducks") || l.Contains("sand")) return "Shells";
            if (l.Contains("hike") || l.Contains("hill") || l.Contains("water")) return "Flowers";
            if (outdoors) return "Bugs";
            return null;
        }

        /// Maybe finds a treasure from a set. New ones are likelier than repeats.
        public static Treasure TryFind(Progress p, string set)
        {
            if (set == null || UnityEngine.Random.value > 0.55f) return null;
            if (p.collection == null) p.collection = new List<string>();
            var pool = Treasures.FindAll(t => t.Set == set);
            float total = 0;
            foreach (var t in pool) total += Weight(t, p);
            float roll = UnityEngine.Random.value * total;
            foreach (var t in pool)
            {
                roll -= Weight(t, p);
                if (roll > 0) continue;
                if (p.collection.Contains(t.Id)) return null;
                p.collection.Add(t.Id);
                return t;
            }
            return null;
        }

        static float Weight(Treasure t, Progress p) => (t.Rarity == 1 ? 6f : t.Rarity == 2 ? 3f : 1f) * (p.collection.Contains(t.Id) ? 0.4f : 1f);
    }
}
