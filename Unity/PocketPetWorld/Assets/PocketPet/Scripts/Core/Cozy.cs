using System;
using UnityEngine;

namespace PocketPet
{
    /// The cozy rating: how homey the house feels from what's been built and
    /// decorated. Each new star pays a reward, and a cozier home gets visitors:
    /// neighbor friends drop by once a day to say hi at the front door.
    public class Cozy : MonoBehaviour
    {
        public static Cozy Instance;
        public static readonly int[] Stars = { 0, 15, 35, 60, 90, 130 };
        public static readonly string[] Names = { "Bare", "Getting cozy", "Cozy", "Snug", "Dreamy", "Storybook home" };

        Pet pet;
        GameHud hud;
        House house;
        Social social;
        DayCycle day;
        NeighborPet visitor;
        float visitLeft, checkIn = 20f;
        bool greeted;

        public int Score { get; private set; }
        public int Tier => TierOf(Score);
        public event Action Changed;

        public static int TierOf(int score) { int t = 0; for (int i = 0; i < Stars.Length; i++) if (score >= Stars[i]) t = i; return t; }

        public static Cozy Build(Transform parent, Pet pet, GameHud hud, House house, Social social, DayCycle day)
        {
            var go = new GameObject("Cozy");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Cozy>();
            Instance = c;
            c.pet = pet; c.hud = hud; c.house = house; c.social = social; c.day = day;
            c.Recount(false);
            house.Changed += () => c.Recount(true);
            return c;
        }

        /// Decor and yard pieces count most, then variety, then extra rooms.
        void Recount(bool reward)
        {
            int score = 0;
            var kinds = new System.Collections.Generic.HashSet<string>();
            foreach (var placed in house.Placed)
            {
                if (placed == null || placed.Item == null) continue;
                score += placed.Item.Category == "Decor" || placed.Item.Category == "Yard" ? 3 : 2;
                if (kinds.Add(placed.Item.Id)) score += 1;
            }
            foreach (var e in house.Expansions) if (e.Owned) score += 8;
            Score = score;
            Changed?.Invoke();
            int tier = Tier;
            if (tier <= pet.Progress.cozyTier) return;
            int from = pet.Progress.cozyTier;
            pet.Progress.cozyTier = tier;
            if (!reward) { pet.Save(); return; }
            int bricks = 0;
            for (int t = from + 1; t <= tier; t++) bricks += 25 * t;
            pet.AddBricks(bricks);
            var treasure = Goals.Treasures[UnityEngine.Random.Range(0, Goals.Treasures.Count)];
            if (!pet.Progress.collection.Contains(treasure.Id)) pet.Progress.collection.Add(treasure.Id);
            hud.ShowToast("Home is now " + Names[tier].ToLowerInvariant() + " (" + tier + " stars)!  +" + bricks + " bricks and a " + treasure.Name.ToLowerInvariant()
                + (tier == 1 ? ". Friends will start visiting!" : ""));
            pet.First("cozy-" + tier, "Home reached " + tier + " cozy stars");
            Juice.Burst(pet.transform.position + Vector3.up, Shapes.Hex("#FFB36B"), 50);
            Juice.Play("fanfare");
            pet.Save();
        }

        public static string Line(int score)
        {
            int t = TierOf(score);
            return t + " of " + (Stars.Length - 1) + " stars  ·  " + Names[t] + (t < Stars.Length - 1 ? "  ·  " + (Stars[t + 1] - score) + " to next" : "");
        }

        string Today => DateTime.Now.ToString("yyyy-MM-dd");

        void Update()
        {
            if (visitor != null)
            {
                visitLeft -= Time.deltaTime;
                float d = Vector3.Distance(visitor.transform.position, pet.transform.position);
                if (!greeted && d < 2.5f)
                {
                    greeted = true;
                    var f = Friends.Of(pet.Progress, visitor.Kind.Id);
                    f.points += 4;
                    hud.ShowToast(visitor.Kind.Name + ": \"I love what you did with the place!\"  +4 friendship");
                    pet.Body.Bounce(); visitor.Body.Bounce();
                    Juice.Burst(visitor.transform.position + Vector3.up, Shapes.Hex("#FF9DB5"), 20);
                    pet.Save();
                    visitLeft = Mathf.Min(visitLeft, 20f);
                }
                if (visitLeft <= 0) { visitor.Visit = null; visitor = null; }
                return;
            }
            checkIn -= Time.deltaTime;
            if (checkIn > 0) return;
            checkIn = 30f;
            float now = day != null ? day.Now : 12f;
            if (Tier < 1 || pet.Progress.lastVisit == Today || now < 10 || now > 19 || social == null || social.Neighbors.Count == 0) return;
            if (TownEvents.Active) return;
            pet.Progress.lastVisit = Today;
            visitor = social.Neighbors[UnityEngine.Random.Range(0, social.Neighbors.Count)];
            visitor.Visit = house.FrontDoor + new Vector3(0.6f, 0, -1.4f);
            visitLeft = 90f + Tier * 20f;
            greeted = false;
            hud.ShowToast(visitor.Kind.Name + " is coming over to visit! Meet them at the front door.");
            pet.Save();
        }
    }
}
