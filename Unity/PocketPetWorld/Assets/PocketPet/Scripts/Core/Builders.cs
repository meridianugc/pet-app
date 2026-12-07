using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// One thing being built. Saved so builds keep going while the app is closed.
    [Serializable]
    public class BuildJob
    {
        public string key;      // "id|x|z|r" of the placed item
        public long start;      // unix seconds when a bot started (0 = waiting for a bot)
        public int seconds;     // how long it takes in total
        public int helped;      // seconds Mochi has knocked off by helping
    }

    /// Builder bots and build timers. Bigger things take a little while to build:
    /// a bot flies over and hammers away while the piece rises out of the ground.
    /// Mochi pops on a hard hat to help when it's close by. More bots build more at once.
    public class Builders : MonoBehaviour
    {
        public static Builders Instance { get; private set; }
        public static readonly string[] BotNames = { "Bolt", "Nut", "Sprocket" };
        public static readonly int[] BotCosts = { 0, 150, 400 };

        Pet pet;
        GameHud hud;
        House house;

        class Site
        {
            public BuildJob Job;
            public PlacedItem Placed;
            public Interactable Use;      // the finished item's actions, held back until it's done
            public Interactable Spot;     // "Help build"
            public GameObject Scaffold;
            public TextMesh Clock;
            public Transform Visual;
            public Vector3 BaseScale;
            public int Bot = -1;
        }

        readonly List<Site> sites = new List<Site>();
        readonly List<Transform> bots = new List<Transform>();
        bool wearingHat;

        Progress P => pet.Progress;
        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        public int BotCount => Mathf.Clamp(P.bots, 1, BotNames.Length);
        public int Busy => sites.FindAll(s => s.Job.start > 0).Count;

        public static Builders Build(Transform parent, Pet pet, GameHud hud, House house)
        {
            var go = new GameObject("Builders");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<Builders>();
            b.pet = pet; b.hud = hud; b.house = house;
            Instance = b;
            if (pet.Progress.jobs == null) pet.Progress.jobs = new List<BuildJob>();
            for (int i = 0; i < b.BotCount; i++) b.MakeBot(i);
            // Pick up builds that were going on when the app closed.
            foreach (var job in new List<BuildJob>(pet.Progress.jobs))
            {
                var placed = house.Placed.Find(p => Key(p) == job.key);
                if (placed == null) { pet.Progress.jobs.Remove(job); continue; }
                b.Attach(placed, job);
            }
            return b;
        }

        static string Key(PlacedItem p) => p.Item.Id + "|" + p.Anchor.x + "|" + p.Anchor.y + "|" + p.Rot;

        /// How long something takes to build, from its price. Small things are instant.
        public static int SecondsFor(BuildItem item)
        {
            if (item.Cost < 25) return 0;
            if (item.Cost < 60) return 20;
            if (item.Cost < 120) return 60;
            if (item.Cost < 200) return 150;
            return 300;
        }

        public static string Pretty(int seconds) => seconds >= 60 ? (seconds / 60) + ":" + (seconds % 60).ToString("00") : seconds + "s";

        /// Called by build mode right after a new piece is bought and placed.
        public void Begin(PlacedItem placed)
        {
            int seconds = SecondsFor(placed.Item);
            if (seconds == 0 || placed == null) return;
            var job = new BuildJob { key = Key(placed), seconds = seconds };
            P.jobs.Add(job);
            Attach(placed, job);
            StartWaiting();
            var site = sites[sites.Count - 1];
            hud.ShowToast(site.Job.start > 0
                ? BotNames[site.Bot] + " the builder bot is on it! Ready in " + Pretty(seconds) + "."
                : "All builder bots are busy. The " + placed.Item.Name.ToLowerInvariant() + " is next in line.");
            pet.Save();
        }

        void Attach(PlacedItem placed, BuildJob job)
        {
            var site = new Site { Job = job, Placed = placed, Visual = placed.transform };
            site.BaseScale = placed.transform.localScale;
            // Hold back the finished item's actions until it's done.
            if (placed.Use != null)
            {
                site.Use = placed.Use;
                house.Objects.Remove(placed.Use);
            }
            var bounds = Catalog.LocalBounds(placed.transform, placed.transform);
            var center = placed.transform.TransformPoint(bounds.center);
            var size = Vector3.Scale(bounds.size, placed.transform.lossyScale);
            float w = Mathf.Max(size.x, 0.8f) * 0.5f + 0.15f, d = Mathf.Max(size.z, 0.8f) * 0.5f + 0.15f, h = Mathf.Max(size.y, 0.8f) + 0.3f;

            var scaffold = new GameObject("Construction site");
            scaffold.transform.SetParent(transform, false);
            site.Scaffold = scaffold;
            var pole = Shapes.Mat(Shapes.Hex("#F2B33D"), 0.4f);
            var tape = Shapes.Mat(Shapes.Hex("#2E2440"), 0.4f);
            var ground = new Vector3(center.x, 0, center.z);
            foreach (var sx in new[] { -1, 1 })
                foreach (var sz in new[] { -1, 1 })
                {
                    Shapes.Box(scaffold.transform, ground + new Vector3(sx * w, h / 2, sz * d), new Vector3(0.06f, h, 0.06f), pole, "Pole");
                    // A little striped cone at each corner.
                    Shapes.Cylinder(scaffold.transform, ground + new Vector3(sx * (w + 0.18f), 0.12f, sz * (d + 0.18f)), new Vector3(0.18f, 0.12f, 0.18f), Shapes.Mat(Shapes.Hex("#FF7A3D"), 0.4f), "Cone");
                }
            foreach (var y in new[] { h * 0.5f, h })
            {
                Shapes.Box(scaffold.transform, ground + new Vector3(0, y, -d), new Vector3(w * 2, 0.05f, 0.05f), pole, "Rail");
                Shapes.Box(scaffold.transform, ground + new Vector3(0, y, d), new Vector3(w * 2, 0.05f, 0.05f), pole, "Rail");
                Shapes.Box(scaffold.transform, ground + new Vector3(-w, y, 0), new Vector3(0.05f, 0.05f, d * 2), pole, "Rail");
                Shapes.Box(scaffold.transform, ground + new Vector3(w, y, 0), new Vector3(0.05f, 0.05f, d * 2), pole, "Rail");
            }
            Shapes.Box(scaffold.transform, ground + new Vector3(0, 0.35f, -d - 0.02f), new Vector3(w * 2, 0.06f, 0.02f), tape, "Tape");

            var clockGo = new GameObject("Countdown");
            clockGo.transform.SetParent(scaffold.transform, false);
            clockGo.transform.position = ground + Vector3.up * (h + 0.55f);
            site.Clock = clockGo.AddComponent<TextMesh>();
            if (Ui.Bold != null) { site.Clock.font = Ui.Bold; clockGo.GetComponent<MeshRenderer>().sharedMaterial = Ui.Bold.material; }
            site.Clock.fontSize = 56;
            site.Clock.characterSize = 0.04f;
            site.Clock.anchor = TextAnchor.MiddleCenter;
            site.Clock.color = Color.white;

            var collider = scaffold.AddComponent<BoxCollider>();
            collider.center = ground + Vector3.up * h / 2;
            collider.size = new Vector3(w * 2, h, d * 2);
            site.Spot = scaffold.AddComponent<Interactable>();
            site.Spot.Title = placed.Item.Name + " (building)";
            site.Spot.Autonomous = false;
            site.Spot.FacePoint = ground;
            site.Spot.UsePoint = site.Use != null ? site.Use.UsePoint : ground + new Vector3(0, 0, -d - 0.6f);
            site.Spot.Add("Help build", NeedKind.Fun, 0.15f, 5, PetPose.Play, "Hammer time!").With(xp: 4, energy: 0.04f, min: LifeStage.Kid);
            site.Spot.Add("Check on it", NeedKind.Social, 0.02f, 1, PetPose.Stand, "How's it going?").With(xp: 1);
            house.Objects.Add(site.Spot);
            sites.Add(site);
        }

        void StartWaiting()
        {
            var used = new HashSet<int>();
            foreach (var s in sites) if (s.Job.start > 0 && s.Bot >= 0) used.Add(s.Bot);
            foreach (var s in sites)
            {
                if (s.Job.start > 0)
                {
                    if (s.Bot < 0) { for (int b = 0; b < BotCount; b++) if (!used.Contains(b)) { s.Bot = b; used.Add(b); break; } }
                    continue;
                }
                if (used.Count >= BotCount) break;
                for (int b = 0; b < BotCount; b++) if (!used.Contains(b)) { s.Bot = b; used.Add(b); break; }
                s.Job.start = Now;
            }
        }

        int Left(Site s) => s.Job.start == 0 ? s.Job.seconds : (int)Math.Max(0, s.Job.start + s.Job.seconds - s.Job.helped - Now);

        void Update()
        {
            bool nearSite = false;
            for (int i = sites.Count - 1; i >= 0; i--)
            {
                var s = sites[i];
                if (s.Placed == null || !house.Placed.Contains(s.Placed)) { Drop(s, false); continue; }
                int left = Left(s);
                float t = s.Job.start == 0 ? 0 : 1 - left / (float)Mathf.Max(1, s.Job.seconds);
                // The piece rises out of the ground as it's built.
                float rise = Mathf.Lerp(0.12f, 1f, Mathf.SmoothStep(0, 1, t));
                s.Visual.localScale = new Vector3(s.BaseScale.x, s.BaseScale.y * rise, s.BaseScale.z);
                s.Clock.text = s.Job.start == 0 ? "waiting for a bot" : Pretty(left);
                if (Camera.main != null) s.Clock.transform.rotation = Camera.main.transform.rotation;
                if (Vector3.Distance(pet.transform.position, s.Spot.FacePoint) < 3.2f) nearSite = true;
                if (s.Job.start > 0 && left <= 0) Finish(s);
            }
            // Bots fly to their sites and hammer; idle bots float by the house.
            for (int b = 0; b < bots.Count; b++)
            {
                var bot = bots[b];
                var site = sites.Find(s => s.Bot == b && s.Job.start > 0);
                Vector3 target = site != null
                    ? site.Spot.FacePoint + new Vector3(0.5f, 1.9f + Mathf.Sin(Time.time * 6 + b) * 0.08f, -0.4f)
                    : house.Center + new Vector3(-3.5f + b * 0.9f, 2.3f + Mathf.Sin(Time.time * 1.5f + b) * 0.15f, -7f);
                bot.position = Vector3.Lerp(bot.position, target, Time.deltaTime * 2.5f);
                var look = (site != null ? site.Spot.FacePoint : pet.transform.position) - bot.position; look.y = 0;
                if (look.sqrMagnitude > 0.01f) bot.rotation = Quaternion.Slerp(bot.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4);
                var prop = bot.Find("Propeller");
                if (prop != null) prop.Rotate(0, 900 * Time.deltaTime, 0, Space.Self);
                var arm = bot.Find("Arm");
                if (arm != null) arm.localRotation = Quaternion.Euler(site != null ? Mathf.Abs(Mathf.Sin(Time.time * 9)) * -70 : 0, 0, 0);
            }
            // Mochi wears a hard hat near a building site.
            if (nearSite != wearingHat && pet.Stage >= LifeStage.Kid)
            {
                wearingHat = nearSite;
                pet.Body.Wear(nearSite ? Wardrobe.Get("hardhat") : Wardrobe.Get(P.outfit));
            }
        }

        void Finish(Site s)
        {
            Drop(s, true);
            pet.First("bot-build", "First thing the builder bots made");
            hud.ShowToast(BotNames[Mathf.Max(0, s.Bot)] + " finished the " + s.Placed.Item.Name.ToLowerInvariant() + "!");
            StartWaiting();
            pet.Save();
        }

        void Drop(Site s, bool done)
        {
            sites.Remove(s);
            P.jobs.Remove(s.Job);
            if (s.Scaffold != null) { house.Objects.Remove(s.Spot); Destroy(s.Scaffold); }
            if (s.Placed != null)
            {
                s.Visual.localScale = s.BaseScale;
                if (s.Use != null && !house.Objects.Contains(s.Use)) house.Objects.Add(s.Use);
            }
            if (!done) StartWaiting();
        }

        public bool Finish(Interactable item, PetAction action)
        {
            var s = sites.Find(x => x.Spot == item);
            if (s == null) return false;
            if (action.Label == "Help build")
            {
                if (s.Job.start == 0) { hud.ShowToast("No bot is free yet. Mochi can help as soon as one starts!"); return true; }
                int cut = Mathf.Max(10, s.Job.seconds / 4);
                s.Job.helped += cut;
                pet.Practice(Skill.Creativity, 2);
                hud.ShowToast(pet.Name + " helped " + BotNames[Mathf.Max(0, s.Bot)] + "!  -" + Pretty(cut));
                pet.First("helped-build", "Helped the builder bots in a hard hat");
            }
            else
                hud.ShowToast(s.Job.start == 0 ? "It's waiting for a free builder bot." : BotNames[Mathf.Max(0, s.Bot)] + " says: about " + Pretty(Left(s)) + " to go!");
            pet.Save();
            return true;
        }

        // ---------- Bots ----------

        public bool CanBuyBot => BotCount < BotNames.Length;
        public int NextBotCost => CanBuyBot ? BotCosts[BotCount] : 0;

        public bool BuyBot()
        {
            if (!CanBuyBot) return false;
            if (!pet.Spend(NextBotCost)) return false;
            P.bots = BotCount + 1;
            MakeBot(BotCount - 1);
            pet.First("bot-" + BotCount, "Built a builder bot named " + BotNames[BotCount - 1]);
            StartWaiting();
            pet.Save();
            return true;
        }

        void MakeBot(int index)
        {
            var root = new GameObject("Bot " + BotNames[index]).transform;
            root.SetParent(transform, false);
            root.position = house.Center + new Vector3(-3.5f + index * 0.9f, 2.3f, -7f);
            string[] colors = { "#FFC94A", "#7FD3F7", "#FF9DB5" };
            var shell = Shapes.Mat(Shapes.Hex(colors[index % 3]), 0.6f);
            var dark = Shapes.Mat(Shapes.Hex("#2E2440"), 0.8f);
            Shapes.RoundedBox(root, Vector3.zero, new Vector3(0.42f, 0.36f, 0.36f), shell, "Body", false, 0.12f);
            Shapes.RoundedBox(root, new Vector3(0, 0.03f, 0.17f), new Vector3(0.32f, 0.16f, 0.04f), dark, "Visor", false, 0.05f);
            Shapes.Ball(root, new Vector3(-0.07f, 0.03f, 0.2f), 0.06f, Shapes.Glow(Shapes.Hex("#7CF7E2")), "Eye");
            Shapes.Ball(root, new Vector3(0.07f, 0.03f, 0.2f), 0.06f, Shapes.Glow(Shapes.Hex("#7CF7E2")), "Eye");
            Shapes.Cylinder(root, new Vector3(0, 0.25f, 0), new Vector3(0.03f, 0.08f, 0.03f), dark, "Mast");
            var prop = new GameObject("Propeller").transform;
            prop.SetParent(root, false);
            prop.localPosition = new Vector3(0, 0.34f, 0);
            Shapes.Box(prop, Vector3.zero, new Vector3(0.5f, 0.02f, 0.06f), dark, "Blade");
            Shapes.Box(prop, Vector3.zero, new Vector3(0.06f, 0.02f, 0.5f), dark, "Blade");
            var arm = new GameObject("Arm").transform;
            arm.SetParent(root, false);
            arm.localPosition = new Vector3(0.24f, 0, 0.05f);
            Shapes.Box(arm, new Vector3(0, -0.1f, 0.08f), new Vector3(0.04f, 0.04f, 0.2f), dark, "Handle");
            Shapes.Box(arm, new Vector3(0, -0.1f, 0.2f), new Vector3(0.1f, 0.1f, 0.08f), Shapes.Mat(Shapes.Hex("#9AA0AE"), 0.7f), "Hammer");
            bots.Add(root);
        }
    }
}
