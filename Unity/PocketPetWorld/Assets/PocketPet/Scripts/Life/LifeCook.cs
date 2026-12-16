using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Cooking a real recipe, step by step, at any stove: chop, knead and whisk by tapping
    /// fast; sear, flip and pour by stopping a meter at the right moment. Better steps make
    /// a better dish. With your partner the steps alternate (you chop, they stir), then you
    /// sit down and eat it together.
    public partial class Life
    {
        enum CookStep { Mash, Meter, Power }
        static readonly (string name, string dish, (string what, string hint, CookStep kind)[] steps)[] Recipes =
        {
            ("Homemade pasta", "fresh garlic pasta", new[]
            {
                ("Knead the dough", "Tap fast to knead", CookStep.Mash),
                ("Roll it thin", "Stop in the green for even sheets", CookStep.Meter),
                ("Chop the garlic", "Tap fast to chop", CookStep.Mash),
                ("Toss it in the pan", "Tap near the top for a big toss", CookStep.Power),
                ("Plate it up", "Stop in the green for a pretty swirl", CookStep.Meter),
            }),
            ("Street tacos", "carne asada tacos", new[]
            {
                ("Chop the onions and cilantro", "Tap fast to chop", CookStep.Mash),
                ("Sear the steak", "Stop in the green for a perfect sear", CookStep.Meter),
                ("Warm the tortillas", "Stop in the green before they burn", CookStep.Meter),
                ("Squeeze the lime", "Tap fast to squeeze", CookStep.Mash),
                ("Build the tacos", "Stop in the green", CookStep.Meter),
            }),
            ("Fluffy pancakes", "a stack of berry pancakes", new[]
            {
                ("Whisk the batter", "Tap fast to whisk", CookStep.Mash),
                ("Pour just right", "Stop in the green for a round pancake", CookStep.Meter),
                ("Flip!", "Tap near the top for a high flip", CookStep.Power),
                ("Add the berries", "Tap fast to scatter berries", CookStep.Mash),
                ("Drizzle the syrup", "Stop in the green", CookStep.Meter),
            }),
            ("Veggie stir fry", "a sizzling stir fry", new[]
            {
                ("Chop the veggies", "Tap fast to chop", CookStep.Mash),
                ("Heat the wok", "Stop in the green: hot, not smoking", CookStep.Meter),
                ("Toss it all", "Tap near the top for a big toss", CookStep.Power),
                ("Pour the sauce", "Stop in the green", CookStep.Meter),
                ("Plate it up", "Stop in the green", CookStep.Meter),
            }),
        };

        bool cooking, cookCoop;
        int cookRecipe, cookSide;
        readonly Dictionary<int, float> cookScores = new Dictionary<int, float>();
        Thing cookStove;

        /// Adds "Cook a recipe" to every stove in the game.
        void SetUpCooking()
        {
            foreach (var t in FindObjectsByType<Thing>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.Id != "stove") continue;
                var stove = t;
                t.Add(new Act { Name = "Cook a recipe step by step", Minutes = 1, Cost = 10, Line = "Let's make something good.", Blocked = s => cooking ? "You're already cooking" : null, OnDone = l => l.PickRecipe(stove, false, 0) });
            }
        }

        void PickRecipe(Thing stove, bool coop, int side)
        {
            var list = new List<Hud.Choice>();
            for (int i = 0; i < Recipes.Length; i++)
            {
                int r = i;
                list.Add(new Hud.Choice { Title = Recipes[i].name, Sub = Recipes[i].steps.Length + " steps", Pick = () => { if (coop) link?.Send("K|go|" + r, true); StartCooking(stove, r, coop, side); } });
            }
            Hud.OpenMenu(coop ? "What are we making?" : "What are you making?", Camera.main.WorldToScreenPoint(stove.transform.position + Vector3.up), list);
        }

        void StartCooking(Thing stove, int recipe, bool coop, int side)
        {
            cooking = true; cookCoop = coop; cookRecipe = recipe; cookSide = side; cookStove = stove;
            cookScores.Clear();
            You.ResetAll();
            You.Place(stove.Stand + (coop && side == 1 ? stove.transform.right * 0.8f : Vector3.zero), stove.Face);
            Rig.Mode = CameraRig.View.Overview;
            Rig.FollowTarget = null;
            Rig.Focus = stove.Stand + Vector3.up * 0.8f; Rig.Yaw = stove.Face + 180; Rig.Pitch = 32; Rig.Distance = 5.5f;
            StartCoroutine(CookLoop());
        }

        IEnumerator CookLoop()
        {
            var r = Recipes[cookRecipe];
            Hud.Say(r.name + "! " + (cookCoop ? "You take turns on the steps." : r.steps.Length + " steps."), Pink, 3f);
            yield return Wait(1.2f);
            for (int i = 0; i < r.steps.Length && cooking; i++)
            {
                var st = r.steps[i];
                bool mine = !cookCoop || i % 2 == cookSide;
                string label = "Step " + (i + 1) + " of " + r.steps.Length + " · " + st.what;
                if (!mine)
                {
                    Hud.Say(MateName + " is on it: " + st.what.ToLower() + "...", Pink, 3f);
                    float waited = 0;
                    while (cooking && !cookScores.ContainsKey(i) && waited < 40) { waited += Time.unscaledDeltaTime; yield return null; }
                    if (!cookScores.ContainsKey(i)) cookScores[i] = 0.6f;
                    float s = cookScores[i];
                    Hud.Say(MateName + ": " + (s > 0.9f ? "nailed it!" : s > 0.6f ? "looking good." : "oops, a little messy."), Pink, 2f);
                    yield return Wait(0.8f);
                    continue;
                }
                float score = 0;
                You.Look.Play("pickup", true);
                switch (st.kind)
                {
                    case CookStep.Mash: yield return MiniMash(label, st.hint, 4.5f, 16, v => score = v); break;
                    case CookStep.Meter: yield return MiniMeter(label, st.hint, 3.0f, 0.22f, p => score = MeterScore(p, 0.22f)); break;
                    case CookStep.Power: yield return MiniPower(label, st.hint, 1.6f, p => score = Mathf.Clamp01(p * 1.15f)); break;
                }
                if (!cooking) yield break;
                cookScores[i] = score;
                if (cookCoop) link?.Send("K|s|" + i + "|" + F(score), true);
                Sfx(score > 0.7f ? "impactPlate_light_000" : "impactSoft_medium_000", 0.5f);
                if (score > 0.9f) Burst(cookStove.transform.position + Vector3.up * 1.1f, Hud.Gold);
                yield return Wait(0.5f);
            }
            if (!cooking) yield break;
            float total = 0;
            foreach (var v in cookScores.Values) total += v;
            float q = total / Mathf.Max(1, r.steps.Length);
            int stars = Mathf.Clamp(Mathf.RoundToInt(q * 5), 1, 5);
            string verdict = stars >= 5 ? "Restaurant quality!" : stars >= 4 ? "Delicious." : stars >= 3 ? "Pretty good." : "Edible... mostly.";
            Hud.Say(new string('★', stars) + new string('☆', 5 - stars) + "  " + verdict, Hud.Gold, 3.5f);
            Toast("You made " + r.dish + ". " + verdict);
            Sfx("jingle_skill", 0.5f);
            GainXp(Skill.Cooking, 60 + stars * 25);
            cooking = false;
            yield return Wait(1.5f);
            if (cookCoop && together == "cook")
            {
                // Sit down and eat it together.
                string key = ShopIn == Cottage ? "c:dinner" : "dinner";
                together = "dinner";
                if (seats.TryGetValue(key, out var pair)) { var t = pair[cookSide]; GoTo(t, t.Acts[0].Name); }
            }
            else
            {
                Save.needs[(int)Need.Hunger] = Mathf.Min(100, Save.needs[(int)Need.Hunger] + 30 + stars * 10);
                Save.needs[(int)Need.Fun] = Mathf.Min(100, Save.needs[(int)Need.Fun] + stars * 4);
                Rig.FollowTarget = You.transform;
            }
        }

        void StopCooking(bool tell)
        {
            if (!cooking) return;
            cooking = false;
            if (tell && cookCoop) link?.Send("K|q", true);
            MiniClose();
        }

        /// A cooking message from your partner.
        void MateCook(string[] p)
        {
            switch (p[1])
            {
                case "go": if (p.Length >= 3 && !cooking) { var st = HostStove(); if (st != null) StartCooking(st, Mathf.Clamp(Pi(p[2]), 0, Recipes.Length - 1), true, 1); } break;
                case "s": if (p.Length >= 4) cookScores[Pi(p[2])] = Pf(p[3]); break;
                case "q": if (cooking) { cookCoop = false; Toast(MateName + " stepped away from the stove. You'll finish up."); } break;
            }
        }

        /// The stove for a plan together: at the cottage when you're in it, else the house kitchen.
        Thing HostStove()
        {
            Thing best = null; float bestD = float.MaxValue;
            foreach (var t in FindObjectsByType<Thing>(FindObjectsSortMode.None))
            {
                if (t.Id != "stove") continue;
                float d = (t.transform.position - You.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = t; }
            }
            return best;
        }

        /// Plans together: cook a recipe in the host's kitchen. Whoever asked picks the recipe.
        void CookTogether(int seat)
        {
            if (cooking) StopCooking(false);
            var st = HostStove();
            if (st == null) return;
            if (seat == 0) PickRecipe(st, true, 0);
            else
            {
                You.ResetAll();
                You.Place(st.Stand + st.transform.right * 0.8f, st.Face);
                Hud.Say(MateName + " is picking the recipe...", Pink, 3f);
            }
        }
    }
}
